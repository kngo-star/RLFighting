#!/usr/bin/env python3
"""
Echte Karate-Bewegungen (Kyokushin) für die Figuren: Gyaku-Zuki, Mae-Geri, Mawashi-Geri gedan und jodan,
Ushiro-Mawashi-Geri. Ergänzt die CMU-Clips in Assets/SelfDefenseRL/Resources/Mocap/clips.json.

Quelle: Szczęsna, Błaszczyszyn, Pawlyta (2021): Optical motion capture dataset of selected techniques in beginner
and advanced Kyokushin karate athletes. Scientific Data 8, 13. doi:10.1038/s41597-021-00801-5
Daten: figshare "Multimodal dataset of one Kyokushin karate athlete (B0367)", Lizenz CC0,
https://doi.org/10.6084/m9.figshare.12925757 (Datei B0367.zip, 140 MB). Vicon, Plug-in Gait, 200 Hz.

Vorbereitung (Rohdaten werden nicht committet, siehe CLAUDE.md):
    B0367.zip herunterladen und nach tools/kalibrierung/daten/karate/ entpacken
    → tools/kalibrierung/daten/karate/B0367/2017-01-31-B0367-S01/...c3d
    pip install c3d numpy

Aufruf:  python tools/kalibrierung/karate_clips.py

Übertragung wie in mocap_clips.py über Knochenrichtungen im Körper-Koordinatensystem (x rechts, y oben,
z zum Ziel). Die C3D-Dateien enthalten die von Plug-in Gait berechneten Gelenkmittelpunkte (LSJC, LEJC, LWJC,
LHJC, LKJC, LAJC …), daraus werden die Knochen gebildet. Verwendet werden nur die Aufnahmen "in die Luft" (E01).
"""
import glob
import json
import os
import sys

import numpy as np

try:
    import c3d
except ImportError:
    raise SystemExit("Bitte zuerst installieren: pip install c3d")

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DATA = os.path.join(ROOT, "tools", "kalibrierung", "daten", "karate", "B0367")
OUT = os.path.join(ROOT, "Assets", "SelfDefenseRL", "Resources", "Mocap", "clips.json")
FPS = 60
PER_FRAME = 48  # gleiches Format wie mocap_clips.py
SOURCE = "Kyokushin-Karate B0367 (Szczęsna et al. 2021, CC0)"

# Name in Unity → (Technik-Code im Datensatz, Endglied, Art, wievielte typische Bewegung, Beschreibung)
CLIPS = [
    ("Karate_GyakuZuki_R",    "S01", "RWJC", "punch", 0, "Gyaku-Zuki rechts (Fauststoss)"),
    ("Karate_MaeGeri_R",      "S02", "RAJC", "kick",  0, "Mae-Geri rechts (Frontaltritt)"),
    ("Karate_MawashiGedan_R", "S03", "RAJC", "kick",  0, "Mawashi-Geri gedan rechts (Low Kick)"),
    ("Karate_MawashiJodan_R", "S04", "RAJC", "kick",  0, "Mawashi-Geri jodan rechts (High Kick)"),
    ("Karate_UshiroMawashi_R", "S05", "RAJC", "kick", 0, "Ushiro-Mawashi-Geri rechts (Drehtritt)"),
]


def unit(v):
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, 1e-9)


def load_c3d(path):
    with open(path, "rb") as fh:
        r = c3d.Reader(fh)
        labels = [l.strip() for l in r.point_labels]
        fps = float(r.header.frame_rate)
        pts = np.array([p[:, :3] for _, p, _ in r.read_frames()], dtype=float)
    return {l: pts[:, i, :] for i, l in enumerate(labels)}, 1.0 / fps


def joints(M):
    """Gelenke als Positionen (z oben, mm). Becken = Mitte der Hüftgelenke."""
    mid = lambda a, b: (M[a] + M[b]) / 2.0
    J = {
        "Hips": mid("LHJC", "RHJC"),
        "LeftUpLeg": M["LHJC"], "RightUpLeg": M["RHJC"],
        "LeftLeg": M["LKJC"], "RightLeg": M["RKJC"],
        "LeftFoot": M["LAJC"], "RightFoot": M["RAJC"],
        "LeftToeBase": M["LTOE"], "RightToeBase": M["RTOE"],
        "LeftArm": M["LSJC"], "RightArm": M["RSJC"],
        "LeftForeArm": M["LEJC"], "RightForeArm": M["REJC"],
        "LeftHand": M["LWJC"], "RightHand": M["RWJC"],
        "Spine": mid("T10", "STRN"),
        "Neck": mid("C7", "CLAV"),
        "Head": (M["LFHD"] + M["RFHD"] + M["LBHD"] + M["RBHD"]) / 4.0,
    }
    return J


def smooth(x, n=9):
    k = np.ones(n) / n
    return np.convolve(np.pad(x, (n // 2, n // 2), mode="edge"), k, mode="valid")


def events(J, M, end, kind, dt):
    """Findet die einzelnen Schläge bzw. Tritte. Rückgabe: Liste (Beginn, Treffer, Ende) in Bildern."""
    hips = J["Hips"]
    e = M[end]
    if kind == "kick":
        metric = smooth(e[:, 2])                                         # Höhe des Knöchels
    else:
        metric = smooth(np.linalg.norm(e[:, :2] - hips[:, :2], axis=1))  # Abstand Hand–Becken waagrecht
    rest = np.percentile(metric, 10)
    peak = np.percentile(metric, 99.5)
    thr = rest + 0.5 * (peak - rest)
    up = metric > thr
    speed = smooth(np.linalg.norm(np.gradient(e, axis=0), axis=1) / dt)
    out = []
    i, n = 0, len(metric)
    while i < n:
        if not up[i]:
            i += 1
            continue
        j = i
        while j < n and up[j]:
            j += 1
        seg = slice(i, j)
        # Treffer: grösste waagrechte Entfernung des Endglieds vom Becken im angehobenen Abschnitt
        horiz = np.linalg.norm(e[seg, :2] - hips[seg, :2], axis=1)
        pk = i + int(np.argmax(horiz))
        vmax = speed[i:pk + 1].max() if pk >= i else speed[pk]
        lo = rest + 0.1 * (peak - rest)
        on = i
        while on > 0 and (metric[on] > lo or speed[on] > 0.15 * vmax):
            on -= 1
        # Ende: wieder nahe der Ausgangslage. Beim Fauststoss bleibt die Hand danach oft in der Deckung vorne,
        # darum reicht dort "unter 30 % der Ausholbewegung"; höchstens 0.8 s nach dem Treffer.
        back_lo = rest + (0.3 if kind == "punch" else 0.1) * (peak - rest)
        off = j
        while off < n - 1 and off - pk < int(0.8 / dt) and (metric[off] > back_lo or (kind == "kick" and speed[off] > 0.15 * vmax)):
            off += 1
        if (pk - on) * dt > 0.08 and (off - pk) * dt > 0.05:
            out.append((on, pk, off))
        i = j
    return out


def frame_vector(J, i, R0, U, F0, hip0, hip_h, leg, floor):
    to_body = lambda v: np.array([v @ R0, v @ U, v @ F0])
    g = lambda n: J[n][i]
    vec = []
    bones = [g("RightUpLeg") - g("LeftUpLeg"), g("Spine") - g("Hips"),
             g("RightArm") - g("LeftArm"), g("Neck") - g("Spine"), g("Head") - g("Neck"),
             g("LeftForeArm") - g("LeftArm"), g("LeftHand") - g("LeftForeArm"),
             g("RightForeArm") - g("RightArm"), g("RightHand") - g("RightForeArm"),
             g("LeftLeg") - g("LeftUpLeg"), g("LeftFoot") - g("LeftLeg"), g("LeftToeBase") - g("LeftFoot"),
             g("RightLeg") - g("RightUpLeg"), g("RightFoot") - g("RightLeg"), g("RightToeBase") - g("RightFoot")]
    for b in bones:
        vec.extend(unit(to_body(b)).tolist())
    d = to_body(g("Hips") - hip0)
    vec.extend([d[0] / leg, (g("Hips")[2] - floor) / hip_h, d[2] / leg])
    return vec


def build(name, code, end, kind, index, desc):
    files = sorted(glob.glob(os.path.join(DATA, f"*-{code}", f"*-{code}-E01-T0*.c3d")))
    if not files:
        raise SystemExit(f"Keine Daten für {code} in {DATA}. Siehe Kopf des Skripts.")
    cands = []
    for f in files:
        M, dt = load_c3d(f)
        J = joints(M)
        for ev in events(J, M, end, kind, dt):
            cands.append((f, ev, dt))
    if not cands:
        raise SystemExit(f"{code}: keine Bewegung gefunden")
    med = np.median([(ev[1] - ev[0]) * dt for _, ev, dt in cands])
    cands.sort(key=lambda c: abs((c[1][1] - c[1][0]) * c[2] - med))   # typische Bewegungen zuerst
    f, (on, pk, off), dt = cands[min(index, len(cands) - 1)]

    M, dt = load_c3d(f)
    J = joints(M)
    a = max(0, on - int(0.08 / dt))
    b = min(len(J["Hips"]) - 1, off + int(0.1 / dt))

    U = np.array([0.0, 0.0, 1.0])
    target = J[{"RWJC": "RightHand", "RAJC": "RightFoot"}[end]][pk] - J["Hips"][on]
    F0 = unit(np.array([target[0], target[1], 0.0]))                  # Richtung zum Ziel (waagrecht)
    R0 = np.cross(F0, U)
    if R0 @ (J["RightUpLeg"][on] - J["LeftUpLeg"][on]) < 0:            # "rechts" = anatomisch rechte Seite
        R0 = -R0
    floor = min(J["LeftToeBase"][:, 2].min(), J["RightToeBase"][:, 2].min())
    hip_h = float(np.median(J["Hips"][:, 2] - floor))
    leg = float(np.linalg.norm(J["LeftUpLeg"][0] - J["LeftLeg"][0]) + np.linalg.norm(J["LeftLeg"][0] - J["LeftFoot"][0]))
    hip0 = J["Hips"][on].copy()

    step = max(1, int(round(1.0 / (FPS * dt))))
    idx = list(range(a, b + 1, step))
    frames = []
    for i in idx:
        frames.extend(frame_vector(J, i, R0, U, F0, hip0, hip_h, leg, floor))
    fr = lambda i: round((i - a) / step, 2)
    return {"name": name, "source": f"{SOURCE}, {os.path.basename(f)}: {desc}", "fps": round(1.0 / (dt * step), 3),
            "onset": fr(on), "impact": fr(pk), "end": fr(off),
            "frames": [round(x, 4) for x in frames]}, (pk - on) * dt, (off - pk) * dt, len(cands)


def main():
    with open(OUT, encoding="utf-8") as fh:
        data = json.load(fh)
    if data.get("perFrame") != PER_FRAME:
        raise SystemExit("clips.json hat ein anderes Format")
    keep = [c for c in data["clips"] if not c["name"].startswith("Karate_")]
    new = []
    for c in CLIPS:
        clip, to_hit, back, n = build(*c)
        new.append(clip)
        frames = len(clip["frames"]) // PER_FRAME
        print(f"{clip['name']:24s} {frames:3d} Bilder, bis Treffer {to_hit:.3f} s, zurück {back:.3f} s, {n} Bewegungen gefunden")
    data["clips"] = keep + new
    with open(OUT, "w", encoding="utf-8") as fh:
        json.dump(data, fh, ensure_ascii=False, separators=(",", ":"))
    print("geschrieben:", OUT, os.path.getsize(OUT) // 1024, "KB")


if __name__ == "__main__":
    main()

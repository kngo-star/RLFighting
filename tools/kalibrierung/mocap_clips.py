#!/usr/bin/env python3
"""
Echte Bewegungen für die Figuren: schneidet Schläge und Tritte aus CMU-Motion-Capture-Aufnahmen aus und
speichert sie so, dass Unity sie auf das Skelett der Figur übertragen kann.

Übertragen wird über Knochenrichtungen (nicht über Gelenkwinkel), damit die anderen Körperproportionen
der Figur keine Rolle spielen: Jeder Oberarm, Unterarm, Oberschenkel, Unterschenkel und Fuss zeigt pro Bild
genau in dieselbe Richtung wie beim aufgenommenen Menschen. Becken und Brust bekommen zusätzlich ihre Drehung.

Koordinaten pro Clip: x = rechts, y = oben, z = Richtung zum Ziel (aus der Bewegung von Hand bzw. Fuss bis
zum Treffer). So zielt jeder Schlag in der Figur genau auf den Gegner.

Ausgabe: Assets/SelfDefenseRL/Resources/Mocap/clips.json  (gelesen von MocapLibrary.cs)
Aufruf:  python tools/kalibrierung/mocap_clips.py
"""
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
import mocap_timing as mt  # noqa: E402  (BVH lesen, Bewegungen finden)

ROOT = mt.ROOT
OUT = os.path.join(ROOT, "Assets", "SelfDefenseRL", "Resources", "Mocap", "clips.json")
FPS = 60

# Name in Unity → (Aufnahme, Art, Seite, wievielte passende Bewegung, Beschreibung)
CLIPS = [
    ("Punch_R",      "144_20", "punch",      "Right", 0, "Frau, gerader Schlag rechts (hintere Hand)"),
    ("Punch_R2",     "144_20", "punch",      "Right", 3, "Frau, gerader Schlag rechts, zweite Aufnahme"),
    ("Punch_L",      "144_13", "punch",      "Left",  2, "Frau, gerader Schlag links (Führhand)"),
    ("FrontKick_R",  "144_05", "front_kick", "Right", 1, "Frau, Frontaltritt rechts"),
    ("FrontKick_L",  "144_09", "front_kick", "Left",  1, "Frau, Frontaltritt links (Führbein)"),
    ("RoundKick_R",  "135_07", "round_kick", "Right", 0, "Karate, Mawashi-Geri rechts"),
    ("SideKick_R",   "135_11", "side_kick",  "Right", 0, "Karate, Yoko-Geri rechts"),
    ("Att_Jab",      "14_01",  "box_punch",  "Left",  0, "Boxer, Jab"),
    ("Att_Cross",    "14_01",  "box_punch",  "Right", 0, "Boxer, Cross"),
    ("Att_Cross2",   "14_02",  "box_punch",  "Right", 1, "Boxer, Cross, zweite Aufnahme"),
    ("Att_Hook",     "13_17",  "box_punch",  "Right", 0, "Boxer, Schlag rechts"),
]

PER_FRAME = 48  # Anzahl Zahlen pro Bild, Reihenfolge siehe frame_vector()


def unit(v):
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, 1e-9)


def pick_event(take, kind, side, index):
    rows, _ = mt.analyse(take, kind)
    cand = [r for r in rows if r["seite"] == side]
    if not cand:
        raise SystemExit(f"{take}: keine Bewegung auf Seite {side}")
    med = np.median([r["bis_treffer_s"] for r in cand])
    # typische Bewegungen zuerst (Dauer nahe am Median), dann die gewünschte Nummer
    cand.sort(key=lambda r: abs(r["bis_treffer_s"] - med))
    return cand[min(index, len(cand) - 1)]


def frame_vector(P, i, R0, U, F0, hip0, hip_h, leg):
    """48 Zahlen: Becken (rechts, oben), Brust (rechts, oben), Kopf, 4 Armknochen, 6 Beinknochen, Beckenposition."""
    to_body = lambda v: np.array([v @ R0, v @ U, v @ F0])
    g = lambda n: P[n][i]
    vec = []
    pel_r = g("RightUpLeg") - g("LeftUpLeg"); pel_u = g("Spine") - g("Hips")
    ch_r = g("RightArm") - g("LeftArm");      ch_u = g("Neck") - g("Spine")
    head = g("Head") - g("Neck")
    bones = [pel_r, pel_u, ch_r, ch_u, head,
             g("LeftForeArm") - g("LeftArm"), g("LeftHand") - g("LeftForeArm"),
             g("RightForeArm") - g("RightArm"), g("RightHand") - g("RightForeArm"),
             g("LeftLeg") - g("LeftUpLeg"), g("LeftFoot") - g("LeftLeg"), g("LeftToeBase") - g("LeftFoot"),
             g("RightLeg") - g("RightUpLeg"), g("RightFoot") - g("RightLeg"), g("RightToeBase") - g("RightFoot")]
    for b in bones:
        vec.extend(unit(to_body(b)).tolist())
    d = to_body(g("Hips") - hip0)
    vec.extend([d[0] / leg, g("Hips")[1] / hip_h, d[2] / leg])  # seitlich, Höhe relativ zum Stand, vorwärts
    return vec


def build(name, take, kind, side, index, desc):
    ev = pick_event(take, kind, side, index)
    P, dt = mt.load_bvh(mt.download(take))
    end_name = side + ("Hand" if kind.endswith("punch") else "Foot")
    on = int(round(ev["beginn_s"] / dt))
    pk = on + int(round(ev["bis_treffer_s"] / dt))
    back = ev["zurueck_s"] if ev["zurueck_s"] is not None else 0.35
    off = pk + int(round(back / dt))
    a = max(0, on - int(0.08 / dt))
    b = min(len(P["Hips"]) - 1, off + int(0.1 / dt))

    U = np.array([0.0, 1.0, 0.0])
    hit = P[end_name][pk] - P[end_name][on]
    F0 = unit(np.array([hit[0], 0.0, hit[2]]))                  # Richtung zum Ziel
    R0 = np.cross(F0, U)
    if R0 @ (P["RightUpLeg"][on] - P["LeftUpLeg"][on]) < 0:      # "rechts" = anatomisch rechte Seite
        R0 = -R0
    floor = min(P["LeftToeBase"][:, 1].min(), P["RightToeBase"][:, 1].min())
    for n in P:
        P[n] = P[n] - np.array([0.0, floor, 0.0])
    hip_h = float(np.median(P["Hips"][:, 1]))                   # Beckenhöhe im Stand
    leg = float(np.linalg.norm(P["LeftUpLeg"][0] - P["LeftLeg"][0]) + np.linalg.norm(P["LeftLeg"][0] - P["LeftFoot"][0]))
    hip0 = P["Hips"][on].copy()

    step = max(1, int(round(1.0 / (FPS * dt))))
    idx = list(range(a, b + 1, step))
    frames = []
    for i in idx:
        frames.extend(frame_vector(P, i, R0, U, F0, hip0, hip_h, leg))
    f = lambda i: round((i - a) / step, 2)
    return {"name": name, "source": f"CMU {take}: {desc}", "fps": round(1.0 / (dt * step), 3),
            "onset": f(on), "impact": f(pk), "end": f(off),
            "frames": [round(x, 4) for x in frames]}


def main():
    clips = [build(*c) for c in CLIPS]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8") as fh:
        json.dump({"perFrame": PER_FRAME, "clips": clips}, fh, ensure_ascii=False, separators=(",", ":"))
    for c in clips:
        n = len(c["frames"]) // PER_FRAME
        print(f"{c['name']:13s} {n:3d} Bilder, Beginn {c['onset']:.0f}, Treffer {c['impact']:.0f}, Ende {c['end']:.0f}  {c['source']}")
    print("geschrieben:", OUT, os.path.getsize(OUT) // 1024, "KB")


if __name__ == "__main__":
    main()

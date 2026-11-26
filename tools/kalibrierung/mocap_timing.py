#!/usr/bin/env python3
"""
Timing echter Schläge und Tritte aus Motion-Capture-Aufnahmen (CMU Graphics Lab Motion Capture Database).

Quelle: http://mocap.cs.cmu.edu (frei nutzbar), BVH-Umwandlung von Bruce Hahne (cgspeed),
gespiegelt auf https://github.com/una-dinosauria/cmu-mocap.

Gemessen wird pro Schlag/Tritt:
  * Dauer vom Bewegungsbeginn bis zur vollen Streckung (= Treffermoment)
  * Dauer der Rückholbewegung
  * Vorlauf der Hüfte: wie früh dreht das Becken am schnellsten, bevor die Hand / der Fuss am schnellsten ist
  * Vorlauf der Schultern gegenüber der Hand

Ausgabe:
  docs/kalibrierung/mocap_ergebnisse.json
  docs/kalibrierung/mocap_beispiel.png
  Assets/SelfDefenseRL/Scripts/CalibrationData.Mocap.cs   (automatisch erzeugt, nicht von Hand ändern)

Aufruf aus dem Projektordner:  python tools/kalibrierung/mocap_timing.py
Benötigt: numpy, scipy, matplotlib
"""
import json
import os
import sys
import urllib.request
from datetime import date

import numpy as np
from scipy.signal import find_peaks, savgol_filter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DATA = os.path.join(ROOT, "tools", "kalibrierung", "daten", "mocap")
DOCS = os.path.join(ROOT, "docs", "kalibrierung")
CS_OUT = os.path.join(ROOT, "Assets", "SelfDefenseRL", "Scripts", "CalibrationData.Mocap.cs")
RAW = "https://raw.githubusercontent.com/una-dinosauria/cmu-mocap/master/data/"

# Aufnahme → (Art der Bewegung, Beschreibung laut CMU-Index)
TAKES = {
    # Frau (Subject 144 "punching female") → Timing für die kleinere Person
    "144_20": ("punch", "Frau, Schlagserie"),
    "144_13": ("punch", "Frau, Schlagserie links"),
    "144_05": ("front_kick", "Frau, Frontaltritte"),
    "144_09": ("front_kick", "Frau, Frontaltritte links"),
    # Karate (Subject 135 "Martial Arts")
    "135_09": ("karate_punch", "Karate Oi-Zuki (Fauststoss mit Schritt)"),
    "135_04": ("front_kick", "Karate Mae-Geri (Frontaltritt)"),
    "135_07": ("round_kick", "Karate Mawashi-Geri (Halbkreistritt)"),
    "135_11": ("side_kick", "Karate Yoko-Geri (Seitwärtstritt)"),
    # Boxen (Männer) → Ausholen der grösseren Person
    "13_17": ("box_punch", "Boxen"),
    "14_01": ("box_punch", "Boxen"),
    "14_02": ("box_punch", "Boxen"),
}


def download(take):
    os.makedirs(DATA, exist_ok=True)
    p = os.path.join(DATA, take + ".bvh")
    if not os.path.exists(p):
        subj = take.split("_")[0].zfill(3)
        print("lade", take, "...")
        urllib.request.urlretrieve(f"{RAW}{subj}/{take}.bvh", p)
    return p


# ---------------------------------------------------------------- BVH lesen + Vorwärtskinematik
def load_bvh(path):
    with open(path) as f:
        tokens = f.read().split()
    i = 0
    names, parents, offsets, chans = [], [], [], []
    stack = []
    while tokens[i] != "MOTION":
        tk = tokens[i]
        if tk in ("ROOT", "JOINT"):
            names.append(tokens[i + 1]); parents.append(stack[-1] if stack else -1)
            offsets.append(None); chans.append([]); i += 2
        elif tk == "End":
            names.append(None); parents.append(stack[-1]); offsets.append(None); chans.append([]); i += 2
        elif tk == "{":
            stack.append(len(names) - 1); i += 1
        elif tk == "}":
            stack.pop(); i += 1
        elif tk == "OFFSET":
            offsets[-1] = np.array([float(x) for x in tokens[i + 1:i + 4]]); i += 4
        elif tk == "CHANNELS":
            n = int(tokens[i + 1]); chans[-1] = tokens[i + 2:i + 2 + n]; i += 2 + n
        else:
            i += 1
    nframes = int(tokens[i + 2]); dt = float(tokens[i + 5])
    vals = np.array(tokens[i + 6:], dtype=float)
    nch = sum(len(c) for c in chans)
    motion = vals[: nframes * nch].reshape(nframes, nch)

    def rot(axis, deg):
        a = np.radians(deg); c, s = np.cos(a), np.sin(a)
        R = np.zeros((len(a), 3, 3)); R[:, 0, 0] = R[:, 1, 1] = R[:, 2, 2] = 1
        ix = {"X": (1, 2), "Y": (2, 0), "Z": (0, 1)}[axis]
        p, q = ix
        R[:, p, p] = c; R[:, q, q] = c; R[:, p, q] = -s; R[:, q, p] = s
        return R

    pos, Rg = {}, {}
    col = 0
    for j, nm in enumerate(names):
        R = np.tile(np.eye(3), (nframes, 1, 1)); t = np.tile(offsets[j], (nframes, 1))
        for ch in chans[j]:
            if ch.endswith("position"):
                t = t.copy(); t[:, "XYZ".index(ch[0])] = motion[:, col]
            else:
                R = R @ rot(ch[0], motion[:, col])
            col += 1
        p = parents[j]
        if p < 0:
            pos[j], Rg[j] = t, R
        else:
            pos[j] = pos[p] + np.einsum("fij,fj->fi", Rg[p], t)
            Rg[j] = Rg[p] @ R
    out = {nm: pos[j] for j, nm in enumerate(names) if nm}
    return out, dt


# ---------------------------------------------------------------- Signale
def smooth(x, dt, win=0.06):
    w = max(5, int(round(win / dt)) | 1)
    return savgol_filter(x, w, 2, axis=0)


def speed(p, dt):
    return np.linalg.norm(np.gradient(smooth(p, dt), dt, axis=0), axis=1)


def yaw_rate(a, b, dt):
    """Drehgeschwindigkeit (Grad/s) der Linie a→b um die senkrechte Achse (Y)."""
    v = smooth(b - a, dt)
    ang = np.unwrap(np.arctan2(v[:, 2], v[:, 0]))
    return np.degrees(np.abs(np.gradient(ang, dt)))


def yaw_angle(a, b, dt):
    v = smooth(b - a, dt)
    return np.degrees(np.unwrap(np.arctan2(v[:, 2], v[:, 0])))


def angle_between(u, v):
    cu = np.sum(u * v, axis=-1) / (np.linalg.norm(u, axis=-1) * np.linalg.norm(v, axis=-1) + 1e-9)
    return np.degrees(np.arccos(np.clip(cu, -1, 1)))


def events(sig, spd, dt, prominence, min_peak):
    """Streckungs-Gipfel finden; Beginn/Ende = Geschwindigkeit fällt unter 15 % ihres Gipfels."""
    peaks, _ = find_peaks(sig, prominence=prominence, distance=int(0.35 / dt))
    res = []
    last = -1
    for pk in peaks:
        if sig[pk] < min_peak:
            continue
        a = max(0, pk - int(0.8 / dt))
        vmax = spd[a:pk + 1].max()
        if vmax <= 0:
            continue
        on = pk
        while on > a and not (spd[on] < 0.15 * vmax and sig[on] < sig[pk] - prominence * 0.5):
            on -= 1
        b = min(len(sig) - 1, pk + int(0.9 / dt))
        off = pk
        while off < b and not (sig[off] < sig[pk] - 0.8 * (sig[pk] - sig[on])):
            off += 1
        if on == a or on <= last:
            continue  # Beginn nicht sauber abgegrenzt oder gehört noch zur vorherigen Bewegung
        res.append((on, pk, off if off < b else None))  # None = Streckung gehalten (Kata), kein Rückweg messbar
        last = pk
    return res


def analyse(take, kind):
    P, dt = load_bvh(download(take))
    floor = min(P["LeftToeBase"][:, 1].min(), P["RightToeBase"][:, 1].min())
    height = (P["Head"][:, 1] - floor)[: int(1 / dt)].max()
    arm = np.linalg.norm(P["LeftArm"][0] - P["LeftForeArm"][0]) + np.linalg.norm(P["LeftForeArm"][0] - P["LeftHand"][0])
    leg = np.linalg.norm(P["LeftUpLeg"][0] - P["LeftLeg"][0]) + np.linalg.norm(P["LeftLeg"][0] - P["LeftFoot"][0])
    pelvis = yaw_rate(P["LeftUpLeg"], P["RightUpLeg"], dt)
    shoulders = yaw_rate(P["LeftArm"], P["RightArm"], dt)
    pel_ang = yaw_angle(P["LeftUpLeg"], P["RightUpLeg"], dt)
    sh_ang = yaw_angle(P["LeftArm"], P["RightArm"], dt)
    found = []
    for side in ("Left", "Right"):
        if kind in ("punch", "karate_punch", "box_punch"):
            end, base, limb = P[side + "Hand"], P[side + "Arm"], arm
            sig = np.linalg.norm(end - base, axis=1) / limb
            ev = events(smooth(sig, dt), speed(end, dt), dt, prominence=0.25, min_peak=0.8)
        else:
            end, base, limb = P[side + "Foot"], P["Hips"], leg
            lift = (end[:, 1] - floor) / leg
            horiz = np.linalg.norm((end - base)[:, [0, 2]], axis=1) / leg
            sig = smooth(lift + horiz, dt)
            ev = events(sig, speed(end, dt), dt, prominence=0.45, min_peak=0.9)
        v = speed(end, dt)
        for on, pk, off in ev:
            i_limb = int(np.argmax(v[on:pk + 1]) + on)
            w0 = max(0, on - int(0.1 / dt))

            def lead(rate_sig, min_rate):
                # stärkste Drehung zwischen kurz vor Beginn und dem Geschwindigkeitsgipfel von Hand/Fuss;
                # nur zählen, wenn wirklich gedreht wird (sonst ist der Gipfel nur Rauschen)
                seg = rate_sig[w0:i_limb + 1]
                if len(seg) == 0 or seg.max() < min_rate:
                    return None
                return round((i_limb - (int(np.argmax(seg)) + w0)) * dt, 4)

            extra = {}
            if kind.endswith("punch"):
                # Drehung von Becken und Schulterachse zwischen Beginn und Treffer (Grad)
                extra["becken_drehung_grad"] = round(float(abs(pel_ang[pk] - pel_ang[on])), 1)
                extra["schulter_drehung_grad"] = round(float(abs(sh_ang[pk] - sh_ang[on])), 1)
            else:
                # Ausholen (Chamber): Moment, in dem das Knie am höchsten ist, zwischen Beginn und Treffer
                knee = P[side + "Leg"]; hip = P[side + "UpLeg"]; foot = P[side + "Foot"]
                ch = on + int(np.argmax(knee[on:pk + 1, 1]))
                thigh = knee[ch] - hip[ch]; shank = foot[ch] - knee[ch]
                down = np.array([0.0, -1.0, 0.0])
                extra["huefte_beugung_grad"] = round(float(angle_between(thigh, down)), 1)
                extra["knie_beugung_grad"] = round(float(angle_between(thigh, shank)), 1)
                extra["knie_beugung_treffer_grad"] = round(float(angle_between(knee[pk] - hip[pk], foot[pk] - knee[pk])), 1)
            found.append({
                **extra,
                "aufnahme": take, "seite": side, "beginn_s": round(on * dt, 3),
                "bis_treffer_s": round((pk - on) * dt, 4),
                "zurueck_s": round((off - pk) * dt, 4) if off is not None else None,
                "huefte_vorlauf_s": lead(pelvis, 120.0),
                "schulter_vorlauf_s": lead(shoulders, 150.0) if kind.endswith("punch") else None,
                "spitzengeschw_koerpergroessen_pro_s": round(float(v[on:pk + 1].max() / height), 3),
            })
    return found, (P, dt, floor, arm, leg)


def summary(rows, key):
    x = np.array([r[key] for r in rows if r.get(key) is not None], dtype=float)
    if len(x) == 0:
        return None
    q = np.percentile(x, [25, 50, 75])
    return {"median": round(float(q[1]), 4), "iqr": [round(float(q[0]), 4), round(float(q[2]), 4)], "n": int(len(x))}


def main():
    os.makedirs(DOCS, exist_ok=True)
    by_kind = {}
    example = None
    for take, (kind, desc) in TAKES.items():
        rows, ctx = analyse(take, kind)
        print(f"{take:7s} {desc:42s} {len(rows):3d} Bewegungen")
        for r in rows:
            r["beschreibung"] = desc
        by_kind.setdefault(kind, []).extend(rows)
        if take == "144_20":
            example = (rows, ctx)
    out = {"quelle": "CMU Graphics Lab Motion Capture Database (mocap.cs.cmu.edu), BVH von cgspeed",
           "erstellt": date.today().isoformat(), "arten": {}}
    for kind, rows in by_kind.items():
        keys = ["bis_treffer_s", "zurueck_s", "huefte_vorlauf_s", "schulter_vorlauf_s",
                "spitzengeschw_koerpergroessen_pro_s", "becken_drehung_grad", "schulter_drehung_grad",
                "huefte_beugung_grad", "knie_beugung_grad", "knie_beugung_treffer_grad"]
        out["arten"][kind] = {k: v for k in keys if (v := summary(rows, k)) is not None}
        out["arten"][kind]["aufnahmen"] = sorted({r["aufnahme"] for r in rows})
    out["einzelne_bewegungen"] = [r for rows in by_kind.values() for r in rows]
    with open(os.path.join(DOCS, "mocap_ergebnisse.json"), "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=2)
    if example:
        plot_example(*example)
    write_cs(out)
    for k, v in out["arten"].items():
        print(k, {kk: (vv["median"], vv["n"]) for kk, vv in v.items() if isinstance(vv, dict)})


def plot_example(rows, ctx):
    try:
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
    except Exception:
        return
    P, dt, floor, arm, leg = ctx
    r = next((r for r in rows if r["seite"] == "Right"), rows[0] if rows else None)
    if r is None:
        return
    side = r["seite"]
    t0 = r["beginn_s"] - 0.3
    a, b = int(t0 / dt), int((r["beginn_s"] + r["bis_treffer_s"] + r["zurueck_s"] + 0.3) / dt)
    t = np.arange(a, b) * dt - r["beginn_s"]
    ext = np.linalg.norm(P[side + "Hand"] - P[side + "Arm"], axis=1)[a:b] / arm
    hv = speed(P[side + "Hand"], dt)[a:b]
    pv = yaw_rate(P["LeftUpLeg"], P["RightUpLeg"], dt)[a:b]
    fig, ax = plt.subplots(figsize=(7, 4.4), dpi=130)
    ax.plot(t, ext, color="#2a6f97", label="Armstreckung (1 = gestreckt)")
    ax.plot(t, hv / hv.max(), color="#c44536", label="Handgeschwindigkeit (relativ)")
    ax.plot(t, pv / max(pv.max(), 1e-6), color="#6a994e", label="Beckendrehung (relativ)")
    ax.axvline(0, color="gray", ls=":", lw=1)
    ax.axvline(r["bis_treffer_s"], color="gray", ls="--", lw=1)
    ax.text(0.005, 1.03, "Beginn", fontsize=8, color="gray")
    ax.text(r["bis_treffer_s"] + 0.005, 1.03, "Treffer", fontsize=8, color="gray")
    ax.set_xlabel("Zeit seit Bewegungsbeginn (s)")
    ax.set_title(f"Gerader Schlag, Motion Capture CMU {r['aufnahme']} (Frau)")
    ax.set_ylim(0, 1.12)
    ax.grid(alpha=0.3)
    ax.legend(frameon=False, fontsize=8, loc="upper center", bbox_to_anchor=(0.5, -0.16), ncol=3)
    fig.tight_layout()
    fig.savefig(os.path.join(DOCS, "mocap_beispiel.png"))


def write_cs(o):
    A = o["arten"]
    g = lambda kind, key, default: (A.get(kind, {}).get(key) or {"median": default})["median"]
    punch, fk = "punch", "front_kick"
    # Kette Hüfte → Schulter → Hand als Anteil der Dauer bis zum Treffer (für HumanoidFigure.ChainLead)
    lead_hip = g(punch, "huefte_vorlauf_s", 0.06) / max(1e-3, g(punch, "bis_treffer_s", 0.25))
    lead_sh = g(punch, "schulter_vorlauf_s", 0.03) / max(1e-3, g(punch, "bis_treffer_s", 0.25))
    vals = {
        "PunchToImpact": g(punch, "bis_treffer_s", 0.25),
        "PunchRecoil": g(punch, "zurueck_s", 0.3),
        "KaratePunchToImpact": g("karate_punch", "bis_treffer_s", 0.3),
        "FrontKickToImpact": g(fk, "bis_treffer_s", 0.4),
        "RoundKickToImpact": g("round_kick", "bis_treffer_s", 0.5),
        "SideKickToImpact": g("side_kick", "bis_treffer_s", 0.5),
        "KickRecoil": g(fk, "zurueck_s", 0.4),  # nur Frontaltritte: genug Messungen
        "AttackerPunchToImpact": g("box_punch", "bis_treffer_s", 0.22),
        "AttackerPunchRecoil": g("box_punch", "zurueck_s", 0.3),
        "HipLeadFraction": lead_hip,
        "ShoulderLeadFraction": lead_sh,
    }
    n = {k: (v.get("bis_treffer_s") or {}).get("n", 0) for k, v in A.items()}
    counts = {"PunchSamples": n.get(punch, 0), "KaratePunchSamples": n.get("karate_punch", 0),
              "FrontKickSamples": n.get(fk, 0), "RoundKickSamples": n.get("round_kick", 0),
              "SideKickSamples": n.get("side_kick", 0), "AttackerPunchSamples": n.get("box_punch", 0)}
    lines = "\n".join(f"        public const float {k} = {v:.4f}f;" for k, v in vals.items())
    lines += "\n\n        // Anzahl ausgewerteter Bewegungen (Werte mit weniger als Calibration.MinMocapSamples werden nicht verwendet)\n"
    lines += "\n".join(f"        public const int {k} = {v};" for k, v in counts.items())
    cs = f"""// <auto-generated>
// Erzeugt von tools/kalibrierung/mocap_timing.py am {o['erstellt']}. Nicht von Hand ändern.
// Quelle: {o['quelle']}
// Anzahl ausgewerteter Bewegungen: {', '.join(f'{k} {v}' for k, v in n.items())}
// Zeiten in Sekunden (Median). Lead-Werte: Vorlauf als Anteil der Zeit bis zum Treffer.
// </auto-generated>
namespace SelfDefenseRL
{{
    public static partial class CalibrationData
    {{
{lines}
    }}
}}
"""
    with open(CS_OUT, "w", encoding="utf-8") as fh:
        fh.write(cs)
    print("geschrieben:", CS_OUT)


if __name__ == "__main__":
    sys.exit(main())

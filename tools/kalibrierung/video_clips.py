#!/usr/bin/env python3
"""
Echte Bewegungen aus Wettkampfvideos für die Figuren (NUR LOKAL, wird nicht committet).

Ablauf:
    1. Kurzen Ausschnitt schneiden (1–3 s, eine Technik, möglichst seitliche Kamera, kein Schnitt), z. B.
           ffmpeg -ss 00:03:12 -t 3 -i kampf.mp4 -an clip.mp4
    2. 3D-Bewegung schätzen, z. B. mit GVHMR (Colab-Demo, keine eigene Grafikkarte nötig) oder WHAM.
    3. Dieses Skript: Bewegung → Knochenrichtungen → Assets/SelfDefenseRL/Resources/Mocap/clips_wettkampf.json
       Unity lädt die Datei zusätzlich zu clips.json (MocapLibrary.cs) und spielt Clips mit dem Namen
       Video_<Technik> bzw. Video_<Technik>_<Stil> anstelle der Schlüsselbilder ab.

Die Ausgabedatei steht in .gitignore: Bewegungen aus fremden Videos sollen nicht ins öffentliche Repo.

Eingaben (Format wird an der Dateiendung und am Inhalt erkannt):
    *.pt   GVHMR (hmr4d_results.pt, Schlüssel smpl_params_global). Braucht torch, also am besten gleich in Colab.
           Ohne torch vorher in Colab umwandeln (siehe docs/KALIBRIERUNG.md):
               import torch, numpy as np
               p = torch.load("hmr4d_results.pt")["smpl_params_global"]
               np.savez("clip.npz", **{k: v.cpu().numpy() for k, v in p.items()})
    *.pkl  WHAM (wham_output.pkl, eine Spur pro Person: pose_world, trans_world, betas). Braucht joblib.
    *.npz / *.json
           a) Körpermodell-Parameter: global_orient + body_pose (+ transl, betas)        → GVHMR umgewandelt
              oder poses + trans (+ betas, mocap_framerate)                             → AMASS-Format
           b) 3D-Gelenke: joints / joints3d / keypoints3d / poses3d, Form (Bilder, Gelenke, 3) oder
              (Bilder, Personen, Gelenke, 3), Anordnung mit --gelenke (smpl, coco17, h36m17)

Beispiele:
    python tools/kalibrierung/video_clips.py clip.npz --name Video_RoundKickHead_Taekwondo --art tritt \\
        --seite rechts --fps 50 --quelle "WT Grand Prix 2025, Final -57 kg, Runde 2, 01:12"
    python tools/kalibrierung/video_clips.py wurf.npz --name Video_SeoiNage_Judo --art wurf --fps 25 \\
        --beginn 12 --treffer 31 --ende 52 --quelle "Clubturnier Winterthur 2026 (eigene Aufnahme)"
    python tools/kalibrierung/video_clips.py --liste
    python tools/kalibrierung/video_clips.py --loeschen Video_SeoiNage_Judo

Nur numpy ist Pflicht. Das Körpermodell (SMPL/SMPL-X) braucht man nicht: Für die Knochenrichtungen genügt ein
eingebautes Standard-Skelett (SMPL neutral, auf 1–2 cm genau). Wer die Körpermodell-Datei hat (bei GVHMR ohnehin
heruntergeladen), kann sie mit --koerpermodell SMPLX_NEUTRAL.npz angeben, dann stimmen die Proportionen genau.
"""
import argparse
import glob
import json
import os
import re
import sys

import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "SelfDefenseRL", "Resources", "Mocap", "clips_wettkampf.json")
SCRIPTS = os.path.join(ROOT, "Assets", "SelfDefenseRL", "Scripts")
PER_FRAME = 48          # gleiches Format wie clips.json (15 Knochenrichtungen + Becken)
MAX_FPS = 60            # mehr Bilder pro Sekunde werden ausgedünnt (wie bei den anderen Clips)

# ---------------------------------------------------------------------------------------------------------------
# Skelett des Körpermodells (SMPL / SMPL-X, die ersten 22 Gelenke sind bei beiden gleich)
# ---------------------------------------------------------------------------------------------------------------
SMPL_NAMES = ["pelvis", "left_hip", "right_hip", "spine1", "left_knee", "right_knee", "spine2", "left_ankle",
              "right_ankle", "spine3", "left_foot", "right_foot", "neck", "left_collar", "right_collar", "head",
              "left_shoulder", "right_shoulder", "left_elbow", "right_elbow", "left_wrist", "right_wrist"]
SMPL_PARENTS = [-1, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 9, 9, 12, 13, 14, 16, 17, 18, 19]

# Gelenke des neutralen SMPL-Körpers in der Grundhaltung (T-Pose), Meter, y oben, Blick +z, linke Seite +x.
# Näherung (1–2 cm); es zählen nur die Richtungen der Knochen.
SMPL_REST = np.array([
    [-0.0018, -0.2233, 0.0282], [0.0695, -0.3141, 0.0239], [-0.0677, -0.3143, 0.0216], [-0.0025, -0.1033, -0.0268],
    [0.1040, -0.6984, 0.0317], [-0.1067, -0.6942, 0.0279], [0.0027, 0.0313, -0.0255], [0.0884, -1.0866, -0.0157],
    [-0.0921, -1.0858, -0.0191], [0.0027, 0.0855, 0.0030], [0.1186, -1.1441, 0.1049], [-0.1181, -1.1440, 0.1062],
    [-0.0001, 0.2945, -0.0257], [0.0753, 0.1968, -0.0093], [-0.0792, 0.1940, -0.0108], [0.0050, 0.3609, 0.0275],
    [0.1730, 0.2303, -0.0189], [-0.1732, 0.2266, -0.0221], [0.4332, 0.2179, -0.0380], [-0.4336, 0.2163, -0.0402],
    [0.6853, 0.2230, -0.0390], [-0.6866, 0.2199, -0.0412]])

# Gelenke im Projekt (wie mocap_clips.py / karate_clips.py) → Quelle je nach Anordnung
PROJECT = ["Hips", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot", "LeftToeBase",
           "RightToeBase", "LeftArm", "RightArm", "LeftForeArm", "RightForeArm", "LeftHand", "RightHand", "Spine",
           "Neck", "Head"]
LAYOUTS = {
    # Körpermodell: Spine = Mitte des Rumpfs (spine2), wie T10/Brustbein bei den Karate-Daten
    "smpl": {"Hips": 0, "LeftUpLeg": 1, "RightUpLeg": 2, "LeftLeg": 4, "RightLeg": 5, "LeftFoot": 7, "RightFoot": 8,
             "LeftToeBase": 10, "RightToeBase": 11, "LeftArm": 16, "RightArm": 17, "LeftForeArm": 18,
             "RightForeArm": 19, "LeftHand": 20, "RightHand": 21, "Spine": 6, "Neck": 12, "Head": 15},
    # COCO-17 (viele 2D/3D-Schätzer): keine Wirbelsäule, keine Zehen → werden ergänzt
    "coco17": {"LeftUpLeg": 11, "RightUpLeg": 12, "LeftLeg": 13, "RightLeg": 14, "LeftFoot": 15, "RightFoot": 16,
               "LeftArm": 5, "RightArm": 6, "LeftForeArm": 7, "RightForeArm": 8, "LeftHand": 9, "RightHand": 10,
               "Head": (3, 4)},
    # Human3.6M-17: Becken, Wirbelsäule, Brustkorb vorhanden, keine Zehen
    "h36m17": {"Hips": 0, "RightUpLeg": 1, "RightLeg": 2, "RightFoot": 3, "LeftUpLeg": 4, "LeftLeg": 5, "LeftFoot": 6,
               "Spine": 7, "Neck": 8, "Head": 10, "LeftArm": 11, "LeftForeArm": 12, "LeftHand": 13,
               "RightArm": 14, "RightForeArm": 15, "RightHand": 16},
}


def unit(v):
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, 1e-9)


def rodrigues(aa):
    """Drehvektoren (N, 3) → Drehmatrizen (N, 3, 3)."""
    aa = np.asarray(aa, dtype=float).reshape(-1, 3)
    th = np.linalg.norm(aa, axis=1)
    k = aa / np.maximum(th, 1e-12)[:, None]
    K = np.zeros((len(aa), 3, 3))
    K[:, 0, 1], K[:, 0, 2], K[:, 1, 2] = -k[:, 2], k[:, 1], -k[:, 0]
    K[:, 1, 0], K[:, 2, 0], K[:, 2, 1] = k[:, 2], -k[:, 1], k[:, 0]
    s, c = np.sin(th)[:, None, None], np.cos(th)[:, None, None]
    return np.eye(3)[None] + s * K + (1.0 - c) * (K @ K)


def rest_joints(model_path, betas):
    """Gelenke in der Grundhaltung: aus der Körpermodell-Datei (genau) oder das eingebaute Standard-Skelett."""
    if not model_path:
        return SMPL_REST.copy()
    m = np.load(model_path, allow_pickle=True)
    v = np.asarray(m["v_template"], dtype=float)
    if betas is not None and "shapedirs" in m:
        sd = np.asarray(m["shapedirs"], dtype=float)
        b = np.asarray(betas, dtype=float).reshape(-1)[: sd.shape[2]]
        v = v + sd[:, :, : len(b)] @ b
    Jr = m["J_regressor"]
    Jr = Jr.toarray() if hasattr(Jr, "toarray") else np.asarray(Jr, dtype=float)
    return (Jr @ v)[: len(SMPL_NAMES)]


def forward_kinematics(global_orient, body_pose, transl, rest):
    """Körpermodell-Parameter → Gelenkpositionen (Bilder, 22, 3)."""
    go = np.asarray(global_orient, dtype=float).reshape(-1, 3)
    n = len(go)
    bp = np.asarray(body_pose, dtype=float).reshape(n, -1)
    if bp.shape[1] < 63:
        raise SystemExit(f"body_pose hat nur {bp.shape[1]} Werte pro Bild, gebraucht werden mindestens 63 (21 Gelenke).")
    tr = np.zeros((n, 3)) if transl is None else np.asarray(transl, dtype=float).reshape(n, 3)
    rots = [rodrigues(go)] + [rodrigues(bp[:, 3 * (j - 1): 3 * j]) for j in range(1, len(SMPL_NAMES))]
    GR, Gt = [None] * len(SMPL_NAMES), [None] * len(SMPL_NAMES)
    GR[0], Gt[0] = rots[0], rest[0][None] + tr
    for j in range(1, len(SMPL_NAMES)):
        p = SMPL_PARENTS[j]
        GR[j] = GR[p] @ rots[j]
        Gt[j] = Gt[p] + np.einsum("nij,j->ni", GR[p], rest[j] - rest[p])
    return np.stack(Gt, axis=1)


# ---------------------------------------------------------------------------------------------------------------
# Eingaben lesen
# ---------------------------------------------------------------------------------------------------------------
def _np(x):
    if hasattr(x, "detach"):
        x = x.detach().cpu().numpy()
    return np.asarray(x)


def _person_from_smpl(d, model_path):
    """Dict mit Körpermodell-Parametern → Gelenkpositionen (Bilder, 22, 3) und Bildrate (falls bekannt)."""
    fps = float(_np(d["mocap_framerate"])) if "mocap_framerate" in d else None
    if "global_orient" in d and "body_pose" in d:
        go, bp = _np(d["global_orient"]), _np(d["body_pose"])
    elif "poses" in d:                                    # AMASS: poses = Becken (3) + Körper (63) + Hände …
        poses = _np(d["poses"]).reshape(len(_np(d["poses"])), -1)
        go, bp = poses[:, :3], poses[:, 3:66]
    elif "pose_world" in d or "pose" in d:                # WHAM
        poses = _np(d["pose_world"] if "pose_world" in d else d["pose"]).reshape(-1, 72)
        go, bp = poses[:, :3], poses[:, 3:66]
    else:
        raise KeyError("keine Körpermodell-Parameter")
    tr = None
    for k in ("transl", "trans_world", "trans"):
        if k in d:
            tr = _np(d[k])
            break
    betas = _np(d["betas"]) if "betas" in d else None
    if betas is not None and betas.ndim > 1:
        betas = betas.mean(axis=0)
    rest = rest_joints(model_path, betas)
    return forward_kinematics(go, bp, tr, rest), fps


def _joints_array(d):
    for k in ("joints", "joints3d", "joints_3d", "keypoints3d", "keypoints_3d", "poses3d", "pose3d"):
        if k in d:
            return _np(d[k]).astype(float)
    return None


def load_people(path, model_path):
    """Liest die Datei. Rückgabe: {Personen-ID: (Gelenke (Bilder, J, 3), Anordnung oder None)}, Bildrate oder None."""
    ext = os.path.splitext(path)[1].lower()
    if ext == ".pt":
        try:
            import torch
        except ImportError:
            raise SystemExit("Für .pt-Dateien (GVHMR) braucht es torch. Einfacher: in Colab in .npz umwandeln "
                             "(siehe Kopf dieses Skripts).")
        res = torch.load(path, map_location="cpu", weights_only=False)
        d = res.get("smpl_params_global", res)
        J, fps = _person_from_smpl(d, model_path)
        return {"0": (J, "smpl")}, fps
    if ext == ".pkl":
        try:
            import joblib
            data = joblib.load(path)
        except ImportError:
            import pickle
            with open(path, "rb") as fh:
                data = pickle.load(fh)
        if isinstance(data, dict) and any(k in data for k in ("pose_world", "pose", "global_orient", "poses")):
            data = {"0": data}
        people = {}
        for pid, d in data.items():
            J, _ = _person_from_smpl(d, model_path)
            people[str(pid)] = (J, "smpl")
        return people, None
    if ext == ".json":
        with open(path, encoding="utf-8") as fh:
            d = json.load(fh)
    elif ext in (".npz", ".npy"):
        d = np.load(path, allow_pickle=True)
        if ext == ".npy":
            d = {"joints": d}
        else:
            d = {k: d[k] for k in d.files}
    else:
        raise SystemExit(f"Unbekanntes Format: {ext} (erwartet .pt, .pkl, .npz, .npy, .json)")
    arr = _joints_array(d)
    if arr is not None:
        if arr.ndim == 3:
            return {"0": (arr, None)}, (float(_np(d["fps"])) if "fps" in d else None)
        if arr.ndim == 4:                                  # (Bilder, Personen, Gelenke, 3)
            return {str(p): (arr[:, p], None) for p in range(arr.shape[1])}, None
        raise SystemExit(f"Gelenke haben die Form {arr.shape}, erwartet (Bilder, Gelenke, 3).")
    try:
        J, fps = _person_from_smpl(d, model_path)
    except KeyError:
        raise SystemExit(f"In {os.path.basename(path)} weder Körpermodell-Parameter noch Gelenke gefunden. "
                         f"Schlüssel: {', '.join(d.keys())}")
    return {"0": (J, "smpl")}, fps


def guess_layout(n_joints):
    if n_joints >= 22:
        return "smpl"
    if n_joints == 17:
        return "coco17"
    raise SystemExit(f"{n_joints} Gelenke: Anordnung unbekannt, bitte --gelenke smpl|coco17|h36m17 angeben.")


def to_project(J, layout):
    """Gelenke in der Anordnung der Quelle → Gelenke des Projekts. Fehlende Zehen werden später ergänzt."""
    L = LAYOUTS[layout]
    P = {}
    for name, idx in L.items():
        P[name] = J[:, list(idx)].mean(axis=1) if isinstance(idx, tuple) else J[:, idx].copy()
    if "Hips" not in P:
        P["Hips"] = (P["LeftUpLeg"] + P["RightUpLeg"]) / 2.0
    if "Neck" not in P:
        P["Neck"] = (P["LeftArm"] + P["RightArm"]) / 2.0
    if "Spine" not in P:
        P["Spine"] = (P["Hips"] + P["Neck"]) / 2.0
    return P


# ---------------------------------------------------------------------------------------------------------------
# Aufbereiten
# ---------------------------------------------------------------------------------------------------------------
AXES = {"x": [1, 0, 0], "-x": [-1, 0, 0], "y": [0, 1, 0], "-y": [0, -1, 0], "z": [0, 0, 1], "-z": [0, 0, -1]}


def find_up(P, forced):
    """Richtung "oben" der Aufnahme. Bei Ausgaben, die nach der Schwerkraft ausgerichtet sind (GVHMR global,
    WHAM world, AMASS), liegt sie auf einer Achse; bei Kamera-Koordinaten wird sie aus der Haltung geschätzt."""
    if forced != "auto":
        return np.array(AXES[forced], dtype=float), f"vorgegeben ({forced})"
    trunk = unit(np.median(unit(P["Neck"] - P["Hips"]), axis=0))
    best = max(AXES, key=lambda a: trunk @ np.array(AXES[a]))
    if trunk @ np.array(AXES[best]) > 0.8:
        return np.array(AXES[best], dtype=float), f"Achse {best}"
    return trunk, "aus der Haltung geschätzt (Kamera-Koordinaten?)"


def to_y_up(P, up):
    """Dreht alles so, dass y oben ist (rechtshändig, Drehung ohne Spiegelung)."""
    a = np.array([1.0, 0.0, 0.0]) if abs(up[0]) < 0.9 else np.array([0.0, 0.0, 1.0])
    e1 = unit(a - (a @ up) * up)
    e3 = np.cross(e1, up)
    W = np.stack([e1, up, e3])
    if np.linalg.det(W) < 0:
        W[2] = -W[2]
    return {n: v @ W.T for n, v in P.items()}


def smooth(x, n):
    """Gleitender Mittelwert über n Bilder (gegen das Zittern geschätzter Bewegungen)."""
    if n <= 1:
        return x
    k = np.ones(n) / n
    pad = [(n // 2, n - 1 - n // 2)] + [(0, 0)] * (x.ndim - 1)
    xp = np.pad(x, pad, mode="edge")
    return np.apply_along_axis(lambda c: np.convolve(c, k, mode="valid"), 0, xp)


def add_toes(P):
    """Quellen ohne Zehen (COCO, H36M): Fuss zeigt waagrecht nach vorne, leicht nach unten."""
    if "LeftToeBase" in P and "RightToeBase" in P:
        return False
    right = P["RightUpLeg"] - P["LeftUpLeg"]
    right[:, 1] = 0.0
    fwd = unit(np.cross(np.array([0.0, 1.0, 0.0]), unit(right)))
    shank = np.median(np.linalg.norm(P["LeftFoot"] - P["LeftLeg"], axis=1))
    for side in ("Left", "Right"):
        P[side + "ToeBase"] = P[side + "Foot"] + 0.35 * shank * fwd - np.array([0.0, 0.08 * shank, 0.0])
    return True


def find_events(P, end, kind, fps):
    """Schläge bzw. Tritte finden (wie karate_clips.py). Rückgabe: Liste (Beginn, Treffer, Ende) in Bildern."""
    hips, e = P["Hips"], P[end]
    floor = np.percentile(np.minimum(P["LeftToeBase"][:, 1], P["RightToeBase"][:, 1]), 2)
    if kind == "tritt":
        metric = e[:, 1] - floor                                              # Höhe des Fusses
    else:
        metric = np.linalg.norm(e[:, [0, 2]] - hips[:, [0, 2]], axis=1)       # Abstand Hand–Becken waagrecht
    rest, peak = np.percentile(metric, 10), metric.max()
    if peak - rest < 1e-6:
        return []
    up = metric > rest + 0.5 * (peak - rest)
    speed = np.linalg.norm(np.gradient(e, axis=0), axis=1) * fps
    n, out, i = len(metric), [], 0
    max_frames = int(0.8 * fps)
    while i < n:
        if not up[i]:
            i += 1
            continue
        j = i
        while j < n and up[j]:
            j += 1
        horiz = np.linalg.norm(e[i:j, [0, 2]] - hips[i:j, [0, 2]], axis=1)
        pk = i + int(np.argmax(horiz))
        vmax = speed[i:pk + 1].max()
        lo = rest + 0.1 * (peak - rest)
        on = i
        while on > 0 and pk - on < max_frames and (metric[on] > lo or speed[on] > 0.15 * vmax):
            on -= 1
        back_lo = rest + (0.3 if kind == "schlag" else 0.1) * (peak - rest)
        off = j
        while off < n - 1 and off - pk < max_frames and (metric[off] > back_lo or speed[off] > 0.15 * vmax):
            off += 1
        out.append((on, pk, off, float(metric[pk])))
        i = j
    return out


def mirror(B):
    """Links und rechts tauschen (z. B. Rechtsausleger oder Tritt mit dem anderen Bein)."""
    M = {}
    for n, v in B.items():
        m = n.replace("Left", "#").replace("Right", "Left").replace("#", "Right")
        M[m] = v * np.array([-1.0, 1.0, 1.0])
    return M


def frame_vector(B, i, hip_h, leg):
    """48 Zahlen pro Bild, Reihenfolge wie mocap_clips.py (B = Gelenke in Körper-Koordinaten, Becken bei Beginn = 0)."""
    g = lambda n: B[n][i]
    bones = [g("RightUpLeg") - g("LeftUpLeg"), g("Spine") - g("Hips"),
             g("RightArm") - g("LeftArm"), g("Neck") - g("Spine"), g("Head") - g("Neck"),
             g("LeftForeArm") - g("LeftArm"), g("LeftHand") - g("LeftForeArm"),
             g("RightForeArm") - g("RightArm"), g("RightHand") - g("RightForeArm"),
             g("LeftLeg") - g("LeftUpLeg"), g("LeftFoot") - g("LeftLeg"), g("LeftToeBase") - g("LeftFoot"),
             g("RightLeg") - g("RightUpLeg"), g("RightFoot") - g("RightLeg"), g("RightToeBase") - g("RightFoot")]
    vec = []
    for b in bones:
        vec.extend(unit(b).tolist())
    h = g("Hips")
    vec.extend([h[0] / leg, h[1] / hip_h, h[2] / leg])   # seitlich, Höhe relativ zum Stand, vorwärts
    return vec


def quality(B, a, b, fps):
    """Warnungen bei unsauberen Schätzungen: springende Knochen, schwankende Knochenlängen."""
    warn = []
    pairs = {"Unterarm rechts": ("RightForeArm", "RightHand"), "Unterarm links": ("LeftForeArm", "LeftHand"),
             "Unterschenkel rechts": ("RightLeg", "RightFoot"), "Unterschenkel links": ("LeftLeg", "LeftFoot"),
             "Oberschenkel rechts": ("RightUpLeg", "RightLeg"), "Oberschenkel links": ("LeftUpLeg", "LeftLeg")}
    for label, (p, c) in pairs.items():
        v = B[c][a:b + 1] - B[p][a:b + 1]
        ln = np.linalg.norm(v, axis=1)
        if ln.mean() > 0 and ln.std() / ln.mean() > 0.10:
            warn.append(f"{label}: Länge schwankt um {100 * ln.std() / ln.mean():.0f} % (Schätzung unsicher)")
        d = unit(v)
        ang = np.degrees(np.arccos(np.clip((d[1:] * d[:-1]).sum(axis=1), -1, 1)))
        if len(ang) and ang.max() > 3600.0 / fps:      # mehr als 60° pro 1/60 s
            k = int(np.argmax(ang)) + a
            warn.append(f"{label}: Sprung um {ang.max():.0f}° bei Bild {k} (Verdeckung? Personen vertauscht?)")
    return warn


# ---------------------------------------------------------------------------------------------------------------
# Namen prüfen (Techniken und Stile aus dem C#-Code, damit Unity den Clip auch findet)
# ---------------------------------------------------------------------------------------------------------------
def technique_table():
    """{Technik-Name: {"Duration": s, "Accuracy": p}} aus TechniqueLibrary.cs."""
    path = os.path.join(SCRIPTS, "TechniqueLibrary.cs")
    with open(path, encoding="utf-8") as fh:
        src = fh.read()
    table = {}
    for block in re.split(r"new\s+Technique\b", src)[1:]:
        block = block.split("});", 1)[0]
        m = re.search(r'Name\s*=\s*"([^"]+)"', block)
        if not m:
            continue
        row = {}
        for key in ("Duration", "Accuracy"):
            mm = re.search(key + r"\s*=\s*([0-9.]+)f?", block)
            if mm:
                row[key] = float(mm.group(1))
        table.setdefault(m.group(1), row)
    return table


def style_names():
    with open(os.path.join(SCRIPTS, "Enums.cs"), encoding="utf-8") as fh:
        src = fh.read()
    body = src.split("public enum Style", 1)[1].split("}", 1)[0]
    return re.findall(r"^\s*(\w+)\s*=", body, flags=re.M)


def check_name(name):
    techs, styles = technique_table(), style_names()
    m = re.fullmatch(r"Video_([A-Za-z0-9]+)(?:_([A-Za-z0-9]+))?", name)
    if not m:
        raise SystemExit("Name muss so aussehen: Video_<Technik> oder Video_<Technik>_<Stil>, "
                         "z. B. Video_SeoiNage_Judo")
    tech, style = m.group(1), m.group(2)
    if tech not in techs:
        raise SystemExit(f"Technik '{tech}' gibt es nicht in TechniqueLibrary.cs. Mögliche: "
                         + ", ".join(t for t in techs if t != "None"))
    if style and style not in styles:
        raise SystemExit(f"Stil '{style}' gibt es nicht. Mögliche: " + ", ".join(styles))
    return tech, style


# ---------------------------------------------------------------------------------------------------------------
# Datei clips_wettkampf.json
# ---------------------------------------------------------------------------------------------------------------
def read_out():
    if not os.path.exists(OUT):
        return {"perFrame": PER_FRAME, "clips": []}
    with open(OUT, encoding="utf-8") as fh:
        data = json.load(fh)
    if data.get("perFrame") != PER_FRAME:
        raise SystemExit(f"{OUT} hat ein anderes Format")
    return data


def write_out(data):
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8") as fh:
        json.dump(data, fh, ensure_ascii=False, separators=(",", ":"))


def build(args):
    tech, style = check_name(args.name)
    people, file_fps = load_people(args.eingabe, args.koerpermodell)
    fps_video = args.fps or file_fps
    if not fps_video:
        raise SystemExit("Bildrate unbekannt: bitte --fps angeben (Bilder pro Sekunde des Videos, z. B. 25, 30, 50).")
    fps = fps_video * args.zeitlupe                       # echte Zeit: Zeitlupe × 4 → 4-mal so viele Bilder pro Sekunde

    pid = args.person if args.person is not None else max(people, key=lambda k: len(people[k][0]))
    if pid not in people:
        raise SystemExit(f"Person {pid} nicht gefunden. Vorhanden: {', '.join(people)}")
    J, layout = people[pid]
    layout = args.gelenke or layout or guess_layout(J.shape[1])
    P = to_project(J, layout)

    up, how = find_up(P, args.oben)
    P = to_y_up(P, up)
    opp = None
    if args.gegner is not None:
        if args.gegner not in people:
            raise SystemExit(f"Gegner {args.gegner} nicht gefunden. Vorhanden: {', '.join(people)}")
        Jg, lg = people[args.gegner]
        opp = to_y_up(to_project(Jg, args.gelenke or lg or guess_layout(Jg.shape[1])), up)["Hips"]
    win = args.glaetten if args.glaetten is not None else 3
    P = {n: smooth(v, win) for n, v in P.items()}
    synthetic_toes = add_toes(P)

    n = len(P["Hips"])
    side = "Right" if args.seite == "rechts" else "Left"
    end = side + ("Hand" if args.art == "schlag" else "Foot")
    if args.beginn is not None and args.treffer is not None and args.ende is not None:
        on, pk, off = args.beginn, args.treffer, args.ende
        found = None
    elif args.art in ("schlag", "tritt"):
        evs = find_events(P, end, args.art, fps)
        if args.treffer is not None:
            evs = [e for e in evs if e[0] <= args.treffer <= e[2]] or evs
        if not evs:
            raise SystemExit("Keine Bewegung gefunden. Bitte --beginn, --treffer und --ende von Hand angeben "
                             "(Bildnummern im Ausschnitt).")
        evs.sort(key=lambda e: -e[3])                     # grösste Bewegung zuerst
        on, pk, off, _ = evs[min(args.nummer, len(evs) - 1)]
        if args.beginn is not None:
            on = args.beginn
        if args.treffer is not None:
            pk = args.treffer
        if args.ende is not None:
            off = args.ende
        found = len(evs)
    else:
        raise SystemExit("Bei --art wurf/andere bitte --beginn, --treffer und --ende angeben "
                         "(Bildnummern im Ausschnitt; 'Treffer' = Moment, in dem der Wurf bzw. die Technik wirkt).")
    if not (0 <= on < pk < off < n):
        raise SystemExit(f"Bilder ungültig: Beginn {on}, Treffer {pk}, Ende {off} (Ausschnitt hat {n} Bilder).")

    # Körper-Koordinaten: x rechts, y oben, z zum Ziel (wie bei den anderen Clips)
    U = np.array([0.0, 1.0, 0.0])
    if opp is not None:
        tgt = opp[on] - P["Hips"][on]
        ziel = "Richtung Gegner"
    elif args.art in ("schlag", "tritt"):
        tgt = P[end][pk] - P[end][on]                     # Weg von Hand bzw. Fuss bis zum Treffer (wie mocap_clips.py)
        ziel = "Richtung der Technik"
    else:
        right = P["RightUpLeg"][on] - P["LeftUpLeg"][on]
        tgt = np.cross(U, unit(np.array([right[0], 0.0, right[2]])))
        ziel = "Blickrichtung bei Beginn"
    F0 = unit(np.array([tgt[0], 0.0, tgt[2]]))
    R0 = np.cross(F0, U)
    if R0 @ (P["RightUpLeg"][on] - P["LeftUpLeg"][on]) < 0:   # "rechts" = anatomisch rechte Seite
        R0 = -R0
    floor = np.percentile(np.minimum(P["LeftToeBase"][:, 1], P["RightToeBase"][:, 1]), 2)
    hip0 = P["Hips"][on].copy()
    B = {nm: np.stack([(v - hip0) @ R0, v[:, 1] - floor, (v - hip0) @ F0], axis=1) for nm, v in P.items()}
    if args.spiegeln:
        B = mirror(B)
    hip_h = float(np.median(B["Hips"][:, 1]))
    leg = float(np.median(np.linalg.norm(B["LeftUpLeg"] - B["LeftLeg"], axis=1)
                          + np.linalg.norm(B["LeftLeg"] - B["LeftFoot"], axis=1)))

    a = max(0, on - int(round(0.08 * fps)))
    b = min(n - 1, off + int(round(0.1 * fps)))
    step = max(1, int(round(fps / MAX_FPS)))
    frames = []
    for i in range(a, b + 1, step):
        frames.extend(frame_vector(B, i, hip_h, leg))
    fr = lambda i: round((i - a) / step, 2)
    desc = f"{args.beschreibung}, " if args.beschreibung else ""
    clip = {"name": args.name, "source": f"Wettkampfvideo (nur lokal): {desc}{args.quelle}",
            "fps": round(fps / step, 3), "onset": fr(on), "impact": fr(pk), "end": fr(off),
            "frames": [round(x, 4) for x in frames]}

    info = {"tech": tech, "style": style, "to_hit": (pk - on) / fps, "back": (off - pk) / fps, "found": found,
            "up": how, "ziel": ziel, "layout": layout, "person": pid, "frames": len(frames) // PER_FRAME,
            "toes": synthetic_toes, "warn": quality(B, a, b, fps)}
    return clip, info


def main():
    ap = argparse.ArgumentParser(description="Bewegung aus einem Wettkampfvideo → Resources/Mocap/clips_wettkampf.json "
                                             "(nur lokal, nicht im Repo)")
    ap.add_argument("eingabe", nargs="?", help="Ausgabe von GVHMR (.pt/.npz), WHAM (.pkl) oder 3D-Gelenke (.npz/.json)")
    ap.add_argument("--name", help="Video_<Technik> oder Video_<Technik>_<Stil>, z. B. Video_SeoiNage_Judo")
    ap.add_argument("--quelle", help="woher das Video stammt (Turnier, Kampf, Zeitpunkt, Kanal) – Pflicht")
    ap.add_argument("--beschreibung", default="", help="kurze Beschreibung, z. B. 'Seoi-Nage rechts'")
    ap.add_argument("--art", choices=["schlag", "tritt", "wurf", "andere"], default="schlag")
    ap.add_argument("--seite", choices=["rechts", "links"], default="rechts",
                    help="mit welcher Hand / welchem Bein im Video (vor dem Spiegeln)")
    ap.add_argument("--fps", type=float, help="Bilder pro Sekunde des Videos")
    ap.add_argument("--zeitlupe", type=float, default=1.0, help="Zeitlupen-Faktor (z. B. 4 bei 4-facher Zeitlupe)")
    ap.add_argument("--beginn", type=int, help="Bildnummer: Beginn der Technik")
    ap.add_argument("--treffer", type=int, help="Bildnummer: Treffer bzw. Moment, in dem die Technik wirkt")
    ap.add_argument("--ende", type=int, help="Bildnummer: zurück in der Ausgangslage")
    ap.add_argument("--nummer", type=int, default=0, help="welche gefundene Bewegung (0 = die grösste)")
    ap.add_argument("--person", help="welche Person (bei WHAM: Spur-ID; sonst 0, 1, …)")
    ap.add_argument("--gegner", help="Person, zu der die Technik zielt (z-Richtung), sinnvoll bei Würfen")
    ap.add_argument("--gelenke", choices=list(LAYOUTS), help="Anordnung bei reinen Gelenk-Dateien")
    ap.add_argument("--oben", choices=["auto"] + list(AXES), default="auto", help="Achse 'oben' der Eingabe")
    ap.add_argument("--glaetten", type=int, help="gleitender Mittelwert über so viele Bilder (Standard 3, 1 = aus)")
    ap.add_argument("--spiegeln", action="store_true", help="links und rechts tauschen")
    ap.add_argument("--koerpermodell", help="optional: SMPL-/SMPL-X-Datei (.npz) für genaue Proportionen")
    ap.add_argument("--liste", action="store_true", help="vorhandene Wettkampf-Clips anzeigen")
    ap.add_argument("--loeschen", metavar="NAME", help="Clip aus clips_wettkampf.json entfernen")
    args = ap.parse_args()

    if args.liste:
        data = read_out()
        if not data["clips"]:
            print("Noch keine Wettkampf-Clips.", OUT)
        for c in data["clips"]:
            nfr = len(c["frames"]) // PER_FRAME
            to_hit = (c["impact"] - c["onset"]) / c["fps"]
            print(f"{c['name']:34s} {nfr:3d} Bilder, bis Treffer {to_hit:.2f} s  {c['source']}")
        return
    if args.loeschen:
        data = read_out()
        before = len(data["clips"])
        data["clips"] = [c for c in data["clips"] if c["name"] != args.loeschen]
        write_out(data)
        print("entfernt" if len(data["clips"]) < before else "nicht gefunden", args.loeschen)
        return
    if not args.eingabe or not args.name or not args.quelle:
        ap.error("eingabe, --name und --quelle sind nötig (oder --liste / --loeschen)")

    clip, info = build(args)
    data = read_out()
    data["clips"] = [c for c in data["clips"] if c["name"] != clip["name"]] + [clip]
    write_out(data)

    print(f"{clip['name']}: {info['frames']} Bilder, bis Treffer {info['to_hit']:.3f} s, zurück {info['back']:.3f} s")
    print(f"  Technik {info['tech']}" + (f", nur für Stil {info['style']}" if info["style"] else ", für alle Stile"))
    print(f"  Person {info['person']}, Gelenke {info['layout']}, oben: {info['up']}, z-Richtung: {info['ziel']}"
          + (f", {info['found']} Bewegung(en) gefunden" if info["found"] else ""))
    if info["toes"]:
        print("  Hinweis: Die Quelle hat keine Zehen; die Füsse zeigen waagrecht nach vorne.")
    for w in info["warn"]:
        print("  Warnung:", w)
    print("geschrieben:", os.path.relpath(OUT, ROOT), f"({len(data['clips'])} Clips, nur lokal)")


if __name__ == "__main__":
    main()

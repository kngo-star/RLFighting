"""Prüft, ob die Python-Version dasselbe Modell hat wie Unity (C#).

Liest Techniken, Stil-Tabellen, Stärken pro Stil und Realismus-Konstanten direkt aus
Assets/SelfDefenseRL/Scripts/TechniqueLibrary.cs und vergleicht sie Feld für Feld mit selfdefense/techniques.py.
Braucht nur Python (kein Unity, kein Mono).

Aufruf (im Ordner python):  python abgleich_csharp.py
Ausgabe: jede Abweichung einzeln, am Schluss "alles gleich" oder die Anzahl Abweichungen (Exit-Code 1).
"""
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from selfdefense import techniques as T  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
CS = os.path.join(ROOT, "Assets", "SelfDefenseRL", "Scripts", "TechniqueLibrary.cs")

# Standardwerte der C#-Klasse Technique
CS_DEFAULTS = {"MaxRange": 1.2, "MinRange": 0.0, "Duration": 0.4, "Accuracy": 1.0, "Damage": 0.0, "MassScaling": 0.0,
               "StunFactor": 0.0, "GripBreak": 0.0, "StrengthScaling": 0.0, "Balance": 0.0, "Push": 0.0, "Exposure": 0.0,
               "StaminaCost": 0.05, "IsGuard": False, "IsStandUp": False, "RemovesMount": False, "TurnsOffWall": False,
               "Target": "Body", "Region": "Upper", "IsDirty": False, "SelfDamage": 0.0, "Contexts": "None"}
PY_NAME = {"MaxRange": "max_range", "MinRange": "min_range", "Duration": "duration", "Accuracy": "accuracy",
           "Damage": "damage", "MassScaling": "mass_scaling", "StunFactor": "stun_factor", "GripBreak": "grip_break",
           "StrengthScaling": "strength_scaling", "Balance": "balance", "Push": "push", "Exposure": "exposure",
           "StaminaCost": "stamina_cost", "IsGuard": "is_guard", "IsStandUp": "is_stand_up",
           "RemovesMount": "removes_mount", "TurnsOffWall": "turns_off_wall", "Target": "target", "Region": "region",
           "IsDirty": "is_dirty", "SelfDamage": "self_damage", "Contexts": "contexts"}
CONTEXT_BITS = {"None": 0, "StandingFree": 1, "Wrist": 2, "FrontPin": 4, "BearHug": 8, "Choke": 16, "GroundMount": 32,
                "GroundFree": 64}
CONTEXT_BITS["AllStandingHeld"] = 2 | 4 | 8 | 16
CONTEXT_BITS["AllStanding"] = 1 | CONTEXT_BITS["AllStandingHeld"]
CONTEXT_BITS["All"] = CONTEXT_BITS["AllStanding"] | 32 | 64

problems = []


def report(msg):
    problems.append(msg)
    print("  ✗", msg)


def num(s):
    s = s.strip().rstrip("fF")
    if "/" in s:                                     # z. B. 3722f / 2381f
        a, b = s.split("/")
        return float(a.strip().rstrip("fF")) / float(b.strip().rstrip("fF"))
    return float(s)


def close(a, b):
    return abs(float(a) - float(b)) < 1e-6


def block(src, start_pattern):
    """Text vom Muster bis zur passenden schliessenden Klammer."""
    m = re.search(start_pattern, src)
    if not m:
        raise SystemExit(f"Nicht gefunden in TechniqueLibrary.cs: {start_pattern}")
    i = src.index("{", m.end() - 1) if src[m.end() - 1] != "{" else m.end() - 1
    depth = 0
    for j in range(i, len(src)):
        if src[j] == "{":
            depth += 1
        elif src[j] == "}":
            depth -= 1
            if depth == 0:
                return src[i + 1:j]
    raise SystemExit("Klammern unvollständig")


def strip_comments(s):
    s = re.sub(r"/\*.*?\*/", "", s, flags=re.S)
    return re.sub(r"//[^\n]*", "", s)


def parse_techniques(src):
    out = []
    for m in re.finditer(r"new\s+Technique\s*\{", src):
        body = block(src[m.start():], r"new\s+Technique\s*\{")
        body = strip_comments(body)
        name = re.search(r'Name\s*=\s*"([^"]+)"', body).group(1)
        body = re.sub(r'(Name|Description)\s*=\s*"(?:[^"\\]|\\.)*"\s*,?', "", body)
        fields = dict(CS_DEFAULTS)
        for part in body.split(","):
            if "=" not in part:
                continue
            k, v = (x.strip() for x in part.split("=", 1))
            if k not in CS_DEFAULTS:
                report(f"{name}: unbekanntes Feld {k} im C#-Code")
                continue
            if k == "Contexts":
                bits = 0
                for c in v.split("|"):
                    bits |= CONTEXT_BITS[c.strip().replace("Context.", "")]
                fields[k] = bits
            elif k in ("Target", "Region"):
                fields[k] = v.split(".")[-1]
            elif v in ("true", "false"):
                fields[k] = v == "true"
            else:
                fields[k] = num(v)
        if isinstance(fields["Contexts"], str):
            fields["Contexts"] = CONTEXT_BITS[fields["Contexts"]]
        out.append((name, fields))
    return out


def string_lists(text):
    """{ Style.X, new[] { "a", "b" } } → {X: [a, b]}"""
    res = {}
    for m in re.finditer(r"\{\s*Style\.(\w+)\s*,\s*new\[\]\s*\{([^}]*)\}\s*\}", strip_comments(text)):
        res[m.group(1)] = re.findall(r'"([^"]+)"', m.group(2))
    return res


def main():
    src = open(CS, encoding="utf-8").read()

    print("Techniken (Reihenfolge und alle Kennzahlen)")
    cs_techs = parse_techniques(src)
    py_names = [t.name for t in T.TECHNIQUES]
    if [n for n, _ in cs_techs] != py_names:
        report(f"Reihenfolge/Namen verschieden:\n     C#: {[n for n, _ in cs_techs]}\n     Py: {py_names}")
    py_by = {t.name: t for t in T.TECHNIQUES}
    for name, f in cs_techs:
        t = py_by.get(name)
        if t is None:
            report(f"{name} fehlt in Python")
            continue
        for k, v in f.items():
            pv = getattr(t, PY_NAME[k])
            if k == "Contexts":
                ok = int(pv) == v
            elif k == "Target":
                ok = T.Zone(pv).name == v
            elif k == "Region":
                ok = T.Region(pv).name == v
            elif isinstance(v, bool):
                ok = bool(pv) == v
            else:
                ok = close(pv, v)
            if not ok:
                report(f"{name}.{k}: C# {v}, Python {pv}")
    ext = [t.name for t in T.TECHNIQUES if t.is_extended]
    cc = int(re.search(r"ClassicCount = t\.Count", src) is not None)
    if cc and T.CLASSIC_COUNT != len(T.TECHNIQUES) - len(ext):
        report("CLASSIC_COUNT passt nicht zu is_extended")
    print(f"  {len(cs_techs)} Techniken verglichen ({T.CLASSIC_COUNT} ursprünglich, {len(ext)} erweitert)")

    print("Stil-Tabellen")
    universal = re.findall(r'"([^"]+)"', block(src, r"Universal\s*=\s*\{"))
    if universal != T.UNIVERSAL:
        report(f"Universal: C# {universal}, Python {T.UNIVERSAL}")
    for cs_name, py_table in (("StyleTable", T.STYLE_TABLE), ("StyleTableExtended", T.STYLE_TABLE_EXTENDED)):
        cs_table = string_lists(block(src, cs_name + r"\s*=\s*new[^{]*\{"))
        py = {s.name: v for s, v in py_table.items()}
        for s in sorted(set(cs_table) | set(py)):
            if cs_table.get(s) != py.get(s):
                report(f"{cs_name}[{s}]: C# {cs_table.get(s)}, Python {py.get(s)}")

    print("Stärken pro Stil (StyleSkills)")
    ss = strip_comments(block(src, r"public static class StyleSkills\s*\{"))
    for cs_k, py_v in (("AccuracyLogitPerLevel", T.ACCURACY_LOGIT_PER_LEVEL), ("EffectPerLevel", T.EFFECT_PER_LEVEL),
                       ("DefenseScale", T.DEFENSE_SCALE)):
        v = num(re.search(cs_k + r"\s*=\s*([0-9.]+f?)", ss).group(1))
        if not close(v, py_v):
            report(f"{cs_k}: C# {v}, Python {py_v}")
    classes = dict(re.findall(r'\{\s*"(\w+)"\s*,\s*TechniqueClass\.(\w+)\s*\}', ss))
    py_classes = {k: v.name for k, v in T.CLASS_BY_NAME.items()}
    for n in sorted(set(classes) | set(py_classes)):
        if classes.get(n) != py_classes.get(n):
            report(f"Klasse {n}: C# {classes.get(n)}, Python {py_classes.get(n)}")
    levels = {m.group(1): [int(x) for x in m.group(2).split(",")]
              for m in re.finditer(r"\{\s*Style\.(\w+)\s*,\s*new\[\]\s*\{\s*([0-9,\s]+)\}\s*\}", ss)}
    py_levels = {s.name: v for s, v in T.SKILL_LEVELS.items()}
    for s in sorted(set(levels) | set(py_levels)):
        if levels.get(s) != py_levels.get(s):
            report(f"Stufen {s}: C# {levels.get(s)}, Python {py_levels.get(s)}")
    defs = {m.group(1): [num(x) for x in m.group(2).split(",")]
            for m in re.finditer(r"\{\s*Style\.(\w+)\s*,\s*D\(([^)]*)\)\s*\}", ss)}
    for s in sorted(set(defs) | {s.name for s in T.DEFENSES}):
        d = T.DEFENSES.get(T.Style[s])
        pv = [d.strike, d.ground, d.takedown, d.grab] if d else None
        if s not in defs or pv is None or not all(close(a, b) for a, b in zip(defs[s], pv)):
            report(f"Verteidigung {s}: C# {defs.get(s)}, Python {pv}")

    print("Realismus (Realism)")
    rl = strip_comments(block(src, r"public static class Realism\s*\{"))
    force = {k: num(v) for k, v in re.findall(r'\{\s*"(\w+)"\s*,\s*([0-9.]+f?)\s*\}', block(rl, r"ForceRatio\s*=\s*new[^{]*\{"))}
    for n in sorted(set(force) | set(T.FORCE_RATIO)):
        if n not in force or n not in T.FORCE_RATIO or not close(force[n], T.FORCE_RATIO[n]):
            report(f"ForceRatio {n}: C# {force.get(n)}, Python {T.FORCE_RATIO.get(n)}")
    for cs_k, py_v in (("Simple", T.SIMPLE), ("Complex", T.COMPLEX)):
        s = set(re.findall(r'"(\w+)"', block(rl, cs_k + r"\s*=\s*new[^{]*\{")))
        if s != set(py_v):
            report(f"{cs_k}: nur C# {sorted(s - set(py_v))}, nur Python {sorted(set(py_v) - s)}")
    scalars = {
        "ForceSkillAtLevel2": T.FORCE_SKILL_AT_LEVEL2, "ExperiencePenaltyPerComplexity": T.EXPERIENCE_PENALTY_PER_COMPLEXITY,
        "StressBase": T.STRESS_BASE, "StressPerComplexity": T.STRESS_PER_COMPLEXITY, "DrunkShare": T.DRUNK_SHARE,
        "TrainedShare": T.TRAINED_SHARE, "CorridorChance": T.CORRIDOR_CHANCE, "CorridorHalfWidth": T.CORRIDOR_HALF_WIDTH,
        "ClothingChance": T.CLOTHING_CHANCE, "ClothingReleaseFactor": T.CLOTHING_RELEASE_FACTOR,
        "InjuryEffect": T.INJURY_EFFECT, "InjurySpeed": T.INJURY_SPEED,
    }
    for k, pv in scalars.items():
        m = re.search(r"\b" + k + r"\s*=\s*([0-9.]+f?(?:\s*/\s*[0-9.]+f?)?)", rl)
        if not m or not close(num(m.group(1)), pv):
            report(f"{k}: C# {m.group(1) if m else 'fehlt'}, Python {pv}")
    for k, pv in (("StressByExperience", T.STRESS_BY_EXPERIENCE), ("SkillScaleByExperience", T.SKILL_SCALE_BY_EXPERIENCE)):
        v = [num(x) for x in re.search(k + r"\s*=\s*\{([^}]*)\}", rl).group(1).split(",")]
        if not all(close(a, b) for a, b in zip(v, pv)) or len(v) != len(pv):
            report(f"{k}: C# {v}, Python {list(pv)}")
    for kind, cs_kind in (("Betrunken", "Betrunken"), ("Kampferfahren", "Kampferfahren")):
        m = re.search(r"AttackerKind\." + cs_kind + r":\s*return new AttackerProfile\s*\{([^}]*)\}", rl)
        vals = {k.strip(): num(v) for k, v in (p.split("=") for p in m.group(1).split(","))}
        p = T.ATTACKER_PROFILES[T.AttackerKind[kind]]
        py = {"Speed": p.speed, "HitBonus": p.hit_bonus, "Takedown": p.takedown, "Grab": p.grab,
              "BalanceLoss": p.balance_loss, "BalanceRecovery": p.balance_recovery, "Stun": p.stun}
        for k, v in vals.items():
            if not close(v, py[k]):
                report(f"Angreifer {kind}.{k}: C# {v}, Python {py[k]}")

    print()
    if problems:
        print(f"{len(problems)} Abweichung(en) zwischen C# und Python.")
        sys.exit(1)
    print("Alles gleich: Python und C# haben dieselben Techniken, Stil-Tabellen, Stärken und Realismus-Werte.")


if __name__ == "__main__":
    main()

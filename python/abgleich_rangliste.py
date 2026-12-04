"""Statistischer Abgleich Python ↔ C#: rechnet die Technik-Rangliste (TechniqueRanking.cs) in Python nach und
vergleicht jede Zahl mit docs/TECHNIKEN.md (dort von C# erzeugt).

Methode wie TechniqueRanking.cs: Die kleinere Person setzt in jeder Lage, in der es geht, nur diese eine Technik ein
und flieht sonst (weg vom Angreifer, an der Wand seitlich, am Boden aufstehen). Nutzen = Fluchtquote mit Technik
minus Fluchtquote nur Fliehen, in Prozentpunkten, gemittelt über die Szenarien, in denen die Technik eingesetzt wurde.

Python zieht andere Zufallszahlen als C#. Darum wird nicht auf Gleichheit geprüft, sondern ob die Unterschiede im
Rahmen des Zufalls liegen: |Python − C#| ≤ 3 Standardfehler gilt als gleich.

Aufruf (im Ordner python):  python abgleich_rangliste.py [Episoden pro Zelle, Standard 300]
"""
import math
import os
import re
import sys
from multiprocessing import Pool

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from selfdefense.simulation import CombatSimulation, default_strength_ratio, make_settings  # noqa: E402
from selfdefense.techniques import INDEX, TECHNIQUES, Grip, Move, Scenario, Style, allowed  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
REF = os.path.join(ROOT, "docs", "TECHNIKEN.md")
MASS = 1.5
DT = 0.02
STAND_UP = INDEX["StandUp"]
STYLE_DE = {"Untrainiert": "Untrained", "Boxen": "Boxing", "Kickboxen": "Kickboxing", "Muay Thai": "MuayThai",
            "Karate": "Karate", "Taekwondo": "Taekwondo", "BJJ": "BJJ", "Ju-Jutsu": "JuJutsu", "Judo": "Judo",
            "Ringen": "Wrestling", "Aikido": "Aikido", "Krav Maga": "KravMaga", "Wing Tsun": "WingTsun", "MMA": "MMA"}


def simulate(style, sc, tech, episodes, model):
    """Fluchtquote und Anzahl Einsätze der Politik "nur diese Technik, sonst fliehen" (tech = 0: nur fliehen)."""
    import random
    sim = CombatSimulation(1000 + 37 * int(sc) + 7919 * int(style), make_settings(model))
    rng = random.Random(17 + int(sc))
    strength = default_strength_ratio(MASS)
    wins = uses = 0
    for _ in range(episodes):
        sim.reset(sc, style, MASS, strength)
        side = Move.StrafeLeft if rng.random() < 0.5 else Move.StrafeRight
        while not sim.done:
            choice = 0
            if tech > 0 and sim.is_available(tech):
                choice = tech
            elif sim.def_grounded and sim.grip == Grip.None_ and sim.is_available(STAND_UP):
                choice = STAND_UP
            move = side if sim.space_behind() < 0.5 else Move.Away
            sim.apply_decision(move, choice)
            for _ in range(5):
                if sim.done:
                    break
                sim.tick(DT)
        wins += sim.success
        if tech > 0:
            uses += sim.uses[tech]
    return wins / episodes, uses


def run_style(args):
    style, episodes, model = args
    base = [simulate(style, sc, 0, episodes, model)[0] for sc in Scenario]
    rows = {}
    for i, t in enumerate(TECHNIQUES):
        if i == 0 or t.is_guard or t.is_stand_up or not allowed(t, style, False, True):
            continue
        gains = []
        for sc in Scenario:
            rate, u = simulate(style, sc, i, episodes, model)
            if u > 0:
                gains.append((100 * (rate - base[sc]), rate, base[sc]))
        if gains:
            rows[t.name] = gains
    return style, base, rows


def read_reference():
    """{Stil: {Technik: Nutzen}} aus docs/TECHNIKEN.md."""
    ref, cur = {}, None
    for line in open(REF, encoding="utf-8"):
        m = re.match(r"^## (.+?)\s*$", line)
        if m:
            cur = STYLE_DE.get(m.group(1))
            if cur:
                ref[cur] = {}
            continue
        if cur:
            m = re.match(r"^\|\s*\d+\s*\|.*\(`(\w+)`\)\s*\|\s*([+-]?[0-9.]+)\s*\|", line)
            if m:
                ref[cur][m.group(1)] = float(m.group(2))
    return ref


def main():
    episodes = int(sys.argv[1]) if len(sys.argv) > 1 else 300
    ref = read_reference()
    styles = [Style[s] for s in STYLE_DE.values()]
    with Pool() as pool:
        results = pool.map(run_style, [(s, episodes, "standard") for s in styles])

    n = same = 0
    worst = []
    print(f"{'Stil':<11} {'Technik':<17} {'C#':>7} {'Python':>7} {'Diff':>6} {'±3 SE':>6}")
    for style, base, rows in results:
        for name, gains in rows.items():
            if name not in ref.get(style.name, {}):
                print(f"{style.name:<11} {name:<17} fehlt in TECHNIKEN.md")
                continue
            py = sum(g for g, _, _ in gains) / len(gains)
            # Standardfehler des Mittels: Varianz der Fluchtquoten (Technik und Basis), gemittelt über k Szenarien
            var = sum(r * (1 - r) / episodes + b * (1 - b) / episodes for _, r, b in gains) / len(gains) ** 2
            se3 = 3 * 100 * math.sqrt(var) + 0.5          # + 0.5 für die Rundung in TECHNIKEN.md
            d = py - ref[style.name][name]
            n += 1
            ok = abs(d) <= se3
            same += ok
            worst.append((abs(d) / se3, style.name, name, ref[style.name][name], py, d, se3))
            print(f"{style.name:<11} {name:<17} {ref[style.name][name]:7.1f} {py:7.1f} {d:+6.1f} {se3:6.1f} {'' if ok else '  ← ausserhalb'}")
    worst.sort(reverse=True)
    print(f"\n{same} von {n} Werten im Rahmen des Zufalls (erwartet: fast alle; bei 3 SE ~0.3 % Ausreisser durch Zufall).")
    print("Grösste Abweichungen (Diff / 3 SE):")
    for q, s, t, c, p, d, e in worst[:8]:
        print(f"  {s:<11} {t:<17} C# {c:6.1f}  Python {p:6.1f}  Diff {d:+5.1f}  ({q:.2f})")


if __name__ == "__main__":
    main()

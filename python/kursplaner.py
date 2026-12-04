"""Kursplaner: die Business-Anwendung unseres RL-Agenten (Python-Version von tools/Kursplaner.cs).

Frage eines Arbeitgebers: "Unser Personal hat einen Kurstag Selbstschutz. Welche wenigen Techniken sollen wir
trainieren, damit es sich in den Notlagen, die bei uns vorkommen, am ehesten befreien kann?"

Vorgehen:
  1. Berufsgruppe = wie oft welche Notlage vorkommt (ANNAHMEN; im echten Einsatz aus der Vorfallstatistik).
  2. Start mit den Grundtechniken, die jeder kann (Deckung, Wegstossen, Aufstehen).
  3. Für jede weitere Technik einen Agenten mit Q-Learning trainieren und testen. Die Technik, mit der er am
     häufigsten entkommt, kommt in den Kurs. Wiederholen, bis eine Technik weniger als 1 Prozentpunkt bringt.
Ethik: Augen stechen, Beissen und Kopfstoss sind ausgeschlossen (Verhältnismässigkeit).

Start (im Ordner python/):
    python kursplaner.py                          # alle Berufsgruppen (ca. 10-20 Min. mit 8 Prozessorkernen)
    python kursplaner.py --beruf Pflege --ohne FaceStrike
Ergebnis: results/kursplan/kursplan.md
"""
import argparse
import os
from multiprocessing import Pool

import numpy as np

from qlearning import q_policy, train
from selfdefense.evaluation import evaluate
from selfdefense.techniques import INDEX, TECHNIQUES, Scenario

#                 Handgelenk  Wand  Umklammerung  Würgen  Boden  Ecke/Schläge
BERUFSGRUPPEN = {
    "Pflege":       [0.40, 0.15, 0.10, 0.10, 0.05, 0.20],
    "OeV":          [0.25, 0.20, 0.10, 0.10, 0.05, 0.30],
    "Security":     [0.15, 0.20, 0.15, 0.15, 0.15, 0.20],
    "Detailhandel": [0.35, 0.15, 0.05, 0.10, 0.05, 0.30],
}
GRUNDTECHNIKEN = ["Guard", "PushOff", "StandUp"]
UNVERHAELTNISMAESSIG = ["EyePoke", "Bite", "Headbutt"]
EPISODES = 2000   # Q-Learning pro Kandidat
TEST = 100        # Test-Episoden pro Notlage
SEEDS = (1, 2)    # zwei Trainingsläufe pro Kandidat, gemittelt
MODELL = "standard"  # wird in main() aus --modell gesetzt (gilt auch in den Unterprozessen, siehe init_worker)


def init_worker(modell):
    global MODELL
    MODELL = modell


def fluchtquote(args):
    """Agent nur mit diesen Techniken trainieren und die Fluchtquote pro Notlage messen (Mittel über Seeds)."""
    kurs, seeds = args
    rates = np.zeros(len(Scenario))
    for seed in seeds:
        Q = train("Mixed", EPISODES, seed=seed, techniques=kurs, model=MODELL)
        r = evaluate(q_policy(Q), "Mixed", TEST, seed=50_000 + seed, techniques=kurs, model=MODELL)
        rates += np.array([r[sc.name] for sc in Scenario]) / len(seeds)
    return rates


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--beruf", default="alle", choices=["alle", *BERUFSGRUPPEN])
    p.add_argument("--max", type=int, default=5, help="höchstens so viele Techniken")
    p.add_argument("--ohne", default="", help="weitere Techniken ausschliessen, z. B. FaceStrike")
    p.add_argument("--modell", default="standard", choices=["standard", "classic", "norealism"],
                   help="standard = Stand Dezember 2026 (wie Unity), classic = vor Dezember 2026")
    a = p.parse_args()

    ausgeschlossen = UNVERHAELTNISMAESSIG + [x for x in a.ohne.split(",") if x]
    kandidaten_alle = [t.name for t in TECHNIQUES[1:] if t.name not in GRUNDTECHNIKEN + ausgeschlossen
                       and not (a.modell == "classic" and t.is_extended)]  # classic: nur der ursprüngliche Katalog
    os.makedirs("results/kursplan", exist_ok=True)
    md = ["# Kursplan pro Berufsgruppe (Python)\n",
          f"Grundtechniken: {', '.join(GRUNDTECHNIKEN)}. Ausgeschlossen: {', '.join(ausgeschlossen)}. "
          "Die Anteile der Notlagen sind Annahmen.\n"]

    init_worker(a.modell)
    with Pool(initializer=init_worker, initargs=(a.modell,)) as pool:
        for beruf, w in BERUFSGRUPPEN.items():
            if a.beruf not in ("alle", beruf):
                continue
            w = np.array(w)
            kurs, kandidaten = list(GRUNDTECHNIKEN), list(kandidaten_alle)
            basis = float(fluchtquote((kurs, SEEDS)) @ w)
            print(f"\n=== {beruf} ===\n  nur Grundtechniken: {basis:.0%}", flush=True)
            md += [f"## {beruf}\n", "| Schritt | Technik | Fluchtquote |", "|---:|---|---:|", f"| 0 | Grundtechniken | {basis:.0%} |"]
            for schritt in range(1, a.max + 1):
                # alle Kandidaten parallel trainieren (ein Prozess pro Kern)
                raten = pool.map(fluchtquote, [(kurs + [k], SEEDS) for k in kandidaten])
                werte = [float(r @ w) for r in raten]
                i = int(np.argmax(werte))
                if werte[i] - basis < 0.01:
                    print("  weitere Techniken bringen weniger als 1 Prozentpunkt", flush=True)
                    break
                kurs.append(kandidaten.pop(i))
                basis = werte[i]
                t = TECHNIQUES[INDEX[kurs[-1]]]
                print(f"  + {t.name:<18} {basis:.0%}", flush=True)
                md.append(f"| {schritt} | {t.name} ({t.description}) | {basis:.0%} |")
            md.append(f"\n**Kurs:** {', '.join(kurs[len(GRUNDTECHNIKEN):])}\n")

    md.append("Ergebnis eines Simulationsmodells, keine Garantie. Deeskalation und Flucht kommen zuerst.\n")
    name = ("kursplan" + ("_ohne_" + a.ohne.replace(",", "_") if a.ohne else "")
            + ("" if a.modell == "standard" else "_" + a.modell) + ".md")
    with open(os.path.join("results/kursplan", name), "w") as f:
        f.write("\n".join(md))
    print(f"\nGespeichert in results/kursplan/{name}")


if __name__ == "__main__":
    main()

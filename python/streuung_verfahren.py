"""Wie stark streuen die Ergebnisse von Q-Learning zwischen Trainingsläufen?

Die Tabelle «Vergleich aller Verfahren» (docs/vergleich_verfahren/) beruht auf einem Trainingslauf pro Stil (Seed 1).
Dieses Skript trainiert jeden Stil mit 5 Seeds (1–5), testet jeden Lauf gleich (150 Episoden pro Notlage, feste Test-Seeds)
und gibt Mittelwert, Standardabweichung, kleinsten und grössten Wert pro Stil aus. Seed 1 ergibt genau die Zahl der Tabelle.

Start (im Ordner python/, ca. 70 Min. mit 2 Prozessorkernen):
    python streuung_verfahren.py                       # Q-Learning UCB, kalibriert, 5000 Episoden
    python streuung_verfahren.py --explore epsilon --seeds 3
Ergebnis: results/streuung/<explore>_kalibriert.md und .csv (Kopie für den Bericht: docs/vergleich_verfahren/)
"""
import argparse
import csv
import os
from multiprocessing import Pool

import numpy as np

from qlearning import q_policy, train
from selfdefense.evaluation import evaluate
from selfdefense.techniques import Style

EPISODES, TEST = 5000, 150


def lauf(args):
    style, seed, explore = args
    Q = train(style, EPISODES, explore, seed=seed, calibrated=True)
    r = evaluate(q_policy(Q), style, TEST, calibrated=True)
    return style, seed, float(np.mean(list(r.values())))


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--explore", default="ucb", choices=["epsilon", "softmax", "ucb"])
    p.add_argument("--seeds", type=int, default=5)
    a = p.parse_args()
    styles = [s.name for s in Style]
    jobs = [(st, sd, a.explore) for st in styles for sd in range(1, a.seeds + 1)]
    werte = {st: {} for st in styles}
    with Pool() as pool:
        for st, sd, q in pool.imap_unordered(lauf, jobs):
            werte[st][sd] = q
            print(f"{st:<12} Seed {sd}: {q:.0%}", flush=True)

    zeilen = []
    for st in styles:
        v = np.array([werte[st][sd] for sd in sorted(werte[st])]) * 100
        zeilen.append((st, v.mean(), v.std(ddof=1), v.min(), v.max(), v))
    zeilen.sort(key=lambda z: -z[1])
    seeds = ", ".join(map(str, range(1, a.seeds + 1)))
    md = [f"# Streuung zwischen Trainingsläufen: Q-Learning {a.explore}, kalibriert\n",
          f"{a.seeds} Trainingsläufe pro Stil (Seeds {seeds}), je {EPISODES} Episoden, Test 150 Episoden pro Notlage. "
          "Fluchtquote in %, Mittel über die sechs Notlagen.\n",
          "| Stil | Mittel | ± Std. | kleinster | grösster | einzelne Läufe |", "|---|---:|---:|---:|---:|---|"]
    for st, m, s, lo, hi, v in zeilen:
        md.append(f"| {st} | {m:.0f} | {s:.0f} | {lo:.0f} | {hi:.0f} | {' / '.join(f'{x:.0f}' for x in v)} |")
    alle = np.array([z[5] for z in zeilen])
    md.append(f"| **Mittel** | **{alle.mean():.0f}** | **{alle.mean(axis=0).std(ddof=1):.0f}** | | | |")
    md.append("\n«± Std.» in der letzten Zeile: Streuung des Mittels über alle Stile zwischen den Läufen.\n")
    text = "\n".join(md) + "\n"
    print("\n" + text)
    os.makedirs("results/streuung", exist_ok=True)
    name = os.path.join("results/streuung", f"{a.explore}_kalibriert")
    with open(name + ".md", "w") as f:
        f.write(text)
    with open(name + ".csv", "w", newline="") as f:
        csv.writer(f).writerows([("style", "seed", "success_rate"),
                                 *[(st, sd, werte[st][sd]) for st in styles for sd in sorted(werte[st])]])
    print(f"Gespeichert in {name}.md")


if __name__ == "__main__":
    main()

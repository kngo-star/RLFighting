"""Wie stark ändern die Erweiterungen «Realismus 2» die Ergebnisse? (Q-Learning mit UCB, kalibriert)

Vergleich standard (Stand Dezember 2026) vs. realistisch (+ Schrecksekunde, harter Boden, Streuung ±30 %),
je für die Erfahrung Experte und Kurs. Start (im Ordner python/):  python realismus2_vergleich.py
Ergebnis: results/realismus2/vergleich.csv und vergleich.md
"""
import csv, os, sys, time
from multiprocessing import Pool
import numpy as np
from qlearning import q_policy, train
from selfdefense.evaluation import evaluate, random_policy

STILE = ["Untrained", "Boxing", "Karate", "Judo", "KravMaga", "WingTsun"]
EPISODES, TEST = int(os.environ.get("EP", 4000)), 120


def job(a):
    style, model, exp = a
    kw = dict(calibrated=True, model=model, experience=exp)
    Q = train(style, EPISODES, explore="ucb", seed=1, **kw)
    learned = evaluate(q_policy(Q), style, TEST, **kw)
    rnd = evaluate(random_policy(), style, TEST, **kw)
    return style, model, exp, np.mean(list(rnd.values())), np.mean(list(learned.values()))


if __name__ == "__main__":
    jobs = [(s, m, e) for s in STILE for m in ("standard", "realistisch") for e in ("Experte", "Kurs")]
    t0 = time.time(); rows = []
    with Pool(int(os.environ.get("W", 2))) as p:
        for r in p.imap_unordered(job, jobs):
            rows.append(r); print(r, f"{time.time()-t0:.0f}s", flush=True)
    os.makedirs("results/realismus2", exist_ok=True)
    with open("results/realismus2/vergleich.csv", "w", newline="") as f:
        csv.writer(f).writerows([("style", "model", "experience", "random", "learned"), *rows])
    d = {(s, m, e): (r, l) for s, m, e, r, l in rows}
    lines = ["# Realismus 2: Wie stark ändern Schrecksekunde, harter Boden und Streuung die Ergebnisse?", "",
             f"Q-Learning mit UCB, {EPISODES} Episoden pro Stil, Test {TEST} Episoden pro Notlage, kalibriert, ein Seed.", "",
             "| Stil | Experte: standard | Experte: realistisch | Kurs: standard | Kurs: realistisch |", "|---|---:|---:|---:|---:|"]
    for s in STILE:
        lines.append(f"| {s} | " + " | ".join(f"{d[(s, m, e)][1]*100:.0f} %" for e in ("Experte", "Kurs") for m in ("standard", "realistisch")) + " |")
    mean = lambda m, e: np.mean([d[(s, m, e)][1] for s in STILE]) * 100
    lines.append("| **Mittel** | " + " | ".join(f"**{mean(m, e):.0f} %**" for e in ("Experte", "Kurs") for m in ("standard", "realistisch")) + " |")
    open("results/realismus2/vergleich.md", "w").write("\n".join(lines) + "\n")
    print("\n".join(lines))

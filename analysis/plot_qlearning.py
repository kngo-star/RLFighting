"""Grafiken zum Q-Learning (tools/QLearning.cs).

Start:  python3 analysis/plot_qlearning.py analysis/qlearning/epsilon
Braucht: pip install pandas matplotlib
Speichert lernkurve.png und vergleich.png im selben Ordner.
"""
import sys
from pathlib import Path

import matplotlib.pyplot as plt
import pandas as pd

folder = Path(sys.argv[1] if len(sys.argv) > 1 else "analysis/qlearning/epsilon")

# 1. Lernkurve: Erfolgsrate im Training pro Stil
curve = pd.read_csv(folder / "lernkurve.csv")
plt.figure(figsize=(10, 6))
for style, rows in curve.groupby("style"):
    plt.plot(rows["episode"], rows["success_rate"] * 100, label=style)
plt.xlabel("Trainings-Episode")
plt.ylabel("Erfolgsrate (Flucht) in %")
plt.title("Q-Learning: Lernkurve pro Kampfstil")
plt.legend(fontsize=8, ncol=3)
plt.grid(alpha=0.3)
plt.tight_layout()
plt.savefig(folder / "lernkurve.png", dpi=150)

# 2. Test: Zufall vs. gelernte Policy, Mittel über alle Szenarien, sortiert
results = pd.read_csv(folder / "ergebnisse.csv")
mean = results.groupby("style")[["random", "qlearning"]].mean().sort_values("qlearning") * 100
ax = mean.plot.barh(figsize=(9, 7), color=["#bbbbbb", "#2a6fdb"])
ax.set_xlabel("Erfolgsrate im Test in %")
ax.set_ylabel("")
ax.set_title("Zufällige Techniken vs. gelernte Strategie (Q-Learning)")
ax.legend(["Zufall", "Q-Learning"])
plt.tight_layout()
plt.savefig(folder / "vergleich.png", dpi=150)

print(mean.sort_values("qlearning", ascending=False).round(0).to_string())
print(f"\nGrafiken gespeichert in {folder}/")

"""Vergleich der Lernverfahren: Monte Carlo, Q-Learning, DQN, A2C und PPO (und Zufall als Basis).

Start (im Ordner python/, nachdem die Verfahren für alle Stile gelaufen sind):
    python vergleich.py               # Modell ohne Kalibrierung
    python vergleich.py --kalibriert  # Modell mit echten Daten (wie Unity), Stand 10.12.2026
Ergebnis: results/vergleich.png (Rangliste der Stile), results/lernkurven.png, results/vergleich.csv
"""
import os

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import pandas as pd

import sys

KAL = "--kalibriert" in sys.argv
K = "_kalibriert" if KAL else ""
QUELLEN = {"Monte Carlo": f"results/montecarlo{K}", "Q-Learning ε-greedy": f"results/qlearning/epsilon{K}",
           "Q-Learning Softmax": f"results/qlearning/softmax{K}", "Q-Learning UCB": f"results/qlearning/ucb{K}", "DQN": f"results/dqn{K}", "A2C": f"results/a2c{K}",
           "PPO": f"results/ppo{K}"}


def main():
    global QUELLEN
    QUELLEN = {k: v for k, v in QUELLEN.items() if os.path.exists(os.path.join(v, "ergebnisse.csv"))}
    tabellen = []
    for name, ordner in QUELLEN.items():
        pfad = os.path.join(ordner, "ergebnisse.csv")
        if not os.path.exists(pfad):
            print(f"fehlt: {pfad}")
            continue
        df = pd.read_csv(pfad).groupby("style")[["random", "learned"]].mean()
        tabellen.append(df["learned"].rename(name))
        zufall = df["random"].rename("Zufall")
    tab = pd.concat([zufall, *tabellen], axis=1) * 100
    tab = tab.sort_values(tab.columns[-1], ascending=True)
    tab.round(1).to_csv(f"results/vergleich{K}.csv")
    md = ["| Stil | " + " | ".join(tab.columns) + " |", "|---|" + "---:|" * len(tab.columns)]
    for stil, r in tab.sort_values(tab.columns[-1], ascending=False).iterrows():
        md.append(f"| {stil} | " + " | ".join(f"{v:.0f}" for v in r) + " |")
    md.append("| **Mittel** | " + " | ".join(f"**{v:.0f}**" for v in tab.mean()) + " |")
    open(f"results/vergleich{K}.md", "w", encoding="utf-8").write("\n".join(md) + "\n")
    print(tab.sort_values(tab.columns[-1], ascending=False).round(0).to_string())

    farben = {"Zufall": "#c8c8c8", "Monte Carlo": "#fdae6b", "Q-Learning ε-greedy": "#c6dbef", "Q-Learning Softmax": "#deebf7", "Q-Learning UCB": "#9ecae1",
              "DQN": "#6baed6", "A2C": "#2171b5", "PPO": "#08306b"}
    ax = tab.plot.barh(figsize=(9, 10), width=0.85, color=[farben[c] for c in tab.columns])
    ax.set_xlabel("Fluchtquote im Test in %")
    ax.set_ylabel("")
    ax.set_title("Fluchtquote pro Kampfstil und Lernverfahren" + (" (kalibriert)" if KAL else ""))
    ax.legend(loc="lower right")
    plt.tight_layout()
    plt.savefig(f"results/vergleich{K}.png", dpi=150)

    fig, axes = plt.subplots(1, len(QUELLEN), figsize=(4.5 * len(QUELLEN), 4), sharey=True, squeeze=False)
    axes = axes[0]
    for ax, (name, ordner) in zip(axes, QUELLEN.items()):
        pfad = os.path.join(ordner, "lernkurve.csv")
        if not os.path.exists(pfad):
            continue
        kurve = pd.read_csv(pfad)
        x = "episode" if "episode" in kurve else "step"
        for stil, rows in kurve.groupby("style"):
            ax.plot(rows[x], rows["success_rate"] * 100, label=stil, lw=1)
        ax.set_title(name)
        ax.set_xlabel("Episoden" if x == "episode" else "Entscheidungen")
    axes[0].set_ylabel("Fluchtquote im Training in %")
    axes[-1].legend(fontsize=7, ncol=2)
    plt.tight_layout()
    plt.savefig(f"results/lernkurven{K}.png", dpi=150)
    print(f"\nGespeichert: results/vergleich{K}.png/.md/.csv, results/lernkurven{K}.png")


if __name__ == "__main__":
    main()

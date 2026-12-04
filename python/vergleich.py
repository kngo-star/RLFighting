"""Vergleich der Lernverfahren: Q-Learning, DQN, A2C und PPO (und Zufall als Basis).

Start (im Ordner python/, nachdem qlearning.py, train.py und a2c.py für alle Stile gelaufen sind):
    python vergleich.py
Ergebnis: results/vergleich.png (Rangliste der Stile), results/lernkurven.png, results/vergleich.csv
"""
import os

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import pandas as pd

QUELLEN = {"Q-Learning": "results/qlearning/epsilon", "DQN": "results/dqn", "A2C": "results/a2c", "PPO": "results/ppo"}


def main():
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
    tab.round(1).to_csv("results/vergleich.csv")
    print(tab.sort_values(tab.columns[-1], ascending=False).round(0).to_string())

    farben = {"Zufall": "#c8c8c8", "Q-Learning": "#9ecae1", "DQN": "#4292c6", "A2C": "#2171b5", "PPO": "#08519c"}
    ax = tab.plot.barh(figsize=(9, 9), width=0.8, color=[farben[c] for c in tab.columns])
    ax.set_xlabel("Fluchtquote im Test in %")
    ax.set_ylabel("")
    ax.set_title("Fluchtquote pro Kampfstil: Zufall vs. Q-Learning, DQN, A2C, PPO")
    ax.legend(loc="lower right")
    plt.tight_layout()
    plt.savefig("results/vergleich.png", dpi=150)

    fig, axes = plt.subplots(1, len(QUELLEN), figsize=(5 * len(QUELLEN), 4), sharey=True)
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
    plt.savefig("results/lernkurven.png", dpi=150)
    print("\nGespeichert: results/vergleich.png, results/lernkurven.png, results/vergleich.csv")


if __name__ == "__main__":
    main()

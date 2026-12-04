"""Grafiken zum Q-Learning-Training (tools/QLearning.cs) im Vergleich zur Zufalls-Baseline.

    python analysis/plot_training.py analysis/results

Erwartet im Ordner:
  baseline_random.csv                 (mono simcheck.exe 1.4 flee <pfad> 0)
  qlearning/learning_curve.csv, qlearning/qlearning_eval.csv
  optional: qlearning_dirty/…, qlearning_floor06/…

Erzeugt im selben Ordner:
  lernkurve.png              Erfolgsrate während des Trainings (pro Stil)
  rangliste.png              Baseline vs. trainierter Agent pro Stil
  groesse.png                Erfolgsrate des trainierten Agenten über das Grössenverhältnis
  varianten.png              Rangliste: Standard, Strassen-Tricks für alle, Sensitivität (falls vorhanden)
  zusammenfassung.md         Tabellen mit allen Zahlen
"""
import sys
from pathlib import Path

import matplotlib.pyplot as plt
import pandas as pd

GROUPS = {
    "Selbstverteidigung": ["KravMaga", "WingTsun", "JuJutsu"],
    "Striking": ["Boxing", "Kickboxing", "MuayThai", "Karate", "Taekwondo"],
    "Grappling": ["BJJ", "Judo", "Wrestling", "Aikido"],
    "Gemischt": ["MMA", "Mixed"],
    "Baseline": ["Untrained"],
}
COLORS = {"Selbstverteidigung": "#1b7837", "Striking": "#2166ac", "Grappling": "#b2182b", "Gemischt": "#6a3d9a", "Baseline": "#666666"}
GROUP_OF = {s: g for g, ss in GROUPS.items() for s in ss}


def load(root: Path, pattern: str, name: str) -> pd.DataFrame:
    """Liest dieselbe Datei aus allen passenden Ordnern (mehrere Seeds) und hängt sie zusammen."""
    frames = [pd.read_csv(d / name).assign(seed=d.name) for d in sorted(root.glob(pattern)) if (d / name).exists()]
    return pd.concat(frames, ignore_index=True) if frames else pd.DataFrame()


def main(folder: str) -> None:
    root = Path(folder)
    base = pd.read_csv(root / "baseline_random.csv")
    q = load(root, "qlearning_seed*", "qlearning_eval.csv")
    curve = load(root, "qlearning_seed*", "learning_curve.csv").groupby(["style", "episode"], as_index=False).mean(numeric_only=True)
    n_seeds = len(list(root.glob("qlearning_seed*")))
    out = ["# Ergebnisse Q-Learning", "", f"Mittel über {n_seeds} Trainingsläufe (Seeds), Auswertung je Lauf: 6 Notlagen × 5 Grössen × 200 Episoden pro Stil.", ""]

    # ---- Lernkurve
    fig, ax = plt.subplots(figsize=(9, 5))
    for style, d in curve.groupby("style"):
        d = d.sort_values("episode")
        smooth = d.success_rate.rolling(3, min_periods=1).mean()
        ax.plot(d.episode, smooth, color=COLORS[GROUP_OF[style]], lw=1.4, alpha=0.85)
        ax.text(d.episode.iloc[-1] * 1.005, smooth.iloc[-1], style, fontsize=7, va="center", color=COLORS[GROUP_OF[style]])
    for g, c in COLORS.items():
        ax.plot([], [], color=c, label=g)
    ax.set_xlim(0, curve.episode.max() * 1.12); ax.set_ylim(0, 1)
    ax.set_xlabel("Trainings-Episoden"); ax.set_ylabel("Erfolgsrate (Flucht gelungen)")
    ax.set_title("Lernkurve Q-Learning: der Agent wird mit der Erfahrung besser")
    ax.legend(fontsize=8, loc="upper left"); ax.grid(alpha=0.3)
    fig.tight_layout(); fig.savefig(root / "lernkurve.png", dpi=150); plt.close(fig)

    # ---- Rangliste Baseline vs trainiert
    r = pd.DataFrame({"Zufall": base.groupby("style").success.mean(), "Q-Learning": q.groupby("style").success.mean()})
    spread = q.groupby(["style", "seed"]).success.mean().groupby("style").agg(["min", "max"])
    r = r.sort_values("Q-Learning")
    fig, ax = plt.subplots(figsize=(8, 6))
    y = range(len(r))
    ax.barh([i + 0.2 for i in y], r["Q-Learning"], height=0.4, color=[COLORS[GROUP_OF[s]] for s in r.index], label="trainierter Agent (Q-Learning)")
    ax.barh([i - 0.2 for i in y], r["Zufall"], height=0.4, color="#bbbbbb", label="Zufalls-Baseline")
    for i, (s, row) in enumerate(r.iterrows()):
        ax.text(row["Q-Learning"] + 0.01, i + 0.2, f"{row['Q-Learning']:.0%}", va="center", fontsize=8)
        ax.text(row["Zufall"] + 0.01, i - 0.2, f"{row['Zufall']:.0%}", va="center", fontsize=7, color="#666666")
    ax.set_yticks(list(y), r.index); ax.set_xlim(0, 1.08); ax.set_xlabel("Erfolgsrate über alle Notlagen und Grössen (1.0x bis 1.8x)")
    ax.set_title("Welcher Kampfstil ist am effektivsten?"); ax.legend(fontsize=8, loc="lower right")
    fig.tight_layout(); fig.savefig(root / "rangliste.png", dpi=150); plt.close(fig)
    out += ["## Rangliste (Erfolgsrate über alle Notlagen und Grössen)", "", "| Rang | Stil | Zufall | Q-Learning | Spanne der Läufe | Gewinn durch Lernen |", "|---|---|---|---|---|---|"]
    for i, (s, row) in enumerate(r.iloc[::-1].iterrows(), 1):
        out.append(f"| {i} | {s} | {row['Zufall']:.0%} | {row['Q-Learning']:.0%} | {spread.loc[s, 'min']:.0%}–{spread.loc[s, 'max']:.0%} | {(row['Q-Learning'] - row['Zufall']) * 100:+.0f} |")
    out.append("")

    # ---- über Grösse
    bm = q.pivot_table(index="mass_ratio", columns="style", values="success", aggfunc="mean")
    fig, ax = plt.subplots(figsize=(9, 5))
    for style in bm.columns:
        ax.plot(bm.index, bm[style], marker="o", ms=3, color=COLORS[GROUP_OF[style]], lw=1.4, alpha=0.85)
        ax.text(bm.index[-1] + 0.012, bm[style].iloc[-1], style, fontsize=7, va="center", color=COLORS[GROUP_OF[style]])
    for g, c in COLORS.items():
        ax.plot([], [], color=c, label=g)
    ax.set_xlim(0.98, 1.95); ax.set_ylim(0, 1.02); ax.set_xticks(list(bm.index))
    ax.set_xlabel("Masseverhältnis Angreifer / kleinere Person"); ax.set_ylabel("Erfolgsrate")
    ax.set_title("Trainierter Agent: Was passiert, wenn der Gegner grösser wird?")
    ax.legend(fontsize=8, loc="lower left"); ax.grid(alpha=0.3)
    fig.tight_layout(); fig.savefig(root / "groesse.png", dpi=150); plt.close(fig)
    lo, hi = bm.index.min(), bm.index.max()
    out += [f"## Erfolgsrate bei {lo:.1f}x und {hi:.1f}x Masse (trainierter Agent)", "", "| Stil | " + f"{lo:.1f}x | {hi:.1f}x | Änderung |", "|---|---|---|---|"]
    for s in (bm.loc[lo] - bm.loc[hi]).sort_values().index:
        out.append(f"| {s} | {bm.loc[lo, s]:.0%} | {bm.loc[hi, s]:.0%} | {(bm.loc[hi, s] - bm.loc[lo, s]) * 100:+.0f} |")
    out.append("")

    # ---- Szenario x Stil
    t = q.pivot_table(index="style", columns="scenario", values="success", aggfunc="mean").loc[r.index[::-1]]
    out += ["## Erfolgsrate pro Notlage (trainierter Agent)", "", "| Stil | " + " | ".join(t.columns) + " |", "|---|" + "---|" * len(t.columns)]
    for s, row in t.iterrows():
        out.append(f"| {s} | " + " | ".join(f"{v:.0%}" for v in row) + " |")
    out.append("")

    # ---- entscheidende Techniken
    w = q[q.success == 1]
    dec = pd.crosstab(w.scenario, w.decisive_technique.fillna("(nur Bewegung)"), normalize="index")
    out += ["## Entscheidende Technik pro Notlage (alle Stile zusammen)", ""]
    for sc, row in dec.iterrows():
        top = row.sort_values(ascending=False).head(4)
        out.append(f"- **{sc}**: " + ", ".join(f"{k} {v:.0%}" for k, v in top.items() if v > 0.02))
    out.append("")

    # ---- Varianten
    variants = {"Standard": r["Q-Learning"]}
    for name, sub in (("Strassen-Tricks für alle", "qlearning_dirty_seed*"), ("Sensitivität (floor 0.6)", "qlearning_floor06_seed*")):
        d = load(root, sub, "qlearning_eval.csv")
        if len(d):
            variants[name] = d.groupby("style").success.mean()
    if len(variants) > 1:
        v = pd.DataFrame(variants).loc[r.index]
        fig, ax = plt.subplots(figsize=(8.5, 6.5))
        h = 0.8 / len(v.columns)
        shades = ["#333333", "#e08214", "#80b1d3"]
        for j, col in enumerate(v.columns):
            ax.barh([i + (len(v.columns) - 1) / 2 * h - j * h for i in range(len(v))], v[col], height=h, label=col, color=shades[j])
        ax.set_yticks(range(len(v)), v.index); ax.set_xlim(0, 1.05); ax.set_xlabel("Erfolgsrate (trainierter Agent)")
        ax.set_title("Wie stabil ist die Rangliste, wenn sich die Annahmen ändern?"); ax.legend(fontsize=8, loc="lower right")
        fig.tight_layout(); fig.savefig(root / "varianten.png", dpi=150); plt.close(fig)
        out += ["## Varianten (trainierter Agent)", "", "| Stil | " + " | ".join(v.columns) + " |", "|---|" + "---|" * len(v.columns)]
        for s, row in v.iloc[::-1].iterrows():
            out.append(f"| {s} | " + " | ".join(f"{x:.0%}" for x in row) + " |")
        out += ["", "Rangkorrelation (Spearman) zur Standard-Rangliste: "
                + ", ".join(f"{c}: {v['Standard'].corr(v[c], method='spearman'):.2f}" for c in v.columns[1:]), ""]

    out += ["## Hinweis", "", "Diese Zahlen gelten nur innerhalb der Modellannahmen (docs/MODELL.md). "
            "Sie sind keine Empfehlung für echte Selbstverteidigung.", ""]
    (root / "zusammenfassung.md").write_text("\n".join(out), encoding="utf-8")
    print("\n".join(out))


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "analysis/results")

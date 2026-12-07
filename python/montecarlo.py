"""Monte-Carlo-Steuerung (first-visit, on-policy, epsilon-greedy), so wie im Unterricht (Woche 6).

    1. eine ganze Episode mit der aktuellen Strategie spielen: s0, a0, r1, s1, a1, r2, ..., r_T
    2. rückwärts den echten Return ausrechnen:  G_t = r_t+1 + g * G_t+1
    3. für jedes Paar (s, a) nur beim ERSTEN Besuch in der Episode:
           N(s,a) <- N(s,a) + 1
           Q(s,a) <- Q(s,a) + (G_t - Q(s,a)) / N(s,a)      (= Mittelwert aller bisherigen Returns)

Unterschied zu Q-Learning (TD, Woche 7):
    Q-Learning korrigiert nach JEDEM Schritt mit einer Schätzung:   r + g * max Q(s', a')   (Bootstrapping)
    Monte Carlo wartet bis zum Ende und nimmt den ECHTEN Return G: kein Bootstrapping, keine Verzerrung
    durch falsche Schätzungen, dafür verrauschter (hohe Varianz) und Lernen erst am Episodenende.
    Das passt zu RLFighting, weil jeder Kampf sicher endet (Flucht, kampfunfähig oder Zeit abgelaufen).

Gleiche Zustände (648 Stufen), gleiche Exploration und gleiche Episodenzahl wie qlearning.py,
damit der Vergleich fair ist.

Start (im Ordner python/):
    python montecarlo.py --style KravMaga                 # ein Stil
    python montecarlo.py --style alle --episodes 5000     # alle 15 Stile → results/montecarlo/
    python montecarlo.py --vergleich                      # MC vs. Q-Learning bei 1.0x / 1.5x / 1.8x
Ergebnis: results/montecarlo/ (ergebnisse.csv, lernkurve.csv; mit --vergleich zusätzlich
          vergleich_groesse.csv, vergleich_groesse.md, vergleich_groesse.png, lernkurven_mc_td.png)
"""
import argparse
import csv
import os
import time
from multiprocessing import Pool

import numpy as np

from qlearning import NUM_STATES, choose, q_policy, state_of
from qlearning import train as train_qlearning
from selfdefense.env import SelfDefenseEnv
from selfdefense.evaluation import evaluate, random_policy
from selfdefense.techniques import NUM_TECHNIQUES, Style

GAMMA = 0.99   # Diskontfaktor (gleich wie Q-Learning)


# ---------------------------------------------------------------- Training (Woche 6: First-Visit MC Control)
def train(style, episodes, explore="epsilon", seed=1, curve=None, **env_kwargs):
    env = SelfDefenseEnv(style, seed=seed, **env_kwargs)
    rng = np.random.default_rng(seed)
    Q = np.zeros((NUM_STATES, NUM_TECHNIQUES))     # Q-Tabelle mit 0 starten (wie Q-Learning)
    N = np.zeros((NUM_STATES, NUM_TECHNIQUES))     # wie oft (s, a) schon einen Return bekommen hat
    wins = 0
    for ep in range(1, episodes + 1):
        epsilon = max(0.05, 1 - ep / (0.8 * episodes))   # gleicher Plan wie qlearning.py
        env.reset(seed=seed * 1_000_000 + ep)
        s = state_of(env.sim)

        # 1. ganze Episode spielen, nichts lernen
        states, actions, rewards = [], [], []
        done = False
        while not done:
            allowed = np.flatnonzero(env.action_masks())
            a = choose(Q, N, s, allowed, explore, epsilon, rng)
            _, r, term, trunc, info = env.step(a)
            states.append(s); actions.append(a); rewards.append(r)
            s = state_of(env.sim)
            done = term or trunc

        # erster Besuch jedes (s, a) in dieser Episode
        first = {}
        for t, sa in enumerate(zip(states, actions)):
            first.setdefault(sa, t)

        # 2. + 3. rückwärts: echter Return, Mittelwert nur beim ersten Besuch
        G = 0.0
        for t in range(len(states) - 1, -1, -1):
            G = rewards[t] + GAMMA * G
            sa = (states[t], actions[t])
            if first[sa] == t:
                N[sa] += 1
                Q[sa] += (G - Q[sa]) / N[sa]

        wins += info["success"]
        if curve is not None and ep % 250 == 0:
            curve.append((Style[style].name if isinstance(style, str) else Style(style).name, ep, wins / 250))
            wins = 0
    return Q


# ---------------------------------------------------------------- Vergleich MC vs. Q-Learning nach Grösse
VERGLEICH_STILE = ["Boxing", "MuayThai", "Karate", "JuJutsu", "WingTsun", "KravMaga"]
GROESSEN = [1.0, 1.5, 1.8]


def _job(args):
    """Ein Stil, eine Grösse, ein Verfahren, ein Seed: trainieren und testen."""
    algo, style, mass, seed, episodes, test, kw = args
    env_kw = dict(kw, mass_range=(mass, mass))
    t0 = time.time()
    curve = []
    if algo == "Zufall":
        rates = evaluate(random_policy(), style, test, **env_kw)
    else:
        fn = train if algo == "Monte Carlo" else train_qlearning
        Q = fn(style, episodes, seed=seed, curve=curve, **env_kw)
        rates = evaluate(q_policy(Q), style, test, **env_kw)
    return algo, style, mass, seed, rates, curve, time.time() - t0


def vergleich(episodes, test, seeds, kw, folder, workers, budget=None):
    """Alle Läufe; jedes Ergebnis wird sofort gespeichert (jobs/*.json), ein Neustart macht dort weiter.
    budget: höchstens so viele Sekunden rechnen, dann aufhören (für kurze Rechenfenster)."""
    import json
    jobdir = os.path.join(folder, "jobs")
    os.makedirs(jobdir, exist_ok=True)
    jobs = []
    for style in VERGLEICH_STILE:
        for mass in GROESSEN:
            jobs.append(("Zufall", style, mass, 0, episodes, test, kw))
            for seed in seeds:
                for algo in ("Monte Carlo", "Q-Learning"):
                    jobs.append((algo, style, mass, seed, episodes, test, kw))
    name = lambda j: f"{j[0].replace(' ', '')}_{j[1]}_{j[2]:.1f}_{j[3]}.json"
    todo = [j for j in jobs if not os.path.exists(os.path.join(jobdir, name(j)))]
    print(f"Vergleich MC vs. Q-Learning: {len(VERGLEICH_STILE)} Stile x {len(GROESSEN)} Grössen x {len(seeds)} Seeds, "
          f"{episodes} Episoden, {test} Test-Episoden pro Notlage: {len(jobs)} Läufe, davon {len(todo)} offen, {workers} Kerne",
          flush=True)
    t0 = time.time()
    if todo:
        pool = Pool(workers)
        try:
            for i, (algo, style, mass, seed, rates, curve, dt) in enumerate(pool.imap_unordered(_job, todo), 1):
                job = next(j for j in todo if j[:4] == (algo, style, mass, seed))
                with open(os.path.join(jobdir, name(job)), "w") as f:
                    json.dump({"algo": algo, "style": style, "mass": mass, "seed": seed, "rates": rates, "curve": curve}, f)
                print(f"[{i:3d}/{len(todo)}] {algo:<11} {style:<9} {mass:.1f}x seed {seed}: "
                      f"{np.mean(list(rates.values())):5.0%}  ({dt:4.0f} s, gesamt {time.time() - t0:5.0f} s)", flush=True)
                if budget and time.time() - t0 > budget:
                    print("Zeitbudget erreicht, später weitermachen.", flush=True)
                    break
        finally:
            pool.terminate()
    done = [j for j in jobs if os.path.exists(os.path.join(jobdir, name(j)))]
    if len(done) < len(jobs):
        print(f"{len(done)}/{len(jobs)} fertig.")
        return False
    rows, curves = [], []
    for j in jobs:
        d = json.load(open(os.path.join(jobdir, name(j))))
        for sc, rate in d["rates"].items():
            rows.append((d["style"], d["mass"], d["algo"], d["seed"], sc, rate))
        for st, ep, rate in d["curve"]:
            curves.append((st, d["mass"], d["algo"], d["seed"], ep, rate))
    with open(os.path.join(folder, "vergleich_groesse.csv"), "w", newline="") as f:
        csv.writer(f).writerows([("style", "mass_ratio", "algo", "seed", "scenario", "success_rate"), *rows])
    with open(os.path.join(folder, "lernkurve_vergleich.csv"), "w", newline="") as f:
        csv.writer(f).writerows([("style", "mass_ratio", "algo", "seed", "episode", "success_rate"), *curves])
    zusammenfassen(folder, episodes, test, seeds)
    return True


def zusammenfassen(folder, episodes, test, seeds):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    import pandas as pd

    df = pd.read_csv(os.path.join(folder, "vergleich_groesse.csv"))
    # Mittel über die 6 Notlagen, dann über die Seeds
    per_seed = df.groupby(["style", "mass_ratio", "algo", "seed"])["success_rate"].mean().reset_index()
    tab = per_seed.groupby(["style", "mass_ratio", "algo"])["success_rate"].agg(["mean", "std"]).reset_index()
    pivot = tab.pivot_table(index=["style", "mass_ratio"], columns="algo", values="mean") * 100
    spread = tab.pivot_table(index=["style", "mass_ratio"], columns="algo", values="std").fillna(0) * 100
    pivot = pivot[["Zufall", "Q-Learning", "Monte Carlo"]]

    lines = ["# Monte Carlo vs. Q-Learning nach Grösse des Angreifers", "",
             f"Fluchtquote im Test in %, Mittel über die 6 Notlagen ({test} Test-Episoden pro Notlage) "
             f"und {len(seeds)} Seeds (± Streuung zwischen den Seeds). Je {episodes} Trainings-Episoden, "
             "gleiche 648 Zustände und gleiche epsilon-greedy-Exploration. Modell: Stand Dezember 2026, kalibriert, "
             "offener Raum.", "",
             "| Stil | Grösse | Zufall | Q-Learning (TD) | Monte Carlo | MC − TD |", "|---|---:|---:|---:|---:|---:|"]
    for (style, mass), r in pivot.iterrows():
        d = r["Monte Carlo"] - r["Q-Learning"]
        lines.append(f"| {style} | {mass:.1f}x | {r['Zufall']:.0f} | {r['Q-Learning']:.0f} ± {spread.loc[(style, mass), 'Q-Learning']:.0f}"
                     f" | {r['Monte Carlo']:.0f} ± {spread.loc[(style, mass), 'Monte Carlo']:.0f} | {d:+.0f} |")
    mean = pivot.groupby(level="mass_ratio").mean()
    for mass, r in mean.iterrows():
        lines.append(f"| **Mittel** | {mass:.1f}x | {r['Zufall']:.0f} | {r['Q-Learning']:.0f} | {r['Monte Carlo']:.0f} | "
                     f"{r['Monte Carlo'] - r['Q-Learning']:+.0f} |")
    drop = pivot.xs(1.0, level="mass_ratio") - pivot.xs(1.8, level="mass_ratio")
    lines += ["", "Verlust von 1.0x auf 1.8x (Prozentpunkte):", "",
              "| Stil | Q-Learning | Monte Carlo |", "|---|---:|---:|"]
    for style, r in drop.iterrows():
        lines.append(f"| {style} | {r['Q-Learning']:.0f} | {r['Monte Carlo']:.0f} |")
    open(os.path.join(folder, "vergleich_groesse.md"), "w", encoding="utf-8").write("\n".join(lines) + "\n")
    print("\n".join(lines))

    # Grafik 1: Fluchtquote nach Grösse, pro Stil
    styles = list(dict.fromkeys(pivot.index.get_level_values(0)))
    fig, axes = plt.subplots(1, len(styles), figsize=(3.2 * len(styles), 3.6), sharey=True)
    farben = {"Zufall": "#bbbbbb", "Q-Learning": "#2171b5", "Monte Carlo": "#e6550d"}
    for ax, style in zip(axes, styles):
        sub = pivot.loc[style]
        for algo in pivot.columns:
            ax.errorbar(sub.index, sub[algo], yerr=spread.loc[style][algo] if algo in spread.columns else None,
                        marker="o", color=farben[algo], label=algo, capsize=3)
        ax.set_title(style)
        ax.set_xticks(GROESSEN, [f"{m:.1f}x" for m in GROESSEN])
        ax.set_ylim(0, 100)
        ax.grid(alpha=0.3)
    axes[0].set_ylabel("Fluchtquote im Test in %")
    axes[-1].legend(fontsize=8)
    fig.suptitle("Monte Carlo vs. Q-Learning: Fluchtquote nach Grösse des Angreifers")
    plt.tight_layout()
    plt.savefig(os.path.join(folder, "vergleich_groesse.png"), dpi=150)

    # Grafik 2: Lernkurven MC vs. TD beim grössten Angreifer
    lk = pd.read_csv(os.path.join(folder, "lernkurve_vergleich.csv"))
    lk = lk[lk.mass_ratio == max(GROESSEN)].groupby(["style", "algo", "episode"])["success_rate"].mean().reset_index()
    fig, axes = plt.subplots(1, len(styles), figsize=(3.2 * len(styles), 3.4), sharey=True)
    for ax, style in zip(axes, styles):
        for algo in ("Q-Learning", "Monte Carlo"):
            r = lk[(lk["style"] == style) & (lk.algo == algo)]
            ax.plot(r.episode, r.success_rate * 100, color=farben[algo], label=algo)
        ax.set_title(f"{style}, {max(GROESSEN):.1f}x")
        ax.set_xlabel("Episoden")
        ax.grid(alpha=0.3)
    axes[0].set_ylabel("Fluchtquote im Training in %")
    axes[-1].legend(fontsize=8)
    plt.tight_layout()
    plt.savefig(os.path.join(folder, "lernkurven_mc_td.png"), dpi=150)
    print(f"\nGespeichert in {folder}/")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--style", default="KravMaga", help="Stil oder 'alle'")
    p.add_argument("--episodes", type=int, default=5000)
    p.add_argument("--explore", default="epsilon", choices=["epsilon", "softmax", "ucb"])
    p.add_argument("--calibrated", action="store_true", help="Modell mit echten Daten")
    p.add_argument("--test", type=int, default=150, help="Test-Episoden pro Notlage")
    p.add_argument("--modell", default="standard", choices=["standard", "classic", "norealism"])
    p.add_argument("--vergleich", action="store_true", help="MC vs. Q-Learning bei 1.0x / 1.5x / 1.8x")
    p.add_argument("--seeds", type=int, default=2, help="Anzahl Zufallsstarts im Vergleich")
    p.add_argument("--workers", type=int, default=os.cpu_count() or 1)
    p.add_argument("--budget", type=float, default=None, help="höchstens so viele Sekunden rechnen (Neustart macht weiter)")
    a = p.parse_args()
    kw = dict(calibrated=a.calibrated, model=a.modell)

    folder = os.path.join("results", "montecarlo" + ("_kalibriert" if a.calibrated else "")
                          + ("" if a.modell == "standard" else "_" + a.modell))
    os.makedirs(folder, exist_ok=True)
    if a.vergleich:
        vergleich(a.episodes, a.test, list(range(1, a.seeds + 1)), kw, folder, a.workers, a.budget)
        return

    styles = [s.name for s in Style] if a.style == "alle" else [a.style]
    curve, rows = [], []
    print(f"Monte Carlo (first-visit), {a.episodes} Episoden pro Stil, Modell={a.modell}\n\nStil          Zufall   Monte Carlo")
    for style in styles:
        Q = train(style, a.episodes, a.explore, curve=curve, **kw)
        rnd = evaluate(random_policy(), style, a.test, **kw)
        learned = evaluate(q_policy(Q), style, a.test, **kw)
        for sc in rnd:
            rows.append((style, sc, rnd[sc], learned[sc]))
        print(f"{style:<12} {np.mean(list(rnd.values())):6.0%}   {np.mean(list(learned.values())):6.0%}")
    with open(os.path.join(folder, "lernkurve.csv"), "w", newline="") as f:
        csv.writer(f).writerows([("style", "episode", "success_rate"), *curve])
    with open(os.path.join(folder, "ergebnisse.csv"), "w", newline="") as f:
        csv.writer(f).writerows([("style", "scenario", "random", "learned"), *rows])
    print(f"\nGespeichert in {folder}/")


if __name__ == "__main__":
    main()

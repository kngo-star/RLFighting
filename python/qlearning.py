"""Tabellarisches Q-Learning auf der Gymnasium-Umgebung, so wie FrozenLake im Unterricht (Woche 6/7).

    Q(s,a) <- Q(s,a) + alpha * [ r + gamma * max_a' Q(s',a') - Q(s,a) ]

Start (im Ordner python/):
    python qlearning.py --style KravMaga                    # ein Stil, epsilon-greedy
    python qlearning.py --style alle --episodes 3000        # alle 15 Stile (ca. 15 Min.)
    python qlearning.py --style Karate --explore ucb        # andere Exploration (Woche 11): softmax | ucb
Ergebnis: results/qlearning/<explore>/ (lernkurve.csv, ergebnisse.csv)
"""
import argparse
import csv
import math
import os

import numpy as np

from selfdefense.env import SelfDefenseEnv
from selfdefense.evaluation import evaluate, random_policy
from selfdefense.techniques import NUM_TECHNIQUES, Style

ALPHA = 0.1    # Lernrate
GAMMA = 0.99   # Diskontfaktor


# ---------------------------------------------------------------- Zustand: 648 Stufen (Feature Engineering)
def state_of(sim):
    """Griff (6) x Abstand (3) x Gesundheit (3) x Angreifer (3) x Rücken an der Wand (2) x am Boden (2)."""
    distance = 0 if sim.distance < 1 else 1 if sim.distance < 2 else 2
    health = 0 if sim.def_health > 0.66 else 1 if sim.def_health > 0.33 else 2
    attacker = 2 if sim.att_down > 0 else 1 if sim.att_stun > 0 else 0
    wall = int(sim.space_behind() < 0.5)
    grounded = int(sim.def_grounded)
    return ((((int(sim.grip) * 3 + distance) * 3 + health) * 3 + attacker) * 2 + wall) * 2 + grounded


NUM_STATES = 6 * 3 * 3 * 3 * 2 * 2


# ---------------------------------------------------------------- Aktion wählen (Exploration vs. Exploitation)
def best(Q, s, allowed, rng):
    values = Q[s, allowed]
    return int(rng.choice(allowed[values == values.max()]))   # Gleichstand zufällig auflösen


def choose(Q, N, s, allowed, explore, epsilon, rng):
    if explore == "softmax":                       # gute Aktionen öfter, Temperatur sinkt
        q = Q[s, allowed]
        p = np.exp((q - q.max()) / max(epsilon, 1e-3))
        return int(rng.choice(allowed, p=p / p.sum()))
    if explore == "ucb":                           # Bonus für selten probierte Aktionen
        untried = allowed[N[s, allowed] == 0]
        if len(untried):
            return int(rng.choice(untried))
        total = N[s, allowed].sum()
        return int(allowed[np.argmax(Q[s, allowed] + 0.5 * np.sqrt(math.log(total) / N[s, allowed]))])
    if rng.random() < epsilon:                     # epsilon-greedy
        return int(rng.choice(allowed))
    return best(Q, s, allowed, rng)


# ---------------------------------------------------------------- Training (Schleife aus Woche 7)
def train(style, episodes, explore="epsilon", seed=1, curve=None, **env_kwargs):
    env = SelfDefenseEnv(style, seed=seed, **env_kwargs)
    rng = np.random.default_rng(seed)
    Q = np.zeros((NUM_STATES, NUM_TECHNIQUES))     # 1. Q-Tabelle mit 0 starten
    N = np.zeros((NUM_STATES, NUM_TECHNIQUES))
    wins = 0
    for ep in range(1, episodes + 1):
        epsilon = max(0.05, 1 - ep / (0.8 * episodes))   # viel ausprobieren am Anfang, wenig am Ende
        env.reset(seed=seed * 1_000_000 + ep)
        s = state_of(env.sim)                            # 2. Zustand beobachten
        done = False
        while not done:
            allowed = np.flatnonzero(env.action_masks())
            a = choose(Q, N, s, allowed, explore, epsilon, rng)          # 3. Aktion wählen
            _, r, term, trunc, info = env.step(a)                         # 4. ausführen + Reward
            s2 = state_of(env.sim)
            done = term or trunc
            future = 0.0 if done else Q[s2, np.flatnonzero(env.action_masks())].max()
            Q[s, a] += ALPHA * (r + GAMMA * future - Q[s, a])             # 5. Q-Wert aktualisieren
            N[s, a] += 1
            s = s2
        wins += info["success"]
        if curve is not None and ep % 250 == 0:
            curve.append((Style[style].name if isinstance(style, str) else Style(style).name, ep, wins / 250))
            wins = 0
    return Q


def q_policy(Q, rng=None):
    rng = rng or np.random.default_rng(0)
    return lambda env, obs: best(Q, state_of(env.sim), np.flatnonzero(env.action_masks()), rng)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--style", default="KravMaga", help="Stil oder 'alle'")
    p.add_argument("--episodes", type=int, default=5000)
    p.add_argument("--explore", default="epsilon", choices=["epsilon", "softmax", "ucb"])
    p.add_argument("--calibrated", action="store_true", help="Modell mit echten Daten")
    p.add_argument("--test", type=int, default=150, help="Test-Episoden pro Notlage")
    p.add_argument("--modell", default="standard", choices=["standard", "classic", "norealism"],
                   help="standard = Stand Dezember 2026 (wie Unity), classic = vor Dezember 2026")
    a = p.parse_args()
    kw = dict(calibrated=a.calibrated, model=a.modell)

    styles = [s.name for s in Style] if a.style == "alle" else [a.style]
    folder = os.path.join("results", "qlearning", a.explore + ("_kalibriert" if a.calibrated else "")
                          + ("" if a.modell == "standard" else "_" + a.modell))
    os.makedirs(folder, exist_ok=True)
    curve, rows = [], []
    print(f"Q-Learning, {a.episodes} Episoden pro Stil, Exploration={a.explore}, Modell={a.modell}\n\nStil          Zufall   Q-Learning")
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

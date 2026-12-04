"""Advantage Actor-Critic (A2C), selbst geschrieben nach den Folien von Woche 12.

    Actor   pi(a|s, theta)  entscheidet:  Zustand rein, Wahrscheinlichkeit pro Technik raus
    Critic  V(s, w)         bewertet:     wie viel Reward ist von hier aus noch zu erwarten?

    n-Schritt-Return   G = r_t + g*r_t+1 + ... + g^(n-1)*r_t+n-1 + g^n * V(s_t+n)
    Advantage          A = G - V(s_t)                  (besser oder schlechter als erwartet?)
    Critic-Update      w     <- w     + alpha_w     * A * grad V(s_t)          (Schätzung an G annähern)
    Actor-Update       theta <- theta + alpha_theta * A * grad log pi(a_t|s_t) (gute Technik öfter)

Mit --n wählt man die Variante aus den Folien:
    --n 1    Actor-Critic mit 1-Schritt-TD (Folie «REINFORCE + Advantage», Update nach jeder Entscheidung)
    --n 5    A2C mit n-Schritt-TD (Standard, Folie «Advantage Actor-Critic»)
    --n 0    REINFORCE mit Baseline: wartet bis Episodenende (Monte Carlo), V(s) ist nur die Baseline

Unterschied zu PPO in train.py: PPO ist auch Actor-Critic, verhindert aber mit dem Clipping zu grosse Schritte
und nutzt dieselben Daten mehrmals (Folien 6-9). A2C macht pro Datenstück genau einen Schritt.

Start (im Ordner python/):
    python a2c.py --style KravMaga                 # ca. 3-5 Min.
    python a2c.py --style KravMaga --n 0           # REINFORCE mit Baseline zum Vergleich
    python a2c.py --style alle --steps 100000      # alle 15 Stile
Ergebnis: results/a2c/ bzw. results/a2c_n1/, results/reinforce_baseline/ (ergebnisse.csv, lernkurve.csv)
"""
import argparse
import csv
import os

import numpy as np
import torch
from torch import nn

from selfdefense.env import SelfDefenseEnv
from selfdefense.evaluation import evaluate, random_policy
from selfdefense.techniques import NUM_TECHNIQUES, Style

GAMMA = 0.99          # Diskontfaktor
ALPHA_THETA = 3e-4    # Schrittweite Actor
ALPHA_W = 1e-3        # Schrittweite Critic (lernt schneller, damit die Baseline brauchbar ist)
ENTROPY = 0.01        # kleiner Bonus für Ausprobieren, sonst legt sich der Actor zu früh fest


def mlp(inputs, outputs):
    return nn.Sequential(nn.Linear(inputs, 128), nn.Tanh(), nn.Linear(128, 128), nn.Tanh(), nn.Linear(128, outputs))


class ActorCritic:
    """Zwei getrennte Netze, wie in den Folien: Parameter theta (Actor) und w (Critic)."""

    def __init__(self, obs_size, seed):
        torch.manual_seed(seed)
        self.actor = mlp(obs_size, NUM_TECHNIQUES)      # pi(a|s, theta)
        self.critic = mlp(obs_size, 1)                  # V(s, w)
        self.opt_actor = torch.optim.Adam(self.actor.parameters(), lr=ALPHA_THETA)
        self.opt_critic = torch.optim.Adam(self.critic.parameters(), lr=ALPHA_W)

    def dist(self, obs, mask):
        """Wahrscheinlichkeiten nur über erlaubte Techniken (Action Masking)."""
        logits = self.actor(obs).masked_fill(~mask, -1e9)
        return torch.distributions.Categorical(logits=logits)

    def value(self, obs):
        with torch.no_grad():
            return float(self.critic(torch.as_tensor(obs)).squeeze())

    def act(self, obs, mask, rng):
        with torch.no_grad():
            p = self.dist(torch.as_tensor(obs), torch.as_tensor(mask)).probs.numpy().astype(np.float64)
        return int(rng.choice(len(p), p=p / p.sum()))  # Aktion aus den Wahrscheinlichkeiten ziehen

    def greedy(self, obs, mask):
        with torch.no_grad():
            return int(self.dist(torch.as_tensor(obs), torch.as_tensor(mask)).probs.argmax())

    def update(self, obs, masks, actions, returns):
        """Ein Lernschritt für einen Block von Entscheidungen mit fertig berechneten Returns G."""
        obs, masks = torch.as_tensor(np.array(obs)), torch.as_tensor(np.array(masks))
        actions, returns = torch.as_tensor(actions), torch.as_tensor(returns, dtype=torch.float32)

        values = self.critic(obs).squeeze(-1)
        advantage = returns - values                                  # A = G - V(s)

        critic_loss = advantage.pow(2).mean()                         # Critic: Schätzung an G annähern
        self.opt_critic.zero_grad()
        critic_loss.backward()
        self.opt_critic.step()

        d = self.dist(obs, masks)
        actor_loss = -(d.log_prob(actions) * advantage.detach()).mean() - ENTROPY * d.entropy().mean()
        self.opt_actor.zero_grad()                                    # Actor: mehr oder weniger von dieser Aktion
        actor_loss.backward()
        self.opt_actor.step()


def n_step_returns(rewards, bootstrap, n):
    """G_t für jeden Schritt im Block. bootstrap = V(s) nach dem Block (0, wenn die Episode wirklich zu Ende ist).
    Bei n=0 (Monte Carlo) ist der Block die ganze Episode und bootstrap ist 0."""
    G, out = bootstrap, []
    for r in reversed(rewards):
        G = r + GAMMA * G
        out.append(G)
    return out[::-1]


# ---------------------------------------------------------------- Training (Schleife aus den Folien)
def train(style, steps, n=5, seed=1, curve=None, **env_kwargs):
    env = SelfDefenseEnv(style, seed=seed, **env_kwargs)
    rng = np.random.default_rng(seed)
    agent = ActorCritic(env.observation_space.shape[0], seed)      # 1. theta und w zufällig starten
    name = Style[style].name if isinstance(style, str) else Style(style).name
    obs, _ = env.reset(seed=seed * 1_000_000)
    buf_obs, buf_mask, buf_act, buf_rew = [], [], [], []
    episode, window = 0, []
    for t in range(1, steps + 1):
        mask = env.action_masks()
        a = agent.act(obs, mask, rng)                                   # 2. Actor wählt Technik
        obs2, r, term, trunc, info = env.step(a)                        # 3. ausführen, Reward + neuer Zustand
        buf_obs.append(obs); buf_mask.append(mask); buf_act.append(a); buf_rew.append(r)
        done = term or trunc
        if done or (n > 0 and len(buf_rew) == n):
            # Bei echtem Ende (Flucht/Niederlage) gibt es keine Zukunft. Bei Zeitablauf und mitten in der
            # Episode schätzt der Critic den Rest: das ist der TD-Teil.
            bootstrap = 0.0 if term else agent.value(obs2)
            agent.update(buf_obs, buf_mask, buf_act, n_step_returns(buf_rew, bootstrap, n))   # 4. + 5. Updates
            buf_obs, buf_mask, buf_act, buf_rew = [], [], [], []
        obs = obs2
        if done:
            episode += 1
            window.append(info["success"])
            if curve is not None and len(window) == 200:
                curve.append((name, t, float(np.mean(window))))
                window = []
            obs, _ = env.reset(seed=seed * 1_000_000 + episode)
    return agent


def a2c_policy(agent):
    """Gelernte Strategie ohne Zufall: die wahrscheinlichste erlaubte Technik."""
    return lambda env, obs: agent.greedy(obs, env.action_masks())


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--style", default="KravMaga", help="Stil oder 'alle'")
    p.add_argument("--steps", type=int, default=150_000, help="Entscheidungen im Training pro Stil")
    p.add_argument("--n", type=int, default=5, help="n-Schritt-TD; 1 = ein Schritt, 0 = REINFORCE mit Baseline")
    p.add_argument("--calibrated", action="store_true", help="Modell mit echten Daten")
    p.add_argument("--exclude", default="", help="Techniken ausschliessen, z. B. FaceStrike,EyePoke")
    p.add_argument("--test", type=int, default=200, help="Test-Episoden pro Notlage")
    p.add_argument("--seed", type=int, default=1)
    a = p.parse_args()

    torch.set_num_threads(1)   # kleine Netze: ein Kern ist hier schneller
    styles = [s.name for s in Style] if a.style == "alle" else [a.style]
    env_kwargs = dict(calibrated=a.calibrated, excluded=tuple(x for x in a.exclude.split(",") if x))
    label = "reinforce_baseline" if a.n == 0 else "a2c" if a.n == 5 else f"a2c_n{a.n}"
    folder = os.path.join("results", label + ("_kalibriert" if a.calibrated else ""))
    os.makedirs(folder, exist_ok=True)

    curve, rows = [], []
    print(f"{label}, {a.steps} Schritte pro Stil\n\nStil          Zufall   A2C")
    for style in styles:
        agent = train(style, a.steps, a.n, a.seed, curve, **env_kwargs)
        rnd = evaluate(random_policy(), style, a.test, **env_kwargs)
        learned = evaluate(a2c_policy(agent), style, a.test, **env_kwargs)
        for sc in rnd:
            rows.append((style, sc, rnd[sc], learned[sc]))
        print(f"{style:<12} {np.mean(list(rnd.values())):6.0%}   {np.mean(list(learned.values())):6.0%}", flush=True)

    with open(os.path.join(folder, "lernkurve.csv"), "w", newline="") as f:
        csv.writer(f).writerows([("style", "step", "success_rate"), *curve])
    with open(os.path.join(folder, "ergebnisse.csv"), "w", newline="") as f:
        csv.writer(f).writerows([("style", "scenario", "random", "learned"), *rows])
    print(f"\nGespeichert in {folder}/")


if __name__ == "__main__":
    main()

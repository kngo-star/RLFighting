"""Training mit Stable-Baselines3: PPO (mit Action Masking) und DQN.

PPO  = policy-basiert, Actor-Critic (Woche 9/11). Wir nutzen MaskablePPO aus sb3-contrib: Das Netz darf nur
       Techniken wählen, die der Stil hat und die in der Lage möglich sind (wie Action Masking in Unity).
DQN  = Deep Q-Learning (Woche 9): Q-Funktion als neuronales Netz, Replay Buffer, Target-Netz.
       Standard-DQN kennt keine Maske und lernt hier kaum etwas. Deshalb MaskedDQN (selfdefense/masked_dqn.py).

Start (im Ordner python/):
    python train.py --algo ppo --style KravMaga                 # ca. 3-5 Min.
    python train.py --algo dqn --style KravMaga
    python train.py --algo ppo --style alle --steps 100000      # alle 15 Stile
    python train.py --algo ppo --style Mixed --exclude FaceStrike,EyePoke,Bite,Headbutt
Ergebnis: results/<algo>/ (ergebnisse.csv, lernkurve.csv) und models/<algo>_<Stil>.zip
Lernkurve live:  tensorboard --logdir results/tensorboard
"""
import argparse
import csv
import os

import numpy as np
from sb3_contrib import MaskablePPO
from stable_baselines3.common.callbacks import BaseCallback
from stable_baselines3.common.monitor import Monitor

from selfdefense.env import SelfDefenseEnv
from selfdefense.evaluation import evaluate, random_policy, sb3_policy
from selfdefense.masked_dqn import MaskedDQN
from selfdefense.techniques import Style


class SuccessCurve(BaseCallback):
    """Schreibt die Fluchtquote im Training mit (Lernkurve), gemittelt über 200 Episoden."""

    def __init__(self, style, rows):
        super().__init__()
        self.style, self.rows, self.window = style, rows, []

    def _on_step(self):
        for info in self.locals["infos"]:
            if "episode" in info:
                self.window.append(info["success"])
                if len(self.window) == 200:
                    self.rows.append((self.style, self.num_timesteps, np.mean(self.window)))
                    self.logger.record("rollout/fluchtquote", np.mean(self.window))
                    self.window = []
        return True


try:
    import tensorboard  # noqa: F401  (optional: nur für die Live-Lernkurve)
    TB = "results/tensorboard"
except ImportError:
    TB = None


def make_model(algo, env, seed):
    if algo == "ppo":
        # gleiche Werte wie config/selfdefense_ppo.yaml in Unity, wo sinnvoll
        return MaskablePPO("MlpPolicy", env, learning_rate=3e-4, n_steps=2048, batch_size=256, n_epochs=4,
                           gamma=0.99, gae_lambda=0.95, clip_range=0.2, ent_coef=0.005,
                           policy_kwargs=dict(net_arch=[256, 256]), seed=seed, verbose=0,
                           tensorboard_log=TB)
    return MaskedDQN("MlpPolicy", env, learning_rate=1e-4, buffer_size=100_000, learning_starts=2_000, batch_size=128,
               gamma=0.99, train_freq=4, target_update_interval=1_000, exploration_fraction=0.4,
               exploration_final_eps=0.05, policy_kwargs=dict(net_arch=[256, 256]), seed=seed, verbose=0,
               tensorboard_log=TB)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--algo", default="ppo", choices=["ppo", "dqn"])
    p.add_argument("--style", default="KravMaga", help="Stil oder 'alle'")
    p.add_argument("--steps", type=int, default=150_000, help="Entscheidungen im Training pro Stil")
    p.add_argument("--calibrated", action="store_true", help="Modell mit echten Daten")
    p.add_argument("--exclude", default="", help="Techniken ausschliessen, z. B. FaceStrike,EyePoke")
    p.add_argument("--test", type=int, default=200, help="Test-Episoden pro Notlage")
    p.add_argument("--seed", type=int, default=1)
    a = p.parse_args()

    styles = [s.name for s in Style] if a.style == "alle" else [a.style]
    excluded = tuple(x for x in a.exclude.split(",") if x)
    env_kwargs = dict(calibrated=a.calibrated, excluded=excluded)
    folder = os.path.join("results", a.algo + ("_kalibriert" if a.calibrated else ""))
    os.makedirs(folder, exist_ok=True)
    os.makedirs("models", exist_ok=True)

    curve, rows = [], []
    print(f"{a.algo.upper()}, {a.steps} Schritte pro Stil\n\nStil          Zufall   {a.algo.upper()}")
    for style in styles:
        env = Monitor(SelfDefenseEnv(style, seed=a.seed, **env_kwargs), info_keywords=("success",))
        model = make_model(a.algo, env, a.seed)
        model.learn(a.steps, callback=SuccessCurve(style, curve), tb_log_name=f"{a.algo}_{style}")
        model.save(os.path.join("models", f"{a.algo}_{style}"))

        rnd = evaluate(random_policy(), style, a.test, **env_kwargs)
        learned = evaluate(sb3_policy(model, masked=a.algo == "ppo"), style, a.test, **env_kwargs)
        for sc in rnd:
            rows.append((style, sc, rnd[sc], learned[sc]))
        print(f"{style:<12} {np.mean(list(rnd.values())):6.0%}   {np.mean(list(learned.values())):6.0%}", flush=True)

    with open(os.path.join(folder, "lernkurve.csv"), "w", newline="") as f:
        csv.writer(f).writerows([("style", "step", "success_rate"), *curve])
    with open(os.path.join(folder, "ergebnisse.csv"), "w", newline="") as f:
        csv.writer(f).writerows([("style", "scenario", "random", "learned"), *rows])
    print(f"\nGespeichert in {folder}/ und models/")


if __name__ == "__main__":
    main()

"""Test einer Strategie: Fluchtquote pro Notlage, mit eigenen Zufallszahlen (getrennt vom Training)."""
import numpy as np

from .env import SelfDefenseEnv
from .techniques import Scenario


def evaluate(policy, style, episodes_per_scenario=200, seed=10_000, **env_kwargs):
    """policy(env, obs) -> Aktion. Gibt {Szenario: Fluchtquote} zurück."""
    env = SelfDefenseEnv(style, seed=seed, **env_kwargs)
    rates = {}
    for sc in Scenario:
        wins = 0
        for ep in range(episodes_per_scenario):
            obs, _ = env.reset(seed=seed + 1000 * int(sc) + ep, options={"scenario": int(sc)})
            done = False
            while not done:
                obs, _, term, trunc, info = env.step(policy(env, obs))
                done = term or trunc
            wins += info["success"]
        rates[sc.name] = wins / episodes_per_scenario
    return rates


def random_policy(rng=None):
    """Vergleich: zufällige erlaubte Technik."""
    rng = rng or np.random.default_rng(0)
    return lambda env, obs: int(rng.choice(np.flatnonzero(env.action_masks())))


def sb3_policy(model, masked):
    """Gelernte Strategie eines Stable-Baselines3-Modells (ohne Exploration)."""
    if masked:
        return lambda env, obs: int(model.predict(obs, action_masks=env.action_masks(), deterministic=True)[0])
    return lambda env, obs: int(model.predict(obs, deterministic=True)[0])

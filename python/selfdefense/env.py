"""Gymnasium-Umgebung für die Kampfsimulation (wie Woche 10: reset, step, terminated, truncated).

Aktion:      eine Technik (Discrete(59), 0 = keine Technik; mit model="classic" sind nur die ersten 28 erlaubt).
             Die Bewegung macht eine feste Regel: weg vom Angreifer, an der Wand seitlich ausweichen.
Beobachtung: 90 Zahlen zwischen -1 und 1: Szenario (6), Griff (6), Zustand (19: Grösse, Kraft, Gesundheit,
             Ausdauer, Boden, Angreifer benommen/am Boden, Abstand, Wand, Zeit ...) und die Maske (59: welche
             Techniken gerade erlaubt sind). Wie die Observations in DefenderAgent.cs, aber ohne Stil (pro Stil
             trainiert). Die Maske steht am Ende, damit DQN sie im Replay Buffer mitspeichert (masked_dqn.py).
Modell:      model="standard" (Stand Dezember 2026, wie config/*.yaml: voller Katalog, Stärken pro Stil, Realismus),
             "classic" (vor Dezember 2026) oder "norealism"; experience = Kurs / Fortgeschritten / Experte.
Reward:      gleiche Werte wie in DefenderAgent.cs (Flucht +1, Griff gelöst +0.2, Schaden -0.5 pro Einheit ...).
Ein Schritt: dauert, bis die gewählte Technik fertig ist (mindestens 0.1 s). So entscheidet der Agent nur,
             wenn er wirklich etwas wählen kann.
Action Masking: action_masks() gibt an, welche Techniken der Stil hat und in der Lage möglich sind
             (MaskablePPO und MaskedDQN nutzen das). Wird trotzdem eine unmögliche Technik gewählt, passiert nichts.
"""
import gymnasium as gym
import numpy as np
from gymnasium import spaces

from .simulation import CombatSimulation, default_strength_ratio, make_settings
from .techniques import INDEX, NUM_TECHNIQUES, TECHNIQUES, Grip, Move, Scenario, Style

DT = 0.02             # Sekunden pro Simulationsschritt (wie Time.fixedDeltaTime in Unity)
TICKS = 5             # 5 x 0.02 s = 0.1 s pro Entscheidung (wie in Unity)

MASK_SIZE = NUM_TECHNIQUES
OBS_SIZE = 31 + MASK_SIZE

REWARDS = dict(escape=1.0, grip_released=0.2, knockdown=0.1, incapacitated=0.3, damage_per_unit=0.5,
               position_worsened=0.3, position_improved=0.1, fail=1.0, per_decision=0.001)


def reward_from(e, w=REWARDS):
    r = -w["per_decision"]
    r -= w["damage_per_unit"] * e.damage_taken
    r += w["grip_released"] * e.grips_released
    r += w["knockdown"] * e.knockdowns
    r += w["incapacitated"] * e.incapacitated
    r -= w["position_worsened"] * e.position_worsened
    r += w["position_improved"] * e.position_improved
    r += w["escape"] * e.success
    r -= w["fail"] * e.failed
    return r


class SelfDefenseEnv(gym.Env):
    """Eine Episode = eine Notlage. Endet mit Flucht oder Niederlage (terminated) oder nach 30 s (truncated)."""

    metadata = {"render_modes": ["ansi"]}

    def __init__(self, style="Mixed", scenario=None, calibrated=False, mass_range=(1.0, 1.8),
                 techniques=None, excluded=(), seed=None, model="standard", experience=None):
        super().__init__()
        self.style = Style[style] if isinstance(style, str) else Style(style)
        self.fixed_scenario = None if scenario is None else (Scenario[scenario] if isinstance(scenario, str) else Scenario(scenario))
        self.mass_range = mass_range
        # Optional: nur bestimmte Techniken erlauben (z. B. die eines Firmenkurses)
        self.only = None if techniques is None else {INDEX[n] for n in techniques} | {0}
        self.excluded = {INDEX[n] for n in excluded}
        self.sim = CombatSimulation(seed, make_settings(model, calibrated, experience))
        self.action_space = spaces.Discrete(NUM_TECHNIQUES)
        self.observation_space = spaces.Box(-1.0, 1.0, shape=(OBS_SIZE,), dtype=np.float32)

    # ---------------------------------------------------------------- Gymnasium-Schnittstelle
    def reset(self, seed=None, options=None):
        super().reset(seed=seed)
        if seed is not None:
            self.sim.rng.seed(seed)
        rng = self.np_random
        scenario = self.fixed_scenario if self.fixed_scenario is not None else Scenario(int(rng.integers(6)))
        if options and "scenario" in options:
            scenario = Scenario(options["scenario"])
        mass = float(rng.uniform(*self.mass_range))
        self.sim.reset(scenario, self.style, mass, default_strength_ratio(mass))
        self.sim.consume_events()
        return self._obs(), {"scenario": scenario.name, "mass_ratio": mass}

    def step(self, action):
        sim = self.sim
        technique = int(action) if self._allowed(int(action)) else 0
        reward = 0.0
        while True:
            move = Move.StrafeLeft if sim.space_behind() < 0.5 else Move.Away
            sim.apply_decision(move, technique)
            technique = 0                      # weitere Teilschritte: die Technik läuft noch
            for _ in range(TICKS):
                if sim.done:
                    break
                sim.tick(DT)
            reward += reward_from(sim.consume_events())
            if sim.done or sim.def_busy <= 0:
                break
        timeout = sim.done and sim.end_reason == "Zeit abgelaufen"
        terminated = sim.done and not timeout
        info = {"success": sim.success, "end_reason": sim.end_reason}
        return self._obs(), reward, terminated, timeout, info

    def action_masks(self):
        """True = Technik ist erlaubt (Stil, Lage, Distanz, Ausdauer, ggf. Kurs)."""
        return np.array([self._allowed(i) for i in range(NUM_TECHNIQUES)], dtype=bool)

    def render(self):
        s = self.sim
        return (f"t={s.time:4.1f}s Griff={Grip(s.grip).name:<8} Abstand={s.distance:3.1f}m "
                f"Gesundheit={s.def_health:4.2f} Angreifer benommen={s.att_stun:3.1f}s")

    # ---------------------------------------------------------------- Hilfen
    def _allowed(self, i):
        if i == 0:
            return True
        if i in self.excluded or (self.only is not None and i not in self.only):
            return False
        return self.sim.is_available(i)

    def _obs(self):
        s = self.sim
        h = s.S.arena_half_size
        grip = np.zeros(6, dtype=np.float32)
        grip[int(s.grip)] = 1
        scenario = np.zeros(6, dtype=np.float32)
        scenario[int(s.scenario)] = 1
        rest = [
            s.mass_ratio - 1, (s.strength_ratio - 1) / 1.5,
            s.def_health, s.def_stamina, float(s.def_grounded), min(1.0, s.def_busy), float(s.def_guard > 0),
            s.grip_strength, min(1.0, s.att_stun / 3), min(1.0, s.att_balance), min(1.0, s.att_down / 3), s.att_damage,
            (s.ax - s.dx) / (2 * h), (s.az - s.dz) / (2 * h), min(1.0, s.distance / s.S.escape_distance),
            s.dx / h, s.dz / h, min(1.0, s.space_behind() / (2 * h)),
            min(1.0, s.time / s.S.max_episode_time),
        ]
        # 6 Szenario + 6 Griff + 19 Zustand + 59 Maske = 90
        obs = np.concatenate([scenario, grip, np.array(rest, dtype=np.float32), self.action_masks().astype(np.float32)])
        return np.clip(obs, -1, 1).astype(np.float32)

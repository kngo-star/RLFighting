"""Die Kampfsimulation = die Umgebung (übersetzt aus CombatSimulation.cs, Stand Dezember 2026).

Eine kleinere Person startet in einer Notlage. Ein skriptgesteuerter, grösserer Angreifer hält fest,
schlägt, drückt an die Wand oder bringt zu Boden. Die kleinere Person wählt Techniken und Bewegungen.
Ziel: Griff lösen und mindestens 3 m Abstand gewinnen (Flucht).

Gleiche Regeln wie in Unity. Weggelassen ist nur, was in Unity der Darstellung dient (Trefferanimationen,
Verletzungsfarben des Angreifers). Die Verletzungen der kleineren Person an Armen und Beinen werden nur geführt, wenn
der Schalter injuries an ist (dort wirken sie auf Techniken und Tempo).

Schalter wie in C# (Settings.Defaults, config/*.yaml): erweiterter Katalog, Stärken pro Stil und die sechs
Realismus-Erweiterungen sind Standard. Settings.classic() rechnet wie vor Dezember 2026 und zieht dieselben
Zufallszahlen in derselben Reihenfolge wie die alte Python-Version. Seit 11.12.2026 runden die Zeitzähler wie C# auf
float (siehe _f32); ältere Python-Ergebnisse lassen sich darum nur mit dem Code-Stand von damals genau nachrechnen.
"""
import math
import random
import struct
from dataclasses import dataclass

from . import calibration as cal
from .techniques import (HARD_GROUND_CHANCE, HARD_GROUND_STRIKE_FACTOR, HARD_GROUND_TAKEDOWN_DAMAGE, freeze_max,
                         is_sensitive, stress_slowdown)
from .techniques import (ATTACKER_PROFILES, CLOTHING_CHANCE, CLOTHING_RELEASE_FACTOR, CORRIDOR_CHANCE,
                         CORRIDOR_HALF_WIDTH, INDEX, INJURY_EFFECT, INJURY_SPEED, TECHNIQUES, AttackerKind, BodyPart,
                         Context, Defense, Experience, Grip, Move, Region, Scenario, Style, TechniqueClass,
                         accuracy_penalty, allowed, class_of, defense_of, draw_attacker, force_damage,
                         force_skill_factor, is_strike_class, predictability, skill_accuracy, skill_effect,
                         skill_level, skill_scale)


@dataclass
class Settings:
    arena_half_size: float = 4.0
    escape_distance: float = 3.0     # ab diesem Abstand ist die Flucht gelungen
    max_episode_time: float = 30.0   # Sekunden
    defender_speed: float = 3.5      # m/s
    attacker_speed: float = 3.0
    release_recovery: float = 0.6    # s, die der Angreifer nach einem gelösten Griff braucht
    grab_reach: float = 1.0
    attacker_strike_damage: float = 0.07
    attacker_base_hit_chance: float = 0.55
    choke_damage_per_second: float = 0.035
    takedown_chance: float = 0.12
    wall_drive_speed: float = 0.6
    mass_scaling_floor: float = 0.0  # Sensitivität: Mindest-Abhängigkeit von der Grösse
    strength_scaling_floor: float = 0.0
    dirty_tricks_for_all: bool = False
    calibrated: bool = False         # True = Zahlen aus echten Daten (siehe calibration.py)
    strength_composition: float = 1.0
    # ---- Dezember 2026 (Standard an, wie Settings.Defaults in CombatSimulation.cs)
    extended_techniques: bool = True  # voller Technik-Katalog pro Stil
    style_skills: bool = True         # Stärken und Verteidigung pro Stil (MODELL.md 3b)
    force_data: bool = True           # Schaden aus gemessenen Kraftverhältnissen (3c)
    stress: bool = True               # Angst/Adrenalin: komplexe Techniken gelingen schlechter
    experience: Experience = Experience.Experte
    attacker_types: bool = True       # Angreifer untrainiert / betrunken / kampferfahren
    injuries: bool = True             # verletzte Arme/Beine schwächen Techniken und Tempo
    environment_variation: bool = True  # Griff in die Kleidung (enger Gang seit 7.12.2026 aus)
    # ---- Realismus 2 (7.12.2026, Standard aus, wie CombatSimulation.cs; Modell "realistisch" schaltet sie ein)
    freeze: bool = False              # Schrecksekunde am Anfang, unter Stress langsamer
    hard_ground: bool = False         # harter Boden in 50 % der Episoden
    parameter_noise: float = 0.0      # Streuung unsicherer Annahmen pro Episode (0.3 = ±30 %)

    @classmethod
    def classic(cls, **kw):
        """Modell vor Dezember 2026 (ursprünglicher Katalog, keine Stärken, kein Realismus)."""
        base = dict(extended_techniques=False, style_skills=False)
        base.update(cls.norealism_flags())
        base.update(kw)
        return cls(**base)

    @staticmethod
    def norealism_flags():
        return dict(force_data=False, stress=False, experience=Experience.Experte, attacker_types=False,
                    injuries=False, environment_variation=False)

    def describe(self):
        if not self.extended_techniques and not self.style_skills and not self.any_realism():
            return "ursprüngliches Modell (classic)"
        on = [n for n in ("force_data", "stress", "attacker_types", "injuries", "environment_variation") if getattr(self, n)]
        return (f"Katalog {'voll' if self.extended_techniques else 'ursprünglich'}, "
                f"Stärken pro Stil {'an' if self.style_skills else 'aus'}, Realismus: {', '.join(on) or 'aus'}, "
                f"Erfahrung {Experience(self.experience).name}")

    def any_realism(self):
        return (self.force_data or self.stress or self.attacker_types or self.injuries or self.environment_variation
                or self.experience != Experience.Experte)


@dataclass
class Events:
    """Was seit dem letzten Abholen passiert ist. Daraus berechnet die Umgebung den Reward."""
    damage_taken: float = 0.0
    grips_released: int = 0
    knockdowns: int = 0
    incapacitated: bool = False
    position_worsened: int = 0
    position_improved: int = 0
    success: bool = False
    failed: bool = False


def _clamp01(v):
    return 0.0 if v < 0 else (1.0 if v > 1 else v)


def _logit(p):
    p = min(0.99, max(0.01, p))
    return math.log(p / (1 - p))


def _logistic(x):
    return 1.0 / (1.0 + math.exp(-x))


LYING_MARGIN = 1.0


_F32 = struct.Struct("f")


def _f32(x):
    """Auf float (32 Bit) runden, wie C# (Unity) rechnet. Nötig bei den Zeitzählern (Dauer einer Technik, Betäubung,
    Angreifer am Boden, Spielzeit): In C# braucht eine Technik mit 0.3 s wegen der Rundung 16 statt 15 Ticks à 0.02 s
    und verpasst damit eine ganze Entscheidung (0.1 s). Ohne diese Rundung war Python bei Schlägen mit 0.3 s Dauer
    (Haken, Leberhaken, Ellbogen) deutlich zu optimistisch (Abgleich: python/abgleich_spur.py, 11.12.2026)."""
    return _F32.unpack(_F32.pack(x))[0]

DEF_RADIUS = 0.28
_STAND_UP = INDEX["StandUp"]


class CombatSimulation:
    def __init__(self, seed=None, settings=None):
        self.rng = random.Random(seed)
        self.S = settings or Settings()
        self.done = True
        self.half_x = self.half_z = self.S.arena_half_size
        self.freeze_left, self.hard_surface = 0.0, False
        self.noise_stress = self.noise_attacker_hit = self.noise_takedown = 1.0
        self.sensitive_floor, self.sensitive_effect = 0.0, 1.0

    def R(self, a=0.0, b=1.0):
        return a + (b - a) * self.rng.random()

    def consume_events(self):
        e, self.ev = self.ev, Events()
        return e

    # ------------------------------------------------------------------ Reset
    def reset(self, scenario: Scenario, style: Style, mass_ratio: float, strength_ratio: float):
        S = self.S
        self.scenario, self.style = Scenario(scenario), Style(style)
        self.mass_ratio = max(1.0, mass_ratio)
        if S.calibrated:
            self.strength_upper = cal.strength_ratio(self.mass_ratio, Region.Upper, S.strength_composition)
            self.strength_lower = cal.strength_ratio(self.mass_ratio, Region.Lower, S.strength_composition)
            self.strength_ratio = self.strength_upper
        else:
            self.strength_ratio = self.strength_upper = self.strength_lower = max(1.0, strength_ratio)
        self.time = 0.0
        self.done = self.success = False
        self.end_reason = ""
        self.ev = Events()
        self.uses = [0] * len(TECHNIQUES)
        self.decisive_technique = 0
        self._last_effective = 0
        self._resolving = 0
        self._skill_scale = skill_scale(S.experience)
        self.defense = defense_of(self.style, self._skill_scale) if S.style_skills else Defense()
        self.def_part_damage = [0.0] * len(BodyPart)

        self.def_health, self.def_stamina, self.def_grounded = 1.0, 1.0, False
        self.def_busy, self.def_technique, self.def_guard = 0.0, 0, 0.0
        self.grip, self.grip_strength = Grip.None_, 0.0
        self.att_stun, self.att_balance, self.att_down, self.att_damage = 0.0, 1.0, 0.0, 0.0
        self.att_incapacitated = False
        self._att_timer = self.R(0.3, 0.7)
        self._pending_move = Move.Stay
        self._hit_roll = 1.0
        self._grip_dir = (0.0, 1.0)

        # Angreifer-Typ und Umgebung (nur ziehen, wenn eingeschaltet → sonst gleiche Zufallsfolge wie vorher)
        self.attacker = draw_attacker(self.R()) if S.attacker_types else AttackerKind.Untrainiert
        self.ap = ATTACKER_PROFILES[self.attacker]
        self.corridor = S.environment_variation and self.R() < CORRIDOR_CHANCE
        self.clothing_grip = S.environment_variation and self.R() < CLOTHING_CHANCE
        # Realismus 2 (nur ziehen, wenn eingeschaltet → sonst gleiche Zufallsfolge wie vorher)
        self.freeze_left = self.R(0.0, freeze_max(S.experience)) if S.freeze else 0.0
        self.hard_surface = S.hard_ground and self.R() < HARD_GROUND_CHANCE
        if S.parameter_noise > 0:
            u = S.parameter_noise
            self.noise_stress, self.noise_attacker_hit, self.noise_takedown = self.R(1 - u, 1 + u), self.R(1 - u, 1 + u), self.R(1 - u, 1 + u)
            self.sensitive_floor = self.R(0.0, 2 * u)
            self.sensitive_effect = self.R(max(0.0, 1 - 2 * u), 1.0)
        else:
            self.noise_stress = self.noise_attacker_hit = self.noise_takedown = self.sensitive_effect = 1.0
            self.sensitive_floor = 0.0
        self.half_z = S.arena_half_size
        self.half_x = min(S.arena_half_size, CORRIDOR_HALF_WIDTH) if self.corridor else S.arena_half_size

        h, hx = S.arena_half_size, self.half_x
        jx, jz = self.R(-1, 1), self.R(-1, 1)
        sc = self.scenario
        if sc == Scenario.WristGrab:
            self.dx, self.dz = jx, jz
            self.ax, self.az = self.dx, self.dz + 0.8
            self._set_grip(Grip.Wrist, self.R(0.75, 0.95))
        elif sc == Scenario.PinnedToWall:
            self.dx, self.dz = jx, -h + 0.3
            self.ax, self.az = self.dx, self.dz + 0.6
            self._set_grip(Grip.FrontPin, self.R(0.8, 1.0))
        elif sc == Scenario.BearHugBehind:
            self.dx, self.dz = jx, jz
            self.ax, self.az = self.dx, self.dz - 0.4
            self._set_grip(Grip.BearHug, self.R(0.8, 1.0))
        elif sc == Scenario.ChokeFront:
            self.dx, self.dz = jx, jz
            self.ax, self.az = self.dx, self.dz + 0.6
            self._set_grip(Grip.Choke, self.R(0.75, 0.95))
        elif sc == Scenario.GroundMount:
            self.dx, self.dz = jx, jz
            self.ax, self.az = self.dx, self.dz
            self.def_grounded = True
            self._set_grip(Grip.Mount, self.R(0.8, 1.0))
        else:  # CorneredStrikes
            self.dx, self.dz = -hx + 0.4, -h + 0.4
            self.ax, self.az = self.dx + 1.0 + self.R(0, 0.3), self.dz + 1.0 + self.R(0, 0.3)
        if self.corridor:
            self.dx, self.dz = self._clamp(self.dx, self.dz, LYING_MARGIN if self.def_grounded else DEF_RADIUS)
            self.ax, self.az = self._clamp(self.ax, self.az, self.att_radius)

    def _set_grip(self, g, strength):
        if self.grip == Grip.None_ and g != Grip.None_:
            vx, vz = self.ax - self.dx, self.az - self.dz
            n = math.hypot(vx, vz)
            self._grip_dir = (vx / n, vz / n) if n > 1e-3 else (0.0, 1.0)
        self.grip = g
        self.grip_strength = 0.0 if g == Grip.None_ else _clamp01(strength)

    # ------------------------------------------------------------------ Abfragen
    @property
    def distance(self):
        return math.hypot(self.ax - self.dx, self.az - self.dz)

    @property
    def att_radius(self):
        return 0.3 * self.mass_ratio ** 0.6

    def strength_for(self, region):
        if region == Region.Upper:
            return self.strength_upper
        if region == Region.Lower:
            return self.strength_lower
        return math.sqrt(self.strength_upper * self.strength_lower)

    def context(self):
        if self.def_grounded:
            return Context.GroundMount if self.grip == Grip.Mount else Context.GroundFree
        return {Grip.Wrist: Context.Wrist, Grip.FrontPin: Context.FrontPin, Grip.BearHug: Context.BearHug,
                Grip.Choke: Context.Choke, Grip.Mount: Context.GroundMount}.get(self.grip, Context.StandingFree)

    @property
    def can_move(self):
        return not self.done and self.grip == Grip.None_ and not self.def_grounded and self.def_busy <= 0 and self.freeze_left <= 0

    def is_available(self, index):
        """Action Masking: Technik gehört zum Stil, passt zur Lage, Distanz und Ausdauer reichen."""
        if index == 0:
            return True
        if self.done or self.def_busy > 0 or self.freeze_left > 0:
            return False
        t = TECHNIQUES[index]
        if not allowed(t, self.style, self.S.dirty_tricks_for_all, self.S.extended_techniques):
            return False
        ctx = self.context()
        if not (t.contexts & ctx):
            return False
        if ctx == Context.StandingFree and (t.damage > 0 or t.balance > 0 or t.push > 0):
            if self.distance > t.max_range or self.distance < t.min_range:
                return False
        return self.def_stamina >= t.stamina_cost * 0.5

    def space_behind(self):
        """Platz hinter der kleineren Person (weg vom Angreifer) bis zur Wand."""
        vx, vz = self.dx - self.ax, self.dz - self.az
        n = math.hypot(vx, vz)
        if n < 1e-4:
            return self.half_z
        vx, vz = vx / n, vz / n
        hx, h = self.half_x, self.half_z
        best = 2 * h
        if vx > 1e-4: best = min(best, (hx - self.dx) / vx)
        if vx < -1e-4: best = min(best, (-hx - self.dx) / vx)
        if vz > 1e-4: best = min(best, (h - self.dz) / vz)
        if vz < -1e-4: best = min(best, (-h - self.dz) / vz)
        return max(0.0, best)

    def duration_of(self, index):
        t = TECHNIQUES[index]
        d = cal.duration(t) if self.S.calibrated else t.duration
        if self.S.freeze and self.S.stress:
            d *= stress_slowdown(self.S.experience)   # unter Stress langsamer (Realismus 2)
        return max(0.05, d)

    def _base_accuracy(self, t):
        return cal.accuracy(t, self.context()) if self.S.calibrated else t.accuracy

    # ------------------------------------------------------------------ Stärken, Stress, Verletzungen
    def skilled_accuracy(self, t):
        """Trefferquote mit Stärke des Stils, Erfahrung, Stress, Verletzungen und Anpassung des Angreifers."""
        S = self.S
        p = skill_accuracy(self._base_accuracy(t), self.style, t, self._skill_scale) if S.style_skills else self._base_accuracy(t)
        pen = accuracy_penalty(t, S.experience, S.stress, self.noise_stress)
        if pen > 0:
            p = _logistic(_logit(p) - pen)
        if S.injuries:
            p *= self.injury_factor(t)
        if S.attacker_types:
            p *= predictability(self.uses[INDEX[t.name]])
        return p

    def skill_effect(self, t):
        return skill_effect(self.style, t, self._skill_scale) if self.S.style_skills else 1.0

    def damage_skill(self, t):
        """Faktor auf den Schaden: bei Schlägen/Tritten aus Kraftmessungen trainiert vs. Anfänger (force_data)."""
        if self.S.style_skills and self.S.force_data and is_strike_class(class_of(t)):
            return force_skill_factor(skill_level(self.style, t) * self._skill_scale)
        return self.skill_effect(t)

    def base_damage(self, t):
        return force_damage(t) if self.S.force_data else t.damage

    def injury_factor(self, t):
        d = self.def_part_damage
        arms = 0.5 * (d[BodyPart.ArmL] + d[BodyPart.ArmR])
        legs = 0.5 * (d[BodyPart.LegL] + d[BodyPart.LegR])
        c = class_of(t)
        if c == TechniqueClass.Kick:
            injury = legs
        elif c in (TechniqueClass.Throw, TechniqueClass.Ground):
            injury = 0.5 * (arms + legs)
        elif c == TechniqueClass.None_:
            injury = 0.0
        else:
            injury = arms
        return 1.0 - INJURY_EFFECT * injury

    def _execution(self, t):
        """Ausführungsqualität für Techniken ohne Trefferwurf (Lösen, Unterhaken): Stress und Erfahrung."""
        pen = accuracy_penalty(t, self.S.experience, self.S.stress, self.noise_stress)
        q = _logistic(_logit(0.8) - pen) / 0.8 if pen > 0 else 1.0
        if self.S.injuries:
            q *= self.injury_factor(t)
        return q

    # ------------------------------------------------------------------ Entscheidung der kleineren Person
    def apply_decision(self, move: Move, technique: int):
        if self.done:
            return
        if technique > 0 and self.is_available(technique):
            t = TECHNIQUES[technique]
            self.def_technique = technique
            self.def_busy = self.duration_of(technique)
            self.def_stamina = _clamp01(self.def_stamina - t.stamina_cost)
            self.uses[technique] += 1
            self._hit_roll = self.R()
            if t.is_guard:
                self.def_guard = t.duration + 0.3
        self._pending_move = move if self.can_move else Move.Stay

    # ------------------------------------------------------------------ ein Zeitschritt
    def tick(self, dt):
        if self.done:
            return
        self.time = _f32(_f32(self.time) + _f32(dt))
        if self.freeze_left > 0:
            self.freeze_left = max(0.0, _f32(_f32(self.freeze_left) - _f32(dt)))
        if self.can_move and self._pending_move != Move.Stay:
            self._move_defender(self._pending_move, dt)
        if self.def_busy > 0:
            self.def_busy = _f32(_f32(self.def_busy) - _f32(dt))  # wie C# (float): siehe _f32
            if self.def_busy <= 0:
                self.def_busy = 0.0
                self._resolve(self.def_technique)
                self.def_technique = 0
        if self.def_guard > 0:
            self.def_guard = _f32(_f32(self.def_guard) - _f32(dt))
        self.def_stamina = _clamp01(self.def_stamina + 0.05 * dt)

        self._update_attacker(dt)

        if self.def_health <= 0:
            self._end(False, "kleinere Person kampfunfähig")
        elif self.grip == Grip.None_ and not self.def_grounded and self.distance >= self.S.escape_distance:
            self._end(True, "Flucht gelungen")
        elif self.time >= self.S.max_episode_time:
            self._end(False, "Zeit abgelaufen")

    def _end(self, success, reason):
        if success:
            self.decisive_technique = self._last_effective
        self.done, self.success, self.end_reason = True, success, reason
        if success:
            self.ev.success = True
        else:
            self.ev.failed = True

    def _move_defender(self, m, dt):
        vx, vz = self.dx - self.ax, self.dz - self.az
        n = math.hypot(vx, vz)
        vx, vz = (0.0, 1.0) if n < 1e-4 else (vx / n, vz / n)
        mx, mz = {Move.Away: (vx, vz), Move.Toward: (-vx, -vz),
                  Move.StrafeLeft: (-vz, vx), Move.StrafeRight: (vz, -vx)}.get(m, (0.0, 0.0))
        speed = self.S.defender_speed * (0.7 + 0.3 * self.def_stamina) * (0.6 + 0.4 * self.def_health)
        if self.S.injuries:
            d = self.def_part_damage
            speed *= 1.0 - INJURY_SPEED * 0.5 * (d[BodyPart.LegL] + d[BodyPart.LegR])
        self.dx, self.dz = self._clamp(self.dx + mx * speed * dt, self.dz + mz * speed * dt, DEF_RADIUS)

    # ------------------------------------------------------------------ Technik auswerten
    def _resolve(self, index):
        S = self.S
        t = TECHNIQUES[index]
        ctx = self.context()
        if not (t.contexts & ctx):
            return  # Lage hat sich geändert -> verpufft
        eff = 0.5 + 0.5 * self.def_stamina
        scaling = max(t.mass_scaling, S.mass_scaling_floor)
        if self.sensitive_floor > 0 and is_sensitive(t):
            scaling = max(scaling, self.sensitive_floor)   # Streuung (Realismus 2)
        power = (1.0 / self.mass_ratio) ** scaling
        stunned = self.att_stun > 0 or self.att_down > 0
        skill = self.skill_effect(t)  # Stärke des Stils (1 = keine)
        exe = self._execution(t) if (S.stress or S.injuries or S.experience != Experience.Experte) else 1.0
        if t.is_stand_up:
            self.def_grounded = False
            return
        if t.is_guard:
            return
        self._resolving = index

        hit = True
        if t.damage > 0 or t.balance > 0:
            acc = self.skilled_accuracy(t) * eff * (1.3 if stunned else 1.0)
            hit = self._hit_roll < min(0.95, acc)
            if hit:
                ground_penalty = 0.6 if self.def_grounded else 1.0
                if t.damage > 0:
                    dmg = self.base_damage(t) * self.damage_skill(t) * power * eff * ground_penalty * self.R(0.7, 1.2)
                    self.att_damage = _clamp01(self.att_damage + dmg)
                    if t.self_damage > 0:
                        self._hurt(t.self_damage)
                    stun = t.stun_factor * dmg * 6 * self.ap.stun  # betrunken: weniger schmerzempfindlich
                    if self.sensitive_effect < 1 and is_sensitive(t):
                        stun *= self.sensitive_effect   # Streuung (Realismus 2)
                    self.att_stun = max(self.att_stun, stun)
                    if stun > 0.5:
                        self._last_effective = index
                    self.grip_strength = _clamp01(self.grip_strength - dmg * 1.5)
                    if self.grip != Grip.None_ and stun > 1.2 and self.R() < 0.6:
                        self._release_grip()
                if t.balance > 0:
                    self.att_balance -= t.balance * skill * power * eff * self.R(0.7, 1.2) * self.ap.balance_loss
                    if self.att_balance <= 0:
                        self._knock_down()
                if not self.att_incapacitated and self.att_damage >= 0.9:
                    self.att_incapacitated = True
                    self.ev.incapacitated = True
                    if self.grip != Grip.None_:
                        self._release_grip()
                    self.att_down = max(self.att_down, 8.0)

        # Griff lösen (bei Schlägen nur nach Treffer)
        if hit and t.grip_break > 0 and self.grip != Grip.None_:
            chance = (t.grip_break * skill
                      * (1.0 / self.strength_for(t.region)) ** max(t.strength_scaling, S.strength_scaling_floor)
                      * (1.5 - self.grip_strength) * eff * (1.8 if stunned else 1.0) * exe)
            if self.clothing_grip and self.grip in (Grip.Wrist, Grip.FrontPin):
                chance *= CLOTHING_RELEASE_FACTOR
            if self.R() < min(0.95, chance):
                self._release_grip()

        # Unterhaken: Position drehen, danach steht der Angreifer an der Wand
        if t.turns_off_wall and self.grip in (Grip.FrontPin, Grip.Choke):
            chance = (t.accuracy * skill * (1.0 / self.strength_for(Region.Whole)) ** 0.5 * eff
                      * (1.3 - 0.5 * self.grip_strength) * exe)
            if self.R() < min(0.9, chance):
                self._turn_off_wall(index)

        if hit and t.removes_mount and self.grip == Grip.Mount and self.att_down > 0:
            self._release_grip()

        if t.push > 0 and self.grip == Grip.None_:
            self._push_attacker(t.push * power * eff)
        self._resolving = 0

    def _release_grip(self):
        if self.grip == Grip.None_:
            return
        was_mount = self.grip == Grip.Mount
        self.grip, self.grip_strength = Grip.None_, 0.0
        self.ev.grips_released += 1
        if self._resolving > 0:
            self._last_effective = self._resolving
        self.att_stun = max(self.att_stun, self.S.release_recovery)
        if self.distance < 0.6 or was_mount:
            self._push_attacker(0.7)

    def _turn_off_wall(self, index):
        self.dx, self.dz, self.ax, self.az = self.ax, self.az, self.dx, self.dz
        self._grip_dir = (-self._grip_dir[0], -self._grip_dir[1])
        self.dx, self.dz = self._clamp(self.dx, self.dz, DEF_RADIUS)
        self.ax, self.az = self._clamp(self.ax, self.az, self.att_radius)
        self._set_grip(Grip.Wrist, self.grip_strength * 0.7)
        self._last_effective = index
        self.ev.position_improved += 1

    def _knock_down(self):
        self.att_down = max(self.att_down, 1.5 + self.att_damage * 2)
        self.ev.knockdowns += 1
        if self._resolving > 0:
            self._last_effective = self._resolving
        self.ax, self.az = self._clamp(self.ax, self.az, LYING_MARGIN * self.mass_ratio ** 0.25)
        if self.grip != Grip.None_:
            self._release_grip()

    def _push_attacker(self, amount):
        vx, vz = self.ax - self.dx, self.az - self.dz
        n = math.hypot(vx, vz)
        if n < 1e-4:
            vx, vz = self.R(-1, 1), self.R(-1, 1)
            n = math.hypot(vx, vz) + 1e-4
        self.ax, self.az = self._clamp(self.ax + vx / n * amount, self.az + vz / n * amount, self.att_radius)

    # ------------------------------------------------------------------ Angreifer (Skript)
    def _update_attacker(self, dt):
        self.att_balance = min(1.0, self.att_balance + 0.25 * dt * self.ap.balance_recovery)
        if self.att_down > 0:
            self.att_down = _f32(_f32(self.att_down) - _f32(dt))
            if self.att_down <= 0:
                self.att_down, self.att_balance = 0.0, 0.7
            return
        if self.att_stun > 0:
            self.att_stun = _f32(_f32(self.att_stun) - _f32(dt))
            self.grip_strength = _clamp01(self.grip_strength - 0.4 * dt)
            if self.grip != Grip.None_ and self.grip_strength <= 0:
                self._release_grip()
            return

        max_grip = 1.0 - 0.6 * self.att_damage
        if self.grip != Grip.None_:
            self.grip_strength = min(max_grip, self.grip_strength + 0.05 * dt)
        if self.grip == Grip.Choke:  # Würgen = laufender Schaden
            self._hurt(self.S.choke_damage_per_second * math.sqrt(self.strength_for(Region.Upper)) * self.grip_strength * dt)

        if self.grip != Grip.None_:
            self._follow_defender(dt)
        elif self.distance > 0.8:
            speed = self.S.attacker_speed * (1 - 0.5 * self.att_damage) * self.ap.speed
            d = self.distance
            self.ax, self.az = self._clamp(self.ax + (self.dx - self.ax) / d * speed * dt,
                                           self.az + (self.dz - self.az) / d * speed * dt, self.att_radius)

        self._att_timer = _f32(_f32(self._att_timer) - _f32(dt))
        if self._att_timer > 0:
            return
        self._att_timer = self.R(0.4, 0.8)
        self._attacker_decide()

    def _attacker_decide(self):
        r = self.R()
        td_keep = 1.0 - self.defense.takedown  # Takedown-Abwehr des Stils (1 = keine)
        td = ((cal.takedown_chance() if self.S.calibrated else self.S.takedown_chance) * self.noise_takedown
              * td_keep * self.ap.takedown)
        g = self.grip
        if g == Grip.Mount:
            if r < 0.6:
                self._attacker_strike(1.3, 0.15)
            else:
                self.grip_strength = min(1.0, self.grip_strength + 0.1)
        elif g == Grip.Choke:
            self.grip_strength = min(1.0, self.grip_strength + 0.08)
            if r < (td * (0.1 / 0.12) if self.S.calibrated else 0.1 * td_keep * self.ap.takedown):
                self._takedown()
        elif g == Grip.BearHug:
            if r < td * 1.3:
                self._takedown()
            else:
                self.grip_strength = min(1.0, self.grip_strength + 0.08)
        elif g == Grip.Wrist:
            if r < 0.25:
                self._set_grip(Grip.FrontPin, self.grip_strength)
            elif r < 0.65:
                self._attacker_strike(1.0, 0.0)
        elif g == Grip.FrontPin:
            if r < td:
                self._takedown()
            elif r < 0.6:
                self._attacker_strike(1.0, 0.05)
        else:  # frei
            if self.distance > self.S.grab_reach:
                return
            if self.def_grounded:
                if r < 0.4:
                    self._set_grip(Grip.Mount, 0.8)
                    self.ev.position_worsened += 1
                else:
                    self._attacker_strike(1.2, 0.1)
                return
            if r < 0.5:
                self._try_grab()
            else:
                self._attacker_strike(1.0, 0.0)

    def _try_grab(self):
        chance = (0.55 * self.att_balance + (0.15 if self.def_busy > 0 else 0.0)) * (1 - self.defense.grab) * self.ap.grab
        if self.R() >= chance:
            return
        hx, h = self.half_x, self.half_z
        near_wall = min(hx - self.dx, self.dx + hx, h - self.dz, self.dz + h) < 0.8
        r = self.R()
        if near_wall:
            g = Grip.FrontPin if r < 0.7 else Grip.Choke
        elif r < 0.45:
            g = Grip.Wrist
        elif r < 0.75:
            g = Grip.FrontPin
        elif r < 0.9:
            g = Grip.Choke
        else:
            g = Grip.BearHug
        self._set_grip(g, self.R(0.7, 0.9) * (1 - 0.6 * self.att_damage))
        self.ev.position_worsened += 1

    def _takedown(self):
        self.def_grounded = True
        self.dx, self.dz = self._clamp(self.dx, self.dz, LYING_MARGIN)
        self._set_grip(Grip.Mount, max(self.grip_strength, 0.7))
        self.def_busy, self.def_technique = 0.0, 0
        self._hurt(0.05)
        if self.hard_surface:
            self._hurt(HARD_GROUND_TAKEDOWN_DAMAGE)   # Sturz auf harten Boden (Realismus 2)
        self.ev.position_worsened += 1

    def _attacker_strike(self, damage_mult, hit_bonus):
        exposure = TECHNIQUES[self.def_technique].exposure if self.def_busy > 0 else 0.0
        guard = 0.25 if self.def_guard > 0 else 0.0
        base = (cal.attacker_hit_chance(self.grip, self.def_grounded) if self.S.calibrated
                else self.S.attacker_base_hit_chance + hit_bonus) * self.noise_attacker_hit
        evade = self.defense.ground if (self.def_grounded or self.grip == Grip.Mount) else self.defense.strike
        if self.R() >= base + exposure - guard - evade + self.ap.hit_bonus:
            return
        dmg = (self.S.attacker_strike_damage * damage_mult * math.sqrt(self.strength_for(Region.Upper))
               * (1 - 0.5 * self.att_damage) * (0.4 if self.def_guard > 0 else 1.0) * self.R(0.7, 1.3))
        if self.hard_surface and self.def_grounded:
            dmg *= HARD_GROUND_STRIKE_FACTOR   # Kopf schlägt auf harten Boden (Realismus 2)
        self._hurt(dmg)
        if self.S.injuries:
            # getroffener Körperteil wie in C#: Deckung → Arme; am Boden Kopf/Rumpf; stehend Kopf/Rumpf/Beine
            if self.def_guard > 0:
                part = BodyPart.ArmL if self.R() < 0.5 else BodyPart.ArmR
            elif self.def_grounded:
                part = BodyPart.Head if self.R() < 0.7 else BodyPart.Torso
            elif self.R() < 0.6:
                part = BodyPart.Head
            elif self.R() < 0.75:
                part = BodyPart.Torso
            else:
                part = BodyPart.LegL if self.R() < 0.5 else BodyPart.LegR
            self.def_part_damage[part] = _clamp01(self.def_part_damage[part] + dmg * 3)

    def _hurt(self, amount):
        self.def_health -= amount
        self.ev.damage_taken += amount

    def _follow_defender(self, dt):
        """Angreifer hält fest und drückt bei Clinch/Würgen zur Wand."""
        off = {Grip.Wrist: 0.8, Grip.BearHug: 0.35, Grip.Mount: 0.0}.get(self.grip, 0.25 + self.att_radius)
        gx, gz = self._grip_dir
        if not self.def_grounded and self.grip in (Grip.FrontPin, Grip.Choke):
            drive = self.S.wall_drive_speed * math.sqrt(self.strength_for(Region.Whole)) * self.grip_strength * dt
            self.dx -= gx * drive
            self.dz -= gz * drive
        margin = LYING_MARGIN if self.def_grounded else DEF_RADIUS
        self.dx, self.dz = self._clamp(self.dx, self.dz, margin)
        ax, az = self.dx + gx * off, self.dz + gz * off
        self.ax, self.az = self._clamp(ax, az, self.att_radius)
        if abs(ax - self.ax) > 1e-4 or abs(az - self.az) > 1e-4:  # Wand hinter dem Angreifer -> beide verschieben
            self.dx, self.dz = self._clamp(self.ax - gx * off, self.az - gz * off, margin)

    def _clamp(self, x, z, margin):
        hx = max(0.0, self.half_x - margin)
        hz = self.half_z - margin
        return max(-hx, min(hx, x)), max(-hz, min(hz, z))


MODELS = ("standard", "classic", "norealism", "realistisch")


def make_settings(model="standard", calibrated=False, experience=None, **overrides):
    """Settings für ein benanntes Modell.
    standard  = Stand Dezember 2026 (voller Katalog, Stärken pro Stil, alle Realismus-Schalter, wie config/*.yaml)
    classic   = ursprüngliches Modell vor Dezember 2026 (rechnet genau wie die alte Python-Version)
    norealism = voller Katalog und Stärken pro Stil, aber ohne die Realismus-Schalter (SimCheck "norealism")
    realistisch = standard + Realismus 2 (Schrecksekunde, harter Boden, Streuung ±30 %), wie config/selfdefense_ppo_realistisch.yaml
    experience: 0/1/2 oder "Kurs"/"Fortgeschritten"/"Experte" (Standard Experte)."""
    if model == "classic":
        s = Settings.classic(calibrated=calibrated)
    elif model == "norealism":
        s = Settings(calibrated=calibrated, **Settings.norealism_flags())
    elif model == "standard":
        s = Settings(calibrated=calibrated)
    elif model == "realistisch":
        s = Settings(calibrated=calibrated, freeze=True, hard_ground=True, parameter_noise=0.3)
    else:
        raise ValueError(f"unbekanntes Modell {model!r}, erlaubt: {', '.join(MODELS)}")
    if experience is not None:
        s.experience = Experience[experience] if isinstance(experience, str) else Experience(experience)
    for k, v in overrides.items():
        setattr(s, k, v)
    return s


def default_strength_ratio(mass_ratio):
    """Annahme wie in Unity: Kraftunterschied wächst schneller als der Masseunterschied."""
    return mass_ratio ** 1.3 * 1.1


__all__ = ["CombatSimulation", "Settings", "Events", "default_strength_ratio", "make_settings", "MODELS", "INDEX",
           "Experience"]

"""Die Kampfsimulation = die Umgebung (übersetzt aus CombatSimulation.cs).

Eine kleinere Person startet in einer Notlage. Ein skriptgesteuerter, grösserer Angreifer hält fest,
schlägt, drückt an die Wand oder bringt zu Boden. Die kleinere Person wählt Techniken und Bewegungen.
Ziel: Griff lösen und mindestens 3 m Abstand gewinnen (Flucht).

Gleiche Regeln wie in Unity. Weggelassen ist nur, was in Unity der Darstellung dient (Trefferanimationen).
"""
import math
import random
from dataclasses import dataclass

from . import calibration as cal
from .techniques import (INDEX, TECHNIQUES, Context, Grip, Move, Region, Scenario, Style, allowed)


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


LYING_MARGIN = 1.0
DEF_RADIUS = 0.28


class CombatSimulation:
    def __init__(self, seed=None, settings=None):
        self.rng = random.Random(seed)
        self.S = settings or Settings()
        self.done = True

    def R(self, a=0.0, b=1.0):
        return a + (b - a) * self.rng.random()

    def consume_events(self):
        e, self.ev = self.ev, Events()
        return e

    # ------------------------------------------------------------------ Reset
    def reset(self, scenario: Scenario, style: Style, mass_ratio: float, strength_ratio: float):
        self.scenario, self.style = Scenario(scenario), Style(style)
        self.mass_ratio = max(1.0, mass_ratio)
        if self.S.calibrated:
            self.strength_upper = cal.strength_ratio(self.mass_ratio, Region.Upper, self.S.strength_composition)
            self.strength_lower = cal.strength_ratio(self.mass_ratio, Region.Lower, self.S.strength_composition)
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

        self.def_health, self.def_stamina, self.def_grounded = 1.0, 1.0, False
        self.def_busy, self.def_technique, self.def_guard = 0.0, 0, 0.0
        self.grip, self.grip_strength = Grip.None_, 0.0
        self.att_stun, self.att_balance, self.att_down, self.att_damage = 0.0, 1.0, 0.0, 0.0
        self.att_incapacitated = False
        self._att_timer = self.R(0.3, 0.7)
        self._pending_move = Move.Stay
        self._hit_roll = 1.0
        self._grip_dir = (0.0, 1.0)

        h = self.S.arena_half_size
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
            self.dx, self.dz = -h + 0.4, -h + 0.4
            self.ax, self.az = self.dx + 1.0 + self.R(0, 0.3), self.dz + 1.0 + self.R(0, 0.3)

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
        return not self.done and self.grip == Grip.None_ and not self.def_grounded and self.def_busy <= 0

    def is_available(self, index):
        """Action Masking: Technik gehört zum Stil, passt zur Lage, Distanz und Ausdauer reichen."""
        if index == 0:
            return True
        if self.done or self.def_busy > 0:
            return False
        t = TECHNIQUES[index]
        if not allowed(t, self.style, self.S.dirty_tricks_for_all):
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
            return self.S.arena_half_size
        vx, vz = vx / n, vz / n
        h = self.S.arena_half_size
        best = 2 * h
        if vx > 1e-4: best = min(best, (h - self.dx) / vx)
        if vx < -1e-4: best = min(best, (-h - self.dx) / vx)
        if vz > 1e-4: best = min(best, (h - self.dz) / vz)
        if vz < -1e-4: best = min(best, (-h - self.dz) / vz)
        return max(0.0, best)

    def duration_of(self, index):
        t = TECHNIQUES[index]
        return max(0.05, cal.duration(t) if self.S.calibrated else t.duration)

    def _base_accuracy(self, t):
        return cal.accuracy(t, self.context()) if self.S.calibrated else t.accuracy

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
        self.time += dt
        if self.can_move and self._pending_move != Move.Stay:
            self._move_defender(self._pending_move, dt)
        if self.def_busy > 0:
            self.def_busy -= dt
            if self.def_busy <= 0:
                self.def_busy = 0.0
                self._resolve(self.def_technique)
                self.def_technique = 0
        if self.def_guard > 0:
            self.def_guard -= dt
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
        self.dx, self.dz = self._clamp(self.dx + mx * speed * dt, self.dz + mz * speed * dt, DEF_RADIUS)

    # ------------------------------------------------------------------ Technik auswerten
    def _resolve(self, index):
        t = TECHNIQUES[index]
        ctx = self.context()
        if not (t.contexts & ctx):
            return  # Lage hat sich geändert -> verpufft
        eff = 0.5 + 0.5 * self.def_stamina
        power = (1.0 / self.mass_ratio) ** max(t.mass_scaling, self.S.mass_scaling_floor)
        stunned = self.att_stun > 0 or self.att_down > 0
        if t.is_stand_up:
            self.def_grounded = False
            return
        if t.is_guard:
            return
        self._resolving = index

        hit = True
        if t.damage > 0 or t.balance > 0:
            acc = self._base_accuracy(t) * eff * (1.3 if stunned else 1.0)
            hit = self._hit_roll < min(0.95, acc)
            if hit:
                ground_penalty = 0.6 if self.def_grounded else 1.0
                if t.damage > 0:
                    dmg = t.damage * power * eff * ground_penalty * self.R(0.7, 1.2)
                    self.att_damage = _clamp01(self.att_damage + dmg)
                    if t.self_damage > 0:
                        self._hurt(t.self_damage)
                    stun = t.stun_factor * dmg * 6
                    self.att_stun = max(self.att_stun, stun)
                    if stun > 0.5:
                        self._last_effective = index
                    self.grip_strength = _clamp01(self.grip_strength - dmg * 1.5)
                    if self.grip != Grip.None_ and stun > 1.2 and self.R() < 0.6:
                        self._release_grip()
                if t.balance > 0:
                    self.att_balance -= t.balance * power * eff * self.R(0.7, 1.2)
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
            chance = (t.grip_break
                      * (1.0 / self.strength_for(t.region)) ** max(t.strength_scaling, self.S.strength_scaling_floor)
                      * (1.5 - self.grip_strength) * eff * (1.8 if stunned else 1.0))
            if self.R() < min(0.95, chance):
                self._release_grip()

        # Unterhaken: Position drehen, danach steht der Angreifer an der Wand
        if t.turns_off_wall and self.grip in (Grip.FrontPin, Grip.Choke):
            chance = t.accuracy * (1.0 / self.strength_for(Region.Whole)) ** 0.5 * eff * (1.3 - 0.5 * self.grip_strength)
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
        self.att_balance = min(1.0, self.att_balance + 0.25 * dt)
        if self.att_down > 0:
            self.att_down -= dt
            if self.att_down <= 0:
                self.att_down, self.att_balance = 0.0, 0.7
            return
        if self.att_stun > 0:
            self.att_stun -= dt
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
            speed = self.S.attacker_speed * (1 - 0.5 * self.att_damage)
            d = self.distance
            self.ax, self.az = self._clamp(self.ax + (self.dx - self.ax) / d * speed * dt,
                                           self.az + (self.dz - self.az) / d * speed * dt, self.att_radius)

        self._att_timer -= dt
        if self._att_timer > 0:
            return
        self._att_timer = self.R(0.4, 0.8)
        self._attacker_decide()

    def _attacker_decide(self):
        r = self.R()
        td = cal.takedown_chance() if self.S.calibrated else self.S.takedown_chance
        g = self.grip
        if g == Grip.Mount:
            if r < 0.6:
                self._attacker_strike(1.3, 0.15)
            else:
                self.grip_strength = min(1.0, self.grip_strength + 0.1)
        elif g == Grip.Choke:
            self.grip_strength = min(1.0, self.grip_strength + 0.08)
            if r < (td * (0.1 / 0.12) if self.S.calibrated else 0.1):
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
        chance = 0.55 * self.att_balance + (0.15 if self.def_busy > 0 else 0.0)
        if self.R() >= chance:
            return
        h = self.S.arena_half_size
        near_wall = min(h - self.dx, self.dx + h, h - self.dz, self.dz + h) < 0.8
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
        self.ev.position_worsened += 1

    def _attacker_strike(self, damage_mult, hit_bonus):
        exposure = TECHNIQUES[self.def_technique].exposure if self.def_busy > 0 else 0.0
        guard = 0.25 if self.def_guard > 0 else 0.0
        base = (cal.attacker_hit_chance(self.grip, self.def_grounded) if self.S.calibrated
                else self.S.attacker_base_hit_chance + hit_bonus)
        if self.R() >= base + exposure - guard:
            return
        dmg = (self.S.attacker_strike_damage * damage_mult * math.sqrt(self.strength_for(Region.Upper))
               * (1 - 0.5 * self.att_damage) * (0.4 if self.def_guard > 0 else 1.0) * self.R(0.7, 1.3))
        self._hurt(dmg)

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
        h = self.S.arena_half_size - margin
        return max(-h, min(h, x)), max(-h, min(h, z))


def default_strength_ratio(mass_ratio):
    """Annahme wie in Unity: Kraftunterschied wächst schneller als der Masseunterschied."""
    return mass_ratio ** 1.3 * 1.1


__all__ = ["CombatSimulation", "Settings", "Events", "default_strength_ratio", "INDEX"]

"""Kalibrierter Modus: Zahlen aus echten Daten (übersetzt aus Calibration.cs und CalibrationData.*.cs).

Kraft: Miller et al. 1993, Jaric 2002. Trefferquoten: 8722 UFC-Kämpfe. Dauer: CMU Motion Capture.
Quellen und Herleitung: docs/KALIBRIERUNG.md. Der Agent sieht diese Daten nie, sie stellen nur die Umgebung ein.
"""
import math

from .techniques import Context, Grip, Region, Zone

# UFC (tools/kalibrierung/ufc_kalibrierung.py)
STRIKE_ACC_ALL = 0.4489
STRIKE_ACC_HEAD = 0.3652
STRIKE_ACC_BODY = 0.6924
STRIKE_ACC_LEGS = 0.8051
STRIKE_ACC_DISTANCE = 0.3998
STRIKE_ACC_CLINCH = 0.6993
STRIKE_ACC_GROUND = 0.6920
TAKEDOWN_ACC = 0.3727
# Reichweite/Grösse: in den UFC-Daten kein praktisch relevanter Einfluss -> 0

# Motion Capture (tools/kalibrierung/mocap_timing.py), nur Werte mit mindestens 10 Messungen
PUNCH_TO_IMPACT = 0.2417        # 45 Messungen
FRONT_KICK_TO_IMPACT = 0.5333   # 27 Messungen

UPPER_SMALLER_TO_LARGER = 0.52  # Frauen haben ~52 % der Oberkörperkraft (Miller 1993)
LOWER_SMALLER_TO_LARGER = 0.66  # ~66 % der Beinkraft
ALLOMETRIC = 0.67               # Kraft ~ Masse^0.67 (Jaric 2002)
REFERENCE_MASS_RATIO = 86.5 / 69.7
TAKEDOWN_ATTEMPT_RATE = 0.3     # Annahme


def _logit(p):
    p = min(0.99, max(0.01, p))
    return math.log(p / (1 - p))


def _sigmoid(x):
    return min(0.95, max(0.02, 1 / (1 + math.exp(-x))))


def composition_factor(region):
    size = REFERENCE_MASS_RATIO ** ALLOMETRIC
    if region == Region.Upper:
        return 1 / UPPER_SMALLER_TO_LARGER / size
    if region == Region.Lower:
        return 1 / LOWER_SMALLER_TO_LARGER / size
    return math.sqrt(composition_factor(Region.Upper) * composition_factor(Region.Lower))


def strength_ratio(mass_ratio, region, composition=1.0):
    size = max(1.0, mass_ratio) ** ALLOMETRIC
    c = composition_factor(region) ** min(1.0, max(0.0, composition))
    return max(1.0, c * size)


def _position_accuracy(ctx):
    if ctx & (Context.GroundMount | Context.GroundFree):
        return STRIKE_ACC_GROUND
    if ctx == Context.StandingFree:
        return STRIKE_ACC_DISTANCE
    return STRIKE_ACC_CLINCH


def _target_accuracy(zone):
    if zone == Zone.Head:
        return STRIKE_ACC_HEAD
    if zone == Zone.Legs:
        return STRIKE_ACC_LEGS
    return STRIKE_ACC_BODY


def accuracy(t, ctx):
    """Trefferquote im kalibrierten Modus (Logit-Skala: Niveau aus UFC, Unterschiede aus dem Modell)."""
    from_data = (t.damage > 0 and t.target != Zone.Arms) or (t.balance >= 0.3 and t.damage <= 0 and not t.removes_mount)
    if not from_data:
        return t.accuracy
    model = _logit(t.accuracy)
    if t.damage > 0:
        x = (_logit(_target_accuracy(t.target)) + _logit(_position_accuracy(ctx)) - _logit(STRIKE_ACC_ALL)
             + model - _logit(0.7))
    else:
        x = _logit(TAKEDOWN_ACC) + model - _logit(0.5)
    return _sigmoid(x)


def attacker_hit_chance(grip, defender_grounded):
    if grip == Grip.Mount or defender_grounded:
        return STRIKE_ACC_GROUND
    if grip != Grip.None_:
        return STRIKE_ACC_CLINCH
    return _sigmoid(_logit(STRIKE_ACC_DISTANCE))


def takedown_chance():
    return TAKEDOWN_ATTEMPT_RATE * _sigmoid(_logit(TAKEDOWN_ACC))


def duration(t):
    if t.name in ("JabCross", "PalmStrike", "ReversePunch", "FaceStrike", "EyePoke",
                  # erweiterter Katalog: gleiche Bewegungsklasse (Hand zum Ziel), wie Calibration.cs
                  "Hook", "Uppercut", "BodyHook", "KnifeHand", "ThroatStrike", "SlipCounter"):
        return PUNCH_TO_IMPACT
    if t.name in ("FrontKick", "KickKnee", "GroinKick"):
        return FRONT_KICK_TO_IMPACT
    return t.duration  # Halbkreis-/Seitwärtstritt (auch zum Kopf): zu wenige Messungen -> Modellannahme

"""Szenarien, Kampfstile und Techniken (übersetzt aus Enums.cs und TechniqueLibrary.cs, Stand Dezember 2026:
erweiterter Katalog, Stärken pro Stil, Realismus).

Alle Zahlen sind Modellannahmen, siehe docs/MODELL.md. Ändert man hier etwas, muss man es auch
in TechniqueLibrary.cs ändern, damit Unity und Python dasselbe Modell benutzen.
"""
import math
from dataclasses import dataclass, field
from enum import IntEnum, IntFlag


class Scenario(IntEnum):
    WristGrab = 0        # am Handgelenk gepackt
    PinnedToWall = 1     # gegen die Wand gedrückt
    BearHugBehind = 2    # Umklammerung von hinten
    ChokeFront = 3       # Würgegriff von vorne
    GroundMount = 4      # am Boden, Angreifer sitzt oben
    CorneredStrikes = 5  # in der Ecke, Angreifer schlägt


class Style(IntEnum):
    Untrained = 0
    Boxing = 1
    Kickboxing = 2
    MuayThai = 3
    Karate = 4
    Taekwondo = 5
    BJJ = 6
    JuJutsu = 7
    Judo = 8
    Wrestling = 9
    Aikido = 10
    KravMaga = 11
    WingTsun = 12
    MMA = 13
    Mixed = 14           # alle Techniken


class Grip(IntEnum):
    None_ = 0
    Wrist = 1
    FrontPin = 2
    BearHug = 3
    Choke = 4
    Mount = 5


class Move(IntEnum):
    Stay = 0
    Away = 1
    Toward = 2
    StrafeLeft = 3
    StrafeRight = 4


class Context(IntFlag):
    StandingFree = 1
    Wrist = 2
    FrontPin = 4
    BearHug = 8
    Choke = 16
    GroundMount = 32
    GroundFree = 64


HELD = Context.Wrist | Context.FrontPin | Context.BearHug | Context.Choke
STANDING = Context.StandingFree | HELD
ALL = STANDING | Context.GroundMount | Context.GroundFree


class Zone(IntEnum):
    Head = 0
    Body = 1
    Legs = 2
    Groin = 3
    Arms = 4


class Region(IntEnum):
    Upper = 0
    Lower = 1
    Whole = 2


@dataclass
class Technique:
    name: str
    description: str
    contexts: Context
    duration: float = 0.4
    accuracy: float = 1.0
    damage: float = 0.0
    mass_scaling: float = 0.0       # 0 = Wirkung unabhängig von der Grösse
    stun_factor: float = 0.0
    grip_break: float = 0.0
    strength_scaling: float = 0.0   # 0 = Technik/Hebel, 1 = reine Kraft gegen Kraft
    balance: float = 0.0
    push: float = 0.0
    exposure: float = 0.0
    stamina_cost: float = 0.05
    min_range: float = 0.0
    max_range: float = 1.2
    target: Zone = Zone.Body
    region: Region = Region.Upper
    is_guard: bool = False
    is_stand_up: bool = False
    removes_mount: bool = False
    turns_off_wall: bool = False
    is_dirty: bool = False
    self_damage: float = 0.0
    styles: set = field(default_factory=set)          # voller Katalog (StyleTable + StyleTableExtended)
    styles_classic: set = field(default_factory=set)  # nur der ursprüngliche Katalog (StyleTable)
    is_extended: bool = False                          # gehört zum erweiterten Katalog (Dezember 2026)


T = Technique
TECHNIQUES = [
    T("None", "nichts tun", ALL, duration=0.0, stamina_cost=0.0),
    # Schläge
    T("PalmStrike", "Handballenstoss ins Gesicht", Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke,
      duration=0.35, accuracy=0.7, damage=0.12, mass_scaling=0.8, stun_factor=0.5, push=0.2, exposure=0.2, stamina_cost=0.04, target=Zone.Head),
    T("JabCross", "Gerade Schläge (Jab, Cross)", Context.StandingFree | Context.FrontPin | Context.Choke,
      duration=0.25, accuracy=0.7, damage=0.10, mass_scaling=0.9, stun_factor=0.4, exposure=0.15, stamina_cost=0.04, target=Zone.Head),
    T("ReversePunch", "Karate-Fauststoss mit Hüfteinsatz", Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke,
      duration=0.3, accuracy=0.7, damage=0.12, mass_scaling=0.85, stun_factor=0.45, exposure=0.15, stamina_cost=0.04, region=Region.Whole),
    T("HammerFist", "Hammerfaust, auch von unten", STANDING | Context.GroundMount,
      duration=0.3, accuracy=0.7, damage=0.08, mass_scaling=0.7, stun_factor=0.3, exposure=0.15, stamina_cost=0.04, target=Zone.Head),
    T("Elbow", "Ellbogenschlag (auch nach hinten)", Context.Wrist | Context.FrontPin | Context.Choke | Context.BearHug,
      duration=0.3, accuracy=0.75, damage=0.15, mass_scaling=0.7, stun_factor=0.6, grip_break=0.05, strength_scaling=0.5,
      exposure=0.1, stamina_cost=0.05, target=Zone.Head),
    T("KneeGroin", "Kniestoss in Leiste/Körper", Context.Wrist | Context.FrontPin | Context.Choke,
      duration=0.4, accuracy=0.55, damage=0.30, mass_scaling=0.15, stun_factor=1.5, grip_break=0.10, strength_scaling=0.3,
      exposure=0.15, stamina_cost=0.05, target=Zone.Groin, region=Region.Lower),
    T("FaceStrike", "Schlag auf Nase/Gesicht", Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke | Context.GroundMount,
      duration=0.3, accuracy=0.45, damage=0.25, mass_scaling=0.0, stun_factor=1.2, grip_break=0.15, strength_scaling=0.2,
      exposure=0.25, stamina_cost=0.04, target=Zone.Head),
    # Tritte
    T("KickKnee", "Tritt gegen Knie/Schienbein", Context.StandingFree | Context.Wrist | Context.FrontPin | Context.BearHug | Context.Choke,
      min_range=0.4, max_range=1.4, duration=0.4, accuracy=0.6, damage=0.15, mass_scaling=0.4, stun_factor=0.6, balance=0.2,
      exposure=0.2, stamina_cost=0.05, target=Zone.Legs, region=Region.Lower),
    T("FrontKick", "Frontaltritt / Teep (stösst weg)", Context.StandingFree | Context.Wrist, min_range=0.7, max_range=1.5,
      duration=0.4, accuracy=0.65, damage=0.10, mass_scaling=0.6, stun_factor=0.4, push=0.9, exposure=0.25, stamina_cost=0.06,
      region=Region.Lower),
    T("SideKick", "Seitwärtstritt", Context.StandingFree, min_range=0.9, max_range=1.8,
      duration=0.5, accuracy=0.55, damage=0.14, mass_scaling=0.6, stun_factor=0.5, push=1.1, balance=0.2, exposure=0.35,
      stamina_cost=0.08, region=Region.Lower),
    T("RoundKickThigh", "Low Kick auf den Oberschenkel", Context.StandingFree, min_range=0.9, max_range=1.8,
      duration=0.5, accuracy=0.6, damage=0.15, mass_scaling=0.7, stun_factor=0.4, balance=0.15, exposure=0.35, stamina_cost=0.07,
      target=Zone.Legs, region=Region.Lower),
    # Befreiungen und Hebel
    T("GripReleaseThumb", "Griff am Daumen lösen", Context.Wrist,
      duration=0.4, grip_break=0.55, strength_scaling=0.3, exposure=0.1, stamina_cost=0.04),
    T("WristLock", "Handgelenkhebel mit Wurf", Context.Wrist | Context.FrontPin | Context.Choke,
      duration=0.5, accuracy=0.6, grip_break=0.5, strength_scaling=0.2, balance=0.35, mass_scaling=0.3, exposure=0.15,
      stamina_cost=0.06),
    T("ChokeDefense", "Würgegriff aufreissen und wegdrehen", Context.Choke,
      duration=0.45, grip_break=0.45, strength_scaling=0.5, exposure=0.1, stamina_cost=0.06),
    T("DropWeight", "Gewicht senken, Hüfte raus", Context.BearHug,
      duration=0.5, grip_break=0.35, strength_scaling=0.35, balance=0.1, stamina_cost=0.06, region=Region.Lower),
    # Clinch, Rahmen, Distanz
    T("Underhook", "Unterhaken und von der Wand wegdrehen", Context.FrontPin | Context.Choke,
      duration=0.6, accuracy=0.55, grip_break=0.15, strength_scaling=0.5, exposure=0.1, stamina_cost=0.08,
      turns_off_wall=True, region=Region.Whole),
    T("Frame", "Unterarm-Rahmen gegen Hals/Schulter", Context.StandingFree | Context.FrontPin | Context.Choke | Context.GroundMount,
      duration=0.4, grip_break=0.2, strength_scaling=0.6, push=0.6, mass_scaling=0.5, exposure=0.05, stamina_cost=0.04),
    T("PushOff", "Wegstossen (ohne Training)", Context.StandingFree | Context.FrontPin | Context.Wrist,
      duration=0.4, grip_break=0.25, strength_scaling=0.8, push=1.2, mass_scaling=0.8, exposure=0.15, stamina_cost=0.06,
      region=Region.Whole),
    # Würfe
    T("HipThrow", "Hüftwurf", Context.FrontPin | Context.Wrist | Context.StandingFree, max_range=0.9,
      duration=0.7, accuracy=0.5, balance=1.2, mass_scaling=0.5, exposure=0.4, stamina_cost=0.12, region=Region.Whole),
    # Boden
    T("BridgeRoll", "Brücke und Rolle aus dem Mount", Context.GroundMount,
      duration=0.8, accuracy=0.6, balance=1.3, mass_scaling=0.45, exposure=0.2, stamina_cost=0.12, removes_mount=True,
      region=Region.Lower),
    T("HipEscape", "Hüftflucht (Shrimp)", Context.GroundMount | Context.GroundFree,
      duration=0.7, grip_break=0.35, strength_scaling=0.4, push=0.5, mass_scaling=0.3, stamina_cost=0.1, region=Region.Lower),
    T("StandUp", "Technisch aufstehen", Context.GroundFree,
      duration=0.8, exposure=0.3, stamina_cost=0.08, is_stand_up=True, region=Region.Lower),
    # Strassen-Tricks
    T("Bite", "Beissen in die Hand, die festhält", Context.Wrist | Context.BearHug | Context.Choke | Context.FrontPin | Context.GroundMount,
      duration=0.4, accuracy=0.6, damage=0.06, stun_factor=1.2, grip_break=0.3, strength_scaling=0.15, exposure=0.1,
      stamina_cost=0.03, target=Zone.Arms, is_dirty=True),
    T("EyePoke", "Finger in die Augen", Context.StandingFree | Context.Wrist | Context.FrontPin | Context.Choke | Context.GroundMount,
      duration=0.25, accuracy=0.35, damage=0.2, stun_factor=1.6, grip_break=0.2, strength_scaling=0.1, exposure=0.2,
      stamina_cost=0.03, target=Zone.Head, is_dirty=True),
    T("GroinKick", "Tritt in die Leiste", Context.StandingFree | Context.Wrist | Context.Choke, min_range=0.5, max_range=1.3,
      duration=0.35, accuracy=0.5, damage=0.3, mass_scaling=0.1, stun_factor=1.6, grip_break=0.15, strength_scaling=0.3,
      exposure=0.25, stamina_cost=0.05, target=Zone.Groin, region=Region.Lower, is_dirty=True),
    T("Headbutt", "Kopfstoss", Context.FrontPin | Context.Choke | Context.BearHug,
      duration=0.3, accuracy=0.6, damage=0.15, mass_scaling=0.5, stun_factor=0.9, grip_break=0.1, strength_scaling=0.5,
      exposure=0.1, stamina_cost=0.04, self_damage=0.02, target=Zone.Head, region=Region.Whole, is_dirty=True),
    # Deckung
    T("Guard", "Deckung, Kopf schützen", ALL, duration=0.5, stamina_cost=0.01, is_guard=True),
]
NUM_TECHNIQUES = 0  # unten gesetzt
CLASSIC_COUNT = len(TECHNIQUES)  # Indizes 0 .. CLASSIC_COUNT-1 = ursprünglicher Katalog (unverändert)

# Erweiterter Katalog (hinten angehängt wie AddExtended in TechniqueLibrary.cs; Begründung in docs/MODELL.md)
_SF, _W, _FP, _BH, _CH, _GM, _GF = (Context.StandingFree, Context.Wrist, Context.FrontPin, Context.BearHug,
                                    Context.Choke, Context.GroundMount, Context.GroundFree)
TECHNIQUES += [
    # Schläge
    T("Hook", "Haken zum Kopf", _SF | _W | _FP | _CH, min_range=0.3, max_range=1.0,
      duration=0.3, accuracy=0.55, damage=0.14, mass_scaling=0.85, stun_factor=0.6, exposure=0.2, stamina_cost=0.05,
      target=Zone.Head, region=Region.Whole),
    T("Uppercut", "Aufwärtshaken ans Kinn, auch auf kurze Distanz", _SF | _FP | _CH, max_range=0.75,
      duration=0.3, accuracy=0.5, damage=0.15, mass_scaling=0.8, stun_factor=0.7, exposure=0.2, stamina_cost=0.05,
      target=Zone.Head),
    T("BodyHook", "Leberhaken (lähmt kurz, auch bei grösseren Gegnern)", _SF | _W | _FP | _CH, max_range=0.85,
      duration=0.3, accuracy=0.6, damage=0.11, mass_scaling=0.75, stun_factor=0.8, exposure=0.2, stamina_cost=0.05,
      target=Zone.Body, region=Region.Whole),
    # Offene Hand und empfindliche Ziele
    T("KnifeHand", "Handkantenschlag an Hals/Schläfe (Shuto-Uchi)", _SF | _W | _FP | _CH, max_range=0.95,
      duration=0.3, accuracy=0.6, damage=0.13, mass_scaling=0.5, stun_factor=0.9, exposure=0.2, stamina_cost=0.04,
      target=Zone.Head),
    T("ThroatStrike", "Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen)", _SF | _W | _FP | _CH, max_range=0.9,
      duration=0.25, accuracy=0.4, damage=0.2, mass_scaling=0.1, stun_factor=1.4, grip_break=0.1, strength_scaling=0.2,
      exposure=0.2, stamina_cost=0.04, target=Zone.Head),
    T("ChiSaoTrap", "Arm des Gegners wegschlagen und kontrollieren (Pak Sao / Lap Sao)", _W | _FP | _CH,
      duration=0.35, grip_break=0.4, strength_scaling=0.25, exposure=0.1, stamina_cost=0.04),
    # Knie und Tritte
    T("ClinchKnee", "Knie aus dem Thai-Clinch (Kopf runterziehen)", _FP | _CH,
      duration=0.4, accuracy=0.65, damage=0.2, mass_scaling=0.35, stun_factor=1.0, grip_break=0.08, strength_scaling=0.4,
      exposure=0.15, stamina_cost=0.06, target=Zone.Body, region=Region.Lower),
    T("RoundKickHead", "Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan)", _SF, min_range=0.9, max_range=1.9,
      duration=0.55, accuracy=0.4, damage=0.26, mass_scaling=0.55, stun_factor=1.1, exposure=0.45, stamina_cost=0.09,
      target=Zone.Head, region=Region.Lower),
    T("SpinningBackKick", "Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi)", _SF,
      min_range=0.9, max_range=1.8, duration=0.6, accuracy=0.4, damage=0.2, mass_scaling=0.5, stun_factor=0.8, push=1.1,
      balance=0.15, exposure=0.45, stamina_cost=0.1, target=Zone.Body, region=Region.Lower),
    T("UpKick", "Tritt aus der Rückenlage gegen den stehenden Gegner", _GF,
      duration=0.4, accuracy=0.6, damage=0.14, mass_scaling=0.5, stun_factor=0.6, push=0.8, exposure=0.15, stamina_cost=0.06,
      target=Zone.Body, region=Region.Lower),
    # Würfe und Feger
    T("OsotoGari", "Grosse Aussensichel (O-Soto-Gari)", _SF | _W | _FP | _CH, max_range=0.8,
      duration=0.6, accuracy=0.5, balance=1.1, mass_scaling=0.5, exposure=0.35, stamina_cost=0.11,
      target=Zone.Body, region=Region.Whole),
    T("OuchiGari", "Grosse Innensichel (O-Uchi-Gari)", _SF | _W | _FP | _CH, max_range=0.8,
      duration=0.5, accuracy=0.55, balance=0.9, mass_scaling=0.4, exposure=0.25, stamina_cost=0.09,
      target=Zone.Body, region=Region.Lower),
    T("SeoiNage", "Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners", _W | _FP | _CH,
      duration=0.75, accuracy=0.45, balance=1.35, mass_scaling=0.35, exposure=0.45, stamina_cost=0.13,
      target=Zone.Body, region=Region.Whole),
    T("FootSweep", "Fussfeger im richtigen Moment (De-Ashi-Barai)", _SF | _W | _FP, max_range=0.9,
      duration=0.35, accuracy=0.45, balance=0.8, mass_scaling=0.3, exposure=0.2, stamina_cost=0.05,
      target=Zone.Legs, region=Region.Lower),
    T("DoubleLeg", "Beinangriff mit beiden Armen (Double-Leg-Takedown)", _SF | _FP, min_range=0.5, max_range=1.6,
      duration=0.6, accuracy=0.5, balance=1.2, mass_scaling=0.6, exposure=0.35, stamina_cost=0.12,
      target=Zone.Legs, region=Region.Lower),
    T("ClinchSweep", "Feger aus dem Clinch (Muay-Thai-Dump)", _FP | _CH,
      duration=0.5, accuracy=0.5, balance=0.95, mass_scaling=0.4, exposure=0.25, stamina_cost=0.08,
      target=Zone.Legs, region=Region.Lower),
    # Hebel und Würfe aus dem Aikido / Ju-Jutsu
    T("IkkyoArm", "Arm über den Ellbogen nach unten führen (Ikkyo)", _W | _FP,
      duration=0.55, accuracy=0.55, grip_break=0.45, strength_scaling=0.15, balance=0.5, mass_scaling=0.25,
      exposure=0.15, stamina_cost=0.06, target=Zone.Arms, region=Region.Whole),
    T("IriminNage", "Eingangswurf: hinter den Gegner treten und umlenken (Irimi-Nage)", _SF | _W, max_range=0.9,
      duration=0.6, accuracy=0.45, balance=0.9, mass_scaling=0.35, exposure=0.3, stamina_cost=0.08,
      target=Zone.Body, region=Region.Whole),
    T("ShihoNage", "Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage)", _W,
      duration=0.6, accuracy=0.5, grip_break=0.4, strength_scaling=0.2, balance=0.9, mass_scaling=0.35,
      exposure=0.2, stamina_cost=0.08, target=Zone.Arms, region=Region.Whole),
    # Befreiungen
    T("ArmDrag", "Arm wegziehen und seitlich am Gegner vorbei (Arm Drag)", _W | _FP,
      duration=0.4, grip_break=0.4, strength_scaling=0.35, exposure=0.1, stamina_cost=0.05, region=Region.Whole),
    T("StandingSwitch", "Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch)", _BH,
      duration=0.6, grip_break=0.4, strength_scaling=0.35, exposure=0.1, stamina_cost=0.08, region=Region.Lower),
    T("FingerPeel", "Einzelne Finger aufhebeln, bis der Griff aufgeht", _W | _BH | _CH,
      duration=0.45, grip_break=0.4, strength_scaling=0.15, exposure=0.1, stamina_cost=0.04),
    T("KimuraBearHug", "Kimura-Griff an der Hand gegen die Umklammerung", _BH,
      duration=0.6, grip_break=0.45, strength_scaling=0.3, exposure=0.1, stamina_cost=0.07, region=Region.Whole),
    T("ChokeSpinOut", "Würgegriff: Arm hoch, unter dem Griff wegdrehen (360°-Befreiung)", _CH,
      duration=0.45, grip_break=0.5, strength_scaling=0.3, exposure=0.1, stamina_cost=0.06, region=Region.Whole),
    # Boden
    T("ElbowKneeEscape", "Ellbogen-Knie-Flucht aus dem Mount in die Guard", _GM,
      duration=0.8, grip_break=0.4, strength_scaling=0.3, push=0.4, mass_scaling=0.3, stamina_cost=0.1,
      region=Region.Lower),
    # Zweite Ergänzung
    T("AxeKick", "Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi)", _SF,
      min_range=0.8, max_range=1.6, duration=0.55, accuracy=0.4, damage=0.22, mass_scaling=0.55, stun_factor=1.0,
      exposure=0.4, stamina_cost=0.09, target=Zone.Head, region=Region.Lower),
    T("SlipCounter", "Schlag abtauchen und gleichzeitig kontern (Slip & Counter)", _SF, min_range=0.3, max_range=1.0,
      duration=0.35, accuracy=0.6, damage=0.11, mass_scaling=0.85, stun_factor=0.5, exposure=-0.25, stamina_cost=0.05,
      target=Zone.Head),
    T("Nikyo", "Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo)", _W | _FP,
      duration=0.45, accuracy=0.6, grip_break=0.5, strength_scaling=0.1, balance=0.3, mass_scaling=0.2,
      exposure=0.1, stamina_cost=0.05, target=Zone.Arms, region=Region.Whole),
    T("KokyuNage", "Atemwurf: Schwung des Gegners aufnehmen und umlenken (Kokyu-Nage)", _SF | _W | _FP, max_range=0.9,
      duration=0.55, accuracy=0.45, balance=0.85, mass_scaling=0.3, exposure=0.25, stamina_cost=0.07,
      target=Zone.Body, region=Region.Whole),
    T("UchiMata", "Innenschenkelwurf (Uchi-Mata)", _W | _FP | _CH,
      duration=0.7, accuracy=0.45, balance=1.3, mass_scaling=0.4, exposure=0.4, stamina_cost=0.13,
      target=Zone.Body, region=Region.Whole),
    T("SingleLeg", "Einzelbeinangriff (Single-Leg-Takedown)", _SF | _FP, min_range=0.5, max_range=1.5,
      duration=0.55, accuracy=0.55, balance=1.0, mass_scaling=0.5, exposure=0.3, stamina_cost=0.1,
      target=Zone.Legs, region=Region.Lower),
]
for _t in TECHNIQUES[CLASSIC_COUNT:]:
    _t.is_extended = True

NUM_TECHNIQUES = len(TECHNIQUES)
INDEX = {t.name: i for i, t in enumerate(TECHNIQUES)}


UNIVERSAL = ["None", "Guard", "PushOff", "StandUp"]  # kann jeder ohne Training

STYLE_TABLE = {
    Style.Untrained: ["HammerFist"],
    Style.Boxing: ["JabCross", "Frame"],
    Style.Kickboxing: ["JabCross", "FrontKick", "RoundKickThigh", "KneeGroin", "KickKnee"],
    Style.MuayThai: ["JabCross", "Elbow", "KneeGroin", "RoundKickThigh", "FrontKick", "Frame", "Underhook"],
    Style.Karate: ["ReversePunch", "PalmStrike", "HammerFist", "Elbow", "FrontKick", "SideKick", "KickKnee"],
    Style.Taekwondo: ["ReversePunch", "FrontKick", "SideKick", "RoundKickThigh", "KickKnee"],
    Style.BJJ: ["Frame", "Underhook", "GripReleaseThumb", "ChokeDefense", "DropWeight", "HipThrow", "BridgeRoll", "HipEscape"],
    Style.JuJutsu: ["WristLock", "GripReleaseThumb", "ChokeDefense", "DropWeight", "HipThrow", "PalmStrike", "Elbow",
                    "KneeGroin", "KickKnee", "BridgeRoll", "GroinKick", "EyePoke"],
    Style.Judo: ["HipThrow", "Underhook", "GripReleaseThumb", "ChokeDefense", "DropWeight", "Frame", "BridgeRoll"],
    Style.Wrestling: ["Underhook", "DropWeight", "Frame", "GripReleaseThumb", "HipThrow", "BridgeRoll", "HipEscape"],
    Style.Aikido: ["WristLock", "GripReleaseThumb", "HipThrow"],
    Style.KravMaga: ["PalmStrike", "JabCross", "HammerFist", "Elbow", "KneeGroin", "FaceStrike", "KickKnee", "FrontKick",
                     "GripReleaseThumb", "ChokeDefense", "DropWeight", "EyePoke", "GroinKick", "Headbutt"],
    Style.WingTsun: ["PalmStrike", "JabCross", "Elbow", "FaceStrike", "KickKnee", "GripReleaseThumb", "EyePoke", "GroinKick"],
    Style.MMA: ["JabCross", "Elbow", "RoundKickThigh", "FrontKick", "KickKnee", "Frame", "Underhook", "DropWeight",
                "HipThrow", "BridgeRoll", "HipEscape", "GripReleaseThumb", "ChokeDefense"],
}

# Erweiterter Katalog: weitere Kerntechniken, die der Stil wirklich unterrichtet (StyleTableExtended in TechniqueLibrary.cs).
# Untrainiert bleibt bewusst unverändert (Vergleichsbasis).
STYLE_TABLE_EXTENDED = {
    Style.Boxing: ["Hook", "Uppercut", "BodyHook", "SlipCounter"],
    Style.Kickboxing: ["Hook", "Uppercut", "BodyHook", "RoundKickHead", "SlipCounter"],
    Style.MuayThai: ["Hook", "Uppercut", "BodyHook", "ClinchKnee", "RoundKickHead", "ClinchSweep"],
    Style.Karate: ["KnifeHand", "RoundKickHead", "SpinningBackKick", "FootSweep", "AxeKick"],
    Style.Taekwondo: ["RoundKickHead", "SpinningBackKick", "AxeKick"],
    Style.BJJ: ["DoubleLeg", "SingleLeg", "ArmDrag", "KimuraBearHug", "FingerPeel", "UpKick", "ElbowKneeEscape"],
    Style.JuJutsu: ["KnifeHand", "ThroatStrike", "OsotoGari", "SeoiNage", "IkkyoArm", "ShihoNage", "Nikyo", "FingerPeel",
                    "UpKick"],
    Style.Judo: ["OsotoGari", "OuchiGari", "SeoiNage", "UchiMata", "FootSweep", "ArmDrag", "ElbowKneeEscape"],
    Style.Wrestling: ["DoubleLeg", "SingleLeg", "ArmDrag", "StandingSwitch", "ElbowKneeEscape"],
    Style.Aikido: ["IkkyoArm", "Nikyo", "IriminNage", "ShihoNage", "KokyuNage", "KnifeHand"],
    Style.KravMaga: ["Hook", "Uppercut", "ThroatStrike", "FingerPeel", "ChokeSpinOut", "UpKick"],
    Style.WingTsun: ["KnifeHand", "ThroatStrike", "ChiSaoTrap"],
    Style.MMA: ["Hook", "Uppercut", "BodyHook", "SlipCounter", "ClinchKnee", "DoubleLeg", "SingleLeg", "ArmDrag", "OsotoGari",
                "StandingSwitch", "KimuraBearHug", "UpKick", "ElbowKneeEscape"],
}

for _s in Style:
    for _n in UNIVERSAL:
        TECHNIQUES[INDEX[_n]].styles_classic.add(_s)
for _s, _names in STYLE_TABLE.items():
    for _n in _names:
        assert not TECHNIQUES[INDEX[_n]].is_extended, _n
        TECHNIQUES[INDEX[_n]].styles_classic.add(_s)
for _t in TECHNIQUES:
    if not _t.is_extended:
        _t.styles_classic.add(Style.Mixed)  # Mixed = alle Techniken des jeweiligen Katalogs
    _t.styles = set(_t.styles_classic)
for _s, _names in STYLE_TABLE_EXTENDED.items():
    for _n in _names:
        TECHNIQUES[INDEX[_n]].styles.add(_s)
for _t in TECHNIQUES:
    _t.styles.add(Style.Mixed)


def allowed(t: Technique, style: Style, dirty_for_all: bool = False, extended: bool = True) -> bool:
    """Darf dieser Stil die Technik? (Action Masking: ein Stil = eine Teilmenge der Techniken)
    extended = voller Katalog (Standard), sonst nur der ursprüngliche."""
    return style in (t.styles if extended else t.styles_classic) or (dirty_for_all and t.is_dirty)


# =====================================================================================================================
# Stärken und Verteidigung pro Stil (StyleSkills in TechniqueLibrary.cs, docs/MODELL.md 3b)
#   Stufe 0 (kein Schwerpunkt), 1 (trainiert), 2 (Kernkompetenz) pro Technik-Klasse.
#   Trefferquote: +0.25 pro Stufe auf der Logit-Skala. Wirkung (Schaden, Gleichgewicht, Griff lösen): × (1 + 0.1 × Stufe).
#   Verteidigung: weniger Treffer des Angreifers, seltener zu Boden gebracht, seltener gepackt. Untrainiert = überall 0.
# =====================================================================================================================
class TechniqueClass(IntEnum):
    None_ = 0
    Punch = 1
    OpenHand = 2
    Clinch = 3
    Kick = 4
    Throw = 5
    Lever = 6
    Release = 7
    Ground = 8


class Experience(IntEnum):
    Kurs = 0             # Selbstverteidigungskurs
    Fortgeschritten = 1  # 1–2 Jahre
    Experte = 2          # Standard


class AttackerKind(IntEnum):
    Untrainiert = 0
    Betrunken = 1
    Kampferfahren = 2


class BodyPart(IntEnum):
    Head = 0
    Torso = 1
    Groin = 2
    ArmL = 3
    ArmR = 4
    LegL = 5
    LegR = 6


ACCURACY_LOGIT_PER_LEVEL = 0.25
EFFECT_PER_LEVEL = 0.10
DEFENSE_SCALE = 1.0

_C = TechniqueClass
CLASS_BY_NAME = {
    **{n: _C.Punch for n in ("JabCross", "ReversePunch", "HammerFist", "FaceStrike", "Hook", "Uppercut", "BodyHook",
                             "SlipCounter")},
    **{n: _C.OpenHand for n in ("PalmStrike", "KnifeHand", "ThroatStrike", "EyePoke")},
    **{n: _C.Clinch for n in ("Elbow", "KneeGroin", "ClinchKnee", "Headbutt", "Bite")},
    **{n: _C.Kick for n in ("KickKnee", "FrontKick", "SideKick", "RoundKickThigh", "RoundKickHead", "SpinningBackKick",
                            "GroinKick", "AxeKick")},
    **{n: _C.Throw for n in ("HipThrow", "OsotoGari", "OuchiGari", "SeoiNage", "FootSweep", "DoubleLeg", "SingleLeg",
                             "ClinchSweep", "IriminNage", "UchiMata", "KokyuNage")},
    **{n: _C.Lever for n in ("WristLock", "IkkyoArm", "ShihoNage", "Nikyo", "KimuraBearHug")},
    **{n: _C.Release for n in ("GripReleaseThumb", "ChokeDefense", "DropWeight", "Underhook", "Frame", "PushOff",
                               "ChiSaoTrap", "ArmDrag", "StandingSwitch", "FingerPeel", "ChokeSpinOut")},
    **{n: _C.Ground for n in ("BridgeRoll", "HipEscape", "UpKick", "ElbowKneeEscape")},
}

#                    Pu OH Cl Ki Th Le Re Gr
SKILL_LEVELS = {
    Style.Boxing:     [2, 0, 0, 0, 0, 0, 0, 0],
    Style.Kickboxing: [2, 0, 1, 2, 0, 0, 0, 0],
    Style.MuayThai:   [1, 0, 2, 2, 1, 0, 1, 0],
    Style.Karate:     [2, 1, 1, 2, 0, 0, 0, 0],
    Style.Taekwondo:  [1, 0, 0, 2, 0, 0, 0, 0],
    Style.BJJ:        [0, 0, 0, 0, 1, 1, 2, 2],
    Style.JuJutsu:    [0, 1, 1, 1, 1, 2, 2, 1],
    Style.Judo:       [0, 0, 0, 0, 2, 1, 1, 1],
    Style.Wrestling:  [0, 0, 0, 0, 2, 0, 2, 1],
    Style.Aikido:     [0, 1, 0, 0, 1, 2, 1, 0],
    Style.KravMaga:   [1, 2, 2, 1, 0, 0, 1, 0],
    Style.WingTsun:   [2, 2, 1, 1, 0, 0, 1, 0],
    Style.MMA:        [1, 0, 2, 1, 2, 1, 1, 2],
    Style.Mixed:      [1, 1, 1, 1, 1, 1, 1, 1],  # alle Techniken, überall solide, nirgends Kernkompetenz
}


@dataclass(frozen=True)
class Defense:
    strike: float = 0.0    # Treffer des Angreifers im Stand: − strike
    ground: float = 0.0    # Treffer des Angreifers am Boden: − ground
    takedown: float = 0.0  # Takedown-Wahrscheinlichkeit × (1 − takedown)
    grab: float = 0.0      # Greif-Wahrscheinlichkeit × (1 − grab)


DEFENSES = {
    Style.Boxing:     Defense(0.10, 0.00, 0.00, 0.00),
    Style.Kickboxing: Defense(0.08, 0.00, 0.10, 0.00),
    Style.MuayThai:   Defense(0.07, 0.00, 0.20, 0.05),
    Style.Karate:     Defense(0.05, 0.00, 0.00, 0.00),
    Style.Taekwondo:  Defense(0.04, 0.00, 0.00, 0.00),
    Style.BJJ:        Defense(0.00, 0.12, 0.30, 0.10),
    Style.JuJutsu:    Defense(0.03, 0.04, 0.20, 0.10),
    Style.Judo:       Defense(0.00, 0.06, 0.45, 0.15),
    Style.Wrestling:  Defense(0.00, 0.06, 0.50, 0.15),
    Style.Aikido:     Defense(0.00, 0.00, 0.10, 0.15),
    Style.KravMaga:   Defense(0.05, 0.00, 0.00, 0.10),
    Style.WingTsun:   Defense(0.05, 0.00, 0.00, 0.10),
    Style.MMA:        Defense(0.07, 0.08, 0.40, 0.10),
    Style.Mixed:      Defense(0.05, 0.05, 0.25, 0.08),
}


def class_of(t) -> TechniqueClass:
    return CLASS_BY_NAME.get(t.name, TechniqueClass.None_) if t is not None else TechniqueClass.None_


def skill_level(style, t) -> int:
    c = class_of(t)
    if c == TechniqueClass.None_ or style not in SKILL_LEVELS:
        return 0
    return SKILL_LEVELS[style][int(c) - 1]


def _logit(p):
    p = min(0.99, max(0.01, p))
    return math.log(p / (1 - p))


def _logistic(x):
    return 1.0 / (1.0 + math.exp(-x))


def skill_accuracy(p, style, t, level_scale=1.0):
    """Trefferquote mit Stärke des Stils (p = Basis-Trefferquote der Technik)."""
    lv = skill_level(style, t) * level_scale
    if lv == 0:
        return p
    return _logistic(_logit(p) + ACCURACY_LOGIT_PER_LEVEL * lv)


def skill_effect(style, t, level_scale=1.0):
    """Faktor auf Schaden, Gleichgewicht und Griff lösen."""
    return 1.0 + EFFECT_PER_LEVEL * skill_level(style, t) * level_scale


def defense_of(style, level_scale=1.0) -> Defense:
    d = DEFENSES.get(style)
    if d is None:
        return Defense()
    k = DEFENSE_SCALE * level_scale
    return Defense(d.strike * k, d.ground * k, min(0.95, d.takedown * k), min(0.95, d.grab * k))


# =====================================================================================================================
# Realismus (Realism in TechniqueLibrary.cs, docs/MODELL.md 3c), jede Erweiterung einzeln schaltbar
# =====================================================================================================================
# Kraft relativ zur Geraden aus Messungen (Busko & Nikolaidis; Beranek et al. 2020; Corcoran et al. 2024; Fife et al. 2013)
FORCE_RATIO = {"Hook": 1.11, "BodyHook": 1.11, "PalmStrike": 1.34, "Elbow": 1.26, "RoundKickThigh": 1.19,
               "RoundKickHead": 2.03, "AxeKick": 0.69, "FrontKick": 1.45, "SideKick": 1.68, "SpinningBackKick": 1.60}
FORCE_SKILL_AT_LEVEL2 = 3722.0 / 2381.0  # Gerade: Fortgeschritten 3722 N / Anfänger 2381 N (Smith et al. 2000)


def force_damage(t):
    r = FORCE_RATIO.get(t.name)
    if r is None:
        return t.damage
    return (0.10 if t.target == Zone.Head else 0.12) * r


def force_skill_factor(level):
    return 1.0 + (FORCE_SKILL_AT_LEVEL2 - 1.0) * 0.5 * max(0.0, min(2.0, level))


def is_strike_class(c):
    return c in (TechniqueClass.Punch, TechniqueClass.OpenHand, TechniqueClass.Clinch, TechniqueClass.Kick)


# Komplexität: 0 = an einem Kurstag lernbar, 1 = mittel, 2 = braucht Jahre (Annahme nach Trainingspraxis)
SIMPLE = {"PushOff", "DropWeight", "HammerFist", "PalmStrike", "KneeGroin", "GroinKick", "EyePoke", "FaceStrike", "Bite",
          "Headbutt", "Elbow", "GripReleaseThumb", "ThroatStrike", "Frame", "Guard", "StandUp"}
COMPLEX = {"WristLock", "IkkyoArm", "Nikyo", "ShihoNage", "KimuraBearHug", "HipThrow", "SeoiNage", "UchiMata",
           "OsotoGari", "OuchiGari", "FootSweep", "DoubleLeg", "SingleLeg", "ClinchSweep", "IriminNage", "KokyuNage",
           "SideKick", "RoundKickHead", "SpinningBackKick", "AxeKick", "ChiSaoTrap", "StandingSwitch", "SlipCounter"}
EXPERIENCE_PENALTY_PER_COMPLEXITY = 0.6
STRESS_BASE, STRESS_PER_COMPLEXITY = 0.2, 0.25
STRESS_BY_EXPERIENCE = (1.0, 0.75, 0.5)
SKILL_SCALE_BY_EXPERIENCE = (0.0, 0.5, 1.0)


def complexity(t):
    if t is None or t.name in SIMPLE:
        return 0
    return 2 if t.name in COMPLEX else 1


def skill_scale(experience):
    return SKILL_SCALE_BY_EXPERIENCE[int(experience)]


def accuracy_penalty(t, experience, stress, stress_scale=1.0):
    """Abzug auf der Logit-Skala für fehlende Erfahrung und Stress (stress_scale: Streuung, Realismus 2)."""
    c = complexity(t)
    pen = EXPERIENCE_PENALTY_PER_COMPLEXITY * c * (1.0 - SKILL_SCALE_BY_EXPERIENCE[int(experience)])
    if stress:
        pen += (STRESS_BASE + STRESS_PER_COMPLEXITY * c) * STRESS_BY_EXPERIENCE[int(experience)] * stress_scale
    return pen


# Angreifer-Typen (Annahme): untrainiert 50 %, betrunken 25 %, kampferfahren 25 %
DRUNK_SHARE, TRAINED_SHARE = 0.25, 0.25


def draw_attacker(r):
    if r < DRUNK_SHARE:
        return AttackerKind.Betrunken
    return AttackerKind.Kampferfahren if r < DRUNK_SHARE + TRAINED_SHARE else AttackerKind.Untrainiert


@dataclass(frozen=True)
class AttackerProfile:
    speed: float = 1.0
    hit_bonus: float = 0.0
    takedown: float = 1.0
    grab: float = 1.0
    balance_loss: float = 1.0
    balance_recovery: float = 1.0
    stun: float = 1.0


ATTACKER_PROFILES = {
    AttackerKind.Untrainiert: AttackerProfile(),
    # Alkohol: langsamer, ungenauer, schlechteres Gleichgewicht, aber weniger schmerzempfindlich (Annahme)
    AttackerKind.Betrunken: AttackerProfile(0.8, -0.08, 0.8, 0.9, 1.3, 0.6, 0.7),
    # Kampferfahren: trifft besser, bringt öfter zu Boden, steht stabiler (Annahme)
    AttackerKind.Kampferfahren: AttackerProfile(1.05, 0.08, 1.4, 1.15, 0.75, 1.2, 0.9),
}


def predictability(uses_this_episode):
    """Anpassung des Angreifers: ab der vierten gleichen Technik −5 % je Wiederholung, höchstens −20 %."""
    return max(0.8, 1.0 - 0.05 * max(0, uses_this_episode - 3))


# Umgebung: enger Gang (2.2 m breit) und Griff in die Kleidung (Annahmen)
# Enger Gang seit 7.12.2026 aus (wie TechniqueLibrary.cs): alle Kämpfe im offenen Raum. Früher 0.3.
CORRIDOR_CHANCE, CORRIDOR_HALF_WIDTH, CLOTHING_CHANCE = 0.0, 1.1, 0.5
CLOTHING_RELEASE_FACTOR = 0.8
# Verletzungen: Wirkung × (1 − 0.5 × Verletzung), Tempo × (1 − 0.3 × Beinverletzung)
INJURY_EFFECT, INJURY_SPEED = 0.5, 0.3

# ---- Realismus 2 (7.12.2026), wie Realism in TechniqueLibrary.cs: Schrecksekunde, harter Boden, Streuung
FREEZE_MAX_BY_EXPERIENCE = (1.5, 1.0, 0.5)      # s, gleichverteilt 0..max (Kurs, Fortgeschritten, Experte), Annahme
STRESS_SLOWDOWN_BASE = 0.15                     # Dauer × (1 + 0.15 × Stressfaktor), Annahme
HARD_GROUND_CHANCE, HARD_GROUND_TAKEDOWN_DAMAGE, HARD_GROUND_STRIKE_FACTOR = 0.5, 0.06, 1.2
SENSITIVE = {"KneeGroin", "FaceStrike", "Bite", "EyePoke", "GroinKick", "ThroatStrike"}


def freeze_max(experience):
    return FREEZE_MAX_BY_EXPERIENCE[int(experience)]


def stress_slowdown(experience):
    return 1.0 + STRESS_SLOWDOWN_BASE * STRESS_BY_EXPERIENCE[int(experience)]


def is_sensitive(t):
    return t is not None and t.name in SENSITIVE

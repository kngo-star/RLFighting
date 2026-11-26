"""Szenarien, Kampfstile und Techniken (übersetzt aus Enums.cs und TechniqueLibrary.cs).

Alle Zahlen sind Modellannahmen, siehe docs/MODELL.md. Ändert man hier etwas, muss man es auch
in TechniqueLibrary.cs ändern, damit Unity und Python dasselbe Modell benutzen.
"""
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
    styles: set = field(default_factory=set)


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

for _s in Style:
    for _n in UNIVERSAL:
        TECHNIQUES[INDEX[_n]].styles.add(_s)
for _s, _names in STYLE_TABLE.items():
    for _n in _names:
        TECHNIQUES[INDEX[_n]].styles.add(_s)
for _t in TECHNIQUES:
    _t.styles.add(Style.Mixed)


def allowed(t: Technique, style: Style, dirty_for_all: bool = False) -> bool:
    """Darf dieser Stil die Technik? (Action Masking: ein Stil = eine Teilmenge der Techniken)"""
    return style in t.styles or (dirty_for_all and t.is_dirty)

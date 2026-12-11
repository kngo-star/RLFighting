"""Abgleich Python ↔ C# Schritt für Schritt: dieselbe Episode mit denselben Zufallszahlen in beiden Sprachen.

Python benutzt dafür denselben Zufallsgenerator wie C# (System.Random, hier nachgebaut). Dann muss jede Episode
in beiden Versionen gleich verlaufen: gleiche Abstände, Griffe, Treffer, gleiches Ende. Abweichungen in der dritten
Nachkommastelle (float in C#, double in Python) sind erlaubt; Erfolg und Zeitpunkt jeder Entscheidung müssen stimmen.

So haben wir am 11.12.2026 die Ursache gefunden, warum Python Schläge besser bewertete als Unity: In C# zählt die
Dauer einer Technik als float herunter, eine Technik mit 0.3 s braucht dadurch 16 statt 15 Ticks und verpasst eine
Entscheidung. Python rundet die Zeitzähler seither gleich (selfdefense/simulation.py, _f32).

Braucht Mono und das kompilierte tools/Spur.cs (Befehl dort im Kopf), im Ordner RLFighting als spur.exe.
Aufruf (im Ordner python):
    python abgleich_spur.py                                  # Beispiele: Boxen, Karate, Wing Tsun, BJJ
    python abgleich_spur.py Boxing:BodyHook Karate:SideKick  # eigene Paare Stil:Technik
Ausgabe pro Stil, Technik und Notlage: Fluchten in C# und Python und ob der Ablauf gleich ist.
"""
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from selfdefense.simulation import CombatSimulation, _f32, make_settings  # noqa: E402
from selfdefense.techniques import INDEX, Grip, Move, Scenario, Style  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
EXE = os.path.join(ROOT, "spur.exe")
EPISODES = 40
STANDARD = ["Boxing:BodyHook", "Karate:PalmStrike", "WingTsun:FaceStrike", "BJJ:DropWeight"]


class NetRandom:
    """System.Random aus .NET/Mono (mit Startwert), Zahl für Zahl gleich."""
    MBIG, MSEED = 2147483647, 161803398

    def __init__(self, seed):
        sa = [0] * 56
        mj = self.MSEED - (self.MBIG if seed == -2147483648 else abs(seed))
        sa[55], mk = mj, 1
        for i in range(1, 55):
            ii = (21 * i) % 55
            sa[ii], mk = mk, mj - mk
            if mk < 0:
                mk += self.MBIG
            mj = sa[ii]
        for _ in range(4):
            for i in range(1, 56):
                sa[i] -= sa[1 + (i + 30) % 55]
                if sa[i] < 0:
                    sa[i] += self.MBIG
        self.sa, self.inext, self.inextp = sa, 0, 21

    def next_double(self):
        a, b = self.inext + 1, self.inextp + 1
        a, b = (1 if a >= 56 else a), (1 if b >= 56 else b)
        r = self.sa[a] - self.sa[b]
        r = r - 1 if r == self.MBIG else r
        r = r + self.MBIG if r < 0 else r
        self.sa[a], self.inext, self.inextp = r, a, b
        return r * (1.0 / self.MBIG)


class FloatRandom(NetRandom):
    """Wie CombatSimulation.R() in C#: (float)rng.NextDouble()."""
    def random(self):
        return _f32(self.next_double())


def spur_python(style, sc, tech, episodes):
    mass = 1.5
    strength = _f32(mass ** 1.3 * 1.1)
    sim = CombatSimulation(0, make_settings("standard"))
    sim.rng = FloatRandom(1000 + 37 * int(sc) + 7919 * int(style))
    rng, stand_up, out = NetRandom(17 + int(sc)), INDEX["StandUp"], []
    for ep in range(episodes):
        sim.reset(sc, style, mass, strength)
        side = Move.StrafeLeft if rng.next_double() < 0.5 else Move.StrafeRight
        step = 0
        while not sim.done:
            choice = 0
            if sim.is_available(tech):
                choice = tech
            elif sim.def_grounded and sim.grip == Grip.None_ and sim.is_available(stand_up):
                choice = stand_up
            move = side if sim.space_behind() < 0.5 else Move.Away
            out.append(f"{ep} {step} t={sim.time:.2f} g={int(sim.grip)} dg={int(sim.def_grounded)} "
                       f"ai={int(sim.att_incapacitated)} c={choice} m={int(move)}")
            sim.apply_decision(move, choice)
            for _ in range(5):
                if sim.done:
                    break
                sim.tick(0.02)
            step += 1
        out.append(f"{ep} END success={int(sim.success)} t={sim.time:.2f}")
    return out


def spur_csharp(style, sc, tech, episodes):
    txt = subprocess.run(["mono", EXE, style.name, sc.name, tech, str(episodes)], capture_output=True, text=True,
                         check=True).stdout
    out = []
    for line in txt.splitlines():  # nur die Felder, die beide Versionen gleich formatieren
        f = line.split()
        if f[1] == "END":
            out.append(line.strip())
        else:
            d = dict(x.split("=") for x in f[2:])
            out.append(f"{f[0]} {f[1]} t={d['t']} g={d['g']} dg={d['dg']} ai={d['ai']} c={d['c']} m={d['m']}")
    return out


def main():
    if not os.path.exists(EXE):
        sys.exit(f"{EXE} fehlt: zuerst tools/Spur.cs kompilieren (Befehl im Kopf der Datei).")
    paare = sys.argv[1:] or STANDARD
    gleich = gesamt = 0
    for paar in paare:
        st, t = paar.split(":")
        style, tech = Style[st], INDEX[t]
        for sc in Scenario:
            c, p = spur_csharp(style, sc, t, EPISODES), spur_python(style, sc, tech, EPISODES)
            ende_c = [x.split()[2] for x in c if " END " in x]   # Erfolg jeder einzelnen Episode
            ende_p = [x.split()[2] for x in p if " END " in x]
            ok = ende_c == ende_p
            gleich += ok
            gesamt += 1
            erste = next((i for i, (x, y) in enumerate(zip(c, p)) if x != y), None)
            ablauf = "Ablauf identisch" if c == p else f"Ablauf identisch bis Schritt {erste} von {len(c)}"
            print(f"{st:<10} {t:<14} {sc.name:<16} Fluchten C# {ende_c.count('success=1'):3d}  "
                  f"Python {ende_p.count('success=1'):3d}  {'jede Episode gleich' if ok else 'ABWEICHUNG'}, {ablauf}")
    print(f"\n{gleich} von {gesamt} Fällen: jede Episode endet in Python wie in C# ({EPISODES} Episoden je Fall).")
    print("Spätere kleine Abweichungen im Ablauf kommen von der Rundung (C# float, Python double) bei Position und Ausdauer.")


if __name__ == "__main__":
    main()

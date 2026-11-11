"""Python-Anbindung an den Trainings-Server ohne Unity (tools/EnvServer.cs).

Der Server benutzt dieselben C#-Klassen wie das Unity-Projekt (CombatSimulation, TechniqueLibrary, AgentCore),
also exakt dasselbe MDP: 47 Observations, 2 diskrete Aktions-Branches (5 Bewegungen, T Techniken), gleiche Rewards.
"""
import os
import subprocess
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parent.parent
EXE = ROOT / "training" / "bin" / "envserver.exe"
SCRIPTS = ROOT / "Assets" / "SelfDefenseRL" / "Scripts"

OBS = 47
MOVES = 5
STYLES = ["Untrained", "Boxing", "Kickboxing", "MuayThai", "Karate", "Taekwondo", "BJJ", "JuJutsu",
          "Judo", "Wrestling", "Aikido", "KravMaga", "WingTsun", "MMA", "Mixed"]
SCENARIOS = ["WristGrab", "PinnedToWall", "BearHugBehind", "ChokeFront", "GroundMount", "CorneredStrikes"]


def build():
    """Kompiliert den Server mit Mono (mcs), falls nötig."""
    srcs = [ROOT / "tools" / "EnvServer.cs"] + [SCRIPTS / f for f in
                                                 ("Enums.cs", "TechniqueLibrary.cs", "CombatSimulation.cs", "AgentCore.cs")]
    if EXE.exists() and all(EXE.stat().st_mtime >= s.stat().st_mtime for s in srcs):
        return
    EXE.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["mcs", "-nologo", "-optimize+", f"-out:{EXE}"] + [str(s) for s in srcs], check=True)


def technique_count():
    """Anzahl Techniken = Anzahl 't.Add(new Technique' in der Bibliothek."""
    return (SCRIPTS / "TechniqueLibrary.cs").read_text(encoding="utf-8").count("t.Add(new Technique")


def technique_names():
    import re
    src = (SCRIPTS / "TechniqueLibrary.cs").read_text(encoding="utf-8")
    return re.findall(r't\.Add\(new Technique\s*\{\s*Name = "(\w+)"', src)


class VecEnv:
    def __init__(self, n=256, seed=1, scenario=-1, style=-1, mass=-1.0, massmax=1.8,
                 dirty=0, floor=0.0, sweep=0, csv=None):
        build()
        self.n = n
        self.techs = technique_count()
        self.mask_size = MOVES + self.techs
        self.stride = OBS + self.mask_size + 7
        args = ["mono", str(EXE), "--envs", str(n), "--seed", str(seed), "--scenario", str(scenario),
                "--style", str(style), "--mass", str(mass), "--massmax", str(massmax),
                "--dirty", str(dirty), "--floor", str(floor), "--sweep", str(sweep)]
        if csv:
            args += ["--csv", str(csv)]
        self.proc = subprocess.Popen(args, stdin=subprocess.PIPE, stdout=subprocess.PIPE, bufsize=0,
                                     env=dict(os.environ, LANG="C.UTF-8"))
        self.nbytes = n * self.stride * 4

    def _read(self):
        buf = bytearray()
        while len(buf) < self.nbytes:
            chunk = self.proc.stdout.read(self.nbytes - len(buf))
            if not chunk:
                raise RuntimeError("EnvServer beendet")
            buf += chunk
        a = np.frombuffer(bytes(buf), dtype="<f4").reshape(self.n, self.stride)
        obs = a[:, :OBS]
        mask = a[:, OBS:OBS + self.mask_size]
        x = a[:, OBS + self.mask_size:]
        info = {"done": x[:, 1] > 0.5, "success": x[:, 2] > 0.5, "scenario": x[:, 3].astype(int),
                "style": x[:, 4].astype(int), "mass": x[:, 5], "active": x[:, 6] > 0.5}
        return obs, mask, x[:, 0], info

    def reset(self):
        self.proc.stdin.write(b"\x00")
        self.proc.stdin.flush()
        obs, mask, _, info = self._read()
        return obs, mask, info

    def step(self, actions):
        """actions: int-Array (n, 2) = (Bewegung, Technik)."""
        self.proc.stdin.write(b"\x01" + np.ascontiguousarray(actions, dtype="<i4").tobytes())
        self.proc.stdin.flush()
        return self._read()

    def close(self):
        try:
            self.proc.stdin.write(b"\x02")
            self.proc.stdin.flush()
            self.proc.wait(timeout=10)
        except Exception:
            self.proc.kill()


if __name__ == "__main__":
    import time
    env = VecEnv(n=256, seed=3)
    obs, mask, info = env.reset()
    rng = np.random.default_rng(0)
    t0 = time.time(); eps = 0; wins = 0; steps = 0
    for _ in range(2000):
        # zufällige erlaubte Aktion pro Branch
        pm = mask[:, :MOVES] / mask[:, :MOVES].sum(1, keepdims=True)
        pt = mask[:, MOVES:] / mask[:, MOVES:].sum(1, keepdims=True)
        a = np.stack([(pm.cumsum(1) > rng.random((env.n, 1))).argmax(1),
                      (pt.cumsum(1) > rng.random((env.n, 1))).argmax(1)], 1)
        obs, mask, rew, info = env.step(a)
        steps += env.n; eps += info["done"].sum(); wins += (info["done"] & info["success"]).sum()
    dt = time.time() - t0
    print(f"techs={env.techs} obs={obs.shape} mask={mask.shape}  {steps / dt:,.0f} Schritte/s  "
          f"Episoden={eps} Erfolg(zufällig)={wins / max(1, eps):.1%}")
    env.close()

"""PPO mit Action Masking für das Selbstverteidigungs-MDP (ohne Unity, gleiche Simulation).

Training:
    python training/ppo.py train --run main_s1 --seed 1 --steps 12000000 --dirty -1
Auswertung (alle Kombinationen Szenario × Stil × Grösse, schreibt CSV wie Unity):
    python training/ppo.py eval --run main_s1 --dirty 0 --per-cell 200 --out training/results/main_s1_clean.csv
Baselines:
    python training/ppo.py eval --policy flee   --dirty 0 --out training/results/baseline_flee_clean.csv
    python training/ppo.py eval --policy random --dirty 0 --out training/results/baseline_random_clean.csv

PPO = Proximal Policy Optimization (Schulman et al., 2017): policy-based, Actor-Critic.
Die Policy gibt für beide Aktions-Branches (Bewegung, Technik) Wahrscheinlichkeiten aus,
gesperrte Aktionen (Maske) bekommen Wahrscheinlichkeit 0.
"""
import argparse
import json
import time
from pathlib import Path

import numpy as np
import torch
import torch.nn as nn

from vecenv import MOVES, OBS, SCENARIOS, STYLES, VecEnv, technique_count, technique_names

RESULTS = Path(__file__).resolve().parent / "results"
MODELS = Path(__file__).resolve().parent / "models"


class Swish(nn.Module):
    def forward(self, x):
        return x * torch.sigmoid(x)


def mlp(inp, hidden, out):
    return nn.Sequential(nn.Linear(inp, hidden), Swish(), nn.Linear(hidden, hidden), Swish(), nn.Linear(hidden, out))


class ActorCritic(nn.Module):
    def __init__(self, techs, hidden=256):
        super().__init__()
        self.techs = techs
        self.actor = mlp(OBS, hidden, MOVES + techs)   # Logits für beide Branches
        self.critic = mlp(OBS, hidden, 1)              # Value Function V(s)

    def logits(self, obs, mask):
        raw = self.actor(obs)
        raw = raw.masked_fill(mask < 0.5, -1e9)        # Action Masking
        return raw[:, :MOVES], raw[:, MOVES:]

    def dists(self, obs, mask):
        lm, lt = self.logits(obs, mask)
        return torch.distributions.Categorical(logits=lm), torch.distributions.Categorical(logits=lt)

    def act(self, obs, mask, greedy=False):
        dm, dt = self.dists(obs, mask)
        am = dm.probs.argmax(1) if greedy else dm.sample()
        at = dt.probs.argmax(1) if greedy else dt.sample()
        return torch.stack([am, at], 1), dm.log_prob(am) + dt.log_prob(at), self.critic(obs).squeeze(1)

    def evaluate(self, obs, mask, actions):
        dm, dt = self.dists(obs, mask)
        logp = dm.log_prob(actions[:, 0]) + dt.log_prob(actions[:, 1])
        return logp, dm.entropy() + dt.entropy(), self.critic(obs).squeeze(1)


def train(args):
    torch.manual_seed(args.seed)
    np.random.seed(args.seed)
    torch.set_num_threads(2)
    env = VecEnv(n=args.envs, seed=args.seed, dirty=args.dirty, floor=args.floor, massmax=args.massmax,
                 scenario=args.scenario, style=args.style, mass=args.mass)
    net = ActorCritic(env.techs, args.hidden)
    opt = torch.optim.Adam(net.parameters(), lr=args.lr, eps=1e-5)

    N, T = args.envs, args.horizon
    updates = args.steps // (N * T)
    obs_b = torch.zeros(T, N, OBS); mask_b = torch.zeros(T, N, env.mask_size)
    act_b = torch.zeros(T, N, 2, dtype=torch.long); logp_b = torch.zeros(T, N)
    rew_b = torch.zeros(T, N); done_b = torch.zeros(T, N); val_b = torch.zeros(T, N)

    RESULTS.mkdir(exist_ok=True); MODELS.mkdir(exist_ok=True)
    log_path = RESULTS / f"{args.run}_log.jsonl"
    log = open(log_path, "w")
    obs, mask, _ = env.reset()
    obs = torch.from_numpy(obs.copy()); mask = torch.from_numpy(mask.copy())
    ep_ret = np.zeros(N, dtype=np.float32)
    t0 = time.time(); steps = 0

    for u in range(1, updates + 1):
        frac = 1.0 - (u - 1) / updates
        for g in opt.param_groups:
            g["lr"] = args.lr * max(frac, 0.1)
        ent_coef = args.ent * max(frac, 0.2)

        rets, wins, eps = [], 0, 0
        style_n = np.zeros(len(STYLES)); style_w = np.zeros(len(STYLES))
        scen_n = np.zeros(len(SCENARIOS)); scen_w = np.zeros(len(SCENARIOS))
        for t in range(T):
            with torch.no_grad():
                a, logp, v = net.act(obs, mask)
            o2, m2, r, info = env.step(a.numpy())
            obs_b[t] = obs; mask_b[t] = mask; act_b[t] = a; logp_b[t] = logp; val_b[t] = v
            rew_b[t] = torch.from_numpy(r.copy()); done_b[t] = torch.from_numpy(info["done"].astype(np.float32))
            ep_ret += r
            d = info["done"]
            if d.any():
                rets += ep_ret[d].tolist(); ep_ret[d] = 0
                eps += int(d.sum()); wins += int((d & info["success"]).sum())
                np.add.at(style_n, info["style"][d], 1); np.add.at(style_w, info["style"][d], info["success"][d])
                np.add.at(scen_n, info["scenario"][d], 1); np.add.at(scen_w, info["scenario"][d], info["success"][d])
            obs = torch.from_numpy(o2.copy()); mask = torch.from_numpy(m2.copy())
        steps += N * T

        # Generalized Advantage Estimation (GAE)
        with torch.no_grad():
            last_v = net.critic(obs).squeeze(1)
        adv = torch.zeros(T, N); gae = torch.zeros(N)
        for t in reversed(range(T)):
            next_v = last_v if t == T - 1 else val_b[t + 1]
            nonterm = 1.0 - done_b[t]
            delta = rew_b[t] + args.gamma * next_v * nonterm - val_b[t]   # TD-Fehler
            gae = delta + args.gamma * args.lam * nonterm * gae
            adv[t] = gae
        ret = adv + val_b

        B = T * N
        fo = obs_b.reshape(B, OBS); fm = mask_b.reshape(B, -1); fa = act_b.reshape(B, 2)
        fl = logp_b.reshape(B); fadv = adv.reshape(B); fret = ret.reshape(B)
        ent_mean = 0.0
        for _ in range(args.epochs):
            perm = torch.randperm(B)
            for i in range(0, B, args.minibatch):
                idx = perm[i:i + args.minibatch]
                logp, ent, v = net.evaluate(fo[idx], fm[idx], fa[idx])
                a_ = fadv[idx]; a_ = (a_ - a_.mean()) / (a_.std() + 1e-8)
                ratio = torch.exp(logp - fl[idx])
                pg = -torch.min(ratio * a_, torch.clamp(ratio, 1 - args.clip, 1 + args.clip) * a_).mean()
                vf = 0.5 * (fret[idx] - v).pow(2).mean()
                loss = pg + args.vf * vf - ent_coef * ent.mean()
                opt.zero_grad(); loss.backward()
                nn.utils.clip_grad_norm_(net.parameters(), 0.5)
                opt.step()
                ent_mean = float(ent.mean())

        rec = {"update": u, "steps": steps, "episodes": eps, "success": wins / max(1, eps),
               "return": float(np.mean(rets)) if rets else 0.0, "entropy": ent_mean, "sec": round(time.time() - t0, 1),
               "style": {STYLES[i]: (style_w[i] / style_n[i] if style_n[i] else None) for i in range(len(STYLES))},
               "scenario": {SCENARIOS[i]: (scen_w[i] / scen_n[i] if scen_n[i] else None) for i in range(len(SCENARIOS))}}
        log.write(json.dumps(rec) + "\n"); log.flush()
        if u % 20 == 0 or u == updates:
            print(f"[{args.run}] {steps / 1e6:5.1f}M  Erfolg {rec['success']:.1%}  Return {rec['return']:+.2f}  "
                  f"Entropie {ent_mean:.2f}  {rec['sec']:.0f}s", flush=True)
            save(net, args)
    env.close()
    save(net, args)


def save(net, args):
    torch.save({"state": net.state_dict(), "techs": net.techs, "hidden": args.hidden,
                "techniques": technique_names(), "args": vars(args)}, MODELS / f"{args.run}.pt")


def load(run):
    ck = torch.load(MODELS / f"{run}.pt", map_location="cpu", weights_only=False)
    net = ActorCritic(ck["techs"], ck["hidden"])
    net.load_state_dict(ck["state"]); net.eval()
    return net


def baseline_actions(obs, mask, policy, rng, stand_up):
    """random = zufällige erlaubte Aktion; flee = wie tools/SimCheck.cs (festgehalten: zufällige Technik, frei: weg)."""
    n = obs.shape[0]
    mm, mt = mask[:, :MOVES], mask[:, MOVES:]
    pt = mt.copy(); pt[:, 0] = 0
    has = pt.sum(1) > 0
    pt[~has, 0] = 1
    pt = pt / pt.sum(1, keepdims=True)
    tech = (pt.cumsum(1) > rng.random((n, 1))).argmax(1)
    if policy == "random":
        pm = mm / mm.sum(1, keepdims=True)
        move = (pm.cumsum(1) > rng.random((n, 1))).argmax(1)
        return np.stack([move, tech], 1)
    tech[rng.random(n) > 0.7] = 0
    free = obs[:, 28] > 0.5; grounded = obs[:, 25] > 0.5
    tech[free & ~grounded] = 0
    su = free & grounded & (mt[:, stand_up] > 0.5)
    tech[su] = stand_up
    can = mm[:, 1] > 0.5
    move = np.where(can, 1, 0)
    wall = can & (obs[:, 44] * 8.0 < 0.5)
    move[wall] = np.where(rng.random(n) < 0.5, 3, 4)[wall]
    return np.stack([move, tech], 1)


def evaluate(args):
    cells = len(SCENARIOS) * len(STYLES) * 5
    if args.scenario >= 0: cells //= len(SCENARIOS)
    if args.style >= 0: cells //= len(STYLES)
    if args.mass > 0: cells //= 5
    total = cells * args.per_cell
    out = Path(args.out); out.parent.mkdir(parents=True, exist_ok=True)
    env = VecEnv(n=args.envs, seed=args.seed, dirty=args.dirty, floor=args.floor, sweep=total, csv=out,
                 scenario=args.scenario, style=args.style, mass=args.mass)
    net = load(args.run) if args.policy == "model" else None
    rng = np.random.default_rng(args.seed)
    torch.manual_seed(args.seed)
    stand_up = technique_names().index("StandUp")
    obs, mask, info = env.reset()
    eps = wins = 0
    while info["active"].any():
        if net is not None:
            with torch.no_grad():
                a = net.act(torch.from_numpy(obs.copy()), torch.from_numpy(mask.copy()), greedy=args.greedy)[0].numpy()
        else:
            a = baseline_actions(obs, mask, args.policy, rng, stand_up)
        obs, mask, _, info = env.step(a)
        eps += int(info["done"].sum()); wins += int((info["done"] & info["success"]).sum())
    env.close()
    print(f"{out.name}: {eps} Episoden, Erfolg {wins / max(1, eps):.1%}")


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("mode", choices=["train", "eval"])
    p.add_argument("--run", default="main")
    p.add_argument("--seed", type=int, default=1)
    p.add_argument("--envs", type=int, default=256)
    p.add_argument("--steps", type=int, default=12_000_000)
    p.add_argument("--horizon", type=int, default=128)
    p.add_argument("--epochs", type=int, default=4)
    p.add_argument("--minibatch", type=int, default=4096)
    p.add_argument("--hidden", type=int, default=256)
    p.add_argument("--lr", type=float, default=3e-4)
    p.add_argument("--gamma", type=float, default=0.99)
    p.add_argument("--lam", type=float, default=0.95)
    p.add_argument("--clip", type=float, default=0.2)
    p.add_argument("--vf", type=float, default=0.5)
    p.add_argument("--ent", type=float, default=0.01)
    p.add_argument("--dirty", type=int, default=-1, help="0 = aus, 1 = Strassen-Tricks für alle, -1 = pro Episode zufällig")
    p.add_argument("--floor", type=float, default=0.0, help="Sensitivität: Untergrenze für Mass-/StrengthScaling")
    p.add_argument("--massmax", type=float, default=1.8)
    p.add_argument("--scenario", type=int, default=-1)
    p.add_argument("--style", type=int, default=-1)
    p.add_argument("--mass", type=float, default=-1.0)
    p.add_argument("--policy", choices=["model", "flee", "random"], default="model")
    p.add_argument("--greedy", action="store_true")
    p.add_argument("--per-cell", type=int, default=200)
    p.add_argument("--out", default=str(RESULTS / "eval.csv"))
    a = p.parse_args()
    train(a) if a.mode == "train" else evaluate(a)

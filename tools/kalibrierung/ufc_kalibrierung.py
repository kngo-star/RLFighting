#!/usr/bin/env python3
"""
Kalibrierung der Trefferquoten aus echten Kampfdaten (UFC).

Quelle: offizielle UFC-Statistiken von ufcstats.com, als CSV gesammelt von
https://github.com/Greco1899/scrape_ufc_stats (wird täglich aktualisiert).

Was das Skript berechnet (nur Kämpfe unter den Unified Rules, ab 28.09.2001):
  * Trefferquote "signifikanter Schläge" nach Ziel (Kopf, Körper, Beine)
  * Trefferquote nach Lage (Distanz, Clinch, Boden)
  * Takedown-Quote (gelungene / versuchte Würfe zu Boden)
  * Einfluss der Reichweite auf die Trefferquote auf Distanz (logistisches Modell)
  * Einfluss der Körpergrösse auf die Takedown-Quote
  * Zusatz: Open-Weight-Kämpfe der frühen UFC (1993-2001), wie oft gewinnt die leichtere Person?

Ausgabe:
  docs/kalibrierung/ufc_ergebnisse.json        alle Zahlen mit Stichprobengrösse und 95-%-Intervallen
  docs/kalibrierung/ufc_reichweite.png         Diagramm Reichweite → Trefferquote
  Assets/SelfDefenseRL/Scripts/CalibrationData.Ufc.cs   (automatisch erzeugt, nicht von Hand ändern)

Aufruf aus dem Projektordner:
  python tools/kalibrierung/ufc_kalibrierung.py
Benötigt: pandas, numpy, statsmodels, matplotlib  (pip install pandas numpy statsmodels matplotlib)
"""
import json
import math
import os
import sys
import urllib.request
from datetime import date

import numpy as np
import pandas as pd

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DATA = os.path.join(ROOT, "tools", "kalibrierung", "daten", "ufc")
DOCS = os.path.join(ROOT, "docs", "kalibrierung")
CS_OUT = os.path.join(ROOT, "Assets", "SelfDefenseRL", "Scripts", "CalibrationData.Ufc.cs")
RAW = "https://raw.githubusercontent.com/Greco1899/scrape_ufc_stats/main/"
FILES = ["ufc_fight_stats.csv", "ufc_fighter_tott.csv", "ufc_fight_results.csv", "ufc_event_details.csv"]
UNIFIED_RULES = pd.Timestamp("2001-09-28")  # UFC 33, ab hier gelten die heutigen Regeln


# ---------------------------------------------------------------- Hilfen
def download():
    os.makedirs(DATA, exist_ok=True)
    for f in FILES:
        p = os.path.join(DATA, f)
        if not os.path.exists(p):
            print("lade", f, "...")
            urllib.request.urlretrieve(RAW + f, p)


def parse_of(col):
    """'11 of 25' → (11, 25)"""
    parts = col.astype(str).str.extract(r"(\d+)\s+of\s+(\d+)").astype(float)
    return parts[0], parts[1]


def inches(s):
    """5' 11\" → 71.0, '72\"' → 72.0, '--' → NaN"""
    s = str(s)
    if "'" in s:
        ft, rest = s.split("'", 1)
        rest = rest.replace('"', "").strip() or "0"
        return float(ft) * 12 + float(rest)
    s = s.replace('"', "").strip()
    try:
        return float(s)
    except ValueError:
        return float("nan")


def wilson(k, n, z=1.96):
    if n == 0:
        return (float("nan"),) * 3
    p = k / n
    d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return p, c - h, c + h


def rate(landed, attempted):
    k, n = float(landed.sum()), float(attempted.sum())
    p, lo, hi = wilson(k, n)
    return {"quote": round(p, 4), "ci95": [round(lo, 4), round(hi, 4)], "treffer": int(k), "versuche": int(n)}


def glm_logit(landed, attempted, x, name):
    """Binomiales Modell logit(p) = a + b·x, Überdispersion über Pearson-Chi² korrigiert."""
    import statsmodels.api as sm
    m = attempted > 0
    y = np.column_stack([landed[m], attempted[m] - landed[m]])
    X = sm.add_constant(np.asarray(x[m], dtype=float))
    res = sm.GLM(y, X, family=sm.families.Binomial()).fit(scale="X2")
    b, se = float(res.params[1]), float(res.bse[1])
    return {"name": name, "a": round(float(res.params[0]), 5), "b": round(b, 6), "se": round(se, 6),
            "ci95": [round(b - 1.96 * se, 6), round(b + 1.96 * se, 6)], "p": float(res.pvalues[1]),
            "n_zeilen": int(m.sum())}


# ---------------------------------------------------------------- Laden
def load():
    s = pd.read_csv(os.path.join(DATA, "ufc_fight_stats.csv")).dropna(subset=["FIGHTER"])
    e = pd.read_csv(os.path.join(DATA, "ufc_event_details.csv"))
    r = pd.read_csv(os.path.join(DATA, "ufc_fight_results.csv"))
    t = pd.read_csv(os.path.join(DATA, "ufc_fighter_tott.csv"))
    for df in (s, e, r):
        for c in ("EVENT", "BOUT"):
            if c in df:
                df[c] = df[c].astype(str).str.strip()
    s["FIGHTER"] = s["FIGHTER"].astype(str).str.strip()
    e["DATE"] = pd.to_datetime(e["DATE"], format="%B %d, %Y")
    s = s.merge(e[["EVENT", "DATE"]], on="EVENT", how="left")
    for col in ["SIG.STR.", "TD", "HEAD", "BODY", "LEG", "DISTANCE", "CLINCH", "GROUND"]:
        k, n = parse_of(s[col])
        s[col + "_L"], s[col + "_A"] = k, n
    # Körpermasse: Namen, die doppelt vorkommen, sind nicht eindeutig → weglassen
    t["FIGHTER"] = t["FIGHTER"].astype(str).str.strip()
    t = t[~t["FIGHTER"].duplicated(keep=False)].copy()
    t["height_in"] = t["HEIGHT"].map(inches)
    t["reach_in"] = t["REACH"].map(inches)
    t["weight_lb"] = t["WEIGHT"].astype(str).str.extract(r"(\d+)").astype(float)[0]
    return s, e, r, t


def per_fight(s, t):
    """Eine Zeile pro Kampf und Person (Runden zusammengezählt) mit Massen beider Seiten."""
    cols = [c for c in s.columns if c.endswith("_L") or c.endswith("_A")]
    g = s.groupby(["EVENT", "BOUT", "FIGHTER", "DATE"], as_index=False)[cols].sum()

    def opponent(row):
        names = [n.strip() for n in row["BOUT"].split(" vs. ")]
        others = [n for n in names if n != row["FIGHTER"]]
        return others[0] if len(others) == 1 else None

    g["OPP"] = g.apply(opponent, axis=1)
    body = t.set_index("FIGHTER")[["height_in", "reach_in", "weight_lb"]]
    g = g.join(body, on="FIGHTER").join(body.add_prefix("opp_"), on="OPP")
    return g


# ---------------------------------------------------------------- Auswertung
def main():
    download()
    s, e, r, t = load()
    os.makedirs(DOCS, exist_ok=True)
    mod = s[s["DATE"] >= UNIFIED_RULES]
    n_fights = mod.groupby(["EVENT", "BOUT"]).ngroups
    n_rounds = mod.groupby(["EVENT", "BOUT", "ROUND"]).ngroups
    out = {
        "quelle": "ufcstats.com via github.com/Greco1899/scrape_ufc_stats",
        "erstellt": date.today().isoformat(),
        "zeitraum": [mod["DATE"].min().date().isoformat(), mod["DATE"].max().date().isoformat()],
        "kaempfe": int(n_fights), "runden": int(n_rounds),
        "signifikante_schlaege": rate(mod["SIG.STR._L"], mod["SIG.STR._A"]),
        "ziel": {z: rate(mod[c + "_L"], mod[c + "_A"]) for z, c in
                 [("kopf", "HEAD"), ("koerper", "BODY"), ("beine", "LEG")]},
        "lage": {z: rate(mod[c + "_L"], mod[c + "_A"]) for z, c in
                 [("distanz", "DISTANCE"), ("clinch", "CLINCH"), ("boden", "GROUND")]},
        "takedown": rate(mod["TD_L"], mod["TD_A"]),
    }

    # Unterschiede zwischen Personen: Karriere-Trefferquote (mind. 200 Versuche)
    car = mod.groupby("FIGHTER")[["SIG.STR._L", "SIG.STR._A"]].sum()
    car = car[car["SIG.STR._A"] >= 200]
    q = (car["SIG.STR._L"] / car["SIG.STR._A"]).quantile([0.1, 0.25, 0.5, 0.75, 0.9])
    out["streuung_personen"] = {"n_personen": int(len(car)),
                                "quantile": {f"p{int(k * 100)}": round(float(v), 4) for k, v in q.items()}}

    # Grössenverhältnis: Körpergrösse ~ Gewicht^b über alle Kämpferinnen und Kämpfer (nur Info)
    tt = t.dropna(subset=["height_in", "weight_lb"])
    tt = tt[(tt["weight_lb"] >= 110) & (tt["weight_lb"] <= 270)]
    b_hw = float(np.polyfit(np.log(tt["weight_lb"]), np.log(tt["height_in"]), 1)[0])
    rr = t.dropna(subset=["height_in", "reach_in"])
    out["koerperbau"] = {"groesse_gewicht_exponent": round(b_hw, 4), "n": int(len(tt)),
                         "reichweite_durch_groesse_median": round(float((rr["reach_in"] / rr["height_in"]).median()), 4)}

    # Reichweite → Trefferquote auf Distanz, Grösse → Takedown-Quote
    pf = per_fight(mod, t)
    d = pf.dropna(subset=["reach_in", "opp_reach_in"])
    d = d[d["DISTANCE_A"] > 0]
    x = 100 * np.log(d["reach_in"].values / d["opp_reach_in"].values)  # ≈ Prozent Reichweitenvorteil
    out["reichweite_distanz"] = glm_logit(d["DISTANCE_L"].values, d["DISTANCE_A"].values, x,
                                          "logit(Trefferquote Distanz) = a + b · (100·ln(Reichweite/Reichweite Gegner))")
    dh = pf.dropna(subset=["height_in", "opp_height_in"])
    dh = dh[dh["TD_A"] > 0]
    xh = 100 * np.log(dh["height_in"].values / dh["opp_height_in"].values)
    out["groesse_takedown"] = glm_logit(dh["TD_L"].values, dh["TD_A"].values, xh,
                                        "logit(Takedown-Quote) = a + b · (100·ln(Grösse/Grösse Gegner))")

    # Diagramm: Trefferquote nach Reichweitenvorteil (Klassen) + Modell
    try:
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
        bins = np.array([-12, -8, -5, -3, -1, 1, 3, 5, 8, 12])
        cls = pd.cut(x, bins)
        grp = pd.DataFrame({"c": cls, "L": d["DISTANCE_L"].values, "A": d["DISTANCE_A"].values}).groupby("c", observed=True).sum()
        mids = [iv.mid for iv in grp.index]
        acc = grp["L"] / grp["A"]
        ci = [wilson(l, a) for l, a in zip(grp["L"], grp["A"])]
        fig, ax = plt.subplots(figsize=(7, 4), dpi=130)
        ax.errorbar(mids, acc, yerr=[[a - c[1] for a, c in zip(acc, ci)], [c[2] - a for a, c in zip(acc, ci)]],
                    fmt="o", color="#2a6f97", capsize=3, label="UFC-Daten (Klassen, 95 %-Intervall)")
        xs = np.linspace(-12, 12, 100)
        rd = out["reichweite_distanz"]
        ax.plot(xs, 1 / (1 + np.exp(-(rd["a"] + rd["b"] * xs))), color="#c44536", label="logistisches Modell")
        ax.set_xlabel("Reichweitenvorteil gegenüber Gegner (%)")
        ax.set_ylabel("Trefferquote Schläge auf Distanz")
        ax.set_ylim(0.30, 0.50)  # ehrliche Skala: die Kurve ist praktisch flach
        ax.set_title(f"Reichweite und Trefferquote ({out['kaempfe']} UFC-Kämpfe)")
        ax.grid(alpha=0.3)
        ax.legend(frameon=False)
        fig.tight_layout()
        fig.savefig(os.path.join(DOCS, "ufc_reichweite.png"))
    except Exception as ex:  # Diagramm ist optional
        print("Diagramm übersprungen:", ex)

    # Zusatz: frühe Open-Weight-Kämpfe (kaum Regeln, grosse Gewichtsunterschiede)
    ow = r[r["WEIGHTCLASS"].astype(str).str.contains("Open Weight")].copy()
    ow = ow[ow["OUTCOME"].isin(["W/L", "L/W"])]
    body = t.set_index("FIGHTER")["weight_lb"]
    names = ow["BOUT"].str.split(" vs. ", n=1, expand=True)
    ow["w1"] = names[0].str.strip().map(body)
    ow["w2"] = names[1].str.strip().map(body)
    ow = ow.dropna(subset=["w1", "w2"])
    ow = ow[ow["w1"] != ow["w2"]]
    light_won = np.where(ow["w1"] < ow["w2"], ow["OUTCOME"] == "W/L", ow["OUTCOME"] == "L/W")
    ratio = np.maximum(ow["w1"], ow["w2"]) / np.minimum(ow["w1"], ow["w2"])
    big = ratio >= 1.2
    out["open_weight"] = {
        "hinweis": "Gewicht = zuletzt gemeldetes Kampfgewicht der Person, nicht am Kampftag gemessen",
        "kaempfe": int(len(ow)),
        "leichtere_gewinnt": rate(pd.Series(light_won.astype(float)), pd.Series(np.ones(len(ow)))),
        "leichtere_gewinnt_ab_20_prozent": rate(pd.Series(light_won[big].astype(float)), pd.Series(np.ones(int(big.sum())))),
    }

    write_cs(out)
    with open(os.path.join(DOCS, "ufc_ergebnisse.json"), "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=2)
    print(json.dumps(out, ensure_ascii=False, indent=2))


def write_cs(o):
    f = lambda v: f"{v:.4f}f"
    rd, gt = o["reichweite_distanz"], o["groesse_takedown"]
    # Effekt nur verwenden, wenn er gesichert (95-%-Intervall ohne 0) UND praktisch relevant ist
    # (mehr als 1 Prozentpunkt Unterschied bei 10 % Vorteil). Sonst 0 = "kein messbarer Einfluss".
    def usable(m):
        sig = m["ci95"][0] > 0 or m["ci95"][1] < 0
        p0 = 1 / (1 + math.exp(-m["a"]))
        p10 = 1 / (1 + math.exp(-(m["a"] + 10 * m["b"])))
        m["effekt_bei_10_prozent_pp"] = round(100 * (p10 - p0), 3)
        m["verwendet"] = bool(sig and abs(p10 - p0) > 0.01)
        return m["b"] if m["verwendet"] else 0.0
    reach_b = usable(rd)
    td_b = usable(gt)
    cs = f"""// <auto-generated>
// Erzeugt von tools/kalibrierung/ufc_kalibrierung.py am {o['erstellt']}. Nicht von Hand ändern,
// sondern das Skript neu laufen lassen. Quelle: {o['quelle']}
// Zeitraum {o['zeitraum'][0]} bis {o['zeitraum'][1]}, {o['kaempfe']} Kämpfe, {o['runden']} Runden (Unified Rules).
// </auto-generated>
namespace SelfDefenseRL
{{
    public static partial class CalibrationData
    {{
        public const string UfcSource = "{o['quelle']}, {o['zeitraum'][0]} bis {o['zeitraum'][1]}, {o['kaempfe']} Kämpfe";
        public const int UfcFights = {o['kaempfe']};

        // Trefferquote signifikanter Schläge (alle / nach Ziel / nach Lage)
        public const float StrikeAccAll = {f(o['signifikante_schlaege']['quote'])};
        public const float StrikeAccHead = {f(o['ziel']['kopf']['quote'])};
        public const float StrikeAccBody = {f(o['ziel']['koerper']['quote'])};
        public const float StrikeAccLegs = {f(o['ziel']['beine']['quote'])};
        public const float StrikeAccDistance = {f(o['lage']['distanz']['quote'])};
        public const float StrikeAccClinch = {f(o['lage']['clinch']['quote'])};
        public const float StrikeAccGround = {f(o['lage']['boden']['quote'])};

        // Gelungene / versuchte Takedowns
        public const float TakedownAcc = {f(o['takedown']['quote'])};

        // Logit-Änderung pro 1 % Reichweitenvorteil (Schläge auf Distanz), 95-%-KI [{rd['ci95'][0]:.4f}, {rd['ci95'][1]:.4f}],
        // Effekt bei 10 % Vorteil: {rd['effekt_bei_10_prozent_pp']:+.2f} Prozentpunkte → {'verwendet' if rd['verwendet'] else '0 = kein praktisch relevanter Einfluss'}
        public const float ReachLogitPerPercent = {reach_b:.5f}f;
        // Logit-Änderung pro 1 % Grössenvorteil (Takedowns), 95-%-KI [{gt['ci95'][0]:.4f}, {gt['ci95'][1]:.4f}],
        // Effekt bei 10 % Vorteil: {gt['effekt_bei_10_prozent_pp']:+.2f} Prozentpunkte → {'verwendet' if gt['verwendet'] else '0 = nicht gesichert'}
        public const float HeightLogitPerPercentTakedown = {td_b:.5f}f;
    }}
}}
"""
    os.makedirs(os.path.dirname(CS_OUT), exist_ok=True)
    with open(CS_OUT, "w", encoding="utf-8") as fh:
        fh.write(cs)
    print("geschrieben:", CS_OUT)


if __name__ == "__main__":
    sys.exit(main())

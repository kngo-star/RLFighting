"""Auswertung eines ML-Agents-Laufs aus TensorBoard: Lernkurve und Fluchtquote pro Stil und Notlage.

Start (im Ordner RLFighting, mit einem Python, in dem tensorboard installiert ist):
    python tools/auswertung_training.py offen_v1 [realistisch_v1 ...]
Ergebnis: docs/training/<lauf>_lernkurve.png, docs/training/<lauf>.md, docs/training/vergleich.png (bei mehreren Läufen)

Die Fluchtquote "am Ende" ist das Mittel der letzten 10 % der Schritte (Training mit Exploration, 16 Arenen).
"""
import glob
import os
import sys

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from tensorboard.backend.event_processing.event_accumulator import EventAccumulator

STIL_DE = {"Untrained": "Untrainiert", "Boxing": "Boxen", "Kickboxing": "Kickboxen", "MuayThai": "Muay Thai",
           "Karate": "Karate", "Taekwondo": "Taekwondo", "BJJ": "BJJ", "JuJutsu": "Ju-Jutsu", "Judo": "Judo",
           "Wrestling": "Ringen", "Aikido": "Aikido", "KravMaga": "Krav Maga", "WingTsun": "Wing Tsun",
           "MMA": "MMA", "Mixed": "Alle Techniken"}
LAGE_DE = {"WristGrab": "Handgelenk gepackt", "PinnedToWall": "An die Wand gedrückt", "BearHugBehind": "Umklammerung hinten",
           "ChokeFront": "Würgegriff vorne", "GroundMount": "Am Boden (Mount)", "CorneredStrikes": "In der Ecke, Schläge"}


def lade(lauf):
    werte = {}
    for f in sorted(glob.glob(f"results/{lauf}/SelfDefense/events.out.tfevents.*")):
        ea = EventAccumulator(f, size_guidance={"scalars": 0})
        ea.Reload()
        for tag in ea.Tags()["scalars"]:
            for e in ea.Scalars(tag):
                werte.setdefault(tag, {})[e.step] = e.value   # spätere Datei überschreibt gleiche Schritte
    return {t: sorted(v.items()) for t, v in werte.items()}


def ende(reihe, anteil=0.1):
    if not reihe:
        return float("nan")
    smax = reihe[-1][0]
    xs = [v for s, v in reihe if s >= smax * (1 - anteil)]
    return sum(xs) / len(xs)


def glatt(ys, k=10):
    out = []
    for i in range(len(ys)):
        w = ys[max(0, i - k + 1): i + 1]
        out.append(sum(w) / len(w))
    return out


def auswerten(lauf, ordner):
    w = lade(lauf)
    succ = w.get("SelfDefense/Success", [])
    rew = w.get("Environment/Cumulative Reward", [])
    if not succ:
        print(f"{lauf}: keine Daten")
        return None
    steps = [s for s, _ in succ]
    fig, ax = plt.subplots(1, 2, figsize=(11, 3.6))
    ax[0].plot([s / 1e6 for s in steps], [v * 100 for _, v in succ], color="#9ecae1", lw=0.8)
    ax[0].plot([s / 1e6 for s in steps], glatt([v * 100 for _, v in succ]), color="#08519c", lw=2)
    ax[0].set_title(f"Fluchtquote im Training ({lauf})")
    ax[0].set_xlabel("Schritte (Mio.)"); ax[0].set_ylabel("%"); ax[0].set_ylim(0, 100); ax[0].grid(alpha=0.3)
    if rew:
        ax[1].plot([s / 1e6 for s, _ in rew], [v for _, v in rew], color="#fdae6b", lw=0.8)
        ax[1].plot([s / 1e6 for s, _ in rew], glatt([v for _, v in rew]), color="#e6550d", lw=2)
    ax[1].set_title("Reward pro Episode"); ax[1].set_xlabel("Schritte (Mio.)"); ax[1].grid(alpha=0.3)
    plt.tight_layout()
    plt.savefig(os.path.join(ordner, f"{lauf}_lernkurve.png"), dpi=150)
    plt.close(fig)

    stile = {k.split("_", 1)[1]: ende(v) for k, v in w.items() if k.startswith("SelfDefense/SuccessStyle_")}
    lagen = {k.split("_", 1)[1]: ende(v) for k, v in w.items() if k.startswith("SelfDefense/Success_")}
    erste = ende(succ[: max(1, len(succ) // 20)], anteil=1.0)
    zeilen = [f"# Training {lauf}", "",
              f"Schritte: {steps[-1]:,}".replace(",", "'") + f" · Fluchtquote am Anfang (erste 5 %): {erste:.0%} · "
              f"am Ende (letzte 10 %): {ende(succ):.0%} · Reward am Ende: {ende(rew):.2f}", "",
              f"![Lernkurve]({lauf}_lernkurve.png)", "", "| Kampfstil | Fluchtquote am Ende |", "|---|---:|"]
    for st, v in sorted(stile.items(), key=lambda kv: -kv[1]):
        zeilen.append(f"| {STIL_DE.get(st, st)} | {v:.0%} |")
    zeilen += ["", "| Notlage | Fluchtquote am Ende |", "|---|---:|"]
    for la, v in sorted(lagen.items(), key=lambda kv: -kv[1]):
        zeilen.append(f"| {LAGE_DE.get(la, la)} | {v:.0%} |")
    open(os.path.join(ordner, f"{lauf}.md"), "w", encoding="utf-8").write("\n".join(zeilen) + "\n")
    print("\n".join(zeilen))
    return {"succ": succ, "stile": stile, "lagen": lagen}


def main():
    laeufe = sys.argv[1:] or ["offen_v1"]
    ordner = "docs/training"
    os.makedirs(ordner, exist_ok=True)
    daten = {l: auswerten(l, ordner) for l in laeufe}
    daten = {k: v for k, v in daten.items() if v}
    if len(daten) > 1:
        fig, ax = plt.subplots(figsize=(7, 3.6))
        for l, d in daten.items():
            ax.plot([s / 1e6 for s, _ in d["succ"]], glatt([v * 100 for _, v in d["succ"]]), lw=2, label=l)
        ax.set_xlabel("Schritte (Mio.)"); ax.set_ylabel("Fluchtquote im Training in %"); ax.set_ylim(0, 100)
        ax.grid(alpha=0.3); ax.legend()
        plt.tight_layout()
        plt.savefig(os.path.join(ordner, "vergleich.png"), dpi=150)


if __name__ == "__main__":
    main()

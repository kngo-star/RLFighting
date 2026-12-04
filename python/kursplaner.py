"""Kursplaner: die Business-Anwendung unseres RL-Agenten (Python-Version von tools/Kursplaner.cs).

Frage eines Arbeitgebers: "Unser Personal hat einen Kurstag Selbstschutz. Welche wenigen Techniken sollen wir
trainieren, damit es sich in den Notlagen, die bei uns vorkommen, am ehesten befreien kann?"

Vorgehen:
  1. Berufsgruppe = wie oft welche Notlage vorkommt (ANNAHMEN; im echten Einsatz aus der Vorfallstatistik).
  2. Start mit den Grundtechniken, die jeder kann (Deckung, Wegstossen, Aufstehen).
  3. Für jede weitere Technik einen Agenten mit Q-Learning trainieren und testen. Die Technik, mit der er am
     häufigsten entkommt, kommt in den Kurs. Wiederholen, bis eine Technik weniger als 1 Prozentpunkt bringt.
Ethik: Augen stechen, Beissen und Kopfstoss sind ausgeschlossen (Verhältnismässigkeit).

Start (im Ordner python/):
    python kursplaner.py                          # alle Berufsgruppen (voller Katalog: ca. 80 Min. mit 2 Kernen)
    python kursplaner.py --beruf Pflege --ohne FaceStrike
    python kursplaner.py --ohne FaceStrike --erfahrung Kurs   # Personal nach einem Kurstag statt Experte
Ergebnis: results/kursplan/kursplan.md
Schon gerechnete Kombinationen stehen in results/kursplan/zwischenspeicher_*.json. Ein abgebrochener Lauf setzt
dort fort. Nach einer Änderung an der Simulation wird die Datei automatisch neu angelegt (Prüfsumme des Codes).
"""
import argparse
import glob
import hashlib
import json
import os
from multiprocessing import Pool

import numpy as np

from qlearning import q_policy, train
from selfdefense.evaluation import evaluate
from selfdefense.techniques import INDEX, TECHNIQUES, Scenario

#                 Handgelenk  Wand  Umklammerung  Würgen  Boden  Ecke/Schläge
BERUFSGRUPPEN = {
    "Pflege":       [0.40, 0.15, 0.10, 0.10, 0.05, 0.20],
    "OeV":          [0.25, 0.20, 0.10, 0.10, 0.05, 0.30],
    "Security":     [0.15, 0.20, 0.15, 0.15, 0.15, 0.20],
    "Detailhandel": [0.35, 0.15, 0.05, 0.10, 0.05, 0.30],
}
GRUNDTECHNIKEN = ["Guard", "PushOff", "StandUp"]
UNVERHAELTNISMAESSIG = ["EyePoke", "Bite", "Headbutt"]
EPISODES = 2000   # Q-Learning pro Kandidat
TEST = 100        # Test-Episoden pro Notlage
SEEDS = (1, 2)    # zwei Trainingsläufe pro Kandidat, gemittelt
VERGLEICH_SEEDS = (3, 4, 5)  # am Schluss: neue Trainingsläufe und Tests (wie tools/Kursplaner.cs)
VERGLEICH_TEST = 300
MODELL = "standard"  # wird in main() aus --modell gesetzt (gilt auch in den Unterprozessen, siehe init_worker)
ERFAHRUNG = None     # None = Standard des Modells (Experte); "Kurs" = Personal nach einem Kurstag


def init_worker(modell, erfahrung=None):
    global MODELL, ERFAHRUNG
    MODELL, ERFAHRUNG = modell, erfahrung


def fluchtquote(args):
    """Agent nur mit diesen Techniken trainieren und die Fluchtquote pro Notlage messen (Mittel über Seeds).

    args = (kurs, seeds) oder (kurs, seeds, stil, test). kurs = None heisst: alle Techniken des Stils."""
    kurs, seeds, stil, test = (*args, "Mixed", TEST)[:4] if len(args) == 2 else args
    rates = np.zeros(len(Scenario))
    for seed in seeds:
        Q = train(stil, EPISODES, seed=seed, techniques=kurs, model=MODELL, experience=ERFAHRUNG)
        r = evaluate(q_policy(Q), stil, test, seed=50_000 + seed, techniques=kurs, model=MODELL, experience=ERFAHRUNG)
        rates += np.array([r[sc.name] for sc in Scenario]) / len(seeds)
    return rates


def code_pruefsumme():
    """Prüfsumme von Simulation und Q-Learning: ändert sich der Code, gelten die gespeicherten Quoten nicht mehr."""
    ordner = os.path.dirname(os.path.abspath(__file__))
    h = hashlib.sha1()
    for pfad in sorted(glob.glob(os.path.join(ordner, "selfdefense", "*.py"))) + [os.path.join(ordner, "qlearning.py")]:
        with open(pfad, "rb") as f:
            h.update(f.read())
    return h.hexdigest()[:12]


class Zwischenspeicher:
    """Fluchtquoten pro Notlage für jede schon gerechnete Technik-Kombination.

    Die Quoten hängen nur von der Kombination ab, nicht von der Berufsgruppe (die gewichtet nur die Notlagen).
    Der erste Schritt ist darum für alle Berufsgruppen derselbe und wird nur einmal gerechnet. Die Datei erlaubt
    ausserdem, einen abgebrochenen Lauf fortzusetzen. Das Ergebnis ist dasselbe wie ohne Zwischenspeicher."""

    def __init__(self, pfad, modell, erfahrung=None):
        self.pfad = pfad
        self.kennung = {"modell": modell, "episoden": EPISODES, "test": TEST, "seeds": list(SEEDS), "code": code_pruefsumme()}
        if erfahrung is not None:
            self.kennung["erfahrung"] = erfahrung
        self.daten = {}
        if os.path.exists(pfad):
            with open(pfad) as f:
                inhalt = json.load(f)
            if inhalt.get("kennung") == self.kennung:
                self.daten = inhalt["quoten"]

    def quoten(self, pool, kurse, stil="Mixed", seeds=SEEDS, test=TEST):
        def schluessel(k):
            name = "|".join(k) if k is not None else "*"
            if (stil, tuple(seeds), test) == ("Mixed", tuple(SEEDS), TEST):
                return name  # Auswahl-Schritte
            return f"{stil};{','.join(map(str, seeds))};{test};{name}"  # Vergleich mit neuen Zufallszahlen

        fehlend = [k for k in kurse if schluessel(k) not in self.daten]
        for k, r in zip(fehlend, pool.imap(fluchtquote, [(k, seeds, stil, test) for k in fehlend])):
            self.daten[schluessel(k)] = [float(x) for x in r]
            with open(self.pfad, "w") as f:  # nach jeder Kombination speichern
                json.dump({"kennung": self.kennung, "quoten": self.daten}, f)
        return [np.array(self.daten[schluessel(k)]) for k in kurse]


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--beruf", default="alle", choices=["alle", *BERUFSGRUPPEN])
    p.add_argument("--max", type=int, default=5, help="höchstens so viele Techniken")
    p.add_argument("--ohne", default="", help="weitere Techniken ausschliessen, z. B. FaceStrike")
    p.add_argument("--modell", default="standard", choices=["standard", "classic", "norealism"],
                   help="standard = Stand Dezember 2026 (wie Unity), classic = vor Dezember 2026")
    p.add_argument("--erfahrung", default=None, choices=["Kurs", "Fortgeschritten", "Experte"],
                   help="Erfahrung der kleineren Person (Modell standard; ohne Angabe: Experte wie in Unity). "
                        "Kurs = Personal nach einem Kurstag")
    a = p.parse_args()

    ausgeschlossen = UNVERHAELTNISMAESSIG + [x for x in a.ohne.split(",") if x]
    kandidaten_alle = [t.name for t in TECHNIQUES[1:] if t.name not in GRUNDTECHNIKEN + ausgeschlossen
                       and not (a.modell == "classic" and t.is_extended)]  # classic: nur der ursprüngliche Katalog
    os.makedirs("results/kursplan", exist_ok=True)
    md = ["# Kursplan pro Berufsgruppe (Python)\n",
          f"Grundtechniken: {', '.join(GRUNDTECHNIKEN)}. Ausgeschlossen: {', '.join(ausgeschlossen)}. "
          "Die Anteile der Notlagen sind Annahmen.\n"]

    endung = (("_ohne_" + a.ohne.replace(",", "_") if a.ohne else "")
              + ("" if a.modell == "standard" else "_" + a.modell) + ("_" + a.erfahrung if a.erfahrung else ""))
    if a.erfahrung:
        md[-1] = md[-1].rstrip("\n") + f" Erfahrung der kleineren Person: {a.erfahrung}.\n"
    init_worker(a.modell, a.erfahrung)
    speicher = Zwischenspeicher(os.path.join("results/kursplan", "zwischenspeicher_" + a.modell
                                             + ("_ohne_" + a.ohne.replace(",", "_") if a.ohne else "")
                                             + ("_" + a.erfahrung if a.erfahrung else "") + ".json"),
                                a.modell, a.erfahrung)
    with Pool(initializer=init_worker, initargs=(a.modell, a.erfahrung)) as pool:
        for beruf, w in BERUFSGRUPPEN.items():
            if a.beruf not in ("alle", beruf):
                continue
            w = np.array(w)
            kurs, kandidaten = list(GRUNDTECHNIKEN), list(kandidaten_alle)
            basis = float(speicher.quoten(pool, [kurs])[0] @ w)
            print(f"\n=== {beruf} ===\n  nur Grundtechniken: {basis:.0%}", flush=True)
            md += [f"## {beruf}\n", "| Schritt | Technik | Fluchtquote |", "|---:|---|---:|", f"| 0 | Grundtechniken | {basis:.0%} |"]
            for schritt in range(1, a.max + 1):
                # alle Kandidaten parallel trainieren (ein Prozess pro Kern), schon gerechnete aus dem Zwischenspeicher
                raten = speicher.quoten(pool, [kurs + [k] for k in kandidaten])
                werte = [float(r @ w) for r in raten]
                i = int(np.argmax(werte))
                if werte[i] - basis < 0.01:
                    print("  weitere Techniken bringen weniger als 1 Prozentpunkt", flush=True)
                    break
                kurs.append(kandidaten.pop(i))
                basis = werte[i]
                t = TECHNIQUES[INDEX[kurs[-1]]]
                print(f"  + {t.name:<18} {basis:.0%}", flush=True)
                md.append(f"| {schritt} | {t.name} ({t.description}) | {basis:.0%} |")
            md.append(f"\n**Kurs:** {', '.join(kurs[len(GRUNDTECHNIKEN):])}\n")

            # Vergleich mit neuen Zufallszahlen (wie tools/Kursplaner.cs): Kurs nach 2 Techniken, ganzer Kurs,
            # alle erlaubten Techniken und untrainiert, je 3 neue Trainingsläufe und 300 Tests pro Notlage
            n = len(GRUNDTECHNIKEN)
            kurs2, alle = kurs[:n + 2], kandidaten_alle + GRUNDTECHNIKEN
            q2, qk, qa = speicher.quoten(pool, [kurs2, kurs, alle], seeds=VERGLEICH_SEEDS, test=VERGLEICH_TEST)
            qu, = speicher.quoten(pool, [None], stil="Untrained", seeds=VERGLEICH_SEEDS, test=VERGLEICH_TEST)
            v = {"zwei": q2 @ w, "kurs": qk @ w, "alle": qa @ w, "untrainiert": qu @ w}
            print(f"  Vergleich: 2 Techniken {v['zwei']:.0%} | Kurs {v['kurs']:.0%} | "
                  f"alle {len(alle)} Techniken {v['alle']:.0%} | untrainiert {v['untrainiert']:.0%}", flush=True)
            md.append(f"**Vergleich mit neuen Zufallszahlen** ({len(VERGLEICH_SEEDS)} Trainingsläufe, "
                      f"{VERGLEICH_TEST} Tests pro Notlage): nach 2 Techniken {v['zwei']:.0%}, "
                      f"ganzer Kurs ({len(kurs) - n} Techniken) {v['kurs']:.0%}, alle {len(alle)} erlaubten Techniken "
                      f"{v['alle']:.0%}, untrainiert {v['untrainiert']:.0%}.\n")

    md.append("Ergebnis eines Simulationsmodells, keine Garantie. Deeskalation und Flucht kommen zuerst.\n")
    name = "kursplan" + endung + ".md"
    with open(os.path.join("results/kursplan", name), "w") as f:
        f.write("\n".join(md))
    print(f"\nGespeichert in results/kursplan/{name}")


if __name__ == "__main__":
    main()

"""
Nachprüfung fester Kurse mit neuen Zufallszahlen, ohne die lange Auswahl des Kursplaners.

Rechnet für jeden angegebenen Kurs genau die Nachprüfung aus kursplaner.py: 3 neue Trainingsläufe (Seeds 3, 4, 5),
300 Tests pro Notlage, gewichtet nach den Notlagen jeder Berufsgruppe. Dazu immer «alle erlaubten Techniken» und
«untrainiert» als Vergleich. Dauer: wenige Minuten pro Kurs (statt Stunden für die ganze Auswahl).

Start (im Ordner python/):
    python kursplan_nachpruefung.py --erfahrung Kurs --ohne FaceStrike,ThroatStrike \\
        --kurs KneeGroin,BridgeRoll --kurs KneeGroin,BridgeRoll,FingerPeel,ChokeDefense
Ergebnis: Tabelle in der Konsole und results/kursplan/nachpruefung<...>.md
"""
import argparse
import os
from multiprocessing import Pool

import numpy as np

import kursplaner as kp
from selfdefense.techniques import INDEX, TECHNIQUES, Scenario


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--kurs", action="append", required=True,
                   help="Techniken eines Kurses, mit Komma getrennt (mehrfach möglich); Grundtechniken kommen dazu")
    p.add_argument("--ohne", default="", help="für «alle erlaubten Techniken» zusätzlich ausschliessen")
    p.add_argument("--erfahrung", default=None, choices=["Kurs", "Fortgeschritten", "Experte"])
    p.add_argument("--modell", default="standard", choices=["standard", "classic", "norealism"])
    a = p.parse_args()

    kurse = []
    for k in a.kurs:
        namen = [x for x in k.split(",") if x]
        for n in namen:
            if n not in INDEX:
                raise SystemExit(f"Unbekannte Technik: {n}")
        kurse.append(kp.GRUNDTECHNIKEN + namen)
    ausgeschlossen = kp.UNVERHAELTNISMAESSIG + [x for x in a.ohne.split(",") if x]
    alle = [t.name for t in TECHNIQUES[1:] if t.name not in kp.GRUNDTECHNIKEN + ausgeschlossen] + kp.GRUNDTECHNIKEN

    kp.init_worker(a.modell, a.erfahrung)
    jobs = [(k, kp.VERGLEICH_SEEDS, "Mixed", kp.VERGLEICH_TEST) for k in kurse + [alle]]
    jobs.append((None, kp.VERGLEICH_SEEDS, "Untrained", kp.VERGLEICH_TEST))
    with Pool(initializer=kp.init_worker, initargs=(a.modell, a.erfahrung)) as pool:
        raten = list(pool.imap(kp.fluchtquote, jobs))

    n = len(kp.GRUNDTECHNIKEN)
    namen = [", ".join(TECHNIQUES[INDEX[t]].description.split(",")[0] for t in k[n:]) for k in kurse]
    namen += [f"alle {len(alle)} erlaubten Techniken", "untrainiert"]
    berufe = list(kp.BERUFSGRUPPEN)
    titel = (f"Nachprüfung (3 neue Trainingsläufe, {kp.VERGLEICH_TEST} Tests pro Notlage, Modell {a.modell}"
             + (f", Erfahrung {a.erfahrung}" if a.erfahrung else "") + ")")
    md = [f"# {titel}\n", "| Kurs | " + " | ".join(berufe) + " |", "|---|" + "---:|" * len(berufe)]
    for name, r in zip(namen, raten):
        md.append(f"| {name} | " + " | ".join(f"{float(r @ np.array(kp.BERUFSGRUPPEN[b])):.0%}" for b in berufe) + " |")
    md += ["", "Pro Notlage (ungewichtet):", "",
           "| Kurs | " + " | ".join(sc.name for sc in Scenario) + " |", "|---|" + "---:|" * len(Scenario)]
    for name, r in zip(namen, raten):
        md.append(f"| {name} | " + " | ".join(f"{x:.0%}" for x in r) + " |")
    text = "\n".join(md) + "\n"
    print(text)
    os.makedirs("results/kursplan", exist_ok=True)
    endung = ("_ohne_" + a.ohne.replace(",", "_") if a.ohne else "") + ("_" + a.erfahrung if a.erfahrung else "")
    with open(os.path.join("results/kursplan", f"nachpruefung{endung}.md"), "w") as f:
        f.write(text)


if __name__ == "__main__":
    main()

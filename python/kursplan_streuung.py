"""Wie stark streut die Nachprüfung des Kursplaners? (docs/ERGEBNISSE_DEZEMBER.md, Abschnitt 2)

Jeder Kurs wird mit 8 einzelnen Trainingsläufen (Seeds 3–10) trainiert und mit 300 Tests pro Notlage geprüft.
Ausgabe pro Kurs und Berufsgruppe: die einzelnen Läufe, Mittel, Standardabweichung und der Standardfehler für das
Mittel aus 3 Läufen (so viele nutzt die Nachprüfung in kursplaner.py).

Start (im Ordner python/, ca. 10 Min. mit 2 Prozessorkernen):
    python kursplan_streuung.py
"""
from multiprocessing import Pool

import numpy as np

import kursplaner as kp

KURSE = [  # (Erfahrung, Techniken zusätzlich zu den Grundtechniken)
    ("Experte", ["Elbow", "BridgeRoll", "ThroatStrike"]),
    ("Kurs", ["KneeGroin", "ElbowKneeEscape"]),
    ("Kurs", ["KneeGroin", "ElbowKneeEscape", "BridgeRoll"]),
]
SEEDS = range(3, 11)
BERUFE = ("Pflege", "Security")


def lauf(args):
    erfahrung, kurs, seed = args
    kp.init_worker("standard", None if erfahrung == "Experte" else erfahrung)
    return kp.fluchtquote((kp.GRUNDTECHNIKEN + kurs, (seed,), "Mixed", kp.VERGLEICH_TEST))


def main():
    auftraege = [(e, k, s) for e, k in KURSE for s in SEEDS]
    with Pool() as pool:
        ergebnisse = pool.map(lauf, auftraege)
    n = len(SEEDS)
    for i, (erfahrung, kurs) in enumerate(KURSE):
        r = np.array(ergebnisse[i * n:(i + 1) * n])
        for beruf in BERUFE:
            x = r @ np.array(kp.BERUFSGRUPPEN[beruf])
            print(f"{erfahrung:<8} {', '.join(kurs):<40} {beruf:<9} einzeln: {' '.join(f'{v:.0%}' for v in x)} | "
                  f"Mittel {x.mean():.1%}, SD {x.std(ddof=1):.1%}, SE für 3 Läufe {x.std(ddof=1) / np.sqrt(3):.1%}")


if __name__ == "__main__":
    main()

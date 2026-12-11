# Kursplan pro Berufsgruppe (Stand 11.12.2026)

Gerechnet mit dem Code-Stand ab Commit `222f53d` (Python rechnet wie Unity). Ausgeschlossen sind Augen stechen, Beissen,
Kopfstoss (unverhältnismässig), Schlag ins Gesicht (zu optimistische Modellannahme) und Stoss gegen den Kehlkopf
(lebensgefährlich). Die Anteile der Notlagen pro Berufsgruppe sind Annahmen.

**Reproduzieren** (im Ordner `python/`, feste Seeds):

```bash
# 1. Auswahl durch den Kursplaner (Pflege, Personal nach einem Kurstag), ca. 1 h auf 2 Kernen
python kursplaner.py --beruf Pflege --max 2 --erfahrung Kurs --ohne FaceStrike,ThroatStrike
# 2. Nachprüfung fester Kurse für alle Berufsgruppen, je ca. 4 Min.
python kursplan_nachpruefung.py --erfahrung Kurs --ohne FaceStrike,ThroatStrike \
    --kurs KneeGroin,BridgeRoll --kurs KneeGroin,BridgeRoll,FingerPeel,ChokeDefense --kurs Elbow,BridgeRoll
python kursplan_nachpruefung.py --ohne FaceStrike,ThroatStrike \
    --kurs KneeGroin,BridgeRoll --kurs Elbow,BridgeRoll --kurs Elbow,BridgeRoll,ShihoNage,ClinchKnee
```

## 1. Auswahl durch den Kursplaner (Pflege, Erfahrung «Kurs»)

| Schritt | Technik | Fluchtquote |
|---:|---|---:|
| 0 | Grundtechniken | 20% |
| 1 | KneeGroin (Kniestoss in Leiste/Körper) | 78% |
| 2 | BridgeRoll (Brücke und Rolle aus dem Mount) | 89% |

**Kurs:** KneeGroin, BridgeRoll

**Vergleich mit neuen Zufallszahlen** (3 Trainingsläufe, 300 Tests pro Notlage): nach 2 Techniken 89%, ganzer Kurs (2 Techniken) 89%, alle 53 erlaubten Techniken 83%, untrainiert 19%.

## 2. Nachprüfung für Personal nach einem Kurstag (Erfahrung «Kurs»)


| Kurs | Pflege | OeV | Security | Detailhandel |
|---|---:|---:|---:|---:|
| Kniestoss in Leiste/Körper, Brücke und Rolle aus dem Mount | 89% | 87% | 81% | 90% |
| Kniestoss in Leiste/Körper, Brücke und Rolle aus dem Mount, Einzelne Finger aufhebeln, Würgegriff aufreissen und wegdrehen | 90% | 88% | 84% | 90% |
| Ellbogenschlag (auch nach hinten), Brücke und Rolle aus dem Mount | 56% | 53% | 52% | 54% |
| alle 53 erlaubten Techniken | 83% | 81% | 75% | 83% |
| untrainiert | 19% | 15% | 10% | 18% |

Pro Notlage (ungewichtet):

| Kurs | WristGrab | PinnedToWall | BearHugBehind | ChokeFront | GroundMount | CorneredStrikes |
|---|---:|---:|---:|---:|---:|---:|
| Kniestoss in Leiste/Körper, Brücke und Rolle aus dem Mount | 99% | 93% | 51% | 93% | 51% | 90% |
| Kniestoss in Leiste/Körper, Brücke und Rolle aus dem Mount, Einzelne Finger aufhebeln, Würgegriff aufreissen und wegdrehen | 99% | 93% | 76% | 93% | 54% | 85% |
| Ellbogenschlag (auch nach hinten), Brücke und Rolle aus dem Mount | 66% | 35% | 61% | 61% | 51% | 48% |
| alle 53 erlaubten Techniken | 92% | 86% | 68% | 91% | 31% | 80% |
| untrainiert | 35% | 6% | 2% | 3% | 0% | 17% |

## 3. Nachprüfung für Geübte (Erfahrung «Experte», wie im Unity-Training)


| Kurs | Pflege | OeV | Security | Detailhandel |
|---|---:|---:|---:|---:|
| Kniestoss in Leiste/Körper, Brücke und Rolle aus dem Mount | 97% | 97% | 95% | 97% |
| Ellbogenschlag (auch nach hinten), Brücke und Rolle aus dem Mount | 84% | 82% | 83% | 82% |
| Ellbogenschlag (auch nach hinten), Brücke und Rolle aus dem Mount, Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage), Knie aus dem Thai-Clinch (Kopf runterziehen) | 92% | 92% | 92% | 92% |
| alle 53 erlaubten Techniken | 95% | 95% | 93% | 95% |
| untrainiert | 20% | 16% | 11% | 19% |

Pro Notlage (ungewichtet):

| Kurs | WristGrab | PinnedToWall | BearHugBehind | ChokeFront | GroundMount | CorneredStrikes |
|---|---:|---:|---:|---:|---:|---:|
| Kniestoss in Leiste/Körper, Brücke und Rolle aus dem Mount | 99% | 98% | 85% | 99% | 88% | 98% |
| Ellbogenschlag (auch nach hinten), Brücke und Rolle aus dem Mount | 88% | 74% | 93% | 85% | 90% | 77% |
| Ellbogenschlag (auch nach hinten), Brücke und Rolle aus dem Mount, Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage), Knie aus dem Thai-Clinch (Kopf runterziehen) | 92% | 93% | 95% | 95% | 87% | 91% |
| alle 53 erlaubten Techniken | 98% | 97% | 89% | 97% | 79% | 95% |
| untrainiert | 39% | 5% | 2% | 3% | 0% | 15% |

Ergebnis eines Simulationsmodells, keine Garantie. Deeskalation und Flucht kommen zuerst.

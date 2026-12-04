# Validierung: Gegenwehr gegen Nichtstun

Automatisch erzeugt von `SimValidation.cs` (Menü *SelfDefenseRL → Validierung* oder `mono simcheck.exe validate`).

**Vergleich mit echten Fällen:** Kleck & Tark (NIJ 2004, NCJ 211201) werteten die US-Opferbefragung NCVS 1992–2002 aus.
Selbstschutz-Handlungen senkten die Wahrscheinlichkeit einer vollendeten Tat deutlich und erhöhten schwere Verletzungen nicht deutlich;
Angreifen ohne Waffe und Weglaufen senkten das Verletzungsrisiko. Die Simulation sollte in dieselbe Richtung zeigen.

Stil: Untrained (keine Kampfsport-Techniken). 200 Episoden je Szenario × Grösse (6 Szenarien × 5 Grössen 1.0–1.8). Schwere Verletzung = mindestens 50 % der Gesundheit verloren.

## Altes Modell (Annahmen)

| Verhalten | Episoden | Flucht gelungen | Schwer verletzt | Ø Schaden |
|---|---:|---:|---:|---:|
| Nichtstun | 6000 | 0.0 % | 99.9 % | 1.06 |
| Nur Flucht (keine Gewalt) | 6000 | 0.0 % | 97.6 % | 1.03 |
| Gegenwehr ohne Training, dann Flucht | 6000 | 20.1 % | 82.0 % | 0.86 |

- ✅ **Gegenwehr verhindert die Tat öfter als Nichtstun (deutlich, z > 1.96)**: 20.1 % gegen 0.0 %, z = 36.6
- ✅ **Gegenwehr erhöht schwere Verletzungen nicht deutlich (z < 1.645)**: 82.0 % gegen 99.9 %, z = -34.2
- ✅ **Gegenwehr ohne Waffe senkt schwere Verletzungen deutlich (z < −1.96)**: 82.0 % gegen 99.9 %, z = -34.2
- ✅ **Weglaufen senkt schwere Verletzungen deutlich (z < −1.96)**: 97.6 % gegen 99.9 %, z = -11.6

## Kalibriertes Modell (echte Daten)

| Verhalten | Episoden | Flucht gelungen | Schwer verletzt | Ø Schaden |
|---|---:|---:|---:|---:|
| Nichtstun | 6000 | 0.0 % | 100.0 % | 1.06 |
| Nur Flucht (keine Gewalt) | 6000 | 0.0 % | 97.6 % | 1.04 |
| Gegenwehr ohne Training, dann Flucht | 6000 | 13.5 % | 85.9 % | 0.91 |

- ✅ **Gegenwehr verhindert die Tat öfter als Nichtstun (deutlich, z > 1.96)**: 13.5 % gegen 0.0 %, z = 29.4
- ✅ **Gegenwehr erhöht schwere Verletzungen nicht deutlich (z < 1.645)**: 85.9 % gegen 100.0 %, z = -30.0
- ✅ **Gegenwehr ohne Waffe senkt schwere Verletzungen deutlich (z < −1.96)**: 85.9 % gegen 100.0 %, z = -30.0
- ✅ **Weglaufen senkt schwere Verletzungen deutlich (z < −1.96)**: 97.6 % gegen 100.0 %, z = -11.7

## Was heisst ❌?

Ein ❌ bedeutet: In diesem Punkt weicht die Simulation von den echten Daten ab. Das ist ein Ergebnis für den Bericht, kein Programmfehler.
Beim Punkt *Weglaufen* liegt es am Aufbau: Die sechs Szenarien sind absichtlich Notlagen, in denen Weglaufen allein nicht geht.
In der Befragung gehören zu *ran away* auch Fälle mit freiem Fluchtweg. Um diesen Punkt zu prüfen, bräuchte es ein Szenario mit freiem Raum.

## Grenzen

- Die Prüfung zeigt nur, ob die *Richtung* stimmt. Sie misst nicht, ob einzelne Techniken realistisch wirken.
- In der Simulation hört die grössere Person nie von selbst auf. In echten Fällen lassen manche Täter ab, auch ohne Gegenwehr.
- Die Befragungsdaten stammen aus den USA (1992–2002) und betreffen Übergriffe auf Frauen. Die Simulation legt kein Geschlecht fest: Sie gilt für jede kleinere Person gegen eine grössere.
- Die Studie misst, was Menschen *taten*, nicht welche Technik. Für Kampfstile gibt es keine vergleichbaren Daten.

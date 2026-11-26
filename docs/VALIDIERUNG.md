# Validierung: Gegenwehr gegen Nichtstun

Automatisch erzeugt von `SimValidation.cs` (Menü *SelfDefenseRL → Validierung* oder `mono simcheck.exe validate`).

**Vergleich mit echten Fällen:** Kleck & Tark (NIJ 2004, NCJ 211201) werteten die US-Opferbefragung NCVS 1992–2002 aus.
Selbstschutz-Handlungen senkten die Wahrscheinlichkeit einer vollendeten Tat deutlich und erhöhten schwere Verletzungen nicht deutlich;
Angreifen ohne Waffe und Weglaufen senkten das Verletzungsrisiko. Die Simulation sollte in dieselbe Richtung zeigen.

Stil: Untrained (keine Kampfsport-Techniken). 200 Episoden je Szenario × Grösse (6 Szenarien × 5 Grössen 1.0–1.8). Schwere Verletzung = mindestens 50 % der Gesundheit verloren.

## Altes Modell (Annahmen)

| Verhalten | Episoden | Flucht gelungen | Schwer verletzt | Ø Schaden |
|---|---:|---:|---:|---:|
| Nichtstun | 6000 | 0.0 % | 100.0 % | 1.06 |
| Nur Flucht (keine Gewalt) | 6000 | 0.0 % | 100.0 % | 1.06 |
| Gegenwehr ohne Training, dann Flucht | 6000 | 34.9 % | 76.7 % | 0.80 |

- ✅ **Gegenwehr verhindert die Tat öfter als Nichtstun (deutlich, z > 1.96)**: 34.9 % gegen 0.0 %, z = 50.3
- ✅ **Gegenwehr erhöht schwere Verletzungen nicht deutlich (z < 1.645)**: 76.7 % gegen 100.0 %, z = -39.8
- ✅ **Gegenwehr ohne Waffe senkt schwere Verletzungen deutlich (z < −1.96)**: 76.7 % gegen 100.0 %, z = -39.8
- ❌ **Weglaufen senkt schwere Verletzungen deutlich (z < −1.96)**: 100.0 % gegen 100.0 %, z = -1.0. Grund: Alle Szenarien starten festgehalten, am Boden oder in einer Ecke; ohne Gewalt kommt man dort nicht weg

## Kalibriertes Modell (echte Daten)

| Verhalten | Episoden | Flucht gelungen | Schwer verletzt | Ø Schaden |
|---|---:|---:|---:|---:|
| Nichtstun | 6000 | 0.0 % | 100.0 % | 1.06 |
| Nur Flucht (keine Gewalt) | 6000 | 0.0 % | 100.0 % | 1.06 |
| Gegenwehr ohne Training, dann Flucht | 6000 | 24.3 % | 82.5 % | 0.87 |

- ✅ **Gegenwehr verhindert die Tat öfter als Nichtstun (deutlich, z > 1.96)**: 24.3 % gegen 0.0 %, z = 40.7
- ✅ **Gegenwehr erhöht schwere Verletzungen nicht deutlich (z < 1.645)**: 82.5 % gegen 100.0 %, z = -33.8
- ✅ **Gegenwehr ohne Waffe senkt schwere Verletzungen deutlich (z < −1.96)**: 82.5 % gegen 100.0 %, z = -33.8
- ❌ **Weglaufen senkt schwere Verletzungen deutlich (z < −1.96)**: 100.0 % gegen 100.0 %, z = 0.6. Grund: Alle Szenarien starten festgehalten, am Boden oder in einer Ecke; ohne Gewalt kommt man dort nicht weg

## Was heisst ❌?

Ein ❌ bedeutet: In diesem Punkt weicht die Simulation von den echten Daten ab. Das ist ein Ergebnis für den Bericht, kein Programmfehler.
Beim Punkt *Weglaufen* liegt es am Aufbau: Die sechs Szenarien sind absichtlich Notlagen, in denen Weglaufen allein nicht geht.
In der Befragung gehören zu *ran away* auch Fälle mit freiem Fluchtweg. Um diesen Punkt zu prüfen, bräuchte es ein Szenario mit freiem Raum.

## Grenzen

- Die Prüfung zeigt nur, ob die *Richtung* stimmt. Sie misst nicht, ob einzelne Techniken realistisch wirken.
- In der Simulation hört die grössere Person nie von selbst auf. In echten Fällen lassen manche Täter ab, auch ohne Gegenwehr.
- Die Befragungsdaten stammen aus den USA (1992–2002) und betreffen Frauen als Opfer; die Simulation ist geschlechtsneutral formuliert.
- Die Studie misst, was Menschen *taten*, nicht welche Technik. Für Kampfstile gibt es keine vergleichbaren Daten.

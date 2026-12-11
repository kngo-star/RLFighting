# Ergebnisse Q-Learning

> **Reproduzieren:** gerechnet mit dem Code-Stand `ergebnisse-2026-11-11` (Commit `1589fe6`) (Git-Tag, altes Modell), Befehle im README («Q-Learning ohne Unity»).

Mittel über 3 Trainingsläufe (Seeds), Auswertung je Lauf: 6 Notlagen × 5 Grössen × 200 Episoden pro Stil.

## Rangliste (Erfolgsrate über alle Notlagen und Grössen)

| Rang | Stil | Zufall | Q-Learning | Spanne der Läufe | Gewinn durch Lernen |
|---|---|---|---|---|---|
| 1 | JuJutsu | 83% | 99% | 99%–100% | +16 |
| 2 | WingTsun | 92% | 99% | 99%–100% | +7 |
| 3 | Mixed | 74% | 97% | 93%–99% | +23 |
| 4 | KravMaga | 89% | 95% | 85%–99% | +5 |
| 5 | MMA | 49% | 91% | 87%–95% | +42 |
| 6 | MuayThai | 63% | 84% | 83%–85% | +21 |
| 7 | Karate | 48% | 77% | 73%–80% | +29 |
| 8 | Kickboxing | 48% | 73% | 73%–74% | +26 |
| 9 | Taekwondo | 28% | 60% | 57%–63% | +32 |
| 10 | Wrestling | 45% | 58% | 56%–59% | +13 |
| 11 | Judo | 54% | 56% | 49%–62% | +3 |
| 12 | BJJ | 44% | 52% | 42%–63% | +8 |
| 13 | Boxing | 20% | 43% | 39%–47% | +23 |
| 14 | Aikido | 15% | 32% | 32%–32% | +17 |
| 15 | Untrained | 16% | 30% | 25%–34% | +14 |

## Erfolgsrate bei 1.0x und 1.8x Masse (trainierter Agent)

| Stil | 1.0x | 1.8x | Änderung |
|---|---|---|---|
| MuayThai | 82% | 84% | +1 |
| Mixed | 99% | 100% | +1 |
| JuJutsu | 99% | 100% | +0 |
| WingTsun | 99% | 99% | -0 |
| Kickboxing | 75% | 72% | -2 |
| MMA | 95% | 86% | -8 |
| KravMaga | 99% | 88% | -12 |
| Taekwondo | 68% | 55% | -13 |
| Aikido | 42% | 22% | -20 |
| Judo | 73% | 45% | -28 |
| Karate | 93% | 63% | -29 |
| Wrestling | 77% | 45% | -32 |
| BJJ | 79% | 35% | -44 |
| Untrained | 61% | 10% | -51 |
| Boxing | 73% | 17% | -56 |

## Erfolgsrate pro Notlage (trainierter Agent)

| Stil | BearHugBehind | ChokeFront | CorneredStrikes | GroundMount | PinnedToWall | WristGrab |
|---|---|---|---|---|---|---|
| JuJutsu | 100% | 100% | 99% | 99% | 99% | 100% |
| WingTsun | 100% | 100% | 98% | 98% | 99% | 100% |
| Mixed | 99% | 100% | 92% | 97% | 94% | 100% |
| KravMaga | 99% | 99% | 88% | 93% | 89% | 100% |
| MMA | 97% | 94% | 86% | 85% | 89% | 97% |
| MuayThai | 94% | 94% | 88% | 40% | 89% | 98% |
| Karate | 88% | 88% | 85% | 23% | 81% | 94% |
| Kickboxing | 75% | 91% | 87% | 0% | 88% | 98% |
| Taekwondo | 75% | 70% | 69% | 0% | 62% | 84% |
| Wrestling | 86% | 43% | 28% | 89% | 41% | 59% |
| Judo | 82% | 43% | 27% | 80% | 44% | 62% |
| BJJ | 76% | 43% | 30% | 74% | 37% | 50% |
| Boxing | 18% | 57% | 55% | 21% | 47% | 59% |
| Aikido | 0% | 31% | 44% | 0% | 52% | 66% |
| Untrained | 31% | 38% | 32% | 13% | 14% | 55% |

## Entscheidende Technik pro Notlage (alle Stile zusammen)

- **BearHugBehind**: (nur Bewegung) 29%, Elbow 19%, DropWeight 12%, BridgeRoll 11%
- **ChokeFront**: KneeGroin 20%, (nur Bewegung) 17%, GroinKick 16%, Elbow 9%
- **CorneredStrikes**: (nur Bewegung) 19%, GroinKick 16%, KneeGroin 16%, FaceStrike 10%
- **GroundMount**: BridgeRoll 47%, GroinKick 17%, FaceStrike 12%, EyePoke 7%
- **PinnedToWall**: KneeGroin 20%, GroinKick 13%, (nur Bewegung) 13%, FaceStrike 10%
- **WristGrab**: KneeGroin 19%, GroinKick 14%, GripReleaseThumb 13%, PushOff 12%

## Varianten (trainierter Agent)

| Stil | Standard | Strassen-Tricks für alle | Sensitivität (floor 0.6) |
|---|---|---|---|
| JuJutsu | 99% | 92% | 97% |
| WingTsun | 99% | 99% | 98% |
| Mixed | 97% | 96% | 97% |
| KravMaga | 95% | 99% | 98% |
| MMA | 91% | 97% | 93% |
| MuayThai | 84% | 91% | 87% |
| Karate | 77% | 91% | 65% |
| Kickboxing | 73% | 99% | 72% |
| Taekwondo | 60% | 94% | 55% |
| Wrestling | 58% | 99% | 56% |
| Judo | 56% | 100% | 56% |
| BJJ | 52% | 100% | 56% |
| Boxing | 43% | 99% | 45% |
| Aikido | 32% | 100% | 26% |
| Untrained | 30% | 97% | 28% |

Rangkorrelation (Spearman) zur Standard-Rangliste: Strassen-Tricks für alle: -0.55, Sensitivität (floor 0.6): 0.94

## Hinweis

Diese Zahlen gelten nur innerhalb der Modellannahmen (docs/MODELL.md). Sie sind keine Empfehlung für echte Selbstverteidigung.

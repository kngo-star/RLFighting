# Ergebnisse mit dem Modell vom Dezember 2026 (Python)

Neu gerechnet am 4. Dezember 2026 mit `python/` (Gymnasium), Modell **standard** = Stand Dezember 2026, gleiche Schalter
wie `Settings.Defaults` in Unity und `config/*.yaml`:

| Schalter | Stand |
|---|---|
| Technik-Katalog | voll (59 Techniken, `extended_techniques`) |
| Stärken und Verteidigung pro Stil | an (`style_skills`) |
| Realismus | alle an: Kraftdaten, Stress, Angreifer-Typen, Verletzungen, Umgebung; Erfahrung = Experte |
| Kalibrierung | aus (Modellannahmen) |

Die Ergebnisse vom 27. November (Modell **classic**) lassen sich mit `--modell classic` Zahl für Zahl wiederholen.

## 1. Exploration: ε-greedy, Softmax und UCB (alle 15 Stile)

`python qlearning.py --style alle --explore epsilon|softmax|ucb` · 5'000 Trainings-Episoden pro Stil, Test mit 150 Episoden
pro Notlage (900 pro Stil), Grösse 1.0–1.8×. Fluchtquote im Mittel über die 6 Notlagen.

| Stil | Zufall | ε-greedy | Softmax | UCB | bestes Verfahren | UCB im alten Modell |
|---|---:|---:|---:|---:|---|---:|
| Untrainiert | 1 % | 9 % | 12 % | 12 % | UCB | 25 % |
| Boxen | 28 % | 77 % | 72 % | 60 % | ε-greedy | 26 % |
| Kickboxen | 39 % | 70 % | 70 % | 71 % | UCB | 73 % |
| Muay Thai | 46 % | 86 % | 60 % | 88 % | UCB | 85 % |
| Karate | 52 % | 82 % | 62 % | 90 % | UCB | 72 % |
| Taekwondo | 35 % | 70 % | 55 % | 73 % | UCB | 62 % |
| BJJ | 2 % | 25 % | 37 % | 62 % | UCB | 59 % |
| Ju-Jutsu | 48 % | 90 % | 31 % | 96 % | UCB | 97 % |
| Judo | 5 % | 48 % | 31 % | 66 % | UCB | 61 % |
| Ringen | 1 % | 61 % | 23 % | 59 % | ε-greedy | 64 % |
| Aikido | 2 % | 59 % | 37 % | 58 % | ε-greedy | 23 % |
| Krav Maga | 78 % | 95 % | 93 % | 97 % | UCB | 100 % |
| Wing Tsun | 75 % | 91 % | 21 % | 97 % | UCB | 99 % |
| MMA | 18 % | 73 % | 36 % | 78 % | UCB | 86 % |
| Alle Techniken | 30 % | 80 % | 29 % | 96 % | UCB | 99 % |
| **Mittel** | **31 %** | **68 %** | **45 %** | **73 %** | | **69 %** |

Im alten Modell (27. November): Zufall 26 %, ε-greedy 65 %, Softmax 51 %, UCB 69 %.

**Befunde**

- **UCB ist am besten** (73 % im Mittel, bester bei 12 von 15 Stilen). ε-greedy gewinnt nur bei Boxen, Ringen und Aikido.
- **Softmax leidet unter grossen Katalogen.** Bei Stilen mit vielen Techniken fällt es weit zurück (Wing Tsun 21 %,
  alle Techniken 29 %, Ju-Jutsu 31 %), bei Stilen mit wenigen hält es mit (Boxen 72 %, Krav Maga 93 %). Mit mehr
  Aktionen verteilt Softmax die Versuche auf zu viele mittelmässige Techniken und legt sich auf frühe Schätzungen fest.
  UCB probiert dagegen jede erlaubte Technik in jeder Lage mindestens einmal aus.
- **Was sich gegenüber dem alten Modell ändert:** Boxen (26 → 60–77 %) und Aikido (23 → 58 %) profitieren vom
  erweiterten Katalog (Haken und Leberhaken bzw. Ikkyo, Nikyo, Würfe). Karate steigt durch die Stärken pro Stil (90 %).
  Untrainiert fällt von 25 auf 12 %, weil jetzt Stress, kampferfahrene Angreifer und Verletzungen mitspielen.
- **Rangliste der Stile (UCB):** Wing Tsun 97 %, Krav Maga 97 %, Ju-Jutsu 96 %, Karate 90 %, Muay Thai 88 %, MMA 78 %,
  Taekwondo 73 %, Kickboxen 71 %, Judo 66 %, BJJ 62 %, Boxen 60 %, Ringen 59 %, Aikido 58 %, Untrainiert 12 %.
  Die Spitze bleibt gleich wie im alten Modell.
- Ein Trainingslauf pro Stil und Verfahren: Unterschiede unter etwa 5 Prozentpunkten sind nicht sicher.

## 2. Kursplaner (ohne Schlag ins Gesicht)

*Läuft noch (`python kursplaner.py --ohne FaceStrike`, 52 mögliche Techniken pro Schritt). Wird hier ergänzt.*

## 3. Wie gut stimmt Python mit Unity (C#) überein?

| Prüfung | Ergebnis |
|---|---|
| Techniken, Stil-Tabellen, Stärken, Verteidigung, Realismus-Werte (`python/abgleich_csharp.py`, liest `TechniqueLibrary.cs`) | **alles gleich** (59 Techniken, jedes Feld) |
| Modell classic gegen die Python-Ergebnisse vom 27. November | **Zahl für Zahl gleich** |
| Zufallsstrategie gegen `docs/EMPFINDLICHE_ZIELE.md` (C#, Grösse 1.5×, 300 Episoden pro Notlage) | 12 von 15 Stilen im Rahmen des Zufalls (±4 Punkte). Stile **ohne** Schläge fast genau gleich (BJJ, Judo, Ringen, Aikido, Untrainiert: höchstens 0.6 Punkte). Stile **mit** Schlägen in Python etwas höher (Boxen +4, Karate +5, alle Techniken +4) |
| Rangliste einzelner Techniken gegen `docs/TECHNIKEN.md` (C#, `python/abgleich_rangliste.py`) | 140 von 188 Werten im Rahmen des Zufalls. Grosse Abweichungen fast nur bei **Schlägen**: Haken, Aufwärtshaken, Leberhaken in Python um 30–40 Punkte höher; Fauststoss, Hammerfaust, Handkante, Schlag ins Gesicht in C# genau 0 |

**Offener Punkt:** Die Rechenregeln (Treffer, Schaden, Griff lösen, Angreifer, Bewegung, Ausdauer, Lage) sind in beiden
Versionen Zeile für Zeile gleich übersetzt; die Ursache der Abweichung bei Schlägen ist im Code nicht zu sehen. In Python
gelingt die Flucht mit einem Schlag oft erst, nachdem die Verteidigerin den Angreifer kampfunfähig geschlagen hat und
ihre Ausdauer aufgebraucht ist (nach 12–15 s); in der C#-Rangliste kommt genau dieser Fall bei einigen Schlägen nie
vor. Klären lässt es sich nur mit einem Lauf in C# (Mono), zum Beispiel:

```bash
mono simcheck.exe techniques 1.5 300 /tmp/techniken.md      # Wing Tsun: Schlag ins Gesicht (FaceStrike) wirklich 0?
cd python && python abgleich_rangliste.py 300                # gleiche Rangliste in Python
```

**Folge für die Ergebnisse:** Die Aussagen zu Stilen ohne Schläge und zur Exploration sind belastbar. Stile mit vielen
Schlägen (Boxen, Kickboxen, Karate, Muay Thai) sind in Python eher zu optimistisch, vor allem Boxen. Für die Präsentation
gelten die Zahlen aus Unity (PPO), sobald das Modell dort neu trainiert ist.

## 4. Noch neu zu trainieren (geht nur auf eurem Computer)

Ältere PPO-Modelle (`.onnx`) und die Python-PPO/DQN-Modelle passen nicht mehr: Es gibt jetzt 59 statt 28 Techniken.

```bash
# Unity (für die Demo): Szenen neu bauen (Menü SelfDefenseRL), dann
mlagents-learn config/selfdefense_ppo.yaml --run-id=dezember --force

# Python (für die Tabelle «Vergleich der drei Verfahren» im Bericht)
cd python
python train.py --algo ppo --style alle
python train.py --algo ppo --style alle --calibrated
python train.py --algo dqn --style alle
```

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

`python kursplaner.py --ohne FaceStrike`: 51 mögliche Techniken pro Schritt, Q-Learning mit 2'000 Episoden, Mittel aus
2 Trainingsläufen und 100 Tests pro Notlage. Danach wird jeder Kurs mit **3 neuen Trainingsläufen und 300 neuen Tests pro
Notlage nachgeprüft** (wie in `tools/Kursplaner.cs`). Diese Nachprüfung zählt; die Auswahl-Zahlen sind zu optimistisch
(siehe unten).

| Berufsgruppe | Kurs in dieser Reihenfolge | Auswahl Schritt für Schritt | nach 2 Techniken | ganzer Kurs | alle 54 Techniken | untrainiert |
|---|---|---|---:|---:|---:|---:|
| Pflege | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 22 → 87 → 90 → 96 % | 88 % | 92 % | 88 % | 23 % |
| ÖV | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 17 → 85 → 90 → 96 % | 87 % | 90 % | 88 % | 19 % |
| Detailhandel | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 21 → 85 → 89 → 96 % | 87 % | 91 % | 88 % | 23 % |
| Security | Ellbogen, Brücke/Rolle, Shiho-Nage | 11 → 77 → 90 → 95 % | 87 % | 83 % | 86 % | 13 % |

Die letzten vier Spalten sind die Nachprüfung. Zum Vergleich der C#-Kursplaner mit dem alten Modell (November):
Kniestoss, Brücke/Rolle, Tritt Leiste mit 97–98 % nach zwei Techniken; Security (Tritt gegen Knie, Brücke/Rolle,
Kniestoss) 85 % nach zwei und 91 % mit fünf Techniken.

**Was sich gegenüber dem alten Modell ändert**

- **Alle vier Berufsgruppen bekommen fast denselben Kurs.** Ellbogen und Brücke/Rolle sind überall die ersten zwei.
  Brücke/Rolle deckt den Boden ab: Mit dem Ellbogen allein entkommt der Agent aus dem Mount nie, mit Brücke/Rolle in
  84 % der Fälle (Auswahl-Zahlen pro Notlage).
- **Zwei Techniken bringen rund 87 % statt 97–98 %.** Das Modell vom Dezember ist strenger: Stress, kampferfahrene
  Angreifer, Anpassung an wiederholte Techniken und Verletzungen. Eine dritte Technik bringt in der Nachprüfung noch
  3–4 Punkte.
- **Weniger ist mehr, aber nur knapp:** Mit dem Kurs entkommt der Agent in 90–92 %, mit allen 54 erlaubten Techniken in
  86–88 % (gleicher Trainingsaufwand, 2'000 Episoden). Mit mehr Training holt der volle Katalog auf: Der Stil Mixed
  (ganzer Katalog, auch die ausgeschlossenen Techniken) erreicht mit UCB und 5'000 Episoden 94–95 %. Der Vorteil des kurzen
  Kurses ist also vor allem, dass er schneller gelernt ist. Das passt zu einem einzigen Kurstag.

**Die Auswahl überschätzt sich selbst.** In der Auswahl stehen 95–96 %, in der Nachprüfung 83–92 %. Wer aus rund
50 Kandidaten den besten nimmt, erwischt auch Kandidaten, die zufällig gut abgeschnitten haben. Am deutlichsten bei
Security: Shiho-Nage gewann Schritt 3 knapp (94.7 % gegen 94.3 % für den Kehlkopfstoss), macht den Kurs in der
Nachprüfung aber schlechter (83 % statt 87 % ohne ihn). Mit dem Kehlkopfstoss käme auch Security in der Nachprüfung auf
90 %. Verbesserung für später: in der Auswahl mehr Trainingsläufe (`SEEDS` in `kursplaner.py`) oder die besten drei
Kandidaten jedes Schritts mit neuen Zufallszahlen nachprüfen.

**Ellbogen statt Kniestoss zuerst, mit Vorbehalt.** Der Kniestoss liegt in Schritt 1 auf Platz 2 (Pflege 80 % gegen
87 %). Der Ellbogen gehört aber zu den Techniken, die Python im Abgleich mit C# höher bewertet (+6 bis +13 Punkte,
Abschnitt 3), ebenso Brücke/Rolle (+5 bis +11). Kniestoss und Kehlkopfstoss stimmen in beiden Versionen überein. Ob der
Ellbogen auch in C# vorne liegt, zeigt erst der C#-Kursplaner mit dem Modell vom Dezember
(`mono kursplaner.exe alle 5 FaceStrike`, Befehle im Bericht).

**Ethik: Kehlkopfstoss.** Für drei Berufsgruppen wählt der Kursplaner einen Stoss gegen den Kehlkopf. Ausgeschlossen
sind bisher Augen stechen, Beissen und Kopfstoss, weil sie bleibende Verletzungen verursachen können. Ein Stoss gegen
den Kehlkopf kann lebensgefährlich sein; nach derselben Begründung gehört er wohl auch auf die Ausschlussliste. Das
entscheidet ihr als Gruppe bzw. die Selbstschutz-Trainerin oder der Trainer. Der Kursplan ohne Kehlkopfstoss steht
im nächsten Abschnitt.

### Kursplan ohne Kehlkopfstoss

`python kursplaner.py --ohne FaceStrike,ThroatStrike` (50 mögliche Techniken pro Schritt):

| Berufsgruppe | Kurs in dieser Reihenfolge | Auswahl Schritt für Schritt | nach 2 Techniken | ganzer Kurs | alle 53 Techniken | untrainiert |
|---|---|---|---:|---:|---:|---:|
| Pflege | Ellbogen, Brücke/Rolle, Shiho-Nage, Clinch-Knie | 22 → 87 → 90 → 95 → 96 % | 88 % | 93 % | 88 % | 23 % |
| ÖV | Ellbogen, Brücke/Rolle, Shiho-Nage | 17 → 85 → 90 → 95 % | 87 % | 82 % | 87 % | 19 % |
| Detailhandel | Ellbogen, Brücke/Rolle, Shiho-Nage, Clinch-Knie | 21 → 85 → 89 → 95 → 96 % | 87 % | 93 % | 87 % | 23 % |
| Security | Ellbogen, Brücke/Rolle, Shiho-Nage | 11 → 77 → 90 → 95 % | 87 % | 83 % | 87 % | 13 % |

Bei ÖV und Security bringt das Clinch-Knie in der Auswahl knapp unter 1 Punkt, deshalb hört der Kursplaner dort nach
Shiho-Nage auf. Die Nachprüfung pro Notlage hängt nur von der Kombination ab; gewichtet für alle vier Berufsgruppen:

| Kurs (Nachprüfung, 3 neue Trainingsläufe) | Pflege | ÖV | Security | Detailhandel |
|---|---:|---:|---:|---:|
| Ellbogen, Brücke/Rolle | 88 % | 87 % | 87 % | 87 % |
| + Kehlkopfstoss | 92 % | 90 % | 90 % | 91 % |
| + Shiho-Nage | 81 % | 82 % | 83 % | 81 % |
| + Shiho-Nage, Clinch-Knie | 93 % | 93 % | 93 % | 93 % |

- **Ohne Kehlkopfstoss geht es fast gleich gut:** Ellbogen, Brücke/Rolle, Shiho-Nage und Clinch-Knie kommen für alle vier
  Berufsgruppen auf 93 %, also so hoch wie mit dem Kehlkopfstoss, mit einer Technik mehr.
- **Shiho-Nage allein macht den Kurs schlechter** (81–83 % statt 87–88 %), zusammen mit dem Clinch-Knie sind es 93 %.
  Solche Sprünge zeigen, wie stark Q-Learning mit 2'000 Episoden von Lauf zu Lauf streut: Ein schlechter von drei
  Trainingsläufen zieht das Mittel stark herunter. **Sicher ist:** Ellbogen und Brücke/Rolle zuerst (87–88 %), eine bis
  zwei weitere Techniken bringen noch einige Punkte. Welche genau, ist innerhalb von etwa 5 Punkten nicht sicher.

**Passende Kampfstile** (Fluchtquoten aus Experiment 1 mit UCB, gewichtet nach den Notlagen jeder Berufsgruppe):
Krav Maga, Wing Tsun und Ju-Jutsu liegen für alle vier Berufsgruppen vorne (95–98 %), danach Karate und Muay Thai
(88–95 %). Untrainiert: Pflege 24 %, ÖV 18 %, Security 12 %, Detailhandel 23 %. Das ist dieselbe Spitze wie im alten
Modell.

**Laufzeit:** Der erste Schritt ist für alle Berufsgruppen derselbe Rechenlauf. `kursplaner.py` speichert darum jede
gerechnete Kombination in `results/kursplan/zwischenspeicher_*.json` und rechnet sie nicht doppelt; die Ergebnisse sind
dieselben wie ohne Zwischenspeicher (geprüft). Mit 2 Prozessorkernen dauerte der ganze Lauf rund 80 Minuten.
`--erfahrung Kurs` rechnet denselben Kursplan für Personal nach einem Kurstag statt für Expertinnen und Experten (noch
nicht gerechnet).

## 3. Wie gut stimmt Python mit Unity (C#) überein?

| Prüfung | Ergebnis |
|---|---|
| Techniken, Stil-Tabellen, Stärken, Verteidigung, Realismus-Werte (`python/abgleich_csharp.py`, liest `TechniqueLibrary.cs`) | **alles gleich** (59 Techniken, jedes Feld) |
| Modell classic gegen die Python-Ergebnisse vom 27. November | **Zahl für Zahl gleich** |
| Zufallsstrategie gegen `docs/EMPFINDLICHE_ZIELE.md` (C#, Grösse 1.5×, 300 Episoden pro Notlage) | 12 von 15 Stilen im Rahmen des Zufalls (±4 Punkte). Stile **ohne** Schläge fast genau gleich (BJJ, Judo, Ringen, Aikido, Untrainiert: höchstens 0.6 Punkte). Stile **mit** Schlägen in Python etwas höher (Boxen +4, Karate +5, alle Techniken +4) |
| Rangliste einzelner Techniken gegen `docs/TECHNIKEN.md` (C#, `python/abgleich_rangliste.py`) | 140 von 188 Werten im Rahmen des Zufalls. Grosse Abweichungen fast nur bei **Schlägen**: Haken, Aufwärtshaken, Leberhaken in Python um 30–40 Punkte höher; Fauststoss, Hammerfaust, Handkante, Schlag ins Gesicht in C# genau 0 |

**Offener Punkt:** Die Rechenregeln (Treffer, Schaden, Griff lösen, Angreifer, Bewegung, Ausdauer, Lage) sind in beiden
Versionen Zeile für Zeile gleich übersetzt; die Ursache der Abweichung bei Schlägen ist im Code nicht zu sehen. In Python
gelingt die Flucht mit einem Schlag oft erst, nachdem die kleinere Person den Angreifer kampfunfähig geschlagen hat und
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

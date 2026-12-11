# Ergebnisse mit dem Modell vom Dezember 2026 (Python)

> **Reproduzieren:** Diese Zahlen entstanden mit dem Code-Stand `ergebnisse-2026-12-04` (Commit `ac1086c`) (Git-Tag, Modell mit engem Gang).
> Am 7.12.2026 wurde der enge Gang entfernt; mit dem aktuellen Stand ergeben dieselben Befehle andere Zahlen.
> Nachrechnen: `git checkout ac1086c`, Befehle wie unten, danach `git checkout main`.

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

> **Wie genau sind die Zahlen?** Q-Learning mit 2'000 Episoden streut stark von Trainingslauf zu Trainingslauf. Gemessen
> mit 8 einzelnen Läufen pro Kurs (300 Tests pro Notlage, `python kursplan_streuung.py`): Ellbogen, Brücke/Rolle, Kehlkopfstoss kommt in der Pflege
> einzeln auf 68–96 % (Mittel 88 %, Standardabweichung 9 Punkte); mit der Erfahrung «Kurs» liegt die Standardabweichung
> bei 7–9 Punkten. Das Mittel aus 3 Läufen (Nachprüfung) ist darum nur auf etwa ±5 Punkte genau (Standardfehler 4–6),
> die Auswahl mit 2 Läufen noch ungenauer. **Unterschiede unter etwa 10 Punkten zwischen zwei Kursen sind nicht sicher.**
> Sicher sind die grossen Linien. Verbesserung: mehr Trainingsläufe (`SEEDS` und `VERGLEICH_SEEDS` in `kursplaner.py`,
> z. B. 8; dauert entsprechend länger) oder ein stabileres Verfahren (mehr Episoden, UCB, PPO).

| Berufsgruppe | Kurs in dieser Reihenfolge | Auswahl Schritt für Schritt | nach 2 Techniken | ganzer Kurs | alle 54 Techniken | untrainiert |
|---|---|---|---:|---:|---:|---:|
| Pflege | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 22 → 87 → 90 → 96 % | 88 % | 92 % | 88 % | 23 % |
| ÖV | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 17 → 85 → 90 → 96 % | 87 % | 90 % | 88 % | 19 % |
| Detailhandel | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 21 → 85 → 89 → 96 % | 87 % | 91 % | 88 % | 23 % |
| Security | Ellbogen, Brücke/Rolle, Shiho-Nage | 11 → 77 → 90 → 95 % | 87 % | 83 % | 86 % | 13 % |

Die letzten vier Spalten sind die Nachprüfung. Zum Vergleich der C#-Kursplaner mit dem alten Modell (November):
Kniestoss, Brücke/Rolle, Tritt Leiste mit 97–98 % nach zwei Techniken; Security (Tritt gegen Knie, Brücke/Rolle,
Kniestoss) 85 % nach zwei und 91 % mit fünf Techniken.

**Was sich gegenüber dem alten Modell ändert (Erfahrung «Experte»)**

- **Alle vier Berufsgruppen bekommen fast denselben Kurs.** Ellbogen und Brücke/Rolle sind überall die ersten zwei.
  Brücke/Rolle deckt den Boden ab: Mit dem Ellbogen allein entkommt der Agent aus dem Mount nie, mit Brücke/Rolle in
  84 % der Fälle (Auswahl-Zahlen pro Notlage).
- **Zwei Techniken bringen rund 87 % statt 97–98 %.** Das Modell vom Dezember ist strenger: Stress, kampferfahrene
  Angreifer, Anpassung an wiederholte Techniken und Verletzungen. Mit drei oder vier Techniken sind es 88–93 %; welche
  dritte Technik am meisten bringt, lässt sich mit dieser Genauigkeit nicht sagen.
- **«Weniger ist mehr» ist hier nicht nachweisbar:** Kurs 83–92 %, alle 54 erlaubten Techniken 86–88 % (gleicher
  Trainingsaufwand, 2'000 Episoden), also gleich im Rahmen der Streuung. Mit mehr Training holt der volle Katalog auf:
  Der Stil Mixed (ganzer Katalog, auch die ausgeschlossenen Techniken) erreicht mit UCB und 5'000 Episoden 94–95 %.

**Die Auswahl überschätzt sich selbst.** In der Auswahl stehen 95–96 %, in der Nachprüfung 83–92 %, mit 8 Läufen 88 %
(Pflege). Wer aus rund 50 Kandidaten den besten nimmt, erwischt auch Kandidaten, die zufällig gut abgeschnitten haben.
Bei Security gewann Shiho-Nage Schritt 3 knapp (94.7 % gegen 94.3 % für den Kehlkopfstoss) und bringt in der
Nachprüfung nichts (83 % gegen 87 % ohne ihn, im Rahmen der Streuung). Verbesserung: mehr Trainingsläufe in der
Auswahl oder die besten drei Kandidaten jedes Schritts mit neuen Zufallszahlen nachprüfen.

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

- **Ohne Kehlkopfstoss geht es ebenso gut:** Ellbogen, Brücke/Rolle, Shiho-Nage und Clinch-Knie kommen für alle vier
  Berufsgruppen auf 93 %, mit Kehlkopfstoss sind es 90–92 %; gleich im Rahmen der Streuung, mit einer Technik mehr.
- **Shiho-Nage allein** kommt auf 81–83 %, zusammen mit dem Clinch-Knie auf 93 %. Solche Sprünge sind die Streuung von
  oben: Ein schlechter von drei Trainingsläufen zieht das Mittel stark herunter. **Sicher ist:** Ellbogen und
  Brücke/Rolle zuerst (87–88 %), eine bis zwei weitere Techniken bringen noch einige Punkte.

### Kursplan für Personal nach einem Kurstag (Erfahrung «Kurs»)

Unity und die Tabellen oben rechnen mit der Erfahrung «Experte». Für Personal nach einem Kurstag passt «Kurs» besser:
weniger Treffsicherheit und Wirkung, unter Stress gelingen komplexe Techniken noch schlechter (docs/MODELL.md 3c).
`python kursplaner.py --ohne FaceStrike --erfahrung Kurs`:

| Berufsgruppe | Kurs in dieser Reihenfolge | Auswahl Schritt für Schritt | nach 2 Techniken | ganzer Kurs | alle 54 Techniken | untrainiert |
|---|---|---|---:|---:|---:|---:|
| Pflege | Kehlkopfstoss, Brücke/Rolle, Nikyo, Kimura gegen Umklammerung | 20 → 76 → 86 → 87 → 89 % | 83 % | 85 % | 76 % | 23 % |
| ÖV | gleich | 15 → 75 → 85 → 86 → 88 % | 80 % | 84 % | 71 % | 19 % |
| Detailhandel | gleich | 19 → 81 → 88 → 89 → 91 % | 84 % | 87 % | 74 % | 23 % |
| Security | gleich | 9 → 61 → 79 → 81 → 82 % | 74 % | 77 % | 65 % | 12 % |

- **Der Ellbogen fällt weg.** Mit «Experte» brachte er allein 87 % (Pflege), nach einem Kurstag nur 54 %. Vorne liegen
  einfache Techniken gegen empfindliche Ziele: Kehlkopfstoss 76 % und Kniestoss 75 % (Pflege, Schritt 1). Beide rechnen
  Python und C# gleich (Abschnitt 3); dieser Kurs hängt also nicht an der offenen Abweichung beim Ellbogen.
- **Rund 10 Punkte weniger als mit «Experte»:** Der Kurs kommt in der Nachprüfung auf 77–87 %.
- **Weniger ist mehr, als Tendenz:** Mit dem Kurs entkommt der Agent in 77–87 %, mit allen 54 Techniken in 65–76 %, ohne
  Kehlkopfstoss mit allen 53 in 72–81 %. Der Vorsprung von 5–10 Punkten liegt knapp im Rahmen der Streuung.
- **Schwach bleiben Umklammerung von hinten und Boden** (je rund 50 % in der Nachprüfung). Nikyo und Kimura bringen
  in der Auswahl je 1–2 Punkte, in der Nachprüfung zusammen 2–4; das ist Zufall.
- **Security** bleibt die schwierigste Gruppe (77 %), weil dort Boden und Umklammerung häufiger sind.
- Untrainiert ändert sich gewichtet kaum (einzelne Notlagen schon, z. B. Umklammerung 4 → 0 %).

#### Ohne Kehlkopfstoss

`python kursplaner.py --ohne FaceStrike,ThroatStrike --erfahrung Kurs`:

| Berufsgruppe | Kurs in dieser Reihenfolge | Auswahl Schritt für Schritt | nach 2 Techniken | ganzer Kurs | alle 53 Techniken | untrainiert |
|---|---|---|---:|---:|---:|---:|
| Pflege | Kniestoss, Ellbogen-Knie-Flucht, Brücke/Rolle | 20 → 75 → 84 → 90 % | 81 % | 76 % | 81 % | 23 % |
| ÖV | gleich | 15 → 73 → 82 → 89 % | 79 % | 72 % | 79 % | 19 % |
| Detailhandel | gleich | 19 → 78 → 86 → 92 % | 84 % | 77 % | 81 % | 23 % |
| Security | Kniestoss, Brücke/Rolle, Finger aufhebeln, Würgegriff aufreissen | 9 → 60 → 74 → 84 → 86 % | 76 % | 77 % | 72 % | 12 % |

Nachprüfung aller gerechneten Kombinationen (Erfahrung «Kurs», 3 neue Trainingsläufe, gewichtet pro Berufsgruppe):

| Kurs | Pflege | ÖV | Security | Detailhandel |
|---|---:|---:|---:|---:|
| Kehlkopfstoss, Brücke/Rolle | 83 % | 80 % | 74 % | 84 % |
| Kehlkopfstoss, Brücke/Rolle, Nikyo, Kimura gegen Umklammerung | 85 % | 84 % | 77 % | 87 % |
| Kniestoss, Brücke/Rolle | 83 % | 80 % | 76 % | 83 % |
| **Kniestoss, Brücke/Rolle, Finger aufhebeln, Würgegriff aufreissen** | **87 %** | **85 %** | **77 %** | **87 %** |
| Kniestoss, Ellbogen-Knie-Flucht | 81 % | 79 % | 69 % | 84 % |
| Kniestoss, Ellbogen-Knie-Flucht, Brücke/Rolle | 76 % | 72 % | 64 % | 77 % |
| alle 53 Techniken (ohne Kehlkopfstoss) | 81 % | 79 % | 72 % | 81 % |
| alle 54 Techniken (mit Kehlkopfstoss) | 76 % | 71 % | 65 % | 74 % |

- **Ohne Kehlkopfstoss geht es nach einem Kurstag gleich gut.** Kniestoss, Brücke/Rolle, Finger aufhebeln und
  Würgegriff aufreissen (der Kurs, den der Kursplaner für Security findet) kommt für alle vier Berufsgruppen auf
  77–87 %, so viel wie der Kurs mit Kehlkopfstoss. Der Kniestoss ersetzt den Kehlkopfstoss; beides sind einfache
  Techniken gegen empfindliche Ziele, und beide rechnen Python und C# gleich.
- **Für Pflege, ÖV und Detailhandel entscheidet der Zufall den Weg:** Die Auswahl nimmt in Schritt 2 knapp die
  Ellbogen-Knie-Flucht statt Brücke/Rolle (83.5 % gegen 82.4 % in der Pflege). In der Nachprüfung mit 3 Läufen sieht es
  so aus, als mache Brücke/Rolle als dritte Technik den Kurs schlechter (81 → 76 %); mit 8 Läufen ist es umgekehrt
  (78 → 81 %). Das zeigt die Grenze dieser Genauigkeit.

**Passende Kampfstile** (Fluchtquoten aus Experiment 1 mit UCB, gewichtet nach den Notlagen jeder Berufsgruppe):
Krav Maga, Wing Tsun und Ju-Jutsu liegen für alle vier Berufsgruppen vorne (95–98 %), danach Karate und Muay Thai
(88–95 %). Untrainiert: Pflege 24 %, ÖV 18 %, Security 12 %, Detailhandel 23 %. Das ist dieselbe Spitze wie im alten
Modell.

**Laufzeit:** Der erste Schritt ist für alle Berufsgruppen derselbe Rechenlauf. `kursplaner.py` speichert darum jede
gerechnete Kombination in `results/kursplan/zwischenspeicher_*.json` und rechnet sie nicht doppelt; die Ergebnisse sind
dieselben wie ohne Zwischenspeicher (geprüft). Mit 2 Prozessorkernen dauerte ein ganzer Lauf rund 80 Minuten;
die Varianten (ohne Kehlkopfstoss, Erfahrung «Kurs») starten mit einer Kopie des Zwischenspeichers und brauchten 15 bis
80 Minuten.

## 3. Wie gut stimmt Python mit Unity (C#) überein?

> **Gelöst am 11.12.2026.** Die Ursache war die Rundung: C# rechnet mit `float`, Python mit `double`. Eine Technik
> mit 0.3 s Dauer braucht in C# deshalb 16 statt 15 Ticks à 0.02 s und verpasst eine ganze Entscheidung (0.1 s);
> dasselbe gilt für Betäubung und Angreifer am Boden. Python rundet diese Zeitzähler seither wie C#
> (`python/selfdefense/simulation.py`, `_f32`). Prüfung mit demselben Zufallsgenerator in beiden Sprachen
> (`python/abgleich_spur.py`): jede Episode endet in Python wie in C#. Rangliste der Techniken gegen die neu erzeugte
> `docs/TECHNIKEN.md`: 186 von 188 Werten im Rahmen des Zufalls (vorher 140). Der Text unten beschreibt den Stand vom 4.12.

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

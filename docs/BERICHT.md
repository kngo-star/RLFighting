# RLFighting – Projektbericht

Datengestützte Selbstschutz-Kurse für Berufsgruppen mit Aggressionsrisiko

Stand: 11. Dezember 2026. Alle Python-Zahlen sind mit demselben Code-Stand gerechnet (Commit `222f53d`, siehe
«Reproduzierbarkeit» und `docs/REPRODUZIERBARKEIT.md`).

## Management Summary

Wir zeigen, wie ein Arbeitgeber mit Reinforcement Learning einen kurzen, gezielten Selbstschutz-Kurs für sein Personal
planen kann. Ein RL-Agent lernt in einer Simulation, sich als körperlich unterlegene Person aus sechs typischen Notlagen
zu befreien und zu fliehen. Unser *Kursplaner* nutzt den Agenten, um für eine Berufsgruppe die Techniken zu finden, die
am meisten bringen.

**Ergebnis:** Zwei einfache Techniken, **Kniestoss und Brücke/Rolle**, heben die Fluchtquote im Modell für alle vier
Berufsgruppen (Pflege, ÖV, Detailhandel, Security) von 10 bis 20 % auf 81 bis 90 % nach einem Kurstag und auf 95 bis 97 %
für Geübte, mehr als mit allen 53 erlaubten Techniken zusammen. Der Kursplaner wählt genau diese zwei Techniken, und eine
Nachprüfung mit neuen Zufallszahlen bestätigt sie. Weitere Befunde: Die Erfahrung wirkt stärker als die Wahl des
Kampfstils; am schwierigsten bleiben die Umklammerung von hinten und die Lage am Boden. Im Vergleich der Kampfstile liegen
Krav Maga, Ju-Jutsu und Wing Tsun vorne, in Python (Q-Learning, Monte Carlo: 96 bis 100 %) wie im PPO-Endmodell in Unity (99 bis 100 %);
mit realistischeren Annahmen (Schrecksekunde, harter Boden, gemischte Erfahrung) sinkt die Fluchtquote in Unity im Mittel
von 80 auf 64 %, diese drei Stile bleiben über 90 %.

Wir lösen das Problem mit den Verfahren aus dem Unterricht: Monte Carlo und Q-Learning (mit ε-greedy, Softmax und UCB),
DQN, A2C und PPO, in Python mit Gymnasium und Stable-Baselines3 und für das Endmodell in Unity ML-Agents. Python und
Unity rechnen nachweislich gleich: Mit denselben Zufallszahlen endet jede Episode in beiden Versionen gleich. Die
Ergebnisse gelten für ein Modell und müssten in einem Pilotkurs bestätigt werden.

## Business Case

Unser Kunde ist ein Arbeitgeber, dessen Personal im Alltag mit Aggression rechnen muss: Spitäler und Heime,
Verkehrsbetriebe, Sicherheitsfirmen, Detailhandel. Diese Firmen schulen ihre Leute in Deeskalation und oft auch in
Selbstschutz. Für den Selbstschutz gibt es meist nur wenige Stunden Kurszeit.

**Das Problem (Pain):** Welche Techniken in diese knappe Zeit gehören, entscheidet heute meist der Kursanbieter nach
Erfahrung und eigenem Kampfstil. Ob die Auswahl zu den Notlagen passt, die beim Kunden wirklich vorkommen, prüft
niemand systematisch.

**Unsere Lösung:** Ein RL-Agent lernt in einer Simulation, wie sich eine kleinere Person aus typischen Notlagen gegen
einen grösseren Angreifer befreit. Der *Kursplaner* nutzt diesen Agenten, um für eine Berufsgruppe einen kurzen Kurs
zusammenzustellen: die wenigen Techniken, mit denen der Agent in den Notlagen dieser Berufsgruppe am häufigsten entkommt.

**Mehrwert für den Kunden:**

- **Kürzere, gezieltere Kurse:** nur die Techniken, die für die eigenen Notlagen am meisten bringen.
- **Nachvollziehbare Entscheidung:** Die Auswahl ist begründet und messbar statt Bauchgefühl.
- **Weniger Verletzungen und Ausfalltage:** Das ist das Ziel des Kunden. Ob es erreicht wird, muss ein Pilotkurs zeigen.
- **Anpassbar:** Neue Vorfallzahlen des Kunden ergeben ohne neue Programmierung einen neuen Kursplan.

**Ablauf beim Kunden:** Der Kunde liefert seine Vorfallstatistik, also wie oft welche Notlage vorkommt. Der Kursplaner
trainiert den Agenten und liefert den Kursplan. Ein Selbstschutz-Trainer prüft ihn und baut ihn in den bestehenden
Deeskalationskurs ein.

## Warum wir simulieren

Es gibt keine Feldforschung, die Kampfstile in echten Notlagen vergleicht, und man kann sie ethisch auch nicht
durchführen. Es gibt Studien zu Sportkämpfen (z. B. über 250 000 MMA-Kämpfe, Hackett & Storey 2016), Messungen von
Schlagkraft im Labor und Umfragen zu Gegenwehr bei Übergriffen, aber keinen direkten Vergleich «welcher Stil hilft einer
kleineren Person gegen einen grösseren Angreifer». In einer Simulation können wir jeden Stil, jede Notlage und jedes
Grössenverhältnis tausendfach durchspielen, unter gleichen Bedingungen und ohne dass jemand verletzt wird.

**So realitätsnah wie möglich:**

- **58 echte Techniken** (plus «nichts tun»): pro Stil die Kerntechniken, die dort wirklich unterrichtet werden, z. B.
  Haken und Leberhaken beim Boxen, Seoi-Nage beim Judo, Shiho-Nage beim Aikido.
- **Stärken und Verteidigung pro Stil:** Ein Boxer schlägt besser und wird seltener getroffen, ein Ringer wird seltener zu Boden gebracht.
- **Echte Daten:** Kraftunterschiede aus Studien (Miller 1993, Jaric 2002), Trefferquoten aus 8 722 UFC-Kämpfen, Schlag-
  und Trittkraft aus Laborstudien, Bewegungsdauern aus Motion Capture (CMU, Kyokushin-Karate). Details: `docs/KALIBRIERUNG.md`.
- **Stress und Erfahrung:** Unter Angst gelingen komplexe Techniken schlechter (Studien mit Polizistinnen und Polizisten).
  Die kleinere Person kann einen Kurs besucht haben, fortgeschritten oder Expertin sein.
- **Realistischere Gegner:** betrunkene, untrainierte und kampferfahrene Angreifer, die sich an wiederholte Techniken
  anpassen; Verletzungen an Armen und Beinen; Griffe in die Kleidung.

**Die Simulation ist nur so gut wie ihre Annahmen.** Wie oft ein Schulterwurf gelingt oder wann ein Angreifer loslässt,
kann man nicht einfach messen. Wir gehen damit offen um: Alle Annahmen sind dokumentiert (`docs/MODELL.md`) und lassen
sich ein- und ausschalten; eine Sensitivitätsanalyse prüft, ob die Ergebnisse stabil bleiben, wenn die Annahmen um ±20 %
bzw. ±50 % falsch sind (`docs/TECHNIKEN.md`); wir vergleichen das Modell mit einer grossen US-Opferbefragung (Gegenwehr
gegen Nichtstun, `docs/VALIDIERUNG.md`: alle vier Prüfungen zeigen in dieselbe Richtung); was sich nicht messen lässt,
prüfen Trainerinnen und Trainer in einem Expertencheck (Fragebogen fertig, `docs/EXPERTENCHECK.md`).

## Warum Reinforcement Learning

RL passt, weil es keine Trainingsdaten mit «richtigen Antworten» gibt, wohl aber eine Umgebung, in der man ausprobieren
kann (Woche 1: Lernen durch Trial-and-Error, ohne Labels, mit verzögertem Feedback).

- **Verzögertes Feedback:** Ob ein Kniestoss gut war, zeigt sich erst Sekunden später, wenn die Flucht gelingt oder nicht. Genau dafür gibt es Return und Diskontfaktor.
- **Folgen von Entscheidungen:** Jede Technik verändert die Lage (Griff gelöst, Angreifer benommen, an der Wand). Das ist ein Markov-Entscheidungsprozess (Woche 6).
- **Kein Modell nötig:** Der Agent kennt die Regeln der Simulation nicht und lernt modellfrei (Woche 3/4).
- **Was Supervised Learning nicht kann:** Es könnte nur nachahmen, was Trainer heute schon lehren. RL kann Kombinationen finden, an die niemand gedacht hat, und sie messbar vergleichen.

## Entscheidungsbaum: Wie wir zu unserem Vorgehen gekommen sind

![Entscheidungsbaum](entscheidungsbaum.png)

Ausgangspunkt ist der Pain des Kunden: *Welche Techniken gehören in einen kurzen Selbstschutz-Kurs?* Sechs Fragen führen
von diesem Problem zu unseren Verfahren. Bei jeder Frage steht, welchen Weg wir gewählt und welche Alternative wir
verworfen haben.

| # | Frage | Antwort | Folge für das Projekt | Verworfen, weil … |
|---|---|---|---|---|
| 1 | Gibt es Daten mit «richtigen Antworten» (echte Notlagen mit Ausgang pro Technik)? | Nein | **Reinforcement Learning**: Der Agent lernt durch Ausprobieren, belohnt wird die Flucht. | *Supervised Learning* braucht gelabelte Beispiele; zu echten Notlagen gibt es keine. |
| 2 | Darf man es real ausprobieren? | Nein | **Eigene Simulation**, kalibriert mit Studien (Kraft, Schlagkraft, Stress), UFC-Statistik und Motion Capture. | Ein *Feldexperiment* mit echten Übergriffen ist ethisch unmöglich. |
| 3 | Gibt es P(s′\|s,a) als vollständige Tabelle? | Nein | **Modellfreie Verfahren**: Der Agent lernt nur aus Erfahrung (Woche 3/4). Die Simulation haben wir zwar selbst geschrieben, aber sie würfelt mit Kraft, Masse, Position und Zufall; die Wahrscheinlichkeit jedes Folgezustands lässt sich nicht als Tabelle aufschreiben. | *Value und Policy Iteration* (Woche 6) brauchen genau diese vollständige Tabelle. |
| 4 | Sind die Aktionen diskret oder stetig? | Diskret | **Verfahren für diskrete Aktionen** mit Action Masking: 59 Aktionen, pro Kampfstil nur die erlaubten. | *SAC, DDPG* sind für stetige Aktionen gebaut und passen nicht zur Maske. |
| 5 | Soll der Angreifer mitlernen? | Nein | **Angreifer bleibt ein Skript** mit Werten aus UFC-Daten und Studien. Ziel ist Flucht, nicht Gewalt. | *Multi-Agent RL* würde einen Angreifer darauf trainieren, Gewalt zu optimieren. |
| 6 | Wofür brauchen wir das Ergebnis? | (a) für Trainer nachvollziehbar | **Q-Tabelle** (648 Zustände): Q-Learning und Monte Carlo, Exploration mit ε-greedy, Softmax und UCB → **Kursplaner** pro Berufsgruppe. | – |
|   |   | (b) beste Leistung, Demo | **Neuronales Netz** (volle Lage): DQN, A2C, PPO → Endmodell in Unity und Demo. | – |

Frage 6 hat zwei Antworten, weil wir beides brauchen: Eine Q-Tabelle kann ein Trainer lesen («in dieser Lage diese
Technik»), ein neuronales Netz sieht die volle Lage und lernt besser, ist aber nicht direkt lesbar. Die Grafik lässt sich
mit `python tools/zeichne_entscheidungsbaum.py` neu erzeugen.

## Systemaufbau

```mermaid
flowchart LR
    D[Echte Daten: Kraftstudien, UFC, Motion Capture] --> S[Kampfsimulation<br/>C# in Unity, 1:1 in Python]
    S --> P[Python: Gymnasium<br/>Q-Learning, Monte Carlo, DQN, A2C, PPO]
    S --> U[Unity ML-Agents<br/>PPO-Endmodell, 3D-Demo]
    P --> K[Kursplaner]
    V[Vorfallstatistik des Kunden] --> K
    K --> T[Kursplan, geprüft vom Selbstschutz-Trainer]
```

Im Zentrum steht eine Kampfsimulation (`CombatSimulation.cs`, in Python `python/selfdefense/simulation.py`). Alle Lernwege
nutzen dieselbe Simulation und dieselben Rewards. Die echten Daten stellen nur die Umgebung ein; der Agent sieht sie nie
und bleibt modellfrei. Die Vorfallstatistik des Kunden fliesst nur in den Kursplaner.

**Das Problem als MDP (Woche 6):**

| MDP-Teil | Umsetzung |
| --- | --- |
| Agent | die kleinere Person (`DefenderAgent.cs`, `python/selfdefense/env.py`) |
| Umgebung | Kampfsimulation mit skriptgesteuertem Angreifer, 1.0- bis 1.8-mal so schwer, offene Arena 8 × 8 m |
| Start (6 Notlagen) | Handgelenk gepackt, an die Wand gedrückt, Umklammerung von hinten, Würgen von vorne, am Boden unten, in der Ecke mit Schlägen |
| Zustand s | Netz in Unity (PPO): 47 Werte (Notlage, Stil, Grössen- und Kraftverhältnis, Gesundheit, Griff, Zustand des Angreifers, Abstand, Wand, Zeit); in Python (DQN, A2C, PPO) dieselben Grössen plus die Maske der erlaubten Techniken, 90 Werte. Tabelle (Q-Learning, Monte Carlo): 648 Stufen (Griff × Abstand × Gesundheit × Angreifer × Wand × Boden) |
| Aktion a | Technik (58 + «nichts tun»), pro Stil und Lage maskiert. In Unity wählt der Agent zusätzlich die Bewegung (5), in Python bewegt eine feste Regel (weg vom Angreifer) |
| Übergang P(s′\|s,a) | die Simulation, zufällig (Treffer gelingt oder nicht); der Agent kennt sie nicht |
| Episode | endet bei Flucht (≥ 3 m frei), Niederlage oder nach 30 s |

**Kampfstil = Action Masking:** Ein Stil ist eine Teilmenge der Techniken; ein Boxer kann keinen Hüftwurf. Zusätzlich
sperrt die Maske Techniken, die in der Lage unmöglich sind, etwa einen Seitwärtstritt am Boden. Der Kursplaner nutzt
denselben Mechanismus: Ein Kurs ist ebenfalls eine Teilmenge der Techniken.

**Reward (Woche 1, Reward Engineering):**

| Ereignis | Reward |
| --- | --- |
| Flucht gelungen | +1.0 |
| Angreifer kampfunfähig | +0.3 |
| Griff gelöst | +0.2 |
| Angreifer zu Boden, Position verbessert | je +0.1 |
| Position verschlechtert (gepackt, zu Boden gebracht) | −0.3 |
| erlittener Schaden | −0.5 pro Einheit |
| verloren oder Zeit abgelaufen | −1.0 |
| pro Entscheidung | −0.001 |

Ziel ist bewusst die **Flucht** und nicht der Sieg, weil das bei echtem Selbstschutz das realistische Ziel ist. Das
entspricht dem Gitter-Beispiel aus Woche 1: eine Belohnung am Ziel plus eine kleine Strafe pro Schritt. Die
Zwischen-Rewards sind Reward Shaping; sie helfen am Anfang, wenn die Flucht noch selten gelingt. Gemessen wird aber
immer die Fluchtquote im Test, nicht der Reward.

## Lernverfahren nach Unterricht

**Q-Learning (Woche 6/7, wie FrozenLake), `python/qlearning.py`:** Pro Kampfstil lernt der Agent eine Q-Tabelle mit der
Update-Regel aus dem Unterricht:

```latex
Q(s,a) \leftarrow Q(s,a) + \alpha \left[ r + \gamma \max_{a'} Q(s',a') - Q(s,a) \right]
```

Der Ausdruck in der Klammer ist der TD-Fehler. Der Agent lernt nach jedem Schritt, nicht erst am Episodenende.
Exploration (Woche 6/7 und 11): ε-greedy (ε von 1.0 auf 0.05), Softmax und UCB (Bonus für selten probierte Techniken).
Eine einfache C#-Version zum Erklären liegt in `tools/QLearningEinfach.cs`.

**Monte Carlo (Woche 6), `python/montecarlo.py`:** lernt aus ganzen Episoden. Der Agent spielt einen Kampf bis zum Ende
und rechnet dann für jeden Schritt den echten Return aus (first-visit, Mittelwert aller Returns):

```latex
G_t = r_{t+1} + \gamma\, G_{t+1}, \qquad Q(s,a) \leftarrow Q(s,a) + \frac{1}{N(s,a)} \left[ G_t - Q(s,a) \right]
```

Im Unterschied zu Q-Learning schätzt Monte Carlo nichts vom nächsten Zustand (kein Bootstrapping). Für einen fairen
Vergleich nutzt es dieselben 648 Zustände, dieselbe Exploration und gleich viele Episoden.

**DQN (Woche 9), `python/train.py`:** ein neuronales Netz statt der Tabelle, mit der vollen Lage. Normales DQN
kam zuerst nur auf 5 %, schlechter als Zufall: Es kennt keine Maske und überschätzte den Wert unerlaubter Aktionen. Zwei
Ergänzungen haben es gelöst: Die Maske ist Teil der Beobachtung, und das TD-Ziel wird nach *Double DQN* berechnet.

**A2C und REINFORCE mit Baseline (Woche 12), `python/a2c.py`:** selbst geschrieben, um den Weg von REINFORCE zu PPO
nachzuvollziehen. Der Actor π(a|s,θ) gibt pro Technik eine Wahrscheinlichkeit aus, der Critic V(s,w) schätzt den
erwarteten Return; der Vorteil A = G − V(s) sagt, ob eine Technik besser war als erwartet. Mit `--n 0` ist es REINFORCE
mit Baseline (Monte Carlo), mit `--n 5` A2C mit 5-Schritt-Return.

**PPO (Woche 9/11/12), MaskablePPO in Python und PPO in Unity ML-Agents:** Actor-Critic wie A2C, mit zwei Ergänzungen:
Jedes Update darf die Policy nur begrenzt ändern (Clip ε = 0.2), und jedes Datenstück wird mehrmals genutzt. In Unity:
Netz 2 × 256, γ = 0.99, λ = 0.95, Lernrate 3·10⁻⁴, 16 Arenen parallel, 6 Mio. Schritte.

**Bezug zu den Kurswochen:**

| Woche | Thema | Wo im Projekt |
| --- | --- | --- |
| 1 | Agent–Umwelt-Schleife, Policy, Value, Reward, Diskont | `DefenderAgent.cs`, Reward-Tabelle, γ in Config und Code |
| 3/4 | modellfrei: wertbasiert vs. policy-basiert; Monte Carlo | Q-Learning und Monte Carlo gegen DQN, A2C, PPO |
| 6 | MDP, Monte Carlo, Temporal Difference, Q-Learning | MDP-Tabelle; Monte Carlo gegen Q-Learning auf derselben Umgebung |
| 7 | FrozenLake, Erfolgsrate über viele Episoden | Test mit eigenen Seeds, Fluchtquote statt Reward |
| 9 | REINFORCE, Deep Q-Learning | DQN mit Maske und Double DQN |
| 10 | Gymnasium: reset, step, terminated, truncated | `python/selfdefense/env.py` |
| 11 | Actor-Critic, Exploration (ε-greedy, Softmax, UCB), modellbasiertes RL | drei Explorationsarten; Abgrenzung: Kalibrierung ändert die Umgebung, nicht den Agenten |
| 12 | REINFORCE mit Baseline, A2C, PPO | `python/a2c.py`, PPO in Python und Unity |

### Warum diese Verfahren und andere nicht

Der Entscheidungsbaum zeigt den Weg vom Pain zu den Verfahren. Fünf Kriterien haben die Wahl bestimmt:

| Kriterium | Was daraus folgt |
| --- | --- |
| **Datenstruktur** | Kein bekanntes Modell → modellfrei. Kategorien und wenige Zahlen → eine Tabelle mit 648 Stufen reicht für die Kernfragen; die volle Lage (47 bzw. 90 Zahlen) braucht ein Netz. 59 diskrete Aktionen mit Maske → Verfahren für diskrete Aktionen mit Masking. |
| **Interpretierbarkeit** | Eine Q-Tabelle kann ein Trainer lesen. Darum rechnet der Kursplaner tabellarisch; Netze nutzen wir für Leistung und Demo. |
| **Stabilität** | Kommt bei mehreren Trainingsläufen dasselbe heraus? Wir messen die Streuung über Seeds (siehe Ergebnisse). |
| **Rechenaufwand** | Tabellenverfahren: unter 2 Minuten pro Stil, darum für Ranglisten und den Kursplaner (Hunderte Trainings). PPO in Unity: rund 75 Minuten, darum nur für das Endmodell. Echte Körperphysik: Tage, darum bewusst nicht. |
| **Zielmetrik** | Die Fluchtquote im Test mit eigenen Zufallszahlen, pro Notlage und Grösse des Angreifers, nicht der Reward im Training. |

**Bewusst nicht eingesetzt:** Value und Policy Iteration, SAC/DDPG und Multi-Agent RL (Entscheidungsbaum, Fragen 3 bis 5);
modellbasiertes RL (bei einer schnellen Simulation kaum Vorteile, sinnvoll erst mit echten Vorfallberichten); SARSA
(liefert fast dieselben Erkenntnisse wie Q-Learning; Monte Carlo zeigt den Unterschied zu TD deutlicher).

### Werkzeuge: Python für die Ergebnisse, Unity für Endmodell und Demo

Die Ergebnisse entstehen in Python mit **Gymnasium und Stable-Baselines3**, wie in der Coding-Session aus Woche 10.
Python ist leichter zu installieren und trainiert in Minuten statt Stunden. Unity trainiert das PPO-Endmodell und macht
das Gelernte in 3D sichtbar.

Dafür haben wir die Simulation von C# nach Python übersetzt. Drei Prüfungen zeigen, dass beide gleich rechnen:

1. **Daten:** `python/abgleich_csharp.py` liest `TechniqueLibrary.cs` und vergleicht jedes Feld: alle 59 Aktionen,
   Stil-Tabellen, Stärken und Realismus-Werte sind gleich.
2. **Schritt für Schritt:** `python/abgleich_spur.py` spielt dieselben Episoden in C# und Python mit demselben
   Zufallsgenerator (System.Random, in Python nachgebaut). Jede Episode endet in beiden Versionen gleich.
3. **Statistik:** Die Rangliste aller Techniken (15 Stile, 300 Episoden pro Zelle) stimmt bei 186 von 188 Werten im
   Rahmen des Zufalls mit C# überein (`python/abgleich_rangliste.py`).

Bis zum 11.12. stimmte Prüfung 3 nur bei 140 von 188 Werten: Python bewertete schnelle Schläge (Haken, Leberhaken,
Ellbogen) um bis zu 40 Prozentpunkte besser. Die Ursache fanden wir mit Prüfung 2: C# rechnet mit `float`. Eine Technik
von 0.3 s braucht dadurch 16 statt 15 Zeitschritte à 0.02 s und verpasst eine ganze Entscheidung (0.1 s). Python rundet
die Zeitzähler seither gleich (siehe Lessons learned).

## Ergebnisse

### Kernaussage: Zwei Techniken reichen

Zwei gezielt gewählte Techniken, **Kniestoss und Brücke/Rolle**, heben die Fluchtquote im Modell für alle vier
Berufsgruppen von 10 bis 20 % (untrainiert) auf 81 bis 90 % nach einem Kurstag und auf 95 bis 97 % für Geübte. Das ist
mehr als mit allen 53 erlaubten Techniken zusammen. Für den Kunden heisst das: Ein kurzer Kurs mit wenigen, einfachen
Techniken bringt im Modell fast so viel wie ein ganzes Kampfsystem.

**Kursplan pro Berufsgruppe** (Nachprüfung mit neuen Zufallszahlen: 3 Trainingsläufe, 300 Tests pro Notlage, gewichtet
nach den Notlagen jeder Berufsgruppe; ohne die ausgeschlossenen Techniken, siehe Ethik; `docs/KURSPLAN.md`):

| Kurs | Erfahrung | Pflege | ÖV | Security | Detailhandel |
| --- | --- | ---: | ---: | ---: | ---: |
| **Kniestoss + Brücke/Rolle** | **Kurs (ein Kurstag)** | **89 %** | **87 %** | **81 %** | **90 %** |
| + Finger aufhebeln + Würgegriff aufreissen | Kurs | 90 % | 88 % | 84 % | 90 % |
| Ellbogen + Brücke/Rolle | Kurs | 56 % | 53 % | 52 % | 54 % |
| alle 53 erlaubten Techniken | Kurs | 83 % | 81 % | 75 % | 83 % |
| untrainiert | – | 19 % | 15 % | 10 % | 18 % |
| **Kniestoss + Brücke/Rolle** | **Experte** | **97 %** | **97 %** | **95 %** | **97 %** |
| Ellbogen + Brücke/Rolle | Experte | 84 % | 82 % | 83 % | 82 % |
| Ellbogen, Brücke/Rolle, Shiho-Nage, Clinch-Knie | Experte | 92 % | 92 % | 92 % | 92 % |
| alle 53 erlaubten Techniken | Experte | 95 % | 95 % | 93 % | 95 % |

Der Kursplaner selbst kommt zum selben Kurs: Für die Pflege nach einem Kurstag wählt er aus 50 Kandidaten zuerst den
Kniestoss (Grundtechniken 20 % → 78 %), dann Brücke/Rolle (89 %); eine dritte Technik brächte weniger als einen
Prozentpunkt. Die Nachprüfung mit neuen Zufallszahlen bestätigt 89 % (`python kursplaner.py --beruf Pflege --max 2
--erfahrung Kurs --ohne FaceStrike,ThroatStrike`).

Was wir daraus lesen:

- **Kniestoss und Brücke/Rolle ergänzen sich.** Der Kniestoss löst Griffe im Stand (Handgelenk 99 %, Wand 93 %, Würgen 93 %), Brücke/Rolle ist die einzige Antwort, wenn die Person unten liegt. Mit dem Kniestoss allein entkommt der Agent aus dem Mount fast nie.
- **Weitere Techniken bringen kaum mehr.** Finger aufhebeln und Würgegriff aufreissen bringen im Mittel 1 bis 3 Prozentpunkte, weniger als die Streuung (etwa ±5). Sie helfen aber gezielt bei der Umklammerung von hinten (51 → 76 %).
- **Einfache Techniken tragen nach einem Kurstag.** Der Ellbogen bringt nach einem Kurstag nur 52 bis 56 %, weil komplexere Techniken unter Stress schlechter gelingen. Die Erfahrung wirkt stärker als die Wahl der Technik.
- **Schwach bleiben Umklammerung von hinten und Boden** (rund 50 % mit zwei Techniken). Hier müsste ein Kurs am meisten üben.
- **Mit allen Techniken lernt der Agent schlechter.** Bei 53 Techniken muss er viel mehr ausprobieren und findet in gleich vielen Episoden eine schwächere Strategie, am Boden nur 31 % statt 51 %.

Ältere Stände: Bis zum 10.12. lag für «Experte» der Ellbogen vorne. Das war eine Folge der Rundungsabweichung zwischen
Python und C# (siehe «Werkzeuge» und Lessons learned): Python liess schnelle Techniken wie den Ellbogen eine Entscheidung
zu früh wirken. Im alten Modell vom November hiess der Kurs Kniestoss, Brücke/Rolle, Tritt Leiste (`analysis/kursplan/`).

### Passende Kampfstile pro Berufsgruppe

Gewichtet nach den Notlagen jeder Berufsgruppe (Q-Learning mit UCB, Erfahrung «Experte») liegen **Krav Maga (99 %) und
Ju-Jutsu (97 bis 99 %)** für alle vier Berufsgruppen vorne, dicht gefolgt von Wing Tsun, MMA und Muay Thai (92 bis 96 %).
Diese Stile haben Techniken für alle Notlagen, auch am Boden. Untrainiert kommt der Agent auf 10 bis 20 %. Einen
bestimmten Stil empfehlen wir dem Kunden trotzdem nicht: Die Spitze hängt an der Wirkung von Treffern an Augen, Leiste
und Kehlkopf (siehe Grenzen), und für einen Kurstag zählt der Kursplan oben, nicht ein ganzes Kampfsystem.

### Vergleich aller Verfahren mit demselben Modell

Alle Verfahren im Test mit dem kalibrierten Modell (offener Raum), 15 Stile, 5'000 Trainings-Episoden pro Stil, 150
Test-Episoden pro Notlage, Fluchtquote in % (`bash tools/python_vergleich.sh`; Tabelle und Grafik in
`docs/vergleich_verfahren/`):

| Stil | Zufall | Monte Carlo | Q-Learning ε-greedy | Q-Learning Softmax | Q-Learning UCB | PPO Unity (Lauf 1, Training) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Krav Maga | 77 | 100 | 99 | 99 | 99 | 99 |
| Alle Techniken | 24 | 99 | 99 | 28 | 98 | 100 |
| Ju-Jutsu | 40 | 96 | 99 | 9 | 97 | 100 |
| Wing Tsun | 79 | 98 | 98 | 94 | 96 | 100 |
| MMA | 16 | 95 | 97 | 57 | 95 | 98 |
| Muay Thai | 44 | 87 | 81 | 87 | 91 | 89 |
| Kickboxen | 40 | 78 | 79 | 74 | 80 | 78 |
| Karate | 46 | 77 | 84 | 64 | 76 | 84 |
| Taekwondo | 41 | 75 | 78 | 74 | 74 | 75 |
| Judo | 4 | 38 | 54 | 25 | 73 | 84 |
| Boxen | 25 | 77 | 79 | 60 | 72 | 79 |
| Ringen | 1 | 55 | 62 | 31 | 64 | 73 |
| BJJ | 1 | 51 | 42 | 8 | 58 | 71 |
| Aikido | 1 | 23 | 50 | 28 | 50 | 49 |
| Untrainiert | 1 | 5 | 5 | 8 | 10 | 11 |
| **Mittel** | **29** | **70** | **74** | **50** | **76** | **79** |

![Vergleich der Verfahren](vergleich_verfahren/vergleich_kalibriert.png)

Alle lernenden Verfahren liegen weit über Zufall (29 %). **Q-Learning mit UCB ist das beste Tabellenverfahren (76 %)**,
knapp vor ε-greedy (74 %) und Monte Carlo (70 %). Monte Carlo braucht bei Stilen mit vielen Techniken mehr Episoden
(Aikido 23 % gegen 50 %), weil es erst am Episodenende lernt. **Softmax fällt weit zurück (50 %)**, vor allem bei Stilen
mit vielen Techniken (Ju-Jutsu 9 %, alle Techniken 28 %): Es probiert vor allem, was schon gut bewertet ist, und legt sich
bei vielen Aktionen auf frühe, zufällig gute Schätzungen fest. UCB dagegen probiert jede erlaubte Technik in jeder Lage
mindestens einmal und übersieht so auch seltene, aber rettende Techniken. PPO in Unity erreicht 79 %, sieht die volle
Lage statt 648 Stufen und trainiert 6 Mio. Schritte; der Wert stammt aus dem Training, nicht aus demselben Test. Die
Reihenfolge der Stile ist bei allen Verfahren fast gleich.

DQN, A2C und PPO in Python laufen mit demselben Skript (`bash tools/python_vergleich.sh`, je 100'000 Entscheidungen pro
Stil). Mit dem korrigierten Code sind sie noch nachzurechnen: Auf einem Rechner mit 2 Kernen dauert das viele Stunden, auf
einem Mac mit Apple Silicon rund 45 Minuten. Im älteren Modell vom November (28 Techniken) lagen DQN (70 %) und PPO (74 %) leicht vor Q-Learning mit ε-greedy (66 %).

**Streuung zwischen Trainingsläufen** (Q-Learning mit UCB, 5 Trainingsläufe pro Stil, `python/streuung_verfahren.py`,
volle Tabelle in `docs/vergleich_verfahren/streuung_ucb.md`):

| Stil | Mittel | ± Std. | kleinster bis grösster Lauf |
| --- | ---: | ---: | ---: |
| Krav Maga | 99 % | ±0 | 99–100 % |
| Wing Tsun | 99 % | ±2 | 96–100 % |
| Ju-Jutsu | 97 % | ±1 | 96–98 % |
| Muay Thai | 91 % | ±1 | 90–92 % |
| Boxen | 76 % | ±2 | 72–78 % |
| Karate | 75 % | ±3 | 69–77 % |
| Judo | 71 % | ±4 | 66–75 % |
| Ringen | 58 % | ±9 | 47–67 % |
| BJJ | 57 % | ±10 | 39–66 % |
| Aikido | 49 % | ±7 | 40–56 % |
| **Mittel aller 15 Stile** | **75 %** | **±1** | |

Die Spitze ist stabil: Krav Maga, Wing Tsun und Ju-Jutsu liegen in jedem Lauf über 95 %. Stile mit Würfen und Bodenkampf
streuen stark (BJJ 39 bis 66 %): Sie haben viele Techniken, die nur in einzelnen Lagen helfen, und je nach Lauf findet
Q-Learning sie oder nicht. Das Mittel über alle Stile schwankt nur um ±1 Punkt; Unterschiede zwischen Verfahren von
wenigen Punkten im Mittel sind deshalb belastbar, Unterschiede bei einzelnen Stilen unter etwa 10 Punkten nicht.

### Monte Carlo gegen Q-Learning nach Grösse des Angreifers

6 Stile, je 5'000 Episoden, 2 Trainingsläufe, 150 Test-Episoden pro Notlage (`python montecarlo.py --vergleich
--calibrated`, Tabellen und Grafiken in `docs/montecarlo/`):

| Grösse des Angreifers | Zufall | Q-Learning (TD) | Monte Carlo |
| --- | ---: | ---: | ---: |
| 1.0x (gleich schwer) | 66 % | 94 % | 95 % |
| 1.5x | 47 % | 89 % | 88 % |
| 1.8x | 42 % | 85 % | 86 % |

| Stil | Verlust 1.0x → 1.8x, Q-Learning | Verlust 1.0x → 1.8x, Monte Carlo |
| --- | ---: | ---: |
| Karate | 31 Punkte | 21 Punkte |
| Boxen | 23 | 28 |
| Muay Thai | 5 | 7 |
| Ju-Jutsu, Krav Maga, Wing Tsun | 0 | 0 |

Zwei Befunde: (1) Im Mittel lernen beide Verfahren gleich gut (Unterschied höchstens 2 Punkte). Monte Carlo ist oft
stabiler zwischen Trainingsläufen (Boxen bei 1.8x: ±2 statt ±12 Punkte). Das wirkt zunächst gegen das Lehrbuch, wonach
Monte Carlo wegen der ganzen Returns eine hohe Varianz hat; die Varianz betrifft aber das einzelne Update. Weil Monte Carlo
mittelt und nicht von eigenen, anfangs falschen Schätzungen ausgeht, landet es in unserem Problem mit spärlicher
End-Belohnung verlässlicher am selben Ergebnis. (2) Beide Verfahren zeigen dieselbe Kernaussage: **Boxen und Karate
brechen gegen grössere Angreifer ein, Ju-Jutsu, Krav Maga und Wing Tsun gar nicht.** Die Aussage hängt also nicht am
Lernverfahren.

### Abschlusstraining in Unity (PPO, 6 Mio. Schritte)

Zum Schluss haben wir PPO in Unity zweimal bis zum Ende trainiert, je 6 Mio. Schritte in 16 Arenen (etwa 75 Minuten pro
Lauf auf einem MacBook). Beide Läufe nutzen das kalibrierte Modell in der offenen Arena; Lauf 2 hat zusätzlich die
Erweiterungen «Realismus 2» (unten).

| | Lauf 1 `offen_v1` | Lauf 2 `realistisch_v1` |
| --- | --- | --- |
| Erfahrung der kleineren Person | immer Experte | pro Kampf zufällig Kurs, Fortgeschritten oder Experte |
| Schrecksekunde, harter Boden, gestreute Annahmen | nein | ja |
| Fluchtquote im Training am Anfang (erste 5 %) | 38 % | 26 % |
| **Fluchtquote im Training am Ende (letzte 10 %)** | **80 %** | **64 %** |
| Modell | `models/offen_v1.onnx` | `models/realistisch_v1.onnx` |

![Lernkurven der beiden Unity-Läufe](training/vergleich.png)

**Fluchtquote am Ende des Trainings pro Kampfstil** (Mittel der letzten 10 % der Schritte; der Agent erkundet dabei noch
etwas, die Werte sind also eher vorsichtig):

| Kampfstil | Lauf 1 (offen) | Lauf 2 (realistisch) | Differenz |
| --- | ---: | ---: | ---: |
| Krav Maga | 99 % | 94 % | −5 |
| Wing Tsun | 100 % | 92 % | −8 |
| Ju-Jutsu | 100 % | 90 % | −10 |
| Alle Techniken | 100 % | 93 % | −7 |
| MMA | 98 % | 85 % | −13 |
| Muay Thai | 89 % | 70 % | −19 |
| Kickboxen | 78 % | 69 % | −9 |
| Karate | 84 % | 63 % | −21 |
| Taekwondo | 75 % | 55 % | −20 |
| Boxen | 79 % | 51 % | −28 |
| BJJ | 71 % | 51 % | −20 |
| Ringen | 73 % | 49 % | −24 |
| Judo | 84 % | 49 % | −35 |
| Aikido | 49 % | 42 % | −7 |
| Untrainiert | 11 % | 8 % | −3 |

**Pro Notlage:** Am besten gelingt die Flucht, wenn nur das Handgelenk gepackt ist (90 % → 78 %), am schlechtesten am
Boden unter dem Angreifer (59 % → 43 %).

- **Mehr Realismus kostet 16 Prozentpunkte** im Mittel, aber nicht bei allen gleich. Stile mit einfachen, schnellen Techniken (Krav Maga, Wing Tsun, Ju-Jutsu) verlieren 5 bis 10 Punkte und bleiben über 90 %. Wurf- und Ringerstile (Judo −35, Ringen −24) und Boxen (−28) verlieren am meisten: Ihre Techniken sind komplex und führen oft zu Boden.
- **Die Spitze ist in Python und Unity dieselbe.** Monte Carlo, Q-Learning und PPO setzen dieselben Stile nach vorne. Die Aussage hängt nicht am Lernverfahren.
- **Einschränkung:** Die Unity-Zahlen stammen aus dem Training (mit Exploration, Stil und Grösse zufällig gemischt), die Python-Zahlen aus einem getrennten Test mit festen Zufallszahlen. Sie sind deshalb nur in der Tendenz vergleichbar.

### Realismus 2: Schrecksekunde, harter Boden, gestreute Annahmen

Nach der Frage «Wie wird das Training realistischer?» haben wir vier Erweiterungen eingebaut, in C# und Python gleich
(`docs/MODELL.md`, Abschnitt 3e). Alle sind Schalter; ausgeschaltet rechnet die Simulation wie vorher.

| Erweiterung | Was sie tut | Grundlage |
| --- | --- | --- |
| **Erfahrung gemischt** | Jede Episode zieht zufällig Kurs, Fortgeschritten oder Experte. Der Agent sieht die Stufe nicht und muss eine Strategie finden, die für alle trägt. | Zielgruppe des Kunden hat meist einen Kurstag |
| **Schrecksekunde** | Am Anfang erstarrt die kleinere Person zufällig bis 1.5 s (Kurs), 1.0 s (Fortgeschritten), 0.5 s (Experte). Unter Stress dauern Techniken 7.5 bis 15 % länger. | Erstarren unter Bedrohung ist gut belegt; die Dauer ist eine Annahme |
| **Harter Boden** | In der Hälfte der Kämpfe verletzt ein Takedown zusätzlich, Schläge am Boden wirken 20 % stärker. | Richtung klar, Grösse Annahme |
| **Streuung unsicherer Annahmen** | Pro Episode werden Stresswirkung, Trefferquote und Takedowns des Angreifers um ±30 % gestreut; Treffer an Augen, Leiste und Kehlkopf wirken unterschiedlich stark. So kann sich der Agent nicht auf eine einzelne, vielleicht falsche Annahme verlassen. | Methode: Domain Randomization |

**Wirkung** (Q-Learning mit UCB, 6 Stile, kalibriert, ein Trainingslauf; `python/realismus2_vergleich.py`):

| Stil | Experte: bisher | Experte: realistisch | Kurs: bisher | Kurs: realistisch |
| --- | ---: | ---: | ---: | ---: |
| Untrainiert | 11 % | 3 % | 12 % | 4 % |
| Boxen | 76 % | 74 % | 36 % | 17 % |
| Karate | 80 % | 73 % | 40 % | 42 % |
| Judo | 72 % | 58 % | 6 % | 8 % |
| Krav Maga | 99 % | 99 % | 95 % | 72 % |
| Wing Tsun | 97 % | 95 % | 88 % | 74 % |
| **Mittel** | **72 %** | **67 %** | **46 %** | **36 %** |

Das Modell wird strenger, vor allem nach einem Kurs (Mittel 46 → 36 %); beim Experten ändert sich wenig (72 → 67 %).
Krav Maga und Wing Tsun verlieren nach einem Kurs am meisten (95 → 72 % bzw. 88 → 74 %): Sobald die Wirkung von Treffern
an Augen, Leiste und Kehlkopf nicht mehr sicher ist, schrumpft ihr Vorsprung. Das bestätigt, dass die Spitzenplätze an
dieser Annahme hängen, und genau die muss der Expertencheck klären. Ein Trainingslauf pro Zelle: Unterschiede unter etwa
10 Prozentpunkten sind nicht sicher.


## Ethik und Verantwortung

Unser System soll Menschen schützen, nicht Gewalt optimieren. Diese Haltung ist an fünf Stellen im System selbst
eingebaut, nicht nur im Text beschrieben.

1. **Flucht statt Sieg:** Der Agent wird für Entkommen belohnt, nicht dafür, den Angreifer zu verletzen. Kampfunfähigkeit gibt nur einen kleinen Bonus (+0.3), die Flucht +1.0.
2. **Verhältnismässigkeit:** Der Kursplaner schliesst Augen stechen, Beissen und Kopfstoss immer aus. Für unsere Empfehlung schliessen wir zusätzlich den Stoss gegen den Kehlkopf aus, der lebensgefährlich sein kann (`--ohne ThroatStrike`), und den Schlag ins Gesicht, dessen Wirkung im Modell zu optimistisch ist. Sie können bleibende Verletzungen verursachen, und ein Arbeitgeber kann sie seinem Personal nicht beibringen. Notwehr muss verhältnismässig sein.
3. **Deeskalation zuerst:** Der Kursplan ergänzt bestehende Deeskalationskurse für den Notfall. Er ersetzt sie nicht.
4. **Mensch entscheidet:** Ein Selbstschutz-Trainer prüft jeden Kursplan, bevor er unterrichtet wird. Das System gibt eine begründete Empfehlung, keine Anweisung.
5. **Keine falsche Sicherheit:** Die Zahlen gelten für ein Modell. Wer «99 % Flucht» liest, darf das nicht als Garantie verstehen. Deshalb stehen die Grenzen bei den Ergebnissen.

**Missbrauchsrisiko:** Das System lernt nur, sich aus Griffen zu befreien und wegzukommen. Es bewertet keine Angriffe und
gibt keine Anleitung, jemanden zu verletzen. Die Techniken sind abstrakt modelliert (Treffer ja/nein, Wirkung als Zahl).

**Fairness:** Wir modellieren bewusst die körperlich unterlegene Person, weil sie am meisten gefährdet ist. Die Simulation
legt **kein Geschlecht** fest: eine kleinere, schwächere Person gegen eine grössere, kräftigere. Studien, die Frauen und
Männer vergleichen, nutzen wir nur als Datenquelle für typische Grössen- und Kraftunterschiede (`docs/KALIBRIERUNG.md`).

## Grenzen und Ausblick

Die wichtigste Grenze: Alle Ergebnisse gelten für unser Simulationsmodell, nicht für echte Kämpfe. Ein Pilotkurs mit
echten Teilnehmenden müsste zeigen, ob der Kursplan wirkt.

- **Modellannahmen bestimmen das Ergebnis.** Wie stark eine Technik wirkt, haben wir festgelegt oder aus Daten abgeleitet. Die Spitzenplätze von Krav Maga und Wing Tsun hängen an einer Annahme: wie stark Treffer an Augen, Leiste und Kehlkopf wirken (`docs/EMPFINDLICHE_ZIELE.md`). Bei halber Wirkung bleiben die beiden vorne, bei einem Viertel liegt Karate vorne. Genau diese Frage stellen wir im Expertencheck.
- **Der Agent nutzt Schwächen des Modells aus.** Ein früher Agent schlug den Angreifer endlos, statt zu fliehen; mit dem Schlag ins Gesicht wählte der Kursplaner diese eine Technik überall, weil sie im Modell nicht von der Grösse abhing (siehe Lessons learned).
- **Geschätzt bleiben:** Stress, Erfahrung, Verletzungen, Angreifer-Typen, Schrecksekunde, harter Boden (`docs/MODELL.md`). Die Richtung stützen Studien, die genauen Grössen sind Annahmen und werden in der Sensitivitätsanalyse variiert.
- **Einzelne Trainingsläufe streuen.** Die Spitze der Rangliste ist über 5 Trainingsläufe stabil (±0 bis 2 Punkte), Stile mit Würfen und Bodenkampf streuen um bis zu ±10 Punkte (BJJ 39 bis 66 %). Der Kursplaner prüft jeden Kurs darum mit 3 neuen Trainingsläufen nach; Kurse, die weniger als etwa 5 Punkte auseinanderliegen, sind nicht sicher verschieden.
- **Was fehlt:** Waffen, mehrere Angreifer, Hilfe von aussen. Jede Episode beginnt schon im Griff oder unter Schlägen; die Phase davor (Gefahr erkennen, früh weggehen), die laut Forschung am meisten schützt, ist nicht modelliert.
- **Vorfallzahlen sind Annahmen:** Die Anteile der Notlagen pro Berufsgruppe haben wir geschätzt. Beim echten Kunden kommen sie aus seiner Vorfallstatistik.

**Ausblick:**

- **Expertencheck durchführen** (`docs/EXPERTENCHECK.md`): Die Antworten fliessen direkt in die Annahmen (Komplexität, Stärken, Kraftabhängigkeit), danach werden Rangliste und Kursplan neu gerechnet.
- **Pilotkurs** mit einem Kunden und Vorher-nachher-Messung (Sicherheitsgefühl, Vorfälle mit Verletzung, Ausfalltage).
- **Echte Trefferquoten pro Stil** aus Wettkampfvideos (Ivans Strichliste, `tools/kalibrierung/wettkampf_statistik.py`). Einschränkung: Augen, Leiste und Kehlkopf sind im Wettkampf verboten.
- **Annäherung vor dem Kontakt modellieren:** eine Notlage, die auf Abstand beginnt, damit Erkennen und frühe Flucht zählen.
- **Lernaufwand pro Technik** berücksichtigen: Ein Kniestoss ist schneller gelernt als ein Hüftwurf.
- **Echte Körperphysik, bewusst nicht jetzt:** Ein physikalischer Kampf (Ragdolls, Muskel-Skelett-Modelle) braucht für jede Technik einen eigenen, selbst gelernten Bewegungs-Controller, Training würde von Minuten auf Tage wachsen, und für die Physik-Parameter gibt es noch weniger Daten als für unsere Kennzahlen. Für die Frage «welche Techniken soll ein Kurs lehren» reicht die abstrakte Ebene, solange ihre Annahmen geprüft sind.

## Lessons learned

| # | Was passiert ist | Was wir daraus gelernt haben |
| --- | --- | --- |
| 1 | **Reward Hacking:** Ein früher Agent lernte, den Angreifer endlos zu schlagen statt zu fliehen. Lange Techniken wurden kaum bestraft, weil Diskont und Zeitstrafe pro Entscheidung statt pro Zeit galten. | Der Agent optimiert genau den Reward, nicht unser Ziel. Diskont und Strafe hängen jetzt an der Simulationszeit. Jede Reward-Änderung prüfen wir am Verhalten, nicht nur an der Kurve. |
| 2 | **Der Agent findet die stärkste Annahme sofort:** Mit dem Schlag ins Gesicht wählte der Kursplaner diese eine Technik für alle Berufsgruppen (99 %), weil sie im Modell nicht von der Grösse abhing. | Ein RL-Ergebnis zeigt zuerst, wo das Modell zu optimistisch ist. Darum Sensitivitätsanalysen und gestreute Annahmen (Realismus 2). |
| 3 | **DQN versagte zuerst (5 %, schlechter als Zufall).** Ohne Maske überschätzte es den Wert unerlaubter Aktionen. | Bekannte Schwächen aus dem Unterricht (Überschätzung bei DQN) treten wirklich auf. Maske in der Beobachtung und Double DQN haben es gelöst. |
| 4 | **Viele Techniken lernen nicht automatisch besser.** Softmax kam im Mittel nur auf 50 %, bei Ju-Jutsu (viele Techniken) auf 9 %, UCB auf 76 % bzw. 97 %. Monte Carlo brauchte bei vielen Aktionen mehr Episoden. | Die Wahl der Exploration hängt vom Aktionsraum ab. UCB probiert jede erlaubte Technik mindestens einmal. |
| 5 | **Die Auswahl überschätzt sich selbst.** Der Kursplaner wählt aus rund 50 Kandidaten den besten und erwischt dabei auch Zufallstreffer. | Jedes Ergebnis mit neuen Zufallszahlen nachprüfen. Unterschiede unter etwa 10 Prozentpunkten zwischen Kursen sind nicht sicher. |
| 6 | **Einzelne Trainingsläufe streuen stark.** Derselbe Stil kommt je nach Trainingslauf auf 39 oder 66 % (BJJ); ein einzelner C#-Lauf ergab für Ju-Jutsu sogar weniger als Zufall. | Über mehrere Seeds mitteln und die Streuung angeben. Eine Zahl ohne Streuung ist keine Aussage. |
| 7 | **Zwei Versionen der Simulation liefen auseinander.** Python bewertete schnelle Schläge um bis zu 40 Punkte besser als Unity, obwohl Daten und Regeln Zeile für Zeile gleich übersetzt waren. Die Ursache war die Rundung: In C# (`float`) verpasst eine Technik von 0.3 s eine ganze Entscheidung, in Python (`double`) nicht. Gefunden haben wir es erst, als wir dieselbe Episode mit demselben Zufallsgenerator in beiden Sprachen Schritt für Schritt verglichen. | Statistische Vergleiche zeigen nur, *dass* etwas abweicht. Die Ursache findet ein Vergleich Schritt für Schritt mit gleichen Zufallszahlen. Kleine technische Details (Rundung, Zeittakt) können ein RL-Ergebnis stark verändern, weil der Agent jeden Vorteil ausnutzt. |
| 8 | **Ergebnisse wurden nicht mehr nachrechenbar.** Nach Änderungen am Modell ergaben dieselben Befehle andere Zahlen als ältere Tabellen. | Jede Tabelle braucht Befehl, Code-Stand und Paketversionen. Am Schluss haben wir alle Python-Tabellen mit einem Code-Stand neu gerechnet (`docs/REPRODUZIERBARKEIT.md`). |
| 9 | **Werkzeug-Versionen kosten Zeit.** ML-Agents stürzte mit PyTorch 2.9 beim ersten Speichern ab, auf dem Mac brauchte es alte grpcio- und setuptools-Versionen. | Versionen früh festschreiben und in einem Skript einrichten (`tools/abschlusstraining.sh`, `python/requirements-lock.txt`). |
| 10 | **Die Zielgruppe verändert die Antwort.** Nach einem Kurstag bringt der Ellbogen nur gut die Hälfte (52 bis 56 %), einfache Techniken wie der Kniestoss dagegen 81 bis 90 %. Die Erfahrung wirkt stärker als die Wahl des Kampfstils. | Die Simulation muss zur Frage des Kunden passen. Für Personal mit einem Kurstag zählt die Rechnung mit «Kurs», nicht die mit «Experte». |
| 11 | **Viel Aufwand floss in die Darstellung** (Motion Capture, MakeHuman-Figuren, Treffer-Physik). Sie macht die Demo anschaulich, ändert aber kein Ergebnis. | Früher festlegen, was die Frage beantwortet und was nur zeigt. Die Kernarbeit liegt im Modell, im Reward und in der Auswertung. |

## Präsentation (ca. 10 Minuten, Video)

Die Präsentation wird als Video aufgezeichnet (Teams-Call, geteilter Bildschirm, Gesichter rechts im Bild). Aufbau nach
den Vorgaben des Dozenten, erzählt als Geschichte eines Kunden: «Ein Spital fragt, was es seinem Pflegepersonal an einem
Kurstag beibringen soll.»

| Teil | Zeit | Inhalt | Material |
| --- | --- | --- | --- |
| 1. Probleme / Pain | 1.5 Min. | Pflegepersonal, ÖV, Detailhandel und Security erleben Aggression; für Selbstschutz gibt es wenige Stunden Kurszeit; die Technikwahl folgt heute dem Bauchgefühl. | Business Case |
| 2. Entscheidungsbaum | 1.5 Min. | Vom Pain über sechs Fragen zu RL, Simulation, modellfreien Verfahren und zum Kursplaner. | `docs/entscheidungsbaum.png` |
| 3. Was haben wir gemacht | 2.5 Min. | Das Problem als MDP; Simulation mit echten Daten; Q-Learning, Monte Carlo, DQN, A2C, PPO. Kurzes Video: untrainierter gegen trainierten Agenten in Unity. | MDP-Tabelle, Unity-Aufnahme |
| 4. Was haben wir herausgefunden | 2.5 Min. | Kursplan für Personal nach einem Kurstag; Erfahrung wirkt stärker als der Stil; Vergleich der Verfahren. | Kursplan-Tabelle, `docs/vergleich_verfahren/vergleich_kalibriert.png` |
| 5. Lessons learned | 1.5 Min. | Reward Hacking, Python ≠ Unity (Rundung), Auswahl überschätzt sich, Streuung. | Tabelle «Lessons learned» |
| Abschluss | 0.5 Min. | Grenzen und Ethik: Modell statt Realität, verhältnismässige Techniken, Trainer entscheidet, Pilotkurs als nächster Schritt. | |

## Reproduzierbarkeit

Alle Zufallsstarts sind fest (Seeds in den Skripten). Mit demselben Code-Stand und denselben Paketversionen ergeben die
Befehle in Python exakt dieselben Zahlen. Die vollständige Liste (Versionen, Befehl, Seeds, Dauer und Ablage für jedes
Ergebnis) steht in **`docs/REPRODUZIERBARKEIT.md`**. Die wichtigsten Befehle:

| Ergebnis | Befehl (im Ordner `RLFighting`) | Dauer |
| --- | --- | --- |
| Python-Umgebung | `cd python && python3.10 -m venv .venv && source .venv/bin/activate && pip install -r requirements-lock.txt` | 2 Min. |
| Vergleich aller Verfahren | `bash tools/python_vergleich.sh` | 40 Min. (Tabellenverfahren); DQN, A2C, PPO zusätzlich ca. 45 Min. auf einem Mac |
| Kursplan (Nachprüfung) | `cd python && python kursplan_nachpruefung.py --erfahrung Kurs --ohne FaceStrike,ThroatStrike --kurs KneeGroin,BridgeRoll` | 3 Min. |
| Streuung über 5 Trainingsläufe | `cd python && python streuung_verfahren.py` | 60 Min. |
| Abgleich Python ↔ C# | `cd python && python abgleich_csharp.py && python abgleich_spur.py` | 1 Min. |
| PPO-Endmodell in Unity | `bash tools/abschlusstraining.sh`, dann in Unity Play | 75 Min. |

**Nicht exakt reproduzierbar** ist nur das PPO-Training in Unity (16 Arenen parallel, Unitys Zufall). Die trainierten
Modelle liegen deshalb in `models/` (`offen_v1.onnx`, `realistisch_v1.onnx`).

## Projektprotokoll

| Datum | Was wir gemacht haben | Warum |
| --- | --- | --- |
| 28.10. | Grundgerüst in Unity ML-Agents: Kampfmodell in C#, Agent mit Action Masking, 15 Kampfstile, sechs Notlagen, Figuren und Live-Statistik | Idee: Wie befreit sich eine kleinere Person aus Notlagen? Unity für Training mit PPO und eine anschauliche Demo |
| 11.11. | Q-Learning ohne Unity für alle 15 Stile (3 Seeds), Lernkurve, Rangliste, Sensitivität | Bezug zum Unterricht (FrozenLake, Woche 6/7); Reward Hacking entdeckt und behoben |
| 26.–27.11. | Kursplaner pro Berufsgruppe; Kalibrierung mit Kraftstudien, UFC-Statistik und Motion Capture; Python-Version mit Gymnasium und Stable-Baselines3 | Business Case für Arbeitgeber; realistischere Umgebung; Werkzeuge wie in der Coding-Session (Woche 10) |
| 3.–4.12. | Katalog mit 58 echten Techniken, Stärken pro Stil, Realismus (Stress, Erfahrung, Angreifer-Typen, Verletzungen), Validierung gegen eine Opferbefragung, Fragebogen für den Expertencheck | Die Ergebnisse hingen zu stark an groben Annahmen |
| 7.12. | Offener Raum statt engem Gang; Abschlusstraining PPO in Unity (2 Läufe à 6 Mio. Schritte); Monte Carlo und A2C selbst geschrieben; Realismus 2 | Endmodell für die Demo; alle Verfahren aus dem Unterricht vergleichen |
| 10.–11.12. | Vergleich aller Verfahren; Entscheidungsbaum; Lessons learned; feste Paketversionen; Ursache der Abweichung Python ↔ Unity gefunden und behoben (Rundung); alle Python-Tabellen mit einem Code-Stand neu gerechnet, mit Streuung über 5 Trainingsläufe | Vorgaben für Präsentation und Bericht; eine einzige, nachrechenbare Grundlage für alle Zahlen |

## Anhang: Dateien

| Datei | Zweck |
| --- | --- |
| `Assets/SelfDefenseRL/Scripts/CombatSimulation.cs` | Kampfsimulation (Umgebung) in C# |
| `Assets/SelfDefenseRL/Scripts/DefenderAgent.cs` | PPO-Agent in Unity: Beobachtungen, Action Masking, Rewards |
| `Assets/SelfDefenseRL/Scripts/TechniqueLibrary.cs` | 58 Techniken plus «nichts tun» (ursprünglicher Katalog: 27) und die Stil-Tabelle (15 Stile) |
| `config/*.yaml`, `models/` | PPO-Hyperparameter und die zwei trainierten Unity-Modelle |
| `python/selfdefense/` | dieselbe Simulation als Gymnasium-Umgebung |
| `python/qlearning.py`, `montecarlo.py`, `train.py`, `a2c.py` | Q-Learning, Monte Carlo, DQN und PPO, A2C |
| `python/kursplaner.py`, `kursplan_nachpruefung.py` | Kursplaner pro Berufsgruppe und Nachprüfung fester Kurse |
| `python/vergleich.py`, `streuung_verfahren.py` | Vergleich aller Verfahren, Streuung über Trainingsläufe |
| `python/abgleich_csharp.py`, `abgleich_spur.py`, `abgleich_rangliste.py`, `tools/Spur.cs` | Abgleich Python ↔ C# |
| `tools/python_vergleich.sh`, `tools/abschlusstraining.sh` | Vergleich aller Verfahren bzw. Unity-Training in einem Befehl |
| `tools/QLearningEinfach.cs`, `tools/Kursplaner.cs` | einfache C#-Versionen (Q-Learning zum Erklären, Kursplaner des alten Modells) |
| `tools/zeichne_entscheidungsbaum.py` | Entscheidungsbaum als Grafik |
| `docs/MODELL.md`, `docs/KALIBRIERUNG.md`, `docs/VALIDIERUNG.md` | Modellannahmen, Datenquellen, Prüfung gegen echte Fälle |
| `docs/REPRODUZIERBARKEIT.md` | Versionen, Seeds und Befehl für jedes Ergebnis |
| `docs/ERGEBNISSE_DEZEMBER.md`, `analysis/` | ältere Zwischenstände (Code-Stand dort angegeben) |

## Quellen und Daten

Alle Daten und Studien, auf die sich die Simulation stützt. Wo sie im Modell wirken, steht in `docs/MODELL.md` und
`docs/KALIBRIERUNG.md`.

### Eingebaute Datensätze

| Datensatz | Wofür im Modell | Zugang / Lizenz |
|---|---|---|
| UFC-Statistik 2001–2026, 8 722 Kämpfe (ufcstats.com, gesammelt von Greco1899/scrape_ufc_stats) | Trefferquoten von Schlägen, Tritten, Takedowns (kalibrierter Modus) | öffentlich, github.com/Greco1899/scrape_ufc_stats |
| CMU Graphics Lab Motion Capture Database | Dauer der Techniken, echte Bewegungen in der Demo | frei nutzbar, mocap.cs.cmu.edu |
| Kyokushin-Karate Motion Capture (Szczęsna et al. 2021) | Karate-Bewegungen und -Dauer | CC0, doi.org/10.6084/m9.figshare.12925757 |
| Mikrozensus 2025 (Destatis) | typische Körpergrösse und Gewicht | öffentlich |
| MakeHuman | realistische 3D-Figuren in der Demo | CC0 |

### Kraft und Körperbau
- Miller, A. E., MacDougall, J. D., Tarnopolsky, M. A. & Sale, D. G. (1993). Gender differences in strength and muscle fiber characteristics. *European Journal of Applied Physiology* 66, 254–262.
- Jaric, S. (2002). Muscle strength testing: use of normalisation for body size. *Sports Medicine* 32, 615–631.
- Brzycki, M. Zusammenfassung zu Kraftunterschieden zwischen Frauen und Männern (u. a. Laubach 1976, Bishop 1983), brzycki.scholar.princeton.edu/document/495.

### Schlag- und Trittkraft
- Beranek, V., Stastny, P., Novacek, V., Votapek, P. & Formanek, J. (2020). Upper Limb Strikes Reactive Forces in Mix Martial Art Athletes during Ground and Pound Tactics. *IJERPH* 17(21), 7782.
- Corcoran, D., Climstein, M., Whitting, J. & Del Vecchio, L. (2024). Impact Force and Velocities for Kicking Strikes in Combat Sports: A Literature Review. *Sports* 12(3), 74.
- Buśko, K. & Nikolaidis, P. T. (2018). Biomechanical characteristics of Taekwondo athletes: kicks and punches vs. laboratory tests. *Biomedical Human Kinetics* 10, 81–88.
- Fife, G. P., O'Sullivan, D. & Pieter, W. (2013). Biomechanics of head injury in Olympic taekwondo and boxing. *Biology of Sport* 30(4), 263–268.
- Smith, M. S., Dyson, R. J., Hale, T. & Janaway, L. (2000). Development of a boxing dynamometer and its punch force discrimination efficacy. *Journal of Sports Sciences* 18(6), 445–450.
- Pinto, M., Crisóstomo, J., Silva, G. & Monteiro, L. (2025). The Influence of Anthropometric Characteristics on Punch Impact. *Sports* 13(1), 12.

### Stress und Leistung unter Angst
- Renden, P. G., Landman, A., Geerts, S. F., Jansen, S. E. M., Faber, G. S., Savelsbergh, G. J. P. & Oudejans, R. R. D. (2014). Effects of anxiety on the execution of police arrest and self-defense skills. *Anxiety, Stress & Coping* 27(1). doi:10.1080/10615806.2013.810213
- Renden, P. G., Landman, A., Savelsbergh, G. J. P. & Oudejans, R. R. D. (2015). Police arrest and self-defence skills: performance under anxiety of officers with and without additional experience in martial arts. *Ergonomics* 58(9). doi:10.1080/00140139.2015.1013578

### Kampfstile und Validierung
- Hackett, S. R. & Storey, J. D. (2016). Mixed Membership Martial Arts: Data-Driven Analysis of Winning Martial Arts Styles. MIT Sloan Sports Analytics Conference, Paper 1575. (Abgleich der Stil-Annahmen)
- Kleck, G. & Tark, J. (2004). The Impact of Victim Self-Protection on Rape Completion and Injury. National Institute of Justice, NCJ 211201. (Validierung: Gegenwehr gegen Nichtstun)
- Tark, J. & Kleck, G. (2014). Resisting Rape: The Effects of Victim Self-Protection on Rape Completion and Injury. *Violence Against Women* 20(3), 270–292.
- FightTracker: Real-time predictive analytics for Mixed Martial Arts bouts (2023). arXiv:2312.11067. (nutzt dieselben UFC-Daten)

### Methoden und Software
- Kursunterlagen Reinforcement Learning (CAS, Wochen 1–11): Q-Learning, ε-greedy, Softmax, UCB, PPO, modellbasiertes RL.
- Sutton, R. S. & Barto, A. G. (2018). *Reinforcement Learning: An Introduction* (2. Aufl.). MIT Press.
- Schulman, J., Wolski, F., Dhariwal, P., Radford, A. & Klimov, O. (2017). Proximal Policy Optimization Algorithms. arXiv:1707.06347.
- Juliani, A. et al. (2018). Unity: A General Platform for Intelligent Agents. arXiv:1809.02627. (Unity ML-Agents)
- Unity 6 (6000.6.7f1), ML-Agents 4.0.0 / mlagents 1.1.0, Python 3.10.


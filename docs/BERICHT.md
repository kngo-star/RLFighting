# RLFighting – Projektbericht

Datengestützte Selbstschutz-Trainings für Berufsgruppen mit Aggressionsrisiko

Stand: 11. Dezember 2026 (Monte Carlo, A2C, Begründung der Verfahren, Abschlusstraining in Unity mit zwei Läufen, Realismus 2, Vergleich aller Verfahren), Ergebnisse in Python am 4. Dezember 2026 mit dem Modell vom Dezember neu gerechnet (`docs/ERGEBNISSE_DEZEMBER.md`), Kursplan nach einem Kurstag am 11. Dezember mit dem aktuellen Code nachgeprüft (`docs/KURSPLAN_KURSTAG.md`) · Kopie des Online-Berichts: https://claude.ai/artifact/6KYNCDy6Zj8LvNM8nm3tvf
(Die Grafiken sind nur im Online-Bericht. Wer dort weiterschreibt, muss diese Datei neu exportieren.)

## Management Summary

Wir zeigen, wie ein Arbeitgeber mit Reinforcement Learning einen kurzen, gezielten Selbstschutz-Kurs für sein Personal planen kann. Ein RL-Agent lernt in einer Simulation, sich als körperlich unterlegene Person aus sechs typischen Notlagen zu befreien und zu fliehen. Unser *Kursplaner* nutzt den Agenten, um für eine Berufsgruppe die Techniken zu finden, die am meisten bringen.

Im Modell vom Dezember 2026 (59 Techniken, Stress, kampferfahrene Angreifer) heben zwei Techniken, Ellbogenschlag und Brücke/Rolle, die Fluchtquote für alle vier Berufsgruppen von 13 bis 23 % auf rund 87 %. Eine bis zwei weitere Techniken bringen 90 bis 93 %. Im alten, weniger strengen Modell waren es mit zwei Techniken 97 bis 98 %. Für Personal nach einem Kurstag wählt der Kursplaner einfachere Techniken (Kniestoss statt Ellbogen). Mit dem aktuellen Code nachgeprüft bringen Kniestoss und Brücke/Rolle allein 80 bis 89 % (untrainiert 14 bis 26 %), mehr als alle 53 erlaubten Techniken zusammen (73 bis 83 %). Diese Zahlen sind in Python gerechnet. Das Abschlusstraining in Unity (PPO, 6 Mio. Schritte) bestätigt die Rangfolge der Kampfstile: Krav Maga, Wing Tsun und Ju-Jutsu erreichen 99 bis 100 %; mit realistischeren Annahmen (Schrecksekunde, harter Boden, gemischte Erfahrung, gestreute Annahmen) sinkt die Fluchtquote im Mittel von 80 auf 64 %, diese drei Stile bleiben aber über 90 %. Wir lösen das Problem mit den Verfahren aus dem Unterricht: Monte Carlo und Q-Learning (mit ε-greedy, Softmax und UCB), DQN, A2C und REINFORCE mit Baseline sowie PPO in Unity. Warum wir welches Verfahren wofür nutzen und andere bewusst nicht, begründen wir im Abschnitt «Warum diese Verfahren». Die Ergebnisse gelten für ein Modell und müssten in einem Pilotkurs bestätigt werden.

## Business Case

Unser Kunde ist ein Arbeitgeber, dessen Personal im Alltag mit Aggression rechnen muss: Spitäler und Heime, Verkehrsbetriebe, Sicherheitsfirmen, Detailhandel. Diese Firmen schulen ihre Leute in Deeskalation und oft auch in Selbstschutz. Für den Selbstschutz gibt es meist nur wenige Stunden Kurszeit.

**Das Problem (Pain):** Welche Techniken in diese knappe Zeit gehören, entscheidet heute meist der Kursanbieter nach Erfahrung und eigenem Kampfstil. Ob die Auswahl zu den Notlagen passt, die beim Kunden wirklich vorkommen, prüft niemand systematisch.

**Unsere Lösung:** Ein RL-Agent lernt in einer Simulation, wie sich eine kleinere Person aus typischen Notlagen gegen einen grösseren Angreifer befreit. Der *Kursplaner* nutzt diesen Agenten, um für eine Berufsgruppe einen kurzen Kurs zusammenzustellen: die wenigen Techniken, mit denen der Agent in den Notlagen dieser Berufsgruppe am häufigsten entkommt.

**Mehrwert für den Kunden:**

- **Kürzere, gezieltere Kurse:** nur die Techniken, die für die eigenen Notlagen am meisten bringen.
- **Nachvollziehbare Entscheidung:** Die Auswahl ist begründet und messbar statt Bauchgefühl.
- **Weniger Verletzungen und Ausfalltage:** Das ist das Ziel des Kunden. Ob es erreicht wird, muss ein Pilotkurs zeigen (siehe Grenzen).
- **Anpassbar:** Neue Vorfallzahlen des Kunden ergeben ohne neue Programmierung einen neuen Kursplan.

**Ablauf beim Kunden:** Der Kunde liefert seine Vorfallstatistik, also wie oft welche Notlage vorkommt. Der Kursplaner trainiert den Agenten und liefert den Kursplan. Ein Selbstschutz-Trainer prüft ihn und baut ihn in den bestehenden Deeskalationskurs ein.

## Warum wir simulieren

**Es gibt keine Feldforschung, die Kampfsportarten in echten Notlagen vergleicht.** Niemand kann ethisch vertretbar Menschen
mit verschiedenen Kampfstilen in echte Übergriffe schicken und messen, wer entkommt. Es gibt zwar Studien zu Sportkämpfen
(z. B. eine Auswertung von über 250 000 MMA-Kämpfen, Hackett & Storey 2016), Messungen von Schlagkraft im Labor und Umfragen
zu Gegenwehr bei Übergriffen. Einen direkten Vergleich «welcher Stil hilft einer kleineren Person gegen einen grösseren Angreifer»
gibt es aber nicht.

**Darum simulieren wir das Ganze digital.** In der Simulation können wir jeden Stil, jede Notlage und jedes Grössenverhältnis
tausendfach durchspielen, unter gleichen Bedingungen und ohne dass jemand verletzt wird.

**Unser Anspruch: so realitätsgetreu wie möglich.** Dafür haben wir:
- **58 echte Techniken:** pro Stil die Kerntechniken, die dort wirklich unterrichtet werden (z. B. Haken und Leberhaken beim Boxen, Seoi-Nage und Uchi-Mata beim Judo, Ikkyo und Shiho-Nage beim Aikido).
- **Stärken und Verteidigung pro Stil:** Ein Boxer schlägt besser und wird seltener getroffen, ein Ringer wird seltener zu Boden gebracht.
- **Kraftunterschiede aus Studien:** Kraft, Körpergrösse und Gewicht stützen sich auf Studien, die Trefferquoten auf über 8 700 UFC-Kämpfe (`docs/KALIBRIERUNG.md`).
- **Echte Bewegungen aus Motion Capture:** CMU-Datenbank und Kyokushin-Karate.
- **Realistische 3D-Menschen in der Demo:** erstellt mit MakeHuman.
- **Schaden aus Kraftmessungen:** Wie stark ein Tritt im Vergleich zu einem Fauststoss wirkt, stammt aus Laborstudien (z. B. Seitwärtstritt 1.7-mal so viel Kraft wie die Gerade, Handballen 1.3-mal). Trainierte schlagen messbar härter als Anfänger.
- **Stress und Erfahrung:** Unter Angst gelingen komplexe Techniken schlechter (Studien mit Polizistinnen und Polizisten). Die kleinere Person kann einen Kurs besucht haben, fortgeschritten oder Expertin sein.
- **Realistischere Gegner und Umgebung:** betrunkene, untrainierte und kampferfahrene Angreifer, die sich an wiederholte Techniken anpassen; Verletzungen an Armen und Beinen; enge Gänge und Griffe in die Kleidung.

**Das Problem: Die Techniken müssen für die Simulation realistisch sein.** Die Simulation ist nur so gut wie ihre Annahmen.
Wie stark ein Haken trifft, wie oft ein Schulterwurf gelingt oder wann ein Angreifer loslässt, kann man nicht einfach messen.
Für einen Teil davon gibt es Daten (Trefferquoten aus der UFC, Schlagkraft aus Laborstudien), für den Rest haben wir begründete
Annahmen getroffen. Wir gehen damit offen um:
- Alle Annahmen sind dokumentiert (`docs/MODELL.md`) und lassen sich ein- und ausschalten.
- Eine **Sensitivitätsanalyse** prüft, ob die Ergebnisse stabil bleiben, wenn die Annahmen um ±20 % bzw. ±50 % falsch sind (`docs/TECHNIKEN.md`). Bei den meisten Stilen bleibt die beste Technik dieselbe.
- Wir vergleichen das Modell mit echten Fällen: Gegenwehr gegen Nichtstun (`docs/VALIDIERUNG.md`). Mit den Realismus-Erweiterungen zeigen alle vier Prüfungen in dieselbe Richtung wie eine grosse US-Opferbefragung.
- Was sich nicht messen lässt, prüfen erfahrene Trainerinnen und Trainer in einem **Expertencheck** (`docs/EXPERTENCHECK.md`).

Die Ergebnisse zeigen deshalb, was *im Modell* am besten wirkt. Ob das in der Wirklichkeit genauso ist, müsste ein Pilotkurs bestätigen (siehe Grenzen).

## Warum Reinforcement Learning

RL passt, weil es keine Trainingsdaten mit «richtigen Antworten» gibt, wohl aber eine Umgebung, in der man ausprobieren kann. Echte Übergriffe kann man ethisch nicht als Experiment durchführen. In einer Simulation kann ein Agent aber zehntausende Notlagen durchspielen und aus Belohnung und Strafe lernen (Woche 1: Lernen durch Trial-and-Error, ohne Labels, mit verzögertem Feedback).

- **Verzögertes Feedback:** Ob ein Kniestoss gut war, zeigt sich erst Sekunden später, wenn die Flucht gelingt oder nicht. Genau dafür gibt es Return und Diskontfaktor.
- **Folgen von Entscheidungen:** Jede Technik verändert die Lage (Griff gelöst, Angreifer benommen, an der Wand). Das ist ein Markov-Entscheidungsprozess (Woche 6).
- **Kein Modell nötig:** Der Agent kennt die Regeln der Simulation nicht und lernt modellfrei (Woche 3/4).
- **Was Supervised Learning nicht kann:** Es könnte nur nachahmen, was Trainer heute schon lehren. RL kann Kombinationen finden, an die niemand gedacht hat, und sie messbar vergleichen.

## Entscheidungsbaum: Wie wir zu unserem Vorgehen gekommen sind

![Entscheidungsbaum](entscheidungsbaum.png)

Ausgangspunkt ist der Pain des Kunden: *Welche Techniken gehören in einen kurzen Selbstschutz-Kurs?* Sechs Fragen führen von diesem Problem zu unseren Verfahren. Bei jeder Frage steht, welchen Weg wir gewählt und welche Alternative wir verworfen haben, mit Begründung.

| # | Frage | Antwort | Folge für das Projekt | Verworfen, weil … |
|---|---|---|---|---|
| 1 | Gibt es Daten mit «richtigen Antworten» (echte Notlagen mit Ausgang pro Technik)? | Nein | **Reinforcement Learning**: Der Agent lernt durch Ausprobieren, belohnt wird die Flucht. | *Supervised Learning* braucht gelabelte Beispiele; zu echten Notlagen gibt es keine. |
| 2 | Darf man es real ausprobieren? | Nein | **Eigene Simulation**, kalibriert mit Studien (Kraft, Schlagkraft, Stress), UFC-Statistik und Motion Capture. | Ein *Feldexperiment* mit echten Übergriffen ist ethisch unmöglich. |
| 3 | Ist das Modell P(s′\|s,a) bekannt? | Nein | **Modellfreie Verfahren**: Der Agent lernt nur aus Erfahrung (Woche 3/4). | *Value und Policy Iteration* (Woche 6) brauchen ein vollständiges Übergangsmodell. |
| 4 | Sind die Aktionen diskret oder stetig? | Diskret | **Verfahren für diskrete Aktionen** mit Action Masking: 59 Techniken, pro Kampfstil nur die erlaubten. | *SAC, DDPG* sind für stetige Aktionen gebaut und passen nicht zur Maske. |
| 5 | Soll der Angreifer mitlernen? | Nein | **Angreifer bleibt ein Skript** mit Werten aus UFC-Daten und Studien. Ziel ist Flucht, nicht Gewalt. | *Multi-Agent RL* würde einen Angreifer darauf trainieren, Gewalt zu optimieren. |
| 6 | Wofür brauchen wir das Ergebnis? | (a) für Trainer nachvollziehbar | **Q-Tabelle** (648 Zustände): Q-Learning und Monte Carlo, Exploration mit ε-greedy, Softmax und UCB → **Kursplaner** pro Berufsgruppe. | – |
|   |   | (b) beste Leistung, Demo | **Neuronales Netz** (47 Werte): DQN, A2C, PPO → Endmodell in Unity und Demo. | – |

Frage 6 hat zwei Antworten, weil wir beides brauchen: Eine Q-Tabelle kann ein Trainer lesen («in dieser Lage diese Technik»), ein neuronales Netz sieht die volle Lage und lernt besser, ist aber nicht direkt lesbar.

Die Grafik lässt sich mit `python tools/zeichne_entscheidungsbaum.py` neu erzeugen.

## Systemaufbau

Im Zentrum steht eine Kampfsimulation in reinem C# (`CombatSimulation.cs`). Alle drei Lernwege nutzen dieselbe Simulation und dieselben Rewards: PPO in Unity, Q-Learning ohne Unity und der Kursplaner.

*[Grafik: Architektur – eine Simulation, drei Lernwege, ein Kursplan für den Kunden. Siehe Online-Bericht.]*

Die echten Daten stellen nur die Umgebung ein. Die Vorfallstatistik des Kunden fliesst nur in den Kursplaner.

**Das Problem als MDP (Woche 6):**

| MDP-Teil | Umsetzung |
| --- | --- |
| Agent | die kleinere Person (`DefenderAgent.cs`) |
| Umgebung | Kampfsimulation mit skriptgesteuertem Angreifer, 1.0- bis 1.8-mal so schwer |
| Start (6 Notlagen) | Handgelenk gepackt, an die Wand gedrückt, Umklammerung von hinten, Würgen von vorne, am Boden unten, in der Ecke mit Schlägen |
| Zustand s | PPO in Unity: 47 Werte (Szenario, Stil, Grössen- und Kraftverhältnis, Gesundheit, Griff, Zustand des Angreifers, Abstand, Wand, Zeit). Q-Learning und Monte Carlo: 648 Stufen (Griff × Abstand × Gesundheit × Angreifer × Wand × Boden) |
| Aktion a | Technik (59 inkl. «nichts tun» seit Dezember 2026, vorher 28) und bei PPO in Unity zusätzlich Bewegung (5) |
| Übergang P(s′\|s,a) | die Simulation, zufällig (Treffer gelingt oder nicht); der Agent kennt sie nicht |
| Episode | endet bei Flucht (≥ 3 m frei), Niederlage oder nach 30 s. Alle Kämpfe spielen in einer offenen Arena (8 × 8 m, niedrige Randkante); den engen Gang haben wir am 7.12. entfernt, damit man beide Personen jederzeit sieht |

**Kampfstil = Action Masking:** Ein Stil ist eine Teilmenge der Techniken. Ein Boxer kann also keinen Hüftwurf. Zusätzlich sperrt die Maske Techniken, die in der Lage unmöglich sind, etwa einen Seitwärtstritt am Boden. Der Kursplaner nutzt denselben Mechanismus: Ein Kurs ist ebenfalls eine Teilmenge der Techniken.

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

Ziel ist bewusst die **Flucht** und nicht der Sieg, weil das bei echtem Selbstschutz das realistische Ziel ist. Das entspricht dem Gitter-Beispiel aus Woche 1: eine Belohnung am Ziel plus eine kleine Strafe pro Schritt, damit der Agent den schnellen Weg lernt. Die Zwischen-Rewards (Griff gelöst usw.) sind Reward Shaping. Sie helfen am Anfang, wenn die Flucht noch selten gelingt.

**Kalibrierung mit echten Daten:** Die Spielregeln der Simulation stützen sich teilweise auf Messungen: Kraftstudien (Miller 1993, Jaric 2002), Trefferquoten aus 8'722 UFC-Kämpfen und Bewegungsdauern aus Motion Capture (CMU). Der Agent sieht diese Daten nie. Sie machen nur die Umgebung realistischer, der Agent bleibt modellfrei. Details: `docs/KALIBRIERUNG.md`.

## Lernverfahren nach Unterricht

Wir lösen dasselbe Problem auf beiden Wegen aus dem Kurs: wertbasiert mit Q-Learning und policy-basiert mit PPO (Woche 3/4: modellfreies RL, zwei Familien).

**Q-Learning (Woche 6/7, wie FrozenLake):** Pro Kampfstil lernt der Agent eine Q-Tabelle mit der Update-Regel aus dem Unterricht:

```latex
Q(s,a) \leftarrow Q(s,a) + \alpha \left[ r + \gamma \max_{a'} Q(s',a') - Q(s,a) \right]
```

Der Ausdruck in der Klammer ist der TD-Fehler (Temporal Difference). Der Agent lernt also nach jedem Schritt und nicht erst am Ende der Episode wie bei Monte Carlo (Woche 4). Es gibt zwei Versionen:

- `tools/QLearningEinfach.cs`: die Lernversion. 648 Zustände, α = 0.1, γ = 0.99, 20'000 Episoden pro Stil. Ein Schritt dauert, bis die gewählte Technik fertig ist.
- `tools/QLearning.cs`: die ausführliche Version für die Ergebnisse. 756 Zustände, 100'000 Episoden pro Stil, 3 Seeds, optimistische Startwerte, Diskont nach Simulationszeit.

**Exploration vs. Exploitation (Woche 6/7 und 11):** ε-greedy mit ε von 1.0 auf 0.05. Zum Vergleich kann die einfache Version auch mit Softmax (Probability Matching) und UCB (Optimismus bei Unsicherheit) lernen.

**Vergleich der drei Explorationsarten** (alle 15 Stile, `python/qlearning.py`, Modell vom Dezember 2026 mit engem Gang, 5'000 Trainings-Episoden pro Stil, Test mit 150 Episoden pro Notlage; volle Tabelle in `docs/ERGEBNISSE_DEZEMBER.md`; Code-Stand `ergebnisse-2026-12-04` (Commit `ac1086c`), siehe «Reproduzierbarkeit». Mit dem kalibrierten Modell im offenen Raum siehe «Vergleich aller Verfahren mit demselben Modell»):

| Strategie | Idee | Fluchtquote im Mittel | bester Stil-Wert bei | im alten Modell (27. Nov.) |
| --- | --- | ---: | ---: | ---: |
| UCB | probiert gezielt, was selten getestet wurde | 73 % | 12 von 15 Stilen | 69 % |
| ε-greedy | probiert mit Wahrscheinlichkeit ε zufällig | 68 % | 3 von 15 Stilen | 65 % |
| Softmax | probiert vor allem, was schon gut bewertet ist | 45 % | 0 von 15 Stilen | 51 % |
| Zufall (zum Vergleich) | – | 31 % | | 26 % |

UCB lernt am besten, in beiden Modellen. UCB probiert jede erlaubte Technik in jeder Lage mindestens einmal aus und übersieht so auch seltene, aber rettende Techniken. Softmax fällt bei Stilen mit vielen Techniken weit zurück (Wing Tsun 21 %, alle Techniken 29 %, Ju-Jutsu 31 %), bei Stilen mit wenigen hält es mit (Boxen 72 %, Krav Maga 93 %). Mit dem grösseren Katalog verteilt Softmax die Versuche auf zu viele mittelmässige Techniken und legt sich auf frühe Schätzungen fest. Pro Stil und Verfahren ist es ein Trainingslauf: Unterschiede unter etwa 5 Prozentpunkten sind nicht sicher.

**Monte Carlo (Woche 6), `python/montecarlo.py`:** Monte Carlo lernt aus ganzen Episoden. Der Agent spielt einen Kampf bis zum Ende und rechnet dann rückwärts für jeden Schritt den echten Return aus. Für jedes Paar (Zustand, Technik) zählt nur der erste Besuch in der Episode (first-visit), und der Q-Wert ist der Mittelwert aller bisherigen Returns:

```latex
G_t = r_{t+1} + \gamma\, G_{t+1}, \qquad Q(s,a) \leftarrow Q(s,a) + \frac{1}{N(s,a)} \left[ G_t - Q(s,a) \right]
```

Im Unterschied zu Q-Learning schätzt Monte Carlo nichts vom nächsten Zustand (kein Bootstrapping), sondern wartet auf das echte Ergebnis. Das passt zu unserem Problem, weil jeder Kampf sicher endet und die wichtigste Belohnung (Flucht) erst am Schluss kommt. Für einen fairen Vergleich nutzt Monte Carlo dieselben 648 Zustände, dieselbe ε-greedy-Exploration und gleich viele Episoden wie Q-Learning.

**Monte Carlo gegen Q-Learning nach Grösse des Angreifers** (6 Stile, je 5'000 Episoden, 2 Seeds, 150 Test-Episoden pro Notlage, kalibriert, offener Raum; volle Tabelle und Grafiken in `docs/montecarlo/`):

| Grösse des Angreifers | Zufall | Q-Learning (TD) | Monte Carlo |
| --- | ---: | ---: | ---: |
| 1.0x (gleich schwer) | 66 % | 92 % | 96 % |
| 1.5x | 48 % | 89 % | 89 % |
| 1.8x | 41 % | 86 % | 86 % |

| Stil | Verlust 1.0x → 1.8x, Q-Learning | Verlust 1.0x → 1.8x, Monte Carlo | Streuung zwischen Seeds bei 1.8x (Q-Learning / MC) |
| --- | ---: | ---: | ---: |
| Boxen | 17 Punkte | 30 Punkte | ±20 / ±2 |
| Karate | 20 | 21 | ±2 / ±2 |
| Muay Thai | 3 | 5 | ±4 / ±1 |
| Ju-Jutsu, Krav Maga, Wing Tsun | 0 bis 1 | 0 bis 1 | ±0 / ±1 |

Drei Befunde: (1) Im Mittel lernen beide gleich gut; nur gegen gleich schwere Angreifer liegt Monte Carlo etwas vorne. (2) Monte Carlo ist hier **stabiler zwischen Trainingsläufen** (Boxen ±2 statt ±20 Punkte). Das wirkt zunächst gegen das Lehrbuch, wonach Monte Carlo wegen der ganzen Returns eine hohe Varianz hat. Die Varianz betrifft aber das einzelne Update; weil Monte Carlo mittelt und nicht von eigenen, anfangs falschen Schätzungen ausgeht (Q-Learning mit konstanter Lernrate und Maximum über Schätzungen), landet es in unserem Problem mit spärlicher End-Belohnung verlässlicher am selben Ergebnis. (3) Beide Verfahren zeigen dieselbe Kernaussage: Boxen und Karate brechen gegen grössere Angreifer ein, Ju-Jutsu, Krav Maga und Wing Tsun fast nicht. Die Aussage hängt also nicht am Lernverfahren.

Die Fluchtquoten selbst sind übrigens auch Monte-Carlo-Schätzungen: Jede Zahl im Bericht ist ein Mittelwert über viele simulierte Kämpfe.

**PPO in Unity (Woche 9/11):** Ein neuronales Netz (2 × 256 Neuronen) ist die Policy π(a|s,θ). PPO ist ein Actor-Critic-Verfahren: Der Actor wählt die Aktion, der Critic schätzt, wie gut die Lage ist. Es baut auf REINFORCE aus Woche 9 auf. Zwei Ergänzungen machen das Lernen stabiler: Jedes Update darf die Policy nur begrenzt ändern (Clip ε = 0.2), und der Vorteil mischt Monte Carlo und TD (λ = 0.95). Weitere Werte: γ = 0.99, Lernrate 3·10⁻⁴, Update nach 10'240 Schritten, 16 Arenen parallel. Optional gibt es Curriculum Learning: Der Angreifer wird schrittweise grösser.

**A2C und REINFORCE mit Baseline (Woche 12), `python/a2c.py`:** Diese beiden Verfahren haben wir selbst geschrieben, um den Weg von REINFORCE zu PPO nachzuvollziehen. Der Actor π(a|s,θ) gibt pro Technik eine Wahrscheinlichkeit aus, der Critic V(s,w) schätzt den noch zu erwartenden Return. Der Vorteil A = G − V(s) sagt, ob eine Technik besser oder schlechter war als erwartet; der Actor macht gute Techniken wahrscheinlicher, der Critic nähert seine Schätzung an G an. Mit `--n` wählt man die Variante aus den Folien: `--n 0` ist REINFORCE mit Baseline (wartet bis zum Episodenende, also Monte Carlo), `--n 1` ist Actor-Critic mit 1-Schritt-TD, `--n 5` ist A2C mit 5-Schritt-Return (Standard). PPO ist dieselbe Idee mit zwei Ergänzungen: Clipping verhindert zu grosse Schritte, und jedes Datenstück wird mehrmals genutzt.

**Bezug zu den Kurswochen:**

| Woche | Thema | Wo im Projekt |
| --- | --- | --- |
| 1 | Agent–Umwelt-Schleife, Policy, Value, Reward, Diskont | `DefenderAgent.cs`, Reward-Tabelle, γ in Config und Code |
| 3/4 | modellfrei: wertbasiert vs. policy-basiert; Monte Carlo | Q-Learning und PPO; λ = 0.95 mischt MC und TD; Monte Carlo als eigenes Verfahren (`python/montecarlo.py`) |
| 6 | MDP, Monte Carlo, Temporal Difference, Q-Learning | Zustand, Aktionen, Simulation; Q-Update in beiden Q-Learning-Dateien; MC gegen TD auf derselben Umgebung |
| 7 | FrozenLake, Markov-Eigenschaft, Erfolgsrate über viele Episoden | erweiterter Zustand (Griff, Angreifer, Wand); Test mit eigenen Seeds |
| 9 | REINFORCE mit neuronaler Policy, Deep Q-Learning | PPO als Weiterentwicklung von REINFORCE; DQN mit Maske und Double DQN (`python/train.py`) |
| 10 | Gymnasium: reset, step, terminated, truncated | Gymnasium-Umgebung `python/selfdefense/env.py` |
| 11 | Actor-Critic, Exploration (ε-greedy, Softmax, UCB), modellbasiertes RL | PPO; drei Explorationsarten; Abgrenzung: Kalibrierung ändert die Umgebung, nicht den Agenten |
| 12 | Actor-Critic: REINFORCE mit Baseline, A2C, PPO | `python/a2c.py` (selbst geschrieben, n-Schritt-Return wählbar), PPO in Unity und Python |

### Warum diese Verfahren und andere nicht

Wir haben die Verfahren nach fünf Kriterien ausgewählt. Massgebend ist, was das Problem verlangt: Der Zustand ist gemischt (Griff und Notlage sind Kategorien, Abstand, Gesundheit und Kraft sind Zahlen), pro Stil sind nur bestimmte Techniken erlaubt (Action Masking), die wichtigste Belohnung kommt erst am Ende, und das Ergebnis muss ein Trainer nachvollziehen können.

| Kriterium | Frage | Was daraus folgt |
| --- | --- | --- |
| **Datenstruktur** | Wie sieht der Zustand aus, wie gross ist der Aktionsraum, gibt es ein Modell P(s′\|s,a)? | Kein bekanntes Modell → modellfrei. Kategorien und wenige Zahlen → Tabelle mit 648 Stufen reicht für die Kernfragen; die volle Lage (47 Zahlen) braucht ein neuronales Netz. 59 diskrete Techniken mit Maske → Verfahren für diskrete Aktionen mit Masking. |
| **Interpretierbarkeit** | Kann ein Trainer nachvollziehen, warum eine Technik gewählt wird? | Eine Q-Tabelle kann man lesen («in dieser Lage diese Technik»). Darum rechnen der Kursplaner und die Ranglisten tabellarisch. Netze (DQN, A2C, PPO) nutzen wir für Leistung und Demo. |
| **Stabilität** | Kommt bei mehreren Trainingsläufen dasselbe heraus? | Wir prüfen jedes Verfahren mit mehreren Seeds. PPO ist durch Clipping stabiler als A2C, Monte Carlo war hier stabiler als Q-Learning. Normales DQN versagte (5 %) und brauchte Maske und Double DQN. |
| **Rechenaufwand** | Wie lange dauert ein Training, passt es auf einen Laptop? | Tabellenverfahren: unter 1 Minute pro Stil, darum für Ranglisten über 15 Stile × 6 Notlagen × 3 Grössen und für den Kursplaner (Hunderte Trainings). PPO in Unity: rund 1 Stunde für 6 Mio. Schritte, darum nur für das Endmodell und die Demo. Echte Körperphysik: Tage, darum bewusst nicht. |
| **Zielmetrik** | Was messen wir? | Die Fluchtquote im Test mit eigenen Zufallszahlen, pro Notlage und Grösse des Angreifers, nicht der Reward im Training. Der Reward enthält Shaping-Anteile; die Fluchtquote ist das, was für den Kunden zählt. Dazu der Verlust von 1.0x auf 1.8x als Mass für Robustheit. |

**Eingesetzt und wofür:**

| Verfahren | Woche | Wofür wir es nutzen | Stärke | Schwäche |
| --- | --- | --- | --- | --- |
| Q-Learning (TD), ε-greedy / Softmax / UCB | 6, 7, 11 | Ranglisten, Kursplaner, Vergleich der Explorationsarten | schnell, lesbare Tabelle, lernt nach jedem Schritt | nur grobe 648 Stufen; streut zwischen Seeds |
| Monte Carlo (first-visit) | 6 | Vergleich MC gegen TD, Prüfung der Grössen-Aussage | passt zu Episoden mit End-Belohnung, kein Bootstrapping, hier stabiler | lernt erst am Episodenende; nur tabellarisch |
| DQN mit Maske und Double DQN | 9 | volle Lage statt 648 Stufen | sieht alle Zahlen | ohne Maske und Double DQN instabil (5 %) |
| A2C, REINFORCE mit Baseline | 12 | den Weg zu PPO nachvollziehen, eigener Code | Actor-Critic transparent selbst geschrieben | empfindlicher auf Lernraten als PPO |
| PPO | 9, 11, 12 | Endmodell in Unity und Demo, beste Leistung in Python | stabil (Clipping), nutzt Daten mehrfach, 16 Arenen parallel | langsamer, als Netz schwer zu lesen |

**Bewusst nicht eingesetzt:**

- **Value Iteration und Policy Iteration (Dynamic Programming, Woche 6):** Sie brauchen ein vollständiges Modell, also für jeden Zustand und jede Technik die Wahrscheinlichkeit jedes Folgezustands. Unsere Simulation hat Zufall, Kraft, Masse und Position; so eine Tabelle gibt es nicht und liesse sich nur grob schätzen. Wir haben deshalb bewusst modellfrei gearbeitet.
- **Modellbasiertes RL und Planen (Woche 11):** Der Agent müsste das Modell erst lernen; bei einer schnellen Simulation bringt das kaum Vorteile, aber zusätzliche Fehlerquellen. Sinnvoll wäre es mit echten Vorfallberichten (Ausblick).
- **SARSA:** Liefert fast dieselben Erkenntnisse wie Q-Learning (on-policy statt off-policy); Monte Carlo zeigt den Unterschied zu TD deutlicher.
- **Verfahren für kontinuierliche Aktionen (z. B. SAC, DDPG):** Unsere Aktionen sind Techniken, also diskret. Diese Verfahren passen nicht zur Maske pro Kampfstil.
- **Multi-Agent RL (Literatur: Albrecht et al.):** Ein lernender Angreifer wäre denkbar, würde aber Gewalt optimieren. Das widerspricht unserem Ziel (Ethik, Punkt 1). Der Angreifer bleibt ein Skript mit Daten aus UFC und Studien.

### Werkzeuge: Python für die Ergebnisse, Unity für die Demo

Die Ergebnisse entstehen in Python mit **Gymnasium und Stable-Baselines3**, so wie in der Coding-Session aus Woche 10. Unity zeigt sie als Demo. Dafür haben wir die Simulation 1:1 von C# nach Python übersetzt, auch den erweiterten Katalog, die Stärken pro Stil und den Realismus vom Dezember. `python/abgleich_csharp.py` liest `TechniqueLibrary.cs` und bestätigt: alle 59 Techniken, Stil-Tabellen, Stärken und Realismus-Werte sind gleich. Mit derselben Zufallsstrategie liegen die Fluchtquoten bei Stilen ohne Schläge höchstens 0.6 Prozentpunkte auseinander; bei Stilen mit vielen Schlägen rechnet Python 3 bis 5 Punkte günstiger, bei einzelnen Techniken (Haken, Ellbogen, Brücke/Rolle) deutlich mehr (offener Punkt, `docs/ERGEBNISSE_DEZEMBER.md`, Abschnitt 3).

- `python/selfdefense/env.py`: die Gymnasium-Umgebung mit `reset()`, `step()`, `terminated` (Flucht oder Niederlage) und `truncated` (30 s abgelaufen). Sie hat Action Masking und denselben Reward wie in Unity.
- `python/qlearning.py`: Q-Learning mit ε-greedy, Softmax oder UCB.
- `python/train.py`: PPO (MaskablePPO) und DQN aus Stable-Baselines3.

Gründe für die Aufteilung: Python passt zum Unterricht, ist leichter zu installieren und trainiert in Minuten statt Stunden. Unity macht das Gelernte sichtbar, und das hilft der Präsentation.

**Vergleich der drei Verfahren** (alle 15 Stile, Test mit 150 Episoden pro Notlage):

| Verfahren | Training pro Stil | Fluchtquote im Mittel |
| --- | --- | ---: |
| Zufall | – | 31 % (alt 26 %) |
| Q-Learning (Tabelle, 648 Zustände), ε-greedy | 5'000 Episoden | 68 % (alt 66 %) |
| Q-Learning (Tabelle, 648 Zustände), UCB | 5'000 Episoden | 73 % (alt 69 %) |
| DQN (neuronales Netz, mit Maske) | 100'000 Entscheidungen | 70 %, altes Modell: neu zu trainieren |
| PPO (neuronales Netz, Actor-Critic) | 100'000 Entscheidungen | 74 %, altes Modell: neu zu trainieren |

Im alten Modell lernte PPO am besten, weil das Netz die volle Lage sieht statt 648 grober Stufen. DQN und PPO müssen mit dem Modell vom Dezember neu trainiert werden (59 statt 28 Techniken, Befehle in `docs/ERGEBNISSE_DEZEMBER.md`). Die Spitze der Stil-Rangliste bleibt gleich: Wing Tsun, Krav Maga und Ju-Jutsu erreichen mit UCB 96–97 %. Neu kommen Karate (90 %) und Muay Thai (88 %) dicht dahinter; Aikido steigt durch den erweiterten Katalog von 23 auf 58 %, Untrainiert fällt durch Stress und kampferfahrene Angreifer von 25 auf 12 %. Volle Tabelle und Lernkurven: `python/results/vergleich.md`.

**Lehre aus DQN:** Normales DQN kam zuerst auf nur 5 %, also schlechter als Zufall. Es kennt keine Maske und überschätzte den Wert von «nichts tun». Das Problem der Überschätzung kennt man von DQN. Zwei Ergänzungen haben es gelöst: Die Maske ist Teil der Beobachtung, damit auch das TD-Ziel nur erlaubte Aktionen berücksichtigt. Und das Ziel wird nach *Double DQN* berechnet: Das Online-Netz wählt die nächste Aktion, das Target-Netz bewertet sie. Danach erreichte DQN bei Karate 73 %.

## Ergebnisse

Im Modell vom Dezember reichen zwei gezielt gewählte Techniken, damit der Agent in rund 87 % der Notlagen entkommt; mit einer bis zwei weiteren sind es 90 bis 93 %. Ohne Training sind es 13 bis 23 %. Das ist die Kernaussage für den Kunden: Ein kurzer Kurs kann im Modell fast so viel bringen wie ein ganzes Kampfsystem (die besten Stile erreichen 95 bis 98 %).

**Kursplan pro Berufsgruppe** (Modell vom Dezember, `python kursplaner.py --ohne FaceStrike`, ohne Schlag ins Gesicht, siehe unten):

*[Grafik: Zwei Techniken heben die Fluchtquote in der Pflege von 22 % auf 90 % (Grundtechniken 22 %, + Ellbogen 87 %, + Brücke/Rolle 90 %, + Kehlkopfstoss 96 %; Zahlen der Auswahl). Die Grafik im Online-Bericht zeigt noch das alte Modell.]*

| Berufsgruppe | Kurs in dieser Reihenfolge | nach 2 Techniken | ganzer Kurs | alle 54 Techniken | untrainiert |
| --- | --- | ---: | ---: | ---: | ---: |
| Pflege | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 88 % | 92 % | 88 % | 23 % |
| ÖV | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 87 % | 90 % | 88 % | 19 % |
| Detailhandel | Ellbogen, Brücke/Rolle, Kehlkopfstoss | 87 % | 91 % | 88 % | 23 % |
| Security | Ellbogen, Brücke/Rolle, Shiho-Nage | 87 % | 83 % | 86 % | 13 % |

Im alten Modell (C#-Kursplaner, November) hiess der Kurs Kniestoss, Brücke/Rolle, Tritt Leiste und brachte nach zwei Techniken 97 bis 98 %. Security brauchte damals einen eigenen Kurs (Tritt gegen Knie, Brücke/Rolle, Kniestoss; 91 % mit fünf Techniken).

Fünf Beobachtungen:

- **Alle Berufsgruppen bekommen jetzt fast denselben Kurs.** Ellbogen und Brücke/Rolle sind überall die ersten zwei. Brücke/Rolle deckt den Boden ab: Mit dem Ellbogen allein entkommt der Agent aus dem Mount nie.
- **Das neue Modell ist strenger.** Zwei Techniken bringen 87 bis 88 % statt 97 bis 98 %, weil Stress, kampferfahrene Angreifer, Verletzungen und die Anpassung des Angreifers an wiederholte Techniken mitspielen.
- **Die Auswahl überschätzt sich selbst.** Wer aus rund 50 Kandidaten den besten nimmt, erwischt auch Zufallstreffer. Darum prüfen wir jeden Kurs am Schluss mit neuen Zufallszahlen nach (Tabelle). Bei Security gewann Shiho-Nage die Auswahl knapp und bringt in der Nachprüfung nichts (83 % gegen 87 % ohne ihn). Auch die Nachprüfung hat Grenzen: Einzelne Trainingsläufe desselben Kurses liegen zwischen 68 und 96 %, das Mittel aus 3 Läufen ist nur auf etwa ±5 Prozentpunkte genau. Sicher ist: Ellbogen und Brücke/Rolle zuerst. Welche dritte oder vierte Technik am meisten bringt, ist offen.
- **Weniger ist mehr gilt vor allem nach einem Kurstag:** Mit der Erfahrung «Experte» ist der Kurs etwa gleich gut wie alle 54 erlaubten Techniken (83 bis 92 % gegen 86 bis 88 %). Mit der Erfahrung «Kurs» liegt er 5 bis 10 Prozentpunkte vorne (siehe unten).
- **Vorbehalt zum Ellbogen:** Python bewertet Ellbogen und Brücke/Rolle im Abgleich mit Unity um 5 bis 13 Prozentpunkte höher (siehe Grenzen). Der Kniestoss, der im alten Kurs vorne lag, folgt in Python auf Platz 2. Ob die Reihenfolge in Unity gleich ist, zeigt erst der C#-Kursplaner mit dem Modell vom Dezember.

**Kehlkopfstoss und Verhältnismässigkeit:** Für drei Berufsgruppen wählt der Kursplaner einen Stoss gegen den Kehlkopf. Er kann lebensgefährlich sein und gehört nach unserer eigenen Begründung (siehe Ethik, Punkt 2) wohl auf die Ausschlussliste. Ohne ihn kommt der Kurs Ellbogen, Brücke/Rolle, Shiho-Nage, Clinch-Knie für alle vier Berufsgruppen ebenfalls auf 93 % in der Nachprüfung, mit einer Technik mehr (`python kursplaner.py --ohne FaceStrike,ThroatStrike`). Ob der Kehlkopfstoss ausgeschlossen wird, entscheidet der Selbstschutz-Trainer (Punkt 4).

**Nach einem Kurstag statt als Experte:** Die Tabelle rechnet wie Unity mit der Erfahrung «Experte». Mit der Erfahrung «Kurs» (`--erfahrung Kurs`) ändert sich der Kurs deutlich. Der Ellbogen bringt allein nur noch 54 % statt 87 %; vorne liegen einfache Techniken gegen empfindliche Ziele, Kehlkopfstoss und Kniestoss (je rund 75 %). Der Kurs Kehlkopfstoss, Brücke/Rolle, Nikyo, Kimura gegen Umklammerung kommt in der Nachprüfung auf 77 bis 87 %. Ohne Kehlkopfstoss ist der Kurs Kniestoss, Brücke/Rolle, Finger aufhebeln, Würgegriff aufreissen gleich gut (77 bis 87 %). Mit allen Techniken sind es nur 65 bis 81 %. Schwach bleiben die Umklammerung von hinten und der Boden (je rund 50 %).

**Nachprüfung mit dem aktuellen Code (11.12., offener Raum, ohne Kehlkopfstoss, Erfahrung «Kurs»):** Dies ist unsere Empfehlung für den Kunden.

| Kurs | Pflege | ÖV | Security | Detailhandel |
|---|---:|---:|---:|---:|
| Kniestoss + Brücke/Rolle | 87 % | 86 % | 80 % | 89 % |
| + Finger aufhebeln + Würgegriff aufreissen | 88 % | 87 % | 82 % | 89 % |
| alle 53 erlaubten Techniken | 83 % | 81 % | 73 % | 82 % |
| untrainiert | 26 % | 21 % | 14 % | 25 % |

Zwei Techniken genügen: Die zwei weiteren bringen nur 0 bis 2 Prozentpunkte, weniger als die Streuung (±5). Sie helfen aber gezielt bei der Umklammerung von hinten (50 → 68 %). Der Boden bleibt die schwächste Notlage (rund 50 %). Ein kleiner Kurs schlägt alle Techniken, weil der Agent mit wenigen Techniken schneller eine gute Strategie lernt. Auch der Kursplaner selbst wählt mit dem aktuellen Code im ersten Schritt wieder den Kniestoss (Pflege 16 → 78 %). Details und Befehl: `docs/KURSPLAN_KURSTAG.md`. Weil Kniestoss und Kehlkopfstoss in Python und Unity gleich rechnen, hängt dieser Kurs nicht an der offenen Abweichung beim Ellbogen. Für den Kunden ist das die passendere Rechnung, weil sein Personal einen Kurstag hat, keine Jahre Training.

**Passende Kampfstile:** Für alle vier Berufsgruppen liegen Krav Maga, Wing Tsun und Ju-Jutsu vorne (95 bis 98 %; Q-Learning mit UCB, gewichtet nach den Notlagen jeder Berufsgruppe). Diese Stile haben Techniken für alle Notlagen, auch am Boden. Dahinter folgen Karate und Muay Thai (88 bis 95 %). Untrainiert kommt der Agent auf 12 bis 24 %. Die Spitze ist dieselbe wie im alten Modell.

**Sensitivität, ein wichtiger Befund über unser Modell (altes Modell):** Mit dem Schlag ins Gesicht (FaceStrike) erlaubt wählte der Kursplaner diese Technik für jede Berufsgruppe zuerst, und sie allein brachte 99 %. Der Grund: Im Modell hängt ihre Wirkung nicht von der Grösse ab, und sie ist in fünf Lagen möglich, auch am Boden. Das ist vermutlich zu optimistisch. Genau so etwas deckt RL auf: Der Agent nutzt die stärkste Annahme im Modell sofort aus (Reward Hacking). Wir zeigen deshalb den Kursplan ohne diese Technik und nennen die Annahme als offenen Punkt. Mit dem Modell vom Dezember haben wir diesen Test nicht wiederholt.

Die Zahlen der Tabelle stammen aus einer Nachprüfung mit neuen Zufallszahlen (3 Trainingsläufe, 300 Tests pro Notlage). Volle Ausgabe mit allen Varianten: `docs/ERGEBNISSE_DEZEMBER.md`, alter C#-Lauf: `analysis/kursplan/`.

## Abschlusstraining in Unity und Realismus 2 (7. Dezember 2026)

Zum Schluss haben wir PPO in Unity zweimal bis zum Ende trainiert, je 6 Mio. Schritte in 16 Arenen (etwa 75 Minuten pro Lauf auf einem MacBook). Beide Läufe nutzen das kalibrierte Modell vom Dezember in einer offenen Arena; Lauf 2 hat zusätzlich die Erweiterungen «Realismus 2» (unten).

| | Lauf 1 `offen_v1` | Lauf 2 `realistisch_v1` |
| --- | --- | --- |
| Erfahrung der kleineren Person | immer Experte | pro Kampf zufällig Kurs, Fortgeschritten oder Experte |
| Schrecksekunde, harter Boden, gestreute Annahmen | nein | ja |
| Fluchtquote im Training am Anfang (erste 5 %) | 38 % | 26 % |
| **Fluchtquote im Training am Ende (letzte 10 %)** | **80 %** | **64 %** |
| Modell für die Demo | `results/offen_v1/SelfDefense.onnx` | `results/realistisch_v1/SelfDefense.onnx` |

*[Grafik: Lernkurven beider Läufe, `docs/training/vergleich.png`; einzeln `docs/training/*_lernkurve.png`]*

**Fluchtquote am Ende des Trainings pro Kampfstil** (Mittel der letzten 10 % der Schritte; der Agent erkundet dabei noch etwas, die Werte sind also eher vorsichtig):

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

**Pro Notlage:** Am besten gelingt die Flucht, wenn nur das Handgelenk gepackt ist (90 % → 78 %), am schlechtesten am Boden unter dem Angreifer (59 % → 43 %). Dazwischen liegen Ecke mit Schlägen (85 → 75 %), Würgegriff vorne (84 → 70 %), Wand (83 → 63 %) und Umklammerung von hinten (78 → 59 %).

**Was wir daraus lesen:**

- **Mehr Realismus kostet 16 Prozentpunkte** im Mittel, aber nicht bei allen gleich. Stile mit einfachen, schnellen Techniken (Krav Maga, Wing Tsun, Ju-Jutsu) verlieren 5 bis 10 Punkte und bleiben über 90 %. Wurf- und Ringerstile (Judo −35, Ringen −24) und Boxen (−28) verlieren am meisten: Ihre Techniken sind komplex (leiden unter Stress und Schrecksekunde) und führen oft zu Boden (harter Boden).
- **Die Spitze ist in Python und Unity dieselbe.** Q-Learning, Monte Carlo und PPO setzen dieselben drei Stile nach vorne. Die Aussage hängt also nicht am Lernverfahren.
- **Am Boden bleibt die schwierigste Lage.** Für einen Kurs heisst das: Techniken, um wieder aufzustehen (Brücke/Rolle), gehören dazu.
- **Einschränkung:** Die Unity-Zahlen stammen aus dem Training (mit Exploration, Stil und Grösse zufällig gemischt), die Python-Zahlen aus einem getrennten Test mit festen Zufallszahlen. Sie sind deshalb nur in der Tendenz vergleichbar.

Eine Aufnahme des ersten Laufs als Zeitraffer (62 s, mit eingeblendetem Fortschritt) liegt in `recordings/offen_v1/Zeitraffer_offen_v1.mp4`, ein kurzer Ausschnitt aus Lauf 2 in `recordings/realistisch_v1/` (nicht im Repo, zu gross).

### Vergleich aller Verfahren mit demselben Modell

Alle Verfahren im Test mit dem kalibrierten Modell vom Dezember (offener Raum), 15 Stile, 150 Test-Episoden pro Notlage, Fluchtquote in % (`python vergleich.py --kalibriert`):

| Stil | Zufall | Monte Carlo | Q-Learning ε-greedy | Q-Learning UCB | PPO Unity (Lauf 1, Training) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Wing Tsun | 75 | 99 | 100 | 99 | 100 |
| Krav Maga | 78 | 98 | 99 | 99 | 99 |
| Ju-Jutsu | 42 | 98 | 96 | 97 | 100 |
| Alle Techniken | 24 | 99 | 94 | 95 | 100 |
| Muay Thai | 48 | 88 | 92 | 93 | 89 |
| MMA | 17 | 96 | 97 | 92 | 98 |
| Karate | 50 | 78 | 79 | 83 | 84 |
| Boxen | 26 | 59 | 80 | 79 | 79 |
| Kickboxen | 40 | 79 | 80 | 77 | 78 |
| Taekwondo | 39 | 77 | 74 | 77 | 75 |
| Ringen | 2 | 54 | 59 | 69 | 73 |
| Judo | 3 | 59 | 76 | 68 | 84 |
| BJJ | 1 | 52 | 39 | 59 | 71 |
| Aikido | 1 | 27 | 38 | 55 | 49 |
| Untrainiert | 0 | 5 | 2 | 12 | 11 |
| **Mittel** | **30** | **71** | **74** | **77** | **79** |

Alle lernenden Verfahren liegen weit über Zufall (30 %). Q-Learning mit UCB ist das beste Tabellenverfahren (77 %), Monte Carlo liegt mit gleicher Episodenzahl etwas dahinter (71 %), vor allem bei Stilen mit vielen Techniken (Aikido 27 % gegen 55 %), weil es erst am Episodenende lernt und bei vielen Aktionen mehr Episoden braucht. PPO in Unity erreicht im Mittel 79 %, sieht aber die volle Lage statt 648 Stufen und trainiert 6 Mio. Schritte über alle Stile; der Wert stammt aus dem Training, nicht aus demselben Test. Die Reihenfolge der Stile ist bei allen Verfahren fast gleich. DQN, A2C und PPO in Python werden mit `bash tools/python_vergleich.sh` ergänzt (`python vergleich.py --kalibriert` baut die Tabelle neu).


### Realismus 2: was wir zusätzlich eingebaut haben

Nach der Frage «Wie wird das Training realistischer?» haben wir vier Erweiterungen eingebaut, in C# und Python gleich (docs/MODELL.md 3e). Alle sind Schalter; ausgeschaltet rechnet die Simulation Zahl für Zahl wie vorher (geprüft).

| Erweiterung | Was sie tut | Grundlage |
| --- | --- | --- |
| **Erfahrung gemischt** | Jede Episode zieht zufällig Kurs, Fortgeschritten oder Experte. Der Agent sieht die Stufe nicht und muss eine Strategie finden, die für alle drei Gruppen trägt, statt nur für «Experte». | Zielgruppe des Kunden hat meist einen Kurstag |
| **Schrecksekunde und langsamere Reaktion** | Am Anfang erstarrt die kleinere Person zufällig 0 bis 1.5 s (Kurs), 1.0 s (Fortgeschritten), 0.5 s (Experte). Unter Stress dauern Techniken 7.5 bis 15 % länger. | Erstarren unter Bedrohung ist gut belegt; die Dauer ist eine Annahme |
| **Harter Boden** | In der Hälfte der Kämpfe ist der Boden hart (Strasse statt Matte): Ein Takedown verletzt zusätzlich, Schläge am Boden wirken 20 % stärker. | Richtung klar, Grösse Annahme |
| **Streuung unsicherer Annahmen** | Pro Episode werden Stresswirkung, Trefferquote und Takedowns des Angreifers um ±30 % gestreut; Treffer an Augen, Leiste und Kehlkopf hängen zufällig 0 bis 60 % von der Kraft ab und betäuben nur zu 40 bis 100 %. So kann sich der Agent nicht auf eine einzelne, vielleicht falsche Annahme verlassen (vgl. Reward Hacking beim Schlag ins Gesicht). | Methode: Domain Randomization |

**Wirkung (Q-Learning mit UCB, 6 Stile, kalibriert, ein Seed; `python/realismus2_vergleich.py`):**

| Stil | Experte: bisher | Experte: realistisch | Kurs: bisher | Kurs: realistisch |
| --- | ---: | ---: | ---: | ---: |
| Untrainiert | 12 % | 7 % | 12 % | 4 % |
| Boxen | 77 % | 75 % | 40 % | 28 % |
| Karate | 82 % | 74 % | 48 % | 34 % |
| Judo | 66 % | 63 % | 20 % | 11 % |
| Krav Maga | 100 % | 99 % | 92 % | 80 % |
| Wing Tsun | 99 % | 99 % | 91 % | 64 % |
| **Mittel** | **73 %** | **69 %** | **51 %** | **37 %** |

Das Modell wird strenger, vor allem nach einem Kurs (Mittel 51 → 37 %); beim Experten ändert sich wenig (73 → 69 %). Am deutlichsten verliert **Wing Tsun nach einem Kurs (91 → 64 %)**: Sobald die Wirkung von Treffern an Augen, Leiste und Kehlkopf nicht mehr sicher ist, fehlt der Vorsprung. Krav Maga hält sich besser (80 %), weil es auch Befreiungen und einfache Schläge hat. Das bestätigt Abschnitt 3d im Modell: Die Spitzenplätze hängen an der Wirkung empfindlicher Ziele, und genau die muss der Expertencheck klären. Ein Seed pro Zelle: Unterschiede unter etwa 10 Prozentpunkten sind nicht sicher.

**Noch nicht eingebaut, weil es Menschen oder Daten braucht:** Expertencheck mit Trainerinnen und Trainern (Fragebogen fertig, `docs/EXPERTENCHECK.md`) und Ivans Strichliste aus Wettkampfvideos (`tools/kalibrierung/wettkampf_statistik.py`), die echte Trefferquoten pro Stil und Technik liefert. Ivans Videobewegungen ändern nur die Darstellung, nicht das Training.

## Ethik und Verantwortung

Unser System soll Menschen schützen, nicht Gewalt optimieren. Diese Haltung ist an fünf Stellen im System selbst eingebaut, nicht nur im Text beschrieben.

1. **Flucht statt Sieg:** Der Agent wird für Entkommen belohnt, nicht dafür, den Angreifer zu verletzen. Kampfunfähigkeit gibt nur einen kleinen Bonus (+0.3), die Flucht +1.0.
2. **Verhältnismässigkeit:** Der Kursplaner schliesst Augen stechen, Beissen und Kopfstoss aus. Sie können bleibende Verletzungen verursachen, und ein Arbeitgeber kann sie seinem Personal nicht beibringen. Notwehr muss verhältnismässig sein. Ein Grenzfall ist der Stoss gegen den Kehlkopf, den der Kursplaner im Modell vom Dezember wählt (siehe Ergebnisse): Er kann lebensgefährlich sein. Der Kursplan ohne ihn ist ebenso gut.
3. **Deeskalation zuerst:** Der Kursplan ergänzt bestehende Deeskalationskurse für den Notfall. Er ersetzt sie nicht.
4. **Mensch entscheidet:** Ein Selbstschutz-Trainer prüft jeden Kursplan, bevor er unterrichtet wird. Das System gibt eine begründete Empfehlung, keine Anweisung.
5. **Keine falsche Sicherheit:** Die Zahlen gelten für ein Modell. Wer «99 % Flucht» liest, darf das nicht als Garantie verstehen. Deshalb stehen die Grenzen in jedem Ergebnis.

**Missbrauchsrisiko:** Das System lernt nur, sich aus Griffen zu befreien und wegzukommen. Es bewertet keine Angriffe und gibt keine Anleitung, jemanden zu verletzen. Die Techniken sind abstrakt modelliert (Treffer ja/nein, Wirkung als Zahl) und keine Bewegungsanleitungen.

**Fairness:** Wir modellieren bewusst die körperlich unterlegene Person, weil sie in solchen Situationen am meisten gefährdet ist. Die Simulation legt dabei **kein Geschlecht** fest: Es geht um eine kleinere, schwächere Person gegen eine grössere, kräftigere, egal welchen Geschlechts. Wo Studien Frauen und Männer vergleichen (Kraft, Opferbefragung), nutzen wir sie nur als Datenquelle für typische Grössen- und Kraftunterschiede. Die Annahmen zu Kraftunterschieden stützen sich auf Studien und sind in `docs/KALIBRIERUNG.md` belegt.

## Grenzen und Ausblick

Die wichtigste Grenze: Alle Ergebnisse gelten für unser Simulationsmodell, nicht für echte Kämpfe. Ein Pilotkurs mit echten Teilnehmenden müsste zeigen, ob der Kursplan wirkt.

- **Modellannahmen bestimmen das Ergebnis:** Wie stark eine Technik wirkt, haben wir festgelegt oder aus Daten abgeleitet. Ein Beispiel ist der Schlag ins Gesicht (siehe Ergebnisse): Er wirkt im Modell unabhängig von der Grösse und ist deshalb sehr stark.
- **Der Agent nutzt Schwächen des Modells aus:** Ein RL-Agent findet jede Lücke in den Spielregeln. Ein erster Lauf lernte, den Angreifer endlos zu schlagen statt zu fliehen, bis wir den Diskont auf Simulationszeit umgestellt haben.
- **Was jetzt drin ist, aber geschätzt bleibt:** Stress, Erfahrung, Verletzungen, Angreifer-Typen und Kleidungsgriffe (docs/MODELL.md 3c), seit 7.12. auch Schrecksekunde, harter Boden und gestreute Annahmen (Realismus 2, MODELL.md 3e). Den engen Gang haben wir entfernt. Die Richtung stützen Studien, die genauen Grössen sind Annahmen und werden in der Sensitivitätsanalyse variiert. Ein wichtiger Befund: **Die Erfahrung wirkt stärker als der Stil.** Nach einem Kurs liegen fast alle Stile kaum über «untrainiert», nur einfache Techniken gegen empfindliche Ziele helfen deutlich. Im Kursplaner zeigt sich das deutlich: Nach einem Kurstag bringt der Ellbogen allein nur noch 54 % statt 87 %, vorne liegen Kniestoss und Kehlkopfstoss (siehe Ergebnisse).
- **Die Spitzenplätze von Krav Maga und Wing Tsun hängen an einer Annahme:** wie stark Treffer an Augen, Leiste und Kehlkopf wirken. Dass sie unabhängig von der Grösse wirken, spielt dagegen kaum eine Rolle (Test in `docs/EMPFINDLICHE_ZIELE.md`). Bei halber Wirkung bleiben die beiden vorne, bei einem Viertel liegt Karate vorne. Genau diese Frage stellen wir im Expertencheck. Auch der Kehlkopfstoss im Kursplan hängt an dieser Annahme.
- **Python und Unity rechnen bei einigen Techniken verschieden.** Daten und Rechenregeln sind gleich übersetzt (geprüft), trotzdem bewertet Python einzelne Techniken höher als Unity: Haken und Leberhaken um 30 bis 40 Prozentpunkte, Ellbogen und Brücke/Rolle um 5 bis 13. Die Ursache ist offen; klären lässt sie sich nur mit einem Lauf in C# (`docs/ERGEBNISSE_DEZEMBER.md`, Abschnitt 3). Bis dahin gelten die Python-Zahlen für Boxen und die Reihenfolge Ellbogen vor Kniestoss im Kursplan als unsicher.
- **Der Kursplaner streut.** Q-Learning mit 2'000 Episoden ergibt für denselben Kurs je nach Trainingslauf 61 bis 96 %. Die Auswahl (2 Läufe) und die Nachprüfung (3 Läufe) sind darum nur auf etwa ±5 Prozentpunkte genau; Kurse, die weniger als etwa 10 Punkte auseinanderliegen, sind nicht sicher verschieden. Abhilfe: mehr Trainingsläufe pro Kandidat (dauert entsprechend länger) oder ein stabileres Verfahren wie PPO.
- **Einzelne Läufe können sogar unter Zufall landen.** `tools/QLearningEinfach.cs` (20'000 Episoden, ε-greedy, ein Seed, Stand 11.12.) ergab für Ju-Jutsu 40 % gegen 53 % Zufall, während derselbe Stil mit Python und UCB 97 % erreicht. Ein einzelner Lauf ist darum nie die Antwort; die Ranglisten im Bericht mitteln über mehrere Seeds oder nutzen UCB.
- **Was fehlt:** Waffen, mehrere Angreifer, Zuschauer und Hilfe von aussen. Ausserdem beginnt jede Episode schon im Griff oder unter Schlägen; die Phase davor (Gefahr erkennen, früh weggehen), die laut Forschung am meisten schützt, ist nicht modelliert. Darum hilft «nur weglaufen» in der Simulation nie.
- **Zufallsschwankungen:** Ergebnisse schwanken zwischen Trainingsläufen um einige Prozentpunkte. Wir mitteln deshalb über mehrere Seeds.
- **Vorfallzahlen sind Annahmen:** Die Anteile der Notlagen pro Berufsgruppe haben wir geschätzt. Beim echten Kunden kommen sie aus seiner Vorfallstatistik.

**Ausblick:**

- **Von der Einsicht zur Trainingsempfehlung.** Heute zeigen die Ergebnisse, was *im Modell* wirkt. Nach Expertencheck und Pilotkurs lässt sich daraus eine Trainingsempfehlung mit Bedingungen machen: ein begründeter Vorschlag für Trainerinnen und Trainer, kein fertiger Lehrplan. Schon jetzt am belastbarsten (bleibt auch, wenn die Annahmen ±20–50 % falsch sind): wenige Techniken gut üben statt vieler; einfache Techniken zuerst (Kniestoss, Handballen, Daumen-Griff lösen, Gewicht senken), weil sie auch nach einem kurzen Kurs und unter Stress funktionieren; befreien und sofort fliehen statt weiterkämpfen; Training wirkt mehr als die Wahl des Stils. Einen bestimmten Kampfstil empfehlen wir bewusst nicht, solange die Wirkung von Treffern an Augen und Leiste offen ist.
- **Ivans Strichliste übernehmen:** echte Trefferquoten und Zeiten pro Stil und Technik aus Wettkampfvideos, wo genug Fälle gezählt sind (mit 95-%-Bereich). Einschränkung: Augen, Leiste und Kehlkopf sind im Wettkampf verboten, dafür gibt es keine Daten.
- **Annäherung vor dem Kontakt modellieren:** eine Notlage, die auf Abstand beginnt, damit Erkennen und frühe Flucht zählen.
- **Mehrere Angreifer:** braucht eine Simulation mit mehr als einem Gegner und ist für dieses Projekt zu gross.
- **Expertencheck durchführen** (`docs/EXPERTENCHECK.md`): Fragebogen und Ablauf für Trainerinnen und Trainer aus 13 Stilen sind fertig. Die Antworten fliessen direkt in die Annahmen (Komplexität, Stärken, Kraftabhängigkeit) und die Rangliste wird neu gerechnet.
- **Echte Physik als nächster Schritt, bewusst nicht jetzt.** Statt Treffer als Zahl zu würfeln, könnten Körper mit Masse, Gelenken und Muskeln simuliert werden (z. B. Unity Physics mit Ragdolls oder ein Muskel-Skelett-Modell wie OpenSim). Wir haben das geprüft und verschoben: (1) Ein physikalischer Kampf braucht für jede Technik einen eigenen Bewegungs-Controller, der selbst erst gelernt werden muss. Das ist ein Forschungsprojekt für sich (Beispiele aus der Forschung brauchen Tage auf vielen Grafikkarten). (2) Training würde von Minuten auf Tage wachsen, weil jede Episode Tausende Physikschritte braucht statt einer einfachen Rechnung. (3) Realistischer wird es nur, wenn auch die Physik-Parameter stimmen (Gewebe, Gelenkwiderstand, Griffkraft); dafür gibt es noch weniger Daten als für unsere Kennzahlen. (4) Für die Frage «welche Techniken soll ein Kurs lehren» reicht die abstrakte Ebene, solange ihre Annahmen geprüft sind. Sinnvoll wäre echte Physik für einzelne Fragen, etwa ob ein bestimmter Hebel bei 1.8-fachem Gewicht noch mechanisch funktioniert.
- Pilotkurs mit einem Kunden und Vorher-nachher-Messung (Sicherheitsgefühl, Vorfälle mit Verletzung, Ausfalltage).
- Lernaufwand pro Technik berücksichtigen: Ein Kniestoss ist schneller gelernt als ein Hüftwurf.
- PPO-Agent für die Kursauswahl nutzen, sobald das Training durchgelaufen ist, und mit dem Q-Learning-Ergebnis vergleichen.
- Modellbasiertes RL (Woche 11): aus echten Vorfallberichten ein Modell der Notlagen lernen.

## Lessons learned

Was wir aus dem Projekt mitnehmen, fachlich und für die Arbeitsweise:

| # | Was passiert ist | Was wir daraus gelernt haben |
| --- | --- | --- |
| 1 | **Reward Hacking:** Ein früher Agent lernte, den Angreifer endlos zu schlagen statt zu fliehen. Lange Techniken wurden kaum bestraft, weil Diskont und Zeitstrafe pro Entscheidung statt pro Zeit galten. | Der Agent optimiert genau den Reward, nicht unser Ziel. Diskont und Strafe hängen jetzt an der Simulationszeit. Jede Reward-Änderung prüfen wir am Verhalten, nicht nur an der Kurve. |
| 2 | **Der Agent findet die stärkste Annahme sofort:** Mit dem Schlag ins Gesicht wählte der Kursplaner diese eine Technik für alle Berufsgruppen (99 %), weil sie im Modell nicht von der Grösse abhing. | Ein RL-Ergebnis zeigt zuerst, wo das Modell zu optimistisch ist. Darum Sensitivitätsanalysen und der Test, ob die Spitzenplätze an Augen, Leiste und Kehlkopf hängen. |
| 3 | **DQN versagte zuerst (5 %, schlechter als Zufall).** Ohne Maske überschätzte es den Wert unerlaubter Aktionen. | Bekannte Schwächen aus dem Unterricht (Überschätzung bei DQN) treten wirklich auf. Maske in der Beobachtung und Double DQN haben es gelöst. |
| 4 | **Mehr Techniken lernen nicht automatisch besser.** Softmax fiel bei Stilen mit vielen Techniken weit zurück, UCB nicht. Monte Carlo brauchte bei vielen Aktionen mehr Episoden. | Die Wahl der Exploration hängt vom Aktionsraum ab. UCB probiert jede erlaubte Technik mindestens einmal und war bei uns am robustesten. |
| 5 | **Die Auswahl überschätzt sich selbst.** Der Kursplaner wählt aus rund 50 Kandidaten den besten und erwischt dabei auch Zufallstreffer (Auswahl 95–96 %, Nachprüfung 83–92 %). | Jedes Ergebnis mit neuen Zufallszahlen nachprüfen. Unterschiede unter etwa 10 Prozentpunkten zwischen Kursen sind nicht sicher. |
| 6 | **Einzelne Trainingsläufe streuen stark** (derselbe Kurs: 68–96 %). | Immer über mehrere Seeds mitteln und die Streuung angeben. Eine Zahl ohne Streuung ist keine Aussage. |
| 7 | **Zwei Simulationen laufen auseinander.** Die Python-Kopie bewertet Haken und Ellbogen um bis zu 30–40 Punkte anders als Unity, obwohl Daten und Regeln gleich übersetzt sind. | Eine einzige Simulation sollte die Quelle der Ergebnisse sein. Bei uns rechnet Python die Ergebnisse, Unity zeigt sie. Die Abweichung nennen wir offen als Grenze. |
| 8 | **Ergebnisse wurden nicht mehr nachrechenbar.** Am 7.12. haben wir den engen Gang entfernt. Danach ergaben dieselben Befehle andere Zahlen als die Tabellen vom 4.12. | Jede Tabelle braucht Befehl, Code-Stand und Paketversionen. Wir haben die alten Stände mit Git-Tags markiert und die Versionen festgehalten (siehe «Reproduzierbarkeit»). |
| 9 | **Werkzeug-Versionen kosten Zeit.** ML-Agents stürzte mit PyTorch 2.9 beim ersten Speichern ab (neuer ONNX-Export), auf dem Mac brauchte es alte grpcio- und setuptools-Versionen. | Versionen früh festschreiben und in einem Skript einrichten (`tools/abschlusstraining.sh`), statt sie bei jedem Rechner neu zu suchen. |
| 10 | **Die Zielgruppe verändert die Antwort.** Mit der Erfahrung «Experte» liegt der Ellbogen vorne, nach einem Kurstag einfache Techniken wie der Kniestoss. Die Erfahrung wirkt stärker als die Wahl des Kampfstils. | Die Simulation muss zur Frage des Kunden passen. Für Personal mit einem Kurstag zählt die Rechnung mit «Kurs», nicht die mit «Experte». |
| 11 | **Viel Aufwand floss in die Darstellung** (Motion Capture, MakeHuman-Figuren, Treffer-Physik). Sie macht die Demo anschaulich, ändert aber kein Ergebnis. | Früher festlegen, was die Frage beantwortet und was nur zeigt. Die Kernarbeit liegt im Modell, im Reward und in der Auswertung. |

## Präsentation (ca. 10 Minuten, Video)

Die Präsentation wird als Video aufgezeichnet (Teams-Call, geteilter Bildschirm, Gesichter rechts im Bild). Aufbau nach den Vorgaben des Dozenten, erzählt als Geschichte eines Kunden: «Ein Spital fragt, was es seinem Pflegepersonal an einem Kurstag beibringen soll.»

| Teil | Zeit | Inhalt | Material |
| --- | --- | --- | --- |
| 1. Probleme / Pain | 1.5 Min. | Pflegepersonal, ÖV, Detailhandel und Security erleben Aggression; für Selbstschutz gibt es wenige Stunden Kurszeit; die Technikwahl folgt heute dem Bauchgefühl des Kursanbieters. | Business Case |
| 2. Entscheidungsbaum | 1.5 Min. | Vom Pain über sechs Fragen zu RL, Simulation, modellfreien Verfahren und zum Kursplaner. | `docs/entscheidungsbaum.png` |
| 3. Was haben wir gemacht | 2.5 Min. | Das Problem als MDP (Zustand, Aktionen, Reward, γ); Simulation mit echten Daten; Q-Learning, Monte Carlo, DQN, A2C, PPO. Video: untrainierter gegen trainierten Agenten in Unity. | MDP-Tabelle, Unity-Aufnahme |
| 4. Was haben wir herausgefunden | 2.5 Min. | Kursplan für Personal nach einem Kurstag; Erfahrung wirkt stärker als der Stil; Lernkurven und Vergleich der Verfahren. | Kursplan-Tabelle, `docs/training/vergleich.png` |
| 5. Lessons learned | 1.5 Min. | Reward Hacking, Auswahl überschätzt sich, Streuung, Reproduzierbarkeit. | Tabelle «Lessons learned» |
| Abschluss | 0.5 Min. | Grenzen und Ethik: Modell statt Realität, verhältnismässige Techniken, Trainer entscheidet, Pilotkurs als nächster Schritt. | |

**Vorbereitung:**

- [ ] Trainierte Modelle (`results/offen_v1/SelfDefense.onnx`, `results/realistisch_v1/SelfDefense.onnx`) nach `models/` kopieren, einchecken und in der Demo-Szene zuweisen
- [ ] Unity-Aufnahmen vorab erstellen (untrainiert mit *Heuristic Only*, trainiert mit *Inference Only*), statt live zu zeigen
- [ ] Folien mit den Zahlen aus diesem Bericht; bei jeder Zahl wissen, aus welcher Tabelle sie stammt
- [ ] Probedurchlauf mit Stoppuhr (Ziel: 10 Minuten)

## Reproduzierbarkeit

Alle Zufallsstarts sind fest (Seeds in den Skripten). Mit demselben Code-Stand und denselben Paketversionen ergeben die Befehle exakt dieselben Zahlen.

**Umgebung:**

| Teil | Version |
| --- | --- |
| Python-Auswertung (`python/`) | Python 3.10.12, Pakete aus `python/requirements-lock.txt` (gymnasium 1.4.0, stable-baselines3 2.9.2, sb3-contrib 2.9.2, torch 2.14.1, numpy 2.2.6) |
| C#-Werkzeuge (`tools/*.cs`) | Mono (`mcs`, `mono`), Befehle im README |
| Unity-Training und Demo | Unity 6000.6.7f1, ML-Agents 4.0.0 (eingebettet), `mlagents==1.1.0` mit Python 3.10.12, Einrichtung über `tools/abschlusstraining.sh` |

**Welche Zahl woher kommt:** Das Modell hat sich während des Projekts verändert (Katalog, Realismus, offener Raum). Ältere Tabellen lassen sich deshalb nur mit dem Code-Stand von damals nachrechnen. Diese Stände sind mit ihrem Commit angegeben (lokal zusätzlich als Tag): `git checkout <commit>`, Befehl ausführen, danach `git checkout main`.

| Ergebnis im Bericht | Code-Stand | Befehl | Dauer |
| --- | --- | --- | --- |
| Vergleich aller Verfahren (kalibriert, offener Raum) | aktueller Stand | `bash tools/python_vergleich.sh` | 1–1.5 h |
| Kursplan für Personal nach einem Kurstag, ohne Kehlkopfstoss (Nachprüfung) | aktueller Stand | `python kursplan_nachpruefung.py --erfahrung Kurs --ohne FaceStrike,ThroatStrike --kurs KneeGroin,BridgeRoll --kurs KneeGroin,BridgeRoll,FingerPeel,ChokeDefense` → `docs/KURSPLAN_KURSTAG.md` | 3 Min. |
| Abschlusstraining in Unity (`offen_v1`, `realistisch_v1`) | Configs `config/selfdefense_ppo_offen.yaml`, `config/selfdefense_ppo_realistisch.yaml` | `bash tools/abschlusstraining.sh` bzw. `bash tools/abschlusstraining.sh realistisch_v1 config/selfdefense_ppo_realistisch.yaml` | je ca. 75 Min. |
| Realismus 2 (Tabelle «Wirkung») | Commit `d1bece1` | `python realismus2_vergleich.py` | – |
| Monte Carlo gegen Q-Learning nach Grösse | Commit `fd0f735` | `python montecarlo.py --vergleich --calibrated --seeds 2` | – |
| Exploration ε-greedy / Softmax / UCB, Kursplaner «Experte» und «Kurs» (Modell mit engem Gang) | Tag `ergebnisse-2026-12-04` (Commit `ac1086c`) | `python qlearning.py --style alle --explore ucb` (bzw. `epsilon`, `softmax`); `python kursplaner.py --ohne FaceStrike` (Varianten in `docs/ERGEBNISSE_DEZEMBER.md`) | 15 Min. bzw. 15–80 Min. |
| Kursplan in C#, altes Modell | Tag `ergebnisse-2026-11-26` (Commit `970278f`) | `mono kursplaner.exe alle 5 FaceStrike` | 20–30 Min. |
| Rangliste der Stile mit 3 Seeds, altes Modell (`analysis/results/`) | Tag `ergebnisse-2026-11-11` (Commit `1589fe6`) | `mono qlearn.exe analysis/results/qlearning_seed1 100000 x 0 1` (Seeds 1–3) | mehrere Stunden |

**Selbst nachgeprüft (11.12.2026):** `python qlearning.py --style Karate --explore ucb --calibrated` ergibt mit dem aktuellen Stand 50 % → 83 %, wie in der Tabelle «Vergleich aller Verfahren». `python qlearning.py --style Karate --explore epsilon` ergibt mit dem Tag `ergebnisse-2026-12-04` (Commit `ac1086c`) 52 % → 82 %, wie in `docs/ERGEBNISSE_DEZEMBER.md`; mit dem aktuellen Stand 57 % → 93 % (offener Raum statt enger Gang). Die Nachprüfung des Kursplans nach einem Kurstag ergibt bei zwei Läufen dieselben Zahlen. Alle Python-Verfahren (Q-Learning, Monte Carlo, DQN, A2C, PPO) laufen mit `requirements-lock.txt` unter Python 3.10.12.

**Nicht exakt reproduzierbar:** Das PPO-Training in Unity läuft mit 16 Arenen parallel; die Reihenfolge der Erfahrungen und damit die Zahlen schwanken leicht zwischen Läufen. Die trainierten Modelle (`.onnx`) sind deshalb das eigentliche Ergebnis und gehören ins Repo (`models/`).

## Projektprotokoll

| Datum | Was wir gemacht haben | Warum |
| --- | --- | --- |
| 28.10. | Grundgerüst in Unity ML-Agents: Kampfmodell in C#, Agent mit Action Masking, 15 Kampfstile, sechs Notlagen, Figuren und Live-Statistik | Idee: Wie befreit sich eine kleinere Person aus Notlagen? Unity für Training mit PPO und eine anschauliche Demo |
| 11.11. | Q-Learning ohne Unity für alle 15 Stile (3 Seeds), Lernkurve, Rangliste, Sensitivität | Bezug zum Unterricht (FrozenLake, Woche 6/7); erste belastbare Ergebnisse; Reward Hacking entdeckt und behoben |
| 26.–27.11. | Kursplaner pro Berufsgruppe; Kalibrierung mit Kraftstudien, UFC-Statistik und Motion Capture; Python-Version mit Gymnasium und Stable-Baselines3; Projektbericht | Business Case für Arbeitgeber; realistischere Umgebung; Werkzeuge wie in der Coding-Session (Woche 10) |
| 3.–4.12. | Katalog mit 59 echten Techniken, Stärken pro Stil, Realismus (Stress, Erfahrung, Angreifer-Typen, Verletzungen), Validierung gegen eine Opferbefragung, Fragebogen für den Expertencheck, neutrale Bezeichnungen; Kursplan neu gerechnet, auch für Personal nach einem Kurstag | Die Ergebnisse hingen zu stark an groben Annahmen |
| 7.12. | Offener Raum statt engem Gang; Abschlusstraining PPO in Unity (2 Läufe à 6 Mio. Schritte); Monte Carlo und A2C selbst geschrieben; Realismus 2 (Schrecksekunde, harter Boden, gestreute Annahmen) | Endmodell für die Demo; alle Verfahren aus dem Unterricht vergleichen |
| 10.–11.12. | Vergleich aller Verfahren mit demselben kalibrierten Modell; Entscheidungsbaum; Lessons learned; Reproduzierbarkeit (Git-Tags, feste Paketversionen, vollständiges Vergleichsskript); Kursplan für Personal nach einem Kurstag mit dem aktuellen Modell | Vorgaben für Präsentation und Bericht |

## Anhang: Dateien und Befehle

| Datei | Zweck |
| --- | --- |
| `Assets/SelfDefenseRL/Scripts/CombatSimulation.cs` | Kampfsimulation (Umgebung), von allen Lernwegen genutzt |
| `Assets/SelfDefenseRL/Scripts/DefenderAgent.cs` | PPO-Agent in Unity: Beobachtungen, Action Masking, Rewards |
| `Assets/SelfDefenseRL/Scripts/TechniqueLibrary.cs` | 59 Techniken (ursprünglicher Katalog: 27) und die Stil-Tabelle (15 Stile) |
| `config/selfdefense_ppo.yaml` | PPO-Hyperparameter |
| `tools/QLearning.cs` | ausführliches Q-Learning mit 3 Seeds, Ergebnisse in `analysis/results/` |
| `tools/QLearningEinfach.cs` | einfaches Q-Learning zum Erklären (ε-greedy, Softmax, UCB) |
| `tools/Kursplaner.cs` | Business-Anwendung: Kursplan pro Berufsgruppe |
| `python/` | dieselbe Simulation als Gymnasium-Umgebung, Q-Learning, DQN, PPO, Kursplaner |
| `tools/python_vergleich.sh` | rechnet die Tabelle «Vergleich aller Verfahren» komplett neu |
| `python/requirements-lock.txt` | getestete Paketversionen für reproduzierbare Ergebnisse |
| `python/kursplan_nachpruefung.py`, `docs/KURSPLAN_KURSTAG.md` | Nachprüfung fester Kurse in 3 Minuten; Kursplan für Personal nach einem Kurstag |
| `tools/zeichne_entscheidungsbaum.py` | Entscheidungsbaum als Grafik (`docs/entscheidungsbaum.png`, `.svg`) |
| `docs/MODELL.md`, `docs/KALIBRIERUNG.md` | Modellannahmen und Datenquellen |

**Befehle** (im Ordner `RLFighting`):

```bash
S=Assets/SelfDefenseRL/Scripts
L="$S/Enums.cs $S/TechniqueLibrary.cs $S/CombatSimulation.cs $S/Calibration.cs $S/CalibrationData.Ufc.cs $S/CalibrationData.Mocap.cs"

# einfaches Q-Learning (ca. 1-2 Min.)
mcs -out:qlearn_einfach.exe tools/QLearningEinfach.cs $L
mono qlearn_einfach.exe 20000 epsilon
python3 analysis/plot_qlearning.py analysis/qlearning/epsilon

# Kursplaner (ca. 30 Min. für alle Berufsgruppen)
mcs -main:Kursplaner -out:kursplaner.exe tools/Kursplaner.cs tools/QLearningEinfach.cs $L
mono kursplaner.exe                  # alle Berufsgruppen, 5 Techniken
mono kursplaner.exe alle 5 FaceStrike   # Sensitivität: ohne Schlag ins Gesicht

# PPO in Unity
mlagents-learn config/selfdefense_ppo.yaml --run-id=alle_stile_v1 --resume
```

**Python-Version** (im Ordner `RLFighting/python`, Anleitung in `python/README.md`):

```bash
python3.10 -m venv .venv && source .venv/bin/activate
pip install -r requirements-lock.txt   # getestete Versionen (requirements.txt: nur Mindestversionen)
python qlearning.py --style alle            # Q-Learning, alle Stile
python train.py --algo ppo --style alle     # PPO
python train.py --algo dqn --style alle     # DQN
python vergleich.py                         # Grafiken in results/
python kursplaner.py --ohne FaceStrike      # Kursplan pro Berufsgruppe
python kursplaner.py --ohne FaceStrike,ThroatStrike   # ohne Kehlkopfstoss
python kursplaner.py --ohne FaceStrike --erfahrung Kurs  # Personal nach einem Kurstag
```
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

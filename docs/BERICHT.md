# RLFighting – Projektbericht

Datengestützte Selbstschutz-Trainings für Berufsgruppen mit Aggressionsrisiko

Stand: 27. November 2026, Ergebnisse in Python am 4. Dezember 2026 mit dem Modell vom Dezember neu gerechnet (`docs/ERGEBNISSE_DEZEMBER.md`) · Kopie des Online-Berichts: https://claude.ai/artifact/6KYNCDy6Zj8LvNM8nm3tvf
(Die Grafiken sind nur im Online-Bericht. Wer dort weiterschreibt, muss diese Datei neu exportieren.)

## Management Summary

Wir zeigen, wie ein Arbeitgeber mit Reinforcement Learning einen kurzen, gezielten Selbstschutz-Kurs für sein Personal planen kann. Ein RL-Agent lernt in einer Simulation, sich als körperlich unterlegene Person aus sechs typischen Notlagen zu befreien und zu fliehen. Unser *Kursplaner* nutzt den Agenten, um für eine Berufsgruppe die Techniken zu finden, die am meisten bringen.

Im Modell vom Dezember 2026 (59 Techniken, Stress, kampferfahrene Angreifer) heben zwei Techniken, Ellbogenschlag und Brücke/Rolle, die Fluchtquote für alle vier Berufsgruppen von 13 bis 23 % auf rund 87 %. Eine bis zwei weitere Techniken bringen 90 bis 93 %. Im alten, weniger strengen Modell waren es mit zwei Techniken 97 bis 98 %. Für Personal nach einem Kurstag wählt der Kursplaner einfachere Techniken (Kniestoss statt Ellbogen) und kommt auf 77 bis 87 %. Diese Zahlen sind in Python gerechnet; die Bestätigung in Unity steht noch aus. Wir lösen das Problem mit den Verfahren aus dem Unterricht: Q-Learning mit ε-greedy, Softmax und UCB sowie PPO in Unity. Die Ergebnisse gelten für ein Modell und müssten in einem Pilotkurs bestätigt werden.

## Business Case

Unser Kunde ist ein Arbeitgeber, dessen Personal im Alltag mit Aggression rechnen muss: Spitäler und Heime, Verkehrsbetriebe, Sicherheitsfirmen, Detailhandel. Diese Firmen schulen ihre Leute in Deeskalation und oft auch in Selbstschutz. Für den Selbstschutz gibt es meist nur wenige Stunden Kurszeit.

**Das Problem:** Welche Techniken in diese knappe Zeit gehören, entscheidet heute meist der Kursanbieter nach Erfahrung und eigenem Kampfstil. Ob die Auswahl zu den Notlagen passt, die beim Kunden wirklich vorkommen, prüft niemand systematisch.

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
| Zustand s | PPO: 47 Werte (Szenario, Stil, Grössen- und Kraftverhältnis, Gesundheit, Griff, Zustand des Angreifers, Abstand, Wand, Zeit). Q-Learning: 648 Stufen (Griff × Abstand × Gesundheit × Angreifer × Wand × Boden) |
| Aktion a | Technik (28 inkl. «nichts tun») und bei PPO zusätzlich Bewegung (5) |
| Übergang P(s′\|s,a) | die Simulation, zufällig (Treffer gelingt oder nicht); der Agent kennt sie nicht |
| Episode | endet bei Flucht (≥ 3 m frei), Niederlage oder nach 30 s |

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

**Vergleich der drei Explorationsarten** (alle 15 Stile, `python/qlearning.py`, Modell vom Dezember 2026, 5'000 Trainings-Episoden pro Stil, Test mit 150 Episoden pro Notlage; volle Tabelle in `docs/ERGEBNISSE_DEZEMBER.md`):

| Strategie | Idee | Fluchtquote im Mittel | bester Stil-Wert bei | im alten Modell (27. Nov.) |
| --- | --- | ---: | ---: | ---: |
| UCB | probiert gezielt, was selten getestet wurde | 73 % | 12 von 15 Stilen | 69 % |
| ε-greedy | probiert mit Wahrscheinlichkeit ε zufällig | 68 % | 3 von 15 Stilen | 65 % |
| Softmax | probiert vor allem, was schon gut bewertet ist | 45 % | 0 von 15 Stilen | 51 % |
| Zufall (zum Vergleich) | – | 31 % | | 26 % |

UCB lernt am besten, in beiden Modellen. UCB probiert jede erlaubte Technik in jeder Lage mindestens einmal aus und übersieht so auch seltene, aber rettende Techniken. Softmax fällt bei Stilen mit vielen Techniken weit zurück (Wing Tsun 21 %, alle Techniken 29 %, Ju-Jutsu 31 %), bei Stilen mit wenigen hält es mit (Boxen 72 %, Krav Maga 93 %). Mit dem grösseren Katalog verteilt Softmax die Versuche auf zu viele mittelmässige Techniken und legt sich auf frühe Schätzungen fest. Pro Stil und Verfahren ist es ein Trainingslauf: Unterschiede unter etwa 5 Prozentpunkten sind nicht sicher.

**PPO in Unity (Woche 9/11):** Ein neuronales Netz (2 × 256 Neuronen) ist die Policy π(a|s,θ). PPO ist ein Actor-Critic-Verfahren: Der Actor wählt die Aktion, der Critic schätzt, wie gut die Lage ist. Es baut auf REINFORCE aus Woche 9 auf. Zwei Ergänzungen machen das Lernen stabiler: Jedes Update darf die Policy nur begrenzt ändern (Clip ε = 0.2), und der Vorteil mischt Monte Carlo und TD (λ = 0.95). Weitere Werte: γ = 0.99, Lernrate 3·10⁻⁴, Update nach 10'240 Schritten, 16 Arenen parallel. Optional gibt es Curriculum Learning: Der Angreifer wird schrittweise grösser.

**Bezug zu den Kurswochen:**

| Woche | Thema | Wo im Projekt |
| --- | --- | --- |
| 1 | Agent–Umwelt-Schleife, Policy, Value, Reward, Diskont | `DefenderAgent.cs`, Reward-Tabelle, γ in Config und Code |
| 3/4 | modellfrei: wertbasiert vs. policy-basiert; Monte Carlo | Q-Learning und PPO; λ = 0.95 mischt MC und TD |
| 6 | MDP, Temporal Difference, Q-Learning | Zustand, Aktionen, Simulation; Q-Update in beiden Q-Learning-Dateien |
| 7 | FrozenLake, Markov-Eigenschaft, Erfolgsrate über viele Episoden | erweiterter Zustand (Griff, Angreifer, Wand); Test mit eigenen Seeds |
| 9 | REINFORCE mit neuronaler Policy, Deep Q-Learning | PPO als Weiterentwicklung von REINFORCE; DQN mit Maske und Double DQN (`python/train.py`) |
| 10 | Gymnasium: reset, step, terminated, truncated | Gymnasium-Umgebung `python/selfdefense/env.py` |
| 11 | Actor-Critic, Exploration (ε-greedy, Softmax, UCB), modellbasiertes RL | PPO; drei Explorationsarten; Abgrenzung: Kalibrierung ändert die Umgebung, nicht den Agenten |

Value Iteration (Dynamic Programming) setzen wir nicht um. Sie braucht ein bekanntes Modell P(s′|s,a), und das hat unser Agent nicht.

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

**Nach einem Kurstag statt als Experte:** Die Tabelle rechnet wie Unity mit der Erfahrung «Experte». Mit der Erfahrung «Kurs» (`--erfahrung Kurs`) ändert sich der Kurs deutlich. Der Ellbogen bringt allein nur noch 54 % statt 87 %; vorne liegen einfache Techniken gegen empfindliche Ziele, Kehlkopfstoss und Kniestoss (je rund 75 %). Der Kurs Kehlkopfstoss, Brücke/Rolle, Nikyo, Kimura gegen Umklammerung kommt in der Nachprüfung auf 77 bis 87 %. Ohne Kehlkopfstoss ist der Kurs Kniestoss, Brücke/Rolle, Finger aufhebeln, Würgegriff aufreissen gleich gut (77 bis 87 %). Mit allen Techniken sind es nur 65 bis 81 %. Schwach bleiben die Umklammerung von hinten und der Boden (je rund 50 %). Weil Kniestoss und Kehlkopfstoss in Python und Unity gleich rechnen, hängt dieser Kurs nicht an der offenen Abweichung beim Ellbogen. Für den Kunden ist das die passendere Rechnung, weil sein Personal einen Kurstag hat, keine Jahre Training.

**Passende Kampfstile:** Für alle vier Berufsgruppen liegen Krav Maga, Wing Tsun und Ju-Jutsu vorne (95 bis 98 %; Q-Learning mit UCB, gewichtet nach den Notlagen jeder Berufsgruppe). Diese Stile haben Techniken für alle Notlagen, auch am Boden. Dahinter folgen Karate und Muay Thai (88 bis 95 %). Untrainiert kommt der Agent auf 12 bis 24 %. Die Spitze ist dieselbe wie im alten Modell.

**Sensitivität, ein wichtiger Befund über unser Modell (altes Modell):** Mit dem Schlag ins Gesicht (FaceStrike) erlaubt wählte der Kursplaner diese Technik für jede Berufsgruppe zuerst, und sie allein brachte 99 %. Der Grund: Im Modell hängt ihre Wirkung nicht von der Grösse ab, und sie ist in fünf Lagen möglich, auch am Boden. Das ist vermutlich zu optimistisch. Genau so etwas deckt RL auf: Der Agent nutzt die stärkste Annahme im Modell sofort aus (Reward Hacking). Wir zeigen deshalb den Kursplan ohne diese Technik und nennen die Annahme als offenen Punkt. Mit dem Modell vom Dezember haben wir diesen Test nicht wiederholt.

Die Zahlen der Tabelle stammen aus einer Nachprüfung mit neuen Zufallszahlen (3 Trainingsläufe, 300 Tests pro Notlage). Volle Ausgabe mit allen Varianten: `docs/ERGEBNISSE_DEZEMBER.md`, alter C#-Lauf: `analysis/kursplan/`.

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
- **Was jetzt drin ist, aber geschätzt bleibt:** Stress, Erfahrung, Verletzungen, Angreifer-Typen, enge Gänge und Kleidungsgriffe (docs/MODELL.md 3c). Die Richtung stützen Studien, die genauen Grössen sind Annahmen und werden in der Sensitivitätsanalyse variiert. Ein wichtiger Befund: **Die Erfahrung wirkt stärker als der Stil.** Nach einem Kurs liegen fast alle Stile kaum über «untrainiert», nur einfache Techniken gegen empfindliche Ziele helfen deutlich. Im Kursplaner zeigt sich das deutlich: Nach einem Kurstag bringt der Ellbogen allein nur noch 54 % statt 87 %, vorne liegen Kniestoss und Kehlkopfstoss (siehe Ergebnisse).
- **Die Spitzenplätze von Krav Maga und Wing Tsun hängen an einer Annahme:** wie stark Treffer an Augen, Leiste und Kehlkopf wirken. Dass sie unabhängig von der Grösse wirken, spielt dagegen kaum eine Rolle (Test in `docs/EMPFINDLICHE_ZIELE.md`). Bei halber Wirkung bleiben die beiden vorne, bei einem Viertel liegt Karate vorne. Genau diese Frage stellen wir im Expertencheck. Auch der Kehlkopfstoss im Kursplan hängt an dieser Annahme.
- **Python und Unity rechnen bei einigen Techniken verschieden.** Daten und Rechenregeln sind gleich übersetzt (geprüft), trotzdem bewertet Python einzelne Techniken höher als Unity: Haken und Leberhaken um 30 bis 40 Prozentpunkte, Ellbogen und Brücke/Rolle um 5 bis 13. Die Ursache ist offen; klären lässt sie sich nur mit einem Lauf in C# (`docs/ERGEBNISSE_DEZEMBER.md`, Abschnitt 3). Bis dahin gelten die Python-Zahlen für Boxen und die Reihenfolge Ellbogen vor Kniestoss im Kursplan als unsicher.
- **Der Kursplaner streut.** Q-Learning mit 2'000 Episoden ergibt für denselben Kurs je nach Trainingslauf 61 bis 96 %. Die Auswahl (2 Läufe) und die Nachprüfung (3 Läufe) sind darum nur auf etwa ±5 Prozentpunkte genau; Kurse, die weniger als etwa 10 Punkte auseinanderliegen, sind nicht sicher verschieden. Abhilfe: mehr Trainingsläufe pro Kandidat (dauert entsprechend länger) oder ein stabileres Verfahren wie PPO.
- **Was fehlt:** Untergrund, Waffen, mehrere Angreifer, Zuschauer und Hilfe von aussen.
- **Zufallsschwankungen:** Ergebnisse schwanken zwischen Trainingsläufen um einige Prozentpunkte. Wir mitteln deshalb über mehrere Seeds.
- **Vorfallzahlen sind Annahmen:** Die Anteile der Notlagen pro Berufsgruppe haben wir geschätzt. Beim echten Kunden kommen sie aus seiner Vorfallstatistik.

**Ausblick:**

- **Von der Einsicht zur Trainingsempfehlung.** Heute zeigen die Ergebnisse, was *im Modell* wirkt. Nach Expertencheck und Pilotkurs lässt sich daraus eine Trainingsempfehlung mit Bedingungen machen: ein begründeter Vorschlag für Trainerinnen und Trainer, kein fertiger Lehrplan. Schon jetzt am belastbarsten (bleibt auch, wenn die Annahmen ±20–50 % falsch sind): wenige Techniken gut üben statt vieler; einfache Techniken zuerst (Kniestoss, Handballen, Daumen-Griff lösen, Gewicht senken), weil sie auch nach einem kurzen Kurs und unter Stress funktionieren; befreien und sofort fliehen statt weiterkämpfen; Training wirkt mehr als die Wahl des Stils. Einen bestimmten Kampfstil empfehlen wir bewusst nicht, solange die Wirkung von Treffern an Augen und Leiste offen ist.
- **Expertencheck durchführen** (`docs/EXPERTENCHECK.md`): Fragebogen und Ablauf für Trainerinnen und Trainer aus 13 Stilen sind fertig. Die Antworten fliessen direkt in die Annahmen (Komplexität, Stärken, Kraftabhängigkeit) und die Rangliste wird neu gerechnet.
- **Echte Physik als nächster Schritt, bewusst nicht jetzt.** Statt Treffer als Zahl zu würfeln, könnten Körper mit Masse, Gelenken und Muskeln simuliert werden (z. B. Unity Physics mit Ragdolls oder ein Muskel-Skelett-Modell wie OpenSim). Wir haben das geprüft und verschoben: (1) Ein physikalischer Kampf braucht für jede Technik einen eigenen Bewegungs-Controller, der selbst erst gelernt werden muss. Das ist ein Forschungsprojekt für sich (Beispiele aus der Forschung brauchen Tage auf vielen Grafikkarten). (2) Training würde von Minuten auf Tage wachsen, weil jede Episode Tausende Physikschritte braucht statt einer einfachen Rechnung. (3) Realistischer wird es nur, wenn auch die Physik-Parameter stimmen (Gewebe, Gelenkwiderstand, Griffkraft); dafür gibt es noch weniger Daten als für unsere Kennzahlen. (4) Für die Frage «welche Techniken soll ein Kurs lehren» reicht die abstrakte Ebene, solange ihre Annahmen geprüft sind. Sinnvoll wäre echte Physik für einzelne Fragen, etwa ob ein bestimmter Hebel bei 1.8-fachem Gewicht noch mechanisch funktioniert.
- Pilotkurs mit einem Kunden und Vorher-nachher-Messung (Sicherheitsgefühl, Vorfälle mit Verletzung, Ausfalltage).
- Lernaufwand pro Technik berücksichtigen: Ein Kniestoss ist schneller gelernt als ein Hüftwurf.
- PPO-Agent für die Kursauswahl nutzen, sobald das Training durchgelaufen ist, und mit dem Q-Learning-Ergebnis vergleichen.
- Modellbasiertes RL (Woche 11): aus echten Vorfallberichten ein Modell der Notlagen lernen.

## Demo-Ablauf für die Präsentation

Die Demo erzählt die Geschichte eines Kunden in etwa 7 Minuten: «Ein Spital fragt, was es seinem Pflegepersonal an einem Kurstag beibringen soll.»

1. **Die Frage des Kunden (1 Min.):** Eine Folie mit der Situation: Pflegepersonal, Patient packt am Handgelenk, ein Kurstag Zeit. Welche Techniken?
2. **Vorher: der untrainierte Agent (1 Min.):** Unity, Szene `Demo`, Behavior Type *Heuristic Only*. Die Figur wählt zufällige Techniken und kommt meist nicht frei. Das Live-HUD zeigt die Erfolgsrate.
3. **Nachher: der trainierte Agent (1 Min.):** Dieselbe Szene mit dem trainierten Modell (`.onnx` im Feld *Model*). Die Figur befreit sich gezielt und flieht. Mit der Taste **M** zeigen, dass die Bewegungen aus Motion Capture stammen.
4. **So lernt er (1.5 Min.):** Im Terminal `python train.py --algo ppo --style KravMaga --steps 30000` laufen lassen (etwa 1 Minute). Dann `python/results/lernkurven.png` zeigen: Die Erfolgsrate steigt mit den Episoden. Dazu einen Satz zur Q-Formel und zu ε-greedy.
5. **Die Antwort für den Kunden (1.5 Min.):** Den Kursplan für *Pflege* zeigen: Schritt für Schritt die Techniken und die Fluchtquote mit Kurs, mit allen Techniken und untrainiert. Dann dieselbe Auswertung für *ÖV*: Eine andere Berufsgruppe bekommt einen anderen Kurs.
6. **Grenzen und Ethik (1 Min.):** Modell statt Realität, verhältnismässige Techniken, Deeskalation zuerst, Trainer entscheidet.

**Vorbereitung und Absicherung:**

- [ ] PPO-Training fertig laufen lassen und `.onnx` in die Demo-Szene ziehen
- [ ] Kursplaner vorab laufen lassen, Ergebnis als Folie bereithalten (dauert etwa 30 Minuten)
- [ ] Bildschirmaufnahme der Unity-Demo als Backup, falls live etwas hängt
- [ ] Python-Umgebung einrichten (`pip install -r python/requirements.txt`) und den Befehl einmal testen

## Anhang: Dateien und Befehle

| Datei | Zweck |
| --- | --- |
| `Assets/SelfDefenseRL/Scripts/CombatSimulation.cs` | Kampfsimulation (Umgebung), von allen Lernwegen genutzt |
| `Assets/SelfDefenseRL/Scripts/DefenderAgent.cs` | PPO-Agent in Unity: Beobachtungen, Action Masking, Rewards |
| `Assets/SelfDefenseRL/Scripts/TechniqueLibrary.cs` | 27 Techniken und die Stil-Tabelle (15 Stile) |
| `config/selfdefense_ppo.yaml` | PPO-Hyperparameter |
| `tools/QLearning.cs` | ausführliches Q-Learning mit 3 Seeds, Ergebnisse in `analysis/results/` |
| `tools/QLearningEinfach.cs` | einfaches Q-Learning zum Erklären (ε-greedy, Softmax, UCB) |
| `tools/Kursplaner.cs` | Business-Anwendung: Kursplan pro Berufsgruppe |
| `python/` | dieselbe Simulation als Gymnasium-Umgebung, Q-Learning, DQN, PPO, Kursplaner |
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
python3 -m venv .venv && source .venv/bin/activate
pip install -r requirements.txt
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

# RLFighting – Selbstverteidigung unter Grössenunterschied (Unity ML-Agents)

Reinforcement-Learning-Projekt: Eine kleinere, schwächere Person (im Code `Defender`) steckt
in einer Notlage fest (gepackt, gegen die Wand gedrückt, gewürgt, am Boden …). Ein PPO-Agent lernt,
welche **Entscheidungen und Techniken** am zuverlässigsten zur **Befreiung und Flucht** führen –
und wie sich das mit dem **Grössen- und Kraftverhältnis** zum Angreifer verändert.

Die Simulation legt **kein Geschlecht** fest: Es geht um eine kleinere, schwächere Person gegen eine grössere, kräftigere,
egal welchen Geschlechts.

> **Trainingsempfehlung, mit Bedingungen:** Aus der Simulation leiten wir ab, welche Techniken ein kurzer
> Selbstschutz-Kurs zuerst lehren sollte (Kursplaner, [`docs/TECHNIKEN.md`](docs/TECHNIKEN.md)). Wo möglich stützt sich das
> Modell auf Messdaten und ist gegen echte Fälle geprüft ([`docs/VALIDIERUNG.md`](docs/VALIDIERUNG.md)), der Rest sind
> dokumentierte Annahmen ([`docs/MODELL.md`](docs/MODELL.md)). Die Empfehlung ist deshalb ein **begründeter Vorschlag für
> Trainerinnen und Trainer**, kein fertiger Lehrplan: Eine Fachperson prüft sie, bevor sie unterrichtet wird, und ein
> Pilotkurs muss die Wirkung bestätigen.
>
> Am belastbarsten (bleibt auch, wenn die Annahmen ±20–50 % falsch sind):
> - **Wenige Techniken gut üben** statt vieler: Mit 5 Techniken entkommt der Agent öfter als mit allen.
> - **Einfache Techniken zuerst** (Kniestoss, Handballen, Daumen-Griff lösen, Gewicht senken): Sie funktionieren auch nach einem
>   kurzen Kurs und unter Stress, komplexe Würfe und Hebel brauchen Jahre.
> - **Befreien, dann sofort fliehen**, nicht weiterkämpfen.
> - **Training wirkt mehr als die Wahl des Stils.** Welcher Stil vorne liegt, hängt dagegen an einer offenen Annahme
>   (Wirkung von Treffern an Augen und Leiste, [`docs/EMPFINDLICHE_ZIELE.md`](docs/EMPFINDLICHE_ZIELE.md)).

## Quellen und Daten

| Datensatz / Quelle | Wofür |
|---|---|
| UFC-Statistik 2001–2026, 8 722 Kämpfe (ufcstats.com via Greco1899/scrape_ufc_stats) | Trefferquoten (kalibrierter Modus) |
| CMU Motion Capture, Kyokushin-Karate-Mocap (Szczęsna et al. 2021, CC0) | Dauer der Techniken, Bewegungen in der Demo |
| Miller et al. 1993, Jaric 2002, Mikrozensus 2025 | Kraft- und Grössenunterschied |
| Beranek et al. 2020, Corcoran et al. 2024, Buśko & Nikolaidis 2018, Fife et al. 2013, Smith et al. 2000 | Schlag- und Trittkraft pro Technik, trainiert vs. Anfänger |
| Renden et al. 2014, 2015 | Leistung unter Angst und Stress |
| Hackett & Storey 2016 (3MA) | Abgleich der Stil-Annahmen |
| Kleck & Tark 2004, Tark & Kleck 2014 (US-Opferbefragung NCVS) | Validierung: Gegenwehr gegen Nichtstun |
| MakeHuman (CC0) | 3D-Figuren |
| Schulman et al. 2017 (PPO), Juliani et al. 2018 (ML-Agents), Sutton & Barto 2018, Kursunterlagen | Methoden |

Vollständige Angaben: [`docs/BERICHT.md`](docs/BERICHT.md), Abschnitt «Quellen und Daten».

## Forschungsfrage

*Welche Strategien entwickelt ein kleinerer, schwächerer Agent gegen einen deutlich grösseren
Angreifer, welche Technik-Sets (Kampfstile) funktionieren in welcher Notlage am besten,
und ab welchem Grössenverhältnis ändert sich die beste Strategie?*

## Aufbau

```
Assets/SelfDefenseRL/
  Scripts/
    Enums.cs              Szenarien, Stile, Grifftypen, Bewegungen
    TechniqueLibrary.cs   58 abstrakte Techniken (27 ursprüngliche + 31 erweiterte, inkl. Strassen-Tricks), Stil-Tabellen (15 Kampfstile),
                          Stärken und Verteidigung pro Stil (StyleSkills)
    TechniqueRanking.cs   Wirksamkeit jeder Technik pro Stil ohne Training → docs/TECHNIKEN.md
    CameraFollow.cs       Demo-Kamera: folgt seitlich, wackelt bei Treffern
    CombatSimulation.cs   Kampfmodell in reinem C# (Angreifer-KI, Griffe, Schaden, Flucht)
    DefenderAgent.cs      ML-Agents-Agent: Observations, Action Masking, Rewards, Statistik
    ArenaView.cs          Darstellung (Figuren, Posen, Farben, Griff-Linie, Text)
    StatsHUD.cs           Dashboard im Game-Fenster (Taste H): Kennzahlen, Lernkurve, Rangliste, Heatmap, Techniken, Live-Kampf
    SceneLook.cs          Optik: Licht/Schatten, Himmel, Matten-Boden, Fluchtradius (startet automatisch)
    HumanoidFigure.cs     menschliche Figur: Gelenke, Posen, Treffer-Physik, Schritte, Schadensfarben
    EpisodeCsvLogger.cs   CSV-Log jeder Episode für die Auswertung
    Calibration.cs        kalibrierter Modus: Kraft, Trefferquoten, Dauer aus echten Daten (docs/KALIBRIERUNG.md)
    CalibrationData.*.cs  automatisch erzeugte Messwerte (UFC, Motion Capture) – nicht von Hand ändern
    SimValidation.cs      Prüfung gegen echte Fälle: Gegenwehr vs. Nichtstun
    MocapLibrary.cs       echte Bewegungen (CMU, Kyokushin-Karate) für Schläge und Tritte
  Editor/
    SceneBuilder.cs       Menü "SelfDefenseRL" → baut die Szenen automatisch
    ValidationMenu.cs     Menü "SelfDefenseRL → Validierung" → schreibt docs/VALIDIERUNG.md
config/
  selfdefense_ppo.yaml          Basis-Training (alles zufällig gemischt)
  selfdefense_ppo_kalibriert.yaml  wie oben, aber mit echten Daten kalibriert (calibrated: 1)
  selfdefense_curriculum.yaml   Curriculum: Gegner wird schrittweise grösser
  styles/style_*.yaml           ein Training pro Kampfstil (fairer Vergleich)
scripts/make_style_configs.py   erzeugt die Stil-Configs neu
analysis/analyze_episodes.py    Heatmaps & Tabellen aus der CSV
tools/SimCheck.cs               Plausibilitätscheck des Modells ohne Unity (auch: validate, calibrated, classic, techniques)
tools/kalibrierung/             Skripte: UFC-Statistik und Motion Capture auswerten → CalibrationData.*.cs, Mocap-Clips (CMU, karate_clips.py; lokal video_clips.py)
tools/QLearning.cs              Q-Learning ohne Unity, ausführliche Version (3 Seeds, Rangliste, Sensitivität)
tools/QLearningEinfach.cs       Q-Learning ohne Unity, einfache Lernversion (epsilon-greedy, Softmax, UCB)
tools/Kursplaner.cs             Business-Anwendung: Selbstschutz-Kurs pro Berufsgruppe (nutzt QLearningEinfach.cs)
analysis/plot_training.py       Lernkurve, Rangliste, Varianten aus den Q-Learning-Läufen
analysis/plot_qlearning.py      Grafiken zu QLearningEinfach.cs
docs/MODELL.md                  alle Modellannahmen + Reward-Design
docs/KALIBRIERUNG.md            welche Zahlen aus echten Daten kommen, mit Quellen
docs/VALIDIERUNG.md             Ergebnis der Prüfung gegen echte Fälle (automatisch erzeugt)
docs/TECHNIKEN.md               welche Technik pro Stil am meisten bringt (automatisch erzeugt)
docs/MAKEHUMAN.md               realistische Figuren aus MakeHuman in der Demo-Szene
```

## RL-Design in Kürze

| | |
|---|---|
| **Algorithmus** | PPO (ML-Agents), optional Curriculum Learning |
| **Observations** | 47 Werte: Szenario, Stil, Masse/Kraft-Verhältnis, eigener Zustand, Grifftyp, Zustand des Angreifers, Positionen, Platz bis zur Wand, Zeit |
| **Actions** | 2 diskrete Branches: Bewegung (5) und Technik (59: 58 Techniken + «nichts tun»; mit `extended_techniques: 0` nur die ursprünglichen 27 erlaubt) |
| **Action Masking** | nur Techniken des gewählten Stils, die in der aktuellen Lage möglich sind |
| **Ziel** | Griff lösen → mindestens 3 m Abstand → Flucht (+1) |
| **Episode** | max. 30 s, Entscheidung alle 0.1 s |

Szenarien: `WristGrab`, `PinnedToWall`, `BearHugBehind`, `ChokeFront`, `GroundMount`, `CorneredStrikes`
Strassen-Tricks (Beissen, Augen stechen, Tritt in die Hoden, Kopfstoss) per `dirty_tricks: 1` für alle Stile.

Stile (15): `Untrained` (Baseline), `Boxing`, `Kickboxing`, `MuayThai`, `Karate`, `Taekwondo`, `BJJ`, `JuJutsu`, `Judo`,
`Wrestling`, `Aikido`, `KravMaga`, `WingTsun`, `MMA`, `Mixed` (alle Techniken). Welche Technik zu welchem Stil gehört:
`TechniqueLibrary.StyleTable` und `StyleTableExtended` bzw. Tabellen in `docs/MODELL.md` (Abschnitt 3 und 3a).
Jeder Stil hat ausserdem eigene Stärken (z. B. Boxer treffen mit Schlägen besser) und eine eigene Verteidigung (z. B. Ringer werden
seltener zu Boden gebracht): `StyleSkills`, Abschnitt 3b, Schalter `style_skills`.
Welche Technik pro Stil am wirksamsten ist: [`docs/TECHNIKEN.md`](docs/TECHNIKEN.md) und im StatsHUD (Tab *Techniken*, Stil wählen).

**Realismus (Dezember 2026, docs/MODELL.md 3c)**, jede Erweiterung einzeln schaltbar in `config/*.yaml`:
`force_data` (Schaden aus gemessenen Kraftverhältnissen), `stress` (Angst senkt die Trefferquote komplexer Techniken),
`experience` (0 = Kurs, 1 = Fortgeschritten, 2 = Experte), `attacker_types` (untrainiert / betrunken / kampferfahren, passt sich an),
`injuries` (verletzte Arme und Beine), `environment_variation` (enge Gänge, Kleidungsgriffe). Alle 0 und `experience: 2` = Modell
wie vorher. Was sich nicht messen lässt, prüft der Expertencheck: [`docs/EXPERTENCHECK.md`](docs/EXPERTENCHECK.md).

> **Seit dem erweiterten Technik-Katalog (Dezember 2026) passen ältere `.onnx`-Modelle nicht mehr** (Technik-Branch 59 statt 28).
> Szenen neu bauen (Menü *SelfDefenseRL*) und neu trainieren. Die Realismus-Erweiterungen ändern die Beobachtungen und Aktionen
> nicht, verändern aber die Simulation: Modelle, die vor ihnen trainiert wurden, ebenfalls neu trainieren.

## Einrichtung (einmalig)

1. **Unity 6.6** (`6000.6.7f1`, steht in `ProjectSettings/ProjectVersion.txt`) über Unity Hub installieren. Alle im Team sollten dieselbe Version nutzen.
2. Repo klonen:
   ```bash
   git clone https://github.com/kngo-star/RLFighting.git
   ```
3. Unity Hub → **Add → Add project from repository** (oder nach dem Klonen **Add project from disk**).
   Fragt der Hub nach der Editor-Version, wähl deine installierte Unity-6-Version und bestätige das Upgrade.
   Unity erzeugt fehlende Projektdateien selbst und installiert das Package `com.unity.ml-agents`
   4.0.0 (steht in `Packages/manifest.json`). Falls der Package Manager meckert, die Version dort löschen und neu installieren:
   *Window → Package Manager → + → Add package by name → `com.unity.ml-agents`*.
4. **Python 3.10** einrichten (ML-Agents braucht genau diese Version):
   ```bash
   python -m venv venv
   # Windows: venv\Scripts\activate    macOS/Linux: source venv/bin/activate
   pip install --upgrade pip
   pip install mlagents==1.1.0
   mlagents-learn --help
   ```
   Mit Conda geht auch: `conda create -n mlagents python=3.10.12 && conda activate mlagents`.

## Szene bauen

In Unity in der Menüleiste: **SelfDefenseRL → Trainings-Szene erstellen (16 Arenen)**.
Die Szene wird unter `Assets/SelfDefenseRL/Scenes/Training.unity` gespeichert.
Für eine einzelne Arena zum Anschauen: **SelfDefenseRL → Demo-Szene erstellen (1 Arena)**.

Darstellung: blaue Figur = kleinere Person, rote Figur = Angreifer (grösser und breiter je nach Masseverhältnis).
Die Figuren nehmen zu jeder Technik eine passende Haltung ein (Schlag, Knie, Abstossen, Würgen, am Boden …);
gelb = Angreifer benommen, grau = Angreifer am Boden, orange Linie = aktiver Griff, grün = Flucht gelungen.

Ohne Training kannst du die regelbasierte Baseline anschauen: Defender auswählen →
*Behavior Parameters → Behavior Type = Heuristic Only* → Play.

## Training

**Am einfachsten (Abschlusstraining, 7.12.2026):** ein Skript, das die ML-Agents-Pakete prüft (numpy/protobuf/onnx auf die
Versionen, die ML-Agents 1.1 verlangt), TensorBoard startet, den Bildschirm in 5-Minuten-Stücken aufnimmt (`recordings/`)
und bis zum Ende trainiert. Gibt es den Lauf schon, macht es beim letzten Checkpoint weiter.

```bash
bash tools/abschlusstraining.sh                                                     # offen_v1: Modell Dezember, offener Raum
bash tools/abschlusstraining.sh realistisch_v1 config/selfdefense_ppo_realistisch.yaml   # + Realismus 2 (MODELL.md 3e)
python tools/auswertung_training.py offen_v1 realistisch_v1                         # Lernkurven und Tabellen → docs/training/
```

Wichtig: Mit PyTorch ab 2.9 stürzte ML-Agents beim ersten Speichern (500'000 Schritte) ab, weil der neue ONNX-Export
protobuf 6 braucht. Das Skript stellt den Export auf `dynamo=False` und `onnx==1.15.0` um.

Von Hand: im Projektordner (venv aktiv), dann jeweils in Unity **Play** drücken, sobald im Terminal
„Start training by pressing the Play button“ erscheint:

```bash
# EMPFOHLEN: ein Agent für alle 15 Stile (Stil steht in der Observation, gleiches Netz → fairer Vergleich)
mlagents-learn config/selfdefense_ppo.yaml --run-id=alle_stile_v1

# Alternative: Curriculum (Gegner wächst mit dem Können)
mlagents-learn config/selfdefense_curriculum.yaml --run-id=curriculum_v1

# Optional: ein eigener Agent pro Stil (15 Läufe, dauert lange)
mlagents-learn config/styles/style_MMA.yaml --run-id=style_MMA

# Mit echten Daten kalibriert (Kraft aus Studien, Trefferquoten aus UFC, Dauer aus Motion Capture)
mlagents-learn config/selfdefense_ppo_kalibriert.yaml --run-id=alle_stile_kalibriert

# Sensitivitätsanalyse: in der Config mass_scaling_floor: 0.6 setzen und neu trainieren/auswerten

# Fortschritt ansehen
tensorboard --logdir results
```

Unterbrochenes Training fortsetzen: gleicher Befehl mit `--resume`. Schneller trainieren: Trainings-Szene als
Build exportieren und mit `--env=<pfad> --num-envs=4 --no-graphics` starten.

## Wie lernt der Agent? (Daten, Training, wird er immer besser?)

- **Man braucht keine Daten.** Reinforcement Learning erzeugt seine Daten selbst: Die kleinere Person spielt Tausende
  Episoden, probiert Bewegungen und Techniken aus und bekommt Belohnungen (Flucht +1, Griff gelöst +0.2, Treffer −…).
  `mlagents-learn` sammelt diese Erfahrungen und verbessert damit das neuronale Netz (PPO).
- **Ablauf:** Training starten → in Unity Play → laufen lassen (z. B. 6 Mio. Schritte, je nach Rechner 1–4 h mit 16 Arenen)
  → in TensorBoard die Kurven `Environment/Cumulative Reward` und `SelfDefense/Success` beobachten.
- **Wird sie immer besser?** Ja, aber nur bis zu einer Grenze. Am Anfang wählt sie zufällig, dann steigt die Erfolgsrate
  und flacht irgendwann ab (Plateau). Ab dort hat sie die beste Strategie gefunden, *die ihr Körper und ihr Stil erlauben*:
  Sie wird klüger (Timing, Abstand, Technikwahl), aber nicht stärker. Gegen einen sehr viel Grösseren bleibt die
  Erfolgsrate deshalb tiefer, genau das wollen wir messen.
- Der Angreifer ist ein festes Skript und lernt nicht mit. Erweiterung: Angreifer ebenfalls mit RL trainieren (Self-Play),
  dann verbessern sich beide gegenseitig.
- Ergebnis jedes Trainings ist eine `.onnx`-Datei in `results/<run-id>/`. Die zieht man in Unity auf den Defender
  (*Behavior Parameters → Model*) und sieht die gelernte Strategie.

## Darstellung und Physik

Die Figuren sind prozedural animiert (keine Motion-Capture-Animationen wie in EA UFC):
- **Treffer-Physik:** Jeder Treffer gibt den Gelenken einen Impuls, eine gedämpfte Feder zieht sie zurück. Ein Schlag
  ins Gesicht lässt den Kopf zurückschnappen, ein Kniestoss klappt den Rumpf ein, ein Low Kick knickt das Bein ein.
  Einstellbar am Figur-Objekt (*Treffer-Physik*: Steifigkeit, Dämpfung, Stärke).
- **Verletzungsanzeige pro Körperteil** (Kopf, Rumpf, Leiste, linker/rechter Arm, linkes/rechtes Bein):
  **grün = unverletzt, gelb = angeschlagen, rot = schwer verletzt**; beim Treffer blitzt das Teil weiss auf.
  Die Teamfarbe steckt in Stirnband, Armbändern und Bodenring (blau = kleinere Person, rot = Angreifer,
  violett = benommen, grau = am Boden, türkis = geflohen).
- **Gelenke sichtbar:** Nacken, Schultern, Ellbogen, Handgelenke, Hüften, Knie und Knöchel sind als dunkle Kugeln zu sehen.
- **Demo-Szene:** Kamera folgt seitlich aus der Nähe und wackelt bei harten Treffern. Im StatsHUD gibt es **Zeitlupe**
  (1x, 0.5x, 0.25x, 0.1x), *Kamera folgt* und *Strassen-Tricks für alle*.
- **Beinarbeit:** Beim Bewegen machen die Figuren Schritte. Wohin und wie weit sie gehen (Abstand halten, ausweichen,
  in Tritt-Distanz gehen), entscheidet der RL-Agent.
- Die Kampflogik bleibt das Modell in `CombatSimulation.cs`. Volle Ragdoll-Physik (ArticulationBody), bei der der Agent
  jedes Gelenk selbst steuert, wäre ein eigenes, viel grösseres Projekt.

## Q-Learning ohne Unity (Bezug zum Kurs)

`tools/QLearning.cs` lernt pro Kampfstil eine Q-Tabelle direkt auf dem Kampfmodell, mit derselben Update-Regel wie in der
FrozenLake-Übung (ε-greedy, α fällt von 0.2 auf 0.02, γ = 0.99). Zustand: 756 diskrete Zustände, 32 Aktionen.

Die Ergebnisse in `analysis/results/` stammen vom Code-Stand `ergebnisse-2026-11-11` (Commit `1589fe6`) (altes Modell). Zum Nachrechnen
zuerst diesen Stand auschecken (`git checkout ergebnisse-2026-11-11`) und dort ohne die drei `Calibration`-Dateien
kompilieren (die gab es damals noch nicht). Mit dem aktuellen Stand rechnet `QLearning.cs` das Modell vom Dezember:

```bash
S=Assets/SelfDefenseRL/Scripts
mcs -out:qlearn.exe tools/QLearning.cs $S/Enums.cs $S/TechniqueLibrary.cs $S/CombatSimulation.cs \
    $S/Calibration.cs $S/CalibrationData.Ufc.cs $S/CalibrationData.Mocap.cs
mono qlearn.exe analysis/results/qlearning_seed1 100000 x 0 1        # Standard, Seed 1
mono qlearn.exe analysis/results/qlearning_dirty_seed1 100000 dirty 0 1   # Strassen-Tricks für alle
mono qlearn.exe analysis/results/qlearning_floor06_seed1 100000 x 0.6 1   # Sensitivität
mono simcheck.exe 1.4 flee analysis/results/baseline_random.csv 0    # Zufalls-Baseline
python analysis/plot_training.py analysis/results                     # Lernkurve, Rangliste, Varianten
```

Die Ergebnisse unserer Läufe liegen in `analysis/results/` (Grafiken, `zusammenfassung.md`, gelernte Policies als Text).

## Auswertung: Wie findet man heraus, welche Technik am besten ist?

Es gibt drei Stellen, an denen man Ergebnisse ablesen kann:

**Dashboard (Taste H):** Tabs *Übersicht* (Kennzahlen, Lernkurve, Erfolg pro Szenario/Grösse, letzte Episoden),
*Kampfstile* (Rangliste + wie stark jeder Stil von 1.0x zu 1.8x verliert), *Heatmap* (Stil × Szenario oder Stil × Grösse)
und *Techniken* (Spaltenkopf anklicken = sortieren).
Tab *RL live* zeigt die Begriffe aus den Kursfolien mit echten Werten der gewählten Arena: Agent-Umwelt-Schleife (a_t, s_t+1, r_t+1),
das MDP (S, A mit Action Masking, P, R, γ), Reward-Zerlegung der Episode, Return G_t pro Schritt, Lernkurve des Ø Return,
Exploration (Vielfalt der gewählten Techniken), Algorithmus/Modus (Training, Inference, Heuristik) und Erfolgsrate mit 95 %-Konfidenzintervall. Rechts das *Live-Panel* mit dem laufenden Kampf einer Arena
(`<` `>` wechselt die Arena, „Kamera auf diese Arena“ zoomt hinein). Maus über Balken/Zellen zeigt Details.
Über den Figuren: Lebensbalken. Auf dem Boden: Fluchtradius (Ring um den Angreifer, ausserhalb = Flucht gelungen).

**1. Live in Unity (StatsHUD):** In jeder Szene oben links im Game-Fenster. Taste **H** blendet ein/aus.
- *Übersicht*: Erfolgsrate pro Stil, pro Szenario und pro Grössenverhältnis
- *Stil × Szenario*: Tabelle, welcher Stil in welcher Lage funktioniert
- *Techniken*: wie oft benutzt, Trefferquote, wie oft sie einen Griff löst, wie oft sie umwirft, und wie oft sie die
  **entscheidende** Technik vor der Flucht war. *Speichern* schreibt alles als Textdatei.

**2. Während des Trainings (TensorBoard):** `tensorboard --logdir results` → Bereich **SelfDefense/**
(Erfolg pro Szenario und Stil, Zeit bis zur Flucht, Zeit an der Wand, Technik-Nutzung, entscheidende Techniken).
Steigt die Erfolgskurve, lernt der Agent.

**3. Systematische Auswertung (für den Bericht):**
1. Trainiertes Modell `results/<run-id>/SelfDefense.onnx` nach `Assets/` ziehen.
2. **SelfDefenseRL → Auswertungs-Szene erstellen** (16 Arenen, geht automatisch alle Kombinationen
   Szenario × Stil × Grösse 1.0–1.8 durch und schreibt jede Episode in eine CSV).
3. Alle Defender auswählen: *Behavior Parameters → Model* = das `.onnx`, *Behavior Type = Inference Only*.
4. Play, ca. 10 Minuten laufen lassen. Der Pfad der CSV steht in der Unity-Konsole.
5. ```bash
   pip install pandas matplotlib
   python analysis/analyze_episodes.py <pfad>/selfdefense_episodes.csv
   ```
   → `analysis/output/`: Heatmaps (Stil × Szenario, entscheidende Techniken, Wirksamkeit pro Technik),
   Kurve über das Grössenverhältnis, `technik_tabelle.csv` und ein automatischer **`bericht.md`**.

**Welcher Kampfstil ist am effektivsten?** → Rangliste im StatsHUD (Tab *Übersicht*) bzw. Abschnitt 1 und 2 im `bericht.md`.
Die Antwort hat zwei Teile: *im Durchschnitt* (Rangliste) und *gegen sehr viel Grössere* (wer verliert am wenigsten von 1.0x zu 1.8x).

Eine Technik ist „am besten“, wenn sie oft **entscheidend** ist *und* eine hohe **löst-Griff-Rate** hat.
Immer mit der Baseline (ohne RL) vergleichen und die Modellannahmen in `docs/MODELL.md` mitdiskutieren.

## Kalibrierung mit echten Daten

Ein Teil der Modellzahlen lässt sich mit echten Daten belegen (Details und Quellen: `docs/KALIBRIERUNG.md`):

- **Kraft:** Arme und Beine getrennt (Messdaten aus Miller 1993 als Beispiel für einen typischen Kraftunterschied: ≈ 52 % Oberkörper-, 66 % Unterkörperkraft), Grösse über Masse^0.67
- **Trefferquoten:** 8 722 UFC-Kämpfe, nach Ziel (Kopf 37 %, Körper 69 %, Beine 81 %) und Lage (Distanz 40 %, Clinch 70 %, Boden 69 %)
- **Dauer der Techniken:** Motion Capture (gerader Schlag 0.24 s, Frontaltritt 0.53 s bis zum Treffer), kinetische Kette Becken → Schulter → Hand
- **Prüfung:** Wie in der US-Opferbefragung (Kleck & Tark) muss Gegenwehr besser abschneiden als Nichtstun → `docs/VALIDIERUNG.md`

**Echte Bewegungen (Motion Capture):** Gerade Schläge, Frontaltritt, Teep und Seitwärtstritt der kleineren Person
kommen aus Aufnahmen einer Person (CMU 144) bzw. eines Karateka, die Schläge der grösseren Person aus Box-Aufnahmen (CMU-Datenbank).
Übertragen wird über Knochenrichtungen auf das Skelett der Figur (`MocapLibrary.cs`, `HumanoidFigure.ApplyMocap`,
Clips in `Resources/Mocap/clips.json`, erzeugt mit `tools/kalibrierung/mocap_clips.py`). Alle anderen Techniken
(Ellbogen, Knie, Würfe, Befreiungen, Boden) laufen weiter über Schlüsselbilder. Knopf **„Mocap (M)“**: Vorschau aller
Aufnahmen in Zeitlupe. Abschalten pro Figur: `HumanoidFigure → useMocap`.
Nur lokal: Bewegungen aus Wettkampfvideos (`tools/kalibrierung/video_clips.py` → `clips_wettkampf.json`, nicht im Repo)
und eine Strichliste, wie oft Techniken im Wettkampf gelingen (`wettkampf_statistik.py`), siehe `docs/KALIBRIERUNG.md` (3).

Umschalten: Config `calibrated: 1` oder im Dashboard der Knopf **„Daten: Annahmen / echt“**. Standard bleibt das alte
Modell, damit bereits trainierte Modelle gültig bleiben. Daten neu auswerten: `python tools/kalibrierung/ufc_kalibrierung.py`
und `python tools/kalibrierung/mocap_timing.py`.

## Modell ohne Unity testen

```bash
S=Assets/SelfDefenseRL/Scripts
mcs -out:simcheck.exe tools/SimCheck.cs $S/Enums.cs $S/TechniqueLibrary.cs $S/CombatSimulation.cs \
    $S/Calibration.cs $S/CalibrationData.Ufc.cs $S/CalibrationData.Mocap.cs $S/SimValidation.cs $S/TechniqueRanking.cs
mono simcheck.exe 1.5 flee
mono simcheck.exe 1.5 flee - 0 x calibrated   # dasselbe mit dem kalibrierten Modell
mono simcheck.exe 1.5 flee baseline.csv   # Baseline-CSV für analysis/analyze_episodes.py
mono simcheck.exe validate                # Gegenwehr vs. Nichtstun → docs/VALIDIERUNG.md
mono simcheck.exe 1.5 flee classic        # ursprünglicher Katalog, keine Stärken pro Stil: muss wie vor Dezember 2026 rechnen
mono simcheck.exe 1.5 flee noskills       # voller Katalog, aber alle Stile gleich gut
mono simcheck.exe 1.5 flee norealism      # ohne Realismus-Erweiterungen (Stand vor 3c)
mono simcheck.exe 1.5 flee off=stress,env # einzelne Erweiterungen aus (force, stress, attacker, injuries, env)
mono simcheck.exe 1.5 flee kurs           # Erfahrung: kurs / fortgeschritten / experte (Standard)
mono simcheck.exe techniques 1.5 300 docs/TECHNIKEN.md   # Wirksamkeit jeder Technik pro Stil + Sensitivitätsanalyse
mono simcheck.exe massfloor 500 docs/EMPFINDLICHE_ZIELE.md  # Test: hängen die Spitzenplätze an Augen/Leiste/Kehlkopf?
```

Zeigt die Erfolgsrate einfacher Baseline-Politiken. Nützlich nach jeder Änderung an den
Modellparametern (siehe `docs/MODELL.md`).

## Ideen für Erweiterungen

- Expertencheck durchführen (`docs/EXPERTENCHECK.md`) und die Annahmen mit den Antworten anpassen
- Angreifer ebenfalls per RL trainieren (Self-Play / MA-POCA) statt Skript
- Vorphase mit Situationsbewusstsein, Abstand halten und lautem Widerstand
- Physikbasierte Ragdolls (ArticulationBody) statt abstrakter Techniken (im Bericht als Ausblick begründet: viel Aufwand, wenig Daten)

## Hinweis: ML-Agents ist eingebettet

`Packages/com.unity.ml-agents` ist eine Kopie von ML-Agents 4.0.0 (Release 23) mit einer Ein-Zeilen-Korrektur
(`GetInstanceID()` → `GetHashCode()` in `Match3ActuatorComponent.cs`). Ab Unity 6.5 ist `GetInstanceID()` ein
Kompilierfehler, ohne die Korrektur kompiliert das Projekt nicht. Python-Seite bleibt `mlagents==1.1.0` (gleiche Kommunikations-API 1.5.0).

## Einfache Q-Learning-Version (zum Verstehen und Erklären)

`tools/QLearningEinfach.cs` lernt pro Kampfstil eine Q-Tabelle (648 Zustände) in derselben Simulation und mit denselben Rewards wie der PPO-Agent in Unity. Exploration wahlweise epsilon-greedy, Softmax oder UCB.

```bash
S=Assets/SelfDefenseRL/Scripts
mcs -out:qlearn_einfach.exe tools/QLearningEinfach.cs $S/Enums.cs $S/TechniqueLibrary.cs $S/CombatSimulation.cs \
    $S/Calibration.cs $S/CalibrationData.Ufc.cs $S/CalibrationData.Mocap.cs
mono qlearn_einfach.exe                 # 20000 Episoden pro Stil, epsilon-greedy (ca. 1-2 Min.)
mono qlearn_einfach.exe 20000 ucb               # oder softmax
mono qlearn_einfach.exe 20000 epsilon kalibriert
python3 analysis/plot_qlearning.py analysis/qlearning/epsilon   # lernkurve.png, vergleich.png
```

## Business-Anwendung: Kursplaner

Ein Arbeitgeber (Pflege, ÖV, Security, Detailhandel) hat nur wenig Kurszeit für Selbstschutz. `tools/Kursplaner.cs` stellt pro Berufsgruppe
Schritt für Schritt die Techniken zusammen, mit denen der RL-Agent in den Notlagen dieser Berufsgruppe am häufigsten entkommt.
Augen stechen, Beissen und Kopfstoss sind ausgeschlossen (Verhältnismässigkeit). Ergebnisse: `analysis/kursplan/`.

```bash
S=Assets/SelfDefenseRL/Scripts
mcs -main:Kursplaner -out:kursplaner.exe tools/Kursplaner.cs tools/QLearningEinfach.cs $S/Enums.cs $S/TechniqueLibrary.cs \
    $S/CombatSimulation.cs $S/Calibration.cs $S/CalibrationData.Ufc.cs $S/CalibrationData.Mocap.cs
mono kursplaner.exe                    # alle Berufsgruppen, 5 Techniken (ca. 20-30 Min.)
mono kursplaner.exe Pflege 3           # eine Berufsgruppe, 3 Techniken
mono kursplaner.exe alle 5 FaceStrike  # Sensitivität: ohne Schlag ins Gesicht
```

## Python-Version (Gymnasium + Stable-Baselines3)

Im Ordner `python/` liegt dieselbe Simulation als Gymnasium-Umgebung, mit Monte Carlo, Q-Learning, A2C, DQN und PPO aus
Stable-Baselines3 und dem Kursplaner. So wie im Unterricht (Woche 10). Unity bleibt die Demo.
Anleitung: `python/README.md`.

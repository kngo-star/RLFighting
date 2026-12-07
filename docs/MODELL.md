# Modell und Annahmen

Dieses Dokument sammelt **alle Annahmen**, die das Ergebnis beeinflussen. Für den Projektbericht:
jede Zahl begründen (Quelle oder Plausibilität) und die wichtigsten per Sensitivitätsanalyse variieren.

## 1. Abstraktionsebene

Die Simulation ist **hierarchisch**: Der RL-Agent entscheidet *was* getan wird (Bewegung + Technik),
das Kampfmodell (`CombatSimulation.cs`) bestimmt mit Wahrscheinlichkeiten, *was dabei passiert*.
Es gibt keine Ragdoll-Physik. Vorteile: schnelles Training, nachvollziehbare Ergebnisse.
Nachteil: Das Ergebnis hängt direkt an den Parametern unten.

Arena: 8 × 8 m mit Wänden. Zeitschritt 0.02 s, Entscheidung alle 0.1 s, Episode max. 30 s.

## 2. Grössen- und Kraftverhältnis

- `massRatio` = Masse Angreifer / Masse der kleineren Person (Training: zufällig 1.0–1.8)
- `strengthRatio` = Kraft Angreifer / Kraft der kleineren Person, Standard: `massRatio^1.3 × 1.1`
  (Annahme: Kraftunterschied wächst schneller als der Gewichtsunterschied, v. a. Oberkörperkraft)
- **Kalibrierter Modus** (`calibrated: 1`): Arme und Beine getrennt, aus Kraftstudien statt angenommen
  (z. B. bei gleichem Gewicht Arme 1.66x, Beine 1.31x; bei 1.8x Gewicht 2.47x bzw. 1.94x).
  Trefferquoten und Dauer der Techniken kommen dann aus UFC-Statistik und Motion Capture. → `docs/KALIBRIERUNG.md`

Wirkung einer Technik:

| Grösse | Formel |
|---|---|
| Schaden | `Damage × (1/massRatio)^MassScaling × Ausdauerfaktor × Zufall(0.7–1.2)` |
| Griff lösen | `GripBreak × (1/strengthRatio)^StrengthScaling × (1.5 − Griffstärke) × Ausdauerfaktor` (×1.8 wenn Angreifer benommen) |
| Gleichgewicht | `Balance × (1/massRatio)^MassScaling` → Angreifer fällt, wenn sein Gleichgewicht < 0 |
| Benommenheit | `StunFactor × Schaden × 6` Sekunden |

**Kernannahme:** `MassScaling` und `StrengthScaling` nahe 0 bedeuten *„funktioniert unabhängig von der
eigenen Kraft“* (z. B. Ziele mit hoher Verletzlichkeit, Hebel). Werte nahe 1 bedeuten *„Kraft gegen Kraft“*.
Diese beiden Zahlen pro Technik bestimmen weitgehend, welche Stile bei grossem Gegner gewinnen.
→ **Unbedingt im Bericht diskutieren und variieren.**

## 3. Techniken und Kampfstile (`TechniqueLibrary.cs`)

Jeder Stil = eine Teilmenge der Techniken (Action Masking). Die Zuordnung steht zentral in `TechniqueLibrary.StyleTable`
und lässt sich dort leicht ändern. Diese Tabellen werden aus dem Code erzeugt.

| Technik | Beschreibung | MassScaling | StrengthScaling | Wirkung |
|---|---|---|---|---|
| PalmStrike | Handballenstoss ins Gesicht | 0.8 | – | Schaden 0.12, Abstand 0.2 m |
| JabCross | Gerade Schläge (Jab, Cross) | 0.9 | – | Schaden 0.10 |
| ReversePunch | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz | 0.85 | – | Schaden 0.12 |
| HammerFist | Hammerfaust, auch von unten | 0.7 | – | Schaden 0.08 |
| Elbow | Ellbogenschlag (auch nach hinten) | 0.7 | 0.5 | Schaden 0.15, Griff lösen 5% |
| KneeGroin | Kniestoss in Leiste/Körper | 0.15 | 0.3 | Schaden 0.30, Griff lösen 10% |
| FaceStrike | Schlag auf Nase/Gesicht | 0.0 | 0.2 | Schaden 0.25, Griff lösen 15% |
| KickKnee | Tritt gegen Knie/Schienbein, Fussstampfer | 0.4 | – | Schaden 0.15, Gleichgewicht 0.2 |
| FrontKick | Frontaltritt / Teep (stösst weg) | 0.6 | – | Schaden 0.10, Abstand 0.9 m |
| SideKick | Seitwärtstritt (Yop Chagi / Yoko-Geri) | 0.6 | – | Schaden 0.14, Gleichgewicht 0.2, Abstand 1.1 m |
| RoundKickThigh | Halbkreistritt auf den Oberschenkel (Low Kick) | 0.7 | – | Schaden 0.15, Gleichgewicht 0.15 |
| GripReleaseThumb | Griff am Daumen lösen | – | 0.3 | Griff lösen 55% |
| WristLock | Handgelenkhebel mit Wurf (Kote-Gaeshi) | 0.3 | 0.2 | Griff lösen 50%, Gleichgewicht 0.35 |
| ChokeDefense | Würgegriff aufreissen und wegdrehen | – | 0.5 | Griff lösen 45% |
| DropWeight | Gewicht senken, Hüfte raus | 0.0 | 0.35 | Griff lösen 35%, Gleichgewicht 0.1 |
| Underhook | Unterhaken und von der Wand wegdrehen | – | 0.5 | Griff lösen 15%, dreht von der Wand weg |
| Frame | Unterarm-Rahmen gegen Hals/Schulter | 0.5 | 0.6 | Griff lösen 20%, Abstand 0.6 m |
| PushOff | Wegstossen (ohne Training) | 0.8 | 0.8 | Griff lösen 25%, Abstand 1.2 m |
| HipThrow | Hüftwurf (O-Goshi) | 0.5 | – | Gleichgewicht 1.2 |
| BridgeRoll | Brücke und Rolle aus dem Mount (Upa) | 0.45 | – | Gleichgewicht 1.3, löst Mount |
| HipEscape | Hüftflucht (Shrimp) | 0.3 | 0.4 | Griff lösen 35%, Abstand 0.5 m |
| StandUp | Technisch aufstehen | – | – | aufstehen |
| Bite | Beissen in Arm/Hand, die festhält | 0.0 | 0.15 | Schaden 0.06, Griff lösen 30% |
| EyePoke | Finger in die Augen | 0.0 | 0.1 | Schaden 0.20, Griff lösen 20% |
| GroinKick | Tritt in die Hoden | 0.1 | 0.3 | Schaden 0.30, Griff lösen 15% |
| Headbutt | Kopfstoss (nach vorne oder hinten) | 0.5 | 0.5 | Schaden 0.15, Griff lösen 10% |
| Guard | Deckung, Kopf schützen | – | – | Schaden ×0.4 |

Jede Technik hat ausserdem Dauer, Trefferquote, Ausdauerkosten und **Exposure**
(wie viel leichter man während der Ausführung getroffen wird).

| Stil | Techniken (zusätzlich zu None, Guard, PushOff, StandUp) |
|---|---|
| Untrained | HammerFist |
| Boxing | JabCross, Frame |
| Kickboxing | JabCross, KneeGroin, KickKnee, FrontKick, RoundKickThigh |
| MuayThai | JabCross, Elbow, KneeGroin, FrontKick, RoundKickThigh, Underhook, Frame |
| Karate | PalmStrike, ReversePunch, HammerFist, Elbow, KickKnee, FrontKick, SideKick |
| Taekwondo | ReversePunch, KickKnee, FrontKick, SideKick, RoundKickThigh |
| BJJ | GripReleaseThumb, ChokeDefense, DropWeight, Underhook, Frame, HipThrow, BridgeRoll, HipEscape |
| JuJutsu | PalmStrike, Elbow, KneeGroin, KickKnee, GripReleaseThumb, WristLock, ChokeDefense, DropWeight, HipThrow, BridgeRoll, EyePoke, GroinKick |
| Judo | GripReleaseThumb, ChokeDefense, DropWeight, Underhook, Frame, HipThrow, BridgeRoll |
| Wrestling | GripReleaseThumb, DropWeight, Underhook, Frame, HipThrow, BridgeRoll, HipEscape |
| Aikido | GripReleaseThumb, WristLock, HipThrow |
| KravMaga | PalmStrike, JabCross, HammerFist, Elbow, KneeGroin, FaceStrike, KickKnee, FrontKick, GripReleaseThumb, ChokeDefense, DropWeight, EyePoke, GroinKick, Headbutt |
| WingTsun | PalmStrike, JabCross, Elbow, FaceStrike, KickKnee, GripReleaseThumb, EyePoke, GroinKick |
| MMA | JabCross, Elbow, KickKnee, FrontKick, RoundKickThigh, GripReleaseThumb, ChokeDefense, DropWeight, Underhook, Frame, HipThrow, BridgeRoll, HipEscape |
| Mixed | alle |

**Strassen-Tricks** (Bite, EyePoke, GroinKick, Headbutt): Krav Maga, Wing Tsun und Ju-Jutsu haben einen Teil davon im
Lehrplan. Mit `dirty_tricks: 1` (Config) bzw. dem Knopf *Strassen-Tricks für alle* im StatsHUD bekommt **jeder** Stil
alle vier zusätzlich. So lässt sich vergleichen: Welcher Stil ist am besten *mit* und *ohne* schmutzige Tricks?

Bewusste Entscheidungen, die im Bericht diskutiert werden sollten:
- **MMA** ohne Leisten- und Augenangriffe (Sport-Regelwerk). Selbstverteidigungs-Systeme (Krav Maga, Wing Tsun, Ju-Jutsu) haben sie.
- **Aikido** nur mit Hebeln und Würfen, **Boxen** nur mit Schlägen und Rahmen.
- **Mixed** = alle Techniken. Das ist die Obergrenze: so gut kann ein Agent mit *allem* werden (27 Techniken im ursprünglichen, 58 im vollen Katalog).
- „Untrained“ ist die Baseline: Deckung, Wegstossen, Hammerfaust, Aufstehen.

### 3a. Erweiterter Technik-Katalog (Dezember 2026)

Vorher hatten viele Stile nur einen kleinen Teil ihrer echten Techniken (Boxen z. B. keinen Haken, Judo nur einen Wurf).
Darum gibt es **31 weitere Kerntechniken** (25 im ersten Schritt, 6 im zweiten für dünne Stile), die der jeweilige Stil im Training wirklich unterrichtet.
Sie stehen in `TechniqueLibrary.AddExtended` und werden über `TechniqueLibrary.StyleTableExtended` den Stilen zugeordnet.
Sie sind **hinten angehängt**, die Indizes der ursprünglichen 27 Techniken bleiben gleich.

**Schalter `extended_techniques`** (Config / Environment-Parameter, Standard 1):
- `1` = voller Katalog (58 Techniken, Action-Branch 59).
- `0` = nur der ursprüngliche Katalog. Die Simulation rechnet dann **Zahl für Zahl wie vorher**. Geprüft mit
  `mono simcheck.exe 1.5 flee classic` und weiteren Varianten sowie `validate classic`: Die Ausgabe ist identisch mit dem Stand vor der Erweiterung.
- Der Action-Branch hat in beiden Fällen 59 Einträge. **Ältere `.onnx` (Branch 28 bzw. 53) passen deshalb nicht mehr. Neu trainieren.**

| Technik | Beschreibung | Lagen | MassScaling | StrengthScaling | Wirkung | Stile |
|---|---|---|---|---|---|---|
| Hook | Haken zum Kopf | StandingFree, Wrist, FrontPin, Choke | 0.85 | – | Schaden 0.14, Treffer 55% | Boxing, Kickboxing, MuayThai, KravMaga, MMA |
| Uppercut | Aufwärtshaken ans Kinn, auch auf kurze Distanz | StandingFree, FrontPin, Choke | 0.8 | – | Schaden 0.15, Treffer 50% | Boxing, Kickboxing, MuayThai, KravMaga, MMA |
| BodyHook | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) | StandingFree, Wrist, FrontPin, Choke | 0.75 | – | Schaden 0.11, Treffer 60% | Boxing, Kickboxing, MuayThai, MMA |
| KnifeHand | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) | StandingFree, Wrist, FrontPin, Choke | 0.5 | – | Schaden 0.13, Treffer 60% | Karate, JuJutsu, Aikido, WingTsun |
| ThroatStrike | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) | StandingFree, Wrist, FrontPin, Choke | 0.1 | 0.2 | Schaden 0.20, Griff lösen 10%, Treffer 40% | JuJutsu, KravMaga, WingTsun |
| ChiSaoTrap | Arm des Gegners wegschlagen und kontrollieren (Pak Sao / Lap Sao) | Wrist, FrontPin, Choke | – | 0.25 | Griff lösen 40% | WingTsun |
| ClinchKnee | Knie aus dem Thai-Clinch (Kopf runterziehen) | FrontPin, Choke | 0.35 | 0.4 | Schaden 0.20, Griff lösen 8%, Treffer 65% | MuayThai, MMA |
| RoundKickHead | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) | StandingFree | 0.55 | – | Schaden 0.26, Treffer 40% | Kickboxing, MuayThai, Karate, Taekwondo |
| SpinningBackKick | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) | StandingFree | 0.5 | – | Schaden 0.20, Gleichgewicht 0.15, Abstand 1.1 m, Treffer 40% | Karate, Taekwondo |
| UpKick | Tritt aus der Rückenlage gegen den stehenden Gegner | GroundFree | 0.5 | – | Schaden 0.14, Abstand 0.8 m, Treffer 60% | BJJ, JuJutsu, KravMaga, MMA |
| OsotoGari | Grosse Aussensichel (O-Soto-Gari) | StandingFree, Wrist, FrontPin, Choke | 0.5 | – | Gleichgewicht 1.1, Treffer 50% | JuJutsu, Judo, MMA |
| OuchiGari | Grosse Innensichel (O-Uchi-Gari) | StandingFree, Wrist, FrontPin, Choke | 0.4 | – | Gleichgewicht 0.9, Treffer 55% | Judo |
| SeoiNage | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners | Wrist, FrontPin, Choke | 0.35 | – | Gleichgewicht 1.35, Treffer 45% | JuJutsu, Judo |
| FootSweep | Fussfeger im richtigen Moment (De-Ashi-Barai) | StandingFree, Wrist, FrontPin | 0.3 | – | Gleichgewicht 0.8, Treffer 45% | Karate, Judo |
| DoubleLeg | Beinangriff mit beiden Armen (Double-Leg-Takedown) | StandingFree, FrontPin | 0.6 | – | Gleichgewicht 1.2, Treffer 50% | BJJ, Wrestling, MMA |
| ClinchSweep | Feger aus dem Clinch (Muay-Thai-Dump) | FrontPin, Choke | 0.4 | – | Gleichgewicht 0.95, Treffer 50% | MuayThai |
| IkkyoArm | Arm über den Ellbogen nach unten führen (Ikkyo) | Wrist, FrontPin | 0.25 | 0.15 | Griff lösen 45%, Gleichgewicht 0.5, Treffer 55% | JuJutsu, Aikido |
| IriminNage | Eingangswurf: hinter den Gegner treten und umlenken (Irimi-Nage) | StandingFree, Wrist | 0.35 | – | Gleichgewicht 0.9, Treffer 45% | Aikido |
| ShihoNage | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) | Wrist | 0.35 | 0.2 | Griff lösen 40%, Gleichgewicht 0.9, Treffer 50% | JuJutsu, Aikido |
| ArmDrag | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) | Wrist, FrontPin | – | 0.35 | Griff lösen 40% | BJJ, Judo, Wrestling, MMA |
| StandingSwitch | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) | BearHug | – | 0.35 | Griff lösen 40% | Wrestling, MMA |
| FingerPeel | Einzelne Finger aufhebeln, bis der Griff aufgeht | Wrist, BearHug, Choke | – | 0.15 | Griff lösen 40% | BJJ, JuJutsu, KravMaga |
| KimuraBearHug | Kimura-Griff an der Hand gegen die Umklammerung | BearHug | – | 0.3 | Griff lösen 45% | BJJ, MMA |
| ChokeSpinOut | Würgegriff: Arm hoch, unter dem Griff wegdrehen (360°-Befreiung) | Choke | – | 0.3 | Griff lösen 50% | KravMaga |
| ElbowKneeEscape | Ellbogen-Knie-Flucht aus dem Mount in die Guard | GroundMount | 0.3 | 0.3 | Griff lösen 40%, Abstand 0.4 m | BJJ, Judo, Wrestling, MMA |
| AxeKick | Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) | StandingFree | 0.55 | – | Schaden 0.22, Treffer 40% | Karate, Taekwondo |
| SlipCounter | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) | StandingFree | 0.85 | – | Schaden 0.11, Treffer 60% | Boxing, Kickboxing, MMA |
| Nikyo | Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) | Wrist, FrontPin | 0.2 | 0.1 | Griff lösen 50%, Gleichgewicht 0.3, Treffer 60% | JuJutsu, Aikido |
| KokyuNage | Atemwurf: Schwung des Gegners aufnehmen und umlenken (Kokyu-Nage) | StandingFree, Wrist, FrontPin | 0.3 | – | Gleichgewicht 0.85, Treffer 45% | Aikido |
| UchiMata | Innenschenkelwurf (Uchi-Mata) | Wrist, FrontPin, Choke | 0.4 | – | Gleichgewicht 1.3, Treffer 45% | Judo |
| SingleLeg | Einzelbeinangriff (Single-Leg-Takedown) | StandingFree, FrontPin | 0.5 | – | Gleichgewicht 1.0, Treffer 55% | BJJ, Wrestling, MMA |

| Stil | ursprünglich | neu dazu | total |
|---|---:|---|---:|
| Untrained | 4 | – | 4 |
| Boxing | 5 | Hook, Uppercut, BodyHook, SlipCounter | 9 |
| Kickboxing | 8 | Hook, Uppercut, BodyHook, RoundKickHead, SlipCounter | 13 |
| MuayThai | 10 | Hook, Uppercut, BodyHook, ClinchKnee, RoundKickHead, ClinchSweep | 16 |
| Karate | 10 | KnifeHand, RoundKickHead, SpinningBackKick, FootSweep, AxeKick | 15 |
| Taekwondo | 8 | RoundKickHead, SpinningBackKick, AxeKick | 11 |
| BJJ | 11 | UpKick, DoubleLeg, ArmDrag, FingerPeel, KimuraBearHug, ElbowKneeEscape, SingleLeg | 18 |
| JuJutsu | 15 | KnifeHand, ThroatStrike, UpKick, OsotoGari, SeoiNage, IkkyoArm, ShihoNage, FingerPeel, Nikyo | 24 |
| Judo | 10 | OsotoGari, OuchiGari, SeoiNage, FootSweep, ArmDrag, ElbowKneeEscape, UchiMata | 17 |
| Wrestling | 10 | DoubleLeg, ArmDrag, StandingSwitch, ElbowKneeEscape, SingleLeg | 15 |
| Aikido | 6 | KnifeHand, IkkyoArm, IriminNage, ShihoNage, Nikyo, KokyuNage | 12 |
| KravMaga | 17 | Hook, Uppercut, ThroatStrike, UpKick, FingerPeel, ChokeSpinOut | 23 |
| WingTsun | 11 | KnifeHand, ThroatStrike, ChiSaoTrap | 14 |
| MMA | 16 | Hook, Uppercut, BodyHook, ClinchKnee, UpKick, OsotoGari, DoubleLeg, ArmDrag, StandingSwitch, KimuraBearHug, ElbowKneeEscape, SlipCounter, SingleLeg | 29 |

Total Techniken: 58 (ursprünglich 27)

**Begründung der Zuordnung (Auswahl):**
- **Boxen, Kickboxen, Muay Thai, MMA:** Haken, Aufwärtshaken und Leberhaken gehören zu den Grundschlägen jedes Box-Lehrplans.
  Der Leberhaken hat eine höhere Betäubung (`StunFactor`) als ein Kopftreffer gleicher Stärke, weil er auch grössere Gegner kurz lähmt.
  Trefferquoten von Haken und Aufwärtshaken liegen tiefer als bei den Geraden (längerer bzw. ungewohnter Weg).
- **Muay Thai, MMA:** Knie aus dem Thai-Clinch (Plum) und Feger aus dem Clinch, beides typisch für den Nahkampf in diesen Stilen.
- **Karate, Taekwondo, Kickboxen, Muay Thai:** Halbkreistritt zum Kopf. Hohe Wirkung, aber niedrige Trefferquote und grosse Blösse (`Exposure`).
  Der Drehtritt rückwärts (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) gehört zum Karate- und Taekwondo-Lehrplan. Beide Tritte sind im Kyokushin-Datensatz
  (Szczęsna et al. 2021) als Motion Capture vorhanden.
- **Karate, Ju-Jutsu, Aikido, Wing Tsun:** Handkantenschlag (Shuto). **Ju-Jutsu, Krav Maga, Wing Tsun:** Stoss gegen den Kehlkopf als
  typisches Selbstverteidigungs-Ziel (wenig abhängig von der eigenen Masse, aber schwer zu treffen).
- **Judo, Ju-Jutsu, MMA:** O-Soto-Gari, O-Uchi-Gari, Seoi-Nage und De-Ashi-Barai gehören zu den ersten Würfen im Judo-Lehrplan (Gokyo, 1. Gruppe).
  Der Schulterwurf nutzt den Schwung des Gegners, darum ein kleiner `MassScaling`-Wert, aber lange Dauer und grosse Blösse.
- **Ringen, BJJ, MMA:** Double-Leg-Takedown, Arm Drag, Umsteiger (Switch) gegen die Umklammerung. Der Double-Leg hängt stark von der eigenen Masse ab (`MassScaling` 0.6).
- **BJJ, MMA:** Kimura-Griff gegen die Umklammerung von hinten und Ellbogen-Knie-Flucht aus dem Mount gehören zum Selbstverteidigungs-Lehrplan
  (Gracie Combatives). Up-Kick aus der Rückenlage gegen den stehenden Gegner.
- **Aikido, Ju-Jutsu:** Ikkyo, Irimi-Nage und Shiho-Nage sind Grundtechniken. Hebel hängen wenig von der Kraft ab (`StrengthScaling` 0.15–0.2).
- **Wing Tsun:** Pak Sao / Lap Sao (Arm wegschlagen und kontrollieren) als Befreiung aus Griffen.
- **Krav Maga:** 360°-Befreiung aus dem Würgegriff (Arm hoch, wegdrehen).
- **Zweiter Schritt (dünne Stile):** Axttritt (Taekwondo, Karate), Slip & Konter (Boxen, Kickboxen, MMA; negative `Exposure`:
  während der Ausweichbewegung ist man schwerer zu treffen), Nikyo und Kokyu-Nage (Aikido, Nikyo auch Ju-Jutsu), Uchi-Mata (Judo),
  Single-Leg (Ringen, BJJ, MMA).
- **Untrainiert bleibt bewusst unverändert** (Vergleichsbasis). Ein Schwinger ohne Training wäre im Modell nicht von einem Boxer-Haken
  zu unterscheiden, weil die Simulation keine Ausführungsqualität pro Stil kennt.

Welche Technik pro Stil am meisten bringt, steht in [`docs/TECHNIKEN.md`](TECHNIKEN.md) (automatisch erzeugt mit
`mono simcheck.exe techniques`) und live im StatsHUD (Tab *Techniken*, Stil auswählen).

### 3b. Stärken und Verteidigung pro Stil (`StyleSkills`, Dezember 2026)

Bis hier wirkte eine Technik bei jedem Stil gleich: Ein Boxer schlug nicht besser als ein Aikido-Schüler, und ein Ringer wurde
genauso leicht zu Boden gebracht wie ein Boxer. Das war unrealistischer als ein paar fehlende Techniken. Darum gibt es jetzt
`StyleSkills` (in `TechniqueLibrary.cs`), Schalter **`style_skills`** (Standard 1).

**Stärke:** Jede Technik gehört zu einer Klasse (Schläge, offene Hand, Clinch, Tritte, Würfe, Hebel, Befreiungen, Boden).
Pro Stil und Klasse gibt es eine Stufe: 0 = kein Schwerpunkt, 1 = trainiert, 2 = Kernkompetenz.
- Trefferquote: +0.25 pro Stufe auf der Logit-Skala (Stufe 2: aus 60 % werden ~71 %).
- Wirkung: Schaden, Gleichgewicht und Griff lösen × (1 + 0.1 × Stufe), also bis +20 %.

**Verteidigung** (wirkt auf das Skript des Angreifers):
- *Schläge abwehren*: Trefferchance des Angreifers im Stand minus x (Boxen 10 Prozentpunkte: Kopfbewegung, Deckung, Beinarbeit).
- *am Boden*: dasselbe, wenn man unten liegt (BJJ 12 Prozentpunkte).
- *Takedown-Abwehr*: Takedown-Wahrscheinlichkeit × (1 − x) (Ringen 50 %, Judo 45 %, MMA 40 %).
- *Griff-Abwehr*: Wahrscheinlichkeit, gepackt zu werden, × (1 − x) (Judo, Ringen, Aikido 15 %).

Die volle Tabelle steht in [`docs/TECHNIKEN.md`](TECHNIKEN.md). **Untrainiert** hat überall 0 und bleibt damit die unveränderte
Vergleichsbasis. **Mixed** hat überall Stufe 1 (solide, aber nirgends Spitze).

**Begründung:** Die Stufen folgen dem Trainingsschwerpunkt der Stile (Boxen = Schläge; Judo, Ringen = Würfe und Takedown-Abwehr;
BJJ = Boden und Befreiungen; Aikido, Ju-Jutsu = Hebel; Krav Maga, Wing Tsun = offene Hand und Nahkampf; MMA = Clinch, Takedowns, Boden).
Die Richtung (wer worin besser ist) folgt aus dem Trainingsinhalt, die genauen Grössen sind **Annahmen**. Darum prüft `docs/TECHNIKEN.md` per Sensitivitätsanalyse (Stärken ±50 %, Technik-Kennzahlen ±20 %),
ob die Ranglisten davon abhängen.

**Abgleich mit der Literatur: «Mixed Membership Martial Arts» (Hackett & Storey 2016).** Die Studie wertet 257 582 MMA-Kämpfe
aus dem Sherdog Fight Finder aus (bis Oktober 2016, rund 17 800 Kämpfer mit mindestens vier Siegen) und beschreibt 10 typische
Kampfstile über die Art, wie Kämpfer gewinnen. Sie misst *Kampfausgänge im Sport*, nicht Selbstverteidigung gegen einen grösseren
Angreifer. Sie ist also keine Datenquelle für unsere Zahlen, aber ein Abgleich für die Richtung der Annahmen:

| Aussage der Studie | Bezug zum Modell | Bewertung |
|---|---|---|
| Tritte, Ellbogen und Knie sagen Erfolg besser voraus als Fauststösse, obwohl Fauststösse am häufigsten zum Abbruch führen. | Knie-Techniken (`KneeGroin`, `ClinchKnee`) sind bei Kickboxen, Muay Thai, Ju-Jutsu, Krav Maga und MMA die wirksamste Technik (docs/TECHNIKEN.md). Clinch-Stufe 2 für Muay Thai und MMA. | **gestützt** |
| Titelverteidiger in der UFC setzen vor allem auf dynamisches Schlagen und Treten. | MMA hat Stufe 2 bei Clinch, Stufe 1 bei Schlägen und Tritten. | **teilweise gestützt** (Schläge/Tritte könnten bei MMA eher Stufe 2 sein) |
| BJJ-Würgegriffe und Hebel wirken aus kontrollierenden Positionen (Rücken, Mount, Seitenkontrolle). Die erfolgreichsten BJJ-Kämpfer schlagen zuerst. | Das Modell hat keine Aufgabegriffe (Submissions) für die kleinere Person, weil sie fliehen und nicht gewinnen soll. BJJ ist bei Boden und Befreiungen stark, bei Schlägen auf Stufe 0. | **nicht prüfbar** (andere Fragestellung) |
| Guillotine und Beinhebel sind weniger erfolgreich, weil ein misslungener Versuch eine schlechte Position hinterlässt. | Entspricht dem Prinzip «Blösse» (`Exposure`): riskante Techniken machen verwundbar. | **gestützt** (als Prinzip) |
| Ringen und Judo wurden nicht ausgewertet, Takedown-Abwehr ebenfalls nicht. | Takedown-Abwehr (Ringen 50 %, Judo 45 %, MMA 40 %) und Wurf-Stufen bleiben **ohne Datenstütze**. | **offen** |

Fazit: Die Studie stützt die Annahme, dass Knie, Ellbogen und Tritte für die Wirkung wichtiger sind als einfache Fauststösse, und das
Prinzip, dass riskante Techniken bestraft werden. Für Takedown-Abwehr, Wurf-Stärke und Griff-Abwehr gibt sie keine Auskunft. Diese Werte
bleiben reine Annahmen und sind in der Sensitivitätsanalyse mit ±50 % abgedeckt. Daten und Code der Studie sind nicht öffentlich verfügbar.

Quelle: Hackett, S. R. & Storey, J. D. (2016). *Mixed Membership Martial Arts: Data-Driven Analysis of Winning Martial Arts Styles.*
MIT Sloan Sports Analytics Conference, Research Paper Competition, Paper 1575.

**Prüfung:** Mit `style_skills: 0` und `extended_techniques: 0` rechnet die Simulation Zahl für Zahl wie vor Dezember 2026
(`mono simcheck.exe 1.5 flee classic` usw., identisch geprüft). Mit `noskills` statt `classic` lässt sich der volle Katalog ohne Stärken rechnen.

### 3c. Realismus-Erweiterungen (Dezember 2026)

Sechs Erweiterungen machen Schaden, Ausführung, Gegner und Umgebung realistischer. Jede hat einen eigenen Schalter
(Umgebungsparameter in `config/*.yaml`, Code in `Realism` am Ende von `TechniqueLibrary.cs`). Alle aus und `experience: 2`
ergibt Zahl für Zahl das Modell von 3b (geprüft mit SimCheck `norealism` gegen den Stand vorher; `classic` schaltet zusätzlich
3a/3b aus und rechnet wie vor Dezember 2026).

| Schalter | Was passiert | Herkunft der Zahlen |
|---|---|---|
| `force_data` | Grundschaden aus gemessenen Kraftverhältnissen statt geschätzt; Schlagkraft der Stile aus trainiert vs. Anfänger | Studien (siehe unten) |
| `stress` | Angst und Adrenalin senken die Trefferquote, bei komplexen Techniken stärker, bei Erfahrenen weniger | Richtung aus Studien, Grösse Annahme |
| `experience` | 0 = Selbstverteidigungskurs, 1 = Fortgeschritten (1–2 Jahre), 2 = Experte (Standard) | Annahme |
| `attacker_types` | Angreifer untrainiert (50 %), betrunken (25 %) oder kampferfahren (25 %); passt sich an wiederholte Techniken an | Annahme |
| `injuries` | Treffer an Armen schwächen Handtechniken, Treffer an Beinen Tritte und das Tempo | Annahme |
| `environment_variation` | 30 % der Episoden in einem 2.2 m breiten Gang, 50 % mit Griff in die Kleidung | Annahme |

**Schaden aus Kraftmessungen (`force_data`).** Der Schaden einer Technik ist ihre gemessene Spitzenkraft relativ zur Geraden,
mal dem Schaden der Geraden im Modell (Kopf 0.10, Körper 0.12). Es werden nur Verhältnisse aus *derselben* Studie verwendet,
weil Messgeräte stark voneinander abweichen (Corcoran et al. 2024 weisen ausdrücklich darauf hin).

| Technik | Kraft / Gerade | Quelle | Schaden vorher → jetzt |
|---|---:|---|---|
| Handballenstoss (`PalmStrike`) | 1.34 | Beranek et al. 2020, 60 Männer: 4750 / 3550 N (Frauen sogar 1.73) | 0.12 → 0.13 |
| Ellbogen (`Elbow`) | 1.26 | Beranek et al. 2020: 4490 / 3550 N | 0.15 → 0.13 |
| Haken (`Hook`, `BodyHook`) | 1.11 | Busko & Nikolaidis (Taekwondo): 1843 / 1659 N | 0.14 → 0.11, 0.11 → 0.13 |
| Halbkreistritt ans Bein (`RoundKickThigh`) | 1.19 | Corcoran et al. 2024 (Übersicht): 6400 / 5358 N | 0.15 → 0.14 |
| Halbkreistritt an den Kopf (`RoundKickHead`) | 2.03 | Fife et al. 2013: Kopfbeschleunigung 130 g gegenüber Haken 71 g (× 1.11 Haken/Gerade) | 0.26 → 0.20 |
| Axttritt (`AxeKick`) | 0.69 | Fife et al. 2013: 34–55 g, also rund ein Drittel des Halbkreistritts | 0.22 → 0.07 |
| Frontaltritt (`FrontKick`) | 1.45 | Corcoran et al. 2024: 7790 / 5358 N | 0.10 → 0.17 |
| Seitwärtstritt (`SideKick`) | 1.68 | Corcoran et al. 2024: 9015 / 5358 N | 0.14 → 0.20 |
| Rückwärts-/Drehtritt (`SpinningBackKick`) | 1.60 | Corcoran et al. 2024: 8569 / 5358 N | 0.20 → 0.19 |

Für Kopftreffer ist die Beschleunigung des Kopfes aussagekräftiger als die Kraft auf eine Platte; Fife et al. massen sie an
Dummy-Köpfen (Taekwondo am Hybrid-II-, Boxen am Hybrid-III-Kopf). Der Vergleich zwischen den beiden Gruppen ist darum grob,
innerhalb des Taekwondo (Halbkreis- gegen Axttritt) belastbarer. Der Aufwärtshaken erreichte dort nur 17 g; als einzelner,
sehr tiefer Wert wird er nicht übernommen.
Techniken gegen empfindliche Ziele (Augen, Leiste, Kehlkopf, Biss) wirken nicht über Kraft. Für sie gibt es keine sinnvolle
Kraftmessung, ihr Schaden bleibt die Annahme aus Abschnitt 3. Auch Uppercut, Knie und Handkante bleiben ohne Messung.
Zur Einordnung der Grössenordnung: Beranek et al. schätzen, dass Männer mit Handballen oder Ellbogen in rund 36 % der Schläge
mehr als 5.1 kN erreichen (Bruchgrenze des Schädels in ihrer Arbeit), mit der Faust nur in 18 %.

Die **Schlagkraft der Stile** folgt bei Schlägen, Tritten und Knien aus einem Vergleich innerhalb derselben Messung: Gerade
Elite 4800 N, Fortgeschrittene 3722 N, Anfänger 2381 N (Smith et al. 2000, in der Übersicht von Pinto et al. 2025). Die kleinere Person ist keine
Wettkampfathletin, darum entspricht Stufe 2 den Fortgeschrittenen (× 1.56), Stufe 1 dem halben Weg (× 1.28). Die Elite-Werte (× 2.02)
deckt die Sensitivitätsanalyse ab (± 50 % auf den Zuschlag). Für Würfe, Hebel und Befreiungen bleibt es bei + 10 % pro Stufe (3b).

**Stress und Erfahrung (`stress`, `experience`).** Jede Technik hat einen Komplexitätsgrad: 0 = an einem Kurstag lernbar
(Handballen, Knie in die Leiste, Daumen lösen, Wegstossen), 1 = mittel (Gerade, Haken, Tritte ans Bein, Befreiungen am Boden),
2 = braucht Jahre (Würfe, Hebel, hohe und gedrehte Tritte, Chi Sao). Die Trefferquote sinkt auf der Logit-Skala um

- *fehlende Erfahrung:* 0.6 × Komplexität × (1 − Erfahrungsanteil), Erfahrungsanteil Kurs 0, Fortgeschritten 0.5, Experte 1,
- *Stress:* (0.2 + 0.25 × Komplexität) × Stressfaktor, Stressfaktor Kurs 1.0, Fortgeschritten 0.75, Experte 0.5.

Beispiel: Eine Technik mit 60 % Trefferquote und Komplexität 2 trifft beim Experten unter Stress noch mit 52 %, nach einem Kurs mit 19 %.
Befreiungen und Unterhaken (ohne Trefferwurf) werden gleich behandelt (Ausführungsqualität). Die Erfahrungsstufe skaliert ausserdem
die Stil-Stärken und die Verteidigung aus 3b (Kurs 0, Fortgeschritten halb, Experte voll).

Die Richtung stützen Studien mit Polizistinnen und Polizisten: Unter hoher Angst (Stromschlag-Messer statt Gummimesser) wurden
Tritt-, Block- und Festnahmetechniken schlechter ausgeführt, mit Ausweichverhalten (Renden et al. 2014). Wer zusätzlich Kampfsport
trainierte (Kickboxen, Karate/Ju-Jutsu, auch Krav Maga einmal pro Woche), schnitt unter Angst besser ab, verlor aber ebenfalls
Leistung (Renden et al. 2015). Wie viel genau, messen diese Studien auf einer Bewertungsskala, nicht als Trefferquote. Die
Grösse ist darum eine **Annahme** und wird in der Sensitivitätsanalyse mit ± 50 % variiert. Die Einteilung in Komplexitätsgrade
ist ebenfalls eine Annahme und Teil des Expertenchecks (`docs/EXPERTENCHECK.md`).

**Angreifer-Typen (`attacker_types`).** Pro Episode wird ein Typ gezogen:

| Typ | Anteil | Tempo | Trefferchance | Takedowns | Packen | Gleichgewicht verlieren | erholen | betäubbar |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| untrainiert | 50 % | × 1 | ± 0 | × 1 | × 1 | × 1 | × 1 | × 1 |
| betrunken | 25 % | × 0.8 | − 8 Pp | × 0.8 | × 0.9 | × 1.3 | × 0.6 | × 0.7 |
| kampferfahren | 25 % | × 1.05 | + 8 Pp | × 1.4 | × 1.15 | × 0.75 | × 1.2 | × 0.9 |

Dazu **Anpassung:** Setzt die kleinere Person dieselbe Technik in einer Episode öfter als dreimal ein, sinkt ihre Trefferquote
ab der vierten um 5 % pro Wiederholung (höchstens − 20 %). Der Agent lernt so, Techniken zu kombinieren statt eine zu wiederholen.
Alle Zahlen sind Annahmen (Alkohol: langsamer, schlechteres Gleichgewicht, weniger Schmerzempfinden).

**Verletzungen (`injuries`).** Die Simulation führte schon Schaden pro Körperteil (`DefPartDamage`), er wirkte aber nur in der
Anzeige. Jetzt: Handtechniken × (1 − 0.5 × Armverletzung), Tritte × (1 − 0.5 × Beinverletzung), Würfe und Bodentechniken
mit dem Mittel aus beiden; Tempo × (1 − 0.3 × Beinverletzung). Arme werden vor allem beim Decken getroffen.

**Umgebung (`environment_variation`).** In einem engen Gang ist der Raum 2.2 m breit statt 8 m (ausweichen zur Seite fast unmöglich,
liegen nur in der Mitte). Die Darstellung zeigt dann zwei zusätzliche Wände. Die Beobachtung des Agenten bleibt bei 47 Werten:
Den Gang spürt er über den Platz hinter sich und seine Position. Ein Griff in die Kleidung (Kragen, Ärmel, Jacke) ist bei
Handgelenk- und Frontgriff um 20 % schwerer zu lösen.

**Wirkung ohne RL** (SimCheck, Politik *flee*, Grösse 1.5, Ø Fluchtquote über die sechs Szenarien, je 1000 Episoden):

| Stil | ohne | nur Kraft | nur Stress | nur Angreifer | nur Verletzungen | nur Umgebung | **alles (Experte)** | alles, Fortgeschritten | alles, Kurs |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Untrainiert | 9 | 8 | 7 | 6 | 7 | 8 | **5** | 5 | 4 |
| Boxen | 38 | 50 | 35 | 37 | 38 | 37 | **44** | 19 | 6 |
| Kickboxen | 58 | 63 | 55 | 54 | 55 | 56 | **59** | 44 | 28 |
| Muay Thai | 70 | 75 | 68 | 70 | 68 | 68 | **69** | 53 | 33 |
| Karate | 65 | 87 | 61 | 53 | 57 | 63 | **65** | 40 | 16 |
| Taekwondo | 37 | 46 | 32 | 34 | 36 | 36 | **40** | 22 | 7 |
| BJJ | 49 | 48 | 44 | 47 | 46 | 41 | **37** | 26 | 17 |
| Ju-Jutsu | 85 | 87 | 81 | 81 | 84 | 79 | **77** | 61 | 44 |
| Judo | 68 | 68 | 62 | 65 | 67 | 61 | **53** | 31 | 17 |
| Ringen | 53 | 53 | 49 | 53 | 53 | 48 | **43** | 26 | 16 |
| Aikido | 19 | 20 | 15 | 20 | 19 | 17 | **15** | 7 | 3 |
| Krav Maga | 94 | 97 | 94 | 94 | 94 | 94 | **95** | 89 | 73 |
| Wing Tsun | 95 | 98 | 94 | 96 | 95 | 95 | **96** | 91 | 75 |
| MMA | 67 | 73 | 62 | 64 | 65 | 60 | **59** | 34 | 15 |
| Mixed | 70 | 75 | 66 | 67 | 69 | 64 | **65** | 47 | 29 |

Lesart:
- Die Kraftdaten helfen den Schlag- und Trittstilen (Boxen + 12, Karate + 22 Prozentpunkte), weil Tritte gemessen deutlich mehr Kraft
  haben als Fauststösse. Stress, Umgebung und kampferfahrene Angreifer treffen vor allem Wurf- und Bodenstile (Judo − 15, BJJ − 12),
  weil ihre Techniken komplex sind und am Boden im engen Gang wenig Platz bleibt.
- **Die Erfahrung wirkt stärker als der Stil.** Nach einem Kurs liegen Boxen, Taekwondo und Aikido kaum über Untrainiert. Nur Stile
  mit einfachen Techniken gegen empfindliche Ziele (Krav Maga, Wing Tsun, Ju-Jutsu) bleiben deutlich besser. Das passt zum Anspruch
  dieser Stile, schnell lernbar zu sein, beruht aber auf der Annahme aus Abschnitt 3, dass Augen, Leiste und Kehlkopf unabhängig
  von der Kraft wirken (`MassScaling` ≈ 0). Diese Annahme ist der wichtigste offene Punkt für den Expertencheck.
- Mit dem Realismus stimmt auch die vierte Prüfung gegen echte Fälle (Weglaufen senkt Verletzungen), siehe `docs/KALIBRIERUNG.md` Abschnitt 4.

**Training:** Die Erfahrungsstufe ist pro Trainingslauf fest (Umgebungsparameter `experience`), weil die Beobachtung bei 47 Werten
bleibt. Für einen Vergleich Kurs / Fortgeschritten / Experte braucht es drei Läufe. Alle Erweiterungen verändern die Simulation,
**ältere `.onnx`-Modelle mit `extended_techniques: 1` müssen neu trainiert werden**. Modelle aus dem ursprünglichen Katalog
bleiben mit allen Schaltern auf 0 gültig.

Quellen:
- Beranek, V., Stastny, P., Novacek, V., Votapek, P. & Formanek, J. (2020). Upper Limb Strikes Reactive Forces in Mix Martial Art Athletes during Ground and Pound Tactics. *IJERPH* 17(21), 7782 (CC BY 4.0).
- Corcoran, D., Climstein, M., Whitting, J. & Del Vecchio, L. (2024). Impact Force and Velocities for Kicking Strikes in Combat Sports: A Literature Review. *Sports* 12(3), 74 (CC BY 4.0).
- Buśko, K. & Nikolaidis, P. T. (2018). Biomechanical characteristics of Taekwondo athletes: kicks and punches vs. laboratory tests. *Biomedical Human Kinetics* 10, 81–88.
- Fife, G. P., O'Sullivan, D. & Pieter, W. (2013). Biomechanics of head injury in Olympic taekwondo and boxing. *Biology of Sport* 30(4), 263–268.
- Smith, M. S., Dyson, R. J., Hale, T. & Janaway, L. (2000). Development of a boxing dynamometer and its punch force discrimination efficacy. *Journal of Sports Sciences* 18(6), 445–450 (Werte Elite/Fortgeschritten/Anfänger, zitiert nach Pinto et al. 2025).
- Pinto, M., Crisóstomo, J., Silva, G. & Monteiro, L. (2025). The Influence of Anthropometric Characteristics on Punch Impact. *Sports* 13(1), 12.
- Renden, P. G., Landman, A., Geerts, S. F., Jansen, S. E. M., Faber, G. S., Savelsbergh, G. J. P. & Oudejans, R. R. D. (2014). Effects of anxiety on the execution of police arrest and self-defense skills. *Anxiety, Stress & Coping* 27(1). doi:10.1080/10615806.2013.810213
- Renden, P. G., Landman, A., Savelsbergh, G. J. P. & Oudejans, R. R. D. (2015). Police arrest and self-defence skills: performance under anxiety of officers with and without additional experience in martial arts. *Ergonomics* 58(9). doi:10.1080/00140139.2015.1013578

### 3d. Test: Hängen die Spitzenplätze an Augen, Leiste und Kehlkopf?

Krav Maga und Wing Tsun liegen überall vorne. Beide setzen stark auf Techniken gegen empfindliche Ziele, für die das Modell
zwei Annahmen trifft: fast kraftunabhängig (`MassScaling` unter 0.2) und stark betäubend (`StunFactor` 1.2–1.6). Der Test
(`mono simcheck.exe massfloor 500 docs/EMPFINDLICHE_ZIELE.md`) schwächt jede Annahme einzeln ab:

| Ø Flucht bei 1.5× | wie im Modell | alle voll kraftabhängig | Wirkung × 0.5 | Wirkung × 0.33 | Wirkung × 0.25 |
|---|---:|---:|---:|---:|---:|
| Wing Tsun | 97 % (1) | 93 % (1) | 87 % (1) | 73 % (1) | 62 % (2) |
| Krav Maga | 96 % (2) | 90 % (2) | 81 % (2) | 65 % (2) | 59 % (4) |
| Karate | 63 % (6) | 52 % (6) | 63 % (3) | 63 % (3) | 63 % (1) |
| Muay Thai | 69 % (4) | 60 % (3) | 62 % (4) | 59 % (5) | 57 % (5) |

**Ergebnis:** Nicht die Kraftunabhängigkeit trägt den Vorsprung, sondern die angenommene Wirkung. Bei halber Wirkung bleiben die
beiden vorne, ab einem Viertel liegt Karate vorne. Die Frage an den Expertencheck heisst darum: *Wie zuverlässig setzt ein Treffer
in Augen oder Leiste einen Angreifer kurz ausser Gefecht?* Volle Tabellen: [`docs/EMPFINDLICHE_ZIELE.md`](EMPFINDLICHE_ZIELE.md).

### 3e. Realismus 2: Schrecksekunde, harter Boden, Streuung, gemischte Erfahrung (7. Dezember 2026)

Vier weitere Schalter, in `CombatSimulation.cs` / `TechniqueLibrary.cs` (Klasse `Realism`) und gleich in
`python/selfdefense/` (Modell `realistisch`). Standard **aus**: Ohne sie rechnet die Simulation Zahl für Zahl wie vorher
(geprüft mit derselben Zufallsstrategie, Python, 3 Stile × 6 Notlagen × kalibriert/nicht kalibriert). Zufallszahlen werden nur
gezogen, wenn ein Schalter an ist.

| Umgebungsparameter | Was er tut | Werte (Annahmen) |
|---|---|---|
| `experience: -1` | Erfahrung pro Episode zufällig Kurs / Fortgeschritten / Experte; der Agent sieht die Stufe nicht und lernt eine Strategie für alle | gleichverteilt |
| `freeze: 1` | **Schrecksekunde:** am Anfang kann die kleinere Person weder handeln noch sich bewegen. **Unter Stress langsamer:** Dauer jeder Technik × (1 + 0.15 × Stressfaktor) | Schreck gleichverteilt 0 bis 1.5 s (Kurs), 1.0 s (Fortgeschritten), 0.5 s (Experte); langsamer um 15 / 11 / 7.5 % |
| `hard_ground: 1` | **Harter Boden** (Strasse statt Matte) in einem Teil der Episoden: Takedown verletzt zusätzlich, Schläge des Angreifers am Boden wirken stärker | 50 % der Episoden, +0.06 Schaden beim Takedown, Schläge am Boden × 1.2 |
| `parameter_noise: 0.3` | **Streuung unsicherer Annahmen** pro Episode (Domain Randomization): Stress-Abzug, Trefferquote und Takedown-Chance des Angreifers je × U(1 − u, 1 + u); Techniken gegen empfindliche Ziele (`KneeGroin`, `FaceStrike`, `Bite`, `EyePoke`, `GroinKick`, `ThroatStrike`) mit Kraftabhängigkeit mindestens U(0, 2u) und betäubender Wirkung × U(1 − 2u, 1) | u = 0.3: ±30 %, Kraftabhängigkeit 0 bis 0.6, Wirkung 40 bis 100 % |

Begründung: Erstarren unter Bedrohung («freeze») ist in der Stressforschung gut belegt, die Dauer haben wir geschätzt. Die
Streuung setzt Abschnitt 3d direkt ins Training um: Der Agent kann sich nicht darauf verlassen, dass Treffer an Augen und
Leiste immer voll wirken, und muss Strategien finden, die über den ganzen Bereich funktionieren. Die Beobachtung bleibt bei 47 Werten: Erfahrung und Boden
sieht der Agent nicht, damit ältere Modelle (z. B. `offen_v1`) in Unity weiterlaufen und die Strategie für alle Stufen taugt. Config: `config/selfdefense_ppo_realistisch.yaml`.

Wirkung mit Q-Learning (UCB): `python/realismus2_vergleich.py`, Ergebnis im Bericht (Abschnitt «Realismus 2»).

## 4. Angreifer (Skript, `CombatSimulation.UpdateAttacker`)

Entscheidet alle 0.4–0.8 s:
- **Mount:** schlägt (60 %) oder festigt den Griff
- **Würgen:** verursacht laufend Schaden, festigt den Griff, selten Takedown
- **Umklammerung / Clinch:** Takedown-Chance 12–16 % → Mount
- **Handgelenk:** zieht in den Clinch (25 %) oder schlägt (40 %)
- **frei:** verfolgt mit 3.0 m/s (kleinere Person 3.5 m/s), packt (50 %) oder schlägt

Nach einem gelösten Griff braucht der Angreifer 0.6 s, um sich zu fangen.
Benommenheit und Schaden machen ihn langsamer und lockern den Griff.

## 5. Reward-Design (`DefenderAgent.cs`, im Inspector änderbar)

| Ereignis | Reward |
|---|---|
| Flucht gelungen (frei, stehend, ≥ 3 m Abstand) | +1.0 |
| Griff gelöst | +0.2 |
| Angreifer zu Boden | +0.1 |
| Angreifer kampfunfähig | +0.3 (einmal) |
| erlittener Schaden | −0.5 pro Schadenseinheit |
| Position verschlechtert (gepackt, Takedown, Mount) | −0.3 |
| verloren (Gesundheit 0 oder Zeit abgelaufen) | −1.0 |
| pro Entscheidung | −0.002 |

Die Zwischenbelohnungen (Griff gelöst, Knockdown) sind Reward Shaping. Für den Bericht lohnt sich
ein Vergleich: Training **mit** und **ohne** Shaping.

## 6. Wände und Körpergrösse

- Wände sind fest. Jede Figur hat einen Platzbedarf: kleinere Person 0.28 m, Angreifer `0.3 × massRatio^0.6` m.
  Liegende Figuren brauchen 1 m Abstand zur Wand (Kopf und Füsse bleiben in der Arena).
- Im **Clinch** und beim **Würgen** drückt der Angreifer die kleinere Person mit `0.6 m/s × √strengthRatio × Griffstärke`
  rückwärts, bis sie mit dem Rücken an der Wand steht. Gemessen wird `time_pinned_wall` (Sekunden an der Wand fixiert).
- Der Angreifer bleibt auf der Seite, von der er gegriffen hat. Passt er nicht mehr zwischen kleinerer Person und Wand,
  werden beide verschoben.
- **Underhook** (Unterhaken) kann im Clinch/Würgen die Position drehen: danach steht der Angreifer an der Wand und hält nur noch den Arm.
- Darstellung: kleinere Person 92 % der Standardgrösse, Angreifer Höhe `massRatio^0.25`, Breite `massRatio^0.6`.

## 7. Kennzahlen für die Auswertung

| Kennzahl | Bedeutung |
|---|---|
| Erfolgsrate | Anteil Episoden mit gelungener Flucht (Hauptkennzahl) |
| löst-Griff-Rate | Griffe gelöst / Einsätze einer Technik → Wirksamkeit |
| wirft-um-Rate | Angreifer zu Boden / Einsätze |
| entscheidende Technik | letzte wirksame Aktion (Griff gelöst, umgeworfen, ≥ 0.5 s benommen) vor der Flucht → Wichtigkeit |
| Erfolg mit / ohne | Erfolgsrate der Episoden, in denen die Technik (nicht) benutzt wurde (Korrelation, keine Ursache!) |
| time_pinned_wall, times_grabbed, takedowns, damage_taken | wie die Episode verlaufen ist |

## 8. Plausibilitätscheck und Sensitivität (ohne RL)

`tools/SimCheck.cs`, Politik *flee* (zufällige erlaubte Technik solange festgehalten, sonst sofort weglaufen),
1000 Episoden pro Zelle, alle Grössen 1.0–1.8. Rangliste der Stile (Erfolgsrate über alle Szenarien):

| Annahme | Rangliste |
|---|---|
| Standard (`mass_scaling_floor = 0`) | WingTsun 88 %, KravMaga 86 %, JuJutsu 79 %, Mixed 65 %, MuayThai 63 %, Judo 55 %, MMA 49 %, Kickboxing 49 %, Karate 46 %, BJJ 45 %, Wrestling 45 %, Taekwondo 28 %, Boxing 20 %, Untrained 17 %, Aikido 15 % |
| Keine Technik kraftunabhängig (`floor = 0.6`) | WingTsun 83 %, KravMaga 81 %, JuJutsu 74 %, MuayThai 61 %, Mixed 59 %, Judo 51 %, Kickboxing 47 %, MMA 46 %, Karate 45 %, Wrestling 43 %, BJJ 42 %, Taekwondo 26 %, Boxing 20 %, Untrained 17 %, Aikido 14 % |

Mit und ohne Strassen-Tricks (Masse 1.0–1.8, Zufallspolitik *flee*):

| Modus | Rangliste | entscheidende Techniken |
|---|---|---|
| ohne (`dirty_tricks: 0`) | WingTsun 92 %, KravMaga 89 %, JuJutsu 83 %, Mixed 74 %, MuayThai 63 %, Judo 54 %, MMA 49 %, Karate 48 %, Kickboxing 48 %, Wrestling 45 %, BJJ 44 %, Taekwondo 28 %, Boxing 20 %, Untrained 16 %, Aikido 15 % | |
| mit (`dirty_tricks: 1`) | WingTsun 90 %, KravMaga 89 %, Kickboxing 89 %, Taekwondo 84 %, JuJutsu 81 %, MuayThai 81 %, Karate 80 %, Untrained 76 %, Boxing 74 %, Mixed 74 %, Aikido 71 %, Judo 71 %, Wrestling 68 %, MMA 67 %, BJJ 67 % | EyePoke 24 %, GroinKick 16 %, Bite 11 %, Headbutt 10 % |

→ Im Modell gleichen Strassen-Tricks die Unterschiede zwischen den Stilen stark aus: auch „Untrained“ springt von 16 % auf 76 %.
Das ist eine direkte Folge der Annahme, dass diese Tricks fast unabhängig von der Kraft wirken (`MassScaling ≈ 0`, hoher `StunFactor`).

Beobachtungen:
- Die Rangfolge bleibt bei der Sensitivitätsanalyse stabil, die Werte sinken nur leicht. Treiber ist eher der
  **StunFactor** (Knie, Augen → lange Benommenheit → Griff lockert sich) als das MassScaling. Das ist die nächste
  Annahme, die variiert werden sollte.
- **Achtung, Zufallspolitik:** Stile mit wenigen, aber starken Techniken (Wing Tsun) sind hier bevorzugt; Stile mit vielen
  Techniken (MMA, Mixed) werden durch schlechte Zufallswahl verwässert. Erst der **trainierte RL-Agent** wählt gezielt,
  deshalb ist erst *seine* Rangliste die eigentliche Antwort.
- Stile ohne Bodentechniken (Boxen, Taekwondo, Karate, Kickboxen) haben im Szenario *Am Boden* fast 0 %.
- Befehle: `mono simcheck.exe 1.5 flee` (Tabelle), `mono simcheck.exe 1.5 flee baseline.csv 0.6` (CSV mit Floor 0.6).

## 9. Ergebnisse mit trainiertem Agenten (Q-Learning)

> Diese Ergebnisse stammen aus der Zeit vor dem erweiterten Technik-Katalog (Abschnitt 3a), also mit den ursprünglichen
> 27 Techniken. Mit dem vollen Katalog neu rechnen: `mono qlearn.exe …` (Standard = voller Katalog).

`tools/QLearning.cs`, 100'000 Episoden pro Stil, 3 Seeds, Diskont γ = 0.98 pro 0.1 s Simulationszeit (Semi-MDP:
eine Technik dauert mehrere Schritte), optimistische Startwerte, Lernrate max(0.03, 1/√Besuche).
Volle Tabellen und Grafiken: `analysis/results/zusammenfassung.md`.

Rangliste: JuJutsu 99 %, WingTsun 99 %, Mixed 97 %, KravMaga 95 %, MMA 91 %, MuayThai 84 %, Karate 77 %,
Kickboxing 73 %, Taekwondo 60 %, Wrestling 58 %, Judo 56 %, BJJ 52 %, Boxing 43 %, Aikido 32 %, Untrained 30 %.
Sensitivität (floor 0.6): Rangkorrelation 0.94. Strassen-Tricks für alle: fast alle Stile 91–100 %, Rangkorrelation −0.55.

Lehre aus einem ersten Lauf: Mit Diskont und Zeitstrafe *pro Entscheidung* statt *pro Zeit* lernte der Agent teils,
den Angreifer endlos zu schlagen statt zu fliehen (lange Techniken wurden kaum bestraft). QLearning.cs diskontiert
deshalb nach Simulationszeit.

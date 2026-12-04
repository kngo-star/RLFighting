# Kalibrierung mit echten Daten

Das ursprüngliche Kampfmodell (`docs/MODELL.md`) arbeitet mit Zahlen, die wir angenommen haben. Der **kalibrierte
Modus** ersetzt einen Teil davon durch Werte aus echten Daten:

| Bereich | Datenquelle | Was es im Modell bestimmt |
|---|---|---|
| Kraft | Studien zu Kraftunterschieden (Miller et al. 1993, Jaric 2002), Mikrozensus 2025 | wie stark die grössere Person in Armen und Beinen ist |
| Trefferquoten | 8 722 UFC-Kämpfe (2001–2026, offizielle Statistik) | wie oft Schläge, Tritte und Würfe ankommen, nach Ziel und Lage |
| Bewegungen | Motion Capture der CMU (Schläge und Tritte, Karate, Boxen) | wie lange eine Technik bis zum Treffer dauert, wie Becken und Rumpf drehen |
| Prüfung | US-Opferbefragung NCVS 1992–2002 (Kleck & Tark) | ob die Simulation in dieselbe Richtung zeigt wie echte Fälle |

**Wichtig:** Die Daten dienen zur **Kalibrierung** (Zahlen begründen) und zur **Validierung** (Ergebnis prüfen).
Gelernt wird weiterhin in der Simulation. Reinforcement Learning braucht keine Trainingsdaten.

---

## Ein- und ausschalten

| Wo | Wie |
|---|---|
| Training | `config/selfdefense_ppo_kalibriert.yaml` (enthält `calibrated: 1`) |
| Unity (Play) | Dashboard (Taste H), Knopf **„Daten: Annahmen / Daten: echt“**. Gilt ab der nächsten Episode. |
| Ohne Unity | `mono simcheck.exe 1.5 flee - 0 x calibrated` |

Standard ist das **alte Modell**. Es rechnet Zahl für Zahl genau wie vorher (mit `tools/SimCheck.cs` geprüft: identische
Ergebnisse). Darum bleiben bereits trainierte Modelle (`alle_stile_v1`) gültig, und man kann alt und kalibriert sauber vergleichen.

Zusätzlicher Parameter `strength_composition` (Standard 1):
`1` = typischer Unterschied im Körperbau zwischen kleinerer und grösserer Person (Daten: Miller 1993), `0` = nur der Grössenunterschied zählt. Gut für die Sensitivitätsanalyse.

---

## 1. Kraft: Ober- und Unterkörper getrennt

**Vorher:** eine einzige Zahl `Kraft = Masse^1.3 × 1.1`, frei angenommen.

**Jetzt:** zwei Zahlen, aus drei Quellen zusammengesetzt:

1. **Körperbau-Unterschied:** In der Studie von Miller et al. (1993) hatten Frauen etwa **52 %** der Oberkörperkraft und
   **66 %** der Unterkörperkraft der Männer. Wir nutzen diese Messungen nur, weil es dazu gute Daten gibt: als Beispiel
   für einen typischen Kraftunterschied zwischen einer kleineren und einer grösseren Person. Die Simulation legt kein Geschlecht fest.
2. **Grösse:** Kraft wächst mit Körpermasse hoch **0.67** (allometrische Skalierung, Jaric 2002).
3. **Herausrechnen der Grösse:** Ein Teil der 52 % kommt nur daher, dass Frauen im Schnitt leichter sind.
   Mit dem Gewichtsverhältnis aus dem Mikrozensus 2025 (Männer 86,5 kg, Frauen 69,7 kg, Faktor 1.24) bleibt als
   reiner Körperbau-Faktor **1.66 (Arme)** und **1.31 (Beine)**.

Formel (`Calibration.StrengthRatio`): `Kraftverhältnis = Körperbau-Faktor ^ strength_composition × Massenverhältnis ^ 0.67`

| Massenverhältnis | alt (alle Techniken) | **kalibriert: Arme** | **kalibriert: Beine** | nur Grösse (`composition 0`) |
|---|---:|---:|---:|---:|
| 1.0 | 1.10 | **1.66** | **1.31** | 1.00 |
| 1.2 | 1.39 | 1.88 | 1.48 | 1.13 |
| 1.4 | 1.70 | 2.08 | 1.64 | 1.25 |
| 1.6 | 2.03 | 2.28 | 1.80 | 1.37 |
| 1.8 | 2.36 | 2.47 | 1.94 | 1.48 |

**Gegenprobe:** Pro Kilogramm Körpergewicht ergibt das für den Oberkörper 64 %. Eine Übersichtsarbeit nennt
60–70 % (Bishop 1983, zitiert bei Brzycki). Das passt.

Jede Technik hat jetzt eine Körperregion (`Technique.Region` in `TechniqueLibrary.cs`):

| Region | Techniken | genutzt für |
|---|---|---|
| Arme (Oberkörper) | Gerade, Handballen, Hammerfaust, Ellbogen, Daumen-Befreiung, Handgelenkhebel, Würgegriff lösen, Rahmen, Augen | Griff lösen |
| Beine (Unterkörper) | alle Tritte, Knie, Gewicht senken, Brücke, Hüftflucht, Aufstehen | Griff lösen |
| ganzer Körper (Mittel aus beiden) | Fauststoss mit Hüfte, Unterhaken, Wegstossen, Hüftwurf, Kopfstoss | Griff lösen, Wand-Drehung |

Die grössere Person schlägt und würgt mit den Armen (Oberkörper-Wert) und drückt mit dem ganzen Körper zur Wand.

---

## 2. Trefferquoten aus 8 722 UFC-Kämpfen

Quelle: offizielle Statistik von ufcstats.com, gesammelt im Projekt *scrape_ufc_stats* (Greco1899, GitHub),
Kämpfe unter den heutigen Regeln vom 28.09.2001 bis 21.11.2026 (20 761 Runden). Skript: `tools/kalibrierung/ufc_kalibrierung.py`,
alle Zahlen mit 95-%-Intervallen in `docs/kalibrierung/ufc_ergebnisse.json`.

| Was | Trefferquote | Versuche |
|---|---:|---:|
| alle signifikanten Schläge | **44.9 %** | 1 473 772 |
| Ziel Kopf | 36.5 % | 1 142 672 |
| Ziel Körper | 69.2 % | 197 447 |
| Ziel Beine | 80.5 % | 133 653 |
| auf Distanz | 40.0 % | 1 229 243 |
| im Clinch (festgehalten) | 69.9 % | 123 508 |
| am Boden | 69.2 % | 121 021 |
| Takedowns (zu Boden bringen) | **37.3 %** | 50 141 |

Die Unterschiede zwischen Personen sind gross: Die Hälfte der 1 637 Kämpferinnen und Kämpfer mit mindestens 200 Versuchen
trifft zwischen 40 % und 50 % ihrer Schläge.

### So kommen die Zahlen ins Modell (`Calibration.Accuracy`)

Gerechnet wird auf der Logit-Skala (Log-Odds), damit die Werte zwischen 0 und 1 bleiben:

- **Schläge, Tritte, Knie, Ellbogen:** Ziel der Technik (Kopf/Körper/Beine) + Lage (Distanz/Clinch/Boden) aus den UFC-Daten.
  Das Niveau kommt also aus den Daten. Der Unterschied zwischen ähnlichen Techniken bleibt Modellannahme:
  Augen zu treffen ist schwerer als den Kopf allgemein (Abschlag aus `Accuracy` in `TechniqueLibrary.cs` gegenüber dem Standardwert 0.7).
- **Würfe und Hebel mit Wurf:** UFC-Takedown-Quote, Hüftwurf als Referenz.
- **Ohne Daten (bleibt Annahme):** Griff-Befreiungen, Unterhaken, Rahmen, Brücke, Hüftflucht, Beissen, Deckung.

| Technik | alt | kalibriert Distanz | kalibriert festgehalten | kalibriert Boden |
|---|---:|---:|---:|---:|
| Gerade (Jab-Cross), Handballen | 0.70 | 0.32 | 0.62 | – |
| Fauststoss zum Körper | 0.70 | 0.65 | 0.87 | – |
| Hammerfaust | 0.70 | 0.32 | 0.62 | 0.61 |
| Ellbogen | 0.75 | – | 0.68 | – |
| Knie in die Leiste | 0.55 | – | 0.77 | – |
| Schlag ins Gesicht | 0.45 | 0.14 | 0.37 | 0.36 |
| Augen | 0.35 | 0.10 | 0.27 | 0.27 |
| Tritt ans Knie | 0.60 | 0.68 | 0.88 | – |
| Frontaltritt | 0.65 | 0.59 | 0.84 | – |
| Seitwärtstritt | 0.55 | 0.49 | – | – |
| Low Kick | 0.60 | 0.68 | – | – |
| Tritt in die Hoden | 0.50 | 0.44 | 0.73 | – |
| Kopfstoss | 0.60 | – | 0.51 | – |
| Handgelenkhebel mit Wurf | 0.60 | – | 0.47 | – |
| Hüftwurf | 0.50 | 0.37 | 0.37 | – |

Die grössere Person trifft mit der UFC-Quote der Lage: **40 %** auf Distanz (vorher 55 %), **70 %** im Clinch
(vorher 55–60 %), **69 %** am Boden (vorher 65–70 %). Takedown pro Entscheidung im Clinch:
Versuchsrate 0.3 (Annahme) × Erfolgsquote 37.3 % (UFC) = **0.112** (vorher 0.12).

### Ergebnis: Reichweite allein bringt fast nichts

![Reichweite und Trefferquote](kalibrierung/ufc_reichweite.png)

In 15 407 Auswertungen (eine Person in einem Kampf) ändert 10 % mehr Reichweite die Trefferquote auf Distanz um **−0.4 Prozentpunkte**
(statistisch gesichert, aber praktisch bedeutungslos und eher durch den Kampfstil verzerrt). Bei Takedowns hat die
Körpergrösse keinen gesicherten Einfluss (−0.1 Prozentpunkte). Das Modell verwendet deshalb **keinen** Reichweiten-Effekt.
Eine Regel im Skript entscheidet das automatisch: Ein Effekt wird nur übernommen, wenn er gesichert ist **und** bei 10 %
Vorteil mehr als 1 Prozentpunkt ausmacht.

### Zusatz: Open-Weight-Kämpfe der frühen UFC

In 86 Kämpfen ohne Gewichtsklassen (1993–2001, kaum Regeln) gewann die **leichtere** Person in **48 %** der Fälle
(95-%-Intervall 37–58 %), bei mindestens 20 % Gewichtsunterschied in 55 % (n = 31, 38–71 %).
Das ist ein Hinweis, dass Technik Grösse ausgleichen kann. Aber: Die leichteren Personen waren oft Spezialisten
(z. B. Jiu-Jitsu), die sich bewusst gegen Schwerere gemeldet haben, und das Gewicht ist das zuletzt gemeldete Kampfgewicht.
**Nicht in die Simulation übernommen**, aber gut für die Diskussion im Bericht.

---

## 3. Bewegungen aus Motion Capture

Quelle: CMU Graphics Lab Motion Capture Database (frei nutzbar), BVH-Umwandlung von Bruce Hahne.
Skript: `tools/kalibrierung/mocap_timing.py`, Einzelwerte in `docs/kalibrierung/mocap_ergebnisse.json`.

| Aufnahmen | Bewegung | Anzahl | bis zum Treffer (Median) | zurück |
|---|---|---:|---:|---:|
| 144_20, 144_13 (CMU 144) | gerade Schläge | 45 | **0.24 s** | 0.17 s |
| 144_05, 144_09 (CMU 144), 135_04 (Karate) | Frontaltritte | 27 | **0.53 s** | 0.29 s |
| 13_17, 14_01, 14_02 (Männer) | Boxen | 92 | **0.25 s** | 0.25 s |
| 135_09 (Karate) | Oi-Zuki mit Schritt | 6 | 0.50 s | – |
| 135_07 (Karate) | Mawashi-Geri | 4 | 0.42 s | 0.32 s |
| 135_11 (Karate) | Yoko-Geri | 8 | 0.32 s | 0.65 s |

**Regel:** Nur Werte mit mindestens 10 Bewegungen werden verwendet (`Calibration.MinMocapSamples`).
Halbkreis- und Seitwärtstritt behalten deshalb die Modellannahme.

![Gerader Schlag, Motion Capture](kalibrierung/mocap_beispiel.png)

Was übernommen wird:

| Parameter | alt | kalibriert | wirkt auf |
|---|---:|---:|---|
| Dauer Gerade, Handballen, Fauststoss, Gesicht, Augen | 0.25–0.35 s | **0.24 s** | Simulation (nur kalibrierter Modus) |
| Dauer Frontaltritt, Tritt ans Knie, Tritt in die Hoden | 0.35–0.40 s | **0.53 s** | Simulation (nur kalibrierter Modus) |
| Ausholen der grösseren Person | 0.22 s | 0.25 s | Darstellung |
| Zurückziehen nach Schlag / Tritt | 0.35 s | 0.17 s / 0.29 s | Darstellung |
| Kinetische Kette: Becken vor der Hand | 10 % der Dauer | **28 %** | Darstellung (`HumanoidFigure.mocapChain`) |
| Kinetische Kette: Schulterachse vor der Hand | 4 % | **21 %** | Darstellung |
| Becken-Drehung bei geraden Schlägen | 0–20° | 18–30° (gemessen 31–39°) | Darstellung (`TechniqueAnimations.cs`) |
| Frontaltritt Ausholen: Oberschenkel / Knie | 100° / 110° | 115° / 95° (gemessen 131° / 84°) | Darstellung |

Die gemessenen Drehungen wurden nur teilweise übernommen, weil in der Figur das Becken die Beine mitdreht
(volle 39° würden die Füsse rutschen lassen). Beim Treffer ist das Knie im Frontaltritt gemessen noch 33° gebeugt;
die Figur streckt es weiter, weil die Kontaktprüfung mit gestrecktem Bein rechnet.

**Weiterer Befund:** Die Hand der Person aus Aufnahme 144 ist beim Schlag etwa 2.1 Körpergrössen pro Sekunde schnell, die der Boxer etwa 3.9.
Das passt zur Darstellung der kleineren Person als schwächer (Boxer sind aber zusätzlich trainiert).

Alle Darstellungswerte lassen sich im Inspector abschalten (`ArenaView.mocapTiming`, `HumanoidFigure.mocapChain`).

### Zusatz: Kyokushin-Karate (Dezember 2026)

Für die Darstellung kommen fünf weitere echte Bewegungen eines Kyokushin-Karateka dazu
(Szczęsna et al. 2021, Datensatz B0367, Lizenz CC0, Vicon 200 Hz, Plug-in Gait): Gyaku-Zuki, Mae-Geri,
Mawashi-Geri gedan (Low Kick), Mawashi-Geri jodan (High Kick) und Ushiro-Mawashi-Geri (Drehtritt).
Skript: `tools/kalibrierung/karate_clips.py` (ergänzt `Resources/Mocap/clips.json`). Die Knochen werden aus den
Gelenkmittelpunkten gebildet, die Plug-in Gait berechnet (LSJC, LEJC, LWJC, LHJC, LKJC, LAJC …).

| Clip | Zeit bis Treffer | zurück | gefundene Bewegungen |
|---|---:|---:|---:|
| Gyaku-Zuki | 0.58 s | 0.48 s | 5 |
| Mae-Geri | 0.32 s | 0.58 s | 6 |
| Mawashi-Geri gedan | 0.34 s | 0.69 s | 6 |
| Mawashi-Geri jodan | 0.38 s | 0.74 s | 6 |
| Ushiro-Mawashi-Geri | 0.43 s | 0.30 s | 6 |

Benutzt werden sie für Fauststoss (alle Stile), Frontaltritt (Karate, Taekwondo), Low Kick (alle ausser Muay Thai),
High Kick und Drehtritt. Die Zeiten fliessen **nicht** in die Simulation ein (`CalibrationData.Mocap.cs` bleibt aus CMU),
weil es nur ein Sportler ist. Der Gyaku-Zuki (0.58 s) passt zum CMU-Karate-Fauststoss (0.50 s, 6 Aufnahmen).

### Zusatz: Bewegungen aus Wettkampfvideos (nur lokal, Dezember 2026)

Für Techniken ohne freie Aufnahme (Würfe, Clinch, Befreiungen) können Bewegungen aus Wettkampfvideos geschätzt werden.
**Alles daraus bleibt lokal:** Videos, Zwischendateien und `Resources/Mocap/clips_wettkampf.json` stehen in `.gitignore`,
weil das Repo öffentlich ist. Die Simulation ändert sich dadurch nicht, nur die Darstellung der Figuren.

**Ablauf**

1. Ausschnitt schneiden: 1–3 s, eine Technik, möglichst seitliche Kamera, ohne Schnitt.
   `ffmpeg -ss 00:03:12 -t 3 -i kampf.mp4 -an clip.mp4`. Schnelle Tritte: Zeitlupen-Wiederholung für die Form nehmen
   (`--zeitlupe 4`), die Dauer aber aus der Echtzeit.
2. 3D-Bewegung schätzen mit **GVHMR** (Google-Colab-Demo, keine eigene Grafikkarte nötig; Körpermodell SMPL-X nach
   Registrierung herunterladen, darf nicht weitergegeben werden) oder **WHAM** (mehrere Personen, eine Spur pro Person).
   GVHMR-Ergebnis in Colab umwandeln, dann braucht es lokal kein torch:
   ```python
   import torch, numpy as np
   p = torch.load("hmr4d_results.pt")["smpl_params_global"]
   np.savez("clip.npz", **{k: v.cpu().numpy() for k, v in p.items()})
   ```
3. Umwandeln mit `tools/kalibrierung/video_clips.py` (nur numpy nötig):
   ```bash
   # Schlag oder Tritt: Beginn, Treffer und Ende werden gefunden
   python tools/kalibrierung/video_clips.py clip.npz --name Video_RoundKickHead_Taekwondo --art tritt --seite rechts \
       --fps 50 --quelle "WT Grand Prix 2025, Final -57 kg, Runde 2, 01:12"
   # Wurf: Bildnummern von Hand (Beginn, Moment des Wurfs, Ende), Richtung zum Gegner aus dessen Spur (WHAM)
   python tools/kalibrierung/video_clips.py wham_output.pkl --name Video_SeoiNage_Judo --art wurf --fps 25 \
       --beginn 12 --treffer 31 --ende 52 --person 1 --gegner 2 --quelle "Clubturnier 2026 (eigene Aufnahme)"
   python tools/kalibrierung/video_clips.py --liste            # vorhandene Clips
   python tools/kalibrierung/video_clips.py --loeschen NAME    # Clip entfernen
   ```
   Weitere Optionen: `--spiegeln` (Rechtsausleger bzw. anderes Bein → Figur ist „orthodox“, links = Führhand),
   `--glaetten N` (gegen Zittern, Standard 3 Bilder), `--gelenke coco17|h36m17` für reine Gelenk-Dateien,
   `--koerpermodell SMPLX_NEUTRAL.npz` für genaue Proportionen (sonst eingebautes Standard-Skelett, auf 1–2 cm genau).
   Das Skript warnt bei springenden Knochen oder schwankenden Knochenlängen (Verdeckung, vertauschte Personen).
4. In Unity: Der Clip heisst `Video_<Technik>` (für alle Stile) oder `Video_<Technik>_<Stil>` (nur dieser Stil, hat Vorrang).
   `MocapLibrary` lädt die Datei zusätzlich zu `clips.json` und spielt den Clip anstelle der Schlüsselbilder bzw. der
   CMU-/Karate-Aufnahme. Abschalten: `MocapLibrary.UseCompetitionClips = false`. Vorschau: Taste M (die Wettkampf-Clips
   kommen am Ende der Liste).

**Was geht und was nicht**

| Technikart | Qualität | Grund |
|---|---|---|
| Schläge, Tritte | gut | eine Person, gut sichtbar; schnelle Tritte verwischen bei 25–30 Bildern/s |
| Würfe, Clinch | mittel | die Körper verdecken sich; aktuelle Schätzer haben bei engem Kontakt deutliche Grenzen (Harmony4D, 2024) |
| Bodenkampf | nicht verwendet | liegend und verschlungen; Mocap wird am Boden ohnehin nicht abgespielt (`ArenaView.DefenderMocap`) |

Der Gegner reagiert in der Darstellung nicht auf den Wurf (die grössere Person bleibt bei ihren Schlüsselbildern).

**Strichliste: wie oft gelingt eine Technik?**

Für das Modell zählen Zahlen mehr als Animationen. Vorlage `tools/kalibrierung/vorlagen/wettkampf_strichliste.csv`
nach `tools/kalibrierung/daten/` kopieren, pro Versuch eine Zeile (Stil, Technik, gelungen ja/nein, optional Bildnummern
für die Dauer), dann `python tools/kalibrierung/wettkampf_statistik.py`. Ergebnis: Quote mit 95-%-Bereich und Dauer
bis Treffer pro Stil und Technik neben den Modellwerten (`Accuracy`, `Duration`), in
`tools/kalibrierung/daten/wettkampf_statistik.md`. Die Zahlen fliessen **nicht** automatisch ins Modell: Im Wettkampf sind
beide gleich schwer und gefährliche Techniken verboten, im Modell ist die grössere Person 1.0–1.8-mal so schwer. Sie
dienen dazu, Annahmen zu begründen oder zu hinterfragen (ab 10 Versuchen, wie bei Motion Capture).

**Rechtliches (Einordnung, keine Rechtsberatung)**

- Art. 24d URG erlaubt zur wissenschaftlichen Forschung Vervielfältigungen, die durch ein technisches Verfahren bedingt
  sind, wenn ein rechtmässiger Zugang besteht. Das Herausrechnen der Bewegung ist ein solches Verfahren. Ob ein
  Studienprojekt als Forschung zählt, ist nicht ganz eindeutig: kurz mit der Dozentin bzw. dem Dozenten absprechen.
- YouTube erlaubt das Herunterladen nur über eigene Funktionen oder mit Erlaubnis. Besser: Videos mit
  Creative-Commons-Lizenz (Suchfilter, Wikimedia Commons), Material vom Verband bzw. Club, eigene Aufnahmen mit
  Einverständnis.
- Im Video sind die Athletinnen und Athleten erkennbar, in den Skelettdaten nicht. Keine Videobilder im Bericht ohne
  Erlaubnis, Quelle immer angeben (`--quelle`).

---

## 4. Prüfung gegen echte Fälle

Kleck & Tark werteten die US-Opferbefragung NCVS 1992–2002 aus (733 Vergewaltigungsversuche, 1 278 sexuelle Übergriffe,
12 235 Angriffe auf Frauen). Selbstschutz-Handlungen senkten die Wahrscheinlichkeit einer vollendeten Tat deutlich und
erhöhten schwere Verletzungen nicht deutlich. Angreifen ohne Waffe und Weglaufen senkten das Verletzungsrisiko.

`SimValidation.cs` lässt dazu drei Verhaltensweisen ohne Training gegeneinander antreten (Nichtstun, nur Flucht,
Gegenwehr). Bericht: **`docs/VALIDIERUNG.md`** (Menü *SelfDefenseRL → Validierung* oder `mono simcheck.exe validate`).

| Prüfung | altes Modell | kalibriert | altes Modell + Realismus (3c) | kalibriert + Realismus |
|---|:---:|:---:|:---:|:---:|
| Gegenwehr verhindert die Tat öfter als Nichtstun | ✅ (35 % gegen 0 %) | ✅ (24 % gegen 0 %) | ✅ (20 % gegen 0 %) | ✅ (14 % gegen 0 %) |
| Gegenwehr erhöht schwere Verletzungen nicht | ✅ | ✅ | ✅ | ✅ |
| Gegenwehr senkt schwere Verletzungen | ✅ (77 % gegen 100 %) | ✅ (83 % gegen 100 %) | ✅ (82 % gegen 100 %) | ✅ (86 % gegen 100 %) |
| Weglaufen allein senkt schwere Verletzungen | ❌ | ❌ | ✅ (98 % gegen 100 %) | ✅ (98 % gegen 100 %) |

Ohne die Realismus-Erweiterungen ist das ❌ ein echter Befund: Alle sechs Szenarien starten festgehalten, am Boden oder
in einer Ecke. Dort kommt man ohne Gewalt nicht weg. In der Befragung gehören zu „ran away“ auch Fälle mit freiem
Fluchtweg. Mit den Erweiterungen (docs/MODELL.md 3c) gibt es auch betrunkene, langsamere Angreifer und Griffe, die sich
von selbst lockern; dann gelingt Weglaufen allein manchmal, und alle vier Prüfungen zeigen in dieselbe Richtung wie die
Befragung. Die Effekte sind aber klein (98 % statt 100 % schwer verletzt): Die Simulation bildet vor allem Notlagen ab,
in denen Weglaufen allein nicht reicht. Gegenwehr ohne Training gelingt mit Realismus seltener (20 % statt 35 %),
weil Stress und kampferfahrene Angreifer sie schwerer machen. `docs/VALIDIERUNG.md` zeigt die Variante mit Realismus.

---

## 5. Was sich dadurch ändert (vor dem Training)

Baseline ohne RL (`SimCheck`, Politik *flee*: zufällige Technik, solange festgehalten, dann weglaufen;
90 000 Episoden je Modell, alle Szenarien und Grössen 1.0–1.8):

| Stil | alt | kalibriert | Änderung | Rang alt → kalibriert |
|---|---:|---:|---:|---|
| Wing Tsun | 91% | 88% | -3% | 1 → 1 |
| Krav Maga | 90% | 87% | -3% | 2 → 2 |
| Ju-Jutsu | 82% | 84% | +2% | 3 → 3 |
| Alle Techniken | 72% | 74% | +1% | 4 → 4 |
| Muay Thai | 63% | 67% | +4% | 5 → 5 |
| Kickboxen | 50% | 56% | +7% | 7 → 6 |
| Judo | 54% | 49% | -5% | 6 → 7 |
| MMA | 49% | 48% | -1% | 8 → 8 |
| Karate | 46% | 47% | +1% | 9 → 9 |
| BJJ | 44% | 40% | -4% | 11 → 10 |
| Ringen | 44% | 40% | -4% | 10 → 11 |
| Taekwondo | 27% | 38% | +12% | 12 → 12 |
| Boxen | 20% | 16% | -4% | 13 → 13 |
| Aikido | 15% | 11% | -4% | 15 → 14 |
| Ohne Training | 17% | 10% | -7% | 14 → 15 |

- Die Rangfolge bleibt fast gleich (Rangkorrelation nach Spearman 0.99). Das spricht für ein robustes Ergebnis.
- **Tritte gewinnen** (Beine sind relativ stärker als Arme, Tritte auf die Beine treffen in den UFC-Daten zu 80 %).
- **Stile, die Griffe mit den Armen lösen** (BJJ, Ringen, Judo, Aikido, Boxen), verlieren etwas.
- Ohne Training wird es schwerer: Auch bei gleichem Gewicht ist die Armkraft im kalibrierten Modell 1.66-mal grösser.
- Erfolg nach Grösse (alt → kalibriert): 1.0x 67 % → 63 %, 1.4x 48 % → 48 %, 1.8x 39 % → 41 %.
  Der Grössenunterschied wirkt flacher, weil Kraft nur mit Masse^0.67 wächst statt Masse^1.3.

Die eigentliche Antwort liefert erst der **trainierte Agent**. Nächster Schritt:

```bash
mlagents-learn config/selfdefense_ppo_kalibriert.yaml --run-id=alle_stile_kalibriert
```

Danach beide Ranglisten (alle_stile_v1 gegen alle_stile_kalibriert) im Bericht vergleichen.

---

## 6. Grenzen

- **UFC ≠ Notlage:** Profis gegen Profis, gleiche Gewichtsklasse, Regeln, Handschuhe. Weder die kleinere noch die grössere
  Person in der Simulation ist ein Profi. Beide Seiten bekommen aber dieselbe Datengrundlage, der Vergleich bleibt fair.
- **Strassen-Tricks** (Augen, Leiste, Beissen) sind in der UFC verboten. Für sie gibt es keine Trefferdaten,
  nur den Abschlag aus der Modellannahme.
- **Kraftstudien** messen Mittelwerte. Einzelne Personen weichen stark ab. `strength_composition` erlaubt, das zu variieren.
- **Motion Capture:** wenige Personen (CMU 144, ein Karateka, zwei Boxer). Timing ist gut gesichert (45 bzw. 92 Bewegungen),
  einzelne Gelenkwinkel weniger.
- **Kriminologie:** US-Daten zu Übergriffen auf Frauen, Selbstauskunft. Die Simulation selbst legt kein Geschlecht fest. Es gibt keine Daten, welche *Kampfstil-Technik* in echten
  Notlagen wie oft wirkt. Das Ergebnis bleibt eine gut begründete Modellaussage, **keine Garantie**.

---

## 7. Neu berechnen

```bash
source venv/bin/activate
pip install pandas numpy scipy statsmodels matplotlib       # einmalig
python tools/kalibrierung/ufc_kalibrierung.py   # lädt die UFC-CSV nach tools/kalibrierung/daten/, schreibt CalibrationData.Ufc.cs
python tools/kalibrierung/mocap_timing.py       # lädt die BVH-Aufnahmen, schreibt CalibrationData.Mocap.cs
python tools/kalibrierung/mocap_clips.py        # CMU-Clips für die Figuren → Resources/Mocap/clips.json
python tools/kalibrierung/karate_clips.py       # Kyokushin-Clips dazu (B0367.zip vorher nach daten/karate/ entpacken, pip install c3d)
python tools/kalibrierung/video_clips.py ...    # nur lokal: Wettkampfvideo-Clips → Resources/Mocap/clips_wettkampf.json (siehe 3)
python tools/kalibrierung/wettkampf_statistik.py  # nur lokal: Strichliste auswerten → daten/wettkampf_statistik.md

# Prüfen ohne Unity
mcs -out:simcheck.exe tools/SimCheck.cs Assets/SelfDefenseRL/Scripts/{Enums,TechniqueLibrary,CombatSimulation,Calibration,CalibrationData.Ufc,CalibrationData.Mocap,SimValidation}.cs
mono simcheck.exe 1.5 flee                  # altes Modell
mono simcheck.exe 1.5 flee - 0 x calibrated # kalibriert
mono simcheck.exe validate                  # schreibt docs/VALIDIERUNG.md
```

Die UFC-Daten werden täglich aktualisiert; ein neuer Lauf kann die Zahlen leicht verändern. Die Dateien
`CalibrationData.*.cs` nie von Hand ändern, sondern die Skripte laufen lassen.

---

## Quellen

- Miller AE, MacDougall JD, Tarnopolsky MA, Sale DG (1993). Gender differences in strength and muscle fiber characteristics.
  *Eur J Appl Physiol* 66:254–262. https://pubmed.ncbi.nlm.nih.gov/8477683/
- Jaric S (2002). Muscle strength testing: use of normalisation for body size. *Sports Med* 32:615–631.
  https://rd.springer.com/article/10.2165/00007256-200232100-00002
- Brzycki M., Artikel zu Kraftunterschieden zwischen Frauen und Männern (fasst u. a. Laubach 1976 und Bishop 1983 zusammen).
  https://brzycki.scholar.princeton.edu/document/495
- Mikrozensus 2025 (Destatis), Körpergrösse und Gewicht nach Geschlecht, berichtet von AOK:
  https://www.aok.de/gp/news-pflege/newsdetail/durchschnitts-bmi-von-26-deutsche-werden-immer-schwerer
- UFC-Statistik: ufcstats.com, gesammelt von https://github.com/Greco1899/scrape_ufc_stats
- FightTracker: Real-time predictive analytics for Mixed Martial Arts bouts (arXiv 2312.11067, nutzt dieselben offiziellen UFC-Daten).
  https://arxiv.org/abs/2312.11067
- CMU Graphics Lab Motion Capture Database, http://mocap.cs.cmu.edu (BVH: https://github.com/una-dinosauria/cmu-mocap)
- Szczęsna A, Błaszczyszyn M, Pawlyta M (2021). Optical motion capture dataset of selected techniques in beginner and advanced
  Kyokushin karate athletes. *Scientific Data* 8:13. https://doi.org/10.1038/s41597-021-00801-5 · Daten (CC0):
  https://doi.org/10.6084/m9.figshare.12925757
- Shen Z, Pi H, Xia Y et al. (2024). World-Grounded Human Motion Recovery via Gravity-View Coordinates (GVHMR).
  SIGGRAPH Asia 2024. https://github.com/zju3dv/GVHMR
- Shin S, Kim J, Halilaj E, Black MJ (2024). WHAM: Reconstructing World-grounded Humans with Accurate 3D Motion. CVPR 2024.
  https://wham.is.tue.mpg.de/
- Khirodkar R, Song J-T, Cao J, Luo Z, Kitani K (2024). Harmony4D: A Video Dataset for In-The-Wild Close Human Interactions.
  NeurIPS 2024 Datasets and Benchmarks. https://jyuntins.github.io/harmony4d/
- Hackett SR, Storey JD (2016). Mixed Membership Martial Arts: Data-Driven Analysis of Winning Martial Arts Styles.
  MIT Sloan Sports Analytics Conference, Paper 1575. Nur Abgleich der Annahmen, keine Kalibrierung (docs/MODELL.md, 3b).
- Kleck G, Tark J (2004). The Impact of Victim Self-Protection on Rape Completion and Injury. NIJ, NCJ 211201.
  https://www.ojp.gov/pdffiles1/nij/grants/211201.pdf
- Tark J, Kleck G (2014). Resisting Rape: The Effects of Victim Self-Protection on Rape Completion and Injury.
  *Violence Against Women* 20(3):270–292.

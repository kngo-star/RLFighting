# CLAUDE.md – RLFighting

Reinforcement-Learning-Projekt (Unity ML-Agents): Eine kleinere, schwächere Person lernt per PPO, sich aus
Notlagen gegen eine grössere, kräftigere Person zu befreien. Verglichen werden 15 Kampfstile, 6 Szenarien und
Grössenverhältnisse 1.0–1.8x. Details: `README.md`, Modellannahmen: `docs/MODELL.md`.

## Umgebung
- Unity **6000.6.7f1** (Built-in Render Pipeline, kein URP). ML-Agents 4.0.0 ist in `Packages/com.unity.ml-agents`
  eingebettet (mit Korrektur `GetInstanceID()` → `GetHashCode()`), nicht aus der Registry.
- Python **3.10.12** in `venv/` (angelegt mit `uv`), `mlagents==1.1.0`. Mac-Workarounds: `grpcio==1.62.3`
  (über `overrides.txt`) und `setuptools<70` (wegen `pkg_resources`).
- Training: `source venv/bin/activate && mlagents-learn config/selfdefense_ppo.yaml --run-id=<name>`
  (`--force` überschreibt, `--resume` setzt fort), dann in Unity Play.
- Sprache: Code-Kommentare, UI-Texte und Antworten auf **Deutsch** (Schweizer Schreibweise, „ss“ statt „ß“).

## Aufbau (`Assets/SelfDefenseRL/Scripts`, Namespace `SelfDefenseRL`)
| Datei | Rolle |
|---|---|
| `CombatSimulation.cs` | Kampfmodell in reinem C# (ohne Unity-Abhängigkeit). Einzige Quelle für Treffer, Griffe, Schaden, Flucht. |
| `DefenderAgent.cs` | ML-Agents-Agent: 47 Observations, Aktionen (5 Bewegungen × Techniken), Action Masking, Reward |
| `TechniqueLibrary.cs` | Techniken und Stil-Tabelle (welcher Stil welche Techniken hat), `StyleSkills` (3b), `Realism` (3c: Kraftdaten, Stress, Erfahrung, Angreifer-Typen, Verletzungen, Umgebung) |
| `HumanoidFigure.cs` | Figur aus Grundkörpern; Posen, Technik-Clips, Gelenk-Federn, Treffer-Physik, Verletzungsfarben |
| `TechniqueAnimations.cs` | Schlüsselbilder pro Technik und Stil, Kampfstellungen, Reichweiten, deutsche Namen |
| `ArenaView.cs` | Verbindet Simulation und Darstellung (Positionen, Clips, Treffer nur bei echtem Kontakt) |
| `StatsHUD.cs` | Dashboard im Game-Fenster (Taste H) |
| `SceneLook.cs` | Licht, Boden, Fluchtradius (startet automatisch) |
| `Editor/SceneBuilder.cs` | Menü „SelfDefenseRL“: baut Demo-, Trainings- und Auswertungs-Szene |
| `Calibration.cs` | Kalibrierter Modus (`calibrated: 1`): Kraft Arme/Beine, Trefferquoten, Dauer aus echten Daten |
| `CalibrationData.Ufc.cs`, `CalibrationData.Mocap.cs` | **automatisch erzeugt** von `tools/kalibrierung/*.py`, nie von Hand ändern |
| `MocapLibrary.cs`, `MocapPreview.cs` | Motion-Capture-Clips (Resources/Mocap/clips.json, erzeugt von `tools/kalibrierung/mocap_clips.py`; lokal zusätzlich `clips_wettkampf.json` aus `video_clips.py`) und Vorschau (Taste M) |
| `SimValidation.cs`, `Editor/ValidationMenu.cs` | Prüfung gegen echte Fälle (Gegenwehr vs. Nichtstun) → `docs/VALIDIERUNG.md` |

## Regeln
- **Darstellung darf die Simulation nie beeinflussen.** Alles in `HumanoidFigure`, `ArenaView`, `SceneLook`,
  `StatsHUD`, `TechniqueAnimations` ist nur Optik.
- Das alte Modell (`calibrated: 0`, Standard) muss Zahl für Zahl gleich rechnen wie vorher (ältere `.onnx` bleiben gültig).
  Neue Daten-Logik nur hinter `S.Calibrated`; mit SimCheck alt gegen neu vergleichen (Ausgabe muss identisch sein).
  Realismus-Erweiterungen nur hinter eigenen Settings-Schaltern (`Settings.Defaults`); SimCheck `classic` und `norealism` müssen
  den jeweiligen Stand vorher exakt reproduzieren. Zufallszahlen nur ziehen, wenn der Schalter an ist.
- Nach jeder Änderung an `CombatSimulation.cs` oder `TechniqueLibrary.cs` mit `tools/SimCheck.cs` prüfen
  (siehe README) und die Erfolgsraten vor/nach vergleichen. Änderungen dort machen alte Modelle (`.onnx`) ungültig.
- Observation-Grösse (`DefenderAgent.ObservationSize`) oder Anzahl Techniken ändern → Szenen neu bauen
  (Menü SelfDefenseRL) und neu trainieren.
- Figuren neutral benennen: „kleinere, schwächere Person“ (im Code `Defender`) und „grössere, kräftigere Person“ (Angreifer).
- Keine `?.`/`??` auf Unity-Objekten (Unity-Null-Prüfung), kein `GetInstanceID()` (Fehler ab Unity 6.5).

## Animations-Konventionen (`TechniqueAnimations.cs`)
- Gelenk-Reihenfolge: spine, head, shoulderL, elbowL, shoulderR, elbowR, hipL, kneeL, hipR, kneeR, pelvis.
- Winkel lokal in Grad: Schulter x = −90 → Arm nach vorne; Ellbogen x < 0 beugt; Hüfte x < 0 → Bein nach vorne;
  Knie x > 0 beugt; Rumpf x > 0 → nach vorne geneigt; Rumpf y < 0 → rechte Schulter nach vorne.
- Links = Führhand/Führbein (Grundstellung „orthodox“).
- Clip-Zeit 0 → 1 = Ausholen bis Treffer (während die Technik läuft), 1 → 2 = zurück in die Stellung.
- Stil-Varianten als `Add(clip, Style.X)`, deutsche Namen in `Names`, Reichweite für Kontakt in `Reaches`.

## Nicht committen
`venv/`, `results/`, `overrides.txt`, `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `tools/kalibrierung/daten/` (heruntergeladene Rohdaten),
`Assets/SelfDefenseRL/Resources/Mocap/clips_wettkampf.json` (Bewegungen aus Wettkampfvideos, `tools/kalibrierung/video_clips.py`).

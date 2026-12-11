# RLFighting – Reproduzierbarkeit

Stand: 11. Dezember 2026. Diese Seite sagt für jedes Ergebnis im Bericht (`docs/BERICHT.md`), mit welchem Code-Stand,
welchem Befehl, welchen Versionen und welchen Zufallsstartwerten (Seeds) es entsteht und wo es abgelegt ist.
Alle Befehle im Ordner `RLFighting`, Python-Befehle im Ordner `RLFighting/python`.

## 1. Umgebung

| Teil | Version | Wo festgelegt |
|---|---|---|
| Python-Auswertung (`python/`) | Python 3.10.12; gymnasium 1.4.0, stable-baselines3 2.9.2, sb3-contrib 2.9.2, torch 2.14.1, numpy 2.2.6, pandas 2.3.3, matplotlib 3.10.9 | `python/requirements-lock.txt` (getestet); `python/requirements.txt` nennt nur Mindestversionen |
| Unity Editor | 6000.6.7f1 | `ProjectSettings/ProjectVersion.txt` |
| ML-Agents (Unity-Paket) | 4.0.0, eingebettet | `Packages/com.unity.ml-agents/package.json` |
| mlagents (Python, nur Unity-Training) | 1.1.0 mit Python 3.10, dazu numpy 1.23.5, protobuf 3.20.3, onnx 1.15.0, torch 2.14.1, grpcio 1.62.3; eigenes venv `venv/` | `tools/abschlusstraining.sh` |
| C#-Werkzeuge (`tools/*.cs`) | Mono (`mcs`, `mono`) | Befehle im `README.md` |
| Betriebssystem | Unity-Training auf macOS (Apple Silicon); Python-Rechnungen geprüft unter macOS und Linux | – |

Python-Umgebung einrichten:

```bash
cd python
python3.10 -m venv .venv && source .venv/bin/activate
pip install -r requirements-lock.txt
```

**Bekannte Stolperstelle Unity:** Mit PyTorch ab 2.9 stürzt ML-Agents 1.1 beim ersten Speichern (500'000 Schritte) ab,
weil der neue ONNX-Export protobuf 6 braucht, ML-Agents aber protobuf 3. `tools/abschlusstraining.sh` stellt den Export
auf das ältere Verfahren (`dynamo=False` in `mlagents/trainers/torch_entities/model_serialization.py`) und installiert
`onnx==1.15.0`. Wer von Hand trainiert, braucht dieselben zwei Änderungen.

## 2. Ergebnisse im Bericht und wie man sie erzeugt

Alle Python-Ergebnisse im Bericht sind mit dem Code-Stand ab Commit `222f53d` (11.12.2026, «Python rechnet jetzt wie
Unity») gerechnet. Spätere Commits ändern nur Dokumente und Auswertungsskripte, nicht die Simulation.

| Ergebnis im Bericht | Befehl | Seeds / Umfang | Dauer (ca., 2 Kerne) | Ausgabe |
|---|---|---|---|---|
| Vergleich aller Verfahren (Zufall, Monte Carlo, Q-Learning ε-greedy, Softmax und UCB, DQN, A2C, PPO) | `bash tools/python_vergleich.sh` | Training Seed 1 pro Stil, Test 150 Episoden pro Notlage mit festen Seeds (ab 10'000) | 40 Min. (Monte Carlo, Q-Learning); DQN, A2C, PPO zusätzlich ca. 45 Min. auf einem Mac, auf 2 Kernen mehrere Stunden | `python/results/vergleich_kalibriert.*`, Kopie in `docs/vergleich_verfahren/` |
| Streuung zwischen Trainingsläufen (Q-Learning UCB) | `python streuung_verfahren.py` | 5 Trainingsläufe pro Stil (Seeds 1–5) | 60 Min. | `python/results/streuung/`, Kopie in `docs/vergleich_verfahren/streuung_ucb.md` |
| Kursplan für Personal nach einem Kurstag und für Experten (Nachprüfung) | `python kursplan_nachpruefung.py --erfahrung Kurs --ohne FaceStrike,ThroatStrike --kurs KneeGroin,BridgeRoll --kurs KneeGroin,BridgeRoll,FingerPeel,ChokeDefense --kurs Elbow,BridgeRoll`; dasselbe ohne `--erfahrung` mit den Kursen `KneeGroin,BridgeRoll`, `Elbow,BridgeRoll`, `Elbow,BridgeRoll,ShihoNage,ClinchKnee` | 3 Trainingsläufe (Seeds 3–5), 300 Tests pro Notlage | je 3–4 Min. | `docs/KURSPLAN.md` |
| Kursplaner (Auswahl der Techniken, Pflege nach einem Kurstag) | `python kursplaner.py --beruf Pflege --max 2 --erfahrung Kurs --ohne FaceStrike,ThroatStrike` (ohne `--beruf` und `--max` alle Berufsgruppen, bis 5 Techniken) | 2 Läufe pro Kandidat (Seeds 1, 2), danach Nachprüfung mit 3 Läufen | 1 h (Pflege) bzw. mehrere Stunden | `python/results/kursplan/`, Kopie in `docs/KURSPLAN.md` |
| Monte Carlo gegen Q-Learning nach Grösse | `python montecarlo.py --vergleich --calibrated --episodes 5000 --seeds 2` | 6 Stile × 3 Grössen × Seeds 1 und 2 | 25 Min. | `docs/montecarlo/` (Kopie von `python/results/montecarlo_kalibriert/`) |
| Realismus 2: Wirkung in Python | `EP=4000 python realismus2_vergleich.py` | Seed 1 | 10 Min. | `docs/realismus2/vergleich.md` |
| Abgleich Python ↔ C# | `python abgleich_csharp.py` (Daten), `python abgleich_spur.py` (Schritt für Schritt, braucht `spur.exe` aus `tools/Spur.cs`), `python abgleich_rangliste.py 300` (Statistik gegen `docs/TECHNIKEN.md`) | fest | 1 Min. / 10 s / 7 Min. | Konsole |
| Rangliste der Techniken in C# | `mono simcheck.exe techniques 1.5 300 docs/TECHNIKEN.md` | fest | 3 Min. | `docs/TECHNIKEN.md` |
| PPO in Unity, Lauf 1 «offen» (Abschlusstraining) | `bash tools/abschlusstraining.sh`, dann in Unity (Szene *Training*) Play | 6 Mio. Schritte, 16 Arenen; Unity-Zufall (nicht fest) | 75 Min. | `results/offen_v1/`, Modell in `models/offen_v1.onnx` |
| PPO in Unity, Lauf 2 «realistisch» | `bash tools/abschlusstraining.sh realistisch_v1 config/selfdefense_ppo_realistisch.yaml`, dann Play | wie oben | 75 Min. | `results/realistisch_v1/`, `models/realistisch_v1.onnx` |
| Auswertung der Unity-Läufe | `python tools/auswertung_training.py offen_v1 realistisch_v1` | Mittel der letzten 10 % der Schritte | 1 Min. | `docs/training/` |
| Entscheidungsbaum (Grafik) | `python tools/zeichne_entscheidungsbaum.py` | – | Sekunden | `docs/entscheidungsbaum.png`, `.svg` |
| Kalibrierung mit echten Daten | siehe `docs/KALIBRIERUNG.md` (`tools/kalibrierung/*.py`) | – | – | `docs/kalibrierung/` |

**Python ist deterministisch:** Gleicher Code-Stand, gleiche Pakete, gleicher Befehl → Zahl für Zahl dasselbe Ergebnis.
Geprüft am 11.12.2026: Die Nachprüfung des Kursplans ergibt bei zwei Läufen dieselben Zahlen. Q-Learning mit UCB für
Karate (`python qlearning.py --style Karate --calibrated --explore ucb`) ergibt in der Umgebung aus `requirements-lock.txt`
(Python 3.10.12) und in einer anderen Umgebung (Python 3.13, numpy 2.5) dieselben 46 % → 76 % wie die Tabelle im Bericht.
Die Streuungsrechnung reproduziert mit Seed 1 genau die Werte des Vergleichs aller Verfahren.

**Unity ist es nicht:** ML-Agents mischt Stil, Notlage und Grösse mit Unitys Zufall, und 16 Arenen laufen parallel. Ein
neuer Lauf gibt im Mittel dieselben Werte, aber nicht dieselbe Lernkurve. Die trainierten Modelle liegen deshalb in `models/`.

## 3. Ältere Ergebnisse

Das Modell hat sich im Projekt verändert (Katalog, Realismus, offener Raum am 7.12., Rundung wie C# am 11.12.). Ältere
Tabellen lassen sich nur mit dem Code-Stand von damals nachrechnen: `git checkout <commit>`, Befehl ausführen, danach
`git checkout main`.

| Ergebnis | Code-Stand | Befehl |
|---|---|---|
| Tabellen in `docs/ERGEBNISSE_DEZEMBER.md` (Modell mit engem Gang) | Commit `ac1086c` (4.12.) | `python qlearning.py --style alle --explore ucb` (bzw. `epsilon`, `softmax`); `python kursplaner.py --ohne FaceStrike` |
| Vergleich aller Verfahren vor der Rundungskorrektur (10.12.) | Commit `728ffb4` | `bash tools/python_vergleich.sh tabelle` |
| Kursplan in C#, altes Modell (`analysis/kursplan/`) | Commit `970278f` (26.11.) | `mono kursplaner.exe alle 5 FaceStrike` |
| Rangliste der Stile mit 3 Seeds, altes Modell (`analysis/results/`) | Commit `1589fe6` (11.11.) | `mono qlearn.exe analysis/results/qlearning_seed1 100000 x 0 1` (Seeds 1–3), ohne die drei `Calibration`-Dateien kompilieren |

## 4. Was nicht im Repo liegt

- `results/` (ML-Agents-Checkpoints, TensorBoard-Dateien) und `python/results/`: zu gross oder jederzeit neu erzeugbar.
  Die Zahlen daraus stehen in `docs/`.
- `recordings/` (Bildschirmaufnahmen, mehrere GB): nur auf dem Rechner, auf dem trainiert wurde. Zeitraffer und Ausschnitt
  für die Präsentation: `recordings/offen_v1/Zeitraffer_offen_v1.mp4`, `recordings/realistisch_v1/Ausschnitt_realistisch_v1.mp4`.
- `Assets/SelfDefenseRL/Resources/Mocap/clips_wettkampf.json` (Bewegungen aus Wettkampfvideos): absichtlich lokal, fremde
  Aufnahmen. Ohne die Datei zeigt Unity die CMU-Bewegungen; das Training ändert sich dadurch nicht.

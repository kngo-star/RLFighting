# RLFighting – Reproduzierbarkeit

Stand: 11. Dezember 2026. Diese Seite sagt für jedes Ergebnis im Bericht (`docs/BERICHT.md`), mit welchem Befehl, welchen
Versionen und welchen Zufallsstartwerten (Seeds) es entsteht und wo es abgelegt ist. Alle Befehle im Ordner `RLFighting`.

## 1. Umgebung

| Teil | Version | Wo festgelegt |
|---|---|---|
| Unity Editor | 6000.6.7f1 | `ProjectSettings/ProjectVersion.txt` |
| ML-Agents (Unity-Paket) | 4.0.0 | `Packages/com.unity.ml-agents/package.json` |
| Python für ML-Agents | 3.10, Projekt-venv `venv/` | – |
| mlagents (Python) | 1.1.0, dazu numpy 1.23.5, protobuf 3.20.3, onnx 1.15.0, torch 2.14.1, grpcio 1.62.3 | `tools/abschlusstraining.sh` setzt numpy, protobuf und onnx auf diese Versionen |
| Python-Version der Simulation | 3.10, eigenes venv `python/.venv/` | `python/requirements.txt` (gymnasium, stable-baselines3, sb3-contrib, numpy, pandas, matplotlib, tensorboard) |
| Betriebssystem der Läufe | macOS (Apple Silicon); die Python-Rechnungen laufen auch unter Linux | – |

**Bekannte Stolperstelle:** Mit PyTorch ab 2.9 stürzt ML-Agents 1.1 beim ersten Speichern (500'000 Schritte) ab, weil der neue
ONNX-Export protobuf 6 braucht, ML-Agents aber protobuf 3. `tools/abschlusstraining.sh` stellt den Export auf das ältere Verfahren
(`dynamo=False` in `mlagents/trainers/torch_entities/model_serialization.py`) und installiert `onnx==1.15.0`. Wer von Hand trainiert,
braucht dieselben zwei Änderungen.

## 2. Ergebnisse und wie man sie erzeugt

| Ergebnis im Bericht | Befehl | Seeds / Umfang | Dauer (ca.) | Ausgabe |
|---|---|---|---|---|
| PPO in Unity, Lauf 1 «offen» (Abschlusstraining) | `bash tools/abschlusstraining.sh` dann in Unity (Szene *Training*) Play | 6 Mio. Schritte, 16 Arenen; Unity-Zufall (nicht fest) | 75 Min. | `results/offen_v1/`, Modell auch in `models/offen_v1.onnx` |
| PPO in Unity, Lauf 2 «realistisch» | `bash tools/abschlusstraining.sh realistisch_v1 config/selfdefense_ppo_realistisch.yaml` dann Play | wie oben | 75 Min. | `results/realistisch_v1/`, `models/realistisch_v1.onnx` |
| Auswertung der Unity-Läufe (Tabellen pro Stil und Notlage, Lernkurven) | `python tools/auswertung_training.py offen_v1 realistisch_v1` (Python mit tensorboard) | Mittel der letzten 10 % der Schritte | 1 Min. | `docs/training/` |
| Vergleich aller Verfahren (kalibriert) | `cd python`; `python montecarlo.py --style alle --calibrated --episodes 5000`; `python qlearning.py --style alle --calibrated --episodes 5000 --explore ucb`; dasselbe mit `--explore epsilon`; optional `bash ../tools/python_vergleich.sh` (DQN, A2C, PPO); dann `python vergleich.py --kalibriert` | Training Seed 1, Test 150 Episoden pro Notlage mit eigenen Seeds (ab 10'000) | je 25 Min. auf 1 Kern; DQN/A2C/PPO zusammen 45 Min. | `python/results/…_kalibriert/`, Tabelle und Grafik auch in `docs/vergleich_verfahren/` |
| Monte Carlo gegen Q-Learning nach Grösse | `cd python && python montecarlo.py --vergleich --calibrated --episodes 5000 --seeds 2` | 6 Stile × 3 Grössen × Seeds 1 und 2 | 20 Min. auf 2 Kernen | `docs/montecarlo/` (Kopie von `python/results/montecarlo_kalibriert/`) |
| Realismus 2: Wirkung in Python | `cd python && EP=4000 python realismus2_vergleich.py` | Seed 1 | 9 Min. auf 2 Kernen | `docs/realismus2/vergleich.md` |
| Explorationsarten (ε-greedy, Softmax, UCB), Modell Dezember | `cd python && python qlearning.py --style alle --explore ucb` (bzw. `epsilon`, `softmax`) | Seed 1 | je 15 Min. | `python/results/qlearning/…`, Zusammenfassung `docs/ERGEBNISSE_DEZEMBER.md` |
| Kursplaner pro Berufsgruppe | `cd python && python kursplaner.py --ohne FaceStrike` (Varianten in `docs/ERGEBNISSE_DEZEMBER.md`) | 2 Läufe Auswahl, 3 Läufe Nachprüfung | 30 Min. | `python/results/kursplan/kursplan.md` |
| Entscheidungsbaum (Grafik) | `python tools/zeichne_entscheidungsbaum.py` | – | Sekunden | `docs/entscheidungsbaum.png`, `.svg` |
| Kalibrierung mit echten Daten | siehe `docs/KALIBRIERUNG.md` (`tools/kalibrierung/*.py`) | – | – | `docs/kalibrierung/` |
| Ältere C#-Ergebnisse (November) | `README.md`, Abschnitt Q-Learning ohne Unity (`mono qlearn.exe …`) | Seeds 1–3 | – | `analysis/results/` |

**Python ist deterministisch:** Gleicher Befehl, gleicher Seed → Zahl für Zahl dasselbe Ergebnis (geprüft für das Standard-Modell vor
und nach den Erweiterungen «Realismus 2»). **Unity ist es nicht:** ML-Agents mischt Stil, Notlage und Grösse mit Unitys Zufall und
16 Arenen laufen parallel; ein neuer Lauf gibt im Mittel dieselben Werte, aber nicht dieselbe Lernkurve. Die trainierten Modelle liegen
deshalb in `models/`.

## 3. Was nicht im Repo liegt

- `results/` (ML-Agents-Checkpoints, TensorBoard-Dateien) und `python/results/`: zu gross oder jederzeit neu erzeugbar. Die Zahlen
  daraus stehen in `docs/`.
- `recordings/` (Bildschirmaufnahmen, mehrere GB): nur auf dem Rechner, auf dem trainiert wurde. Zeitraffer und Ausschnitt für die
  Präsentation: `recordings/offen_v1/Zeitraffer_offen_v1.mp4`, `recordings/realistisch_v1/Ausschnitt_realistisch_v1.mp4`.
- `Assets/SelfDefenseRL/Resources/Mocap/clips_wettkampf.json` (Bewegungen aus Wettkampfvideos): absichtlich lokal, fremde Aufnahmen.
  Ohne die Datei zeigt Unity die CMU-Bewegungen; das Training ändert sich dadurch nicht.

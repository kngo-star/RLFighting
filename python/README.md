# RLFighting in Python (Gymnasium + Stable-Baselines3)

Die gleiche Kampfsimulation wie in Unity, als Gymnasium-Umgebung. Hier entstehen die Ergebnisse,
Unity zeigt sie als Demo. So wie in der Coding-Session (Woche 10): `reset()`, `step()`, `terminated`, `truncated`.

## Installation

```bash
cd ~/RLFighting/python
python3 -m venv .venv && source .venv/bin/activate
pip install -r requirements-lock.txt   # getestete Versionen; requirements.txt nennt nur Mindestversionen
```

## Was wo liegt

| Datei | Inhalt | Kurs |
|---|---|---|
| `selfdefense/techniques.py` | 6 Notlagen, 15 Stile, 58 Techniken plus «nichts tun» (Modellannahmen) | – |
| `selfdefense/simulation.py` | die Umgebung: Kampfmodell mit skriptgesteuertem Angreifer | MDP (Woche 6) |
| `selfdefense/calibration.py` | Zahlen aus echten Daten (Kraftstudien, UFC, Motion Capture) | – |
| `selfdefense/env.py` | Gymnasium-Umgebung: Beobachtung, Aktion, Reward, Action Masking | Woche 1, 6, 10 |
| `qlearning.py` | tabellarisches Q-Learning, epsilon-greedy / Softmax / UCB | Woche 6, 7, 11 |
| `montecarlo.py` | Monte-Carlo-Steuerung (first-visit), Vergleich MC vs. Q-Learning nach Grösse (`--vergleich`) | Woche 6 |
| `realismus2_vergleich.py` | Wirkung von Schrecksekunde, hartem Boden und Streuung (Modell `realistisch`) | MODELL.md 3e |
| `train.py` | PPO (MaskablePPO) und DQN mit Stable-Baselines3 | Woche 9, 11 |
| `a2c.py` | Advantage Actor-Critic selbst geschrieben (Actor + Critic, n-Schritt-TD, REINFORCE mit Baseline) | Woche 12 |
| `selfdefense/masked_dqn.py` | DQN mit Action Masking und Double-DQN-Ziel | Woche 9 |
| `vergleich.py` | Grafiken: Zufall vs. Q-Learning vs. DQN vs. A2C vs. PPO | Woche 7 |
| `kursplaner.py` | Business-Anwendung: Selbstschutz-Kurs pro Berufsgruppe | Business Case |
| `kursplan_nachpruefung.py` | feste Kurse mit neuen Zufallszahlen nachprüfen (3 Min.) | Business Case |
| `streuung_verfahren.py` | Streuung von Q-Learning über 5 Trainingsläufe pro Stil | Woche 7 |
| `abgleich_csharp.py`, `abgleich_spur.py`, `abgleich_rangliste.py` | Abgleich mit C#: Daten, Schritt für Schritt mit gleichen Zufallszahlen, Statistik | – |

## Befehle

```bash
python qlearning.py --style KravMaga                 # Q-Learning für einen Stil (ca. 1 Min.)
python qlearning.py --style alle                     # alle 15 Stile
python qlearning.py --style Karate --explore ucb     # Exploration: epsilon | softmax | ucb
python train.py --algo ppo --style KravMaga          # PPO (ca. 2-3 Min.)
python train.py --algo dqn --style KravMaga          # DQN
python train.py --algo ppo --style alle              # alle Stile (ca. 30-40 Min.)
python montecarlo.py --style KravMaga                # Monte Carlo (Woche 6), ca. 1 Min.
python montecarlo.py --vergleich --calibrated        # MC vs. Q-Learning bei 1.0x/1.5x/1.8x (ca. 20 Min. auf 2 Kernen)
python a2c.py --style KravMaga                       # A2C (Woche 12), ca. 3-5 Min.
python a2c.py --style KravMaga --n 0                 # REINFORCE mit Baseline zum Vergleich
python vergleich.py                                  # Grafiken in results/
python kursplaner.py --ohne FaceStrike               # Kursplan pro Berufsgruppe
tensorboard --logdir results/tensorboard             # Lernkurve live (optional)
```

Alle Skripte haben `--calibrated` für das Modell mit echten Daten und `--help` für alle Optionen.

## Die Umgebung in Kürze

- **Episode:** startet in einer Notlage (Handgelenk, Wand, Umklammerung, Würgen, Boden, Ecke). Endet mit
  Flucht (≥ 3 m frei) oder Niederlage (`terminated`) oder nach 30 s (`truncated`).
- **Aktion:** eine von 59 Aktionen (58 Techniken und «nichts tun»). Die Bewegung macht eine feste Regel (weg vom Angreifer).
  Ein Schritt dauert, bis die Technik fertig ist.
- **Beobachtung:** 90 Zahlen (Szenario, Griff, eigener Zustand, Angreifer, Abstand, Wand, Zeit, Maske).
- **Action Masking:** Ein Stil ist eine Teilmenge der Techniken. `env.action_masks()` sagt, was erlaubt ist.
- **Reward:** Flucht +1, Griff gelöst +0.2, Angreifer kampfunfähig +0.3, zu Boden +0.1, Position verbessert +0.1,
  Position verschlechtert −0.3, Schaden −0.5 pro Einheit, verloren −1, pro Entscheidung −0.001.

Die Simulation ist eine 1:1-Übersetzung von `Assets/SelfDefenseRL/Scripts/CombatSimulation.cs`. Die Zeitzähler runden
wie C# auf `float` (`_f32` in `selfdefense/simulation.py`); ohne diese Rundung bewertete Python schnelle Schläge zu gut.
Prüfung: `python abgleich_spur.py` spielt dieselben Episoden mit demselben Zufallsgenerator in C# und Python, jede endet
gleich (braucht Mono und `spur.exe`, siehe `tools/Spur.cs`). Wer am Modell etwas ändert, muss es an beiden Orten ändern.

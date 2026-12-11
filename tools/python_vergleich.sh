#!/bin/bash
# Vergleich aller Lernverfahren in Python mit dem kalibrierten Modell vom Dezember 2026 (offener Raum).
# Erzeugt die Tabelle «Vergleich aller Verfahren mit demselben Modell» im Bericht (docs/BERICHT.md).
#
# Aufruf im Ordner RLFighting:
#   bash tools/python_vergleich.sh            # alles: Monte Carlo, Q-Learning (ε-greedy, Softmax, UCB), DQN, A2C, PPO
#   bash tools/python_vergleich.sh tabelle    # nur Monte Carlo und Q-Learning (ohne PyTorch, ca. 30 Min.)
#
# Dauer: Tabellenverfahren ca. 30 Min. (Mac mit Apple Silicon) bis 1 h (2 Kerne), DQN/A2C/PPO zusätzlich 30–60 Min.
# auf dem Mac; auf einem Rechner mit nur 2 Kernen mehrere Stunden.
# Erst NACH einem Unity-Training starten, sonst bremst es Unity.
# Ergebnisse: python/results/<verfahren>_kalibriert/, Tabelle: python/results/vergleich_kalibriert.md/.png/.csv
# Alle Zufallsstarts sind fest (Seeds in den Skripten): gleiche Pakete (requirements-lock.txt) → gleiche Zahlen.
cd "$(dirname "$0")/../python" || exit 1

# Eigene Umgebung für die Python-Version, damit die ML-Agents-Pakete im Projekt-venv unangetastet bleiben
if [ ! -d .venv ]; then
  echo "== Python-Umgebung einrichten (einmalig, ca. 2 Min.)"
  python3.10 -m venv .venv || python3 -m venv .venv
  .venv/bin/pip install -q --upgrade pip
  .venv/bin/pip install -q -r requirements-lock.txt
fi
source .venv/bin/activate

# Auf dem Mac den Ruhezustand verhindern (auf anderen Systemen nicht nötig)
if command -v caffeinate >/dev/null 2>&1; then caffeinate -dimsu -w $$ & fi

mkdir -p logs
echo "== Monte Carlo und Q-Learning (ε-greedy, Softmax, UCB) für alle 15 Stile, je 5'000 Episoden"
python montecarlo.py --style alle --calibrated --episodes 5000 --test 150             > logs/montecarlo_alle.txt 2>&1 &
python qlearning.py  --style alle --calibrated --episodes 5000 --test 150 --explore epsilon > logs/qlearning_epsilon_alle.txt 2>&1 &
wait
python qlearning.py  --style alle --calibrated --episodes 5000 --test 150 --explore ucb     > logs/qlearning_ucb_alle.txt 2>&1 &
python qlearning.py  --style alle --calibrated --episodes 5000 --test 150 --explore softmax > logs/qlearning_softmax_alle.txt 2>&1 &
wait

if [ "$1" != "tabelle" ]; then
  python -c "import torch, stable_baselines3, sb3_contrib" || { echo "PyTorch fehlt: pip install -r requirements-lock.txt"; exit 1; }
  STEPS=100000
  echo "== DQN, A2C und PPO für alle 15 Stile, je $STEPS Entscheidungen (gleichzeitig)"
  python train.py --algo dqn --style alle --calibrated --steps $STEPS --test 150 > logs/dqn_alle.txt 2>&1 &
  python a2c.py              --style alle --calibrated --steps $STEPS --test 150 > logs/a2c_alle.txt 2>&1 &
  python train.py --algo ppo --style alle --calibrated --steps $STEPS --test 150 > logs/ppo_alle.txt 2>&1 &
  wait
fi

echo "== Tabelle und Grafiken"
python vergleich.py --kalibriert
echo "Fertig: python/results/vergleich_kalibriert.md (Tabelle), .png (Grafik), lernkurven_kalibriert.png"

#!/bin/bash
# Vergleich aller Verfahren in Python mit dem Modell vom Dezember 2026 (kalibriert, offener Raum):
#   DQN, A2C und PPO (brauchen PyTorch) für alle 15 Stile. Monte Carlo und Q-Learning rechnet Claude separat.
# Erst NACH dem Unity-Training starten, sonst bremst es Unity.
# Aufruf im Ordner RLFighting:   bash tools/python_vergleich.sh
# Dauer: etwa 30–60 Minuten (die drei Verfahren laufen gleichzeitig). Ergebnisse: python/results/<verfahren>_kalibriert/
cd "$(dirname "$0")/../python" || exit 1

# Eigenes venv für die Python-Version, damit die ML-Agents-Pakete im Projekt-venv unangetastet bleiben
if [ ! -d .venv ]; then
  echo "== Python-Umgebung einrichten (einmalig, ca. 2 Min.)"
  python3.10 -m venv .venv || python3 -m venv .venv
  .venv/bin/pip install -q --upgrade pip
  .venv/bin/pip install -q -r requirements.txt
fi
source .venv/bin/activate
python -c "import torch, stable_baselines3, sb3_contrib, gymnasium; print('Pakete ok, torch', torch.__version__)" || exit 1

STEPS=100000
echo "== DQN, A2C und PPO für alle 15 Stile, je $STEPS Entscheidungen (gleichzeitig)"
mkdir -p logs
python train.py --algo dqn --style alle --calibrated --steps $STEPS --test 150 > logs/dqn_alle.txt 2>&1 &
python a2c.py          --style alle --calibrated --steps $STEPS --test 150 > logs/a2c_alle.txt 2>&1 &
python train.py --algo ppo --style alle --calibrated --steps $STEPS --test 150 > logs/ppo_alle.txt 2>&1 &
caffeinate -dimsu -w $$ &
wait
echo "== Fertig. Letzte Zeilen:"
tail -n 4 logs/dqn_alle.txt logs/a2c_alle.txt logs/ppo_alle.txt
echo "Bitte Claude Bescheid geben («weiter»)."

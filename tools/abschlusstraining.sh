#!/bin/bash
# Abschlusstraining RLFighting (7.12.2026)
#   1. TensorBoard starten (Lernkurve live: http://localhost:6006)
#   2. Bildschirmaufnahme in 5-Minuten-Stücken + PPO-Training bis zum Ende (6 Mio. Schritte)
# GitHub (alte Zweige löschen, pushen) ist ein eigenes Skript: tools/github_aufraeumen.sh
# Aufruf im Ordner RLFighting:   bash tools/abschlusstraining.sh
# Wenn im Terminal "Start training by pressing the Play button" steht: in Unity auf Play drücken.

cd "$(dirname "$0")/.." || exit 1
RUN=offen_v1
CONFIG=config/selfdefense_ppo_offen.yaml
REC_DIR=recordings/$RUN
mkdir -p "$REC_DIR"

source venv/bin/activate

echo "== 1/2 TensorBoard: http://localhost:6006"
pkill -f "tensorboard --logdir results" 2>/dev/null
nohup tensorboard --logdir results --port 6006 > "$REC_DIR/tensorboard.log" 2>&1 &

echo "== 2/2 Bildschirmaufnahme und Training"
# Aufnahme in Stücken von 5 Minuten, solange das Training läuft (jedes Stück ist eine fertige .mov-Datei)
(
  i=1
  while [ ! -f "$REC_DIR/.fertig" ]; do
    screencapture -v -V 300 "$REC_DIR/teil_$(printf %03d $i).mov" < /dev/null > /dev/null 2>&1
    i=$((i+1))
  done
) &
REC_LOOP=$!

# Mac während des Trainings wach halten
caffeinate -dimsu -w $$ &

mlagents-learn "$CONFIG" --run-id=$RUN
STATUS=$?

touch "$REC_DIR/.fertig"
echo
echo "Training beendet (Status $STATUS). Die letzte Aufnahme läuft noch bis zu 5 Minuten weiter."
echo "Modell:    results/$RUN/SelfDefense.onnx"
echo "Aufnahmen: $REC_DIR/"
wait $REC_LOOP
echo "Aufnahme fertig."

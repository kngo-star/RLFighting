#!/bin/bash
# Abschlusstraining RLFighting (7.12.2026)
#   1. alte Zweige auf GitHub löschen (alle sind in main enthalten)
#   2. main auf GitHub pushen
#   3. TensorBoard starten (Lernkurve live: http://localhost:6006)
#   4. Bildschirmaufnahme in 5-Minuten-Stücken + PPO-Training bis zum Ende (6 Mio. Schritte)
# Aufruf im Ordner RLFighting:   bash tools/abschlusstraining.sh
# Wenn im Terminal "Start training by pressing the Play button" steht: in Unity auf Play drücken.

cd "$(dirname "$0")/.." || exit 1
RUN=offen_v1
CONFIG=config/selfdefense_ppo_offen.yaml
REC_DIR=recordings/$RUN
mkdir -p "$REC_DIR"

echo "== 1/4 Alte Zweige auf GitHub löschen"
for b in flucht-anzeige realismus staerken-pro-stil erweiterter-technik-katalog \
         backup/erweiterter-technik-katalog-original wip/ppo-ohne-unity \
         python-modell-dezember wettkampfvideos; do
  git push origin --delete "$b" 2>&1 | tail -1
done
git fetch --prune origin -q

echo "== 2/4 main auf GitHub pushen"
git push origin main || echo "!! Push fehlgeschlagen. Das Training startet trotzdem."

source venv/bin/activate

echo "== 3/4 TensorBoard: http://localhost:6006"
pkill -f "tensorboard --logdir results" 2>/dev/null
nohup tensorboard --logdir results --port 6006 > "$REC_DIR/tensorboard.log" 2>&1 &

echo "== 4/4 Bildschirmaufnahme und Training"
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

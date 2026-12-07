#!/bin/bash
# Abschlusstraining RLFighting (7.12.2026)
#   1. TensorBoard starten (Lernkurve live: http://localhost:6006)
#   2. Bildschirmaufnahme in 5-Minuten-Stücken + PPO-Training bis zum Ende (6 Mio. Schritte)
# GitHub (alte Zweige löschen, pushen) ist ein eigenes Skript: tools/github_aufraeumen.sh
# Aufruf im Ordner RLFighting:   bash tools/abschlusstraining.sh [run-id] [config]
#   ohne Angaben: offen_v1 mit config/selfdefense_ppo_offen.yaml; gibt es den Lauf schon, macht er dort weiter (--resume).
# Wenn im Terminal "Start training by pressing the Play button" steht: in Unity auf Play drücken.

cd "$(dirname "$0")/.." || exit 1
RUN=${1:-offen_v1}
CONFIG=${2:-config/selfdefense_ppo_offen.yaml}
REC_DIR=recordings/$RUN
mkdir -p "$REC_DIR"

source venv/bin/activate

# ML-Agents 1.1 braucht ältere Pakete. Im venv waren neuere installiert (numpy 2.x, protobuf 7.x),
# z. B. durch die Python-Version mit Stable-Baselines3 → ML-Agents stürzt beim Start ab. Hier auf die verlangten Versionen setzen.
echo "== ML-Agents-Pakete prüfen"
pip install -q "numpy>=1.23.5,<1.24" "protobuf>=3.6,<3.21" "cattrs>=1.1,<1.7" "onnx==1.15.0"   # grpcio bleibt (alte lässt sich auf dem Mac nicht bauen)
if ! python -c "import mlagents.trainers.trainer_controller, mlagents.trainers.learn" ; then
  echo "!! ML-Agents lässt sich nicht laden. Bitte die Meldung oben an Claude schicken."; exit 1
fi
# PyTorch 2.9+ exportiert ONNX standardmässig mit dem neuen Verfahren (braucht onnxscript + protobuf 6).
# ML-Agents braucht protobuf 3 → den älteren TorchScript-Export verwenden (dynamo=False). Sonst Absturz beim ersten Speichern (500'000 Schritte).
python - <<'PY'
import mlagents.trainers.torch_entities.model_serialization as m
p = m.__file__; s = open(p).read()
if "dynamo=False" not in s:
    s = s.replace("dynamic_axes=self.dynamic_axes,\n", "dynamic_axes=self.dynamic_axes,\n                dynamo=False,\n", 1)
    open(p, "w").write(s); print("ML-Agents: ONNX-Export auf dynamo=False gestellt")
PY
# Probe: kann ein kleines Netz als .onnx gespeichert werden (wie bei jedem Checkpoint)?
if ! python -W ignore -c "
import torch, tempfile, os
net = torch.nn.Sequential(torch.nn.Linear(4, 8), torch.nn.ReLU(), torch.nn.Linear(8, 2))
f = os.path.join(tempfile.mkdtemp(), 'probe.onnx')
torch.onnx.export(net, (torch.zeros(1, 4),), f, opset_version=9, input_names=['x'], output_names=['y'], dynamic_axes={'x': {0: 'b'}}, dynamo=False)
assert os.path.getsize(f) > 0
print('ONNX-Export-Probe: ok')
"; then
  echo "!! Das Speichern als .onnx klappt nicht. Bitte die Meldung oben an Claude schicken."; exit 1
fi

RESUME=""
if [ -f "results/$RUN/SelfDefense/checkpoint.pt" ]; then
  RESUME="--resume"; echo "== Lauf $RUN gibt es schon: mache beim letzten Checkpoint weiter"
elif [ -d "results/$RUN" ]; then
  RESUME="--force"; echo "== Lauf $RUN hat noch keinen Checkpoint: beginne neu"
fi

# Reste eines früheren Starts beenden (alte Aufnahme-Schleife)
pkill -f "sleep 310" 2>/dev/null; pkill -INT -x screencapture 2>/dev/null; sleep 1

# Test: darf Terminal den Bildschirm aufnehmen?
rm -f "$REC_DIR/.fertig" "$REC_DIR/test.mov"
sleep 5 | screencapture -x -v -V 2 "$REC_DIR/test.mov" > /dev/null 2>&1
if [ ! -s "$REC_DIR/test.mov" ]; then
  echo "!! Bildschirmaufnahme nicht erlaubt. Systemeinstellungen → Datenschutz & Sicherheit →"
  echo "   Bildschirm- & Systemaudioaufnahme → Terminal einschalten, Terminal neu öffnen, Skript neu starten."
  echo "   (Das Training startet trotzdem, nur ohne Aufnahme.)"
fi
rm -f "$REC_DIR/test.mov"

echo "== 1/2 TensorBoard: http://localhost:6006"
pkill -f "tensorboard --logdir results" 2>/dev/null
nohup tensorboard --logdir results --port 6006 > "$REC_DIR/tensorboard.log" 2>&1 &

echo "== 2/2 Bildschirmaufnahme und Training"
# Aufnahme in Stücken von 5 Minuten, solange das Training läuft (jedes Stück ist eine fertige .mov-Datei)
(
  i=$(( $(ls "$REC_DIR"/teil_*.mov 2>/dev/null | wc -l) + 1 ))   # bei Neustart weiterzählen, nichts überschreiben
  while [ ! -f "$REC_DIR/.fertig" ]; do
    # stdin bleibt offen (sleep), sonst bricht screencapture sofort ab; -V 300 beendet jedes Stück nach 5 Min.
    sleep 310 | screencapture -x -v -V 300 "$REC_DIR/teil_$(printf %03d $i).mov" > /dev/null 2>&1
    i=$((i+1))
  done
) &
REC_LOOP=$!

# Mac während des Trainings wach halten
caffeinate -dimsu -w $$ &

mlagents-learn "$CONFIG" --run-id=$RUN $RESUME
STATUS=$?

touch "$REC_DIR/.fertig"
# Aufnahme sauber beenden (SIGINT schliesst die Datei ab), nicht 5 Minuten warten
pkill -INT -x screencapture 2>/dev/null; sleep 3; pkill -f "sleep 310" 2>/dev/null
kill $REC_LOOP 2>/dev/null
echo
echo "Training beendet (Status $STATUS)."
echo "Modell:    results/$RUN/SelfDefense.onnx"
echo "Aufnahmen: $REC_DIR/"

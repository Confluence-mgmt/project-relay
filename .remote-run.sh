set -e; export RELAY_ANIM_HOME=/tmp/anim; mkdir -p $RELAY_ANIM_HOME/assets /tmp/o; t0=$SECONDS
sed -i "s/windowTicks: 6,/windowTicks: 15,/" Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs; grep -n windowTicks Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs
python3 -m pip install --break-system-packages -q uv pillow numpy; export PATH=$HOME/.local/bin:$PATH
uv venv -q --python 3.13 $RELAY_ANIM_HOME/venv; uv pip install -q --python $RELAY_ANIM_HOME/venv/bin/python bpy==5.3.1 numpy==2.5.3 pillow opencv-python-headless scipy
(sudo apt-get update -q; sudo apt-get install -y -q ffmpeg libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libsm6 libxkbcommon0) >/dev/null 2>&1 || true
bash Tools/characters/setup.sh 2>&1 | tail -1; P="$RELAY_ANIM_HOME/venv/bin/python"; K=Tools/characters/kite; T=Tools/characters/factory; echo "tools $((SECONDS-t0)) s"
G=$RELAY_ANIM_HOME/assets/kite; $P -I $K/make.py sculpt /tmp/kite-sculpt.pkl 2>&1 | tail -1; $P -I $K/make.py game /tmp/kite-sculpt.pkl $G 2>&1 | grep -E "KIND|done|Error|File"; cat $G/numbers.json
if false; then POSE=draw $P -I $K/show.py $G game $G/game.png 480 300 32 >/dev/null 2>&1; POSE=draw $P -I $K/show.py $G maskgame $G/maskgame.png 480 300 1 >/dev/null 2>&1; python3 $T/gates.py $G || true; for v in quarter back; do POSE=ready $P -I $K/show.py $G $v /tmp/o/$v.png 900 1100 24 >/dev/null 2>&1; done; fi
echo "kite $((SECONDS-t0)) s"
$P -I $T/build.py jinwoo /tmp/jinwoo-sculpt.pkl | tail -1; $P -I $T/gamemesh.py /tmp/jinwoo-sculpt.pkl /tmp/jinwoo 2>&1 | tail -1
B=Tools/characters/braum/make.py; sed -i 's/; v = v \* (\.42 + \.72 \* dark + \(.*\)legs\[k\])) \* (1 - \.10 \* legs\[k\])\[:, None\]; v \*=/; v = v * ((.42 + .72 * dark + \1legs[k])) * (1 - .10 * legs[k]))[:, None]; v *=/' Tools/characters/braum/finish.py; $P -I $B sculpt /tmp/braum-sculpt.pkl | tail -1; $P -I $B game /tmp/braum-sculpt.pkl /tmp/braum 2>&1 | tail -1
echo "heroes $((SECONDS-t0)) s"; export JINWOO=/tmp/jinwoo BRAUM=/tmp/braum
export HEROES=$PWD/Tools/characters; S=$G; R="$P -I $K/show.py $S"; O=/tmp/o; B2=/tmp/jinwoo,/tmp/braum:braum
sh1(){ n=$1; shift; env "$@" 2>&1 | grep -E "RENDERED|Error|line " || true; }
POSE=draw $R game $G/game.png 480 300 32 >/dev/null 2>&1; POSE=draw $R maskgame $G/maskgame.png 480 300 1 >/dev/null 2>&1; python3 $T/gates.py $G || true
POSE=ready $R face $O/face.png 800 900 32 2>&1 | grep -E "RENDERED|Error" 
for v in full quarter bow back; do POSE=ready $R $v $O/turn-$v.png 640 800 24 2>&1 | grep -E "RENDERED|Error"; done
POSE=draw $R quarter $O/draw.png 800 1000 24 2>&1 | grep -E "RENDERED|Error"
for p in ready draw; do BESIDE=$B2 POSE=$p $R game $O/size-$p.png 640 360 32 2>&1 | grep -E "RENDERED|Error"; BESIDE=$B2 ZOOM=2 POSE=$p $R game $O/double-$p.png 1280 720 24 2>&1 | grep -E "RENDERED|Error"; done
echo "shots $((SECONDS-t0)) s"; cd $O; for f in *.png; do python3 -c "import sys;from PIL import Image;Image.open(sys.argv[1]).convert('RGB').save(sys.argv[1][:-3]+'jpg',quality=93)" $f; rm $f; done
for f in *; do echo "BEGIN64 $f"; base64 -w 4000 $f; echo END64; done

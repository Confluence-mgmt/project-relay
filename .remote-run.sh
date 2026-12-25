set -e; export RELAY_ANIM_HOME=/tmp/anim; mkdir -p $RELAY_ANIM_HOME/assets /tmp/o; t0=$SECONDS
sed -i "s/windowTicks: 6,/windowTicks: 15,/" Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs; grep -n windowTicks Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs
python3 -m pip install --break-system-packages -q uv pillow numpy; export PATH=$HOME/.local/bin:$PATH
uv venv -q --python 3.13 $RELAY_ANIM_HOME/venv; uv pip install -q --python $RELAY_ANIM_HOME/venv/bin/python bpy==5.3.1 numpy==2.5.3 pillow opencv-python-headless scipy
(sudo apt-get update -q; sudo apt-get install -y -q ffmpeg libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libsm6 libxkbcommon0) >/dev/null 2>&1 || true
bash Tools/characters/setup.sh 2>&1 | tail -1; P="$RELAY_ANIM_HOME/venv/bin/python"; K=Tools/characters/kite; T=Tools/characters/factory; echo "tools $((SECONDS-t0)) s"
G=$RELAY_ANIM_HOME/assets/kite; $P -I $K/make.py sculpt /tmp/ks.pkl 2>&1 | tail -1; $P -I $K/make.py game /tmp/ks.pkl $G 2>&1 | grep -E "KIND|done|Error|File"; cat $G/numbers.json
if false; then POSE=draw $P -I $K/show.py $G game $G/game.png 480 300 32 >/dev/null 2>&1; POSE=draw $P -I $K/show.py $G maskgame $G/maskgame.png 480 300 1 >/dev/null 2>&1; python3 $T/gates.py $G || true; for v in quarter back; do POSE=ready $P -I $K/show.py $G $v /tmp/o/$v.png 900 1100 24 >/dev/null 2>&1; done; fi
echo "kite $((SECONDS-t0)) s"
$P -I $T/build.py jinwoo /tmp/js.pkl | tail -1; $P -I $T/gamemesh.py /tmp/js.pkl /tmp/jinwoo 2>&1 | tail -1
B=Tools/characters/braum/make.py; sed -i 's/; v = v \* (\.42 + \.72 \* dark + \(.*\)legs\[k\])) \* (1 - \.10 \* legs\[k\])\[:, None\]; v \*=/; v = v * ((.42 + .72 * dark + \1legs[k])) * (1 - .10 * legs[k]))[:, None]; v *=/' Tools/characters/braum/finish.py; $P -I $B sculpt /tmp/bs.pkl | tail -1; $P -I $B game /tmp/bs.pkl /tmp/braum 2>&1 | tail -1
echo "heroes $((SECONDS-t0)) s"; export JINWOO=/tmp/jinwoo BRAUM=/tmp/braum
ln -sfn /tmp/jinwoo $RELAY_ANIM_HOME/assets/jinwoo; cat > /tmp/plate.py <<'X'
import sys, json, subprocess, numpy as np; sys.path[:0]=['Tools/animation','Tools/effects']
from relay_anim import body, show as S; from relay_anim.clip import Clip; from relay_anim.m3 import v
from pathlib import Path
o=Path(sys.argv[1]); o.mkdir(parents=True,exist_ok=True); m=S.simulate(lambda t:(Clip('jinwoo_idle').pose(t%66),v(0,0,0),0),[0],[],lambda *a:v(0,0,0)); np.savez(o/'z.npz',**S.pack(m),tilt=np.zeros((1,3)),lamps=np.zeros((1,2,5)),foe=1)
j=body.job(poses=str(o/'z.npz'),out=str(o),size=[1280,720],scale=112,posts=[],crowd=None,foe=False,lamps=2,samples=28,only=[0],part='plate'); (o/'p.json').write_text(json.dumps(j))
r=subprocess.run([str(body.HOME/'venv/bin/python'),str(body.TOOL/'blender/arena.py'),str(o/'p.json')],capture_output=True,text=True); print(r.stdout[-300:], r.stderr[-1500:] if r.returncode else '')
X
PYTHONPATH= $P /tmp/plate.py $RELAY_ANIM_HOME/work/plate-1280x720-112
echo "plate $((SECONDS-t0)) s"; F=Tools/animation/kite/film.py
$P $F /tmp/film draw $(seq 241 .5 473.5); echo "drawn $((SECONDS-t0)) s"
[ -z "250 257 260 304 308 313 340 345 349 379 384 389 451 453" ] || { $P $F /tmp/film sheet 250 257 260 304 308 313 340 345 349 379 384 389 451 453; cp /tmp/film/sheet.jpg /tmp/o/sheet.jpg; }
$P $F /tmp/film join $(seq 241 .5 473.5); cp /tmp/film/*.mp4 /tmp/o/part2.mp4; echo "film $((SECONDS-t0)) s"; cd /tmp/o; ls -la
for f in *.png; do [ -f $f ] || continue; python3 -c "import sys;from PIL import Image;Image.open(sys.argv[1]).convert('RGB').save(sys.argv[1][:-3]+'jpg',quality=92)" $f; rm $f; done
for f in *; do echo "BEGIN64 $f"; base64 -w 4000 $f; echo END64; done

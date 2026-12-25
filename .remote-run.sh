set -e
t0=$SECONDS
( sudo apt-get update -qq; sudo apt-get install -y -qq libxrender1 libxi6 libxkbcommon0 libsm6 libgl1 libegl1 libxxf86vm1 libxfixes3 ) >/dev/null 2>&1
pip install -q --break-system-packages uv >/dev/null 2>&1; export PATH=$PATH:$HOME/.local/bin; H=$HOME/.cache/relay-animation; mkdir -p $H; uv venv -q --python 3.13 $H/venv; uv pip install -q --python $H/venv/bin/python bpy==5.3.1 numpy pillow
bash Tools/characters/setup.sh >/dev/null; PY=$H/venv/bin/python; K=Tools/characters/mira; O=/tmp/o; mkdir -p $O; echo "ready $((SECONDS-t0))"; nproc
send() { tar cz -C $O "$@" | base64 -w 3000 | sed 's/^/@@/'; }
$PY -I $K/make.py sculpt $O/mira-sculpt.pkl | tail -1
$PY -I $K/make.py game $O/mira-sculpt.pkl $O/game > $O/game.log 2>&1 || true; grep -E "KIND|STEP|Error|error" $O/game.log | tail -30
render() { $PY -I $K/show.py "$@" 2>&1 | grep -E "REND|Err" || true; }
render $O/game game,maskgame $O/g.png 480 300 24; cp $O/g-game.png $O/game/game.png; cp $O/g-maskgame.png $O/game/maskgame.png; $PY -I Tools/characters/factory/gates.py $O/game || true
ZOOM=3 render $O/game game $O/big.png 720 520 20
render $O/game full,face,quarter $O/v.png 600 820 24; BARE=1 render $O/game turn0,turn45,turn90,turn135,turn180,turn225,turn270,turn315 $O/t.png 460 620 20
:
$PY -I - <<X
from PIL import Image; import glob
for f in glob.glob("$O/*.png"): Image.open(f).convert("RGB").save(f[:-3]+"jpg",quality=90)
X
mkdir -p $O/pic; mv $O/*.jpg $O/pic/; rm -f $O/game/points*; send pic game

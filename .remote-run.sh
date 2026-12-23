set -e; export RELAY_ANIM_HOME=/tmp/anim; mkdir -p $RELAY_ANIM_HOME /tmp/o; t0=$SECONDS
python3 -m pip install --break-system-packages -q uv pillow numpy; export PATH=$HOME/.local/bin:$PATH
uv venv -q --python 3.13 $RELAY_ANIM_HOME/venv; uv pip install -q --python $RELAY_ANIM_HOME/venv/bin/python bpy==5.3.1 numpy==2.5.3 pillow
sudo apt-get install -y -q libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libsm6 libxkbcommon0 >/dev/null 2>&1 || true
bash Tools/characters/setup.sh 2>&1 | tail -1; P="$RELAY_ANIM_HOME/venv/bin/python -I"; K=Tools/characters/kite; T=Tools/characters/factory; echo "tools $((SECONDS-t0)) s"
$P $K/make.py sculpt /tmp/kite-sculpt.pkl 2>&1 | tail -25; S=/tmp/kite-sculpt.pkl; echo "sculpt $((SECONDS-t0)) s"
$P $K/make.py game /tmp/kite-sculpt.pkl /tmp/kite 2>&1 | grep -v WARNING | grep -E "KIND|done|Error|File" ; S=/tmp/kite; cat /tmp/kite/numbers.json
POSE=ready $P $K/show.py $S game $S/game.png 480 300 32 >/dev/null 2>&1; POSE=ready $P $K/show.py $S maskgame $S/maskgame.png 480 300 1 >/dev/null 2>&1; python3 $T/gates.py $S || true
$P $T/build.py jinwoo /tmp/jinwoo-sculpt.pkl | tail -1; $P $T/gamemesh.py /tmp/jinwoo-sculpt.pkl /tmp/jinwoo 2>&1 | tail -1
git clone -q --depth 1 -b claude/T-101-braum https://github.com/Confluence-mgmt/project-relay /tmp/bt; bash /tmp/bt/Tools/characters/braum/setup.sh | tail -1; export HEROES=/tmp/bt/Tools/characters; B=$HEROES/braum/make.py; $P $B sculpt /tmp/braum-sculpt.pkl | tail -1; $P $B game /tmp/braum-sculpt.pkl /tmp/braum 2>&1 | tail -1
BESIDE=/tmp/jinwoo,/tmp/braum:braum ZOOM=2 POSE=ready $P $K/show.py $S game /tmp/o/three.png 1100 560 40 2>&1 | grep -v WARNING | grep -E "Error|error|File|line" || true
BESIDE=/tmp/jinwoo,/tmp/braum:braum POSE=ready $P $K/show.py $S game /tmp/o/true.png 640 360 40 2>&1 | grep -v WARNING | grep -E "Error|error|File|line" || true
 POSE=ready $P $K/show.py $S full /tmp/o/full.png 720 960 24 2>&1 | grep -v WARNING | grep -E "Error|error|File|line" || true
 POSE=ready $P $K/show.py $S face /tmp/o/face.png 760 760 28 2>&1 | grep -v WARNING | grep -E "Error|error|File|line" || true
echo "shots $((SECONDS-t0)) s"; cd /tmp/o; for f in *.png; do [ -f $f ] || continue; python3 -c "import sys;from PIL import Image;Image.open(sys.argv[1]).convert('RGB').save(sys.argv[1][:-3]+'x','JPEG',quality=93)" $f; echo "BEGIN64 ${f%.png}"; base64 -w 4000 ${f%.png}.x; echo END64; done

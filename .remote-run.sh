set -e; export RELAY_ANIM_HOME=/tmp/anim; mkdir -p $RELAY_ANIM_HOME /tmp/o; t0=$SECONDS
python3 -m pip install --break-system-packages -q uv pillow; export PATH=$HOME/.local/bin:$PATH
uv venv -q --python 3.13 $RELAY_ANIM_HOME/venv; uv pip install -q --python $RELAY_ANIM_HOME/venv/bin/python bpy==5.3.1 numpy==2.5.3 pillow
sudo apt-get install -y -q libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libsm6 libxkbcommon0 >/dev/null 2>&1 || true
bash Tools/characters/setup.sh 2>&1 | tail -1; P="$RELAY_ANIM_HOME/venv/bin/python -I"; K=Tools/characters/kite; echo "tools $((SECONDS-t0)) s"
$P $K/make.py sculpt /tmp/kite-sculpt.pkl 2>&1 | tail -25; S=/tmp/kite-sculpt.pkl; echo "sculpt $((SECONDS-t0)) s"
 POSE=rest $P $K/show.py $S clay15 /tmp/o/a.png 600 800 1 2>&1 | grep -E "Error|error|File|line" || true
 POSE=ready $P $K/show.py $S clay-20 /tmp/o/b.png 600 800 1 2>&1 | grep -E "Error|error|File|line" || true
 POSE=draw $P $K/show.py $S clay-60 /tmp/o/c.png 600 800 1 2>&1 | grep -E "Error|error|File|line" || true
 POSE=draw $P $K/show.py $S clay10face /tmp/o/d.png 600 600 1 2>&1 | grep -E "Error|error|File|line" || true
 POSE=ready $P $K/show.py $S clay0top /tmp/o/e.png 600 600 1 2>&1 | grep -E "Error|error|File|line" || true
 POSE=ready $P $K/show.py $S clay155 /tmp/o/f.png 600 800 1 2>&1 | grep -E "Error|error|File|line" || true
echo "shots $((SECONDS-t0)) s"; cd /tmp/o; for f in *.png; do [ -f $f ] || continue; case $f in mask*) cp $f ${f%.png}.x;; *) python3 -c "import sys;from PIL import Image;Image.open(sys.argv[1]).convert('RGB').save(sys.argv[1][:-3]+'x','JPEG',quality=90)" $f;; esac; echo "BEGIN64 ${f%.png}"; base64 -w 4000 ${f%.png}.x; echo END64; done

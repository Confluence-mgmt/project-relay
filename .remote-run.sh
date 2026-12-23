# $r_cS are drawn on GitHub's machine. The film and a few stills come back as text in the log.
set -e; export RELAY_ANIM_HOME=/tmp/anim; mkdir -p $RELAY_ANIM_HOME/assets/jinwoo; t0=$SECONDS
python3 -m pip install --break-system-packages -q uv; export PATH=$HOME/.local/bin:$PATH
uv venv -q --python 3.13 $RELAY_ANIM_HOME/venv; uv pip install -q --python $RELAY_ANIM_HOME/venv/bin/python bpy==5.3.1 numpy==2.5.3 pillow
python3 -m pip install --break-system-packages -q numpy==2.5.3 pillow scipy opencv-python-headless scikit-image
command -v ffmpeg >/dev/null || sudo apt-get install -y -q ffmpeg >/dev/null 2>&1; sudo apt-get install -y -q libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libsm6 libxkbcommon0 >/dev/null 2>&1 || true
P=$RELAY_ANIM_HOME/venv/bin/python; echo "tools $((SECONDS-t0)) s"
bash Tools/characters/setup.sh 2>&1 | tail -2; T=Tools/characters/factory
$P -I $T/build.py jinwoo /tmp/jinwoo-sculpt.pkl 2>&1 | tail -2; $P -I $T/gamemesh.py /tmp/jinwoo-sculpt.pkl $RELAY_ANIM_HOME/assets/jinwoo 2>&1 | tail -2; ls $RELAY_ANIM_HOME/assets/jinwoo; echo "hero $((SECONDS-t0)) s"
cd Tools/animation; for t in r_c; do F=/tmp/film-$t; mkdir -p $F; python3 ../effects/sheets.py $F/sheets
  python3 anim.py film $t $F draw 60 1/3 2>&1 | grep -v Warn | tail -3 & python3 anim.py film $t $F draw 60 2/3 2>&1 | grep -v Warn | tail -3 & python3 anim.py film $t $F draw 60 3/3 2>&1 | grep -v Warn | tail -3 & wait; ls -la $RELAY_ANIM_HOME/work/plate*/
  for i in 1 2 3 4; do python3 anim.py film $t $F show 60 $i/4 2>&1 | tail -1 & done; wait; python3 anim.py film $t $F join; echo "film $t $((SECONDS-t0)) s"
  echo "BEGIN64 $t.mp4"; base64 -w 4000 $F/$t.mp4; echo "END64"; done

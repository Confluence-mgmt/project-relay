set -e
t0=$SECONDS
( sudo apt-get update -qq; sudo apt-get install -y -qq libxrender1 libxi6 libxkbcommon0 libsm6 libgl1 libegl1 libxxf86vm1 libxfixes3 ) >/dev/null 2>&1
pip install -q --break-system-packages uv >/dev/null 2>&1; export PATH=$PATH:$HOME/.local/bin; H=$HOME/.cache/relay-animation; mkdir -p $H; uv venv -q --python 3.13 $H/venv; uv pip install -q --python $H/venv/bin/python bpy==5.3.1 numpy pillow
bash Tools/characters/setup.sh >/dev/null; PY=$H/venv/bin/python; K=Tools/characters/mira; O=/tmp/o; mkdir -p $O; echo "ready $((SECONDS-t0))"; nproc
send() { tar cz -C $O "$@" | base64 -w 3000 | sed 's/^/@@/'; }
$PY -I $K/make.py sculpt $O/mira-sculpt.pkl | tail -1
G=$H/assets/mira; mkdir -p $G
$PY -I $K/make.py game $O/mira-sculpt.pkl $G > $O/game.log 2>&1 || true; grep -E "STEP done|Error|error" $O/game.log | tail
$PY -m ensurepip >/dev/null 2>&1 || true; uv pip install -q --python $PY scipy opencv-python-headless
mkdir -p $O/pic; export ENGINE=cycles
look() { $PY Tools/animation/mira/moves.py look "$1" $O/pic/$1.jpg "${@:2}" 2>&1 | tail -3 || true; }
look mira_idle 0 22 45 68 & look mira_run 0 3 6 9 12 15 & look mira_bolt 0 2 3.6 5 6 9 14 & look mira_bolt_back 0 2 3.6 5 6 9 14 & wait
look mira_q 0 2 4 5 6 8.5 12 16 & look mira_w 0 1 2 4 6 11 & look mira_w_hit 0 1 3 6 10 & look mira_e 0 2.6 4 6 9 14 20 & wait
look mira_r 0 2 4 5 6 10 14 23 & look mira_swap_out 0 1 2 3 4 5 & look mira_swap_in 0 1 2 4 8 14 & look mira_stun 0 8 16 24 32 & wait
look mira_death 0 4 12 19 27 37 48 62 & look mira_victory 0 10 20 30 40 60 80 & look mira_bolt_walk@0 6 9 12 15 18 & look mira_bolt_walk@90 6 9 12 15 18 & wait
send pic

set -uo pipefail
export HOME=${HOME:-/root}; ROOT=$PWD; mkdir -p /tmp/out /tmp/w; O=/tmp/out; V=Tools/characters/vex
{ command -v uv || pip install -q uv; command -v ffmpeg || { sudo apt-get update -qq; sudo apt-get install -y -qq ffmpeg; }; sudo apt-get install -y -qq libegl1 libgl1 libxi6 libxkbcommon0 libsm6 libxrender1 libxfixes3 libxxf86vm1; } > /tmp/w/setup.log 2>&1
Tools/animation/setup.sh >> /tmp/w/setup.log 2>&1 & Tools/characters/setup.sh >> /tmp/w/setup2.log 2>&1; wait; tail -n 2 /tmp/w/setup.log; tail -n 1 /tmp/w/setup2.log
PY="$HOME/.cache/relay-animation/venv/bin/python -I"; echo "ready after $SECONDS s"
send() { cd /tmp/out; for f in *.png; do [ -f "$f" ] && [ -z "${KEEPPNG:-}" ] && ffmpeg -v error -y -i "$f" -q:v 2 "${f%.png}.jpg" && rm "$f"; done; tar c . | xz -1 | base64 -w 8000 | sed 's/^/DATA:/'; echo "sent after $SECONDS s"; }
q() { grep -v -i "saved\|time:\|^$\|vulkan\|twist\|cuew\|hipew"; }
T=Tools/characters/factory
( $PY $T/build.py jinwoo /tmp/w/jinwoo-sculpt.pkl; $PY $T/gamemesh.py /tmp/w/jinwoo-sculpt.pkl /tmp/w/jinwoo ) > /tmp/w/j.log 2>&1 &
( git fetch -q --depth 1 origin claude/T-101-braum && mkdir -p /tmp/w/b && git archive FETCH_HEAD Tools | tar x -C /tmp/w/b && B=/tmp/w/b/Tools/characters/braum && $PY $B/make.py sculpt /tmp/w/braum-sculpt.pkl && $PY $B/make.py game /tmp/w/braum-sculpt.pkl /tmp/w/braum ) > /tmp/w/b.log 2>&1 &
$PY $V/make.py sculpt /tmp/w/vex-sculpt.pkl 2>&1 | tail -n 5; nice $PY $V/show.py /tmp/w/vex-sculpt.pkl clay0top $O/claytop.png 420 420 2>&1 | grep Err
$PY $V/make.py game /tmp/w/vex-sculpt.pkl /tmp/w/vex 2>&1 | grep "STEP\|KIND\|Err\|line" ; echo "vex after $SECONDS"
wait; tail -n 2 /tmp/w/j.log /tmp/w/b.log | cut -c1-300
export HEROES=/tmp/w/b/Tools/characters
$PY $V/show.py /tmp/w/vex game /tmp/w/vex/game.png 480 300 32 2>&1 | q; $PY $V/show.py /tmp/w/vex maskgame /tmp/w/vex/maskgame.png 480 300 1 2>&1 | q; $PY $T/gates.py /tmp/w/vex; grep 'tri\|height' /tmp/w/vex/numbers.json
BESIDE=/tmp/w/jinwoo,/tmp/w/braum:braum $PY $V/show.py /tmp/w/vex game $O/game.png 480 300 40 2>&1 | q
ZOOM=2.6 BESIDE=/tmp/w/jinwoo,/tmp/w/braum:braum $PY $V/show.py /tmp/w/vex game $O/game-large.png 1200 640 16 2>&1 | q
$PY $V/show.py /tmp/w/vex face $O/face.png 700 700 24 2>&1 | q; $PY $V/show.py /tmp/w/vex handl $O/handl.png 500 500 12 2>&1 | q; $PY $V/show.py /tmp/w/vex handr $O/handr.png 500 500 12 2>&1 | q
for v in full quarter side back; do $PY $V/show.py /tmp/w/vex $v $O/$v.png 560 680 14 2>&1 | q; done
POSE=strike $PY $V/show.py /tmp/w/vex full $O/strike.png 480 580 12 2>&1 | q; POSE=crouch $PY $V/show.py /tmp/w/vex quarter $O/crouch.png 480 580 12 2>&1 | q
[ -z "${FILES:-}" ] || { mkdir -p $O/files/vex; for h in ${FILES}; do mkdir -p $O/files/$h; cp /tmp/w/$h/{game.pkl,colour.png,normal.png,mask.png,hair.png,hero.fbx,numbers.json} $O/files/$h/; done; cp /tmp/w/vex-sculpt.pkl $O/files/; }
send

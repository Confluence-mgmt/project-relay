set -uo pipefail
export HOME=${HOME:-/root}; ROOT=$PWD; mkdir -p /tmp/out /tmp/w; O=/tmp/out; V=Tools/characters/vex
{ command -v uv || pip install -q uv; command -v ffmpeg || { sudo apt-get update -qq; sudo apt-get install -y -qq ffmpeg; }; sudo apt-get install -y -qq libegl1 libgl1 libxi6 libxkbcommon0 libsm6 libxrender1 libxfixes3 libxxf86vm1; } > /tmp/w/setup.log 2>&1
Tools/animation/setup.sh >> /tmp/w/setup.log 2>&1 & Tools/characters/setup.sh >> /tmp/w/setup2.log 2>&1; wait; tail -n 2 /tmp/w/setup.log; tail -n 1 /tmp/w/setup2.log
PY="$HOME/.cache/relay-animation/venv/bin/python -I"; echo "ready after $SECONDS s"
send() { cd /tmp/out; for f in *.png; do [ -f "$f" ] && [ -z "${KEEPPNG:-}" ] && ffmpeg -v error -y -i "$f" -q:v 2 "${f%.png}.jpg" && rm "$f"; done; tar c . | xz -1 | base64 -w 8000 | sed 's/^/DATA:/'; echo "sent after $SECONDS s"; }
q() { grep -v -i "saved\|time:\|^$\|vulkan\|twist\|cuew\|hipew"; }
$PY $V/make.py sculpt /tmp/w/vex-sculpt.pkl 2>&1 | tail -n 3
$PY $V/show.py /tmp/w/vex-sculpt.pkl clay0top $O/clay0top.png 420 480 2>&1 | grep Err
$PY $V/make.py game /tmp/w/vex-sculpt.pkl /tmp/w/vex 2>&1 | grep "STEP red\|Err\|line"; ls -la /tmp/w/vex
for v in face handl handr; do $PY $V/show.py /tmp/w/vex $v $O/$v.png 600 600 16 2>&1 | q; done
for v in full quarter side back; do $PY $V/show.py /tmp/w/vex $v $O/$v.png 560 680 12 2>&1 | q; done
ZOOM=2.6 $PY $V/show.py /tmp/w/vex game $O/gamel.png 600 480 12 2>&1 | q
ON=5.3,0 AT=5.3 ZOOM=2.6 $PY $V/show.py /tmp/w/vex game $O/grass.png 600 480 12 2>&1 | q
ON=5.3,0 AT=5.3 $PY $V/show.py /tmp/w/vex game $O/grass1.png 240 200 16 2>&1 | q
T=Tools/characters/factory
$PY $V/show.py /tmp/w/vex game /tmp/w/vex/game.png 480 300 32 2>&1 | q; $PY $V/show.py /tmp/w/vex maskgame /tmp/w/vex/maskgame.png 480 300 1 2>&1 | q; $PY $T/gates.py /tmp/w/vex
mkdir -p $O/files; cp /tmp/w/vex/{game.pkl,colour.png,normal.png,mask.png,hair.png,hero.fbx,numbers.json} $O/files/
send

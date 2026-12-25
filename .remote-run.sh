set -uo pipefail
export HOME=${HOME:-/root}; ROOT=$PWD; mkdir -p /tmp/out /tmp/w; O=/tmp/out; V=Tools/characters/vex
{ command -v uv || pip install -q uv; command -v ffmpeg || { sudo apt-get update -qq; sudo apt-get install -y -qq ffmpeg; }; sudo apt-get install -y -qq libegl1 libgl1 libxi6 libxkbcommon0 libsm6 libxrender1 libxfixes3 libxxf86vm1; } > /tmp/w/setup.log 2>&1
Tools/animation/setup.sh >> /tmp/w/setup.log 2>&1 & Tools/characters/setup.sh >> /tmp/w/setup2.log 2>&1; wait; tail -n 2 /tmp/w/setup.log; tail -n 1 /tmp/w/setup2.log
PY="$HOME/.cache/relay-animation/venv/bin/python -I"; echo "ready after $SECONDS s"
send() { cd /tmp/out; for f in *.png; do [ -f "$f" ] && [ -z "${KEEPPNG:-}" ] && ffmpeg -v error -y -i "$f" -q:v 2 "${f%.png}.jpg" && rm "$f"; done; tar c . | xz -1 | base64 -w 8000 | sed 's/^/DATA:/'; echo "sent after $SECONDS s"; }
$PY $V/make.py sculpt /tmp/w/vex-sculpt.pkl 2>&1 | tail -n 5
for v in clay0 clay0top clay155 clay20face; do $PY $V/show.py /tmp/w/vex-sculpt.pkl $v $O/$v.png 420 480 2>&1 | grep Err & done; wait
$PY $V/show.py /tmp/w/vex-sculpt.pkl clay150face $O/clay150face.png 420 480 2>&1 | grep Err &
AZ=20 $PY $V/show.py /tmp/w/vex-sculpt.pkl face $O/face.png 500 500 10 2>&1 | grep Err
ZOOM=3 $PY $V/show.py /tmp/w/vex-sculpt.pkl game $O/gamel.png 520 520 8 2>&1 | grep Err
for v in quarter back; do $PY $V/show.py /tmp/w/vex-sculpt.pkl $v $O/$v.png 400 480 8 2>&1 | grep Err; done
send

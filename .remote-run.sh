set -uo pipefail
export HOME=${HOME:-/root}; ROOT=$PWD; mkdir -p /tmp/out /tmp/w; O=/tmp/out; V=Tools/characters/vex
{ command -v uv || pip install -q uv; command -v ffmpeg || { sudo apt-get update -qq; sudo apt-get install -y -qq ffmpeg; }; sudo apt-get install -y -qq libegl1 libgl1 libxi6 libxkbcommon0 libsm6 libxrender1 libxfixes3 libxxf86vm1; } > /tmp/w/setup.log 2>&1
Tools/animation/setup.sh >> /tmp/w/setup.log 2>&1 & Tools/characters/setup.sh >> /tmp/w/setup2.log 2>&1; wait; tail -n 2 /tmp/w/setup.log; tail -n 1 /tmp/w/setup2.log
PY="$HOME/.cache/relay-animation/venv/bin/python -I"; echo "ready after $SECONDS s"
send() { cd /tmp/out; for f in *.png; do [ -f "$f" ] && [ -z "${KEEPPNG:-}" ] && ffmpeg -v error -y -i "$f" -q:v 2 "${f%.png}.jpg" && rm "$f"; done; tar c . | xz -1 | base64 -w 8000 | sed 's/^/DATA:/'; echo "sent after $SECONDS s"; }
$PY $V/make.py sculpt /tmp/w/vex-sculpt.pkl 2>&1 | tail -30
for v in clay0 clay155 clay0top clay15face; do $PY $V/show.py /tmp/w/vex-sculpt.pkl $v $O/$v.png 420 520 2>&1 | grep -v -i "saved\|time:\|^$" | tail -6 & done; wait
POSE=rest $PY $V/show.py /tmp/w/vex-sculpt.pkl clay25 $O/rest.png 420 520 2>&1 | tail -3
send

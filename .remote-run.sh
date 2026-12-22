set -x
sudo apt-get update -qq >/dev/null; sudo apt-get install -y -qq ffmpeg libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libxkbcommon0 libsm6 libice6 >/dev/null 2>&1
pip install -q uv 2>&1 | tail -1
git fetch -q --depth 1 https://github.com/Confluence-mgmt/project-relay.git main && git checkout FETCH_HEAD -- Tools/animation
time Tools/animation/setup.sh || exit 1
time Tools/characters/setup.sh || exit 1
PY="$HOME/.cache/relay-animation/venv/bin/python -I"; T=Tools/characters/factory; O=/tmp/o
$PY -m unittest discover Tools/characters/tests 2>&1 | tail -4

$PY $T/build.py jinwoo /tmp/j.pkl | tail -1
$PY - <<'P'
import sys,os,pickle
sys.path.insert(0,os.path.abspath('Tools/characters'))
sk,p=pickle.load(open('/tmp/j.pkl','rb'));pickle.dump((sk,[q for q in p if q[0]!='lock']),open('/tmp/jinwoo-bald.pkl','wb'))
P
$PY $T/gamemesh.py /tmp/jinwoo-bald.pkl /tmp/bald 2>&1 | grep -E "Error|line|done"; cat /tmp/bald/numbers.json; ls /tmp/bald
$PY $T/show.py /tmp/bald game /tmp/bald/game.png 480 300 40 2>&1 | tail -1; $PY $T/show.py /tmp/bald maskgame /tmp/bald/maskgame.png 480 300 1 2>&1|tail -1; $PY $T/gates.py /tmp/bald

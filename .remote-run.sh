set -e; export RELAY_ANIM_HOME=/tmp/anim; mkdir -p $RELAY_ANIM_HOME; python3 -m pip install --break-system-packages -q uv pillow numpy; export PATH=$HOME/.local/bin:$PATH
uv venv -q --python 3.13 $RELAY_ANIM_HOME/venv; uv pip install -q --python $RELAY_ANIM_HOME/venv/bin/python bpy==5.3.1 numpy==2.5.3 pillow
(sudo apt-get update -q; sudo apt-get install -y -q libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libsm6 libxkbcommon0) >/dev/null 2>&1 || true
bash Tools/characters/setup.sh 2>&1 | tail -1; P="$RELAY_ANIM_HOME/venv/bin/python -I"; T=Tools/characters/factory; $P $T/build.py jinwoo /tmp/js.pkl | tail -1
COUNT=1 $P $T/gamemesh.py /tmp/js.pkl /tmp/new 2>&1 | grep -E "KIND|reduced|Error"; git clone -q --depth 1 https://github.com/Confluence-mgmt/project-relay /tmp/m; echo ---main
cp -r Tools/characters/base /tmp/m/Tools/characters/ 2>/dev/null || true; COUNT=1 $P /tmp/m/$T/gamemesh.py /tmp/js.pkl /tmp/old 2>&1 | grep -E "KIND|reduced|Error"

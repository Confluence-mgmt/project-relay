set -e; export RELAY_ANIM_HOME=/tmp/anim; mkdir -p $RELAY_ANIM_HOME; python3 -m pip install --break-system-packages -q uv pillow numpy; export PATH=$HOME/.local/bin:$PATH
uv venv -q --python 3.13 $RELAY_ANIM_HOME/venv; uv pip install -q --python $RELAY_ANIM_HOME/venv/bin/python bpy==5.3.1 numpy==2.5.3 pillow
(sudo apt-get update -q; sudo apt-get install -y -q libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libsm6 libxkbcommon0) >/dev/null 2>&1 || true
bash Tools/characters/setup.sh 2>&1 | tail -1; P="$RELAY_ANIM_HOME/venv/bin/python -I"; B=Tools/characters/braum/make.py; $P $B sculpt /tmp/braum-sculpt.pkl | tail -1; $P $B game /tmp/braum-sculpt.pkl /tmp/braum 2>&1 | tail -12

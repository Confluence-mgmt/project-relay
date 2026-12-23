#!/usr/bin/env bash
exec 3>&1
{ pip install -q uv && uv venv -q --python 3.13 /tmp/v && uv pip install -q --python /tmp/v/bin/python bpy==5.3.1 numpy pillow; sudo apt-get install -qq -y libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libxkbcommon0 libsm6 libice6 libegl1; } >/dev/null 2>&1
sed -i 's/s.render.threads = 2/s.render.threads = 4/' Tools/characters/factory/blender.py
SIZE=512 SAMPLES=48
for t in items signs; do n=; [ $t = items ] && n="dead_eye hollow_star frostglass ash_veil pactstone iron_spike plate_scrap sandals quick_string heart_stone slowheart"; /tmp/v/bin/python Tools/interface/$t.py /tmp/o 512 44 $n 2>&1 | grep -E "Error|line [0-9]"; done
cd /tmp/o && for f in *.png; do echo "FILE $f"; base64 -w 4000 $f; done; echo ENDFILES

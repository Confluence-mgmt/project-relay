#!/usr/bin/env bash
{ pip install -q uv && uv venv -q --python 3.13 /tmp/v && uv pip install -q --python /tmp/v/bin/python bpy==5.3.1 numpy pillow; sudo apt-get install -qq -y libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libxkbcommon0 libsm6 libice6 libegl1; } >/dev/null 2>&1
sed -i 's/s.render.threads = 2/s.render.threads = 4/' Tools/characters/factory/blender.py
mkdir -p /tmp/o; echo '{"part":"plate","size":[1920,1080],"scale":56.470588,"samples":28,"out":"/tmp/o","poses":"","body":{}}' > /tmp/j.json
python3 - <<'P'
s=open('Tools/animation/blender/arena.py').read()
s=s.replace('Z = np.load(job["poses"]); ','').replace('arm = load(job["body"]); textures(job["body"]); arm.hide_render = True; scn = bpy.context.scene; poser = Poser(arm, Z)','bpy.ops.wm.read_factory_settings(use_empty=True); scn = bpy.context.scene')
i=s.index('hero = [bpy'); j=s.index('\n',i); s=s[:i]+'hero = []'+s[j:]
open('Tools/animation/blender/arena.py','w').write(s)
P
/tmp/v/bin/python Tools/animation/blender/arena.py /tmp/j.json 2>&1 | grep -E "ARENA|Error|line" | tail -5
cd /tmp/o && for f in *.png; do echo "FILE $f"; base64 -w 4000 $f; done; echo ENDFILES

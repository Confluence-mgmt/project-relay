"""Reads a body once and writes its skeleton as numbers, so the solver never needs Blender. Run it with: anim.py body
Author space everywhere in this folder: x = the hero's right, y = forward, z = up, metres, root at the ground."""
import json, sys
from pathlib import Path
import bpy
sys.path.insert(0, str(Path(__file__).parent))
from load_body import load

job = json.load(open(sys.argv[-1])); arm = load(job["body"])
flip = lambda v: [round(-v[0], 5), round(-v[1], 5), round(v[2], 5)]  # Blender's import faces -y with left at +x
bones = [dict(name=b.name, parent=b.parent.name if b.parent else None, head=flip(b.head_local), tail=flip(b.tail_local))
         for b in arm.data.bones]
json.dump(dict(source=job["source"], bones=bones), open(job["out"], "w"), indent=0)
print("BODY", len(bones), "bones", flush=True)

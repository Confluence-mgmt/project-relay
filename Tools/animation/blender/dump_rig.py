"""Reads the free body once and writes its skeleton as numbers, so the solver never needs Blender.
Author space everywhere in this folder: x = the hero's right, y = forward, z = up, metres, root at the ground."""
import json, sys
import bpy

src, out = sys.argv[-2:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
flip = lambda v: [round(-v[0], 5), round(-v[1], 5), round(v[2], 5)]  # Blender's import faces -y with left at +x
bones = [dict(name=b.name, parent=b.parent.name if b.parent else None, head=flip(b.head_local), tail=flip(b.tail_local))
         for b in arm.data.bones]
json.dump(dict(source="Quaternius Universal Base Characters, Superhero_Male_FullBody, CC0 1.0", bones=bones),
          open(out, "w"), indent=0)

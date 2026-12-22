"""Opens the body named in body.toml the same way for every Blender script."""
import sys
import bpy
from mathutils import Vector


def load(body):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path = body["model"]; fbx = path.lower().endswith(".fbx")
    (bpy.ops.import_scene.fbx if fbx else bpy.ops.import_scene.gltf)(filepath=path)
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    if len(arms) != 1: sys.exit(f"BODY: {path} has {len(arms)} skeletons, it needs exactly one")
    arm = arms[0]
    if fbx:                                  # FBX often comes in turned and a hundred times too large
        bpy.ops.object.select_all(action="SELECT"); bpy.context.view_layer.objects.active = arm
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for ours, theirs in body.get("bones", {}).items():
        if theirs not in arm.data.bones: sys.exit(f"BODY: there is no bone '{theirs}' for {ours}")
        arm.data.bones[theirs].name = ours
    foot = arm.data.bones.get("foot_l"); ball = arm.data.bones.get("ball_l")
    if foot and ball and (ball.head_local - foot.head_local).y > -.03: sys.exit("BODY: it must face -y in Blender, toes in front of the ankles")
    return arm

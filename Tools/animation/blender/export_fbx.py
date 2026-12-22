"""Writes one clip as FBX: a clean humanoid skeleton with sockets, no mesh, 60 frames a second, y up, facing +z in Unity.
  python export_fbx.py job.json"""
import json, math, sys
import bpy  # first: it brings mathutils
import numpy as np
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from load_body import load
from mathutils import Matrix, Quaternion, Vector

job = json.load(open(sys.argv[-1])); arm = load(job["body"]); F = np.diag([-1., -1., 1.]); scene = bpy.context.scene
for o in list(bpy.data.objects):
    if o is not arm: bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="EDIT"); eb = arm.data.edit_bones
for n, s in job["body"]["sockets"].items():   # sockets of SPEC 17
    if n in eb: continue
    x, y, z = s["at"]; at = (-x, -y, z); p = s["bone"]
    b = eb.new(n); b.head = at; b.tail = (at[0], at[1]-.08, at[2]); b.parent = eb[p]; b.use_deform = False
bpy.ops.object.mode_set(mode="OBJECT")
for a, b in (("hand_l", "hand_L"), ("hand_r", "hand_R"), ("foot_l", "foot_L"), ("foot_r", "foot_R")): arm.data.bones[a].name = b
back = {"hand_L": "hand_l", "hand_R": "hand_r", "foot_L": "foot_l", "foot_R": "foot_r"}
bones = [b.name for b in arm.data.bones]; rest = {b.name: np.array(b.matrix_local.to_3x3()) for b in arm.data.bones}; par = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}
for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
scene.render.fps = 60; scene.unit_settings.system = "METRIC"
for clip in job["clips"]:
    Z = np.load(clip["poses"]); names = [str(x) for x in Z["bones"]]; act = bpy.data.actions.new(clip["name"]); arm.animation_data_create(); arm.animation_data.action = act; last = {}
    n = len(Z["rot"]); scene.frame_start, scene.frame_end = 0, n-1
    for k in range(n):
        D = {m: F @ np.array(Quaternion(q).to_matrix()) @ F for m, q in zip(names, Z["rot"][k].tolist())}
        for b in bones:
            if back.get(b, b) not in D: continue
            p = par[b]; R = D[back.get(b, b)] @ rest[b]
            local = rest[b].T @ R if p is None else np.linalg.inv(rest[p].T @ rest[b]) @ (D[back.get(p, p)] @ rest[p]).T @ R
            q = Matrix(local.tolist()).to_quaternion()
            if b in last and last[b].dot(q) < 0: q.negate()
            last[b] = q; pb = arm.pose.bones[b]; pb.rotation_quaternion = q; pb.keyframe_insert("rotation_quaternion", frame=k)
        pb = arm.pose.bones["pelvis"]; pb.location = Vector((rest["pelvis"].T @ (F @ Z["hips"][k])).tolist()); pb.keyframe_insert("location", frame=k)
    arm.name = "Armature"
    bpy.ops.export_scene.fbx(filepath=clip["out"], object_types={"ARMATURE"}, add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=.2,
        axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_UNITS")
    print("FBX", clip["name"], n, "frames", flush=True)

# read every clip back, every frame, as another program would
bad = []
for c in job["clips"]:
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 60; bpy.ops.import_scene.fbx(filepath=c["out"])
    a = next(o for o in bpy.data.objects if o.type == "ARMATURE"); Z = np.load(c["poses"]); start = int(round(a.animation_data.action.frame_range[0])); n = len(Z["rot"])
    if int(round(a.animation_data.action.frame_range[1])) - start != n-1: bad.append(f"{c['name']} has the wrong length")
    worst, at = 0., 0
    for k in range(n):
        bpy.context.scene.frame_set(start + k)
        for b in ("hand_L", "hand_R", "foot_L", "foot_R", "ball_l", "ball_r", "Head", "pelvis"):
            want = Z["at_" + back.get(b, b)][k]; off = (a.matrix_world @ a.pose.bones[b].matrix.translation - Vector((-want[0], -want[1], want[2]))).length
            if off > worst: worst, at = off, k
    print(f"FBX read back {c['name']}: {n} frames, furthest point off by {worst*1000:.1f} mm at tick {at/2:g}", flush=True)
    if worst > .003: bad.append(f"{c['name']} is off by {worst*1000:.0f} mm at tick {at/2:g}")
if bad: sys.exit("FBX does not match the solved clip: " + "; ".join(bad))
print("FBX all read back", flush=True)

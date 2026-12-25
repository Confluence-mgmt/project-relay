"""python deliver.py <folder of things> <folder out> [name ...]     for the engine: one FBX for each thing (mesh, skeleton) and its three pictures with all its moves in it, 60 pictures a
second, y up, facing +z in Unity. For gates and cores also the broken state as a still. Never into the repo. Then every file is read back and compared."""
import math, os, sys
from pathlib import Path
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parents[1] / "characters")]
import bpy, numpy as np
from PIL import Image
from mathutils import Matrix
from world import kit
import library, motion


def rig(Z, ob, B):
    """A bone for each piece, standing straight up at its hinge, and each piece bound to its bone alone."""
    a = bpy.data.armatures.new("rig"); arm = bpy.data.objects.new("rig", a); bpy.context.scene.collection.objects.link(arm); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="EDIT")
    for i, n in enumerate(B.names): b = a.edit_bones.new(n); b.head = B.pivot[i]; b.tail = B.pivot[i] + (0, .1, 0); b.parent = a.edit_bones[B.names[B.parent[i]]] if B.parent[i] >= 0 else None
    for n, (i, at) in B.sockets.items(): b = a.edit_bones.new("socket_" + n); b.head = at; b.tail = at + (0, .05, 0); b.parent = a.edit_bones[B.names[i]]; b.use_deform = False
    bpy.ops.object.mode_set(mode="OBJECT")
    for i, n in enumerate(B.names): ob.vertex_groups.new(name=n).add(np.flatnonzero(Z["bone"] == i).tolist(), 1., "REPLACE")
    ob.parent = arm; ob.modifiers.new("rig", "ARMATURE").object = arm
    for p in arm.pose.bones: p.rotation_mode = "QUATERNION"
    return arm

def pose(arm, B, R, T, S):
    """Our turns and places as Blender wants them: each bone against its parent. The bones have no turn of their own at rest, so nothing else is needed."""
    out = []
    for i, n in enumerate(B.names):
        p = B.parent[i]; s = max(S[i], 1e-3); par = max(S[p], 1e-3) if p >= 0 else 1.
        if p < 0: r, t = R[i], T[i] - B.pivot[i]
        else: r = R[p].T @ R[i]; t = R[p].T @ (T[i] - T[p]) / par - (B.pivot[i] - B.pivot[p])
        out.append((t, Matrix(r.tolist()).to_quaternion(), s / par))
    return out

def write(folder, out, name):
    Z = kit.load(f"{folder}/{name}.npz"); B = motion.Body(Z); M = library.moves(name, B, Z); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = 30 * motion.SUB; ob = kit.show(Z, name=name); arm = rig(Z, ob, B); arm.animation_data_create()
    for m, (R, T, S) in M.items():
        act = bpy.data.actions.new(m); act.use_fake_user = True; arm.animation_data.action = act; last = {}
        for k in range(len(R)):
            for n, (t, q, s) in zip(B.names, pose(arm, B, R[k], T[k], S[k])):
                if n in last and last[n].dot(q) < 0: q.negate()
                last[n] = q; b = arm.pose.bones[n]; b.location, b.rotation_quaternion, b.scale = t.tolist(), q, (s, s, s)
                for c in ("location", "rotation_quaternion", "scale"): b.keyframe_insert(c, frame=k)
        act["length"] = len(R) - 1
    f = f"{out}/{name}.fbx"; arm.animation_data.action = None; opts = dict(add_leaf_bones=False, colors_type="LINEAR", axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE")
    bpy.ops.export_scene.fbx(filepath=f, object_types={"ARMATURE", "MESH"}, bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0., **opts)
    if "fall" in M:
        R, T, S = M["fall"]; bpy.ops.wm.read_factory_settings(use_empty=True); kit.show(kit.dead(Z), B.points(Z, R[-1], T[-1], S[-1]), name.replace("damaged", "broken")); bpy.ops.export_scene.fbx(filepath=f"{out}/{name.replace('damaged', 'broken')}.fbx", object_types={"MESH"}, bake_anim=False, **opts) if "damaged" in name else None
    # read back as another program would: some pictures of every move, every point
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30 * motion.SUB; bpy.ops.import_scene.fbx(filepath=f); arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); ob = next(o for o in bpy.data.objects if o.type == "MESH"); worst = 0.; seen = {part: a for a in bpy.data.actions for part in a.name.split("|") if part in M}; missing = set(M) - set(seen)
    if missing: raise SystemExit(f"{name}: these moves are not in the file: {missing}, found {sorted(a.name for a in bpy.data.actions)}")
    for m, (R, T, S) in M.items():
        a = seen[m]; arm.animation_data.action = a
        if hasattr(arm.animation_data, "action_slot") and a.slots: arm.animation_data.action_slot = a.slots[0]
        start = round(a.frame_range[0])
        for k in sorted({0, len(R) // 3, len(R) * 2 // 3, len(R) - 1}):
            bpy.context.scene.frame_set(start + k); dg = bpy.context.evaluated_depsgraph_get(); e = ob.evaluated_get(dg); me = e.to_mesh(); q = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", q); w = np.array(e.matrix_world); q = q.reshape(-1, 3) @ w[:3, :3].T + w[:3, 3]; worst = max(worst, float(np.linalg.norm(q - B.points(Z, R[k], T[k], S[k]), axis=1).max()))
    back = np.empty(len(ob.data.loops) * 2); ob.data.uv_layers[0].data.foreach_get("uv", back); lost = len(back) != Z["uv"].size or np.abs(back.reshape(-1, 2) - Z["uv"]).max() > 1e-4
    for k in ("colour", "glow", "surface"): Image.fromarray(Z[k]).save(f"{out}/{name}-{k}.png")
    print(f"{name:18} {len(M)} moves, {os.path.getsize(f) // 1024} KB, furthest point off by {worst * 1000:.1f} mm, pictures {'LOST' if lost else 'in place'}", flush=True); return worst < .004 and not lost

if __name__ == "__main__":
    folder, out, *names = sys.argv[1:]; os.makedirs(out, exist_ok=True); all_ = sorted(p.stem for p in Path(folder).glob("*.npz")); bad = [n for n in all_ if (not names or any(n.startswith(x) for x in names)) and not write(folder, out, n)]
    if bad: sys.exit(f"not as drawn: {bad}")

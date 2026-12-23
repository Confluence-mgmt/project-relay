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


def textures(body):
    """Gives the body its own look from the pictures named under [textures] in body.toml. Works in Workbench and in Cycles."""
    from pathlib import Path
    beside = Path(body["model"]).parent
    for mesh, t in body.get("textures", {}).items():
        o = bpy.data.objects.get(mesh)
        if o is None: sys.exit(f"BODY: no mesh called {mesh} for [textures]")
        m = bpy.data.materials.new(mesh); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]; link = nt.links.new
        def tex(n, data=False):
            x = nt.nodes.new("ShaderNodeTexImage"); x.image = bpy.data.images.load(str(beside / n)); x.image.colorspace_settings.name = "Non-Color" if data else "sRGB"; return x
        c = tex(t["colour"]); link(c.outputs["Color"], b.inputs["Base Color"]); link(c.outputs["Color"], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = .10
        if t.get("alpha"): link(c.outputs["Alpha"], b.inputs["Alpha"]); b.inputs["Roughness"].default_value = .55; b.inputs["Specular IOR Level"].default_value = 0; b.inputs["Emission Strength"].default_value = .22
        if "normal" in t: n = nt.nodes.new("ShaderNodeNormalMap"); link(tex(t["normal"], True).outputs["Color"], n.inputs["Color"]); link(n.outputs[0], b.inputs["Normal"])
        if "mask" in t:
            s = nt.nodes.new("ShaderNodeSeparateColor"); link(tex(t["mask"], True).outputs["Color"], s.inputs[0]); link(s.outputs[0], b.inputs["Metallic"]); link(s.outputs[1], b.inputs["Roughness"])
            g = nt.nodes.new("ShaderNodeMath"); g.name = "glow"; g.operation = "MULTIPLY_ADD"; g.inputs[1].default_value = .8; g.inputs[2].default_value = .10; link(s.outputs[2], g.inputs[0]); link(g.outputs[0], b.inputs["Emission Strength"])
        nt.nodes.active = c; o.data.materials.clear(); o.data.materials.append(m); o.data.shade_smooth()


class Poser:
    """Puts solved poses on the skeleton. Z holds bones, rot, hips and root (x, y, z, turn)."""
    def __init__(self, arm, Z):
        import numpy as np
        self.np, self.arm, self.Z = np, arm, Z; self.F = np.diag([-1., -1., 1.]); self.names = [str(x) for x in Z["bones"]]
        self.rest = {b.name: np.array(b.matrix_local.to_3x3()) for b in arm.data.bones}; self.par = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}
        for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
    def set(self, k):
        import math
        from mathutils import Matrix, Quaternion
        np, Z, F, rest = self.np, self.Z, self.F, self.rest; D = {n: F @ np.array(Quaternion(q).to_matrix()) @ F for n, q in zip(self.names, Z["rot"][k].tolist())}
        for n in self.names:
            R = D[n] @ rest[n]; p = self.par[n]
            local = rest[n].T @ R if p is None else np.linalg.inv(rest[p].T @ rest[n]) @ (D[p] @ rest[p]).T @ R
            self.arm.pose.bones[n].rotation_quaternion = Matrix(local.tolist()).to_quaternion()
        self.arm.pose.bones["pelvis"].location = Vector((rest["pelvis"].T @ (F @ Z["hips"][k])).tolist())
        x, y, z, yaw = Z["root"][k]; self.arm.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw + 180), 4, "Z")

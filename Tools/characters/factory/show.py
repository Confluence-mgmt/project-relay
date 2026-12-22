"""python show.py hero.pkl view out.png [width height samples]     views: clay, bust, full, back, game
Poses the hero, puts him in the surroundings and renders. game is the real camera: 34 m across 1920 pixels."""
import math, os, pickle, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, numpy as np
from factory import blender, paint, scene
from factory.shapes import normals

CLOTH = {f"skirt_{k}1": dict(follow=(f"thigh_{q}", n)) for k, q, n in (("fl", "l", .85), ("sl", "l", .60), ("fr", "r", .85), ("sr", "r", .60))}      # panels ride on the thighs, in the engine too
STANCE = CLOTH | {  # ready to fight: hips sunk and turned, knees bent, lead fist high, rear fist loaded by the ribs
    "pelvis": dict(turn=[("z", 30), ("y", 5)]), "spine_01": dict(turn=[("x", 5), ("y", -3)]), "spine_02": dict(turn=[("x", 5), ("y", -4), ("z", 2)]), "spine_03": dict(turn=[("x", 5), ("z", 4), ("y", -3)]), "neck_01": dict(turn=[("z", -20), ("x", 2)]), "Head": dict(turn=[("z", -16), ("x", 2), ("y", 3)]),
    "thigh_l": dict(to=("calf_l", (.42, -.60, -.74))), "calf_l": dict(to=("foot_l", (.02, .22, -1))), "foot_l": dict(to=("ball_l", (.25, -1, -.36))), "thigh_r": dict(to=("calf_r", (-.60, -.06, -.78))), "calf_r": dict(to=("foot_r", (-.14, .44, -.90))), "foot_r": dict(to=("ball_r", (-.66, -.74, -.40))),
    "clavicle_l": dict(turn=[("z", -10), ("y", -3)]), "upperarm_l": dict(to=("lowerarm_l", (.80, -.40, -.46)), twist=0), "lowerarm_l": dict(to=("hand_l", (.06, -.66, .74)), twist=-35), "clavicle_r": dict(turn=[("y", 4)]), "upperarm_r": dict(to=("lowerarm_r", (-.84, .02, -.54)), twist=0), "lowerarm_r": dict(to=("hand_r", (-.06, -.90, -.30)), twist=20),
    "sash_a1": dict(turn=[("x", -34)]), "sash_a2": dict(turn=[("x", 20)]), "sash_a3": dict(turn=[("x", 10)]), "sash_b1": dict(turn=[("x", 16)]), "sash_b2": dict(turn=[("x", 12), ("y", 10)]), "sash_b3": dict(turn=[("y", 14)])}
CROSS = STANCE | {  # the last punch of Q, to test how the mesh bends: hip and shoulder drive the right fist
    "pelvis": dict(turn=[("z", 52), ("x", 6)]), "spine_01": dict(turn=[("x", 6), ("z", 8)]), "spine_02": dict(turn=[("x", 6), ("z", 12)]), "spine_03": dict(turn=[("x", 5), ("z", 12)]), "neck_01": dict(turn=[("z", -34)]), "Head": dict(turn=[("z", -34)]),
    "thigh_l": dict(to=("calf_l", (.34, -.80, -.62))), "thigh_r": dict(to=("calf_r", (-.30, .52, -.84))), "calf_r": dict(to=("foot_r", (-.10, .70, -.72))), "foot_r": dict(to=("ball_r", (-.30, -.70, -.75))),
    "clavicle_r": dict(turn=[("z", 16)]), "upperarm_r": dict(to=("lowerarm_r", (-.10, -.98, .04)), twist=0), "lowerarm_r": dict(to=("hand_r", (.04, -1, .03)), twist=0), "upperarm_l": dict(to=("lowerarm_l", (.70, .30, -.62)), twist=0), "lowerarm_l": dict(to=("hand_l", (-.10, -.70, .62)), twist=-35)}
SELF = .10                                                                                 # a little own light, so painted colour survives in shade

def game_hero(folder, pose):
    """The finished game file: one mesh, one texture set. What this shows is what the engine gets."""
    sk, X, F, uv, hair = pickle.load(open(f"{folder}/game.pkl", "rb")); R, H = sk.pose(pose or {}); P = sk.move(X, R, H); low = P[:, 2].min(); P[:, 2] -= low; m = bpy.data.materials.new("game"); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]; L = nt.links.new
    def tex(n, data=False): t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{folder}/{n}.png"); t.image.colorspace_settings.name = "Non-Color" if data else "sRGB"; return t.outputs["Color"]
    col = tex("colour"); L(col, b.inputs["Base Color"]); L(col, b.inputs["Emission Color"]); nm = nt.nodes.new("ShaderNodeNormalMap"); L(tex("normal", True), nm.inputs["Color"]); L(nm.outputs[0], b.inputs["Normal"]); sp = nt.nodes.new("ShaderNodeSeparateColor"); L(tex("mask", True), sp.inputs[0]); L(sp.outputs[0], b.inputs["Metallic"]); L(sp.outputs[1], b.inputs["Roughness"]); g = nt.nodes.new("ShaderNodeMath"); g.operation = "MULTIPLY_ADD"; g.inputs[1].default_value = .8; g.inputs[2].default_value = SELF; L(sp.outputs[2], g.inputs[0]); L(g.outputs[0], b.inputs["Emission Strength"])
    me = bpy.data.meshes.new("hero"); me.from_pydata(P.tolist(), [], F); me.uv_layers.new(name="uv").data.foreach_set("uv", uv); me.materials.append(m); me.shade_smooth(); o = bpy.data.objects.new("hero", me); bpy.context.scene.collection.objects.link(o)
    X, F, uv, N = hair; back = sk, {b_: H[b_] - [0, 0, low] for b_ in H}
    if not F: return back
    P = sk.move(X, R, H) - [0, 0, low]; m = bpy.data.materials.new("hair"); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = .55; b.inputs["Specular IOR Level"].default_value = .0; t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{folder}/hair.png"); nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); nt.links.new(t.outputs["Alpha"], b.inputs["Alpha"]); nt.links.new(t.outputs["Color"], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = .22
    me = bpy.data.meshes.new("hair"); me.from_pydata(P.tolist(), [], F); me.uv_layers.new(name="uv").data.foreach_set("uv", uv.astype("f4")); me.materials.append(m); me.shade_smooth(); me.normals_split_custom_set_from_vertices((N @ R["Head"].T).tolist()); o = bpy.data.objects.new("hair", me); bpy.context.scene.collection.objects.link(o); return back

def hero(path, pose=STANCE, keep=None, clay=False):
    if os.path.isdir(path): return game_hero(path, pose)
    sk, parts = pickle.load(open(path, "rb")); R, H = sk.pose(pose or {}); M = {}; low = 1e9; made = []
    for name, p, X, F, T, _ in parts:
        if keep and not keep(name): continue
        P = sk.move(X, R, H); made.append((name, p, X, F, T, P))
        if name.startswith("shoe"): low = min(low, P[:, 2].min())
    for name, p, X, F, T, P in made:
        if p not in M: M[p] = paint.material(p)[0]
        P[:, 2] -= low; o = scene.mesh(name, P, F, M[p], X[:, :3], T, restn=normals(X[:, :3], F))
    return sk, {b: H[b] - [0, 0, low] for b in H}

if __name__ == "__main__":
    given = blender.args(); src, view, out = given[:3]; W, Hh, S = [int(x) for x in given[3:6]] or (480, 640, 24); t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sk, J = hero(src, None if view.startswith("clay") else CROSS if os.environ.get("POSE") == "cross" else STANCE)
    if view.startswith("clay"):
        s = bpy.context.scene; s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.show_cavity = True; s.display.shading.cavity_type = "BOTH"; s.display.shading.color_type = "MATERIAL"
        for m in bpy.data.materials: c = paint.PAINTS.get(m.name.split(".")[0]); m.diffuse_color = (*[x ** .7 for x in c[2]], 1) if c else (1, .3, .1, 1)
        az = float(view[4:] or 25); scene.camera((0, 0, .95), az, 8, 9, 125); s.render.resolution_x, s.render.resolution_y, s.render.filepath = W, Hh, out; bpy.ops.render.render(write_still=True); sys.exit()
    if view.startswith("mask"): bpy.context.scene.render.film_transparent = True; view = view[4:]; os.environ["BARE"] = "1"; S = 1
    if "BARE" not in os.environ: scene.surroundings(view != "game")
    scene.daylight(); h = J["Head"]
    if view == "bust": scene.camera((h[0] + .02, h[1], h[2] - .06), -18, 4, 4.2, 175)
    elif view.startswith("head"): scene.camera((h[0], h[1] - .02, h[2] + .075), float(view[4:] or -22), 3, 4.2, 330)
    elif view == "full": scene.camera((0, -.05, .97), -20, 11, 7.5, 122)
    elif view == "back": scene.camera((0, 0, .97), 150, 16, 7.5, 122)
    elif view == "game":       # 34 m wide at the hero's feet over 1920 pixels; this picture is a cut-out of that frame
        d = 26.; c = scene.camera((0, 0, .8), 0, 56, d); c.data.sensor_width = 36; c.data.lens = 36 * d / (34 * W / 1920 / float(os.environ.get("ZOOM", 1)))
    scene.render(out, W, Hh, S); print("RENDERED", view, round(time.time() - t0), "s")

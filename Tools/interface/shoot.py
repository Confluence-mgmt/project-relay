"""Takes pictures of our own heroes for portraits, ability pictures and the fight mock-up.   python shoot.py job.json
job: hero (folder with game.pkl and textures), points (npz with p0, p1) or poses (npz, solved poses for hero.fbx), out, shots.
shot: name, frame, turn, down, look [x, y, z], width (metres across), size [w, h], lens (None: straight, no perspective), light (portrait, game, item), only (bones whose parts are shown), ground (catch the shadow), samples."""
import json, math, sys
from pathlib import Path
import bpy, numpy as np
TOOLS = Path(__file__).resolve().parents[1]; sys.path[:0] = [*[x for x in __import__("os").environ.get("HERO_PATH", "").split(":") if x], str(TOOLS/"characters"), str(TOOLS/"animation/blender")]
from factory import blender, scene, show
from mathutils import Euler, Vector
from load_body import load, textures, Poser
job = json.load(open(sys.argv[-1])); out = Path(job["out"]); out.mkdir(parents=True, exist_ok=True); s = bpy.context.scene
if "poses" in job:
    arm = load(job["body"]); textures(job["body"]); arm.hide_render = True; pose = Poser(arm, np.load(job["poses"])); s = bpy.context.scene
    def put(k): pose.set(k)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; show.game_hero(job["hero"], None if "points" in job else show.STANCE); Z = np.load(job["points"]) if "points" in job else {}; made = list(s.collection.objects)
    def put(k):
        for i, o in enumerate(made):
            if f"p{i}" in Z: p = Z[f"p{i}"]; o.data.vertices.foreach_set("co", p[k].astype("f4").ravel()); o.data.update()
hide = job.get("hide", [])
f = 2.2
LIGHT = {  # name: (kind of lamp, place, power, size, colour)
    "game": [((-2.6*f, -3.6*f, 5.2*f), 520*f*f*1.25, 1.5*f, (1, .90, .74)), ((2.6*f, 3.2*f, 3.6*f), 330*f*f, f, (.42, .72, 1)), ((3.6*f, -3*f, 1.6*f), 70*f*f, 3*f, (.55, .75, 1))],
    # a face: one hard key from high on one side, so that the other cheek falls into shadow, and a cold rim that draws the hair
    "portrait": [((-2.0, -2.6, 2.6), 105, .7, (1, .90, .78)), ((1.9, 2.0, 2.2), 210, .5, (.50, .72, 1)), ((-1.6, 2.2, 2.6), 120, .5, (1, .66, .36)), ((1.6, -3.0, .4), 5, 3, (.62, .74, 1))],
    "full": [((-2.4, -3.8, 3.0), 170, 1.6, (1, .92, .82)), ((2.2, 2.0, 2.2), 260, .7, (1, .55, .22)), ((-2.0, 2.4, 2.4), 200, .7, (.40, .64, 1)), ((2.4, -3.4, .4), 24, 3, (.62, .74, 1))],      # a whole hero
    # a thing: the light of items.py, so that abilities and items come from one hand. Made for a thing 2.45 wide, scaled to the shot
    "item": [((-2.6, -3.6, 4.0), 210, 1.0, (1, .90, .76)), ((.3, -5, .8), 95, 3.0, (.92, .96, 1)), ((2.8, -1.6, -2.2), 120, 1.2, (1, .42, .14)), ((2.2, 3.0, 3.0), 260, .8, (.45, .72, 1)), ((-3.0, 2.6, .5), 110, .8, (.7, .8, 1))]}
def light(kind, at, k=1.):
    for o in [o for o in s.collection.objects if o.type == "LIGHT"]: bpy.data.objects.remove(o)
    base = Vector() if kind == "game" else Vector(at)
    for i, (p, w, z, c) in enumerate(LIGHT[kind]): p = Vector(p)*k; p.rotate(Euler((0, 0, TURN[0] if kind != "game" else 0))); scene.lamp(f"l{i}", p+base, w*k*k, z*k, c, (0, 0, .9) if kind == "game" else at)
TURN = [0.]
def only(names):
    """Shows just the parts that hang on these bones: a gauntlet, a boot."""
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o.name in ("hero", "hair")]:
        for m in [m for m in o.modifiers if m.type == "MASK"]: o.modifiers.remove(m)
        if not names: continue
        g = o.vertex_groups.get("shown") or o.vertex_groups.new(name="shown"); g.remove(range(len(o.data.vertices))); want = {o.vertex_groups[n].index for n in names if n in o.vertex_groups}
        g.add([v.index for v in o.data.vertices if sum(x.weight for x in v.groups if x.group in want) > .5], 1., "REPLACE"); m = o.modifiers.new("mask", "MASK"); m.vertex_group = "shown"; m.threshold = .5
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.10, .22, .27, 1); b.inputs[1].default_value = .55
blender.cycles(); c = s.cycles; c.use_denoising = True; c.max_bounces = 4; c.transparent_max_bounces = 16; c.sample_clamp_indirect = 4; c.seed = 3; c.use_auto_tile = False; s.render.use_persistent_data = True
s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.exposure = .35; s.render.film_transparent = True; s.render.image_settings.color_mode = "RGBA"; s.render.image_settings.compression = 15
bpy.ops.mesh.primitive_plane_add(size=60); floor = bpy.context.object; floor.is_shadow_catcher = True
d = bpy.data.cameras.new("c"); cam = bpy.data.objects.new("c", d); s.collection.objects.link(cam); s.camera = cam; d.clip_end = 200; d.sensor_width = 36; d.sensor_fit = "HORIZONTAL"
def lift(gain):
    """Black hair is a hole in a small picture: here it may be a dark colour instead."""
    for m in bpy.data.materials:
        if not m.use_nodes or not m.name.startswith("hair"): continue
        n = m.node_tree; b_ = n.nodes["Principled BSDF"]; t = next(x for x in n.nodes if x.type == "TEX_IMAGE"); v = n.nodes.new("ShaderNodeVectorMath"); v.operation = "MULTIPLY"; v.inputs[1].default_value = gain; n.links.new(t.outputs["Color"], v.inputs[0]); [n.links.new(v.outputs[0], b_.inputs[k]) for k in ("Base Color", "Emission Color")]
if "hair" in job: lift(job["hair"])
for q in job["shots"]:
    put(q.get("frame", 0)); look = q["look"]; a, e = math.radians(q.get("turn", 0)), math.radians(q.get("down", 5)); lens = q.get("lens"); W, H = q.get("size", [512, 512]); floor.hide_render = not q.get("ground", False)
    if lens: d.type = "PERSP"; d.lens = lens; far = q["width"]*lens/36
    else: d.type = "ORTHO"; d.ortho_scale = q["width"]; far = 40
    cam.location = Vector(look) + Vector((math.sin(a)*math.cos(e), -math.cos(a)*math.cos(e), math.sin(e)))*far; cam.rotation_euler = (math.pi/2-e, math.radians(q.get("roll", 0)), a)
    TURN[0] = a; only(q.get("only")); light(q.get("light", "portrait"), look, q["width"]/2.45 if q.get("light") == "item" else 1.); c.samples = q.get("samples", 24); b.inputs[1].default_value = .55 if q.get("light") == "game" else .16 if q.get("light", "portrait") == "portrait" else .32; s.view_settings.exposure = .35 if q.get("light") == "game" else .15
    s.render.resolution_x, s.render.resolution_y = W, H; s.render.filepath = str(out/(q["name"]+".png")); bpy.ops.render.render(write_still=True)
print("SHOT", len(job["shots"]))

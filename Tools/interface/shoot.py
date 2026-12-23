"""Takes pictures of our own heroes for portraits, ability pictures and the fight mock-up.   python shoot.py job.json
job: hero (folder with game.pkl and textures), points (npz with p0, p1) or poses (npz, solved poses for hero.fbx), out, shots.
shot: name, frame, turn, down, look [x, y, z], width (metres across), size [w, h], lens (None: straight, no perspective), light (portrait, game, fire), ground (catch the shadow), samples."""
import json, math, sys
from pathlib import Path
import bpy, numpy as np
TOOLS = Path(__file__).resolve().parents[1]; sys.path[:0] = [*[x for x in __import__("os").environ.get("HERO_PATH", "").split(":") if x], str(TOOLS/"characters"), str(TOOLS/"animation/blender")]
from factory import blender, scene, show
from mathutils import Vector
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
    # the forge: a warm key from the upper left, embers from behind and below, a cold edge from the other side
    "portrait": [((-1.7, -2.6, 3.2), 260, .7, (1, .86, .68)), ((-2.0, 1.7, 1.9), 420, .5, (1, .36, .09)), ((2.3, 1.2, 2.5), 330, .5, (.32, .62, 1)), ((.6, -2.6, .3), 26, 1.5, (1, .45, .2))],
    "fire": [((-1.7, -2.6, 3.2), 190, .8, (1, .82, .62)), ((1.8, -1.6, .5), 230, .7, (1, .33, .07)), ((-2.2, 1.6, 2.2), 420, .5, (1, .30, .06)), ((2.2, 1.8, 2.6), 200, .5, (1, .55, .2))]}
def light(kind, at):
    for o in [o for o in s.collection.objects if o.type == "LIGHT"]: bpy.data.objects.remove(o)
    base = Vector(at) - Vector((0, 0, 1.5)) if kind != "game" else Vector()
    for i, (p, w, z, c) in enumerate(LIGHT[kind]): scene.lamp(f"l{i}", Vector(p)+base, w, z, c, (0, 0, .9) if kind == "game" else at)
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.10, .22, .27, 1); b.inputs[1].default_value = .55
blender.cycles(); c = s.cycles; c.use_denoising = True; c.max_bounces = 4; c.transparent_max_bounces = 16; c.sample_clamp_indirect = 4; c.seed = 3; c.use_auto_tile = False; s.render.use_persistent_data = True
s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.exposure = .35; s.render.film_transparent = True; s.render.image_settings.color_mode = "RGBA"; s.render.image_settings.compression = 15
bpy.ops.mesh.primitive_plane_add(size=60); floor = bpy.context.object; floor.is_shadow_catcher = True
d = bpy.data.cameras.new("c"); cam = bpy.data.objects.new("c", d); s.collection.objects.link(cam); s.camera = cam; d.clip_end = 200; d.sensor_width = 36; d.sensor_fit = "HORIZONTAL"
for q in job["shots"]:
    put(q.get("frame", 0)); look = q["look"]; a, e = math.radians(q.get("turn", 0)), math.radians(q.get("down", 5)); lens = q.get("lens"); W, H = q.get("size", [512, 512]); floor.hide_render = not q.get("ground", False)
    if lens: d.type = "PERSP"; d.lens = lens; far = q["width"]*lens/36
    else: d.type = "ORTHO"; d.ortho_scale = q["width"]; far = 40
    cam.location = Vector(look) + Vector((math.sin(a)*math.cos(e), -math.cos(a)*math.cos(e), math.sin(e)))*far; cam.rotation_euler = (math.pi/2-e, math.radians(q.get("roll", 0)), a)
    light(q.get("light", "portrait"), look); c.samples = q.get("samples", 24); b.inputs[1].default_value = .55 if q.get("light") == "game" else .22
    s.render.resolution_x, s.render.resolution_y = W, H; s.render.filepath = str(out/(q["name"]+".png")); bpy.ops.render.render(write_still=True)
print("SHOT", len(job["shots"]))

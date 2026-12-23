"""python show.py source view out.png [width height samples]     source: kite-sculpt.pkl or the finished folder
views: clay<azimuth>[face|top], face, full, quarter, back, bow, game, mask<view>. POSE=ready (default), draw or rest.
BESIDE=<folder>[:module][,...] puts finished heroes next to her. module: a hero with a show.py of his own, as braum (HEROES=<his Tools/characters> if on another branch). The game camera is the real one: 34 m across 1920 pixels, 56 degrees down."""
import importlib, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, numpy as np
from kite import kite, look
from factory import paint, scene
from factory import show as factory

CLOTH = {"skirt_fl1": dict(follow=("thigh_l", .55)), "skirt_sl1": dict(follow=("thigh_l", .60)), "cape_l1": dict(turn=[("x", 6)]), "cape_r1": dict(turn=[("x", 5)]), "cape_l2": dict(turn=[("x", 10), ("y", 6)]), "cape_r2": dict(turn=[("x", 8), ("y", 4)]), "cape_l3": dict(turn=[("x", 10), ("y", 6)]), "cape_r3": dict(turn=[("x", 8)]), "hair_2": dict(turn=[("x", 8), ("y", -8)]), "hair_3": dict(turn=[("x", 10), ("y", -10)])}
LEGS = {"thigh_l": dict(to=("calf_l", (.30, -.46, -.84))), "calf_l": dict(to=("foot_l", (.05, .20, -1))), "foot_l": dict(to=("ball_l", (.10, -1, -.34))), "thigh_r": dict(to=("calf_r", (-.34, .10, -.92))), "calf_r": dict(to=("foot_r", (-.12, .36, -.92))), "foot_r": dict(to=("ball_r", (-.80, -.58, -.34)))}
READY = CLOTH | LEGS | {   # light on her feet, side on, the arrow on the string, the bow low across her
    "pelvis": dict(turn=[("z", -34), ("x", 3)]), "spine_01": dict(turn=[("x", 4), ("z", 3)]), "spine_02": dict(turn=[("x", 4), ("z", 3)]), "spine_03": dict(turn=[("x", 4), ("z", 4)]), "neck_01": dict(turn=[("z", 10), ("x", -3)]), "Head": dict(turn=[("z", 12), ("x", -3), ("y", -3)]),
    "_bow": dict(hand=(.20, -.60, 1.10), along=(.30, -1, -.20), up=(.62, -.02, .80), elbow=(.8, .2, -.6)), "_draw": dict(pull=.06, elbow=(-1, -.10, -.30))}
DRAW = CLOTH | LEGS | {    # the shot: a straight line from the bow hand to the elbow behind her ear
    "pelvis": dict(turn=[("z", -66)]), "spine_01": dict(turn=[("z", -4), ("x", 0)]), "spine_02": dict(turn=[("z", -5)]), "spine_03": dict(turn=[("z", -6)]), "neck_01": dict(turn=[("z", 38)]), "Head": dict(turn=[("z", 40), ("y", 4)]), "clavicle_r": dict(turn=[("z", 8)]),
    "thigh_l": dict(to=("calf_l", (.42, -.62, -.72))), "thigh_r": dict(to=("calf_r", (-.34, .40, -.86))),
    "_bow": dict(hand=(.075, -.60, 1.485), along=(.0, -1, .02), up=(-.24, 0, 1), elbow=(.6, 0, -1)), "_draw": dict(pull=.44, elbow=(-.35, 1, .25))}
VAULT = CLOTH | {          # legs folded under her in the air: the hardest bend she has
    "pelvis": dict(turn=[("z", -20), ("x", 24)]), "spine_01": dict(turn=[("x", 10)]), "spine_02": dict(turn=[("x", 10)]), "spine_03": dict(turn=[("x", 6)]), "neck_01": dict(turn=[("x", -16)]), "Head": dict(turn=[("x", -16)]),
    "thigh_l": dict(to=("calf_l", (.25, -.95, -.05))), "calf_l": dict(to=("foot_l", (0, .60, -.80))), "thigh_r": dict(to=("calf_r", (-.30, -.55, -.75))), "calf_r": dict(to=("foot_r", (-.10, .98, -.05))),
    "_bow": dict(hand=(.44, -.44, 1.36), along=(.35, -1, -.1), up=(.70, .1, .7)), "_hand": dict(at=(-.42, .10, 1.25), fwd=(-.5, -.4, -.6), up=(0, -1, .4), elbow=(-.4, 1, .3))}
POSES = dict(ready=READY, draw=DRAW, vault=VAULT, rest=None)

if __name__ == "__main__":
    src, view, out, *size = sys.argv[1:]; W, Hh, S = [int(x) for x in size] + [600, 800, 16][len(size):]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sk, J = factory.hero(src, POSES[os.environ.get("POSE", "ready")]); s = bpy.context.scene; own = set(s.collection.objects)
    if view.startswith("clay"):
        s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.show_cavity = True; s.display.shading.cavity_type = "BOTH"; s.display.shading.color_type = "MATERIAL"; s.display.shading.show_shadows = True
        for m in bpy.data.materials: c = paint.PAINTS.get(m.name.split(".")[0]); m.diffuse_color = (*[x ** .7 for x in c[2]], 1) if c else (*look.GLOW, 1) if "ember" in m.name else (.8, .7, .5, 1)
        v = view[4:]; near = "face" in v; az = float(v.replace("face", "").replace("top", "") or 25); scene.camera((J["Head"] + [0, -.03, .07]) if near else (0, -.05, .92), az, 56 if "top" in v else 6, 9, 420 if near else 108); s.render.resolution_x, s.render.resolution_y, s.render.filepath = W, Hh, out; bpy.ops.render.render(write_still=True); sys.exit()
    if view.startswith("mask"): s.render.film_transparent = True; view = view[4:]; S = 1
    elif "BARE" not in os.environ: scene.surroundings(view != "game")
    for k, folder in enumerate(filter(None, os.environ.get("BESIDE", "").split(","))):
        folder, _, name = folder.partition(":"); before = set(s.collection.objects)
        if name: sys.path.append(os.environ.get("HEROES", "")); m = importlib.import_module(name + ".show"); m.hero(folder, m.POSES["guard"])
        else: factory.hero(folder, factory.STANCE)
        for o in set(s.collection.objects) - before: o.location.x += (1.75, -1.85)[k]
    scene.daylight(); h = J["Head"]
    if view == "face": scene.camera((h[0], h[1] - .03, h[2] + .045), -14, 3, 4.2, 270)
    elif view == "full": scene.camera((0, -.1, .95), -4, 7, 7.5, 118)
    elif view == "quarter": scene.camera((0, -.1, .95), -44, 11, 7.5, 118)
    elif view == "bow": scene.camera((0, -.1, .95), 62, 9, 7.5, 104)
    elif view == "back": scene.camera((0, 0, .95), 155, 16, 7.5, 118)
    elif view == "game": d = 26.; c = scene.camera((0, 0, .8), 0, 56, d); c.data.sensor_width = 36; c.data.lens = 36 * d / (34 * W / 1920 / float(os.environ.get("ZOOM", 1)))
    scene.render(out, W, Hh, S); print("RENDERED", view, round(time.time() - t0), "s")

"""python show.py source view out.png [width height samples]     source: kite-sculpt.pkl or the finished folder
views: clay<azimuth>[face|top], face, hand, full, quarter, back, bow, game, mask<view>. POSE=draw (default), ready, vault or rest.
BESIDE=<folder>[:module][,...] puts finished heroes next to her. module: a hero with a show.py of his own, as braum (HEROES=<his Tools/characters> if on another branch). The game camera is the real one: 34 m across 1920 pixels, 56 degrees down."""
import importlib, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, numpy as np
from kite import kite, look
from factory import paint, scene
from factory import show as factory

WIND = {"cape_l1": dict(turn=[("x", 34), ("y", -16)]), "cape_l2": dict(turn=[("x", 16), ("y", -8)]), "cape_l3": dict(turn=[("x", 6)]), "cape_r1": dict(turn=[("x", 34), ("y", 18)]), "cape_r2": dict(turn=[("x", 16), ("y", 10)]), "cape_r3": dict(turn=[("x", 6)]), "hair_1": dict(turn=[("y", 10)]), "hair_2": dict(turn=[("x", 26), ("y", 12)]), "hair_3": dict(turn=[("x", 12), ("y", 8)])}
CLOTH = WIND | {"skirt_fl1": dict(follow=("thigh_l", .55)), "skirt_sl1": dict(follow=("thigh_l", .60))}
LEGS = {"thigh_l": dict(to=("calf_l", (.30, -.46, -.84))), "calf_l": dict(to=("foot_l", (.05, .20, -1))), "foot_l": dict(to=("ball_l", (.10, -1, -.34))), "thigh_r": dict(to=("calf_r", (-.34, .10, -.92))), "calf_r": dict(to=("foot_r", (-.12, .36, -.92))), "foot_r": dict(to=("ball_r", (-.80, -.58, -.34)))}
READY = CLOTH | LEGS | {   # light on her feet, chest open, the cape spread, the arrow on the string, the bow low before her
    "pelvis": dict(turn=[("z", -16), ("x", 3)]), "spine_01": dict(turn=[("x", 3), ("z", 2)]), "spine_02": dict(turn=[("x", 3), ("z", 2)]), "spine_03": dict(turn=[("x", -2), ("z", 2)]), "neck_01": dict(turn=[("z", 4), ("x", 2)]), "Head": dict(turn=[("z", 6), ("x", 1), ("y", -3)]), "clavicle_r": dict(turn=[("z", 10)]),
    "_bow": dict(hand=(.27, -.50, 1.17), along=(.42, -1, -.20), up=(.62, .02, .80), elbow=(.8, .35, -.7)), "_draw": dict(pull=.09, elbow=(-1, .15, -.55))}
DRAW = CLOTH | {           # the shot: chest open, string at the jaw, elbow high behind it, weight on the back leg, the bow tilted clear of her
    "pelvis": dict(turn=[("z", -14), ("y", 5)]), "spine_01": dict(turn=[("z", -7), ("y", 3)]), "spine_02": dict(turn=[("z", -8), ("y", 2)]), "spine_03": dict(turn=[("z", -8), ("x", -4)]), "neck_01": dict(turn=[("z", 34), ("y", -4)]), "Head": dict(turn=[("z", 38), ("y", -4), ("x", 3)]), "clavicle_r": dict(turn=[("y", -10)]),
    "thigh_l": dict(to=("calf_l", (.66, -.30, -.76))), "calf_l": dict(to=("foot_l", (.40, .06, -1))), "foot_l": dict(to=("ball_l", (.62, -.78, -.34))), "thigh_r": dict(to=("calf_r", (-.62, -.46, -.66))), "calf_r": dict(to=("foot_r", (-.08, .42, -.95))), "foot_r": dict(to=("ball_r", (-.72, -.70, -.34))),
    "_bow": dict(hand=(.425, -.475, 1.555), along=(.80, -.60, .02), up=(.36, .48, .80), elbow=(.2, .2, -1)), "_draw": dict(pull=.47, elbow=(-.55, .35, 1)), "hair_1": dict(turn=[("z", -62), ("x", 14)]), "hair_2": dict(turn=[("x", 20), ("y", -14)]), "hair_3": dict(turn=[("x", 12), ("y", -12)])}          # the wind takes her hair away from the arm that draws
VAULT = CLOTH | {          # legs folded under her in the air: the hardest bend she has
    "pelvis": dict(turn=[("z", -20), ("x", 24)]), "spine_01": dict(turn=[("x", 10)]), "spine_02": dict(turn=[("x", 10)]), "spine_03": dict(turn=[("x", 6)]), "neck_01": dict(turn=[("x", -16)]), "Head": dict(turn=[("x", -16)]),
    "thigh_l": dict(to=("calf_l", (.25, -.95, -.05))), "calf_l": dict(to=("foot_l", (0, .60, -.80))), "thigh_r": dict(to=("calf_r", (-.30, -.55, -.75))), "calf_r": dict(to=("foot_r", (-.10, .98, -.05))),
    "_bow": dict(hand=(.44, -.44, 1.36), along=(.35, -1, -.1), up=(.70, .1, .7)), "_hand": dict(at=(-.42, .10, 1.25), fwd=(-.5, -.4, -.6), up=(0, -1, .4), elbow=(-.4, 1, .3))}
POSES = dict(ready=READY, draw=DRAW, vault=VAULT, rest=None)

if __name__ == "__main__":
    src, view, out, *size = sys.argv[1:]; W, Hh, S = [int(x) for x in size] + [600, 800, 16][len(size):]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sk, J = factory.hero(src, POSES[os.environ.get("POSE", "draw")]); s = bpy.context.scene; own = set(s.collection.objects)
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
    if view == "face": scene.camera((h[0], h[1] - .03, h[2] + .055), 16, 3, 4.2, 240)
    elif view == "hand": q = J["hand_r"]; scene.camera((q[0] + .06, q[1] - .02, q[2]), 20, 14, 4.2, 420)
    elif view == "full": scene.camera((0, -.1, .95), -4, 7, 7.5, 118)
    elif view == "quarter": scene.camera((0, -.1, .95), -44, 11, 7.5, 118)
    elif view == "bow": scene.camera((0, -.1, .95), 62, 9, 7.5, 104)
    elif view == "back": scene.camera((0, 0, .95), 155, 16, 7.5, 118)
    elif view == "game": d = 26.; c = scene.camera((0, 0, .8), 0, 56, d); c.data.sensor_width = 36; c.data.lens = 36 * d / (34 * W / 1920 / float(os.environ.get("ZOOM", 1)))
    scene.render(out, W, Hh, S); print("RENDERED", view, round(time.time() - t0), "s")

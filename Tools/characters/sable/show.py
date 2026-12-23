"""python show.py source view out.png [width height samples]     source: sable-sculpt.pkl or the finished folder
views: clay<azimuth>[face|top], face, face3, full, quarter, side, back, game, mask<view>. POSE=ready (default), cast, sky, stride or rest.
BESIDE=<folder>[:module][,...] puts finished heroes next to her. module: a hero with a show.py of his own, as braum (HEROES=<his Tools/characters> if on
another branch). The game camera is the real one: 34 m across 1920 pixels, 56 degrees down."""
import importlib, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy
from sable import look, sable
from factory import paint, scene, show as factory
from factory.skeleton import axis_angle

CLOTH = {"skirt_fl1": dict(follow=("thigh_l", .75)), "skirt_fr1": dict(follow=("thigh_r", .75)), "tabard1": dict(turn=[("x", -14)]), "tabard2": dict(turn=[("x", 6)]), "cape_l1": dict(turn=[("y", -13)]), "cape_r1": dict(turn=[("y", 13)]), "cape_b1": dict(turn=[("x", 5)])}
LEGS = {"thigh_l": dict(to=("calf_l", (.24, -.42, -.88))), "calf_l": dict(to=("foot_l", (.04, .10, -1))), "foot_l": dict(to=("ball_l", (.14, -1, -.34))), "thigh_r": dict(to=("calf_r", (-.26, .06, -.96))), "calf_r": dict(to=("foot_r", (-.10, .26, -.96))), "foot_r": dict(to=("ball_r", (-.62, -.76, -.34)))}
tilt = lambda x, y, z: axis_angle((1, 0, 0), x) @ axis_angle((0, 1, 0), y) @ axis_angle((0, 0, 1), z)
READY = CLOTH | LEGS | {   # upright and still, the prism over her open left hand, two fingers of the right one low before her
    "pelvis": dict(turn=[("z", -10)]), "spine_01": dict(turn=[("x", -2)]), "spine_02": dict(turn=[("x", -3), ("z", 3)]), "spine_03": dict(turn=[("x", -4), ("z", 3)]), "neck_01": dict(turn=[("z", 3), ("x", 4)]), "Head": dict(turn=[("z", 4), ("x", 5), ("y", -4)]),
    "upperarm_l": dict(to=("lowerarm_l", (.78, -.28, -.56)), twist=0), "lowerarm_l": dict(to=("hand_l", (.62, -.66, .30)), twist=70), "upperarm_r": dict(to=("lowerarm_r", (-.62, -.02, -.78)), twist=0), "lowerarm_r": dict(to=("hand_r", (-.38, -.86, -.12)), twist=-10),
    "_prism": dict(at=(.80, -.40, 1.76), turn=tilt(6, 12, 25), open=3)}
CAST = CLOTH | LEGS | {    # hands apart along the strip, the prism open between them
    "pelvis": dict(turn=[("z", -24), ("x", 5)]), "spine_01": dict(turn=[("x", 6)]), "spine_02": dict(turn=[("x", 6), ("z", 8)]), "spine_03": dict(turn=[("x", 4), ("z", 8)]), "neck_01": dict(turn=[("z", 4), ("x", -4)]), "Head": dict(turn=[("z", 6), ("x", -4)]), "thigh_l": dict(to=("calf_l", (.30, -.78, -.55))), "calf_l": dict(to=("foot_l", (.02, .20, -1))), "thigh_r": dict(to=("calf_r", (-.34, .46, -.82))), "calf_r": dict(to=("foot_r", (-.06, .72, -.70))),
    "upperarm_l": dict(to=("lowerarm_l", (.62, -.76, -.10)), twist=0), "lowerarm_l": dict(to=("hand_l", (.30, -.95, .12)), twist=60), "upperarm_r": dict(to=("lowerarm_r", (-.94, .22, .10)), twist=0), "lowerarm_r": dict(to=("hand_r", (-.88, .30, .40)), twist=-20), "_prism": dict(at=(.10, -.86, 1.42), turn=tilt(78, 0, 20), open=26)}
SKY = CLOTH | LEGS | {     # both arms up, the hardest bend for shoulders and wings
    "spine_02": dict(turn=[("x", -8)]), "spine_03": dict(turn=[("x", -10)]), "neck_01": dict(turn=[("x", -6)]), "Head": dict(turn=[("x", -8)]), "clavicle_l": dict(turn=[("y", -16)]), "clavicle_r": dict(turn=[("y", 16)]),
    "upperarm_l": dict(to=("lowerarm_l", (.62, -.20, .76)), twist=0), "lowerarm_l": dict(to=("hand_l", (.12, -.28, .95)), twist=0), "upperarm_r": dict(to=("lowerarm_r", (-.62, -.20, .76)), twist=0), "lowerarm_r": dict(to=("hand_r", (-.12, -.28, .95)), twist=0), "_prism": dict(at=(0, -.25, 2.42), turn=tilt(0, 0, 0), open=30)}
STRIDE = CLOTH | {"pelvis": dict(turn=[("x", 10)]), "thigh_l": dict(to=("calf_l", (.10, -.86, -.50))), "calf_l": dict(to=("foot_l", (.02, .30, -.95))), "thigh_r": dict(to=("calf_r", (-.10, .60, -.80))), "calf_r": dict(to=("foot_r", (-.04, .92, -.38))), "cape_l1": dict(turn=[("x", 22)]), "cape_b1": dict(turn=[("x", 28)]), "cape_r1": dict(turn=[("x", 22)]), "_prism": dict(at=(.62, .12, 1.72), turn=tilt(-24, 0, 40), open=0)}
POSES = dict(ready=READY, guard=READY, cast=CAST, sky=SKY, stride=STRIDE, rest=None); hero = factory.hero

if __name__ == "__main__":
    src, view, out, *size = sys.argv[1:]; W, Hh, S = [int(x) for x in size] + [600, 800, 16][len(size):]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sk, J = hero(src, POSES[os.environ.get("POSE", "ready")]); s = bpy.context.scene
    if view.startswith("clay"):
        s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.show_cavity = True; s.display.shading.cavity_type = "BOTH"; s.display.shading.color_type = "VERTEX" if os.path.isfile(src) else "MATERIAL"; s.display.shading.show_shadows = True
        for m in bpy.data.materials: c = paint.PAINTS.get(m.name.split(".")[0]); m.diffuse_color = (*[x ** .7 for x in c[2]], 1) if c else (*look.GLOW, 1) if "ember" in m.name else (.8, .7, .5, 1)
        if os.path.isfile(src):
            for o in s.collection.objects:
                if o.type != "MESH": continue
                a = o.data.attributes.get("tint"); q = o.data.materials[0].diffuse_color; n = len(o.data.vertices); import numpy as np; v = np.empty(n * 4, "f4"); a.data.foreach_get("color", v); v = v.reshape(-1, 4); v[:, :3] = (v[:, :3] * np.array(paint.PAINTS[o.data.materials[0].name.split(".")[0]][2] if o.data.materials[0].name.split(".")[0] in paint.PAINTS else q[:3])).clip(0, 1); a.data.foreach_set("color", v.ravel()); o.data.attributes.active_color = a
        v = view[4:]; near = "face" in v; az = float(v.replace("face", "").replace("top", "") or 25); scene.camera((J["Head"] + [0, -.03, .07]) if near else (0, -.05, .98), az, 56 if "top" in v else 6, 9, 420 if near else 100); s.render.resolution_x, s.render.resolution_y, s.render.filepath = W, Hh, out; bpy.ops.render.render(write_still=True); sys.exit()
    if view.startswith("mask"): s.render.film_transparent = True; view = view[4:]; S = 1
    elif "BARE" not in os.environ: scene.surroundings(view != "game")
    for k, folder in enumerate(filter(None, os.environ.get("BESIDE", "").split(","))):
        folder, _, name = folder.partition(":"); before = set(s.collection.objects)
        if name: sys.path.append(os.environ.get("HEROES", "")); m = importlib.import_module(name + ".show"); m.hero(folder, m.POSES["guard"])
        else: hero(folder, factory.STANCE)
        for o in set(s.collection.objects) - before: o.location.x += (1.95, -2.0)[k]
    scene.daylight(); h = J["Head"]
    if view == "face": scene.camera((h[0], h[1] - .03, h[2] + .055), 14, 3, 4.2, 230)
    elif view == "face3": scene.camera((h[0], h[1] - .03, h[2] + .02), -38, 8, 4.2, 180)
    elif view in ("full", "quarter", "side", "back"): scene.camera((.08, -.1, 1.02), dict(full=-4, quarter=-42, side=88, back=162)[view], dict(full=7, back=14).get(view, 9), 7.5, 108)
    elif view == "game": d = 26.; c = scene.camera((0, 0, .8), 0, 56, d); c.data.sensor_width = 36; c.data.lens = 36 * d / (34 * W / 1920 / float(os.environ.get("ZOOM", 1)))
    scene.render(out, W, Hh, S); print("RENDERED", view, round(time.time() - t0), "s")

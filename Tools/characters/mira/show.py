"""python show.py source view[,view...] out.png [width height samples]     Several views go to out-view.png. source: mira-sculpt.pkl or the finished folder
views: clay<azimuth>[face|top], face, bust, full, quarter, back, turn<azimuth>, game, mask<view>. POSE=ready (default), call, guard, run or rest.
BESIDE=<folder>[:module][,...] puts finished heroes next to her. module: a hero with a show.py of his own, as braum or kite (HEROES=<their Tools/characters> if on another branch).
The game camera is the real one: 34 m across 1920 pixels, 56 degrees down."""
import importlib, math, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, numpy as np
from mira import look, mira
from mira.rig import orbit
from factory import paint, scene
from factory import show as factory

CLOTH = {"skirt_fl1": dict(follow=("thigh_l", .92)), "skirt_fr1": dict(follow=("thigh_r", .92)), "skirt_sl1": dict(follow=("thigh_l", .35)), "skirt_sr1": dict(follow=("thigh_r", .35)), "hair_1": dict(turn=[("x", 4)]), "hair_2": dict(turn=[("y", 5)])}
READY = CLOTH | {          # upright, weight on her right leg, the staff planted out at her side, the left hand open for whoever comes
    "pelvis": dict(turn=[("z", -14), ("y", -2)]), "spine_01": dict(turn=[("z", 3)]), "spine_02": dict(turn=[("z", 3), ("x", -2)]), "spine_03": dict(turn=[("x", -3)]), "neck_01": dict(turn=[("z", 5)]), "Head": dict(turn=[("z", 6), ("x", 3), ("y", 2)]),
    "thigh_l": dict(to=("calf_l", (.26, -.34, -.90))), "calf_l": dict(to=("foot_l", (.06, .18, -1))), "foot_l": dict(to=("ball_l", (.22, -1, -.34))), "thigh_r": dict(to=("calf_r", (-.16, .02, -.98))), "calf_r": dict(to=("foot_r", (-.06, .16, -.98))), "foot_r": dict(to=("ball_r", (-.62, -.78, -.34))),
    "_staff": dict(hand=(-.50, -.27, 1.13), along=(-.20, .13, 1.), face=(-.05, -1, .20), elbow=(-1, .5, -.6)), "_left": dict(hand=(.42, -.36, 1.17), fwd=(.35, -1, .10), thumb=(1, .3, .35), elbow=(1, .5, -.7))}
CALL = CLOTH | {           # the staff thrown forward, the ring towards whoever looks: Pulse
    "pelvis": dict(turn=[("z", 26), ("x", 5)]), "spine_01": dict(turn=[("x", 4), ("z", 6)]), "spine_02": dict(turn=[("x", 4), ("z", 6)]), "spine_03": dict(turn=[("z", 6)]), "neck_01": dict(turn=[("z", -20)]), "Head": dict(turn=[("z", -24)]),
    "thigh_l": dict(to=("calf_l", (.20, -.66, -.72))), "calf_l": dict(to=("foot_l", (.02, .10, -1))), "foot_l": dict(to=("ball_l", (.10, -1, -.34))), "thigh_r": dict(to=("calf_r", (-.34, .38, -.86))), "calf_r": dict(to=("foot_r", (-.10, .50, -.86))), "foot_r": dict(to=("ball_r", (-.50, -.75, -.45))),
    "_staff": dict(hand=(-.20, -.52, 1.36), along=(.10, -.92, .40), face=(0, -.40, -.92), elbow=(-1, .3, -.3)), "_left": dict(hand=(.62, .22, 1.34), fwd=(.9, .5, .2), thumb=(0, .1, 1), elbow=(.3, 1, -.3)), "_beads": orbit((.02, -1.05, 1.42), .36, 10, (.05, -.92, .40))}
GUARD = READY | {"_staff": dict(hand=(-.24, -.52, 1.30), along=(.80, -.10, .62), face=(.05, -1, .15), elbow=(-1, .2, -.5)), "_left": dict(hand=(.28, -.46, 1.52), fwd=(-.2, -.7, .7), thumb=(.7, 0, .7), elbow=(1, .2, -.6)), "_beads": orbit((0, -.62, 1.15), .55, 0, (0, -1, .25))}
RUN = CLOTH | {"pelvis": dict(turn=[("x", 12)]), "spine_02": dict(turn=[("x", 5)]), "Head": dict(turn=[("x", -10)]), "thigh_l": dict(to=("calf_l", (.05, -.80, -.60))), "calf_l": dict(to=("foot_l", (0, .35, -.95))), "thigh_r": dict(to=("calf_r", (-.05, .55, -.85))), "calf_r": dict(to=("foot_r", (0, .95, -.35))), "skirt_b1": dict(turn=[("x", 30)]), "skirt_b2": dict(turn=[("x", 10)]),
    "_staff": dict(hand=(-.45, .02, 1.02), along=(-.25, .80, .55), face=(-.4, -.5, .7), elbow=(-.6, 1, .1)), "_left": dict(hand=(.42, -.30, 1.15), fwd=(-.1, -1, .3), thumb=(.2, 0, 1), elbow=(.7, .8, -.4))}
POSES = dict(ready=READY, call=CALL, guard=GUARD, run=RUN, rest=None)

def hero(folder, pose): return factory.hero(folder, pose)          # so that others can put her beside theirs

if __name__ == "__main__":
    src, views, out, *size = sys.argv[1:]; W, Hh, S = [int(x) for x in size] + [600, 800, 16][len(size):]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sk, J = factory.hero(src, POSES[os.environ.get("POSE", "ready")]); s = bpy.context.scene; views = views.split(","); lit = False
    for k, folder in enumerate(filter(None, os.environ.get("BESIDE", "").split(","))):
        folder, _, name = folder.partition(":"); before = set(s.collection.objects)
        if name: sys.path.append(os.environ.get("HEROES", "")); m = importlib.import_module(name + ".show"); getattr(m, "hero", factory.hero)(folder, m.POSES.get("guard", m.POSES.get("ready")))
        else: factory.hero(folder, factory.STANCE)
        for o in set(s.collection.objects) - before: o.location.x += (1.95, -2.05, 3.6)[k]
    for view in views:
        to = out if len(views) == 1 else out.replace(".png", f"-{view}.png"); h = J["Head"]
        if view.startswith("clay"):
            s.render.engine = "BLENDER_WORKBENCH"; sh = s.display.shading; sh.show_cavity = True; sh.cavity_type = "BOTH"; sh.color_type = "MATERIAL"; sh.show_shadows = True
            for m in bpy.data.materials: c = paint.PAINTS.get(m.name.split(".")[0]); m.diffuse_color = (*[x ** .6 for x in c[2]], 1) if c else (*look.GLOW, 1) if "ember" in m.name else (.8, .7, .5, 1)
            v = view[4:]; near = "face" in v; az = float(v.replace("face", "").replace("top", "") or 25); scene.camera((h + [0, .01, .09]) if near else (0, 0, 1.02), az, 56 if "top" in v else 6, 9, 330 if near else 92); s.render.resolution_x, s.render.resolution_y, s.render.filepath = W, Hh, to; bpy.ops.render.render(write_still=True); continue
        mask = view.startswith("mask"); s.render.film_transparent = mask; view = view[4:] if mask else view
        if not lit: old = set(s.collection.objects); (mask or "BARE" in os.environ) or scene.surroundings(view != "game"); ground = set(s.collection.objects) - old; scene.daylight(); lit = True
        for o in ground: o.hide_render = mask
        if view == "face": scene.camera((h[0], h[1] - .03, h[2] + .075), 14, 3, 4.2, 230)
        elif view == "bust": scene.camera((h[0], h[1], h[2] - .10), -16, 6, 4.2, 120)
        elif view == "full": scene.camera((-.05, -.1, 1.06), -4, 7, 7.5, 100)
        elif view == "quarter": scene.camera((-.05, -.1, 1.06), 42, 11, 7.5, 100)
        elif view == "back": scene.camera((0, 0, 1.06), 155, 16, 7.5, 100)
        elif view.startswith("turn"): scene.camera((-.02, -.05, 1.06), float(view[4:]), 9, 7.5, 100)
        elif view == "game": d = 26.; c = scene.camera((0, 0, .8), 0, 56, d); c.data.sensor_width = 36; c.data.lens = 36 * d / (34 * W / 1920 / float(os.environ.get("ZOOM", 1)))
        scene.render(to, W, Hh, 1 if mask else S); print("RENDERED", view, round(time.time() - t0), "s", flush=True)

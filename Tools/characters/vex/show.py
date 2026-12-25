"""python show.py source view out.png [width height samples]     source: vex-sculpt.pkl or the finished folder
views: clay<azimuth>[face|top], face, full, quarter, side, back, game, mask<view>. POSE=ready (default), strike, crouch or rest.
BESIDE=<folder>[:module][,...] puts finished heroes next to him. module: a hero with a show.py of his own (HEROES=<his Tools/characters> if on another
branch). The game camera is the real one: 34 m across 1920 pixels, 56 degrees down."""
import importlib, math, os, pickle, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, numpy as np
from vex import look
from factory import paint, scene
from factory import show as factory
from factory.skeleton import axis_angle

CLOTH = {"skirt_fl1": dict(follow=("thigh_l", .80)), "skirt_fr1": dict(follow=("thigh_r", .80)), "skirt_sl1": dict(follow=("thigh_l", .45)), "skirt_sr1": dict(follow=("thigh_r", .45))}
WIND = {f"tail_{s}{i}": dict(turn=[("x", x), ("z", z)]) for s, i, x, z in (("l", 1, 62, 30), ("l", 2, 14, 16), ("l", 3, -10, 16), ("l", 4, -16, 10), ("r", 1, 44, 64), ("r", 2, 14, 14), ("r", 3, 4, -20), ("r", 4, -10, -22))}          # the wind takes both tails to one side, flat side up: spread evenly they look like ears
READY = CLOTH | WIND | {   # low, chest over the front knee, the fangs open in front of him
    "pelvis": dict(turn=[("z", -24), ("x", 14)]), "spine_01": dict(turn=[("x", 7), ("z", 4)]), "spine_02": dict(turn=[("x", 7), ("z", 5)]), "spine_03": dict(turn=[("x", 6), ("z", 5)]), "neck_01": dict(turn=[("z", 5), ("x", -14)]), "Head": dict(turn=[("z", 5), ("x", -16)]),
    "thigh_l": dict(to=("calf_l", (.44, -.86, -.42))), "calf_l": dict(to=("foot_l", (.06, .40, -1))), "foot_l": dict(to=("ball_l", (.24, -1, -.34))), "thigh_r": dict(to=("calf_r", (-.72, -.34, -.62))), "calf_r": dict(to=("foot_r", (-.10, .86, -.72))), "foot_r": dict(to=("ball_r", (-.62, -.72, -.62))),
    "clavicle_l": dict(turn=[("z", -10)]), "clavicle_r": dict(turn=[("z", 8)]), "upperarm_l": dict(to=("lowerarm_l", (.86, -.34, -.42))), "lowerarm_l": dict(to=("hand_l", (.10, -1, .12))), "hand_l": dict(hold=((-.62, -.80, -.05), (.80, -.62, .22))),
    "upperarm_r": dict(to=("lowerarm_r", (-.90, .16, -.42))), "lowerarm_r": dict(to=("hand_r", (-.25, -1, .10))), "hand_r": dict(hold=((.62, -.80, -.05), (-.80, -.62, .22)))}
STRIKE = CLOTH | WIND | {   # the second cut of Q: both arms thrown across, for the bend test
    "pelvis": dict(turn=[("z", 34), ("x", 16)]), "spine_01": dict(turn=[("x", 7), ("z", 8)]), "spine_02": dict(turn=[("x", 7), ("z", 10)]), "spine_03": dict(turn=[("x", 5), ("z", 12)]), "neck_01": dict(turn=[("z", -26), ("x", -14)]), "Head": dict(turn=[("z", -28), ("x", -14)]),
    "thigh_r": dict(to=("calf_r", (-.30, -.95, -.40))), "calf_r": dict(to=("foot_r", (-.06, .34, -1))), "foot_r": dict(to=("ball_r", (-.1, -1, -.34))), "thigh_l": dict(to=("calf_l", (.66, .30, -.70))), "calf_l": dict(to=("foot_l", (.10, .80, -.70))), "foot_l": dict(to=("ball_l", (.62, -.60, -.75))),
    "upperarm_r": dict(to=("lowerarm_r", (.20, -.96, -.10))), "lowerarm_r": dict(to=("hand_r", (.62, -.78, .05))), "hand_r": dict(hold=((1, -.30, 0), (.10, -1, .10))), "upperarm_l": dict(to=("lowerarm_l", (.80, .50, -.34))), "lowerarm_l": dict(to=("hand_l", (.80, .60, .05))), "hand_l": dict(hold=((.3, .9, .1), (1, -.3, .3)))}
CROUCH = READY | {"pelvis": dict(turn=[("z", -10), ("x", 34)]), "thigh_l": dict(to=("calf_l", (.35, -.95, .10))), "calf_l": dict(to=("foot_l", (.02, .55, -.80))), "thigh_r": dict(to=("calf_r", (-.55, -.80, -.10))), "calf_r": dict(to=("foot_r", (-.10, .85, -.55)))}
POSES = dict(ready=READY, strike=STRIKE, crouch=CROUCH, rest=None)

def euler(m):
    """The three turns, x then y then z, that skeleton.py's 'turn' needs for this matrix."""
    y = math.asin(max(-1, min(1, -m[2, 0]))); return [("x", math.degrees(math.atan2(m[2, 1], m[2, 2]))), ("y", math.degrees(y)), ("z", math.degrees(math.atan2(m[1, 0], m[0, 0])))]

def solve(sk, pose):
    """hold=(where the edge looks, where the blade grows) for a hand: the forearm takes most of the turn, the wrist the rest."""
    if pose is None: return None
    unit = lambda v: np.asarray(v, float) / np.linalg.norm(v); aims = {b: {k: v for k, v in a.items() if k != "hold"} for b, a in pose.items()}
    for b, a in pose.items():
        if "hold" not in a: continue
        s = b[-1]; y = unit(a["hold"][1]); x = np.asarray(a["hold"][0], float); x = unit(x - y * (x @ y)); want = np.stack([x, y, np.cross(x, y)], 1) @ sk.bladeframe[s].T; low = f"lowerarm_{s}"
        R, H = sk.pose(aims); d = unit(H[b] - H[low]); q = want @ R[low].T; w = np.sqrt(max(0., 1 + np.trace(q))) / 2; v = np.array([q[2, 1] - q[1, 2], q[0, 2] - q[2, 0], q[1, 0] - q[0, 1]]) / (4 * max(w, 1e-6)); twist = (math.degrees(2 * math.atan2(v @ d, w)) + 180) % 360 - 180; aims[low] = aims[low] | {"twist": twist * .8}
        up = f"upperarm_{s}"; R, H = sk.pose(aims); aims[b] = {"turn": euler(want @ R[low].T)}; print(s, "twist", round(twist), "wrist bends", round(math.degrees(math.acos(max(-1, min(1, unit(want @ sk.bladeframe[s][:, 0]) @ d))))))
    return aims

def hero(src, pose):
    sk = pickle.load(open(f"{src}/game.pkl" if os.path.isdir(src) else src, "rb"))[0]; return factory.hero(src, solve(sk, pose))

if __name__ == "__main__":
    src, view, out, *size = sys.argv[1:]; W, Hh, S = [int(x) for x in size] + [600, 800, 16][len(size):]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sk, J = hero(src, POSES[os.environ.get("POSE", "ready")]); s = bpy.context.scene
    for name in filter(None, os.environ.get("HIDE", "").split(",")): [setattr(o, "hide_render", True) for o in s.collection.objects if o.name.startswith(name)]
    if view.startswith("clay"):
        s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.show_cavity = True; s.display.shading.cavity_type = "BOTH"; s.display.shading.color_type = "MATERIAL"; s.display.shading.show_shadows = True
        for m in bpy.data.materials: c = paint.PAINTS.get(m.name.split(".")[0]); m.diffuse_color = (*[x ** .7 for x in c[2]], 1) if c else (*look.GLOW, 1) if "ember" in m.name else (.7, .8, .6, 1)
        v = view[4:]; near = "face" in v; az = float(v.replace("face", "").replace("top", "") or 25); scene.camera((J["Head"] + [0, -.03, .05]) if near else (0, -.05, .80), az, 56 if "top" in v else 6, 9, 380 if near else 118); s.render.resolution_x, s.render.resolution_y, s.render.filepath = W, Hh, out; bpy.ops.render.render(write_still=True); sys.exit()
    if "ON" in os.environ:                                                                 # ON=x,y moves everybody to another place of the clearing, for instance onto the grass
        on = [float(v) for v in os.environ["ON"].split(",")]
        for o in s.collection.objects: o.location.x += on[0]; o.location.y += on[1]
    if view.startswith("mask"): s.render.film_transparent = True; view = view[4:]; S = 1
    elif "BARE" not in os.environ: scene.surroundings(view != "game")
    for k, folder in enumerate(filter(None, os.environ.get("BESIDE", "").split(","))):
        folder, _, name = folder.partition(":"); before = set(s.collection.objects)
        if name: sys.path.append(os.environ.get("HEROES", "")); m = importlib.import_module(name + ".show"); m.hero(folder, m.POSES.get("guard") or m.POSES.get("draw"))
        else: factory.hero(folder, factory.STANCE)
        for o in set(s.collection.objects) - before: o.location.x += (1.85, -2.05, 3.6)[k] + (on[0] if "ON" in os.environ else 0); o.location.y += on[1] if "ON" in os.environ else 0
    scene.daylight(); h = J["Head"]
    if view.startswith("hand"): q = J["hand_" + view[4]]; scene.camera((q[0], q[1] - .06, q[2]), float(os.environ.get("AZ", 20)), 25, 4.2, 330)
    elif view == "face": scene.camera((h[0], h[1] - .03, h[2] + .045), float(os.environ.get("AZ", 14)), 2, 4.2, 215)
    elif view in ("full", "quarter", "side", "back"): scene.camera((0, -.1, .80), dict(full=-4, quarter=-42, side=70, back=155)[view], dict(full=7, quarter=11, side=9, back=16)[view], 7.5, 128)
    elif view == "game": d = 26.; c = scene.camera((float(os.environ.get("AT", 0)), float(os.environ.get("ATY", 0)), .8), 0, 56, d); c.data.sensor_width = 36; c.data.lens = 36 * d / (34 * W / 1920 / float(os.environ.get("ZOOM", 1)))
    scene.render(out, W, Hh, S); print("RENDERED", view, round(time.time() - t0), "s")

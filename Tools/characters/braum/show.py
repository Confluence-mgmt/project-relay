"""python show.py source view out.png [width height samples]     source: braum-sculpt.pkl or the finished folder
views: clay<azimuth>, claytop, face, full, quarter, back, axe, game. POSE=guard (Vanguard, default), axe (Warrior) or rest.
BESIDE=<Jinwoo's finished folder> puts him next to Braum. The game camera is the real one: 34 m across 1920 pixels, 56 degrees down."""
import os, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, numpy as np
from braum import look
from factory import paint, scene
from factory import show as factory

CLOTH = factory.CLOTH
GUARD = CLOTH | {   # Vanguard: low, side on, the gate in front of him, the axe held back and ready
    "pelvis": dict(turn=[("z", -26), ("x", 4)]), "spine_01": dict(turn=[("x", 5), ("z", 3)]), "spine_02": dict(turn=[("x", 6), ("z", 3)]), "spine_03": dict(turn=[("x", 5), ("z", 4)]), "neck_01": dict(turn=[("z", 8), ("x", -4)]), "Head": dict(turn=[("z", 8), ("x", -4)]),
    "thigh_l": dict(to=("calf_l", (.34, -.62, -.78))), "calf_l": dict(to=("foot_l", (.06, .30, -1))), "foot_l": dict(to=("ball_l", (.16, -1, -.30))), "thigh_r": dict(to=("calf_r", (-.62, .02, -.80))), "calf_r": dict(to=("foot_r", (-.10, .40, -.92))), "foot_r": dict(to=("ball_r", (-.80, -.60, -.30))),
    "clavicle_l": dict(turn=[("z", -8)]), "upperarm_l": dict(to=("lowerarm_l", (.84, -.12, -.70)), twist=0), "lowerarm_l": dict(to=("hand_l", (-.42, -.88, -.16)), aim=("z", (.62, -.70, .22))), "shield": dict(turn=[("z", -22)]),
    "upperarm_r": dict(to=("lowerarm_r", (-.70, .34, -.62)), twist=0), "lowerarm_r": dict(to=("hand_r", (-.30, -.90, .22)), aim=("y", (-.25, .45, 1))),
    "sash_a1": dict(turn=[("x", -16)]), "sash_a2": dict(turn=[("x", 10)]), "sash_b1": dict(turn=[("x", 12)]), "sash_b2": dict(turn=[("x", 6)])}
AXE = GUARD | {     # Warrior: turned the other way, the stone shoulder leads, the shield hangs by his side
    "pelvis": dict(turn=[("z", 24), ("x", 5)]), "spine_01": dict(turn=[("x", 6), ("z", 4)]), "spine_02": dict(turn=[("x", 6), ("z", 4)]), "spine_03": dict(turn=[("x", 6), ("z", 4)]), "neck_01": dict(turn=[("z", -14), ("x", -5)]), "Head": dict(turn=[("z", -14), ("x", -6)]),
    "thigh_r": dict(to=("calf_r", (-.34, -.62, -.78))), "calf_r": dict(to=("foot_r", (-.06, .30, -1))), "foot_r": dict(to=("ball_r", (-.16, -1, -.30))), "thigh_l": dict(to=("calf_l", (.62, .02, -.80))), "calf_l": dict(to=("foot_l", (.10, .40, -.92))), "foot_l": dict(to=("ball_l", (.80, -.60, -.30))),
    "upperarm_r": dict(to=("lowerarm_r", (-.60, -.50, -.62)), twist=0), "lowerarm_r": dict(to=("hand_r", (-.05, -.85, .52)), aim=("y", (-.45, .10, 1))),
    "upperarm_l": dict(to=("lowerarm_l", (.62, .10, -.78)), twist=0), "lowerarm_l": dict(to=("hand_l", (.10, -.80, -.45)), aim=("z", (1, -.10, .20))), "shield": {}}
BRACE = GUARD | {"upperarm_l": dict(to=("lowerarm_l", (.62, -.50, -.60)), twist=0), "lowerarm_l": dict(to=("hand_l", (-.90, -.42, .10)), aim=("z", (-.30, -1, .30))), "shield": {}}
POSES = dict(brace=BRACE, guard=GUARD, axe=AXE, rest=None)

def solve(sk, pose):
    """Skeleton.pose, and after it the forearms turn round their own length until the back of the hand (z) or the thumb (y) looks where 'aim' says."""
    from factory.skeleton import axis_angle
    aims = {b: {k: v for k, v in a.items() if k != "aim"} for b, a in (pose or {}).items()}
    for b, a in (pose or {}).items():
        if "aim" not in a: continue
        R, H = sk.pose(aims); s = b[-1]; x = sk.head[f"hand_{s}"] - sk.head[b]; x = x / np.linalg.norm(x); own = sk.hand[s][:, {"y": 1, "z": 2}[a["aim"][0]]]; d = R[b] @ x; have = R[b] @ own; want = np.array(a["aim"][1], float)
        have, want = have - d * (have @ d), want - d * (want @ d); aims[b] = aims[b] | {"twist": float(np.degrees(np.arctan2(np.cross(have, want) @ d, have @ want)))}
    return aims

def hero(src, pose):
    """The shared show.py poses him, with the forearms solved first."""
    import pickle
    sk = pickle.load(open(f"{src}/game.pkl" if os.path.isdir(src) else src, "rb"))[0]; return factory.hero(src, solve(sk, pose))

if __name__ == "__main__":
    src, view, out, *size = sys.argv[1:]; W, Hh, S = [int(x) for x in size] + [600, 800, 16][len(size):]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sk, J = hero(src, POSES[os.environ.get("POSE", "guard")]); s = bpy.context.scene; own = set(s.collection.objects)
    if view.startswith("clay"):
        s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.show_cavity = True; s.display.shading.cavity_type = "BOTH"; s.display.shading.color_type = "MATERIAL"; s.display.shading.show_shadows = True
        for m in bpy.data.materials: c = paint.PAINTS.get(m.name.split(".")[0]); m.diffuse_color = (*[x ** .7 for x in c[2]], 1) if c else (*look.RUNE, 1) if "ember" in m.name else (.7, .7, .7, 1)
        v = view[4:]; near = v.startswith("face"); az = float(v.replace("face", "").replace("top", "") or 25); scene.camera((J["Head"] + [0, -.05, .06]) if near else (0, 0, .95), az, 56 if "top" in v else 6, 9, 420 if near else 118); s.render.resolution_x, s.render.resolution_y, s.render.filepath = W, Hh, out; bpy.ops.render.render(write_still=True); sys.exit()
    if view.startswith("mask"): s.render.film_transparent = True; view = view[4:]; S = 1
    elif "BARE" not in os.environ: scene.surroundings(view != "game")
    if "BESIDE" in os.environ:
        for o in own: o.location.x -= .95
        before = set(s.collection.objects); factory.hero(os.environ["BESIDE"], factory.STANCE)
        for o in set(s.collection.objects) - before: o.location.x += .95
    scene.daylight(); h = J["Head"]
    if view == "face": scene.camera((h[0], h[1] - .04, h[2] + .02), -14, 3, 4.2, 230)
    elif view == "full": scene.camera((0, -.1, 1.02), -4, 7, 7.5, 120)
    elif view == "quarter": scene.camera((0, -.1, 1.02), -42, 11, 7.5, 120)
    elif view == "axe": scene.camera((0, -.1, 1.02), 34, 11, 7.5, 120)
    elif view == "back": scene.camera((0, 0, 1.02), 155, 16, 7.5, 120)
    elif view == "game": d = 26.; c = scene.camera((0, 0, .8), 0, 56, d); c.data.sensor_width = 36; c.data.lens = 36 * d / (34 * W / 1920 / float(os.environ.get("ZOOM", 1)))
    scene.render(out, W, Hh, S); print("RENDERED", view, round(time.time() - t0), "s")

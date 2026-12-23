"""python show.py <folder of things> <out.png> <scene.json> [samples]
scene: {"size": [w, h], "wide": metres across (the game shows 34 across 1920 pixels), "look": [x, y, z], "down": 56, "turn": 0,
"things": [[name, x, y, turned, {"move": "walk", "tick": 3}]], "heroes": [[finished folder, x, y, turned, pose.pkl or null]], "plate": [picture, its pixels per metre]}
Draws everything over a ground that was drawn before, in the heroes' light, so the two can be judged side by side. The laying over is exact, because
the game camera looks straight. "plate": "make" draws that ground: a lane of the map."""
import json, math, os, pickle, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, numpy as np
from PIL import Image
from factory import paint, scene
from factory import show as factory
from world import kit


def road(wide, half=4., seed=11):
    """A lane of the map: a paved road from left to right, moss and bushes beside it. Slow, so it is drawn once and kept (the plate)."""
    g = np.random.default_rng(seed); M = {k: paint.material(k, (-.3, 1.6))[0] for k in ("stone", "moss", "leaf")}; A, T, y = [], [], -half
    while y < half:
        h = g.uniform(.45, .70); x = -wide - g.uniform(0, .5)
        while x < wide:
            w = g.uniform(.5, 1.05); P, F = scene.block((w - .025, h - .025, .10), (0, 0, 0), edge=.10, cuts=1); P = P @ scene.rot("z", g.uniform(-1.6, 1.6)).T @ scene.rot("x", g.uniform(-1.2, 1.2)).T + (x + w / 2, y + h / 2, -.05 + g.uniform(-.012, .006)); A.append((P, F)); k = np.clip(scene.noise(P * 1.2, 77, 3) * 1.6 - .25 + max(0, abs(y) - half + .9) * .5, 0, 1)[:, None]; T.append((1 - k * (1 - np.array([.62, 1., .38]))) * g.uniform(.66, 1.18) * np.array([g.uniform(.92, 1.08), 1, g.uniform(.88, 1.05)])); x += w
        y += h
    P, F = scene.join(A); scene.mesh("paving", P, F, M["stone"], tint=np.concatenate(T)); n = 90; a = np.linspace(-wide * 1.1, wide * 1.1, n); X, Y = np.meshgrid(a, a); q = np.stack([X.ravel(), Y.ravel(), -.035 + .02 * scene.noise(np.stack([X.ravel(), Y.ravel(), 0 * X.ravel()], 1) * .5, 6, 3)], 1); scene.mesh("moss", q, [[i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j] for i in range(n - 1) for j in range(n - 1)], M["moss"])
    B = []
    for x in np.arange(-wide, wide, 1.7):
        for k in (1, -1): B.append(scene.leaves(np.array([x + g.uniform(-.7, .7), k * (half + g.uniform(1.6, 6)), .1]), (g.uniform(.6, 1.2), g.uniform(.6, 1.1), g.uniform(.6, 1.1)), 1400, g, .11))
    P, F = scene.join([(b[0], b[1]) for b in B]); scene.mesh("bushes", P, F, M["leaf"], tint=np.concatenate([b[2] for b in B]), restn=np.concatenate([b[3] for b in B]))

def moved(name, Z, move, tick):
    """The points of a thing at one moment of one of its moves. A tick of -1 is the last."""
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../animation/world")); import library, motion
    B = motion.Body(Z); R, T, S = library.moves(name, B, Z)[move]; k = -1 if tick < 0 else round(tick * motion.SUB); return B.points(Z, R[k], T[k], S[k])

def light(f):
    """The heroes' daylight, the same picture on a stage f times as big."""
    scene.lamp("sun", (-2.6 * f, -3.6 * f, 5.2 * f), 520 * f * f * 1.15, 1.5 * f, (1, .90, .74), (0, 0, .9)); scene.lamp("back", (2.6 * f, 3.2 * f, 3.6 * f), 330 * f * f, 1. * f, (.42, .72, 1), (0, 0, 1.2)); scene.lamp("fill", (3.6 * f, -3 * f, 1.6 * f), 70 * f * f, 3 * f, (.55, .75, 1), (0, 0, 1))
    w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.10, .22, .27, 1); b.inputs[1].default_value = .55

if __name__ == "__main__":
    folder, out, job, *more = sys.argv[1:]; t0 = time.time(); J = json.load(open(job)) if os.path.exists(job) else json.loads(job); bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; W, H = J["size"]; look = J.get("look", [0, 0, 0]); wide = J.get("wide", 34 * W / 1920); make = J.get("plate") == "make"
    for name, x, y, a, *posed in J.get("things", []):
        Z = kit.load(f"{folder}/{name}.npz"); P = moved(name, Z, **posed[0]) if posed else None; o = kit.show(kit.dead(Z) if posed and posed[0]["move"] == "fall" else Z, P); o.location = (x, y, 0); o.rotation_euler = (0, 0, math.radians(a))
    for body, x, y, a, pose in J.get("heroes", []):
        old = set(s.collection.objects); factory.game_hero(body, pickle.load(open(pose, "rb")) if pose else factory.STANCE)
        for o in set(s.collection.objects) - old: o.location = (x, y, 0); o.rotation_euler = (0, 0, math.radians(a))
    if make: road(wide * .56)
    else: bpy.ops.mesh.primitive_plane_add(size=120); bpy.context.object.is_shadow_catcher = True; s.render.film_transparent = True; s.render.image_settings.color_mode = "RGBA"
    light(max(1.4, wide / 5)); c = scene.camera(look, J.get("turn", 0), J.get("down", 56), 60); c.data.type = "ORTHO"; c.data.sensor_fit = "HORIZONTAL"; c.data.ortho_scale = wide; c.data.clip_end = 200; scene.render(out, W, H, int(more[0]) if more else 16, .30)
    if not make:
        top = Image.open(out).convert("RGBA"); q = np.asarray(top).astype(float); solid = q[..., 3] > 250; y = (q[..., :3] @ [.2126, .7152, .0722])[solid] / 255
        print(f"LIGHT middle {np.median(y):.3f}, brightest tenth {np.quantile(y, .9):.3f}, colour {np.ptp(q[..., :3], axis=2)[solid].mean() / 255:.3f}") if len(y) else None; g = Image.open(J["plate"][0]).convert("RGBA"); k = W / wide / J["plate"][1]; g = g.resize((round(g.width * k), round(g.height * k)), Image.LANCZOS); ox, oy = (g.width - W) // 2, (g.height - H) // 2; g = g.crop((ox, oy, ox + W, oy + H)); g.alpha_composite(top); g.convert("RGB").save(out)
    print("RENDERED", out, round(time.time() - t0), "s")

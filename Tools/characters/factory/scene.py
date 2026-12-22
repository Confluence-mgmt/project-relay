"""Surroundings in the spirit of the map, all made here: painted gray paving, moss, a low wall, a brazier, bushes, blue crystal light."""
import math
import bpy, numpy as np
from mathutils import Vector
from factory import paint
from factory.human import neighbours, smooth
from factory.shapes import block, join, lathe, noise, normals, rot, subdivide

paint.PAINTS |= {
    "stone": ((.008, .013, .015), (.030, .041, .041), (.090, .104, .095), (.27, .285, .24), .9, 0, .75, .60, .55, 0),
    "moss":  ((.004, .014, .008), (.012, .040, .012), (.040, .100, .018), (.17, .27, .05), .95, 0, .5, .7, .6, 0),
    "leaf":  ((.002, .012, .009), (.007, .038, .018), (.022, .095, .026), (.13, .27, .055), .7, 0, .3, .35, .5, 0),
    "bark":  ((.010, .006, .005), (.035, .020, .014), (.090, .052, .034), (.22, .14, .09), .9, 0, .7, .6, .4, 0)}


def curvature(P, F):
    """How much each point sticks out (+) or lies in a fold (-), scaled so that a clear edge is near 1. Two sizes: fine and broad."""
    E = neighbours(len(P), F); N = normals(P, F); s = smooth(P, E, 1, 1.); d = ((P - s) * N).sum(1); L = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1); l = np.bincount(E[:, 0], L, len(P)) / np.bincount(E[:, 0], minlength=len(P)).clip(1)
    c = np.clip(d / l.clip(1e-5) * 2.2, -1, 1); return smooth(c[:, None], E, 2)[:, 0].clip(-1, 1) * 1.3

def mesh(name, P, F, mat, rest=None, tint=None, curv=None, restn=None):
    m = bpy.data.meshes.new(name); m.from_pydata(P.tolist(), [], F); m.shade_smooth(); o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
    for n, v in (("rest", P if rest is None else rest), ("restn", normals(P, F) if restn is None else restn)): m.attributes.new(n, "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.asarray(v, "f4").ravel())
    t = np.ones((len(P), 3)) if tint is None else tint; m.attributes.new("tint", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.column_stack([t, np.ones(len(P))]).astype("f4").ravel())
    m.attributes.new("curv", "FLOAT", "POINT").data.foreach_set("value", np.asarray(curvature(P, F) if curv is None else curv, "f4")); m.materials.append(mat); return o

def leaves(centre, size, n, rng, leaf=.055):
    """A bush: bent leaves on a lumpy ball, dark inside, light on top."""
    d = rng.normal(size=(n, 3)); d[:, 2] = np.abs(d[:, 2]) * .9 - .15; d /= np.linalg.norm(d, axis=1, keepdims=True); r = rng.uniform(.62, 1.05, n) * (1 + .22 * noise(d * .7, int(rng.integers(99)), 2)); P = []; F = []; T = []; R = []
    for i in range(n):
        o = d[i] * np.array(size) * r[i]; out = d[i] + rng.normal(size=3) * .45 + (0, 0, .15); out /= np.linalg.norm(out); s = np.cross(out, rng.normal(size=3)); s /= np.linalg.norm(s); up = np.cross(s, out); L = leaf * rng.uniform(.7, 1.4); w = L * .27; k = len(P)
        P += [o, o + out * L * .45 + s * w + up * L * .06, o + out * L * .45 - s * w + up * L * .06, o + out * L * .5 - up * L * .04, o + out * L]; F += [[k, k + 1, k + 3], [k, k + 3, k + 2], [k + 1, k + 4, k + 3], [k + 3, k + 4, k + 2]]
        b = .35 + .75 * (r[i] - .55) / .5 * (.55 + .45 * max(0, d[i][2])); c = np.array([1, 1, 1]) * b * rng.uniform(.8, 1.2) * np.array([rng.uniform(.8, 1.5), 1, .9]); T += [c] * 5; R += [d[i]] * 5
    return np.array(P) + centre, F, np.array(T), np.array(R)

def ground(half, rng, tone=1., depth=.10):
    """Uneven rows of worn stones with moss between them."""
    S = []; T = []; y = -half
    while y < half:
        h = rng.uniform(.42, .62); x = -half + rng.uniform(-.4, 0)
        while x < half:
            wd = rng.uniform(.45, .95); g = .020; P, F = block((wd - g, h - g, depth), (0, 0, 0), edge=.10, cuts=2); P[:, 0] *= 1 + P[:, 1] * rng.uniform(-.10, .10); P = P @ rot("z", rng.uniform(-1.6, 1.6)).T @ rot("x", rng.uniform(-1.4, 1.4)).T @ rot("y", rng.uniform(-1.2, 1.2)).T
            P += (x + wd / 2, y + h / 2, -depth / 2 + rng.uniform(-.012, .006)); P, F = subdivide(P, F); P = P + normals(P, F) * (.007 * noise(P * 2.6, int(rng.integers(50)), 3))[:, None]; S.append((P, F)); k_ = np.clip(noise(P * 1.5, 77, 3) * 1.6 - .25, 0, 1)[:, None]; T.append((1 - k_ * (1 - np.array([.62, 1.0, .38]))) * rng.uniform(.62, 1.22) * np.array([rng.uniform(.92, 1.08), 1, rng.uniform(.88, 1.05)]) * tone); x += wd
        y += h
    return (*join(S), np.concatenate(T))

def surroundings(close, seed=4, half=3.4):
    """close=True: a corner with wall, brazier and bushes. False: a wider clearing for the game camera."""
    rng = np.random.default_rng(seed); M = {k: paint.material(k, (-.3, 1.6))[0] for k in ("stone", "moss", "leaf", "bark", "gold", "steel", "ember")}
    P, F, T = ground(half, rng); mesh("paving", P, F, M["stone"], tint=T)
    n = 90; g = np.linspace(-half * 2, half * 2, n); X, Y = np.meshgrid(g, g); q = np.stack([X.ravel(), Y.ravel(), np.zeros(n * n)], 1); q[:, 2] = -.030 + .018 * noise(q * .9, 6, 3); mesh("moss", q, [[i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j] for i in range(n - 1) for j in range(n - 1)], M["moss"])
    P, F, T, R = [], [], [], []; k = 0                                                                                 # grass in the gaps and round the edge
    for _ in range(620 if close else 500):
        c = rng.uniform(-half, half, 2); far = np.hypot(*c)
        if far < .75: continue
        for _ in range(int(rng.integers(3, 8))):
            b = np.array([*(c + rng.normal(size=2) * .035), -.02]); L = rng.uniform(.04, .13) * (1 + .5 * (far > 2)); d = np.array([*rng.normal(size=2) * .4, 1]); s = np.cross(d, rng.normal(size=3)); s *= .006 / np.linalg.norm(s); P += [b - s, b + s, b + d * L * .6 + s * .7, b + d * L * .6 - s * .7, b + d * L + np.array([d[0], d[1], -.2]) * L * .4]; F += [[k, k + 1, k + 2, k + 3], [k + 3, k + 2, k + 4]]; k += 5; v = rng.uniform(.6, 1.5); T += [[v, v, v]] * 5
    mesh("grass", np.array(P), F, M["leaf"], tint=np.array(T))
    at = [((-2.3, 2.2, .3), (.9, .7, .8)), ((-1.1, 2.9, .4), (.9, .6, 1.0)), ((.6, 3.1, .3), (1., .7, .9)), ((2.4, 2.6, .4), (1., .8, 1.2)), ((-3.2, .9, .2), (.7, .8, .7)), ((3.0, .8, .2), (.6, .7, .6))] if close else [((-2.6, 2.3, .1), (1., .8, .8)), ((2.7, 2.1, .1), (.9, .8, .7)), ((-3.2, -.6, 0), (.7, .8, .6)), ((3.3, -1.2, 0), (.7, .9, .6)), ((.6, 3.2, .1), (1., .6, .7))]
    B = [leaves(np.array(c), s, 6500, rng, .062) for c, s in at]; P, F = join([(b[0], b[1]) for b in B]); mesh("bushes", P, F, M["leaf"], tint=np.concatenate([b[2] for b in B]), restn=np.concatenate([b[3] for b in B]))
    for c, s in at: P, F = block((1.0 * s[0], 1.0 * s[1], .9 * s[2]), c, edge=.6, cuts=2); mesh("heart", P, F, M["leaf"], tint=np.ones((len(P), 3)) * .12)
    for c, col in (((1.75, 1.75), (3.4, .9, 1.7)), ((-1.75, 1.95), (3.2, 1.7, .5))): p, f, t, r = leaves(np.array([*c, .05]), (.35, .3, .28), 260, rng, .05); mesh("flowers", p, f, M["leaf"], tint=t * np.array(col), restn=r)
    S = []; T = []; yw = 1.95 if close else 2.6                                                                          # low wall and two posts
    for x in np.arange(-2.6, 2.7, .62):
        if close and abs(x) < 0: continue
        for z in (.14, .40): P, F = block((.60, .34, .25), (0, 0, 0), edge=.14, cuts=2); P = P @ rot("z", rng.uniform(-3, 3)).T + (x + (z > .2) * .3, yw + rng.uniform(-.02, .02), z); P, F = subdivide(P, F); P = P + normals(P, F) * (.012 * noise(P * 2.4, 3, 3))[:, None]; S.append((P, F)); T.append(np.ones((len(P), 3)) * rng.uniform(.6, 1.05))
    post = (-1.25, 1.35)
    for z, s in ((.10, .46), (.42, .36), (.74, .36), (.98, .48)): P, F = block((s, s, .30 if s < .4 else .2), (0, 0, 0), edge=.14, cuts=2); P = P @ rot("z", rng.uniform(-4, 4)).T + (*post, z); P, F = subdivide(P, F); P = P + normals(P, F) * (.012 * noise(P * 2.4, 8, 3))[:, None]; S.append((P, F)); T.append(np.ones((len(P), 3)) * rng.uniform(.75, 1.1))
    P, F = join(S); mesh("wall", P, F, M["stone"], tint=np.concatenate(T))
    P, F = lathe([(0, .10), (.05, .20), (.12, .24), (.13, .24), (.12, .20), (.06, .10)], n=24); mesh("bowl", np.stack([P[:, 1] + post[0], P[:, 2] + post[1], P[:, 0] + 1.08], 1), F, M["bark"])
    for i in range(16):
        P, F = lathe([(0, .02), (.05, .05), (.14, .035), (rng.uniform(.2, .34), .002)], n=8); a = rng.uniform(0, 6.28); r = rng.uniform(0, .12); P = np.stack([P[:, 1] + post[0] + math.cos(a) * r, P[:, 2] + post[1] + math.sin(a) * r, P[:, 0] + 1.17], 1); mesh("flame", P, F, M["flame"] if "flame" in M else M.setdefault("flame", _glow((1., .30, .05), 9)))
    lamp("fire", (post[0], post[1] - .1, 1.6), 170, .18, (1, .45, .14)); lamp("crystal", (2.6, 2.4, 1.6), 260, .5, (.15, .50, 1.))

def _glow(col, s):
    m = bpy.data.materials.new("glow"); m.use_nodes = True; m.node_tree.nodes.clear(); e = m.node_tree.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*col, 1); e.inputs[1].default_value = s; m.node_tree.links.new(e.outputs[0], m.node_tree.nodes.new("ShaderNodeOutputMaterial").inputs[0]); return m

def lamp(name, at, power, size, col, to=None):
    d = bpy.data.lights.new(name, "AREA" if to else "POINT"); d.energy = power; d.color = col
    if to: d.size = size
    else: d.shadow_soft_size = size
    o = bpy.data.objects.new(name, d); o.location = at; bpy.context.scene.collection.objects.link(o)
    if to: o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler()

def daylight():
    """Soft high sun, a cool sky, and a cool light from behind that draws the outline, as the map's own pictures have."""
    lamp("sun", (-2.6, -3.6, 5.2), 520, 1.5, (1, .90, .74), (0, 0, .9)); lamp("back", (2.6, 3.2, 3.6), 330, 1.0, (.42, .72, 1), (0, 0, 1.2)); lamp("fill", (3.6, -3, 1.6), 70, 3, (.55, .75, 1), (0, 0, 1))
    w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.10, .22, .27, 1); b.inputs[1].default_value = .55

def camera(at, az, el, dist, lens=None, ortho=None):
    s = bpy.context.scene; d = bpy.data.cameras.new("c"); o = bpy.data.objects.new("c", d); s.collection.objects.link(o); s.camera = o; a, e = math.radians(az), math.radians(el); at = Vector(at); o.location = at + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * dist; o.rotation_euler = (at - o.location).to_track_quat("-Z", "Y").to_euler()
    if lens: d.lens = lens
    return o

def render(path, w, h, samples, exposure=.25):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.device = "CPU"; s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.max_bounces = 4; s.cycles.transparent_max_bounces = 24; s.cycles.sample_clamp_indirect = 4; s.render.threads_mode = "FIXED"; s.render.threads = 2; s.cycles.use_auto_tile = False
    s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.exposure = exposure; s.render.resolution_x, s.render.resolution_y = w, h; s.render.filepath = path; bpy.ops.render.render(write_still=True)

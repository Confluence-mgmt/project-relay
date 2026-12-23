"""Braum, from SPEC 14 and 36: broad and low, a square shield, a stone shoulder. A wall that walks.
One idea carries him: his shield side is all plate (Vanguard), his axe side is a bare arm under a bull carved in stone (Warrior).
build() returns (skeleton, parts) as heroes/jinwoo.py does. Part names follow docs/characters/HOW.md.
Metres, z up, he faces -y, his left is +x. In his own hand frames: x to the knuckles, y to the thumb, z out of the back of the hand."""
import json, math, os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from braum import face, look                                                              # look: his colours
from factory.human import HOME, Human, exaggerate, neighbours, smooth
from factory.shapes import *
from factory.shapes import _corners
from factory.skeleton import Skeleton

M = "macrodetails/"
BODY = {M + "caucasian-male-young": .66, M + "caucasian-male-old": .34, M + "universal-male-young-maxmuscle-averageweight": .60, M + "universal-male-young-maxmuscle-maxweight": .40,
        M + "proportions/male-young-maxmuscle-averageweight-idealproportions": .5, M + "height/male-young-maxmuscle-averageweight-maxheight": .30,
        "torso/torso-vshape-incr": .5, "torso/torso-muscle-pectoral-incr": .8, "torso/torso-muscle-dorsi-incr": .8, "torso/torso-scale-depth-incr": .8, "torso/torso-scale-horiz-incr": .6,
        "measure/measure-shoulder-dist-incr": 1.2, "armslegs/l-upperarm-shoulder-muscle-incr": 1.1, "armslegs/l-upperarm-muscle-incr": 1.6, "armslegs/l-lowerarm-muscle-incr": 1.7,
        "armslegs/l-upperleg-muscle-incr": .8, "armslegs/l-lowerleg-muscle-incr": .8, "armslegs/l-foot-scale-incr": .5, "armslegs/upperlegs-height-decr": .9, "armslegs/lowerlegs-height-decr": .7,
        "neck/neck-scale-horiz-incr": 1.6, "neck/neck-scale-depth-incr": 1.2, "chin/chin-width-incr": .6, "chin/chin-bones-incr": .7, "chin/chin-prominent-incr": .3, "head/head-square": .4,
        "cheek/l-cheek-bones-incr": .5, "nose/nose-volume-incr": .35, "nose/nose-width1-incr": .35, "nose/nose-width2-incr": .5, "nose/nose-hump-incr": .4, "eyebrows/eyebrows-angle-down": .5,
        "eyebrows/eyebrows-trans-down": .55, "eyes/l-eye-scale-incr": .35, "eyes/l-eye-bag-incr": .3}
HEAD = 1.10; SIZE = 1.06                                                               # the whole man is 6% bigger than he is built

unit = lambda a: np.asarray(a, float) / np.linalg.norm(a)
def outward(P, F):
    v = sum(P[f[0]] @ np.cross(P[f[i]], P[f[i + 1]]) for f in F for i in range(1, len(f) - 1)); return P, F if v > 0 else [f[::-1] for f in F]
def frame(x, z):
    """Columns x, y, z of a right-handed frame: x as given, z as near as it can be."""
    x = unit(x); z = np.asarray(z, float); z = unit(z - x * (x @ z)); return np.stack([x, np.cross(z, x), z], 1)
def ring(x, r, w, h=None, n=9): return [(x + math.cos(q) * w, r + math.sin(q) * (h or w)) for q in np.linspace(0, 2 * math.pi, n)]
def grid(n, m, wrap=False): return [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m if wrap else m - 1)]
def ellipse(k=8): return [(math.cos(t), math.sin(t)) for t in np.linspace(0, 2 * math.pi, k, endpoint=False)]
def bull():
    """The bull's head by Poly Haven (CC0, see docs/characters/BRAUM.md). Only the head: neck and stand stay behind. Snout to -y, about 0.3 m."""
    d = os.path.join(HOME, "polyhaven/bull_head"); g = json.load(open(f"{d}/bull_head_1k.gltf")); raw = open(f"{d}/bull_head.bin", "rb").read(); a, v = g["accessors"], g["bufferViews"]
    P = np.frombuffer(raw, "<f4", a[0]["count"] * 3, v[0].get("byteOffset", 0)).reshape(-1, 3); I = np.frombuffer(raw, "<u2", a[3]["count"], v[3]["byteOffset"]); P = np.stack([P[:, 0], -P[:, 2], P[:, 1]], 1).astype(float)
    P, back = np.unique(P.round(6), axis=0, return_inverse=True); F = back.ravel()[I].reshape(-1, 3); F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]
    X, F, _ = clip(P, F.tolist(), P[:, 2] - .185 - .75 * np.maximum(P[:, 1] + .02, 0)); return X, F


class Smithy:
    """Collects the parts. Every method makes one kind of piece."""
    def __init__(self, h, sk): self.h, self.sk, self.parts = h, sk, []
    def add(self, name, paint, X, F, tint=None, low=None): self.parts.append((name, paint, X, F, np.ones((len(X), 3)) * (1 if tint is None else tint), low))
    def on(self, n, *bones):
        """Weights for n points, shared evenly between bones or by (bone, share)."""
        W = np.zeros((n, len(self.sk.names)))
        for b in bones: b, s = b if isinstance(b, tuple) else (b, 1 / len(bones)); W[:, self.sk.col[b]] = s
        return W
    def rigid(self, name, paint, P, F, bones, tint=None, cuts=0):
        if cuts: P, F = subdivide(P, F, cuts)
        P, F = outward(P, F); self.add(name, paint, np.column_stack([P, self.on(len(P), *([bones] if isinstance(bones, str) else bones))]), F, tint)
    def put(self, name, paint, shape, at, K, bones, tint=None, cuts=0): self.rigid(name, paint, np.asarray(at) + shape[0] @ np.asarray(K).T, shape[1], bones, tint, cuts)
    def nail(self, name, at, out_, bone, r=.013):
        """A small domed head. It brings its own light version, because a reducer turns it into a splinter."""
        P, F = lathe([(0, r), (r * .55, r * .72), (r * .8, .0008)], n=8); F = F + [list(range(8))]; K = frame(out_, (0, .3, 1)); Q, F = outward(np.asarray(at) + P @ K.T, F); self.add(name, "gold", np.column_stack([Q, self.on(len(Q), bone)]), F, None, (Q, F, [P[f][:, 1:] for f in F]))
    def fitted(self, name, paint, X, F, field, grow_by, trim=None, thick=.014, tint=None, relief=None):
        """A plate cut from the body's own surface where field > 0, lifted, closed at its rim. trim: (paint, from, to, height) of the band along the border."""
        X, F, f = clip(X, F, field); g = np.full(len(X), grow_by, float) if not callable(grow_by) else grow_by(X[:, :3])
        if relief is not None: g = g + relief(X[:, :3], f)
        N = normals(X, F); a, b = rim(grow(X, F, g, N), F, thick); self.add(name, paint, a, b, tint)
        if trim:
            p, lo, hi, up = trim; Y = np.column_stack([grow(X, F, g, N), f]); a, b, _ = clip(Y, F, np.minimum(f - lo, hi - f)); self.add(name + "_trim", p, *rim(grow(a[:, :-1], b, up), b, .010))
    def shell(self, name, paint, prof, at, K, bones, span=180, n=36, squash=(1, 1), power=2., t=.010, tint=None, cuts=1, warp=None, edge=None):
        """A lathed plate with thickness t. prof: (x, r) from one end to the other. edge: paint and width of a rolled rim at the last point."""
        pr = [(x, r) for x, r in prof] + [(x, max(r - t, .001)) for x, r in prof[::-1]]; pr.append(pr[0]); P, F = lathe(pr, -span, span, n, squash, power); self.put(name, paint, (warp(P) if warp else P, F), at, K, bones, tint, cuts)
        if edge: P, F = lathe(ring(prof[-1][0], prof[-1][1] - t * .3, edge[1]), -span, span, n, squash, power); self.put(name + "_rim", edge[0], (warp(P) if warp else P, F), at, K, bones, cuts=0)


def build():
    h = Human(BODY); base, F0, UV0, ids = h.part("body"); top = base[:, 2].max(); h.v[ids] = exaggerate(base, F0, np.where(base[:, 2] > top - .30, .10, .85)); face.sculpt(h)
    J = lambda k, s="L": h.joint(f"{k}.{s}____head"); neck = h.joint("neck03____head"); zs = h.joint("spine04____head")[2] - .01
    chains = [("sash_a1", "pelvis", (0, -.24, zs - .07)), ("sash_a2", "sash_a1", (0, -.255, zs - .24)), ("sash_a3", "sash_a2", (0, -.26, zs - .41)), ("sash_b1", "pelvis", (0, .20, zs - .05)), ("sash_b2", "sash_b1", (0, .235, zs - .27)), ("sash_b3", "sash_b2", (0, .25, zs - .49))]
    PANELS = {"fl": (17, 60), "fr": (-60, -17), "sl": (62, 118), "sr": (-118, -62), "b": (122, 238)}
    chains += [(f"skirt_{k}{i}", "pelvis" if i == 1 else f"skirt_{k}1", (.21 * math.sin(math.radians((a + b) / 2)), -.20 * math.cos(math.radians((a + b) / 2)), zs - .07 - .19 * (i - 1))) for k, (a, b) in PANELS.items() for i in (1, 2)]
    hand = {}
    for s, S in (("l", "L"), ("r", "R")):
        wr, x = J("wrist", S), unit(J("wrist", S) - J("lowerarm01", S)); y = J("finger2-1", S) - J("finger5-1", S); y = unit(y - x * (x @ y)); z = np.cross(x, y); z = z if z[2] > 0 else -z; hand[s] = (wr, np.stack([x, y, z], 1))
    chains += [("shield", "hand_l", hand["l"][0] + hand["l"][1] @ [-.06, 0, .10]), ("axe", "hand_r", hand["r"][0] + hand["r"][1] @ [.125, 0, -.030])]
    sk = Skeleton(h, chains); c = sk.col; wh = sk.W[:, c["Head"]]; h.v = neck + (h.v - neck) * (1 + (HEAD - 1) * wh[:, None]); sk.head["Head"] = h.joint("head____head"); sk.fist = {s: hand[s][0] + hand[s][1] @ [.16, 0, 0] for s in "lr"}
    for g in h.groups:
        if "eye" in g and "joint" not in g: i = h.verts(g); h.v[i] = neck + (h.v[i] - neck) * HEAD if wh[i].max() < .5 else h.v[i]; sk.W[i] = sk.rigid(len(i), "Head")
    sk.hand = {s: hand[s][1] for s in "lr"}; sk.face = face.marks(h); B0 = np.column_stack([h.v[ids], sk.W[ids]]); B1, F1 = subdivide(B0, F0); w = lambda X, *b: sum(X[:, 3 + c[n]] for n in b); S_ = Smithy(h, sk); tree = BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], F1)
    sh, el, nk = J("upperarm01"), J("lowerarm01"), h.joint("neck01____head"); eye = sk.face["eye"]; lip = sk.face["lip"]; chin = sk.face["chin"]

    def cloth_of(bones, lo, hi, soft, cuts=1):
        """A piece of the body's surface, melted, to hang plates and cloth on."""
        X, F, _ = select(B1, F1, (w(B1, *bones) > .5) & (B1[:, 2] > lo) & (B1[:, 2] < hi)); X, F = subdivide(X, F, cuts); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), soft); return X, F

    # ---- skin: head, neck and the bare axe arm -----------------------------------------------------------------------------------------
    arm_r = w(B1, "upperarm_r", "lowerarm_r"); show = (w(B1, "Head", "neck_01") > .45) | ((arm_r > .45) & (B1[:, 0] < 0)); X, F, _ = select(B1, F1, show); P = X[:, :3]; T = np.ones((len(X), 3))
    d = ((P - smooth(P, neighbours(len(P), F), 26)) * normals(X, F)).sum(1) / .005; d = np.clip(d, -1, 1) * (1 - np.clip(w(X, "Head"), 0, 1)); T *= 1 + (np.clip(-d, 0, 1) * .85)[:, None] * (np.array([.55, .38, .34]) - 1); T *= 1 + (np.clip(d, 0, 1) * .7)[:, None] * (np.array([1.25, 1.18, 1.10]) - 1)
    keep = [i for i, f in enumerate(F0) if all(show[j] for j in f)]; S_.add("skin", "skin", X, F, T, (B1[:len(B0), :3], [F0[i] for i in keep], [UV0[i] for i in keep]))
    for s in "lr":
        X, F, _, i = h.part(f"helper-{s}-eye"); X, F = subdivide(np.column_stack([X, sk.rigid(len(X), "Head")]), F); P = X[:, :3]; e = P.mean(0); r = (P[:, 1].max() - P[:, 1].min()) / 2; q = (P - e) / r; d = np.hypot(q[:, 0] + (.10 if s == "l" else -.10), q[:, 2] - .06); t = np.ones((len(P), 3)) * [.88, .82, .76]; f = q[:, 1] < 0
        t[(d < .52) & f] = (.10, .26, .42); t[(d < .22) & f] = .010; t[(d > .45) & (d < .55) & f] = (.02, .04, .07); t[(np.hypot(q[:, 0] + .16, q[:, 2] - .30) < .15) & f] = 2.2; t *= (1 - .50 * step(q[:, 2], .20, .70))[:, None]; S_.add(f"eye_{s}", "eye", X, F, t)

    # ---- padded coat under the plate: whole chest and shield arm ---------------------------------------------------------------------------
    torso = ("pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "upperarm_l", "upperarm_r"); X, F = cloth_of(torso + ("lowerarm_l",), zs - .12, 9, 6); P = X[:, :3]
    hole = np.hypot(P[:, 0], (P[:, 1] - nk[1] - .01) * .92) - .092; hole = np.where(P[:, 2] > nk[2] - .06, hole, 1.); arm = (P - sh * [-1, 1, 1]) @ unit([.95, 0, .45]) + .035; wr_ = (hand["l"][0] - P) @ hand["l"][1][:, 0] - .02
    u = P[:, 0] + P[:, 2]; v = P[:, 0] - P[:, 2]; quilt = np.minimum(np.abs(np.sin(u * 52)), np.abs(np.sin(v * 52))) ** .6
    S_.fitted("gi", "gi", X, F, np.minimum(np.minimum(hole, arm), wr_), .009 + 0, thick=.010, relief=lambda P, f: .006 * np.minimum(np.abs(np.sin((P[:, 0] + P[:, 2]) * 52)), np.abs(np.sin((P[:, 0] - P[:, 2]) * 52))) ** .6)

    # ---- cuirass: breast over two belly lames, back plate ------------------------------------------------------------------------------------
    X, F = cloth_of(torso, zs - .10, 9, 70); P = X[:, :3]; bow = (P[:, 1] < -.04) & (np.abs(np.abs(P[:, 0]) - .085) < .012); rows = np.arange(P[bow, 2].min(), P[bow, 2].max(), .012); at_z = [np.median(P[bow & (np.abs(P[:, 2] - z_) < .014), 1]) for z_ in rows]     # a breastplate has no cleft: it runs straight over the breastbone
    P[:, 1] += np.where(P[:, 1] < 0, np.minimum(np.interp(P[:, 2], rows, at_z) - .006 - P[:, 1], 0), 0) * (1 - step(np.abs(P[:, 0]), .045, .100)); ax = np.abs(P[:, 0]); front = step(-(P[:, 1] - .02), -.03, .03)
    hole = np.hypot(P[:, 0], (P[:, 1] - nk[1] + .005) * .95) - .118; hole = np.where(P[:, 2] > nk[2] - .16, hole, 1.); arm = -.030 - (np.column_stack([ax, P[:, 1:]]) - sh) @ unit([.90, 0, .30]); body = np.minimum(hole, arm); zb = sh[2] - .235
    keel = lambda P: .012 * np.exp(-(P[:, 0] / .013) ** 2) * (P[:, 1] < 0)
    for k, (lo, hi, g) in enumerate(((zs - .055, zs + .070, .040), (zs + .030, zs + .150, .034), (zs + .110, zb + .06, .028))): S_.fitted(f"lame{k}", "steel", X, F, np.minimum(P[:, 2] - lo + .018 * np.exp(-(P[:, 0] / .07) ** 2) * front, hi - P[:, 2]), lambda q, g=g: g + keel(q), ("steel", .004, .016, .0035), tint=(.72, .74, .80))
    low = P[:, 2] - zb + .060 * np.exp(-(P[:, 0] / .085) ** 2) * front
    def chest(P, f): s_ = np.clip((P[:, 2] - zb) / .2, 0, 1); groove = np.exp(-((f - .042) / .0035) ** 2); return keel(P) - .0040 * groove + .012 * np.exp(-((np.abs(P[:, 0]) - .115) / .075) ** 2 - ((P[:, 2] - zb - .115) / .085) ** 2) * (P[:, 1] < 0)
    S_.fitted("breast", "steel", X, F, np.minimum(body, low), .044, ("gold", .003, .021, .0055), .020, relief=chest)
    ph = np.linspace(0, 2 * math.pi, 41)                                                                                                   # gorget: a standing collar of plate, open at the chin
    for k, (r0, r1, z0, z1) in enumerate(((.142, .124, -.045, .020), (.124, .136, .010, .062))):
        P = []; dip = lambda a: .030 * np.cos(a / 2) ** 8
        for r_, z_ in ((r0, z0), ((r0 + r1) / 2 + .004, (z0 + z1) / 2), (r1, z1), (r1 - .010, z1), (r0 - .010, z0)): P += [(math.sin(a) * r_, nk[1] + .006 - math.cos(a) * r_ * .94, nk[2] + z_ - dip(a) * (z_ > .0)) for a in ph[:-1]]
        F = grid(5, 40, True) + [[4 * 40 + j, 4 * 40 + (j + 1) % 40, (j + 1) % 40, j] for j in range(40)]; S_.rigid(f"gorget{k}", "steel", np.array(P), F, "spine_03", cuts=1)
        path = np.array([(math.sin(a) * r1, nk[1] + .006 - math.cos(a) * r1 * .94, nk[2] + z1 - dip(a)) for a in ph]); P, F = sweep(path, (0, 0, 1), [.007] * 41, [.007] * 41, ellipse()); S_.rigid(f"gorgetrim{k}", "gold", P, F, "spine_03")

    # ---- shield shoulder: a dome, three lames under it, a guard that stands up beside the neck ------------------------------------------------
    u = unit(el - sh); K = frame((.92, -.06, .42), (-.4, 0, 1)); at = sh + [.004, .0, .030]
    S_.shell("dome_l", "steel", [(.158, .002), (.154, .040), (.136, .088), (.098, .130), (.045, .160), (-.020, .176), (-.045, .178)], at, K, ("clavicle_l", "upperarm_l"), n=40, squash=(1.06, 1), power=2.3, t=.016, edge=("gold", .0085), warp=lambda P: P + np.column_stack([.010 * np.exp(-(P[:, 1] / .011) ** 2) * (P[:, 2] > 0), P[:, 1] * 0, .012 * np.exp(-(P[:, 1] / .011) ** 2) * (P[:, 2] > 0)]))
    P, F = lathe([(.168, .002), (.170, .020), (.160, .036), (.150, .044), (.140, .030)], n=20); S_.put("domecap", "gold", (P, F), at, K, ("clavicle_l", "upperarm_l"), cuts=1)
    Ka = frame(u, (.75, 0, .65))
    for k, (t0, r0, r1) in enumerate(((.075, .148, .158), (.125, .136, .148), (.175, .122, .136))): S_.shell(f"rere{k}", "steel", [(t0, r0), (t0 + .035, (r0 + r1) / 2 + .004), (t0 + .068, r1)], sh + u * .02, Ka, "upperarm_l", 128, 30, (1.0, 1.), 2.2, .010, tint=(.80, .82, .88), edge=("gold" if k == 2 else "steel", .006))
    a = np.linspace(-1.15, 1.15, 25); path = np.array([sh + [-.095 + .02 * math.cos(q), .135 * math.sin(q), .110 + .055 * math.cos(q)] for q in a]); wide = .052 * np.cos(a * .95) ** .6 + .004; P, F = sweep(path, (-.30, 0, 1), wide, [.009] * 25, [(-1, -.8), (-.5, -1), (.9, -.7), (1, 0), (.9, .7), (-.5, 1), (-1, .8)]); S_.rigid("guard", "steel", P, F, ("clavicle_l", "spine_03"), cuts=1)
    P, F = sweep(path + np.outer(wide, unit((-.30, 0, 1))), (-.30, 0, 1), [.0085] * 25, [.0125] * 25, ellipse()); S_.rigid("guardrim", "gold", P, F, ("clavicle_l", "spine_03"))

    # ---- axe shoulder: the bull, carved in stone, on a steel socket ----------------------------------------------------------------------------
    sr = sh * [-1, 1, 1]; ur = unit(J("lowerarm01", "R") - sr); K = frame((-.90, -.10, .46), (.4, 0, 1)); at = sr + [-.0, .0, .025]; two = ("clavicle_r", "upperarm_r")
    S_.shell("socket", "steel", [(.098, .002), (.095, .045), (.080, .090), (.050, .126), (.010, .150), (-.045, .164)], at, K, two, n=36, squash=(1.06, 1), power=2.2, t=.016, tint=(.62, .64, .70), edge=("gold", .0085))
    for k, (t0, r0, r1) in enumerate(((.060, .130, .138),)): S_.shell(f"rere_r{k}", "leather", [(t0, r0), (t0 + .020, (r0 + r1) / 2 + .003), (t0 + .040, r1)], sr + ur * .02, frame(ur, (-.75, 0, .65)), "upperarm_r", 112, 26, t=.010, edge=("gold", .005))
    X, F = bull(); X = exaggerate(X, F, np.full(len(X), .9), 10); X = X + normals(X, F) * (.0016 * noise(X * 34, 21, 3) - .0030 * step(noise(X * 13, 22, 2), .62, .80))[:, None]; H = X - [0, .02, .30]; Kb = np.array([[1, 0, 0], [0, 1, 0], [0, 0, 1.]]) @ rot("x", 0); Kb = rot("z", -44) @ rot("x", -24) @ rot("y", 8); big = 1.62; P = at + np.array([-.085, -.045, .085]) + (H * big) @ Kb.T
    horn = step(np.abs(X[:, 0]), .070, .078) * step(X[:, 2], .335, .345) * step(-X[:, 1], -.05, -.03); fore = (F, horn)
    hp, F_ = clip(np.column_stack([P, self_w := S_.on(len(P), *two), horn]), F, .5 - horn)[:2]; S_.add("bull", "granite", hp[:, :-1], F_); hp, F_, _ = clip(np.column_stack([P, self_w, horn]), F, horn - .5)
    if len(F_): S_.add("bullhorn", "gold", hp[:, :-1], F_, (1.25, 1.2, 1.1))
    sk.bull = (at + np.array([-.085, -.045, .085]), Kb, big)

    # ---- pelt round the neck and down the back ------------------------------------------------------------------------------------------------
    X, F = cloth_of(torso, zs, 9, 24); P = X[:, :3]; far = np.hypot(P[:, 0], P[:, 1] - nk[1] - .02); down = np.clip((nk[2] - .02 - P[:, 2]) / .30, 0, 2); back = step(P[:, 1], -.02, .06)
    ragged = .020 * noise(P * 6, 12, 2); field = np.where(P[:, 1] > .02, .30 - np.hypot(P[:, 0] * 1.05, (nk[2] - P[:, 2]) * .78), np.minimum(.225 - far, P[:, 2] - nk[2] + .105)) + ragged; field = np.minimum(field, np.abs(P[:, 0]) - .095 + .3 * back); field = np.minimum(field, far - .100); field = np.minimum(field, P[:, 0] + .215 + .02 * back)
    lump = lambda P, f: .024 * step(f, 0, .05) + .010 * noise(P * 9, 13, 2) * step(f, 0, .03); S_.fitted("pelt", "fur", X, F, field, .052, thick=.030, relief=lump)
    a, b, f = clip(X, F, field - .004); a = grow(a, b, .052 + lump(a[:, :3], f)); N = normals(a, b); rng = np.random.default_rng(3); pick = rng.permutation(len(a)); spots = []
    for i in pick:
        if all(np.linalg.norm(a[i, :3] - a[j, :3]) > .029 for j in spots): spots.append(i)
    sk.fur = len(spots)

    def card(path, side, width, sheet, X_w, bend=.25):
        """One strip with a strand texture on it. sheet 0 and 1 are beard, 2 and 3 are fur."""
        n = len(path); t = np.linspace(0, 1, n); wide = np.maximum(width * (.60 + .40 * np.minimum(t / .25, 1)) * (1 - .45 * t ** 1.5), .002); rows = np.stack([sweep(path, side, wide, wide * bend, [e])[0] for e in ((-1, 0), (0, 1.), (1, 0))], 1); P = rows.reshape(-1, 3); F = grid(n, 3)
        uv = np.array([((sheet + .03 + .47 * k) / 4, 1 - t[i]) for i in range(n) for k in range(3)]); W_ = np.repeat(np.atleast_2d(X_w), len(P), 0) if np.ndim(X_w) < 2 or len(X_w) == 1 else X_w; S_.add("lock", "hair", np.column_stack([P, W_]), F, None, (P, F, [uv[f] for f in F]))
    for i in spots:
        p, n_ = a[i, :3], N[i]; away = unit([p[0], p[1] - nk[1] - .02, 0]); flow = unit(away * .55 + [0, 0, -.85] + rng.normal(size=3) * .13); flow = unit(flow - n_ * (flow @ n_) * .95); L = rng.uniform(.100, .150); path = np.array([p - n_ * .006 + flow * L * t + n_ * (.026 * math.sin(math.pi * min(1, t * 1.15)) + .006) for t in np.linspace(0, 1, 4)])
        card(path, np.cross(flow, n_), rng.uniform(.030, .042), int(rng.integers(2, 4)), a[i, 3:3 + len(sk.names)])

    # ---- helm: a dome of plate, cheek guards, a raised comb ------------------------------------------------------------------------------------
    hv = h.v[h.verts("body")]; hv = hv[sk.W[h.verts("body"), c["Head"]] > .8]; tp = hv[:, 2].max(); core = hv[(hv[:, 2] > eye[2] + .02)]; mid = np.array([0, (core[:, 1].min() + core[:, 1].max()) / 2, eye[2] + .022]); A, B, C_ = np.abs(core[:, 0]).max() + .024, np.ptp(core[:, 1]) / 2 + .024, tp - mid[2] + .022
    na, nz = 73, 34; az = np.linspace(-180, 180, na); zz = np.concatenate([np.linspace(lip[2] - .050 - mid[2], 0, 17)[:-1], C_ * np.sin(np.linspace(0, 1, 18) * math.pi / 2 * .985)]); P = []; U = []
    for z_ in zz:
        for a_ in az:
            r = math.radians(a_); k = math.sqrt(max(0, 1 - (z_ / C_) ** 2)) ** .92 if z_ > 0 else 1 - .10 * (z_ / zz[0]) ** 2 * (abs(a_) < 110) + .10 * (z_ / zz[0]) ** 2 * step(abs(a_), 110, 160); sx, cy = math.sin(r), math.cos(r); q = (abs(sx) ** 2.25 + abs(cy) ** 2.25) ** (-1 / 2.25); P.append(mid + [A * k * sx * q, -B * k * cy * q, z_]); U.append((a_, z_))
    P, U = np.array(P), np.array(U); aa, uz = np.abs(U[:, 0]), U[:, 1]; X = np.column_stack([P, S_.on(len(P), "Head")]); F = grid(nz, na)
    brow = .016 - .020 * np.exp(-(aa / 16) ** 2) + .006 * step(aa, 20, 60); side = 58 - 12 * step(-uz, .015, .075) + 26 * step(-uz, .080, .125)                                             # brow line dips at the nose, cheek guards reach forward
    face_hole = np.maximum(uz - brow, (aa - side) * .0019); nape = uz - np.interp(aa, [0, 60, 95, 120, 180], [zz[0] + .0, zz[0] + .004, zz[0] + .030, -.050, -.075]); f = np.minimum(face_hole, nape)
    comb = lambda P, f_: .008 * np.exp(-((np.abs(P[:, 0]) - .045) / .006) ** 2) * (P[:, 2] > mid[2] + .035)
    S_.fitted("helm", "steel", X, F, f, .004, ("gold", .002, .015, .0045), .012, relief=comb)
    a_ = np.linspace(-8, 188, 40); path = np.array([mid + [0, -(B + .006) * math.cos(math.radians(q)), (C_ + .006) * math.sin(math.radians(q)) + .018 * (q < 0)] for q in a_[2:-3]]); n = len(path); t = np.linspace(0, 1, n); hgt = .009 + .011 * np.sin(math.pi * np.clip(t * 1.05, 0, 1)) ** .7
    ups = np.array([unit((p - mid) * [0, 1, 1]) for p in path]); P, F = sweep(path + ups * (hgt * .55)[:, None], ups, hgt, .010 + .004 * np.sin(math.pi * t), [(-1, -1.3), (-.6, -1), (.7, -.9), (1, -.35), (1, .35), (.7, .9), (-.6, 1), (-1, 1.3)]); S_.rigid("comb", "gold", P, F, "Head", cuts=1)
    nose = sk.face["nose"]; path = np.array([[0, -(B + .008) + mid[1], mid[2] + .030], [0, -(B + .012) + mid[1], mid[2] + .004], [0, min(nose[1], -(B + .010) + mid[1]) - .002, mid[2] - .026], [0, nose[1] - .012, nose[2] + .020]]); P, F = sweep(path, (1, 0, 0), [.026, .016, .0105, .0075], [.008, .008, .007, .004], [(-1, -.6), (-.7, .5), (0, 1.1), (.7, .5), (1, -.6)]); S_.rigid("nasal", "gold", P, F, "Head", cuts=1)
    for s in (-1, 1):
        K = frame((s, -.10, .02), (0, 0, 1)); at = mid + [s * (A - .002), .012, -.010]
        S_.put("temple", "gold", lathe([(.0, .001), (.0, .034), (.010, .036), (.016, .030), (.013, .024), (.013, .016), (.022, .010), (.024, .001)], n=20), at, K, "Head", cuts=1)
    for a0 in (-150, -120, -60, 60, 120, 150): r = math.radians(a0); S_.nail("rivet", mid + [A * math.sin(r) * 1.055, -B * math.cos(r) * 1.055, .026], (math.sin(r), -math.cos(r), .12), "Head", .0085)

    # ---- beard: a solid mass, then strands, gathered in a bronze ring ------------------------------------------------------------------------------
    X, F, _ = select(B1, F1, w(B1, "Head", "neck_01") > .6); X, F = subdivide(X, F); P = X[:, :3]; ax = np.abs(P[:, 0]); mouth = np.hypot(ax / .029, (P[:, 2] - lip[2] + .001) / .0095) - 1
    f = np.minimum(np.minimum(lip[2] + .013 + .55 * np.maximum(ax - .022, 0) - P[:, 2], mouth * .012), np.minimum(eye[1] + .080 - P[:, 1], P[:, 2] - chin[2] + .040)); a, b, f = clip(X, F, f); g = .003 + .016 * step(f, 0, .020) * step(lip[2] + .012 - a[:, 2], .0, .03) + .0035 * np.sin(a[:, 0] * 330 + 3 * noise(a[:, :3] * 12, 4, 2)); S_.add("beard", "hair", *rim(grow(a, b, g), b, .006))
    root = np.array([0, chin[1] + .028, chin[2] - .004]); path = np.array([root + [0, .004, .020], root + [0, -.020, -.022], root + [0, -.044, -.062], root + [0, -.062, -.100], root + [0, -.070, -.132]]); tt = np.linspace(0, 4, 17); path = np.stack([np.interp(tt, range(5), path[:, k]) for k in range(3)], 1); path[1:-1] = smooth(path, np.array([(i, j) for i in range(17) for j in (i - 1, i + 1) if 0 <= j < 17]), 5)[1:-1]; t = np.linspace(0, 1, 17)
    P, F = sweep(path, (1, 0, 0), .058 * (1 - .66 * t ** 1.1), .036 * (1 - .45 * t), ellipse(28)); P, F = subdivide(P, F); q = np.degrees(np.arctan2(P[:, 1] - np.interp(P[:, 2], path[::-1, 2], path[::-1, 1]), P[:, 0])); P = P + normals(P, F) * (.0035 * np.sin(np.radians(q) * 13 + 2 * noise(P * 8, 6, 2)))[:, None]; S_.rigid("beard2", "hair", P, F, "Head")
    tip = path[-1]; P, F = lathe([(-.013, .021), (-.012, .026), (-.004, .0275), (.0, .0245), (.004, .0275), (.012, .025), (.013, .020), (-.013, .020)], n=22); S_.put("beardring", "gold", (P, F), tip, frame(unit(path[-1] - path[-3]), (0, -1, 0)), "Head", cuts=1)
    def strand(p, flow, L, wd, lift, fall=.8, n=5):
        q = np.array(p, float); d = unit(flow); sway = rng.uniform(-.16, .16); path = [q.copy()]
        for i in range(n - 1): d = unit(d + np.array([-.9 * q[0] / .06 * .10 + sway * (-1) ** i, 0, -fall * .3])); q = q + d * L / (n - 1); path.append(q.copy())
        path = np.array(path); o = unit((path[n // 2] - (mid - [0, 0, .06])) * [1, 1, .3]); path += o * lift * np.sin(np.linspace(0, 1, n) * math.pi * .8)[:, None]; card(path, np.cross(unit(path[-1] - path[0]), o), wd, int(rng.integers(0, 2)), S_.on(1, "Head")[0], .30)
    btree = BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], F1); at_face = lambda x, z_: np.array(btree.ray_cast(Vector((x, -1, z_)), Vector((0, 1, 0)))[0] or (x, chin[1], z_))
    for z_, L, m_ in ((chin[2] - .004, .118, 7), (chin[2] + .012, .112, 9), (lip[2] - .020, .100, 9)):                                      # chin and jaw, long
        for x in np.linspace(-1, 1, m_) * (.052 if L < .115 else .042): x = x + rng.uniform(-.003, .003); p = at_face(x, z_ + abs(x) * .3); strand(p + [0, -.012, 0], (x * 3, -.55, -1), L * rng.uniform(.85, 1.1), rng.uniform(.013, .018), .010)
    for s in (-1, 1):
        for k in range(8): z_ = lip[2] + .022 - .009 * k; x = s * (.050 + .006 * math.sin(k)); p = at_face(x, z_); strand(p + [s * .008, -.004, 0], (s * .12, -.50, -1), rng.uniform(.075, .105), .014, .008)
        for k in range(5): x = s * (.004 + .0062 * k); p = at_face(x, lip[2] + .0165 - .001 * k); strand(p + [0, -.007, 0], (s * 1.0, -.42 + .1 * k, -.62 - .08 * k), rng.uniform(.060, .078), .0095, .010, 1.5)                                    # moustache
    for s in (-1, 1):                                                                                                              # a braid each side, three strands wound round each other, a bead at the end
        p0 = at_face(s * .040, lip[2] - .022) + [0, -.010, 0]; way = np.array([p0, p0 + [s * .004, -.022, -.030], p0 + [s * .004, -.044, -.075], p0 + [0, -.058, -.120], p0 + [-s * .002, -.062, -.155]]); tt = np.linspace(0, 4, 33); way = np.stack([np.interp(tt, range(5), way[:, k]) for k in range(3)], 1); way[1:-1] = smooth(way, np.array([(i, j) for i in range(33) for j in (i - 1, i + 1) if 0 <= j < 33]), 6)[1:-1]
        for k in range(3): q = np.linspace(0, 4.2 * math.pi, 33) + k * 2 * math.pi / 3; thin = 1 - .35 * np.linspace(0, 1, 33); P, F = sweep(way + np.stack([np.cos(q) * .0072 * thin, np.sin(2 * q) * .0040 * thin, 0 * q], 1), (1, 0, 0), .0082 * thin, .0070 * thin, ellipse(8)); S_.rigid("braid", "hair", P, F, "Head", 1.2)
        S_.put("bead", "gold", lathe([(-.012, .004), (-.011, .012), (0, .0145), (.011, .012), (.012, .004)], n=10), way[-1], frame((0, -.1, -1), (0, -1, 0)), "Head"); [strand(way[-1] + [x, 0, -.008], (x * 20, -.1, -1), .034, .010, .002, .2, 4) for x in (-.004, .004)]
    for x in np.linspace(-.024, .024, 5): strand(tip + [x * .5, 0, .004], (x * 12, -.1, -1), rng.uniform(.045, .06), .012, .003, .2, 4)

    # ---- arms: couter and vambrace on the shield side, bare arm with straps and a heavy bracer on the axe side ------------------------------------------------
    Kl = hand["l"][1]; K = frame((.55, .75, .05), (0, 0, 1)); S_.shell("couter", "steel", [(.082, .002), (.078, .026), (.060, .052), (.028, .074), (.004, .082)], el, K, ("upperarm_l", "lowerarm_l"), n=26, power=2.2, t=.010, edge=("gold", .006))
    for s in "lr":
        wr, K = hand[s]; e_ = J("lowerarm01", s.upper()); L = np.linalg.norm(wr - e_); b_ = f"lowerarm_{s}"; big = 1. if s == "l" else 1.10
        st = .050 if s == "l" else .085; S_.shell(f"vam_{s}", "steel", [(-L + st, .094 * big), (-L * .62, .096 * big), (-L * .32, .080 * big), (-.020, .070 * big)], wr, K, b_, n=34, squash=(1, .96), power=2.6, t=.012, edge=("gold", .0075), warp=lambda P: P + np.column_stack([0 * P[:, 0], 0 * P[:, 0], .010 * np.exp(-(P[:, 1] / .010) ** 2) * (P[:, 2] > 0)]))
        P, F = lathe(ring(-L + st, .094 * big, .0095), n=34, squash=(1, .96), power=2.6); S_.put(f"vamtop_{s}", "gold", (P, F), wr, K, b_)
        P, F = lathe([(-L * .60, .099 * big), (-L * .60, .104 * big), (-L * .42, .094 * big), (-L * .42, .089 * big)], -46, 46, 15, (1, .96), 2.6); S_.put(f"vamplate_{s}", "gold", (P, F), wr, K, b_, cuts=1)
    e_, wr = J("lowerarm01", "R"), hand["r"][0]; X, F = cloth_of(("upperarm_r", "lowerarm_r"), 0, 9, 3, 2); X, F, _ = select(X, F, X[:, 0] < 0); t = (X[:, :3] - sr) @ ur; Lr = np.linalg.norm(e_ - sr)
    for k, (a0, wd, tilt) in enumerate(((Lr - .100, .017, .18), (Lr - .060, .012, -.12))): f = wd - np.abs(t - a0 - tilt * ((X[:, :3] - sr) @ (0, 1, 0))); S_.fitted(f"strap{k}", "leather", X, F, f, .006, thick=.008)

    # ---- fists: fingers of plate closed round a bar ------------------------------------------------------------------------------------------------------
    BAR = np.array([.125, 0, -.030])
    for s in "lr":
        wr, K = hand[s]; b_ = f"hand_{s}"; sgn = 1; pt = lambda n_, p_, shape, tint=None, cuts=0: S_.put(f"{n_}_{s}", p_, shape, wr, K, b_, tint, cuts)
        pt("palm", "leather", block((.115, .118, .070), (.055, 0, -.006), (1, .9), .35, cuts=2)); pt("back", "steel", block((.112, .128, .034), (.066, 0, .038), (.96, .8), .30, rot("y", 4), cuts=2)); pt("back2", "gold", block((.060, .070, .014), (.062, 0, .058), (.7, .8), .3, rot("y", 4), 2))
        pt("wrist", "steel", lathe([(-.028, .060), (-.028, .072), (-.004, .066), (.014, .064), (.014, .056)], n=26, squash=(1, .84), power=2.4), None, 1)
        for i in range(4):
            y_ = -.0465 + i * .031; g_ = (.94, 1.03, 1.05, 1.)[i]; ang = np.radians(np.linspace(118, -165, 22)); r = .044 * g_; path = np.array([BAR + [r * math.cos(q), y_, r * math.sin(q)] for q in ang]); seg = np.linspace(0, 3, 22); knob = 1 + .16 * np.abs(np.cos(seg * math.pi)) ** 6
            P, F = sweep(path, (0, 1, 0), .0152 * knob, .0140 * knob, ellipse(10)); pt(f"finger{i}", "steel", (P, F), (.86, .88, .94), 1); pt(f"knuckle{i}", "gold", block((.030, .027, .022), (.112, y_, .032), (.7, .6), .35, rot("y", 24), 2))
        q = np.radians(np.linspace(-150, 40, 14)); path = np.array([BAR + [.047 * math.cos(z_) - .004, .058 - .012 * (i / 13), .047 * math.sin(z_)] for i, z_ in enumerate(q)]); P, F = sweep(path, (0, 1, 0), [.0185] * 14, [.0165] * 14, ellipse(10)); pt("thumb", "steel", (P, F), (.86, .88, .94), 1)

    # ---- belt, tassets on the skirt bones, blue tabard on the sash bones --------------------------------------------------------------------------------------
    hips = ("pelvis", "spine_01", "spine_02", "thigh_l", "thigh_r"); X, F = cloth_of(hips, zs - .24, zs + .12, 26); z = X[:, 2] - zs; S_.fitted("belt", "leather", X, F, .046 - np.abs(z + .048), .050, ("leather", .002, .012, .004), .02, (1.1, 1.05, 1.))
    ctree = BVHTree.FromPolygons([Vector(p) for p in X[:, :3]], F)
    def at_waist(deg, z_, out_=0.):
        r = math.radians(deg); d = np.array([math.sin(r), -math.cos(r), 0]); hit = ctree.ray_cast(Vector(d * .7 + [0, 0, z_]), Vector(-d))[0]; return (np.array(hit) if hit else d * .20 + [0, 0, z_]) + d * out_, d
    for deg in (-150, -122, -94, -66, -38, 38, 66, 94, 122, 150): p, d = at_waist(deg, zs - .048, .054); S_.nail("stud", p, d, "pelvis", .017)
    p, d = at_waist(0, zs - .050, .058); K = frame(d, (0, 0, 1)); octo = lambda pr, n=8: (lambda P, F: (P @ rot("x", 22.5).T, F))(*lathe(pr, n=n))
    S_.put("buckle", "gold", octo([(-.012, .001), (-.012, .086), (.008, .090), (.018, .080), (.016, .066), (.008, .060), (.008, .001)]), p, K, "pelvis", cuts=2); S_.put("buckle2", "granite", octo([(.006, .001), (.006, .057), (.020, .050), (.023, .001)]), p, K, "pelvis", cuts=2)
    for x_ in (-.022, 0, .022): S_.put("rune", "ember", block((.008, .0085, .060 if x_ == 0 else .040), (.022, x_, 0), edge=.3), p, K, "pelvis")
    def tasset(name, a0, a1, z0, z1, off, bone, flare=.0, point=0., paint="steel", trim="gold", n=9, m=13, tint=None):
        """A curved plate hanging from the belt between two angles."""
        X = []; U = []
        for i in range(n):
            t = i / (n - 1)
            for j in range(m):
                x_ = 2 * j / (m - 1) - 1; deg = (a0 + a1) / 2 + x_ * (a1 - a0) / 2 * (1 + .06 * t); d = np.array([math.sin(math.radians(deg)), -math.cos(math.radians(deg)), 0]); q0 = at_waist(deg, zs - .075, off)[0]; z_ = z0 + (z1 - z0) * t; q = np.array([q0[0], q0[1], z_ - point * t * (1 - abs(x_) ** 1.5)]) + d * (flare * t + .010 * math.sin(math.pi * t) + .012 * math.exp(-(x_ / .10) ** 2) * (paint == "steel")); X.append(q); U.append((1 - abs(x_), 1 - t))
        X, U = np.array(X), np.array(U); F = grid(n, m); N = normals(X, F); F = F if (N * (X - [0, 0, X[:, 2].mean()])).sum() > 0 else [q[::-1] for q in F]; X = np.column_stack([X, S_.on(len(X), bone), U]); X, F = subdivide(X, F, 2); U = X[:, -2:]; X = X[:, :-2]; edge = np.minimum(U[:, 0] * .10, U[:, 1] * abs(z1 - z0)); a, b = rim(X, F, .012); S_.add(name, paint, a, b, tint)
        if trim: a, b, _ = clip(X, F, np.minimum(edge - .001, .013 - edge)); S_.add(name + "_trim", trim, *rim(grow(a, b, .0042), b, .008))
    for s, q in (("l", 1), ("r", -1)):
        lo, hi = lambda a, b: (a, b) if q > 0 else (-b, -a), None
        tasset(f"tas_f2{s}", *lo(19, 60), zs - .200, zs - .390, .058, f"skirt_f{s}2", .030, .040); tasset(f"tas_f1{s}", *lo(17, 60), zs - .070, zs - .235, .064, f"skirt_f{s}1", .024, .030, trim="steel", tint=(.80, .82, .88))
        tasset(f"tas_s2{s}", *lo(66, 114), zs - .180, zs - .330, .056, f"skirt_s{s}2", .034, .030); tasset(f"tas_s1{s}", *lo(64, 116), zs - .070, zs - .215, .062, f"skirt_s{s}1", .028, .020, trim="steel", tint=(.80, .82, .88))
    tasset("hide", 126, 234, zs - .075, zs - .330, .046, "skirt_b1", .050, .0, "leather", None, tint=.62)
    def tabard(name, deg, w0, w1, z0, L, off, chain, seed, n=22, m=17):
        """A heavy cloth with a bronze band near its hem, on three bones."""
        rr = np.random.default_rng(seed); f1, f2 = rr.uniform(0, 6, 2); q0, d = at_waist(deg, z0, off); side = np.cross((0, 0, 1), d); P = []; E = []
        for i in range(n):
            t = i / (n - 1)
            for j in range(m): x_ = 2 * j / (m - 1) - 1; wd = w0 + (w1 - w0) * t; P.append(q0 + side * x_ * wd + d * (.050 * math.sin(t * 2.2) + .016 * t * math.sin(3.4 * x_ + f1 + t) + .008 * math.sin(8 * x_ + f2) * (.3 + t) - .030 * x_ * x_) - np.array([0, 0, 1]) * (L * t + .055 * t * (1 - abs(x_)))); E.append((x_ * wd, t * L, (1 - abs(x_)) * wd))
        P, E = np.array(P), np.array(E); zc = [sk.head[b][2] for b in chain]; f = np.interp(P[:, 2], zc[::-1], [2, 1, 0]); lo = np.floor(f).astype(int).clip(0, 1); W_ = np.zeros((len(P), len(sk.names)))
        for q in range(len(P)): W_[q, c[chain[lo[q]]]] += 1 - (f[q] - lo[q]); W_[q, c[chain[lo[q] + 1]]] += f[q] - lo[q]
        F = grid(n, m); N = normals(P, F); F = F if (N @ d).sum() > 0 else [q[::-1] for q in F]; X, F = subdivide(np.column_stack([P, W_, E]), F, 1); E = X[:, -3:]; X = X[:, :-3]; S_.add(name, "crimson", *rim(X, F, .010))
        def badge(n_, field): a, b, _ = clip(X, F, field); S_.add(n_, "gold", *rim(grow(a, b, .0035), b, .006))
        badge(name + "band", np.minimum(E[:, 1] - L * .86, L * .90 - E[:, 1])); badge(name + "side", np.minimum(E[:, 2] - .004, .011 - E[:, 2]))
        y0 = L * .52; k = w1 / .14                                                                                                     # his mark: a gate of three bars under an arch
        for i, x_ in enumerate((-1, 0, 1)): badge(f"{name}bar{i}", np.minimum(.0085 * k - np.abs(E[:, 0] - x_ * .033 * k), np.minimum(E[:, 1] - y0 + (.040 if x_ == 0 else .018) * k, y0 + .055 * k - E[:, 1])))
        r = np.hypot(E[:, 0], E[:, 1] - y0 + .005); badge(name + "arch", np.minimum(.007 * k - np.abs(r - .070 * k), y0 + .012 - E[:, 1]))
    tabard("tail_front", 0, .070, .084, zs - .100, .47, .052, ["sash_a1", "sash_a2", "sash_a3"], 2); tabard("tail_back", 180, .150, .185, zs - .085, .62, .050, ["sash_b1", "sash_b2", "sash_b3"], 6)

    # ---- legs: dark trousers, plate on thigh, knee and shin, boots of plate --------------------------------------------------------------------------------------
    kn, an = J("lowerleg01"), J("foot"); X, F = cloth_of(("thigh_l", "thigh_r", "calf_l", "calf_r", "pelvis", "spine_01"), an[2] + .03, zs + .02, 8); S_.fitted("trousers", "gi", X, F, X[:, 2] * 0 + 1, .010, thick=.010, tint=(.62, .60, .62), relief=lambda P, f: .008 * np.exp(-((P[:, 2] - kn[2]) / .12) ** 2) * (1 - np.abs(np.sin(46 * P[:, 2] + 9 * np.abs(P[:, 0]))) ** .7))
    for s, S in (("l", "L"), ("r", "R")):
        q = 1 if s == "l" else -1; hp, k_, a_ = J("upperleg01", S), J("lowerleg01", S), J("foot", S); X, F = cloth_of((f"thigh_{s}", f"calf_{s}", f"foot_{s}"), an[2] - .01, hp[2] - .02, 18); P = X[:, :3]; ax_ = k_ + (P[:, 2:3] - k_[2]) * np.where(P[:, 2:3] > k_[2], (hp - k_) / (hp - k_)[2], (a_ - k_) / (a_ - k_)[2]); v = P - ax_; ang = np.degrees(np.arctan2(v[:, 0] * q, -v[:, 1])) - 14; ridge_ = lambda P, f: .012 * np.exp(-(f * 0 + (np.degrees(np.arctan2((P[:, 0] - np.interp(P[:, 2], [a_[2], k_[2], hp[2]], [a_[0], k_[0], hp[0]])) * q, -(P[:, 1] - np.interp(P[:, 2], [a_[2], k_[2], hp[2]], [a_[1], k_[1], hp[1]])))) - 8) / 9) ** 2)
        S_.fitted(f"cuisse_{s}", "steel", X, F, np.minimum(np.minimum(P[:, 2] - k_[2] - .035, k_[2] + .30 - P[:, 2]), (88 - np.abs(ang)) * .0016), .024, ("gold", .002, .014, .004), .014, (.86, .88, .94), ridge_)
        S_.fitted(f"greave_{s}", "steel", X, F, np.minimum(k_[2] - .045 - P[:, 2], P[:, 2] - an[2] - .005), lambda P: .024 + .016 * step(P[:, 2], an[2] + .16, an[2] + .02), ("gold", .002, .016, .005), .014, (.80, .82, .88), ridge_)
        K = frame((.16 * q, -1, .06), (0, 0, 1)); at = k_ + [0, .012, .0]; S_.shell(f"poleyn_{s}", "steel", [(.135, .002), (.128, .030), (.108, .060), (.074, .084), (.030, .096)], at, K, (f"thigh_{s}", f"calf_{s}"), n=26, power=2.5, t=.012, edge=("gold", .007)); P, F = block((.050, .040, .070), (.128, 0, 0), (.3, .3), .25, cuts=2); S_.put(f"kneespike_{s}", "gold", (P, F), at, K, (f"thigh_{s}", f"calf_{s}"))
        qf = B1[(w(B1, f"foot_{s}", f"ball_{s}") > .30) & (B1[:, 2] < .15)][:, :3]; bl = J("toe2-1", S); x = unit((bl - a_) * [1, 1, 0]); y = np.array([-x[1], x[0], 0]); u, v_ = (qf - a_) @ x, (qf - a_) @ y; U = np.linspace(u.min(), u.max(), 17); rows = []
        for uu in U: i = np.abs(u - uu) < .022; rows.append((uu, (v_[i].max() + v_[i].min()) / 2, np.ptp(v_[i]) / 2, min(qf[i, 2].max(), .135)))
        rows = np.array(rows); rows[:, 1:] = smooth(rows[:, 1:], np.array([(i, j) for i in range(17) for j in (i - 1, i + 1) if 0 <= j < 17]), 2); e = np.sqrt(np.clip(1 - ((np.arange(17) - 8) / 8.4) ** 8, .02, 1)); m = 24; P = []
        for (uu, mid_, hw, ht), k in zip(rows, e):
            for a in np.linspace(0, 2 * math.pi, m, endpoint=False): ca, sa = math.cos(a), math.sin(a); P.append(a_ * [1, 1, 0] + x * (uu * 1.10 + .006) + y * (mid_ + (hw * .92 + .022) * k * np.sign(ca) * abs(ca) ** .7) + np.array([0, 0, (.026 + (ht + .008) * k * max(0, sa) ** .7) if sa >= 0 else .026 - .026 * min(1, -sa * 3)]))
        P = np.array(P); F = grid(17, m, True) + [list(range(m))[::-1], list(range(16 * m, 17 * m))]; P, F = outward(P, F); P, F = subdivide(P, F, 2); t_ = (P - a_) @ x; L = u.max(); sole = 1 - step(P[:, 2], .026, .031); lam = ((t_ - .02) / .040) % 1; plate = step(t_, .015, .02) * (1 - step(t_, L * .82, L * .83)); cap = step(t_, L * .82, L * .84); g = sole * .008 + (1 - sole) * (plate * .010 * (1 - lam) + cap * .010); P = P + normals(P, F) * g[:, None]; P[:, 2] = np.maximum(P[:, 2], 0)
        W_ = np.zeros((len(P), len(sk.names))); k = step(t_, (bl - a_) @ x - .02, (bl - a_) @ x + .02); W_[:, c[f"foot_{s}"]] = 1 - k; W_[:, c[f"ball_{s}"]] = k; S_.add(f"shoe_{s}", "steel", np.column_stack([P, W_]), F, np.ones((len(P), 3)) * (.70 - .45 * sole)[:, None])

    shield(S_, *hand["l"]); axe(S_, *hand["r"], BAR); sk.head = {k: v * SIZE for k, v in sk.head.items()}; sk.fist = {k: v * SIZE for k, v in sk.fist.items()}; big_ = np.ones(3 + len(sk.names)); big_[:3] = SIZE
    return sk, [(n, p, X * big_, F, T, low and (low[0] * SIZE, *low[1:])) for n, p, X, F, T, low in S_.parts]


def shield(S_, wr, K):
    """A gate he carries: square, taller than wide, slightly bent, corners cut. Own frame: x along the forearm, y up, z out."""
    at = wr + K @ [-.075, 0, .115]; Kn = K; W2, T, D = .37, .56, .60; bend = lambda P: np.column_stack([P[:, 0], P[:, 1], P[:, 2] - .62 * P[:, 0] ** 2 - .05 * P[:, 1] ** 2]); pt = lambda n, p, P, F, tint=None, cuts=0, low=None: S_.put("shield_" + n, p, (bend(P), F), at, Kn, "shield", tint, cuts)
    n, m = 113, 171; X, Y = np.meshgrid(np.linspace(-.42, .42, n), np.linspace(-.66, .62, m)); G = np.column_stack([X.ravel(), Y.ravel(), np.zeros(n * m)]); F = grid(m, n); x, y = np.abs(G[:, 0]), G[:, 1]
    top_ = T - y + .10 * x * 0 - .030 * (x / W2) ** 2 + .035 * np.exp(-(x / .09) ** 2); f = np.minimum(np.minimum(W2 - .06 * np.clip(-y / D, 0, 1) - x, top_), D - .28 * x + y); f = np.minimum(f, (W2 + T - .115 - x - y) * .7071); f = np.minimum(f, (W2 + D - .17 - x + y) * .7071)
    def slab(name, paint, f_, z, thick, tint=None, relief=None):
        A, B, q = clip(G, F, f_); A = A + np.outer(np.full(len(A), z) + (0 if relief is None else relief(A, q)), (0, 0, 1)); up = normals(A, B)[:, 2].mean() > 0; B = B if up else [i[::-1] for i in B]; k = len(A); n_, a_, _, _, nx = _corners(B); have = set(zip(a_.tolist(), a_[nx].tolist())); ed = [(i, j) for i, j in have if (j, i) not in have]
        P = np.concatenate([A, A - [0, 0, thick]]); pt(name, paint, P, B + [[i + k for i in q[::-1]] for q in B] + [[j, i, i + k, j + k] for i, j in ed], tint)
    r = np.hypot(G[:, 0], G[:, 1] - .02); plank = lambda A, q: -.0035 * np.exp(-(((A[:, 0] + .0463) % .0925 - .0463) / .004) ** 2)
    def wall(A, q):
        """The blue is beaten into courses of stone, because he is a wall."""
        row = (A[:, 1] + 1) / .118; i = np.floor(row); a = np.minimum(row - i, 1 - row + i) * .118; col = (A[:, 0] + 1 + .5 * (i % 2) * .165) / .165; b = np.minimum(col % 1, 1 - col % 1) * .165; gap = np.minimum(a, b); return .0065 * step(gap, .001, .011) + .0022 * noise(np.column_stack([A[:, :2] * 9, i]), 4, 2)
    slab("wood", "leather", f - .010, -.004, .014, (.75, .62, .5), plank); slab("field", "crimson", np.minimum(f - .050, r - .125), .008, .008, relief=wall)
    slab("rim", "steel", np.minimum(f, .058 - f), .022, .026, relief=lambda A, q: .007 * np.sin(np.clip(q / .029, 0, 1) * math.pi / 2)); loop = [(-W2 + .062, .30), (-W2 + .062, T - .125), (-W2 + .100, T - .078), (-.10, T - .050), (0, T - .024), (.10, T - .050), (W2 - .100, T - .078), (W2 - .062, T - .125), (W2 - .062, .30), (W2 - .064, 0), (W2 - .092, -.32), (W2 - .118, -D + .145), (W2 - .165, -D + .100), (0, -D + .055), (-W2 + .165, -D + .100), (-W2 + .118, -D + .145), (-W2 + .092, -.32), (-W2 + .064, 0), (-W2 + .062, .30), (-W2 + .062, T - .125)]
    P, F_ = sweep(np.array([(*q, .026) for q in loop]), (0, 0, 1), [.010] * 20, [.0075] * 20, ellipse(6)); pt("bead", "gold", P, F_)
    slab("post", "steel", np.minimum(np.minimum(.040 - x, f - .030), r - .120), .024, .020, (.88, .90, .96), lambda A, q: .010 * np.exp(-(A[:, 0] / .012) ** 2)); bar = np.abs(G[:, 1] - .02); slab("bar", "steel", np.minimum(np.minimum(.036 - bar, f - .030), r - .120), .022, .018, (.88, .90, .96), lambda A, q: .010 * np.exp(-((A[:, 1] - .02) / .012) ** 2))
    Kz = np.array([[0, 1, 0], [0, 0, 1], [1, 0, 0.]]).T; Kz = np.stack([[0, 0, 1], [1, 0, 0], [0, 1, 0]], 1).astype(float); o = np.array([0, .02, 0]); spin = rot("x", 22.5)
    def boss(name, paint, prof, n_=8, tint=None, cuts=2): P, F_ = lathe(prof, n=n_); P = (P @ spin.T if n_ == 8 else P) @ Kz.T + o; pt(name, paint, P, F_, tint, cuts)
    boss("ring", "gold", [(.0, .100), (.0, .148), (.030, .150), (.044, .138), (.044, .126), (.030, .112), (.0, .100)]); boss("stone", "granite", [(.0, .001), (.0, .118), (.040, .116), (.066, .092), (.074, .050), (.076, .001)], tint=(1.05, 1.03, 1.))
    for i, (x_, L) in enumerate(((-.033, .062), (0, .078), (.033, .062))): P, F_ = block((.0125, L, .012), (x_, .008 - (.008 if i == 1 else 0), .0755 - 2.2 * x_ * x_), edge=.3, cuts=1); pt(f"rune{i}", "ember", P, F_)
    a = np.linspace(-1.25, 1.25, 15); path = np.array([[math.sin(q) * .064, .012 + math.cos(q) * .064, .0705] for q in a]); P, F_ = sweep(path, (0, 0, 1), [.010] * 15, [.0055] * 15, ellipse(6)); pt("runearch", "ember", P, F_)
    for sx in (-1, 1):
        for cy in (T - .075, .02, -D + .135):
            sx_ = sx * (W2 - (.055 if cy > .1 else .030 if cy > 0 else .085)); P, F_ = block((.105 if cy != .02 else .085, .125 if cy != .02 else .150, .040), (sx_, cy, .022), (1, 1), .30, cuts=2); P[:, 2] += .012 * np.exp(-((P[:, 0] - sx_) / .03) ** 2 - ((P[:, 1] - cy) / .04) ** 2); pt("cap", "steel", P, F_, (.70, .72, .78))
            for k in (-1, 1): S_.nail("shield_nail", at + Kn @ bend(np.array([[sx_, cy + k * .040, .043]]))[0], Kn[:, 2] - Kn[:, 0] * sx * .3, "shield", .013)
    for y_ in (.30, -.30): S_.nail("shield_nail", at + Kn @ bend(np.array([[0, y_, .036]]))[0], Kn[:, 2], "shield", .018)
    for x_ in (-.085, .075): P, F_ = sweep(np.array([[x_, .10 * math.sin(q), -.018 - .105 * abs(math.cos(q)) ** .6] for q in np.linspace(-1.5, 1.5, 13)]), (1, 0, 0), [.020] * 13, [.005] * 13, [(-1, -1), (1, -1), (1, 1), (-1, 1)]); pt("strap", "leather", P, F_, None, 1)
    P, F_ = lathe([(-.075, .001), (-.075, .015), (.075, .015), (.075, .001)], n=10); P = np.column_stack([P[:, 1], P[:, 0], P[:, 2]]); wr_ = K.T @ (wr + K @ [.125, 0, -.030] - at); P = P + wr_; P[:, 2] += .62 * P[:, 0] ** 2; pt("grip", "leather", P, F_[::-1])


def axe(S_, wr, K, bar):
    """A broad axe with a stone in its heart. Own frame: x where the edge looks, y up the haft, z to the side."""
    at = wr + K @ bar; pt = lambda n, p, shape, tint=None, cuts=0: S_.put("axe_" + n, p, shape, at, K, "axe", tint, cuts); up = np.array([[0, 0, 1], [1, 0, 0], [0, 1, 0.]]).T; up = np.stack([[0, 1, 0], [0, 0, 1], [1, 0, 0]], 1).astype(float); turn = lambda prof, n=16: (lambda P, F: (P @ up.T, F))(*lathe(prof, n=n))
    pt("haft", "leather", turn([(-.34, .001), (-.34, .016), (-.10, .0165), (.30, .017), (.66, .018), (.66, .001)]), (.8, .7, .6)); y = np.linspace(-.24, .16, 90); path = np.column_stack([.0175 * np.cos(y * 150), y, .0175 * np.sin(y * 150)]); P, F = sweep(path, (0, 1, 0), [.0085] * 90, [.004] * 90, ellipse(6)); pt("wrap", "leather", (P, F), (1.5, 1.35, 1.2))
    pt("pommel", "steel", turn([(-.40, .001), (-.395, .016), (-.375, .030), (-.350, .030), (-.335, .020), (-.325, .019)]), None, 1)
    for y_ in (-.25, .19, .36, .64): pt("ring", "gold", turn([(y_ - .014, .017), (y_ - .012, .025), (y_ + .012, .025), (y_ + .014, .017)]), None, 1)
    yc = .50
    def blade(nu, nv):
        """Both faces of the blade, joined at the rim: points, faces, straight unwrap, and how near the edge each point is."""
        P = []; near = []
        for sgn in (1, -1):
            for i in range(nu):
                u = 2 * i / (nu - 1) - 1; root = np.array([.022, yc + u * .062]); a = u * 1.02; e = np.array([.055 + .205 * math.cos(a) ** .55, yc - .025 + .255 * math.sin(a) - .050 * max(0, -u) ** 2])
                for j in range(nv): v = 1 - (1 - j / (nv - 1)) ** 1.25; q = root + (e - root) * v; pinch = -.040 * math.sin(math.pi * v) * u * (1 - .25 * v); th = .026 * (1 - v) ** 1.6 + .012 * min(1, (1 - v) / .24) + .0012 - .003 * (abs(v - .55) < .06) * (abs(u) < .8); P.append((q[0], q[1] + pinch, sgn * th)); near.append(v)
        k = nu * nv; f = grid(nu, nv); F = f + [[i + k for i in q[::-1]] for q in f]; bd = [i * nv for i in range(nu)] + [(nu - 1) * nv + j for j in range(1, nv)] + [i * nv + nv - 1 for i in range(nu - 2, -1, -1)] + [j for j in range(nv - 2, 0, -1)]; F += [[bd[(i + 1) % len(bd)], bd[i], bd[i] + k, bd[(i + 1) % len(bd)] + k] for i in range(len(bd))]
        P = np.array(P); P, F = outward(P, F); U = [np.array([(P[i][0] + (.35 if min(q) >= k else 0), P[i][1]) for i in q]) for q in F]; return P, F, U, np.array(near)
    P, F, _, near = blade(61, 33); lp, lf, lu, _ = blade(15, 6); S_.add("axe_blade", "steel", np.column_stack([at + P @ K.T, S_.on(len(P), "axe")]), F, np.where(near > .76, 1.35, .62)[:, None] * np.ones((1, 3)), (at + lp @ K.T, lf, lu))
    pt("head", "steel", block((.105, .150, .074), (-.004, yc, 0), (.9, .9), .28, cuts=2), (.62, .64, .70)); P, F = block((.110, .092, .066), (-.095, yc, 0), (.95, .9), .22, cuts=2); pt("poll", "steel", (P, F), (.85, .87, .92)); pt("pollband", "gold", block((.022, .104, .078), (-.060, yc, 0), (1, 1), .25, cuts=2)); pt("pollface", "gold", block((.020, .102, .076), (-.146, yc, 0), (1, 1), .3, cuts=2))
    for s in (1, -1): Kz = np.stack([[0, 0, s], [1, 0, 0], [0, s, 0]], 1).astype(float); P, F = lathe([(.030, .001), (.030, .036), (.046, .035), (.050, .027), (.050, .001)], n=20); pt("socket", "gold", (P @ Kz.T + [.004, yc, 0], F), None, 1); P, F = lathe([(.046, .001), (.046, .025), (.058, .016), (.061, .001)], n=8); pt("stone", "ember", (P @ Kz.T + [.004, yc, 0], F))
    P, F = lathe([(.65, .020), (.67, .024), (.70, .018), (.80, .001)], n=8); pt("tip", "steel", (P @ up.T, F), None, 1)


def paint_skin(P, C, sk): return face.paint(P / SIZE, C, sk.face)

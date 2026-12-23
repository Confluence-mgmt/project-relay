"""Braum, from SPEC 14 and 36: broad and low, a square shield, a stone shoulder. A wall that walks.
One idea carries him: his shield side is all plate (Vanguard), his axe side is a bare arm under a block of carved stone (Warrior).
The eye goes to his head: bright helm, wide bronze crest, blazing beard. What lies round it is dark fur and dark plate.
build() returns (skeleton, parts) as heroes/jinwoo.py does. Part names follow docs/characters/HOW.md.
Metres, z up, he faces -y, his left is +x. In his own hand frames: x to the knuckles, y to the thumb, z out of the back of the hand."""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from braum import face, look                                                              # look: his colours
from braum.smithy import *
from factory.human import Human, exaggerate
from factory.skeleton import Skeleton

M = "macrodetails/"
BODY = {M + "caucasian-male-young": .66, M + "caucasian-male-old": .34, M + "universal-male-young-maxmuscle-averageweight": .60, M + "universal-male-young-maxmuscle-maxweight": .40,
        M + "proportions/male-young-maxmuscle-averageweight-idealproportions": .5, M + "height/male-young-maxmuscle-averageweight-maxheight": .30,
        "torso/torso-vshape-incr": .5, "torso/torso-muscle-pectoral-incr": .8, "torso/torso-muscle-dorsi-incr": .8, "torso/torso-scale-depth-incr": .8, "torso/torso-scale-horiz-incr": .6,
        "measure/measure-shoulder-dist-incr": 1.2, "armslegs/l-upperarm-shoulder-muscle-incr": 1.1, "armslegs/l-upperarm-muscle-incr": 1.6, "armslegs/l-lowerarm-muscle-incr": 1.5,
        "armslegs/l-upperleg-muscle-incr": .8, "armslegs/l-lowerleg-muscle-incr": .3, "armslegs/l-foot-scale-incr": .5, "armslegs/upperlegs-height-decr": .9, "armslegs/lowerlegs-height-decr": .7,
        "neck/neck-scale-horiz-incr": 1.6, "neck/neck-scale-depth-incr": 1.2, "chin/chin-width-incr": .6, "chin/chin-bones-incr": .7, "chin/chin-prominent-incr": .3, "head/head-square": .4,
        "cheek/l-cheek-bones-incr": .6, "nose/nose-volume-incr": .45, "nose/nose-width1-incr": .35, "nose/nose-width2-incr": .5, "nose/nose-hump-incr": .4, "eyebrows/eyebrows-angle-down": .5,
        "eyebrows/eyebrows-trans-down": .2, "eyes/l-eye-scale-incr": 1.45, "nose/nose-scale-horiz-incr": .35, "nose/nose-scale-vert-incr": .15, "nose/nose-scale-depth-incr": .25, "eyes/l-eye-height2-incr": .35, "eyes/l-eye-bag-incr": .3}
HEAD = 1.30; HS = HEAD / 1.10                                                               # the head is a good sixth bigger than nature: from the game camera it has to win
FIST = 1.22; BOOT = 1.20; SIZE = 1.06                                                       # hands and feet bigger too, and last the whole man
BAR = np.array([.125, 0, -.030]) * FIST                                                     # what the fists close round, in the hand's own frame


def build():
    h = Human(BODY); base, F0, UV0, ids = h.part("body"); top = base[:, 2].max(); h.v[ids] = exaggerate(base, F0, np.where(base[:, 2] > top - .30, .10, .85)); face.sculpt(h)
    J = lambda k, s="L": h.joint(f"{k}.{s}____head"); neck = h.joint("neck03____head"); zs = h.joint("spine04____head")[2] - .01; hand = {}
    for s, S in (("l", "L"), ("r", "R")):
        wr, x = J("wrist", S), unit(J("wrist", S) - J("lowerarm01", S)); y = J("finger2-1", S) - J("finger5-1", S); y = unit(y - x * (x @ y)); z = np.cross(x, y); z = z if z[2] > 0 else -z; hand[s] = (wr, np.stack([x, y, z], 1))
    chains = [("sash_a1", "pelvis", (0, -.24, zs - .07)), ("sash_a2", "sash_a1", (0, -.255, zs - .24)), ("sash_a3", "sash_a2", (0, -.26, zs - .41)), ("sash_b1", "pelvis", (0, .20, zs - .05)), ("sash_b2", "sash_b1", (0, .235, zs - .27)), ("sash_b3", "sash_b2", (0, .25, zs - .49))]
    for k, (a, b) in {"fl": (17, 60), "fr": (-60, -17), "sl": (62, 118), "sr": (-118, -62), "b": (122, 238)}.items(): r = math.radians((a + b) / 2); chains += [(f"skirt_{k}{i}", "pelvis" if i == 1 else f"skirt_{k}1", (.21 * math.sin(r), -.20 * math.cos(r), zs - .07 - .19 * (i - 1))) for i in (1, 2)]
    chains += [("shield", "hand_l", hand["l"][0] + hand["l"][1] @ [-.06, 0, .12]), ("axe", "hand_r", hand["r"][0] + hand["r"][1] @ BAR)]
    sk = Skeleton(h, chains); c = sk.col; wh = sk.W[:, c["Head"]]; h.v = neck + (h.v - neck) * (1 + (HEAD - 1) * wh[:, None]); sk.head["Head"] = h.joint("head____head"); sk.fist = {s: hand[s][0] + hand[s][1] @ [.20, 0, 0] for s in "lr"}
    for g in h.groups:
        if "eye" in g and "joint" not in g: i = h.verts(g); h.v[i] = neck + (h.v[i] - neck) * HEAD if wh[i].max() < .5 else h.v[i]; sk.W[i] = sk.rigid(len(i), "Head")
    sk.hand = {s: hand[s][1] for s in "lr"}; sk.face = face.marks(h); sk.neck = neck; B0 = np.column_stack([h.v[ids], sk.W[ids]]); B1, F1 = subdivide(B0, F0); S = Smithy(h, sk)
    b = Body(h, sk, S, J, hand, zs, neck, B0, F0, UV0, B1, F1); skin(b); cuirass(b); shoulders(b); mantle(b); helm(b); beard(b); arms(b); waist(b); legs(b); shield(S, *hand["l"]); axe(S, *hand["r"])
    sk.head = {k: v * SIZE for k, v in sk.head.items()}; sk.fist = {k: v * SIZE for k, v in sk.fist.items()}; big = np.ones(3 + len(sk.names)); big[:3] = SIZE
    return sk, [(n, p, X * big, F, T, low and (low[0] * SIZE, *low[1:])) for n, p, X, F, T, low in S.parts]


class Body:
    """The man under the armour, and where things are on him."""
    def __init__(self, h, sk, S, J, hand, zs, neck, B0, F0, UV0, B1, F1):
        self.h, self.sk, self.S, self.J, self.hand, self.zs, self.B0, self.F0, self.UV0, self.B1, self.F1 = h, sk, S, J, hand, zs, B0, F0, UV0, B1, F1; self.sh, self.nk = J("upperarm01"), h.joint("neck01____head"); self.__dict__.update({k: sk.face[k] for k in ("eye", "lip", "chin", "nose")}); self.tree = BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], F1)
    def w(self, X, *bones): return sum(X[:, 3 + self.sk.col[n]] for n in bones)
    def cloth(self, bones, lo, hi, soft, cuts=1):
        """A piece of the body's surface, melted, to hang plates and cloth on."""
        X, F, _ = select(self.B1, self.F1, (self.w(self.B1, *bones) > .5) & (self.B1[:, 2] > lo) & (self.B1[:, 2] < hi)); X, F = subdivide(X, F, cuts); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), soft); return X, F
    def at_face(self, x, z): return np.array(self.tree.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0] or (x, self.chin[1], z))

TORSO = ("pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "upperarm_l", "upperarm_r")


def skin(b):
    """Head, neck and the bare axe arm, and the eyes."""
    B1, F1, S, sk = b.B1, b.F1, b.S, b.sk; arm = b.w(B1, "upperarm_r", "lowerarm_r"); show = (b.w(B1, "Head", "neck_01") > .45) | ((arm > .45) & (B1[:, 0] < 0)); X, F, _ = select(B1, F1, show); P = X[:, :3]; T = np.ones((len(X), 3))
    d = ((P - smooth(P, neighbours(len(P), F), 26)) * normals(X, F)).sum(1) / .005; d = np.clip(d, -1, 1) * (1 - np.clip(b.w(X, "Head"), 0, 1)); T *= 1 + (np.clip(-d, 0, 1) * .85)[:, None] * (np.array([.55, .38, .34]) - 1); T *= 1 + (np.clip(d, 0, 1) * .7)[:, None] * (np.array([1.25, 1.18, 1.10]) - 1)
    keep = [i for i, f in enumerate(b.F0) if all(show[j] for j in f)]; S.add("skin", "skin", X, F, T, (B1[:len(b.B0), :3], [b.F0[i] for i in keep], [b.UV0[i] for i in keep]))
    for s in "lr":
        X, F, _, _ = b.h.part(f"helper-{s}-eye"); X, F = subdivide(np.column_stack([X, sk.rigid(len(X), "Head")]), F); P = X[:, :3]; e = P.mean(0); r = (P[:, 1].max() - P[:, 1].min()) / 2; q = (P - e) / r; d = np.hypot(q[:, 0] + (.10 if s == "l" else -.10), q[:, 2] - .04); t = np.ones((len(P), 3)) * [.95, .90, .84]; f = q[:, 1] < 0
        t[(d < .56) & f] = (.07, .34, .62); t[(d < .24) & f] = .010; t[(d > .47) & (d < .60) & f] = (.012, .03, .06); t[(np.hypot(q[:, 0] + .18, q[:, 2] - .26) < .17) & f] = 2.4; t *= (1 - .35 * step(q[:, 2], .30, .80))[:, None]; S.add(f"eye_{s}", "eye", X, F, t)


def mark(b_put, centre, k, z, lift=.0):
    """His mark, a gate: three bars under an arch. b_put(kind, path, width, thickness) draws one bar on a flat face."""
    for x, lo, hi in ((-.036, -.062, .012), (0, -.082, .026), (.036, -.062, .012)): b_put(np.array([[centre[0] + x * k, centre[1] + lo * k, z], [centre[0] + x * k, centre[1] + (lo + hi) / 2 * k, z + lift], [centre[0] + x * k, centre[1] + hi * k, z]]))
    a = np.linspace(-1.45, 1.45, 15); b_put(np.stack([centre[0] + np.sin(a) * .070 * k, centre[1] + (np.cos(a) * .070 - .012) * k, np.full(15, z)], 1))


def cuirass(b):
    """Padded coat, two belly plates, breastplate with raised panels and his mark, backplate, gorget."""
    S, zs, sh, nk = b.S, b.zs, b.sh, b.nk; X, F = b.cloth(TORSO + ("lowerarm_l",), zs - .12, 9, 6); P = X[:, :3]
    hole = np.hypot(P[:, 0], (P[:, 1] - nk[1] - .01) * .92) - .092; hole = np.where(P[:, 2] > nk[2] - .06, hole, 1.); arm = (P - sh * [-1, 1, 1]) @ unit([.95, 0, .45]) + .035; wrist = (b.hand["l"][0] - P) @ b.hand["l"][1][:, 0] - .02
    S.fitted("gi", "gi", X, F, np.minimum(np.minimum(hole, arm), wrist), .009, .010, None, lambda P, f: .006 * np.minimum(np.abs(np.sin((P[:, 0] + P[:, 2]) * 52)), np.abs(np.sin((P[:, 0] - P[:, 2]) * 52))) ** .6)
    X, F = b.cloth(TORSO, zs - .10, 9, 70); P = X[:, :3]; bow = (P[:, 1] < -.04) & (np.abs(np.abs(P[:, 0]) - .085) < .012); rows = np.arange(P[bow, 2].min(), P[bow, 2].max(), .012); at_z = [np.median(P[bow & (np.abs(P[:, 2] - z_) < .014), 1]) for z_ in rows]
    P[:, 1] += np.where(P[:, 1] < 0, np.minimum(np.interp(P[:, 2], rows, at_z) - .008 - P[:, 1], 0), 0) * (1 - step(np.abs(P[:, 0]), .045, .100)); P = X[:, :3]                    # a breastplate has no cleft
    ax = np.abs(P[:, 0]); front = step(-(P[:, 1] - .02), -.03, .03); hole = np.hypot(P[:, 0], (P[:, 1] - nk[1] + .005) * .95) - .118; hole = np.where(P[:, 2] > nk[2] - .16, hole, 1.); arm = -.030 - (np.column_stack([ax, P[:, 1:]]) - sh) @ unit([.90, 0, .30]); body = np.minimum(hole, arm); zb = sh[2] - .235
    X, F = subdivide(X, F); P = X[:, :3]; ax = np.abs(P[:, 0]); hole = np.hypot(P[:, 0], (P[:, 1] - nk[1] + .005) * .95) - .118; hole = np.where(P[:, 2] > nk[2] - .16, hole, 1.); body = np.minimum(hole, -.030 - (np.column_stack([ax, P[:, 1:]]) - sh) @ unit([.90, 0, .30]))
    point = lambda P, w_: np.exp(-(P[:, 0] / w_) ** 2) * (P[:, 1] < 0)
    for k, (lo, hi, g) in enumerate(((zs - .055, zs + .070, .040), (zs + .030, zs + .150, .034), (zs + .110, zb + .06, .028))): Y, G = S.fitted(f"belly{k}", "plate", X, F, np.minimum(P[:, 2] - lo + .020 * point(P, .07), hi - P[:, 2]), g, tint=.80, relief=lambda q, f: .010 * point(q, .02) + .004 * (1 - step(f, .012, .015)))
    panel = lambda P: P[:, 2] - zb - .052 - .42 * np.abs(P[:, 0])                                                                                       # two crisp chevrons that rise from the breastbone to the shoulders
    relief = lambda P, f: .011 * point(P, .014) + (P[:, 1] < 0) * (.010 * step(panel(P), 0, .004) + .010 * step(panel(P) - .058, 0, .004)) + (P[:, 1] >= 0) * .007 * step(np.abs(P[:, 0]) - .035, 0, .004)
    Y, G = S.fitted("breast", "plate", X, F, np.minimum(body, P[:, 2] - zb + .065 * point(P, .085)), .046, .018, .80, relief); S.trim("breast_edge", "bronze", Y, G, .0135, .0085, .040); tree = BVHTree.FromPolygons([Vector(p) for p in Y[:, :3]], G)
    Z, Q = S.fitted("breast_blue", "enamel", X, F, np.minimum(np.minimum(body - .026, panel(P) - .066), -P[:, 1] - .03 + 0 * body), .076, .016); S.trim("blue_edge", "bronze", Z, Q, .0065, .0060, .040)
    def on_breast(q):
        out = []
        for x_, z_, up in q: hit, n, *_ = tree.ray_cast(Vector((x_, -1, z_)), Vector((0, 1, 0))); out.append(np.array(hit or (x_, -.2, z_)) + [0, -.0, 0])
        out = np.array(out); S.bar("mark", "bronze", out, np.cross(np.gradient(out, axis=0), (0, -1, 0)), .0095, .010, "spine_03", every=.03, tint=1.35)
    mark(on_breast, (0, zb + .088), 1.05, 0)
    a = np.linspace(0, 2 * math.pi, 49); dip = .030 * np.cos(a / 2) ** 8; circle = lambda r, z, d=1.: np.stack([np.sin(a) * r, nk[1] + .006 - np.cos(a) * r * .94, nk[2] + z - dip * d], 1)
    for k, (r0, r1, z0, z1) in enumerate(((.146, .134, -.045, .022), (.134, .146, .012, .058))):
        R = np.stack([circle(r0, z0, 0), circle((r0 + r1) / 2 + .005, (z0 + z1) / 2), circle(r1, z1), circle(r1 - .012, z1), circle(r0 - .012, z0, 0)])[:, :-1]; low = sheet(R[:4, ::2], True); low = turned(low, np.append(nk[:2], nk[2] + z0)); P_, F_ = outward(R.reshape(-1, 3), grid(5, 48, True) + [[4 * 48 + j, 4 * 48 + (j + 1) % 48, (j + 1) % 48, j] for j in range(48)]); S.add(f"gorget{k}", "plate", np.column_stack([P_, S.on(len(P_), "spine_03")]), F_, .62, low)
        S.bar(f"gorget_edge{k}", "bronze", circle(r1, z1 + .003), (0, 0, 1), .0065, .0085, "spine_03", True, .055)


def shoulders(b):
    """Left a dome over three lames, right one block of carved stone."""
    S, sh, J = b.S, b.sh, b.J; el = J("lowerarm01"); u = unit(el - sh); K = frame((.92, -.06, .42), (-.4, 0, 1)); at = sh + [.004, 0, .030]; two = ("clavicle_l", "upperarm_l")
    crest = lambda P: P + np.stack([.014 * np.exp(-(P[:, 1] / .016) ** 2) * (P[:, 2] > 0), 0 * P[:, 1], .014 * np.exp(-(P[:, 1] / .016) ** 2) * (P[:, 2] > 0)], 1)
    S.shell("dome", "enamel", [(.160, .002), (.152, .050), (.128, .100), (.084, .142), (.026, .168), (-.040, .178)], at, K, two, n=20, squash=(1.06, 1), power=2.4, t=.016, tint=1.1, warp=crest, edge=("bronze", .011, .008), relief=lambda a: .006 * step(a[..., 0], .104, .100) + .006 * step(a[..., 0], .052, .048))
    P, F = lathe([(.164, .001), (.170, .014), (.168, .030), (.152, .042), (.140, .040)], n=24); S.put("dome_cap", "bronze", (P, F), at, K, two, None, 1, sheet(lathe([(.170, .004), (.168, .030), (.146, .044)], n=10)[0].reshape(3, 10, 3), True)); Ka = frame(u, (.75, 0, .65))
    for k, (t0, r0, r1) in enumerate(((.075, .148, .160), (.125, .136, .148), (.175, .122, .136))): S.shell(f"arm{k}", "plate", [(t0, r0), (t0 + .036, (r0 + r1) / 2 + .004), (t0 + .066, r1)], sh + u * .02, Ka, "upperarm_l", 125, 12, (1, 1), 2.3, .010, .80, edge=("bronze" if k == 2 else "plate", .008, .006))
    sr = sh * [-1, 1, 1]; ur = unit(J("lowerarm01", "R") - sr); K = frame((-.68, -.24, .70), (.3, -1, .15)); at = sr + [0, 0, .030]; two = ("clavicle_r", "upperarm_r")
    S.shell("socket", "plate", [(.110, .10), (.070, .142), (.016, .160), (-.040, .170)], at, K, two, n=18, squash=(1.04, 1), power=2.8, t=.016, tint=.66, edge=("bronze", .011, .008))
    size, spot = (.186, .345, .318), (.112, 0, 0); rough = np.random.default_rng(12); planes = [(unit([rough.uniform(.35, .9), a * rough.uniform(.5, 1), b * rough.uniform(.5, 1)]), rough.uniform(.118, .142)) for a in (-1, 1) for b in (-1, 1) for _ in range(2)]
    def hewn(P):
        """A boulder, not a box: every corner knocked off by two flat cuts."""
        for n, d in planes: P = P - np.outer(np.maximum((P - np.array(spot)) @ n - d, 0) * .92, n)
        return P
    P, F = block(size, spot, (.70, .70), .22, None, 4); P = hewn(P); N = normals(P, F); P = P + N * (.0050 * noise(P * 7, 3, 2) - .012 * step(noise(P * 11, 5, 2), .50, .54) * (np.sort(np.abs((P - np.array(spot)) / size), 1)[:, 1] > .36) - .0035 * np.exp(-(noise(P * 5, 9, 1) / .035) ** 2))[:, None]          # chisel marks, chips and a crack or two
    lp, lf = block(size, spot, (.70, .70), .20, None, 1); lp = hewn(lp); S.put("stone", "granite", (P, F), at, K, two, .75, 0, facets(*outward(lp, lf)))
    def cut(q): r = np.stack([np.full(len(q), .209), q[:, 0], q[:, 1]], 1); S.bar("stone_rune", "ember", at + r @ K.T, np.cross(np.gradient(r @ K.T, axis=0), K[:, 0]), .0075, .004, two, every=.03)
    mark(cut, (0, .010), 1.15, 0)
    for s in (-1, 1): S.box("stone_clasp", "bronze", (.130, .034, .080), (.080, s * .152, 0), at, K, two, (.80, 1), .25, rot("z", -s * 14))
    S.shell("arm_r", "leather", [(.055, .130), (.075, .136), (.098, .138)], sr + ur * .02, frame(ur, (-.75, 0, .65)), "upperarm_r", 115, 12, t=.010, edge=("bronze", .006, .005))


def mantle(b):
    """A wolf's pelt round the neck: dark, eight big clumps that point outwards and down, and a rug of the same down the back."""
    S, nk, zs = b.S, b.nk, b.zs; X, F = b.cloth(TORSO, zs, 9, 40); X = grow(X, F, .050); tree = BVHTree.FromPolygons([Vector(p) for p in X[:, :3]], F); P = X[:, :3]
    field = np.minimum(np.where(P[:, 1] > .0, .27 - np.hypot(P[:, 0] * 1.02, (nk[2] - P[:, 2]) * .84), P[:, 2] - nk[2] + .085), np.hypot(P[:, 0], P[:, 1] - nk[1]) - .125) + .014 * noise(P * 7, 12, 2); field = np.minimum(field, np.abs(P[:, 0]) - .10 + .4 * step(P[:, 1], -.02, .06))
    S.fitted("pelt", "fur", X, F, field, .004, .022, .62, lambda P, f: .020 * step(f, 0, .05) + .007 * np.abs(np.sin(70 * P[:, 0] + 3 * noise(P * 6, 2, 2))) * step(f, 0, .03))
    for i, (deg, L, wd, thick) in enumerate(((52, .20, .062, .034), (-52, .17, .056, .032), (92, .20, .070, .040), (-90, .16, .060, .036), (132, .32, .082, .044), (-132, .30, .080, .044), (163, .38, .082, .046), (-163, .38, .082, .046))):
        r = math.radians(deg); away = np.array([math.sin(r), -math.cos(r), 0]); p = nk + away * [.135, .127, 0] + [0, 0, .035]; way = [p]; ups = [unit(away * .5 + [0, 0, 1])]; d = unit(away + [0, 0, .1]); n = 12
        for k in range(n):
            d = unit(d + (unit(away * .30 + [0, 0, -1]) - d) * .20); p = p + d * L / n; q, m, _, _ = tree.find_nearest(Vector(p)); q, m = np.array(q), np.array(m); gap = (p - q) @ m; need = .012 + .040 * math.sin(math.pi * min(1, (k + 1) / n * 1.05)) + .016 * (k + 1) / n; p = p + m * (need - gap); way.append(p); ups.append(unit(m + away * .3))
        way, ups = np.array(way), np.array(ups); w_ = np.cross(np.gradient(way, axis=0), ups); w_ /= np.linalg.norm(w_, axis=1, keepdims=True); bones = (("spine_03", .7), ("clavicle_l" if deg > 0 else "clavicle_r", .3)) if abs(deg) < 120 else "spine_03"; g = np.random.default_rng(i); t = np.linspace(0, 1, n + 1)
        for k, (off, long_, high) in enumerate(((0, 1., .010), (-.62, .84, 0), (.62, .90, 0), (.30, .60, .018))):                                    # one big clump is four tufts that fan out
            m_ = max(4, int((n + 1) * long_)); S.lock(f"fur{i}{k}", "fur", way[:m_] + w_[:m_] * (off * wd * (.45 + .95 * t[:m_]) + .010 * np.sin(5 * t[:m_] + k))[:, None] + ups[:m_] * high, ups[:m_], wd * (.62 if k < 1 else .50), thick * .85, bones, 10 * i + k, .30, 1.9 if k in (0, 3) else 1.5, 5, .12, .55, True)


def helm(b):
    """A dome with a broad bronze crest, open wide at the face so that light gets in."""
    S, h, sk, eye, lip = b.S, b.h, b.sk, b.eye, b.lip; hv = h.v[h.verts("body")]; hv = hv[sk.W[h.verts("body"), sk.col["Head"]] > .8]; core = hv[hv[:, 2] > eye[2] + .02 * HS]; mid = np.array([0, (core[:, 1].min() + core[:, 1].max()) / 2, eye[2] + .022 * HS]); A, B, C = np.abs(core[:, 0]).max() + .022, np.ptp(core[:, 1]) / 2 + .020, hv[:, 2].max() - mid[2] + .022; low_z = lip[2] - .040 * HS - mid[2]
    def dome(na, nz):
        az = np.linspace(-180, 180, na); zz = np.concatenate([np.linspace(low_z, 0, nz)[:-1], C * np.sin(np.linspace(0, 1, nz) * math.pi / 2 * .985)]); a, z = [q.ravel() for q in np.meshgrid(az, zz)]; r = np.radians(a); aa = np.abs(a); y = np.minimum(z / low_z, 1)
        k = np.where(z > 0, np.maximum(1 - (z / C) ** 2, 0) ** .46, 1 - .07 * y ** 2 * (aa < 110) + .12 * y ** 2 * step(aa, 110, 160)); sx, cy = np.sin(r), np.cos(r); q = (np.abs(sx) ** 2.3 + np.abs(cy) ** 2.3) ** (-1 / 2.3); P = mid + np.stack([A * k * sx * q, -B * k * cy * q, z], 1)
        brow = (.040 + .012 * step(aa, 12, 48)) * HS - .014 * HS * np.maximum(1 - aa / 13, 0); side = 66 - 6 * step(-z, .02 * HS, .06 * HS) + 16 * step(-z, .078 * HS, .118 * HS)               # high brow with a small point, slim cheek guards
        f = np.minimum(np.maximum(z - brow, (aa - side) * .0021), z - np.interp(aa, [0, 60, 95, 122, 180], [low_z, low_z + .002, low_z + .034, -.056 * HS, -.080 * HS])); return P, a, z, f, grid(len(zz), na)
    P, a, z, f, F = dome(161, 40); X = np.column_stack([P, S.on(len(P), "Head"), a, z]); X, F, f = clip(X, F, f); a, z = X[:, -2:].T; X = X[:, :-2]; X = grow(X, F, .004 + .005 * step(np.abs(X[:, 0]), .058 * HS, .054 * HS) * (X[:, 2] > mid[2] + .045 * HS) + .005 * (1 - step(np.abs(X[:, 2] - mid[2] - .058 * HS), .010, .013)))
    P, a, z, f, G = dome(33, 9); Y, G, _ = clip(np.column_stack([P, a, z]), G, f); low = lipped(grow(Y, G, .005)[:, :3], G, np.stack([Y[:, 3] * A * math.pi / 180, Y[:, 4]], 1), .012); X0, F_ = rim(X, F, .012); S.add("helm", "plate", X0, F_, 1.15, low)
    S.trim("helm_edge", "bronze", X, F, .0105, .0060, .024, calm=2)
    t = np.linspace(0, 1, 41); q = np.radians(22 + 148 * t); way = np.stack([0 * t, mid[1] - (B + .004) * np.cos(q), mid[2] + (C + .004) * np.sin(q)], 1); up = np.stack([0 * t, -np.cos(q), np.sin(q)], 1); tall = .016 + .030 * np.sin(math.pi * np.clip(.02 + t * .97, 0, 1)) ** .8                # the crest: broad, with a bevel, highest over the brow
    def crest(sec, pick): return np.stack([way[pick] + np.outer(x, (1, 0, 0)) * np.ones((len(pick), 1)) + up[pick] * (tall[pick] * y)[:, None] for x, y in sec], 1)
    sec = [(-.024, -.4), (.024, -.4), (.024, .35), (.018, .78), (.008, 1), (-.008, 1), (-.018, .78), (-.024, .35)]; R = crest(sec, np.arange(41)); P, F = outward(R.reshape(-1, 3), grid(41, 8, True) + [list(range(8)), list(range(40 * 8, 41 * 8))[::-1]]); P, F = subdivide(P, F, 1); lo = sheet(crest([sec[i] for i in (0, 1, 2, 4, 5, 7)], np.arange(0, 41, 4)), True, (1, 1)); lp, lf = outward(lo[0], lo[1]); S.add("crest", "bronze", np.column_stack([P, S.on(len(P), "Head")]), F, 1.15, (lp, lf, lo[2] if lf is lo[1] else [x[::-1] for x in lo[2]]))
    for s in (-1, 1): K = frame((s, -.10, .02), (0, 0, 1)); at = mid + [s * (A - .002), .014, -.008]; S.put("temple", "bronze", lathe([(0, .036), (.010, .040), (.018, .032), (.013, .024), (.013, .016), (.024, .010), (.026, .001)], n=36), at, K, "Head", low=sheet(lathe([(0, .037), (.013, .038), (.018, .026), (.024, .004)], n=12)[0].reshape(4, 12, 3), True))


def beard(b):
    """Carved in one piece of work: big locks from cheek to chest, one colour that burns towards the tips. Brows of the same."""
    S, lip, chin, eye = b.S, b.lip, b.chin, b.eye; H = HS; X, F, _ = select(b.B1, b.F1, b.w(b.B1, "Head", "neck_01") > .6); X, F = subdivide(X, F); P = X[:, :3]; ax = np.abs(P[:, 0]); mouth = np.hypot(ax / (.026 * H), (P[:, 2] - lip[2] + .001) / (.0085 * H)) - 1
    f = np.minimum(np.minimum(lip[2] + .010 * H + .75 * np.maximum(ax - .024 * H, 0) - P[:, 2], mouth * .012), np.minimum(eye[1] + .080 * H - P[:, 1], P[:, 2] - chin[2] + .040 * H)); S.fitted("beard", "hair", X, F, f, .004, .006, .50, lambda P, f: .010 * step(f, 0, .020))
    top = b.at_face; go = lambda p, *steps: np.cumsum(np.array([p, *steps], float) * np.array([[1.]] + [[H]] * len(steps)), 0); n = 0
    def lay(p, steps, wd, th, dark=.40, bright=1.75, grooves=4, lift=(0, -1, .15), name="lock_", root=.22): nonlocal n; n += 1; S.lock(f"{name}{n}", "hair", go(p, *steps), lift, wd * H, th * H, "Head", 40 + n, dark, bright, grooves, root=root)
    chin_ = top(0, chin[2]) + [0, .010, 0]
    for s, z, wd, reach in ((1, -.030, .030, 1), (-1, -.030, .030, 1)):                                                                   # two side clumps rise from the cheek without a root and curl under the middle ones
        p = top(s * .060 * H, lip[2] + .030 * H) + [0, .010, 0]; lay(p, [[s * .004, -.018, -.040], [-s * .002, -.010, -.044], [-s * .012, -.004, -.040], [-s * .006, -.002, -.036], [s * .012, .002, -.030]], .031, .024, .38, 1.55, 7, unit([s * .7, -1, .1]), root=.10)
    for (x, y, z), steps, wd, th, seed_bright in (((-.030, .004, .020), [[-.010, -.012, -.038], [-.002, -.012, -.044], [.014, -.004, -.042], [.018, .000, -.036], [-.006, .006, -.030]], .033, .026, 1.45),
                                             ((.032, .002, .022), [[.010, -.014, -.036], [.004, -.014, -.044], [-.012, -.006, -.044], [-.020, .000, -.040], [.002, .008, -.036]], .034, .027, 1.55),
                                             ((-.004, -.006, .014), [[-.012, -.022, -.034], [.004, -.020, -.044], [.020, -.008, -.044], [.006, .002, -.046], [-.022, .010, -.042]], .028, .026, 1.85),
                                             ((.014, -.012, -.030), [[.012, -.018, -.028], [.004, -.012, -.036], [-.012, -.004, -.036], [-.018, .004, -.030]], .019, .020, 1.95)):             # two broad ones below, two that cross over them, each an S
        lay(chin_ + np.array([x, y, z]) * H, steps, wd, th, .40, seed_bright, 6, unit([x * 6, -1, .1]), root=.40)
    for s in (-1, 1):
        lay(top(s * .003 * H, lip[2] + .017 * H) + [0, .002, 0], [[s * .018, -.013, -.004], [s * .020, .000, -.013], [s * .014, .006, -.026], [s * .012, .000, -.026]], .0145, .0140, .70, 1.7, 5, unit([s * .3, -1, .35]), root=.62)                                   # moustache, two big sweeps
        q = b.eye * [s, 1, 1]; e = [q + np.array([s * x, 0, z]) * H for x, z in ((-.024, .0130), (-.008, .0190), (.010, .0245), (.030, .0165))]; e = np.array([[p[0], top(p[0], p[2])[1] - .0035, p[2]] for p in e]); n += 1; S.lock(f"brow_{n}", "hair", e, (0, -1, .1), .0085 * H, .0090 * H, "Head", 80 + n, .62, 1.0, 5, .5)              # brows
    p = top(0, chin[2]) ; at = p + np.array([.000, -.050, -.100]) * H; S.put("beard_ring", "bronze", lathe([(-.012, .027), (-.011, .034), (-.003, .036), (0, .032), (.003, .036), (.011, .034), (.012, .027)], n=30, squash=(1.12, 1.0)), at, frame((0, -.05, -1), (0, -1, 0)), "Head", 1.25, 1, sheet(lathe([(-.013, .028), (-.010, .035), (.010, .035), (.013, .028)], n=12, squash=(1.12, 1.))[0].reshape(4, 12, 3), True))


def arms(b):
    """Plate on the shield side, straps and a short bracer on the bare side, and fists of plate round a bar."""
    S, J, hand = b.S, b.J, b.hand; el = J("lowerarm01"); S.shell("couter", "plate", [(.084, .002), (.076, .034), (.054, .062), (.012, .084)], el, frame((.55, .75, .05), (0, 0, 1)), ("upperarm_l", "lowerarm_l"), n=12, power=2.4, t=.010, tint=.8, edge=("bronze", .008, .006))
    for s in "lr":
        wr, K = hand[s]; e = J("lowerarm01", s.upper()); L = np.linalg.norm(wr - e); bone = f"lowerarm_{s}"; back = .050 if s == "l" else .135; ridge = lambda P: P + np.stack([0 * P[:, 0], 0 * P[:, 0], .012 * np.exp(-(P[:, 1] / .014) ** 2) * (P[:, 2] > 0)], 1)
        S.shell(f"bracer_{s}", "plate", [(-.012, .072), (-L * .36, .084), (-L + back, .104)], wr, K, bone, n=14, squash=(1, .96), power=2.8, t=.012, tint=.85, warp=ridge, edge=("bronze", .010, .008), relief=lambda a, L=L: .005 * step(a[..., 0], -L * .34, -L * .36))
    e, wr = J("lowerarm01", "R"), hand["r"][0]; sr = b.sh * [-1, 1, 1]; ur = unit(e - sr); X, F = b.cloth(("upperarm_r", "lowerarm_r"), 0, 9, 3, 2); X, F, _ = select(X, F, X[:, 0] < 0); t = (X[:, :3] - sr) @ ur; Lr = np.linalg.norm(e - sr)
    S.fitted("strap", "leather", X, F, .016 - np.abs(t - Lr + .075 - .15 * ((X[:, :3] - sr) @ (0, 1, 0))), .006, .008)
    for s in "lr":
        wr, K = hand[s]; K = K * FIST; bone = f"hand_{s}"; bar_ = BAR / FIST; box = lambda n_, p_, size, spot, taper=(1, 1), edge=.25, turn=None, tint=None, fine=2: S.box(f"{n_}_{s}", p_, size, spot, wr, K, bone, taper, edge, turn, tint, fine)
        box("palm", "leather", (.115, .118, .070), (.055, 0, -.006), (1, .9), .3); box("back", "plate", (.116, .132, .036), (.066, 0, .040), (.94, .72), .26, rot("y", 4)); box("back2", "bronze", (.060, .074, .015), (.062, 0, .062), (.7, .8), .3, rot("y", 4))
        S.shell(f"cuff_{s}", "plate", [(.012, .064), (-.010, .068), (-.036, .080)], wr, K, bone, n=12, squash=(1, .86), power=2.6, t=.010, tint=.9, edge=("bronze", .006, .005))
        for i in range(4): S.finger(f"finger{i}_{s}", "plate", bar_, K, wr, .029, (-.0500, -.0165, .0165, .0495)[i], .0385, .027, 108, (-128, -148, -152, -142)[i], bone, 3, 1.7, (-.004, -.002, .001, .003)[i])
        S.finger(f"thumb_{s}", "plate", bar_, K, wr, .040, .058, .040, .026, -172, -10, bone, 2, 1.7, -.030)
        box("knuckles", "bronze", (.034, .134, .018), (.112, 0, .046), (.8, .94), .3, rot("y", 24))


def waist(b):
    """Belt, thigh plates on the skirt bones, blue cloth on the sash bones. All hang on one round hip line, so nothing follows the flesh."""
    S, sk, zs = b.S, b.sk, b.zs; c = sk.col; X, _ = b.cloth(("pelvis", "spine_01", "spine_02", "thigh_l", "thigh_r"), zs - .20, zs + .04, 26); deg = np.degrees(np.arctan2(X[:, 0], -X[:, 1])) % 360; r = np.hypot(X[:, 0], X[:, 1]); far = np.array([r[np.abs((deg - d + 180) % 360 - 180) < 12].max() for d in range(0, 360, 5)]); far = np.maximum(far, (np.roll(far, 72 // 2)[::1] * 0 + far)); far = (far + far[(-np.arange(72)) % 72]) / 2; far = smooth(far[:, None], np.array([(i, (i + q) % 72) for i in range(72) for q in (-1, 1)]), 30)[:, 0]
    R = lambda d: np.interp(np.asarray(d, float) % 360, np.arange(0, 361, 5), np.append(far, far[0])); to = lambda d: np.stack([np.sin(np.radians(d)), -np.cos(np.radians(d)), 0 * np.asarray(d, float)], -1); at = lambda d, z, off=0.: to(d) * (R(d) + off)[..., None] + np.array([0, 0, z])
    a = np.linspace(0, 360, 61); zc = zs - .048; S.bar("belt", "leather", at(a, zc, .018), (0, 0, 1), .050, .030, "pelvis", True, .085, 1.0)
    for q in (-1, 1): S.bar("belt_edge", "bronze", at(a, zc + q * .044, .040), (0, 0, 1), .0065, .011, "pelvis", True, .085)
    for d in (-150, -115, -80, -45, 45, 80, 115, 150): S.nail("stud", at(np.array(float(d)), zc, .046), to(float(d)), "pelvis", .018)
    p = at(np.array(0.), zc - .004, .052); K = frame((0, -1, 0), (0, 0, 1)); spin = rot("x", 22.5)
    def octo(name, paint, prof, few, tint=None): P, F = lathe(prof, n=8); q, _ = lathe(few, n=8); S.put(name, paint, subdivide(P @ spin.T, F, 0), p, K, "pelvis", tint, 0, sheet((q @ spin.T).reshape(len(few), 8, 3), True))
    octo("buckle", "bronze", [(-.014, .090), (.010, .094), (.022, .084), (.020, .066), (.008, .062)], [(-.014, .090), (.010, .094), (.022, .084), (.020, .066), (.008, .062)], 1.15); octo("buckle_stone", "granite", [(.006, .064), (.020, .056), (.026, .001)], [(.006, .064), (.020, .056), (.026, .004)])
    for x in (-.024, 0, .024): S.box("rune", "ember", (.008, .010, .066 if x == 0 else .044), (.025, x, 0), p, K, "pelvis", edge=.3, fine=0)
    def tasset(name, a0, a1, z0, z1, off, bone, flare, point, paint="plate", tint=None, edge=True):
        """A curved plate that hangs from the belt between two angles."""
        def made(n, m):
            t, x = [q.ravel() for q in np.meshgrid(np.linspace(0, 1, n), np.linspace(-1, 1, m), indexing="ij")]; d = (a0 + a1) / 2 + x * (a1 - a0) / 2; P = to(d) * (R(d) + off + flare * t + .008 * np.sin(math.pi * t) + .012 * np.maximum(1 - np.abs(x) / .22, 0) * (paint == "plate"))[:, None]; P[:, 2] = z0 + (z1 - z0) * t - point * t * (1 - np.abs(x)); F = grid(n, m); return P, (F if (normals(P, F) * to(d)).sum() > 0 else [f[::-1] for f in F]), np.stack([x * abs(math.radians(a1 - a0)) * .115, t * abs(z1 - z0)], 1)
        P, F, _ = made(33, 41); X = np.column_stack([P, S.on(len(P), bone)]); Q, F_ = rim(X, F, .012); S.add(name, paint, Q, F_, tint, lipped(*made(4, 7), .012))
        if edge: S.trim(name + "_edge", edge, X, F, .0095, .0058, .060, calm=0)
    for s, q in (("l", 1), ("r", -1)):
        lo = lambda a, b: (a, b) if q > 0 else (-b, -a)
        tasset(f"thigh2{s}", *lo(19, 62), zs - .205, zs - .400, .040, f"skirt_f{s}2", .036, .040, tint=.85, edge="bronze"); tasset(f"thigh1{s}", *lo(16, 63), zs - .070, zs - .245, .062, f"skirt_f{s}1", .036, .034, edge="bronze")
        tasset(f"hip2{s}", *lo(68, 116), zs - .190, zs - .345, .038, f"skirt_s{s}2", .036, .030, tint=.80, edge=None); tasset(f"hip1{s}", *lo(66, 118), zs - .070, zs - .225, .060, f"skirt_s{s}1", .034, .024, tint=.92, edge="bronze")
    for s in (1, -1): tasset("hide", *((122, 178) if s > 0 else (182, 238)), zs - .070, zs - .300, .040, "skirt_b1", .060, .030, "leather", .62, None)
    def tabard(name, d0, w0, w1, z0, L, off, chain, seed, n=22, m=17):
        """A heavy cloth with a bronze band near its hem and his mark, on three bones."""
        g = np.random.default_rng(seed); f1, f2 = g.uniform(0, 6, 2); d = to(float(d0)); q0 = at(np.array(float(d0)), z0, off); side = np.cross((0, 0, 1), d); t, x = [q.ravel() for q in np.meshgrid(np.linspace(0, 1, n), np.linspace(-1, 1, m), indexing="ij")]; wd = w0 + (w1 - w0) * t
        P = q0 + np.outer(x * wd, side) + np.outer(.050 * np.sin(t * 2.2) + .016 * t * np.sin(3.4 * x + f1 + t) + .008 * np.sin(8 * x + f2) * (.3 + t) - .030 * x * x, d) - np.outer(L * t + .055 * t * (1 - np.abs(x)), (0, 0, 1)); E = np.stack([x * wd, t * L, (1 - np.abs(x)) * wd], 1)
        f = np.interp(P[:, 2], [sk.head[q][2] for q in chain][::-1], [2, 1, 0]); lo = np.floor(f).astype(int).clip(0, 1); W = np.zeros((len(P), len(sk.names)))
        for q in range(len(P)): W[q, c[chain[lo[q]]]] += 1 - (f[q] - lo[q]); W[q, c[chain[lo[q] + 1]]] += f[q] - lo[q]
        F = grid(n, m); F = F if (normals(P, F) @ d).sum() > 0 else [q[::-1] for q in F]; X, F = subdivide(np.column_stack([P, W, E]), F, 1); E = X[:, -3:]; X = X[:, :-3]; a_, b_ = rim(X, F, .010); shade = .45 + .55 * step(E[:, 1], .05, .16); S.add(name, "crimson", a_, b_, np.concatenate([shade, np.full(len(a_) - len(X), .6)])[:, None] * np.ones((1, 3))); Y = grow(X, F, .003); N = normals(X, F)
        def draw(way, w_=.0075):
            i = [int(np.argmin(np.hypot(E[:, 0] - u, E[:, 1] - v))) for u, v in way]; q = soften(even(Y[i], 24), 8 if len(way) == 5 else 3); S.bar(name + "_mark", "bronze", q, np.cross(np.gradient(q[:, :3], axis=0), N[i].mean(0)), w_, .0045, None, False, .045)
        draw([(u, L * .88) for u in np.linspace(-w1 * .97, w1 * .97, 12)], .010); k = w1 / .115; mark(lambda q: draw(q[:, :2]), (0, L * .56), k, 0) if False else [draw([(u * k, L * .50 + v * k) for v in np.linspace(lo_, hi_, 5)]) for u, lo_, hi_ in ((-.036, 0, .070), (0, -.018, .088), (.036, 0, .070))]; draw([(math.sin(q) * .070 * k, L * .50 + (.012 - math.cos(q) * .070) * k) for q in np.linspace(-1.45, 1.45, 13)])
    tabard("tail_front", 0, .072, .088, zs - .100, .47, .046, ["sash_a1", "sash_a2", "sash_a3"], 2); tabard("tail_back", 180, .150, .185, zs - .085, .62, .050, ["sash_b1", "sash_b2", "sash_b3"], 6)


def legs(b):
    """Dark trousers, plate on thigh, knee and a tapered shin, and big square boots."""
    S, J, zs, B1, sk = b.S, b.J, b.zs, b.B1, b.sk; c = sk.col; kn, an = J("lowerleg01"), J("foot"); X, F = b.cloth(("thigh_l", "thigh_r", "calf_l", "calf_r", "pelvis", "spine_01"), an[2] + .03, zs + .02, 8)
    S.fitted("trousers", "gi", X, F, X[:, 2] * 0 + 1, .008, .010, .62, lambda P, f: .008 * np.exp(-((P[:, 2] - kn[2]) / .12) ** 2) * (1 - np.abs(np.sin(46 * P[:, 2] + 9 * np.abs(P[:, 0]))) ** .7))
    for s, Q in (("l", "L"), ("r", "R")):
        q = 1 if s == "l" else -1; hp, kn, an = J("upperleg01", Q), J("lowerleg01", Q), J("foot", Q); body = B1[b.w(B1, f"thigh_{s}", f"calf_{s}") > .5][:, :3]
        def size(a, z, t, lo):
            u = unit(z - a); v = body - a; along = v @ u; v = v - along[:, None] * u; r = np.linalg.norm(v, axis=1); return [max(lo_, np.quantile(r[np.abs(along - t_) < .025], .92) + .014) for t_, lo_ in zip(t, lo)]
        keel = lambda P: P + np.stack([0 * P[:, 0], 0 * P[:, 0], .014 * np.exp(-(P[:, 1] / .016) ** 2) * (P[:, 2] > 0)], 1); Lt = np.linalg.norm(kn - hp); t = np.array([.14, .24, Lt - .03]); r = size(hp, kn, t, (.10, .10, .09)); K = frame(kn - hp, (.30 * q, -1, 0)); S.shell(f"cuisse_{s}", "plate", list(zip(t, r)), hp, K, f"thigh_{s}", 100, 12, power=2.3, t=.012, tint=.62, warp=keel, edge=("bronze", .009, .007))
        Ls = np.linalg.norm(an - kn); t = np.array([.045, .13, Ls * .62, Ls - .045, Ls - .005]); r = size(kn, an, t, (.092, .098, .078, .070, .082)); r = np.array([.094, .100, .080, .063, .076]); K = frame(an - kn, (.12 * q, -1, 0)); calf = lambda P, Ls=Ls: P + np.stack([0 * P[:, 0], P[:, 1] * .16 * np.exp(-((P[:, 0] - .15) / .10) ** 2), np.where(P[:, 2] > 0, .022 * np.maximum(1 - np.abs(P[:, 1]) / .050, 0), -.034 * np.exp(-((P[:, 0] - .14) / .095) ** 2) * np.clip(-P[:, 2] / .06, 0, 1))], 1); S.shell(f"greave_{s}", "plate", list(zip(t, r)), kn + [0, .016, 0], K, f"calf_{s}", 180, 14, power=2.5, t=.012, tint=.55, warp=calf, edge=("bronze", .009, .006), relief=lambda a, Ls=Ls: .005 * step(a[..., 0], .100, .104) * step(-a[..., 0], -Ls * .80, -Ls * .78) * (np.abs(a[..., 1]) < .045) * (a[..., 2] > 0))
        K = frame((.16 * q, -1, .06), (0, 0, 1)); at = kn + [0, .012, 0]; two = (f"thigh_{s}", f"calf_{s}"); S.shell(f"knee_{s}", "plate", [(.150, .002), (.136, .040), (.102, .078), (.040, .102)], at, K, two, n=12, power=2.8, t=.012, tint=.80, edge=("bronze", .009, .007)); S.box(f"knee_point_{s}", "bronze", (.040, .034, .084), (.148, 0, 0), at, K, two, (.3, .5), .25)
        foot = B1[(b.w(B1, f"foot_{s}", f"ball_{s}") > .30) & (B1[:, 2] < .15)][:, :3]; bl = J("toe2-1", Q); x = unit((bl - an) * [1, 1, 0]); y = np.array([-x[1], x[0], 0]); u, v = (foot - an) @ x, (foot - an) @ y; n, m = 17, 32; U = np.linspace(u.min(), u.max(), n); rows = []
        for z in U: i = np.abs(u - z) < .022; rows.append(((v[i].max() + v[i].min()) / 2, np.ptp(v[i]) / 2, min(foot[i, 2].max(), .125)))
        rows = np.array(rows); rows[n // 2:, 1] = np.maximum(rows[n // 2:, 1], rows[:, 1].max() * .97); rows[n // 2:, 0] = rows[n // 2, 0]; rows[:, 2] = np.maximum(rows[:, 2], .066); rows = smooth(rows, np.array([(i, j) for i in range(n) for j in (i - 1, i + 1) if 0 <= j < n]), 2); e = np.clip(1 - ((np.arange(n) - 8) / 8.25) ** 14, .30, 1) ** .5          # square toes
        th = np.linspace(0, 2 * math.pi, m, endpoint=False); ca, sa = np.cos(th), np.sin(th); sq = lambda q_, p_: np.sign(q_) * np.abs(q_) ** p_; R = np.stack([an * [1, 1, 0] + np.outer(np.full(m, U[i] * BOOT * 1.04 + .004), x) + np.outer(rows[i, 0] + (rows[i, 1] * .95 + .012) * BOOT * e[i] * sq(ca, .55), y) + np.outer(np.where(sa >= 0, .028 + (rows[i, 2] * BOOT - .012) * e[i] * np.maximum(sa, 0) ** .55, .028 - .028 * np.minimum(1, -sa * 3)), (0, 0, 1)) for i in range(n)])
        P, F = outward(R.reshape(-1, 3), grid(n, m, True) + [list(range(m))[::-1], list(range((n - 1) * m, n * m))]); P, F = subdivide(P, F, 2); t = (P - an) @ x; L = U[-1] * BOOT * 1.04; sole = 1 - step(P[:, 2], .028, .031); lame = np.clip((t - .015) / (L * .80 - .015), 0, 1) * 3; ridge = (lame % 1) * (lame > 0) * (lame < 3); cap = step(t, L * .80, L * .81); P = P + normals(P, F) * (sole * .010 + (1 - sole) * (.010 * (1 - ridge) * (lame > 0) * (lame < 3) + .013 * cap))[:, None]; P[:, 2] = np.maximum(P[:, 2], 0)
        W = np.zeros((len(P), len(sk.names))); k = step(t, (bl - an) @ x - .02, (bl - an) @ x + .02); W[:, c[f"foot_{s}"]] = 1 - k; W[:, c[f"ball_{s}"]] = k; lo = sheet(R[[0, 1, 4, 8, 12, 15, 16]][:, ::2], True, (1, 1)); lp, lf = outward(lo[0], lo[1]); lp = lp + (lp - np.array([0, 0, 0])) * 0 + normals(lp, lf) * .007; lp[:, 2] = np.maximum(lp[:, 2], 0)
        S.add(f"shoe_{s}", "plate", np.column_stack([P, W]), F, np.where(sole > .5, .22, .72)[:, None] * np.ones((1, 3)), (lp, lf, lo[2] if lf is lo[1] else [q_[::-1] for q_ in lo[2]]))


def shield(S, wr, K):
    """A gate he carries: square, taller than wide, slightly bent, corners cut. Own frame: x along the forearm, y up, z out."""
    at = wr + K @ [-.075, 0, .175]; W2, T, D = .37, .56, .60; bend = lambda P: np.column_stack([P[:, 0], P[:, 1], P[:, 2] - .62 * P[:, 0] ** 2 - .05 * P[:, 1] ** 2]); above = K[:, 1]
    def pt(name, paint, P, F, tint=None, low=None): S.put("shield_" + name, paint, (bend(P), F), at, K, "shield", tint, 0, low and (bend(low[0]), *low[1:]), (at + bend(P) @ K.T) @ above)
    def bar(name, paint, way, width, thick, closed=False, every=.10, tint=None): way = np.asarray(way, float); fine = even(way, 60); S.bar("shield_" + name, paint, at + bend(fine) @ K.T, np.cross(np.gradient(bend(fine), axis=0), (0, 0, 1)) @ K.T, width, thick, "shield", closed, every, tint, above, 3)
    n, m = 113, 171; X, Y = np.meshgrid(np.linspace(-.42, .42, n), np.linspace(-.66, .62, m)); G = np.column_stack([X.ravel(), Y.ravel(), np.zeros(n * m)]); F = grid(m, n); poly = np.array([(-.31, T), (0, T + .035), (.31, T), (W2, T - .075), (W2, 0), (W2 - .045, -D + .19), (W2 - .125, -D + .03), (0, -D - .015), (-W2 + .125, -D + .03), (-W2 + .045, -D + .19), (-W2, 0), (-W2, T - .075)])
    f = np.full(len(G), 9.)
    for p, q in zip(poly, np.roll(poly, -1, 0)): e = (q - p) / np.linalg.norm(q - p); f = np.minimum(f, (G[:, 0] - p[0]) * e[1] - (G[:, 1] - p[1]) * e[0])
    inner = lambda d: np.array([p - unit(p * [1, .8]) * d for p in poly]); r = np.hypot(G[:, 0], G[:, 1] - .02)
    def wall(A, q):
        """The blue is beaten into courses of stone, because he is a wall."""
        row = (A[:, 1] + 1) / .150; i = np.floor(row); a = np.minimum(row - i, 1 - row + i) * .150; col = (A[:, 0] + 1 + .5 * (i % 2) * .200) / .200; b = np.minimum(col % 1, 1 - col % 1) * .200; return .0085 * step(np.minimum(a, b), .001, .010) + .0015 * noise(np.column_stack([A[:, :2] * 7, i]), 4, 1)
    def slab(name, paint, field, z, thick, few, tint=None, relief=None):
        A, B, q = clip(G, F, field); A = A + np.outer(np.full(len(A), z) + (0 if relief is None else relief(A, q)), (0, 0, 1)); B = B if normals(A, B)[:, 2].mean() > 0 else [i[::-1] for i in B]; k = len(A); ed = [(i, j) for l in loops(B) for i, j in zip(l, l[1:])]; P = np.concatenate([A, A - [0, 0, thick]])
        lp = []; lu = []; lf = []; nx = 9                                                                                           # light: rows across the outline
        ys = np.concatenate([[few[:, 1].min()], sorted(set(np.round(few[(few[:, 1] > few[:, 1].min() + .02) & (few[:, 1] < few[:, 1].max() - .04), 1], 4)) | {-.32, -.18, .14, .28, .40}), [few[:, 1].max() - .034, few[:, 1].max()]]); half = lambda y: max(.02, max([x_ for x_ in np.linspace(0, .42, 400) if inside(few, x_, y)] or [.02]))
        R = np.array([[(x_ * half(np.clip(y, ys[0] + .004, ys[-1] - .004)), y, z + (.004 if relief is not None else 0)) for x_ in np.linspace(-1, 1, nx)] for y in ys]); front = turned(sheet(R), np.tile([0, 0, 1.], ((nx - 1) * (len(ys) - 1), 1))); pt(name, paint, P, B + [[i + k for i in q_[::-1]] for q_ in B] + [[j, i, i + k, j + k] for i, j in ed], tint, front if name == "field" else (np.concatenate([front[0], front[0] - [0, 0, thick]]), front[1] + [[i + len(front[0]) for i in q_[::-1]] for q_ in front[1]], front[2] + [u[::-1] + [1, 0] for u in front[2]]))
    def inside(p, x, y): return all((x - a[0]) * (b[1] - a[1]) / np.linalg.norm(b - a) - (y - a[1]) * (b[0] - a[0]) / np.linalg.norm(b - a) > -1e-6 for a, b in zip(p, np.roll(p, -1, 0)))
    slab("wood", "leather", f - .012, -.004, .014, inner(.014), (.75, .62, .5), lambda A, q: -.0035 * np.exp(-(((A[:, 0] + .0463) % .0925 - .0463) / .004) ** 2)); slab("field", "crimson", f - .040, .006, .008, inner(.050), 1.9, wall)
    close = lambda p, z: np.column_stack([np.concatenate([p, p[:1]]), np.full(len(p) + 1, z)]); edge = inner(.030)
    for i in range(12): p, q = close(edge, .010)[i:i + 2]; bar("rim", "plate", [p - (q - p) * .03, q + (q - p) * .03], .034, .020, every=.16)
    for i in range(12): p, q = close(inner(.074), .022)[i:i + 2]; bar("bead", "bronze", [p, q], .0075, .009, every=.16)
    for a, b_ in (((0, T - .03), (0, .16)), ((0, -.12), (0, -D + .04)), ((-W2 + .05, .02), (-.13, .02)), ((.13, .02), (W2 - .05, .02))): bar("band", "plate", [(*a, .020), (*b_, .020)], .036, .012, every=.16, tint=.92)
    Kz = np.stack([[0, 0, 1], [1, 0, 0], [0, 1, 0]], 1).astype(float); o = np.array([0, .02, 0]); spin = rot("x", 22.5)
    def boss(name, paint, prof, tint=None, chisel=0): P, F_ = lathe(prof, n=8); P0 = (P @ spin.T) @ Kz.T + o; P1, F1 = subdivide(P0, F_, 0); low = turned(sheet(P0.reshape(len(prof), 8, 3), True), o - [0, 0, .3]); pt(name, paint, P1, F1, tint, low)
    boss("ring", "bronze", [(0, .156), (.034, .158), (.050, .142), (.048, .118), (.030, .112)], 1.1); boss("stone", "granite", [(.026, .118), (.052, .108), (.074, .080), (.078, .004)], 1.1)
    def rune(q): q = even(np.column_stack([q[:, :2], np.full(len(q), .0775)]), 12); q[:, 2] = np.interp(np.hypot(q[:, 0], q[:, 1] - .02), [0, .074, .108], [.0785, .0755, .054]); S.bar("shield_rune", "ember", at + bend(q) @ K.T, np.cross(np.gradient(q, axis=0), (0, 0, 1)) @ K.T, .0078, .0045, "shield", every=.04)
    mark(rune, (0, .030), .92, 0)
    for sx in (-1, 1):
        for cx, cy, a, sz in ((W2 - .050, T - .065, -45, (.150, .100)), (W2 - .028, .02, 0, (.080, .150)), (W2 - .092, -D + .115, 60, (.150, .080))):
            b0 = block((*sz, .050), (0, 0, 0), (1, 1), .20, None, 2); b1 = block((*sz, .050), (0, 0, 0), (1, 1), .14, None, 0); put = lambda P: P @ rot("z", a * sx).T + [sx * cx, cy, .020]; lp, lf, lu = facets(*b1); pt("cap", "plate", put(b0[0]), b0[1], .70, (put(lp), lf, lu))
            S.nail("shield_nail", at + K @ bend(np.array([[sx * cx, cy, .046]]))[0], K[:, 2] - K[:, 0] * sx * .3, "shield", .017)
    for x_ in (-.085, .075): q = np.linspace(-1.5, 1.5, 13); way = np.stack([0 * q + x_, .11 * np.sin(q), -.018 - .155 * np.abs(np.cos(q)) ** .6], 1); S.bar("shield_strap", "leather", at + way @ K.T, K[:, 0], .020, .005, "shield", every=.06)
    g = K.T @ (wr + K @ BAR - at); S.bar("shield_grip", "leather", at + (g + np.array([[0, -.10, 0], [0, 0, 0], [0, .10, 0]])) @ K.T, K[:, 0], .018, .018, "shield", every=.2)


def axe(S, wr, K):
    """A great broad axe with a stone in its heart. Own frame: x where the edge looks, y up the haft, z to the side."""
    at = wr + K @ BAR; above = K[:, 1]; up = np.stack([[0, 1, 0], [0, 0, 1], [1, 0, 0]], 1).astype(float); yc = .56
    def turn(name, paint, prof, n=8, tint=None): P, F = lathe(prof, n=24); q, _ = lathe(prof, n=n); low = sheet((q @ up.T).reshape(len(prof), n, 3), True); mid = np.array([0, np.mean([p[0] for p in prof]), 0]); S.put("axe_" + name, paint, (P @ up.T, F), at, K, "axe", tint, 0, turned(low, mid))
    turn("haft", "leather", [(-.36, .024), (.0, .0235), (.78, .026)], 8, .75); y = np.linspace(-.26, .20, 90); path = np.column_stack([.0245 * np.cos(y * 120), y, .0245 * np.sin(y * 120)]); P, F = sweep(path, (0, 1, 0), [.0105] * 90, [.005] * 90, ellipse(6)); S.put("axe_wrap", "leather", (P, F), at, K, "axe", (1.5, 1.35, 1.2))
    turn("pommel", "bronze", [(-.350, .026), (-.365, .044), (-.400, .044), (-.425, .022), (-.426, .002)], 8, 1.1)
    for y_ in (-.27, .23, .40): turn("ring", "bronze", [(y_ - .018, .026), (y_ - .013, .036), (y_ + .013, .036), (y_ + .018, .026)])
    def blade(nu, nv):
        """Both faces of the blade, joined at the rim: points, faces, straight unwrap, and how near the edge each point is."""
        P = []; near = []
        for sgn in (1, -1):
            for i in range(nu):
                u = 2 * i / (nu - 1) - 1; root = np.array([.030, yc + u * .085]); a = u * 1.04; e = np.array([.070 + .285 * math.cos(a) ** .55, yc - .020 + .350 * math.sin(a) - .075 * max(0, -u) ** 2])
                for j in range(nv): v = 1 - (1 - j / (nv - 1)) ** 1.25; q = root + (e - root) * v; pinch = -.060 * math.sin(math.pi * v) * u * (1 - .25 * v); th = .036 * (1 - v) ** 1.6 + .017 * min(1, (1 - v) / .26) + .0015 - .005 * (abs(v - .50) < .07) * (abs(u) < .8); P.append((q[0], q[1] + pinch, sgn * th)); near.append(v)
        k = nu * nv; f = grid(nu, nv); F = f + [[i + k for i in q[::-1]] for q in f]; bd = [i * nv for i in range(nu)] + [(nu - 1) * nv + j for j in range(1, nv)] + [i * nv + nv - 1 for i in range(nu - 2, -1, -1)] + [j for j in range(nv - 2, 0, -1)]; F += [[bd[(i + 1) % len(bd)], bd[i], bd[i] + k, bd[(i + 1) % len(bd)] + k] for i in range(len(bd))]
        P = np.array(P); P, F = outward(P, F); return P, F, [np.array([(P[i][0] + (.45 if min(q) >= k else 0), P[i][1]) for i in q]) for q in F], np.array(near)
    P, F, _, near = blade(61, 33); lp, lf, lu, _ = blade(15, 6); X = at + P @ K.T; S.add("axe_blade", "plate", np.column_stack([X, S.on(len(P), "axe")]), F, np.where(near > .74, 2.1, .72)[:, None] * np.ones((1, 3)), (at + lp @ K.T, lf, lu), X @ above)
    box = lambda n, p, size, spot, taper=(1, 1), edge=.2, tint=None: S.box("axe_" + n, p, size, spot, at, K, "axe", taper, edge, None, tint, 2, None)
    box("head", "plate", (.130, .210, .100), (-.004, yc, 0), (.9, .9), .22, .8); box("poll", "plate", (.120, .130, .092), (-.115, yc, 0), (1, 1), .18, .95); box("band", "bronze", (.028, .146, .106), (-.070, yc, 0)); box("face", "bronze", (.026, .144, .104), (-.172, yc, 0))
    for s in (1, -1):
        Kz = np.stack([[0, 0, s], [1, 0, 0], [0, s, 0]], 1).astype(float); o = np.array([.004, yc, 0])
        for n, p, prof in (("socket", "bronze", [(.044, .056), (.062, .054), (.066, .040)]), ("stone", "ember", [(.060, .040), (.074, .026), (.078, .002)])): q, F = lathe(prof, n=8); P = q @ Kz.T + o; S.put("axe_" + n, p, (P, F), at, K, "axe", 1.1, 0, turned(sheet(P.reshape(3, 8, 3), True), o))
    turn("tip", "plate", [(.76, .030), (.785, .036), (.82, .026), (.94, .002)], 8, 1.4)


def paint_skin(P, C, sk):
    """His face is painted at the size it was drawn for, so the bigger head is brought back to it first."""
    back = lambda p: sk.neck + (p - sk.neck) / HS; return face.paint(back(P / SIZE), C, {k: back(v) for k, v in sk.face.items()})

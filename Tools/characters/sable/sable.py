"""Sable, from SPEC 14 and 36: a tall triangular mantle and a floating broken prism. docs/characters/SABLE.md says who she is.
build() returns (skeleton, parts) as heroes/jinwoo.py explains.
Bones of her own: cape_l, cape_b and cape_r (1 to 3), skirt_fl, skirt_fr and tabard (1 and 2). orbit_1, orbit_2 and prism carry the prism like an arm that
nobody sees: the game only keeps turns, so two links let it float anywhere within 1.2 metres of her chest. shard_a, b and c open it like a flower."""
import math
import numpy as np
from factory.human import Human, exaggerate, neighbours, smooth
from sable.rig import Rig
from heroes.jinwoo import ridge
from sable import face, look
from sable.shapes import *

M = "macrodetails/"; U = "female-young-averagemuscle-averageweight"
BODY = {M + "african-female-young": .62, M + "asian-female-young": .22, M + "caucasian-female-young": .16, M + f"universal-{U}": .70, M + "universal-female-young-maxmuscle-minweight": .30,
        M + f"proportions/{U}-idealproportions": .9, M + f"height/{U}-maxheight": .45, f"breast/{U}-mincup-averagefirmness": .40, "measure/measure-waist-circ-decr": .45, "torso/torso-vshape-incr": .15, "neck/neck-scale-vert-incr": .5, "neck/neck-scale-horiz-decr": .2,
        "armslegs/upperlegs-height-incr": .30, "armslegs/lowerlegs-height-incr": .50, "armslegs/l-hand-scale-incr": .30, "head/head-oval": .55, "head/head-fat-decr": .30, "chin/chin-triangle": .22, "chin/chin-width-decr": .22, "chin/chin-prominent-incr": .12, "cheek/l-cheek-bones-incr": .75, "cheek/l-cheek-volume-decr": .35,
        "eyes/l-eye-scale-incr": .95, "eyes/l-eye-height1-incr": .10, "eyes/l-eye-height2-incr": .15, "eyes/l-eye-corner2-up": .85, "eyes/l-eye-bag-decr": .6, "eyebrows/eyebrows-angle-up": .15, "nose/nose-width1-decr": .3, "nose/nose-width2-decr": .3, "nose/nose-width3-decr": .45, "nose/nose-flaring-decr": .5, "nose/nose-volume-decr": .3,
        "mouth/mouth-lowerlip-volume-incr": .45, "mouth/mouth-upperlip-volume-incr": .45, "mouth/mouth-cupidsbow-incr": .35, "mouth/mouth-scale-horiz-decr": .10}
SIZE = .895; HEAD, HAND = 1.28, 1.26          # larger than life where our camera looks from above
HS = HEAD * SIZE / 1.037                      # the head against the one the sizes of face and hair were found on
PALM = {2: (4, 14, 8), 3: (10, 18, 10), 4: (18, 26, 14), 5: (24, 32, 18), 1: (4, 10, 10)}          # left: open, the prism floats over it
CLAW = {2: (2, 16, 12), 3: (14, 34, 22), 4: (26, 44, 28), 5: (32, 48, 30), 1: (10, 14, 14)}         # right: two fingers lead, the others follow
PALE, LILAC, VIOLET, NIGHT, SILVER = (np.array(c) for c in ((.98, .96, 1.06), (.66, .52, .98), (.235, .085, .50), (.060, .030, .125), (.90, .90, 1.)))
PRISM = np.array([.64, -.20, 1.46]); SPAN = (-.35, -.16, .13, .36); TOPS = (.055, -.05, .0)          # where it floats at rest, where its corners are, how unevenly it broke

def mantle(sh, nk):
    """The mantle as a rule: height and side to a place. v runs from her left edge round the back to her right one, u from the shoulders to the ground."""
    def G(u, v):
        a = np.radians((v * 2 - 1) * -96); t = u ** 1.12; top = nk[2] - .055 - .055 * np.abs(np.sin(a)) ** 1.5; hem = .115 + .075 * np.abs(((v * 6) % 1) * 2 - 1) - .02 * np.cos(a)          # six points at the hem
        x = (.235 + .455 * t) * np.sin(a); y = .015 + (.105 + .43 * t) * np.cos(a) - .02 * t * np.abs(np.sin(a)); calm = step(np.abs(v - .5), .05, .13); fold = calm * np.sin(np.abs(v - .5) * 2 * np.pi * 9) * .036 * np.clip(t - .18, 0, 1) + np.sin(v * 2 * np.pi * 18 + 1) * .006 * np.clip(t - .3, 0, 1); k = 1 + fold / np.hypot(x, y - .015).clip(.05)
        return np.stack([x * k, .015 + (y - .015) * k, top + (hem - top) * t], -1)
    return G

def build():
    h = Human(BODY); h.v = h.v * SIZE; base, F0, UV0, ids = h.part("body"); top = base[:, 2].max(); h.v[ids] = exaggerate(base, F0, np.where(base[:, 2] > top - .28, .05, .40)); hands = {"L": curl(h, "L", PALM), "R": curl(h, "R", CLAW)}
    for S in "LR":
        w = h.joint(f"wrist.{S}____head"); k = np.zeros(len(h.v))
        for b, (i, x) in h.weights.items():
            if b.endswith("." + S) and b.startswith(("wrist", "metacarpal", "finger")): k[i] += x
        for b, i in h.joint_ids.items():
            if f".{S}_" in b and b.startswith(("metacarpal", "finger")): k[i] = 1.
        h.v = h.v + (h.v - w) * (HAND - 1) * k.clip(0, 1)[:, None]
    face.sculpt(h); neck = h.joint("neck03____head"); zs = h.joint("spine04____head")[2] - .01; nk = h.joint("neck01____head"); J = lambda n, S: h.joint(f"{n}.{S}____head"); sh = J("upperarm01", "L"); s3 = h.joint("spine02____head"); G = mantle(sh, nk)
    at = lambda u, v: G(np.array([[u]]), np.array([[v]]))[0, 0]; chains = [(f"cape_{k}{i + 1}", "spine_03" if i == 0 else f"cape_{k}{i}", at(u, v)) for k, v in (("l", .16), ("b", .5), ("r", .84)) for i, u in enumerate((.10, .40, .70))]
    PANEL = dict(fl=(9, 74, .74), fr=(-74, -9, .74), tabard=(-15, 15, .66)); hipr = lambda a, r=.0: np.array([(.158 + r) * math.sin(math.radians(a)), .010 - (.138 + r) * math.cos(math.radians(a)), 0])
    for k, (a, b, L) in PANEL.items(): n = k if k == "tabard" else "skirt_" + k; o = hipr((a + b) / 2); chains += [(f"{n}{i}", "pelvis" if i == 1 else f"{n}1", (o[0], o[1], zs - .06 - .24 * (i - 1))) for i in (1, 2)]
    d = PRISM - s3; L = .60; mid = s3 + d / 2 + unit(np.cross(np.cross(d, [0, 0, -1.]), d)) * math.sqrt(L * L - d @ d / 4); chains += [("orbit_1", "spine_03", s3), ("orbit_2", "orbit_1", mid), ("prism", "orbit_2", PRISM)] + [(f"shard_{k}", "prism", PRISM + [0, 0, SPAN[0] + .02]) for k in "abc"]
    sk = Rig(h, chains); c = sk.col; W = sk.W; wh = W[:, c["Head"]].copy(); h.v = neck + (h.v - neck) * (1 + (HEAD - 1) * wh[:, None]); sk.head["Head"] = h.joint("head____head"); sk.fist = {s: h.joint(f"finger3-1.{S}____head") for s, S in (("l", "L"), ("r", "R"))}; sk.hands = {k: {q: np.array(v) for q, v in g.items()} for k, g in hands.items()}
    for q in h.groups:
        if "eye" in q and "joint" not in q: i = h.verts(q); h.v[i] = neck + (h.v[i] - neck) * HEAD if wh[i].max() < .5 else h.v[i]; sk.W[i] = sk.rigid(len(i), "Head")
    Wb = sk.W[ids]; Eb = neighbours(len(ids), F0); near_ = np.minimum(np.linalg.norm(h.v[ids] - J("upperarm01", "L"), axis=1), np.linalg.norm(h.v[ids] - J("upperarm01", "R"), axis=1)); k_ = (1 - step(near_, .07, .17))[:, None]; sk.W[ids] = Wb = Wb * (1 - k_) + smooth(Wb, Eb, 7) * k_          # a shoulder turns as one round mass
    B0 = np.column_stack([h.v[ids], sk.W[ids]]); B1, F1 = subdivide(B0, F0); w = lambda X, *b: sum(X[:, 3 + c[n]] for n in b); xyz = lambda X: X[:, :3]; tree = BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], F1); parts = []; nb = len(sk.names); trunk = BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], [f for f in F1 if w(B1[f], "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "hand_l", "hand_r").max() < .3])
    def add(name, p, X, F, tint=None, low=None): T = np.ones((len(X), 3)); parts.append((name, p, X, F, T if tint is None else T * tint, low))
    def weights(n, bone): 
        W = np.zeros((n, nb))
        for b, s in ([(bone, 1.)] if isinstance(bone, str) else bone): W[:, c[b]] += s
        return W
    def rigid(name, p, shape, bone, tint=None, low=None): P, F = shape; F = F if volume(P - P.mean(0), F) > 0 else [f[::-1] for f in F]; add(name, p, np.column_stack([P, weights(len(P), bone)]), F, tint, low)
    def hit(o, d, t=trunk): r = t.ray_cast(Vector(o), Vector(unit(d))); return (np.array(r[0]), np.array(r[1])) if r[0] is not None else (None, None)
    def bar(name, path, r, bone=None, W_=None, side=(.13, .21, .97), every=3, p="gold", tint=None, flat=1.):
        """A silver edge: a bar with a diamond section, so that it always has one bright side."""
        path = np.asarray(path, float); T = np.gradient(path, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True).clip(1e-9); s = np.broadcast_to(np.asarray(side, float), path.shape); s = s - T * (s * T).sum(1, keepdims=True); s /= np.linalg.norm(s, axis=1, keepdims=True).clip(1e-9); u = np.cross(T, s); r = np.broadcast_to(np.asarray(r, float), len(path)); rows = np.stack([path + s * (x * r)[:, None] + u * (y * r * flat)[:, None] for x, y in ((1, 0), (0, 1), (-1, 0), (0, -1))], 1)
        k = sorted({*range(0, len(path), every), len(path) - 1}); P, F, _ = tube(rows); add(name, p, np.column_stack([P, weights(len(P), bone) if bone else np.repeat(W_, 4, 0)]), F, tint, tube(rows[k]))
    def stone(name, faces, bone, p="crystal", tint=None): P, F, low = faces; add(name, p, np.column_stack([P, weights(len(P), bone)]), F, tint, low)
    def placed(shape, K, o): f = lambda P: o + P @ np.asarray(K).T; P, F, low = shape; return f(P), F, (f(low[0]), *low[1:])
    def trim(name, X, F, r, bone_from=True, keep=lambda q: True, every=4, calm=6, p="gold", tint=None, lift=0., step_=.008):
        """A silver bar laid on every open border of a cloth, calmed so that no triangle shows in it."""
        N = normals(X, F)
        for ring in loops(F):
            q = X[ring]; ok_ = np.array([bool(keep(x)) for x in q[:, :3]]); q = np.column_stack([q, N[ring]]); closed = ring[0] == ring[-1]
            if closed and not ok_.all() and ok_.any(): k = int(np.argmin(ok_)); q = np.concatenate([q[k:-1], q[:k + 1]]); ok_ = np.concatenate([ok_[k:-1], ok_[:k + 1]]); closed = False
            for run in np.split(np.arange(len(q)), np.nonzero(np.diff(ok_.astype(int)))[0] + 1):
                if not ok_[run[0]] or len(run) < 6: continue
                a = q[run]; L = np.linalg.norm(np.diff(a[:, :3], axis=0), axis=1).sum()
                if L < .08: continue
                a = even(a, max(7, int(L / step_))); n = len(a); E = np.array([(i, (i + e) % (n - 1)) for i in range(n - 1) for e in (-1, 1)] if closed else [(i, i + e) for i in range(1, n - 1) for e in (-1, 1)]); b_ = a[:-1] if closed else a
                for _ in range(calm): m_ = (b_[E[::2, 1]] + b_[E[1::2, 1]]) / 2; b_ = m_ * .5 + b_ * .5 if closed else np.concatenate([b_[:1], b_[1:-1] * .5 + m_ * .5, b_[-1:]])
                a = np.concatenate([b_, b_[:1]]) if closed else b_; W_ = a[:, 3:3 + nb]; bar(name, a[:, :3] + a[:, -3:] * lift, r, W_=W_ / W_.sum(1, keepdims=True), side=a[:, -3:], every=every, p=p, tint=tint)
    seam = lambda q, a: np.exp(-(q / a) ** 2)

    # ---- skin: face, neck and hands ------------------------------------------------------------------------------------------------------------------
    bare = lambda X: ((X[:, 2] > nk[2] - .05) & (w(X, "neck_01", "Head") > .2)) | (w(X, "hand_l", "hand_r") > .25); X, F, _ = select(B1, F1, bare(B1)); P = xyz(X); d_ = ((P - smooth(P, neighbours(len(P), F), 20)) * normals(X, F)).sum(1) / .0045; d_ = np.clip(d_, -1, 1) * (1 - np.clip(w(X, "Head"), 0, 1)); T = np.ones((len(X), 3)) * (1 + np.clip(-d_, 0, 1)[:, None] * (np.array((.50, .38, .40)) - 1)) * (1 + np.clip(d_, 0, 1)[:, None] * (np.array((1.40, 1.30, 1.24)) - 1))
    b_ = bare(B0); keep = [i for i, f in enumerate(F0) if all(b_[j] for j in f)]; add("skin", "skin", X, F, T, (B1[:len(B0), :3], [F0[i] for i in keep], [UV0[i] for i in keep]))
    for s in "lr":
        X, F, _, i = h.part(f"helper-{s}-eye"); X, F = subdivide(np.column_stack([X, sk.rigid(len(X), "Head")]), F, 2); P = xyz(X); e = P.mean(0); r = (P[:, 1].max() - P[:, 1].min()) / 2; q = (P - e) / r; d = np.hypot(q[:, 0] + (.08 if s == "l" else -.08), q[:, 2] - .03); t = np.ones((len(P), 3)) * [.90, .88, .90]; f = q[:, 1] < 0
        ir = (d < .57) & f; t[ir] = np.array([.42, .20, .95]) * (.45 + 1.25 * (d[ir] / .57)[:, None]); t[(d < .24) & f] = .010; t[(d > .50) & (d < .59) & f] = (.050, .015, .10); t[(np.hypot(q[:, 0] + .17, q[:, 2] - .27) < .11) & f] = 1.9; t *= (1 - .50 * step(q[:, 2], .20, .70))[:, None]; add(f"eye_{s}", "eye", X, F, t)
        for k in sorted((1, 2), key=lambda k: h.v[h.verts(f"helper-{s}-eyelashes-{k}"), 2].mean())[1:]: X, F, _, i = h.part(f"helper-{s}-eyelashes-{k}"); add(f"lash_{s}{k}", "ink", np.column_stack([X, sk.rigid(len(X), "Head")]), F)
    hv = h.v[h.verts("body")]; hv = hv[sk.W[h.verts("body"), c["Head"]] > .8]; ctr = np.array([0, (hv[:, 1].min() + hv[:, 1].max()) / 2 + .012 * HS, hv[:, 2].max() - .098 * HS]); sk.face = face.marks(h) | {"hair": ctr}

    # ---- the dress: ink from neck to wrist, a violet plate over the belly that points down -----------------------------------------------------------------
    X, F = subdivide(*select(B1, F1, (w(B1, "pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "upperarm_l", "upperarm_r") > .5) & (B1[:, 2] > zs - .11))[:2]); E_ = neighbours(len(X), F); k = step(X[:, 2], zs + .10, zs + .17)[:, None]; X[:, :3] = X[:, :3] * (.45 - .40 * k) + smooth(X[:, :3], E_, 14) * .55 * (1 - k) + smooth(X[:, :3], E_, 60) * .95 * k; hole = .036 + nk[2] + .55 * np.maximum(0, X[:, 1] - nk[1]) - X[:, 2]; arm_ = np.minimum(*[.24 - (X[:, :3] - J('upperarm01', S)) @ unit(J('lowerarm01', S) - J('upperarm01', S)) / np.linalg.norm(J('lowerarm01', S) - J('upperarm01', S)) + (X[:, 0] * sg < .10) for S, sg in (('L', 1), ('R', -1))]); X, F, _ = clip(X, F, np.minimum(np.where(w(X, "neck_01", "Head") > .3, hole, 1.), arm_)); P = xyz(X)
    ang = np.degrees(np.arctan2(P[:, 0], -(P[:, 1] - nk[1]))); X = grow(X, F, .006 + .0022 * ridge(34 * P[:, 2] + 22 * np.abs(P[:, 0]) + 2 * noise(P * 3, 3, 2)) * (1 - step(P[:, 2], zs + .06, zs + .24)) + .0022 * seam((np.abs(ang) % 30) - 15, 2.)); a, b = rim(X, F, .010); add("gi", "leather", a, b, 1.35)
    front = P[:, 1] < nk[1] + .01; lo = P[:, 2] - (zs - .075) - 1.05 * np.abs(P[:, 0]); hi = zs + .30 - .60 * np.abs(P[:, 0]) - P[:, 2]; belly = np.minimum(lo, hi); Y = np.column_stack([X, belly, lo, hi, P[:, 0]])          # the plate: a tall kite shape, its lower point on the belt
    for n_, p_, f_, up, t_ in (("gi_plate", "wrap", np.where(front, belly, -1), .010, 1.2), ("gi_plate_rib", "gold", np.where(front & (belly > .012), .0035 - np.abs(P[:, 0]), -1), .016, 1.), ("gi_plate_v", "gi", np.where(front & (belly > .018), .0065 - np.abs(((P[:, 2] - zs + 1.1 * np.abs(P[:, 0])) % .062) - .031), -1), .0135, LILAC)):
        a, b, _ = clip(Y, F, f_); a[:, :3] += normals(a, b) * up; a, b = rim(a[:, :-4], b, .010); add(n_, p_, a, b, t_)
    a, b, _ = clip(X, F, np.where(front, belly, -1)); a[:, :3] += normals(a, b) * .013; trim("gi_plate_edge", a, b, .0062, calm=3)

    # ---- sleeves: tight ink, long pale gloves with a point over the hand, a wide cuff like an opened leaf at the elbow ------------------------------------------
    for s, S in (("l", "L"), ("r", "R")):
        e_, r_ = J("lowerarm01", S), J("wrist", S); u_ = J("upperarm01", S); LA = np.linalg.norm(r_ - e_); ax_ = unit(r_ - e_); g = hands[S]; back = unit(-g["palm"] - ax_ * (-g["palm"] @ ax_)); K = np.stack([ax_, np.cross(back, ax_), back], 1)
        al = (B1[:, :3] - u_) @ unit(e_ - u_) / np.linalg.norm(e_ - u_); X, F = subdivide(*select(B1, F1, (w(B1, f"upperarm_{s}", f"lowerarm_{s}") > .5) & (al > .10))[:2]); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 8); t = (X[:, :3] - e_) @ ax_ / LA; X, F, t = clip(X, F, .30 - t); X = grow(X, F, .0105 + .0035 * ridge(42 * t + 2 * noise(X[:, :3] * 4, 14, 2)) * seam(t - .30, .25)); add(f"sleeve_{s}", "leather", *rim(X, F, .008), 1.35)
        X, F = subdivide(*select(B1, F1, w(B1, f"lowerarm_{s}", f"hand_{s}") > .5)[:2]); X[:, :3] += (smooth(X[:, :3], neighbours(len(X), F), 9) - X[:, :3]) * (1 - np.clip(w(X, f"hand_{s}") * 1.5 - .6, 0, 1))[:, None]; q = xyz(X) - e_; t = q @ ax_ / LA; th = np.degrees(np.arctan2(q @ K[:, 1], q @ K[:, 2])); f_ = np.minimum(t - .16, 1.10 + .42 * np.clip(1 - np.abs(th) / 60, 0, 1) - t)          # ends in a point over the back of the hand
        X, F, f_ = clip(X, F, f_); q = xyz(X) - e_; t = q @ ax_ / LA; X = grow(X, F, .0062 + .0026 * ridge(30 * t + 1.6 * noise(X[:, :3] * 4, 15, 2)) * seam(t - .85, .25)); a, b = rim(X, F, .007); add(f"glove_{s}", "gi", a, b, PALE * .95); trim(f"glove_edge_{s}", X, F, .0048, keep=lambda q: (q - e_) @ ax_ / LA > .6, calm=4)
        def cuff(u, v): x = 1 - np.abs(2 * v - 1); a = (v - .5) * 2 * math.radians(158); r = .060 + .012 * u + .060 * u ** 1.4; long_ = .30 + .22 * (1 - np.abs(np.cos(a / 2))) ** .9 + .03 * np.cos(a); q = np.stack([(-.05 + u * long_) * LA / .27 * .8, -np.sin(a) * r, np.cos(a) * r * .95 - .015 * u], -1); return e_ + q @ K.T
        P, F, u, v, up, low = sheet(cuff, (22, 61), (5, 15), .006, back); band = step(u, .86, .88); rigid(f"cuff_{s}", "crimson", (P, F), [(f"lowerarm_{s}", 1.)], np.where(up[:, None] > .5, VIOLET * (1 + 1.6 * u[:, None]) * (1 - band[:, None]) + SILVER * band[:, None], NIGHT * 1.6), low)

    # ---- legs: ink trousers, high boots with a silver point at the knee, long pointed shoes -----------------------------------------------------------------
    kn, an = J("lowerleg01", "L"), J("foot", "L"); X, F = subdivide(*select(B1, F1, (w(B1, "thigh_l", "thigh_r", "calf_l", "calf_r", "pelvis", "spine_01") > .5) & (B1[:, 2] > kn[2] - .06) & (B1[:, 2] < zs + .03))[:2]); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 6); X = grow(X, F, .006); add("trousers", "leather", *rim(X, F, .008), .9)
    for s, S in (("l", "L"), ("r", "R")):
        k0, a0 = J("lowerleg01", S), J("foot", S); X, F = subdivide(*select(B1, F1, (w(B1, f"calf_{s}", f"foot_{s}", f"thigh_{s}") > .5) & (B1[:, 2] > .05) & (B1[:, 2] < k0[2] + .20))[:2]); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 9); P = xyz(X); f_ = k0[2] + .045 + .115 * np.clip(1 - np.abs(np.degrees(np.arctan2(P[:, 0] - k0[0], -(P[:, 1] - k0[1])))) / 75, 0, 1) - P[:, 2]; X, F, f_ = clip(X, F, f_); P = xyz(X)
        X = grow(X, F, .013 + .0035 * ridge(60 * P[:, 2] + 2 * noise(P * 3, 6, 2)) * (1 - step(P[:, 2], .10, .19)) + .004 * seam(np.degrees(np.arctan2(P[:, 0] - k0[0], -(P[:, 1] - k0[1]))), 7)); add(f"boot_{s}", "leather", *rim(X, F, .010), (1.0, .95, 1.05)); trim(f"boot_edge_{s}", X, F, .0062, keep=lambda q: q[2] > .25, tint=.42)
        q = B1[(w(B1, f"foot_{s}", f"ball_{s}") > .3) & (B1[:, 2] < .12)][:, :3]; bl = J("toe2-1", S); x_ = unit((bl - a0) * [1, 1, 0]); y_ = np.array([-x_[1], x_[0], 0]); o0 = a0 * [1, 1, 0]; uu, vv = (q - a0) @ x_, (q - a0) @ y_; u0, u1 = uu.min() - .008, uu.max() + .055
        def shoe(n, m):
            R = []
            for t in np.linspace(0, 1, n):
                u = u0 + (u1 - u0) * t; i = np.abs(uu - np.clip(u, uu.min() + .02, uu.max() - .02)) < .022; md, hw = (vv[i].max() + vv[i].min()) / 2, np.ptp(vv[i]) / 2 * 1.02 + .006; tz = min(q[i, 2].max() + .010, .105); toe = np.clip((t - .62) / .38, 0, 1); hw *= (1 - toe ** 1.7 * .93) * (.55 + .45 * min(1, t / .10) ** .5); tz = tz * (1 - .55 * toe); md *= 1 - toe * .7
                R.append([o0 + x_ * u + y_ * (md + hw * np.sign(math.cos(a)) * abs(math.cos(a)) ** .8) + np.array([0, 0, (.020 + (tz - .020) * max(0, math.sin(a)) ** .75) if math.sin(a) > 0 else (.020 if math.sin(a) > -.3 else 0.)]) for a in np.linspace(0, 2 * math.pi, m, endpoint=False)])
            return np.array(R)
        P, F, _ = tube(shoe(33, 24)); k = step((P - a0) @ x_, (bl - a0) @ x_ - .02, (bl - a0) @ x_ + .02); W_ = np.zeros((len(P), nb)); W_[:, c[f"foot_{s}"]] = 1 - k; W_[:, c[f"ball_{s}"]] = k; add(f"shoe_{s}", "leather", np.column_stack([P, W_]), F, np.where(P[:, 2:] < .021, .6, 1.25), tube(shoe(10, 8)))

    # ---- belt, two skirt panels and a long narrow tabard that ends in a point ---------------------------------------------------------------------------------------
    X, F = subdivide(*select(B1, F1, (w(B1, "pelvis", "spine_01", "spine_02", "thigh_l", "thigh_r") > .6) & (np.abs(B1[:, 2] - zs) < .13))[:2]); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 16); z = X[:, 2] - zs + .012; dip = -.055 * np.clip(1 - np.abs(X[:, 0]) / .13, 0, 1) * (X[:, 1] < 0)
    for n_, p_, hw, up, t_ in (("belt", "leather", .030, .015, 1.9), ("belt_edge", "gold", .0055, .021, 1.)):
        for sg in ((0,) if n_ == "belt" else (-1, 1)): a, b, _ = clip(X, F, hw - np.abs(z + .030 - dip * 1. - sg * .030)); a[:, :3] += normals(a, b) * up; add(n_, p_, *rim(a, b, .012), t_)
    q, m = hit((0, -.6, zs - .085), (0, 1, 0)); stone("belt_gem", placed(gem((.038, .062, .026)), np.eye(3), q + [0, -.046, 0]), "pelvis")
    for k, (a0, a1, L) in PANEL.items():
        n = k if k == "tabard" else "skirt_" + k; tab = k == "tabard"; sgn = -1 if k == "fr" else 1
        def panel(u, v):
            v_ = v if sgn > 0 else 1 - v; a = np.radians(a0 + (a1 - a0) * (.5 + (v - .5) * (1 - .10 * u if not tab else 1 - .20 * u))); fl = (.10 if tab else .155) * u ** .8; wv = np.sin(v * 2 * np.pi * (1 if tab else 3.)) * .012 * u; r = np.stack([(.186 + fl * (1 if tab else .85) + wv) * np.sin(a), .010 - (.156 + fl + wv + (.022 if tab else 0)) * np.cos(a)], -1); end = L * (1 - (.34 * np.abs(2 * v - 1) if tab else .46 * v_ ** 1.1)); return np.concatenate([r, (zs - .035 - u * end)[..., None]], -1)
        c_ = hipr((a0 + a1) / 2); P, F, u, v, up, low = sheet(panel, (56, 45), (9, 6 if tab else 9), .008, (c_[0], c_[1], 0)); z1, z2 = sk.head[n + "1"][2], sk.head[n + "2"][2]; k1, k2 = step(P[:, 2], zs - .035, z1 - .03), step(P[:, 2], z2 + .06, z2 - .06); W_ = np.zeros((len(P), nb)); W_[:, c["pelvis"]] = k1 * 0 + (k2 * 0 + step(P[:, 2], z1 - .02, zs - .03)); W_[:, c[n + "1"]] = (1 - W_[:, c["pelvis"]]) * (1 - k2); W_[:, c[n + "2"]] = (1 - W_[:, c["pelvis"]]) * k2
        e = np.minimum(np.minimum(v, 1 - v) * (.10 if tab else .24), (1 - u) * L * .8); band = (e < .012)[:, None]; col = (PALE * (1 - u[:, None]) + LILAC * .8 * u[:, None]) if tab else VIOLET * (1.45 - .9 * u[:, None]); add(n, "gi" if tab else "crimson", np.column_stack([P, W_]), F, np.where(up[:, None] < .5, NIGHT * 1.5, np.where(band, SILVER, col)), low)

    # ---- the mantle ----------------------------------------------------------------------------------------------------------------------------------------------------
    P, F, u, v, up, low = sheet(G, (90, 181), (12, 37), .010, (0, 0, 0)); 
    def hang(P, u, v):
        W = np.zeros((len(P), nb)); side = np.clip((v - .16) / .34, 0, 2); i = np.minimum(side.astype(int), 1); f = side - i; row = np.interp(u, [.02, .16, .34, .46, .64, .76], [0, 1, 1, 2, 2, 3]); j = np.minimum(row.astype(int), 2); g = row - j; r = np.arange(len(P))
        for ch, s in ((i, 1 - f), (i + 1, f)):
            for jj, q in ((j, 1 - g), (j + 1, g)):
                for x in range(3):
                    for y in range(4): k = (ch == x) & (jj == y); W[r[k], c["spine_03"] if y == 0 else c[f"cape_{'lbr'[x]}{y}"]] += (s * q)[k]
        return W
    n_out = np.sign((normals(P, F) * np.stack([P[:, 0], P[:, 1] - .015, 0 * P[:, 0]], 1)).sum(1)); outside = (up > .5) if n_out[up > .5].mean() > 0 else (up < .5); t = u[:, None]; shade = np.where(t < .42, PALE + (LILAC - PALE) * (t / .42), np.where(t < .78, LILAC + (VIOLET - LILAC) * ((t - .42) / .36).clip(0, 1), VIOLET + (NIGHT * 1.6 - VIOLET) * ((t - .78) / .22).clip(0, 1))); add("tail_mantle", "crimson", np.column_stack([P, hang(P, u, v)]), F, np.where(outside[:, None], shade, NIGHT * 1.5 * (1 - t) + VIOLET * 1.15 * t), low); sk.mantle = dict(neck=nk, inside=NIGHT)
    for q, vv_ in enumerate((0., 1.)): uu_ = np.linspace(0, 1, 41); path = G(uu_[None], np.full((1, 41), vv_))[0]; bar(f"mantle_edge{q}", path, .0085, W_=hang(path, uu_, np.full(41, vv_)), side=(0, 1, 0), every=5)

    # ---- yoke on the shoulders, two wings that end in points, the collar behind her head ------------------------------------------------------------------------------
    ok = (w(B1, "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "upperarm_l", "upperarm_r") > .5) & (B1[:, 2] > nk[2] - .32); X, F = subdivide(*select(B1, F1, ok)[:2]); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 45); P = xyz(X); fr = P[:, 1] < nk[1]; edge = np.where(fr, P[:, 2] - (nk[2] - .235) - .72 * np.abs(P[:, 0]), P[:, 2] - (nk[2] - .15)); out_ = .232 - np.abs(P[:, 0]); hole = nk[2] + .012 - .25 * np.maximum(0, nk[1] - P[:, 1]) - P[:, 2]; f_ = np.minimum(np.minimum(edge, out_), hole); X, F, f_ = clip(X, F, f_); X = grow(X, F, .024); a, b = rim(X, F, .014); add("gi_yoke", "wrap", a, b, 1.0); trim("gi_yoke_edge", X, F, .0085, keep=lambda q: q[2] < nk[2] - .045, calm=8)
    in_ = np.where(X[:, 1] < nk[1], X[:, 2] - (nk[2] - .235) - .72 * np.abs(X[:, 0]), X[:, 2] - (nk[2] - .15)) - .034; a, b, _ = clip(X, F, np.where(np.abs(X[:, 0]) < .19, in_, -1)); trim("gi_yoke_line", a, b, .0045, keep=lambda q: q[2] < nk[2] - .05 and abs(q[0]) < .185, calm=8, lift=.002)
    over = BVHTree.FromPolygons([Vector(p) for p in X[:, :3]], F)
    def lies(o, by):          # a wing never sinks into the yoke: where it would, it lies on it
        q = o.reshape(-1, 3); top_ = [over.ray_cast(Vector((*p[:2], nk[2] + .3)), Vector((0, 0, -1)))[0] for p in q]; z_ = np.array([p[2] if t is None or t[2] < p[2] - .12 else max(p[2], t[2] + by) for p, t in zip(q, top_)]).reshape(o.shape[:2])
        for _ in range(3): z_ = np.maximum(z_, (np.roll(z_, 1, 0) * (np.arange(len(z_)) > 0)[:, None] + z_ * (np.arange(len(z_)) == 0)[:, None] + z_) / 2 - .002)
        return np.concatenate([o[..., :2], z_[..., None]], -1)
    for s, sx in (("l", 1), ("r", -1)):
        for lay, (tipx, tipz, wide, drop, col) in enumerate(((.405, sh[2] + .010, .150, .060, VIOLET * 1.25), (.365, sh[2] + .085, .118, .040, PALE))):
            def wing(u, v): x = 2 * v - 1; o = np.stack([(.070 + (tipx - .070) * u) * sx + 0 * v, .012 + .010 * u + x * wide * np.sqrt(np.clip(np.sin(np.pi * np.clip(.22 + .78 * u, 0, 1)), 0, 1)) * (1 - .45 * u), nk[2] - .010 + (1 - lay) * -.012 + (tipz - nk[2] + .01) * u ** (1.25 if lay else 1.1) - (np.abs(x) ** 1.7) * drop * (1 - u) ** .7 * 1.7 + .010 * np.exp(-(x / .10) ** 2)], -1); return lies(o, .034 if lay else .020)
            P, F, u, v, up, low = sheet(wing, (34, 41), (10, 9), .012, (0, 0, 1)); x = np.abs(2 * v - 1); e = (x > .80) | (u > .93); W_ = np.zeros((len(P), nb)); k = step(u, .0, .55) * .75; W_[:, c["spine_03"]] = 1 - k; W_[:, c[f"clavicle_{s}"]] = k; add(f"wing{lay}_{s}", "gi", np.column_stack([P, W_]), F, np.where(up[:, None] < .5, NIGHT * 1.5, np.where(e[:, None], SILVER if lay else VIOLET * .5, col * (1 - .25 * u[:, None]))), low)
    a_ = np.linspace(0, 2 * math.pi, 41); bar("neck_ring", np.stack([.078 * np.sin(a_), nk[1] - .004 - .084 * np.cos(a_), nk[2] + .012 + .014 * np.cos(a_ + math.pi)], 1), .0165, [("spine_03", .5), ("neck_01", .5)], side=(0, 0, 1), every=3, p="wrap", tint=1.6)
    def collar(u, v):
        x = 2 * v - 1; a = x * math.radians(118); peak = 1 - np.abs(x); hgt = .150 + .205 * np.clip(peak, 0, 1) ** .85 - .045 * np.abs(np.sin(x * math.pi * 1.5)); r = .080 + (.122 + .016 * np.sin(np.abs(a)) ** 2) * u ** 1.15 + .035 * u ** 2; q = np.stack([-np.sin(a) * r * 1.04, .012 + np.cos(a) * r * 1.08 + .050 * u ** 1.5 * np.cos(a / 2), nk[2] - .030 + .010 * np.cos(a) + hgt * u], -1); return q
    P, F, u, v, up, low = sheet(collar, (40, 121), (7, 23), .009, (0, 1, 0)); x = 2 * v - 1; ray_ = (np.abs(((v * 12) % 1) - .5) < .035 + .03 * u) & (u > .16); e = (u > .955); inner = up < .5; W_ = np.zeros((len(P), nb)); W_[:, c["spine_03"]] = .8; W_[:, c["neck_01"]] = .2; add("collar", "crimson", np.column_stack([P, W_]), F, np.where(e[:, None], SILVER, np.where(inner[:, None], np.where(ray_[:, None], VIOLET * 2.2, NIGHT * (1.2 + 1.6 * u[:, None])), PALE * (1 - .3 * u[:, None]))), low)
    vv_ = np.linspace(0, 1, 67); path = collar(np.ones((1, 67)), vv_[None])[0]; bar("collar_edge", path, .0085, [("spine_03", .8), ("neck_01", .2)], side=(0, 0, 1), every=3)
    q, m = hit((0, -.6, nk[2] - .115), (0, 1, 0)); stone("yoke_gem", placed(gem((.040, .066, .030)), frame((1, 0, 0), (0, .30, 1))[:, [0, 2, 1]] * [1, -1, 1], q + [0, -.034, 0]), "spine_03")

    prism(sk, stone); hair(sk, add, tree, ctr, B1, F1, w); circlet(sk, add, bar, stone, placed, tree, ctr); return sk, parts

def prism(sk, stone):
    """The broken prism: three long shards round a thread of light, and two splinters that never found their way back."""
    for k in range(3): P, F, low = shard(k, .150, SPAN, TOPS[k], .012, seed=3); stone(f"prism_{'abc'[k]}", (P + PRISM, F, (low[0] + PRISM, *low[1:])), f"shard_{'abc'[k]}")
    ringed = lambda z, r: [np.array([math.cos(a) * r, math.sin(a) * r, z]) for a in np.radians((30, 150, 270))]; a, b, d = ringed(-.22, .003), ringed(-.04, .024), ringed(.20, .003); P, F, low = cut([a[::-1], d] + [[p[i], p[(i + 1) % 3], q[(i + 1) % 3], q[i]] for p, q in ((a, b), (b, d)) for i in range(3)]); stone("prism_core", (P + PRISM, F, (low[0] + PRISM, *low[1:])), "prism", "ember")
    for i, (o, s, b) in enumerate((((.185, .02, .20), .060, "a"), ((-.15, .05, -.18), .045, "b"))):
        v = [np.array(x, float) * s for x in ((0, 0, 1.5), (.55, 0, 0), (-.3, .5, .1), (-.3, -.5, -.1), (0, 0, -1.2))]; P, F, low = cut([[v[0], v[i_], v[j]] for i_, j in ((1, 2), (2, 3), (3, 1))] + [[v[4], v[j], v[i_]] for i_, j in ((1, 2), (2, 3), (3, 1))], 2); stone(f"prism_chip{i}", (P + PRISM + o, F, (low[0] + PRISM + o, *low[1:])), "prism")

def unit_rows(q): return q / np.linalg.norm(q, axis=-1, keepdims=True).clip(1e-9)
def hairline(az): return HS * np.interp(np.abs(az), [0, 30, 55, 75, 95, 125, 180], [.064, .060, .044, .012, -.004, -.050, -.070])

def hair(sk, add, tree, ctr, B1, F1, w):
    """A sharp wedge: parted on her left, combed smooth over the skull, cut on one slant from the nape to a point beside her jaw."""
    rng = np.random.default_rng(23); X, F, _ = select(B1, F1, w(B1, "Head") > .6); q = X[:, :3] - ctr; az = np.degrees(np.arctan2(q[:, 0], -q[:, 1])); a, b, u = clip(X, F, q[:, 2] - hairline(az)); a = grow(a, b, .001 + .010 * step(u, .004, .05)); add("scalp", "hair", a, b, (.80 * np.ones(3)) * [.9, .84, 1.])
    def skull(d, lift): r = tree.ray_cast(Vector(ctr), Vector(unit(d))); return np.array(r[0]) + unit(d) * lift
    def strand(path, ups, wide, thick, tone, seed, lay):
        g = np.random.default_rng(seed); n0 = len(path); t0 = np.linspace(0, 1, n0); f1, f2 = g.uniform(0, 6, 2)
        def rows(n, xs, fine):
            t = np.linspace(0, 1, n); I = lambda q: np.stack([np.interp(t, t0, q[:, k]) for k in range(3)], 1); p, o = I(path), I(ups)
            if fine: p[1:-1] = smooth(p, np.array([(i, j) for i in range(n) for j in (i - 1, i + 1) if 0 <= j < n]), 3)[1:-1]
            T = np.gradient(p, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); s = np.cross(o, T); s /= np.linalg.norm(s, axis=1, keepdims=True); o = np.cross(T, s); w_, h_ = np.interp(t, t0, wide), np.interp(t, t0, thick); x = np.asarray(xs); comb = (.10 * np.cos(5 * np.pi * x + f1) + .07 * np.cos(11 * np.pi * x + f2)) * fine; up = np.sqrt(np.clip(1 - x ** 2, 0, 1)) * (1 + comb)
            top = p[:, None] + s[:, None] * (x[None] * w_[:, None])[..., None] + o[:, None] * (up[None] * h_[:, None])[..., None]; low = p[:, None] + s[:, None] * (x[None] * w_[:, None] * .98)[..., None] - o[:, None] * (.35 * h_[:, None, None]); return np.concatenate([top, low[:, ::-1] if fine else low[:, [-1, 0]]], 1), t, x
        R, t, x = rows(25, np.linspace(-1, 1, 21), 1.); P, F, _ = tube(R); xx = np.concatenate([x, x[::-1]]); c_ = .84 + .16 * np.cos(5 * np.pi * xx + f1) + .10 * np.cos(11 * np.pi * xx + f2) - .38 * (np.abs(xx) > .90); c_[21:] *= .45; sheen = .80 + .42 * np.exp(-((t - .34) / .13) ** 2) - .22 * step(t, .55, 1.); T_ = (tone * sheen[:, None] * c_[None]).reshape(-1, 1) * np.where(np.repeat(t, 42)[:, None] > .80, np.array([.55, .30, 1.05]), np.array([1.04, .98, 1.10])); r, *_ = rows(*((16, (-1, -.55, 0, .55, 1)) if lay else (8, (-1, 0, 1))), 0.); keep = tube(r); add("lock_wedge", "hair", np.column_stack([P, sk.rigid(len(P), "Head")]), F, T_, keep)
    def hem(az, sg): return HS * (np.interp(az, [48, 75, 110, 150, 180], [-.188, -.160, -.104, -.070, -.060]) - (.034 if sg < 0 else 0) * np.interp(az, [48, 120], [1, 0]))          # longest beside the jaw, short at the nape
    part_x = .030 * HS; nu, nv = 25, 61; locks = 8
    for sg in (1, -1):          # one smooth sheet on each side of the parting, so that nothing overlaps on the crown
        way = np.zeros((nu, nv, 3))
        for i, f in enumerate(np.linspace(0, 1, nv)):
            az = 50 + 134 * f ** .92; s_ = (1 - f) ** 1.1; start = unit((part_x - sg * .004, -.092 * HS * (s_ * 1.75 - .75), .088 * HS + .012 * HS * math.sin(math.pi * s_))); start = unit(start + np.array([0, -.05, -.10]) * max(0, 1 - f * 9)); e = math.radians(az); side = unit((sg * math.sin(e), -math.cos(e), .10)); an = math.acos(np.clip(start @ side, -1, 1)); out = np.array([side[0], side[1], 0]) / math.hypot(side[0], side[1]); o = None
            for j, u in enumerate(np.linspace(0, 1, nu)):
                if u <= .5: t = u * 2; d = unit((start * math.sin((1 - t) * an) + side * math.sin(t * an)) / math.sin(an)); o = way[j, i] = skull(d, HS * (.010 + .016 * math.sin(math.pi / 2 * min(1, t * 1.6))))
                else: t = u * 2 - 1; hz = ctr[2] + hem(az, sg); way[j, i] = [*(o + out * HS * (.050 + .030 * math.sin(e) ** 2) * (1 - .62 * float(step(az, 72, 118))) * t ** 1.25)[:2], o[2] + (hz - o[2]) * t]
        for _ in range(4): way[:, 1:-1] = way[:, 1:-1] * .5 + (way[:, 2:] + way[:, :-2]) * .25; way[1:-1] = way[1:-1] * .5 + (way[2:] + way[:-2]) * .25
        def at(u, v): x, y = u * (nu - 1), v * (nv - 1); i, j = np.minimum(x.astype(int), nu - 2), np.minimum(y.astype(int), nv - 2); a, b = (x - i)[..., None], (y - j)[..., None]; return (way[i, j] * (1 - a) + way[i + 1, j] * a) * (1 - b) + (way[i, j + 1] * (1 - a) + way[i + 1, j + 1] * a) * b
        cell = lambda v: np.abs(((v * locks) % 1) - .5) * 2          # 0 in the middle of a lock, 1 between two
        def G(u, v): R = at(u, v); R = R + unit_rows(R - ctr) * (.010 * HS * np.sqrt(np.clip(1 - cell(v) ** 2, 0, 1)) * step(u, .10, .6))[..., None]; R[..., 2] += .022 * HS * cell(v) * np.clip((u - .72) / .28, 0, 1); return R
        def fine(u, v): R = G(u, v); wob = v * locks + .06 * np.sin(5 * u + 3); return R + unit_rows(R - ctr) * (HS * (.0011 * np.cos(2 * np.pi * wob * 5) + .0007 * np.cos(2 * np.pi * wob * 13 + 1) - .0045 * np.exp(-((1 - cell(v)) / .10) ** 2) * step(u, .05, .3)))[..., None]
        P, F, u, v, up, _ = sheet(fine, (70, 241), (3, 3), .011, (sg * .8, 0, .6)); *_, low = sheet(G, (3, 3), (21, 4 * locks + 1), .011, (sg * .8, 0, .6)); n = int(round(up.sum() / 70)); wob = v * locks + .06 * np.sin(5 * u + 3); tone = (.86 + .10 * np.cos(2 * np.pi * wob * 5) + .06 * np.cos(2 * np.pi * wob * 13 + 1) - .42 * np.exp(-((1 - cell(v)) / .10) ** 2)) * (.82 + .34 * np.exp(-((u - .36) / .13) ** 2) - .10 * step(u, .6, 1.)) * np.where(up > .5, 1, .40); tip = step(u - .10 * (1 - cell(v)), .70, .92)[:, None]
        add("lock_wedge", "hair", np.column_stack([P, sk.rigid(len(P), "Head")]), F, tone[:, None] * (np.array([1.04, .98, 1.10]) * (1 - tip) + np.array([.55, .30, 1.05]) * tip), low)
        for f, more, wd in ((.02, .022, .030), (.20, .012, .034), (.47, .010, .034)):          # three loose ones on top, so that it does not look like a helmet
            t = np.linspace(.12, 1, 13); q = at(t, np.full(13, f)); q = q + unit_rows(q - ctr) * (HS * (-.010 + .019 * np.sin(math.pi / 2 * np.clip((t - .12) * 2.2, 0, 1))))[:, None]; q[:, 2] -= more * HS * step(t, .6, 1); strand(q, unit_rows(q - ctr + [0, 0, .02]), wd * HS * np.interp(t, [.12, .3, .6, .9, 1], [.02, .60, 1., .80, .12]), .0085 * HS * np.interp(t, [.12, .3, .9, 1], [.10, .8, 1., .4]), 1.05, int(100 * f) + sg, 1)

def circlet(sk, add, bar, stone, placed, tree, ctr):
    """A thin silver line that comes down to a point between the brows, with a small stone."""
    pts = []
    for az in np.linspace(-26, 26, 33): e = math.radians(az); z = np.interp(abs(az), [0, 9, 40, 84], [.034, .043, .050, .050]) * HS; d = unit((math.sin(e) * .09, -math.cos(e) * .09, z)); r = np.array(tree.ray_cast(Vector(ctr), Vector(d))[0]); pts.append(r + d * .003)
    bar("circlet", pts, .0052, "Head", side=(0, 0, 1), every=2); stone("circlet_gem", placed(gem((.0125, .021, .011)), np.eye(3), pts[16] + [0, -.002, -.004]), "Head")

def paint_skin(P, C, sk): return face.paint(P / HS, C, {k: v / HS for k, v in sk.face.items()})          # its sizes are those of a head of true size

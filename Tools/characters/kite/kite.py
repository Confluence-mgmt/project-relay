"""Kite, from SPEC 14 and 36: a lean archer, an asymmetrical short cape, a tall recurved bow. The idea is the red kite, the bird she is named
after: a mantle of feathers on the bow shoulder, a forked tail behind, the dark stroke of a falcon under the eyes.
build() returns (skeleton, parts) as heroes/jinwoo.py explains. Her bow is part of her: bones bow, bow_up1-2, bow_lo1-2, string_up, string_lo."""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from factory.human import Human, exaggerate, neighbours, smooth
from factory.shapes import *
from heroes.jinwoo import outward, ridge, strip
from kite import face, look
from kite.rig import Rig, curl, frame, unit

M = "macrodetails/"; U = "female-young-averagemuscle-averageweight"
BODY = {M + "caucasian-female-young": .45, M + "african-female-young": .25, M + "asian-female-young": .30, M + f"universal-{U}": .55, M + "universal-female-young-maxmuscle-minweight": .45,
        M + f"proportions/{U}-idealproportions": .9, M + f"height/{U}-maxheight": .40, f"breast/{U}-mincup-averagefirmness": .55, "torso/torso-vshape-incr": .30, "measure/measure-waist-circ-decr": .35, "measure/measure-shoulder-dist-incr": .30,
        "armslegs/l-upperarm-shoulder-muscle-incr": .35, "armslegs/l-lowerarm-muscle-incr": .40, "armslegs/l-upperleg-muscle-incr": .35, "armslegs/upperlegs-height-incr": .30, "armslegs/lowerlegs-height-incr": .45, "armslegs/l-hand-scale-incr": .35, "neck/neck-scale-vert-incr": .2,
        "head/head-oval": .35, "head/head-fat-decr": .35, "chin/chin-triangle": .30, "chin/chin-width-decr": .25, "chin/chin-prominent-incr": .15, "cheek/l-cheek-bones-incr": .80, "cheek/l-cheek-volume-decr": .45, "chin/chin-bones-incr": .30,
        "eyebrows/eyebrows-angle-down": .35, "eyebrows/eyebrows-trans-down": .30, "expression/units/caucasian/eyebrows-left-down": .30, "expression/units/caucasian/eyebrows-right-down": .30, "eyes/l-eye-scale-incr": 1.10, "eyes/l-eye-height1-incr": .25, "eyes/l-eye-height2-incr": .40, "eyes/l-eye-height3-incr": .30, "eyes/l-eye-corner2-up": .65, "eyes/l-eye-bag-decr": .6,
        "nose/nose-width1-decr": .3, "nose/nose-width2-decr": .4, "nose/nose-width3-decr": .5, "nose/nose-volume-decr": .4, "nose/nose-scale-horiz-decr": .2, "nose/nose-point-up": .15, "mouth/mouth-lowerlip-volume-incr": .55, "mouth/mouth-upperlip-volume-incr": .50, "mouth/mouth-cupidsbow-incr": .4}
SIZE = .918          # 1.81 metres. Jinwoo has 1.92
HEAD, HAND, BOOT = 1.32, 1.22, 1.20          # larger than life where our camera looks from above
HS = HEAD * SIZE / 1.037          # the head against the one the sizes below were found on
GRIP = {2: (52, 72, 40), 3: (56, 74, 40), 4: (60, 72, 40), 5: (64, 70, 40), 1: (28, 30, 25)}          # round the bow
HOOK = {2: (6, 88, 62), 3: (4, 90, 64), 4: (8, 90, 62), 5: (74, 88, 50), 1: (42, 46, 40)}          # three fingers on the string


def feather(base, along, out, L, w, bend=.18, sweep_=0., n=9, fine=False):
    """One feather: a leaf with a quill, bent. Returns (points, faces, light version, t along it, x across it)."""
    x = unit(along); o = unit(np.asarray(out, float) - x * (x @ np.asarray(out, float))); s = np.cross(x, o); t = np.linspace(0, 1, n); path = np.array([base + x * L * a + o * (-bend * L * a * a) + s * sweep_ * L * a * a for a in t])
    wide = w * np.clip(np.sin(np.pi * np.clip(t * .92 + .05, 0, 1)) ** .60, .08, None) * (1 - .55 * t ** 5); T = np.gradient(path, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); O = o - T * (T @ o)[:, None]; O /= np.linalg.norm(O, axis=1, keepdims=True); S_ = np.cross(T, O)
    sec = [(-1, -.10), (-.55, .10), (-.10, .15), (0, .34), (.10, .15), (.55, .10), (1, -.10), (0, -.12)]; P = np.array([p + s_ * a * q + o_ * b * w * .46 * (1 - .4 * u) for p, s_, o_, q, u in zip(path, S_, O, wide, t) for a, b in sec]); m = len(sec)
    F = [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m)] + [list(range(m))[::-1], list(range((n - 1) * m, n * m))]
    light = strip(P.reshape(n, m, 3)[list(range(n)) if fine else [0, 2, 5, 7, 8]][:, [0, 1, 3, 5, 6, 7] if fine else [0, 3, 6, 7]]); P, F = outward(P, F); return P, F, light, np.repeat(t, m), np.tile([a for a, _ in sec], n)

def great_feather(base, along, out, L, w, bend=.2, seed=0):
    """A large feather for places the eye goes to: quill, barbs, two splits in the edge, a dark rim that parts it from the next one. Returns points, faces, light version, tint."""
    x = unit(along); o = unit(np.asarray(out, float) - x * (x @ np.asarray(out, float))); s = np.cross(x, o); n, xs = 41, np.linspace(-1, 1, 17); t = np.linspace(0, 1, n); m = len(xs); r = np.random.default_rng(seed); path = np.array([base + x * L * a + o * (-bend * L * a * a) for a in t]); D = np.gradient(path, axis=0); D /= np.linalg.norm(D, axis=1, keepdims=True); O = o - D * (D @ o)[:, None]; O /= np.linalg.norm(O, axis=1, keepdims=True); S_ = np.cross(D, O)
    wide = w * np.sin(np.pi * np.clip(t * .90 + .06, 0, 1)) ** .62 * (1 - .50 * t ** 6); cut_ = np.ones((n, 2))
    for k in (0, 1): c0 = r.uniform(.50, .78); cut_[:, k] -= .15 * np.exp(-((t - c0) / .016) ** 2) * (t < c0 + .004) + .08 * np.exp(-((t - c0 + .22) / .014) ** 2)
    X = np.broadcast_to(xs, (n, m)); Tt = np.broadcast_to(t[:, None], (n, m)); W_ = wide[:, None] * np.where(X < 0, cut_[:, :1], cut_[:, 1:]); barb = np.sin(2 * np.pi * (Tt * L / .013 - np.abs(X) * W_ / .017)); up = .26 * wide[:, None] * (1 - X ** 2) + .0022 * barb * (np.abs(X) > .08) + .0055 * np.exp(-(X / .07) ** 2) * (1 - .6 * Tt)
    top = path[:, None] + S_[:, None] * (X * W_)[..., None] + O[:, None] * up[..., None]; low_ = top - O[:, None] * (.0045 + .10 * wide[:, None] * (1 - X ** 2))[..., None]; P = np.concatenate([top.reshape(-1, 3), low_.reshape(-1, 3)]); k = n * m; F = [[i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j] for i in range(n - 1) for j in range(m - 1)]; edge = _open(F); F = F + [[q + k for q in f[::-1]] for f in F] + [[j, i, i + k, j + k] for i, j in edge]
    T = (.72 + .42 * Tt ** .8) * (1 - .13 * (barb < -.2)) * np.where(np.abs(X) < .07, 1.35, 1.); T = T[..., None] * np.ones(3); T = np.where((Tt > .87)[..., None], np.array((1.05, 2.1, 13.)), T); T = np.where(((np.abs(X) > .90) | (np.abs(Tt - .86) < .016))[..., None], T * np.array((.34, .20, .5)), T); T = np.concatenate([T.reshape(-1, 3), T.reshape(-1, 3) * .75])
    rows = np.concatenate([top[::4][:, [0, 3, 6, 8, 10, 13, 16]], low_[::4][:, [8]]], 1); l_ = strip(rows); P2, F2 = outward(P, F); return P2, F2, l_, T

def grown_hand(h, S):
    w = h.joint(f"wrist.{S}____head"); k = np.zeros(len(h.v))
    for b, (i, x) in h.weights.items():
        if b.endswith("." + S) and b.startswith(("wrist", "metacarpal", "finger")): k[i] += x
    for b, i in h.joint_ids.items():
        if f".{S}_" in b and b.startswith(("metacarpal", "finger")): k[i] = 1.
    h.v = h.v + (h.v - w) * (HAND - 1) * k.clip(0, 1)[:, None]

def build():
    h = Human(BODY); h.v = h.v * SIZE; base, F0, UV0, ids = h.part("body"); top = base[:, 2].max(); h.v[ids] = exaggerate(base, F0, np.where(base[:, 2] > top - .28, .05, .55))
    hands = {"L": curl(h, "L", GRIP), "R": curl(h, "R", HOOK)}; [grown_hand(h, S) for S in "LR"]; face.sculpt(h); neck = h.joint("neck03____head"); zs = h.joint("spine04____head")[2] - .01; nk = h.joint("neck01____head")
    J = lambda n, S: h.joint(f"{n}.{S}____head")
    # ---- the bow stands in her left hand from the start: A where the arrow points, V its upper limb, Q across
    g = hands["L"]; V = g["across"]; A = unit(g["fwd"] - V * (V @ g["fwd"])); Q = np.cross(A, V); grip = (J("finger3-1", "L") + J("finger3-2", "L") + J("finger3-3", "L")) / 3 * .55 + (J("finger3-1", "L") * .45) + g["palm"] * .008
    prof = [(0, .012), (.10, .020), (.20, .012), (.32, -.028), (.46, -.082), (.58, -.110), (.68, -.092), (.76, -.045), (.81, .006)]          # the recurve: height over the grip, forward
    limb = lambda z: np.interp(z, *zip(*prof)); tipz = .79; at_ = lambda z, s=1, f=0.: grip + V * s * z + A * (limb(z) + f); BRACE = .175; nock = grip - A * BRACE
    chains = [("bow", "hand_l", grip)] + [(f"bow_{k}{i}", "bow" if i == 1 else f"bow_{k}1", at_(z, s)) for k, s in (("up", 1), ("lo", -1)) for i, z in ((1, .15), (2, .42))] + [(f"string_{k}", f"bow_{k}2", at_(tipz, s, -.014)) for k, s in (("up", 1), ("lo", -1))]
    gr = hands["R"]; Vr = gr["across"]; Ar = unit(gr["fwd"] - Vr * (Vr @ gr["fwd"])); hook = (J("finger2-2", "R") + J("finger3-2", "R") + J("finger4-2", "R") + J("finger2-3", "R") + J("finger3-3", "R") + J("finger4-3", "R")) / 6 + gr["palm"] * .004 - gr["fwd"] * .010          # in the crook of the three fingers
    sh, el = J("upperarm01", "L"), J("lowerarm01", "L"); hip = J("upperleg01", "L")
    CL = [(.120, .150, sh[2] - .05), (.165, .185, sh[2] - .30), (.205, .215, sh[2] - .54)]; CR = [(-.080, .150, sh[2] - .06), (-.125, .185, sh[2] - .30), (-.165, .210, sh[2] - .52)]
    chains += [(f"cape_{k}{i + 1}", "spine_03" if i == 0 else f"cape_{k}{i}", p) for k, c_ in (("l", CL), ("r", CR)) for i, p in enumerate(c_)]
    PANEL = {"fl": (-26, 34, .36, "spike"), "sl": (52, 112, .30, "slant"), "b": (142, 218, .34, "spike")}
    chains += [(f"skirt_{k}{i}", "pelvis" if i == 1 else f"skirt_{k}1", (.15 * math.sin(math.radians((a + b) / 2)), -.15 * math.cos(math.radians((a + b) / 2)), zs - .07 - .16 * (i - 1))) for k, (a, b, *_) in PANEL.items() for i in (1, 2)]
    chains += [("arrow", "hand_r", hook), ("quiver", "pelvis", (-.150, .095, zs - .03)), ("hair_1", "Head", (0, .12, top - .02)), ("hair_2", "hair_1", (0, .25, top - .16)), ("hair_3", "hair_2", (0, .26, top - .38))]
    sk = Rig(h, chains); sk.bowframe = np.stack([A, V, Q], 1); sk.handframe = np.stack([Ar, Vr, np.cross(Ar, Vr)], 1); sk.arrow, sk.rest = Ar, grip + V * .046 - Q * .020; sk.nock, sk.hook, sk.fist = nock, hook, {"l": grip, "r": hook}; c = sk.col; W = sk.W
    wh = W[:, c["Head"]].copy(); h.v = neck + (h.v - neck) * (1 + (HEAD - 1) * wh[:, None]); sk.head["Head"] = h.joint("head____head")
    for q in h.groups:
        if "eye" in q and "joint" not in q: i = h.verts(q); h.v[i] = neck + (h.v[i] - neck) * HEAD if wh[i].max() < .5 else h.v[i]; sk.W[i] = sk.rigid(len(i), "Head")
    Wb = sk.W[ids]; Eb = neighbours(len(ids), F0); near_ = np.minimum(np.linalg.norm(h.v[ids] - J("upperarm01", "L"), axis=1), np.linalg.norm(h.v[ids] - J("upperarm01", "R"), axis=1)); k_ = (1 - step(near_, .07, .17))[:, None]; sk.W[ids] = Wb = Wb * (1 - k_) + smooth(Wb, Eb, 7) * k_          # a shoulder turns as one round mass
    B0 = np.column_stack([h.v[ids], sk.W[ids]]); B1, F1 = subdivide(B0, F0); w = lambda X, *b: sum(X[:, 3 + c[n]] for n in b); arm_planes(B1, F1, h, w); xyz = lambda X: X[:, :3]; tree = BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], F1); parts = []; nb = len(sk.names); trunk = BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], [f for f in F1 if w(B1[f], "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "hand_l", "hand_r").max() < .3])
    def add(name, p, X, F, tint=None, low=None): parts.append((name, p, X, F, np.ones((len(X), 3)) if tint is None else tint, low))
    def rigid(name, p, P, F, bone, tint=None, low=None): P, F = outward(P, F); add(name, p, np.column_stack([P, sk.rigid(len(P), bone)]), F, tint, low)
    def near(P):
        """Bone weights of the skin that is nearest."""
        out = np.zeros((len(P), nb))
        for i, p in enumerate(P):
            f = F1[tree.find_nearest(Vector(p))[2]]; d = 1 / (np.linalg.norm(B1[f, :3] - p, axis=1) + 1e-4); out[i] = (B1[f, 3:] * d[:, None]).sum(0) / d.sum()
        return out
    def hit(o, d, tree=trunk): r = tree.ray_cast(Vector(o), Vector(unit(d))); return (np.array(r[0]), np.array(r[1])) if r[0] is not None else (None, None)
    def tone(X, k, F_=None): return np.ones((len(X), 3)) * k
    def pipe(name, p, path, r, bone=None, n=8, W_=None, light=2, tint=None):
        path = np.asarray(path, float); r = np.broadcast_to(np.asarray(r, float), len(path)); P, F = sweep(path, (.13, .21, .97), r, r, [(math.cos(t), math.sin(t)) for t in np.linspace(0, 2 * math.pi, n, endpoint=False)]); k = list(range(0, len(path), light)); k += [] if k[-1] == len(path) - 1 else [len(path) - 1]; low = strip(P.reshape(len(path), n, 3)[k][:, ::2]); P, F = outward(P, F); X = np.column_stack([P, sk.rigid(len(P), bone) if bone else np.repeat(W_, n, 0)]); add(name, p, X, F, None if tint is None else tone(X, tint), low)

    # ---- skin: face, neck, the bare upper arms -----------------------------------------------------------------------------------------------------
    armd = {S: unit(J("lowerarm01", S) - J("upperarm01", S)) for S in "LR"}; along = lambda P, S: (P - J("upperarm01", S)) @ armd[S] / np.linalg.norm(J("lowerarm01", S) - J("upperarm01", S))
    bare = lambda X: ((X[:, 2] > nk[2] - .085) | (w(X, "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r") > .25)) & (w(X, "hand_l", "hand_r") < .05) & ~((w(X, "lowerarm_l", "lowerarm_r") > .55))
    X, F, _ = select(B1, F1, bare(B1)); P = xyz(X); d_ = ((P - smooth(P, neighbours(len(P), F), 20)) * normals(X, F)).sum(1) / .0045; d_ = np.clip(d_, -1, 1) * (1 - np.clip(w(X, "Head"), 0, 1)); T = np.ones((len(X), 3)) * (1 + np.clip(-d_, 0, 1)[:, None] * (np.array((.52, .35, .31)) - 1)) * (1 + np.clip(d_, 0, 1)[:, None] * (np.array((1.26, 1.18, 1.10)) - 1)); b_ = bare(B0); keep = [i for i, f in enumerate(F0) if all(b_[j] for j in f)]
    add("skin", "skin", X, F, T, (B1[:len(B0), :3], [F0[i] for i in keep], [UV0[i] for i in keep]))
    for s in "lr":
        X, F, _, i = h.part(f"helper-{s}-eye"); X, F = subdivide(np.column_stack([X, sk.rigid(len(X), "Head")]), F, 2); P = xyz(X); e = P.mean(0); r = (P[:, 1].max() - P[:, 1].min()) / 2; q = (P - e) / r; d = np.hypot(q[:, 0] + (.08 if s == "l" else -.08), q[:, 2] - .05); t = np.ones((len(P), 3)) * [.92, .89, .86]; f = q[:, 1] < 0
        ir = (d < .56) & f; t[ir] = np.array([.62, .34, .05]) * (.50 + 1.0 * (d[ir] / .56)[:, None]); t[(d < .25) & f] = .010; t[(d > .49) & (d < .58) & f] = (.07, .030, .010); t[(np.hypot(q[:, 0] + .17, q[:, 2] - .27) < .10) & f] = 1.9; t *= (1 - .50 * step(q[:, 2], .25, .75))[:, None]; add(f"eye_{s}", "eye", X, F, t)          # amber, like the bird's
        for k in sorted((1, 2), key=lambda k: h.v[h.verts(f"helper-{s}-eyelashes-{k}"), 2].mean())[1:]: X, F, _, i = h.part(f"helper-{s}-eyelashes-{k}"); add(f"lash_{s}{k}", "ink", np.column_stack([X, sk.rigid(len(X), "Head")]), F)
    hv = h.v[h.verts("body")]; hv = hv[sk.W[h.verts("body"), c["Head"]] > .8]; ctr = np.array([0, (hv[:, 1].min() + hv[:, 1].max()) / 2 + .012 * HS, hv[:, 2].max() - .098 * HS]); sk.face = face.marks(h) | {"hair": ctr}

    # ---- tunic: ivory hide, closed on a slant, a stiff collar, quilted lines ------------------------------------------------------------------------
    X, F = subdivide(*select(B1, F1, (w(B1, "pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "upperarm_l", "upperarm_r") > .5) & (B1[:, 2] > zs - .10))[:2]); E_ = neighbours(len(X), F); k = step(X[:, 2], zs + .10, zs + .16)[:, None]; X[:, :3] = X[:, :3] * (.45 - .35 * k) + smooth(X[:, :3], E_, 14) * .55 * (1 - k) + smooth(X[:, :3], E_, 70) * .90 * k; X = grow(X, F, .006 * k[:, 0]); P = xyz(X)          # hide lies smooth over the chest
    arm = np.minimum(-.012 - (np.column_stack([np.abs(P[:, 0]), P[:, 1:]]) - sh) @ unit((1, 0, .22)), 1); hole = np.where(P[:, 2] > nk[2] - .06, np.hypot(P[:, 0], (P[:, 1] - nk[1] - .002) * .95) - .058 - .10 * np.maximum(0, nk[2] + .01 - P[:, 2]), 1.)
    X = np.column_stack([X, arm, hole]); X, F, _ = clip(X, F, np.minimum(arm, hole)); arm, hole = X[:, -2:].T; X = X[:, :-2]; P = xyz(X); lap = P[:, 0] + .052 - .55 * (P[:, 2] - zs - .16) - .9 * np.maximum(0, P[:, 2] - zs - .30) ** 2; front = P[:, 1] < nk[1]          # the slanted edge, from her right hip to her left shoulder
    seam = lambda q, a: np.exp(-(q / a) ** 2); over = step(lap, 0, .004) * front; low_ = 1 - step(P[:, 2], zs + .03, zs + .22); hem = 1 - step(arm, .012, .015); quilt = seam(np.abs(np.sin((P[:, 2] + .5 * np.abs(P[:, 0])) * 52)), .16) * (1 - over) + seam(np.abs(np.sin((P[:, 0] * .9 + P[:, 2] * .55) * 60)), .10) * over * .5
    X = grow(X, F, .007 + .0055 * over + .004 * seam(lap - .006, .005) * front + .009 * hem + .0022 * ridge(30 * P[:, 2] + 26 * np.abs(P[:, 0]) + 2.0 * noise(P * 3, 3, 2)) * low_ + .0012 * noise(P * 5, 7)); T = np.ones((len(X), 3)) * (1 - .0 * quilt[:, None]) * np.where((over > .5)[:, None], 1., (.86, .82, .80)); a, b = rim(X, F, .010); add("gi", "gi", a, b, np.concatenate([T, np.ones((len(a) - len(X), 3))]))
    Y = np.column_stack([X, lap, arm, hole]); front = Y[:, 1] < nk[1]; cz = zs + .205 - .050 * np.exp(-(Y[:, 0] / .050) ** 2) + .16 * np.abs(Y[:, 0]) - Y[:, 2]
    for n_, p_, f_, up in (("gi_lap", "crimson", np.where(front & (cz < 0), .0105 - np.abs(lap - .008), -1), .006), ("gi_corset", "leather", np.where(cz > 0, cz, -1), .0075), ("gi_rib", "gold", np.where(cz > .012, .0042 - np.abs((np.abs(np.degrees(np.arctan2(Y[:, 0], -(Y[:, 1] - nk[1] - .01)))) + 17) % 34 - 17) * .0024, -1), .0125), ("gi_corset_edge", "gold", .0075 - np.abs(cz - .004), .0135), ("gi_arm", "crimson", .0125 - np.abs(arm - .0125), .0095), ("gi_arm_edge", "gold", .0036 - np.abs(arm - .0275), .0050), ("gi_neck", "gold", .0070 - np.abs(hole - .007), .006)): a, b, _ = clip(Y, F, f_); a[:, :3] += normals(a, b) * up; a, b = rim(a[:, :-3], b, .007 + .5 * up); add(n_, p_, a, b, tone(a, (1.9, 1.62, 1.66) if p_ == "leather" else 1.))

    # ---- legs: plum trousers, boots over the knee ------------------------------------------------------------------------------------------------------
    kn, an = J("lowerleg01", "L"), J("foot", "L"); top_ = kn[2] + .105; leg = lambda X: w(X, "thigh_l", "thigh_r", "calf_l", "calf_r", "pelvis", "spine_01")
    X, F = subdivide(*select(B1, F1, (leg(B1) > .5) & (B1[:, 2] > top_ - .09) & (B1[:, 2] < zs + .03))[:2]); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 5); P = xyz(X); fold = np.exp(-((P[:, 2] - hip[2] + .07) / .09) ** 2) + .35; side = seam(np.abs(P[:, 1] - .005) - .0, .006) * (np.abs(P[:, 0]) > .11)
    X = grow(X, F, .006 + .0050 * fold * ridge(50 * P[:, 2] + 13 * np.abs(P[:, 0]) + 3 * noise(P * 3, 31, 2)) + .003 * side); X, F = rim(X, F, .008); add("trousers", "leather", X, F, tone(X, 1.) * (1.00, .90, .92))
    for s, S in (("l", "L"), ("r", "R")):
        k0 = J("lowerleg01", S); X, F, _ = select(B1, F1, (w(B1, f"calf_{s}", f"foot_{s}", f"thigh_{s}") > .5) & (B1[:, 2] > .050) & (B1[:, 2] < top_ + .08)); X, F = subdivide(X, F); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 7); P = xyz(X); tp = top_ + .050 * step(-(P[:, 1] - k0[1]), -.03, .06) - P[:, 2]; X, F, tp = clip(X, F, tp); P = xyz(X)
        cuff = 1 - step(tp, .040, .045); kz = P[:, 2] - k0[2]; back = step(P[:, 1] - k0[1], -.01, .04); X = grow(X, F, .018 + .010 * cuff + .0065 * (1 - cuff) * np.exp(-(kz / .06) ** 2) * back * ridge(75 * P[:, 2] + 2 * noise(P * 3, 9, 2)) + .0055 * (1 - step(P[:, 2], .09, .20)) * ridge(66 * P[:, 2] + 2.5 * noise(P * 3, 6, 2)) + .0025 * seam(np.abs(np.arctan2(P[:, 0] - k0[0], P[:, 1] - k0[1])), .05))
        a, b = rim(X, F, .010); add(f"boot_{s}", "leather", a, b, (np.ones((len(a), 3)) * (1.02, .89, .86)) * (1 + .5 * np.concatenate([cuff, np.zeros(len(a) - len(X))]))[:, None]); Y = np.column_stack([X, tp])
        for n_, p_, lo, hi, o2 in (("top", "gold", .001, .008, .003), ("band", "crimson", .046, .056, .004)): a, b, _ = clip(Y, F, np.minimum(tp - lo, hi - tp)); a[:, :3] += normals(a, b) * o2; add(f"boot_{n_}_{s}", p_, *rim(a[:, :-1], b, .007))
        for q, z in enumerate((.60, .36)):                                                                                             # two straps with a buckle on the shin
            zz = an[2] + (k0[2] - an[2]) * z; f_ = .011 - np.abs(X[:, 2] - zz - .10 * (X[:, 1] - k0[1])); a, b, _ = clip(X, F, f_); a[:, :3] += normals(a, b) * .004; add(f"strap{q}_{s}", "wrap", *rim(a, b, .007), tone(rim(a, b, .007)[0], .36)); sx = 1 if s == "l" else -1; j = np.argmax(a[:, 0] * sx - .4 * a[:, 1]); p, m = a[j, :3] - normals(a, b)[j] * .014, normals(a, b)[j]; P2, F2 = block((.010, .024, .030), (.018, 0, 0), (1, 1), .3, cuts=1); K = frame(m, (0, 0, 1)); rigid(f"buckle{q}_{s}", "gold", p + P2 @ np.stack([K[:, 0], K[:, 2], K[:, 1]], 1).T, F2, f"calf_{s}")
        ax_ = unit(J("foot", S) - k0); fwd_ = unit(np.array([.16 if s == "l" else -.16, -1, 0]) - ax_ * (ax_ @ np.array([.16 if s == "l" else -.16, -1, 0]))); K = np.stack([ax_, np.cross(fwd_, ax_), fwd_], 1); LS = np.linalg.norm(J("foot", S) - k0)          # x down the shin, z out
        for n_, x0, x1, r0, r1, sp, up_ in (("greave", .07, LS - .070, .062, .047, 46, .020), ("knee", -.062, .050, .062, .064, 44, .030)):
            t = np.linspace(0, 1, 11); P2, F2 = lathe([(x0 + (x1 - x0) * e, r0 + (r1 - r0) * e + .005 * math.sin(math.pi * e)) for e in t], -sp, sp, 15, (1., 1.)); e = (P2[:, 0] - x0) / (x1 - x0); an_ = np.arctan2(P2[:, 1], P2[:, 2]) / math.radians(sp); P2[:, 1] *= 1 - .62 * np.clip(e - (.35 if n_ == "greave" else .60), 0, 1) ** 1.4 - (.55 * np.clip(.40 - e, 0, 1) if n_ == "knee" else 0); P2[:, 0] += -up_ * an_ ** 2 * (.5 - e) * -2 + (.022 * an_ ** 2 if n_ == "greave" else 0); P2, F2 = subdivide(P2, F2, 2)
            for k_ in range(len(P2)): q, m = hit(k0 + ax_ * P2[k_, 0] + K[:, 1] * P2[k_, 1] + fwd_ * .25, -fwd_, tree); h_ = (q - k0) @ fwd_ if q is not None else 0; P2[k_, 2] = max(P2[k_, 2] * .80, h_ + .020)
            P2[:, 2] = smooth(P2[:, 2:3], neighbours(len(P2), F2), 10)[:, 0]; P2[:, 2] += .008 * np.exp(-(P2[:, 1] / .008) ** 2) - .0030 * np.exp(-((np.abs(P2[:, 1]) - .017) / .0035) ** 2); f1 = k0 + P2 @ K.T; F2 = F2 if normals(f1, F2).mean(0) @ fwd_ > 0 else [q[::-1] for q in F2]; X2, F3 = rim(f1, F2, .012); add(f"{n_}_{s}", "steel" if n_ == "knee" else "leather", np.column_stack([X2, sk.rigid(len(X2), f"calf_{s}")]), F3, tone(X2, .44 if n_ == "knee" else 1.25))
            ed = _open(F2); nx = dict(ed); st = next(iter(nx)); loop = [st]
            while nx[loop[-1]] != st: loop.append(nx[loop[-1]])
            pipe(f"{n_}_rim_{s}", "gold", f1[loop + loop[:1]][::2], .0045, f"calf_{s}", 6, light=2, tint=.32)
        q = B1[(w(B1, f"foot_{s}", f"ball_{s}") > .30) & (B1[:, 2] < .12)][:, :3]; a0, bl = J("foot", S), J("toe2-1", S); x_ = unit((bl - a0) * [1, 1, 0]); y_ = np.array([-x_[1], x_[0], 0]); uu, vv = (q - a0) @ x_, (q - a0) @ y_; ring_ = []; tops = []
        for k, o in enumerate(np.linspace(uu.min() - .006, uu.max() + .022, 15)): i = np.abs(uu - min(o, uu.max() - .012)) < .020; ring_.append([o, (vv[i].max() + vv[i].min()) / 2, np.ptp(vv[i]) / 2 * .90 + .006]); tops.append(min(q[i, 2].max(), .105) + .004)
        nb_ = np.array([(i, j) for i in range(15) for j in (i - 1, i + 1) if 0 <= j < 15]); ring_ = np.array(ring_); ring_[:, 1:] = smooth(ring_[:, 1:], nb_, 3); tops = smooth(np.array(tops)[:, None], nb_, 3)[:, 0]; round_ = np.sqrt(np.clip(1 - np.abs((np.arange(15) - 6.6) / np.where(np.arange(15) > 6.6, 7.55, 6.9)) ** 3.4, .03, 1)); ring_[:, 2] *= round_; m_ = 20; P = []
        for (o, md, hw), tp_, k in zip(ring_, tops, round_):
            for t in np.linspace(0, 2 * math.pi, m_, endpoint=False): ca, sa = math.cos(t), math.sin(t); P.append(a0 * [1, 1, 0] + x_ * o + y_ * (md + hw * np.sign(ca) * abs(ca) ** .85) + np.array([0, 0, .018 + (tp_ - .018) * k * max(0, sa) ** .8 if sa > 0 else .018 + .006 * sa]))
        P = grow_boot(np.array(P), a0); F = [[i * m_ + j, i * m_ + (j + 1) % m_, (i + 1) * m_ + (j + 1) % m_, (i + 1) * m_ + j] for i in range(14) for j in range(m_)] + [list(range(m_))[::-1], list(range(14 * m_, 15 * m_))]; l_ = strip(P.reshape(15, m_, 3)[[0, 1, 3, 5, 7, 9, 11, 13, 14]][:, ::2]); P, F = outward(P, F); P, F = subdivide(P, F); u = (P - a0) @ x_; cap = step(u, uu.max() * .62, uu.max() * .66); sol = 1 - step(P[:, 2], .026, .030)
        P = P + normals(P, F) * ((1 - sol) * (.0035 * cap + .0022 * ridge(60 * u + 2 * noise(P * 5, 2, 1)) * (1 - cap)))[:, None]; k = step(u, (bl - a0) @ x_ - .02, (bl - a0) @ x_ + .02); W_ = np.zeros((len(P), nb)); W_[:, c[f"foot_{s}"]] = 1 - k; W_[:, c[f"ball_{s}"]] = k; add(f"shoe_{s}", "leather", np.column_stack([P, W_]), F, tone(P, 1.) * (1.08, .94, .91) * (1 + .25 * cap)[:, None], l_); ring_ = [(o, md, hw + .005) for o, md, hw in ring_[::1]]
        rows = np.array([[a0 * [1, 1, 0] + x_ * q + y_ * (m_ + sg * hw) + np.array([0, 0, z]) for sg, z in ((-1, .0), (-1, .020), (1, .020), (1, .0))] for q, m_, hw in ring_]); rows = grow_boot(rows, a0); P2, F2, U2 = strip(rows); W2 = near(P2); rigid_ = np.zeros((len(P2), nb)); k = step((P2 - a0) @ x_, (bl - a0) @ x_ - .02, (bl - a0) @ x_ + .02); rigid_[:, c[f"foot_{s}"]] = 1 - k; rigid_[:, c[f"ball_{s}"]] = k; add(f"shoe_sole_{s}", "leather", np.column_stack([P2, rigid_]), F2, tone(P2, .7), (P2, F2, U2))

    # ---- arms: archer's gloves, long on the string arm, a horn bracer on the bow arm -----------------------------------------------------------------
    for s, S, upto in (("l", "L", .97), ("r", "R", .985)):
        al = along(B1[:, :3], S); ok = (w(B1, f"hand_{s}", f"lowerarm_{s}", f"upperarm_{s}") > .5) & (al > upto - .10); X, F, _ = select(B1, F1, ok); u = along(xyz(X), S) - upto; X, F, u = clip(X, F, np.where(w(X, f"lowerarm_{s}", f"hand_{s}") > .8, 1., u)); X, F = subdivide(X, F); hw = w(X, f"hand_{s}"); bd = xyz(X)[sorted({i for e in _open(F) for i in e})]; u = np.array([np.linalg.norm(bd - p, axis=1).min() for p in xyz(X)]); e_, r_ = J("lowerarm01", S), J("wrist", S); ax_ = unit(r_ - e_); LA = np.linalg.norm(r_ - e_)
        t = (xyz(X) - e_) @ ax_ / LA; soft = (np.exp(-((t - .02) / .16) ** 2) + np.exp(-((t - 1.) / .13) ** 2)) * (t < 1.10); X[:, :3] += (smooth(X[:, :3], neighbours(len(X), F), 16) - X[:, :3]) * soft.clip(0, 1)[:, None]; P = xyz(X); t = (P - e_) @ ax_ / LA          # leather bridges the hollows at elbow and wrist
        q = P - e_ - np.outer((P - e_) @ ax_, ax_); back_ = -hands[S]["palm"]; th = np.arctan2(q @ np.cross(ax_, unit(back_ - ax_ * (back_ @ ax_))), q @ unit(back_ - ax_ * (back_ @ ax_))); fore = step(t, .0, .10) * (1 - step(t, .90, .98))
        cuff = 1 - step(u, .030, .034); seam_ = np.exp(-(np.abs(np.abs(th) - .62) / .055) ** 2) * fore; wr = np.exp(-((t - 1.) / .05) ** 2); cr = np.zeros(len(P))
        for f_ in range(2, 6):                                                                  # creases over the finger joints, a seam down the back of each finger
            for k_ in (1, 2, 3): cr = np.maximum(cr, np.exp(-(np.linalg.norm(P - h.joint(f"finger{f_}-{k_}.{S}____head"), axis=1) / (.013 * HAND)) ** 2) * (.5 + .5 * np.sin(260 * ((P - r_) @ hands[S]["fwd"]) + 90 * (P @ hands[S]["palm"]))))
        X = grow(X, F, .0040 + .0032 * (1 - hw) + .0060 * cuff + .0022 * ridge(34 * t + 1.6 * np.sin(th * 2) + 2 * noise(P * 4, 14, 2)) * np.exp(-((t - .93) / .10) ** 2) + .0022 * seam_ - .0022 * cr * hw - .0015 * wr); T = np.ones((len(X), 3)) * (1 - .30 * seam_ - .42 * cr * hw - .18 * wr + .16 * cuff)[:, None]
        T = T * ((1.75, 1.50, 1.50) if s == "l" else (1.50, 1.42, 1.30)); a, b = rim(X, F, .006); add(f"glove_{s}", "leather" if s == "l" else "wrap", a, b, np.concatenate([T, np.ones((len(a) - len(X), 3))])); Y = np.column_stack([X, u])
        for n_, p_, lo, hi, up_ in (("band", "gold" if s == "r" else "crimson", -.001, .009, .0035), ("cuff", "leather", .026, .036, .0030)): a, b, _ = clip(Y, F, np.minimum(u - lo, hi - u)); a[:, :3] += normals(a, b) * up_; add(f"glove_{n_}_{s}", p_, *rim(a[:, :-1], b, .006))
        if s == "r":
            for t_ in (.42, .80): a, b, _ = clip(np.column_stack([X, t]), F, .036 - np.abs(t - t_)); a[:, :3] += normals(a, b) * .0040; add(f"glove_strap{t_}", "leather", *rim(a[:, :-1], b, .006), tone(rim(a, b, .006)[0], 1.3))
    e_, r_ = J("lowerarm01", "L"), J("wrist", "L"); x = unit(r_ - e_); L = np.linalg.norm(r_ - e_); inner = -hands["L"]["palm"]; K = frame(x, inner); K = np.stack([K[:, 0], K[:, 2], K[:, 1]], 1)          # lathe: x along, z to the back of the arm
    def shell(x0, x1, r0, r1, span, n=9, m=17): t = np.linspace(0, 1, n); return lathe([(x0 + (x1 - x0) * a, r0 + (r1 - r0) * a + .004 * math.sin(math.pi * a)) for a in t], -span, span, m, (.92, 1.))
    for i, (x0, x1, r0, r1) in enumerate(((.34, .92, .046, .037), (.14, .52, .054, .047))):
        P, F = shell(x0 * L, x1 * L, r0, r1, 74 + 8 * i); an_ = np.arctan2(P[:, 1], P[:, 2]) / math.radians(78); P[:, 0] += np.where(P[:, 0] > (x0 + x1) / 2 * L, -1, 1) * .030 * an_ ** 2; P, F = subdivide(P, F, 2); P[:, 2] += .006 * np.exp(-(P[:, 1] / .006) ** 2) - .0025 * np.exp(-((np.abs(P[:, 1]) - .018) / .003) ** 2); f1 = e_ + P @ K.T; F = F if normals(f1, F).mean(0) @ K[:, 2] > 0 else [q[::-1] for q in F]; X, F = rim(f1, F, .007); add(f"bracer_{i}", "steel", np.column_stack([X, sk.rigid(len(X), "lowerarm_l")]), F)
    for t in (.24, .60, .86): pipe(f"bracer_tie{t}", "gold", [e_ + x * (t * L) + (K[:, 1] * math.sin(a) + K[:, 2] * math.cos(a)) * (.0525 - .013 * t) for a in np.linspace(0, 2 * math.pi, 21)], .0036, "lowerarm_l", 6, light=2)

    # ---- waist: sash, belt, panels, quiver, the cord for her trophies --------------------------------------------------------------------------------------
    belt = subdivide(*select(B1, F1, (w(B1, "pelvis", "spine_01", "spine_02", "thigh_l", "thigh_r") > .6) & (np.abs(B1[:, 2] - zs) < .15))[:2]); belt[0][:, :3] = smooth(belt[0][:, :3], neighbours(len(belt[0]), belt[1]), 16); z = belt[0][:, 2] - zs; th = np.arctan2(belt[0][:, 0], -belt[0][:, 1])
    for k, (dz, tl, ph, wd, off) in enumerate(((.026, .010, .4, .040, .027), (-.012, .014, 3.0, .036, .031))): f_ = 1 - np.abs((z - dz - tl * np.sin(th + ph)) / wd); a, b, u = clip(*belt, f_); q = xyz(a); pr = np.sqrt(np.clip(1 - (1 - u) ** 2, 0, 1)); a = grow(a, b, off + .010 * pr + .0045 * ridge(135 * q[:, 2] + 2 * noise(q * 3, 20 + k, 2)) * pr); add(f"sash_{k}", "crimson", *rim(a, b, .014))
    sl = z + .040 + .030 * np.sin(th + .5)
    for n_, p_, at, half, o2 in (("belt", "leather", 0, .024, .040), ("belt_up", "gold", .024, .0058, .044), ("belt_low", "gold", -.024, .0058, .044)): a, b, _ = clip(*belt, half - np.abs(sl - at)); a = grow(a, b, o2); add(n_, p_, *rim(a, b, .012), tone(rim(a, b, .012)[0], 1.5 if n_ == "belt" else 1.))
    def waist(deg, z_, out): d = np.array([math.sin(math.radians(deg)), -math.cos(math.radians(deg)), 0]); p, _ = hit(d * .6 + [0, 0, z_], -d); return (p if p is not None else d * .12 + [0, 0, z_]) + d * out, d
    slz = lambda deg: zs - .040 - .030 * math.sin(math.radians(deg) + .5)
    c0, d = waist(8, slz(8), .050); K = np.stack([d, np.cross((0, 0, 1), d), (0, 0, 1)], 1)
    for n_, p_, pr in (("buckle", "gold", [(-.004, .001), (-.004, .036), (.006, .038), (.012, .031), (.008, .024), (.008, .001)]), ("buckle_eye", "ember", [(.006, .001), (.007, .013), (.013, .010), (.016, .001)])): P, F = lathe(pr, n=16); P, F = subdivide(P, F); rigid(n_, p_, c0 + P @ K.T, F, "pelvis")
    for i in range(6):                                                                                                                                    # the buckle is a small spread tail
        a = math.radians(-50 + 20 * i); P, F, l_, t, _ = feather(c0 + d * .004 + K[:, 1] * math.sin(a) * .02 - K[:, 2] * math.cos(a) * .02, K[:, 1] * math.sin(a) - K[:, 2] * math.cos(a), d, .050, .010, .1); add(f"buckle_f{i}", "gold", np.column_stack([P, sk.rigid(len(P), "pelvis")]), F, None, l_)
    def panel(key, a0, a1, L_, form, n=17, m=23):
        g_ = np.random.default_rng(a1 + 7).uniform(0, 6, 2); P = []; E = []
        for i in range(n):
            t = i / (n - 1)
            for j in range(m):
                x_ = j / (m - 1); deg = (a0 + a1) / 2 + (x_ - .5) * (a1 - a0) * (1 - .15 * t); drop = L_ * t * ((1 - .42 * abs(2 * x_ - 1) ** 1.3) if form == "spike" else (1 - .45 * x_)); p, d_ = waist(deg, slz(deg) - .010, .032); rr = np.linalg.norm(p[:2]) + .16 * t * L_ + .012 * math.sin(3 * math.pi * x_ + g_[0]) * (.3 + t); zz = p[2] - drop; b_, _ = waist(deg, max(zz, kn[2]), .020); rr = max(rr, np.linalg.norm(b_[:2]) if zz > hip[2] - .10 else 0); P.append([d_[0] * rr, d_[1] * rr, zz]); E.append((t, x_))
        P = np.array(P); E = np.array(E); F = [[i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j] for i in range(n - 1) for j in range(m - 1)]; W_ = np.zeros((len(P), nb)); f_ = np.clip((sk.head[f"skirt_{key}1"][2] - P[:, 2]) / .16, 0, 1); W_[:, c["pelvis"]] = 1 - np.clip(f_ * 5, 0, 1); W_[:, c[f"skirt_{key}1"]] = np.clip(f_ * 5, 0, 1) * (1 - step(f_, .5, 1)); W_[:, c[f"skirt_{key}2"]] = np.clip(f_ * 5, 0, 1) * step(f_, .5, 1)
        X, F = subdivide(np.column_stack([P, W_, E]), F); t, x_ = X[:, -2:].T; ed = np.minimum(np.minimum(x_, 1 - x_) * math.radians(a1 - a0) * .16, (1 - t) * L_ * .8); N = normals(X, F); N = N if (N[:, :2] * X[:, :2]).sum() > 0 else -N; X_ = X[:, :-2]; f_, F = X_.copy(), F if (normals(X_, F)[:, :2] * X_[:, :2]).sum() > 0 else [q[::-1] for q in F]; f_[:, :3] += N * (.003 * noise(X_[:, :3] * 5, 5, 2))[:, None]; a, b = rim(f_, F, .007); add(f"skirt_{key}", "gi", a, b, np.concatenate([np.ones((len(f_), 3)) * (.98 - .30 * t[:, None] ** 2), np.ones((len(a) - len(f_), 3)) * .8]))
        Y = np.column_stack([f_, ed]); 
        for n_, p_, lo, hi, o2 in (("hem", "crimson", -.001, .010, .0030), ("line", "gold", .014, .0175, .0024)): a, b, _ = clip(Y, F, np.minimum(ed - lo, hi - ed)); a[:, :3] += normals(a, b) * o2; add(f"skirt_{n_}_{key}", p_, *rim(a[:, :-1], b, .005))
    for k, (a, b, L_, f_) in PANEL.items(): panel(k, a, b, L_, f_)
    qa = unit((-.34, .42, 1.)); K = frame(qa, (-1, .6, 0)); base_ = np.array([-.190, .150, zs - .035]); rows = []; P, F = lathe([(-.30, .001), (-.30, .030), (-.285, .036), (-.10, .043), (.09, .050), (.105, .054), (.112, .050), (.100, .044), (.02, .040), (.02, .001)], n=20, squash=(1., .78)); P, F = subdivide(P, F); rigid("quiver", "leather", base_ + P @ K.T, F, "quiver", tone(P, 1.9))
    for z_ in (-.27, -.06, .095): P, F = lathe([(z_ - .010, .040 + .035 * (z_ + .27) ), (z_ - .008, .0445 + .035 * (z_ + .27)), (z_ + .008, .0445 + .035 * (z_ + .27)), (z_ + .010, .040 + .035 * (z_ + .27))], n=16, squash=(1, .78)); rigid("quiver_band", "gold", base_ + P @ K.T, F, "quiver", None, strip((base_ + P @ K.T).reshape(4, 16, 3)[:, ::2], close=(0, 0)))
    g_ = np.random.default_rng(3)
    for i in range(7):
        a = i * 2.4; o2 = (K[:, 1] * math.cos(a) + K[:, 2] * math.sin(a) * .7) * (.026 if i else 0); hgt = .19 + g_.uniform(-.02, .035); p0 = base_ + o2 + qa * .06; dr = unit(qa + o2 * 1.6 + g_.normal(size=3) * .03); pipe(f"spare{i}", "steel", [p0, p0 + dr * hgt * .5, p0 + dr * (hgt + .012)], .0032, "quiver", 6, light=1)
        for q in range(3): f_ = 2 * math.pi * q / 3 + i; n_ = K[:, 1] * math.cos(f_) + K[:, 2] * math.sin(f_); rows = np.array([[p0 + dr * (hgt - .085 + .085 * t) + n_ * (r1 * (.4 + .6 * t if t < .8 else 1.)) + np.cross(dr, n_) * sg * .0010 for r1, sg in ((.002, -1), (.019, -1), (.019, 1), (.002, 1))] for t in (0, .5, 1.)]); P, F, u2 = strip(rows); add(f"vane{i}{q}", "crimson" if q else "gi", np.column_stack([P, sk.rigid(len(P), "quiver")]), F, tone(P, 1.15), (P, F, u2))
    for i, deg in enumerate((66, 84, 102)):                                                                                       # three empty rings on her left hip: here a head shows for each one she has taken (Hunter)
        p, d = waist(deg, slz(deg), .052); K2 = np.stack([d, np.cross((0, 0, 1), d), (0, 0, 1)], 1); pipe(f"trophy{i}", "gold", [p + K2[:, 1] * math.sin(a) * .013 + K2[:, 2] * (math.cos(a) * .015 - .030) for a in np.linspace(0, 2 * math.pi, 13)], .0034, "pelvis", 6); P, F = block((.012, .016, .018), (0, 0, -.012), (1, 1), .3, cuts=1); rigid(f"trophy_hook{i}", "gold", p + P @ K2.T, F, "pelvis")

    # ---- the mantle: feathers on the bow shoulder, a short cape behind, forked like a kite's tail -----------------------------------------------------------
    g_ = np.random.default_rng(21); so = sh + [-.030, .010, -.020]
    def plume(name, p, along_, out, L_, w_, bend=.16, W_=None, bone=None, bars=True, sw=0., k=1., fine=False):
        P, F, l_, t, x_ = feather(p, along_, out, L_, w_, bend, sw, 11 if fine else 9, fine); T = np.ones((len(P), 3)) * (.80 + .32 * t)[:, None] * k * g_.uniform(.88, 1.10)
        if bars: T *= np.where(((t > .70) & (t < .81))[:, None], (.16, .10, .30), 1.); T = np.where((t > .82)[:, None], np.array((1.05, 2.3, 18.)) * k, T); T = np.where((np.abs(t - .79) < .03)[:, None], np.array((.42, .30, .6)), T)          # dark bar, pale tip
        add(name, "crimson", np.column_stack([P, sk.rigid(len(P), bone) if bone else np.repeat(W_, len(P), 0)]), F, T, l_)
    ax = unit(el - sh); fr = unit(np.cross(ax, (0, 1, 0))); fr = fr if fr[2] > 0 else -fr; sd = np.cross(ax, fr); sd = sd if sd[1] < 0 else -sd          # fr: up and out, sd: forward
    for i, (t0, a, L_, w_, lift) in enumerate(((.30, -98, .27, .070, .030), (.34, -38, .29, .078, .034), (.34, 22, .29, .078, .034), (.30, 82, .27, .070, .030), (-.16, -66, .29, .080, .058), (-.12, -4, .31, .088, .062), (-.16, 58, .29, .080, .058))):          # seven large feathers, three over four
        a = math.radians(a); d = fr * math.cos(a) + sd * math.sin(a); p, m = hit(sh + ax * (t0 * np.linalg.norm(el - sh)) + d * .3, -d, tree); p = (p if p is not None else sh + d * .05) + d * lift; W_ = near(p[None]); W_[:, [c["lowerarm_l"], c["neck_01"], c["Head"]]] = 0; W_ /= W_.sum(); P2, F2, l_, T2 = great_feather(p, ax * .92 + d * .42 + np.array([0, 0, -.10]), d, L_, w_, .22, i); add(f"tail_m{i}", "crimson", np.column_stack([P2, np.repeat(W_, len(P2), 0)]), F2, np.minimum(T2 * np.array((1.0, 1.55, 2.8)) * (1.05 if i > 3 else .86), (1.12, 2.5, 12.)), l_)          # pale gold, between the rust scarf and the copper hair
    P = []; E = []; n, m = 19, 27; topz = sh[2] + .012                                                                                     # the cloth behind: from the left shoulder to the right shoulder blade
    for i in range(n):
        t = i / (n - 1)
        for j in range(m):
            x_ = j / (m - 1); X0 = np.interp(x_, [0, .25, .6, 1], [.205, .130, .000, -.150]); Z0 = topz - .055 * abs(x_ - .30) ** 1.5 - .05 * x_; fork = .74 * (.45 + .55 * abs(2 * x_ - 1) ** .9); zz = Z0 - fork * t; p, _ = hit((X0 * (1 + .30 * t), .6, max(zz, zs - .16)), (0, -1, 0)); yb = p[1] if p is not None else .10; Yb = max(yb + .022 + .012 * min(1, t * 3), np.interp(t, [0, .3, 1], [0, .130, .235])); P.append([X0 * (1 + .75 * t) + .010 * math.sin(9 * x_ + 3 * t), Yb + .013 * math.sin(5 * math.pi * x_ + .8) * (.25 + t), zz]); E.append((t, x_))
    P = np.array(P); E = np.array(E); P = np.where((E[:, :1] > 0), smooth(P, neighbours(len(P), G := [[i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1] for i in range(n - 1) for j in range(m - 1)]), 3), P); W_ = np.zeros((len(P), nb)); own = near(P); own[:, [c["neck_01"], c["Head"]]] = 0; own /= own.sum(1, keepdims=True).clip(1e-6)
    for i, (p, (t, x_)) in enumerate(zip(P, E)):
        kL = 1 - step(x_, .35, .65); free = step(t, .04, .26); W_[i] += own[i] * (1 - free)
        for k, sh_ in (("l", kL), ("r", 1 - kL)): z3 = [sk.head[f"cape_{k}{q}"][2] for q in (1, 2, 3)]; f_ = np.interp(p[2], z3[::-1], [2, 1, 0]); q = int(min(f_, 1)); W_[i, c[f"cape_{k}{q + 1}"]] += free * sh_ * (1 - (f_ - q)); W_[i, c[f"cape_{k}{q + 2}"]] += free * sh_ * (f_ - q)
    X, F = subdivide(np.column_stack([P, W_, E]), G, 3); t, x_ = X[:, -2:].T; X = X[:, :-2]; F = F if normals(X, F)[:, 1].mean() > 0 else [q[::-1] for q in F]; hgt, tn, body = plumage(t, x_); N = normals(X, F)
    front_ = np.column_stack([X, tn, hgt]); front_[:, :3] += N * hgt[:, None]; under = np.column_stack([X, tn * (.42, .30, .55), hgt]); under[:, :3] -= N * .006; a, b, _ = clip(front_, F, body); a2, _, _ = clip(under, F, body); k = len(a)          # both sides are cut along the same tips
    add("tail_cape", "crimson", np.concatenate([a, a2])[:, :-4], b + [[q + k for q in f[::-1]] for f in b] + [[v, u, u + k, v + k] for u, v in _open(b)], np.concatenate([a, a2])[:, -4:-1])
    ring = []; tt = np.linspace(0, 2 * math.pi, 45)[:-1]                                                                                    # the cowl: one long cloth wound twice round the neck, lying over the mantle
    for lay_, (rx, ry, dz, rr, ph) in enumerate(((.138, .112, -.026, .028, .0), (.114, .100, .012, .028, 1.9), (.074, .070, .046, .025, .7))):
        path = []
        for t in tt: d = np.array([math.sin(t), -math.cos(t), 0]); o = nk + [(.014, .020, .0)[lay_], (.012, .010, -.012)[lay_], dz + (.012, .012, .004)[lay_] * math.sin(t * 2 + ph)]; q, m = hit(o + d * .001 + [0, 0, .30], (d[0] * .28 * rx / .118, d[1] * .28 * ry / .1, -.75), tree); p = o + d * [rx, ry, 1]; low_z = q[2] + .012 if q is not None and abs(q[2] - p[2]) < .10 else p[2]; path.append([p[0], p[1], max(p[2] - (.050, .026, .010)[lay_] * max(0, math.cos(t - .25)) ** 2, low_z)])
        path = np.array(path); path = smooth(path, np.array([(i, (i + e) % 44) for i in range(44) for e in (-1, 1)]), 4); T_ = np.roll(path, -1, 0) - np.roll(path, 1, 0); T_ /= np.linalg.norm(T_, axis=1, keepdims=True); P2 = []; m2 = 18
        for k, (p, t_) in enumerate(zip(path, T_)):
            o_ = unit([p[0] - nk[0], p[1] - nk[1], .25]); o_ = unit(o_ - t_ * (t_ @ o_)); u_ = np.cross(t_, o_); u_ = u_ if u_[2] > 0 else -u_
            for j in range(m2): f = 2 * math.pi * j / m2; g3 = rr * (1 + .16 * math.sin(k * .37 + ph) + .15 * float(ridge(np.array([2.0 * f + .16 * k + ph]))[0]) * 1.4 - .12); P2.append(p + o_ * math.cos(f) * g3 * .80 + u_ * math.sin(f) * g3 * 1.12)
        P2 = np.array(P2); n2 = len(path); F2 = [[i * m2 + j, i * m2 + (j + 1) % m2, ((i + 1) % n2) * m2 + (j + 1) % m2, ((i + 1) % n2) * m2 + j] for i in range(n2) for j in range(m2)]; R2 = P2.reshape(n2, m2, 3)[:, ::2]; R2 = np.concatenate([R2, R2[:1]]); l_ = strip(R2, close=(0, 0)); P2, F2 = outward(P2, F2); P2, F2 = subdivide(P2, F2, 2); a2 = np.arctan2(P2[:, 0] - nk[0], -(P2[:, 1] - nk[1])); rad = np.hypot(P2[:, 0] - nk[0], P2[:, 1] - nk[1]); P2 = P2 + normals(P2, F2) * (.0075 * ridge(150 * (P2[:, 2] + .35 * rad) + 2.2 * np.sin(a2 * 2 + ph) + 2.6 * noise(P2 * 4, 40 + lay_, 2)) - .004)[:, None]; W2 = np.zeros((len(P2), nb)); W2[:, c["spine_03"]] = (.7, .6, .25)[lay_]; W2[:, c["neck_01"]] = (.3, .4, .75)[lay_]; add(f"tail_cowl{lay_}", "crimson", np.column_stack([P2, W2]), F2, np.ones((len(P2), 3)) * RUST * (.80, .92, .72)[lay_], l_)
    cp, m_ = hit((sh[0] - .055, -.6, sh[2] - .050), (0, 1, 0)); K = frame(m_, (0, 0, 1)); K = np.stack([K[:, 0], K[:, 2], K[:, 1]], 1)                                       # the clasp that holds it
    for n_, p_, pr in (("clasp", "gold", [(-.002, .001), (-.002, .030), (.010, .032), (.018, .024), (.014, .017), (.014, .001)]), ("clasp_eye", "ember", [(.012, .001), (.013, .012), (.019, .009), (.022, .001)])): P2, F2 = lathe(pr, n=16); P2, F2 = subdivide(P2, F2); rigid(n_, p_, cp + m_ * .020 + P2 @ K.T, F2, "spine_03")
    AL = .74; pipe("arrow", "steel", [hook + Ar * q for q in (-.012, .20, .45, AL)], .0100, "arrow", 6, light=1, tint=1.5)
    for q in range(3): f_ = 2 * math.pi * q / 3 + .5; n_ = Vr * math.cos(f_) + np.cross(Ar, Vr) * math.sin(f_); rows = np.array([[hook + Ar * (.040 + .13 * t) + n_ * e * k_ + np.cross(Ar, n_) * sg * .0022 for e, sg, k_ in ((.007, -1, 1), (.034, -1, 1 - .75 * t), (.034, 1, 1 - .75 * t), (.007, 1, 1))] for t in (0, .35, 1.)]); P2, F2, u2 = strip(rows); add(f"arrow_vane{q}", "crimson" if q else "gi", np.column_stack([P2, sk.rigid(len(P2), "arrow")]), F2, tone(P2, 1.2), (P2, F2, u2))
    K = frame(Ar, Vr); P2, F2 = lathe([(AL - .030, .001), (AL - .026, .015), (AL + .004, .017), (AL + .016, .040), (AL + .130, .001)], n=4, squash=(1, .42)); rigid("arrow_head", "steel", hook + P2 @ K.T, F2, "arrow", tone(P2, 1.6), strip((hook + P2 @ K.T).reshape(5, 4, 3))); P2, F2 = lathe([(AL + .016, .001), (AL + .022, .021), (AL + .070, .015), (AL + .100, .001)], n=6, squash=(.8, 1.05)); P2, F2 = subdivide(P2, F2); rigid("arrow_eye", "ember", hook + P2 @ K.T, F2, "arrow")
    bow(sk, add, grip, A, V, Q, limb, tipz, at_, nock); hair(sk, add, h, B1, F1, w, tree, ctr, top); circlet(sk, add, rigid, pipe, tree, ctr); return sk, parts

def grow_boot(P, a0): o = a0 * [1, 1, 0]; return o + (P - o) * [BOOT, BOOT, 1.12]

def arm_planes(B1, F1, h, w):
    """Cuts the arm into planes: tip of the shoulder muscle, biceps against triceps, the hard point of the elbow."""
    for S, s in (("L", 1), ("R", -1)):
        a_, b_ = h.joint(f"upperarm01.{S}____head"), h.joint(f"lowerarm01.{S}____head"); L = np.linalg.norm(b_ - a_); u = (b_ - a_) / L; o = np.array([s, 0, .55]); o -= u * (u @ o); o /= np.linalg.norm(o); fr = np.cross(u, o); fr = fr if fr[1] < 0 else -fr; q = B1[:, :3] - a_; t = q @ u / L; th = np.degrees(np.arctan2(q @ fr, q @ o)); k = np.clip(w(B1, f"upperarm_{S.lower()}", f"clavicle_{S.lower()}", f"lowerarm_{S.lower()}") * 1.4, 0, 1); N = normals(B1, F1); g = lambda x, a: np.exp(-(x / a) ** 2)
        d = .0075 * g(t - .20, .30) * g(th, 70) - .0045 * g(np.abs(th) / 60 + (t - .52) / .20, .30) * (t > -.05) * (t < .64) * (np.abs(th) < 85) + .0060 * g(t - .62, .17) * g(th - 48, 34) + .0050 * g(t - .48, .20) * g(th + 60, 34) - .0055 * g(np.abs(th - 92), 13) * step(t, .30, .5) * (1 - step(t, .85, 1.)) - .0045 * g(np.abs(th + 14), 12) * step(t, .45, .6) * (1 - step(t, .85, .98)) + .0050 * g(t - 1.0, .06) * g(np.abs(th) - 150, 40)
        B1[:, :3] += N * (d * k * (t < 1.15) * (t > -.35))[:, None]

RUST = np.array((.42, .21, .30))                                                            # on the saffron paint this is deep rust. The brightest orange on her is the hair

def plumage(t, x, rows=6, across=6):
    """The back of the cape as a relief: rows of feathers like tiles, each row lying on the one below. t down, x across, both 0 to 1.
    Returns height in metres, colour, and a field that is above 0 where there is cape: its lower edge is the last row's tips."""
    n = len(t); hgt = np.full(n, -.002); tint = np.ones((n, 3)) * RUST * .5; body = np.full(n, -1.); step_ = .80 / rows; L0 = step_ * 2.05
    for r in range(rows - 1, -1, -1):                                                       # from the hem up, so the upper row covers the lower
        t0 = r * step_ - .05; L = L0 * (1.22 if r == rows - 1 else 1); last = r == rows - 1; cnt = across + (r % 2); half = .5 / across * (.98 if last else 1.12); knee = .22 if last else .50; best = np.full(n, -9.); vv = np.zeros(n); no = np.zeros(n, int)
        for i in range(cnt):
            xc = (i + (.5 if cnt == across else 0)) / across; v = (x - xc) / half; k = -np.abs(v) > best; k &= np.abs(v) < 1.6; best[k] = -np.abs(v[k]); vv[k] = v[k]; no[k] = i
        u = (t - t0) / L; wid = np.where(u < knee, 1., np.clip(1 - ((u - knee) / (1 - knee)) ** 2.0, 0, 1) ** (.8 if last else .5)) - np.clip(u - 1, 0, 9) * 3; ins = np.where(u > 0, wid + best, -1.); on = ins > 0; e = step(ins, 0, .16); av = np.abs(vv)
        barb = np.sin(2 * np.pi * (u * 9 + av * 2.6)); quill = np.exp(-(vv / .075) ** 2) * (1 - .5 * u.clip(0, 1)); h = .0025 + .0135 * u.clip(0, 1) ** 1.3 * e + .0045 * (1 - vv ** 2).clip(0) + .0030 * quill + .0009 * barb * (av > .10) * e; hgt = np.where(on, h, hgt)
        g = r / (rows - 1); base = RUST * (1.25 - .25 * g) * (1 - g) ** 1.2 + np.array((.80, .60, .52)) * (1 - (1 - g) ** 1.2); var = np.random.default_rng(50 + r).uniform(.90, 1.10, cnt + 1)[no]; T = base * (var * (.78 + .36 * u.clip(0, 1)) * (1 + .22 * quill) * (1 + .05 * barb))[:, None]
        if r == rows - 1: T = np.where((u > .80)[:, None], np.array((1.00, 1.9, 9.5)), T); T = np.where((np.abs(u - .78) < .030)[:, None], np.array((.26, .13, .30)), T)          # only the hem has pale tips
        T = T * (.55 + .45 * step(ins, .02, .13))[:, None]; tint = np.where(on[:, None], T, tint); body = np.maximum(body, np.where(u > .3, ins, -1.))
    return hgt, tint, np.maximum(body, (rows - 1) * step_ + .24 * L0 - t)

def _open(F):
    have = {(f[i], f[(i + 1) % len(f)]) for f in F for i in range(len(f))}; return [(i, j) for i, j in have if (j, i) not in have]

def bow(sk, add, grip, A, V, Q, limb, tipz, at_, nock):
    """Pale horn over dark wood, each limb a folded wing. Taller than her waist to her brow, so that it reads from the camera."""
    c = sk.col; nb = len(sk.names)
    def W_of(z): z = np.asarray(z, float); s = np.where(z >= 0, 1, 0); W = np.zeros((len(z), nb)); a = np.abs(z); k1 = step(a, .11, .19); k2 = step(a, .36, .48); W[:, c["bow"]] = 1 - k1; \
        [W.__setitem__((slice(None), c[f"bow_{n}{i}"]), W[:, c[f"bow_{n}{i}"]] + (s == v) * (k1 * (1 - k2) if i == 1 else k1 * k2)) for n, v in (("up", 1), ("lo", 0)) for i in (1, 2)]; return W
    zz = np.concatenate([np.linspace(-.81, -.10, 27), np.linspace(-.08, .08, 7), np.linspace(.10, .81, 27)]); a = np.abs(zz); path = np.array([grip + V * z + A * limb(abs(z)) for z in zz]); wide = np.interp(a, [0, .07, .12, .30, .55, .70, .81], [.0150, .0165, .045, .048, .036, .024, .010]); thick = np.interp(a, [0, .07, .12, .30, .55, .70, .81], [.0185, .0190, .042, .032, .023, .018, .010])
    sec = [(math.cos(t), math.sin(t)) for t in np.linspace(0, 2 * math.pi, 12, endpoint=False)]; sec = [(np.sign(x) * abs(x) ** .7, np.sign(y) * abs(y) ** .7) for x, y in sec]; P, F = sweep(path, Q, wide, thick, sec); low = strip(P.reshape(len(zz), 12, 3)[::3][:, ::2]); P, F = outward(P, F); X = np.column_stack([P, W_of(np.repeat(zz, 12))]); T = np.ones((len(X), 3)) * np.where((np.abs(np.repeat(zz, 12)) < .10)[:, None], (.24, .13, .16), 1.); add("bow", "steel", X, F, T, low)
    for k, z in enumerate((.10, .155, .455, .700)):                                                                                                # rings
        for s in (1, -1):
            p = grip + V * s * z + A * limb(z); d = unit(V * s * .02 + A * (limb(z + .01) - limb(z - .01))); w_ = np.interp(z, [0, .12, .30, .55, .81], [.0165, .046, .049, .037, .011]) + .005; th = np.interp(z, [0, .12, .30, .55, .81], [.019, .043, .033, .025, .011]) + .005; rows = np.array([[p + d * q + Q * x * w_ + np.cross(Q, d) * y * th for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for q in (-.010, .010)]); P, F, U_ = strip(rows); X, G = P, F; H, G = subdivide(P, [list(f) for f in F]); add("bow_ring", "gold", np.column_stack([P, W_of(np.full(len(P), s * z))]), F, None, (P, F, U_))
    for s in (1, -1):                                                                                                                             # the wing: horn blades that follow the limb, on the side away from her
        for i, (z, L, w_) in enumerate(((.165, .29, .040), (.255, .27, .037), (.345, .23, .032))):
            p = grip + V * s * z + A * (limb(z) + .020); d = V * s * 1. + A * (.44 - .05 * i); P, F, l_, t, _ = feather(p, d, Q, L, w_, .02); q = (P - grip) @ V; add(f"bow_blade{s}{i}", "steel" if i % 2 else "crimson", np.column_stack([P, np.repeat(W_of([s * (z + .02)]), len(P), 0)]), F, np.ones((len(P), 3)) * np.where((t > .8)[:, None], (.35, .22, .25) if i % 2 else (1.05, 2.0, 12.), 1.), l_)
        p = at_(tipz, s) ; P, F = lathe([(-.030, .001), (-.022, .016), (0, .019), (.020, .012), (.055, .001)], n=8); d = unit(V * s + A * .7); K = frame(d, Q); PT, FT = outward(p + P @ K.T, F); add("bow_tip", "gold", np.column_stack([PT, sk.rigid(len(P), "bow_up2" if s > 0 else "bow_lo2")]), FT, None, strip((p + P @ K.T).reshape(5, 8, 3)[:, ::2]))
    e = grip + A * .026; P, F = lathe([(-.004, .001), (.000, .019), (.010, .015), (.018, .001)], n=8, squash=(1, 1.6)); K = np.stack([A, Q, V], 1); P, F = subdivide(P, F); add("bow_eye", "ember", np.column_stack([e + P @ K.T, sk.rigid(len(P), "bow")]), F)
    for k, s in (("up", 1), ("lo", -1)):
        t0 = sk.head[f"string_{k}"]; tt = np.linspace(0, 1, 9); path = [t0 * (1 - t) + nock * t for t in tt]; P, F = sweep(path, Q, [.0078] * 9, [.0078] * 9, [(math.cos(a), math.sin(a)) for a in np.linspace(0, 2 * math.pi, 6, endpoint=False)]); l_ = strip(P.reshape(9, 6, 3)[::4]); P, F = outward(P, F); add(f"string_{k}", "gi", np.column_stack([P, sk.rigid(len(P), f"string_{k}")]), F, np.ones((len(P), 3)) * 1.7, l_); path = [t0 * (1 - t) + nock * t for t in np.linspace(.86, 1, 5)]; P, F = sweep(path, Q, [.0105] * 5, [.0105] * 5, [(math.cos(a), math.sin(a)) for a in np.linspace(0, 2 * math.pi, 6, endpoint=False)]); l_ = strip(P.reshape(5, 6, 3)[::4]); P, F = outward(P, F); add(f"string_{k}_wrap", "crimson", np.column_stack([P, sk.rigid(len(P), f"string_{k}")]), F, np.ones((len(P), 3)) * RUST, l_)

def hair(sk, add, h, B1, F1, w, tree, ctr, top):
    """Swept back from the brow into one long tail, carved in large locks. No cards: so the tail hangs on its own bones in the one mesh, and swings."""
    c = sk.col; rng = np.random.default_rng(17); knot = np.array([0, ctr[1] + .098 * HS, top - .046 * HS]); J = lambda q: rng.uniform(-q, q)
    X, F, _ = select(B1, F1, w(B1, "Head") > .6); q = X[:, :3] - ctr; az = np.degrees(np.arctan2(q[:, 0], -q[:, 1])); a, b, u = clip(X, F, q[:, 2] - hairline(az) - .0045 * np.sin(az * .42) - .003 * np.sin(az * 1.07 + 1)); a = grow(a, b, .0005 + .010 * step(u, .004, .055)); add("scalp", "hair", a, b, np.ones((len(a), 3)) * (.75 - .20 * step(u, .02, .06))[:, None])
    def lock(path, ups, wide, thick, W_, tone_, grooves=3, slim=False):
        """A strand like carved wood: round on top, grooved, thin at both ends."""
        path, ups = np.asarray(path), np.asarray(ups); n0 = len(path); n = 2 * n0 - 1; t0, t = np.linspace(0, 1, n0), np.linspace(0, 1, n); I = lambda q: np.stack([np.interp(t, t0, q[:, k]) for k in range(q.shape[1])], 1); path, ups, W2 = I(path), I(ups), I(W_); path[1:-1] = smooth(path, np.array([(i, j) for i in range(n) for j in (i - 1, i + 1) if 0 <= j < n]), 2)[1:-1]
        side = np.cross(ups, np.gradient(path, axis=0)); side /= np.linalg.norm(side, axis=1, keepdims=True); w_ = np.interp(t, t0, wide); h_ = np.interp(t, t0, thick); xs = np.linspace(-1, 1, 25); sec = [(x, math.sqrt(max(0, 1 - x * x)) * (1 - .080 * (1 - math.cos(grooves * math.pi * x)) - .022 * (1 - math.cos(9 * math.pi * x)))) for x in xs] + [(.5, -.22), (0, -.28), (-.5, -.22)]; m = len(sec)
        P, F = sweep(path, side, w_, h_, sec); R3 = P.reshape(n, m, 3); keep = [round(q) for q in np.linspace(0, n - 1, 6)] if slim else list(range(0, n, 2)); l_ = strip(R3[keep][:, [0, 8, 16, 24, 26] if slim else [0, 6, 12, 18, 24, 26]]); P, F = outward(P, F); e = np.repeat(t, m); xx = np.tile([a for a, _ in sec], n); T = np.ones((len(P), 3)) * (1.12 * tone_ * (.88 + .36 * np.sin(np.pi * np.clip(e * 1.10, 0, 1)) ** 1.5) * (.90 + .13 * np.cos(grooves * np.pi * xx) + .06 * np.cos(9 * np.pi * xx) - .30 * (np.abs(xx) > .93)))[:, None]; add("lock_carved", "hair", np.column_stack([P, np.repeat(W2, m, 0)]), F, T, l_)
    def split(path, ups, wide, thick, W_, tone_, parts, grooves=2):
        """One heavy lock as two or three slim ones side by side, each with its own length, all inside the outline of the heavy one."""
        path, ups, wide, thick, W_ = (np.asarray(q, float) for q in (path, ups, wide, thick, W_)); n = len(path); t = np.linspace(0, 1, n); side = np.cross(ups, np.gradient(path, axis=0)); side /= np.linalg.norm(side, axis=1, keepdims=True); order = rng.permutation(parts); ln = [1., rng.uniform(.80, .88), rng.uniform(.62, .74)]
        for q in range(parts):
            o = (q + .5) / parts * 2 - 1; e = ln[order[q]]; g = lambda Z: np.stack([np.interp(t * e, t, Z[:, k]) for k in range(Z.shape[1])], 1) if Z.ndim > 1 else np.interp(t * e, t, Z); w_, h_ = g(wide), g(thick); fan = (.62 + .30 * t); taper = np.clip((1 - t) / .34, .06, 1) ** .7
            lock(g(path) + g(side) * (o * w_ * fan)[:, None] + g(ups) * (h_ * (.35 * (q % 2) - .1))[:, None], g(ups), np.maximum(w_ * (1.18 / parts) * taper, .0016), np.maximum(h_ * .82 * taper, .0012), g(W_), tone_ * rng.uniform(.92, 1.16), grooves, True)
    def skull(d, lift): v = np.array(tree.ray_cast(Vector(ctr), Vector(unit(d)))[0]); return v + unit(d) * lift
    kd = unit(knot - ctr); prof = np.array([.10, .70, 1.08, 1.08, .95, .74, .45])
    for lift, off, azs, r_, th, k_ in ((.008, .000, np.arange(-174, 180, 13), .030, .011, .85), (.020, .020, np.arange(-100, 101, 18), .034, .013, 1.0), (.030, .042, (-46, -16, 14, 44), .036, .016, 1.1)):
        for az in azs:
            az_ = az + J(3); z0 = hairline(az_) + off * HS; e = math.radians(az_); r0 = math.sqrt(max(.01, (.100 * HS) ** 2 - z0 ** 2)); d0 = unit((math.sin(e) * r0, -math.cos(e) * r0, z0)); ang_ = math.acos(np.clip(d0 @ kd, -1, 1))
            if ang_ < .3: continue
            path = [skull((d0 * math.sin((1 - t) * ang_) + kd * math.sin(t * ang_)) / math.sin(ang_), HS * (.001 + lift * math.sin(min(1, t * 2. + .12) * math.pi / 2))) for t in np.linspace(0, 1, 7)]; wv = rng.choice([.62, .85, 1.05, 1.35]); lock(path, [unit(p - ctr) for p in path], r_ * HS * prof * wv, th * HS * prof * (.75 + .25 * wv), sk.rigid(7, "Head"), k_ * rng.uniform(.88, 1.12))
    def chain(P):
        z3 = [sk.head[f"hair_{i}"][2] for i in (1, 2, 3)]; W = np.zeros((len(P), len(sk.names)))
        for i, p in enumerate(P): f = float(np.interp(p[2], z3[::-1], [2, 1, 0])); q = int(min(f, 1)); W[i, c[f"hair_{q + 1}"]] += 1 - (f - q); W[i, c[f"hair_{q + 2}"]] += f - q
        return W
    for k in range(13):                                                                                                                         # the tail: up and out of the knot, then down, in thirteen heavy locks
        a = k * 2.4; rr = math.sqrt((k + .5) / 13); o = np.array([math.cos(a), 0, math.sin(a)]) * rr; L = .76 * (1 - .28 * ((k * 7) % 13) / 13); p = knot + o * .024 + [0, .012, 0]; d = unit(np.array([o[0] * .5, 1.0, .75 + o[2] * .35])); path = [p]; n = 8
        for i in range(n - 1): t = i / (n - 1); f = np.array([o[0] * (.62 - .75 * t) + .14 * math.sin(4 * t + k) * t, .55 - .55 * t + .16 * o[2], -1.]); d = unit(d + (unit(f) - d) * (.46 if i else .18)); p = p + d * L / (n - 1); path.append(p)
        path = np.array(path); split(path, [unit(np.array([o[0], .55, o[2] + .2]))] * n, .050 * (.70, 1.30, .95, 1.15)[k % 4] * np.array([.55, .95, 1.15, 1.2, 1.1, .92, .62, .10]), .026 * np.array([.7, 1, 1.1, 1.1, 1, .85, .6, .2]), chain(path), (.80 + .30 * (o[2] + 1) / 2) * rng.uniform(.9, 1.1), 3 if k % 4 in (1, 3) else 2)
    for az, z0, L, bend, r_ in ((-30, .052, .134, -1, .016), (-52, .040, .154, -1, .017), (38, .048, .114, 1, .014), (64, .028, .140, 1, .015)):          # four that frame the face
        e = math.radians(az); d0 = unit((math.sin(e) * .09, -math.cos(e) * .09, z0)); p = skull(d0, .006); d = unit(d0 * .9 + [bend * .4, -.2, .45]); path = [p]; ups = [d0]; L *= HS
        for i in range(6): t = i / 5; d = unit(d + (unit(np.array([bend * (.60 - .45 * t), -.10 + .20 * t, -1.])) - d) * .46); p = p + d * L / 6; q, m, *_ = tree.find_nearest(Vector(p)); q, m = np.array(q), np.array(m); p = p + m * max(0, .012 - (p - q) @ m); path.append(p); ups.append(unit(m + d0))
        split(path, ups, r_ * 1.15 * HS * np.array([.6, 1, 1.05, 1., .9, .75, .5]), r_ * .55 * HS * np.array([.6, 1, 1, .9, .8, .65, .5]), sk.rigid(7, "Head"), 1.05, 3 if r_ > .015 else 2)

def hairline(az): return HS * np.interp(np.abs(az), [0, 30, 55, 75, 95, 125, 180], [.061, .057, .040, .010, -.004, -.050, -.070])

def circlet(sk, add, rigid, pipe, tree, ctr):
    """A thin gold band over the brow with a small beak, two feathers at the ear, a wrapped knot."""
    pts = []; 
    for az in np.linspace(-180, 180, 41): e = math.radians(az); z = np.interp(abs(az), [0, 60, 100, 180], [.050, .036, .030, .046]); d = unit((math.sin(e) * .09, -math.cos(e) * .09, z)); r = np.array(tree.ray_cast(Vector(ctr), Vector(d))[0]); pts.append(r + d * (.006 + .032 * step(abs(az), 26, 58)))
    pts = np.array(pts); up = [(0, 0, 1)] * 41; P, F = sweep(pts, up, [.0095] * 41, [.0045] * 41, [(-1, -.6), (-.8, .7), (0, 1.1), (.8, .7), (1, -.6)]); l_ = strip(P.reshape(41, 5, 3)[::2][:, [0, 2, 4]]); rigid("circlet", "gold", P, F, "Head", None, l_); f = pts[20]
    P, F = lathe([(-.030, .001), (-.016, .009), (0, .012), (.012, .008), (.018, .001)], n=8, squash=(1, .55)); K = frame((0, -.25, 1), (0, -1, 0)); P, F = subdivide(P, F); rigid("circlet_beak", "gold", f + 1.5 * P @ np.stack([K[:, 0], K[:, 2], K[:, 1]], 1).T + [0, -.005, -.002], F, "Head"); P, F = lathe([(0, .001), (.001, .0045), (.004, .003), (.0055, .001)], n=8); P, F = subdivide(P, F); K = frame((0, -1, .2), (0, 0, 1)); rigid("circlet_eye", "ember", f + 1.5 * P @ K.T + [0, -.015, -.002], F, "Head")
    for i, (dz, L, lean) in enumerate(((0, .23, .10), (.014, .185, .34), (-.016, .16, -.12))): p = pts[31] + [.006, 0, dz]; P, F, l, T = great_feather(p, (.62, .62, lean + .42), (.70, -.75, .1), L * 1.2, .032, .05, 30 + i); T = T * (1.05, 1.7, 6.) if i == 1 else T * 1.15; add(f"tail_ear{i}", "crimson", np.column_stack([P, sk.rigid(len(P), "Head")]), F, T, l)
    P, F = lathe([(-.004, .001), (-.004, .012), (.004, .013), (.007, .006), (.007, .001)], n=10); K = frame((1, -.2, .1), (0, 0, 1)); rigid("circlet_boss", "gold", pts[31] + 1.5 * P @ K.T, F, "Head"); kn = np.array([0, ctr[1] + .098 * HS, sk.head["hair_1"][2] + .012]); d = unit((0, 1, .5)); K = frame(d, (0, 0, 1)); P, F = lathe([(-.012, .020), (-.010, .025), (-.002, .0235), (.004, .026), (.012, .0245), (.018, .027), (.024, .0225)], n=16); P, F = subdivide(P, F); rigid("knot", "crimson", kn + 1.75 * P @ K.T, F, "Head")

def paint_skin(P, C, sk): return face.paint(P / HS, C, {k: v / HS for k, v in sk.face.items()})          # its sizes are those of a head of true size

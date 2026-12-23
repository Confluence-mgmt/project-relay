"""Jinwoo, from SPEC 12 and 36: wide shoulders, black swept hair, sleeveless dark gi, crimson cloth, wraps, oversized metal fists.
build() returns (skeleton, parts). A part is (name, paint, X, F, tint, low). tint multiplies the paint, one colour per point. low is
(points, faces, corner uvs) for the game mesh where we know a clean one, else None and gamemesh.py reduces the sculpt.
Names gamemesh.py and show.py act on, so use them only for this: "skin" (hidden parts are dropped, face gets more texture, paint_skin runs),
"lock" (one hair card, goes to the second material), "gi", "trousers", "sash_*" (cover skin), "eye*" and "brow*" (more texture),
"scalp" (less), "gi_*", "skirt*", "tail*" (budget of the cloth), "shoe*" (the lowest one stands on the ground)."""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from factory.human import Human, exaggerate, neighbours, smooth
from factory.shapes import *
from factory.shapes import _corners
from factory.skeleton import Skeleton
from heroes import jinwoo_face

M = "macrodetails/"
BODY = {M + "asian-male-young": .82, M + "caucasian-male-young": .18, M + "universal-male-young-maxmuscle-averageweight": 1., M + "proportions/male-young-maxmuscle-averageweight-idealproportions": .8,
        M + "height/male-young-maxmuscle-averageweight-maxheight": .35, "torso/torso-vshape-incr": .75, "torso/torso-muscle-pectoral-incr": .9, "torso/torso-muscle-dorsi-incr": .55, "torso/torso-scale-depth-incr": .35,
        "measure/measure-shoulder-dist-incr": 1.0, "measure/measure-waist-circ-decr": .25, "armslegs/l-upperarm-shoulder-muscle-incr": .95, "armslegs/l-upperarm-muscle-incr": 1.45, "armslegs/l-lowerarm-muscle-incr": 1.4,
        "armslegs/l-upperleg-muscle-incr": .5, "armslegs/l-lowerleg-muscle-incr": .4, "neck/neck-scale-horiz-incr": 1.2, "neck/neck-scale-depth-incr": .8, "stomach/stomach-tone-incr": .8,
        "chin/chin-width-incr": .30, "chin/chin-prominent-incr": .30, "chin/chin-bones-incr": .45, "chin/chin-height-incr": .15, "head/head-fat-decr": .50, "cheek/l-cheek-bones-incr": .35, "cheek/l-cheek-volume-decr": .15,
        "eyebrows/eyebrows-angle-down": .40, "eyebrows/eyebrows-trans-down": .35, "expression/units/asian/eyebrows-left-down": .40, "expression/units/asian/eyebrows-right-down": .40,
        "eyes/l-eye-scale-incr": .60, "eyes/l-eye-height1-incr": .5, "eyes/l-eye-height2-incr": .8, "eyes/l-eye-height3-incr": .5, "eyes/l-eye-corner2-up": .45, "eyes/l-eye-bag-decr": .4, "expression/units/asian/eye-left-opened-up": .15, "expression/units/asian/eye-right-opened-up": .15,
        "nose/nose-width1-decr": .35, "nose/nose-width2-decr": .40, "nose/nose-width3-decr": .50, "nose/nose-flaring-decr": .3, "nose/nose-volume-decr": .3, "nose/nose-greek-incr": .30, "nose/nose-point-up": .25, "nose/nose-scale-depth-decr": .15,
        "mouth/mouth-scale-horiz-decr": .15, "mouth/mouth-lowerlip-volume-incr": .35, "mouth/mouth-upperlip-volume-incr": .30, "mouth/mouth-angles-down": .15}
HEAD = 1.06


def ridge(x): return 1 - np.abs(np.sin(x)) ** .7                       # soft valley, sharp crest: reads as a fold, not as a wave
def outward(P, F):
    """Turns a closed shape right side out."""
    v = sum(P[f[0]] @ np.cross(P[f[i]], P[f[i + 1]]) for f in F for i in range(1, len(f) - 1)); return P, F if v > 0 else [f[::-1] for f in F]
def strip(rows, close=(1, 1)):
    """Rings of points to a clean tube with one straight unwrap: (points, faces, corner uvs)."""
    n, m, _ = rows.shape; P = rows.reshape(-1, 3); a = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(rows.mean(1), axis=0), axis=1))]); g = np.linalg.norm(np.roll(rows, -1, 1) - rows, axis=2).max(0); b = np.concatenate([[0], np.cumsum(g)]); F = []; U = []
    for i in range(n - 1):
        for j in range(m): F.append([i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j]); U.append(np.array([(b[j], a[i]), (b[j + 1], a[i]), (b[j + 1], a[i + 1]), (b[j], a[i + 1])]))
    c = rows[:, :, :]; f0 = P[F[0]]; out_ = np.dot(np.cross(f0[1] - f0[0], f0[3] - f0[0]), f0.mean(0) - np.concatenate([rows[0], rows[1]]).mean(0)) > 0
    for on, i in zip(close, (0, n - 1)):
        if on: q = rows[i] - rows[i].mean(0); e = np.linalg.svd(q)[2]; F.append([i * m + j for j in range(m)][::-1 if i == 0 else 1]); U.append(((q @ e[:2].T) + [b[-1] + .1, a[-1] * (i > 0)])[::-1 if i == 0 else 1])
    return P, F if out_ else [f[::-1] for f in F], U if out_ else [u[::-1] for u in U]
def blob(P, at, r): return np.exp(-((P - at) ** 2).sum(1) / (r * r))

def build():
    h = Human(BODY); base, F0, UV0, ids = h.part("body")
    top = base[:, 2].max(); amt = np.where(base[:, 2] > top - .30, .08, 1.0 + .5 * (np.abs(base[:, 0]) > .24)); h.v[ids] = exaggerate(base, F0, amt); jinwoo_face.sculpt(h)
    neck = h.joint("neck03____head"); wh = np.zeros(len(h.v))
    for S, s in (("L", "l"), ("R", "r")):
        for a, b, col, k in (("upperarm01", "lowerarm01", f"upperarm_{s}", .10), ("lowerarm01", "wrist", f"lowerarm_{s}", .13)):
            A_, B_ = h.joint(f"{a}.{S}____head"), h.joint(f"{b}.{S}____head"); u = (B_ - A_) / np.linalg.norm(B_ - A_); q = h.v - A_; t = q @ u; w0 = Skeleton(h).W; w0 = w0[:, list(Skeleton(h).names).index(col)]; h.v = h.v + (q - t[:, None] * u) * (k * w0)[:, None]
    hip = h.joint("upperleg01.L____head"); zs = h.joint("spine04____head")[2]                                        # sash height
    chains = [("sash_a1", "pelvis", (.115, -.135, zs)), ("sash_a2", "sash_a1", (.13, -.16, zs - .17)), ("sash_a3", "sash_a2", (.14, -.165, zs - .34)),
              ("sash_b1", "pelvis", (-.02, .155, zs)), ("sash_b2", "sash_b1", (-.02, .19, zs - .20)), ("sash_b3", "sash_b2", (-.02, .21, zs - .42))]
    PANELS = {"fl": (6, 62, .50, 1), "fr": (-62, -6, .50, 1), "sl": (58, 122, .44, 0), "sr": (-122, -58, .44, 0), "b": (128, 232, .60, 1)}                                   # skirt: from angle, to angle, length, pointed
    chains += [(f"skirt_{k}{i}", "pelvis" if i == 1 else f"skirt_{k}1", (.17 * math.sin(math.radians((a + b) / 2)), -.17 * math.cos(math.radians((a + b) / 2)), zs - .06 - .22 * (i - 1))) for k, (a, b, L, _) in PANELS.items() for i in (1, 2)]
    sk = Skeleton(h, chains); sk.fist = {}; c = sk.col; W = sk.W
    wh = W[:, c["Head"]]; h.v = neck + (h.v - neck) * (1 + (HEAD - 1) * wh[:, None]); sk.head["Head"] = h.joint("head____head")
    for g in h.groups:                                                    # eyes and lashes carry no weights: they belong to the head
        if "eye" in g and "joint" not in g: i = h.verts(g); h.v[i] = np.where(wh[i][:, None] > .5, h.v[i], neck + (h.v[i] - neck) * HEAD) if wh[i].max() < .5 else h.v[i]; sk.W[i] = sk.rigid(len(i), "Head")
    B0 = np.column_stack([h.v[ids], sk.W[ids]]); B1, F1 = subdivide(B0, F0)
    w = lambda X, *b: sum(X[:, 3 + c[n]] for n in b); xyz = lambda X: X[:, :3]
    tree = BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], F1); parts = []
    def add(name, paint, X, F, tint=None, low=None):
        parts.append((name, paint, X, F, np.ones((len(X), 3)) if tint is None else tint, low))
    def rigid(name, paint, P, F, bone, tint=None, low=None):
        P, F = outward(P, F); add(name, paint, np.column_stack([P, sk.rigid(len(P), bone)]), F, tint, low)

    # ---- skin: everything the clothes do not hide, with colour zones ------------------------------------------------------------
    for S, s in (("L", 1), ("R", -1)):                                       # deltoid tip, groove to the biceps, groove between biceps and triceps
        a_, b_ = h.joint(f"upperarm01.{S}____head"), h.joint(f"lowerarm01.{S}____head"); u = (b_ - a_) / np.linalg.norm(b_ - a_); out_ = np.array([s, 0, .55]); out_ -= u * (u @ out_); out_ /= np.linalg.norm(out_); fr = np.cross(u, out_); fr = fr if fr[1] < 0 else -fr; q = B1[:, :3] - a_; L = np.linalg.norm(b_ - a_); t = q @ u / L; th = np.degrees(np.arctan2(q @ fr, q @ out_)); arm_ = w(B1, f"upperarm_{S.lower()}", f"clavicle_{S.lower()}"); N_ = normals(B1, F1)
        vee = np.abs(th) / 62 + (t - .50) / .20; d_ = -.0075 * np.exp(-(vee / .33) ** 2) * (t > -.05) * (t < .62) * (np.abs(th) < 85) - .0060 * np.exp(-((th - 88) / 15) ** 2) * step(t, .25, .45) * (1 - step(t, .85, 1.)) - .0055 * np.exp(-((th + 82) / 15) ** 2) * step(t, .25, .45) * (1 - step(t, .85, 1.)) - .0035 * np.exp(-((np.abs(th) - 28) / 7) ** 2) * (t > 0) * (t < .36); B1[:, :3] += N_ * (d_ * np.clip(arm_ * 1.4, 0, 1))[:, None]
    hide = (B1[:, 2] < zs - .02) | (w(B1, "hand_l", "hand_r") > .6) | (w(B1, "calf_l", "calf_r", "thigh_l", "thigh_r") > .5)
    X, F, _ = select(B1, F1, ~hide); P = xyz(X); eye = {s: h.joint(f"eye.{s}____head") for s in "LR"}
    T = np.ones((len(X), 3)); up = lambda k, col: T.__imul__(1 + k[:, None] * (np.array(col) - 1))
    for j in ("lowerarm01.L____head", "lowerarm01.R____head"): up(blob(P, h.joint(j), .055) * .45, (1.10, .74, .66))
    for x in (-1, 1): up(blob(P, h.joint(f"upperarm01.{'L' if x > 0 else 'R'}____head") + [0, 0, .05], .07) * .30, (1.12, .84, .76))
    d_ = ((P - smooth(P, neighbours(len(P), F), 26)) * normals(X, F)).sum(1) / .0050; d_ = np.clip(d_, -1, 1) * (1 - np.clip(w(X, "Head"), 0, 1)); up(np.clip(-d_, 0, 1) * .85, (.55, .36, .32)); up(np.clip(d_, 0, 1) * .7, (1.25, 1.18, 1.10)); bare = ~hide[:len(B0)]; keep = [i for i, f in enumerate(F0) if all(bare[j] for j in f)]
    add("skin", "skin", X, F, T, (B1[:len(B0), :3], [F0[i] for i in keep], [UV0[i] for i in keep]))                  # the free body's own clean faces and unwrap
    for s in "lr":
        X, F, _, i = h.part(f"helper-{s}-eye"); X, F = subdivide(np.column_stack([X, sk.rigid(len(X), "Head")]), F); P = xyz(X); e = P.mean(0); r = (P[:, 1].max() - P[:, 1].min()) / 2
        q = (P - e) / r; d = np.hypot(q[:, 0] + (.10 if s == "l" else -.10), q[:, 2] - .06); t = np.ones((len(P), 3)) * [.95, .90, .86]; f = q[:, 1] < 0
        t[(d < .54) & f] = (.30, .10, .025); t[(d < .24) & f] = .012; t[(d > .47) & (d < .56) & f] = (.05, .02, .012); t[(np.hypot(q[:, 0] + .16, q[:, 2] - .30) < .15) & f] = 2.2; t *= (1 - .45 * step(q[:, 2], .25, .75))[:, None]; add(f"eye_{s}", "eye", X, F, t)
        lids = sorted((1, 2), key=lambda k: h.v[h.verts(f"helper-{s}-eyelashes-{k}"), 2].mean())
        for k in lids[1:]:                                                                                                 # upper lashes only: the lower ones read as make-up
            X, F, _, i = h.part(f"helper-{s}-eyelashes-{k}"); add(f"lash_{s}{k}", "ink", np.column_stack([X, sk.rigid(len(X), "Head")]), F)

    hv = h.v[h.verts("body")]; hv = hv[sk.W[h.verts("body"), c["Head"]] > .8]; sk.face = jinwoo_face.marks(h) | {"hair": np.array([0, (hv[:, 1].min() + hv[:, 1].max()) / 2 + .018, hv[:, 2].max() - .098])}

    # ---- gi: cut from the body along clean curves, then thickness, folds and a raised crimson-edged lapel --------------------------
    tor = select(B1, F1, (w(B1, "pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "upperarm_l", "upperarm_r") > .5) & (B1[:, 2] > zs - .05))[:2]
    X, F = subdivide(*tor); S0 = smooth(X[:, :3], neighbours(len(X), F), 10); X[:, :3] = .62 * X[:, :3] + .38 * S0; P = xyz(X); sh = h.joint("upperarm01.L____head"); el = h.joint("lowerarm01.L____head")
    d = (el - sh); d = d / np.linalg.norm(d); d = d * .55 + np.array([.83, 0, 0]); d /= np.linalg.norm(d); A = np.column_stack([np.abs(P[:, 0]), P[:, 1:]])
    arm = -.030 - (A - sh) @ d; nk = h.joint("neck01____head"); zv = zs + .03; zt = sh[2] + .05; k = np.clip((P[:, 2] - zv) / (zt - zv), 0, 1.3); x0 = .012 * (1 - k)
    vee = np.where(P[:, 1] < nk[1], np.abs(P[:, 0] - x0) - (.010 + .098 * k ** .9), 1.); hole = np.hypot(P[:, 0], (P[:, 1] - nk[1] - .005) * .92) - .086; hole = np.where(P[:, 2] > nk[2] - .04, hole, 1.)
    X = np.column_stack([X, vee, hole, arm]); X, F, _ = clip(X, F, np.minimum(np.minimum(vee, hole), arm)); vee, hole, arm = X[:, -3:].T; X = X[:, :-3]; P = xyz(X); lap = np.minimum(vee, hole)
    low = 1 - step(P[:, 2], zs + .02, zs + .30); fold = ridge(38 * (P[:, 2] * .9 + np.abs(P[:, 0]) * .75) + 3.2 * noise(P * 3, 3, 2)) * (.15 + .85 * low) * .0095 + ridge(26 * (np.abs(P[:, 0]) * .8 - P[:, 2] * .45) + 2.5 * noise(P * 3, 4, 2)) * (1 - low) * .0035
    band = 1 - step(lap, .040, .044); edge = 1 - step(lap, .009, .012); arm_edge = 1 - step(arm, .012, .015)
    g = .009 + fold * (1 - band) * (1 - arm_edge) + band * .008 + edge * .004 + arm_edge * .006 + .003 * noise(P * 5, 7) ; N = normals(X, F); X = grow(X, F, g, N)
    T = np.ones((len(X), 3)) * (1 - .22 * band)[:, None]; Y = np.column_stack([X, T, lap])
    def cloth(name, paint, Y, F, depth):
        a, b = rim(Y[:, :-4], F, depth); add(name, paint, a, b, np.concatenate([Y[:, -4:-1], np.ones((len(a) - len(Y), 3))]))
    a, b, _ = clip(Y, F, lap - .0001); cloth("gi", "gi", a, b, .012); 
    def cord(name, paint, X, F, radius, keep=lambda q: True):                                                              # a round cord along every open border
        n_, a_, _, _, nx = _corners(F); have = set(zip(a_.tolist(), a_[nx].tolist())); nxt = {i: j for i, j in have if (j, i) not in have}
        while nxt:
            st = next(iter(nxt)); loop = [st]
            while loop[-1] in nxt and (len(loop) == 1 or loop[-1] != st): loop.append(nxt.pop(loop[-1]))
            Q = X[loop]; L_ = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(Q[:, :3], axis=0), axis=1))])
            if L_[-1] < .08: continue
            u = np.linspace(0, L_[-1], int(L_[-1] / .012) + 2); Q = np.stack([np.interp(u, L_, Q[:, k]) for k in range(Q.shape[1])], 1); m_ = len(Q); Q = smooth(Q, np.array([(i, (i + d) % m_ if loop[-1] == st else min(max(i + d, 0), m_ - 1)) for i in range(m_) for d in (-1, 1)]), 3)
            if not keep(Q): continue
            sec_ = [(math.cos(t), math.sin(t)) for t in np.linspace(0, 2 * math.pi, 8, endpoint=False)]; P_, G = sweep(Q[:, :3], (.1, .2, 1), [radius] * m_, [radius] * m_, sec_); P_, G = outward(P_, G); rows = P_.reshape(m_, 8, 3)[::3][:, [0, 3, 5]]; add(name, paint, np.column_stack([P_, np.repeat(Q[:, 3:3 + len(sk.names)], 8, 0)]), G, None, strip(rows, close=(0, 0)))
    cord("gi_edge", "crimson", grow(X, F, .002), F, .0092, lambda q: np.abs(q[:, 0]).min() < .06)
    a, b, _ = clip(X, F, lap - .042); cord("gi_cord", "gold", grow(a, b, .0022), b, .0036, lambda q: q[:, 2].min() > zs - .06)
    bx, bz = Y[:, 0], Y[:, 2] - (sh[2] - .125); rho = np.hypot(bx, bz); far = np.where(Y[:, 1] > nk[1] - .02, 0, -1)                    # his mark on the back, where our camera sees it: three red cuts in a gold ring
    def mark(name, paint, f, up_=.0055): a, b, _ = clip(Y, F, np.where(far < 0, -1, f)); a[:, :3] += normals(a, b) * up_; cloth(name, paint, a, b, .008)
    mark("gi_ring", "gold", .0055 - np.abs(rho - .092) * (1 + .5 * (np.abs(np.arctan2(bz, bx) - .9) < .25)))
    for q in (-1, 0, 1): lean_ = bx - q * .036 - bz * .30 - .9 * bz ** 2; mark(f"tailmark_{q + 1}", "crimson", .0105 * np.sqrt(np.clip(1 - (bz / (.070 - .010 * abs(q))) ** 2, 0, 1)) - np.abs(lean_) - 1e-4)
    ang = np.radians(np.linspace(-112, 112, 25)); path = [nk + np.array([math.sin(t) * .090, math.cos(t) * .084 + .004, .022 + .018 * math.cos(t) - .020 * abs(t / 1.95) ** 3]) for t in ang]   # standing collar
    out = [np.array([math.sin(t) * .38, math.cos(t) * .42, 1.]) for t in ang]; sec = [(-1, .5), (0, .75), (.8, .8), (1, 0), (.8, -.8), (0, -.75), (-1, -.5)]; hgt = [.034 * (1 - .55 * (abs(t) / 1.96) ** 3) for t in ang]
    P, F = sweep(path, out, hgt, [.0065] * 25, sec); lo_ = strip(P.reshape(25, 7, 3)[::2]); P, F = subdivide(P, F); rigid("collar", "gi", P, F, "spine_03", None, lo_)
    P, F = sweep([p + o / np.linalg.norm(o) * (g_ + .001) for p, o, g_ in zip(path, out, hgt)], out, [.0055] * 25, [.0095] * 25, [(-1, .7), (0, 1), (1, .6), (1, -.6), (0, -1), (-1, -.7)]); lo_ = strip(P.reshape(25, 6, 3)[::2]); P, F = subdivide(P, F); rigid("collar_edge", "crimson", P, F, "spine_03", None, lo_)

    # ---- fitted trousers into tall boots ----------------------------------------------------------------------------------------------------
    leg = lambda X: w(X, "thigh_l", "thigh_r", "calf_l", "calf_r", "pelvis", "spine_01"); kn, an = h.joint("lowerleg01.L____head"), h.joint("foot.L____head"); top_ = kn[2] - .055
    X, F, _ = select(B1, F1, (leg(B1) > .5) & (B1[:, 2] > top_ - .05) & (B1[:, 2] < zs + .05)); X, F = subdivide(X, F); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 6); P = xyz(X); near = np.exp(-((P[:, 2] - kn[2]) / .10) ** 2) + .8 * np.exp(-((P[:, 2] - hip[2] + .06) / .12) ** 2)
    X = grow(X, F, .011 + .0095 * near * ridge(46 * P[:, 2] + 11 * np.abs(P[:, 0]) + 3 * noise(P * 3, 31, 2)) + .003 * noise(P * 5, 11)); X, F = rim(X, F, .010); add("trousers", "gi", X, F, np.ones((len(X), 3)) * .62)
    for s in "lr":
        X, F, _ = select(B1, F1, (w(B1, f"calf_{s}", f"foot_{s}") > .5) & (B1[:, 2] > .055) & (B1[:, 2] < top_ + .09)); X, F = subdivide(X, F); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 8); P = xyz(X); tp = top_ + .055 * step(-(P[:, 1] - kn[1]), -.02, .06) - P[:, 2]; X, F, tp = clip(X, F, tp); P = xyz(X)
        cuffs = 1 - step(tp, .030, .034); X = grow(X, F, .019 + .005 * cuffs + .006 * (1 - cuffs) * (1 - step(P[:, 2], .10, .24)) * ridge(60 * P[:, 2] + 2.5 * noise(P * 3, 6, 2)) + .010 * step(P[:, 2], .20, top_)); a, b = rim(X, F, .014); t = np.ones((len(a), 3)) * (1.25 + .45 * np.concatenate([1 - step(tp, .0, .05), np.ones(len(a) - len(X))]))[:, None]; add(f"boot_{s}", "leather", a, b, t)
        Y_ = np.column_stack([X, tp]); 
        for n_, p_, lo, hi, o_ in (("top", "gold", .002, .009, .004), ("band", "crimson", .034, .046, .006)): a, b, _ = clip(Y_, F, np.minimum(tp - lo, hi - tp)); a[:, :3] += normals(a, b) * o_; add(f"boot_{n_}_{s}", p_, *rim(a[:, :-1], b, .008))

    # ---- wraps: one long band wound round shin and forearm ------------------------------------------------------------------------------
    def wound(name, bones, a, b, lo, hi, pitch, thick, sign, paint="wrap"):
        X, F, _ = select(B1, F1, w(B1, *bones) > .35); u = (b - a) / np.linalg.norm(b - a); t = (xyz(X) - a) @ u; X, F, _ = select(X, F, (t > lo - .03) & (t < hi + .03)); X, F = subdivide(X, F, 2); P = xyz(X); t = (P - a) @ u
        X, F, _ = clip(X, F, np.minimum(t - lo, hi - t)); P = xyz(X); q = P - a; t = q @ u; q = q - t[:, None] * u; e1 = np.cross(u, (0, 1, .1)); e1 /= np.linalg.norm(e1); e2 = np.cross(u, e1); th = np.arctan2(q @ e2, q @ e1)
        ph = t / pitch + sign * th / (2 * math.pi) + .10 * noise(P * 6, 5, 2); f = ph - np.floor(ph); prof = .25 + .75 * step(f, 0, .10) * (1 - .55 * f) ; X = grow(X, F, thick * (.6 + prof) + .0012 * ridge(f * 9 + 3 * noise(P * 9, 8, 1)))
        tn = np.random.default_rng(3).uniform(.86, 1.08, 99)[(np.floor(ph).astype(int)) % 99]; add(name, paint, *rim(X, F, .01)[:2], np.concatenate([np.repeat(tn[:, None], 3, 1), np.ones((len(rim(X, F, .01)[0]) - len(X), 3))]))
    for s, S in (("l", "L"), ("r", "R")):
                e, r_ = h.joint(f"lowerarm01.{S}____head"), h.joint(f"wrist.{S}____head"); wound(f"armwrap_{s}", [f"lowerarm_{s}"], e, r_, .0, .20, .030, .0055, 1 if s == "l" else -1); u_ = h.joint(f"upperarm01.{S}____head"); LU = np.linalg.norm(e - u_); wound(f"bicepwrap_{s}", [f"upperarm_{s}", f"lowerarm_{s}"], u_, e, LU - .105, LU + .012, .030, .0055, 1 if s == "l" else -1)

    for s, S in (("l", "L"), ("r", "R")):                                      # greave: a curved plate on the shin with a gold rim
        k, a = h.joint(f"lowerleg01.{S}____head"), h.joint(f"foot.{S}____head"); x = (a - k) / np.linalg.norm(a - k); L = np.linalg.norm(a - k); z = np.array([.12 * (1 if s == "l" else -1), -1, 0]); z -= x * (x @ z); z /= np.linalg.norm(z); K = np.stack([x, np.cross(z, x), z], 1); o = k + z * -.004
        prof = [(.035, .088), (.10, .092), (.18, .088), (L - .10, .080), (L - .03, .078)]; span = 58
        def leaf(pr, g, span): P, F = lathe([(x_, r_ + g) for x_, r_ in pr], -span, span, 15, (.95, 1.)); an_ = np.arctan2(P[:, 1], P[:, 2]) / math.radians(span); P[:, 0] += .030 * (np.abs(an_) ** 2) * np.where(P[:, 0] < L - .12, 1, -1); return P, F
        P, F = leaf(prof, .010, span); P, F = subdivide(P, F, 2); P[:, 2] += .013 * np.exp(-(P[:, 1] / .009) ** 2) - .0050 * step(np.abs(P[:, 1]), .020, .026) * (1 - step(np.abs(P[:, 1]), .040, .046)) * step(P[:, 0], .07, .10) * (1 - step(P[:, 0], L - .12, L - .09)) + .0045 * np.sin(P[:, 0] * 31 + 5 * P[:, 1]) * np.sin(P[:, 1] * 47 + 1); f1 = o + P @ K.T; f1 = f1 if normals(f1, F)[len(f1) // 2] @ z > 0 else f1; F = F if normals(f1, F).mean(0) @ z > 0 else [q[::-1] for q in F]
        X, F2 = rim(f1, F, .012); add(f"greave_{s}", "steel", np.column_stack([X, sk.rigid(len(X), f"calf_{s}")]), F2)
        n_, a_, _, _, nx = _corners(F); have = set(zip(a_.tolist(), a_[nx].tolist())); nxt = {i: j for i, j in have if (j, i) not in have}; st = next(iter(nxt)); loop = [st]
        while nxt[loop[-1]] != st: loop.append(nxt[loop[-1]])
        path = f1[loop + loop[:2]]; P, F = sweep(path[::1], [z] * len(path), [.0058] * len(path), [.0058] * len(path), [(math.cos(t), math.sin(t)) for t in np.linspace(0, 2 * math.pi, 8, endpoint=False)]); rigid(f"greave_rim_{s}", "gold", P, F, f"calf_{s}")

    # ---- shoes: the foot with the toes melted, a sole, a strap -------------------------------------------------------------------------------
    for s, S in (("l", "L"), ("r", "R")):
        q = B1[(w(B1, f"foot_{s}", f"ball_{s}") > .30) & (B1[:, 2] < .14)][:, :3]; an, bl = h.joint(f"foot.{S}____head"), h.joint(f"toe2-1.{S}____head"); x = (bl - an) * [1, 1, 0]; x /= np.linalg.norm(x); y = np.array([-x[1], x[0], 0]); u, v_ = (q - an) @ x, (q - an) @ y
        U = np.linspace(u.min(), u.max(), 15); rows = []
        for k, uu in enumerate(U): i = np.abs(u - uu) < .022; rows.append((uu, (v_[i].max() + v_[i].min()) / 2, np.ptp(v_[i]) / 2, min(q[i, 2].max(), .125)))
        rows = np.array(rows); rows[:, 1:] = smooth(rows[:, 1:], np.array([(i, j) for i in range(15) for j in (i - 1, i + 1) if 0 <= j < 15]), 2); e = np.sqrt(np.clip(1 - ((np.arange(15) - 7) / 7.35) ** 6, .02, 1)); m = 24; P = []
        for (uu, mid_, hw, ht), k in zip(rows, e):
            for a in np.linspace(0, 2 * math.pi, m, endpoint=False):
                ca, sa = math.cos(a), math.sin(a); P.append(an * [1, 1, 0] + x * (uu * 1.05 + .004) + y * (mid_ + (hw * .92 + .011) * k * np.sign(ca) * abs(ca) ** .8) + np.array([0, 0, (.022 + (ht - .012) * k * max(0, sa) ** .75) if sa >= 0 else .022 - .022 * min(1, -sa * 3)]))
        P = np.array(P); F = [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(14) for j in range(m)] + [list(range(m))[::-1], list(range(14 * m, 15 * m))]; low_ = strip(P.reshape(15, m, 3)[[0, 1, 3, 5, 7, 9, 11, 13, 14]][:, ::2]); P, F = outward(P, F); P, F = subdivide(P, F, 2); t_ = (P - an) @ x; L = u.max()
        sole = 1 - step(P[:, 2], .024, .028); cap = step(t_, L * .60, L * .64); strap = step(t_, L * .20, L * .23) * (1 - step(t_, L * .40, L * .43)); g = sole * .007 + cap * (1 - sole) * .004 + strap * (1 - sole) * .006 + .0016 * ridge(70 * t_ + 2 * noise(P * 5, 2, 1)) * (1 - cap) * (1 - sole); P = P + normals(P, F) * g[:, None]; P[:, 2] = np.maximum(P[:, 2], 0)
        W_ = np.zeros((len(P), len(sk.names))); k = step(t_, (bl - an) @ x - .02, (bl - an) @ x + .02); W_[:, c[f"foot_{s}"]] = 1 - k; W_[:, c[f"ball_{s}"]] = k; t = np.ones((len(P), 3)) * (.95 - .35 * sole + .45 * strap)[:, None]; add(f"shoe_{s}", "leather", np.column_stack([P, W_]), F, t, low_)

    # ---- sash: three wound layers, a knot and long tails on their own bones ---------------------------------------------------------------------
    X, F, _ = select(B1, F1, (w(B1, "pelvis", "spine_01", "spine_02", "spine_03", "thigh_l", "thigh_r") > .6) & (np.abs(B1[:, 2] - zs) < .14)); X, F = subdivide(X, F); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 18); P = xyz(X); th = np.arctan2(P[:, 0], -P[:, 1])
    for k, (dz, tilt, ph, wd, off) in enumerate(((-.030, .020, .4, .040, .034), (.026, .022, 2.6, .040, .038), (-.004, .034, 4.4, .031, .049))):
        u = (P[:, 2] - zs - dz - tilt * np.sin(th + ph)) / wd; a, b, u = clip(X, F, 1 - np.abs(u)); u = 1 - u; q = xyz(a); prof = np.sqrt(np.clip(1 - (u * .96) ** 2, 0, 1)); tt = np.arctan2(q[:, 0], -q[:, 1])
        a = grow(a, b, off * .8 + .015 * prof + .0055 * ridge(120 * (q[:, 2] - tilt * np.sin(tt + ph)) + 2.2 * noise(q * 3.0, 20 + k, 2)) * prof); add(f"sash_{k}", "crimson", *rim(a, b, .02))
    def tail(name, start, pts, width, chain, seed, n=26):
        path = np.array([start] + pts, float); s_ = np.linspace(0, len(path) - 1, n); path = np.stack([np.interp(s_, range(len(path)), path[:, i]) for i in range(3)], 1); path[1:-1] = smooth(path, np.array([(i, j) for i in range(n) for j in (i - 1, i + 1) if 0 <= j < n]), 14)[1:-1]
        a = np.linspace(-1, 1, 15); r = np.random.default_rng(seed); p1, p2 = r.uniform(0, 6, 2); P = []; 
        for i, p in enumerate(path):
            t = i / (n - 1); wv = [.030 * width / .1 * math.sin(3.6 * x + p1 + 1.4 * t) * (.55 + .45 * t) * (1 - .3 * t) + .010 * math.sin(8.5 * x + p2 - 2 * t) for x in a]; wide = width * (.50 + .50 * min(1, t * 1.8)); nd = np.array(start[:2]) / np.linalg.norm(start[:2]); side = np.array([-nd[1], nd[0], 0]); ou = np.array([nd[0], nd[1], 0])
            P += [p + side * x * wide + ou * v - np.array([0, 0, 1]) * (.05 * width / .1 * (1 - abs(x)) * (t > .999)) for x, v in zip(a, wv)]
        P = np.array(P); m = len(a); F = [[i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j] for i in range(n - 1) for j in range(m - 1)]; W_ = np.zeros((len(P), len(sk.names))); zc = [sk.head[b][2] for b in chain]
        f = np.interp(P[:, 2], zc[::-1], [2, 1, 0]); lo = np.floor(f).astype(int).clip(0, 1)
        for q in range(len(P)): W_[q, c[chain[lo[q]]]] += 1 - (f[q] - lo[q]); W_[q, c[chain[lo[q] + 1]]] += f[q] - lo[q]
        X, F = subdivide(np.column_stack([P, W_]), F); bot = grow(X, F, -.007); k = len(X); n_, a_, face, st, nx = _corners(F); have = set(zip(a_.tolist(), a_[nx].tolist())); ed = [(i, j) for i, j in have if (j, i) not in have]
        P = np.column_stack([P, W_, np.repeat(np.linspace(0, 1, n), m)]); a, b = subdivide(P, [[i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j] for i in range(n - 1) for j in range(m - 1)]); tt = a[:, -1]
        for lo_, hi_ in ((.865, .880), (.905, .950)):
            q, g_, _ = clip(a[:, :-1], b, np.minimum(tt - lo_, hi_ - tt)); f1 = grow(q, g_, .003); f2 = grow(q, g_, -.010); add(name + "_band", "gold", np.concatenate([f1, f2]), g_ + [[i + len(q) for i in z_[::-1]] for z_ in g_])
        add(name, "crimson", np.concatenate([X, bot]), F + [[i + k for i in q[::-1]] for q in F] + [[j, i, i + k, j + k] for i, j in ed])
    belt = subdivide(*select(B1, F1, (w(B1, "pelvis", "spine_01", "spine_02", "thigh_l", "thigh_r") > .6) & (np.abs(B1[:, 2] - zs + .05) < .12))[:2]); belt[0][:, :3] = smooth(belt[0][:, :3], neighbours(len(belt[0]), belt[1]), 18); z = belt[0][:, 2] - (zs - .058) + .016 * step(-belt[0][:, 1], 0, .14)
    for n_, p_, half, at_, o_ in (("belt", "leather", .030, 0, .048), ("belt_up", "gold", .0055, .030, .053), ("belt_low", "gold", .0055, -.030, .053)): a, b, _ = clip(*belt, half - np.abs(z - at_)); a = grow(a, b, o_); add(n_, p_, *rim(a, b, .014))
    def at_waist(deg, z_, out_):                                                                                          # the outside of the body at this angle and height
        d = np.array([math.sin(math.radians(deg)), -math.cos(math.radians(deg)), 0]); hit = tree.ray_cast(Vector((d * .6 + [0, 0, z_])), Vector(-d))[0]; return (np.array(hit) if hit else d * .12 + [0, 0, z_]) + d * out_, d
    for i, deg in enumerate((-78, -52, 52, 78, 128, 180, 232)): c0, d = at_waist(deg, zs - .062, .062); K = np.stack([d, np.cross((0, 0, 1), d), (0, 0, 1)], 1); P, F = lathe([(-.004, .001), (-.004, .021), (.004, .023), (.009, .017), (.011, .011), (.016, .008), (.017, .001)], n=14); rigid("stud", "gold", c0 + P @ K.T, F, "pelvis", None, strip((c0 + P @ K.T).reshape(7, 14, 3)[[1, 3, 5, 6]][:, ::2], close=(0, 0)))
    c0, d = at_waist(0, zs - .068, .066); K = np.stack([d, np.cross((0, 0, 1), d), (0, 0, 1)], 1)
    for n_, p_, pr, sq in (("buckle", "gold", [(-.006, .001), (-.006, .058), (.006, .062), (.014, .054), (.012, .046), (.006, .040), (.006, .001)], (1.15, 1)), ("buckle2", "steel", [(.004, .001), (.004, .040), (.014, .036), (.020, .024), (.018, .001)], (1.15, 1)), ("gem", "crimson", [(.014, .001), (.014, .017), (.026, .011), (.029, .001)], (1, 1))): P, F = lathe(pr, n=8 if n_ == "gem" else 20, squash=sq, power=2.); P, F = subdivide(P, F); rigid(n_, p_, c0 + P @ K.T, F, "pelvis")
    P, F = block((.012, .046, .13), (.004, 0, -.105), (1, 1), .3, cuts=2); P[:, 1] *= 1 + 5 * (P[:, 2] + .105) * (P[:, 2] > -.17) - 9 * np.maximum(0, -.135 - P[:, 2]); rigid("pendant", "gold", c0 + P @ K.T, F, "skirt_fl1")
    def panel(key, a0, a1, L, pointed, n=15, m=25):
        rng_ = np.random.default_rng(a1 + 400); f1, f2 = rng_.uniform(0, 6, 2); P = []; E = []
        for i in range(n):
            t = i / (n - 1)
            for j in range(m):
                x = j / (m - 1); deg = (a0 + a1) / 2 + (x - .5) * (a1 - a0) * (1 + .10 * t); drop = L * t * (1 - (.30 * abs(2 * x - 1) ** 1.6 if pointed else .22 * (1 - x if a0 < 0 else x))); z_ = zs - .075 - drop; b_, d = at_waist(deg, z_, 0); r0 = np.linalg.norm(at_waist(deg, zs - .075, .050)[0][:2]); wave = (.024 * math.sin(4.4 * math.pi * x + f1) * (.35 + .65 * t) + .0085 * math.sin(11 * math.pi * x + f2 + 2 * t) * (1 - .4 * t)) * min(1, t * 3)
                P.append(d * max(r0 + .11 * t ** 1.3, np.linalg.norm(b_[:2]) + .030) + d * wave + [0, 0, z_]); E.append((min(x, 1 - x) * (a1 - a0) / 57.3 * .19, (1 - t) * L * .85, t))
        P, E = np.array(P), np.array(E); P = smooth(P, np.array([(i * m + j, (i + a) * m + j + b) for i in range(n) for j in range(m) for a, b in ((0, 1), (0, -1), (1, 0), (-1, 0)) if 0 <= i + a < n and 0 <= j + b < m]), 2); W_ = np.zeros((len(P), len(sk.names))); k = step(E[:, 2], .0, .35); q = step(E[:, 2], .35, .75); W_[:, c["pelvis"]] = 1 - k; W_[:, c[f"skirt_{key}1"]] = k * (1 - q); W_[:, c[f"skirt_{key}2"]] = k * q
        F = [[i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1] for i in range(n - 1) for j in range(m - 1)]; X, F = subdivide(np.column_stack([P, W_, E]), F); F = F if (normals(X, F) * X[:, :3] * [1, 1, 0]).sum(1).mean() > 0 else [f[::-1] for f in F]; X, E = X[:, :-3], X[:, -3:]; e = np.minimum(E[:, 0], E[:, 1]); g = (1 - step(e, .016, .019)) * .003
        a, b = rim(grow(X, F, g), F, .011); hem = .80 + .75 * (1 - step(e, .018, .055)) * step(E[:, 2], .15, .6); hem = np.concatenate([hem, np.full(len(a) - len(X), 1.2)]); add(f"skirt_{key}", "gi", a, b, hem[:, None] * [1.04, 1, .94]); inner = grow(X, F, -.0115); add(f"lining_{key}", "crimson", inner, [f[::-1] for f in F])
        a, b, e_ = clip(X, F, np.minimum(e - .0125, .0175 - e)); a = grow(a, b, .0055); add(f"skirt_line_{key}", "gold", *rim(a, b, .007))
    for k_, v_ in PANELS.items(): panel(k_, *v_)
    fx, fy = .125, -.150
    tail("tail_a", (fx, fy, zs), [(fx + .015, fy - .040, zs - .16), (fx + .03, fy - .030, zs - .34), (fx + .03, fy - .02, zs - .50)], .068, ["sash_a1", "sash_a2", "sash_a3"], 1)
    tail("tail_b", (fx - .05, fy - .008, zs), [(fx - .055, fy - .045, zs - .14), (fx - .06, fy - .035, zs - .28), (fx - .06, fy - .03, zs - .38)], .058, ["sash_a1", "sash_a2", "sash_a3"], 5)
    tail("tail_c", (-.02, .150, zs), [(-.02, .205, zs - .18), (-.02, .225, zs - .40), (-.02, .25, zs - .60)], .125, ["sash_b1", "sash_b2", "sash_b3"], 9)
    P, F = block((.075, .055, .085), (fx - .02, fy - .018, zs + .002), edge=.35, turn=rot("y", 24), cuts=3); P += normals(P, F) * (.006 * ridge(70 * P[:, 0] + 40 * P[:, 2]))[:, None]; rigid("knot", "crimson", P, F, "sash_a1")

    # ---- gauntlets, built once in their own frame: x to the knuckles, y to the thumb, z back of the hand ------------------------------------------
    for s, S in (("l", "L"), ("r", "R")):
        wr, el_ = h.joint(f"wrist.{S}____head"), h.joint(f"lowerarm01.{S}____head"); x = wr - el_; x /= np.linalg.norm(x); y = h.joint(f"finger2-1.{S}____head") - h.joint(f"finger5-1.{S}____head"); y -= x * (x @ y); y /= np.linalg.norm(y); z = np.cross(x, y); z = z if z[2] > 0 else -z; flip = np.cross(x, y) @ z < 0; K = np.stack([x, y, z], 1) * 1.24; sk.fist[s] = wr + K @ np.array([.195, 0, 0])
        def put(name, paint, shape, bone, cuts=0):
            P, F = shape
            if cuts: P, F = subdivide(P, F, cuts)
            P = wr + P @ K.T; rigid(f"{name}_{s}", paint, P, F, f"{bone}_{s}")
        arm_, hand = "lowerarm", "hand"; put("sleeve", "leather", lathe([(-.185, .056), (-.18, .064), (-.12, .067), (-.03, .066), (.02, .060), (.03, .03)], n=28), arm_, 1)
        pf = [(-.120, .098), (-.170, .100), (-.196, .101), (-.214, .094), (-.228, .080), (-.236, .064), (-.232, .046), (-.200, .040), (-.120, .040)]; P, F = lathe(pf, n=40); P, F = subdivide(P, F); th = np.arctan2(P[:, 1], P[:, 2]); P = P + normals(P, F) * (.0045 * ridge(150 * P[:, 0] + 1.6 * np.sin(3 * th + 1) + 2. * np.sin(th)))[:, None]; put("cuff", "crimson", (P, F), arm_)
        def plate(x0, x1, r0, r1, span=180, t=.009, tip=.018):
            pr = [(x0, r0 - t), (x0, r0 - .001), (x0 + .004, r0 + .001), (x0 + (x1 - x0) * .35, r0 + (r1 - r0) * .30), (x0 + (x1 - x0) * .7, r0 + (r1 - r0) * .66), (x1 - .004, r1 + .001), (x1, r1 - .001), (x1, r1 - t), (x0 + (x1 - x0) * .5, (r0 + r1) / 2 - t), (x0, r0 - t)]
            P, F = lathe(pr, -span, span, 33, (1., .92), 2.7); a = np.arctan2(P[:, 1], P[:, 2]); P[:, 0] += tip * np.cos(a) ** 3 * (P[:, 0] > (x0 + x1) / 2) - .012 * np.cos(a) ** 3 * (P[:, 0] <= (x0 + x1) / 2); return P, F
        def trim(x1, r1, span=180, tip=.018, rr=.0062):
            pr = [(x1 + math.cos(q) * rr * 1.25, r1 + math.sin(q) * rr) for q in np.linspace(0, 2 * math.pi, 9)]; P, F = lathe(pr, -span, span, 33, (1., .92), 2.7); a = np.arctan2(P[:, 1], P[:, 2]); P[:, 0] += tip * np.cos(a) ** 3; return P, F
        for k, (x0, x1, r0, r1) in enumerate(((-.062, .012, .094, .078), (-.120, -.044, .105, .084), (-.186, -.100, .121, .092))):
            put(f"plate{k}", "steel", plate(x0, x1, r0, r1), arm_, 1); put(f"trim{k}", "gold", trim(x0, r0 + .001, tip=-.012), arm_, 1)
        put("ember_a", "ember", lathe([(-.074, .0885), (-.060, .0885)], -100, 100, 17, (1, .92), 2.7), arm_); 
        for q in (-62, 62): P, F = lathe([(-.166, .1130), (-.162, .1180), (-.134, .1080), (-.130, .1030)], q - 9, q + 9, 5, (1, .92), 2.7); put(f"vent{q}", "ember", (P, F), arm_)
        fin = [(.010, 0, .074), (-.07, 0, .104), (-.16, 0, .146), (-.255, 0, .196)]; P, F = sweep(np.array(fin), (0, 1, 0), [.013, .020, .020, .004], [.012, .020, .024, .006], [(-1, -.8), (-.55, .5), (0, 1.1), (.55, .5), (1, -.8)]); put("fin", "gold", (P, F), arm_, 2)
        for q in (-52, 52): P, F = sweep(np.array([(-.03, 0, .080), (-.09, 0, .102), (-.15, 0, .128), (-.205, 0, .158)]), (0, 1, 0), [.010, .016, .016, .003], [.010, .016, .018, .005], [(-1, -.8), (-.55, .5), (0, 1.1), (.55, .5), (1, -.8)]); put(f"fin{q}", "steel", (P @ rot("x", q).T, F), arm_, 2)
        put("palm", "steel", block((.155, .168, .105), (.082, 0, -.012), (.98, .9), .30, cuts=2), hand); put("back", "steel", block((.135, .176, .052), (.070, 0, .058), (.94, .72), .26, cuts=2), hand)
        put("back2", "gold", block((.088, .108, .022), (.066, 0, .085), (.7, .8), .25, rot("y", 4), 2), hand); put("core", "ember", block((.046, .046, .026), (.064, 0, .092), (1, 1), .2, rot("z", 45), 2), hand)
        put("wristring", "gold", lathe([(.012 + math.cos(q) * .010, .074 + math.sin(q) * .010) for q in np.linspace(0, 2 * math.pi, 9)], n=28, power=2.7), hand, 1)
        for i in range(4):
            yy = -.0660 + i * .044; big = (1., 1.08, 1.05, .92)[3 - i]; lean = (i - 1.5) * -3
            put(f"f{i}a", "steel", block((.084, .0445, .062 * big), (.170, yy, .020), (.88, .82), .40, rot("z", lean) @ rot("y", 14), 2), hand); put(f"f{i}b", "steel", block((.046, .0435, .072 * big), (.196, yy * 1.02, -.030), (.80, .86), .42, rot("z", lean) @ rot("y", -8), 2), hand)
            put(f"f{i}n", "gold", block((.016, .028, .046 * big), (.219, yy * 1.02, -.030), (.55, .6), .3, rot("y", -8), 2), hand); put(f"f{i}c", "leather", block((.085, .043, .044), (.150, yy, -.072), (.95, .95), .4, cuts=2), hand)
            put(f"k{i}", "gold", block((.062, .036, .034), (.182, yy, .056 * big), (.35, .30), .20, rot("z", lean) @ rot("y", 6), 2), hand); put(f"band{i}", "gold", block((.009, .0425, .062 * big), (.142, yy, .024), (1, 1), .2, rot("y", 14), 1), hand)
        put("bar", "steel", block((.044, .182, .034), (.128, 0, .062), (.8, .7), .35, rot("y", 12), 2), hand)
        put("th1", "steel", block((.088, .046, .056), (.098, .098, -.022), (.9, .85), .28, rot("z", -10), 2), hand); put("th2", "steel", block((.072, .044, .046), (.166, .082, -.046), (.85, .8), .3, rot("z", -48), 2), hand); put("thk", "gold", block((.050, .020, .036), (.100, .124, -.016), (.8, .7), .25, rot("z", -10), 2), hand)

    # ---- hair: carved locks in rows, swept back and to his left -------------------------------------------------------------------------------------
    hv = h.v[h.verts("body")]; hv = hv[sk.W[h.verts("body"), c["Head"]] > .8]; tp = hv[:, 2].max(); ctr = np.array([0, (hv[:, 1].min() + hv[:, 1].max()) / 2 + .018, tp - .098]); rng = np.random.default_rng(11)
    X, F, _ = select(B1, F1, w(B1, "Head") > .6); q = X[:, :3] - ctr; az = np.degrees(np.arctan2(np.abs(q[:, 0]), -q[:, 1])); line = np.interp(az, [0, 35, 60, 80, 100, 130, 180], [.062, .057, .036, .000, .004, -.052, -.070]); a, b, u = clip(X, F, q[:, 2] - line - .004 * noise(X[:, :3] * 9, 3, 1)); a = grow(a, b, .0015 + .007 * step(u, 0, .05)); add("scalp", "hair", a, b, np.ones((len(a), 3)) * .75)
    def lock(az, el, L, r, flow, lift, n=15, curl=0., root=.001, layer=0., drop=.9):
        a, e = math.radians(az), math.radians(el); n_ = np.array([math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)]); hit = tree.ray_cast(Vector(ctr), Vector(n_)); p = np.array(hit[0]) + n_ * root; d = n_ * lift * .45 + np.array(flow, float) * .6; d /= np.linalg.norm(d); path = [p]; up_ = [n_]
        for i in range(n - 1):
            t = i / (n - 1); f = np.array(flow, float) + np.array([curl * t, 0, -drop * t * t]); d = d + (f / np.linalg.norm(f) - d) * .24; d /= np.linalg.norm(d); p = p + d * L / (n - 1); q, m, _, _ = tree.find_nearest(Vector(p)); q, m = np.array(q), np.array(m); gap = (p - q) @ m; need = .006 + layer * math.sin(min(1, t * 1.9) * math.pi / 2) * (1 - .35 * step(t, .6, 1.))
            if gap < need: p = p + m * (need - gap)
            path.append(p); up_.append(m)
        path = np.array(path); T_ = np.gradient(path, axis=0); side = np.cross(up_, T_); side = smooth(side, np.array([(i, j) for i in range(n) for j in (i - 1, i + 1) if 0 <= j < n]), 3); t = np.linspace(0, 1, n); wd = r * 1.08 * (.22 + .78 * np.sin(np.minimum(t / .30, 1) * math.pi / 2)) * (1 - t ** 2.4) ** .9 + .0005
        q = [0, 2, 5, 8, 11, 14] if r > .024 else [0, 3, 6, 10, 14]; wide = np.maximum(r * 1.50 * (.45 + .55 * np.minimum(t / .25, 1)) * (1 - .62 * t ** 1.3), .002)      # a card: the texture cuts the strands and the tip
        rows = np.stack([sweep(path, side, wide, wide * .30, [e])[0] for e in ((-1, 0), (0, 1.), (1, 0))], 1)[q]; v = int(rng.integers(4)); P = rows.reshape(-1, 3); F = [[i * 3 + k, i * 3 + k + 1, i * 3 + k + 4, i * 3 + k + 3] for i in range(len(q) - 1) for k in (0, 1)]
        uv = np.array([((v + .03 + .47 * k) / 4, 1 - t[i]) for i in q for k in range(3)]); add("lock", "hair", np.column_stack([P, sk.rigid(len(P), "Head")]), F, None, (P, F, [uv[f] for f in F]))
    J = lambda s: rng.uniform(-s, s)
    def layer(count, a0, a1, el, L, r, flow, lift, lay, curl=.10, wild=.13, drop=.9):
        n_ = max(3, round(count * .55))                                                                                      # few clumps, each one broad card and two finer ones that share its way
        for az in np.linspace(a0, a1, n_):
            az = az + J(5); sd = math.sin(math.radians(az)); f = np.array([flow[0] + .55 * sd * abs(sd) + J(wild * 1.35), flow[1] + J(wild), flow[2] + J(wild * 1.2)]); L_ = L * rng.uniform(.82, 1.18); l_ = lay * rng.uniform(.8, 1.3); cu = curl + J(.2)
            for da, k_, wide, up_ in ((0, 1., 1.75, 0), (-5.5, .90, .95, .004), (5.5, .86, .95, .004)):
                g_ = f - np.array([.020 * da * math.cos(math.radians(az)), .020 * da * sd, 0]); lock(az + da, (el(az) if callable(el) else el) + J(2.5), L_ * k_ * rng.uniform(.94, 1.06), r * wide, g_ + rng.normal(size=3) * .03, lift, curl=cu, layer=l_ + up_, drop=drop)
    line_ = lambda az: np.interp(abs(az), [0, 35, 60, 80, 100, 130, 180], [27, 25, 14, 0, 3, -14, -20])                                                     # just on the hairline
    layer(17, 100, 260, lambda a: -14 if abs(a - 180) < 55 else 2, .15, .017, (0, .45, -1), .2, .008); layer(17, 95, 265, 8, .20, .018, (0, .60, -.95), .25, .014)                # nape and back, low
    layer(9, -100, -56, lambda a: line_(a) + 3, .19, .0145, (0, 1, -.42), .12, .008, wild=.07); layer(9, 56, 100, lambda a: line_(a) + 3, .19, .0145, (0, 1, -.42), .12, .008, wild=.07)       # temples, combed back
    layer(17, 90, 270, 28, .25, .019, (.02, .75, -.75), .3, .020); layer(15, 85, 275, 48, .28, .020, (.04, .9, -.55), .3, .026)
    layer(9, -86, -48, lambda a: line_(a) + 13, .26, .0160, (0, 1, -.30), .18, .015, wild=.08); layer(9, 48, 86, lambda a: line_(a) + 13, .26, .0160, (0, 1, -.30), .18, .015, wild=.08)
    layer(13, -80, 80, 82, .29, .0195, (.06, 1, -.20), .25, .034, drop=1.2); layer(14, -80, 80, 69, .31, .0190, (.06, 1, -.14), .30, .034, drop=1.2)
    layer(15, -64, 64, 54, .32, .0180, (.05, 1, -.08), .40, .032, wild=.10, drop=1.2); layer(23, -62, 62, lambda a: line_(a) - 1, .31, .0160, (.04, 1, .02), .62, .027, wild=.05, drop=1.2)
    for az, el, L, r, fl in ((-30, 42, .150, .0062, (-.42, -.42, -.62)), (-22, 44, .185, .0085, (-.30, -.52, -.62)), (-16, 43, .125, .0050, (-.12, -.50, -.72)), (14, 43, .165, .0072, (.40, -.46, -.62)), (21, 42, .120, .0052, (.52, -.36, -.66))): lock(az, el, L, r, fl, .75, layer=.004)      # a few loose strands
    return sk, parts

def paint_skin(P, C, sk): return jinwoo_face.paint(P, C, sk.face)

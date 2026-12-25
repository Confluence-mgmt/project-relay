"""Mira, from SPEC 15 and 36: a battle mystic with a ring staff, an upright posture and orbiting bronze beads. The idea is a bell: she keeps one, and what she does
rings outwards. So everything on her is a circle: ring, bell, beads, the round cape, the hoop of braid behind her head. docs/characters/MIRA.md.
build() returns (skeleton, parts) as heroes/jinwoo.py explains."""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from factory.human import Human, exaggerate, neighbours, smooth
from factory.shapes import *
from heroes.jinwoo import outward, ridge, strip
from mira import face, look
from mira.face import hairline
from mira.rig import ARM, BEADS, Rig, curl, frame, unit
from mira.weave import cloth, finer, pick, plait, soft, tube, turned

M = "macrodetails/"; U = "female-young-averagemuscle-averageweight"
BODY = {M + "african-female-young": .72, M + "caucasian-female-young": .10, M + "asian-female-young": .18, M + f"universal-{U}": 1., M + f"proportions/{U}-idealproportions": .9, M + f"height/{U}-maxheight": .5,
        "torso/torso-vshape-incr": .15, "measure/measure-waist-circ-decr": .25, "armslegs/upperlegs-height-incr": .30, "armslegs/lowerlegs-height-incr": .45, "armslegs/l-hand-scale-incr": .25, "neck/neck-scale-vert-incr": .45,
        "head/head-oval": .55, "head/head-fat-decr": .25, "chin/chin-width-decr": .40, "chin/chin-triangle": .30, "chin/chin-bones-decr": .5, "cheek/l-cheek-bones-incr": .75, "cheek/l-cheek-volume-decr": .25,
        "eyes/l-eye-scale-incr": 1.6, "eyes/l-eye-height2-incr": .30, "eyes/l-eye-height3-incr": .25, "eyes/l-eye-corner2-up": .45, "eyes/l-eye-bag-decr": .6,
        "nose/nose-width3-decr": .45, "nose/nose-width1-decr": .3, "nose/nose-width2-decr": .3, "nose/nose-volume-decr": .3, "mouth/mouth-lowerlip-volume-incr": .75, "mouth/mouth-upperlip-volume-incr": .75, "mouth/mouth-cupidsbow-incr": .3}
TALL = 1.86
HEAD, HAND, BOOT = 1.34, 1.20, 1.16          # larger than life where our camera looks from above
GRIP = {2: (52, 72, 40), 3: (56, 74, 40), 4: (60, 72, 40), 5: (64, 70, 40), 1: (28, 30, 25)}          # round the staff
OPEN = {2: (6, 14, 8), 3: (12, 18, 10), 4: (18, 22, 14), 5: (24, 24, 16), 1: (4, 8, 6)}          # the free hand, open
JADE = (.045, .42, .33)                      # on pearl cloth this tint is jade: the inside of everything white
RING, RING_R = .79, .275                     # the ring of the staff: how far over her fist, how wide


def build():
    h = Human(BODY); S0 = TALL / h.v[h.verts("body"), 2].max(); h.v = h.v * S0; HS = HEAD * S0 / 1.037; base, F0, UV0, ids = h.part("body"); top = base[:, 2].max(); h.v[ids] = exaggerate(base, F0, np.where(base[:, 2] > top - .28, .05, .40))
    hands = {"L": curl(h, "L", OPEN), "R": curl(h, "R", GRIP)}
    for S in "LR":                                                                         # hands a fifth larger
        o = h.joint(f"wrist.{S}____head"); k = np.zeros(len(h.v))
        for b, (i, x) in h.weights.items():
            if b.endswith("." + S) and b.startswith(("wrist", "metacarpal", "finger")): k[i] += x
        for b, i in h.joint_ids.items():
            if f".{S}_" in b and b.startswith(("metacarpal", "finger")): k[i] = 1.
        h.v = h.v + (h.v - o) * (HAND - 1) * k.clip(0, 1)[:, None]
    face.sculpt(h); neck = h.joint("neck03____head"); nk = h.joint("neck01____head"); zs = h.joint("spine04____head")[2]; J = lambda n, S: h.joint(f"{n}.{S}____head"); sh, kn, an, hip = J("upperarm01", "L"), J("lowerleg01", "L"), J("foot", "L"), J("upperleg01", "L"); pel = h.joint("root____head")

    # ---- her own bones -----------------------------------------------------------------------------------------------------------------------------------
    g = hands["R"]; V = g["across"]; A = unit(g["fwd"] - V * (V @ g["fwd"])); f3 = [J(f"finger3-{i}", "R") for i in (1, 2, 3)]; grip = sum(f3) / 3 * .55 + f3[0] * .45 + g["palm"] * .010; K = frame(V, A)          # up the shaft, where the ring looks, across
    hook = grip + V * (RING + RING_R - .030); SK = {"fl": 40, "sl": 95, "b": 180, "sr": -95, "fr": -40}; at_ = lambda deg, r, z: (r * math.sin(math.radians(deg)), -r * math.cos(math.radians(deg)) + .01, z)
    chains = [("staff", "hand_r", grip), ("bell", "staff", hook)] + [(f"skirt_{k}{i}", "pelvis" if i == 1 else f"skirt_{k}1", at_(a, .17 if i == 1 else .25, zs - .09 if i == 1 else .60)) for k, a in SK.items() for i in (1, 2)]
    chains += [(f"sash_a{i}", "pelvis" if i == 1 else f"sash_a{i - 1}", (0, y, z)) for i, y, z in ((1, -.165, zs - .06), (2, -.205, .80), (3, -.225, .59))]
    side = {}
    for s, S in (("l", "L"), ("r", "R")): e, r = J("lowerarm01", S), J("wrist", S); chains.append((f"sleeve_{s}", f"lowerarm_{s}", e + (r - e) * .30)); d = unit(r - e); q = np.array([0, 0, -1.]); side[f"sleeve_{s}"] = unit(q - d * (q @ d))
    C = pel + [0, -.02, .10]; out = [np.array([math.sin(a), -math.cos(a), 0]) for a in np.radians(np.arange(BEADS) * 360 / BEADS + 12)]
    chains += [(f"bead_{i}{k}", "pelvis" if k == "a" else f"bead_{i}a", C + d * (0 if k == "a" else ARM[0])) for i, d in enumerate(out) for k in "ab"]
    ctr0 = neck + (h.joint("head____head") - neck) * HEAD; chains += [("hair_1", "Head", (0, .115, nk[2] + .115)), ("hair_2", "hair_1", (0, .205, nk[2] - .10)), ("hair_3", "hair_2", (0, .235, nk[2] - .33))]
    sk = Rig(h, chains); sk.staffframe = K; gl = hands["L"]; sk.handframe = frame(gl["fwd"], gl["across"]); sk.hang = side | {"bell": -V}; sk.fist = {"l": J("finger3-1", "L"), "r": grip}; sk.held = dict(along=V, face=A, ring=RING, foot=1.12, bell=-V, beads=[C + d * sum(ARM) for d in out], **side); c = sk.col; W = sk.W
    wh = W[:, c["Head"]].copy(); h.v = neck + (h.v - neck) * (1 + (HEAD - 1) * wh[:, None]); sk.head["Head"] = h.joint("head____head")
    for q in h.groups:
        if "eye" in q and "joint" not in q: i = h.verts(q); h.v[i] = neck + (h.v[i] - neck) * HEAD if wh[i].max() < .5 else h.v[i]; sk.W[i] = sk.rigid(len(i), "Head")
    Wb = sk.W[ids]; Eb = neighbours(len(ids), F0); near_ = np.minimum(np.linalg.norm(h.v[ids] - J("upperarm01", "L"), axis=1), np.linalg.norm(h.v[ids] - J("upperarm01", "R"), axis=1)); k_ = (1 - step(near_, .07, .17))[:, None]; sk.W[ids] = Wb * (1 - k_) + smooth(Wb, Eb, 7) * k_          # a shoulder turns as one round mass
    B0 = np.column_stack([h.v[ids], sk.W[ids]]); B1, F1 = subdivide(B0, F0); w = lambda X, *b: sum(X[:, 3 + c[n]] for n in b); parts = []; nb = len(sk.names); TREE = lambda ok: BVHTree.FromPolygons([Vector(p) for p in B1[:, :3]], [f for f in F1 if ok[f].max() < .3])
    tree = TREE(np.zeros(len(B1))); arms = w(B1, "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "hand_l", "hand_r"); trunk = TREE(arms); under = TREE(w(B1, "Head", "hand_l", "hand_r") + (B1[:, 2] > nk[2] + .035)); tops = [f for f in F1]

    def add(name, p, X, F, tint=None, low=None): parts.append((name, p, X, F, np.ones((len(X), 3)) * (1 if tint is None else tint), low))
    def own(P, *bones): W_ = np.zeros((len(P), nb)); [W_.__setitem__((slice(None), c[b]), k) for b, k in bones]; return W_
    def solid(name, p, made, bone, tint=None, at=(0, 0, 0), K_=np.eye(3), detail=True):
        """A finished piece with its light version, moved to its place, hanging on one bone (or with weights of its own)."""
        P, F, l = made[:3]; go = lambda q: np.asarray(at) + q @ np.asarray(K_).T; P, F = outward(go(P), F); L = go(l[0]); G, u = l[1], l[2]
        L0 = L - L.mean(0); v = sum(L0[f[0]] @ np.cross(L0[f[i]], L0[f[i + 1]]) for f in G for i in range(1, len(f) - 1)); G, u = (G, u) if v > 0 else ([f[::-1] for f in G], [q[::-1] for q in u]); add(name, p, np.column_stack([P, sk.rigid(len(P), bone) if isinstance(bone, str) else bone]), F, tint, (L, G, u))
    def near(P, no=("Head", "neck_01", "hand_l", "hand_r")):
        """Bone weights of the skin that is nearest."""
        out = np.zeros((len(P), nb))
        for i, p in enumerate(P): f = F1[tree.find_nearest(Vector(p))[2]]; d = 1 / (np.linalg.norm(B1[f, :3] - p, axis=1) + 1e-4); out[i] = (B1[f, 3:] * d[:, None]).sum(0) / d.sum()
        out[:, [c[b] for b in no]] = 0; return out / out.sum(1, keepdims=True).clip(1e-6)
    def ray(o, d, t=trunk): r = t.ray_cast(Vector(o), Vector(unit(d))); return np.array(r[0]) if r[0] is not None else None
    def waist(deg, z, off): d = np.array([math.sin(math.radians(deg)), -math.cos(math.radians(deg)), 0]); p = ray(d * .7 + [0, 0, z], -d); return (p if p is not None else d * .12 + [0, 0, z]) + d * off, d
    def lay(name, p, S, W_, thick, rows, cols, wrap=False, away=None, tint=None, inside=JADE, hem=None):
        """A cloth on its bones. tint: colours of the outside as a grid. hem: (paint, half width, half height, tint) of a tube along its last row."""
        P, F, l, inn, r, cc = cloth(S, thick, rows, cols, wrap, away); T = np.ones((*S.shape[:2], 3)) if tint is None else tint; T = np.concatenate([T.reshape(-1, 3), np.ones((S.shape[0] * S.shape[1], 3)) * np.array(inside) * (.75 + .25 * step(np.repeat(np.linspace(0, 1, S.shape[0]), S.shape[1]), .3, 1))[:, None]]); Wr = W_.reshape(-1, nb); add(name, p, np.column_stack([P, np.concatenate([Wr, Wr])]), F, T, l)
        if hem: edge = S[-1]; up = np.gradient(S, axis=0)[-1]; made = tube(edge, up, hem[1], hem[2], wrap, cc, 10, 4); solid(name + "_hem", hem[0], made, np.repeat(W_[-1], 10, 0), hem[3])
        return P

    # ---- skin: head and neck, hands, eyes ----------------------------------------------------------------------------------------------------------------
    see = lambda X: (X[:, 2] > nk[2] - .055) & (np.abs(X[:, 0]) < .13); X, F, _ = select(B1, F1, see(B1)); P = X[:, :3]; b_ = see(B0); keep = [i for i, f in enumerate(F0) if all(b_[j] for j in f)]; add("skin", "skin", X, F, None, (B1[:len(B0), :3], [F0[i] for i in keep], [UV0[i] for i in keep]))
    for s, S in (("l", "L"), ("r", "R")):
        e, r = J("lowerarm01", S), J("wrist", S); t = lambda X: (X[:, :3] - e) @ unit(r - e) / np.linalg.norm(r - e); ok = lambda X: (w(X, f"hand_{s}", f"lowerarm_{s}") > .6) & (t(X) > .86); X, F, _ = select(B1, F1, ok(B1)); X, F = subdivide(X, F); P = X[:, :3]; cr = np.zeros(len(P))
        for f_ in range(2, 6):
            for k_ in (1, 2, 3): cr = np.maximum(cr, np.exp(-(np.linalg.norm(P - h.joint(f"finger{f_}-{k_}.{S}____head"), axis=1) / (.012 * HAND)) ** 2))
        inner = np.clip(normals(X, F) @ hands[S]["palm"], 0, 1); add(f"palm_{s}", "skin", X, F, (np.array([1, 1, 1]) + inner[:, None] * np.array((.55, .42, .36))) * (1 + .18 * cr)[:, None])
        X, F, _, i = h.part(f"helper-{s}-eye"); X, F = subdivide(np.column_stack([X, sk.rigid(len(X), "Head")]), F, 2); P = X[:, :3]; e = P.mean(0); r = (P[:, 1].max() - P[:, 1].min()) / 2; q = (P - e) / r; d = np.hypot(q[:, 0] + (.07 if s == "l" else -.07), q[:, 2] - .02); t = np.ones((len(P), 3)) * [.90, .88, .84]; f = q[:, 1] < 0
        ir = (d < .53) & f; t[ir] = np.array([.10, .38, .25]) * (.35 + 1.1 * (d[ir] / .53)[:, None]); t[(d < .27) & f] = .006; t[(d > .45) & (d < .56) & f] = (.012, .045, .035); t[(np.hypot(q[:, 0] + .17, q[:, 2] - .25) < .10) & f] = 1.9; t *= (1 - .50 * step(q[:, 2], .25, .75))[:, None]; add(f"eye_{s}", "eye", X, F, t)
        for k in sorted((1, 2), key=lambda k: h.v[h.verts(f"helper-{s}-eyelashes-{k}"), 2].mean())[1:]: X, F, _, i = h.part(f"helper-{s}-eyelashes-{k}"); add(f"lash_{s}{k}", "ink", np.column_stack([X, sk.rigid(len(X), "Head")]), F)
    hv = B0[B0[:, 3 + c["Head"]] > .8, :3]; ctr = np.array([0, (hv[:, 1].min() + hv[:, 1].max()) / 2 + .012 * HS, hv[:, 2].max() - .098 * HS]); sk.face = face.marks(h) | {"hair": ctr}; sk.hs = HS

    # ---- the coat over her chest and arms, trousers, boots ---------------------------------------------------------------------------------------------------
    ad = {S: unit(J("lowerarm01", S) - J("upperarm01", S)) for S in "LR"}; X, F = subdivide(*select(B1, F1, (w(B1, "pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r") > .5) & (B1[:, 2] > zs - .10))[:2]); P = X[:, :3]
    arm = np.min([np.where(P[:, 0] * sg > .10, .30 - np.einsum("ij,j->i", P - J("lowerarm01", S), unit(J("wrist", S) - J("lowerarm01", S))) / .245, 1) for S, sg in (("L", 1), ("R", -1))], 0); hole = np.where(P[:, 2] > nk[2] - .06, np.hypot(P[:, 0], P[:, 1] - nk[1]) - .064, 1.); X, F, _ = clip(X, F, np.minimum(arm, hole)); E_ = neighbours(len(X), F); X[:, :3] = X[:, :3] * .3 + smooth(X[:, :3], E_, 40) * .7; P = X[:, :3]; el = np.minimum(np.linalg.norm(P - J("lowerarm01", "L"), axis=1), np.linalg.norm(P - J("lowerarm01", "R"), axis=1))
    X = grow(X, F, .014 + .0030 * ridge(30 * P[:, 2] + 26 * np.abs(P[:, 0]) + 2 * noise(P * 3, 3, 2)) + .0055 * np.exp(-(el / .09) ** 2) * ridge(60 * P[:, 2] + 3 * noise(P * 4, 5, 2))); line = np.abs(P[:, 0]) - .010; front = P[:, 1] < nk[1]; T = np.ones((len(X), 3)) * np.where((front & (line < 0) & (np.abs(P[:, 0]) < .05))[:, None], JADE, 1.); coat = (X, F, T)
    leg = lambda X: w(X, "thigh_l", "thigh_r", "calf_l", "calf_r", "pelvis", "spine_01"); X, F = subdivide(*select(B1, F1, (leg(B1) > .5) & (B1[:, 2] > kn[2] - .16) & (B1[:, 2] < zs + .02))[:2]); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 8); P = X[:, :3]; X = grow(X, F, -.012 + .019 * step(-P[:, 2], -kn[2] - .14, -kn[2]) + .0030 * ridge(34 * P[:, 2] + 12 * np.abs(P[:, 0]) + 3 * noise(P * 3, 31, 2))); add("trousers", "leather", *rim(X, F, .008), .95)
    for s, S in (("l", "L"), ("r", "R")):
        k0 = J("lowerleg01", S); up = k0[2] - .075; X, F, _ = select(B1, F1, (w(B1, f"calf_{s}", f"foot_{s}", f"thigh_{s}") > .5) & (B1[:, 2] > .050) & (B1[:, 2] < up + .06)); X, F = subdivide(X, F); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), 9); X, F, tp = clip(X, F, up + .030 * step(-(X[:, 1] - k0[1]), -.03, .06) - X[:, 2]); P = X[:, :3]
        X = grow(X, F, .017 + .007 * (1 - step(tp, .030, .036)) + .0050 * (1 - step(P[:, 2], .10, .22)) * ridge(62 * P[:, 2] + 2.5 * noise(P * 3, 6, 2)) + .0025 * ridge(26 * P[:, 2] + 2 * np.arctan2(P[:, 0] - k0[0], P[:, 1] - k0[1]))); a, b = rim(X, F, .010); add(f"boot_{s}", "leather", a, b, 1.15)
        for q, z in enumerate((.40, .335, .27)):                                                                    # three bronze rings on each shin, the lowest one the thinnest
            i = np.abs(X[:, 2] - z) < .012; m_ = X[i, :3].mean(0); r_ = np.linalg.norm((X[i, :3] - m_)[:, :2], axis=1).max() + .003; th = np.linspace(0, 2 * math.pi, 40, endpoint=False); path = m_ * [1, 1, 0] + np.stack([np.sin(th) * r_, -np.cos(th) * r_, z + .012 * np.cos(th)], 1); solid(f"greave{q}_{s}", "gold", tube(path, path - path.mean(0), .0070, .010 - .001 * q, True, 14, 10, 4), f"calf_{s}")
        shoe(s, S, J, B1, w, own, solid, add)

    # ---- the long coat: open in front, a wide band of jade with rings above the hem -----------------------------------------------------------------------
    n, m = 26, 61; deg = np.linspace(24, 336, m); S = np.zeros((n, m, 3)); belt_z = zs + .015
    for j, a in enumerate(deg):
        fr = min(a, 360 - a); low_z = .125 + .43 * math.exp(-((fr - 14) / 26) ** 2); wide = .335 + .075 * step(fr, 60, 180) + .02 * step(fr, 20, 90)
        for i in range(n):
            t = i / (n - 1); z = belt_z + (low_z - belt_z) * t; p, d = waist(a, max(z, hip[2] - .02), .030 + .030 * step(t, 0, .25)); r = max(np.hypot(p[0], p[1]) * (1 if z > hip[2] - .12 else 0), .170 + (wide - .170) * t ** .72); r += .020 * step(t, .12, .7) * math.sin(math.radians(a) * 9 + .6); S[i, j] = [d[0] * r, d[1] * r * .94 + .012, z]
    S = soft(S, 3, 1); S = soft(finer(S, 210, 440), 6, 6); t, a = np.meshgrid(np.linspace(0, 1, 210), np.linspace(24, 336, 440), indexing="ij"); L = np.linalg.norm(np.diff(S, axis=0), axis=2).cumsum(0); L = np.concatenate([np.zeros((1, 440)), L]); up = L[-1:] - L; ar = np.concatenate([np.zeros((210, 1)), np.linalg.norm(np.diff(S, axis=1), axis=2).cumsum(1)], 1); ed = np.minimum(ar, ar[:, -1:] - ar)
    T = np.ones((210, 440, 3)) * ((1.04 - .16 * t) * (1 + .15 * np.sin(np.radians(a) * 9 + .6) * step(t, .05, .5)))[..., None]; band = (up > .035) & (up < .150); T[band] = np.array(JADE) * 1.15; x_ = (ar / .118) % 1 - .5; rr = np.hypot(x_ * .118, up - .0925); gold = band & ((np.abs(rr - .040) < .0050) | (rr < .013)); T[gold] = (1.05, .56, .17); T[(np.abs(up - .035) < .0042) | (np.abs(up - .150) < .0042) | (np.abs(ed - .026) < .0030) & (up > .150)] = (.92, .48, .15); T[(ed < .022) & (up > .155)] = np.array(JADE) * 1.1
    rr = np.hypot((ar - ar[:, -1:] * .5), S[..., 2] - .56); T[(np.abs(rr - .135) < .0085) | (np.abs(rr - .055) < .0050)] = (.95, .50, .16); T[(np.abs(rr - .095) < .0200) | (rr < .028)] = np.array(JADE) * 1.15          # her sign on the back of the coat
    ang = np.array([SK[k] % 360 for k in ("fl", "sl", "b", "sr", "fr")]); W_ = np.zeros((210, 440, nb)); hz = sk.head["skirt_b1"][2]; f_ = np.clip((hz + .02 - S[..., 2]) / .05, 0, 1); k2 = step(S[..., 2], .74, .46); k2 = step(-S[..., 2], -.74, -.46)
    for i, k in enumerate(("fl", "sl", "b", "sr", "fr")): hat = np.interp(a, ang, np.eye(5)[i]); hat = hat * hat * (3 - 2 * hat); W_[..., c[f"skirt_{k}1"]] = hat * f_ * (1 - k2); W_[..., c[f"skirt_{k}2"]] = hat * f_ * k2
    W_[..., c["pelvis"]] = 1 - W_.sum(-1); lay("skirt", "gi", S, W_, .008, 7, 34, away=np.array([[0, .01, z] for z in S[:, :, 2].mean(1)]), tint=T, hem=("gold", .0075, .0060, None))
    n, m = 120, 60; t, x_ = np.meshgrid(np.linspace(0, 1, n), np.linspace(-1, 1, m), indexing="ij"); wd = .088 + .030 * t; z = zs - .045 - .60 * t - .055 * (1 - np.abs(x_) ** 1.6) * step(t, .7, 1); y0 = np.array([min(waist(d, max(q, hip[2] - .05), 0)[0][1] for d in (-20, 0, 20)) for q in z[:, 0]]) - .062; y = np.minimum.accumulate(y0)[:, None] - .035 * t ** .8 + .030 * x_ ** 2 + .008 * t * np.sin(x_ * 5); S = np.stack([x_ * wd, y, z], -1); S = soft(S, 8, 0)
    e_ = np.minimum((1 - np.abs(x_)) * wd, (S[-1:, :, 2] - z) * -1); T = np.ones((n, m, 3)) * (1.1 - .15 * t)[..., None]; rr = np.hypot(S[..., 0], z - .60); T[(np.abs(e_ - .016) < .0030) | (np.abs(rr - .062) < .0060) | (np.abs(rr - .034) < .0045) | (rr < .013)] = (17., 1.40, .34); W_ = np.zeros((n, m, nb)); z3 = [sk.head[f"sash_a{i}"][2] for i in (1, 2, 3)]
    f_ = np.interp(z, [z3[2], z3[1], z3[0]], [2, 1, 0]); [W_.__setitem__((..., c[f"sash_a{i + 1}"]), np.clip(1 - np.abs(f_ - i), 0, 1)) for i in range(3)]; lay("tail_front", "crimson", S, W_, .006, 9, 6, away=(0, 1, .8), tint=T, inside=(.5, .5, .5), hem=("gold", .0055, .0045, None))

    # ---- waist: a broad jade sash, a ring for a buckle, three small bells on a cord ---------------------------------------------------------------------------
    deg = np.linspace(0, 360, 48, endpoint=False); S = np.array([[waist(a, zs + .085 - .150 * t - .020 * math.sin(math.radians(a) + .6), .030 + .012 * math.sin(math.pi * t))[0] for a in deg] for t in np.linspace(0, 1, 9)]); S = soft(S, 1, 4, True); S = soft(finer(S, 90, 300, True), 3, 4, True); t = np.linspace(0, 1, 90)[:, None]; th = np.radians(np.linspace(0, 360, 300, endpoint=False))[None]; d = S * [1, 1, 0]; d /= np.linalg.norm(d, axis=2, keepdims=True); S = S + d * (.0085 * ridge(17 * t + .7 * np.sin(th * 2 + 1) + .5 * np.sin(th * 5)) * np.sin(math.pi * t) ** .5)[..., None]
    W_ = np.zeros((90, 300, nb)); k = step(1 - t, .35, .75) * np.ones((90, 300)); W_[..., c["spine_01"]] = k; W_[..., c["pelvis"]] = 1 - k; lay("sash_0", "crimson", S, W_, .012, 5, 22, True, away=np.array([[0, .01, z] for z in S[..., 2].mean(1)]), inside=(.6, .6, .6))
    for q, (tt, r_) in enumerate(((.02, .0075), (.98, .0075))): i = int(tt * 89); solid(f"sash_edge{q}", "gold", tube(S[i], d[i], r_, r_, True, 22, 10, 4), "spine_01" if q == 0 else "pelvis")
    p, d0 = waist(0, zs + .005, .056); K0 = np.stack([(1, 0, 0), (0, 0, 1), d0], 1); th = np.linspace(0, 2 * math.pi, 40, endpoint=False); ringp = lambda r: p + np.stack([np.cos(th) * r, 0 * th, np.sin(th) * r], 1); solid("buckle", "gold", tube(ringp(.056), (0, 1, 0), .0100, .0130, True, 16, 12, 5), "pelvis"); KL = np.stack([d0, (1, 0, 0), np.cross(d0, (1, 0, 0))], 1)
    solid("buckle_heart", "gold", turned([(-.010, 0), (-.010, .030), (.004, .031), (.010, .024), (.008, .017), (.004, .016)], 24, 10), "pelvis", None, p, KL); solid("buckle_eye", "ember", turned([(.002, 0), (.004, .0150), (.010, .011), (.013, 0)], 16, 8), "pelvis", None, p, KL)
    BELL = [(.0, .004), (.002, .012), (.010, .017), (.026, .019), (.040, .023), (.050, .031), (.054, .031), (.050, .024), (.030, .012)]
    for i, (a, dz) in enumerate(((58, .070), (76, .105), (94, .080))): p, d = waist(a, zs - .075, .066); solid(f"cord{i}", "leather", tube([p + [0, 0, .03], p + d * .012 + [0, 0, -dz * .5], p + d * .012 + [0, 0, -dz]], (1, 0, 0), .0045, .0045, False, 3, 8, 4), "pelvis", 1.4); solid(f"hipbell{i}", "gold", turned([(x * 1.15, r * 1.15) for x, r in BELL], 20, 8), "pelvis", None, p + d * .012 + [0, 0, -dz], np.stack([(0, 0, -1), d, np.cross((0, 0, -1), d)], 1))

    # ---- the round cape --------------------------------------------------------------------------------------------------------------------------------------
    n, m = 24, 64; S = np.zeros((n, m, 3)); r0 = .085
    for j in range(m):
        a = 2 * math.pi * j / m; d = np.array([math.sin(a), -math.cos(a), 0]); R = 1 / math.sqrt((d[0] / .395) ** 2 + (d[1] / (.335 if d[1] > 0 else .300)) ** 2); z = None; dr = (R - r0) / (n - 1)
        for i in range(n):
            r = r0 + dr * i; q = ray(np.array([0, nk[1] + .012, 1.75]) + d * r, (0, 0, -1), under); b = q[2] + .034 if q is not None else -9; z = max(b, nk[2] + .012) if z is None else max(b, z - dr * 1.75); S[i, j] = [d[0] * r, nk[1] + .012 + d[1] * r, z]
    S = soft(S, 4, 4, True); S = finer(S, 100, 480, True); S = soft(S, 10, 10, True); t = np.linspace(0, 1, 100)[:, None]; th = (np.arange(480) * 2 * math.pi / 480)[None]; S[..., 2] += (.010 * step(t, .35, 1.) * np.sin(th * 11 + .4)); S[..., :2] *= (1 + .020 * step(t, .4, 1) * np.sin(th * 11 + .4))[..., None]
    for _ in range(3):                                                                       # nothing of her comes through
        for i in range(0, 100, 3):
            for j in range(0, 480, 6):
                q = ray(S[i, j] + [0, 0, .30], (0, 0, -1), under)
                if q is not None and S[i, j, 2] < q[2] + .020: k = np.exp(-((np.arange(100) - i) / 4.) ** 2)[:, None] * np.exp(-((((np.arange(480) - j) + 240) % 480 - 240) / 8.) ** 2)[None]; S[..., 2] += k * (q[2] + .022 - S[i, j, 2])
    S = soft(S, 8, 220, True); Wc = near(S[::6, ::16].reshape(-1, 3)).reshape(17, 30, nb); [Wc.__setitem__((..., c[f"upperarm_{s}"]), Wc[..., c[f"upperarm_{s}"]] + Wc[..., c[f"lowerarm_{s}"]]) or Wc.__setitem__((..., c[f"lowerarm_{s}"]), 0) for s in "lr"]; Wc = soft(finer(Wc, 100, 480, True), 40, 60, True); L = np.concatenate([np.zeros((1, 480)), np.linalg.norm(np.diff(S, axis=0), axis=2).cumsum(0)]); up = L[-1:] - L; T = np.ones((100, 480, 3)) * ((1.0 + .06 * t) * (1 + .11 * np.sin(th * 11 + .4) * step(t, .2, .8)))[..., None]
    for d_, w_, col in ((.030, .020, np.array(JADE) * 1.2), (.066, .0034, (.95, .50, .16)), (.078, .0034, (.95, .50, .16))): T[np.abs(up - d_ - .004) < w_] = col
    x_ = ((th / (2 * math.pi) * 40) % 1 - .5) * (2 * math.pi * .30 / 40); T[np.hypot(x_ * np.ones((100, 1)), up - .034) < .0085] = (1.05, .56, .17); lay("cape", "gi", S, Wc, .009, 7, 33, True, away=np.array([[0, nk[1], z - .15] for z in S[..., 2].mean(1)]), tint=T, hem=("gold", .0095, .0075, None))
    # what of the coat lies well under the cape is not made at all: nothing can come through
    q = S[::5, ::12]; lid = BVHTree.FromPolygons([Vector(p) for p in q.reshape(-1, 3)], [[i * 40 + j, i * 40 + (j + 1) % 40, (i + 1) * 40 + (j + 1) % 40, (i + 1) * 40 + j] for i in range(19) for j in range(40)]); X, F, T = coat; N = normals(X, F); hid = np.array([lid.ray_cast(Vector(p), Vector(m_), .10)[0] is not None or lid.ray_cast(Vector(p), Vector((0, 0, 1)), .12)[0] is not None or lid.ray_cast(Vector(p) + Vector((0, 0, .001)), Vector((0, 0, -1)), .06)[0] is not None for p, m_ in zip(X[:, :3], N)], float); E_ = neighbours(len(X), F); hid = smooth(hid[:, None], E_, 5)[:, 0]
    q = np.column_stack([X, T]); q, F, _ = clip(q, F, .93 - hid); X, T = q[:, :-3], q[:, -3:]; a, b = rim(X, F, .010); add("gi", "gi", a, b, np.concatenate([T, np.ones((len(a) - len(X), 3))])); cape_z = lambda q, r, S=S: S[int(np.clip((r - r0) / .29 * 99, 0, 99)), int(q / (2 * math.pi) * 480) % 480, 2]
    # collar, and the clasp that holds the cape
    n, m = 60, 160; t, a = np.meshgrid(np.linspace(0, 1, n), np.radians(np.linspace(28, 332, m)), indexing="ij"); fr = 1 - step(np.minimum(np.degrees(a), 360 - np.degrees(a)), 28, 100); r = .088 + .020 * (1 - t) ** 3 + .024 * t; z = nk[2] + .010 + (.085 + .035 * (1 - fr)) * t - .030 * fr; S = np.stack([np.sin(a) * r, nk[1] - .004 - np.cos(a) * r * 1.02 - .020 * t, z], -1); W_ = np.zeros((n, m, nb)); W_[..., c["neck_01"]] = .55 * t; W_[..., c["spine_03"]] = 1 - .55 * t; lay("collar", "gi", S, W_, .007, 5, 14, away=np.array([[0, nk[1], q] for q in z.mean(1)]), hem=("gold", .0055, .0055, None))
    a = np.linspace(0, 2 * math.pi, 60, endpoint=False); path = []
    for q in a: d = np.array([math.sin(q), -math.cos(q), 0]); path.append(np.array([0, nk[1] + .012, 0]) + d * .116 + [0, 0, cape_z(q, .116) + .010])
    path = soft(np.array(path)[None], 0, 60, True)[0]; solid("torc", "gold", tube(path, (0, 0, 1), .0125, .0135, True, 20, 14, 5, lambda s, a: 1 - .22 * (np.abs(np.sin(s * math.pi / .021)) < .25)), "spine_03"); p = path[0] + [0, -.016, -.006]; KL = np.stack([unit((0, -1, .35)), (1, 0, 0), np.cross(unit((0, -1, .35)), (1, 0, 0))], 1)
    solid("clasp", "gold", turned([(-.006, 0), (-.006, .034), (.006, .036), (.013, .029), (.008, .021), (.006, .020)], 28, 12), "spine_03", None, p, KL); solid("clasp_eye", "ember", turned([(.004, 0), (.007, .019), (.014, .014), (.018, 0)], 20, 8), "spine_03", None, p, KL)

    # ---- sleeves like bells ----------------------------------------------------------------------------------------------------------------------------------
    for s, S_ in (("l", "L"), ("r", "R")):
        e, r = J("lowerarm01", S_), J("wrist", S_); LA = np.linalg.norm(r - e); x = (r - e) / LA; dn = side[f"sleeve_{s}"]; sd = np.cross(x, dn); n, m = 80, 220; t, a = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 2 * math.pi, m, endpoint=False), indexing="ij"); lo = np.clip(np.cos(a), 0, 1) ** 1.0; R = .056 + .094 * t ** 1.5; at_x = LA * (-.06 + 1.00 * t) + .085 * lo * t ** 2 * LA / .25
        S = e + x * at_x[..., None] + dn * (np.cos(a) * R * (1 + .75 * t ** 1.6 * lo) + .010 * t)[..., None] + sd * (np.sin(a) * R * .86)[..., None]; N_ = dn * np.cos(a)[..., None] + sd * np.sin(a)[..., None]; S = S + N_ * (.007 * t * np.sin(a * 7 + 1) + .004 * (1 - t) * ridge(70 * at_x + 2 * np.sin(a)))[..., None]
        k = step(t, .15, .85) * (.25 + .75 * step(np.cos(a), -.7, .7)); W_ = np.zeros((n, m, nb)); W_[..., c[f"sleeve_{s}"]] = k; W_[..., c[f"lowerarm_{s}"]] = 1 - k; L = np.concatenate([np.zeros((1, m)), np.linalg.norm(np.diff(S, axis=0), axis=2).cumsum(0)]); up = L[-1:] - L; T = np.ones((n, m, 3)); T[np.abs(up - .030) < .019] = np.array(JADE) * 1.2; T[np.abs(up - .058) < .0034] = (.95, .50, .16); lay(f"sleeve_{s}", "gi", S, W_, .008, 6, 16, True, away=e + x * at_x.mean(1)[:, None], tint=T, hem=("gold", .0080, .0065, None))
        X, F, _ = select(B1, F1, w(B1, f"lowerarm_{s}", f"hand_{s}") > .5); q = (X[:, :3] - e) @ x / LA; X, F, q = clip(X, F, np.minimum(q - .15, .99 - q)); X, F = subdivide(X, F); q = (X[:, :3] - e) @ x / LA; X = grow(X, F, .006 + .004 * ridge(40 * q + 1.2 * np.arctan2((X[:, :3] - e) @ dn, (X[:, :3] - e) @ sd))); add(f"bracer_{s}", "leather", *rim(X, F, .007), 1.3)
        i = np.abs((X[:, :3] - e) @ x / LA - .95) < .05; q = X[i, :3] - e - np.outer((X[i, :3] - e) @ x, x); mid = q.mean(0); rr = np.linalg.norm(q - mid, axis=1).max() + .003; a = np.linspace(0, 2 * math.pi, 32, endpoint=False); path = e + x * LA * .955 + mid + np.outer(np.cos(a), dn) * rr + np.outer(np.sin(a), sd) * rr; solid(f"cuff_{s}", "gold", tube(path, x, .0125, .0060, True, 12, 10, 4), f"lowerarm_{s}")

    staff(sk, solid, grip, K); beads(sk, solid, C, out); hair(sk, add, solid, own, select(B1, F1, w(B1, "Head") > .6)[:2], ctr, HS, tree, nk); return sk, parts


def shoe(s, S, J, B1, w, own, solid, add):
    """A soft boot foot with a sole, laid round her own foot section by section."""
    q = B1[(w(B1, f"foot_{s}", f"ball_{s}") > .30) & (B1[:, 2] < .12)][:, :3]; a0, bl = J("foot", S), J("toe2-1", S); x = unit((bl - a0) * [1, 1, 0]); y = np.array([-x[1], x[0], 0]); u, v = (q - a0) @ x, (q - a0) @ y; ring = []; n, m = 45, 40
    for o in np.linspace(u.min() - .006, u.max() + .022, 15): i = np.abs(u - min(o, u.max() - .012)) < .020; ring.append([o, (v[i].max() + v[i].min()) / 2, np.ptp(v[i]) / 2 * .90 + .006, min(q[i, 2].max(), .105) + .004])
    ring = np.array(ring); ring[:, 1:] = soft(ring[:, None, 1:], 4)[:, 0]; ring = soft(finer(ring[:, None], n, 2)[:, :1], 3)[:, 0]; e = np.linspace(-1, 1, n); full = np.sqrt(np.clip(1 - np.abs(e + .05) ** 5.0, .02, 1)); a = np.linspace(0, 2 * math.pi, m, endpoint=False); ca, sa = np.cos(a), np.sin(a); R = np.zeros((n, m, 3)); base = a0 * [1, 1, 0]
    for i, (o, md, hw, tp) in enumerate(ring): z = np.where(sa > 0, .018 + (tp - .018) * full[i] * np.clip(sa, 0, 1) ** .8, .018 + .014 * sa); R[i] = base + (x * o * BOOT + (md + hw * full[i] * np.sign(ca) * np.abs(ca) ** .8)[:, None] * y * BOOT) + np.stack([0 * z, 0 * z, z * 1.10], 1)
    P = R.reshape(-1, 3); F = [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m)] + [list(range(m))[::-1], list(range((n - 1) * m, n * m))]; k = step((P - a0) @ x, (bl - a0) @ x - .02, (bl - a0) @ x + .02); cap = step((P - a0) @ x, .60 * u.max(), .64 * u.max()); T = (1.0 + .45 * cap) * (1 - .55 * (P[:, 2] < .022)); r = R[pick(n, 10)][:, ::4]; solid(f"shoe_{s}", "leather", (P, F, strip(r)), own(P, (f"foot_{s}", 1 - k), (f"ball_{s}", k)), T[:, None])

def staff(sk, solid, grip, K):
    """A long shaft, a great ring, and in the ring a bell. K: up the shaft, where the ring looks, across."""
    put = lambda name, p, made, bone="staff", tint=None, at=(0, 0, 0), K2=np.eye(3): solid(name, p, made, bone, tint, grip + K @ np.asarray(at, float), K @ np.asarray(K2)); foot = RING - RING_R
    put("staff_shaft", "wood", turned([(-1.00, .014), (-.6, .0165), (-.13, .0165), (-.10, .0195), (.10, .0195), (.13, .0170), (.45, .0175), (foot - .03, .021)], 16, 6))
    for q in range(5): a = np.linspace(0, 2 * math.pi, 14, endpoint=False); z = -.085 + .0425 * q; put(f"staff_wrap{q}", "crimson", tube(np.stack([z + .010 * np.sin(a), np.cos(a) * .0195, np.sin(a) * .0195], 1), (1, 0, 0), .012, .0045, True, 7, 8, 4))
    put("staff_foot", "gold", turned([(-1.12, .001), (-1.10, .012), (-1.01, .022), (-.995, .027), (-.97, .027), (-.96, .018)], 18, 7)); put("staff_neck", "gold", turned([(foot - .165, .019), (foot - .155, .031), (foot - .135, .031), (foot - .125, .023), (foot - .06, .026), (foot - .030, .044), (foot - .005, .048), (foot + .012, .030)], 20, 8)); put("staff_knot", "gold", turned([(.300, .019), (.306, .029), (.326, .029), (.332, .019)], 18, 7))
    n = 160; a = np.linspace(0, 2 * math.pi, n, endpoint=False); path = np.stack([RING - np.cos(a) * RING_R, 0 * a, np.sin(a) * RING_R], 1); out = path - [RING, 0, 0]; fat = .026 + .017 * (1 + np.cos(a)) / 2; cut = lambda s, q: 1 - .16 * (np.abs((s / (2 * math.pi * RING_R) * 8) % 1 - .16) < .022) - .16 * (np.abs((s / (2 * math.pi * RING_R) * 8) % 1 - .84) < .022) + .05 * (np.abs(np.sin(q)) > .8)
    put("staff_ring", "gold", tube(path, out, fat, fat * .82, True, 40, 18, 7, cut))
    for i, q in enumerate((90, 180, 270)):                                                      # a boss on the ring at each quarter, with light in it
        q = math.radians(q); at = np.array([RING - math.cos(q) * RING_R, 0, math.sin(q) * RING_R]); d = unit(at - [RING, 0, 0]); K2 = np.stack([d, (0, 1, 0), np.cross(d, (0, 1, 0))], 1); put(f"staff_boss{i}", "gold", turned([(-.036, .012), (-.030, .036), (.020, .038), (.034, .030), (.052, .012), (.062, .001)], 16, 7), "staff", None, at, K2)
        for sg in (1, -1): put(f"staff_eye{i}{sg}", "ember", turned([(.024, .001), (.030, .017), (.037, .013), (.041, .001)], 12, 6), "staff", None, at, np.stack([(0, sg, 0), d, np.cross((0, sg, 0), d)], 1))
    top = RING + RING_R - .030; K2 = np.stack([(-1, 0, 0), (0, 1, 0), (0, 0, -1)], 1); at = (top, 0, 0)
    put("bell_link", "gold", tube(np.stack([[-.0, 0, 0], [-.05, 0, 0]]) + at, (0, 1, 0), .009, .009, False, 2, 8, 4), "bell")
    prof = [(.045, .004), (.046, .028), (.056, .048), (.085, .060), (.125, .066), (.165, .080), (.192, .104), (.204, .106), (.198, .094), (.160, .066), (.110, .050)]; put("bell", "gold", turned(prof, 32, 13), "bell", None, at, K2); put("bell_tongue", "ember", turned([(.150, .001), (.160, .022), (.190, .034), (.218, .030), (.236, .001)], 16, 7), "bell", None, at, K2)
    a = np.linspace(0, 2 * math.pi, 36, endpoint=False)
    for q, (x, r) in enumerate(((.100, .063), (.140, .072))): put(f"bell_band{q}", "gold", tube(np.stack([top - x + 0 * a, np.cos(a) * r, np.sin(a) * r], 1), (1, 0, 0), .0050, .0050, True, 13, 8, 4), "bell")

def beads(sk, solid, C, out):
    """Eight of them. Three carry a line of light: the charges of her Battlemage tree."""
    for i, d in enumerate(out):
        at = C + d * sum(ARM); r = .066; K2 = np.stack([(0, 0, 1), d, np.cross((0, 0, 1), d)], 1); th = np.linspace(-1, 1, 9) * math.pi / 2 * .93; prof = [(math.sin(q) * r, math.cos(q) * r) for q in th]; a = np.linspace(0, 2 * math.pi, 32, endpoint=False); lit = i in (0, 3, 6)
        solid(f"bead_{i}", "gold", turned(prof, 24, 9), f"bead_{i}b", .92, at, K2)
        for q, z in enumerate((-.016, .016)): solid(f"bead_rib{i}{q}", "gold", tube(at + np.stack([np.cos(a) * r * .985, np.sin(a) * r * .985, 0 * a + z], 1), (0, 0, 1), .0045, .0060, True, 11, 8, 4), f"bead_{i}b")
        if lit: solid(f"bead_light{i}", "ember", tube(at + np.stack([np.cos(a) * r, np.sin(a) * r, 0 * a], 1), (0, 0, 1), .0115, .0035, True, 11, 8, 4), f"bead_{i}b")

def hair(sk, add, solid, own, head, ctr, HS, tree, nk):
    """Rows laid flat to the back of her head, there one thick braid closed to a hoop that stands up behind her, and one that hangs down her back on three bones."""
    X, F = subdivide(*head, 1); q = (X[:, :3] - ctr) / HS; az = np.degrees(np.arctan2(q[:, 0], -q[:, 1])); X, F, u = clip(X, F, q[:, 2] - hairline(az)); X, F = subdivide(X, F); q = (X[:, :3] - ctr) / HS; az = np.degrees(np.arctan2(q[:, 0], -q[:, 1])); u = q[:, 2] - hairline(az)
    ph = np.arctan2(q[:, 0], q[:, 2] + .035) * 11 / math.pi * 1.25; v = 2 * np.abs(ph % 1 - .5); s = -q[:, 1] * 1. + .4 * np.abs(q[:, 2]); bump = np.abs(np.sin(math.pi * (s / .0135 - .55 * (1 - v)))) ** .6; row = np.clip(1 - v ** 3.0, 0, 1) ** .6; X = grow(X, F, HS * (.0015 + step(u, 0, .006) * row * (.0085 + .0034 * bump))); a, b = rim(X, F, .004); T = (.24 + .62 * row * (.55 + .45 * bump))[:, None] * np.ones(3); add("scalp", "hair", a, b, np.concatenate([T, np.ones((len(a) - len(X), 3)) * .4]))
    n = 180; a = np.linspace(0, 2 * math.pi, n, endpoint=False); N = unit((0, -.80, .60)); Y = np.array([1., 0, 0]); Z = np.cross(N, Y); Z = Z if Z[2] > 0 else -Z; R = .118 * HS; r = .033 * HS; mid = ctr + HS * np.array([0, .098, .066]); path = mid + np.outer(np.cos(a), Z) * R + np.outer(np.sin(a), Y) * R * 1.02; made = tube(path, N, r, r * 1.08, True, 32, 40, 8, plait(r)); solid("hoop", "hair", made, "Head", (.35 + 1.1 * (made[3] - .74) / .30)[:, None])
    for i, q in enumerate((0, 52, 104, 256, 308)): e = math.radians(q); o = mid + (Z * math.cos(e) + Y * math.sin(e) * 1.02) * R; d = unit(Y * math.cos(e) - Z * math.sin(e)); K2 = np.stack([d, N, np.cross(d, N)], 1); w_ = .013 * HS; solid(f"hoop_cuff{i}", "gold", turned([(-w_, r * .8), (-w_, r * 1.20), (-w_ * .6, r * 1.27), (w_ * .6, r * 1.27), (w_, r * 1.20), (w_, r * .8)], 24, 10), "Head", None, o, K2)
    way = np.array([(0, ctr[1] + .100 * HS, ctr[2] - .030 * HS), (0, ctr[1] + .150 * HS, ctr[2] - .085 * HS), (0, .185, nk[2] + .02), (0, .232, nk[2] - .10), (0, .262, nk[2] - .24), (0, .272, nk[2] - .38), (0, .268, nk[2] - .50)]); way = soft(finer(way[:, None], 120, 2)[:, :1], 60)[:, 0]; t = np.linspace(0, 1, 120); r_ = .040 * (1 - .42 * t); made = tube(way, (1, 0, 0), r_, r_ * .82, False, 12, 40, 6, plait(.034)); z3 = [sk.head[f"hair_{i}"][2] for i in (1, 2, 3)]; f = np.interp(np.repeat(way[:, 2], 40), z3[::-1], [2, 1, 0]); top = step(np.repeat(way[:, 2], 40), z3[0] - .01, z3[0] + .05)
    solid("braid", "hair", made, own(made[0], *[(f"hair_{i + 1}", np.clip(1 - np.abs(f - i), 0, 1) * (1 - top)) for i in range(3)], ("Head", top)), (.35 + 1.1 * (made[3] - .74) / .30)[:, None])
    for i, k in enumerate((34, 76, 116)): d = unit(way[min(k + 1, 119)] - way[k - 1]); K2 = np.stack([d, (1, 0, 0), np.cross(d, (1, 0, 0))], 1); rr = r_[k] * 1.12; solid(f"braid_cuff{i}", "gold", turned([(-.012, rr * .8), (-.012, rr), (-.006, rr * 1.10), (.008, rr * 1.10), (.014, rr), (.014, rr * .8)], 20, 8, (1, .86)), f"hair_{(1, 2, 3)[i]}", None, way[k], K2)
    K2 = np.stack([(0, 0, -1), (1, 0, 0), np.cross((0, 0, -1), (1, 0, 0))], 1); solid("braid_bell", "gold", turned([(.0, .004), (.004, .016), (.020, .021), (.045, .026), (.062, .036), (.067, .036), (.060, .026)], 20, 8), "hair_3", None, way[-1] + [0, 0, -.005], K2)
    E = X[:, :3]; hv = head[0][:, :3]; band = hv[np.abs(hv[:, 2] - (ctr[2] - .045 * HS)) < .02 * HS]
    for s, sx in (("l", 1), ("r", -1)): p = band[np.argmax(band[:, 0] * sx)]; a = np.linspace(0, 2 * math.pi, 28, endpoint=False); o = p + [sx * .004, -.004, -.046 * HS]; solid(f"hoop_ear_{s}", "gold", tube(o + np.stack([0 * a + sx * .008 * np.cos(a), np.sin(a) * .030 * HS, np.cos(a) * .030 * HS], 1), (1, 0, 0), .0050, .0050, True, 12, 8, 4), "Head")

def paint_skin(P, C, sk): return face.paint(P / sk.hs, C, {k: v / sk.hs for k, v in sk.face.items()})          # its sizes are those of a head of true size

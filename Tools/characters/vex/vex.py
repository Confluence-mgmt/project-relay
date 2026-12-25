"""Vex, from SPEC 15 and 36: low, paired short blades, a split scarf. The idea is the adder: a pale hood that spreads like a cobra's with a split
diamond on it, a belly of bone plates, two fangs, a forked green tail. build() returns (skeleton, parts) as heroes/jinwoo.py explains.
Metres, z up, he faces -y, his left is +x. Two hand frames: x where the knuckles look (the edge of the blade), y to the thumb (the blade grows there)."""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from factory.human import Human, exaggerate
from factory.skeleton import Skeleton, axis_angle
from vex import face, look                                                                  # look: his colours
from vex.smithy import *

M = "macrodetails/"; U = "male-young-maxmuscle-minweight"
BODY = {M + "caucasian-male-young": .75, M + "asian-male-young": .25, M + f"universal-{U}": .70, M + "universal-male-young-averagemuscle-minweight": .30, M + f"proportions/{U}-idealproportions": .7, M + f"height/{U}-maxheight": .30,
        "torso/torso-vshape-incr": .45, "measure/measure-waist-circ-decr": .35, "measure/measure-shoulder-dist-incr": .15, "armslegs/l-upperarm-muscle-incr": .5, "armslegs/l-lowerarm-muscle-incr": .6, "armslegs/l-upperarm-shoulder-muscle-incr": .4,
        "armslegs/l-upperleg-muscle-incr": .35, "armslegs/upperlegs-height-incr": .35, "armslegs/lowerlegs-height-incr": .45, "armslegs/l-hand-scale-incr": .25, "armslegs/l-upperarm-scale-vert-incr": .9, "armslegs/l-lowerarm-scale-vert-incr": 1.1, "neck/neck-scale-vert-incr": .3,
        "head/head-oval": .45, "head/head-fat-decr": .8, "chin/chin-triangle": .30, "chin/chin-width-decr": .10, "chin/chin-height-incr": .30, "chin/chin-prominent-incr": .35, "chin/chin-bones-incr": .55, "cheek/l-cheek-bones-incr": .9, "cheek/l-cheek-volume-decr": .8,
        "eyebrows/eyebrows-angle-down": .55, "eyebrows/eyebrows-trans-down": .45, "expression/units/caucasian/eyebrows-left-down": .45, "expression/units/caucasian/eyebrows-right-down": .45, "eyes/l-eye-scale-incr": .85, "eyes/l-eye-height2-incr": .35, "eyes/l-eye-height3-incr": .2, "eyes/l-eye-corner2-up": .75, "eyes/l-eye-bag-decr": .3,
        "nose/nose-width1-decr": .5, "nose/nose-width2-decr": .5, "nose/nose-width3-decr": .5, "nose/nose-hump-incr": .30, "nose/nose-scale-vert-incr": .15, "mouth/mouth-scale-horiz-incr": .10, "mouth/mouth-upperlip-volume-decr": .3}
HEAD, HAND, BOOT, SIZE = 1.26, 1.32, 1.28, .880          # head, hands and feet larger than life: our camera looks from above
GRIP = {2: (72, 88, 62), 3: (76, 90, 62), 4: (78, 90, 62), 5: (82, 90, 60), 1: (38, 54, 56)}          # round the handle
TORSO = ("pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "upperarm_l", "upperarm_r")
BLADE = .76                                              # metres from guard to tip along the curve


def curl(h, S, bends):
    """Closes the free body's open hand before anything is built on it (Kite's, T-108). bends: {finger 1-5: degrees of its three joints}. 1 is the thumb."""
    w = h.joint(f"wrist.{S}____head"); a, b = h.joint(f"finger2-1.{S}____head"), h.joint(f"finger5-1.{S}____head"); fwd = unit((a + b) / 2 - w); across = unit(a - b); palm = np.cross(fwd, across); tip = h.joint(f"finger1-3.{S}____tail"); palm = unit(palm * np.sign(palm @ (tip - (w + a) / 2)))
    for f, angles in bends.items():
        for j, deg in enumerate(angles, 1):
            at = h.joint(f"finger{f}-{j}.{S}____head"); d = unit(h.joint(f"finger{f}-{j}.{S}____tail") - at); R = axis_angle(np.cross(d, palm) if f > 1 else np.cross(d, unit(palm - .4 * across) if j == 1 else unit(fwd * .7 - across + palm * .15)), deg); k = np.zeros(len(h.v))
            for q in range(j, 4): i, x = h.weights[f"finger{f}-{q}.{S}"]; k[i] += x
            for q in range(j, 4):
                for end in ("head", "tail"): k[h.joint_ids[f"finger{f}-{q}.{S}____{end}"]] = 1.
            k[h.joint_ids[f"finger{f}-{j}.{S}____head"]] = 0; k = k.clip(0, 1)[:, None]; h.v = h.v * (1 - k) + ((h.v - at) @ R.T + at) * k
    k = np.zeros(len(h.v))                                                                  # and larger than life
    for b_, (i, x) in h.weights.items():
        if b_.endswith("." + S) and b_.startswith(("wrist", "metacarpal", "finger")): k[i] += x
    for b_, i in h.joint_ids.items():
        if f".{S}_" in b_ and b_.startswith(("metacarpal", "finger")): k[i] = 1.
    h.v = h.v + (h.v - w) * (HAND - 1) * k.clip(0, 1)[:, None]; y = unit(across - fwd * (fwd @ across)); J = lambda n: h.joint(f"finger3-{n}.{S}____head")
    return dict(wrist=w, K=np.stack([fwd, y, np.cross(fwd, y)], 1), palm=palm, grip=(J(1) + J(2) + J(3)) / 3 * .55 + J(1) * .45 + palm * .010)


class Body:
    """The man under the clothes, and where things are on him."""
    def __init__(self):
        h = self.h = Human(BODY); base, F0, UV0, ids = h.part("body"); top = base[:, 2].max(); h.v[ids] = exaggerate(base, F0, np.where(base[:, 2] > top - .28, .06, .55)); face.sculpt(h); self.hand = {s: curl(h, s.upper(), GRIP) for s in "lr"}
        J = self.J = lambda k, S="L": h.joint(f"{k}.{S}____head"); self.neck = h.joint("neck03____head"); self.nk = h.joint("neck01____head"); zs = self.zs = h.joint("spine04____head")[2] - .01; self.sh = J("upperarm01"); nk = self.nk; chains = []
        for s, q in (("l", 1), ("r", -1)): chains += [(f"tail_{s}{i + 1}", "spine_03" if i == 0 else f"tail_{s}{i}", (q * (.045 + .035 * i), nk[1] + .125 + .030 * i, nk[2] + .005 - (.265 if q > 0 else .225) * i)) for i in range(4)]
        for k, (a, b) in PANELS.items(): r = math.radians((a + b) / 2); chains += [(f"skirt_{k}{i}", "pelvis" if i == 1 else f"skirt_{k}1", (.155 * math.sin(r), -.150 * math.cos(r), zs - .06 - .15 * (i - 1))) for i in (1, 2)]
        chains += [(f"blade_{s}", f"hand_{s}", self.hand[s]["grip"]) for s in "lr"]
        sk = self.sk = Skeleton(h, chains); c = sk.col; wh = sk.W[:, c["Head"]].copy(); h.v = self.neck + (h.v - self.neck) * (1 + (HEAD - 1) * wh[:, None]); sk.head["Head"] = h.joint("head____head")
        for g in h.groups:
            if "eye" in g and "joint" not in g: i = h.verts(g); h.v[i] = self.neck + (h.v[i] - self.neck) * HEAD if wh[i].max() < .5 else h.v[i]; sk.W[i] = sk.rigid(len(i), "Head")
        sk.fist = {s: self.hand[s]["grip"] for s in "lr"}; sk.bladeframe = {s: self.hand[s]["K"] for s in "lr"}; sk.face = face.marks(h); sk.neck = self.neck
        Wb = sk.W[ids]; E = neighbours(len(ids), F0); P = h.v[ids]; near = np.minimum(np.linalg.norm(P - J("upperarm01", "L"), axis=1), np.linalg.norm(P - J("upperarm01", "R"), axis=1)); k = (1 - step(near, .07, .17))[:, None]; sk.W[ids] = Wb * (1 - k) + smooth(Wb, E, 7) * k          # a shoulder turns as one round mass
        self.F0, self.UV0, self.B0 = F0, UV0, np.column_stack([h.v[ids], sk.W[ids]]); self.B1, self.F1 = subdivide(self.B0, F0); self.tree = BVHTree.FromPolygons([Vector(p) for p in self.B1[:, :3]], self.F1); self.S = Smithy(h, sk)
    def w(self, X, *bones): return sum(X[:, 3 + self.sk.col[n]] for n in bones)
    def cloth(self, bones, lo, hi, soft, cuts=1, over=.5):
        """A piece of the body's surface, melted, to hang plates and cloth on."""
        X, F, _ = select(self.B1, self.F1, (self.w(self.B1, *bones) > over) & (self.B1[:, 2] > lo) & (self.B1[:, 2] < hi)); X, F = subdivide(X, F, cuts); X[:, :3] = smooth(X[:, :3], neighbours(len(X), F), soft); return X, F


PANELS = {"fl": (22, 74), "fr": (-74, -22), "sl": (98, 150), "sr": (-150, -98)}               # the four long leaves at his hips

def scales(a, b, size):
    """Scales of a snake: a lattice of diamonds, each lying on the one below it. a across, b down, metres. Returns height 0 to 1 and the dark seam 0 to 1."""
    p, q = (b / 1.55 + a) / size, (b / 1.55 - a) / size; p, q = p - np.floor(p), q - np.floor(q); rim_ = np.minimum(np.minimum(p, 1 - p), np.minimum(q, 1 - q)); keel = np.exp(-((p - q) / .13) ** 2) * .22
    return ((.35 + .65 * (p + q) / 2 + keel) * step(rim_, .0, .13)).clip(0, 1.1), 1 - step(rim_, .03, .13)

def around(P):
    """The trunk unrolled for scales: a goes once round him, from -.5 to .5 with 0 in front, b runs up along the surface in metres, over the shoulders too."""
    yc = np.interp(P[:, 2], [1.15, 1.30, 1.50, 1.64, 1.75], [-.020, -.040, -.028, -.012, -.020]); x, y = P[:, 0] / .160, -(P[:, 1] - yc) / .115; q = np.linspace(-math.pi, math.pi, 721); arc = np.concatenate([[0], np.cumsum(np.hypot(.160 * np.diff(np.sin(q)), .115 * np.diff(np.cos(q))))]); return np.interp(np.arctan2(x, y), q, arc / arc[-1] - .5), P[:, 2] + .13 * (1 - np.hypot(x, y))
def lattice(P, count):
    """Even scales on the trunk, so many round him."""
    a, b = around(P); return scales(a * count, b * count / .87, 1.)

def split_diamond(a, b, w, h_, gap):
    """His mark. Above 0 inside. A diamond cut in two along its long axis."""
    return np.minimum(1 - np.abs(a) / w - np.abs(b) / h_, (np.abs(a) - gap) / w)

def build():
    b = Body(); skin(b); suit(b); belly(b); hood(b); mantle(b); scarf(b); arms(b); waist(b); legs(b)
    for s in "lr": blade(b, s)
    t = np.linspace(0, 1, 401); a = curve(t); tip = np.stack([np.sin(a), np.cos(a)], 1)[1:].sum(0) * BLADE / 400 + [0, .085]; b.sk.blade = dict(point=tip / np.linalg.norm(tip), long=np.linalg.norm(tip) * SIZE)          # for the moves: where the point is from the grip, in the hand's frame
    b.sk.head = {k: v * SIZE for k, v in b.sk.head.items()}; b.sk.fist = {k: v * SIZE for k, v in b.sk.fist.items()}; big = np.ones(3 + len(b.sk.names)); big[:3] = SIZE
    return b.sk, [(n, p, X * big, F, T, low and (low[0] * SIZE, *low[1:])) for n, p, X, F, T, low in b.S.parts]


def skin(b):
    """Only his face shows. Eyes with slit pupils."""
    B1, F1, S, sk = b.B1, b.F1, b.S, b.sk; show = b.w(B1, "Head", "neck_01") > .45; X, F, _ = select(B1, F1, show); keep = [i for i, f in enumerate(b.F0) if all(show[j] for j in f)]
    S.add("skin", "skin", X, F, np.ones((len(X), 3)), (B1[:len(b.B0), :3], [b.F0[i] for i in keep], [b.UV0[i] for i in keep]))
    for s in "lr":
        X, F, _, _ = b.h.part(f"helper-{s}-eye"); X, F = subdivide(np.column_stack([X, sk.rigid(len(X), "Head")]), F, 2); P = X[:, :3]; e = P.mean(0); r = (P[:, 1].max() - P[:, 1].min()) / 2; q = (P - e) / r; dx, dz = q[:, 0] + (.08 if s == "l" else -.08), q[:, 2] - .04; d = np.hypot(dx, dz); t = np.ones((len(P), 3)) * [.80, .84, .74]; f = q[:, 1] < 0
        ir = (d < .58) & f; t[ir] = np.array([.42, .80, .06]) * (.55 + 1.1 * (d[ir] / .58)[:, None]); t[(np.abs(dx) / .105 + np.abs(dz) / .50 < 1) & f] = .008; t[(d > .52) & (d < .62) & f] = (.02, .05, .01); t[(np.hypot(dx + .20, dz - .26) < .11) & f] = 2.0; t *= (1 - .40 * step(q[:, 2], .28, .75))[:, None]; S.add(f"eye_{s}", "eye", X, F, t)


def suit(b):
    """One dark close suit over trunk and arms, scaled on the arms and sides."""
    S, zs, nk = b.S, b.zs, b.nk; X, F = b.cloth(TORSO + ("lowerarm_l", "lowerarm_r"), zs - .10, 9, 5); P = X[:, :3]; hole = np.where(P[:, 2] > nk[2] - .06, np.hypot(P[:, 0], P[:, 1] - nk[1] - .01) - .070, 1.)
    def small(P):
        """Small scales on the trunk, and round each arm by itself."""
        h_, m_ = lattice(P, 42)
        for q_, Q in ((1, "L"), (-1, "R")):
            s0, w0 = b.J("upperarm01", Q), b.J("wrist", Q); u = unit(w0 - s0); on_ = P[:, 0] * q_ > .235; d = P[on_] - s0; t = d @ u; f1 = unit(np.cross(u, (0, 1, 0))); ang = np.arctan2(d @ np.cross(u, f1), d @ f1); hh, mm = scales(ang / (2 * math.pi) * 16, t * 16 / .32, 1.); h_[on_], m_[on_] = hh, mm
        return h_, m_
    fold = lambda P: ridge_(44 * P[:, 2] + 20 * np.abs(P[:, 0]) + 3 * noise(P * 3, 3, 2)) * np.exp(-((P[:, 2] - zs - .05) / .09) ** 2)
    S.fitted("gi", "gi", X, F, hole, .007, .010, lambda P: np.ones((len(P), 3)) * (1.10 - .38 * small(P)[1])[:, None], lambda P, f: .0035 * small(P)[0] + .004 * fold(P))

def ridge_(x): return 1 - np.abs(np.sin(x)) ** .7                                          # soft valley, sharp crest: reads as a fold


def belly(b):
    """Seven broad bone plates from collar to belt, each over the one below: the underside of a snake."""
    S, zs, sh = b.S, b.zs, b.sh; X, F = b.cloth(TORSO, zs - .10, 9, 46, 2); P = X[:, :3]; lo_, hi_ = zs + .000, sh[2] - .140; n = 7; hgt = (hi_ - lo_) / n; mid_y = b.nk[1]
    for k in range(n):
        z0, z1 = lo_ + k * hgt - .012, lo_ + (k + 1) * hgt + .010; x = np.abs(P[:, 0]); wide = np.interp(k, [0, 2, 4, 6], [.074, .086, .112, .118]); t = (P[:, 2] - z0) / (z1 - z0); f = np.minimum(np.minimum(P[:, 2] - z0 - .20 * x + .012, z1 - .20 * 0 - P[:, 2]), wide - x - .035 * (1 - t.clip(0, 1)) ** 2); f = np.where(P[:, 1] < mid_y - .02, f, -1.)
        S.fitted(f"scute{k}", "bone", X, F, f, .016 + .0016 * k, .012, lambda P, z0=z0, z1=z1: np.ones((len(P), 3)) * (.62 + .50 * step(1 - (P[:, 2] - z0) / (z1 - z0), 0, .9))[:, None], lambda P, f, z0=z0, z1=z1: .012 * (1 - (P[:, 2] - z0) / (z1 - z0)).clip(0, 1) ** 1.2 + .004 * step(f, 0, .010) + .004 * np.exp(-(P[:, 0] / .007) ** 2))


def hood(b):
    """The hood of a cobra: smooth over the skull, spread wide beside the jaw, drawn in at the neck. Outside pale scales with his mark, inside dark."""
    S, sk, e = b.S, b.sk, b.sk.face["eye"]; hs = HEAD; hv = b.h.v[b.h.verts("body")]; hv = hv[sk.W[b.h.verts("body"), sk.col["Head"]] > .8]; mid = np.array([0, (hv[:, 1].min() + hv[:, 1].max()) / 2 + .006 * hs, e[2]]); top = (hv[:, 2].max() - e[2]) / hs + .020; back = (hv[:, 1].max() - mid[1]) / hs; ahead = (mid[1] - hv[hv[:, 2] > e[2] + .03 * hs, 1].min()) / hs; print("hood: top", round(top, 3), "back", round(back, 3), "ahead", round(ahead, 3))
    us = [top, top - .010, top - .035, .060, .020, -.020, -.050, -.080, -.110, -.138, -.165, -.190, -.215]          # close round the skull, then it spreads from the neck like a cobra's, broad and flat, and draws in again: the lower end lies inside the scarf, so there is no hem
    A = [.004, .052, .088, .108, .115, .134, .186, .246, .272, .258, .205, .145, .120]; Bb = [.004, .046, .088, back + .016, back + .016, back + .006, .098, .080, .072, .074, .084, .092, .094]; Bf = [.004, .052, .096, ahead + .022, ahead + .018, .082, .066, .054, .046, .044, .050, .058, .058]; Yc = [.012, .010, .004, 0, .002, .014, .030, .044, .052, .054, .050, .044, .044]
    face_ = lambda u: np.interp(-u, [-.075, -.04, 0, .05, .10, .215], [.060, .088, .099, .096, .086, .086])          # how far from the middle the opening is, down to the scarf
    at = lambda u, tab: np.interp(-np.asarray(u), -np.array(us), tab)
    def made(na, nu, per=True):
        a, u = [q.ravel() for q in np.meshgrid(np.linspace(-180, 180, na)[:-1], np.concatenate([top - (top - .02) * np.linspace(0, 1, nu) ** 1.6, np.linspace(.02, us[-1], nu)[1:]]))]; r = np.radians(a); aa = np.abs(a)
        B = np.where(np.cos(r) > 0, at(u, Bf), at(u, Bb)); sx, cy = np.sin(r), np.cos(r); arrow = 2 - .35 * step(-u, .0, .08); q_ = (np.abs(sx) ** arrow + np.abs(cy) ** arrow) ** (-1 / arrow); P = np.stack([at(u, A) * sx * q_, at(u, Yc) - B * cy * q_ - .025 * step(-u, .02, .08) * (1 - step(-u, .14, .19)) * (np.abs(sx) * q_) ** 2, u], 1); P[:, 1] -= .018 * np.maximum(1 - aa / 30, 0) ** 1.3 * np.exp(-((u - .070) / .030) ** 2)          # the brow has a small beak. The wings lie back: curled forward they looked like the brim of a hat from above
        brow = .062 - .026 * np.maximum(1 - aa / 20, 0) - .010 * step(aa, 20, 50); f = np.maximum(u - brow, np.where(aa > 88, .2, np.abs(P[:, 0]) - face_(u))) * hs; return mid + P * hs, a, u, f, grid(2 * nu - 1, na - 1, True)
    def colour(P, a, u):
        """Pale scales, his split diamond on the crown and a chain of smaller ones down the back, teal towards the rim of the wings."""
        q = (P - mid) / hs; w_ = q[:, 1] * .80 + q[:, 2] * .60; crown = split_diamond(q[:, 0], w_ - .056, .068, .086, .0095) * (q[:, 2] > .036); rear = np.where(q[:, 1] > .02, split_diamond(q[:, 0], q[:, 2] - .002, .064, .076, .0085), -1.); m = np.maximum(crown, rear)
        wing = np.exp(-((np.abs(q[:, 0]) - .205) / .035) ** 2) * (q[:, 2] < .0); return m, wing
    P, a, u, f, F = made(241, 60); X = np.column_stack([P, S.on(len(P), "Head"), a, u]); k = step(-u, .03, .18)[:, None]; X[:, 3:-2] = S.on(len(P), "Head") * (1 - k) + S.on(len(P), "neck_01") * .45 * k + S.on(len(P), "spine_03") * .55 * k; X, F, f = clip(X, F, f); F = F if (normals(X, F) * (X[:, :3] - mid)).sum() > 0 else [q[::-1] for q in F]; a, u = X[:, -2:].T; X = X[:, :-2]; P = X[:, :3]; m, wing = colour(P, a, u)
    arc = np.radians(a) * np.maximum(at(u, A), .05) * hs; hgt, seam = scales(arc, -u * hs, .026); rib = lambda a, u: sum(np.exp(-((np.abs(a) - c_) / 6.0) ** 2) for c_ in (97.5, 120, 142.5)) * step(-u, -.045, .05); ribs = rib(a, u); g = .0020 * hgt * step(f, .004, .012) * (1 - .5 * ribs) + .009 * ribs - .003 * step(m, 0, .06); T = np.ones((len(X), 3)) * ((1.02 - .36 * seam) * (1 + .20 * ribs))[:, None]; web = (step(-u, -.01, .06) * step(np.abs(a), 94, 98) * (1 - step(np.abs(a), 142, 147)) * (1 - ribs).clip(0, 1) ** 1.5)[:, None]; T = T * (1 - web + web * np.array([.30, .46, .52])); dark = np.array([.055, .115, .150]); k = step(m, 0, .05)[:, None]; T = T * (1 - k) + dark * (1.1 - .5 * seam)[:, None] * k; k = (step(-u, -.030, .015) * (1 - step(np.abs(a), 82, 88)))[:, None]; T = T * (1 - k + k * np.array([.115, .230, .300]))
    Y = grow(X, F, g); Q, G = rim(Y, F, .006); Pl, al, ul, fl, Gl = made(49, 17); L, Gl, _ = clip(np.column_stack([Pl, al, ul]), Gl, fl); Gl = Gl if (normals(L, Gl) * (L[:, :3] - mid)).sum() > 0 else [q[::-1] for q in Gl]; luv = np.stack([np.radians(L[:, 3]) * .12 * hs, L[:, 4] * hs], 1); turn_ = np.array([math.pi * 2 * .12 * hs, 0]); corner = [luv[q] + (turn_ * (luv[q][:, :1] < 0) if np.ptp(luv[q][:, 0]) > .6 * turn_[0] else 0) for q in Gl]; low = lipped(L[:, :3] + normals(L, Gl) * (.009 * rib(L[:, 3], L[:, 4]))[:, None], Gl, luv, .006); low = (low[0], low[1], corner + low[2][len(Gl):]); S.add("hood", "bone", Q, G, np.concatenate([T, np.ones((len(Q) - len(X), 3)) * .4]), low)
    inner = grow(X, F, -.012); I = [q[::-1] for q in F]; li = L[:, :3] - normals(L, Gl) * .012; lf = [q[::-1] for q in Gl]; S.add("hood_in", "gi", inner, I, np.ones((len(X), 3)) * .55, (li, lf, [u_[::-1] for u_ in corner])); S.trim("hood_edge", "crimson", X, F, .0085, .0065, .034, calm=3)


def mantle(b):
    """A short cape of larger scales over the shoulders, with four points."""
    S, nk, sh = b.S, b.nk, b.sh; X, F = b.cloth(TORSO, b.zs + .08, 9, 70); P = X[:, :3]; q = P - nk; d = np.sqrt((q[:, 0] * .95) ** 2 + q[:, 1] ** 2 + (q[:, 2] * .8) ** 2); az = np.degrees(np.arctan2(q[:, 0], -q[:, 1])); aa = np.abs(az); reach = np.interp(aa, [0, 18, 42, 66, 96, 126, 158, 180], [.275, .265, .240, .260, .375, .270, .310, .250]); f = np.minimum(reach - d, np.hypot(q[:, 0], q[:, 1]) - .112)
    rows = lambda P: lattice(P, 20)
    Y, G = S.fitted("mantle", "scale", X, F, f, .034, .012, lambda P: np.ones((len(P), 3)) * (1.55 - .7 * rows(P)[1])[:, None], lambda P, f: .008 * rows(P)[0] * step(f, .004, .016) + .010 * step(nk[1] - P[:, 1], 0, .05)); S.trim("mantle_edge", "bone", Y, G, .0080, .0060, .040, calm=3, keep=lambda q: np.hypot(q[:, 0], q[:, 1] - nk[1]).mean() > .17)


def scarf(b):
    """Thick acid green cloth: two turns round the neck and two tails that part at the nape."""
    S, sk, nk, tree = b.S, b.sk, b.nk, b.tree; c = sk.col; n, m = 72, 20
    for lay, (rx, ry, dy, dz, rr, ph, sp, lean) in enumerate(((.168, .160, .004, -.028, .046, .3, .80, .014), (.148, .138, .006, .014, .042, 2.1, .65, -.016), (.122, .112, .010, .050, .036, 4.0, .50, .012))):          # three flat turns, each tucked into the one below
        def ring_(n, m, folds):
            t = np.linspace(0, 2 * math.pi, n + 1)[:, None]; f = np.linspace(0, 2 * math.pi, m, endpoint=False)[None]; mid = np.stack([np.sin(t) * rx, dy - np.cos(t) * ry, dz + .006 * np.sin(2 * t + ph) + lean * np.sin(t + ph) - .034 * np.maximum(np.cos(t), 0) ** 2], -1); out_ = np.stack([np.sin(t), -np.cos(t), .15 + 0 * t], -1); r = rr * (1 + .08 * np.sin(3 * t + ph)); r = r * (1 + (.22 * (ridge_(3 * f + .9 * np.sin(2 * t + ph)) - .5) if folds else 0)); return nk + mid + out_ * (np.cos(f) * r * .52 - np.sin(f) * r * .30)[..., None] + np.array([0, 0, 1.]) * (np.sin(f) * r * 1.15)[..., None]
        R = ring_(n, m * 2, True); P, F = outward(R[:-1].reshape(-1, 3), [[i * m * 2 + j, i * m * 2 + (j + 1) % (m * 2), (i + 1) % n * m * 2 + (j + 1) % (m * 2), (i + 1) % n * m * 2 + j] for i in range(n) for j in range(m * 2)]); P, F = subdivide(P, F); P = P + normals(P, F) * (.003 * noise(P * 9, 4 + lay, 2))[:, None]; low = sheet(ring_(28, 9, False), True); S.add(f"cowl{lay}", "crimson", np.column_stack([P, S.on(len(P), (("spine_03", sp), ("neck_01", 1 - sp)))]), F, np.ones((len(P), 3)) * (1.02 - .13 * lay), low)
    P, F = block((.110, .060, .085), (0, 0, 0), (.9, .8), .7, None, 3); P = P + normals(P, F) * (.006 * ridge_(P[:, 0] * 90 + P[:, 2] * 50))[:, None]; S.put("knot", "crimson", (P, F), nk + [0, .150, .006], np.eye(3), "spine_03", 1.05)
    for s, sg in (("l", 1), ("r", -1)):
        heads = np.array([sk.head[f"tail_{s}{i}"] for i in (1, 2, 3, 4)]); end = heads[3] + (heads[3] - heads[2]) * (1.05 if sg > 0 else .55); way = soften(even(np.concatenate([heads, end[None]]), 81), 60)
        def made(n, m, fine):
            t = np.linspace(0, 1, n)[:, None]; x = np.linspace(-1, 1, m)[None]; q = even(way, 201); fork = t * (1 - .20 * (1 - np.abs(x)) * step(t, .55, 1.)); q = np.stack([np.interp(fork, np.linspace(0, 1, 201), q[:, k_]) for k_ in range(3)], -1); T = np.gradient(even(way, n), axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); side = np.cross(T, (0, 1, 0)); side /= np.linalg.norm(side, axis=1, keepdims=True); up = np.cross(side, T); half = np.interp(t, [0, .10, .30, 1], [.036, .082, .104, .112]); lean = 0 * t
            z = (.010 * np.cos(x * 5.2 + 1.2 * np.sin(3 * t) + sg) * (1 - .55 * t) + .016 * np.sin(6 * t + sg) * t); z = z + (.0035 * ridge_(x * 7 + 2.5 * np.sin(4 * t + sg)) * (1 - .5 * t) if fine else 0); P = q + side[:, None] * (x * half + lean)[..., None] + up[:, None] * z[..., None]; return P, up[:, None], t, x, half          # the end is cut like a snake's tongue
        P, up, t, x, half = made(121, 41, True); thick = .0055; both = np.concatenate([P + up * thick, (P - up * thick)[:, ::-1]], 1); k = both.shape[1]; X = both.reshape(-1, 3); F = grid(121, k, True) + [list(range(k)), list(range(120 * k, 121 * k))[::-1]]; X, F = outward(X, F); Tt = np.repeat(t.ravel(), k); xx = np.tile(np.concatenate([x.ravel(), x.ravel()[::-1]]), 121); W = np.zeros((len(X), len(sk.names))); f = (Tt * 4.05).clip(0, 3.999); i0 = np.floor(f - .5).astype(int).clip(0, 3); i1 = (i0 + 1).clip(0, 3); fr = np.clip(f - .5 - i0, 0, 1) * (f > .5)
        for i in range(4): W[:, c[f"tail_{s}{i + 1}"]] += np.where(i0 == i, 1 - fr, 0) + np.where(i1 == i, fr, 0)
        W /= W.sum(1, keepdims=True); tint = np.ones((len(X), 3)) * (.86 + .30 * Tt)[:, None]; edge = np.abs(xx) * 1.; tint = np.where((edge > .86)[:, None], tint * [.40, .52, 1.2], tint); chev = np.abs((Tt - .10 * np.abs(xx) - .70) % .085 - .0425) < .014; tint = np.where((chev & (Tt - .10 * np.abs(xx) > .60) & (Tt - .10 * np.abs(xx) < .86) & (edge < .80))[:, None], np.array([.06, .10, 1.6]), tint)          # dark chevrons near the end point back to him, as his way back does
        p, up, *_ = made(17, 5, False); lb = np.concatenate([p + up * thick, (p - up * thick)[:, ::-1]], 1); S.add(f"tail_{s}", "crimson", np.column_stack([X, W]), F, tint, sheet(lb, True))


def arms(b):
    """Bone lames on the forearm, a green band above the elbow, dark gloves closed round the handles."""
    S, J = b.S, b.J
    for s, Q in (("l", "L"), ("r", "R")):
        e, wr, H = J("lowerarm01", Q), J("wrist", Q), b.hand[s]; x = unit(wr - e); L = np.linalg.norm(wr - e); K = frame(x, -H["palm"]); two = f"lowerarm_{s}"
        for k, (t0, t1, r0, r1) in enumerate(((.98, .60, .054, .072), (.70, .32, .063, .083), (.44, .02, .070, .086))): S.shell(f"bracer{k}_{s}", "bone", [(L * t0, r0), (L * (t0 + t1) / 2, (r0 + r1) / 2 + .004), (L * t1, r1)], e, K, two, 96, 10, (1, .98), 2.2, .009, 1.02 - .06 * k, lambda P, t1=t1: P + np.stack([-.045 * np.exp(-(P[:, 1] / .026) ** 2) * (P[:, 2] > 0) * step(L * (t1 + .22) - P[:, 0], 0, L * .22), 0 * P[:, 0], .016 * np.exp(-(P[:, 1] / .016) ** 2) * (P[:, 2] > 0)], 1), edge=("scale", .0065, .0055))          # each ends in a point towards the elbow
        X, F = b.cloth((f"upperarm_{s}", f"lowerarm_{s}"), 0, 9, 4, 1); sh = J("upperarm01", Q); u = unit(e - sh); Lu = np.linalg.norm(e - sh); q = X[:, :3] - sh; t = q @ u; q = q - np.outer(t, u); far = np.linalg.norm(q, axis=1); a = np.linspace(0, 2 * math.pi, 25); f1 = unit(np.cross(u, (0, 0, 1))); f2 = np.cross(u, f1)
        for k, at in enumerate((.60, .74)):                                                   # two cords with a crisp edge, tied round the arm
            near = np.abs(t - Lu * at) < .03; ang = np.arctan2(q[near] @ f2, q[near] @ f1); r = np.array([far[near][np.abs((ang - v + math.pi) % (2 * math.pi) - math.pi) < .5].max() for v in a[:-1]]); r = smooth(r[:, None], np.array([(i, (i + d) % 24) for i in range(24) for d in (-1, 1)]), 3)[:, 0]; r = np.append(r, r[0]) + .010; S.bar(f"band{k}_{s}", "crimson", sh + u * Lu * at + np.cos(a)[:, None] * r[:, None] * f1 + np.sin(a)[:, None] * r[:, None] * f2, u, .0135, .0085, f"upperarm_{s}", True, .05, .9)
        X, F, _ = select(b.B1, b.F1, b.w(b.B1, f"hand_{s}", f"lowerarm_{s}") > .5); t = (X[:, :3] - e) @ x; X, F, _ = clip(X, F, t - L * .90); X, F = subdivide(X, F); P = X[:, :3]; cr = np.zeros(len(P))
        for f_ in range(2, 6):
            for k_ in (1, 2, 3): cr = np.maximum(cr, np.exp(-(np.linalg.norm(P - b.h.joint(f"finger{f_}-{k_}.{Q}____head"), axis=1) / (.012 * HAND)) ** 2))
        Y = grow(X, F, .0045 + .003 * cr); a, g = rim(Y, F, .006); S.add(f"glove_{s}", "leather", a, g, np.concatenate([np.ones((len(X), 3)) * (1.15 + .55 * cr)[:, None], np.ones((len(a) - len(X), 3))]))
        S.box(f"knuckle_{s}", "bone", (.026, .098, .020), (.094 * HAND, 0, 0), H["wrist"] - H["palm"] * .020 * HAND, np.stack([H["K"][:, 0], H["K"][:, 1], np.cross(H["K"][:, 0], H["K"][:, 1])], 1), f"hand_{s}", (.8, .8), .35)


def waist(b):
    """A broad belt with his mark, a green cord, and four long scaled leaves."""
    S, sk, zs = b.S, b.sk, b.zs; X, _ = b.cloth(("pelvis", "spine_01", "spine_02", "thigh_l", "thigh_r"), zs - .16, zs + .04, 22); deg = np.degrees(np.arctan2(X[:, 0], -X[:, 1])) % 360; r = np.hypot(X[:, 0], X[:, 1]); far = np.array([r[np.abs((deg - d + 180) % 360 - 180) < 12].max() for d in range(0, 360, 5)]); far = (far + far[(-np.arange(72)) % 72]) / 2; far = smooth(far[:, None], np.array([(i, (i + q) % 72) for i in range(72) for q in (-1, 1)]), 20)[:, 0]
    X, _ = b.cloth(("pelvis", "spine_01", "spine_02"), zs - .075, zs + .015, 14); deg = np.degrees(np.arctan2(X[:, 0], -X[:, 1])) % 360; r = np.hypot(X[:, 0], X[:, 1]); close = np.array([np.quantile(r[np.abs((deg - d + 180) % 360 - 180) < 8], .7) for d in range(0, 360, 5)]); close = (close + close[(-np.arange(72)) % 72]) / 2; close = smooth(close[:, None], np.array([(i, (i + q) % 72) for i in range(72) for q in (-1, 1)]), 6)[:, 0]
    R = lambda d, tab=far: np.interp(np.asarray(d, float) % 360, np.arange(0, 361, 5), np.append(tab, tab[0])); to = lambda d: np.stack([np.sin(np.radians(d)), -np.cos(np.radians(d)), 0 * np.asarray(d, float)], -1); at = lambda d, z, off=0.: to(d) * (R(d, close) + off)[..., None] + np.stack([0 * np.asarray(d, float), 0 * np.asarray(d, float), z + 0 * np.asarray(d, float)], -1)
    a = np.linspace(0, 360, 61); zc = zs - .035; trunk = b.B1[b.w(b.B1, "pelvis", "spine_01", "spine_02") > .5]
    def worn(P):
        """The belt bends as the body under it does, or it floats when he leans."""
        W = np.array([trunk[np.argsort(((trunk[:, :3] - p) ** 2).sum(1))[:40], 3:].mean(0) for p in P]); W = smooth(W[:-1], np.array([(i, (i + q) % 60) for i in range(60) for q in (-1, 1)]), 4); return np.column_stack([P, np.concatenate([W, W[:1]]) / W.sum(1)[0]])
    S.bar("belt", "leather", worn(at(a, zc, .006)), (0, 0, 1), .038, .024, None, True, .075, 1.3); slant = zc - .020 + .030 * np.sin(np.radians(a)); S.bar("belt_cord", "crimson", worn(at(a, slant, .028)), (0, 0, 1), .0125, .012, None, True, .075, .85)
    for d, size in ((62, (.036, .080, .078)), (-104, (.034, .070, .066))): o = to(np.array(float(d))); K = frame(o, (0, 0, 1)); p_ = at(np.array(float(d)), zc - .030, .046); S.box(f"pouch{d}", "leather", size, (0, 0, 0), p_, K, "pelvis", (.86, .86), .25, None, 1.9); S.box(f"flap{d}", "bone", (.012, size[1] * .92, size[2] * .42), (size[0] * .5, 0, size[2] * .24), p_, K, "pelvis", (.9, .9), .3)
    for d in (-50, -64):                                                                    # two small vials of what he puts on his blades
        o = to(np.array(float(d))); up_ = np.stack([o, np.cross((0, 0, 1), o), (0, 0, 1)], 1); p_ = at(np.array(float(d)), zc - .034, .042); turn_z = np.stack([[0, 0, 1], [1, 0, 0], [0, 1, 0]], 1).astype(float)
        for n_, paint_, prof in (("vial", "crimson", [(-.040, .002), (-.036, .013), (.022, .015), (.030, .008)]), ("cork", "bone", [(.028, .009), (.030, .013), (.044, .012), (.046, .002)])): P, F = lathe(prof, n=12); q_, _ = lathe(prof, n=6); S.put(f"{n_}{d}", paint_, (P @ turn_z.T, F), p_, up_, "pelvis", 1.1, 0, turned(sheet((q_ @ turn_z.T).reshape(len(prof), 6, 3), True), np.zeros(3)))
    p = at(np.array(0.), zc - .006, .036); K = frame((0, -1, 0), (0, 0, 1))
    for k in (-1, 1): q = np.array([(0, k * .010, .062), (0, k * .052, 0), (0, k * .010, -.062)]); prof = np.concatenate([q + [-.008, 0, 0], q + [.012, 0, 0]]); cen = prof.mean(0); prof[3:] = (prof[3:] - cen) * [1, .82, .82] + cen; F = [[0, 1, 2], [5, 4, 3], [0, 3, 4, 1], [1, 4, 5, 2], [2, 5, 3, 0]]; P, F = outward(prof, F); lp = facets(P, F); Q, G = subdivide(P, F, 0); S.put(f"buckle{k}", "bone", (Q, G), p, K, "pelvis", 1.15, 0, lp)
    for key, (a0, a1) in PANELS.items():
        L = .36 if key[0] == "f" else .44; z0 = zs - .050
        def made(n, m):
            t, x = [q.ravel() for q in np.meshgrid(np.linspace(0, 1, n) ** .8, np.linspace(-1, 1, m), indexing="ij")]; d = (a0 + a1) / 2 + x * (a1 - a0) / 2 * np.interp(t, [0, .35, .75, 1], [.80, 1., .62, .02]); P = to(d) * ((R(d, close) + .022) * (1 - step(t, 0, .4)) + (R(d) + .030) * step(t, 0, .4) + .075 * t + .010 * np.sin(math.pi * t) + .010 * np.exp(-(x / .22) ** 2))[:, None]; P[:, 2] = z0 - L * t; G = grid(n, m); G = G if (normals(P, G) * to(d)).sum() > 0 else [q[::-1] for q in G]; return P, G, np.stack([x * abs(math.radians(a1 - a0)) * .10, t * L], 1), t
        P, F, uv, t = made(49, 33); W = S.on(len(P), f"skirt_{key}1") * (1 - step(t, .35, .65))[:, None] + S.on(len(P), f"skirt_{key}2") * step(t, .35, .65)[:, None]; hg, seam = scales(uv[:, 0], uv[:, 1], .034); X = np.column_stack([P, W]); Y = grow(X, F, .006 * hg); Q, G = rim(Y, F, .008); lp, lg, luv, _ = made(8, 5); S.add(f"skirt_{key}", "scale", Q, G, np.concatenate([np.ones((len(X), 3)) * ((1. - .45 * seam) * (1 - .30 * t))[:, None], np.ones((len(Q) - len(X), 3)) * .6]), lipped(lp, lg, luv, .008)); S.trim(f"skirt_{key}_edge", "crimson" if key[0] == "f" else "bone", X, F, .0065, .0055, .05, calm=1, tint=.8)


def legs(b):
    """Dark trousers, soft boots laced to the knee, a small plate on knee and shin."""
    S, J, zs, B1, sk = b.S, b.J, b.zs, b.B1, b.sk; c = sk.col; kn, an = J("lowerleg01"), J("foot"); X, F = b.cloth(("thigh_l", "thigh_r", "calf_l", "calf_r", "pelvis", "spine_01"), kn[2] - .16, zs + .02, 6)
    S.fitted("trousers", "gi", X, F, X[:, 2] * 0 + 1, .009, .008, 1.35, lambda P, f: .007 * (np.exp(-((P[:, 2] - kn[2]) / .10) ** 2) + .6 * np.exp(-((P[:, 2] - zs + .14) / .07) ** 2)) * ridge_(48 * P[:, 2] + 13 * np.abs(P[:, 0]) + 2 * noise(P * 3, 31, 2)))
    hip = J("upperleg01", "L"); u = unit(kn - hip); Lt = np.linalg.norm(kn - hip); q = X[:, :3] - hip; t = q @ u; q = q - np.outer(t, u); near = (np.abs(t - Lt * .60) < .035) & (X[:, 0] > .01); f1 = unit(np.cross(u, (0, 1, 0))); f2 = np.cross(u, f1); ang = np.arctan2(q[near] @ f2, q[near] @ f1); far = np.linalg.norm(q[near], axis=1); a = np.linspace(0, 2 * math.pi, 25)          # one strap round the front thigh, it breaks the long dark leg
    r = np.array([far[np.abs((ang - v + math.pi) % (2 * math.pi) - math.pi) < .5].max() for v in a[:-1]]); r = smooth(r[:, None], np.array([(i, (i + d) % 24) for i in range(24) for d in (-1, 1)]), 3)[:, 0]; r = np.append(r, r[0]) + .013; S.bar("strap", "crimson", hip + u * Lt * .60 + np.cos(a)[:, None] * r[:, None] * f1 + np.sin(a)[:, None] * r[:, None] * f2, u, .020, .009, "thigh_l", True, .06, .9)
    for s, Q in (("l", "L"), ("r", "R")):
        q = 1 if s == "l" else -1; kn, an = J("lowerleg01", Q), J("foot", Q); X, F = b.cloth((f"calf_{s}", f"foot_{s}"), .05, kn[2] + .02, 7); P = X[:, :3]; top = kn[2] - .060 + .035 * step(-(P[:, 1] - kn[1]), -.03, .06) - P[:, 2]; wind = lambda P: ((P[:, 2] + .35 * (P[:, 0] - kn[0]) * q + .15 * P[:, 1]) / .038) % 1
        S.fitted(f"boot_{s}", "leather", X, F, top, .021, .010, lambda P: np.ones((len(P), 3)) * (1.25 + .35 * step(wind(P), .0, .25))[:, None], lambda P, f: .006 * (1 - step(f, .022, .026)) + .0055 * step(wind(P), 0, .22) * (1 - .6 * wind(P)) * step(f, .026, .030))
        x = unit(an - kn); Ls = np.linalg.norm(an - kn); K = frame(x, (.14 * q, -1, 0)); S.shell(f"shin_{s}", "bone", [(Ls - .060, .058), (Ls * .55, .074), (.080, .087)], kn, K, f"calf_{s}", 62, 8, (1, 1.05), 2.2, .010, .92, lambda P: P + np.stack([-.045 * np.exp(-(P[:, 1] / .024) ** 2) * step(.20 - P[:, 0], 0, .12), 0 * P[:, 0], .012 * np.exp(-(P[:, 1] / .014) ** 2)], 1), edge=("scale", .0070, .0060))
        S.shell(f"knee_{s}", "scale", [(.100, .002), (.092, .024), (.070, .046), (.036, .060)], kn, frame((.16 * q, -1, .12), (0, 0, 1)), ((f"thigh_{s}", .5), (f"calf_{s}", .5)), n=10, power=2.2, t=.010, tint=.85, squash=(.85, 1.35), warp=lambda P: P + np.stack([.012 * np.exp(-(P[:, 1] / .012) ** 2), 0 * P[:, 0], 0 * P[:, 0]], 1), edge=("bone", .0055, .0045))
        foot = B1[(b.w(B1, f"foot_{s}", f"ball_{s}") > .30) & (B1[:, 2] < .13)][:, :3]; bl = J("toe2-1", Q); x = unit((bl - an) * [1, 1, 0]); y = np.array([-x[1], x[0], 0]); u, v = (foot - an) @ x, (foot - an) @ y; n, m = 17, 24; V = np.linspace(u.min(), u.max(), n); rows = []
        for z in V: i = np.abs(u - z) < .022; rows.append(((v[i].max() + v[i].min()) / 2, np.ptp(v[i]) / 2, min(foot[i, 2].max(), .105)))
        rows = smooth(np.array(rows), np.array([(i, j) for i in range(n) for j in (i - 1, i + 1) if 0 <= j < n]), 2); e = np.clip(1 - np.abs((np.arange(n) - 7.6) / 8.7) ** 5, .10, 1) ** .5; th = np.linspace(0, 2 * math.pi, m, endpoint=False); ca, sa = np.cos(th), np.sin(th); sq = lambda q_, p_: np.sign(q_) * np.abs(q_) ** p_
        R = np.stack([an * [1, 1, 0] + np.outer(np.full(m, V[i] * BOOT + .004), x) + np.outer(rows[i, 0] + (rows[i, 1] * .92 + .006) * BOOT * e[i] * sq(ca, .75), y) + np.outer(np.where(sa >= 0, .020 + (rows[i, 2] * BOOT - .012) * e[i] * np.maximum(sa, 0) ** .7, .020 - .020 * np.minimum(1, -sa * 3)), (0, 0, 1)) for i in range(n)])
        P, F = outward(R.reshape(-1, 3), grid(n, m, True) + [list(range(m))[::-1], list(range((n - 1) * m, n * m))]); P, F = subdivide(P, F, 2); t = (P - an) @ x; w_ = (P - an) @ y - rows[-5, 0]; L = V[-1] * BOOT; sole = 1 - step(P[:, 2], .020, .023); toe = np.exp(-((w_ - .012 * q) / .006) ** 2) * step(t, L * .72, L * .82) * (1 - sole); P = P + normals(P, F) * (sole * .006 - toe * .012 + (1 - sole) * .004 * ridge_(70 * t) * (1 - step(t, L * .62, L * .68)))[:, None]; P[:, 2] = np.maximum(P[:, 2], 0)          # a split toe
        W = np.zeros((len(P), len(sk.names))); k = step(t, (bl - an) @ x - .02, (bl - an) @ x + .02); W[:, c[f"foot_{s}"]] = 1 - k; W[:, c[f"ball_{s}"]] = k; lo = sheet(R[[0, 1, 4, 8, 12, 15, 16]][:, ::2], True, (1, 1)); lp, lf = outward(lo[0], lo[1]); lp = lp + normals(lp, lf) * .004; lp[:, 2] = np.maximum(lp[:, 2], 0)
        S.add(f"shoe_{s}", "leather", np.column_stack([P, W]), F, (np.where(sole > .5, .5, 1.45) * (1 - .6 * toe))[:, None] * np.ones((1, 3)), (lp, lf, lo[2] if lf is lo[1] else [q_[::-1] for q_ in lo[2]]))


def curve(t):
    """The middle line of a blade in its own frame, x to the edge, y away from the hand: it leans back a little, then hooks forward like a fang."""
    a = np.radians(-16 + 84 * np.asarray(t, float) ** 1.15); return a

def blade(b, s):
    """One fang. The left one carries chevrons that point back to the hand, the right one has teeth along its back."""
    S, H = b.S, b.hand[s]; K, at, bone = H["K"], H["grip"], f"blade_{s}"; out_ = K[:, 1]; fine_t = np.linspace(0, 1, 401); a = curve(fine_t); line = np.concatenate([[[0, 0]], np.cumsum(np.stack([np.sin(a), np.cos(a)], 1)[1:] * BLADE / 400, 0)]) + [0, .085]
    on = lambda t: np.stack([np.interp(t, fine_t, line[:, 0]), np.interp(t, fine_t, line[:, 1])], -1); teeth = [.16, .205, .206, .27, .315, .316, .38, .425, .426, .49, .535, .536, .60]
    def made(ts, fine):
        rows = []
        for t in ts:
            p = on(t); q = curve(t); nrm = np.array([np.cos(q), -np.sin(q)]); full = (.058 + .022 * math.sin(math.pi * min(1, t / .75))) * max(1 - t ** 3.2, 0) ** .8 + .0008; back = full * .62; edge = full * .95
            if s == "r" and .16 <= t < .60: ph = ((t - .16) / .11) % 1; back *= 1 + .42 * (ph / .41 if ph < .41 else 0)
            v = np.array([-1, -.70, -.25, .10, .52, 1.]) if not fine else np.array([-1, -.86, -.70, -.48, -.25, -.08, .10, .30, .50, .54, .78, 1.]); half = np.interp(v, [-1, -.70, -.25, .10, .52, 1], [.0012, .0120, .0145, .0135, .0105, .0006]) * (1 - .55 * t); x = np.where(v < 0, v * back, v * edge); face_ = [(p[0] + nrm[0] * x_, p[1] + nrm[1] * x_, z) for x_, z in zip(x, half)]; rows.append(face_ + [(x_, y_, -z) for x_, y_, z in face_[::-1][1:-1]])
        return np.array(rows)
    ts = np.unique(np.concatenate([np.linspace(0, 1, 97), teeth])); R = made(ts, True); n, m, _ = R.shape; P, F = outward(R.reshape(-1, 3), grid(n, m, True) + [list(range(m)), list(range((n - 1) * m, n * m))[::-1]]); vv = np.tile(np.concatenate([np.arange(12), np.arange(10, 0, -1)]), n); T = np.where(vv >= 9, 1.75, np.where(vv <= 1, 1.25, .62)); lts = np.unique(np.concatenate([np.linspace(0, .16, 3), np.linspace(.60, 1, 8), teeth if s == "r" else np.linspace(.2, .6, 6)])); low = sheet(made(lts, False), True, (1, 0)); X = at + P @ K.T; S.put("blade_" + s, "plate", (P, F), at, K, bone, T[:, None], 0, low, X @ out_)
    for side in (1, -1):                                                                                                                  # light in the hollow
        lift = lambda t: .0146 * (1 - .55 * t); at3 = lambda t, off=0.: np.array([*(on(t) + np.array([np.cos(curve(t)), -np.sin(curve(t))]) * off), side * lift(t)]); ways = [[at3(t, -.004) for t in np.linspace(.03, .74, 12)]] if s == "r" else [[at3(t0 + .045, -.020 * (1 - .4 * t0)), at3(t0, 0), at3(t0 + .045, .024 * (1 - .4 * t0))] for t0 in (.08, .22, .36, .50)]
        for k, way in enumerate(ways): way = np.array(way); S.bar(f"glow_{s}{side}{k}", "ember", at + way @ K.T, np.cross(np.gradient(way, axis=0), (0, 0, 1)) @ K.T, .0042 if s == "r" else .0052, .0018, bone, every=.09 if s == "r" else .03)
    up = np.stack([[0, 1, 0], [0, 0, 1], [1, 0, 0]], 1).astype(float); mid = np.array([0, 0, 0.])
    def turn(name, paint, prof, n=8, tint=None, sq=(1, 1)): P, F = lathe(prof, n=24, squash=sq); q, _ = lathe(prof, n=n, squash=sq); S.put(f"{name}_{s}", paint, (P @ up.T, F), at, K, bone, tint, 0, turned(sheet((q @ up.T).reshape(len(prof), n, 3), True), np.array([0, np.mean([p[0] for p in prof]), 0])))
    turn("haft", "wrap", [(-.080, .0215), (0, .0235), (.080, .0215)], 8, .6); turn("guard", "bone", [(.066, .018), (.074, .040), (.096, .048), (.112, .022)], 8, 1., (.60, 1.)); turn("pommel", "bone", [(-.074, .022), (-.086, .030), (-.104, .028), (-.160, .002)], 6, 1.)


def paint_skin(P, C, sk):
    """His face is painted at the size it was drawn for, so the bigger head is brought back to it first."""
    back = lambda p: sk.neck + (p - sk.neck) / HEAD; return face.paint(back(P / SIZE), C, {k: back(v) for k, v in sk.face.items()})

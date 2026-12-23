"""The tools Braum is forged with (T-101), copied for Vex until they stand in a shared place. Every piece is made twice from the same rule: a fine one that is painted and baked, and a light one
with straight outlines for the game. A reducer never touches an edge the eye follows. Shapes are (points, faces) as in factory/shapes.py."""
import math
import numpy as np
from mathutils.kdtree import KDTree
from factory.human import neighbours, smooth
from factory.shapes import *
from factory.shapes import _corners

unit = lambda a: np.asarray(a, float) / np.linalg.norm(a)
METAL = ("plate",)

def outward(P, F):
    v = sum(P[f[0]] @ np.cross(P[f[i]], P[f[i + 1]]) for f in F for i in range(1, len(f) - 1)); return P, F if v > 0 else [f[::-1] for f in F]
def frame(x, z):
    """Columns x, y, z of a right-handed frame: x as given, z as near as it can be."""
    x = unit(x); z = np.asarray(z, float); z = unit(z - x * (x @ z)); return np.stack([x, np.cross(z, x), z], 1)
def grid(n, m, wrap=False): return [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m if wrap else m - 1)]
def ellipse(k=8): return [(math.cos(t), math.sin(t)) for t in np.linspace(0, 2 * math.pi, k, endpoint=False)]
def ring(x, r, w, h=None, n=9): return [(x + math.cos(q) * w, r + math.sin(q) * (h or w)) for q in np.linspace(0, 2 * math.pi, n)]
def even(path, n):
    """n points at even steps along a path of any columns."""
    path = np.asarray(path, float); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path[:, :3], axis=0), axis=1))]); return np.stack([np.interp(np.linspace(0, L[-1], n), L, path[:, k]) for k in range(path.shape[1])], 1)
def soften(path, times, closed=False):
    n = len(path); E = np.array([(i, (i + d) % n if closed else i + d) for i in range(n) for d in (-1, 1) if closed or 0 <= i + d < n]); out = smooth(path, E, times)
    if not closed: out[0], out[-1] = path[0], path[-1]
    return out

def sheet(rows, wrap=False, caps=(0, 0)):
    """Rows of points (n, m, 3) to faces with one straight unwrap: (points, faces, corner uvs)."""
    n, m, _ = rows.shape; P = rows.reshape(-1, 3); a = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(rows, axis=0), axis=2).mean(1))]); g = np.linalg.norm(np.roll(rows, -1, 1) - rows, axis=2).max(0); b = np.concatenate([[0], np.cumsum(g)]); F = []; U = []
    for i in range(n - 1):
        for j in range(m if wrap else m - 1): F.append([i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j]); U.append(np.array([(b[j], a[i]), (b[j + 1], a[i]), (b[j + 1], a[i + 1]), (b[j], a[i + 1])]))
    for on, i in zip(caps, (0, n - 1)):
        if on: q = rows[i] - rows[i].mean(0); e = np.linalg.svd(q)[2]; s = 1 if i else -1; F.append([i * m + j for j in range(m)][::s]); U.append((q @ e[:2].T + [b[-1] + .1, a[-1] * (i > 0)])[::s])
    return P, F, U
def turned(low, out):
    """Turns a light version so that its faces look the way 'out' says (one direction for each face, or a middle to look away from)."""
    P, F, U = low; c = np.array([P[f].mean(0) for f in F]); N = np.array([np.cross(P[f[1]] - P[f[0]], P[f[2]] - P[f[0]]) for f in F]); d = c - out if np.ndim(out) == 1 else out
    return low if (N * d).sum() > 0 else (P, [f[::-1] for f in F], [u[::-1] for u in U])
def loops(F):
    """The open borders of a mesh, each as an ordered ring of point numbers."""
    n, a, _, _, nx = _corners(F); have = set(zip(a.tolist(), a[nx].tolist())); nxt = {i: j for i, j in have if (j, i) not in have}; out = []
    while nxt:
        st = next(iter(nxt)); loop = [st]
        while loop[-1] in nxt: loop.append(nxt.pop(loop[-1]))
        out.append(loop)
    return out
def lipped(P, F, uv, depth):
    """A light open mesh with its border folded in: the thickness of the plate, unwrapped as straight strips. uv: one per point."""
    N = normals(P, F); Q = list(P); G = [list(f) for f in F]; U = [uv[f] for f in F]; far = uv.max(0)[0] + .05
    for k, loop in enumerate(loops(F)):
        run = 0; first = len(Q); m = len(loop) - 1; Q += [P[i] - N[i] * depth for i in loop[:-1]]
        for q in range(m): i, j = loop[q], loop[q + 1]; L = np.linalg.norm(P[j] - P[i]); G.append([j, i, first + q, first + (q + 1) % m]); U.append(np.array([(far, run + L), (far, run), (far + depth, run), (far + depth, run + L)]) + [k * (depth + .02), 0]); run += L
    return np.array(Q), G, U
def facing(low, X, F):
    """Turns a light version the way the fine one looks: each face asks the nearest fine point, the majority decides. A mirrored hand needs this."""
    P, G, U = low; N = normals(X, F); tree = KDTree(len(X)); [tree.insert(p, i) for i, p in enumerate(X[:, :3])]; tree.balance(); vote = 0
    for f in G: q = P[f]; vote += np.cross(q[1] - q[0], q[2] - q[0]) @ N[tree.find(q.mean(0))[1]]
    return low if vote > 0 else (P, [f[::-1] for f in G], [u[::-1] for u in U])
def facets(P, F):
    """An unwrap for cut stone: every face lies flat by itself."""
    U = []
    for k, f in enumerate(F): q = P[f]; n = unit(np.cross(q[1] - q[0], q[2] - q[0])); e = unit(q[1] - q[0]); U.append(np.column_stack([(q - q[0]) @ e, (q - q[0]) @ np.cross(n, e)]) + [k % 9, k // 9])
    return P, F, U

class Smithy:
    """Collects the parts. A part is (name, paint, points and weights, faces, tint, light version)."""
    def __init__(self, h, sk): self.h, self.sk, self.parts = h, sk, []
    def add(self, name, paint, X, F, tint=None, low=None, up=None):
        """Metal gets the light painted in: bright and warm above, dark and cool below, over the length of the piece. up: another 'above' for each point."""
        T = np.ones((len(X), 3)) * (1 if tint is None else tint)
        if paint in METAL: q = X[:, 2] if up is None else up; q = (q - q.min()) / max(np.ptp(q), 1e-6); T = T * ((.46 + .66 * step(q, 0, 1))[:, None] * (np.array([.90, .97, 1.12]) + q[:, None] * np.array([.16, .06, -.12])))
        self.parts.append((name, paint, X, F, T, low and facing(low, X, F)))
    def on(self, n, bones):
        """Weights for n points. bones: one name, several names that share evenly, or (name, share) pairs."""
        bones = [(bones, 1)] if isinstance(bones, str) else [b if isinstance(b, tuple) else (b, 1 / len(bones)) for b in bones]; W = np.zeros((n, len(self.sk.names)))
        for b, share in bones: W[:, self.sk.col[b]] = share
        return W
    def rigid(self, name, paint, P, F, bones, tint=None, cuts=0, low=None, up=None):
        if cuts: P, F = subdivide(P, F, cuts)
        P, F = outward(P, F); self.add(name, paint, np.column_stack([P, self.on(len(P), bones)]), F, tint, low, up)
    def put(self, name, paint, shape, at, K, bones, tint=None, cuts=0, low=None, up=None):
        """A shape from its own frame into his. low is given in the same frame."""
        move = lambda P: np.asarray(at) + P @ np.asarray(K).T; self.rigid(name, paint, move(shape[0]), shape[1], bones, tint, cuts, low and (move(low[0]), *low[1:]), up)
    def box(self, name, paint, size, spot, at, K, bones, taper=(1, 1), edge=.2, turn=None, tint=None, fine=2, up=None):
        """A block with crisp bevels. Its light version is the uncut one."""
        a = block(size, spot, taper, edge * .8, turn, fine); b = block(size, spot, taper, edge * .55, turn, 0); self.put(name, paint, a, at, K, bones, tint, 0, facets(*b), up)
    def nail(self, name, at, out_, bone, r=.013):
        """A small domed head."""
        P, F = lathe([(0, r), (r * .55, r * .72), (r * .8, .0008)], n=6); F = F + [list(range(6))]; K = frame(out_, (0, .3, 1)); Q, F = outward(np.asarray(at) + P @ K.T, F); self.add(name, "bone", np.column_stack([Q, self.on(len(Q), bone)]), F, None, (Q, F, [P[f][:, 1:] for f in F]))
    def fitted(self, name, paint, X, F, field, grow_by, thick=.014, tint=None, relief=None):
        """A plate cut from the body's own surface where field > 0, lifted, closed at its rim. Returns the lifted open surface, for trims."""
        X, F, f = clip(X, F, field); g = np.full(len(X), grow_by, float) + (0 if relief is None else relief(X[:, :3], f)); Y = grow(X, F, g); Q, G = rim(Y, F, thick)
        if callable(tint): tint = np.concatenate([tint(X[:, :3]), np.ones((len(Q) - len(Y), 3)) * .7])
        self.add(name, paint, Q, G, tint); return Y, F
    def bar(self, name, paint, path, side, width, thick, bones=None, closed=False, every=.035, tint=None, up=None, fine=None):
        """A straight bar with crisp edges along a path. side: which way its width lies, one for all or one per point. path may carry weights."""
        path = np.asarray(path, float); L = np.linalg.norm(np.diff(path[:, :3], axis=0), axis=1).sum(); k = path.shape[1]; Q = np.column_stack([path, np.broadcast_to(np.asarray(side, float), (len(path), 3))]); m = max(3, int(L / every) + 1)
        def made(n, sec):
            q = even(Q, n); T = np.roll(q[:, :3], -1, 0) - np.roll(q[:, :3], 1, 0) if closed else np.gradient(q[:, :3], axis=0)
            if closed: T[0] = T[-1] = q[1, :3] - q[-2, :3]
            T /= np.linalg.norm(T, axis=1, keepdims=True); s = q[:, k:]; s = s - T * (s * T).sum(1, keepdims=True); s /= np.linalg.norm(s, axis=1, keepdims=True); u = np.cross(T, s); return q, np.stack([q[:, :3] + s * a * width + u * b * thick for a, b in sec], 1)
        # width lies along 'side', thickness across it. The upper corners are bevelled in the fine one
        q, R = made((fine or 4) * (m - 1) + 1, [(-1, -1), (1, -1), (1, .55), (.72, 1), (-.72, 1), (-1, .55)]); _, r = made(m, [(-1, -1), (1, -1), (.93, .9), (-.93, .9)]); n = len(R); P = R.reshape(-1, 3); F = grid(n, 6, True) + ([] if closed else [list(range(6)), list(range((n - 1) * 6, n * 6))[::-1]]); W = np.repeat(q[:, 3:k], 6, 0) if bones is None else self.on(len(P), bones)
        P, F = outward(P, F); low = sheet(r, True, (0, 0) if closed else (1, 1)); lp, lf = outward(low[0], low[1]); low = (lp, lf, low[2] if lf is low[1] else [u[::-1] for u in low[2]]); self.add(name, paint, np.column_stack([P, W]), F, tint, low, None if up is None else P @ np.asarray(up, float))
    def trim(self, name, paint, Y, F, width, thick, every=.035, keep=lambda q: True, calm=3, tint=None):
        """A flat bevelled band seated on a plate, just inside its open borders."""
        N = normals(Y, F)
        for i, loop in enumerate(loops(F)):
            q = np.column_stack([Y[loop], N[loop]]); closed = loop[0] == loop[-1]; L = np.linalg.norm(np.diff(q[:, :3], axis=0), axis=1).sum()
            if L < .10 or not keep(q[:, :3]): continue
            q = even(q, int(L / .008) + 2); q = soften(q[:-1], calm, True) if closed else soften(q, calm); q = np.concatenate([q, q[:1]]) if closed else q; T = np.gradient(q[:, :3], axis=0); side = np.cross(q[:, -3:], T); side /= np.linalg.norm(side, axis=1, keepdims=True); q[:, :3] += side * width * .82; self.bar(f"{name}{i}", paint, q[:, :-3], side, width, thick, None, closed, every, tint)
    def shell(self, name, paint, prof, at, K, bones, span=180, n=20, squash=(1, 1), power=2., t=.010, tint=None, warp=None, edge=None, relief=None):
        """A lathed plate. prof: (x, r) from one end to the other. edge: paint, half width, thickness of the band round its last point. n: sides of the light version."""
        warp = warp or (lambda P: P); full = span >= 180; fine = even([(x, r, 0) for x, r in prof], len(prof) * 4)[:, :2].tolist(); m = 3 * n + (0 if full else 1)
        P, F = lathe([(x, r) for x, r in fine] + [(x, max(r - t, .001)) for x, r in fine[::-1]] + [tuple(fine[0])], -span, span, m, squash, power); P = warp(P)
        if relief: a = P[:len(fine) * m].reshape(len(fine), m, 3); out_ = a - [1, 0, 0] * a.mean(1, keepdims=True); out_ /= np.linalg.norm(out_, axis=2, keepdims=True).clip(1e-6); P[:len(fine) * m] += (out_ * relief(a)[..., None]).reshape(-1, 3)
        ends = [(x, r) for x, r in prof] + [(prof[-1][0], max(prof[-1][1] - t, .001)), (prof[-1][0] + (prof[0][0] - prof[-1][0]) * .25, max(prof[-1][1] - t, .001))]; q, _ = lathe(ends, -span, span, n + (0 if full else 1), squash, power)

        rows = warp(q).reshape(len(ends), -1, 3); low = sheet(rows, full); c = np.array([np.mean([p[0] for p in prof]), 0, 0]); face_n = np.array([low[0][f].mean(0) - c for f in low[1]]); k = (len(prof) - 1) * (rows.shape[1] if full else rows.shape[1] - 1); face_n[k:] = 0; low = turned(low, face_n)
        self.put(name, paint, (P, F), at, K, bones, tint, 0, low)
        if edge:
            q, _ = lathe([prof[-1]], -span, span, m, squash, power); q = warp(q); back = q - warp(lathe([prof[-2]], -span, span, m, squash, power)[0]); q = np.concatenate([q, q[:1]]) if full else q; back = np.concatenate([back, back[:1]]) if full else back; K = np.asarray(K); self.bar(name + "_rim", edge[0], np.asarray(at) + q @ K.T, back @ K.T, edge[1], edge[2], bones, full, 2 * math.pi * prof[-1][1] * span / 180 / n * 1.35, fine=3)
    def lock(self, name, paint, way, out_, width, depth, bones, seed=0, dark=.42, bright=1.45, grooves=4, blunt=.10, root=.62, small=False):
        """One carved lock of hair or fur: broad, pointed, hollow beneath, with strands cut along it. Dark at the root, bright at the tip."""
        g = np.random.default_rng(seed); n, m = 41, 36 if small else 72; q = soften(even(np.column_stack([way, np.broadcast_to(np.asarray(out_, float), (len(way), 3))]), n), 14); way, o = q[:, :3], q[:, 3:]; T = np.gradient(way, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); s = np.cross(T, o); s /= np.linalg.norm(s, axis=1, keepdims=True); u = np.cross(s, T); t = np.linspace(0, 1, n)
        full = (root + (1 - root) * np.sin(np.minimum(t / .35, 1) * math.pi / 2)) * np.maximum(1 - t ** 2.1, 0) ** .75 + blunt * .3 * (1 - t) * (root > .5); th = np.linspace(0, 2 * math.pi, m, endpoint=False); f1 = g.uniform(0, 6); top = np.maximum(np.sin(th), 0)
        cut = np.abs(np.sin(np.cos(th)[None] * grooves * 1.15 + f1 + .9 * np.sin(3 * t + f1)[:, None])) ** .55 * top[None]; high = np.sin(th) * np.where(np.sin(th) < 0, .35, 1); r = 1 - (.20 if grooves < 6 else .34) * (1 - cut) * (top[None] > .02); R = way[:, None] + s[:, None] * (np.cos(th)[None] * full[:, None] * width)[..., None] + u[:, None] * (high[None] * r * full[:, None] * depth)[..., None]
        P, F = outward(R.reshape(-1, 3), grid(n, m, True) + [list(range(m)), list(range((n - 1) * m, n * m))[::-1]]); shade = (dark + (bright - dark) * step(t, .02, .95))[:, None] * (.42 + .60 * cut + .30 * (np.sin(th) <= 0)); T_ = np.repeat(shade.reshape(-1, 1), 3, 1); T_[:, 1:] *= 1 + .16 * (np.repeat(t, m)[:, None] - .5)
        a = R[[0, 13, 28, 40]][:, [0, 9, 18, 27]] if small else R[[0, 6, 12, 18, 24, 30, 36, 40]][:, [0, 6, 12, 18, 24, 30, 36, 54]]; low = sheet(a, True, (0, 0)); lp, lf = outward(low[0], low[1]); self.add(name, paint, np.column_stack([P, self.on(len(P), bones)]), F, T_, (lp, lf, low[2] if lf is low[1] else [x[::-1] for x in low[2]]))

    def finger(self, name, paint, bar_, K, at, r, y, width, thick, a0, a1, bones, parts=3, tint=None, slant=0.):
        """One finger of plate: overlapping, tapering lames laid round a bar. Angles in degrees, 0 to the knuckles, 90 out of the back of the hand."""
        def made(per, sec):
            rows = []
            for k in range(parts):
                for t in np.linspace(0, 1, per):
                    u = (k + t) / parts; q = math.radians(a0 + (a1 - a0) * (u + (.05 / parts if t == 1 else 0))); wd = width * (1.04 - .08 * t) * (1 - .10 * u); rr = r + thick * (.16 * (parts - 1 - k)) + thick * .30 * (1 - t); o = np.array([math.cos(q), 0, math.sin(q)])
                    rows.append([bar_ + o * (rr + thick * b) + np.array([0, y + slant * u + wd * a, 0]) for a, b in sec])
            return np.array(rows)
        hi = made(9, [(-.5, 0), (-.5, .45), (-.36, .86), (-.14, 1), (.14, 1), (.36, .86), (.5, .45), (.5, 0)]); lo = made(4, [(-.5, 0), (-.46, .66), (0, 1.06), (.46, .66), (.5, 0)]); P, F = hi.reshape(-1, 3), grid(len(hi), 8, True) + [list(range(8)), list(range((len(hi) - 1) * 8, len(hi) * 8))[::-1]]
        self.put(name, paint, (P, F), at, K, bones, tint, 0, sheet(lo, False, (1, 1)))

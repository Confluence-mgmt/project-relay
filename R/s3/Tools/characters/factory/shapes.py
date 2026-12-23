"""Mesh tools. A shape is (X, F): X has one row per point, columns 0-2 are the place, the rest are bone weights. F is a list of
faces. Everything that cuts, subdivides or grows a shape carries the weights along. Numpy only."""
import math
import numpy as np


def _corners(F):
    n = np.array([len(f) for f in F]); flat = np.concatenate([np.asarray(f, int) for f in F]); face = np.repeat(np.arange(len(F)), n)
    start = np.concatenate([[0], np.cumsum(n)[:-1]]); nxt = np.arange(len(flat)) + 1; nxt[start + n - 1] = start
    return n, flat, face, start, nxt

def subdivide(X, F, times=1):
    """Catmull-Clark on every column."""
    for _ in range(times):
        n, a, face, start, nxt = _corners(F); b = a[nxt]; N = len(X)
        key, edge = np.unique(np.minimum(a, b) * N + np.maximum(a, b), return_inverse=True); lo, hi = key // N, key % N; E = len(key)
        fp = np.zeros((len(F), X.shape[1])); np.add.at(fp, face, X[a]); fp /= n[:, None]
        cnt = np.bincount(edge, minlength=E); fs = np.zeros((E, X.shape[1])); np.add.at(fs, edge, fp[face])
        ep = (X[lo] + X[hi]) / 2; inner = cnt == 2; ep[inner] = (X[lo][inner] + X[hi][inner] + fs[inner]) / 4
        val = np.bincount(a, minlength=N); Q = np.zeros_like(X); np.add.at(Q, a, fp[face]); mid = (X[lo] + X[hi]) / 2
        R = np.zeros_like(X); np.add.at(R, lo, mid); np.add.at(R, hi, mid); ev = np.bincount(np.concatenate([lo, hi]), minlength=N).clip(1)
        k = val.clip(1)[:, None]; P = (Q / k + 2 * R / ev[:, None] + (k - 3) * X) / k
        rim = ~inner; on = np.zeros(N, bool); on[lo[rim]] = on[hi[rim]] = True; S = np.zeros_like(X); np.add.at(S, lo[rim], mid[rim]); np.add.at(S, hi[rim], mid[rim])
        c = np.bincount(np.concatenate([lo[rim], hi[rim]]), minlength=N).clip(1); P[on] = (S[on] / c[on][:, None] + X[on]) / 2
        prev = np.empty(len(a), int); prev[nxt] = np.arange(len(a))
        F = np.stack([a, N + edge, N + E + face, N + edge[prev]], 1).tolist(); X = np.concatenate([P, ep, fp])
    return X, F

def normals(X, F):
    n, a, face, start, nxt = _corners(F); P = X[:, :3]; c = np.cross(P[a], P[a[nxt]]); fn = np.zeros((len(F), 3)); np.add.at(fn, face, c)
    vn = np.zeros((len(X), 3)); np.add.at(vn, a, fn[face]); return vn / np.linalg.norm(vn, axis=1, keepdims=True).clip(1e-12)

def compact(X, F):
    used = np.unique(np.concatenate([np.asarray(f) for f in F])); new = np.full(len(X), -1); new[used] = np.arange(len(used))
    return X[used], [new[np.asarray(f)].tolist() for f in F], used

def select(X, F, ok):
    return compact(X, [f for f in F if all(ok[i] for i in f)])

def clip(X, F, field):
    """Keeps the side where field >= 0 and cuts faces on the line, so that borders are clean curves. Returns X, F, field."""
    X = np.column_stack([X, field]); rows = list(X); made = {}; out = []; s = field >= 0
    for f in F:
        k = [s[i] for i in f]
        if all(k): out.append(list(f)); continue
        if not any(k): continue
        g = []
        for i, j in zip(f, f[1:] + f[:1]):
            if s[i]: g.append(i)
            if s[i] != s[j]:
                e = (min(i, j), max(i, j))
                if e not in made:
                    t = field[e[0]] / (field[e[0]] - field[e[1]]); made[e] = len(rows); rows.append(X[e[0]] + t * (X[e[1]] - X[e[0]]))
                g.append(made[e])
        if len(g) > 2: out.append(g)
    X, out, _ = compact(np.array(rows), out); return X[:, :-1], out, X[:, -1]

def step(x, a, b):
    t = np.clip((np.asarray(x) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def grow(X, F, by, N=None):
    X = X.copy(); X[:, :3] += (normals(X, F) if N is None else N) * np.broadcast_to(np.asarray(by), len(X))[:, None]; return X

def rim(X, F, depth):
    """Closes a cloth or plate: folds the open border inwards by depth."""
    n, a, face, start, nxt = _corners(F); b = a[nxt]; have = set(zip(a.tolist(), b.tolist())); edge = [(i, j) for i, j in have if (j, i) not in have]
    N = normals(X, F); ids = sorted({i for e in edge for i in e}); new = {i: len(X) + k for k, i in enumerate(ids)}
    Y = X[ids].copy(); Y[:, :3] -= N[ids] * depth
    return np.concatenate([X, Y]), F + [[j, i, new[i], new[j]] for i, j in edge]

def noise(P, seed=0, octaves=3):
    """Soft value noise from a few turned sine waves. Smooth, cheap, same on every machine."""
    r = np.random.default_rng(seed); out = 0; amp = 1.; f = 1.
    for _ in range(octaves):
        for _ in range(5):
            d = r.normal(size=3); d *= f / np.linalg.norm(d); out = out + amp * np.sin(P @ d * 2 * math.pi + r.uniform(0, 6.28)) / 2.2
        amp *= .5; f *= 2.1
    return out / 1.75

def join(shapes):
    X = np.concatenate([s[0] for s in shapes]); F = []; k = 0
    for x, f in shapes: F += [[i + k for i in q] for q in f]; k += len(x)
    return X, F

# ---- built shapes, place columns only ------------------------------------------------------------------------------------------
def lathe(profile, a0=0., a1=360., n=32, squash=(1, 1), power=2.):
    """Turns (x, r) points round the x axis. power above 2 makes the section boxy. Angle 0 is +z."""
    full = abs(a1 - a0) >= 360; th = np.radians(np.linspace(a0, a1, n, endpoint=not full)); c, s = np.cos(th), np.sin(th)
    k = (np.abs(c) ** power + np.abs(s) ** power) ** (-1 / power); P = np.array([[(x, r * s_ * k_ * squash[0], r * c_ * k_ * squash[1]) for c_, s_, k_ in zip(c, s, k)] for x, r in profile])
    m = len(profile); F = [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(m - 1) for j in range(n if full else n - 1)]
    return P.reshape(-1, 3), F

def block(size, at=(0, 0, 0), taper=(1, 1), edge=.2, turn=None, cuts=1):
    """A box with rounded edges, ready for subdivision. taper scales y and z at the +x end."""
    e = 1 - edge; g = [-1, -e, e, 1]; idx = {}; P = []; F = []
    def p(i, j, k):
        if (i, j, k) not in idx: idx[i, j, k] = len(P); P.append((g[i], g[j], g[k]))
        return idx[i, j, k]
    for ax in range(3):
        for side in (0, 3):
            for a in range(3):
                for b in range(3):
                    q = []
                    for u, w in ((a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1)): t = [u, w]; t.insert(ax, side); q.append(p(*t))
                    F.append(q if (side == 3) == (ax != 1) else q[::-1])
    P = np.array(P); t = (P[:, 0] + 1) / 2; P[:, 1] *= 1 + t * (taper[0] - 1); P[:, 2] *= 1 + t * (taper[1] - 1); P = P * np.asarray(size) / 2
    if turn is not None: P = P @ np.asarray(turn).T
    P, F = subdivide(P + np.asarray(at), F, cuts); return P, F

def rot(axis, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); i, j = {"x": (1, 2), "y": (2, 0), "z": (0, 1)}[axis]
    m = np.eye(3); m[i, i] = m[j, j] = c; m[i, j] = -s; m[j, i] = s; return m

def sweep(path, side, width, thick, section, twist=None):
    """A strip along a path. section: (across, up) points from -1 to 1. width and thick: one number per path point."""
    path = np.asarray(path); T = np.gradient(path, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); P = []
    for i, (p, t) in enumerate(zip(path, T)):
        s = np.asarray(side if np.ndim(side) == 1 else side[i], float); s = s - t * (s @ t); s /= np.linalg.norm(s) + 1e-9; u = np.cross(t, s)
        if twist is not None: c, d = math.cos(twist[i]), math.sin(twist[i]); s, u = s * c + u * d, u * c - s * d
        P += [p + s * a * width[i] + u * b * thick[i] for a, b in section]
    m = len(section); n = len(path); F = [[i * m + j, (i + 1) * m + j, (i + 1) * m + (j + 1) % m, i * m + (j + 1) % m] for i in range(n - 1) for j in range(m)]
    F += [list(range(m)), list(range((n - 1) * m, n * m))[::-1]]; return np.array(P), F

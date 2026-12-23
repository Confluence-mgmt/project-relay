"""The tools Mira is made with: cloth, tubes and turned pieces laid out on a grid. Each is made twice from the same rule: a fine one that is painted and baked,
and a light one for the game, so that no reducer touches an edge the eye follows. Metres."""
import math
import numpy as np
from factory.shapes import *
from heroes.jinwoo import outward, strip

def soft(S, rows=0, cols=0, wrap=False):
    """Smooths a grid of points along its rows and columns. Open borders stay."""
    S = np.array(S, float)
    for _ in range(rows): S[1:-1] = .25 * S[:-2] + .5 * S[1:-1] + .25 * S[2:]
    for _ in range(cols):
        if wrap: S = .25 * np.roll(S, 1, 1) + .5 * S + .25 * np.roll(S, -1, 1)
        else: S[:, 1:-1] = .25 * S[:, :-2] + .5 * S[:, 1:-1] + .25 * S[:, 2:]
    return S

def finer(S, n, m, wrap=False):
    """The same grid with n rows and m columns, any number of values a point."""
    S = np.asarray(S, float); a = np.linspace(0, len(S) - 1, n); i = np.minimum(a.astype(int), len(S) - 2); f = (a - i)[:, None, None]; S = S[i] * (1 - f) + S[i + 1] * f
    if wrap: S = np.concatenate([S, S[:, :1]], 1); b = np.linspace(0, S.shape[1] - 1, m, endpoint=False)
    else: b = np.linspace(0, S.shape[1] - 1, m)
    j = np.minimum(b.astype(int), S.shape[1] - 2); g = (b - j)[None, :, None]; return S[:, j] * (1 - g) + S[:, j + 1] * g

def grid(n, m, wrap=False): return [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m if wrap else m - 1)]

def slopes(S, wrap=False):
    """Which way every point of a grid looks."""
    if wrap: E = np.concatenate([S[:, -1:], S, S[:, :1]], 1); b = (E[:, 2:] - E[:, :-2])
    else: b = np.gradient(S, axis=1)
    N = np.cross(b, np.gradient(S, axis=0)); return N / np.linalg.norm(N, axis=2, keepdims=True).clip(1e-9)

def pick(n, k): return np.unique(np.linspace(0, n - 1, k).round().astype(int))

def cloth(S, thick, rows, cols, wrap=False, away=None):
    """A cloth with an outside, an inside and an edge: (points, faces, light version, which points are inside). S: its outside as a grid. rows, cols: how many the light one keeps.
    away: a place, or one for every row, that the outside looks away from."""
    n, m, _ = S.shape; N = slopes(S, wrap); mid = S.mean((0, 1)) if away is None else np.asarray(away, float); mid = mid[:, None] if mid.ndim == 2 else mid
    if (N * (S - mid)).sum() < 0: N = -N
    def made(A, B):
        n, m, _ = A.shape; P = np.concatenate([A.reshape(-1, 3), B.reshape(-1, 3)]); k = n * m; F = grid(n, m, wrap); U = []; a = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(A, axis=0), axis=2).mean(1))]); w_ = np.linalg.norm(np.roll(A, -1, 1) - A, axis=2).mean(0); b = np.concatenate([[0], np.cumsum(w_)])
        for i in range(n - 1):
            for j in range(m if wrap else m - 1): U.append(np.array([(b[j], a[i]), (b[j + 1], a[i]), (b[j + 1], a[i + 1]), (b[j], a[i + 1])]))
        q = P[F[0]]; want = (A - B)[0, 0]
        if np.cross(q[1] - q[0], q[2] - q[0]) @ want < 0: F = [f[::-1] for f in F]; U = [u[::-1] for u in U]
        G = F + [[i + k for i in f[::-1]] for f in F]; V = U + [u[::-1] + [b[-1] + .05, 0] for u in U]; run = 0.; have = {(f[i], f[(i + 1) % 4]) for f in F for i in range(4)}
        for i, j in sorted((i, j) for i, j in have if (j, i) not in have): L = np.linalg.norm(P[i] - P[j]); G.append([j, i, i + k, j + k]); V.append(np.array([(run + L, -.10), (run, -.10), (run, -.10 - thick), (run + L, -.10 - thick)])); run += L + .01
        return P, G, V
    fine = made(S, S - N * thick); r = pick(n, rows); c = np.linspace(0, m, cols, endpoint=False).astype(int) if wrap else pick(m, cols); T = S - N * thick; up = N[r][:, c] * .004; low = made(S[r][:, c] + up, T[r][:, c] + up); return fine[0], fine[1], low, np.arange(2 * n * m) >= n * m, r, c

def tube(path, side, wide, high, closed=False, keep=None, m=14, light=5, relief=None):
    """A tube along a path. side: where its width lies, one for all or one for each point. keep: which points of the path the light version has, or how many.
    relief(s, a): how much of its radius there is at length s and angle a."""
    path = np.asarray(path, float); n = len(path); side = np.broadcast_to(np.asarray(side, float), path.shape); T = np.roll(path, -1, 0) - np.roll(path, 1, 0) if closed else np.gradient(path, axis=0); T = T / np.linalg.norm(T, axis=1, keepdims=True); s = side - T * (side * T).sum(1, keepdims=True); s = s / np.linalg.norm(s, axis=1, keepdims=True).clip(1e-9); u = np.cross(T, s); wide, high = np.broadcast_to(wide, n), np.broadcast_to(high, n)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]); a = np.linspace(0, 2 * math.pi, m, endpoint=False); k = np.ones((n, m)) if relief is None else relief(L[:, None], a[None])
    R = path[:, None] + s[:, None] * (np.cos(a) * k * wide[:, None])[..., None] + u[:, None] * (np.sin(a) * k * high[:, None])[..., None]; P = R.reshape(-1, 3); F = grid(n, m, True) + ([[(n - 1) * m + j, (n - 1) * m + (j + 1) % m, (j + 1) % m, j] for j in range(m)] if closed else [list(range(m))[::-1], list(range((n - 1) * m, n * m))])
    keep = pick(n, keep) if isinstance(keep, int) else np.arange(n) if keep is None else np.asarray(keep); keep = keep[:-1] if closed and keep[-1] == n - 1 and keep[0] == 0 else keep; b = np.linspace(0, 2 * math.pi, light, endpoint=False) + math.pi / light; r = path[keep][:, None] + s[keep][:, None] * (np.cos(b) * wide[keep][:, None])[..., None] * 1.06 + u[keep][:, None] * (np.sin(b) * high[keep][:, None])[..., None] * 1.06
    if closed: r = np.concatenate([r, r[:1]])
    P, F = outward(P, F); return P, F, strip(r, (0, 0) if closed else (1, 1)), k.ravel(), np.repeat(L, m), np.tile(a, n)

def turned(prof, n=24, light=10, squash=(1, 1)):
    """A turned piece round the x axis from (x, r) points: fine and light."""
    prof = [(x, max(r, .0006)) for x, r in prof]; P, F = lathe(prof, n=n, squash=squash); F = F + [list(range(n))[::-1], list(range((len(prof) - 1) * n, len(prof) * n))]; Q, _ = lathe(prof, n=light, squash=squash); P, F = outward(P, F); P, F = subdivide(P, F); return P, F, strip(Q.reshape(len(prof), light, 3), (0, 0))

def plait(r):
    """The relief of a braid of three strands, seen from every side: (length, angle) to a share of its radius."""
    def f(s, a):
        x = np.sin(a); q = s / (1.75 * r) - .62 * np.abs(x) + .5 * (x > 0); b = np.abs(np.sin(math.pi * q)) ** .55; mid = 1 - np.exp(-(x / .16) ** 2) * .8; return .74 + .30 * b * mid
    return f

"""The tools Sable is cut with. Every sheet and every crystal is made twice from the same rule: a fine one that is painted and baked, and a light one
for the game with the same straight outline. Numbers in metres, she faces -y."""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from factory.human import neighbours, smooth
from factory.shapes import *
from factory.shapes import _corners
from factory.skeleton import axis_angle

def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def frame(x, up):
    """Columns: x as given, up as near as it can be, and across both."""
    x = unit(x); u = np.asarray(up, float); u = unit(u - x * (u @ x)); return np.stack([x, u, np.cross(x, u)], 1)
def volume(P, F): return sum(P[f[0]] @ np.cross(P[f[i]], P[f[i + 1]]) for f in F for i in range(1, len(f) - 1))
def open_edges(F): have = {(f[i], f[(i + 1) % len(f)]) for f in F for i in range(len(f))}; return [(i, j) for i, j in have if (j, i) not in have]

def curl(h, S, bends):
    """Bends the free body's open hand before anything is built on it. bends: {finger 1-5: degrees of its three joints}. Finger 1 is the thumb."""
    w = h.joint(f"wrist.{S}____head"); a, b = h.joint(f"finger2-1.{S}____head"), h.joint(f"finger5-1.{S}____head"); fwd = unit((a + b) / 2 - w); across = unit(a - b); palm = np.cross(fwd, across); tip = h.joint(f"finger1-3.{S}____tail"); palm = unit(palm * np.sign(palm @ (tip - (w + a) / 2)))
    for f, angles in bends.items():
        for j, deg in enumerate(angles, 1):
            at = h.joint(f"finger{f}-{j}.{S}____head"); d = unit(h.joint(f"finger{f}-{j}.{S}____tail") - at); R = axis_angle(np.cross(d, palm) if f > 1 else np.cross(d, unit(palm - .9 * across)), deg); k = np.zeros(len(h.v))
            for q in range(j, 4): i, x = h.weights[f"finger{f}-{q}.{S}"]; k[i] += x
            for q in range(j, 4):
                for end in ("head", "tail"): k[h.joint_ids[f"finger{f}-{q}.{S}____{end}"]] = 1.
            k[h.joint_ids[f"finger{f}-{j}.{S}____head"]] = 0; k = k.clip(0, 1)[:, None]; h.v = h.v * (1 - k) + ((h.v - at) @ R.T + at) * k
    return dict(wrist=w, fwd=fwd, across=across, palm=palm)

def tube(rows, caps=(1, 1)):
    """Closed rings of points (n, m, 3) to one closed skin, the right side out: (points, faces, corner uvs)."""
    n, m, _ = rows.shape; P = rows.reshape(-1, 3); a = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(rows, axis=0), axis=2).mean(1))]); g = np.linalg.norm(np.roll(rows, -1, 1) - rows, axis=2).max(0); b = np.concatenate([[0], np.cumsum(g)]); F = []; U = []
    for i in range(n - 1):
        for j in range(m): F.append([i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j]); U.append(np.array([(b[j], a[i]), (b[j + 1], a[i]), (b[j + 1], a[i + 1]), (b[j], a[i + 1])]))
    for on, i in zip(caps, (0, n - 1)):
        if not on: continue
        if m % 2: f = [i * m + j for j in range(m)]; q = np.array([(b[j], a[i]) for j in range(m)]); F.append(f[::-1] if i == 0 else f); U.append(q[::-1] if i == 0 else q); continue
        h_ = m // 2          # the two halves of a ring face each other: close them with small quads
        for j in range(h_ - 1): f = [i * m + j, i * m + j + 1, i * m + m - 2 - j, i * m + m - 1 - j]; F.append(f[::-1] if i == 0 else f); L = b[j] + .03; e = b[-1] + .04 + (.04 if i else 0); q = np.array([(e, b[j]), (e, b[j + 1]), (e + .012, b[j + 1]), (e + .012, b[j])]); U.append(q[::-1] if i == 0 else q)
    if volume(P - P.mean(0), F) < 0: F = [f[::-1] for f in F]; U = [u[::-1] for u in U]
    return P, F, U

def sheet(G, fine, light, thick, out):
    """A stiff cloth or plate. G(u, v) gives its upper face for two grids of numbers from 0 to 1, out says roughly where that face looks.
    Returns fine (points, faces), u, v, 1 on the upper face, and the light version."""
    def rows(n, m):
        u, v = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, m), indexing="ij"); R = G(u, v); N = np.cross(np.gradient(R, axis=0), np.gradient(R, axis=1)); N /= np.linalg.norm(N, axis=2, keepdims=True).clip(1e-9); N = N * (np.sign((N * np.asarray(out, float)).sum()) or 1); return np.concatenate([R, (R - N * thick)[:, ::-1]], 1), np.concatenate([u, u[:, ::-1]], 1), np.concatenate([v, v[:, ::-1]], 1), m
    R, u, v, m = rows(*fine); P, F, _ = tube(R); up = np.zeros(R.shape[:2]); up[:, :m] = 1; r, *_ = rows(*light); return P, F, u.ravel(), v.ravel(), up.ravel(), tube(r)

def loops(F):
    """The open borders of a mesh, each as an ordered ring of point numbers."""
    nxt = dict(open_edges(F)); out = []
    while nxt:
        st = next(iter(nxt)); ring = [st]
        while ring[-1] in nxt: ring.append(nxt.pop(ring[-1]))
        out.append(ring)
    return out

def even(path, n):
    """n points at even steps along a path of any columns."""
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path[:, :3], axis=0), axis=1))]); return np.stack([np.interp(np.linspace(0, L[-1], n), L, path[:, k]) for k in range(path.shape[1])], 1)

def cut(faces, fine=3):
    """Cut stone from flat faces (lists of points): every face its own, so that edges stay hard. Returns fine (points, faces) and the light version."""
    mid = np.concatenate(faces).mean(0); P, F, p, f_, U = [], [], [], [], []
    for k, q in enumerate(faces):
        q = np.asarray(q, float); n = np.cross(q[1] - q[0], q[2] - q[0]); q = q if n @ (q.mean(0) - mid) > 0 else q[::-1]; n = unit(np.cross(q[1] - q[0], q[2] - q[0])); e = unit(q[1] - q[0]); f_.append(list(range(len(p), len(p) + len(q)))); p += list(q); U.append(np.column_stack([(q - q[0]) @ e, (q - q[0]) @ np.cross(n, e)]) + [k % 9, k // 9]); c = q.mean(0)
        for i in range(len(q)):          # a fan of small faces, so that painted light has points to lie on
            a, b = q[i], q[(i + 1) % len(q)]; base = len(P); g = np.linspace(0, 1, fine + 1); P += [c + (a + (b - a) * y - c) * x for x in g for y in g]; w = fine + 1; F += [[base + x * w + y, base + (x + 1) * w + y, base + (x + 1) * w + y + 1, base + x * w + y + 1] for x in range(1, fine) for y in range(fine)] + [[base, base + w + y, base + w + y + 1] for y in range(fine)]
    return np.array(P), F, (np.array(p), f_, U)

def shard(k, r, span, tops, gap=.010, bite=.0, seed=0):
    """One third of a three-sided crystal that stands on z: a hard outer edge, two clean faces, and an uneven break inside."""
    g = np.random.default_rng(seed + k); a = math.radians(120 * k + 90); at = lambda d, q: np.array([math.cos(a + math.radians(d)) * q, math.sin(a + math.radians(d)) * q, 0]); o = at(0, gap); z0, z1, z2, z3 = span; rows = []
    for z, w, broken in ((z0, .05, 0), (z1, 1., 0), ((z1 + z2) / 2 + tops * .2, 1., 1), (z2 + tops, .96, 0), (z3 + tops, .06, 0)):
        inn = .16 + (.16 * g.uniform(-1, 1) if broken else 0); half = .5 * r * w; rows.append(np.array([o + at(0, r * inn * w * .5), o + at(-60, half * .97) + [0, 0, g.uniform(-1, 1) * .02 * broken], o + at(0, r * w), o + at(60, half * .97) + [0, 0, g.uniform(-1, 1) * .02 * broken]]) + [0, 0, z])
    faces = [[rows[i][j], rows[i][(j + 1) % 4], rows[i + 1][(j + 1) % 4], rows[i + 1][j]] for i in range(4) for j in range(4)]; faces = [t for q in faces for t in ([q] if abs(np.dot(np.cross(q[1] - q[0], q[2] - q[0]), q[3] - q[0])) < 1e-7 else [q[:3], [q[0], q[2], q[3]]])]; return cut(faces + [rows[0][::-1], rows[-1]])

def gem(size):
    """A small three-cornered stone, flat behind, point down. x across, z up, it looks to -y."""
    w, h, d = size; ring = lambda k, y: [np.array(p) for p in ((-w * k, y, h * .55 * k), (w * k, y, h * .55 * k), (0, y, -h * k))]; a, b, c = ring(1, 0), ring(.92, -d * .55), ring(.55, -d); return cut([a[::-1], c] + [[p[i], p[(i + 1) % 3], q[(i + 1) % 3], q[i]] for p, q in ((a, b), (b, c)) for i in range(3)], 2)

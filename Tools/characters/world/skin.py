"""Paints a thing. Every face gets its own patch in one picture, and every point of that picture knows where on the body it lies. So the strokes, chips
and cracks run on over the edges, with no seam to hide. All of it is our own: noise, light and distance to an edge. Numpy only."""
import math
import numpy as np
from factory.shapes import noise

STONE, METAL = ("stone", "dark", "pale", "shell", "floor", "hide"), ("iron", "steel", "bronze", "gold", "enamel", "heated")
PAD = 2
smooth = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def lay_out(sizes, order, side):
    """Shelves of patches. Gives the left upper corner of each, and the number of points for each metre that still fits."""
    def pack(d):
        x = y = tall = 0; at = np.zeros((len(sizes), 2), int)
        for i in order:
            w, h = np.ceil(sizes[i] * d).astype(int) + 1 + 2 * PAD
            if w > side: return None
            if x + w > side: x, y, tall = 0, y + tall, 0
            at[i] = x, y; x += w; tall = max(tall, h)
        return at if y + tall <= side else None
    lo, hi = 4., 600.
    for _ in range(14): mid = (lo + hi) / 2; lo, hi = (mid, hi) if pack(mid) is not None else (lo, mid)
    return pack(lo), lo

def paint(P, F, N, kinds, light, worn, piece, paints, side, moss=0., cracks=(), floor=None, seed=1):
    """P points, F faces, N their normals, kinds the paint of each face, light one colour for each corner, worn: is it a bevelled edge.
    Gives uv for each corner and three pictures: colour, glow, and metal with roughness."""
    n = len(F); frames, boxes = [], []; tint = [None] * n; edges = {}
    for i, f in enumerate(F):
        for a, b in zip(f, f[1:] + f[:1]): edges.setdefault((min(a, b), max(a, b)), []).append(i)
        q = P[f]; d = np.roll(q, -1, 0) - q; u = d[int((d ** 2).sum(1).argmax())]; u = u - N[i] * (u @ N[i]); u = u / max(np.linalg.norm(u), 1e-9); v = np.cross(N[i], u); c = np.stack([q @ u, q @ v], 1)
        if np.ptp(c[:, 1]) > np.ptp(c[:, 0]): u, v = v, -u; c = np.stack([q @ u, q @ v], 1)
        frames.append((u, v, c, c.min(0), q[0] @ N[i])); boxes.append(np.ptp(c, axis=0))
    sizes = np.array(boxes); names = sorted(set(kinds)); order = sorted(range(n), key=lambda i: (names.index(kinds[i]), -sizes[i][1])); at, dens = lay_out(sizes, order, side); uv = []; parts = []; cells = []
    local = {}
    for k in set(piece):                                                             # each piece has its own long axis, for grain and scratches
        q = np.unique(np.concatenate([P[F[i]] for i in range(n) if piece[i] == k]), axis=0) if False else P[sorted({v for i in np.flatnonzero(np.array(piece) == k) for v in F[i]})]; c = q.mean(0); w, V = np.linalg.eigh(np.cov((q - c).T) + np.eye(3) * 1e-9); local[k] = c, V[:, ::-1]
    base = 0
    for i, f in enumerate(F):
        u, v, c, lo, off = frames[i]; w, h = np.ceil(sizes[i] * dens).astype(int) + 1 + 2 * PAD; x0, y0 = at[i]; uv.append(np.stack([(x0 + PAD + .5 + (c[:, 0] - lo[0]) * dens) / side, 1 - (y0 + PAD + .5 + (c[:, 1] - lo[1]) * dens) / side], 1))
        X, Y = np.meshgrid(np.arange(w), np.arange(h)); a = np.stack([(X.ravel() - PAD) / dens + lo[0], (Y.ravel() - PAD) / dens + lo[1]], 1); best = np.full(len(a), -9.); L = np.zeros((len(a), 3)); corner = light[base:base + len(f)]; base += len(f)
        for t in range(1, len(f) - 1):
            T = np.stack([c[t] - c[0], c[t + 1] - c[0]], 1); D = np.linalg.det(T)
            if abs(D) < 1e-12: continue
            s = (a - c[0]) @ np.linalg.inv(T).T; bar = np.column_stack([1 - s.sum(1), s]); m = bar.min(1); k = m > best; best[k] = m[k]; b = bar[k].clip(0); b /= b.sum(1, keepdims=True); L[k] = b @ corner[[0, t, t + 1]]
        dist = np.full(len(a), 9.); up = np.zeros(len(a))
        for j, (p, r) in enumerate(zip(f, f[1:] + f[:1])):
            other = [x for x in edges[(min(p, r), max(p, r))] if x != i]
            if len(other) != 1 or N[i] @ N[other[0]] > .93: continue
            mid = P[F[other[0]]].mean(0) - P[p]
            if mid @ N[i] > 1e-6: continue                                             # an inner corner wears nothing
            A, B = c[j], c[(j + 1) % len(f)]; d = B - A; s = np.clip(((a - A) @ d) / max(d @ d, 1e-12), 0, 1); far = np.linalg.norm(a - A - s[:, None] * d, axis=1); k = far < dist; dist[k] = far[k]; up[k] = (N[i] + N[other[0]])[2] / 2
        W = a[:, :1] * u + a[:, 1:] * v + N[i] * off; z = W[:, 2]; zl, zh = P[f][:, 2].min(), P[f][:, 2].max(); o, V = local[piece[i]]; parts.append((W, (W - o) @ V, L, dist, up, np.clip((z - zl) / max(zh - zl, .02), 0, 1) if zh - zl > .02 else np.full(len(z), .6), np.full(len(z), i))); cells.append(((Y + y0) * side + X + x0).ravel())
    W, Q, L, dist, up, high, face = (np.concatenate([p[j] for p in parts]) for j in range(7)); cells = np.concatenate(cells); kind = np.array([names.index(k) for k in kinds])[face]; is_ = lambda *k: np.isin(kind, [names.index(x) for x in k if x in names]); nz = N[face][:, 2]; bevel = np.array(worn)[face]
    q = Q + np.random.default_rng(seed).normal(size=(max(piece) + 1, 3))[np.array(piece)[face]] * 9; broad, mid, fine = noise(q * 1.7, 1, 2), noise(q * 5.5, 2, 3), noise(q * 21, 3, 2); along = noise(q * (2.2, 26, 26), 4, 2)
    table = {k: paints[k] for k in names}; col = np.array([table[k][0] for k in names])[kind]; metal = np.array([table[k][1] for k in names], float)[kind]; rough = np.array([table[k][2] for k in names], float)[kind]; glow = np.array([table[k][3] for k in names], float)[kind]
    col = col * (1 + .10 * broad + .05 * mid)[:, None] * np.stack([1 + .07 * broad, np.ones(len(q)), 1 - .07 * broad], 1); tone = np.ones(len(q)); wide = max(.016, 1.6 / dens)
    s = is_(*STONE); tone[s] *= (1 + .13 * np.tanh(5 * mid) + .06 * np.tanh(4 * fine))[s] * (1 - .30 * smooth(fine, .62, .8))[s] * (1 - .42 * (1 - smooth(np.abs(noise(q * 2.4, 6, 3)), .012, .035)) * (~bevel))[s]
    m = is_(*METAL); tone[m] *= (.80 + .34 * smooth(high, .1, .95) + .13 * along)[m] * (1 + .28 * smooth(noise(q * (3, 60, 60), 7, 1), .72, .9))[m] * (1 - .20 * smooth(mid, .4, .8))[m]; rough[m] = np.clip(rough[m] + .16 * mid[m] + .10 * broad[m], .22, .95)
    m = is_("wood"); tone[m] *= (1 + .34 * np.tanh(3 * noise(q * (1.5, 34, 34), 8, 2)))[m]
    m = is_("leather"); tone[m] *= (1 + .25 * mid + .16 * np.tanh(3 * fine))[m]; k = m & (np.abs(dist - .028) < .007) & (np.sin(q[:, 0] * 190) > -.2); col[k] = (.30, .19, .09)
    m = is_("horn", "bone"); tone[m] *= (.80 + .30 * smooth(Q[:, 0] * 0 + fine, -.5, .5) + .16 * np.sin(q[:, 0] * 75 + 2 * mid))[m]
    m = is_("cloth"); tone[m] *= (.86 + .24 * noise(q * (1, 13, 9), 9, 2) + .22 * high)[m]
    if m.any() and "trim" in paints: k = m & (dist < .030); col[k] = paints["trim"][0]; tone[k] *= 1.05
    m = is_("scale"); g = np.stack([Q[:, 0] * 9.5, (Q[:, 1] + Q[:, 2]) * 11], 1); row = np.floor(g[:, 0]); r = np.hypot(((g[:, 1] + .5 * (row % 2)) % 1 - .5) * 1.0, (g[:, 0] % 1) - .1); tone[m] *= (.66 + .62 * (1 - smooth(r, .35, .75)) + .12 * mid)[m]
    m = is_("hide"); tone[m] *= (1 + .34 * np.tanh(2.2 * noise(q * (3.2, 15, 15), 10, 2)))[m]
    if moss: k = np.clip((nz - .35) * 1.5 + mid * .9 + broad * .5 - 1 + moss, 0, .92) * is_("stone", "pale", "shell", "dark", "floor"); k = smooth(k, .10, .42)[:, None] * .92; col = col * (1 - k) + np.array(paints["moss"][0]) * (1 + .5 * fine[:, None]) * k; rough = np.maximum(rough, k[:, 0] * .95)
    # worn edges: light where they look up, broken by chips, and bare metal under the enamel
    e = (1 - smooth(dist, wide * .5, wide * (1.5 + .8 * np.clip(mid, -.6, 1)))) * (.40 + .75 * np.clip(up + .35, 0, 1)); e = np.maximum(e, bevel * (.42 + .5 * np.clip(nz + .3, 0, 1))) * (1 - .75 * smooth(mid + .5 * fine, .25, .5)) * (1 - is_("cloth", "leather") * .7)
    bare = is_("enamel") & ((dist < wide * 2.6) | bevel) & (mid + .45 * fine > .30); col[bare] = np.array(paints["steel"][0]) * .8; metal[bare] = .7
    chip = is_(*STONE) & ((dist < wide * 3) | bevel) & (mid + .4 * fine > .42); tone[chip] *= .58
    gain = np.where(is_(*METAL), 1.25, .95)[:, None] * e[:, None]; tone *= np.where(nz < -.2, .62, 1.); tone *= .84 + .22 * high; c = col * tone[:, None] * L * (1 + gain) + e[:, None] * np.array([.030, .027, .020]) * np.where(glow > 0, 0, 1)[:, None]
    if floor is not None: c, G0 = floor(W, c, L, nz, mid, fine, is_("floor"))
    else: G0 = None
    hot = glow > 0; shine = np.zeros_like(c); f = (.62 + .30 * high + .22 * np.tanh(3 * mid) + .5 * (1 - smooth(dist, wide * .4, wide * 2.2)))[:, None]; h = col * f; shine[hot] = np.minimum(h + np.clip(f - 1.0, 0, 1) * np.array([.5, .5, .5]), 1.)[hot]; c[hot] = (h * .14 + .012)[hot]
    k = is_("heated"); heat = smooth(np.abs(Q[:, 0]) / max(np.abs(Q[k, 0]).max(), 1e-6), .25, 1.)[k, None] if k.any() else None                                     # iron that comes out of the fire, hottest at its ends
    if k.any(): shine[k] = np.array([1., .16, .012]) * heat * (1.0 + .5 * mid[k, None]) + np.array([.3, .42, .10]) * heat ** 3; c[k] *= 1 - .55 * heat
    if G0 is not None: shine = np.maximum(shine, G0)
    if len(cracks):
        near = np.full(len(W), 9.); open_ = ~hot & ~is_("cloth")
        for A, B, w in cracks:
            A, B = np.array(A), np.array(B); d = B - A; t = np.clip(((W - A) @ d) / (d @ d), 0, 1); near = np.minimum(near, np.linalg.norm(W - A - t[:, None] * d, axis=1) / w)
        near = near * (1 + .35 * mid + .25 * fine); g = (1 - smooth(near, .45, 1.))[:, None] * open_[:, None]; c = c * (1 - .85 * (1 - smooth(near, .9, 2.3))[:, None] * open_[:, None]); shine = np.maximum(shine, g * (np.array([1., .20, .015]) + np.array([0, .42, .10]) * (1 - smooth(near, .1, .6))[:, None])); rough = np.maximum(rough, g[:, 0])
    out = np.zeros((3, side * side, 3)); out[0][cells] = np.clip(c, 0, 1); out[1][cells] = np.clip(shine, 0, 1); out[2][cells] = np.stack([metal * (shine.max(1) < .1), rough, np.zeros(len(rough))], 1)
    srgb = lambda x: np.where(x <= .0031308, x * 12.92, 1.055 * np.maximum(x, 1e-9) ** (1 / 2.4) - .055); out[:2] = srgb(out[:2]); return np.concatenate(uv), *(np.round(o.reshape(side, side, 3) * 255).astype(np.uint8) for o in out), dens

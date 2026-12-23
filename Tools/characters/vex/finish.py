"""The last coat, painted straight on the finished texture, texel by texel in space. Method and the edges() finder from Braum's finish.py (T-101).
Blades: one hard light, scratches, a bright worn edge. Bone and scales: grain along the plate, pale worn rims, dark hollows. Cloth stays calm."""
import math
import numpy as np
from PIL import Image
from factory.shapes import noise, step

LIGHT = np.array([-.30, -.58, .76])                                                        # where the painted light comes from while he stands at rest

def edges(P, F, part, at, tri, sharp=36.):
    """For every texel the distance to the nearest sharp outer edge and to the nearest sharp hollow of its own piece."""
    F = np.array(F); V = P[F]; n = np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True).clip(1e-12); mid = V.mean(1)
    _, same = np.unique(np.column_stack([np.round(P * 5000), np.zeros(len(P))]), axis=0, return_inverse=True); G = same.ravel()[F]; seen = {}; kind = np.zeros(F.shape, int)
    for f in range(len(F)):
        for k in range(3):
            a, b = G[f, k], G[f, (k + 1) % 3]; key = (min(a, b), max(a, b), part[f]); seen.setdefault(key, []).append((f, k))
    for pair in seen.values():
        if len(pair) != 2: continue
        (f, i), (g, j) = pair
        if n[f] @ n[g] < math.cos(math.radians(sharp)): kind[f, i] = kind[g, j] = 1 if n[f] @ (mid[g] - mid[f]) < 0 else -1
    out, hollow = np.full(len(at), 9.), np.full(len(at), 9.)
    for k in range(3):
        a = V[tri, k]; d = V[tri, (k + 1) % 3] - a; t = np.clip(((at - a) * d).sum(1) / (d * d).sum(1).clip(1e-12), 0, 1); far = np.linalg.norm(at - a - d * t[:, None], axis=1); s = kind[tri, k]; out = np.where(s > 0, np.minimum(out, far), out); hollow = np.where(s < 0, np.minimum(hollow, far), hollow)
    return out, hollow

def finish(g):
    """g: everything gamemesh.py had in its hands at the end."""
    P, F, uv, at, tri, who, kindof, out, SIZE = [g[k] for k in ("P", "F", "uv", "at", "tri", "who", "kindof", "out", "SIZE")]; R, C = g["rc"].T
    q, mk, nm = (np.array(Image.open(f"{out}/{n}.png").convert("RGB"), float) / 255 for n in ("colour", "mask", "normal")); c = q[R, C]; col = np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); rough, metal, hgt = mk[R, C, 1], mk[R, C, 0], np.zeros(len(at))
    part = np.full(len(F), -1); part[tri] = who; far, hollow = edges(P, F, part, at, tri); fine, mid, big = noise(at * 70, 51, 2), noise(at * 19, 52, 3), noise(at * 6, 53, 2); legs = 1 - step(at[:, 2], .50, .92)          # his legs stay quiet
    FA = np.array(F); n = np.cross(P[FA[:, 1]] - P[FA[:, 0]], P[FA[:, 2]] - P[FA[:, 0]]); n /= np.linalg.norm(n, axis=1, keepdims=True).clip(1e-12); h = n[tri] @ (LIGHT / np.linalg.norm(LIGHT)); worn = lambda width, ragged: 1 - step(far + ragged * mid * width, width * .5, width)
    k = kindof == "plate"                                                                   # ---- the blades: a slanting glint, scratches along them, an edge that shines
    if k.any():
        across = at[k] @ np.array([2.3, 2.9, 1.7]); band = across - np.floor(across); glint = step(np.cos((band - .5) * 2 * math.pi), .70, .86); s = np.zeros(k.sum())
        for m, d in enumerate(([37., 11., 23.], [-19., 29., 31.])): s = np.maximum(s, step(np.sin(2 * math.pi * (at[k] @ np.array(d)) + 1.6 * mid[k]), .988, .998) * (noise(at[k] * 13, 60 + m, 1) > .40))
        e = worn(.0050, .4)[k] * .85; v = col[k] * (.80 + .55 * glint + .10 * fine[k] + .10 * big[k] + .6 * s)[:, None]; col[k] = v * (1 - e)[:, None] + np.array([.70, .77, .78]) * e[:, None]; rough[k] = np.clip(.36 + .14 * mid[k] - .10 * e, .22, .8); metal[k] = .35 + .2 * e; hgt[k] = -1.4 * s + .3 * fine[k]
    k = kindof == "bone"                                                                    # ---- bone: a fine grain, stains in the hollows, pale rims
    if k.any():
        grain = noise(at[k] * [60, 60, 150], 71, 2); e = worn(.0045, .5)[k] * .55; low = 1 - step(hollow[k], 0, .005); stain = step(big[k], .25, .8); v = col[k] * (1 + .10 * grain + .12 * mid[k] - .45 * low)[:, None] * (1 - stain[:, None] * np.array([.10, .12, .26])); col[k] = v * (1 - e)[:, None] + np.array([.86, .88, .70]) * e[:, None]; rough[k] = np.clip(.56 + .10 * grain, .35, .9); hgt[k] = .8 * grain
    k = kindof == "scale"
    if k.any(): e = worn(.0040, .5)[k] * .5 * (1 - .6 * legs[k]); shine = step(h[k], .55, .95) * .35; v = col[k] * (.90 + shine + .14 * mid[k])[:, None]; col[k] = v * (1 - e)[:, None] + np.array([.30, .52, .46]) * e[:, None]; rough[k] = np.clip(.46 + .12 * mid[k], .3, .8); hgt[k] = .5 * fine[k]
    k = kindof == "leather"
    if k.any(): e = worn(.0045, .7)[k] * .35 * (1 - .6 * legs[k]); col[k] = col[k] * (1 - e)[:, None] + np.array([.16, .19, .18]) * e[:, None]
    H = np.zeros((SIZE, SIZE)); H[R, C] = hgt; own = np.zeros((SIZE, SIZE), bool); own[R, C] = True
    for ax_, s in ((0, 1), (0, -1), (1, 1), (1, -1)): own &= np.roll(own, s, ax_)
    nm[..., 0] -= np.where(own, np.gradient(H, axis=1), 0) * .055; nm[..., 1] += np.where(own, np.gradient(H, axis=0), 0) * .055; col = col.clip(0, 1); q[R, C] = np.where(col < .0031308, col * 12.92, 1.055 * col ** (1 / 2.4) - .055); mk[R, C, 1] = rough; mk[R, C, 0] = metal
    for n_, v in (("colour", q), ("mask", mk), ("normal", nm)): Image.fromarray((v.clip(0, 1) * 255).round().astype("uint8")).save(f"{out}/{n_}.png")
    print("STEP finished by Vex's own coat", flush=True)

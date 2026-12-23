"""The last coat, painted straight on the finished texture, texel by texel in space: what makes steel look like steel and stone like stone.
Steel: dark hollows, one hard light and one thin one, beaten dents, scratches, and bevels worn bright. Stone: grain, pits, chipped pale edges
and nothing that shines. Hair and fur: single strands along their length. Cloth and enamel stay calm, so that the metal can bite."""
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
    P, F, uv, at, tri, who, kindof, sk, out, SIZE = [g[k] for k in ("P", "F", "uv", "at", "tri", "who", "kindof", "sk", "out", "SIZE")]; R, C = g["rc"].T; name = np.array([p[0] for p in g["parts"]] + [""])[who]
    q = np.array(Image.open(f"{out}/colour.png").convert("RGB"), float) / 255; mk = np.array(Image.open(f"{out}/mask.png").convert("RGB"), float) / 255; nm = np.array(Image.open(f"{out}/normal.png").convert("RGB"), float) / 255; c = q[R, C]; col = np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); rough, metal, hgt = mk[R, C, 1], mk[R, C, 0], np.zeros(len(at))
    part = np.full(len(F), -1); part[tri] = who; far, hollow = edges(P, F, part, at, tri); fine, mid_, big = noise(at * 70, 51, 2), noise(at * 19, 52, 3), noise(at * 6, 53, 2)
    FA = np.array(F); fn = np.cross(P[FA[:, 1]] - P[FA[:, 0]], P[FA[:, 2]] - P[FA[:, 0]]); vn = np.zeros((len(P), 3)); [np.add.at(vn, FA[:, k], fn) for k in range(3)]; vn /= np.linalg.norm(vn, axis=1, keepdims=True).clip(1e-12); V, U = P[FA[tri]], uv.reshape(-1, 3, 2)[tri] * SIZE - .5
    a, b, d = U[:, 0], U[:, 1], U[:, 2]; x, y = C.astype(float), (SIZE - 1 - R).astype(float); D = (b[:, 0] - a[:, 0]) * (d[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (d[:, 0] - a[:, 0]); D = np.where(np.abs(D) < 1e-9, 1, D); w1 = ((x - a[:, 0]) * (d[:, 1] - a[:, 1]) - (y - a[:, 1]) * (d[:, 0] - a[:, 0])) / D; w2 = ((b[:, 0] - a[:, 0]) * (y - a[:, 1]) - (b[:, 1] - a[:, 1]) * (x - a[:, 0])) / D
    N = vn[FA[tri, 0]] * (1 - w1 - w2)[:, None] + vn[FA[tri, 1]] * w1[:, None] + vn[FA[tri, 2]] * w2[:, None]; N /= np.linalg.norm(N, axis=1, keepdims=True).clip(1e-9); carried = np.char.startswith(name, "shield") | np.char.startswith(name, "axe"); h = N @ (LIGHT / np.linalg.norm(LIGHT))
    across = np.where(np.char.startswith(name, "axe"), at @ np.array([3.1, 1.3, 2.2]), at @ np.array([2.3, 2.9, .7])); band = across - np.floor(across); h = np.where(carried, .55 + .45 * np.cos((band - .5) * 2 * math.pi), h)          # flat things get a slanting glint instead
    legs = (1 - step(at[:, 2], .60, 1.05))*~carried                                          # his legs stay quiet: the eye belongs above the belt (gates.py, values)
    worn = lambda width, ragged: 1 - step(far + ragged * mid_ * width, width * .55, width)
    k = np.isin(kindof, ("plate", "bronze"))                                                # ---- steel and bronze
    if k.any():
        steel = (kindof == "plate")[k]; v = col[k]; hk = h[k]; dark = step(hk, -.25, .45); hard = step(hk + .03 * mid_[k], .86, .885); thin = step(hk, .70, .715) * (1 - step(hk, .745, .76)); dent = step(noise(at[k] * 26, 54, 1), .52, .75); v = v * (.42 + .72 * dark + (.75 * hard + .22 * thin) * (1 - .75 * legs[k])) * (1 - .10 * legs[k])[:, None]; v *= (1 - .30 * dent + .10 * fine[k] + .10 * big[k])[:, None]
        w3 = 2 * math.pi; scratch = np.zeros(k.sum())
        for m, (dirn, seed) in enumerate((([37., 11., 23.], 1), ([-19., 29., 31.], 2), ([9., -41., 17.], 3))): s = np.sin(w3 * (at[k] @ np.array(dirn)) + 1.6 * mid_[k]); scratch = np.maximum(scratch, step(s, .986, .998) * (noise(at[k] * 13, 60 + seed, 1) > .42))
        v = v * (1 + .9 * scratch * (1 - .7 * legs[k]))[:, None]; e = worn(.0042, .45)[k] * (.55 + .45 * step(fine[k], -.5, .3)) * (1 - .72 * legs[k]); bright = np.where(steel[:, None], [.60, .66, .74], [.98, .74, .36]); v = v * (1 - .85 * e)[:, None] + bright * (.85 * e)[:, None]; low = 1 - step(hollow[k], .0, .0065); v *= (1 - .72 * low)[:, None]
        col[k] = v; rough[k] = np.clip(.40 + .16 * mid_[k] + .20 * dent + .12 * low - .12 * e, .22, .85); metal[k] = .35 + .25 * e; hgt[k] = -1.4 * dent - 1.8 * scratch + .35 * fine[k]
    k = kindof == "granite"                                                                 # ---- stone: matte, grained, pitted, its edges knocked pale
    if k.any():
        grain, pit = noise(at[k] * 160, 71, 2), step(noise(at[k] * 48, 72, 2), .55, .80); e = 1 - step(far[k] + .007 * mid_[k] + .003 * fine[k], .0045, .0065); v = col[k] * (1 + .24 * grain + .20 * mid_[k] - .55 * pit)[:, None] * np.where(noise(at[k] * 9, 73, 1) > .45, .80, 1.)[:, None]; col[k] = v * (1 - .75 * e)[:, None] + np.array([.36, .355, .335]) * (.75 * e * (1 + .3 * grain))[:, None]; rough[k] = .96; hgt[k] = 1.2 * grain - 2.6 * pit - 1.2 * e * (fine[k] > 0)
    for kind, tone, deep, seed in (("hair", .40, .38, 81), ("fur", .42, .60, 82)):            # ---- strands: long and fine, they part and close again
        k = kindof == kind
        if not k.any(): continue
        bend = at[k] + .010 * np.stack([noise(at[k] * [9, 9, 14], seed, 1), noise(at[k] * [9, 9, 14], seed + 1, 1), 0 * at[k][:, 0]], 1); a1, a2 = noise(bend * [230, 230, 9], seed + 2, 2), noise(bend * [120, 120, 5], seed + 3, 2); gap = step(-a2, .35, .95); col[k] *= (1 + tone * a1 + .18 * a2)[:, None] * (1 - deep * gap)[:, None]; rough[k] = np.clip(.62 + .12 * a1, .4, .95); hgt[k] = 1.5 * a1 - 1.6 * gap
    k = kindof == "enamel"
    if k.any(): w_ = worn(.0050, .5)[k] * .8; col[k] = col[k] * (.72 + .36 * step(h[k], -.1, .8) + .28 * step(h[k], .90, .925))[:, None] * (1 - w_)[:, None] + np.array([.30, .34, .40]) * w_[:, None]; rough[k] = .60
    H = np.zeros((SIZE, SIZE)); H[R, C] = hgt; own = np.zeros((SIZE, SIZE), bool); own[R, C] = True
    for ax_, s in ((0, 1), (0, -1), (1, 1), (1, -1)): own &= np.roll(own, s, ax_)
    nm[..., 0] -= np.where(own, np.gradient(H, axis=1), 0) * .055; nm[..., 1] += np.where(own, np.gradient(H, axis=0), 0) * .055; col = col.clip(0, 1); q[R, C] = np.where(col < .0031308, col * 12.92, 1.055 * col ** (1 / 2.4) - .055); mk[R, C, 1] = rough; mk[R, C, 0] = metal
    for n, v in (("colour", q), ("mask", mk), ("normal", nm)): Image.fromarray((v.clip(0, 1) * 255).round().astype("uint8")).save(f"{out}/{n}.png")
    print("STEP finished by Braum's own coat", flush=True)

"""The last coat, painted straight on the finished texture, texel by texel in space: the pattern on the mantle, the cold fire in the crystal, single hairs."""
import math
import numpy as np
from PIL import Image
from factory.shapes import noise, step

def edges(P, F, part, at, tri, sharp=25.):
    """For every texel how far the nearest hard outer edge of its own piece is."""
    F = np.array(F); V = P[F]; n = np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True).clip(1e-12); _, same = np.unique(np.round(P * 5000), axis=0, return_inverse=True); G = same.ravel()[F]; seen = {}; hard = np.zeros(F.shape, bool)
    for f in range(len(F)):
        for k in range(3): a, b = sorted((G[f, k], G[f, (k + 1) % 3])); seen.setdefault((a, b, part[f]), []).append((f, k))
    for pair in seen.values():
        if len(pair) == 2 and n[pair[0][0]] @ n[pair[1][0]] < math.cos(math.radians(sharp)): hard[pair[0]] = hard[pair[1]] = True
    far = np.full(len(at), 9.)
    for k in range(3): a = V[tri, k]; d = V[tri, (k + 1) % 3] - a; t = np.clip(((at - a) * d).sum(1) / (d * d).sum(1).clip(1e-12), 0, 1); far = np.where(hard[tri, k], np.minimum(far, np.linalg.norm(at - a - d * t[:, None], axis=1)), far)
    return far, n[tri]

def finish(g):
    """g: everything gamemesh.py had in its hands at the end."""
    P, F, at, tri, who, kindof, sk, out, SIZE = [g[k] for k in ("P", "F", "at", "tri", "who", "kindof", "sk", "out", "SIZE")]; R, C = g["rc"].T; name = np.array([p[0] for p in g["parts"]] + [""])[who]; read = lambda n: np.array(Image.open(f"{out}/{n}.png").convert("RGB"), float) / 255
    q, mk, nm = read("colour"), read("mask"), read("normal"); c = q[R, C]; col = np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); rough, metal, glow = mk[R, C, 1], mk[R, C, 0], mk[R, C, 2]; hgt = np.zeros(len(at)); part = np.full(len(F), -1); part[tri] = who; far, N = edges(P, F, part, at, tri); x, y, z = at.T
    def lay(k, w, colour): w = np.clip(w, 0, 1)[:, None]; col[k] = col[k] * (1 - w) + np.asarray(colour) * w
    aa = lambda d, soft=.0014: np.clip(.5 - d / soft, 0, 1)          # a crisp line: inside where d is below 0

    k = np.char.startswith(name, "tail_mantle"); outer = (N[k] @ [0, 0, 1] * 0 + N[k][:, 0] * x[k] + N[k][:, 1] * (y[k] - .015)) > 0          # ---- the mantle
    a = np.degrees(np.arctan2(x[k], y[k] - .015)); zz = z[k]; r_ = np.hypot(x[k], y[k] - .015); arc = np.radians(a) * r_; silver, night, light = (.74, .72, .86), (.035, .018, .085), (.62, .17, .80)
    teeth = np.abs(((a / 12.) % 1) - .5) * 2; band = np.maximum(.345 - zz, 0); saw = zz - (.345 + .115 * (1 - teeth)); w = aa(saw, .003) * outer; lay(k, w * .94, night)                                           # night rises from the hem in long teeth
    lay(k, aa(np.abs(saw) - .0045, .002) * outer * .95, silver); saw2 = zz - (.375 + .30 * (1 - np.abs(((a / 24. + .5) % 1) - .5) * 2)); lay(k, aa(np.abs(saw2) - .0028, .002) * outer * .75, light)
    X, Z = np.radians(a) * .30, zz - 1.02; back = outer & (y[k] > 0) & (np.abs(a) < 70)                                                                            # the sign on her back: a prism, one ray in, three out
    tri_ = np.maximum(np.abs(X) * .866 + (Z - .16) * .5, -Z - .11) - .0; lay(k, aa(np.abs(tri_) - .0065, .002) * back * .95, night); lay(k, aa(tri_ + .0065, .002) * back * .55, (.30, .12, .55)); lay(k, aa(np.abs(tri_ + .020) - .0025, .002) * back * .9, silver)
    lay(k, aa(np.abs(X) - .0050, .002) * (Z > .17) * (Z < .40) * back * .9, (.95, .93, 1.))
    for s, cc in ((-.30, (.95, .16, .50)), (0., (.98, .68, .26)), (.30, (.20, .62, .95))): d = np.abs(X - s * (-.11 - Z)) - (.0045 + .012 * (-.11 - Z)); lay(k, aa(d, .002) * (Z < -.115) * (Z > -.36) * back * .9, cc)
    weave = noise(at[k] * [120, 120, 12], 61, 2); col[k] *= (1 + .07 * weave)[:, None]; hgt[k] = .5 * weave

    k = kindof == "crystal"                                                                                                                              # ---- crystal: dark heart, bright broken edges, fire inside
    if k.any():
        bed = noise(at[k] * [9, 9, 4], 71, 3); vein = np.abs(noise(at[k] * 11 + 3, 72, 2)); facet = .60 + .55 * np.clip(N[k] @ np.array([-.45, -.55, .70]), -1, 1); e = 1 - step(far[k] + .0015 * bed, .0015, .0060); inner = step(far[k], .004, .050); base = np.array([.52, .06, .62]) * (1 - inner[:, None]) + np.array([.95, .20, .80]) * inner[:, None]
        v = base * (facet * (1 + .30 * bed))[:, None]; crack = np.clip(1 - vein / .05, 0, 1) * .8; v = v * (1 - crack[:, None]) + np.array([1., .62, .98]) * crack[:, None]; v = v * (1 - .92 * e[:, None]) + np.array([.98, .93, 1.]) * (.92 * e[:, None]); col[k] = v; rough[k] = .16 + .10 * np.abs(bed); metal[k] = 0; glow[k] = .42 + .40 * crack + .30 * e + .16 * inner
    k = kindof == "hair"
    if k.any(): hang = 1 - step(z[k] - sk.face["hair"][2], -.05, .02); s = noise(at[k] * [210, 210, 10], 81, 2) * hang; g2 = noise(at[k] * [90, 90, 6], 82, 2) * hang; col[k] *= (1 + .26 * s + .12 * g2)[:, None] * (1 - .30 * step(-g2, .35, .95))[:, None]; hgt[k] = 1.3 * s; rough[k] = np.clip(.42 + .10 * s, .25, .9)
    k = np.isin(kindof, ("gold", "steel"))
    if k.any(): lit = np.clip(N[k] @ (np.array([-.32, -.50, .80]) / .995) * .5 + .5, 0, 1); col[k] = (np.array([.16, .13, .26]) + (np.array([.96, .94, 1.]) - [.16, .13, .26]) * step(lit, .18, .86)[:, None]) * (.62 + .38 * step(z[k], .35, .95))[:, None] * (1 + .05 * noise(at[k] * 60, 91, 2))[:, None]; metal[k] = .30; rough[k] = .34; nm[R[k], C[k]] = (.5, .5, 1.)          # silver bars are too thin to bake: painted from the way each face looks
    H = np.zeros((SIZE, SIZE)); H[R, C] = hgt; own = np.zeros((SIZE, SIZE), bool); own[R, C] = True
    for ax_, s in ((0, 1), (0, -1), (1, 1), (1, -1)): own &= np.roll(own, s, ax_)
    nm[..., 0] -= np.where(own, np.gradient(H, axis=1), 0) * .055; nm[..., 1] += np.where(own, np.gradient(H, axis=0), 0) * .055; col = col.clip(0, 1); q[R, C] = np.where(col < .0031308, col * 12.92, 1.055 * col ** (1 / 2.4) - .055); mk[R, C, 0], mk[R, C, 1], mk[R, C, 2] = metal, rough.clip(.05, 1), glow
    for n, v in (("colour", q), ("mask", mk), ("normal", nm)): Image.fromarray((v.clip(0, 1) * 255).round().astype("uint8")).save(f"{out}/{n}.png")
    print("STEP finished by Sable's own coat", flush=True)

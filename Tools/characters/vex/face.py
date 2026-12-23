"""Vex's face: long and hard, hollow cheeks, a thin mouth. Pale green eyes with slit pupils in the dark band that an adder has through its eye.
Same method as Jinwoo's face, his own planes and his own marks. Metres on a head of true size."""
import numpy as np
from factory.shapes import noise
from heroes.jinwoo_face import marks                                                      # only finds eyes, nose, lips and chin on a head

SHARP = 1.5

def sculpt(h):
    m = marks(h); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; V = h.v; body = h.verts("body"); P = V[body]; E, Y = e[2], e[1] - .014
    def push(at, by, size):
        for s in ((1, -1) if abs(at[0]) > 1e-6 else (1,)):
            k = np.exp(-((((P - np.array(at) * [s, 1, 1]) / size) ** 2).sum(1))); P[:] += k[:, None] * np.array(by) * [s, 1, 1] * SHARP
    push((.026, Y - .012, E + .018), (0, -.0030, -.0014), (.020, .03, .0070)); push((.009, Y - .014, E + .013), (0, -.0028, -.0014), (.008, .03, .007))      # a low, straight brow
    push((.012, Y - .002, E + .003), (0, .0028, 0), (.0055, .02, .009))                                                                                    # inner corner sits deep
    push((0, n[1] + .016, E - .008), (0, -.0026, 0), (.0046, .03, .020)); push((.0098, n[1] + .018, E - .016), (-.0008, .0018, 0), (.0045, .03, .016))       # a narrow, high bridge
    push((.046, Y + .012, E - .026), (.0016, -.0034, .0008), (.015, .03, .0085)); push((.040, Y + .014, E - .054), (-.0030, .0042, 0), (.015, .03, .018))    # cheekbone, a deep hollow
    push((0, l[1], l[2] + .0070), (0, -.0008, .0002), (.013, .02, .0036)); push((0, l[1], l[2] - .0080), (0, -.0012, -.0002), (.011, .02, .0042)); push((0, l[1] + .004, l[2] - .0195), (0, .0026, 0), (.013, .02, .0050))
    push((.0235, l[1] + .008, l[2] - .001), (0, .0016, -.0006), (.0045, .02, .005)); push((0, c[1], c[2] - .002), (0, -.0026, -.0014), (.013, .02, .011))
    push((.054, c[1] + .078, c[2] + .022), (.0012, 0, -.0008), (.016, .03, .017)); push((.022, c[1] + .040, c[2] - .022), (0, .002, .0060), (.030, .035, .012)); V[body] = P

def paint(P, C, m, seed=11):
    """P: place of every texel, C: its colour so far (linear, 0..1). Returns the new colour."""
    r = np.random.default_rng(seed); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; C = C.copy(); x, y, z = P.T; ax = np.abs(x); front = np.clip((e[1] + .035 - y) / .03, 0, 1) * (z > c[2] - .03)
    def tone(k, col): C[:] = C * (1 + (np.clip(k, 0, 1) * front)[:, None] * (np.array(col) - 1))
    def lay(k, col): k = np.clip(k, 0, 1)[:, None]; C[:] = C * (1 - k) + np.array(col) * k
    g = lambda dx, dz: np.exp(-dx ** 2 - dz ** 2); u = ax - e[0]; v = z - e[2]; q = noise(P * 380, 32, 2); tone(np.clip(q, 0, 1) * .22, (.84, .78, .74)); q = noise(P * 55, 33, 3); tone(np.clip(q, 0, 1) * .30, (.86, .80, .76))
    tone(g((ax - .036) / .020, (z - n[2] - .006) / .015) * .4, (1.08, .84, .76)); tone(g(x / .010, (z - n[2]) / .009) * .35, (1.08, .82, .76)); tone(np.clip((l[2] + .012 - z) / .03, 0, 1) * .5, (.82, .86, .88))
    tone(g(x / .0038, (z - e[2] + .018) / .024) * .65, (1.24, 1.22, 1.18)); tone(g((ax - .0120) / .0044, (z - e[2] + .014) / .021) * .6, (.70, .58, .54)); tone(g((ax - .049) / .015, (z - e[2] + .026) / .0065) * .65, (1.24, 1.18, 1.10)); tone(g((ax - .045) / .015, (z - e[2] + .056) / .015) * .6, (.64, .54, .52))
    tone(g((ax - .027 + (z - l[2]) * -.35) / .0026, (z - l[2] - .012) / .012) * .45, (.72, .60, .56)); tone(g((ax - .0085) / .0033, (z - n[2] + .0084) / .0023) * .95, (.28, .14, .12)); tone(g(x / .012, (z - l[2] + .0190) / .0042) * .6, (.68, .56, .52))
    # the band through the eye: from the bridge of the nose, over the lid, out to the temple in a point
    mid = .0010 + .16 * np.maximum(u, -.02); half = np.interp(u, [-.030, -.018, 0, .022, .046, .064], [.0030, .0105, .0145, .0125, .0070, .0010]); rag = .0008 * np.sin(u * 900 + 40 * v) + .0008 * noise(P * 240, 5, 2)
    band = np.clip((half + rag - np.abs(v - mid)) / .0016, 0, 1) * (u > -.031) * (u < .064) * np.clip((e[1] + .075 - y) / .02, 0, 1); lay(band * .90, (.016, .030, .030)); edge = np.clip(1 - np.abs(np.abs(v - mid) - half - .0022) / .0009, 0, 1) * (u > -.016) * (u < .050) * (v < mid) * front; lay(edge * .80, (.42, .66, .05))
    lid = .0086 - .0072 * (u / .0195) ** 2 + .0020 * (u / .0195); ins = np.abs(u) < .022
    tone(np.exp(-((v - lid - .0042) / .0012) ** 2) * ins * .6, (2.6, 2.3, 2.1)); lay(np.exp(-((v - lid - .0002) / .0017) ** 2) * ins * front * .95, (.006, .008, .008)); low = -.0082 + .0056 * (u / .0195) ** 2 + .0010 * (u / .0195); lay(np.exp(-((v - low) / .0012) ** 2) * ins * front * .8, (.008, .010, .010))
    w = np.clip(1 - (ax / .0240) ** 2, 0, 1); up = l[2] + .0078 * w ** .80 - .0014 * np.exp(-(ax / .0034) ** 2); lo = l[2] - .0098 * w ** .62; s = lambda a, b: 1 / (1 + np.exp(-a / b)); mouth = s(up - z, .0006) * s(z - lo, .0008) * (ax < .0240)
    tone(mouth * .8, (.80, .58, .56)); tone(mouth * (z > l[2]) * .5, (.76, .68, .68)); seam = l[2] - .0010 * (ax / .024) ** 2 + .0008 * (x > 0) * (ax / .024) ** 2; tone(np.exp(-((z - seam) / .0009) ** 2) * (ax < .0260) * .95, (.22, .11, .10)); tone(g((ax - .0258) / .0024, (z - l[2] + .0006) / .0021) * .7, (.48, .34, .32))
    arch = [(-.0200, .0130), (-.011, .0146), (.006, .0190), (.0155, .0205), (.0290, .0150)]; f = lambda q: np.interp(q, *zip(*arch)); th = lambda q: np.interp(q, [-.0200, -.008, .008, .018, .0285], [.0036, .0050, .0044, .0030, .0008])
    d = f(u); inside = (u > -.0204) * (u < .0290); lay(np.exp(-((v - d) / (th(u) * .85)) ** 2) * inside * front * .8, (.020, .022, .020)); near = np.nonzero(inside & (np.abs(v - d) < .010) & (front > 0))[0]; un, vn, sg = u[near], v[near], np.sign(x[near]); A = np.zeros(len(near))
    for side in (-1, 1):
        for _ in range(180): q = r.uniform(-.0195, .0255); a = f(q) + r.uniform(-1, .7) * th(q); st = np.interp(q, [-.02, -.008, .02], [1.1, .50, -.28]) + r.normal() * .14; L = r.uniform(.0048, .0082) * (1 - .35 * (q > .012)); t = np.array([np.cos(st), np.sin(st)]); k = np.clip((un - q) * t[0] + (vn - a) * t[1], 0, L); dist = np.hypot(un - q - k * t[0], vn - a - k * t[1] + 18 * k ** 2); A = np.maximum(A, (sg == side) * np.clip(1.35 - dist / (.00055 * (1 - .6 * k / L)), 0, 1) * .9)
    k = np.zeros(len(P)); k[near] = A; lay(k, (.008, .009, .009))
    scar = np.exp(-((x + .030 + .35 * (z - l[2] - .010)) / .0011) ** 2) * (z > l[2] - .012) * (z < l[2] + .034) * front; lay(scar * .6, (.74, .52, .42)); tone(np.exp(-((x + .0322 + .35 * (z - l[2] - .010)) / .0010) ** 2) * (z > l[2] - .012) * (z < l[2] + .034) * .5, (.50, .36, .32)); return C

"""Mira's face: calm and grown up, broad cheekbones, full lips, pale jade eyes in dark skin. On her brow a ring of bronze paint with a dot in it, three dots under
each eye and a line down the chin. Same method as Jinwoo's face, her own planes and marks. Metres on a head of true size."""
import numpy as np
from factory.shapes import noise
from heroes.jinwoo_face import marks                                                      # only finds eyes, nose, lips and chin on a head

SHARP = 1.0
BRONZE = (.78, .42, .13)

def sculpt(h):
    m = marks(h); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; V = h.v; body = h.verts("body"); P = V[body]; E, Y = e[2], e[1] - .014
    def push(at, by, size):
        for s in ((1, -1) if abs(at[0]) > 1e-6 else (1,)): k = np.exp(-((((P - np.array(at) * [s, 1, 1]) / size) ** 2).sum(1))); P[:] += k[:, None] * np.array(by) * [s, 1, 1] * SHARP
    push((.012, Y - .002, E + .003), (0, .0018, 0), (.0055, .02, .009)); push((.027, Y - .012, E + .019), (0, -.0022, .0004), (.019, .03, .0065)); push((.009, Y - .014, E + .013), (0, -.0010, 0), (.008, .03, .007))          # an arched, open brow
    push((0, n[1] + .016, E - .008), (0, -.0010, 0), (.0050, .03, .018)); push((.0115, n[1] + .016, E - .016), (-.0004, .0010, 0), (.0055, .03, .016))
    push((.043, Y + .012, E - .024), (.0016, -.0030, .0012), (.015, .03, .0090)); push((.040, Y + .014, E - .050), (-.0010, .0022, 0), (.014, .03, .016))          # cheekbone, hollow
    push((0, l[1], l[2] + .0070), (0, -.0016, .0004), (.014, .02, .0042)); push((0, l[1], l[2] - .0085), (0, -.0024, -.0005), (.013, .02, .0050)); push((0, l[1] + .004, l[2] - .0200), (0, .0022, 0), (.013, .02, .0050))
    push((.0240, l[1] + .008, l[2] + .0006), (0, .0012, .0006), (.0045, .02, .005)); push((0, c[1], c[2] - .001), (0, -.0012, -.0004), (.012, .02, .010))
    push((.046, c[1] + .050, c[2] + .008), (-.0012, 0, .0010), (.018, .035, .016)); push((0, c[1] + .036, c[2] - .024), (0, .002, .0045), (.026, .03, .012)); V[body] = P

def paint(P, C, m, seed=9):
    """P: place of every texel, C: its colour so far (linear, 0..1). Returns the new colour."""
    r = np.random.default_rng(seed); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; C = C.copy(); x, y, z = P.T; ax = np.abs(x); front = np.clip((e[1] + .035 - y) / .03, 0, 1) * (z > c[2] - .02)
    def tone(k, col): C[:] = C * (1 + (np.clip(k, 0, 1) * front)[:, None] * (np.array(col) - 1))
    def lay(k, col): k = np.clip(k, 0, 1)[:, None]; C[:] = C * (1 - k) + np.array(col) * k
    g = lambda dx, dz: np.exp(-dx ** 2 - dz ** 2); u = ax - e[0]; v = z - e[2]; q = noise(P * 420, 32, 2); tone(np.clip(q, 0, 1) * .12, (.84, .80, .78))
    # broad planes: warm cheeks, light on the ridge of the nose, brow, cheekbone and chin, dark beside them
    tone(g((ax - .038) / .020, (z - n[2] - .010) / .016) * .5, (1.22, .86, .74)); tone(g(x / .011, (z - n[2]) / .009) * .35, (1.18, .96, .86)); tone(g(ax / .050, (z - e[2] - .045) / .026) * .55, (1.24, 1.18, 1.10))
    tone(g(x / .0040, (z - e[2] + .018) / .024) * .7, (1.42, 1.36, 1.28)); tone(g((ax - .0125) / .0046, (z - e[2] + .014) / .020) * .5, (.70, .60, .58)); tone(g((ax - .048) / .015, (z - e[2] + .023) / .0070) * .8, (1.46, 1.36, 1.24)); tone(g((ax - .046) / .014, (z - e[2] + .054) / .014) * .5, (.70, .60, .60)); tone(g(x / .011, (z - c[2] - .002) / .008) * .5, (1.26, 1.20, 1.12))
    tone(g(x / .0032, (z - l[2] - .0200) / .006) * .5, (.76, .66, .64)); tone(g(x / .012, (z - l[2] + .0200) / .0042) * .55, (.68, .56, .54)); tone(g((ax - .0090) / .0034, (z - n[2] + .0082) / .0024) * .9, (.26, .16, .14))
    # eyes: a dark line along the upper lid that runs out, jade powder over it
    lid = .0092 - .0075 * (u / .0195) ** 2 + .0024 * (u / .0195); ins = (u > -.021) * (u < .0235)
    lay(g((u - .004) / .016, (v - .0140) / .0040) * front * .62, (.050, .300, .210)); tone(np.exp(-((v - lid - .0044) / .0011) ** 2) * ins * .6, (.46, .40, .40)); wing = .0021 + .0018 * np.clip(u / .02, 0, 1); lay(np.exp(-((v - lid - .0002) / wing) ** 2 * 1.2) * (u > -.020) * (u < .0275) * front * .95, (.010, .006, .007)); low = -.0086 + .0058 * (u / .0195) ** 2 + .0018 * (u / .0195); lay(np.exp(-((v - low) / .0013) ** 2) * (u > -.015) * (u < .023) * front * .75, (.016, .008, .008))
    # lips: full, deep rose, a light on the lower one
    w = np.clip(1 - (ax / .0245) ** 2, 0, 1); up = l[2] + .0112 * w ** .80 - .0020 * np.exp(-(ax / .0032) ** 2); lo = l[2] - .0140 * w ** .62; s = lambda a, b: 1 / (1 + np.exp(-a / b)); mouth = s(up - z, .0005) * s(z - lo, .0007) * (ax < .0245)
    lay(mouth * front * .72, (.290, .070, .070)); tone(mouth * (z > l[2]) * .5, (.66, .56, .58)); tone(g(x / .010, (z - l[2] + .0068) / .0026) * .8, (1.60, 1.50, 1.46)); seam = l[2] - .0006 * (ax / .023) ** 2 + .0010 * (ax / .0245) ** 4; tone(np.exp(-((z - seam) / .0008) ** 2) * (ax < .0260) * .95, (.20, .10, .10))
    # brows: single hairs along an open arch
    arch = [(-.0190, .0132), (-.010, .0176), (.006, .0236), (.0155, .0248), (.0290, .0180)]; f = lambda q: np.interp(q, *zip(*arch)); th = lambda q: np.interp(q, [-.0190, -.008, .008, .018, .0285], [.0034, .0048, .0040, .0028, .0008])
    mid = f(u); inside = (u > -.0192) * (u < .0290); lay(np.exp(-((v - mid) / (th(u) * .85)) ** 2) * inside * front * .75, (.024, .012, .010)); near = np.nonzero(inside & (np.abs(v - mid) < .009) & (front > 0))[0]; un, vn, sg = u[near], v[near], np.sign(x[near]); A = np.zeros(len(near))
    for side in (-1, 1):
        for _ in range(210): q = r.uniform(-.0182, .0262); a = f(q) + r.uniform(-1, .7) * th(q); st = np.interp(q, [-.02, -.008, .02], [1.2, .60, -.30]) + r.normal() * .14; L = r.uniform(.0045, .0075); d = np.array([np.cos(st), np.sin(st)]); t = np.clip((un - q) * d[0] + (vn - a) * d[1], 0, L); dist = np.hypot(un - q - t * d[0], vn - a - t * d[1] + 18 * t ** 2); A = np.maximum(A, (sg == side) * np.clip(1.35 - dist / (.00052 * (1 - .6 * t / L)), 0, 1) * .9)
    k = np.zeros(len(P)); k[near] = A; lay(k, (.014, .007, .006))
    # her marks in bronze paint
    ink = lambda d, w: np.clip(1.3 - np.abs(d) / w, 0, 1); cz = e[2] + .0420; ring = np.hypot(x, z - cz); lay(ink(ring - .0092, .0019) * front, BRONZE); lay(ink(ring, .0034) * front, BRONZE)
    for q, (du, dv, s) in enumerate(((-.006, -.0215, .0024), (.0035, -.0235, .0028), (.0135, -.0215, .0024))): lay(ink(np.hypot(u - du, v - dv), s) * front, BRONZE)
    lay(ink(x, .0017) * (z < l[2] - .0215) * (z > c[2] - .012) * front, BRONZE)
    # the hairline: skin gets darker where the rows of hair begin
    q = P - m["hair"]; az = np.degrees(np.arctan2(np.abs(q[:, 0]), -q[:, 1])); k = q[:, 2] - hairline(az); lay(np.clip((k + .006) / .010, 0, 1) * (z > c[2]) * .92, (.030, .015, .014)); return C

def hairline(az):
    """Height over the middle of the head where her hair begins, by degrees from the front."""
    return np.interp(np.abs(az), [0, 30, 55, 75, 95, 125, 180], [.055, .052, .038, .010, -.003, -.046, -.066])

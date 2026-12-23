"""Jinwoo's face. sculpt() pushes planes into the free head with soft brushes set from its own landmarks. paint() draws on the finished
texture, point by point in space: lids, lips, brow hairs, hairline. All sizes are metres on a head of true size."""
import numpy as np
from factory.human import DATA


def marks(h):
    """Where things are on this head. x is his left, -y is forward."""
    V = h.v[h.verts("body")]; e = h.joint("eye.L____head"); mid = V[np.abs(V[:, 0]) < .006]; band = lambda a, b: mid[(mid[:, 2] > a) & (mid[:, 2] < b)]
    nose = (q := band(e[2] - .060, e[2] - .025))[q[:, 1].argmin()]; seam = []
    for t in ("upperlip", "lowerlip"):                                                     # the free head's own lip shapes tell where its lips are
        q = np.array([[float(k) for k in line.split()] for line in open(f"{DATA}/targets/mouth/mouth-{t}-volume-incr.target") if line[:1].isdigit()]); w = np.linalg.norm(q[:, 1:], axis=1); k = (w > .4 * w.max()); seam.append(h.v[q[k, 0].astype(int)].mean(0))
    lip = np.array([0, 0, (seam[0][2] + seam[1][2]) / 2]); front = band(lip[2] - .008, lip[2] + .008)[:, 1].min(); chin = (q := band(lip[2] - .060, lip[2] - .025))[q[:, 1].argmin()]
    return dict(eye=e, nose=nose, lip=np.array([0, front, lip[2]]), chin=chin)

def sculpt(h):
    m = marks(h); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; V = h.v; body = h.verts("body"); P = V[body]
    def push(at, by, size):
        """Moves the skin near a place, on both sides, falling off softly. size: reach in x, y, z."""
        for s in ((1, -1) if abs(at[0]) > 1e-6 else (1,)):
            k = np.exp(-((((P - np.array(at) * [s, 1, 1]) / size) ** 2).sum(1))); P[:] += k[:, None] * np.array(by) * [s, 1, 1]
    E, Y = e[2], e[1] - .014
    push((.026, Y - .012, E + .019), (0, -.0022, -.0006), (.020, .03, .0070)); push((.010, Y - .014, E + .015), (0, -.0022, -.0010), (.009, .03, .007))       # brow ridge, heavier inside
    push((.012, Y - .002, E + .003), (0, .0026, 0), (.0055, .02, .009))                                                                                       # inner corner sits deep
    push((0, n[1] + .016, E - .006), (0, -.0022, 0), (.0050, .03, .018)); push((.0100, n[1] + .018, E - .016), (-.0008, .0016, 0), (.0045, .03, .016))          # bridge up, its sides down
    push((.046, Y + .012, E - .026), (.0014, -.0022, .0006), (.015, .03, .0085)); push((.040, Y + .014, E - .054), (-.0012, .0026, 0), (.014, .03, .016))          # cheekbone, hollow below
    push((.0045, l[1], l[2] + .0200), (0, -.0008, 0), (.0022, .015, .007)); push((0, l[1], l[2] + .0200), (0, .0010, 0), (.0028, .015, .007))                       # philtrum: two ridges, one groove
    push((0, l[1], l[2] + .0078), (0, -.0010, .0004), (.014, .02, .0040)); push((0, l[1], l[2] - .0085), (0, -.0016, -.0004), (.012, .02, .0045)); push((0, l[1] + .004, l[2] - .0200), (0, .0026, 0), (.014, .02, .0055))   # lips, fold under them
    push((.0235, l[1] + .008, l[2] - .001), (0, .0016, -.0008), (.0045, .02, .005))                                                                            # mouth corners set
    push((.010, c[1], c[2] - .002), (.0006, -.0022, -.0004), (.010, .02, .011)); push((.040, c[1] + .045, c[2] + .002), (.0016, -.0006, -.0022), (.017, .035, .012))      # chin, jaw edge
    push((.056, c[1] + .078, c[2] + .022), (.0022, 0, -.0014), (.016, .03, .017)); push((.022, c[1] + .040, c[2] - .022), (0, .002, .0060), (.030, .035, .012)); push((0, c[1] + .036, c[2] - .024), (0, .002, .0060), (.022, .03, .012))   # jaw corner, clear step to the neck
    V[body] = P

def _curve(x, pts): xs, zs = zip(*pts); return np.interp(x, xs, zs)

def paint(P, C, m, seed=4):
    """P: place of every texel, C: its colour so far (linear, 0..1). Returns the new colour."""
    r = np.random.default_rng(seed); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; C = C.copy(); x, y, z = P.T; ax = np.abs(x); front = np.clip((e[1] + .035 - y) / .03, 0, 1) * (z > c[2] - .02)
    def tone(k, col): C[:] = C * (1 + (np.clip(k, 0, 1) * front)[:, None] * (np.array(col) - 1))
    def lay(k, col): k = np.clip(k, 0, 1)[:, None]; C[:] = C * (1 - k) + np.array(col) * k
    g = lambda dx, dz: np.exp(-dx ** 2 - dz ** 2); u = ax - e[0]; v = z - e[2]
    tone(g(ax / .070, (z - e[2] - .050) / .030) * .5, (1.10, 1.08, 1.02)); tone(g((ax - .036) / .022, (z - n[2] - .004) / .016) * .5, (1.10, .84, .78)); tone(g(x / .012, (z - n[2]) / .010) * .4, (1.08, .82, .76)); tone(np.clip((l[2] + .010 - z) / .03, 0, 1) * .5, (.86, .87, .90))      # light brow, warm middle, cool jaw
    tone(g(x / .0042, (z - e[2] + .018) / .024) * .6, (1.22, 1.20, 1.16)); tone(g((ax - .0125) / .0045, (z - e[2] + .014) / .020) * .55, (.74, .62, .58))                                         # light on the bridge, shade beside it
    tone(g((ax - .050) / .015, (z - e[2] + .025) / .007) * .5, (1.18, 1.14, 1.08)); tone(g((ax - .046) / .016, (z - e[2] + .056) / .014) * .45, (.76, .64, .60))                                    # cheekbone and hollow
    tone(g(x / .0030, (z - l[2] - .0200) / .006) * .6, (.76, .62, .58)); tone(g(x / .012, (z - l[2] + .0198) / .0042) * .65, (.70, .56, .52)); tone(g((ax - .0085) / .0035, (z - n[2] + .0085) / .0024) * .95, (.30, .16, .14))      # philtrum, under the lip, nostrils
    tone(g((ax - .027 + (z - l[2]) * -.35) / .0028, (z - l[2] - .012) / .012) * .35, (.78, .66, .62)); tone(g((ax - .0045) / .0022, (z - e[2] - .017) / .0085) * .45, (.72, .58, .54))                      # line from nose to mouth, frown lines
    # lids: a crease, a soft dark edge, light on the brow bone
    lid = .0090 - .0075 * (u / .0195) ** 2 + .0010 * (u / .0195); ins = np.abs(u) < .022
    tone(np.exp(-((v - lid - .0040) / .0011) ** 2) * ins * .75, (.52, .36, .32)); tone(np.exp(-((v - lid - .0004) / .0017) ** 2) * ins * .85, (.30, .19, .17)); tone(np.exp(-((v + .0078 - .0055 * (u / .0195) ** 2) / .0013) ** 2) * ins * .45, (.62, .44, .40)); tone(g(u / .020, (v + .0135) / .0040) * .25, (.82, .70, .70)); tone(g((u - .010) / .016, (v - .0195) / .0035) * .35, (1.16, 1.12, 1.06))
    # lips
    w = np.clip(1 - (ax / .0245) ** 2, 0, 1); up = l[2] + .0108 * w ** .75 - .0020 * np.exp(-(ax / .0035) ** 2); lo = l[2] - .0128 * w ** .60; s = lambda q, a: 1 / (1 + np.exp(-q / a)); mouth = s(up - z, .0006) * s(z - lo, .0008) * (ax < .0245)
    tone(mouth * .9, (.90, .55, .53)); tone(mouth * (z > l[2]) * .55, (.76, .66, .66)); tone(g(x / .009, (z - l[2] + .0062) / .0024) * .55, (1.32, 1.30, 1.28)); seam = l[2] - .0012 * (ax / .0245) ** 2; tone(np.exp(-((z - seam) / .00085) ** 2) * (ax < .0260) * .95, (.24, .12, .11)); tone(g((ax - .0262) / .0024, (z - l[2] + .0008) / .0022) * .7, (.50, .34, .32))
    # brows: soft ground, then single hairs that grow out of the skin
    arch = [(-.0205, .0128), (-.012, .0150), (.004, .0208), (.0135, .0222), (.026, .0165)]; f = lambda q: _curve(q, arch); th = lambda q: _curve(q, [(-.0205, .0034), (-.010, .0046), (.006, .0038), (.018, .0022), (.026, .0006)])
    mid = f(u); inside = (u > -.0212) * (u < .0265); lay(np.exp(-((v - mid) / (th(u) * .85)) ** 2) * inside * front * .55, (.030, .022, .022)); near = np.nonzero(inside & (np.abs(v - mid) < .010) & (front > 0))[0]; un, vn, sg = u[near], v[near], np.sign(x[near]); A = np.zeros(len(near))
    for side in (-1, 1):
        for _ in range(170):
            q = r.uniform(-.0205, .0235); a = f(q) + r.uniform(-1, .75) * th(q); steep = np.interp(q, [-.02, -.008, .02], [1.25, .65, -.25]) + r.normal() * .16; L = r.uniform(.0050, .0085) * (1 - .35 * (q > .012)); d = np.array([np.cos(steep), np.sin(steep)]); t = np.clip((un - q) * d[0] + (vn - a) * d[1], 0, L); dist = np.hypot(un - q - t * d[0], vn - a - t * d[1] + 18 * t ** 2)
            A = np.maximum(A, (sg == side) * np.clip(1.35 - dist / (.00058 * (1 - .6 * t / L)), 0, 1) * .92)
    k = np.zeros(len(P)); k[near] = A; lay(k, (.012, .010, .012))
    # hairline: single hairs thin out over the forehead and in front of the ear
    top = m["hair"]; q = P - top; az = np.degrees(np.arctan2(np.abs(q[:, 0]), -q[:, 1])); line = np.interp(az, [0, 35, 60, 80, 100, 130, 180], [.050, .046, .026, -.004, .004, -.052, -.070]); h = q[:, 2] - line; head = z > c[2]
    streak = .5 + .5 * np.sin(az * 5.1 + 2.2 * np.sin(az * .9)) * np.sin(az * 2.3 + 1.); lay(np.clip((h + .010 + .012 * streak) / .016, 0, 1) ** 1.4 * head * .96, (.011, .011, .014)); burn = np.exp(-((az - 88) / 9) ** 2) * np.clip((h + .045) / .03, 0, 1) * (h < .01) * head; lay(burn * (.45 + .4 * streak), (.014, .013, .016)); return C

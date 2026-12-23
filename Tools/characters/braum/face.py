"""Braum's face: weathered, forty-odd winters, a broken nose and an old scar through the left brow. The helm and the beard frame it, so
the eyes, the nose and the cheekbones have to carry it. Same method as Jinwoo's face, his own planes and his own marks."""
import numpy as np
from factory.shapes import noise
from heroes.jinwoo_face import marks                                                      # only finds eyes, nose, lips and chin on a head

def sculpt(h):
    m = marks(h); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; V = h.v; body = h.verts("body"); P = V[body]
    def push(at, by, size):
        for s in ((1, -1) if abs(at[0]) > 1e-6 else (1,)):
            k = np.exp(-((((P - np.array(at) * [s, 1, 1]) / size) ** 2).sum(1))); P[:] += k[:, None] * np.array(by) * [s, 1, 1]
    E, Y = e[2], e[1] - .014
    push((.026, Y - .012, E + .018), (0, -.0045, -.0016), (.020, .03, .0075)); push((.009, Y - .014, E + .014), (0, -.0042, -.0012), (.009, .03, .008))        # heavy brow
    push((.012, Y, E + .002), (0, .0052, 0), (.007, .02, .010)); push((.026, Y - .006, E + .0135), (0, -.0030, 0), (.018, .02, .0045)); push((.028, Y + .001, E + .0085), (0, .0030, 0), (.016, .02, .0040))
    push((0, n[1] + .016, E - .012), (.0014, -.0040, 0), (.0065, .03, .010))                                                                               # the old break: a hump, a little off centre
    push((.0110, n[1] + .018, E - .020), (-.0004, .0018, 0), (.005, .03, .016)); push((.012, n[1] + .008, n[2] - .002), (.0022, -.0008, 0), (.007, .02, .008))
    push((.046, Y + .012, E - .026), (.0022, -.0040, .0004), (.016, .03, .0090)); push((.040, Y + .014, E - .056), (-.0020, .0036, 0), (.015, .03, .017))          # cheekbone, hollow
    push((.021, Y - .004, E - .017), (0, .0028, 0), (.013, .02, .005))                                                                                      # tired eyes
    push((.056, c[1] + .078, c[2] + .022), (.0050, 0, -.0014), (.018, .03, .020)); V[body] = P

def paint(P, C, m, seed=4):
    """P: place of every texel, C: its colour so far (linear, 0..1). Returns the new colour."""
    r = np.random.default_rng(seed); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; C = C.copy(); x, y, z = P.T; ax = np.abs(x); front = np.clip((e[1] + .035 - y) / .03, 0, 1) * (z > c[2] - .03)
    def tone(k, col): C[:] = C * (1 + (np.clip(k, 0, 1) * front)[:, None] * (np.array(col) - 1))
    def lay(k, col): k = np.clip(k, 0, 1)[:, None]; C[:] = C * (1 - k) + np.array(col) * k
    g = lambda dx, dz: np.exp(-dx ** 2 - dz ** 2); u = ax - e[0]; v = z - e[2]
    tone(g((ax - .038) / .022, (z - n[2] - .006) / .016) * .7, (1.10, .74, .66)); tone(g(x / .014, (z - n[2]) / .012) * .65, (1.10, .72, .62))                         # wind-burnt cheeks and nose
    tone(g(x / .0046, (z - e[2] + .016) / .022) * .6, (1.26, 1.22, 1.16)); tone(g((ax - .0135) / .0050, (z - e[2] + .014) / .022) * .65, (.68, .55, .50))
    tone(g((ax - .050) / .015, (z - e[2] + .025) / .007) * .6, (1.22, 1.16, 1.08)); tone(g((ax - .046) / .016, (z - e[2] + .052) / .014) * .5, (.70, .57, .52))
    tone(g((ax - .0095) / .0036, (z - n[2] + .0085) / .0024) * .95, (.28, .14, .12)); tone(g((ax - .029 + (z - l[2]) * -.38) / .0030, (z - l[2] - .016) / .014) * .55, (.66, .52, .48))       # nostrils, deep line from nose to beard
    for dx in (-.0052, .0044): tone(g((x - dx) / .0013, (z - e[2] - .017) / .0085) * .6, (.60, .46, .42))                                                       # frown
    for k, q in enumerate((.028, .037)): tone(np.exp(-((v - q - .0018 * np.cos(ax * 60 + k)) / .0011) ** 2) * (ax < .036) * .4, (.70, .56, .52))                     # brow lines
    for a in (-.5, -.1, .3): d = v + .001 - np.tan(a) * (u - .021); tone(np.exp(-(d / .0008) ** 2) * (u > .021) * (u < .032) * .5, (.66, .52, .48))                   # crow's feet
    q = noise(P * 60, 31, 3); tone(np.clip(q, 0, 1) * .55, (.82, .68, .62)); tone(np.clip(-q, 0, 1) * .4, (1.14, 1.12, 1.08)); tone(np.clip(noise(P * 380, 32, 2), 0, 1) * .45, (.80, .70, .66))                 # blotches and pores
    lid = .0086 - .0075 * (u / .0195) ** 2 + .0004 * (u / .0195); ins = np.abs(u) < .022
    tone(np.exp(-((v - lid - .0036) / .0013) ** 2) * ins * .8, (.48, .32, .28)); tone(np.exp(-((v - lid - .0004) / .0018) ** 2) * ins * .9, (.26, .16, .14)); tone(np.exp(-((v + .0078 - .0055 * (u / .0195) ** 2) / .0014) ** 2) * ins * .55, (.52, .34, .30)); tone(g(u / .019, (v + .0145) / .0042) * .45, (.72, .56, .56))
    w = np.clip(1 - (ax / .0245) ** 2, 0, 1); mouth = (z < l[2] + .0100 * w ** .75) * (z > l[2] - .0125 * w ** .6) * (ax < .0245); tone(mouth * .8, (.84, .52, .48)); tone(np.exp(-((z - l[2]) / .0010) ** 2) * (ax < .0260) * .95, (.22, .11, .10))
    arch = [(-.0205, .0118), (-.012, .0140), (.004, .0195), (.0135, .0205), (.027, .0140)]; f = lambda q: np.interp(q, *zip(*arch)); th = lambda q: np.interp(q, [-.0205, -.010, .006, .018, .027], [.0046, .0058, .0052, .0036, .0012])
    cut = (x > 0) * np.exp(-(((x - e[0]) - .010 - .22 * v) / .0016) ** 2)                                                                                     # the scar, over his left eye
    mid = f(u); inside = (u > -.0215) * (u < .0275); lay(np.exp(-((v - mid) / (th(u) * .85)) ** 2) * inside * front * .75 * (1 - cut), (.260, .080, .016)); near = np.nonzero(inside & (np.abs(v - mid) < .012) & (front > 0))[0]; un, vn, sg = u[near], v[near], np.sign(x[near]); A = np.zeros(len(near))
    for side in (-1, 1):
        for _ in range(190):
            q = r.uniform(-.0205, .0245); a = f(q) + r.uniform(-1, .75) * th(q); steep = np.interp(q, [-.02, -.008, .02], [1.25, .60, -.35]) + r.normal() * .22; L = r.uniform(.0055, .0095); d = np.array([np.cos(steep), np.sin(steep)]); t = np.clip((un - q) * d[0] + (vn - a) * d[1], 0, L); dist = np.hypot(un - q - t * d[0], vn - a - t * d[1] + 14 * t ** 2)
            A = np.maximum(A, (sg == side) * np.clip(1.35 - dist / (.00068 * (1 - .6 * t / L)), 0, 1) * .97)
    k = np.zeros(len(P)); k[near] = A; lay(k * (1 - cut), (.300, .100, .022)); seam = cut * (v > -.040) * (v < .034) * (np.abs(v) > .006) * front; lay(seam * .75, (.74, .44, .34)); tone((x > 0) * np.exp(-(((x - e[0]) - .0128 - .22 * v) / .0011) ** 2) * (v > -.040) * (v < .034) * (np.abs(v) > .006) * .6, (.52, .34, .30))
    stub = np.clip((n[2] - .010 - z) / .022, 0, 1) * (z > c[2] - .05) * (y < e[1] + .09) + np.clip((ax - .050) / .022, 0, 1) * (z < e[2] - .020) * (z > c[2] - .05) * (y < e[1] + .10); lay(np.clip(stub, 0, 1) * .80 * (1 - mouth), (.300, .095, .020))            # skin under the beard
    return C

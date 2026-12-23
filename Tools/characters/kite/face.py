"""Kite's face: narrow, high cheekbones, wide amber eyes, and under each eye the dark stroke that a falcon has against the glare.
Same method as Jinwoo's face, her own planes and marks. Metres on a head of true size."""
import numpy as np
from factory.shapes import noise
from heroes.jinwoo_face import marks                                                      # only finds eyes, nose, lips and chin on a head

SHARP = 1.55          # planes a little harder than life: she is seen small

def sculpt(h):
    m = marks(h); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; V = h.v; body = h.verts("body"); P = V[body]; E, Y = e[2], e[1] - .014
    def push(at, by, size):
        for s in ((1, -1) if abs(at[0]) > 1e-6 else (1,)): k = np.exp(-((((P - np.array(at) * [s, 1, 1]) / size) ** 2).sum(1))); P[:] += k[:, None] * np.array(by) * [s, 1, 1] * SHARP
    push((.012, Y - .002, E + .003), (0, .0020, 0), (.0055, .02, .009)); push((.026, Y - .012, E + .018), (0, -.0024, -.0010), (.019, .03, .0065)); push((.009, Y - .014, E + .013), (0, -.0022, -.0012), (.008, .03, .007))                    # inner corner deep, a light brow bone
    push((0, n[1] + .016, E - .006), (0, -.0016, 0), (.0042, .03, .018)); push((.0095, n[1] + .018, E - .016), (-.0008, .0014, 0), (.0045, .03, .016))          # a narrow straight bridge
    push((.044, Y + .012, E - .025), (.0010, -.0022, .0010), (.014, .03, .0080)); push((.038, Y + .014, E - .052), (-.0014, .0024, 0), (.014, .03, .016))          # cheekbone, hollow
    push((0, l[1], l[2] + .0065), (0, -.0010, .0003), (.012, .02, .0036)); push((0, l[1], l[2] - .0075), (0, -.0018, -.0003), (.011, .02, .0042)); push((0, l[1] + .004, l[2] - .0190), (0, .0024, 0), (.013, .02, .0050))
    push((.0225, l[1] + .008, l[2]), (0, .0014, .0004), (.0045, .02, .005)); push((0, c[1], c[2] - .001), (0, -.0014, -.0006), (.010, .02, .010))
    push((.044, c[1] + .050, c[2] + .006), (-.0022, .0004, .0010), (.018, .035, .016)); push((.054, c[1] + .078, c[2] + .022), (-.0014, 0, .0004), (.016, .03, .017)); push((0, c[1] + .036, c[2] - .024), (0, .002, .0050), (.026, .03, .012)); V[body] = P

def paint(P, C, m, seed=9):
    """P: place of every texel, C: its colour so far (linear, 0..1). Returns the new colour."""
    r = np.random.default_rng(seed); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; C = C.copy(); x, y, z = P.T; ax = np.abs(x); front = np.clip((e[1] + .035 - y) / .03, 0, 1) * (z > c[2] - .02)
    def tone(k, col): C[:] = C * (1 + (np.clip(k, 0, 1) * front)[:, None] * (np.array(col) - 1))
    def lay(k, col): k = np.clip(k, 0, 1)[:, None]; C[:] = C * (1 - k) + np.array(col) * k
    g = lambda dx, dz: np.exp(-dx ** 2 - dz ** 2); u = ax - e[0]; v = z - e[2]; q = noise(P * 420, 32, 2); tone(np.clip(q, 0, 1) * .16, (.86, .80, .76))
    tone(g((ax - .036) / .020, (z - n[2] - .008) / .015) * .55, (1.12, .80, .72)); tone(g(x / .010, (z - n[2]) / .009) * .35, (1.08, .84, .78)); tone(g(ax / .060, (z - e[2] - .050) / .028) * .4, (1.10, 1.07, 1.02))
    tone(g(x / .0036, (z - e[2] + .018) / .024) * .6, (1.24, 1.22, 1.18)); tone(g((ax - .0115) / .0042, (z - e[2] + .014) / .020) * .5, (.76, .64, .60)); tone(g((ax - .049) / .014, (z - e[2] + .024) / .0065) * .65, (1.24, 1.19, 1.12)); tone(g((ax - .046) / .014, (z - e[2] + .054) / .014) * .45, (.76, .64, .62))
    tone(g(x / .0030, (z - l[2] - .0190) / .006) * .5, (.80, .68, .64)); tone(g(x / .011, (z - l[2] + .0185) / .0040) * .55, (.72, .58, .54)); tone(g((ax - .0078) / .0030, (z - n[2] + .0082) / .0022) * .9, (.34, .18, .15))
    fr = r.normal(size=(150, 2)) * (.026, .011) + (0, e[2] - .024)                                                                                                     # freckles
    for fx, fz in fr: k = np.exp(-(((x - fx) ** 2 + (z - fz) ** 2) / r.uniform(.0006, .0012) ** 2)); tone(k * r.uniform(.25, .55), (.62, .46, .38))
    lid = .0092 - .0075 * (u / .0195) ** 2 + .0024 * (u / .0195); ins = (u > -.021) * (u < .0235)                                                                              # lids, and a line that runs out to a point
    tone(np.exp(-((v - lid - .0044) / .0011) ** 2) * ins * .7, (.54, .38, .34)); tone(g((u - .004) / .018, (v - .0125) / .0042) * .55, (.80, .52, .46)); wing = .0022 + .0016 * np.clip(u / .02, 0, 1); lay(np.exp(-((v - lid - .0002) / wing) ** 2 * 1.2) * (u > -.020) * (u < .0265) * front * .95, (.016, .008, .008)); low = -.0086 + .0058 * (u / .0195) ** 2 + .0018 * (u / .0195); lay(np.exp(-((v - low) / .0013) ** 2) * (u > -.015) * (u < .023) * front * .72, (.030, .014, .012))
    tone(g((u - .008) / .015, (v - .0205) / .0030) * .4, (1.18, 1.13, 1.06))
    w_ = v + .0095; cen = .0035 - .36 * (-w_) ; wid = np.interp(-w_, [0, .012, .032, .047], [.0086, .0088, .0060, .0010]); stroke = np.clip(1.25 - np.abs(u - cen + .004) / wid.clip(1e-5), 0, 1) * (w_ < .001) * (w_ > -.047); lay(stroke ** .5 * front * .96, (.026, .010, .016)); lay(np.clip(1.2 - np.abs(u - cen - .0118) / .0021, 0, 1) * (w_ < -.002) * (w_ > -.034) * front * .95, (.86, .30, .03))          # the falcon's stroke, a thin saffron line beside it
    w = np.clip(1 - (ax / .0230) ** 2, 0, 1); up = l[2] + .0100 * w ** .80 - .0022 * np.exp(-(ax / .0032) ** 2); lo = l[2] - .0122 * w ** .62; s = lambda a, b: 1 / (1 + np.exp(-a / b)); mouth = s(up - z, .0005) * s(z - lo, .0007) * (ax < .0230)
    tone(mouth * .95, (.92, .44, .42)); tone(mouth * (z > l[2]) * .5, (.74, .64, .64)); tone(g(x / .008, (z - l[2] + .0060) / .0022) * .6, (1.40, 1.36, 1.34)); seam = l[2] - .0006 * (ax / .023) ** 2; tone(np.exp(-((z - seam) / .0008) ** 2) * (ax < .0245) * .95, (.24, .10, .10)); tone(g((ax - .0248) / .0022, (z - l[2] - .0004) / .0020) * .6, (.52, .36, .34))
    arch = [(-.0195, .0112), (-.011, .0146), (.006, .0220), (.0155, .0244), (.0285, .0188)]; f = lambda q: np.interp(q, *zip(*arch)); th = lambda q: np.interp(q, [-.0190, -.008, .008, .018, .0275], [.0040, .0056, .0047, .0031, .0008])
    mid = f(u); inside = (u > -.0196) * (u < .0280); lay(np.exp(-((v - mid) / (th(u) * .85)) ** 2) * inside * front * .80, (.090, .024, .010)); near = np.nonzero(inside & (np.abs(v - mid) < .009) & (front > 0))[0]; un, vn, sg = u[near], v[near], np.sign(x[near]); A = np.zeros(len(near))
    for side in (-1, 1):
        for _ in range(230): q = r.uniform(-.0188, .0250); a = f(q) + r.uniform(-1, .7) * th(q); st = np.interp(q, [-.02, -.008, .02], [1.2, .60, -.22]) + r.normal() * .14; L = r.uniform(.0045, .0078) * (1 - .35 * (q > .012)); d = np.array([np.cos(st), np.sin(st)]); t = np.clip((un - q) * d[0] + (vn - a) * d[1], 0, L); dist = np.hypot(un - q - t * d[0], vn - a - t * d[1] + 18 * t ** 2); A = np.maximum(A, (sg == side) * np.clip(1.35 - dist / (.00052 * (1 - .6 * t / L)), 0, 1) * .9)
    k = np.zeros(len(P)); k[near] = A; lay(k, (.060, .015, .007))
    q = P - m["hair"]; az = np.degrees(np.arctan2(np.abs(q[:, 0]), -q[:, 1])); line = np.interp(az, [0, 30, 55, 75, 95, 125, 180], [.061, .057, .040, .010, -.004, -.050, -.070]) - .010; k = q[:, 2] - line; streak = .5 + .5 * np.sin(az * 5.1 + 2.2 * np.sin(az * .9)) * np.sin(az * 2.3 + 1.); lay(np.clip((k + .008 + .010 * streak) / .016, 0, 1) ** 1.4 * (z > c[2]) * .95, (.180, .036, .010)); return C

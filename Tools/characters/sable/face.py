"""Sable's face: broad cheekbones, long narrow eyes that look down at you, full lips, and the mark of the prism: a white ray falls on her left brow
and leaves the eye below as three thin coloured ones. Same method as Jinwoo's face, her own planes and marks. Metres on a head of true size."""
import numpy as np
from factory.shapes import noise
from heroes.jinwoo_face import marks                                                      # only finds eyes, nose, lips and chin on a head

SHARP = 1.35          # planes a little harder than life: she is seen small

def sculpt(h):
    m = marks(h); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; V = h.v; body = h.verts("body"); P = V[body]; E, Y = e[2], e[1] - .014
    def push(at, by, size):
        for s in ((1, -1) if abs(at[0]) > 1e-6 else (1,)): k = np.exp(-((((P - np.array(at) * [s, 1, 1]) / size) ** 2).sum(1))); P[:] += k[:, None] * np.array(by) * [s, 1, 1] * SHARP
    push((.012, Y - .002, E + .003), (0, .0016, 0), (.0055, .02, .009)); push((.027, Y - .012, E + .017), (0, -.0022, 0), (.019, .03, .0065))                       # inner corner, brow bone
    push((0, n[1] + .016, E - .006), (0, -.0014, 0), (.0050, .03, .018)); push((.0100, n[1] + .018, E - .016), (-.0004, .0010, 0), (.0045, .03, .016))
    push((.047, Y + .012, E - .023), (.0014, -.0028, .0014), (.015, .03, .0085)); push((.040, Y + .014, E - .054), (-.0018, .0030, 0), (.014, .03, .016))          # high cheekbone, hollow
    push((0, l[1], l[2] + .0070), (0, -.0016, .0004), (.013, .02, .0040)); push((0, l[1], l[2] - .0080), (0, -.0024, -.0003), (.012, .02, .0045)); push((0, l[1] + .004, l[2] - .0200), (0, .0026, 0), (.013, .02, .0050))
    push((.0235, l[1] + .008, l[2]), (0, .0016, .0002), (.0045, .02, .005)); push((0, c[1], c[2] - .001), (0, -.0012, -.0004), (.010, .02, .010))
    push((.044, c[1] + .050, c[2] + .006), (-.0016, .0004, .0010), (.018, .035, .016)); push((.056, c[1] + .078, c[2] + .022), (.0006, 0, -.0006), (.016, .03, .017)); push((0, c[1] + .036, c[2] - .024), (0, .002, .0050), (.026, .03, .012)); V[body] = P

def paint(P, C, m, seed=5):
    """P: place of every texel, C: its colour so far (linear, 0..1). Returns the new colour."""
    r = np.random.default_rng(seed); e, n, l, c = m["eye"], m["nose"], m["lip"], m["chin"]; C = C.copy(); x, y, z = P.T; ax = np.abs(x); front = np.clip((e[1] + .035 - y) / .03, 0, 1) * (z > c[2] - .02)
    def tone(k, col): C[:] = C * (1 + (np.clip(k, 0, 1) * front)[:, None] * (np.array(col) - 1))
    def lay(k, col): k = np.clip(k, 0, 1)[:, None]; C[:] = C * (1 - k) + np.array(col) * k
    g = lambda dx, dz: np.exp(-dx ** 2 - dz ** 2); u = ax - e[0]; v = z - e[2]; q = noise(P * 420, 32, 2); tone(np.clip(q, 0, 1) * .14, (.86, .80, .78))
    tone(g((ax - .038) / .020, (z - n[2] - .008) / .015) * .5, (1.16, .82, .78)); tone(g(x / .011, (z - n[2]) / .009) * .35, (1.14, .92, .88)); tone(g(ax / .055, (z - e[2] - .050) / .028) * .6, (1.22, 1.20, 1.16))          # light brow, warm cheeks
    tone(g(x / .0040, (z - e[2] + .018) / .024) * .7, (1.42, 1.40, 1.36)); tone(g((ax - .0125) / .0042, (z - e[2] + .014) / .020) * .5, (.70, .60, .60)); tone(g((ax - .050) / .014, (z - e[2] + .023) / .0065) * .8, (1.50, 1.42, 1.36)); tone(g((ax - .047) / .014, (z - e[2] + .054) / .014) * .5, (.70, .60, .62))
    tone(g(x / .0030, (z - l[2] - .0190) / .006) * .5, (.80, .70, .68)); tone(g(x / .011, (z - l[2] + .0190) / .0040) * .55, (.66, .54, .54)); tone(g((ax - .0088) / .0032, (z - n[2] + .0082) / .0022) * .9, (.34, .20, .20)); tone(g(x / .010, (z - c[2]) / .008) * .4, (1.25, 1.20, 1.16))
    lid = .0086 - .0072 * (u / .0195) ** 2 + .0026 * (u / .0195); ins = (u > -.021) * (u < .0235)
    tone(g((u - .005) / .020, (v - .0118) / .0052) * .85, (.62, .40, 1.05)); tone(np.exp(-((v - lid - .0046) / .0011) ** 2) * ins * .7, (.50, .36, .40)); wing = .0024 + .0018 * np.clip(u / .02, 0, 1); lay(np.exp(-((v - lid - .0002) / wing) ** 2 * 1.2) * (u > -.020) * (u < .0275) * front * .96, (.010, .005, .012)); low = -.0084 + .0058 * (u / .0195) ** 2 + .0022 * (u / .0195); lay(np.exp(-((v - low) / .0013) ** 2) * (u > -.015) * (u < .024) * front * .75, (.012, .006, .014))          # violet lids, a line that runs out to a point
    tone(g((u - .008) / .015, (v - .0205) / .0030) * .5, (1.35, 1.28, 1.24))
    w = np.clip(1 - (ax / .0240) ** 2, 0, 1); up = l[2] + .0112 * w ** .80 - .0024 * np.exp(-(ax / .0034) ** 2); lo = l[2] - .0138 * w ** .60; s = lambda a, b: 1 / (1 + np.exp(-a / b)); mouth = s(up - z, .0005) * s(z - lo, .0007) * (ax < .0240)
    lay(mouth * front * .80, (.200, .038, .075)); tone(mouth * (z > l[2]) * .6, (.62, .55, .60)); tone(g(x / .009, (z - l[2] + .0066) / .0024) * .8, (1.90, 1.9, 1.8)); seam = l[2] - .0004 * (ax / .023) ** 2; tone(np.exp(-((z - seam) / .0009) ** 2) * (ax < .0252) * .95, (.20, .10, .12)); tone(g((ax - .0258) / .0022, (z - l[2] - .0004) / .0020) * .6, (.52, .40, .40))
    arch = [(-.0195, .0125), (-.011, .0158), (.006, .0232), (.0165, .0258), (.0300, .0196)]; f = lambda q: np.interp(q, *zip(*arch)); th = lambda q: np.interp(q, [-.0190, -.008, .008, .018, .0290], [.0032, .0044, .0038, .0026, .0007])          # brows: dark, thin, one clean arch
    mid = f(u); inside = (u > -.0196) * (u < .0295); lay(np.exp(-((v - mid) / (th(u) * .85)) ** 2) * inside * front * .80, (.022, .012, .020)); near = np.nonzero(inside & (np.abs(v - mid) < .009) & (front > 0))[0]; un, vn, sg = u[near], v[near], np.sign(x[near]); A = np.zeros(len(near))
    for side in (-1, 1):
        for _ in range(210): q = r.uniform(-.0188, .0262); a = f(q) + r.uniform(-1, .7) * th(q); st = np.interp(q, [-.02, -.008, .02], [1.1, .55, -.25]) + r.normal() * .12; L = r.uniform(.0040, .0070) * (1 - .35 * (q > .012)); d = np.array([np.cos(st), np.sin(st)]); t = np.clip((un - q) * d[0] + (vn - a) * d[1], 0, L); dist = np.hypot(un - q - t * d[0], vn - a - t * d[1] + 18 * t ** 2); A = np.maximum(A, (sg == side) * np.clip(1.35 - dist / (.00050 * (1 - .6 * t / L)), 0, 1) * .9)
    k = np.zeros(len(P)); k[near] = A; lay(k, (.014, .008, .014))
    X = x - e[0]; line = lambda x0, z0, x1, z1, w0, w1: (lambda t: np.clip(1.35 - np.abs((X - x0) * (z1 - z0) - (v - z0) * (x1 - x0)) / np.hypot(x1 - x0, z1 - z0) / (w0 + (w1 - w0) * t.clip(0, 1)), 0, 1) * (t > 0) * (t < 1))(((X - x0) * (x1 - x0) + (v - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2))          # the mark, only on her left
    lay(line(-.0110, .066, -.0010, .0115, .0004, .0021) * front * .95, (.93, .92, .98))
    for x1, col in ((-.0070, (.95, .10, .46)), (.0060, (.98, .66, .20)), (.0190, (.12, .62, .95))): lay(line(x1 * .10, -.0125, x1, -.0520 + abs(x1 - .006) * .35, .0021, .0008) * front * .95, col)
    q = P - m["hair"]; az = np.degrees(np.arctan2(np.abs(q[:, 0]), -q[:, 1])); edge = np.interp(az, [0, 30, 55, 75, 95, 125, 180], [.064, .060, .044, .012, -.004, -.050, -.070]) - .006; k = q[:, 2] - edge; streak = .5 + .5 * np.sin(az * 5.1 + 2.2 * np.sin(az * .9)) * np.sin(az * 2.3 + 1.); lay(np.clip((k + .008 + .010 * streak) / .016, 0, 1) ** 1.4 * (z > c[2]) * .95, (.110, .095, .140)); return C

"""Skirt and sash on the hero's own cloth bones, worked out from the finished moves and baked into the clip.
Rule from T-075: front panels take 85% of the thigh's turn, side panels 60%, so no thigh comes through. On top of that every panel and tail
has weight: it lags, swings on and settles. Bodies without these bones are left alone."""
import numpy as np
from .m3 import *

SKIRT = dict(skirt_fl=("thigh_l", .85), skirt_fr=("thigh_r", .85), skirt_sl=("thigh_l", .60), skirt_sr=("thigh_r", .60), skirt_b=(None, 0))
SASH = dict(sash_a=1, sash_b=-1)            # hangs in front (+) or behind (-)
STEPS = 4                                    # small steps per given frame


def part(m, share):
    """A share of a turn."""
    return slerp(np.eye(3), m, share)
def align(a, b):
    a, b = unit(a), unit(b); n = np.cross(a, b); s = np.linalg.norm(n)
    return np.eye(3) if s < 1e-8 else axis(n/s, np.degrees(np.arctan2(s, a @ b)))


class Drape:
    """Feed it frames in order. It keeps the speed of the cloth between them. dt is in ticks."""
    def __init__(self, rig): self.rig, self.x, self.on = rig, {}, "skirt_fl1" in rig.head or "sash_a1" in rig.head
    def step(self, f, root, face, dt):
        if not self.on: return f
        D, P, h = f["D"], f["P"], self.rig.head; W = ypr(face, 0, 0); Hip = D["pelvis"]; sec = dt/30/STEPS
        def spring(key, goal, stiff, damp, drag, fall=0.):
            """A weight on a spring towards its goal, in the world, so it feels every step and turn."""
            g = root + W @ goal; p, vel = self.x.get(key, (g, v(0, 0, 0))); g0 = self.x.get(key+"!", g)
            for i in range(STEPS):
                now = g0 + (g - g0)*(i+1)/STEPS; vel = (vel + (stiff*(now - p) - v(0, 0, fall))*sec) * np.exp(-damp*sec); p = p + vel*sec
            self.x[key], self.x[key+"!"] = (p, vel), g; return W.T @ (p - root) * (1-drag) + goal*drag
        for name, (thigh, share) in SKIRT.items():
            a, b = name+"1", name+"2"
            if a not in h: continue
            back = sum(max(0., -(Hip.T @ (D["thigh_"+s] @ v(0, 0, -1)))[1]) for s in "rl")     # a leg behind him lifts the back panel
            R = (part(D[thigh] @ Hip.T, share) if thigh else part(axis(Hip @ v(1, 0, 0), -32*min(1.2, back)), 1.)) @ Hip
            o = P["pelvis"] + Hip @ (h[a] - h["pelvis"]); d = R @ (h[b] - h[a]); out = unit(R @ v(*(h[a]*v(1, 1, 0))))
            tip = spring(a, o + d*1.6, 520, 13, .25); now = tip - o; low = now @ out - d*1.6 @ out
            if low < 0: now = now - out*low              # never closer to the leg than the rule allows
            R1 = align(d, now) @ R; D[a] = R1; P[a] = o; P[b] = o + R1 @ (h[b] - h[a])
            tip = spring(b, P[b] + (R1 @ v(0, 0, -.30)), 260, 9, .15); now = tip - P[b]; low = now @ out - (R1 @ v(0, 0, -.30)) @ out
            if low < 0: now = now - out*low
            D[b] = align(R1 @ v(0, 0, -.30), now) @ R1
        for name, sx in SASH.items():
            bones = [f"{name}{i}" for i in (1, 2, 3)]
            if bones[0] not in h: continue
            o = P["pelvis"] + Hip @ (h[bones[0]] - h["pelvis"]); R = Hip; out = Hip @ v(0, sx, 0); down = v(0, 0, -1)
            for i, b in enumerate(bones):
                rest = (h[bones[i+1]] - h[b]) if i < 2 else v(0, sx*.01, -.19); L = np.linalg.norm(rest)
                hang = unit(down*(.75+.1*i) + (Hip @ unit(rest))*(.45-.1*i) + out*.10)      # cloth hangs down, whatever the hips do
                tip = spring(b, o + hang*L, (300, 190, 130)[i], (8, 6, 5)[i], (.2, .1, .05)[i]); want = tip
                for s in "rl":               # out of the legs
                    for u, w, r in (("thigh_", "calf_", .115), ("calf_", "foot_", .09)):
                        A, B = P[u+s], P[w+s]; q = np.clip((want-A) @ (B-A) / ((B-A) @ (B-A)), 0, 1); near = A + (B-A)*q; gap = want - near; dist = np.linalg.norm(gap)
                        if dist < r: want = near + unit(gap + out*.06)*r
                want[2] = max(want[2], .03); d = unit(want - o); R = align(R @ unit(rest), d) @ R; D[b] = R; P[b] = o; o = o + d*L
        return f


def bake(rig, frames, dt, loop=False, root=None, face=None):
    """All frames of a clip. A loop is run until the cloth repeats. Otherwise the cloth first comes to rest in the first pose."""
    d = Drape(rig)
    if not d.on: return frames
    n = len(frames); root = root or [v(0, 0, 0)]*n; face = face or [0.]*n; body = frames[:-1] if loop else frames
    copy = lambda f: dict(D=dict(f["D"]), P=dict(f["P"]), info=f["info"])
    if loop:
        step = (root[-1] - root[0])
        for k in range(4):
            for i, f in enumerate(body): last = d.step(copy(f), root[i] + step*k, face[i], dt)
        out = [d.step(copy(f), root[i] + step*4, face[i], dt) for i, f in enumerate(body)]; return out + [out[0]]
    for _ in range(60): d.step(copy(frames[0]), root[0], face[0], .5)
    return [d.step(copy(f), root[i], face[i], dt) for i, f in enumerate(frames)]

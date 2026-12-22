"""Running legs from footsteps. Each foot is given a place on the ground and stays exactly there until it pushes off.
So the feet cannot slide, in any direction, on any path, while the upper body does something else."""
from dataclasses import dataclass, field
import numpy as np
from .m3 import *
from .tracks import table


@dataclass
class Style:
    cycle: float = 19        # ticks for two steps. 19 fits three times in Jinwoo's Q
    duty: float = .25        # part of the cycle a foot is on the ground
    width: float = .095      # half the distance between the two foot tracks
    behind: float = -.06     # steps land this much ahead of the hips' middle
    drop: float = -.115; bob: float = .04
    hip_yaw: float = 11.; hip_roll: float = 5.; sway: float = .018
    lean: float = 13.        # hips lean into the run
    open: float = .45        # how much of the travel angle the hips turn towards. The legs do the rest
    kick: float = 1.         # how high the heel comes up


FWD_LIFT = table([(0, 0), (.03, .036), (.14, .15), (.36, .36), (.62, .27), (.86, .08), (.96, .034), (1, 0)])
FWD_PITCH = table([(0, 56), (.14, 84), (.36, 98), (.62, 42), (.86, -6), (1, -7)])
BACK_LIFT = table([(0, 0), (.03, .034), (.2, .12), (.5, .19), (.8, .10), (.96, .036), (1, 0)])
BACK_PITCH = table([(0, 4), (.25, 26), (.5, 44), (.8, 34), (1, 26)])
PROGRESS = table([(0, 0), (.03, .007), (.07, .036), (.15, .095), (.3, .235), (.5, .47), (.68, .71), (.85, .92), (.95, 1.0), (1, 1)])
FWD_STANCE = table([(0, -7), (.14, 0), (.5, 2), (.78, 26), (1, 56)])
BACK_STANCE = table([(0, 26), (.4, 6), (.8, 2), (1, 4)])


def hip_turn(travel, style):
    """Hips turn part of the way to the run. Past sideways the hero back-pedals instead of turning his back."""
    a = (travel + 180) % 360 - 180; back = abs(a) > 100
    if back: a = a - 180 if a > 0 else a + 180
    return a * style.open


class Legs:
    """path(t) root position, face(t) where the upper body is locked (degrees), travel(t) run direction from there."""
    def __init__(self, path, face, travel, style=None, phase=0.):
        self.path, self.face, self.travel, self.s, self.phase = path, face, travel, style or Style(), phase
    def open(self, t): return hip_turn(self.travel(t), self.s)
    def step(self, foot, k):
        """World place, yaw and time of step k of a foot (0 right, 1 left)."""
        s = self.s; mid = (k + foot*.5 + s.duty/2 - self.phase) * s.cycle; sx = 1 - 2*foot
        yaw = self.face(mid) + self.open(mid); go = np.radians(self.face(mid) + self.travel(mid))
        p = self.path(mid)[:2] + (ypr(yaw, 0, 0) @ v(sx*s.width, 0, 0))[:2] - s.behind * v(-np.sin(go), np.cos(go))
        return p, yaw - sx*5, mid
    def at(self, t):
        s = self.s; out = {}; ph = t / s.cycle + self.phase; op = self.open(t); f = np.cos(np.radians(self.travel(t) - op))
        w = smooth(-.75, .5, f); root, face = self.path(t)[:2], self.face(t); back = ypr(-face, 0, 0)
        for foot, name in ((0, "r"), (1, "l")):
            u = ph - foot*.5; k = int(np.floor(u + 1e-9)); u -= k; A, ya, _ = self.step(foot, k); down = u <= s.duty
            if down:
                q = u / s.duty; p, yaw, z = A, ya, 0.; pitch = w*FWD_STANCE(q) + (1-w)*BACK_STANCE(q)
            else:
                q = (u - s.duty) / (1 - s.duty); B, yb, _ = self.step(foot, k+1); e = PROGRESS(q); p = A + (B-A)*e
                yaw = ya + ((yb-ya+180) % 360 - 180) * smooth(.1, .9, q)
                z = (w*FWD_LIFT(q)*s.kick + (1-w)*BACK_LIFT(q)); pitch = w*FWD_PITCH(q) + (1-w)*BACK_PITCH(q)
                side = unit(np.append(B-A, 0)); out_ = ypr(yaw, 0, 0) @ v(1-2*foot, 0, 0)   # swing round the standing leg
                p = p + (out_ - side*(out_ @ side))[:2] * .05*np.sin(np.pi*q)
            z += max(0., -np.sin(np.radians(pitch))) * .15
            loc = back @ np.append(p - root, 0)
            out["foot_"+name] = dict(x=loc[0], y=loc[1], z=z, yaw=yaw-face, pitch=pitch, knee=op + (yaw-face-op)*.5,
                                     toe=0. if down else .55*(1-smooth(.6, 1, q))*smooth(0, .2, q), down=bool(down), step=k)
        a = 2*np.pi*(ph - s.duty/2); tr = np.radians(self.travel(t))
        out["hips"] = v(s.sway*np.cos(a), 0, s.drop - s.bob*np.cos(2*a))
        swing = s.hip_yaw * f * np.cos(a + .9); lean = s.lean * (.45 + .55*w)
        d = ypr(-op, 0, 0) @ v(-np.sin(tr), np.cos(tr), 0)         # the run direction seen from the hips
        out["hips_rot"] = v(op + swing, lean*d[1], lean*d[0]*.8 - s.hip_roll*np.cos(a))
        out["ahead"] = float(np.cos(tr)); out["bounce"] = np.cos(2*a); out["beat"] = np.cos(a); return out

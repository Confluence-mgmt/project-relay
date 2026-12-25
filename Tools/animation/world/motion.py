"""Moves for everything that is not a hero. Every ticks, speed and reach comes out of the rules in C#, nobody types them here.
A pose is a small table: a bone's turn in degrees (forward and back, sideways, round), "at" shifts the whole body, "feet" says where the feet stand.
A clip gives for each tick and bone a turn (3x3) and a place. Numpy only, no Blender."""
import math, re
from pathlib import Path
import numpy as np

SUB = 2                                         # pictures for each tick: the rules run 30 ticks a second, the moves 60 pictures
SIM = Path(__file__).resolve().parents[3] / "Game/Packages/com.relay.core/Runtime/Sim"


def rules(sim=SIM):
    """The numbers of the rules that a move needs, in ticks and metres."""
    text = {k: (Path(sim) / f).read_text() for k, f in dict(loop="Loop/Simulation.cs", lane="Lanes/LaneNumbers.cs", camp="Camps/CampNumbers.cs", smith="Smith/SmithClock.cs", smiths="Smith/SmithState.cs").items()}; second = int(re.search(r"const int TicksPerSecond = (\d+)", text["loop"]).group(1))
    def const(k, name):
        m = re.search(rf"const int {name} = ([^;]+);", text[k]); assert m, f"no {name} in the rules"; v = m.group(1).replace("Simulation.TicksPerSecond", str(second)).replace("_", ""); assert re.fullmatch(r"[\d *]+", v), (name, v); return math.prod(int(x) for x in v.split("*"))
    def row(k, name, cls):
        m = re.search(rf"static readonly {cls} {name} = new {cls}\(([^)]*)\)", text[k]); assert m, f"no {name} in the rules"; parts = [p.strip().replace("_", "") for p in m.group(1).split(",")]; return [int(p) for p in parts if re.fullmatch(r"\d+", p)]
    R = dict(second=second, windup=const("lane", "WindupTicks"), march=const("lane", "MarchMmPerSec") / 1000, kneel=const("camp", "KneelTicks"), chase=const("camp", "ChaseMmPerSec") / 1000, smith_windup=const("smith", "WindupTicks"), smith_lock=const("smith", "LockTicks"), smith_return=const("smith", "ReturnTicks"), smith_claim=const("smith", "ClaimTicks"), seals=const("smiths", "Seals"))
    for n, k in (("Melee", "fighter"), ("Ranged", "archer"), ("Ram", "ram"), ("Gate", "gate"), ("Core", "core")): v = row("lane", n, "LaneNumbers"); R[k] = dict(period=v[2], reach=v[3] / 1000, radius=v[4] / 1000, hit=R["windup"])
    for n in ("Fang", "Shell", "Ember"): v = row("camp", n, "CampNumbers"); R[n.lower()] = dict(period=v[2], reach=v[3] / 1000, hit=v[4])
    return R

def rot(axis, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); i, j = {"x": (1, 2), "y": (2, 0), "z": (0, 1)}[axis]; m = np.eye(3); m[i, i] = m[j, j] = c; m[i, j] = -s; m[j, i] = s; return m
def turn(x=0, y=0, z=0): return rot("z", z) @ rot("y", y) @ rot("x", x)
def unit(a): return np.asarray(a, float) / max(np.linalg.norm(a), 1e-9)

GRIP = .55                                      # how far behind the right hand the left one holds the hammer
def between(M, w):
    """The share w of a turn."""
    a = math.acos(min(1., max(-1., (np.trace(M) - 1) / 2)))
    if a < 1e-7: return np.eye(3)
    if a > math.pi - 1e-4: V = M + np.eye(3); x = unit(V[:, int(np.linalg.norm(V, axis=0).argmax())])
    else: x = np.array([M[2, 1] - M[1, 2], M[0, 2] - M[2, 0], M[1, 0] - M[0, 1]]) / (2 * math.sin(a))
    K = np.array([[0, -x[2], x[1]], [x[2], 0, -x[0]], [-x[1], x[0], 0]]); return np.eye(3) + math.sin(a * w) * K + (1 - math.cos(a * w)) * K @ K

class Body:
    """Bones of a finished thing, and its legs: every bone called thigh_, with its shin_ and foot_."""
    def __init__(self, Z):
        self.names = [str(n) for n in Z["names"]]; self.parent = [int(p) for p in Z["parent"]]; self.pivot = np.array(Z["pivot"], float); self.at = {n: i for i, n in enumerate(self.names)}; self.legs = [n[6:] for n in self.names if n.startswith("thigh_")]
        self.sole = {s: self.pivot[self.at[f"foot_{s}"]] for s in self.legs}; self.sockets = {str(n): (int(b), np.array(a, float)) for n, b, a in zip(Z["sockets"], Z["socket_bone"], Z["socket_at"])}
    def solve(self, pose):
        """Pose to a turn and a place for each bone. "feet": {leg: (x, y, z, toe down)} in the thing's own ground frame, as an offset from where the foot stands at rest. A leg without an entry stays on its spot, unless "loose"."""
        n = len(self.names); R = np.zeros((n, 3, 3)); T = np.zeros((n, 3)); feet = pose.get("feet", {}); size = np.ones(n)
        for i, b in enumerate(self.names):
            p = self.parent[i]; r = pose.get(b, (0, 0, 0)); local = r if np.ndim(r) == 2 else turn(*r[:3])
            if p < 0: R[i] = local; T[i] = pose.get("at", (0, 0, 0)); continue
            R[i] = R[p] @ local; T[i] = T[p] + R[p] @ (self.pivot[i] - self.pivot[p]) + (R[p] @ np.array(r[3:6]) if np.ndim(r) == 1 and len(r) > 3 else 0); size[i] = size[p] * (r[6] if np.ndim(r) == 1 and len(r) > 6 else 1)
        if "haft" in pose: self.grip(pose["haft"], pose.get("at", (0, 0, 0)), R, T)
        for s in self.legs:
            if s in pose.get("loose", ()): continue
            a, b, c = (self.at[f"{k}_{s}"] for k in ("thigh", "shin", "foot")); f = (*feet.get(s, (0, 0, 0)), 0)[:4] if len(feet.get(s, (0, 0, 0))) < 4 else feet[s]; goal = self.pivot[c] + f[:3]; hip = T[a]; u, v = self.pivot[b] - self.pivot[a], self.pivot[c] - self.pivot[b]; la, lb = np.linalg.norm(u), np.linalg.norm(v); d = goal - hip; L = np.linalg.norm(d); far = min(L, (la + lb) * .999); d = d / L; back = np.cross(u, v)[0]; side = 1 if back > 1e-6 else -1                                    # knees bend the way they are built, a straight leg bends forward
            fwd = R[self.parent[a]] @ np.array([0, 1. * (1 if back > 1e-6 else -1), 0]); fwd = unit(fwd - d * (fwd @ d)); k = np.clip((la * la + far * far - lb * lb) / (2 * la * far), -1, 1); knee = hip + d * la * k + fwd * la * math.sqrt(1 - k * k); ankle = hip + d * far
            def frame(x, hinge): x = unit(x); h = unit(hinge - x * (hinge @ x)); return np.stack([x, h, np.cross(x, h)], 1)
            h = np.cross(d, fwd) * side; R[a] = frame(knee - hip, h) @ frame(u, np.array([1., 0, 0])).T; R[b] = frame(ankle - knee, h) @ frame(v, np.array([1., 0, 0])).T; T[b] = knee; R[c] = turn(f[3], 0, pose.get("yaw", {}).get(s, 0)); T[c] = ankle
        return R, T, size
    def grip(self, haft, at, R, T):
        """Both hands on one shaft. haft: where the right hand holds it, from the spot he stands on, then how far the head points down, round and rolled, and last how much of all that counts: 0 leaves the arms as the pose has them."""
        h, w = self.at["hammer"], haft[6]; aim = turn(0, 0, haft[4]) @ turn(haft[3], haft[5], 0); R[h] = R[h] @ between(R[h].T @ aim, w); T[h] = T[h] * (1 - w) + (np.array(haft[:3]) + at) * w
        for s, k, far in (("r", -1, 0.), ("l", 1, GRIP)):
            a, b, c = (self.at[f"{n}_{s}"] for n in ("arm", "fore", "hand")); share = 1. if s == "r" else w; goal = T[c] * (1 - share) + (T[h] + R[h] @ (0, far, 0)) * share; r = R[c] @ between(R[c].T @ R[h], share); u, v = self.pivot[b] - self.pivot[a], self.pivot[c] - self.pivot[b]; la, lb = np.linalg.norm(u), np.linalg.norm(v)
            out = R[self.parent[a]] @ unit((.75 * k, .55, -.45)); bent = T[b] - T[a]; line = goal - T[a]; dist = min(np.linalg.norm(line), (la + lb) * .999); d = unit(line); pole = lambda x: unit(x - d * (x @ d)); old = pole(bent + R[a] @ (0, .02, 0)); side = unit(old * (1 - w) + pole(out) * w); q = np.clip((la * la + dist * dist - lb * lb) / (2 * la * dist), -1, 1); elbow = T[a] + d * la * q + side * la * math.sqrt(1 - q * q); end = T[a] + d * dist
            def frame(x, y): x = unit(x); y = unit(y - x * (x @ y)); return np.stack([x, y, np.cross(x, y)], 1)
            R[a] = frame(elbow - T[a], side) @ frame(u, np.array([0., 1, 0])).T; R[b] = frame(end - elbow, side) @ frame(v, np.array([0., 1, 0])).T; T[b] = elbow; T[c] = end; R[c] = r
        T[h] = T[self.at["hand_r"]]
    def points(self, Z, R, T, size=None):
        """Where the points of the thing are. R, T: one frame or many."""
        b = Z["bone"]; P = Z["points"] - self.pivot[b]; P = P[None].repeat(len(R), 0) if R.ndim == 4 else P
        if size is not None: P = P * size[..., b, None]
        return np.einsum("...pij,...pj->...pi", R[..., b, :, :], P) + T[..., b, :]

# ---- from keys to every tick ------------------------------------------------------------------------------------------------------
EASE = {"soft": lambda t: t * t * (3 - 2 * t), "fast": lambda t: t ** 2.2, "out": lambda t: 1 - (1 - t) ** 2.4, "even": lambda t: t}
def blend(a, b, t):
    """Between two poses. A bone that one of them does not name is at rest there."""
    out = {}
    for k in {*a, *b}:
        if k == "loose": out[k] = b.get(k, ()); continue
        if k == "haft": x, y = (np.array(q[k] if k in q else (*o[k][:6], 0)) for q, o in ((a, b), (b, a))); out[k] = tuple(x * (1 - t) + y * t); continue
        if k in ("feet", "yaw"): x, y = a.get(k, {}), b.get(k, {}); zero = (0, 0, 0, 0) if k == "feet" else 0; out[k] = {s: tuple(np.add(np.multiply(_pad(x.get(s, zero), 4), 1 - t), np.multiply(_pad(y.get(s, zero), 4), t))) if k == "feet" else x.get(s, 0) * (1 - t) + y.get(s, 0) * t for s in {*x, *y}}; continue
        n = max(len(a.get(k, ())), len(b.get(k, ()))); x, y = (_pad(q.get(k, ()), n, k != "at") for q in (a, b)); out[k] = tuple(np.add(np.multiply(x, 1 - t), np.multiply(y, t)))
    return out
def _pad(v, n, bone=False):
    """A bone's seventh number is its size, so what is missing there is 1 and not 0."""
    v = tuple(v); return v + (0,) * (min(n, 6) - len(v)) + ((1.,) if n > 6 and len(v) < 7 else ()) if bone else v + (0,) * (n - len(v))

def ticks(keys, length):
    """keys: (tick, pose, how it arrives). One pose for every half tick from 0 to length."""
    out = []; keys = sorted(keys, key=lambda k: k[0])
    for t in np.arange(length * SUB + 1) / SUB:
        j = max(i for i, k in enumerate(keys) if k[0] <= t); a = keys[j]; b = keys[min(j + 1, len(keys) - 1)]; out.append(blend(a[1], b[1], EASE[b[2] if len(b) > 2 else "soft"]((t - a[0]) / (b[0] - a[0]))) if b[0] > a[0] else a[1])
    return out

def play(body, poses): r = [body.solve(p) for p in poses]; return tuple(np.array([q[i] for q in r]) for i in range(3))

def step(body, leg, phase, stance, reach, lift):
    """Where a walking foot is. phase 0 to 1, stance: the share of it on the ground, reach: how far in front of the body it lands. On the ground it goes back exactly as fast as the body goes on."""
    phase %= 1
    if phase < stance: return (0, -reach + 2 * reach * phase / stance, 0, 0)
    t = (phase - stance) / (1 - stance); q = t * t * (3 - 2 * t); h = math.sin(math.pi * t) ** .8; return (0, reach - 2 * reach * q, lift * h, 38 * math.sin(math.pi * t) * (1 - t) - 18 * t * t * (1 - t) * 3)

def crumble(body, Z, first, ticks, seed=1, push=(0, .5, 0), up=1.6, sink=None, hold=(), delay=None):
    """A thing of stone does not fall over, it comes apart: from the pose 'first' every bone flies on by itself, lands, bounces once and lies. sink: the tick from which the heap goes into the ground."""
    length = ticks * SUB; sink = sink and sink * SUB; g = np.random.default_rng(seed); R0, T0, S0 = body.solve(first); n = len(R0); b = Z["bone"]; dt = 1 / 60; R = np.zeros((length + 1, n, 3, 3)); T = np.zeros((length + 1, n, 3)); P = Z["points"] - body.pivot[b]
    for i in range(n):
        q = P[b == i] * S0[i]
        if not len(q) or body.names[i] in hold: R[:, i], T[:, i] = R0[i], T0[i]; continue
        mid = (q.min(0) + q.max(0)) / 2; c = T0[i] + R0[i] @ mid; r0 = R0[i]; out = c - T0[0]; out[2] = 0; v = np.array(push, float) + unit(out + g.normal(size=3) * .05) * g.uniform(.2, .9) + g.normal(size=3) * .25; v[2] = g.uniform(.2, 1) * up; axis = unit(g.normal(size=3) + (1, 0, 0)); w = g.uniform(3, 9) * (1 if g.random() < .5 else -1); wait = delay[i] if delay is not None else 0; rest = False; hits = 0; flat = int(np.argmin(np.ptp(q, axis=0)))
        for t in range(length + 1):
            if t > wait and not rest:
                v[2] -= 9.81 * 1.5 * dt; c = c + v * dt; A = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]]); a = w * dt; r0 = (np.eye(3) + math.sin(a) * A + (1 - math.cos(a)) * A @ A) @ r0; low = c[2] + ((q - mid) @ r0.T)[:, 2].min()
                if low < 0:
                    c[2] -= low; hits += 1; v[2] = abs(v[2]) * .28; v[:2] *= .45; w *= .45; rest = hits > 3 or abs(v[2]) < .25
                    if rest: down = t
            elif rest and t <= down + 7 * SUB:                                            # it tips over until it lies on its broadest side
                a = r0[:, flat]; z = np.array([0, 0, math.copysign(1, a[2] or 1)]); ax = np.cross(a, z); s = np.linalg.norm(ax); ang = math.atan2(s, a @ z)
                if s > 1e-6: left = down + 7 * SUB - t + 1; w1 = ang / left * min(1, 2 * (t - down) / (7 * SUB) + .3) if left > 1 else ang; ax = ax / s; A = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]]); r0 = (np.eye(3) + math.sin(w1) * A + (1 - math.cos(w1)) * A @ A) @ r0
                c[2] += -(c[2] + ((q - mid) @ r0.T)[:, 2].min())
            R[t, i] = r0; T[t, i] = c - r0 @ mid - (0, 0, .012 * max(0, t - sink) if sink is not None else 0)
    return R, T, np.repeat(S0[None], length + 1, 0)

# ---- what can be measured --------------------------------------------------------------------------------------------------------
def slide(body, T, speed, ground=.012):
    """The worst slip of a foot that stands, in metres per picture, while the body walks on at speed metres per second."""
    worst = 0.
    for s in body.legs:
        i = body.at[f"foot_{s}"]; p = T[:, i]; down = p[:, 2] < body.pivot[i, 2] + ground; move = np.diff(p, axis=0) - [0, speed / (30 * SUB), 0]; k = down[1:] & down[:-1]
        if k.any(): worst = max(worst, float(np.linalg.norm(move[k][:, :2], axis=1).max()))
    return worst

"""A clip file (TOML) becomes poses. Upper body and legs are separate layers, joined at the hips."""
import hashlib, tomllib
from pathlib import Path
import numpy as np
from .m3 import *
from .rig import Rig, BODY
from .tracks import curve
from . import gait, cloth

CLIPS = Path(__file__).parent.parent / "clips"; RIG = Rig()
GROUP = dict(hips="hips", hips_rot="hips", chest_rot="chest", head_rot="head", elbow_r="hands", elbow_l="hands", fist_r="hands",
             fist_l="hands", shrug_r="chest", shrug_l="chest", back_r="hands", back_l="hands", hand_r="hands", hand_l="hands")
FLIP = dict(hips=(-1, 1, 1), hips_rot=(-1, 1, -1), chest_rot=(-1, 1, -1), head_rot=(-1, 1, -1), hand=(-1, 1, 1), guard=(-1, 1, 1))


def mirror(p):
    out = {}
    for k, val in p.items():
        base, _, side = k.rpartition("_")
        if side in ("r", "l"): k = base + ("_l" if side == "r" else "_r")
        else: base = k
        out[k] = [a*b for a, b in zip(val, FLIP[base])] if base in FLIP else val
    return out


class Body:
    """The upper layer: hips, spine, head and arms from the key poses."""
    def __init__(self, src):
        self.src = src; self.ticks = src["ticks"]; self.loop = src.get("loop", False); per = self.ticks if self.loop else None
        keys = []
        for k in sorted(src["key"], key=lambda k: k["at"]):
            p = dict(src["poses"][k["pose"]]) if "pose" in k else {}      # without a pose, only the parts it names
            if k.get("side", "r") == "l": p = mirror(p)
            p.update({a: b for a, b in k.items() if a not in ("at", "pose", "side", "arrive", "leave")})
            keys.append((k, p))
        lead = src.get("lead", {}); self.f = {}
        def track(name, val):
            ks = [(k["at"] - lead.get(GROUP[name], 0), val(k, p), k.get("arrive", "soft"), k.get("leave", "soft")) for k, p in keys
                  if "pose" in k or name in p or name.replace("hand", "guard") in p]
            if self.loop: ks.append((ks[0][0] + self.ticks, *ks[0][1:]))
            self.f[name] = curve(ks, per)
        for n, size in BODY.items(): track(n, lambda k, p, n=n, size=size: np.array(p.get(n, [0]*size if size > 1 else 0), float))
        def in_chest(k, p, s):      # hands are kept relative to the chest, so they swing on arcs with the body
            if "guard_"+s in p and ("hand_"+s not in p): return np.array(p["guard_"+s], float)
            D, P = RIG.torso(self.at(k["at"], hands=False)); return D["spine_03"].T @ (np.array(p["hand_"+s], float) - P["spine_03"])
        for s in "rl": track("hand_"+s, lambda k, p, s=s: in_chest(k, p, s))
    def at(self, t, hands=True):
        c = {n: self.f[n](t) for n in self.f if hands or not n.startswith("hand_")}
        return {n: (val if len(val) > 1 else float(val[0])) for n, val in c.items()}


def blend(a, b, w):
    if w <= 0: return a
    if w >= 1: return b
    return {k: a[k] + (b[k] - a[k]) * w for k in a}


def join(body, legs=None, feet=None, hips=1.):
    """Upper layer on running legs or on authored feet. The chest keeps its own direction whatever the legs do."""
    c = {k: (val.copy() if isinstance(val, np.ndarray) else val) for k, val in body.items()}
    if legs is not None:
        low = c["hips"]; c["hips"] = legs["hips"] + low * v(.7, .45 + .35*max(0, legs["ahead"]), .62) * hips
        turn = legs["hips_rot"] + c["hips_rot"] * v(.4, .3, .4) * hips
        room = 62.; turn[0] = c["chest_rot"][0] - room*np.tanh((c["chest_rot"][0] - turn[0]) / room * 1.05)  # a spine has limits
        c["hips_rot"] = turn; c["foot_r"], c["foot_l"] = legs["foot_r"], legs["foot_l"]
        c["chest_rot"] = c["chest_rot"] + v(0, 1.6*legs["bounce"], 1.5*legs["beat"])
    else: c["foot_r"], c["foot_l"] = feet
    D, P = RIG.torso(c)
    for s in "rl": c["hand_"+s] = P["spine_03"] + D["spine_03"] @ c["hand_"+s]
    return c


def read(name):
    """One clip file. "use" brings in the poses of another file, so every move shares one stance. Without [[feet]] he stands as it says."""
    src = tomllib.loads((CLIPS / f"{name}.toml").read_text())
    if "upper" in src:                   # the upper body of another clip, untouched. Only the legs are new
        top = read(src["upper"]); src = {**top, **src}
    if "use" in src:
        base = tomllib.loads((CLIPS / f"{src['use']}.toml").read_text()); src["poses"] = {**base.get("poses", {}), **src.get("poses", {})}
        if "feet" not in src: src["feet"] = [dict(at=0, **base["stand"][0])]
    return src


class Clip:
    def __init__(self, name, direction=None):
        self.src = read(name); self.name = self.src["name"]
        self.ticks, self.loop, self.hits = self.src["ticks"], self.src.get("loop", False), self.src.get("hits", [])
        self.body = Body(self.src); self.legs = self.feet = None; self.speed = 0.; self.direction = direction
        if direction is None and self.src["legs"] == "run": direction = 0
        if direction is not None:
            st = gait.Style(**self.src.get("style", {})); self.speed = self.src["speed"] / 30; d = np.radians(direction)
            go = v(-np.sin(d), np.cos(d), 0) * self.speed
            self.legs = gait.Legs(lambda t: go*t, lambda t: 0., lambda t: float(direction), st, self.src.get("phase", 0.)); self.go = go
        else:
            self.feet = []
            for s in "rl":
                ks = [(k["at"], np.array(k["foot_"+s], float), k.get("arrive", "soft"), k.get("leave", "soft")) for k in self.src["feet"] if "foot_"+s in k]
                self.feet.append(curve(ks, self.ticks if self.loop else None))
            self.go = v(0, 0, 0)
        self.walk = curve([(t, np.array([y], float), "line", "line") for t, y in self.src["walk"]]) if "walk" in self.src else None
        self.air = curve([(k["at"], np.array(k["body"], float), k.get("arrive", "soft"), k.get("leave", "soft")) for k in self.src["air"]]) if "air" in self.src else None
    def where(self, t):
        """How far the match has moved him since tick 0. The clip itself stays in place."""
        return v(0, float(self.walk(t)[0]), 0) if self.walk else self.go*t
    def controls(self, t):
        feet = None
        if self.feet:
            feet = [dict(zip(("x", "y", "z", "yaw", "pitch"), f(t))) for f in self.feet]
            if self.walk: [f.__setitem__("y", f["y"]-self.where(t)[1]) for f in feet]       # feet are written down as places on the ground
            for f in feet: f["knee"] = f["yaw"]*.8; f["down"] = bool(f["z"] < .004)
        return join(self.body.at(t), self.legs.at(t) if self.legs else None, feet)
    def pose(self, t): return self.lift(RIG.solve(self.controls(t)), t)
    def lift(self, f, t):
        """[[air]]: the whole body leaves the ground, turns, flips and rolls. body = [metres up, degrees turned left, flipped forward, rolled right]. It turns
        round the middle of the body, as a body in the air does. The root stays on the ground, where the game has him."""
        if self.air is None: return f
        up, turn, flip, roll = (*self.air(t), 0., 0.)[:4]; W = ypr(turn, 0, 0) @ ypr(0, flip, 0) @ ypr(0, 0, roll); mid = v(0, 0, 1.05); far = mid + v(0, 0, up); roots = ("root",); go = lambda p: W @ (p - mid) + far
        return dict(D={b: (m if b in roots else W @ m) for b, m in f["D"].items()}, P={b: (p if b in roots else go(p)) for b, p in f["P"].items()}, info={k: (go(x) if k.startswith("knuckles") else x) for k, x in f["info"].items()})
    def frames(self, per_tick=2):
        n = self.ticks*per_tick + 1          # both ends included. In a loop the last frame equals the first
        return cloth.bake(RIG, [self.pose(i/per_tick) for i in range(n)], 1/per_tick, self.loop, [self.where(i/per_tick) for i in range(n)])


STEP = 1.1                 # metres he walks at most in the 6 ticks of a windup (T-090): the full length of the _step clips


class Stepped:
    """One punch while the match moves him 0 to 1.1 metres: between the clip that stands and the clip that steps. The blend by one number that the engine makes."""
    def __init__(self, name, metres):
        a, b = Clip(name), Clip(f"{name}_step"); self.near, self.far, self.share = a, b, float(np.clip(metres/STEP, 0, 1))
        self.name, self.src, self.ticks, self.loop, self.hits, self.body = name, a.src, a.ticks, False, a.hits, a.body; self.direction, self.speed, self.go, self.air, self.legs = None, 0., v(0, 0, 0), None, None
    def where(self, t): return self.far.where(t)*self.share
    def controls(self, t): return mix(self.near.controls(t), self.far.controls(t), self.share)
    pose, lift, frames = Clip.pose, Clip.lift, Clip.frames


def mix(a, b, w):
    """Between two moves, on the controls, so hands and feet travel and no bone is torn."""
    if w >= 1: return b
    out = {}
    for k in b:
        if k.startswith("foot_"):
            p, q = a[k], b[k]; out[k] = {n: ((q if w > .5 else p).get(n) if n in ("down", "step") else p.get(n, 0) + (q.get(n, 0) - p.get(n, 0))*w) for n in set(p) | set(q)}
            if out[k].get("step") is None: out[k].pop("step", None)
        else: out[k] = a[k] + (b[k] - a[k])*w
    return out


def fit(clip, t, **marks):
    """Which tick of the clip to show on tick t of the match, when the rules put a mark somewhere else: fit(clip, t, strike=13, free=26). Straight between the marks."""
    names = [m for m in ("rise", "strike", "free") if m in clip.src]; there = [0] + [clip.src[m] for m in names] + [clip.ticks + 1]; here = [0] + [marks.get(m, clip.src[m]) for m in names]; here.append(here[-1] + 1); return float(np.interp(t, here, there))


def fingerprint(frames):
    """The same source must give the same clip. Rounded, so the last bit of a processor does not matter."""
    h = hashlib.sha256()
    for f in frames:
        for b in RIG.names: h.update((np.round(f["D"][b], 4) + 0.).astype("<f4").tobytes())
        h.update((np.round(f["P"]["pelvis"], 4) + 0.).astype("<f4").tobytes())
    return h.hexdigest()[:16]

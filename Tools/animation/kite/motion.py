"""Kite's own layer over the workshop (relay_anim): her body, a bow that bends, cape and hair with weight, and clips whose ticks come from the rules.
Nothing shared is changed. Import this module first: it chooses her body before the workshop reads one.

Five controls more than Jinwoo has:
  bow    [turned left, up, canted] in degrees, seen from herself and not from her chest: where the arrow points, and how far the upper limb leans to her right
  draw   metres the fingers are behind the resting string
  hold   1: her right hand is at the string, wherever the bow is. 0: it goes where hand_r says. Between: on its way
  snap   0: the string is in her fingers. 1: it has left them and stands straight
  wind   how far cape and hair lift from her back
The left hand is where hand_l says, and the bow turns it. The bow's own limbs give way until both halves of the string reach her fingers."""
import json, math, os, re, sys
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; REPO = HERE.parents[2]
os.environ["RELAY_ANIM_BODY"] = str(HERE / "body.toml"); sys.path.insert(0, str(HERE.parent))
from relay_anim import body, checks, clip as C, cloth, deliver, rig, show
from relay_anim.m3 import *

rig.BODY.update(bow=3, draw=1, hold=1, snap=1, wind=1); C.GROUP.update(bow="hands", draw="hands", hold="hands", snap="hands", wind="chest")
def aim(c): return axis((0, 0, 1), c[0]) @ axis((1, 0, 0), c[1]) @ axis((0, 1, 0), c[2])
def basis(a, b): a = unit(a); b = unit(b - a*(a @ b)); return np.column_stack([a, b, np.cross(a, b)])
BEND = 62.                               # degrees the wrist of the string hand bends at most
MID = dict(l=-85., r=95.)                # the middle of what each forearm turns through, degrees
LIMBS = ("bow", "bow_up1", "bow_up2", "bow_lo1", "bow_lo2", "string_up", "string_lo")

class Rig(rig.Rig):
    def __init__(self, path):
        super().__init__(path); b = json.loads(Path(path).read_text())["bow"]; g = {k: np.array(x) for k, x in b.items()}; self.g = g; self.B0, self.H0 = basis(g["along"], g["up"]), basis(g["hand_along"], g["hand_up"]); self.side = np.cross(unit(g["along"]), unit(g["up"])); half = np.linalg.norm(g["nock"] - self.head["string_up"]); self.pulls = np.linspace(0, .62, 63); self.bends = []
        for p in self.pulls:                                     # how far the limbs bend for a pull: until the string, which never gets longer, reaches the hand
            lo, hi = 0., 80.
            for _ in range(30): mid = (lo+hi)/2; far = np.linalg.norm(self.limbs(mid)[1]["string_up"] - g["nock"] + unit(g["along"])*p); lo, hi = (mid, hi) if far > half else (lo, mid)
            self.bends.append(0. if p == 0 else (lo+hi)/2)
        self.moved = [b for b in self.names if self.under(b, ("hand_l", "hand_r"))]
    def under(self, b, tops):
        while (b := self.parent[b]): 
            if b in tops: return True
        return False
    def limbs(self, deg):
        """The bow's bones with bent limbs, seen from the riser at rest."""
        h, D, P = self.head, {}, {}
        for side, s in (("up", 1), ("lo", -1)):
            p, m, last = h["bow"], np.eye(3), "bow"
            for k, share in ((1, .45), (2, .55)): b = f"bow_{side}{k}"; P[b] = p + m @ (h[b] - h[last]); D[b] = m = m @ axis(self.side, s*deg*share); p, last = P[b], b
            b = f"string_{side}"; P[b] = p + m @ (h[b] - h[last]); D[b] = m
        return D, P
    def bent(self, pull):
        D, P = self.limbs(float(np.interp(pull, self.pulls, self.bends))); nock = self.g["nock"] - unit(self.g["along"])*pull
        for side in ("up", "lo"): b = f"string_{side}"; D[b] = cloth.align(D[b] @ (self.g["nock"] - self.head[b]), nock - P[b]) @ D[b]
        return D, nock
    def solve(self, c):
        h, g = self.head, self.g; M = aim(c["bow"]); turn = basis(M @ FWD, M @ UP) @ self.B0.T; fingers = basis(M @ FWD, M @ UP) @ self.H0.T; hold = float(np.clip(c["hold"], 0, 1)); pull = max(0., c["draw"]); f = super().solve(c)
        def at_string(P): return P["hand_l"] + turn @ (g["nock"] - unit(g["along"])*pull - h["hand_l"])
        arm_r = unit(h["hand_r"] - h["lowerarm_r"])
        def twist(low, want, s): q = quat(low.T @ want); mid = MID[s]; return (math.degrees(2*math.atan2(float(q[1:] @ unit(h["hand_"+s] - h["lowerarm_"+s])), q[0])) - mid + 180) % 360 - 180 + mid          # the seam lies where this arm never goes
        def eased(low): near = low @ axis(arm_r, twist(low, fingers, "r")); return slerp(near, fingers, min(1., BEND/max(angle(near.T @ fingers), 1e-6)))          # past what a wrist can do, the fingers lie a little askew on the string
        lie = fingers
        if hold > 0:
            for _ in range(7): want = at_string(f["P"]) - lie @ (g["hook"] - h["hand_r"]); f = super().solve(dict(c, hand_r=c["hand_r"] + (want - c["hand_r"])*hold)); lie = eased(f["D"]["lowerarm_r"])
        D, P, info = f["D"], f["P"], f["info"]
        own = D["hand_r"].copy()
        if hold > 0: low = D["lowerarm_r"]; tw = twist(low, lie, "r"); swing = (low @ axis(arm_r, tw)).T @ lie; free = twist(low, own, "r"); own = low @ axis(arm_r, free + (tw-free)*hold) @ slerp(np.eye(3), swing, hold)          # on its way to the string it turns the way a hand turns
        for s, want in (("l", turn), ("r", own)):
            low, end = "lowerarm_"+s, "hand_"+s; arm = unit(h[end] - h[low]); tw = twist(D[low], want, s)
            info["wrist_"+s] = angle((D[low] @ axis(arm, tw)).T @ want); up = "upperarm_"+s; D[up] = D[up] @ axis(unit(h[low] - h[up]), tw*.25); D[low] = D[low] @ axis(arm, tw*.62); D[end] = want
        real = pull*(1 - float(np.clip(c["snap"], 0, 1))); L, nock = self.bent(real); D["bow"] = turn; [D.__setitem__(b, turn @ m) for b, m in L.items()]; there = P["hand_l"] + turn @ (nock - h["hand_l"])
        for b in self.moved:
            p = self.parent[b]; P[b] = P[p] + D[p] @ (h[b] - h[p])
            if b == "arrow": rest = P["hand_l"] + turn @ (g["rest"] - h["hand_l"]); on = cloth.align(fingers @ g["arrow"], rest - P[b]) @ fingers; D[b] = slerp(D["hand_r"], on, smooth(.35, 1., hold)) if hold > 0 else D["hand_r"]
            elif b not in LIMBS: D[b] = D[p]
        info["knuckles_r"], info["knuckles_l"] = P["middle_01_r"], P["middle_01_l"]; info["nock"], info["tip"], info["string"] = there, P["arrow"] + D["arrow"] @ g["arrow"]*g["length"], max(np.linalg.norm(P[b] + D[b] @ (g["nock"] - h[b]) - there) for b in ("string_up", "string_lo")); info["off"] = float(np.linalg.norm(P["arrow"] - there)) if hold > .999 and c["snap"] < .001 else 0.; info["wind"] = float(c["wind"]); return f

# ---- cape and hair --------------------------------------------------------------------------------------------------------------------
cloth.SKIRT = dict(skirt_fl=("lead", .75), skirt_sl=("thigh_l", .60), skirt_b=(None, 0)); cloth.SASH = {}
CHAINS = {"cape_l": ("spine_03", -1, (170, 120, 90), .30), "cape_r": ("spine_03", 1, (170, 120, 90), .30), "hair_": ("Head", 0, (240, 150, 100), .16)}          # hangs on, side, stiffness of the three parts, how much its own shape counts
class Drape(cloth.Drape):
    """The workshop's skirt panels, and three chains more: both halves of the cape and the tail of hair. Every part is a weight on a spring in the world, so it lags,
    swings on and settles. Never inside her back, head or legs."""
    beat = 22.
    def __init__(self, rig): super().__init__(rig); self.on = True; self.t = 0.
    def step(self, f, root, face, dt):
        D, P, h = f["D"], f["P"], self.rig.head; ahead = P["calf_l"][1] - P["calf_r"][1]; D["lead"] = slerp(D["thigh_r"], D["thigh_l"], smooth(-.25, .25, ahead)); super().step(f, root, face, dt); del D["lead"]
        self.t += dt; W = ypr(face, 0, 0); sec = dt/30/cloth.STEPS; wind = f["info"].get("wind", .4); back = D["spine_03"] @ v(0, -1, 0); back = unit(back*v(1, 1, .3)); balls = [(P["spine_03"], .17), (P["spine_02"], .165), (P["pelvis"], .19), (P["Head"] + D["Head"] @ v(0, .02, .11), .185), (P["neck_01"], .12)]; bars = [(P[a+s], P[b+s], r) for s in "rl" for a, b, r in (("thigh_", "calf_", .13), ("calf_", "foot_", .10))]
        for name, (top, sx, stiff, own) in CHAINS.items():
            o = P[top] + D[top] @ (h[name+("1" if top == "Head" else "1")] - h[top]); R = D[top]
            for i in range(3):
                b = f"{name}{i+1}"; rest = h[f"{name}{i+2}"] - h[b] if i < 2 else unit(h[b] - h[f"{name}{i}"])*.24; L = np.linalg.norm(rest); air = wind if sx else wind*.5; wave = math.sin(2*math.pi*(self.t/self.beat - i*.17 + sx*.09)) * air
                goal = unit(v(0, 0, -1)*(1-own) + unit(D[top] @ rest)*own + back*(air*(1.15 - .16*i) + .10*wave) + D[top] @ v(sx*(.62*wind + .06*wave), 0, 0) + v(.06*wave, 0, .05*wave)*(1+i)); g = root + W @ (o + goal*L); p, vel = self.x.get(b, (g, v(0, 0, 0))); g0 = self.x.get(b+"!", g)
                for k in range(cloth.STEPS): now = g0 + (g-g0)*(k+1)/cloth.STEPS; vel = (vel + stiff[i]*(now-p)*sec)*np.exp(-(9., 8., 7.)[i]*sec); p = p + vel*sec
                self.x[b], self.x[b+"!"] = (p, vel), g; want = W.T @ (p - root)
                for _ in range(2):
                    d = unit(want - o); want = o + d*L
                    for q, r in balls[: 3 if top != "Head" else 5]:
                        if i == 0 and top == "Head" and r == .185: r = .17
                        gap = want - q; n = np.linalg.norm(gap)
                        if n < r: want = q + unit(gap + back*.10)*r
                    for A, B, r in bars:
                        near = A + (B-A)*np.clip((want-A) @ (B-A)/((B-A) @ (B-A)), 0, 1); gap = want - near; n = np.linalg.norm(gap)
                        if n < r: want = near + unit(gap + back*.08)*r
                    want[2] = max(want[2], .05)
                R = cloth.align(R @ rest, unit(want - o)) @ R; D[b], P[b] = R, o; o = o + R @ rest
        P["quiver"], D["quiver"] = P["pelvis"] + D["pelvis"] @ (h["quiver"] - h["pelvis"]), D["pelvis"]; return f
cloth.Drape = show.Drape = Drape

RIG = Rig(body.RIG_FILE) if body.RIG_FILE.exists() else None
if RIG:
    for m in (C, checks, show, deliver.C): m.RIG = RIG
C.CLIPS = HERE / "clips"; deliver.OUT = HERE / "fbx"; deliver.NOTE = deliver.OUT / "made-from.json"

# ---- the rules -------------------------------------------------------------------------------------------------------------------------
KIT = REPO / "Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs"
TABLE = REPO / "Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs"
def stats(table=None, maker=None):
    """Her row in the table of stats (T-110). The same reader as Braum's: each number goes by the name HeroStats gives it, so a new column shifts nothing."""
    row = re.search(r'new HeroStats\("Kite",(.*)', table or TABLE.read_text()); names = re.search(r"HeroStats\(string name, ([^)]*)\)", maker or TABLE.with_name("HeroStats.cs").read_text())
    if not row or not names: raise ValueError(f"no {'row for Kite in ' + TABLE.name if not row else 'constructor in HeroStats.cs'}: did the table of stats change its shape?")
    got = dict(zip((p.split()[-1] for p in names.group(1).split(",")), re.findall(r"Line\([^)]*\)|[\d_]+", row.group(1)))); out = {}
    for ours, theirs in dict(speed="moveSpeedMm", period="basicHundredths", basic="windupTicks").items():
        if not re.fullmatch(r"[\d_]+", got.get(theirs, "")): raise ValueError(f"no number '{theirs}' for Kite in {TABLE.name}")
        out[ours] = int(got[theirs].replace("_", ""))
    return dict(basic=out["basic"], period=out["period"]//100, speed=out["speed"]/1000)
def rules(kit=None, table=None):
    """Every number a move of hers depends on, read from the simulation's own files."""
    kit = re.sub(r"//.*", "", kit or KIT.read_text())
    def part(head):
        m = re.search(rf"{head}\(", kit); deep, i = 1, m.end()
        while deep: deep += {"(": 1, ")": -1}.get(kit[i], 0); i += 1
        return kit[m.end():i]
    def get(text, name):
        m = re.search(rf"\b{name}: ([\d_]+)", text)
        if not m: raise ValueError(f"no '{name}' for Kite in {KIT.name}")
        return int(m.group(1).replace("_", ""))
    q, w, e, r = (part(rf"\b{k}: new AbilityDef") for k in "qwer")
    return dict(**stats(table), arrow=get(kit, "projectileSpeedMmPerSec")/1000, thread=get(q, "releaseTick"), thread_free=get(q, "controlTick"), thread_far=get(q, "rangeMm")/1000, thread_speed=get(q, "speedMmPerSec")/1000,
        turn=get(w, "windowTicks"), go=get(e, "firstTick"), land=get(e, "firstTick") + get(e, "ticks"), vault_free=get(e, "controlTick"), far=get(e, "distanceMm")/1000, rail=get(r, "releaseTick"), rail_free=get(r, "controlTick"), rail_far=get(r, "rangeMm")/1000, rail_speed=get(r, "speedMmPerSec")/1000, width=get(r, "widthMm")/1000)
RULES = rules()

_read = C.read
def read(name):
    """A clip file is drawn for certain ticks and says for which: [marks] shot = { rule = "basic", drawn = 6 }. When the rules say another tick, everything before and
    after it is stretched to fit. So no hit time is typed as a fact, only as a drawing. A walk is as long as the rules say."""
    src = _read(name); marks = {} if src.get("fitted") else src.get("marks", {}); there, here = [0.], [0.]          # another clip's upper body comes fitted already
    for m in sorted(marks.values(), key=lambda m: m["drawn"]):
        if m["drawn"] > there[-1]: there.append(float(m["drawn"])); here.append(float(RULES[m["rule"]]))
    if len(there) > 1:
        def to(t): return float(np.interp(t, there, here)) if t <= there[-1] else t - there[-1] + here[-1]
        for k in ("key", "feet", "air"):
            if k in src: src[k] = [dict(x, at=to(x["at"])) for x in src[k]]
        for k in ("arrow", "skid"):
            if k in src: src[k] = [to(x) for x in src[k]]
        src["ticks"] = int(math.ceil(to(src["ticks"]) - 1e-9))
        if "walk" in src: src["walk"] = [[to(t), y] for t, y in src["walk"]]
    if "walk" in src: far = src["walk"][-1][1]; src["walk"] = [[t, y*RULES["far"]/far] for t, y in src["walk"]]; more = RULES["far"] - far; src["feet"] = [{k: ([x[0], x[1] + more*min(max(x[1]/(far*.8), 0), 1), *x[2:]] if k.startswith("foot") else x) for k, x in f.items()} for f in src["feet"]]
    if src.get("speed") == "rules": src["speed"] = RULES["speed"]*src.get("pace", 1.)
    src.setdefault("lands", {}).update({n: RULES[m["rule"]] for n, m in marks.items()}); src["fitted"] = True; return src
C.read = read

class Clip(C.Clip):
    def arrow(self, t):
        """Whether the arrow is to be seen: it is gone from the shot until she has taken the next one. arrow = [gone from, there again]."""
        a, b = self.src.get("arrow", [1e9, 1e9]); return not a < t < b
    def lift(self, f, t):
        g = super().lift(f, t)
        if g is not f: up = lambda p: g["P"]["pelvis"] + g["D"]["pelvis"] @ f["D"]["pelvis"].T @ (p - f["P"]["pelvis"]); g["info"].update(nock=up(f["info"]["nock"]), tip=up(f["info"]["tip"]))
        return g
    def frames(self, per_tick=2): Drape.beat = self.ticks/max(1, round(self.ticks/22)) if self.loop else 22.; f = super().frames(per_tick); Drape.beat = 22.; return f

DIRS = (0, 45, 90, 135, 180, -135, -90, -45)
MOVES = ["kite_idle", "kite_run", "kite_shot", "kite_q", "kite_w", "kite_e", "kite_r", "kite_stun", "kite_death", "kite_victory"]; ALL = MOVES + [f"kite_{n}_walk@{d}" for n in ("shot", "w") for d in DIRS]
def load(name): base, _, d = name.partition("@"); return Clip(base, int(d) if d else None)

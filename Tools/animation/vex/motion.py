"""Vex's own layer over the workshop (relay_anim): his body, his two blades, his two long tails, and clips whose ticks come from the rules.
The way of working is Braum's (T-101). Nothing shared is changed. Import this module first: it chooses his body before the workshop reads one.

Two controls more than Jinwoo has: blade_r and blade_l = [turned left, up, rolled], degrees, seen from himself and not from his chest. It is where the
point of the blade looks from the hand. Rolled 90 the right one hooks to his left, rolled -90 the left one hooks to his right: like fangs, both inwards.
Hand and forearm follow the blade as far as a wrist goes, the rest is his grip."""
import math, os, re, sys
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; REPO = HERE.parents[2]
os.environ["RELAY_ANIM_BODY"] = str(HERE / "body.toml"); sys.path.insert(0, str(HERE.parent))
import json
from relay_anim import body, checks, clip as C, cloth, deliver, rig, show
from relay_anim.m3 import *

HOLD = json.loads(body.RIG_FILE.read_text())["blades"] if body.RIG_FILE.exists() else None              # in the rest pose: where the point looks, where the edge looks, and how far the point is
WRIST, GRIP = 62., 65.                                                                      # degrees a wrist bends, and how far a handle may lie askew in the fist
for k in ("blade_r", "blade_l"): rig.BODY[k] = 3; C.GROUP[k] = "hands"
C.FLIP["blade"] = (-1, 1, -1)

def aim(c): return axis((0, 0, 1), c[0]) @ axis((1, 0, 0), c[1]) @ axis((0, 1, 0), c[2])
def basis(a, b): a = unit(a); b = unit(b - a*(a @ b)); return np.column_stack([a, b, np.cross(a, b)])
REST = {s: basis(np.array(HOLD[s]["point"]), np.array(HOLD[s]["edge"])) for s in "rl"} if HOLD else {}
def blade_turn(s, c): M = aim(c); return basis(M @ v(0, 1, 0), M @ v(0, 0, -1)) @ REST[s].T

class Rig(rig.Rig):
    def within(self, c):
        """A hand that is asked to go further than the arm is long is slowed down over the last bit, so a long reach never snaps an elbow straight."""
        D, P = self.torso(c); c = dict(c)
        for s in "rl":
            S = P["spine_03"] + D["spine_03"] @ (self.head["upperarm_"+s] - self.head["spine_03"]); L = sum(self.len[s][:2]); to = c["hand_"+s] - S; far = np.linalg.norm(to)/L
            q = D["spine_03"].T @ to/max(far*L, 1e-6); sx = 1 if s == "r" else -1; e = np.radians(c["elbow_"+s]); along = abs(q @ unit(v(sx*np.sin(e), -.35, -np.cos(e)))); w = smooth(.72, .97, along)          # an elbow cannot point where the arm goes: there it drops instead of flipping
            c["elbow_"+s] = c["elbow_"+s]*(1-w) + (12. if q[2] > -.75 else 88.)*w
            if far > .95: c["hand_"+s] = S + to/far*(.95 + .10*(1 - np.exp(-(far-.95)/.10)))
        return c
    def solve(self, c):
        f = super().solve(self.within(c)); D, P, h, info = f["D"], f["P"], self.head, f["info"]
        for s in "rl":
            want, thing, low, end = blade_turn(s, c["blade_"+s]), "blade_"+s, "lowerarm_"+s, "hand_"+s; arm = unit(h[end] - h[low]); base = D[low]; rel = base.T @ want; q = quat(rel); tw = math.degrees(2*math.atan2(float(q[1:] @ arm), q[0])); mid = -130 if s == "r" else 130; tw = (tw - mid + 180) % 360 - 180 + mid          # palm up is where fangs that hook inwards sit well. The seam lies on the far side of that, where no hand goes
            up = "upperarm_"+s; D[up] = axis(unit(P[low] - P[up]), tw*.25) @ D[up]; D[low] = base @ axis(arm, tw*.62); near = base @ axis(arm, tw); off = angle(near.T @ want); D[end] = slerp(near, want, min(1., WRIST/max(off, 1e-6))); D[thing] = want; info["grip_"+s] = angle(D[end].T @ want)
            for b in (thing, "middle_01_"+s): P[b] = P[end] + D[end] @ (h[b] - h[end])
            D["middle_01_"+s] = D[end]; info["knuckles_"+s] = P[end] + D[end] @ self.hand[s]*body.SET["knuckles"]; info["point_"+s] = P[thing] + want @ (unit(np.array(HOLD[s]["point"]))*HOLD[s]["long"]); info["root_"+s] = P[thing] + want @ (unit(np.array(HOLD[s]["point"]))*HOLD[s]["long"]*.22)
        return f

RIG = Rig(body.RIG_FILE) if HOLD else None
if RIG:
    for m in (C, checks, show, deliver.C): m.RIG = RIG
C.CLIPS = HERE / "clips"; deliver.OUT = HERE / "fbx"; deliver.NOTE = deliver.OUT / "made-from.json"
cloth.SKIRT = dict(skirt_fl=("thigh_l", .80), skirt_fr=("thigh_r", .80), skirt_sl=("thigh_l", .45), skirt_sr=("thigh_r", .45))

# ---- the two tails of his scarf ----------------------------------------------------------------------------------------------------
class Drape(cloth.Drape):
    """Skirt as the workshop does it, and two tails that always fly a little. They stream away from the way he goes, both to one side:
    spread evenly they looked like a hare's ears from the game camera. The wave runs a whole number of times through a loop."""
    WAVE = 24.
    def __init__(self, r): super().__init__(r); self.t = 0.; self.wave = Drape.WAVE
    def step(self, f, root, face, dt):
        f = super().step(f, root, face, dt); D, P, h = f["D"], f["P"], self.rig.head
        if "tail_l1" not in h: return f
        self.t += dt; W = ypr(face, 0, 0); C_ = D["spine_03"]; sec = dt/30/cloth.STEPS; back = C_ @ v(0, -1, 0); back = unit(v(back[0], back[1], 0))
        for s, side, late, L in (("l", .55, 0., 1.), ("r", 1.25, 1.1, .85)):
            o = P["spine_03"] + C_ @ (h[f"tail_{s}1"] - h["spine_03"]); R = C_
            for i in range(1, 5):
                b = f"tail_{s}{i}"; rest = h[f"tail_{s}{i+1}"] - h[b] if i < 4 else (h[b] - h[f"tail_{s}{i-1}"])*(1.05 if s == "l" else .55); far = float(np.linalg.norm(rest)); a = 2*np.pi*self.t/self.wave - i*.95 - late; right = v(-back[1], back[0], 0)*-1
                want = unit(back*(1.0 - .06*i) + right*(side*(.75 - .10*i) + .16*i**.5*np.sin(a)) + v(0, 0, -.30 - .10*i + .12*i**.5*np.cos(a))); goal = o + want*far; g = root + W @ goal; p, vel = self.x.get(b, (g, v(0, 0, 0))); g0 = self.x.get(b+"!", g)
                for k in range(cloth.STEPS): now = g0 + (g - g0)*(k+1)/cloth.STEPS; vel = (vel + (330, 210, 150, 120)[i-1]*(now - p)*sec)*np.exp(-(10, 8, 7, 6)[i-1]*sec); p = p + vel*sec
                self.x[b], self.x[b+"!"] = (p, vel), g; q = W.T @ (p - root); q = q*.9 + goal*.1; q[2] = max(q[2], .05)
                for c, r in (("spine_01", .19), ("pelvis", .20)):                                  # not through his back
                    d = (q - P[c])*v(1, 1, 0); n = np.linalg.norm(d)
                    if n < r and abs(q[2]-P[c][2]) < .25: q = q + unit(d + back*.05)*(r-n)
                d = unit(q - o); flat = back*max(-d[2], 0.) + v(0, 0, 1)*(float(np.hypot(d[0], d[1])) + .05); R = basis(d, flat) @ basis(rest, v(0, -1, 0)).T; D[b] = R;          # a tail that flies lies flat side up, or our camera sees a thread
                P[b] = o; o = o + d*far
        return f
cloth.Drape = show.Drape = Drape
_bake = cloth.bake
def bake(r, frames, dt, loop=False, root=None, face=None):
    n = (len(frames)-1)*dt; Drape.WAVE = n/max(1, round(n/24.)) if loop else 24.
    try: return _bake(r, frames, dt, loop, root, face)
    finally: Drape.WAVE = 24.
cloth.bake = C.cloth.bake = bake

# ---- the rules -------------------------------------------------------------------------------------------------------------------
SIM = REPO / "Game/Packages/com.relay.core/Runtime/Sim"; KIT = SIM / "Heroes/Vex/VexKit.cs"; TABLE = SIM / "Stats/StatTable.cs"; MAKER = SIM / "Stats/HeroStats.cs"; SPEC = REPO / "SPEC.md"
whole = lambda s: int(s.replace("_", ""))
def inside(text, opening):
    """What stands between the brackets that open at the end of `opening`."""
    m = re.search(opening, text)
    if not m: return ""
    deep, i = 1, m.end()
    while deep: deep += {"(": 1, ")": -1}.get(text[i], 0); i += 1
    return text[m.end():i-1]
def split(text):
    """Arguments at the top level, separated by commas."""
    out, deep, now = [], 0, ""
    for c in text:
        deep += (c in "([{") - (c in ")]}")
        if c == "," and not deep: out.append(now.strip()); now = ""
        else: now += c
    return out + [now.strip()]
def stat_rules(table=None, maker=None):
    """His line in StatTable.cs, by the names that the constructor in HeroStats.cs gives each number."""
    names = [x.split("=")[0].split()[-1] for x in split(inside(maker or MAKER.read_text(), r"internal HeroStats\("))]; line = dict(zip(names, split(inside(table or TABLE.read_text(), r'\bVex = new HeroStats\('))))
    want = dict(speed=("moveSpeedMm", 1000), reach=("rangeMm", 1000), period=("basicHundredths", 100), basic=("windupTicks", 1)); gone = [n for n, _ in want.values() if n not in line]
    if gone: raise SystemExit("Vex's line in StatTable.cs has no " + ", ".join(gone))
    out = {k: whole(line[n])/by for k, (n, by) in want.items()}; return dict(out, basic=int(out["basic"]), period=math.ceil(out["period"]))
def spec_rules(text=None):
    """His abilities in SPEC.md, in ticks and metres, for as long as his kit is not on main (T-137)."""
    text = text or SPEC.read_text(); up = lambda s: math.ceil(30*float(s) - 1e-9); part = text[text.index("### Vex / assassin"):]; part = part[:part.index("###", 9)]
    q = re.search(r"two \d+ damage cuts at ticks (\d+) and (\d+) in (\d+)° arc to ([\d.]+) m", part).groups(); e = re.search(r"dash up to (\d+) m to marked enemy in ([\d.]+) s", part).groups(); r = re.search(r"at ([\d.]+) m width after ([\d.]+) s", part).groups()
    return dict(cut1=int(q[0]), cut2=int(q[1]), cut_free=int(re.search(r"Twin Cut locks direction, second strike at \+\d+, recovery ends at \+(\d+)", text).group(1)), cut_half=int(q[2])/2, cut_reach=float(q[3]), guard=dict(six=6)[re.search(r"All W perfect openings last (\w+) steps, ±60 degrees", text).group(1)], guard_half=60, go=0, go_ticks=up(e[1]), go_far=float(e[0]), go_free=up(e[1]), echo=up(r[1]), echo_wide=float(r[0]), echo_free=up(r[1])+1)
NEEDS = dict(cut1=("q", "strikes", "firstTick"), cuts=("q", "strikes", "count"), every=("q", "strikes", "everyTicks"), cut_free=("q", "", "controlTick"), cut_half=("q", "strikes", "halfAngleDegrees"), cut_reach=("q", "strikes", "rangeMm"), guard=("w", "guard", "windowTicks"), guard_half=("w", "guard", "halfAngleDegrees"),
    go=("e", "dash", "firstTick"), go_ticks=("e", "dash", "ticks"), go_far=("e", "dash", "distanceMm"), go_free=("e", "", "controlTick"), echo=("r", "echo", "landTick"), echo_wide=("r", "echo", "widthMm"), echo_free=("r", "", "controlTick"))
def kit_rules(text):
    """Every number a move of his hangs on, by its name in VexKit.cs. What is not there is said by name."""
    text = re.sub(r"//.*", "", text); out, gone = {}, []
    for k, (key, part, name) in NEEDS.items():
        a = inside(text, rf"\b{key}: new AbilityDef\("); a = inside(a, rf"\b{part}: new \w+\(") if part else a; m = re.search(rf"\b{name}: ([\d_]+)", a)
        if not m: gone.append(f"{key}{'.' + part if part else ''}.{name}"); continue
        out[k] = whole(m.group(1))/(1000 if name.endswith("Mm") else 1); out[k] = out[k] if name.endswith("Mm") else int(out[k])
    if gone: raise SystemExit("VexKit.cs has no " + ", ".join(gone) + ". Vex's moves read them by these names (Tools/animation/vex/motion.py)")
    if out["cuts"] != 2: raise SystemExit(f"VexKit.cs says {out['cuts']} cuts for Q, his move has two")
    out["cut2"] = out["cut1"] + out["every"]; return out
def rules(kit=None):
    """From the simulation's own files. Only while his kit is not on main its part comes from the spec. The way back of Hit and Run is in the spec alone (T-137 leaves the trees to later)."""
    kit = kit or (KIT.read_text() if KIT.exists() else None); out = stat_rules() | (kit_rules(kit) if kit else spec_rules()); out["stop"] = out["go"] + out["go_ticks"]
    out["back_ticks"] = dict(eight=8)[re.search(r"Shade returns along legal line in (\w+) ticks", SPEC.read_text()).group(1)]; return out
RULES = rules()

_read = C.read
def read(name):
    """A clip is drawn for certain ticks and says for which: [marks] strike = { rule = "basic", drawn = 6 }. When the rules say another tick, everything
    before and after it is stretched to fit. So no hit time is typed as a fact, only as a drawing. (Braum's, T-101.)"""
    src = _read(name); marks = src.get("marks", {}); there, here = [0.], [0.]
    for m in sorted(marks.values(), key=lambda m: m["drawn"]): there.append(float(m["drawn"])); here.append(float(RULES[m["rule"]]))
    if len(there) > 1:
        def to(t): return float(np.interp(t, there, here)) if t <= there[-1] else t - there[-1] + here[-1]
        for k in ("key", "feet", "air"):
            if k in src: src[k] = [dict(x, at=to(x["at"])) for x in src[k]]
        src["ticks"] = int(math.ceil(to(src["ticks"])))
        if "walk" in src: src["walk"] = [[to(t), y] for t, y in src["walk"]]
    src["lands"] = {n: RULES[m["rule"]] for n, m in marks.items()}; return src
C.read = read

DIRS = (0, 45, 90, 135, 180, -135, -90, -45)
MOVES = ["vex_idle", "vex_run", "vex_cut_r", "vex_cut_l", "vex_q", "vex_w", "vex_w_hit", "vex_w_miss", "vex_e", "vex_e_back", "vex_r", "vex_stun", "vex_death", "vex_victory"]; ALL = MOVES + [f"vex_q@{d}" for d in DIRS]
def load(name):
    base, _, d = name.partition("@"); return C.Clip(base, int(d) if d else None)

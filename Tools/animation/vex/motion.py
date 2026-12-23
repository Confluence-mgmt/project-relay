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
    def solve(self, c):
        f = super().solve(c); D, P, h, info = f["D"], f["P"], self.head, f["info"]
        for s in "rl":
            want, thing, low, end = blade_turn(s, c["blade_"+s]), "blade_"+s, "lowerarm_"+s, "hand_"+s; arm = unit(h[end] - h[low]); base = D[low]; rel = base.T @ want; q = quat(rel); tw = math.degrees(2*math.atan2(float(q[1:] @ arm), q[0])); tw = (tw+180) % 360 - 180; tw = tw if abs(tw) <= 125 else math.copysign(125*(180-abs(tw))/55, tw)          # no seam where a turn to the left becomes one to the right
            D[low] = base @ axis(arm, tw*.6); near = base @ axis(arm, tw); off = angle(near.T @ want); D[end] = slerp(near, want, min(1., WRIST/max(off, 1e-6))); D[thing] = want; info["grip_"+s] = angle(D[end].T @ want)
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
                d = unit(q - o); R = cloth.align(R @ unit(rest), d) @ R; D[b] = R; P[b] = o; o = o + d*far
        return f
cloth.Drape = show.Drape = Drape
_bake = cloth.bake
def bake(r, frames, dt, loop=False, root=None, face=None):
    n = (len(frames)-1)*dt; Drape.WAVE = n/max(1, round(n/24.)) if loop else 24.
    try: return _bake(r, frames, dt, loop, root, face)
    finally: Drape.WAVE = 24.
cloth.bake = C.cloth.bake = bake

# ---- the rules -------------------------------------------------------------------------------------------------------------------
KIT = REPO / "Game/Packages/com.relay.core/Runtime/Sim/Heroes/Vex/VexKit.cs"; STATS = REPO / "docs/design/STATS.md"; SPEC = REPO / "SPEC.md"
def spec_rules(text=None):
    """His part of SPEC.md in ticks and metres, for as long as his kit is not on main (T-137)."""
    text = text or SPEC.read_text(); up = lambda s: math.ceil(30*float(s) - 1e-9); num = lambda *p: [re.search(x, text, re.S).group(1) for x in p]; row = re.search(r"\| E \| Vex .*?\| [\d,]+ \| ([\d.]+) \| \d+ / ([\d.]+) / ([\d.]+) s \| ([\d.]+) s", text).groups(); part = text[text.index("### Vex / assassin"):]; part = part[:part.index("###", 9)]
    q = re.search(r"two \d+ damage cuts at ticks (\d+) and (\d+) in (\d+)° arc to ([\d.]+) m", part).groups(); e = re.search(r"dash up to (\d+) m to marked enemy in ([\d.]+) s", part).groups(); r = re.search(r"at ([\d.]+) m width after ([\d.]+) s", part).groups(); back = re.search(r"Shade returns along legal line in (\w+) ticks", text).group(1)
    return dict(speed=float(row[0]), reach=float(row[1]), period=up(row[2]), basic=up(row[3]), cut1=int(q[0]), cut2=int(q[1]), cut_free=int(re.search(r"Twin Cut locks direction, second strike at \+\d+, recovery ends at \+(\d+)", text).group(1)), cut_half=int(q[2])/2, cut_reach=float(q[3]), guard=int(dict(six=6)[re.search(r"All W perfect openings last (\w+) steps, ±60 degrees", text).group(1)]), guard_half=60, go=0, go_ticks=up(e[1]), go_far=float(e[0]), go_free=up(e[1]), back_ticks=dict(eight=8)[back], echo=up(r[1]), echo_wide=float(r[0]), echo_free=up(r[1])+1)
def rules(kit=None):
    """Every number a move of his depends on. From the simulation's own file as soon as it is there, else from the spec."""
    out = spec_rules()
    if kit is None and not KIT.exists(): return out
    kit = re.sub(r"//.*", "", kit or KIT.read_text())
    def part(k, what="AbilityDef"):
        m = re.search(rf"\b{k}: new {what}\(", kit)
        if not m: return ""
        deep, i = 1, m.end()
        while deep: deep += {"(": 1, ")": -1}.get(kit[i], 0); i += 1
        return kit[m.end():i]
    def get(text, name, by=1): m = re.search(rf"\b{name}: ([\d_]+)", text); return int(m.group(1).replace("_", ""))/by if m else None
    q, w, e, r = (part(k) for k in "qwer"); first, every = get(q, "firstTick"), get(q, "everyTicks"); go = part("dash", "DashDef"); echo = part("echo", "EchoDef")
    new = dict(cut1=first, cut2=first+every if every else None, cut_free=get(q, "controlTick"), cut_half=get(q, "halfAngleDegrees"), cut_reach=get(q, "rangeMm", 1000), guard=get(w, "windowTicks"), guard_half=get(w, "halfAngleDegrees"), go=get(go, "firstTick"), go_ticks=get(go, "ticks"), go_far=get(go, "distanceMm", 1000), go_free=get(e, "controlTick"), echo=get(echo, "landTick"), echo_wide=get(echo, "widthMm", 1000), echo_free=get(r, "controlTick"))
    whole = lambda k, x: x if k in ("cut_half", "cut_reach", "guard_half", "go_far", "echo_wide") else int(x); out.update({k: whole(k, x) for k, x in new.items() if x is not None}); return out
RULES = rules(); RULES["stop"] = RULES["go"] + RULES["go_ticks"]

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
def write_rig(game):
    """His skeleton and the way his blades lie in his hands, from the finished body (game.pkl) to rig.json."""
    import pickle
    sys.path.insert(0, str(HERE.parents[1] / "characters")); sk = pickle.load(open(game, "rb"))[0]; F = np.array([-1, -1, 1.]); r = lambda x: [round(float(q), 5) for q in np.asarray(x)*F]; H = dict(sk.head)
    H["root"] = np.zeros(3); parent = dict(sk.parent, root=None, pelvis="root"); H["chest"], parent["chest"] = H["spine_03"] + [0, -.12, .10], "spine_03"; H["fx_origin"], parent["fx_origin"] = H["spine_03"] + [0, -.45, .10], "spine_03"
    for s in "lr": H["middle_01_"+s], parent["middle_01_"+s] = sk.fist[s], "hand_"+s
    names = ["root"] + sk.names + ["chest", "fx_origin", "middle_01_l", "middle_01_r"]; blades = {s: dict(point=r(sk.bladeframe[s] @ [*sk.blade["point"], 0]), edge=r(sk.bladeframe[s][:, 0]), long=round(float(sk.blade["long"]), 4)) for s in "lr"}
    body.RIG_FILE.write_text(json.dumps(dict(source=body.SET["source"], blades=blades, bones=[dict(name=n, parent=parent[n], head=r(H[n])) for n in names]), indent=0)); print("BODY", len(names), "bones", blades)

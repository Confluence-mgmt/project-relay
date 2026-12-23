"""Braum's own layer over the workshop (relay_anim): his body, his axe and his shield, and clips whose ticks come from the rules.
Nothing shared is changed. Import this module first: it chooses his body before the workshop reads one.

Two controls more than Jinwoo has, both as [turned left, up, rolled], degrees, seen from himself and not from his chest:
  axe     where the haft points. Rolled 0: the edge looks down when the haft points ahead. Rolled 90: the edge looks to his left, for a sweep that way
  shield  where the shield looks
Hand and forearm follow the axe as far as a wrist goes. The rest is his grip, which may give a little."""
import math, os, re, sys
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; REPO = HERE.parents[2]
os.environ["RELAY_ANIM_BODY"] = str(HERE / "body.toml"); sys.path.insert(0, str(HERE.parent))
from relay_anim import body, checks, clip as C, cloth, deliver, rig, show
from relay_anim.m3 import *

HOLD = body.SET["weapons"]; WRIST, GRIP, STRAP = 55., 60., 30.                                          # degrees a wrist bends, and how far the haft may lie askew in the fist
rig.BODY.update(axe=3, shield=3); C.GROUP.update(axe="hands", shield="hands")

def aim(c): return axis((0, 0, 1), c[0]) @ axis((1, 0, 0), c[1]) @ axis((0, 1, 0), c[2])
def basis(a, b): a = unit(a); b = unit(b - a*(a @ b)); return np.column_stack([a, b, np.cross(a, b)])
AXE0, SHIELD0 = basis(np.array(HOLD["haft"]), np.array(HOLD["edge"])), basis(np.array(HOLD["out"]), np.array(HOLD["up"]))
def axe_turn(c): M = aim(c); return basis(M @ v(0, 1, 0), M @ v(0, 0, -1)) @ AXE0.T
def shield_turn(c): M = aim(c); return basis(M @ v(0, 1, 0), M @ v(0, 0, 1)) @ SHIELD0.T

class Rig(rig.Rig):
    def solve(self, c):
        f = super().solve(c); D, P, h, info = f["D"], f["P"], self.head, f["info"]
        for s, want, thing in (("r", axe_turn(c["axe"]), "axe"), ("l", shield_turn(c["shield"]), "shield")):
            low, end = "lowerarm_"+s, "hand_"+s; arm = unit(h[end] - h[low]); base = D[low]; rel = base.T @ want; q = quat(rel); tw = math.degrees(2*math.atan2(float(q[1:] @ arm), q[0])); tw = (tw+180) % 360 - 180; tw = tw if abs(tw) <= 110 else math.copysign(110*(180-abs(tw))/70, tw)          # no seam where a turn to the left becomes one to the right
            D[low] = base @ axis(arm, tw*.6); near = base @ axis(arm, tw); off = angle(near.T @ want); D[end] = slerp(near, want, min(1., WRIST/max(off, 1e-6))); left = angle(D[end].T @ want); D[thing] = want if s == "r" else slerp(D[end], want, min(1., STRAP/max(left, 1e-6)))          # the shield is strapped to his arm: what the arm cannot do, it does not do either
            info["grip_"+s] = angle(D[end].T @ D[thing])
            for b in (thing, "middle_01_"+s): P[b] = P[end] + D[end] @ (h[b] - h[end])
            if thing == "shield": P[thing] = P[end] + want @ (h[thing] - h[end])          # it keeps its distance from the fist, however he turns it
            D["middle_01_"+s] = D[end]; info["knuckles_"+s] = P[end] + D[end] @ self.hand[s]*body.SET["knuckles"]
        info["blade"] = P["axe"] + D["axe"] @ (unit(np.array(HOLD["haft"]))*HOLD["blade"][0] + unit(np.array(HOLD["edge"]))*HOLD["blade"][1]); info["out"] = D["shield"] @ unit(np.array(HOLD["out"])); return f

RIG = Rig(body.RIG_FILE) if body.RIG_FILE.exists() else None
if RIG:
    for m in (C, checks, show, deliver.C): m.RIG = RIG
C.CLIPS = HERE / "clips"; deliver.OUT = HERE / "fbx"; deliver.NOTE = deliver.OUT / "made-from.json"

# ---- the rules -------------------------------------------------------------------------------------------------------------------
KIT = REPO / "Game/Packages/com.relay.core/Runtime/Sim/Heroes/Braum/BraumKit.cs"; SPEC = REPO / "SPEC.md"; TABLE = REPO / "Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs"
def stats(table=None, maker=None):
    """His row in the table of stats (T-110): speed, range, period, windup. Each number goes by the name HeroStats gives it, so a new column shifts nothing."""
    row = re.search(r'new HeroStats\("Braum",(.*)', table or TABLE.read_text()); names = re.search(r"HeroStats\(string name, ([^)]*)\)", maker or TABLE.with_name("HeroStats.cs").read_text())
    if not row or not names: raise ValueError(f"no {'row for Braum in ' + TABLE.name if not row else 'constructor in HeroStats.cs'}: did the table of stats change its shape?")
    got = dict(zip((p.split()[-1] for p in names.group(1).split(",")), re.findall(r"Line\([^)]*\)|[\d_]+", row.group(1)))); out = {}
    for ours, theirs in dict(speed="moveSpeedMm", reach="rangeMm", period="basicHundredths", basic="windupTicks").items():
        if not re.fullmatch(r"[\d_]+", got.get(theirs, "")): raise ValueError(f"no number '{theirs}' for Braum in {TABLE.name}")
        out[ours] = int(got[theirs].replace("_", ""))
    return dict(basic=out["basic"], period=out["period"]//100, reach=out["reach"]/1000, speed=out["speed"]/1000)
def rules(kit=None, table=None):
    """Every number a move of his depends on, read from the simulation's own files. Rampart comes from the spec only while the kit has none (T-086)."""
    kit = re.sub(r"//.*", "", kit or KIT.read_text()); num = lambda x: int(x.replace("_", ""))
    def part(k):
        m = re.search(rf"\b{k}: new AbilityDef\(", kit)
        if not m: return ""
        deep, i = 1, m.end()
        while deep: deep += {"(": 1, ")": -1}.get(kit[i], 0); i += 1
        return kit[m.end():i]
    def get(text, name): m = re.search(rf"\b{name}: ([\d_]+)", text); return num(m.group(1)) if m else None
    def must(k, name):
        x = get(part(k), name)
        if x is None: raise ValueError(f"no '{name}' for his {k.upper()} in {KIT.name}")
        return x
    r = part("r"); out = dict(stats(table), sweep=must("q", "firstTick"), sweep_free=must("q", "controlTick"), sweep_half=must("q", "halfAngleDegrees"), sweep_reach=must("q", "rangeMm")/1000,
        guard=must("w", "windowTicks"), guard_free=must("w", "controlTick"), guard_half=must("w", "halfAngleDegrees"), go=must("e", "firstTick"), go_ticks=must("e", "ticks"), go_free=must("e", "controlTick"), go_far=must("e", "distanceMm")/1000)
    out["stop"] = out["go"] + out["go_ticks"]; wall = next((get(r, n) for n in ("riseTick", "releaseTick", "firstTick") if get(r, n)), None) if r else None
    spec = SPEC.read_text(); built = re.search(r"wall: new WallDef\(", r or ""); say = re.search(r"R Rampart,.*?After ([\d.]+) s create a ([\d.]+) m by ([\d.]+) m wall.*?within ([\d.]+) m for ([\d.]+) s\. Deal \d+ within ([\d.]+) m", spec).groups()
    out.update(dict(wall_ticks=get(r[built.end():], "ticks"), wall_long=get(r, "lengthMm"), wall_wide=get(r, "widthMm"), wall_reach=get(r, "rangeMm"), wall_hurts=get(r, "hurtsWithinMm")) if built else {}); [out.__setitem__(k, x/1000) for k, x in list(out.items()) if k in ("wall_long", "wall_wide", "wall_reach", "wall_hurts") and x]
    for k, x in dict(wall_long=float(say[1]), wall_wide=float(say[2]), wall_reach=float(say[3]), wall_ticks=round(30*float(say[4])), wall_hurts=float(say[5])).items(): out[k] = out.get(k) or x
    out["wall"] = wall or math.ceil(30*float(re.search(r"R Rampart,.*?After ([\d.]+) s", SPEC.read_text()).group(1)) - 1e-9); return out
RULES = rules()

_read = C.read
def read(name):
    """A clip file is drawn for certain ticks and says for which: [marks] strike = { rule = "basic", drawn = 9 }. When the rules say another tick, everything
    before and after it is stretched to fit. So no hit time is ever typed as a fact, only as a drawing."""
    src = _read(name); marks = src.get("marks", {}); there, here = [0.], [0.]
    for m in sorted(marks.values(), key=lambda m: m["drawn"]): there.append(float(m["drawn"])); here.append(float(RULES[m["rule"]]))
    if len(there) > 1:
        def to(t): return float(np.interp(t, there, here)) if t <= there[-1] else t - there[-1] + here[-1]
        for k in ("key", "feet", "air"): src[k] = [dict(x, at=to(x["at"])) for x in src[k]] if k in src else src.get(k)
        src = {k: x for k, x in src.items() if x is not None}; src["ticks"] = int(math.ceil(to(src["ticks"])))
        if "walk" in src: src["walk"] = [[to(t), y] for t, y in src["walk"]]
    if "walk" in src:                    # the way he is moved: as far as the rules say, and his steps with it
        drawn = src["walk"][-1][1]; more = RULES["go_far"] - drawn; reach = lambda y: y + more*min(max(y/(drawn*.85), 0), 1); src["walk"] = [[t, y*RULES["go_far"]/drawn] for t, y in src["walk"]]
        src["feet"] = [{k: ([x[0], reach(x[1]), *x[2:]] if k.startswith("foot") else x) for k, x in f.items()} for f in src["feet"]]
    src["lands"] = {n: RULES[m["rule"]] for n, m in marks.items()}; return src
C.read = read

DIRS = (0, 45, 90, 135, 180, -135, -90, -45)
MOVES = ["braum_idle", "braum_run", "braum_basic_chop", "braum_basic_back", "braum_q", "braum_w", "braum_w_hold", "braum_w_hit", "braum_w_down", "braum_e", "braum_r", "braum_stun", "braum_death", "braum_victory"]; ALL = MOVES + [f"braum_w_walk@{d}" for d in DIRS]
def load(name): base, _, d = name.partition("@"); return C.Clip(base, int(d) if d else None)

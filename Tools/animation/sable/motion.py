"""Sable's own layer over the workshop (relay_anim): her body, a prism that floats, a mantle with weight, and clips whose ticks come from the rules.
Nothing shared is changed. Import this module first: it chooses her body before the workshop reads one.

Four controls more than Jinwoo has:
  prism  where the middle of the prism is, seen from the ground she stands on, as hands are: right, ahead, up. At most 1.2 metres from her chest
  spin   [turned left, tipped forward, rolled right] in degrees
  open   degrees its three shards stand apart, like a flower
  wind   how far the mantle lifts from her back
"""
import json, math, os, re, sys
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; REPO = HERE.parents[2]
os.environ["RELAY_ANIM_BODY"] = str(HERE / "body.toml"); sys.path.insert(0, str(HERE.parent))
from relay_anim import body, checks, clip as C, cloth, deliver, rig, show
from relay_anim.m3 import *

rig.BODY.update(prism=3, spin=3, open=1, wind=1); C.GROUP.update(prism="prism", spin="prism", open="prism", wind="chest")
SHARDS = ("shard_a", "shard_b", "shard_c")

class Rig(rig.Rig):
    """The prism hangs on two links nobody sees, like a hand on an arm, because the game only keeps turns."""
    def solve(self, c):
        f = super().solve(c); h, D, P = self.head, f["D"], f["P"]; o = P["orbit_1"]; l1, l2 = np.linalg.norm(h["orbit_2"]-h["orbit_1"]), np.linalg.norm(h["prism"]-h["orbit_2"]); d = c["prism"]-o; far = np.linalg.norm(d); L = min(max(far, .06), (l1+l2)*.999); x = unit(d); a = (l1*l1-l2*l2+L*L)/(2*L); pole = v(0, -.3, -1); pole = unit(pole-x*(pole @ x)); mid = o+x*a+pole*math.sqrt(max(l1*l1-a*a, 0)); end = o+x*L
        D["orbit_1"] = cloth.align(h["orbit_2"]-h["orbit_1"], mid-o); D["orbit_2"] = cloth.align(h["prism"]-h["orbit_2"], end-mid); P["orbit_2"], P["prism"] = mid, end; T = D["prism"] = ypr(*c["spin"])
        for b in SHARDS: out = h[b+"_out"]; P[b] = end + T @ (h[b]-h["prism"]); D[b] = T @ axis(np.cross(UP, out), float(c["open"]))
        f["info"].update(reach_prism=far/(l1+l2), tip=end + T @ v(0, 0, .36), wind=float(c["wind"]), open=float(c["open"])); return f

# ---- mantle ------------------------------------------------------------------------------------------------------------------------------
cloth.SKIRT = dict(skirt_fl=("thigh_l", .92), skirt_fr=("thigh_r", .92), tabard=("lead", .55)); cloth.SASH = {}
CHAINS = dict(cape_l=-1, cape_b=0, cape_r=1); STIFF, DAMP = (210, 150, 110), (10., 8.5, 7.)
class Drape(cloth.Drape):
    """The workshop's skirt panels, and the mantle: three lines of three parts, each a weight on a spring in the world. It is stiff, so its own shape counts most: it
    lags, swings on and settles, and it stays a triangle."""
    beat = 26.
    def __init__(self, rig): super().__init__(rig); self.on = True; self.t = 0.
    def step(self, f, root, face, dt):
        D, P, h = f["D"], f["P"], self.rig.head; ahead = P["calf_l"][1]-P["calf_r"][1]; D["lead"] = slerp(D["thigh_r"], D["thigh_l"], smooth(-.25, .25, ahead)); super().step(f, root, face, dt); del D["lead"]
        self.t += dt; W = ypr(face, 0, 0); sec = dt/30/cloth.STEPS; wind = f["info"]["wind"]; T = D["spine_03"]; level = slerp(T, ypr(math.degrees(math.atan2(-T[0, 1], T[1, 1])), 0, 0), .55) if T[2, 2] > .3 else T; back = T @ v(0, -1, 0); back = unit(back*v(1, 1, .25)); bars = [(P[a+s], P[b+s], r) for s in "rl" for a, b, r in (("thigh_", "calf_", .13), ("calf_", "foot_", .11))]
        for name, sx in CHAINS.items():
            o = P["spine_03"] + T @ (h[name+"1"]-h["spine_03"]); R = T
            for i in range(3):
                b = f"{name}{i+1}"; rest = h[f"{name}{i+2}"]-h[b] if i < 2 else (h[b]-h[f"{name}{i}"])*1.0; L = np.linalg.norm(rest); wave = math.sin(2*math.pi*(self.t/self.beat - i*.15 + sx*.2))
                goal = unit(level @ unit(rest)*.80 + v(0, 0, -.20) + back*(wind*(.42 - .05*i) + .035*wave*(.4+wind)) + T @ v(sx*(.16*wind + .02*wave), 0, 0)); g = root + W @ (o + goal*L); p, vel = self.x.get(b, (g, v(0, 0, 0))); g0 = self.x.get(b+"!", g)
                for k in range(cloth.STEPS): now = g0+(g-g0)*(k+1)/cloth.STEPS; vel = (vel+STIFF[i]*(now-p)*sec)*np.exp(-DAMP[i]*sec); p = p+vel*sec
                self.x[b], self.x[b+"!"] = (p, vel), g; want = W.T @ (p-root)
                for _ in range(2):
                    want = o + unit(want-o)*L
                    for A, B, r in bars:
                        near = A+(B-A)*np.clip((want-A) @ (B-A)/((B-A) @ (B-A)), 0, 1); gap = want-near; n = np.linalg.norm(gap)
                        if n < r: want = near+unit(gap+back*.08)*r
                    want[2] = max(want[2], (.45, .20, .06)[i]*min(1., o[2]))
                R = cloth.align(R @ rest, unit(want-o)) @ R; D[b], P[b] = R, o; o = o + R @ rest
        return f
cloth.Drape = show.Drape = Drape

RIG = None
if body.RIG_FILE.exists():
    RIG = Rig(body.RIG_FILE); o = json.loads(body.RIG_FILE.read_text())["shards"]; RIG.head.update({b+"_out": np.array(o[b]) for b in SHARDS})
    for m in (C, checks, show, deliver.C): m.RIG = RIG
C.CLIPS = HERE / "clips"; deliver.OUT = HERE / "fbx"; deliver.NOTE = deliver.OUT / "made-from.json"

_mix = C.mix
def mix(a, b, w):
    """From one move into the next the prism goes round her, not through her: it is carried by turns, in the workshop as in the game."""
    out = _mix(a, b, w)
    if "prism" in a and "prism" in b: p, q = a["prism"], b["prism"]; r, s = np.hypot(p[0], p[1]), np.hypot(q[0], q[1]); x, y = math.atan2(-p[0], p[1]), math.atan2(-q[0], q[1]); g, z = x+(y-x)*w, r+(s-r)*w; out["prism"] = v(-math.sin(g)*z, math.cos(g)*z, p[2]+(q[2]-p[2])*w)
    return out
C.mix = mix

# ---- the rules -------------------------------------------------------------------------------------------------------------------------
SIM = REPO / "Game/Packages/com.relay.core/Runtime/Sim"; KIT = SIM / "Heroes/Sable/SableKit.cs"; TABLE = SIM / "Stats/StatTable.cs"; SPEC = REPO / "SPEC.md"
up = lambda seconds: math.ceil(float(seconds)*30 - 1e-6)
def from_spec(text=None):
    """Her numbers as SPEC 11, 15 and the shared defaults give them, in ticks and metres."""
    text = text or SPEC.read_text(); row = [x.strip() for x in re.search(r"\| D \| Sable.*", text).group(0).split("|")]; _, reach, period = row[6-1].split(" / "); wind, bolt = row[7-1].split(" / "); kit = re.search(r"### Sable / zone mage\s+(.*)", text).group(1)
    q = re.search(r"strip ([\d.]+) × ([\d.]+) m after ([\d.]+) s", kit).groups(); e = re.search(r"within ([\d.]+) m, radius ([\d.]+) m, ([\d.]+) s duration", kit).groups(); r = re.search(r"R, \d+ s, ([\d.]+) s warning, radius ([\d.]+) m within ([\d.]+) m", kit).groups(); w = re.search(r"windups are ([\d.]+) s and recovery ([\d.]+) s", text).groups(); shield = re.search(r"gain \d+ shield for ([\d.]+) s", kit).group(1)
    return dict(speed=float(row[4]), basic=up(wind.split()[0]), period=int(float(period.split()[0])*30), reach=float(reach), bolt=float(bolt.split()[0]), cast=up(w[0]), free=up(float(w[0])+float(w[1]))+1, crack=up(q[2]), strip_long=float(q[0]), strip_wide=float(q[1]), glyph=float(e[1]), glyph_far=float(e[0]), glyph_ticks=up(e[2]), eclipse=up(r[0]), eclipse_wide=float(r[1]), eclipse_far=float(r[2]), guard=6, shield=up(shield))
def stats(table=None, maker=None):
    """Her row in the table of stats: speed, range, period, windup, each by the name HeroStats gives it, so a new column shifts nothing."""
    row = re.search(r'new HeroStats\("Sable",(.*)', table or TABLE.read_text()); names = re.search(r"HeroStats\(string name, ([^)]*)\)", maker or TABLE.with_name("HeroStats.cs").read_text())
    if not row or not names: raise ValueError(f"no {'row for Sable in ' + TABLE.name if not row else 'constructor in HeroStats.cs'}: did the table of stats change its shape?")
    got = dict(zip((p.split()[-1] for p in names.group(1).split(",")), re.findall(r"Line\([^)]*\)|[\d_]+", row.group(1)))); out = {}
    for ours, theirs in dict(speed="moveSpeedMm", reach="rangeMm", period="basicHundredths", basic="windupTicks").items():
        if not re.fullmatch(r"[\d_]+", got.get(theirs, "")): raise ValueError(f"no number '{theirs}' for Sable in {TABLE.name}")
        out[ours] = int(got[theirs].replace("_", ""))
    return dict(basic=out["basic"], period=out["period"]//100, reach=out["reach"]/1000, speed=out["speed"]/1000)
def rules(kit=None, table=None):
    """Every number a move of hers depends on. Basic attack and speed: the table of stats. Abilities: her kit once it is on main (T-136), SPEC.md until then."""
    out = from_spec() | stats(table); kit = kit or (KIT.read_text() if KIT.exists() else None)
    if not kit: return out
    kit = re.sub(r"//.*", "", kit); num = lambda x: int(x.replace("_", ""))
    def part(k):
        m = re.search(rf"\b{k}: new AbilityDef\(", kit); deep, i = 1, m.end()
        while deep: deep += {"(": 1, ")": -1}.get(kit[i], 0); i += 1
        return kit[m.end():i]
    def must(k, name):
        m = re.search(rf"\b{name}: ([\d_]+)", part(k))
        if not m: raise ValueError(f"no '{name}' for her {k.upper()} in {KIT.name}")
        return num(m.group(1))
    out.update(cast=must("q", "releaseTick"), free=must("q", "controlTick"), crack=must("q", "firstTick"), strip_long=must("q", "lengthMm")/1000, strip_wide=must("q", "radiusMm")/500, glyph=must("e", "radiusMm")/1000, glyph_far=must("e", "rangeMm")/1000, glyph_ticks=must("e", "count")*must("e", "everyTicks"), eclipse=must("r", "firstTick"), eclipse_wide=must("r", "radiusMm")/1000, eclipse_far=must("r", "rangeMm")/1000, guard=must("w", "windowTicks"), shield=int(re.search(r"new ShieldDef\([^)]*?\bticks: (\d+)", part("w")).group(1))); out["bolt"] = num(re.search(r"projectileSpeedMmPerSec: ([\d_]+)", kit).group(1))/1000
    return out
RULES = rules()

_read = C.read
def read(name):
    """A clip file is drawn for certain ticks and says for which: [marks] shot = { rule = "basic", drawn = 7 }. When the rules say another tick, everything before and
    after it is stretched to fit. So no hit time is typed as a fact, only as a drawing."""
    src = _read(name); marks = {} if src.get("fitted") else src.get("marks", {}); there, here = [0.], [0.]          # another clip's upper body comes fitted already
    for m in sorted(marks.values(), key=lambda m: m["drawn"]): there.append(float(m["drawn"])); here.append(float(RULES[m["rule"]]))
    if len(there) > 1:
        def to(t): return float(np.interp(t, there, here)) if t <= there[-1] else t-there[-1]+here[-1]
        for k in ("key", "feet"):
            if k in src: src[k] = [dict(x, at=to(x["at"])) for x in src[k]]
        src["ticks"] = int(math.ceil(to(src["ticks"])-1e-9))
    if src.get("speed") == "rules": src["speed"] = RULES["speed"]
    src.setdefault("lands", {}).update({n: RULES[m["rule"]] for n, m in marks.items()}); src["fitted"] = True; return src
C.read = read

class Clip(C.Clip):
    def frames(self, per_tick=2): Drape.beat = self.ticks/max(1, round(self.ticks/26)) if self.loop else 26.; f = super().frames(per_tick); Drape.beat = 26.; return f

DIRS = (0, 45, 90, 135, 180, -135, -90, -45)
MOVES = ["sable_idle", "sable_run", "sable_bolt", "sable_q", "sable_w", "sable_w_hit", "sable_e", "sable_r", "sable_stun", "sable_death", "sable_victory"]; ALL = MOVES + [f"sable_bolt_walk@{d}" for d in DIRS]
def load(name): base, _, d = name.partition("@"); return Clip(base, int(d) if d else None)

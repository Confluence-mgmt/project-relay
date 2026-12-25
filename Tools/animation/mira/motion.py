"""Mira's own layer over the workshop (relay_anim): her body, a staff that turns in her fist, eight beads that go where a move sends them, and clips whose ticks come
from the rules. Nothing shared is changed. Import this module first: it chooses her body before the workshop reads one.

Controls more than Jinwoo has:
  staff    [turned left, leaned forward, leaned right] in degrees, seen from herself and not from her chest. 0, 0, 0 stands upright and its ring looks ahead. 90 forward: it points ahead
  centre   the middle of the circle of beads, a place in front of her as hand_r is
  ring     [radius, leaned forward, leaned right] of that circle. 0, 0 lies level, 90 forward stands like a wheel that looks ahead
  spin     how far the circle has turned, in degrees. It counts on, so that it never turns back
  wind     how far coat and braid lift
Hand and forearm follow the staff as far as a wrist goes. The rest is her grip, which may give a little."""
import json, math, os, re, sys
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; REPO = HERE.parents[2]
os.environ["RELAY_ANIM_BODY"] = str(HERE / "body.toml"); sys.path.insert(0, str(HERE.parent))
from relay_anim import body, checks, clip as C, cloth, deliver, rig, show
from relay_anim.m3 import *
from relay_anim.tracks import curve

BEADS = 8; WRIST, GRIP, MID = 60., 55., 95.          # degrees a wrist bends, how far the staff may lie askew in the fist, the middle of what the forearm turns through
rig.BODY.update(staff=3, centre=3, ring=3, spin=1, wind=1); C.GROUP.update(staff="hands", centre="beads", ring="beads", spin="beads", wind="chest")
def basis(a, b): a = unit(a); b = unit(b - a*(a @ b)); return np.column_stack([a, b, np.cross(a, b)])

class Rig(rig.Rig):
    def __init__(self, path):
        super().__init__(path); g = {k: np.array(x) if isinstance(x, list) else x for k, x in json.loads(Path(path).read_text())["held"].items()}; self.g = g; self.S0 = basis(g["along"], g["face"]); h = self.head
        self.arms = [(np.linalg.norm(h[f"bead_{i}b"] - h[f"bead_{i}a"]), np.linalg.norm(g["beads"][i] - h[f"bead_{i}b"])) for i in range(BEADS)]
    def beads(self, c):
        """Where the eight are, in her own space."""
        r, fwd, right = c["ring"]; M = ypr(0, fwd, right); a = np.radians(c["spin"] + np.arange(BEADS)*360/BEADS); return c["centre"] + np.column_stack([-np.sin(a), np.cos(a), 0*a])*r @ M.T
    def solve(self, c):
        f = super().solve(c); D, P, h, g, info = f["D"], f["P"], self.head, self.g, f["info"]; want = ypr(*c["staff"]) @ basis(UP, FWD) @ self.S0.T
        low, end = "lowerarm_r", "hand_r"; arm = unit(h[end] - h[low]); base = D[low]; q = quat(base.T @ want); tw = (math.degrees(2*math.atan2(float(q[1:] @ arm), q[0])) - MID + 180) % 360 - 180 + MID          # the seam lies where this arm never goes
        lim = float(np.clip(tw, MID-150, MID+150)); D["upperarm_r"] = D["upperarm_r"] @ axis(unit(h[low] - h["upperarm_r"]), lim*.2); D[low] = base @ axis(arm, lim*.6); near = base @ axis(arm, lim); off = angle(near.T @ want); D[end] = slerp(near, want, min(1., WRIST/max(off, 1e-6))); info["wrist"] = min(off, WRIST); info["grip"] = max(0., off-WRIST)
        P["staff"] = P[end] + D[end] @ (h["staff"] - h[end]); D["staff"] = want; D["middle_01_r"] = D[end]; P["middle_01_r"] = P[end] + D[end] @ (h["middle_01_r"] - h[end]); info["knuckles_r"] = P["staff"].copy()
        P["bell"] = P["staff"] + want @ (h["bell"] - h["staff"]); D["bell"] = cloth.align(want @ g["bell"], v(0, 0, -1)) @ want
        for s in "rl": b = f"sleeve_{s}"; p = f"lowerarm_{s}"; P[b] = P[p] + D[p] @ (h[b] - h[p]); D[b] = self.hang(b, D[p], v(0, 0, -1))
        self.place(f, self.beads(c)); info["ring"] = P["staff"] + want @ unit(g["along"])*g["ring"]; info["foot"] = P["staff"] - want @ unit(g["along"])*g["foot"]; info["look"] = want @ unit(g["face"]); info["wind"] = float(c["wind"]); return f
    def hang(self, b, turn, down):
        """A sleeve hangs towards down, but stays round its arm."""
        s = b[-1]; ax = unit(turn @ (self.head["hand_"+s] - self.head["lowerarm_"+s])); g = down - ax*(down @ ax)*.55; n = np.linalg.norm(g); d = turn @ self.g[b]; g = g/max(n, 1e-6) + d*.25*(1-smooth(.2, .8, n)); return cloth.align(d, unit(g)) @ turn if n > .05 else turn
    def place(self, f, at):
        """Two bones carry each bead to its place."""
        D, P, h = f["D"], f["P"], self.head; f["info"]["beads"] = np.zeros((BEADS, 3))
        for i, want in enumerate(at):
            a, b = f"bead_{i}a", f"bead_{i}b"; l1, l2 = self.arms[i]; o = P["pelvis"] + D["pelvis"] @ (h[a] - h["pelvis"]); d = want - o; L = float(np.clip(np.linalg.norm(d), abs(l1-l2)+.01, (l1+l2)*.999)); x = unit(d); side = unit(np.cross(x, UP) + v(0, .01, 0)); k = (l1*l1 - l2*l2 + L*L)/(2*L); m = o + x*k + side*np.sqrt(max(l1*l1-k*k, 0)); tip = o + x*L
            P[a] = o; D[a] = cloth.align(h[b] - h[a], m - o); P[b] = m; D[b] = cloth.align(self.g["beads"][i] - h[b], tip - m); f["info"]["beads"][i] = tip

# ---- coat, tabard, sleeves, bell and braid ----------------------------------------------------------------------------------------------------------------
cloth.SKIRT = dict(skirt_fl=("thigh_l", .92), skirt_fr=("thigh_r", .92), skirt_sl=("thigh_l", .45), skirt_sr=("thigh_r", .45), skirt_b=(None, 0)); cloth.SASH = dict(sash_a=1)
class Drape(cloth.Drape):
    """The workshop's panels and front cloth, and on top: the coat fills with wind and never lets a leg through, the bell swings, sleeves and braid follow late."""
    def step(self, f, root, face, dt):
        f = super().step(f, root, face, dt); D, P, h = f["D"], f["P"], self.rig.head; W = ypr(face, 0, 0); sec = dt/30/cloth.STEPS; wind = f["info"].get("wind", 0.)
        def swing(key, goal, stiff, damp):
            """A weight on a spring in the world."""
            g = root + W @ goal; p, vel = self.x.get(key, (g, v(0, 0, 0))); g0 = self.x.get(key+"!", g)
            for i in range(cloth.STEPS): now = g0 + (g-g0)*(i+1)/cloth.STEPS; vel = (vel + stiff*(now-p)*sec)*np.exp(-damp*sec); p = p + vel*sec
            self.x[key], self.x[key+"!"] = (p, vel), g; return W.T @ (p-root)
        legs = [P[a+s] + D[a+s] @ v(0, y, z) for s in "rl" for a, y, z in (("thigh_", .05, -.22), ("thigh_", .06, -.33), ("calf_", .04, 0), ("calf_", 0, -.22), ("foot_", -.05, 0), ("ball_", 0, 0))]
        for name, air, room in (("skirt_fl", 2, .16), ("skirt_fr", 2, .19), ("skirt_sl", 9, .18), ("skirt_sr", 9, .20), ("skirt_b", 26, .13)):
            for k, tip in (("1", h[name+"2"]), ("2", h[name+"2"] + unit(h[name+"2"]-h[name+"1"])*.47)):
                b = name+k; o = P[b]; d = D[b] @ (tip - h[b]); L = np.linalg.norm(d); out = unit((D["pelvis"] @ (h[name+"1"]*v(1, 1, 0)))*v(1, 1, 0)); side = np.cross(UP, out); d = axis(np.cross(-UP, out), air*wind*(1. if k == "1" else .5)) @ d; need = d @ out
                for q in legs:
                    r = q - o; deep = -r[2]
                    if .05 < deep < L*1.15 and abs(r @ side) < .22: need = max(need, (r @ out + room*(1 - (r @ side)/.22*(r @ side)/.22*.6))*min(1.6, L/deep*max(.2, -unit(d)[2])))
                d = unit(d + out*max(0., need - d @ out))*L; d = unit(d)*L
                if (o+d)[2] < .06: up = (.06 - (o+d)[2]); d = unit(d + out*up*1.2 + UP*up)*L
                D[b] = cloth.align(D[b] @ (tip - h[b]), d) @ D[b]
                if k == "1": P[name+"2"] = o + D[b] @ (h[name+"2"] - h[b])
        for s in "rl": b = f"sleeve_{s}"; o = P[b]; p = swing(b, o + v(0, 0, -.30), 330, 9); D[b] = self.rig.hang(b, D["lowerarm_"+s], unit(p-o))
        o = P["bell"]; p = swing("bell", o + v(0, 0, -.25), 420, 3.2); d = unit(p-o); S = D["staff"]; look = S @ unit(self.rig.g["face"]); tilt = d @ look
        d = unit(d - look*np.sign(tilt)*max(0., abs(tilt)-.55)); D["bell"] = cloth.align(S @ self.rig.g["bell"], d) @ S
        balls = [(P["spine_03"], .185), (P["spine_02"], .17), (P["pelvis"], .20), (P["neck_01"], .125)]; back = unit((D["spine_03"] @ v(0, -1, 0))*v(1, 1, .3)); R = D["Head"]; o = P["Head"] + R @ (h["hair_1"] - h["Head"])
        for i in range(3):
            b = f"hair_{i+1}"; rest = h[f"hair_{i+2}"] - h[b] if i < 2 else unit(h[b] - h["hair_2"])*.24; L = np.linalg.norm(rest); goal = unit(v(0, 0, -1)*.8 + unit(D["spine_03"] @ rest)*.25 + back*(.10+wind*.55)); want = swing(b, o + goal*L, (260, 170, 110)[i], (8, 7, 6)[i])
            for _ in range(2):
                want = o + unit(want-o)*L
                for q, r in balls:
                    gap = want-q; n = np.linalg.norm(gap)
                    if n < r+.045: want = q + unit(gap + back*.10)*(r+.045)
            want[2] = max(want[2], .05); R = cloth.align(R @ rest, unit(want-o)) @ R; D[b], P[b] = R, o; o = o + R @ rest
        self.rig.place(f, f["info"]["beads"].copy()); return f
cloth.Drape = show.Drape = Drape

RIG = Rig(body.RIG_FILE) if body.RIG_FILE.exists() else None
if RIG:
    for m in (C, checks, show, deliver.C): m.RIG = RIG
C.CLIPS = HERE / "clips"; deliver.OUT = HERE / "fbx"; deliver.NOTE = deliver.OUT / "made-from.json"

# ---- the rules -------------------------------------------------------------------------------------------------------------------------------------------
SIM = REPO / "Game/Packages/com.relay.core/Runtime/Sim"; KIT, STATS, SPEC = SIM / "Heroes/Mira/MiraKit.cs", SIM / "Stats/StatTable.cs", REPO / "SPEC.md"
def from_spec(text):
    """SPEC 05, 11, 14, 15: what holds until her kit is on main (T-138)."""
    row = re.search(r"\| F \| Mira [^|]*\|[^|]*\| ([\d.]+) \| \d+ / ([\d.]+) / ([\d.]+) s \| ([\d.]+) s / (\d+) m/s", text).groups(); wind, rest = (float(x) for x in re.search(r"active windups are ([\d.]+) s and recovery ([\d.]+) s", text).groups()); say = text[text.index("### Mira / independent battle mystic"):]
    n = lambda p: float(re.search(p, say).group(1)); tick = lambda s: math.ceil(round(s*30, 6)); w = tick(wind); beats = [int(x) for x in re.search(r"R pulses at \+(\d+), \+(\d+) and \+(\d+)", text).groups()]
    return dict(speed=float(row[0]), reach=float(row[1]), period=tick(float(row[2])), basic=tick(float(row[3])), basic_speed=float(row[4]), bolt=w, bolt_free=w+tick(rest)+1, bolt_far=n(r"Q, \d+ s, (\d+) m piercing"), bolt_wide=1., bolt_speed=20., guard=6, guard_half=60, beacon=w, beacon_free=w+tick(rest)+1, beacon_ticks=tick(n(r"place beacon within \d+ m for (\d+) s")), beacon_far=n(r"place beacon within (\d+) m"),
        field=w, field_free=w+tick(rest)+1, field_every=beats[0], field_beats=len(beats), field_r=n(r"R, \d+ s, (\d+) m field"), field_far=n(r"field within (\d+) m"))
def from_kit(kit, stats):
    """The same numbers from the simulation's own files."""
    kit = re.sub(r"//.*", "", kit); num = lambda x: int(x.replace("_", ""))
    def part(k):
        m = re.search(rf"\b{k}: new AbilityDef\(", kit); deep, i = 1, m.end()
        while deep: deep += {"(": 1, ")": -1}.get(kit[i], 0); i += 1
        return kit[m.end():i]
    get = lambda text, name: num(re.search(rf"\b{name}: ([\d_]+)", text).group(1)); q, w, e, r = (part(k) for k in "qwer"); m = re.search(r'HeroStats\("Mira",(?: Line\([^)]*\),){4} [\d_]+, ([\d_]+), ([\d_]+), ([\d_]+), (\d+)', stats); speed, reach, period, wind = (num(x) for x in m.groups())
    return dict(speed=speed/1000, reach=reach/1000, period=math.ceil(period/100), basic=wind, basic_speed=get(kit, "projectileSpeedMmPerSec")/1000, bolt=get(q, "releaseTick"), bolt_free=get(q, "controlTick"), bolt_far=get(q, "rangeMm")/1000, bolt_wide=get(q, "widthMm")/1000, bolt_speed=get(q, "speedMmPerSec")/1000, guard=get(w, "windowTicks"), guard_half=get(w, "halfAngleDegrees"),
        beacon=get(e, "riseTick"), beacon_free=get(e, "controlTick"), beacon_ticks=get(e, "ticks"), beacon_far=get(e, "rangeMm")/1000, field=get(r, "startTick"), field_free=get(r, "controlTick"), field_every=get(r, "everyTicks"), field_beats=get(r, "pulses"), field_r=get(r, "radiusMm")/1000, field_far=get(r, "rangeMm")/1000)
def rules(): out = from_spec(SPEC.read_text()); return out | (from_kit(KIT.read_text(), STATS.read_text()) if KIT.exists() else {})
RULES = rules()

_read = C.read
def read(name):
    """A clip file is drawn for certain ticks and says for which: [marks] strike = { rule = "bolt", drawn = 6 }. When the rules say another tick, everything before and after it is
    stretched to fit. So no hit time is ever typed as a fact, only as a drawing."""
    src = _read(name); marks = {} if src.get("fitted") else src.get("marks", {}); there, here = [0.], [0.]
    for m in sorted(marks.values(), key=lambda m: m["drawn"]):
        if m["drawn"] > there[-1]: there.append(float(m["drawn"])); here.append(float(RULES[m["rule"]]))
    if len(there) > 1:
        def to(t): return float(np.interp(t, there, here)) if t <= there[-1] else t - there[-1] + here[-1]
        for k in ("key", "feet", "air"):
            if k in src: src[k] = [dict(x, at=to(x["at"])) for x in src[k]]
        if isinstance(src.get("turn"), list): src["turn"] = [[to(t), d] for t, d in src["turn"]]
        src["ticks"] = int(math.ceil(to(src["ticks"]) - 1e-9))
    if src.get("speed") == "rules": src["speed"] = RULES["speed"]*src.get("pace", 1.)
    src.setdefault("lands", {}).update({n: RULES[m["rule"]] for n, m in marks.items()}); src["fitted"] = True; return src
C.read = read

class Clip(C.Clip):
    def __init__(self, name, direction=None):
        super().__init__(name, direction)
        far = self.src.get("turn", 360. if self.loop else 0.)          # how far the circle of beads goes round in this clip: one number, or [tick, degrees] pairs. It starts where the idle has it
        if isinstance(far, list): f = curve([(t, np.array([HOME+d]), "soft", "soft") for t, d in far])
        else: f = lambda t, n=self.ticks: np.array([HOME + far*t/n])
        self.body.f["spin"] = f
    def lift(self, f, t):
        g = super().lift(f, t)
        if g is not f:
            M = g["D"]["pelvis"] @ f["D"]["pelvis"].T; go = lambda p: g["P"]["pelvis"] + (p - f["P"]["pelvis"]) @ M.T; g["info"].update({k: go(f["info"][k]) for k in ("ring", "foot", "beads")}, look=M @ f["info"]["look"])
        return g

HOME = 12.                               # degrees: where the first bead stands when she waits
DIRS = (0, 45, 90, 135, 180, -135, -90, -45)
MOVES = ["mira_idle", "mira_run", "mira_bolt", "mira_bolt_back", "mira_q", "mira_w", "mira_w_hit", "mira_e", "mira_swap_out", "mira_swap_in", "mira_r", "mira_stun", "mira_death", "mira_victory"]; ALL = MOVES + [f"mira_bolt_walk@{d}" for d in DIRS]
def load(name): base, _, d = name.partition("@"); return Clip(base, int(d) if d else None)

"""python3 -m unittest discover Tools/animation/tests. Needs numpy, not Blender. Each check must also catch its own fault."""
import copy, json, re, sys, tempfile, tomllib, unittest
from pathlib import Path
from unittest import mock
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from relay_anim import checks, clip as C, deliver
from relay_anim.body import RIG_FILE
from relay_anim.m3 import axis, slerp
from relay_anim.rig import Rig
from relay_anim.tracks import curve

MOVES = ("jinwoo_idle", "jinwoo_basic_r", "jinwoo_basic_l", "jinwoo_basic_r_step", "jinwoo_basic_l_step", "jinwoo_w", "jinwoo_w_hold", "jinwoo_w_hit", "jinwoo_w_down", "jinwoo_e", "jinwoo_r", "jinwoo_stun", "jinwoo_death", "jinwoo_victory")
DIRS = (None, 0, 45, 90, 135, 180, -135, -90, -45)


def broken(name, direction=None, change=None, wrap=None):
    c = C.Clip(name, direction)
    if change: change(c)
    if wrap:
        old = c.controls; c.controls = lambda t: wrap(t, old(t))
    return " | ".join(checks.run(c)[0])


class Clips(unittest.TestCase):
    def test_q_passes_every_check_standing_and_in_eight_directions(self):
        for d in DIRS: self.assertEqual(checks.run(C.Clip("jinwoo_q", d))[0], [], f"direction {d}")
    def test_run_passes_every_check(self): self.assertEqual(checks.run(C.Clip("jinwoo_run"))[0], [])
    def test_hit_ticks_are_the_ones_in_the_spec(self):
        c = C.Clip("jinwoo_q"); self.assertEqual((c.hits, c.ticks), ([5, 14, 23, 32, 48], 57))
    def test_every_other_move_passes_every_check(self):
        for n in MOVES: self.assertEqual(checks.run(C.Clip(n))[0], [], n)
    def test_moves_land_when_the_simulation_says(self):
        kit = (Path(__file__).resolve().parents[3] / "Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs").read_text(); num = lambda pat: [int(x) for x in re.search(pat, kit, re.S).groups()]
        stats = (Path(__file__).resolve().parents[3] / "Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs").read_text()  # his basic is in the table of stats since T-110
        windup = int(re.search(r'new HeroStats\("Jinwoo", (?:Line\([^)]*\), ){4}(?:[\d_]+, ){4}(\d+),', stats).group(1)); a, count, every, last = num(r"strikes: new StrikeDef\(firstTick: (\d+), count: (\d+), everyTicks: (\d+).*?finisher: new StrikeDef\(firstTick: (\d+)")
        self.assertEqual([C.Clip("jinwoo_basic_r").hits, C.Clip("jinwoo_basic_l").hits], [[windup]]*2); self.assertEqual(C.Clip("jinwoo_q").hits, [a+i*every for i in range(count)] + [last])
        control, = num(r"q: new AbilityDef\(cooldownTicks: [\d_]+, controlTick: (\d+)"); self.assertEqual(C.Clip("jinwoo_q").ticks, control)
        start, ticks = num(r"e: new AbilityDef\(.*?dash: new DashDef\(firstTick: (\d+), ticks: (\d+)"); flying = [k["at"] for k in C.Clip("jinwoo_e").src["feet"] if k["at"] < 10 and k.get("foot_l", [0]*5)[2] > 0]; planted = min(k["at"] for k in C.Clip("jinwoo_e").src["feet"] if k["at"] > flying[-1])
        self.assertEqual((int(flying[0]), planted), (start, start + ticks))
    def test_the_dragon_kick_strikes_when_the_simulation_lets_the_dragon_go(self):
        kit = (Path(__file__).resolve().parents[3] / "Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs").read_text(); num = lambda pat: [int(x) for x in re.search(pat, kit, re.S).groups()]; c = C.Clip("jinwoo_r")
        free, = num(r"r: new AbilityDef\(cooldownTicks: [\d_]+, controlTick: (\d+)"); shot, = num(r"releaseTick: (\d+)"); rise, = num(r"r: new AbilityDef\(.*?dash: new DashDef\(firstTick: (\d+)")
        for rise_, shot_, free_ in ((rise, shot, free), (3, 12, 24), (3, 13, 26), (4, 14, 27)):          # the rules file as it is, R108, and R108 moved a little: always up before, down on the tick, in guard at the end
            at = lambda t: c.pose(C.fit(c, t, rise=rise_, strike=shot_, free=free_)); heel = lambda t: at(t)["P"]["foot_r"][2] - C.RIG.head["foot_r"][2]; self.assertLess(at(rise_*.8)["P"]["ball_r"][2] - C.RIG.head["ball_r"][2], .02); self.assertLess(heel(shot_), .12); self.assertGreater(max(heel(t) for t in np.arange(rise_, shot_, .25)), 2.5); self.assertGreater(at(shot_)["P"]["foot_r"][1], .6)
            for b in ("hand_r", "hand_l", "Head", "foot_r"): self.assertLess(np.linalg.norm(at(free_)["P"][b] - c.pose(c.ticks)["P"][b]), .001)
        self.assertLessEqual(abs(c.src["strike"] - shot), 2, "too far to stretch: draw it again"); self.assertLessEqual(abs(c.src["free"] - free), 4)
    def test_he_walks_to_every_side_behind_his_block(self):
        """R109: the body stays on the aim, only the legs follow the walk."""
        still = C.Clip("jinwoo_w_hold").pose(0)
        for d in DIRS[1:]:
            c = C.Clip("jinwoo_w_walk", d); self.assertEqual(checks.run(c)[0], [], d)
            for t in range(0, 22, 2):
                P = c.pose(t)["P"]; mid = (P["hand_r"]+P["hand_l"])/2; self.assertLess(abs(np.degrees(np.arctan2(mid[0], mid[1]))), 25, f"{d}: the guard leaves the aim at {t}"); self.assertLess(abs(mid[2]-(still["P"]["hand_r"]+still["P"]["hand_l"])[2]/2), .16)
    def test_he_steps_under_the_punch_and_the_punch_stays_the_same(self):
        """The match moves him, never the clip: in the rules he walks after his target in the windup, up to 1.1 m (T-090). His legs take two steps, arms and chest are those of the punch Michael likes."""
        for s in "rl":
            stand, step = C.Clip(f"jinwoo_basic_{s}"), C.Clip(f"jinwoo_basic_{s}_step"); self.assertEqual((step.hits, step.ticks, step.where(0)[1]), (stand.hits, stand.ticks, 0)); self.assertAlmostEqual(step.where(6)[1], C.STEP); self.assertAlmostEqual(step.where(22)[1], C.STEP)
            for t in np.arange(0, 22.1, .5):
                a, b = stand.pose(t), step.pose(t)
                for bone in ("hand_r", "hand_l", "Head", "spine_03", "pelvis"): self.assertLess(np.linalg.norm(a["P"][bone]-b["P"][bone]), 1e-6, f"{bone} at {t}")
            for f in ("foot_r", "foot_l"): self.assertGreater(max(step.pose(t)["P"][f][2] for t in np.arange(0, 6, .25)) - step.pose(0)["P"][f][2], .08, f"{f} does not step")
    def test_the_engine_can_blend_the_step_by_its_length(self):
        """Unity mixes the finished clips bone by bone and moves the root as far as the match says. For any length the feet still stand still between the steps."""
        def mixed(a, b, w):
            D, P, loc = {}, {}, lambda f, n, p: f["D"][p].T @ f["D"][n] if p else f["D"][n]
            for n in C.RIG.names:
                p = C.RIG.parent[n]; q = slerp(loc(a, n, p), loc(b, n, p), w); D[n] = D[p] @ q if p else q
                P[n] = a["P"][n]*(1-w)+b["P"][n]*w if n in ("root", "pelvis") else P[p] + D[p] @ (C.RIG.head[n]-C.RIG.head[p])
            return P
        for s in "rl":
            stand, step = C.Clip(f"jinwoo_basic_{s}"), C.Clip(f"jinwoo_basic_{s}_step")
            for w in (.33, .66):
                for foot, still in (("ball_l", (0, 2.4)), ("ball_r", (3.4, 4.6)), ("ball_l", (6.2, 9.8))):
                    p = [mixed(stand.pose(t), step.pose(t), w)[foot]+step.where(t)*w for t in np.arange(*still, .4)]; self.assertLess(max(np.linalg.norm((x-p[0])[:2]) for x in p), .07, f"{s} {foot} {still} {w}")
    def test_the_block_is_shut_within_three_ticks_and_holds_together(self):
        up, hold, hit, down = (C.Clip(f"jinwoo_w{x}") for x in ("", "_hold", "_hit", "_down")); want = hold.pose(0)["P"]
        for h in ("hand_r", "hand_l"):
            self.assertLess(np.linalg.norm(up.pose(3)["P"][h]-want[h]), .05); self.assertLess(want["Head"][2]-.25, want[h][2]); self.assertLess(abs(want[h][0]), .20)
            for a, b in ((up.pose(up.ticks), want), (hit.pose(0)["P"], want), (hit.pose(hit.ticks)["P"], want), (down.pose(0)["P"], want)): a = a.get("P", a); self.assertLess(np.linalg.norm(a[h]-b[h]), .02)
    def test_his_fists_go_straight_from_ready_to_his_face(self):
        """From any moment of the idle, with the blend the game makes (HeroActor.Share). They sank from 1.30 to 1.04 m first when the clip still began in the low stance."""
        idle, up = C.Clip("jinwoo_idle"), C.Clip("jinwoo_w"); blend = tomllib.loads((Path(__file__).resolve().parents[2]/"effects/jinwoo.toml").read_text())["moves"]["w"]["blend"]; self.assertLessEqual(blend, 3)
        for t0 in range(0, idle.ticks, 3):
            old, end = idle.controls(t0), up.pose(3)["P"]
            for h in ("hand_r", "hand_l"):
                way = [C.RIG.solve(C.mix(old, up.controls(t), 1-(1-min(1, t/blend))**2))["P"][h] for t in np.arange(0, 3.01, .25)]; low = min(way[0][2], end[h][2]); self.assertGreater(min(p[2] for p in way), low-.03, f"{h} from {t0}")
                self.assertLess(sum(np.linalg.norm(b-a) for a, b in zip(way, way[1:])), np.linalg.norm(way[-1]-way[0])+.2, f"{h} from {t0} makes a detour")
    def test_ready_means_hands_up(self):
        c = C.Clip("jinwoo_idle"); self.assertTrue(60 <= c.ticks <= 90); sway = [c.pose(t)["P"]["pelvis"][:2] for t in range(c.ticks)]; self.assertGreater(np.ptp(np.array(sway), 0).max(), .20)
        for t in range(0, c.ticks, 6): p = c.pose(t); self.assertGreater(min(p["info"]["knuckles_r"][2], p["info"]["knuckles_l"][2]), p["P"]["Head"][2]-.30, t)
    def test_the_fbx_carries_his_cloth(self):
        f = C.Clip("jinwoo_q").frames(); hem = lambda i: np.degrees(np.arccos((np.trace(f[i]["D"]["skirt_fr1"].T @ f[0]["D"]["skirt_fr1"]) - 1)/2)); self.assertGreater(max(hem(i) for i in range(len(f))), 15)
    def test_same_source_gives_the_same_clip(self):
        self.assertEqual(C.fingerprint(C.Clip("jinwoo_q", 45).frames()), C.fingerprint(C.Clip("jinwoo_q", 45).frames()))
    def test_punches_land_in_the_same_place_whichever_way_he_runs(self):
        for h, s in zip((5, 14, 23, 32, 48), "rlrlr"):
            spots = [C.Clip("jinwoo_q", d).pose(h)["info"]["knuckles_"+s] for d in DIRS[1:]]
            self.assertLess(max(abs(p[0] - spots[0][0]) for p in spots), .12, f"hit {h} drifts sideways")


def shifted(at, to, name="jinwoo_q"):
    """Q with one key moved to another tick."""
    c = C.Clip(name); src = copy.deepcopy(c.src)
    for k in src["key"]:
        if k["at"] == at: k["at"] = to
    c.body = C.Body(src); return " | ".join(checks.run(c)[0])


FREE = RIG_FILE.parent / "ubc_male.json"        # the free body, arms out in a T
def rest_arms(down, bend_hand=0, rig=FREE):
    """A body with its arms resting lower, as many free heroes do. 45 on the free body is an A pose."""
    raw = json.loads(Path(rig).read_text()); bones = {b["name"]: b for b in raw["bones"]}
    def under(n, top):
        while n and n != top: n = bones[n]["parent"]
        return n == top
    for s, sx in (("r", 1), ("l", -1)):
        for top, deg in (("upperarm_"+s, down), ("hand_"+s, bend_hand)):
            c, m = np.array(bones[top]["head"]), axis((0, 1, 0), sx*deg)
            for b in raw["bones"]:
                if under(b["name"], top):
                    for e in ("head", "tail"): b[e] = (c + m @ (np.array(b[e]) - c)).tolist()
    f = Path(tempfile.mkdtemp()) / "rig.json"; f.write_text(json.dumps(raw)); return f


class OtherBodies(unittest.TestCase):
    def test_a_body_resting_in_an_a_pose_moves_the_same(self):
        c, free, low = C.Clip("jinwoo_q", 45), Rig(FREE), Rig(rest_arms(45))
        for t in (0, 5, 11, 14, 23, 32, 41, 46.5, 48, 57):
            a, b = free.solve(c.controls(t)), low.solve(c.controls(t))
            for s in "rl": self.assertLess(np.linalg.norm(a["info"]["knuckles_"+s] - b["info"]["knuckles_"+s]), .012, f"fist {s} at tick {t}")
        low = Rig(rest_arms(-25, rig=RIG_FILE))       # his own body, arms resting higher
        with mock.patch.object(C, "RIG", low), mock.patch.object(checks, "RIG", low): self.assertEqual(checks.run(C.Clip("jinwoo_q"))[0], [])
    def test_a_body_with_bent_wrists_is_refused(self):
        with self.assertRaisesRegex(SystemExit, "hand in line"): Rig(rest_arms(0, 60))
    def test_a_body_without_our_bone_names_is_refused(self):
        f = Path(tempfile.mkdtemp()) / "rig.json"; f.write_text(Path(RIG_FILE).read_text().replace('"calf_l"', '"LeftLeg"'))
        with self.assertRaisesRegex(SystemExit, "calf_l"): Rig(f)


class Files(unittest.TestCase):
    def test_every_fbx_was_made_from_the_clip_as_it_is_now(self):
        for n, c in [(n, C.Clip(n)) for n in ("jinwoo_run",) + MOVES] + [("jinwoo_q" + ("" if d is None else f"@{d}"), C.Clip("jinwoo_q", d)) for d in DIRS] + [(f"jinwoo_w_walk@{d}", C.Clip("jinwoo_w_walk", d)) for d in DIRS[1:]]:
            self.assertIsNone(deliver.stale(n, C.fingerprint(c.frames())), n)
    def test_an_old_fbx_is_noticed(self): self.assertIn("changed after", deliver.stale("jinwoo_q", "0000"))


class ChecksCatch(unittest.TestCase):
    def test_a_blow_one_tick_early(self): self.assertRegex(shifted(14, 13), r"hit 14: the fist arrives at tick (12\.9|13\.0)")
    def test_a_blow_one_tick_late(self): self.assertIn("hit 14: the fist arrives at tick 14.", shifted(14, 15))
    def test_a_last_pose_that_is_not_guard(self): self.assertIn("not guard", shifted(57, 58))
    def test_a_foot_dragged_just_above_the_ground(self):
        def drag(t, c):
            if 44 < t < 48.5: c["foot_r"]["z"] = .012; c["foot_r"]["down"] = False; c["foot_r"]["y"] += .2*(t-44)/4.5
            return c
        self.assertIn("foot_r slides", broken("jinwoo_q", wrap=drag))
    def test_a_late_hit(self):
        def late(c): c.hits[1] = 12
        self.assertIn("hit 12", broken("jinwoo_q", change=late))
    def test_a_sliding_foot(self):
        def push(t, c): c["foot_l"]["x"] += .004*t; return c
        self.assertIn("foot_l slides", broken("jinwoo_q", wrap=push))
    def test_a_jump(self):
        def jump(t, c):
            if t > 20: c["chest_rot"] = c["chest_rot"] + np.array([0, 25., 0])
            return c
        self.assertIn("jumps", broken("jinwoo_q", wrap=jump))
    def test_a_broken_loop(self):
        def drift(t, c): c["chest_rot"] = c["chest_rot"] + np.array([t*.3, 0, 0]); return c
        self.assertIn("loop does not close", broken("jinwoo_run", wrap=drift))
    def test_a_knee_bent_the_wrong_way(self):
        def flip(t, c): c["foot_l"]["knee"] += 180; return c
        self.assertIn("points backwards", broken("jinwoo_q", wrap=flip))
    def test_a_foot_under_the_ground(self):
        def sink(t, c): c["foot_r"]["z"] -= .06; return c
        self.assertIn("under the ground", broken("jinwoo_q", wrap=sink))


class Curves(unittest.TestCase):
    def test_soft_keys_never_go_past_the_poses(self):
        f = curve([(0, 0., "soft", "soft"), (4, 1., "soft", "soft"), (9, .2, "soft", "soft")]); y = [f(t)[0] for t in np.linspace(0, 9, 200)]
        self.assertLessEqual(max(y), 1 + 1e-9); self.assertGreaterEqual(min(y), -1e-9)
    def test_fast_arrival_is_faster_at_the_end(self):
        f = curve([(0, 0., "soft", "soft"), (2, 1., "fast", "soft")]); self.assertGreater(f(2)[0] - f(1.75)[0], 2*(f(.25)[0] - f(0)[0]))


if __name__ == "__main__": unittest.main()

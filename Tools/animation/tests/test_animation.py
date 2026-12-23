"""python3 -m unittest discover Tools/animation/tests. Needs numpy, not Blender. Each check must also catch its own fault."""
import copy, json, re, sys, tempfile, unittest
from pathlib import Path
from unittest import mock
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from relay_anim import checks, clip as C, deliver
from relay_anim.body import RIG_FILE
from relay_anim.m3 import axis, slerp
from relay_anim.rig import Rig
from relay_anim.tracks import curve

MOVES = ("jinwoo_idle", "jinwoo_basic_r", "jinwoo_basic_l", "jinwoo_basic_r_mid", "jinwoo_basic_r_far", "jinwoo_basic_l_mid", "jinwoo_basic_l_far", "jinwoo_w", "jinwoo_w_block", "jinwoo_e", "jinwoo_r", "jinwoo_stun", "jinwoo_death", "jinwoo_victory")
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
        for n in MOVES: self.assertEqual(checks.run(C.load(n))[0], [], n)
    def test_moves_land_when_the_simulation_says(self):
        kit = (Path(__file__).resolve().parents[3] / "Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs").read_text(); num = lambda pat: [int(x) for x in re.search(pat, kit, re.S).groups()]
        windup, = num(r"windupTicks: (\d+)"); a, count, every, last = num(r"strikes: new StrikeDef\(firstTick: (\d+), count: (\d+), everyTicks: (\d+).*?finisher: new StrikeDef\(firstTick: (\d+)")
        self.assertEqual([C.Clip("jinwoo_basic_r").hits, C.Clip("jinwoo_basic_l").hits], [[windup]]*2); self.assertEqual(C.Clip("jinwoo_q").hits, [a+i*every for i in range(count)] + [last])
        free, = num(r"r: new AbilityDef\(cooldownTicks: [\d_]+, controlTick: (\d+)"); shot, = num(r"releaseTick: (\d+)"); c = C.Clip("jinwoo_r"); self.assertEqual(c.ticks, free); self.assertLess(c.src["kick"], shot)
        self.assertGreater(c.pose(shot)["P"]["foot_r"][1], .85)
        control, = num(r"q: new AbilityDef\(cooldownTicks: [\d_]+, controlTick: (\d+)"); self.assertEqual(C.Clip("jinwoo_q").ticks, control)
        window, = num(r"windowTicks: (\d+)"); crossed = [k["at"] for k in C.Clip("jinwoo_w").src["key"] if k.get("pose") == "cross"]; self.assertLess(crossed[0], 2); self.assertEqual(crossed[-1], window + 1)
        start, ticks = num(r"e: new AbilityDef\(.*?dash: new DashDef\(firstTick: (\d+), ticks: (\d+)"); flying = [k["at"] for k in C.Clip("jinwoo_e").src["feet"] if k["at"] < 10 and k.get("foot_l", [0]*5)[2] > 0]; planted = min(k["at"] for k in C.Clip("jinwoo_e").src["feet"] if k["at"] > flying[-1])
        self.assertEqual((int(flying[0]), planted), (start, start + ticks))
        start, ticks = num(r"r: new AbilityDef\(.*?dash: new DashDef\(firstTick: (\d+), ticks: (\d+)"); up = max(k["at"] for k in c.src["feet"] if k["at"] < 20 and k["foot_l"][2] == k["foot_r"][2] == 0)
        self.assertEqual((np.ceil(up), c.src["kick"]), (start, start + ticks))
    def test_a_punch_that_must_reach_far_leaves_his_back_foot_where_he_stands(self):
        """The match moves him, never the clip: in the rules he walks after his target (T-090), so the lunge may not move the place he stands on. He is home before the next blow."""
        for s in "rl":
            near, far = C.load(f"jinwoo_basic_{s}"), C.load(f"jinwoo_basic_{s}_far"); home = far.pose(0)["P"]["ball_r"]
            for t in np.arange(0, 22.1, .5): self.assertLess(np.linalg.norm((far.pose(t)["P"]["ball_r"] - home)[:2]), .02, f"{s} tick {t}")
            self.assertGreater(far.pose(6)["info"]["knuckles_"+s][1], near.pose(6)["info"]["knuckles_"+s][1] + .4); self.assertLess(far.ticks, 30)
            for t in (0, 1.5, 22): self.assertLess(np.linalg.norm(near.pose(t)["P"]["Head"] - far.pose(t)["P"]["Head"]), .035)
    def test_the_engine_can_blend_the_three_by_distance(self):
        """Unity mixes finished clips, bone by bone, and knows nothing of our solver. Fist and feet must still be right between two clips."""
        def mixed(a, b, w):
            D, P, loc = {}, {}, lambda f, n, p: f["D"][p].T @ f["D"][n] if p else f["D"][n]
            for n in C.RIG.names:
                p = C.RIG.parent[n]; q = slerp(loc(a, n, p), loc(b, n, p), w); D[n] = D[p] @ q if p else q
                P[n] = a["P"][n]*(1-w)+b["P"][n]*w if n in ("root", "pelvis") else P[p] + D[p] @ (C.RIG.head[n]-C.RIG.head[p])
            return D, P
        for s in "rl":
            near, mid, far = (C.load(f"jinwoo_basic_{s}{x}") for x in ("", "_mid", "_far"))
            for a, b in ((near, mid), (mid, far)):
                foot = [mixed(a.pose(t), b.pose(t), .5)[1]["ball_r"] for t in np.arange(0, 22.1, 1)]; self.assertLess(max(np.linalg.norm((p-foot[0])[:2]) for p in foot), .035); self.assertGreater(min(p[2] for p in foot), foot[0][2]-.03)
                fist = [mixed(a.pose(t), b.pose(t), .5)[1]["hand_"+s][1] for t in np.arange(4, 6.6, .1)]; self.assertGreater(fist[20], max(fist)-.05, "the blow lands late")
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
        for n, c in [(n, C.load(n)) for n in ("jinwoo_run",) + MOVES] + [("jinwoo_q" + ("" if d is None else f"@{d}"), C.Clip("jinwoo_q", d)) for d in DIRS]:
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

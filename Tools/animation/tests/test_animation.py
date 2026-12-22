"""python3 -m unittest discover Tools/animation/tests. Needs numpy, not Blender. Each check must also catch its own fault."""
import copy, json, sys, tempfile, unittest
from pathlib import Path
from unittest import mock
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from relay_anim import checks, clip as C, deliver
from relay_anim.body import RIG_FILE
from relay_anim.m3 import axis
from relay_anim.rig import Rig
from relay_anim.tracks import curve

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


def rest_arms(down, bend_hand=0):
    """The free body with its arms resting lower, as many free heroes do. 45 is an A pose."""
    raw = json.loads(Path(RIG_FILE).read_text()); bones = {b["name"]: b for b in raw["bones"]}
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
        c, low = C.Clip("jinwoo_q", 45), Rig(rest_arms(45))
        for t in (0, 5, 11, 14, 23, 32, 41, 46.5, 48, 57):
            a, b = C.RIG.solve(c.controls(t)), low.solve(c.controls(t))
            for s in "rl": self.assertLess(np.linalg.norm(a["info"]["knuckles_"+s] - b["info"]["knuckles_"+s]), .012, f"fist {s} at tick {t}")
        with mock.patch.object(C, "RIG", low), mock.patch.object(checks, "RIG", low): self.assertEqual(checks.run(C.Clip("jinwoo_q"))[0], [])
    def test_a_body_with_bent_wrists_is_refused(self):
        with self.assertRaisesRegex(SystemExit, "hand in line"): Rig(rest_arms(0, 60))
    def test_a_body_without_our_bone_names_is_refused(self):
        f = Path(tempfile.mkdtemp()) / "rig.json"; f.write_text(Path(RIG_FILE).read_text().replace('"calf_l"', '"LeftLeg"'))
        with self.assertRaisesRegex(SystemExit, "calf_l"): Rig(f)


class Files(unittest.TestCase):
    def test_every_fbx_was_made_from_the_clip_as_it_is_now(self):
        for n, c in [("jinwoo_run", C.Clip("jinwoo_run"))] + [("jinwoo_q" + ("" if d is None else f"@{d}"), C.Clip("jinwoo_q", d)) for d in DIRS]:
            self.assertIsNone(deliver.stale(n, C.fingerprint(c.frames())), n)
    def test_an_old_fbx_is_noticed(self): self.assertIn("changed after", deliver.stale("jinwoo_q", "0000"))


class ChecksCatch(unittest.TestCase):
    def test_a_blow_one_tick_early(self): self.assertIn("hit 14: the fist arrives at tick 12.", shifted(14, 13))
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

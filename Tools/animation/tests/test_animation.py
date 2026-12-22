"""python3 -m unittest discover Tools/animation/tests. Needs numpy, not Blender. Each check must also catch its own fault."""
import copy, sys, unittest
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from relay_anim import checks, clip as C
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


class ChecksCatch(unittest.TestCase):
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

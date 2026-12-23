"""python3 -m unittest discover Tools/animation/braum/tests      Numpy only, no Blender. What the rules say, the moves must do."""
import math, sys, unittest
from pathlib import Path
from unittest import mock
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import judge, motion as M
from motion import C, axis, load, unit, v

turn = lambda p: math.degrees(math.atan2(-p[0], p[1]))                                       # degrees to his left, seen from above

class Clips(unittest.TestCase):
    def test_every_move_passes_every_check(self):
        for n in M.ALL: self.assertEqual(judge.run(load(n))[0], [], n)
    def test_a_haft_through_the_fist_a_wild_blade_and_a_blade_in_the_head_are_caught(self):
        def with_(name, change):
            c = load(name); old = c.controls
            def new(t): x = old(t); change(t, x); return x
            c.controls = new; return " | ".join(judge.run(c)[0])
        self.assertIn("askew", with_("braum_idle", lambda t, x: x.update(axe=np.array([120., -60, 180])))); self.assertIn("blade jumps", with_("braum_idle", lambda t, x: x.update(axe=np.array([-52. + (150 if t > 40 else 0), 50, 0])))); self.assertIn("in the ground", with_("braum_idle", lambda t, x: x.update(axe=np.array([-40., -70, 0]), hand_r=np.array([.6, .3, .45]))))

class Rules(unittest.TestCase):
    def test_both_heavy_blows_land_on_the_tick_of_the_rules_within_their_reach(self):
        for n in ("braum_basic_chop", "braum_basic_back"):
            c = load(n); h = M.RULES["basic"]; self.assertEqual(c.src["lands"]["strike"], h); at = lambda t: c.pose(t)["info"]["blade"]; p = at(h); far = np.hypot(p[0], p[1])
            self.assertLess(abs(turn(p)), 12, n); self.assertGreater(far, 1.0, n); self.assertLess(far, M.RULES["reach"], n); self.assertGreater(np.linalg.norm(at(h) - at(h-1)) * 30, 15, f"{n} arrives slowly"); self.assertLess(at(h-3) @ v(0, 1, 0), p[1] - .35, n); self.assertLess(c.ticks, M.RULES["period"], n)
    def test_sweep_cuts_the_whole_arc_round_its_tick_and_no_further_than_it_hits(self):
        c = load("braum_q"); h, half = M.RULES["sweep"], M.RULES["sweep_half"]; self.assertEqual(c.src["lands"]["strike"], h); T = np.arange(h-2, h+2.01, .05); A = np.array([turn(c.pose(t)["info"]["blade"]) for t in T]); inside = T[(A > -half) & (A < half)]
        self.assertLess(abs(np.interp(h, T, A)), 14); self.assertGreaterEqual(inside[0], h-1.5); self.assertLessEqual(inside[-1], h+1.5); self.assertLess(A[0], -half); self.assertGreater(A[-1], half)
        self.assertLess(max(np.linalg.norm(c.pose(t)["info"]["blade"][:2]) for t in inside), M.RULES["sweep_reach"])
    def test_the_shield_stands_before_the_rules_stop_blocking_and_stays_on_the_aim(self):
        c = load("braum_w"); self.assertLess(3, M.RULES["guard"]); done = M.RULES["guard"]/2
        for name, ticks in [("braum_w", [done, M.RULES["guard"], c.ticks]), ("braum_w_hold", range(0, 44, 4)), ("braum_w_hit", [0, 5, 10])] + [(f"braum_w_walk@{d}", range(0, 24, 3)) for d in M.DIRS]:
            for t in ticks: self.assertLess(abs(turn(load(name).pose(t)["info"]["out"])), 12, f"{name} {t}")
        for d in M.DIRS: self.assertAlmostEqual(load(f"braum_w_walk@{d}").speed*30, 5.0*.5)
    def test_shoulder_waits_goes_and_stops_as_the_rules_say(self):
        c = load("braum_e"); go, stop, far = M.RULES["go"], M.RULES["stop"], M.RULES["go_far"]; self.assertEqual(c.where(go)[1], 0); self.assertAlmostEqual(c.where(stop)[1], far); self.assertAlmostEqual(c.where(c.ticks)[1], far)
        for t in (go+3, stop): p = c.pose(t); self.assertGreater(p["P"]["upperarm_r"][1], p["P"]["upperarm_l"][1] + .25, "the stone shoulder goes first")
    def test_rampart_strikes_the_ground_on_its_tick_out_of_the_held_shield(self):
        c = load("braum_r"); h = M.RULES["wall"]; self.assertEqual(c.src["lands"]["wall"], h); foot = lambda t: (lambda f: f["P"]["shield"][2] + (f["D"]["shield"] @ unit(np.array(M.HOLD["up"])))[2] * -M.HOLD["shield"][0])(c.pose(t))
        self.assertLess(abs(foot(h)), .14); self.assertGreater(foot(h-4), .6); wall, held = c.controls(4*h/17), load("braum_w_hold").controls(0); self.assertLess(np.abs(wall["hand_l"] - held["hand_l"]).max(), .03)
    def test_a_change_of_the_rules_moves_the_blow(self):
        with mock.patch.dict(M.RULES, basic=12, sweep=8, sweep_free=15, wall=20):
            for n, h, near in (("braum_basic_chop", 12, 12), ("braum_basic_back", 12, 12), ("braum_q", 8, 14)): c = load(n); self.assertLess(abs(turn(c.pose(h)["info"]["blade"])), near, n); self.assertEqual(judge.run(c)[0], [], n)
            self.assertEqual(load("braum_r").src["lands"]["wall"], 20)
    def test_a_longer_charge_carries_him_and_his_feet_further(self):
        with mock.patch.dict(M.RULES, go_far=4.4): c = load("braum_e"); self.assertAlmostEqual(c.where(c.ticks)[1], 4.4); f = c.pose(c.ticks); g = load("braum_idle").pose(0); [self.assertLess(np.linalg.norm(f["P"][b] - g["P"][b]), .02, b) for b in ("foot_l", "foot_r", "hand_r")]
    def test_the_rules_are_read_and_not_guessed(self):
        text = M.KIT.read_text(); self.assertIn(f"windupTicks: {M.RULES['basic']}", text); self.assertIn("After 0.55 s", M.SPEC.read_text()); self.assertGreaterEqual(M.RULES["wall"], 1)

if __name__ == "__main__": unittest.main()

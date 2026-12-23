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
        c = load("braum_w"); self.assertLessEqual(3, M.RULES["guard"]/2); done = 3
        for name, ticks in [("braum_w", [done, 6, c.ticks]), ("braum_w_hold", range(0, 44, 4)), ("braum_w_hit", [0, 5, 10])] + [(f"braum_w_walk@{d}", range(0, 24, 3)) for d in M.DIRS]:
            for t in ticks: self.assertLess(abs(turn(load(name).pose(t)["info"]["out"])), 12, f"{name} {t}")
        for d in M.DIRS: self.assertAlmostEqual(load(f"braum_w_walk@{d}").speed*30, 5.0*.5)
    def test_shoulder_waits_goes_and_stops_as_the_rules_say(self):
        c = load("braum_e"); go, stop, far = M.RULES["go"], M.RULES["stop"], M.RULES["go_far"]; self.assertEqual(c.where(go)[1], 0); self.assertAlmostEqual(c.where(stop)[1], far); self.assertAlmostEqual(c.where(c.ticks)[1], far)
        
        for t in (go+3, stop-3): p = c.pose(t); self.assertGreater(p["P"]["upperarm_r"][1], p["P"]["upperarm_l"][1] + .2, "the stone is behind"); self.assertGreater(p["P"]["shield"][1], p["P"]["upperarm_r"][1] + .15, "the shield is not in front"); self.assertLess(abs(turn(p["info"]["out"])), 12)
        self.assertLess(c.pose(go)["P"]["pelvis"][2], c.pose(0)["P"]["pelvis"][2] - .2, "no crouch before it"); a, b = c.src["skid"]; self.assertLess(a, stop); self.assertGreater(b, stop); self.assertLess(b, M.RULES["go_free"])
    def test_rampart_is_slammed_down_and_heaved_up_to_its_tick(self):
        c = load("braum_r"); h = M.RULES["wall"]; self.assertEqual(c.src["lands"]["wall"], h); foot = lambda t: (lambda f: f["P"]["shield"][2] - (f["D"]["shield"] @ unit(np.array(M.HOLD["up"])))[2] * M.HOLD["shield"][0])(c.pose(t))
        T = np.arange(0, h+.01, .25); low = min(T, key=foot); self.assertLess(foot(low), .12, "never in the ground"); self.assertLess(low, h - 4); self.assertGreater(foot(h), .9); self.assertGreater(foot(h) - foot(h-3), .5); self.assertLess(foot(h+3), foot(h) + .02, "still rising after its tick")
        self.assertGreater(c.pose(h)["P"]["Head"][2] - c.pose(low)["P"]["Head"][2], .5, "his back does nothing")
    def test_the_axe_goes_through_neither_shield_nor_helm(self):
        c = load("braum_idle"); old = c.controls; c.controls = lambda t: old(t) | {"hand_r": np.array([-.1, .35, 1.1]), "axe": np.array([60., 20, 0])}; self.assertIn("inside the shield", " ".join(judge.run(c)[0]))
        c.controls = lambda t: old(t) | {"hand_r": np.array([.25, .2, 1.4]), "axe": np.array([60., 50, 0])}; self.assertIn("inside the helm", " ".join(judge.run(c)[0]))
    def test_nothing_goes_through_anything_where_one_move_runs_into_the_next(self):
        import film
        for i, s in enumerate(film.story()): [self.assertLessEqual(max(judge.crossing(s.solved(float(t)))), 0, f"take {i}, tick {t} of the film") for t in range(s.ticks)]
    def test_the_two_strokes_do_not_share_a_wind_up_and_end_far_apart(self):
        a, b = load("braum_basic_back"), load("braum_q"); self.assertGreater(turn(a.pose(6)["info"]["blade"]), 25); self.assertLess(turn(b.pose(3)["info"]["blade"]), -90); self.assertGreater(turn(b.pose(10)["info"]["blade"]), 60); self.assertGreater(abs(b.pose(10)["info"]["blade"][0]), 1.05, "the axe of Sweep is not out at his side")
        for t in (10, 12, 15): p = a.pose(t)["info"]; self.assertLess(abs(turn(p["blade"])), 20, "blow 2 ends beside him and not in front"); self.assertGreater(p["blade"][1], 1.4); self.assertGreater(p["knuckles_r"][1], .75, "the arm is not out")
    def test_the_chest_twists_against_the_hips_on_every_step(self):
        c = load("braum_run"); yaw = lambda D: math.degrees(math.atan2(-D[0, 1], D[1, 1])); a = [yaw(f["D"]["spine_03"]) - yaw(f["D"]["pelvis"]) for f in (c.pose(t) for t in range(c.ticks))]; self.assertLess(min(a), -10); self.assertGreater(max(a), 10)
    def test_he_pumps_the_axe_twice_after_the_thrust(self):
        c = load("braum_victory"); z = np.array([c.pose(t)["info"]["blade"][2] for t in np.arange(16, c.ticks, .5)]); low = z < z.max() - .6; self.assertEqual(int(((~low[:-1]) & low[1:]).sum()), 2)
    def test_the_stun_stumbles_one_step_and_the_shield_arm_hangs(self):
        c = load("braum_stun"); F = [c.pose(t) for t in np.arange(0, c.ticks, .5)]; x = np.array([f["P"]["ball_r"][0] for f in F]); self.assertGreater(np.ptp(x), .2); self.assertLess(max(abs(np.diff(x))), .12)
        for f in F: a = f["P"]["hand_l"] - f["P"]["upperarm_l"]; self.assertLess(a[2], -.3, "the shield arm is held up"); self.assertGreater(np.linalg.norm(a), .85*sum(M.RIG.len["l"][:2]))
    def test_a_shield_that_whips_round_is_caught(self):
        c = load("braum_idle"); old = c.controls; c.controls = lambda t: old(t) | {"shield": np.array([20. + (90 if t > 40 else 0), 35, 0])}; self.assertIn("whips round", " ".join(judge.run(c)[0]))
    def test_nothing_stands_still(self):
        """The hand of the axe moves at least 1.2 cm in every half second of every move that goes on, death and the last pose of victory apart."""
        for n in ("braum_idle", "braum_basic_chop", "braum_basic_back", "braum_q", "braum_r", "braum_stun", "braum_w_hold"):
            c = load(n); T = np.arange(0, c.ticks+.1, 1.); P = np.array([c.pose(t)["info"]["blade"] for t in T])
            for i in range(0, len(T)-6): self.assertGreater(np.linalg.norm(P[i:i+7] - P[i], axis=1).max(), .012, f"{n} is dead at tick {T[i]:g}")
    def test_the_held_shield_and_the_wall_of_t086_are_understood(self):
        kit = M.KIT.read_text(); cut = lambda k: kit.index(k + ": new AbilityDef("); end = cut("r") if "r: new AbilityDef(" in kit else kit.rindex(";")
        new = kit[:cut("w")] + "w: new AbilityDef(cooldownTicks: 300, controlTick: 60, walkingBp: 5_000, guard: new GuardDef(windowTicks: 60, halfAngleDegrees: 60, isHeld: true)),\n" + kit[cut("e"):end] + "\nr: new AbilityDef(cooldownTicks: 1_650, controlTick: 22, wall: new WallDef(riseTick: 18, ticks: 75)));"
        got = M.rules(new); self.assertEqual((got["guard"], got["wall"], got["go_ticks"]), (60, 18, M.RULES["go_ticks"]))
        with mock.patch.dict(M.RULES, got): self.assertEqual(load("braum_w").ticks, 9); self.assertEqual(load("braum_r").src["lands"]["wall"], 18)
    def test_a_change_of_the_rules_moves_the_blow(self):
        with mock.patch.dict(M.RULES, basic=12, sweep=8, sweep_free=15, wall=20):
            for n, h, near in (("braum_basic_chop", 12, 12), ("braum_basic_back", 12, 12), ("braum_q", 8, 14)): c = load(n); self.assertLess(abs(turn(c.pose(h)["info"]["blade"])), near, n); self.assertEqual(judge.run(c)[0], [], n)
            self.assertEqual(load("braum_r").src["lands"]["wall"], 20)
    def test_a_longer_charge_carries_him_and_his_feet_further(self):
        with mock.patch.dict(M.RULES, go_far=4.4): c = load("braum_e"); self.assertAlmostEqual(c.where(c.ticks)[1], 4.4); f = c.pose(c.ticks); g = load("braum_idle").pose(0); [self.assertLess(np.linalg.norm(f["P"][b] - g["P"][b]), .02, b) for b in ("foot_l", "foot_r", "hand_r")]
    def test_the_rules_are_read_and_not_guessed(self):
        row = next(x for x in M.TABLE.read_text().splitlines() if '"Braum"' in x); self.assertTrue(row.endswith(f", {M.RULES['speed']*1000:_.0f}, {M.RULES['reach']*1000:_.0f}, {M.RULES['period']*100:_}, {M.RULES['basic']},"), row); self.assertIn("After 0.55 s", M.SPEC.read_text()); self.assertGreaterEqual(M.RULES["wall"], 1)

class Reader(unittest.TestCase):
    def test_a_change_in_the_table_of_stats_is_seen(self):
        table = M.TABLE.read_text(); row = next(x for x in table.splitlines() if '"Braum"' in x); got = M.rules(table=table.replace(row, row.replace("3_300, 9,", "3_600, 12,"))); self.assertEqual((got["basic"], got["period"], got["speed"]), (12, 36, M.RULES["speed"]))
    def test_a_missing_value_is_named(self):
        table, kit = M.TABLE.read_text(), M.KIT.read_text(); maker = M.TABLE.with_name("HeroStats.cs").read_text()
        with self.assertRaisesRegex(ValueError, "row for Braum"): M.stats(table.replace('"Braum"', '"Bram"'))
        with self.assertRaisesRegex(ValueError, "windupTicks"): M.stats(table, maker.replace("int windupTicks", "int windup"))
        with self.assertRaisesRegex(ValueError, "halfAngleDegrees.*Q"): M.rules(kit.replace("halfAngleDegrees: 55", "halfAngle: 55"))

if __name__ == "__main__": unittest.main()

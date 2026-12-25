"""python3 -m unittest discover Tools/animation/sable/tests      Numpy only, no Blender. What the rules say, the moves must do."""
import math, sys, unittest
from pathlib import Path
from unittest import mock
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import judge, motion as M
from motion import load, v

tip = lambda c, t: c.pose(t)["info"]["tip"]; prism = lambda c, t: c.pose(t)["P"]["prism"]; wide = lambda c, t: c.pose(t)["info"]["open"]
turn = lambda p: math.degrees(math.atan2(-p[0], p[1]))                                       # degrees to her left, seen from above
KIT = """public static readonly HeroDef Hero = HeroDef.With(StatTable.Sable, radiusMm: 500, projectileSpeedMmPerSec: 20_000,
    q: new AbilityDef(cooldownTicks: 180, controlTick: 14, area: new AreaDef(releaseTick: 8, firstTick: 21, count: 1, everyTicks: 0, lengthMm: 9_000, radiusMm: 900, rangeMm: 0, damage: 165)),
    w: new AbilityDef(cooldownTicks: 360, controlTick: 0, guard: new GuardDef(windowTicks: 7, halfAngleDegrees: 60, shield: new ShieldDef(amount: 90, ticks: 50, AmountId.SableShield))),   // a word
    e: new AbilityDef(cooldownTicks: 330, controlTick: 12, area: new AreaDef(releaseTick: 6, firstTick: 6, count: 40, everyTicks: 2, lengthMm: 0, radiusMm: 2_000, rangeMm: 7_500)),
    r: new AbilityDef(cooldownTicks: 1_800, controlTick: 12, area: new AreaDef(releaseTick: 6, firstTick: 30, count: 1, everyTicks: 0, lengthMm: 0, radiusMm: 3_500, rangeMm: 8_000)));"""

class Clips(unittest.TestCase):
    def test_every_move_passes_every_check(self):
        for n in M.ALL: self.assertEqual(judge.run(load(n))[0], [], n)
    def test_a_prism_in_her_belly_a_wild_one_and_one_out_of_reach_are_caught(self):
        def with_(change):
            c = load("sable_idle"); old = c.controls
            def new(t): x = old(t); change(t, x); return x
            c.controls = new; return " | ".join(judge.run(c)[0])
        self.assertIn("through the belly", with_(lambda t, x: x.update(prism=v(0, .02, 1.2)))); self.assertIn("prism jumps", with_(lambda t, x: x.update(prism=v(-.66, .37 + (.5 if t > 40 else 0), 1.8))))
        self.assertIn("can float", with_(lambda t, x: x.update(prism=v(-2., .4, 1.8)))); self.assertIn("in the ground", with_(lambda t, x: x.update(prism=v(-.6, .8, .2), spin=np.zeros(3)))); self.assertIn("prism turns", with_(lambda t, x: x.update(spin=np.array([0., 120. if t > 40 else 0., 0.]))))

class Rules(unittest.TestCase):
    def test_every_clip_lands_on_the_tick_of_the_rules(self):
        for n, mark, rule in (("bolt", "shot", "basic"), ("q", "release", "cast"), ("q", "crack", "crack"), ("e", "place", "cast"), ("r", "mark", "cast"), ("r", "strike", "eclipse")): self.assertEqual(load("sable_"+n).src["lands"][mark], M.RULES[rule], n)
    def test_the_bolt_leaves_a_tip_that_points_at_him_and_she_is_ready_for_the_next(self):
        for n in ("sable_bolt", "sable_bolt_walk@0", "sable_bolt_walk@180"):
            c = load(n); h = M.RULES["basic"]; d = tip(c, h) - prism(c, h); self.assertLess(abs(turn(d)), 6, n); self.assertLess(abs(d[2]), .06, n); self.assertGreater(prism(c, h)[1] - prism(c, h-3)[1], .25, "no push"); self.assertGreater(wide(c, h+1.6), 15, "no recoil")
        self.assertLess(load("sable_bolt").ticks, M.RULES["period"])
    def test_fracture_holds_the_strip_shut_and_bursts_with_the_ground(self):
        c = load("sable_q"); h = M.RULES["crack"]; self.assertLess(max(wide(c, t) for t in np.arange(0, h-2, .5)), 12); self.assertGreater(wide(c, h), 40); hands = lambda t: (lambda P: P["hand_l"] - P["hand_r"])(c.pose(t)["P"])
        r = M.RULES["cast"]; self.assertGreater(abs(hands(r)[1]), .8, "her hands do not part along the strip"); self.assertGreater(abs(hands(h-4)[1]), .8, "she lets go before it breaks"); self.assertLess(np.linalg.norm(hands(h)), .75)
    def test_the_ward_stands_before_the_rules_have_blocked_for_half_their_time(self):
        c = load("sable_w"); self.assertLessEqual(2, M.RULES["guard"]/2)
        for t in np.arange(2, M.RULES["guard"]+.1, .5): p = prism(c, t); self.assertLess(abs(turn(p)), 6, t); self.assertGreater(p[1], .7); self.assertGreater(wide(c, t), 25)
    def test_glyph_strikes_the_ground_and_opens_flat(self):
        c = load("sable_e"); h = M.RULES["cast"]; up = c.pose(h)["D"]["prism"] @ v(0, 0, 1); self.assertLess(up[2], -.97, "the tip does not look down"); self.assertGreater(wide(c, h), 45); self.assertGreater(prism(c, 3)[2] - prism(c, h)[2], .8)
    def test_eclipse_is_held_high_until_it_strikes(self):
        c = load("sable_r"); m, h = M.RULES["cast"], M.RULES["eclipse"]; head = c.pose(m)["P"]["Head"][2]
        for t in np.arange(m, h-3, .5): self.assertGreater(prism(c, t)[2], head + .4, t)
        self.assertLess(prism(c, h)[2], head - .4); self.assertLess(wide(c, h-3), 6, "it does not close before it strikes"); self.assertGreater(wide(c, h), 30)
    def test_no_two_casts_look_alike_at_the_tick_an_enemy_must_know(self):
        """Four ticks in, as the camera sees it, the prism is 35 cm away from where another cast has it, or it stands open while the other is shut."""
        s = np.sin(np.radians(56)); e = np.cos(np.radians(56)); at = {n: (lambda p: np.array([p[0], p[1]*s + p[2]*e]))(prism(load("sable_"+n), 4)) for n in "qwer"}
        for a in at:
            for b in at:
                if a < b and abs(wide(load('sable_'+a), 4) - wide(load('sable_'+b), 4)) < 20: self.assertGreater(np.linalg.norm(at[a] - at[b]), .35, f"{a} and {b}")
    def test_nothing_goes_through_anything_where_one_move_runs_into_the_next(self):
        for n in ("sable_bolt", "sable_q", "sable_w", "sable_w_hit", "sable_e", "sable_r"):
            a, b = load(n), load("sable_run")
            for start in (M.RULES["free"], a.ticks*.75):
                for k in range(5):
                    if start+k > a.ticks: continue
                    for what, deep in judge.crossing(M.RIG.solve(M.C.mix(a.controls(start+k), b.controls(k), 1-(1-k/4)**2))): self.assertLessEqual(deep, .03, f"{n} into the run after tick {start:g}+{k}: {what}")
    def test_a_change_of_the_rules_moves_the_moves(self):
        with mock.patch.dict(M.RULES, basic=9, cast=7, crack=21, eclipse=32):
            for n in ("bolt", "q", "e", "r"): self.assertEqual(judge.run(load("sable_"+n))[0], [], n)
            self.assertGreater(wide(load("sable_q"), 21), 40); self.assertLess(prism(load("sable_r"), 32)[2], 1.4); self.assertGreater(prism(load("sable_r"), 27)[2], 1.9)

class Reader(unittest.TestCase):
    def test_her_kit_is_read_by_name(self):
        got = M.rules(KIT); self.assertEqual({k: got[k] for k in ("cast", "free", "crack", "strip_long", "strip_wide", "glyph", "glyph_far", "glyph_ticks", "eclipse", "eclipse_wide", "eclipse_far", "guard", "shield", "bolt")},
            dict(cast=8, free=14, crack=21, strip_long=9., strip_wide=1.8, glyph=2., glyph_far=7.5, glyph_ticks=80, eclipse=30, eclipse_wide=3.5, eclipse_far=8., guard=7, shield=50, bolt=20.))
        with self.assertRaisesRegex(ValueError, "lengthMm.*Q"): M.rules(KIT.replace("lengthMm: 9_000", "longMm: 9_000"))
    def test_the_spec_is_read_while_there_is_no_kit(self):
        got = M.from_spec(); self.assertEqual((got["cast"], got["crack"], got["eclipse"], got["glyph_ticks"], got["strip_long"], got["strip_wide"], got["glyph"], got["eclipse_wide"]), (6, 17, 27, 90, 8., 1.6, 2.5, 4.))
    def test_a_change_in_the_table_of_stats_is_seen_and_a_missing_row_is_named(self):
        table = M.TABLE.read_text(); row = next(x for x in table.splitlines() if 'HeroStats("Sable"' in x); self.assertIn("3_150, 7,", row); got = M.stats(table.replace(row, row.replace("3_150, 7,", "3_600, 9,"))); self.assertEqual((got["period"], got["basic"]), (36, 9))
        with self.assertRaisesRegex(ValueError, "row for Sable"): M.stats(table.replace('"Sable"', '"Sabel"'))

if __name__ == "__main__": unittest.main()

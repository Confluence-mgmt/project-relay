"""python3 -m unittest discover Tools/animation/kite/tests      Numpy only, no Blender. What the rules say, the moves must do."""
import math, sys, unittest
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
from unittest import mock
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import judge, motion as M
from motion import load, v

R = M.RULES; turn = lambda p: math.degrees(math.atan2(-p[0], p[1])); SHOTS = (("kite_shot", "basic"), ("kite_q", "thread"), ("kite_r", "rail"))
def aimed(f): return f["info"]["tip"] - f["info"]["nock"]
def faults(name): return judge.run(load(name))[0]
def altered(name, change):
    c = load(name); old = c.controls
    def new(t): x = old(t); change(t, x); return x
    c.controls = new; return " | ".join(judge.run(c)[0])

class Clips(unittest.TestCase):
    def test_every_move_passes_every_check(self):
        with ProcessPoolExecutor() as pool: [self.assertEqual(bad, [], n) for n, bad in zip(M.ALL, pool.map(faults, M.ALL))]
    def test_the_judge_sees_a_bow_in_the_ground_a_wild_bow_and_an_arm_in_the_head(self):
        c = load("kite_death"); c.src = {k: x for k, x in c.src.items() if k != "down"}; self.assertIn("in the ground", " ".join(judge.run(c)[0])); self.assertIn("bow jumps", altered("kite_idle", lambda t, x: x.update(bow=np.array([24. + (120 if t > 40 else 0), -13, -42]))))
        self.assertIn("goes through the head", altered("kite_stun", lambda t, x: x.update(hand_r=np.array([.0, .05, 1.45]))))
    def test_nothing_goes_through_anything_where_one_move_runs_into_the_next(self):
        import film
        for i, s in enumerate(film.story()):
            for t in range(s.ticks):
                for what, deep in judge.crossing(s.solved(float(t)), s.arrow(t)): self.assertLessEqual(deep, .01, f"take {i}, tick {t} of the film: {what}")
    def test_the_ring_of_the_guard_ends_with_the_first_hit_and_not_with_the_spin(self):
        import film
        spins = [(s, s.at(n)) for s in film.story() for n in ("w", "w_walk") if any(x[1].split("@")[0] == n for x in s.S)]; self.assertEqual(len(spins), 2)
        for s, t in spins:
            drawn = []; ring = mock.Mock(turn=lambda cv, q, t0, t1, root, end: drawn.append((t0, t1, end)))
            with mock.patch.dict(sys.modules, shots=ring): [f(None, float(t)) for f in s.over]
            (t0, t1, end), = drawn; self.assertEqual((t0, t1), (t, t+R["turn"])); self.assertLess(end, t1)
    def test_nothing_stands_still(self):
        for n in ("kite_idle", "kite_run", "kite_shot", "kite_q", "kite_r", "kite_stun"):
            c = load(n); P = np.array([[c.pose(t)["P"][b] for b in ("hand_l", "hand_r", "Head", "pelvis")] for t in range(c.ticks+1)])
            for i in range(len(P)-8): self.assertGreater(np.linalg.norm(P[i:i+9]-P[i], axis=2).max(), .006, f"{n} is dead at tick {i}")

class Rules(unittest.TestCase):
    def test_the_rules_are_read_and_not_typed(self):
        kit, table = M.KIT.read_text(), M.TABLE.read_text(); row = next(x for x in table.splitlines() if '"Kite"' in x); self.assertTrue(row.endswith(f", {R['period']*100:_}, {R['basic']},"), row); self.assertIn(f"releaseTick: {R['rail']}", kit)
        got = M.rules(kit.replace(f"windowTicks: {R['turn']}", "windowTicks: 17"), table.replace(row, row.replace(f", {R['basic']},", ", 9,"))); self.assertEqual((got["basic"], got["turn"], got["speed"], got["period"]), (9, 17, R["speed"], R["period"]))
        with self.assertRaisesRegex(ValueError, "row for Kite"): M.rules(kit, table.replace('"Kite"', '"Kyte"'))
        with self.assertRaisesRegex(ValueError, "distanceMm"): M.rules(kit.replace("distanceMm", "metres"))
    def test_every_arrow_leaves_on_its_tick_along_the_aim_from_a_drawn_bow(self):
        for n, rule in SHOTS:
            c = load(n); h = R[rule]; f = c.pose(h); self.assertEqual(c.src["lands"]["shot"], h); self.assertLess(abs(turn(aimed(f))), 4, n); self.assertLess(abs(aimed(f)[2]), .12, n)
            self.assertTrue(c.arrow(h)); self.assertFalse(c.arrow(h+.5)); self.assertTrue(c.arrow(c.ticks)); self.assertGreater(c.controls(h)["draw"], .34, n); self.assertGreater(c.controls(h+1)["snap"], .99, n)
    def test_the_arrow_is_never_seen_beside_the_string_while_she_draws(self):
        for n, rule in SHOTS:
            for t in np.arange(0, R[rule]+.1, .5): self.assertLess(load(n).pose(t)["info"]["off"], .025, f"{n} {t}")
    def test_after_the_shot_she_walks_as_fast_as_the_rules_say(self):
        for d in M.DIRS:
            c = load(f"kite_shot_walk@{d}"); go = c.where(1.); self.assertAlmostEqual(np.linalg.norm(go)*30, R["speed"], 3); self.assertLess(abs((turn(go)-d+180) % 360-180), .1); [self.assertLess(abs(turn(aimed(c.pose(t)))), 12, f"{d} {t}") for t in (R["basic"]-1, R["basic"])]
            a, b = load("kite_shot"), c; self.assertEqual([a.arrow(t) for t in np.arange(0, a.ticks, .5)], [b.arrow(t) for t in np.arange(0, a.ticks, .5)])          # the arms are the same, so the next arrow comes at the same moment
        self.assertAlmostEqual(np.linalg.norm(load("kite_run").where(1.))*30, R["speed"], 3); self.assertLess(load("kite_shot").ticks, R["period"]+1)
    def test_the_spin_goes_once_round_in_the_window_of_the_rules(self):
        c = load("kite_w"); at = lambda t: c.air(t)[1]; self.assertEqual(at(0), 0); self.assertAlmostEqual(at(R["turn"]), 360); self.assertGreater(at(R["turn"]*.55), 120); self.assertLess(at(R["turn"]*.55), 260)
    def test_she_spins_at_full_speed_to_every_side_and_her_feet_are_off_the_ground(self):
        for d in M.DIRS:
            c = load(f"kite_w_walk@{d}"); self.assertEqual(c.ticks, load("kite_w").ticks); self.assertAlmostEqual(np.linalg.norm(c.where(1.))*30, R["speed"], 3); self.assertAlmostEqual(c.air(R["turn"])[1], 360)
            for t in (.2, .5, .8): f = c.pose(R["turn"]*t); self.assertGreater(min(f["P"]["ball_"+s][2] - M.RIG.head["ball_"+s][2] for s in "rl"), .02, f"{d} {t}")
    def test_the_vault_lands_where_and_when_the_rules_say(self):
        c = load("kite_e"); self.assertAlmostEqual(c.where(R["land"])[1], R["far"]); self.assertAlmostEqual(c.where(c.ticks)[1], R["far"]); low = lambda t: min(c.pose(t)["P"][b][2] - M.RIG.head[b][2] for b in ("ball_l", "ball_r")); self.assertGreater(low(R["land"]/2), .3); self.assertLess(low(R["land"]), .02)
    def test_a_change_of_the_rules_moves_the_moves(self):
        with mock.patch.dict(R, basic=9, thread=8, thread_free=15, turn=15 if R["turn"] != 15 else 11, far=4.6, rail=26, rail_free=32):
            for n, h in (("kite_shot", 9), ("kite_q", 8), ("kite_r", 26)): c = load(n); self.assertEqual(c.src["lands"]["shot"], h); self.assertLess(abs(turn(aimed(c.pose(h)))), 4, n); self.assertTrue(c.arrow(h)); self.assertFalse(c.arrow(h+.5)); self.assertEqual(judge.run(c)[0], [], n)
            c = load("kite_w"); self.assertAlmostEqual(c.air(R["turn"])[1], 360); self.assertEqual(judge.run(c)[0], []); [self.assertEqual(judge.run(load(f"kite_w_walk@{d}"))[0], [], d) for d in (0, 135)]; self.assertAlmostEqual(load("kite_e").where(99)[1], 4.6)

class Looks(unittest.TestCase):
    def test_thread_is_told_from_the_basic_shot_by_its_flat_bow_and_low_stance(self):
        a, b = load("kite_shot").pose(R["basic"]), load("kite_q").pose(R["thread"]); lie = lambda f: abs(f["P"]["string_up"][2]-f["P"]["string_lo"][2]); self.assertGreater(lie(a), lie(b)*1.8); self.assertGreater(a["P"]["pelvis"][2], b["P"]["pelvis"][2]+.12)
    def test_rail_goes_up_to_the_sky_before_it_aims(self):
        c = load("kite_r"); self.assertGreater(c.pose(5.5)["P"]["hand_l"][2], c.pose(R["rail"])["P"]["hand_l"][2]+.25)
    def test_the_string_hand_flies_back(self):
        for n, rule in SHOTS: c = load(n); h = R[rule]; self.assertGreater(np.linalg.norm(c.pose(h+2)["P"]["hand_r"]-c.pose(h)["P"]["hand_r"]), .28, n)
    def test_she_ends_on_the_ground_when_she_dies(self): f = load("kite_death").pose(99); self.assertLess(f["P"]["Head"][2], .4); self.assertLess(f["P"]["pelvis"][2], .4)

if __name__ == "__main__": unittest.main()

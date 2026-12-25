"""What must hold for every move outside the heroes. Numpy only: the bodies come from bones.json."""
import sys, unittest
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import beasts, bones, library, minions, motion

THINGS = bones.things(); BODY = {k: motion.Body(z) for k, z in THINGS.items()}; MOVES = {k: library.moves(k, BODY[k], z) for k, z in THINGS.items()}; R = motion.rules(); SUB = motion.SUB
def socket(k, m, name): i, at = BODY[k].sockets[name]; r, t, s = MOVES[k][m]; return t[:, i] + np.einsum("fij,j->fi", r[:, i], at - BODY[k].pivot[i])
def of(*kinds): return [k for k in THINGS if k.split("-")[0] in kinds]
MINIONS, CAMPS = ("fighter", "archer", "ram"), ("fang", "shell", "ember")

class World(unittest.TestCase):
    def test_everything_is_there(self):
        self.assertEqual(set(THINGS), {f"{k}-{t}" for k in MINIONS for t in ("blue", "red")} | {f"{k}-{t}-{s}" for k in ("gate", "core") for t in ("blue", "red") for s in ("whole", "damaged")} | {"smith", *CAMPS})
        for k in of(*MINIONS, *CAMPS): self.assertLessEqual({"wait", "walk", "attack", "die"}, set(MOVES[k]), k)
        for k in of(*CAMPS): self.assertIn("kneel", MOVES[k])
        for k in of("gate", "core"): self.assertLessEqual({"idle", "attack", "fall"}, set(MOVES[k]))
        self.assertLessEqual({"wait", "strike", "seal_1", "seal_2", "kneel", "come", "leave"}, set(MOVES["smith"]))
    def test_light_enough(self):
        """SPEC 17: a minion has at most 6,000 triangles. Ours stay at half, thirty of them walk at once."""
        for k in of(*MINIONS): self.assertLess(THINGS[k]["triangles"], 3200, k)
        for k in THINGS: self.assertLess(THINGS[k]["triangles"], 7000, k)
    def test_nothing_is_broken(self):
        for k, m in MOVES.items():
            for n, (r, t, s) in m.items(): self.assertTrue(np.isfinite(r).all() and np.isfinite(t).all(), (k, n)); self.assertLess(np.abs(np.einsum("fbij,fbkj->fbik", r, r) - np.eye(3)).max(), 1e-6, (k, n))
    def test_the_length_of_an_attack_is_the_period_of_the_rules(self):
        for k in of(*MINIONS, *CAMPS, "gate", "core"): self.assertEqual(len(MOVES[k]["attack"][0]) - 1, R[k.split("-")[0]]["period"] * SUB, k)
        for k in CAMPS: self.assertEqual(len(MOVES[k]["kneel"][0]) - 1, R["kneel"] * SUB)
    def test_blows_land_on_the_tick_of_the_rules(self):
        """On that tick the blade, the horns or the jaws are as far forward as they get before it, and they were still on their way a tick earlier."""
        for k, name, at_least in [(k, "hit", 1.0) for k in of("fighter")] + [(k, "hit", 1.5) for k in of("ram")] + [("fang", "hit", 2.0)]:
            p = -socket(k, "attack", name)[:, 1]; h = R[k.split("-")[0]]["hit"] * SUB; self.assertGreater(p[h], at_least, k); self.assertEqual(int(p[:h + 1].argmax()), h, k); self.assertGreater(p[h] - p[h - SUB], .25, k); self.assertLess(p[h:].max() - p[h], .12, k)
        z = np.array([MOVES["shell"]["attack"][1][:, BODY["shell"].at[f"foot_f{s}"], 2] for s in "lr"]).max(0); h = R["shell"]["hit"] * SUB; self.assertGreater(z[h - 2 * SUB], .3); self.assertLess(z[h], BODY["shell"].pivot[BODY["shell"].at["foot_fl"], 2] + .01)
    def test_shots_leave_on_the_tick_of_the_rules(self):
        for k in of("archer"):
            r, t, s = MOVES[k]["attack"]; h = R["archer"]["hit"] * SUB; b = BODY[k].at["bolt"]; self.assertLess(s[h, b], .01); self.assertGreater(s[h - SUB, b], .9); self.assertGreater(s[-1, b], .9)
        p = -socket("ember", "attack", "shot")[:, 1]; h = R["ember"]["hit"] * SUB; self.assertGreater(p[h] - p[:h - 2 * SUB].max(), .1); self.assertGreater(p[h], 1.2)
        for k in of("gate", "core"): s = MOVES[k]["attack"][2][:, BODY[k].at["crystal"]]; self.assertEqual(int(s.argmax()), R[k.split("-")[0]]["hit"] * SUB, k)
    def test_a_new_number_in_the_rules_moves_the_blow(self):
        old = minions.R["fighter"]["hit"]
        try:
            minions.R["fighter"]["hit"] = 9; k = "fighter-blue"; r, t, s = library.moves(k, BODY[k], THINGS[k])["attack"]; i, at = BODY[k].sockets["hit"]; p = -(t[:, i] + np.einsum("fij,j->fi", r[:, i], at - BODY[k].pivot[i]))[:, 1]; self.assertEqual(int(p[:9 * SUB + 1].argmax()), 9 * SUB); self.assertGreater(p[9 * SUB], p[old * SUB] + .3)
        finally: minions.R["fighter"]["hit"] = old
    def test_feet_do_not_slide(self):
        for k in of(*MINIONS, *CAMPS): v = R["march"] if k.split("-")[0] in MINIONS else R["chase"]; self.assertLess(motion.slide(BODY[k], MOVES[k]["walk"][1], v), .012, k)
    def test_loops_close(self):
        for k, m in MOVES.items():
            for n in ("wait", "walk", "kneel") if k.split("-")[0] not in ("gate", "core") else ():
                if n in m: r, t, _ = m[n]; self.assertLess(np.abs(t[0] - t[-1]).max(), 1e-3, (k, n)); self.assertLess(np.abs(r[0] - r[-1]).max(), 1e-3, (k, n))
            if "attack" in m and "wait" in m: self.assertLess(np.abs(m["attack"][1][-1] - m["wait"][1][0]).max(), 1e-6, k); self.assertLess(np.abs(m["attack"][1][0] - m["wait"][1][0]).max(), 1e-6, k)
        for k in of("gate", "core"):                                                      # the crystal has as many equal sides as the loop turns it by
            P = [BODY[k].points(THINGS[k], *(x[f] for x in MOVES[k]["idle"])) for f in (0, -1)]; self.assertLess(np.abs(P[0].max(0) - P[1].max(0)).max(), .25, k)
    def test_the_smith_does_not_turn_after_the_lock(self):
        r, t, _ = MOVES["smith"]["strike"]; h, lock = R["smith_windup"], R["smith_windup"] - R["smith_lock"]; c = BODY["smith"].at["chest"]; a, b = r[lock * SUB, c], r[(h - 4) * SUB, c]; self.assertLess(np.abs(a - b).max(), .02)
        p = socket("smith", "strike", "strike"); self.assertGreater(p[lock * SUB:(h - 4) * SUB, 2].min(), 2.5); self.assertLess(p[h * SUB, 2], .6); self.assertGreater(p[(h - 2) * SUB, 2] - p[h * SUB, 2], 1.); self.assertGreater(-p[h * SUB, 1], 1.8)
    def test_the_smith_holds_his_hammer_with_both_hands(self):
        """The left hand lies on the shaft, a full grip behind the right one, all the time he waits and strikes."""
        b = BODY["smith"]; l, r, h = (b.at[k] for k in ("hand_l", "hand_r", "hammer"))
        for m in ("wait", "strike"): q, t, _ = MOVES["smith"][m]; self.assertLess(np.linalg.norm(t[:, l] - t[:, h] - q[:, h] @ np.array([0, motion.GRIP, 0]), axis=1).max(), .06, m); self.assertLess(np.linalg.norm(t[:, r] - t[:, h], axis=1).max(), 1e-6, m)
    def test_no_limb_is_stretched(self):
        for k in of("smith", *MINIONS, *CAMPS):
            b = BODY[k]
            for m, (q, t, _) in MOVES[k].items():
                if m in ("die", "leave", "come"): continue
                for i, n in enumerate(b.names):
                    if n.split("_")[0] in ("fore", "hand", "shin", "foot"): p = b.parent[i]; self.assertLess(np.abs(np.linalg.norm(t[:, i] - t[:, p], axis=1) - np.linalg.norm(b.pivot[i] - b.pivot[p])).max(), .02, (k, m, n))
    def test_the_hammers_of_the_core_strike_on_the_tick_of_the_rules(self):
        for k in of("core"):
            b = BODY[k]; i = b.at["ham1"]; q = MOVES[k]["attack"][0][:, i]; top = q @ np.array([0, 0, 2.4]) + b.pivot[i]; far = np.hypot(top[:, 0], top[:, 1]); self.assertEqual(int(far.argmin()), R["core"]["hit"] * SUB, k); self.assertGreater(far.max() - far.min(), .4, k)
    def test_a_damaged_gate_has_lost_half_a_tower(self):
        for team in ("blue", "red"):
            whole, hurt = THINGS[f"gate-{team}-whole"], THINGS[f"gate-{team}-damaged"]; tall = lambda z: z["points"][(z["points"][:, 0] > .75) & (z["points"][:, 0] < 1.3) & (np.abs(z["points"][:, 1]) < .4)][:, 2].max(); self.assertLess(tall(hurt), .60 * tall(whole), team)
    def test_a_ram_is_small_beside_a_hero(self):
        for k in of("ram"): self.assertLess(np.ptp(THINGS[k]["points"][:, 0]), .95, k); self.assertLess(THINGS[k]["points"][:, 2].max(), 1.3, k)
    def test_seals_go_one_by_one(self):
        s = {m: MOVES["smith"][m][2] for m in ("wait", "strike", "seal_1", "seal_2", "kneel")}; l, r = BODY["smith"].at["seal_l"], BODY["smith"].at["seal_r"]; self.assertEqual(R["seals"], 2)
        self.assertTrue((s["wait"][:, [l, r]] == 1).all()); self.assertTrue((s["strike"][:, [l, r]] == 1).all()); self.assertLess(s["seal_1"][-1, r], .01); self.assertEqual(s["seal_1"][-1, l], 1); self.assertLess(s["seal_2"][0, r], .01); self.assertLess(s["seal_2"][-1, l], .01); self.assertLess(s["kneel"][:, [l, r]].max(), .01)
        self.assertLess(MOVES["smith"]["kneel"][1][0, BODY["smith"].at["head"], 2], MOVES["smith"]["wait"][1][0, BODY["smith"].at["head"], 2] - .7)
    def test_the_dead_come_to_rest(self):
        """The heap lies on the ground, low, and near the place. A minion's heap then sinks away, a building's stays."""
        for k in THINGS:
            m = "fall" if "fall" in MOVES[k] else "leave" if k == "smith" else "die"; r, t, s = MOVES[k][m]; P = BODY[k].points(THINGS[k], r, t, s); tall = THINGS[k]["points"][:, 2].max(); f = 30 * SUB if m != "fall" else -1
            self.assertLess(P[f, :, 2].max(), tall * .72, k); self.assertGreater(P[f, :, 2].min(), -.05, k); self.assertLess(np.abs(P[f, :, :2]).max(), max(np.abs(THINGS[k]["points"][:, :2]).max() + 1.2, 1.5), k)
            if m != "fall": self.assertLess(P[-1, :, 2].max(), P[f, :, 2].max() - .1, k)
            else: self.assertLess(np.abs(P[-1] - P[-3]).max(), .02, k)
    def test_the_two_teams_move_alike(self):
        """Nobody may read a tick from the colour of a minion."""
        for k in MINIONS:
            for m in ("wait", "walk", "attack"): self.assertLess(np.abs(MOVES[f"{k}-blue"][m][1][:, :len(BODY[f'{k}-blue'].names)] - MOVES[f"{k}-red"][m][1]).max(), 1e-6, (k, m))

if __name__ == "__main__": unittest.main()

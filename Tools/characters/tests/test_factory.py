"""python3 -m unittest discover Tools/characters/tests      Numpy and Pillow only, no Blender, no downloads."""
import os, sys, unittest
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import numpy as np
from factory import budget, gates
from factory.shapes import block, clip, normals, rim, subdivide


def volume(P, F): return sum(P[f[0]] @ np.cross(P[f[i]], P[f[i + 1]]) for f in F for i in range(1, len(f) - 1)) / 6

class Shapes(unittest.TestCase):
    def test_a_block_is_closed_and_right_side_out(self):
        P, F = block((1, 1, 1)); self.assertGreater(volume(P, F), .5); self.assertGreater((normals(P, F) * P).sum(1).min(), 0)

    def test_subdividing_carries_weights_that_still_add_up(self):
        P, F = block((1, 1, 1)); W = np.stack([P[:, 0] + .5, .5 - P[:, 0]], 1); X, _ = subdivide(np.column_stack([P, W]), F, 2); np.testing.assert_allclose(X[:, 3:].sum(1), 1, atol=1e-9)

    def test_a_cut_ends_exactly_on_the_line(self):
        n = 9; g = np.linspace(-1, 1, n); X = np.array([(x, y, 0.) for y in g for x in g]); F = [[j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i] for j in range(n - 1) for i in range(n - 1)]
        Y, G, _ = clip(X, F, .33 - X[:, 0]); self.assertAlmostEqual(Y[:, 0].max(), .33); Z, H = rim(Y, G, .1); self.assertAlmostEqual(Z[:, 2].min(), -.1); self.assertGreater(len(H), len(G))

class Budget(unittest.TestCase):
    pieces = [("coat", "gi", 2.), ("lace.001", "gi", .01), ("lace", "gi", .02), ("bow", "metal", .5), ("ring", "metal", .001), ("skin", "skin", 1.8)]

    def test_a_hero_without_settings_gets_the_old_numbers(self):
        b = budget.groups(); self.assertEqual(b, {"skin": 4900, "hair": 350, "gi": 3600, "crimson": 2300, "metal": 4600, "other": 1200}); area = [a for _, _, a in self.pieces]
        old = [max(8, b[k] * a ** .62 / sum(x ** .62 for x, (_, q, _) in zip(area, self.pieces) if q == k)) for a, (_, k, _) in zip(area, self.pieces)]; np.testing.assert_allclose(budget.shares(self.pieces, b), old)

    def test_a_heros_own_budget_changes_only_the_groups_it_names(self):
        self.assertEqual(budget.groups({"gi": 1500}), budget.GROUPS | {"gi": 1500}); self.assertEqual(budget.GROUPS["gi"], 3600)

    def test_more_takes_only_from_the_same_group_and_counts_for_every_piece_of_the_name(self):
        b = budget.groups(); a, z = budget.shares(self.pieces, b), budget.shares(self.pieces, b, {"lace": 3.}); self.assertLess(z[0], a[0]); self.assertGreater(z[1], a[1]); self.assertGreater(z[2], a[2]); self.assertEqual(z[3:], a[3:]); self.assertAlmostEqual(sum(z[:3]), 3600)

    def test_a_wrong_word_or_number_stops_and_says_which(self):
        for own in ({"cloth": 100}, {"gi": 0}, {"gi": -5}):
            with self.assertRaisesRegex(ValueError, next(iter(own))): budget.groups(own)
        for more in ({"lacing": 2.}, {"lace": 0}, {"lace": -1}):
            with self.assertRaisesRegex(ValueError, next(iter(more))): budget.shares(self.pieces, budget.groups(), more)

class Gates(unittest.TestCase):
    good = dict(triangles=24000, materials=1, texture=2048, most_bones_per_point=4, points_without_bone=0, texture_used=.5)

    def failed(self, results): return [w for w, _, ok in results if not ok]

    def test_budget_passes_and_each_limit_can_fail(self):
        self.assertEqual(self.failed(gates.budget(self.good)), [])
        for k, v in dict(triangles=25001, materials=3, texture=4096, most_bones_per_point=5, points_without_bone=1, texture_used=.2).items(): self.assertEqual(len(self.failed(gates.budget(self.good | {k: v}))), 1, k)

    def test_a_hero_with_bright_legs_and_dark_head_fails(self):
        r = np.random.default_rng(1); h = r.uniform(size=4000); up = np.clip((.15 + .45 * h + r.normal(size=4000) * .12 * (.3 + h)), .03, .9)[:, None] * [1, .95, .9]
        self.assertEqual(self.failed(gates.values(h, up)), []); self.assertGreaterEqual(len(self.failed(gates.values(1 - h, up))), 2)

    def test_a_hero_the_colour_of_the_ground_fails(self):
        shot = np.full((200, 200, 3), .4); mask = np.zeros((200, 200)); mask[60:140, 85:115] = 1; self.assertIn("pixels that differ clearly from the ground, at least 55%", self.failed(gates.readability(shot, mask)))
        shot[60:100, 85:100] = .9; shot[60:100, 100:115] = .1; shot[100:140, 85:115] = .1; self.assertEqual(self.failed(gates.readability(shot, mask)), [])

class EveryGateCanFail(unittest.TestCase):
    """One broken hero for each gate. The good ones above show that the same gates also pass."""
    def values(self, change):
        r = np.random.default_rng(1); h = r.uniform(size=4000); c = np.clip((.15 + .45 * h + r.normal(size=4000) * .12 * (.3 + h)), .03, .9)[:, None] * [1, .95, .9]; c = change(h, c.copy()); return [w for w, _, ok in gates.values(h, c) if not ok]

    def shot(self, tall=80, body=None, up=(.9, .1), low=.1):
        s = np.full((200, 200, 3), .4); m = np.zeros((200, 200)); a = 100 - tall // 2; m[a:a + tall, 85:115] = 1; mid = a + tall // 2; s[a:mid, 85:100], s[a:mid, 100:115], s[mid:a + tall, 85:115] = up[0], up[1], low; return [w for w, _, ok in gates.readability(s, m) if not ok]

    def test_values_one_by_one(self):
        def dark(h, c): c[h > .66] *= .45; return c
        def flat(h, c): c[h > .66] = .6; return c
        def black(h, c): c[:200] = 0; return c
        def loud(h, c): c[h < .6, 1:] = .03; c[h < .6, 0] = .75; return c
        self.assertIn("upper body lighter than legs, at least 1.25 times", self.values(dark)); self.assertEqual(["upper body has more contrast than legs"], self.values(flat))
        self.assertEqual(["pure black or white, under 2% of points"], self.values(black)); self.assertIn("strong colour only in small places, under 25%", self.values(loud))

    def test_readability_one_by_one(self):
        self.assertEqual([], self.shot()); self.assertEqual(["pixels tall from the game camera, 60 to 95"], self.shot(tall=40)); self.assertEqual(["pixels tall from the game camera, 60 to 95"], self.shot(tall=120))
        self.assertEqual(["light and dark inside the upper body, spread at least 0.12"], self.shot(up=(.9, .9))); self.assertEqual(["pixels that differ clearly from the ground, at least 55%"], self.shot(up=(.15, .43), low=.41))

    def test_a_hero_without_pictures_fails(self):
        import json, pickle, tempfile
        from PIL import Image
        with tempfile.TemporaryDirectory() as d:
            json.dump(Gates.good, open(f"{d}/numbers.json", "w")); X = np.array([[0, 0, 0, 1.], [1, 0, 0, 1], [0, 0, 1, 1]]); pickle.dump((None, X, [[0, 1, 2]], np.array([0, 0, .9, 0, 0, .9]), None), open(f"{d}/game.pkl", "wb")); Image.new("RGB", (8, 8), (90, 90, 90)).save(f"{d}/colour.png")
            self.assertIn("pictures from the game camera, game.png and maskgame.png", [w for w, _, ok in gates.run(d) if not ok])

if __name__ == "__main__": unittest.main()

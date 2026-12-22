"""python3 -m unittest discover Tools/characters/tests      Numpy and Pillow only, no Blender, no downloads."""
import os, sys, unittest
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import numpy as np
from factory import gates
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

if __name__ == "__main__": unittest.main()

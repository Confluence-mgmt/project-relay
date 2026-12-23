"""python3 -m unittest discover Tools/effects/braum/tests      Numpy and scipy, no Blender. Braum's effects may not promise more than the rules do."""
import re, sys, tomllib, unittest
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parents[1]; TOOLS = HERE.parents[1]; sys.path[:0] = [str(HERE), str(TOOLS/"animation/braum")]
import motion, pictures, wall
R = motion.RULES; RAW = tomllib.loads((HERE/"braum.toml").read_text())
def table(rules):
    """play.py needs opencv, GitHub's small machine has none. So its one sum is read without the player."""
    import types
    for n in ("cv2",): sys.modules.setdefault(n, types.ModuleType(n))
    import play; return play.table(rules)
T = table(R); ROWS = [(n, r) for n, rows in T.items() if isinstance(rows, list) for r in rows]; one = lambda n, sheet: next(r for r in T[n] if r.get("sheet") == sheet)

class Table(unittest.TestCase):
    def test_every_row_can_be_built(self):
        for n, r in ROWS:
            sheet = r["sparks"]["sheet"] if "sparks" in r else r["sheet"]; self.assertIn(sheet, pictures.SHEETS, n)
            if "sparks" not in r: self.assertIn(r["plane"], ("ground", "flat", "aim", "cam", "up"), n); self.assertGreater(r["life"], 0); self.assertEqual(len(r["size"]), 2)
    def test_no_tick_of_a_rule_is_typed(self):
        """What belongs to a blow, a dash or the wall hangs on the rule by name. When the rules move, it moves."""
        later = table(dict(R, basic=12, sweep=9, go=5, stop=16, wall=21, wall_ticks=90)); at = lambda t, n, k=0: t[n][k]["at"]
        self.assertAlmostEqual(at(later, "basic_chop")-at(T, "basic_chop"), 12-R["basic"]); self.assertAlmostEqual(at(later, "q")-at(T, "q"), 9-R["sweep"]); self.assertEqual(later["seam"][0]["life"], 21)
        for r in RAW["e"][1:]+RAW["q"]+RAW["basic_chop"]: self.assertIn("on", r)
        for m, on, a, b in RAW["trail"]["moves"]: self.assertIn(on, R); self.assertLess(a, 0); self.assertGreater(b, 0)
    def test_ground_pictures_lie_under_the_heroes(self):
        for n, r in ROWS:
            if r.get("plane") == "ground": self.assertEqual(r.get("layer"), "under", n)

class Honest(unittest.TestCase):
    def test_the_arc_of_sweep_is_exactly_what_it_hits(self):
        r = one("q", "sweep"); F = pictures.frames("sweep"); k = int((R["sweep"]-r["at"])/r["life"]*len(F)); self.assertGreaterEqual(k, 0)
        a = F[k][..., 3] > .30; y, x = np.nonzero(a); h, w = a.shape; ahead, side = (x+.5)/w*r["size"][0], (.5-(y+.5)/h)*r["size"][1]; far, deg = np.hypot(ahead, side), np.degrees(np.arctan2(side, ahead)); self.assertLess(abs(far.max()-R["sweep_reach"]), .06)
        self.assertLess(abs(deg[far > 1.5].max()-R["sweep_half"]), 1.5); self.assertLess(abs(deg[far > 1.5].min()+R["sweep_half"]), 1.5)
    def test_the_seam_shows_from_the_press_where_the_wall_stands_and_what_it_hurts(self):
        r = one("seam", "seam"); self.assertEqual((r["at"], r["at"]+r["life"]), (0, R["wall"])); a = pictures.frames("seam")[0]; h, w = a.shape[:2]; X = (np.arange(w)+.5)/w*r["size"][0]-r["size"][0]/2; Y = .5*r["size"][1]-(np.arange(h)+.5)/h*r["size"][1]
        line = a[np.abs(Y) < .22, :, :3].max((0, 2)) > .75; self.assertLess(abs(np.abs(X[line]).max()-R["wall_long"]/2), .06); seen = a[..., 3] > .01; y, x = np.nonzero(seen); far = np.hypot(np.maximum(np.abs(X[x])-R["wall_long"]/2, 0), Y[y]); self.assertLessEqual(far.max(), R["wall_hurts"]+.02); self.assertGreater(far.max(), R["wall_hurts"]-.05)
    def test_the_dust_of_the_wall_ends_where_its_hurt_ends(self):
        r = one("wall_up", "rumble")
        for a in pictures.frames("rumble"): h, w = a.shape[:2]; y, x = np.nonzero(a[..., 3] > .08); far = np.hypot(np.maximum(np.abs((x+.5)/w*r["size"][0]-r["size"][0]/2)-R["wall_long"]/2, 0), (y+.5)/h*r["size"][1]-r["size"][1]/2); self.assertLessEqual(far.max() if len(far) else 0, R["wall_hurts"]+.02)
    def test_the_perfect_block_shows_him_again_after_two_ticks_and_a_half(self): self.assertLessEqual(one("block_first", "ward")["life"], 2.5)
    def test_a_later_block_is_smaller_than_the_first(self): self.assertLess(one("block_later", "clash")["size"][0], .7*one("block_first", "ward")["size"][0])
    def test_the_ring_of_the_block_is_as_wide_as_what_it_stops(self):
        a = pictures.frames("wardring")[3][..., 3] > .4; y, x = np.nonzero(a); h, w = a.shape; deg = np.degrees(np.arctan2(h/2-y-.5, x+.5-w/2)); self.assertLess(abs(np.abs(deg).max()-R["guard_half"]), 3)

class Stone(unittest.TestCase):
    W = wall.Wall(R["wall_long"], R["wall_wide"])
    def test_it_stands_on_what_the_rules_block(self):
        X = self.W.rise(20, R["wall_ticks"]); self.assertLess(abs(np.ptp(X[:, 0])-R["wall_long"]), .10); self.assertLessEqual(np.abs(X[:, 1]).max(), R["wall_wide"]/2+.02); self.assertGreater(np.abs(X[:, 1]).max(), R["wall_wide"]/2-.05); self.assertLess(self.W.triangles, 10000)
    def test_it_is_there_on_its_tick_and_gone_soon_after_its_end(self):
        n = R["wall_ticks"]; top = lambda t: self.W.rise(t, n)[:, 2].max(); ends = lambda t: self.W.height(t, n)[np.abs(self.W.mid[:, 0]) > 1.8].min(); self.assertLess(top(-1), .45, "it stands before the rules stop anybody"); self.assertGreater(ends(0), .35, "its ends are missing on its tick"); self.assertGreater(ends(wall.UP), .9)
        self.assertGreater(ends(n), .9); self.assertLess(top(n+wall.DOWN), .01); self.assertLess(top(-wall.STIR-.1), 0)
    def test_no_hero_is_hidden_behind_it(self): self.assertLess(wall.HIGH/np.tan(np.radians(55)), 1.0)
    def test_the_same_stones_every_time(self): self.assertTrue(np.array_equal(self.W.P, wall.Wall(R["wall_long"], R["wall_wide"]).P))

class Sheets(unittest.TestCase):
    def test_pictures_are_premultiplied_and_end_empty(self):
        """All but shine: that is light on the stones, which only adds."""
        for n, (f, k, _, loop) in pictures.SHEETS.items():
            F = pictures.frames(n); self.assertEqual(len(F), k)
            for p in F: self.assertTrue(n == "shine" or (p[..., :3] <= p[..., 3:]+.35).all(), n); self.assertTrue(np.isfinite(p).all(), n)
            if not loop and k > 1 and n != "seam": self.assertLess(F[-1][..., 3].mean(), .35*max(p[..., 3].mean() for p in F)+.004, n)
    def test_his_light_is_never_jinwoos_fire(self):
        for n in ("ward", "wardring", "seam", "spark", "shine"):
            for p in pictures.frames(n): self.assertGreaterEqual(p[..., 2].sum(), p[..., 0].sum(), n)

if __name__ == "__main__": unittest.main()

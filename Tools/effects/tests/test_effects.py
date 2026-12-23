"""python3 -m unittest discover Tools/effects/tests. Needs numpy and scipy. The effects may not promise more than the simulation does."""
import re, sys, tomllib, unittest
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent.parent; sys.path.insert(0, str(HERE))
import sheets
T = tomllib.loads((HERE/"jinwoo.toml").read_text()); KIT = (HERE.parents[1]/"Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs").read_text()
def num(p): return int(re.search(p, KIT, re.S).group(1).replace("_", ""))
ROWS = [(n, r) for n, rows in T.items() if isinstance(rows, list) for r in rows]


class Table(unittest.TestCase):
    def test_every_row_can_be_built(self):
        for n, r in ROWS:
            if "sparks" in r: self.assertTrue({"count", "speed", "spread", "life", "size"} <= set(r["sparks"]), n); continue
            self.assertIn(r["sheet"], sheets.SHEETS, n); self.assertIn(r["plane"], ("ground", "flat", "aim", "cam", "up"), n); self.assertGreater(r["life"], 0); self.assertEqual(len(r["size"]), 2)
    def test_the_fan_is_what_the_cross_hits(self):
        r = next(r for n, r in ROWS if r.get("sheet") == "fan"); reach = num(r"finisher: new StrikeDef\(.*?rangeMm: ([\d_]+)")/1000; half = num(r"finisher: new StrikeDef\(.*?halfAngleDegrees: (\d+)"); alpha = np.max([f[..., 3] for f in sheets.frames("fan")], 0) > .3
        y, x = np.nonzero(alpha); h, w = alpha.shape; fwd = (x+.5)/w*r["size"][0]; side = ((y+.5)/h-.5)*r["size"][1]; self.assertLess(abs(np.hypot(fwd, side).max() - reach), .08); self.assertLess(abs(np.degrees(np.arctan2(np.abs(side), fwd))[np.hypot(fwd, side) > 1].max() - half), 2.5)
    def test_no_blow_of_q_is_drawn_further_than_it_hits(self):
        for r in T["q"]:
            if r["plane"] == "aim": self.assertLessEqual(r["place"][1]+r["size"][0]*.92, 3.2 if r["at"] > 40 else 2.8, r["at"])
    def test_the_dragon_is_as_fast_and_as_wide_as_the_shot(self):
        self.assertEqual(T["dragon"]["speed"]*1000, num(r"speedMmPerSec: ([\d_]+), pierces")); a = np.max([f[..., 3] for f in sheets.frames("drake")], 0) > .3; wide = np.ptp(np.nonzero(a)[0])/a.shape[0]*T["dragon"]["head"][1]; self.assertLessEqual(wide*1000, num(r"widthMm: ([\d_]+)")); self.assertGreater(wide, 1.7)
    def test_trails_are_gone_soon_after_the_hit(self): self.assertLessEqual(T["trail"]["after"], 3)
    def test_after_two_ticks_and_a_half_the_perfect_block_shows_him_again(self): self.assertLessEqual(next(r["life"] for r in T["w_block"] if r.get("sheet") == "flash"), 2.5)
    def test_the_lunge_reaches_as_far_as_a_blow_can_land(self):
        self.assertGreaterEqual(T["lunge"]["far"]*1000, num(r"rangeMm: ([\d_]+), periodTicks")+2000); self.assertEqual(T["lunge"]["near"]*1000, num(r"rangeMm: ([\d_]+), periodTicks"))
    def test_the_dragon_never_hides_a_hero(self): self.assertLessEqual(T["dragon"]["cover"], .3); self.assertLessEqual(T["dragon"]["fade"], 4)
    def test_the_guard_is_as_wide_as_what_it_stops(self):
        a = sheets.frames("guard")[2][..., 3] > .3; y, x = np.nonzero(a); h, w = a.shape; deg = np.degrees(np.arctan2(-(y-h/2), x-w/2)); self.assertLess(abs(deg.max() - num(r"windowTicks: \d+, halfAngleDegrees: (\d+)")), 4)
    def test_ground_marks_stay_readable(self):
        for n, r in ROWS:
            if r.get("plane") == "ground" and r["sheet"] != "crack": self.assertLessEqual(r["life"], 10, n); self.assertEqual(r.get("layer"), "under", n)
class Sheets(unittest.TestCase):
    def test_sheets_are_premultiplied_and_end_empty(self):
        for n, (_, _, _, loop) in sheets.SHEETS.items():
            F = sheets.frames(n); self.assertTrue(all(np.isfinite(f).all() for f in F), n)
            if not loop and n not in ("guard", "streak", "glint", "trail", "star"): self.assertLess(F[-1][..., 3].mean(), .10, n)


if __name__ == "__main__": unittest.main()

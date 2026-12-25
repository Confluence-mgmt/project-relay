"""python3 -m unittest discover Tools/effects/tests. Needs numpy and scipy. The effects may not promise more than the simulation does."""
import re, sys, tomllib, unittest
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent.parent; sys.path.insert(0, str(HERE))
import sheets
T = tomllib.loads((HERE/"jinwoo.toml").read_text()); KIT = (HERE.parents[1]/"Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs").read_text()
GRACE = int(re.search(r"HeroReleaseGraceMm = ([\d_]+)", (HERE.parents[1]/"Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs").read_text()).group(1).replace("_", ""))
def num(p): return int(re.search(p, KIT, re.S).group(1).replace("_", ""))
# His basic and his speed are in the table of stats since T-110: mm a second, reach in mm, hundredths of a tick between two, windup in ticks.
def stats(names, table=None, maker=None):
    """Numbers from Jinwoo's row in the table of stats, asked for by the names HeroStats gives them. A new column shifts nothing, a missing one is named."""
    sim = HERE.parents[1]/"Game/Packages/com.relay.core/Runtime/Sim/Stats"; row = re.search(r'new HeroStats\("Jinwoo",(.*)', table or (sim/"StatTable.cs").read_text()); made = re.search(r"HeroStats\(string name, ([^)]*)\)", maker or (sim/"HeroStats.cs").read_text())
    if not row or not made: raise ValueError("no row for Jinwoo in StatTable.cs" if not row else "no constructor in HeroStats.cs")
    got = dict(zip((p.split()[-1] for p in made.group(1).split(",")), re.findall(r"Line\([^)]*\)|[\d_]+", row.group(1))))
    for n in names:
        if not re.fullmatch(r"[\d_]+", got.get(n, "")): raise ValueError(f"no number '{n}' for Jinwoo in StatTable.cs")
    return [int(got[n].replace("_", "")) for n in names]
SPEED, REACH, WINDUP = stats(["moveSpeedMm", "rangeMm", "windupTicks"])
def of(ability, p): return num(rf"\b{ability}: new AbilityDef\((?:(?!new AbilityDef).)*?{p}: ([\d_]+)")          # a number of one ability, never of the next one
def row(move, sheet): return [r for r in T[move] if r.get("sheet") == sheet]
def lands(r): return int(np.ceil(r["at"]))          # what goes with a tick starts a fraction before it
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
            if r["plane"] == "aim": self.assertLessEqual(r["place"][1]+r["size"][0]*.92, num(rf"{'finisher' if r['at'] > 40 else 'strikes'}: new StrikeDef\(.*?rangeMm: ([\d_]+)")/1000, r["at"])
        ends = max(r["place"][1]+r["size"][0]*.92 for r in T["q"] if r["plane"] == "aim" and r["at"] < 40); self.assertAlmostEqual(of("q", "rangeMm")/1000-ends, .22, delta=.05, msg="the fire of the first four blows ends 22 cm before their range: a new range needs a new size")
    def test_q_comes_on_its_ticks_and_is_over_when_he_is_free(self):
        last = num(r"finisher: new StrikeDef\(firstTick: (\d+)"); every = {of("q", "firstTick")+i*of("q", "everyTicks") for i in range(of("q", "count"))}
        self.assertTrue({lands(r) for r in row("q", "thrust")} <= every); self.assertEqual({lands(r) for n in ("thrust_big", "fan", "crack") for r in row("q", n)}, {last}); self.assertEqual(T["aura"]["q"][-1], [of("q", "controlTick"), 0.0])
    def test_the_arc_stands_as_long_as_the_block_may_last(self):
        """As long as the rules let him hold it (R101). The game ends the row with the block."""
        held = next(r for r in T["w"] if r.get("hold")); self.assertEqual(held["at"]+held["life"], of("w", "windowTicks")); self.assertGreater(row("w", "guard")[0]["life"], held["at"])
    def test_the_fists_burn_as_long_as_the_stolen_power_lasts(self):
        for what in ("flames", "aura"): self.assertEqual(T[what]["w_parry"][-1], [of("w", "buffTicks"), 0.0], what)
    def test_the_step_kicks_up_dust_where_it_ends(self):
        end = of("e", "firstTick")+of("e", "ticks"); self.assertEqual(row("e", "dust")[-1]["at"], end); self.assertLess(max(T["ghosts"]["at"]), end); self.assertEqual(row("e", "streak")[0]["size"][0]*1000, of("e", "distanceMm"))
    def test_the_ground_breaks_when_the_heel_strikes(self):
        """The table is written on the marks of the clip: off the ground on `rise`, the heel down on `strike`. If the rules move, clip.fit() moves both."""
        c = tomllib.loads((HERE.parent / "animation/clips/jinwoo_r.toml").read_text()); self.assertEqual({lands(r) for r in T["r"] if r["at"] < 8}, {c["rise"]}); self.assertEqual(lands(row("r", "burst_big")[0]), c["strike"]); self.assertEqual(T["dragon"]["free"], c["strike"])
        self.assertLessEqual(abs(c["strike"] - of("r", "releaseTick")), 2)
    def test_the_dragon_is_as_fast_and_as_wide_as_the_shot(self):
        """Its head and mane fill most of the metres that hit, and never more, as large as the game draws it. The body behind it hits nobody, so it may be longer but not wider."""
        import dragon
        D = T["dragon"]; shot = of("r", "widthMm")/1000; self.assertEqual(D["speed"]*1000, of("r", "speedMmPerSec")); P, F, C = dragon.build(dragon.Way([(x, 0, 2.) for x in np.linspace(0, 14, 140)]), 14., 0., shot/D["wide"], wave=0.); seen = P[C[:, 3] > .3]; wide = np.ptp(seen[:, 1])
        self.assertLessEqual(wide, shot); self.assertGreater(wide, .8*shot); self.assertGreater(np.ptp(seen[:, 0]), 6.); self.assertTrue(np.isfinite(P).all() and np.isfinite(C).all())
    def test_what_is_under_the_ground_is_not_seen(self):
        import dragon
        P, F, C = dragon.build(dragon.Way([(0, 0, z) for z in np.linspace(-9, 2, 90)]), 11., 0.); self.assertEqual(C[P[:, 2] < 0][:, 3].max(), 0)
    def test_trails_are_gone_soon_after_the_hit(self): self.assertLessEqual(T["trail"]["after"], 3)
    def test_after_two_ticks_and_a_half_the_perfect_block_shows_him_again(self): self.assertLessEqual(next(r["life"] for r in T["w_parry"] if r.get("sheet") == "flash"), 2.5)
    def test_the_step_is_as_long_as_he_can_walk_in_a_windup(self): self.assertEqual(T["step"]["near"]*1000, REACH); self.assertAlmostEqual(T["step"]["walk"], SPEED/1000*WINDUP/30, places=1)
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
            if not loop and n not in ("guard", "streak", "glint", "trail", "star", "rock"): self.assertLess(F[-1][..., 3].mean(), .10, n)


GROUNDS = (.35, .5, .65)           # dark, middle and light stone, as the screen shows them
def unity(tex, ground, fade=1., alpha_only=False):
    """Unity in Linear: the file's 8 bits, the colour decoded on reading, blend One, OneMinusSrcAlpha on linear light, back to the screen."""
    q = np.round(np.asarray(tex)*255)/255; return sheets.srgb(sheets.linear(q[..., :3])*(1 if alpha_only else fade)+sheets.linear(ground)*(1-q[..., 3:]*fade))
def film(tex, ground, fade=1.): return np.clip(tex[..., :3]*fade+ground*(1-tex[..., 3:]*fade), 0, 1)
class Unity(unittest.TestCase):
    PIXEL = np.array([.50, .17, .03, .50])          # one soft pixel at the edge of a punch, as the film's sheet has it
    def test_one_soft_pixel_looks_the_same_in_film_and_in_unity(self):
        want = film(self.PIXEL, .55); self.assertLess(np.abs(unity(sheets.for_unity(self.PIXEL), .55)-want).max(), .01); self.assertGreater((want-unity(self.PIXEL, .55))[0], .12, "the film's own sheet: its red comes out much too dark")
        for g in GROUNDS: self.assertLess(np.abs(unity(sheets.for_unity(self.PIXEL), g)-film(self.PIXEL, g)).max(), .08, g)
    def test_a_fade_takes_colour_and_alpha(self):
        p = sheets.for_unity(self.PIXEL); self.assertLess(np.abs(unity(p, .55, 0.)-.55).max(), 1e-6); red = [unity(p, .55, f, alpha_only=True)[0] for f in (1, .5, 0)]
        self.assertTrue(red[0] < red[1] < red[2], "alpha alone: the weaker, the brighter"); self.assertLess(np.abs(unity(p, .55, .5)-film(self.PIXEL, .55, .5)).max(), .07)
    def test_every_sheet_for_unity_is_close_to_the_film(self):
        for n in sheets.SHEETS:
            F = np.concatenate([f.reshape(-1, 4) for f in sheets.frames(n)[:6:2]]); soft = F[(F[:, 3] > .1) & (F[:, 3] < .9)]; U = sheets.for_unity(soft)
            for g in GROUNDS: self.assertLess(np.abs(unity(U, g)-film(soft, g)).mean(), .03, f"{n} on {g}")
            self.assertTrue(((U >= 0) & (U <= 1)).all(), n)


class Reader(unittest.TestCase):
    def test_a_new_column_shifts_nothing_and_a_missing_one_is_named(self):
        sim = HERE.parents[1]/"Game/Packages/com.relay.core/Runtime/Sim/Stats"; table, maker = (sim/"StatTable.cs").read_text(), (sim/"HeroStats.cs").read_text(); names = ["moveSpeedMm", "rangeMm", "windupTicks"]
        row = next(x for x in table.splitlines() if '"Jinwoo"' in x); self.assertEqual(stats(names, table.replace(row, row.replace('"Jinwoo", ', '"Jinwoo", 77, ')), maker.replace("string name, ", "string name, int mana, ")), [SPEED, REACH, WINDUP])
        with self.assertRaisesRegex(ValueError, "windupTicks"): stats(names, table, maker.replace("int windupTicks", "int windup"))
        with self.assertRaisesRegex(ValueError, "row for Jinwoo"): stats(names, table.replace('"Jinwoo"', '"Jin"'))

if __name__ == "__main__": unittest.main()

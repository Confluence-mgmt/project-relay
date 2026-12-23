"""python3 -m unittest discover Tools/sound/tests. Needs numpy, scipy and ffmpeg. Works on the finished files, so it needs no recordings."""
import csv, hashlib, json, re, sys, tomllib, unittest
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent.parent; sys.path.insert(0, str(HERE))
import dsp, mix
from make import EVENTS, names
KIT = (HERE.parents[1]/"Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs").read_text(); MADE = json.loads((HERE/"made.json").read_text())
def num(p): return int(re.search(p, KIT, re.S).group(1))
def sound(f): return dsp.read(HERE/"ogg"/f"{f}.ogg")
def top(x): k = 480; return int(np.argmax(np.convolve(x**2, np.ones(k)/k)[:len(x)]))/48          # ms to the loudest moment
def power(x, low, high): X = np.abs(np.fft.rfft(x))**2; f = np.fft.rfftfreq(len(x), 1/dsp.RATE); return X[(f >= low) & (f < high)].sum()
HITS = [e for e in EVENTS if e.endswith("_hit") or e.startswith("q_hit") or e in ("q_cross", "perfect_block", "hurt")]


class Files(unittest.TestCase):
    def test_all_files_are_there_and_are_the_ones_we_measured(self):
        want = {n for e in EVENTS for n in names(e)}; self.assertEqual({f.stem for f in (HERE/"ogg").glob("*")}, want); self.assertEqual(set(MADE), want)
        for f in want: self.assertEqual(hashlib.sha256((HERE/"ogg"/f"{f}.ogg").read_bytes()).hexdigest()[:16], MADE[f]["sha256"], f)
    def test_all_are_equally_loud_and_none_clips(self):
        for e in EVENTS:
            for f in names(e): x = sound(f); self.assertLess(abs(dsp.loud(x)-dsp.LEVEL), 1.1, f); self.assertLess(dsp.peak(x), -1., f)
    def test_they_are_small(self): self.assertLess(sum(f.stat().st_size for f in (HERE/"ogg").glob("*")), 1_000_000)
    def test_every_recording_has_a_free_licence_a_place_and_a_checksum(self):
        s = tomllib.loads((HERE/"sources.toml").read_text()); self.assertIn("CC0", s.pop("licence"))
        for n, r in s.items(): self.assertEqual(set(r), {"item", "file", "sha1"}, n); self.assertEqual(len(r["sha1"]), 40)
        used = set(re.findall(r'cut\("(\w+)"', (HERE/"recipes.py").read_text())); self.assertLessEqual(used, set(s)); self.assertEqual(set(s)-used, set(), "a source nobody uses")
    def test_the_unity_table_is_the_table(self):
        rows = {r["event"]: r for r in csv.DictReader(open(HERE/"unity.csv"))}; self.assertEqual(set(rows), set(EVENTS))
        for e, r in rows.items(): self.assertEqual((float(r["volume_db"]), int(r["priority"]), r["files"].split()), (EVENTS[e]["volume"], EVENTS[e]["priority"], [n+".ogg" for n in names(e)]), e)
    def test_what_repeats_has_three_that_differ(self):
        for e in ("basic_swing", "basic_hit", "q_hit_1", "q_hit_4", "q_cross", "e_dash", "hurt", "minion_hit", "gate_hit", "gold"):
            self.assertGreaterEqual(EVENTS[e]["files"], 3); a, b, c = (sound(f) for f in names(e)[:3])
            for p, q in ((a, b), (b, c), (a, c)): m = min(len(p), len(q)); self.assertLess(abs(np.corrcoef(p[:m], q[:m])[0, 1]), .97, e)


class Timing(unittest.TestCase):
    def test_a_hit_is_heard_on_its_tick(self):
        """Within one tick (33 ms) of its start it is at its loudest, and it starts at once."""
        for e in HITS:
            for f in names(e): self.assertLess(top(sound(f)), 90 if e == "gate_hit" else 33, f); x = np.abs(sound(f)); self.assertLess(np.argmax(x > x.max()*.25)/48, 12, f)
    def test_a_swing_is_loudest_just_before_its_hit(self):
        for e, hits in (("basic_swing", [num(r"windupTicks: (\d+)")]), ("q_swing", [5, 14, 23, 32])):
            at = EVENTS[e]["at"]; at = at if isinstance(at, list) else [at]
            for a, h in zip(at, hits): early = h-a-top(sound(names(e)[0]))*.03; self.assertTrue(-.2 < early < 1.2, (e, h, early))
    def test_there_is_a_hole_before_the_last_blow(self):
        last = num(r"finisher: new StrikeDef\(firstTick: (\d+)"); end = EVENTS["q_load"]["at"]+len(sound("q_load"))/dsp.RATE*30; self.assertTrue(last-2 < end < last-.8, end)
    def test_starts_are_the_ticks_of_the_simulation(self):
        self.assertEqual(EVENTS["r_launch"]["at"], num(r"releaseTick: (\d+)")); self.assertEqual(EVENTS["w_miss"]["at"], num(r"windowTicks: (\d+)")); self.assertEqual(EVENTS["e_stop"]["at"], num(r"e: new AbilityDef.*?controlTick: (\d+)"))


class Clear(unittest.TestCase):
    def ringing(self, x):
        """From 300 to 700 ms, between 1,250 and 4,200 Hz: how loud it still is (dB of the whole sound), and how much of that lies in its two strongest
        tones, each 40 Hz wide. A bell is loud and has nearly all of it there. A whoosh is loud but spread out. Coins are pure but gone."""
        a, b = dsp.n(.30), dsp.n(.70)
        if len(x) < a+4800: return -99., 0.
        X = np.abs(np.fft.rfft(x[a:b]*np.hanning(len(x[a:b])), dsp.RATE))[1250:4200]**2/dsp.RATE; all_ = X.sum()+1e-12; k = np.convolve(X, np.ones(40), "same"); i = int(np.argmax(k)); first = k[i]; k[max(0, i-60):i+60] = 0; return 10*np.log10(all_/(x**2).sum()), (first+k.max())/all_
    def test_only_the_perfect_block_rings_on(self):
        level, pure = self.ringing(sound("perfect_block")); self.assertGreater(level, -16); self.assertGreater(pure, .7)
        for e in EVENTS:
            for f in names(e):
                if e != "perfect_block": l, p = self.ringing(sound(f)); self.assertFalse(l > -28 and p > .35, f"{f} rings too: {l:.0f} dB, {p:.2f}")
    def test_it_is_heard_through_a_whole_fight(self):
        """The same fight with and without the block: from 100 to 500 ms its band must stand well above all the noise."""
        def fight(block):
            d = mix.Desk(3., 7)
            for i in range(12): d.play(("basic_hit", "minion_hit", "gate_hit", "q_hit_3")[i % 4], .25*i)
            if block: d.play("perfect_block", 1.5)
            return d.render()[dsp.n(1.6):dsp.n(2.0)].sum(1)
        self.assertGreater(10*np.log10(power(fight(True), 1250, 4200)/power(fight(False), 1250, 4200)), 8)
    def test_a_blow_he_takes_is_not_a_blow_he_gives(self):
        for a in names("hurt"):
            for b in names("basic_hit"): x, y = sound(a), sound(b); self.assertGreater(10*np.log10(power(y, 2500, 12000)/power(y, 20, 20000)*power(x, 20, 20000)/power(x, 2500, 12000)), 8)
    def test_nothing_lives_only_in_the_bass(self):
        for e in EVENTS:
            for f in names(e): x = sound(f); self.assertGreater(power(x, 180, 20000)/power(x, 20, 20000), .25, f"{f} is lost on a laptop")
    def test_raising_the_guard_has_no_metal(self): x = sound("w_raise"); self.assertLess(power(x, 3000, 20000)/power(x, 20, 20000), .05)
    def test_the_ladder_of_volumes(self):
        v = {e: EVENTS[e]["volume"] for e in EVENTS}; self.assertTrue(v["q_hit_1"] < v["q_hit_2"] < v["q_hit_3"] < v["q_hit_4"] < v["q_cross"] <= v["r_hit"]); self.assertLess(v["minion_hit"], v["basic_hit"]); self.assertLess(v["step"], v["gold"]); self.assertGreaterEqual(v["perfect_block"], v["q_cross"])
if __name__ == "__main__": unittest.main()

"""The finished files against the table, the rules and the clips. No raw recording needed: python3 -m unittest discover Tools/sound/tests"""
import hashlib, json, re, sys, tomllib, unittest
from pathlib import Path
HERE = Path(__file__).resolve().parents[1]; ROOT = HERE.parents[1]; sys.path.insert(0, str(HERE))
import dsp, make, mix
TABLE = tomllib.loads((HERE/"sounds.toml").read_text()); SOUNDS, MOVES = TABLE["sounds"], TABLE["moves"]
MADE = json.loads(make.BOOK.read_text()); FROM = tomllib.loads((HERE/"sources.toml").read_text())
LATER = ("choose",)          # for the window of T-117
KIT = (ROOT/"Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs").read_text()
def number(pattern): return int(re.search(pattern, KIT, re.S).group(1))
def stat(name, hero="Jinwoo"):
    """One number of his row in the table of stats, by the name the constructor of HeroStats gives it: a new column shifts nothing."""
    stats = ROOT/"Game/Packages/com.relay.core/Runtime/Sim/Stats"
    names = re.search(r"HeroStats\(string name, ([^)]*)\)", (stats/"HeroStats.cs").read_text()).group(1); row = re.search(rf'new HeroStats\("{hero}",(.*)', (stats/"StatTable.cs").read_text()).group(1)
    return int(dict(zip((p.split()[-1] for p in names.split(",")), re.findall(r"Line\([^)]*\)|[\d_]+", row)))[name].replace("_", ""))
def clip(name): return tomllib.loads((ROOT/f"Tools/animation/clips/jinwoo_{name}.toml").read_text())
def files(): return [(s, k, make.MADE/f"{s}_{k+1}.wav") for s, t in SOUNDS.items() for k in range(t["takes"])]


class Files(unittest.TestCase):
    def test_exactly_the_files_of_the_table_are_there(self):
        self.assertEqual(sorted(p.name for p in make.MADE.glob("*.wav")), sorted(p.name for _, _, p in files()))
    def test_every_take_is_as_loud_as_the_table_says_and_never_clips(self):
        for s, k, p in files():
            x = dsp.wav(p)
            with self.subTest(p.name): self.assertAlmostEqual(dsp.loud(x), SOUNDS[s]["level"], delta=.5); self.assertLess(dsp.peak(x), -1.)
    def test_short(self):
        for s, k, p in files():
            with self.subTest(p.name): self.assertLessEqual(len(dsp.wav(p))/48, SOUNDS[s]["longest"])
    def test_the_moment_is_where_the_mark_says(self):
        """Half a frame at 60 pictures a second is 8 ms. A blow must be up within 4 ms of its mark."""
        for s, k, p in files():
            t = SOUNDS[s]; x = dsp.wav(p)
            with self.subTest(p.name): self.assertLess(abs(dsp.onset(x, t["mark"]) - t["mark"]), 4)
    def test_takes_differ_but_are_one_family(self):
        import numpy as np
        for s, t in SOUNDS.items():
            X = [dsp.wav(make.MADE/f"{s}_{k+1}.wav") for k in range(t["takes"])]
            for i in range(len(X)):
                for j in range(i):
                    a, b = X[i], X[j]; n = min(len(a), len(b)); r = abs(np.dot(a[:n], b[:n]))/np.sqrt(np.dot(a, a)*np.dot(b, b))
                    with self.subTest(f"{s} {i+1} {j+1}"): self.assertLess(r, .97)
    def test_no_mud(self):
        """Fists carry their weight between 90 and 250 hertz and their bite above 1000. What is below 60 only eats room."""
        for s, k, p in files():
            q = dsp.bands(dsp.wav(p))
            with self.subTest(p.name): self.assertLess(q["below 60"], .20)
            if s in ("basic_hit", "jab", "minion_hit", "guard_hit"):
                with self.subTest(p.name): self.assertGreater(q["1000 to 5000"], .08)
    def test_a_stopped_blow_cannot_be_taken_for_a_blow_that_landed(self):
        """Closed eyes: steel rings on above 2000 hertz long after a fist is silent, and a miss has no hit at all."""
        def rings(name): x = dsp.band(dsp.wav(make.MADE/f"{name}.wav"), 2000); return dsp.loud(x[dsp.n(.12):])-dsp.loud(x)
        for k in range(SOUNDS["perfect"]["takes"]):
            self.assertGreater(rings(f"perfect_{k+1}"), -14)
        for s in ("basic_hit", "jab", "minion_hit"):
            for k in range(SOUNDS[s]["takes"]): self.assertLess(rings(f"{s}_{k+1}"), -20, f"{s}_{k+1}")
    def test_jabs_rise(self):
        x = [dsp.wav(make.MADE/f"jab_{k}.wav") for k in (1, 2, 3, 4)]; up = [dsp.higher(a, b) for a, b in zip(x, x[1:])]
        for q in up: self.assertGreater(q, .8); self.assertLess(q, 3.5)


class Rights(unittest.TestCase):
    def test_every_file_names_its_sources_and_is_the_one_we_made(self):
        self.assertEqual(sorted(MADE), sorted(p.name for _, _, p in files()))
        for name, row in MADE.items():
            self.assertEqual(hashlib.sha256((make.MADE/name).read_bytes()).hexdigest(), row["sha256"], name)
            for s in row["recordings"]: self.assertIn(s, FROM["files"], name)
    def test_every_source_has_its_makers_own_words(self):
        self.assertTrue(FROM["maker"] and FROM["licence"] == "CC0 1.0" and len(FROM["commit"]) == 40)
        self.assertIn("under a Creative Commons 0 license", FROM["says_licence"]); self.assertIn("recorded", FROM["says_recorded"])
        used = {s for r in MADE.values() for s in r["recordings"]}; self.assertEqual(used, set(FROM["files"]))
        for f in FROM["files"].values(): self.assertEqual(len(f["sha256"]), 64); self.assertTrue(f["path"].endswith(".wav"))


class Timing(unittest.TestCase):
    def hits(self, move): return [r["at"] for r in MOVES[move] if r.get("hit") and "at" in r]
    def test_blows_are_on_the_ticks_of_the_rules(self):
        first, count, every = (number(rf"strikes: new StrikeDef\(.*?{w}: (\d+)") for w in ("firstTick", "count", "everyTicks"))
        self.assertEqual(self.hits("basic"), [stat("windupTicks")])
        self.assertEqual(self.hits("q"), [first+every*k for k in range(count)]+[number(r"finisher: new StrikeDef\(firstTick: (\d+)")])
        release = number(r"releaseTick: (\d+)"); self.assertEqual({r["at"] for r in MOVES["r"] if r["sound"] in ("r_kick", "r_dragon")}, {release})
    def test_and_on_the_ticks_of_the_clips(self):
        self.assertEqual(self.hits("basic"), clip("basic_r")["hits"]); self.assertEqual(self.hits("q"), clip("q")["hits"]); self.assertEqual(clip("r")["strike"], 12)
        cover = next(k["at"] for k in clip("w")["key"] if k["pose"] == "cover"); self.assertEqual(MOVES["w"][0]["at"], cover)
        knees = next(k["at"] for k in clip("death")["key"] if k["pose"] == "knees"); self.assertEqual(MOVES["death"][0]["at"], knees)
        self.assertAlmostEqual(SOUNDS["death"]["mark"], knees/30*1000, delta=1)
        falls = next(k["at"] for k in clip("death")["key"] if k["pose"] == "fallen")
        for k in (1, 2): self.assertLess(abs(dsp.onset(dsp.wav(make.MADE/f"death_{k}.wav"), falls/30*1000)-falls/30*1000), 8)
    def test_every_sound_is_used_and_exists(self):
        used = {r[k] for m in MOVES.values() for r in m for k in ("sound", "again", "also", "minion", "gate", "crit") if k in r}
        # The rest is no move of a hero. The game names those itself: a sound that nobody plays is a file too many.
        code = "".join(p.read_text() for p in make.GAME.glob("Runtime/**/*.cs") if p.name != "SoundTable.cs"); rest = {s for s in SOUNDS if s not in used and not re.search(rf"\bSound\.{make.pascal(s)}\b", code)}; self.assertEqual(rest - set(LATER), set())


class Game(unittest.TestCase):
    def test_the_game_has_this_very_table(self): self.assertEqual((make.GAME/"Runtime/Sound/SoundTable.cs").read_text(), make.code(), "run Tools/sound/make.py unity")
    def test_every_file_has_its_import_settings_and_a_name_of_its_own(self):
        self.assertEqual(sorted(p.name for p in make.MADE.glob("*.meta")), sorted(p.name+".meta" for _, _, p in files()))
        for _, _, p in files(): self.assertEqual(p.with_name(p.name+".meta").read_text(), make.meta(p.stem))
    def test_the_blows_of_kite_and_braum_are_on_the_ticks_of_the_rules_too(self):
        for name, rows in (("Kite", {"q": "releaseTick", "r": "releaseTick"}), ("Braum", {"q": "firstTick", "r": "riseTick"})):
            kit = (ROOT/f"Game/Packages/com.relay.core/Runtime/Sim/Heroes/{name}/{name}Kit.cs").read_text()
            self.assertIn(stat("windupTicks", name), [r["at"] for r in MOVES[f"{name.lower()}_basic"] if "at" in r])
            for move, word in rows.items():
                part = kit[kit.index(f"            {move}: new AbilityDef"):]; tick = int(re.search(rf"{word}: (\d+)", part).group(1)); self.assertIn(tick, [r["at"] for r in MOVES[f"{name.lower()}_{move}"] if "at" in r], (name, move))


class Mix(unittest.TestCase):
    def test_big_blows_are_louder_than_small_ones(self):
        h = {s: t["level"]+t["volume"] for s, t in SOUNDS.items()}
        for a, b in (("r_kick", "q_last"), ("q_last", "basic_hit"), ("basic_hit", "jab"), ("jab", "minion_hit"), ("minion_hit", "gold"), ("gold", "swing"), ("perfect", "guard_hit")): self.assertGreater(h[a], h[b], (a, b))
    def test_the_strongest_sign_is_for_what_can_kill(self):
        h = {s: t["level"]+t["volume"] for s, t in SOUNDS.items()}; self.assertEqual(max(h, key=h.get), "danger_deadly"); self.assertGreater(h["danger_aimed"], h["danger_gate"]); self.assertEqual({s for s, t in SOUNDS.items() if t["first"] == 0}, {"danger_deadly", "danger_aimed", "danger_gate", "low_health"})
        self.assertLess(h["horn_rams"], h["basic_hit"]); self.assertLess(h["horn_wave"], h["basic_hit"])
    def test_far_and_foreign_is_quieter(self):
        self.assertLess(TABLE["mix"]["other_hero"], -3); self.assertLess(TABLE["mix"]["minion"], TABLE["mix"]["other_hero"])
        self.assertEqual(mix.volume(0, True), 0); self.assertEqual(mix.volume(0, False), TABLE["mix"]["other_hero"]); self.assertAlmostEqual(mix.volume(TABLE["mix"]["half"], True), -6, delta=.01)
        steps = [mix.volume(d, True) for d in range(6, 27)]; self.assertEqual(steps, sorted(steps, reverse=True)); self.assertLess(mix.volume(26, True), -60)
        self.assertEqual([mix.dull(0), mix.dull(26)], TABLE["mix"]["dull"])

if __name__ == "__main__": unittest.main()

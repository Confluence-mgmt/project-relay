"""The game has its own copies of the clips and effects, made by Tools/unity/bake.py. These tests go red when a source has changed and the copy has not."""
import json, struct, sys, unittest
from pathlib import Path
TOOLS = Path(__file__).resolve().parents[2]; sys.path.insert(0, str(TOOLS/"unity"))
import bake
NOTE = json.loads(bake.NOTE.read_text())


class Fresh(unittest.TestCase):
    def test_the_timing_table_of_the_game_is_that_of_jinwoo_toml(self): self.assertEqual(bake.TABLE.read_text(), bake.table(), "run Tools/unity/bake.py effects")
    def test_the_game_plays_the_clips_that_were_checked(self):
        import anim
        from relay_anim.deliver import label
        old = json.loads((TOOLS/"animation/fbx/made-from.json").read_text()); made = {label(n).replace("jinwoo_", ""): old[label(n)]["clip"] for n in anim.ALL}; self.assertEqual(NOTE["clips"], made, "run Tools/unity/bake.py moves")
    def test_the_dragon_is_the_one_of_dragon_py(self): self.assertEqual(NOTE["beast"], bake.digest(TOOLS/"effects/dragon.py"), "run Tools/unity/bake.py dragon")
    def test_the_big_sheet_was_drawn_by_this_sheets_py(self): self.assertEqual(NOTE["sheets"], bake.digest(TOOLS/"effects/sheets.py"), "run Tools/unity/bake.py effects")
    def test_the_files_are_the_ones_that_were_made(self):
        for key, name in (("body", "body.bytes"), ("moves", "moves.bytes"), ("effects", "Effects.png"), ("dragon", "dragon.bytes")): self.assertEqual(NOTE[key], bake.digest(bake.OUT/name), name)
    def test_the_pictures_of_his_skin_are_the_ones_that_were_made(self):
        self.assertEqual({f: bake.digest(bake.OUT/f"{f}.png") for f in bake.SKIN}, NOTE["pictures"]); self.assertEqual(set(NOTE["source"]), set(bake.SOURCES))
    def test_the_body_in_the_game_has_the_joints_the_clips_were_solved_for(self):
        """A new body brings a new rigs/jinwoo.json. With the old body.bytes every move would be bent on wrong joints."""
        rig = json.loads((TOOLS/"animation/rigs/jinwoo.json").read_text())["bones"]; f = (bake.OUT/"body.bytes").read_bytes(); bones = struct.unpack_from("<i", f, 4)[0]; at = 12; self.assertEqual(bones, len(rig), "run Tools/unity/bake.py body")
        for b in rig:
            n = f[at]; name = f[at+1:at+1+n].decode(); parent, *place = struct.unpack_from("<h3f", f, at+1+n); at += n+15; self.assertEqual((name, None if parent < 0 else rig[parent]["name"]), (b["name"], b["parent"]), "run Tools/unity/bake.py body")
            for x, y in zip(place, bake.swap(b["head"])): self.assertAlmostEqual(x, y, delta=1e-4, msg=f"{name}: run Tools/unity/bake.py body")
    def test_no_picture_lies_on_another(self):
        at = bake.layout(list(bake.pictures())); taken = sorted((x-bake.PAD, y-bake.PAD, x+w+bake.PAD, y+h+bake.PAD) for x, y, w, h in at.values())
        for i, a in enumerate(taken):
            self.assertTrue(0 <= a[0] and 0 <= a[1] and a[2] <= bake.SIDE and a[3] <= bake.SIDE)
            for b in taken[i+1:]:
                if b[0] >= a[2]: break
                self.assertFalse(b[1] < a[3] and a[1] < b[3], (a, b))


if __name__ == "__main__": unittest.main()

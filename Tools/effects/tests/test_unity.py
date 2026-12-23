"""The game has its own copies of the clips and effects, made by Tools/unity/bake.py. These tests go red when a source has changed and the copy has not."""
import json, sys, unittest
from pathlib import Path
TOOLS = Path(__file__).resolve().parents[2]; sys.path.insert(0, str(TOOLS/"unity"))
import bake
NOTE = json.loads(bake.NOTE.read_text())


class Fresh(unittest.TestCase):
    def test_the_timing_table_of_the_game_is_that_of_jinwoo_toml(self): self.assertEqual(bake.TABLE.read_text(), bake.table(), "run Tools/unity/bake.py effects")
    def test_the_game_plays_the_clips_that_were_checked(self):
        made = {k.replace("jinwoo_", ""): x["clip"] for k, x in json.loads((TOOLS/"animation/fbx/made-from.json").read_text()).items()}; self.assertEqual(NOTE["clips"], made, "run Tools/unity/bake.py moves")
    def test_the_big_sheet_was_drawn_by_this_sheets_py(self): self.assertEqual(NOTE["sheets"], bake.digest(TOOLS/"effects/sheets.py"), "run Tools/unity/bake.py effects")
    def test_the_files_are_the_ones_that_were_made(self):
        for key, name in (("body", "body.bytes"), ("moves", "moves.bytes"), ("effects", "Effects.png")): self.assertEqual(NOTE[key], bake.digest(bake.OUT/name), name)
    def test_no_picture_lies_on_another(self):
        import sheets
        at = bake.layout([n for n in sheets.SHEETS if n != "bolt"]); taken = sorted((x-bake.PAD, y-bake.PAD, x+w+bake.PAD, y+h+bake.PAD) for x, y, w, h in at.values())
        for i, a in enumerate(taken):
            self.assertTrue(0 <= a[0] and 0 <= a[1] and a[2] <= bake.SIDE and a[3] <= bake.SIDE)
            for b in taken[i+1:]:
                if b[0] >= a[2]: break
                self.assertFalse(b[1] < a[3] and a[1] < b[3], (a, b))


if __name__ == "__main__": unittest.main()

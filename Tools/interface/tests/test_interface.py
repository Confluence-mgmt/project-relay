"""Every item of the game has a picture and a ground in the colour of its kind. No Blender, no numpy.   python3 -m unittest discover Tools/interface/tests"""
import re, unittest
from pathlib import Path
HERE = Path(__file__).resolve().parents[1]; TABLE = (HERE.parents[1]/"Game/Packages/com.relay.core/Runtime/Sim/Items/ItemTable.cs").read_text()
def items(kind): return {re.sub(r"(?<!^)(?=[A-Z])", "_", n).lower() for n in re.findall(r"\b"+kind+r"\((\w+), \"", TABLE)}
class Interface(unittest.TestCase):
    def test_every_item_has_a_model(self):
        want = items("Part") | items("Middle") | items("Boots") | items("Full"); made = set(re.findall(r"^def (\w+)\(", (HERE/"items.py").read_text(), re.M)); self.assertGreaterEqual(len(want), 35); self.assertEqual(want-made, set())
    def test_every_finished_item_has_a_colour(self):
        text = (HERE/"finish.py").read_text(); self.assertEqual({n for n in items("Boots") | items("Full") if f"{n}=" not in text}, set())
if __name__ == "__main__": unittest.main()

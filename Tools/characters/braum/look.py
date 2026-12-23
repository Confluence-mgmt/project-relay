"""Braum's own colours, laid over the factory's paints. Import it before the factory builds, bakes or shows him.
Blue cloth against Jinwoo's red, pale fur and steel on top, dark legs: that is what tells the two apart from the game camera."""
import numpy as np
from PIL import Image
from factory import paint

#        hollow (deep), shade, body colour, light                                        rough metal  edge  hollow  brush  wear
paint.PAINTS |= {
    "skin":    ((.200, .055, .036), (.36, .150, .092), (.56, .290, .185), (.78, .500, .350), .52, 0, .10, .26, .05, 0),
    "crimson": ((.0035, .006, .030), (.0085, .022, .100), (.022, .075, .300), (.130, .290, .660), .80, 0, .50, .60, .22, 0),       # his cloth is blue. The name is the factory's
    "gi":      ((.009, .006, .005), (.026, .018, .014), (.070, .048, .036), (.200, .150, .115), .90, 0, .55, .55, .24, 0),
    "leather": ((.014, .006, .004), (.046, .021, .012), (.125, .060, .034), (.330, .185, .110), .55, 0, .70, .55, .26, 0),
    "steel":   ((.016, .018, .026), (.066, .074, .094), (.215, .235, .275), (.720, .755, .800), .30, .50, 1.05, .60, .24, 1),
    "gold":    ((.050, .014, .005), (.190, .070, .018), (.520, .250, .058), (.950, .700, .300), .30, .50, .85, .60, .20, 1),
    "granite": ((.016, .015, .016), (.075, .073, .074), (.240, .232, .220), (.620, .600, .555), .88, 0, .95, .75, .40, 0),
    "fur":     ((.055, .044, .038), (.190, .160, .136), (.440, .395, .345), (.780, .730, .660), .92, 0, .30, .55, .30, 0),
    "hair":    ((.016, .0050, .0020), (.050, .0150, .0055), (.130, .0420, .0140), (.340, .140, .050), .62, 0, .30, .60, .20, 0),
    "ink":     ((.012, .005, .003),) * 3 + ((.03, .012, .006), .6, 0, 0, 0, 0, 0),
}
RUNE = (.10, .62, 1.)                                                                      # the light in his stone, as in the map's crystals
paint.BUDGET = {"skin": 3000, "hair": 500, "gi": 1500, "crimson": 2000, "metal": 11200, "other": 3000}      # triangles. More plate and less cloth than Jinwoo

_material, _sheet = paint.material, paint.hair_sheet
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*RUNE, 1)
    return m, c

def hair_sheet(path, size=1024, **_):
    """Two cards of copper beard on the left, two of pale fur on the right."""
    _sheet(path, size, seed=5, tint=(.62, .33, .175)); beard = np.array(Image.open(path)); _sheet(path, size, seed=8, tint=(.86, .81, .74)); fur = np.array(Image.open(path)); beard[:, size // 2:] = fur[:, size // 2:]; Image.fromarray(beard).save(path)

paint.material, paint.hair_sheet = material, hair_sheet

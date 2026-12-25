"""Vex's own colours, laid over the factory's paints. Acid green and bone over midnight teal, and cold steel. No gold, no red, no blue, no violet.
Import it before the factory builds, bakes or shows him."""
from PIL import Image
from factory import paint

#        hollow (deep), shade, body colour, light                                        rough metal  edge  hollow  brush  wear
paint.PAINTS |= {
    "skin":    ((.170, .062, .045), (.330, .160, .110), (.540, .330, .235), (.760, .560, .430), .50, 0, .08, .24, .03, 0),
    "gi":      ((.004, .010, .012), (.010, .026, .030), (.026, .062, .068), (.110, .200, .205), .78, 0, .60, .50, .16, 0),          # the suit, midnight teal
    "crimson": ((.040, .075, .003), (.150, .260, .006), (.450, .700, .018), (.820, .980, .150), .78, 0, .50, .62, .18, 0),          # acid green. The name is the factory's
    "bone":    ((.070, .068, .040), (.210, .215, .135), (.520, .540, .370), (.880, .900, .700), .55, 0, .80, .50, .16, 0),          # pale scales: hood, belly, arms
    "scale":   ((.008, .022, .024), (.022, .060, .062), (.060, .140, .138), (.220, .380, .350), .55, 0, .75, .50, .16, 0),          # lighter teal: shoulders and tassets
    "leather": ((.006, .008, .009), (.018, .022, .024), (.046, .056, .058), (.170, .195, .190), .52, 0, .70, .50, .22, 0),
    "wrap":    ((.050, .050, .036), (.140, .140, .100), (.300, .300, .220), (.560, .560, .430), .85, 0, .50, .60, .18, 0),
    "plate":   ((.030, .040, .046), (.080, .100, .112), (.230, .270, .290), (.720, .790, .810), .26, .45, 1.10, .30, .10, 0),
    "ink":     ((.004, .005, .005),) * 3 + ((.02, .022, .022), .6, 0, 0, 0, 0, 0),
}
GLOW = (.50, 1., .06)                                                                       # the light in his blades and eyes
paint.BUDGET = {"skin": 3300, "hair": 10, "gi": 6500, "crimson": 1200, "metal": 100, "other": 12500}      # triangles for what the factory reduces. Many pieces bring their own light version
paint.MORE = {"glove_l": 3.2, "glove_r": 3.2, "trousers": .8}

_material = paint.material
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*GLOW, 1)
    return m, c
def hair_sheet(path, size=1024, **_): Image.new("RGBA", (64, 64)).save(path)                 # he has no hair cards
paint.material, paint.hair_sheet = material, hair_sheet

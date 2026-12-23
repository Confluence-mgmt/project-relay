"""Braum's own colours, laid over the factory's paints. Import it before the factory builds, bakes or shows him.
Blue cloth against Jinwoo's red. Everything round the head is dark, so that helm, crest and beard burn. His metal is painted more than it
is mirrored: the light from above is in the colour (smithy.py), and the plates have names of their own, so the factory adds no soot to them."""
from factory import paint

#        hollow (deep), shade, body colour, light                                        rough metal  edge  hollow  brush  wear
paint.PAINTS |= {
    "skin":    ((.260, .075, .045), (.42, .175, .105), (.64, .340, .215), (.86, .570, .400), .55, 0, .10, .16, .04, 0),
    "crimson": ((.0035, .006, .030), (.0085, .022, .100), (.022, .080, .320), (.130, .310, .720), .80, 0, .50, .50, .10, 0),       # his cloth is blue. The name is the factory's
    "gi":      ((.009, .006, .005), (.026, .018, .014), (.060, .042, .032), (.170, .128, .098), .90, 0, .55, .55, .18, 0),
    "leather": ((.014, .006, .004), (.046, .021, .012), (.115, .054, .030), (.300, .165, .095), .55, 0, .70, .45, .18, 0),
    "plate":   ((.045, .051, .068), (.075, .086, .112), (.150, .167, .205), (.400, .430, .485), .46, .12, .95, .12, .045, 0),
    "bronze":  ((.110, .038, .009), (.220, .085, .018), (.440, .195, .038), (.780, .480, .150), .40, .20, .80, .14, .045, 0),
    "granite": ((.026, .027, .032), (.052, .054, .062), (.115, .117, .122), (.300, .300, .295), .90, 0, 1.05, .35, .12, 0),
    "fur":     ((.008, .0065, .006), (.026, .021, .018), (.072, .060, .050), (.250, .215, .180), .92, 0, .35, .25, .08, 0),
    "hair":    ((.150, .036, .007), (.260, .072, .013), (.470, .145, .024), (.860, .360, .072), .66, 0, .30, .16, .06, 0),
}
RUNE = (.10, .62, 1.)                                                                      # the light in his stone, as in the map's crystals
paint.BUDGET = {"skin": 2300, "hair": 900, "gi": 1500, "crimson": 1300, "other": 5200}      # triangles for what the factory reduces. Most pieces bring their own light version
paint.MORE = {"breast": 3., "shoe_l": .5, "shoe_r": .5, "axe_wrap": .5}

_material = paint.material
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*RUNE, 1)
    return m, c
paint.material = material

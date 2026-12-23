"""Braum's own colours, laid over the factory's paints. Import it before the factory builds, bakes or shows him.
Blue cloth against Jinwoo's red. Everything round the head is dark, so that helm, crest and beard burn. His metal is painted more than it
is mirrored: the light from above is in the colour (smithy.py), and the plates have names of their own, so the factory adds no soot to them."""
from factory import paint

#        hollow (deep), shade, body colour, light                                        rough metal  edge  hollow  brush  wear
paint.PAINTS |= {
    "skin":    ((.260, .075, .045), (.42, .175, .105), (.64, .340, .215), (.86, .570, .400), .55, 0, .10, .16, .04, 0),
    "crimson": ((.006, .016, .070), (.012, .038, .160), (.026, .100, .380), (.140, .340, .780), .80, 0, .50, .50, .10, 0),       # his cloth is blue. The name is the factory's
    "gi":      ((.009, .006, .005), (.026, .018, .014), (.060, .042, .032), (.170, .128, .098), .90, 0, .55, .55, .18, 0),
    "leather": ((.014, .006, .004), (.046, .021, .012), (.115, .054, .030), (.300, .165, .095), .55, 0, .70, .45, .18, 0),
    "plate":   ((.022, .027, .040), (.050, .060, .084), (.125, .145, .190), (.440, .485, .560), .34, .45, 1.10, .30, .10, 0),
    "enamel":  ((.015, .058, .240), (.018, .070, .290), (.024, .095, .370), (.100, .270, .700), .58, 0, .60, .30, .05, 0),
    "bronze":  ((.070, .024, .006), (.180, .066, .014), (.400, .175, .034), (.820, .520, .180), .32, .45, .95, .30, .08, 0),
    "granite": ((.018, .019, .022), (.045, .047, .053), (.105, .108, .112), (.270, .270, .265), .95, 0, .90, .45, .22, 0),
    "fur":     ((.008, .0065, .006), (.026, .021, .018), (.072, .060, .050), (.250, .215, .180), .92, 0, .35, .25, .08, 0),
    "hair":    ((.150, .036, .007), (.260, .072, .013), (.470, .145, .024), (.860, .360, .072), .66, 0, .30, .05, .06, 0),
}
RUNE = (.10, .62, 1.)                                                                      # the light in his stone, as in the map's crystals
paint.BUDGET = {"skin": 2300, "hair": 900, "gi": 1500, "crimson": 1300, "other": 6200}      # triangles for what the factory reduces. Most pieces bring their own light version
paint.MORE = {"breast": 5., "breast_blue": 3., "shoe_l": .5, "shoe_r": .5, "axe_wrap": .5}

_material = paint.material
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*RUNE, 1)
    return m, c
paint.material = material

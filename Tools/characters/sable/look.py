"""Sable's own colours, laid over the factory's paints. Import it before the factory builds, bakes or shows her.
Two cloths are almost white and take their colour from the tint, so that the mantle can run from pale lilac to deep violet in one piece."""
from PIL import Image
from factory import paint

#        hollow (deep), shade, body colour, light                                        rough metal  edge  hollow  brush  wear
paint.PAINTS |= {
    "skin":    ((.070, .018, .012), (.150, .050, .030), (.290, .118, .066), (.500, .255, .155), .44, 0, .08, .20, .03, 0),
    "gi":      ((.090, .075, .150), (.330, .300, .440), (.700, .680, .780), (1.00, .970, 1.00), .80, 0, .45, .45, .12, 0),          # pale cloth. Tint gives the colour
    "crimson": ((.100, .080, .200), (.360, .310, .520), (.720, .690, .820), (1.00, .980, 1.00), .72, 0, .45, .45, .12, 0),          # the mantle. The name is the factory's
    "leather": ((.006, .004, .014), (.018, .012, .036), (.046, .032, .084), (.170, .130, .270), .50, 0, .70, .50, .16, 0),          # ink
    "wrap":    ((.020, .008, .050), (.060, .024, .140), (.135, .055, .300), (.360, .200, .640), .74, 0, .55, .50, .14, 0),          # violet cloth
    "steel":   ((.060, .056, .090), (.190, .180, .250), (.480, .465, .560), (.930, .910, .960), .28, .45, .95, .45, .10, 0),          # silver trims
    "gold":    ((.060, .056, .090), (.190, .180, .250), (.480, .465, .560), (.930, .910, .960), .28, .45, .95, .45, .10, 0),
    "crystal": ((.110, .040, .260), (.260, .110, .560), (.560, .340, .900), (.980, .860, 1.00), .10, 0, .90, .10, .05, 0),
    "hair":    ((.110, .070, .230), (.340, .270, .560), (.760, .690, .930), (1.00, .980, 1.00), .46, 0, .55, .60, .08, 0),          # silver
    "ink":     ((.006, .003, .006),) * 3 + ((.02, .010, .016), .6, 0, 0, 0, 0, 0),
}
paint.BUDGET = {"skin": 4200, "hair": 260, "gi": 4600, "crimson": 600, "metal": 1800, "other": 7000}      # triangles for what the factory reduces. The rest brings its own light version
paint.MORE = {"glove_l": 2.6, "glove_r": 2.6, "gi_yoke": 2.5, "gi_plate": 2.}
GLOW = (1., .16, .86)                                                                      # magenta: the light in her prism

_material = paint.material
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*GLOW, 1)
    return m, c
def hair_sheet(path, size=1024, **_): Image.new("RGBA", (64, 64)).save(path)          # her hair is carved, there are no cards
paint.material, paint.hair_sheet = material, hair_sheet

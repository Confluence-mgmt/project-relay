"""Kite's own colours, laid over the factory's paints. Saffron and ivory over plum: neither Jinwoo's red on black nor Braum's blue on steel."""
from PIL import Image
from factory import paint

#        hollow (deep), shade, body colour, light                                        rough metal  edge  hollow  brush  wear
paint.PAINTS |= {
    "skin":    ((.170, .048, .028), (.33, .135, .080), (.52, .270, .165), (.74, .470, .320), .46, 0, .08, .22, .03, 0),
    "gi":      ((.085, .052, .040), (.250, .180, .130), (.560, .460, .350), (.860, .780, .640), .82, 0, .55, .42, .18, 0),          # ivory cloth and hide
    "crimson": ((.095, .014, .006), (.330, .080, .012), (.850, .310, .024), (1.00, .600, .130), .74, 0, .50, .60, .22, 0),          # saffron. The name is the factory's
    "leather": ((.010, .005, .008), (.030, .015, .022), (.074, .038, .050), (.230, .145, .160), .48, 0, .75, .55, .26, 0),          # plum leather
    "wrap":    ((.050, .022, .014), (.150, .072, .042), (.320, .175, .100), (.580, .390, .250), .70, 0, .55, .60, .20, 0),          # tan straps
    "steel":   ((.100, .058, .034), (.270, .180, .110), (.600, .480, .330), (.930, .860, .700), .34, 0, .95, .50, .22, 1),          # pale horn: the bow, the bracer
    "gold":    ((.055, .024, .010), (.190, .098, .032), (.470, .290, .105), (.880, .700, .360), .30, .50, .85, .50, .18, 1),
    "hair":    ((.028, .004, .003), (.150, .019, .006), (.480, .080, .016), (.960, .310, .070), .44, 0, .80, .70, .22, 0),          # vivid copper
    "ink":     ((.010, .005, .004),) * 3 + ((.03, .014, .010), .6, 0, 0, 0, 0, 0),
}
paint.BUDGET = {"skin": 3600, "hair": 260, "gi": 2700, "crimson": 2300, "metal": 3700, "other": 4600}      # triangles
paint.MORE = {"glove_l": 3., "glove_r": 2.4, "tail_cape": 2.6, "arrow": 1.5, "circlet": 3., "bow": 1.6, "knee_l": 1.5, "knee_r": 1.5}
GLOW = (.10, 1., .62)                                                                      # the light in her arrowhead and bow

_material = paint.material
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*GLOW, 1)
    return m, c
def hair_sheet(path, size=1024, **_): Image.new("RGBA", (64, 64)).save(path)          # her hair is carved, there are no cards
paint.material, paint.hair_sheet = material, hair_sheet

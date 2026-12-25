"""Mira's own colours, laid over the factory's paints. Pearl white first, jade second, bronze metal, dark legs and dark hair. Import it before the factory builds, bakes or shows her."""
from PIL import Image
from factory import paint

#        hollow (deep), shade, body colour, light                                        rough metal  edge  hollow  brush  wear
paint.PAINTS |= {
    "skin":    ((.060, .018, .012), (.130, .048, .028), (.250, .108, .062), (.470, .250, .150), .58, 0, .08, .22, .03, 0),
    "gi":      ((.110, .130, .155), (.300, .325, .325), (.620, .610, .555), (.880, .855, .790), .84, 0, .42, .46, .10, 0),          # pearl white cloth, cool in its hollows
    "crimson": ((.004, .040, .034), (.010, .120, .090), (.030, .340, .235), (.200, .700, .500), .72, 0, .50, .55, .14, 0),          # jade cloth. The name is the factory's
    "leather": ((.006, .008, .010), (.018, .024, .026), (.044, .056, .056), (.150, .175, .165), .56, 0, .70, .50, .22, 0),          # dark pine, for legs and arms
    "wood":    ((.012, .005, .004), (.045, .018, .011), (.120, .050, .028), (.310, .160, .090), .50, 0, .80, .50, .30, 0),
    "gold":    ((.060, .020, .008), (.220, .085, .022), (.500, .205, .042), (.900, .540, .190), .28, .50, .85, .55, .10, 1),          # bronze
    "hair":    ((.006, .003, .004), (.018, .009, .010), (.044, .022, .021), (.150, .080, .062), .50, 0, .70, .60, .10, 0),
    "ink":     ((.008, .005, .005),) * 3 + ((.025, .016, .014), .6, 0, 0, 0, 0, 0),
}
paint.BUDGET = {"skin": 5200, "hair": 900, "gi": 1500, "crimson": 600, "metal": 1200, "other": 2600}      # only for what brings no light version of its own
paint.MORE = {}
GLOW = (.45, 1., .74)                                                                      # the light in her bell and beads

_material = paint.material
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*GLOW, 1)
    if name == "gi":                                                                       # her arms hang beside white cloth while it is painted: their wide shadow would stay on the coat as a stain
        for n in m.node_tree.nodes:
            if n.type == "AMBIENT_OCCLUSION": n.inputs["Distance"].default_value = min(.07, n.inputs["Distance"].default_value*.55)
    return m, c
def hair_sheet(path, size=1024, **_): Image.new("RGBA", (64, 64)).save(path)          # her hair is carved, there are no cards
paint.material, paint.hair_sheet = material, hair_sheet

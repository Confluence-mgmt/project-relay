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
    "steel":   ((.050, .056, .072), (.080, .089, .112), (.165, .182, .220), (.470, .505, .560), .32, .55, 1.05, .15, .22, 1),
    "gold":    ((.060, .020, .007), (.170, .062, .016), (.390, .172, .038), (.780, .500, .185), .32, .55, .80, .40, .20, 1),
    "granite": ((.030, .029, .031), (.100, .098, .100), (.235, .228, .218), (.500, .480, .440), .88, 0, .95, .75, .40, 0),
    "fur":     ((.020, .016, .014), (.055, .045, .037), (.120, .102, .085), (.280, .250, .215), .92, 0, .30, .55, .30, 0),
    "hair":    ((.010, .0035, .0018), (.030, .0095, .0040), (.075, .0240, .0090), (.200, .078, .030), .62, 0, .30, .60, .20, 0),
    "ink":     ((.012, .005, .003),) * 3 + ((.03, .012, .006), .6, 0, 0, 0, 0, 0),
}
paint.MORE = {"helm": 4., "comb": 3., "helm_trim": 2., "nasal": 2., "bead": 5., "beardring": 5., "temple": 1.5, "shoe_l": .6, "shoe_r": .6, "shield_wood": .5, "dome_l": 1.5, "bull": 1.6}      # the eye goes to the head
RUNE = (.10, .62, 1.)                                                                      # the light in his stone, as in the map's crystals
paint.BUDGET = {"skin": 2700, "hair": 1000, "gi": 1200, "crimson": 1500, "metal": 10500, "other": 2800}      # triangles. More plate and less cloth than Jinwoo

_material, _sheet = paint.material, paint.hair_sheet
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*RUNE, 1)
    return m, c

def fur_sheet(size, seed):
    """Two cards of wolf's fur: many fine hairs in tufts, dark at the root and pale at the tip, so that every row shades the next."""
    g = np.random.default_rng(seed); w = size // 4; y = np.linspace(0, 1, size)[:, None]; x = np.linspace(-1, 1, w)[None]; out = np.zeros((size, 2 * w, 4))
    for v in range(2):
        rgb = np.full((size, w, 3), .3); a = np.zeros((size, w)); tufts = [(g.uniform(-.80, .80), g.uniform(.62, 1.), g.uniform(-.25, .25)) for _ in range(9)]
        for k in range(330):
            c, end, lean = tufts[int(g.integers(9))]; x0 = c + g.normal() * .15; end = end * g.uniform(.72, 1.) * (1 - .35 * abs(x0) ** 2); first = g.uniform(0, .16); mid = c + (x0 - c) * (1 - .55 * y ** 2) + lean * y ** 1.6 + .02 * np.sin(y * g.uniform(4, 9) + g.uniform(0, 6)); t = np.clip(y / end, 0, 1); half = g.uniform(.011, .021) * (1 - t ** 3)
            on = (np.abs(x - mid) < half) & (y < end) & (y > first); val = g.uniform(.65, 1.2) * (.16 + .95 * t ** 1.25); col = np.array([.50, .45, .395]) * (1 + g.normal() * .05); rgb[on] = (np.broadcast_to(val, on.shape)[..., None] * col)[on]; a[on] = 1
        out[:, v * w:(v + 1) * w, :3] = rgb; out[:, v * w:(v + 1) * w, 3] = a
    return (out.clip(0, 1) * 255).astype("uint8")

def hair_sheet(path, size=1024, **_):
    """Two cards of copper beard on the left, two of pale fur on the right."""
    _sheet(path, size, seed=5, tint=(.300, .160, .098)); q = np.array(Image.open(path)); q[:, size // 2:] = fur_sheet(size, 8); Image.fromarray(q).save(path)

paint.material, paint.hair_sheet
def material(name, *a, **k):
    m, c = _material(name, *a, **k)
    if name == "ember": next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0].default_value = (*RUNE, 1)
    return m, c

def hair_sheet(path, size=1024, **_):
    """Two cards of copper beard on the left, two of pale fur on the right."""
    _sheet(path, size, seed=5, tint=(.62, .33, .175)); beard = np.array(Image.open(path)); _sheet(path, size, seed=8, tint=(.86, .81, .74)); fur = np.array(Image.open(path)); beard[:, size // 2:] = fur[:, size // 2:]; Image.fromarray(beard).save(path)

paint.material, paint.hair_sheet = material, hair_sheet

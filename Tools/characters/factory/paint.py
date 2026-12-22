"""The painted look, one recipe for every hero. Colour comes from form: dark warm or cold hollows, bright edges, light from above,
brighter head than feet, broad brush marks. Sources: Dota 2 Workshop guide (value gradient), 80.lv Bard (hue shift in hollows)."""
import bpy

#        hollow (deep), shade, body colour, light                                        rough metal  edge  hollow  brush  wear
PAINTS = {
    "skin":    ((.230, .065, .042), (.43, .175, .108), (.66, .350, .225), (.87, .590, .420), .48, 0, .08, .24, .03, 0),
    "gi":      ((.0050, .0052, .011), (.011, .014, .027), (.036, .044, .074), (.155, .190, .270), .80, 0, .62, .55, .22, 0),
    "crimson": ((.040, .0015, .010), (.170, .006, .014), (.55, .022, .024), (.95, .170, .075), .72, 0, .50, .60, .20, 0),
    "wrap":    ((.075, .036, .026), (.235, .150, .096), (.50, .385, .260), (.80, .700, .520), .88, 0, .45, .60, .18, 0),
    "leather": ((.010, .005, .005), (.034, .018, .014), (.085, .046, .032), (.250, .150, .095), .60, 0, .60, .55, .22, 0),
    "steel":   ((.010, .013, .026), (.045, .056, .085), (.150, .178, .235), (.620, .690, .800), .38, .22, 1.0, .55, .26, 1),
    "gold":    ((.070, .016, .006), (.260, .085, .016), (.660, .310, .048), (1.00, .780, .330), .34, .25, .80, .60, .18, 1),
    "hair":    ((.0040, .0040, .0075), (.0060, .0068, .013), (.0095, .0105, .019), (.030, .037, .062), .60, 0, .25, .60, .04, 0),
    "ink":     ((.004,) * 3, (.006,) * 3, (.008,) * 3, (.02,) * 3, .6, 0, 0, 0, 0, 0),
}

def _n(nt, kind, **v):
    n = nt.nodes.new("ShaderNode" + kind)
    for k, x in v.items():
        if hasattr(n, k): setattr(n, k, x)
    return n

def material(name, zrange=(0, 1.9), bake=False):
    """bake=True gives a material that shows only the painted colour, for writing it into the texture."""
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); L = nt.links.new
    out = _n(nt, "OutputMaterial"); tint = _n(nt, "Attribute", attribute_name="tint")
    if name in ("ember", "eye"):
        if name == "ember": e = _n(nt, "Emission"); e.inputs[0].default_value = (1, .045, .008, 1); e.inputs[1].default_value = 1 if bake else 1.5; L(e.outputs[0], out.inputs[0]); return m, None
        b = _n(nt, "Emission" if bake else "BsdfPrincipled"); L(tint.outputs["Color"], b.inputs[0]); L(b.outputs[0], out.inputs[0])
        if not bake: b.inputs["Roughness"].default_value = .12
        return m, tint.outputs["Color"]
    deep, shade, mid, light, rough, metal, edge, hollow, brush, wear = PAINTS[name]
    def math_(op, a, b=0., clamp=False):
        n = _n(nt, "Math", operation=op, use_clamp=clamp)
        for i, x in enumerate((a, b)):
            if isinstance(x, (int, float)): n.inputs[i].default_value = x
            else: L(x, n.inputs[i])
        return n.outputs[0]
    def remap(x, a, b, c, d): n = _n(nt, "MapRange"); L(x, n.inputs[0]); [setattr(n.inputs[i + 1], "default_value", v) for i, v in enumerate((a, b, c, d))]; return n.outputs[0]
    rest = _n(nt, "Attribute", attribute_name="rest"); sep = _n(nt, "SeparateXYZ"); L(rest.outputs["Vector"], sep.inputs[0]); geo = _n(nt, "NewGeometry"); rn = _n(nt, "Attribute", attribute_name="restn"); sn = _n(nt, "SeparateXYZ"); L(rn.outputs["Vector"], sn.inputs[0])
    ao = _n(nt, "AmbientOcclusion", samples=6); ao.inputs["Distance"].default_value = .055; big = _n(nt, "AmbientOcclusion", samples=4); big.inputs["Distance"].default_value = .28
    curv = _n(nt, "Attribute", attribute_name="curv")
    def brushy(scale, stretch, seed):
        mp = _n(nt, "Mapping"); mp.inputs["Scale"].default_value = stretch; mp.inputs["Location"].default_value = (seed, seed, 0); L(rest.outputs["Vector"], mp.inputs[0]); n = _n(nt, "TexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = 2; n.inputs["Distortion"].default_value = .8; L(mp.outputs[0], n.inputs["Vector"]); return math_("SUBTRACT", n.outputs["Fac"], .5)
    f = math_("ADD", .47, remap(ao.outputs["AO"], .35, 1, -hollow, .06)); f = math_("ADD", f, remap(big.outputs["AO"], .25, 1, -.16, .06)); f = math_("ADD", f, math_("MULTIPLY", curv.outputs["Fac"], edge)); f = math_("ADD", f, remap(sep.outputs[2], *zrange, -.24, .13)); f = math_("ADD", f, math_("MULTIPLY", sn.outputs[2], .13))
    f = math_("ADD", f, math_("MULTIPLY", brushy(7, (1, 1, .5), 3), brush * 1.3)); f = math_("ADD", f, math_("MULTIPLY", brushy(34, (1, 1, .35), 9), brush * .7))
    if wear: chip = _n(nt, "TexVoronoi"); chip.inputs["Scale"].default_value = 60; L(rest.outputs["Vector"], chip.inputs["Vector"]); f = math_("ADD", f, math_("MULTIPLY", math_("LESS_THAN", chip.outputs["Distance"], .20), math_("MULTIPLY", math_("ADD", curv.outputs["Fac"], .08, True), -.55)))
    r = _n(nt, "ValToRGB"); e = r.color_ramp.elements; e[0].position, e[0].color = .04, (*deep, 1); e[1].position, e[1].color = .98, (*light, 1)
    for p, col in ((.30, shade), (.58, mid)): k = e.new(p); k.color = (*col, 1)
    L(f, r.inputs[0]); mul = _n(nt, "Mix", data_type="RGBA", blend_type="MULTIPLY"); mul.inputs["Factor"].default_value = 1; L(r.outputs[0], mul.inputs["A"]); L(tint.outputs["Color"], mul.inputs["B"]); col = mul.outputs["Result"]
    hue = _n(nt, "HueSaturation"); L(col, hue.inputs["Color"]); L(math_("ADD", .5, math_("MULTIPLY", brushy(4, (1, 1, 1), 21), .07)), hue.inputs["Hue"]); col = hue.outputs[0]
    if bake: e = _n(nt, "Emission"); L(col, e.inputs[0]); L(e.outputs[0], out.inputs[0]); return m, col
    b = _n(nt, "BsdfPrincipled"); L(col, b.inputs["Base Color"]); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if name == "skin":    ((.230, .065, .042), (.43, .175, .108), (.66, .350, .225), (.87, .590, .420), .48, 0, .08, .24, .03, 0),
    L(b.outputs[0], out.inputs[0]); return m, col

def hair_sheet(path, size=1024, seed=5, tint=(.088, .094, .135)):
    """Four hair cards side by side, root at the top: many thin strands of different length, dark at the root, one soft shine. Saves RGBA."""
    import numpy as np
    from PIL import Image
    g = np.random.default_rng(seed); w = size // 4; y = np.linspace(0, 1, size)[:, None]; x = np.linspace(-1, 1, w)[None]; sheet = np.zeros((size, size, 4))
    for v in range(4):
        rgb = np.full((size, w), .5); a = np.zeros((size, w)); band = .30 + .06 * v
        for k in range(88):
            x0 = g.uniform(-.92, .92); end = 1 - .34 * g.uniform() ** 1.4 - .30 * abs(x0) ** 2; pull = g.uniform(.15, .75); mid = x0 * (1 - pull * y ** 1.5) + .06 * np.sin(y * g.uniform(3, 8) + g.uniform(0, 6)) * y; t = np.clip(y / end, 0, 1); half = g.uniform(.030, .062) * (1 - t ** 3) * np.clip(y / .03 + .3, 0, 1); d = np.abs(x - mid); on = (d < half) & (y < end)
            val = g.uniform(.55, 1.25) * (.60 + .45 * np.clip(y / .3, 0, 1) + .55 * np.exp(-((y - band) / .10) ** 2)) * (1.12 - .45 * (d / half.clip(1e-4)).clip(0, 1) ** 2); val = np.broadcast_to(val, on.shape); rgb[on] = val[on]; a[on] = 1
        sheet[:, v * w:(v + 1) * w, :3] = rgb[..., None] * np.array(tint); sheet[:, v * w:(v + 1) * w, 3] = a
    Image.fromarray((sheet.clip(0, 1) * 255).astype("uint8")).save(path)

"""python gamemesh.py hero.pkl outdir [texture size]      From sculpt to game file: fewer triangles, one texture set, skeleton, FBX.
1. writes the painted colour onto the sculpt's points while everything sits together, so hollows between pieces stay dark
2. drops what nobody can see, reduces every piece to its share of the budget
3. unwraps, moves the pieces apart (so that no ray hits a neighbour) and bakes colour, normal, and metal/roughness
4. joins, adds bones and weights, saves game.pkl for show.py, the FBX and numbers.json for the gates"""
import json, os, pickle, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import importlib
import bpy, bmesh, numpy as np
from mathutils import Vector
from PIL import Image
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree
from factory import blender, paint, scene
from factory.shapes import join, noise, normals

BUDGET = {"skin": 4900, "hair": 350, "gi": 3600, "crimson": 2300, "metal": 4600, "other": 1200} | getattr(paint, "BUDGET", {})                       # plus the hair cards. Limit 25,000
def kind(name, p):
    if p in ("steel", "gold", "ember") and not name.startswith(("gi_", "tail", "skirt")): return "metal"
    return p if p in ("skin", "hair", "gi", "crimson") else "crimson" if name.startswith("tail") else "gi" if name.startswith(("gi_", "skirt")) else "other"

def head_island(o, z, f):
    """Gives the face more texture: grows the unwrap islands that lie above z."""
    m = o.data; u = m.uv_layers[0].data; root = list(range(len(m.polygons))); key = {}
    def find(a):
        while root[a] != a: root[a] = root[root[a]]; a = root[a]
        return a
    for p in m.polygons:
        for l in p.loop_indices:
            k = (m.loops[l].vertex_index, round(u[l].uv[0], 5), round(u[l].uv[1], 5)); key.setdefault(k, p.index); root[find(p.index)] = find(key[k])
    zs = {}; [zs.setdefault(find(p.index), []).append(p.center.z) for p in m.polygons]
    for p in m.polygons:
        if np.mean(zs[find(p.index)]) > z:
            for l in p.loop_indices: u[l].uv *= f

def texels(P, F, uv, size):
    """The place in space of every texel: (row, column, place, triangle)."""
    out = []; t = uv.reshape(-1, 3, 2) * size - .5; V = P[np.array(F)]
    for i in range(len(F)):
        a, b, c = t[i]; lo = np.floor(t[i].min(0)).astype(int).clip(0); hi = np.ceil(t[i].max(0)).astype(int).clip(0, size - 1); d = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(d) < 1e-9: continue
        X, Y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1)); X, Y = X.ravel(), Y.ravel(); w1 = ((X - a[0]) * (c[1] - a[1]) - (Y - a[1]) * (c[0] - a[0])) / d; w2 = ((b[0] - a[0]) * (Y - a[1]) - (b[1] - a[1]) * (X - a[0])) / d; pad = 1.5 / max(abs(d) ** .5, 1.); k = (w1 > -pad) & (w2 > -pad) & (w1 + w2 < 1 + pad)
        out.append(np.column_stack([size - 1 - Y[k], X[k], V[i][0] + w1[k, None] * (V[i][1] - V[i][0]) + w2[k, None] * (V[i][2] - V[i][0]), np.full(k.sum(), i)]))
    out = np.concatenate(out); return out[:, :2].astype(int), out[:, 2:5], out[:, 5].astype(int)

given = blender.args(); src, out = given[:2]; SIZE = int((given[2:] or [2048])[0]); os.makedirs(out, exist_ok=True); t0 = time.time(); say = lambda *a: print("STEP", *a, round(time.time() - t0), "s", flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sk, parts = pickle.load(open(src, "rb")); cards = [p for p in parts if p[0] == "lock"]; parts = [p for p in parts if p[0] != "lock"]; s = blender.cycles()
M = {p: paint.material(p, bake=True)[0] for p in {q[1] for q in parts}}; high = []
COLOURS = f"{out}/points-{int(os.path.getmtime(src))}.npy"
for name, p, X, F, T, _ in parts:
    o = scene.mesh(name, X[:, :3], F, M[p], tint=T); o.data.attributes.new("painted", "FLOAT_COLOR", "POINT"); o.data.attributes.active_color = o.data.attributes["painted"]; high.append(o)

# 1 ---- colour onto points
def pick(objs, active):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = active
def read(o, n="painted"): c = np.empty(len(o.data.vertices) * 4, "f4"); o.data.attributes[n].data.foreach_get("color", c); return c.reshape(-1, 4)
if not os.path.exists(COLOURS):
    one = []; k = 0                                                                      # as one object: 200 objects take 200 scene builds
    for o in high: q = o.copy(); q.data = o.data.copy(); s.collection.objects.link(q); n = len(q.data.vertices); q.data.attributes.new("nr", "INT", "POINT").data.foreach_set("value", np.arange(k, k + n, dtype="i4")); k += n; one.append(q); o.hide_render = True
    pick(one, one[0]); bpy.ops.object.join(); q = one[0]; q.data.attributes.active_color = q.data.attributes["painted"]; s.cycles.samples = 8; s.cycles.use_denoising = False; s.render.bake.target = "VERTEX_COLORS"; bpy.ops.object.bake(type="EMIT", target="VERTEX_COLORS")
    nr = np.empty(k, "i4"); q.data.attributes["nr"].data.foreach_get("value", nr); c = np.empty((k, 4), "f4"); c[nr] = read(q); np.save(COLOURS, c); bpy.data.objects.remove(q); say("colour on points")
    for o in high: o.hide_render = False
C = np.load(COLOURS); k = 0
for o in high: n = len(o.data.vertices); o.data.attributes["painted"].data.foreach_set("color", C[k:k + n].ravel()); k += n

# 2 ---- reduce
def image(n, non_colour=False): i = bpy.data.images.new(n, SIZE, SIZE, float_buffer=False); i.colorspace_settings.name = "Non-Color" if non_colour else "sRGB"; return i
def emit(attr):
    m = bpy.data.materials.new(attr); m.use_nodes = True; n = m.node_tree; n.nodes.clear(); a = n.nodes.new("ShaderNodeAttribute"); a.attribute_name = attr; e = n.nodes.new("ShaderNodeEmission"); n.links.new(a.outputs["Color"], e.inputs[0]); n.links.new(e.outputs[0], n.nodes.new("ShaderNodeOutputMaterial").inputs[0]); return m
area = [sum(f.area for f in o.data.polygons) * getattr(paint, "MORE", {}).get(o.name.split(".")[0], 1) for o in high]; kinds = [kind(p[0], p[1]) for p in parts]; share = {}
for k in BUDGET: a = [(x ** .62) if q == k else 0 for x, q in zip(area, kinds)]; share[k] = sum(a)
low = []
cover = [BVHTree.FromPolygons([Vector(v) for v in Y[:, :3]], G) for n2, p2, Y, G, *_ in parts if n2 in ("gi", "trousers") or n2.startswith("sash_")]
for (name, p, X, F, T, clean), o, a, k in zip(parts, high, area, kinds):
    if clean:
        P, G, U = clean; me = bpy.data.meshes.new("low_" + name); me.from_pydata(np.asarray(P).tolist(), [], [list(f) for f in G]); me.uv_layers.new(name="uv").data.foreach_set("uv", np.concatenate(U).astype("f4").ravel()); q = bpy.data.objects.new("low_" + name, me); me.shade_smooth()
    else: q = o.copy(); q.data = o.data.copy(); q.name = "low_" + name
    s.collection.objects.link(q); want = max(8, BUDGET[k] * a ** .62 / share[k]); b = bmesh.new(); b.from_mesh(q.data)
    if name == "skin":                                                                  # skin under cloth: gone, with two rows of overlap
        arms = [sk.head["upperarm_l"][0] - .03, sk.head["neck_01"][2] - .02]; b.normal_update()
        dead = {v for v in b.verts if not v.link_faces or (abs(v.co.x) < arms[0] and v.co.z < arms[1] and any(t.ray_cast(v.co + v.normal * .001, v.normal, .06)[0] is not None for t in cover))}; live = {v for v in b.verts if v not in dead}
        for _ in range(2): live |= {e.other_vert(v) for v in list(live) for e in v.link_edges}
        bmesh.ops.delete(b, geom=[v for v in b.verts if v not in live], context="VERTS"); want = BUDGET[k]
    if clean and name != "skin" and len(clean[1]) < 500: want = 1e9                       # already as light as it should be
    bmesh.ops.triangulate(b, faces=b.faces); n = len(b.faces); b.to_mesh(q.data); b.free(); d = q.modifiers.new("d", "DECIMATE"); d.ratio = min(1, want / n); d.use_collapse_triangulate = True
    pick([q], q); bpy.ops.object.modifier_apply(modifier="d"); low.append(q)
    for _ in range(4):                                                                   # open borders stop the first pass early: weld and go on
        n = len(q.data.polygons)
        if n <= want * 1.15: break
        b = bmesh.new(); b.from_mesh(q.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=.0006 * (_ + 1)); bmesh.ops.triangulate(b, faces=b.faces); n = len(b.faces)
        if n < want * .5: b.free(); break
        b.to_mesh(q.data); b.free(); d = q.modifiers.new("d", "DECIMATE"); d.ratio = min(1, want / n); pick([q], q); bpy.ops.object.modifier_apply(modifier="d")
tris = sum(len(q.data.polygons) for q in low); [print("KIND", k, sum(len(q.data.polygons) for q, z in zip(low, kinds) if z == k), "of", BUDGET[k]) for k in BUDGET]; say("reduced to", tris)

# 3 ---- unwrap and bake
if "COUNT" in os.environ: sys.exit()
raw = [q for q in low if not q.data.uv_layers]; [q.data.uv_layers.new(name="uv") for q in raw]
pick(raw, raw[0]); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=1.5, island_margin=.001, area_weight=.8); bpy.ops.object.mode_set(mode="OBJECT")
pick(low, low[0]); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale()
bpy.ops.object.mode_set(mode="OBJECT")
for q, (name, *_), k in zip(low, parts, kinds):                                                                        # more texture where the eye goes
    f = 1.9 if name.startswith(("eye", "brow")) else 1.5 if k == "skin" else 1.15 if k == "metal" else .8 if name in ("trousers", "scalp") else 1.; u = q.data.uv_layers[0].data
    for x in u: x.uv *= f
    if name == "skin": head_island(q, sk.head["Head"][2], 1.9)
pick(low, low[0]); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(margin=.0025, rotate=True, scale=True); bpy.ops.object.mode_set(mode="OBJECT"); say("unwrapped")
img = {"colour": image("colour"), "normal": image("normal", True), "mask": image("mask", True)}; LM = bpy.data.materials.new("low"); LM.use_nodes = True; tex = LM.node_tree.nodes.new("ShaderNodeTexImage"); LM.node_tree.nodes.active = tex
E1, E2 = emit("painted"), emit("mask"); n = len(parts); step_ = 3.
for i, (o, q, (name, p, *_)) in enumerate(zip(high, low, parts)):
    at = Vector(((i % 15) * step_, (i // 15) * step_, 0)); o.location = q.location = at; q.data.materials.clear(); q.data.materials.append(LM); o.data.materials.clear(); o.data.materials.append(E1)
    r, m = (paint.PAINTS[p][4:6] if p in paint.PAINTS else (.12, 0) if p == "eye" else (.5, 0)); c = np.tile([m, r, 1. if p == "ember" else 0, 1], (len(o.data.vertices), 1)).astype("f4"); o.data.attributes.new("mask", "FLOAT_COLOR", "POINT").data.foreach_set("color", c.ravel())
B = s.render.bake; B.use_selected_to_active = True; B.cage_extrusion = .018; B.max_ray_distance = .045; B.margin = 6; pick(high, high[0]); [o.data.materials.append(E1) for o in high if not o.data.materials]; bpy.ops.object.join(); high = [high[0]]; B.target = "IMAGE_TEXTURES"; pick(low, low[0]); bpy.ops.object.join(); L = low[0]
for what, kind_, smp in (("colour", "EMIT", 4), ("mask", "EMIT", 1), ("normal", "NORMAL", 4)):
    if what == "mask": [o.data.materials.clear() or o.data.materials.append(E2) for o in high]
    tex.image = img[what]; s.cycles.samples = smp; B.use_clear = True; pick(high + [L], L); bpy.ops.object.bake(type=kind_, use_selected_to_active=True, cage_extrusion=.018, max_ray_distance=.045, margin=6, target="IMAGE_TEXTURES", use_clear=True); img[what].filepath_raw = f"{out}/{what}.png"; img[what].file_format = "PNG"; img[what].save(); say("baked", what)

# 4 ---- back together, weights from the sculpt
m = L.data; V = np.empty(len(m.vertices) * 3, "f4"); m.vertices.foreach_get("co", V); V = V.reshape(-1, 3); cell = np.round(V[:, :2] / step_ + [.0, .0]); idx = (cell[:, 0] + cell[:, 1] * 15).astype(int); P = V - np.column_stack([cell * step_, np.zeros(len(V))]); W = np.zeros((len(V), len(sk.names)))
for i, (name, p, X, F, *_) in enumerate(parts):
    k = np.nonzero(idx == i)[0]
    if not len(k): continue
    t = KDTree(len(X)); [t.insert(Vector(v), j) for j, v in enumerate(X[:, :3])]; t.balance()
    for j in k: near = t.find_n(Vector(P[j]), 3); w = np.array([1 / (d + 1e-5) for _, _, d in near]); W[j] = (w[:, None] * X[[a for _, a, _ in near], 3:]).sum(0) / w.sum()
top = np.argsort(-W, 1)[:, :4]; Z = np.zeros_like(W); np.put_along_axis(Z, top, np.take_along_axis(W, top, 1), 1); bare = int((Z.sum(1) < 1e-6).sum()); W = Z / Z.sum(1, keepdims=True).clip(1e-9)                    # four bones a point, as phones and PCs like it
F = [list(f.vertices) for f in m.polygons]; assert all(len(f) == 3 for f in F); uv = np.empty(len(m.loops) * 2, "f4"); m.uv_layers[0].data.foreach_get("uv", uv); paint.hair_sheet(f"{out}/hair.png"); HX, HF = join([(q[2], q[3]) for q in cards]) if cards else (np.zeros((0, W.shape[1] + 3)), []); HV = [u for q in cards for u in q[5][2]]; mid = sk.head["Head"] + [0, -.01, .09]
for i, f in enumerate(HF):                                                              # every card looks outwards
    a_, b_, c_ = HX[f[0], :3], HX[f[1], :3], HX[f[3], :3]
    if np.cross(b_ - a_, c_ - a_) @ (a_ - mid) < 0: HF[i] = f[::-1]; HV[i] = HV[i][::-1]
HU = np.concatenate(HV).ravel() if cards else np.zeros(0); HN = normals(HX, HF) if cards else np.zeros((0, 3)); ball = (HX[:, :3] - mid) / np.linalg.norm(HX[:, :3] - mid, axis=1, keepdims=True); HN *= np.sign((HN * ball).sum(1, keepdims=True)); HN = .35 * HN + .65 * ball; HN /= np.linalg.norm(HN, axis=1, keepdims=True)          # shaded like one round mass, as games do
pickle.dump((sk, np.column_stack([P, W]), F, uv, (HX, HF, HU, HN)), open(f"{out}/game.pkl", "wb"))

for o in high: bpy.data.objects.remove(o)
L.location = (0, 0, 0); m.vertices.foreach_set("co", P.astype("f4").ravel()); L.name = "hero"; a = bpy.data.armatures.new("rig"); A = bpy.data.objects.new("rig", a); s.collection.objects.link(A); pick([A], A); bpy.ops.object.mode_set(mode="EDIT"); kids = {}
for b in sk.names: kids.setdefault(sk.parent[b], []).append(b)
for b in sk.names:
    e = a.edit_bones.new(b); e.head = Vector(sk.head[b]); k = [c for c in kids.get(b, []) if not c.startswith("sash")]; tip = sk.head[k[0]] if len(k) == 1 else sk.head["spine_01"] if b == "pelvis" else sk.head["neck_01"] if b == "spine_03" else None
    if tip is None: d = sk.head[b] - sk.head[sk.parent[b]]; tip = sk.head[b] + d / np.linalg.norm(d) * (.18 if b == "Head" else .10)
    e.tail = Vector(tip)
    if sk.parent[b]: e.parent = a.edit_bones[sk.parent[b]]
extra = [("root", None, np.zeros(3)), ("chest", "spine_03", sk.head["spine_03"] + [0, -.12, .10]), ("fx_origin", "spine_03", sk.head["spine_03"] + [0, -.45, .10])] + [(f"middle_01_{q}", f"hand_{q}", at_) for q, at_ in getattr(sk, "fist", {}).items()]      # no skin hangs on these
for n_, b, at_ in extra: e = a.edit_bones.new(n_); e.head = Vector(at_); e.tail = e.head + Vector((0, -.05, 0)); e.parent = a.edit_bones[b] if b else None
a.edit_bones["pelvis"].parent = a.edit_bones["root"]
bpy.ops.object.mode_set(mode="OBJECT")
for b, i in sk.col.items():
    g = L.vertex_groups.new(name=b)
    for j in np.nonzero(W[:, i] > .001)[0]: g.add([int(j)], float(W[j, i]), "REPLACE")
hm = bpy.data.meshes.new("hair"); hm.from_pydata(HX[:, :3].tolist(), [], HF); hm.uv_layers.new(name="uv").data.foreach_set("uv", HU.astype("f4")); hm.shade_smooth(); hm.normals_split_custom_set_from_vertices(HN.tolist()); hm.materials.append(bpy.data.materials.new("hair")); K = bpy.data.objects.new("hair", hm); s.collection.objects.link(K); K.vertex_groups.new(name="Head").add(list(range(len(HX))), 1, "REPLACE")
shipped = [L, K] if cards else [L]
for q in shipped: q.parent = A; q.modifiers.new("rig", "ARMATURE").object = A
pick(shipped + [A], A); bpy.ops.export_scene.fbx(filepath=f"{out}/hero.fbx", use_selection=True, add_leaf_bones=False, bake_anim=False, apply_scale_options="FBX_SCALE_UNITS", object_types={"ARMATURE", "MESH"})
for n_ in ("colour", "normal"):                                                         # a ray that met nothing leaves a black dot: fill it from its neighbours
    q = np.array(Image.open(f"{out}/{n_}.png").convert("RGB"), float); hit = np.array(Image.open(f"{out}/mask.png").convert("RGB"))[..., 1] > 2
    for _ in range(24):
        near = np.zeros_like(q); cnt = np.zeros(hit.shape)
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): h_ = np.roll(hit, d, ax); near += np.roll(q, d, ax) * h_[..., None]; cnt += h_
        new = ~hit & (cnt > 0); q[new] = near[new] / cnt[new][:, None]; hit |= new
    Image.fromarray(q.round().astype("uint8")).save(f"{out}/{n_}.png")
# finishing on the texture itself: grain of cloth, leather and metal, worn metal, then the hero's own face paint
rc, at, tri = texels(P, F, uv, SIZE); who = idx[np.array([f[0] for f in F])][tri]; kindof = np.array([p[1] for p in parts] + ["none"])[who]; q = np.array(Image.open(f"{out}/colour.png").convert("RGB"), float) / 255; mk = np.array(Image.open(f"{out}/mask.png").convert("RGB"), float) / 255; nm = np.array(Image.open(f"{out}/normal.png").convert("RGB"), float) / 255
R_, C_ = rc.T; col = np.where(q[R_, C_] < .04045, q[R_, C_] / 12.92, ((q[R_, C_] + .055) / 1.055) ** 2.4); rough = mk[R_, C_, 1]; hgt = np.zeros((SIZE, SIZE)); hh = np.zeros(len(at)); w3 = 2 * np.pi; blot = noise(at * 7, 41, 3); fine = noise(at * 45, 42, 3)
for ks, fn in ((("gi", "crimson", "wrap"), "cloth"), (("leather",), "leather"), (("steel", "gold"), "metal")):
    k = np.isin(kindof, ks); a = at[k]
    if not k.any(): continue
    if fn == "cloth": weave = np.sin(w3 * (a[:, 2] + .35 * a[:, 0]) / .0052) * np.sin(w3 * (a[:, 0] + a[:, 1]) / .0052); col[k] *= (1 + .10 * weave + .16 * blot[k] + .06 * fine[k])[:, None]; rough[k] += .04 * blot[k]; hh[k] = .55 * weave + .5 * fine[k]
    if fn == "leather": pore = noise(a * 95, 43, 2); worn = np.clip(blot[k] * 1.6 - .35, 0, 1); col[k] *= (1 + .16 * pore + .18 * worn + .10 * fine[k])[:, None]; rough[k] += .10 * blot[k] + .28 * worn; hh[k] = 1.1 * pore
    if fn == "metal":
        lum = col[k] @ [.21, .72, .07]; edge = np.clip((lum - np.quantile(lum, .82)) / (np.quantile(lum, .985) - np.quantile(lum, .82)), 0, 1); line = np.clip(1 - np.abs(np.sin(w3 * (a @ [31., 17., 9.]) + 5 * blot[k])) * 9, 0, 1) * (fine[k] > .35); soot = np.clip(-blot[k] * 1.5 - .15, 0, 1)
        col[k] = col[k] * (1 + .10 * fine[k] - .50 * soot + .35 * line)[:, None] + edge[:, None] * np.array([.22, .21, .19]); rough[k] += .30 * soot + .14 * blot[k] - .10 * edge + .10 * line; hh[k] = -1.6 * line + .8 * noise(a * 22, 44, 2)
hero_ = importlib.import_module("heroes." + os.path.basename(src).split(".")[0].split("-")[0]) if "-" in os.path.basename(src) else None
if hero_ and hasattr(hero_, "paint_skin"): k = kindof == "skin"; col[k] = hero_.paint_skin(at[k], col[k], sk)
hgt[R_, C_] = hh; gx = np.gradient(hgt, axis=1); gy = np.gradient(hgt, axis=0); own = np.zeros((SIZE, SIZE), bool); own[R_, C_] = True
for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): own &= np.roll(own, d, ax)
nm[..., 0] -= np.where(own, gx, 0) * .055; nm[..., 1] += np.where(own, gy, 0) * .055; col = col.clip(0, 1); q[R_, C_] = np.where(col < .0031308, col * 12.92, 1.055 * col ** (1 / 2.4) - .055); mk[R_, C_, 1] = rough.clip(.08, 1)
for n_, v_ in (("colour", q), ("mask", mk), ("normal", nm)): Image.fromarray((v_.clip(0, 1) * 255).round().astype("uint8")).save(f"{out}/{n_}.png")
say("finished on the texture")
px = np.array(img["mask"].pixels[:], "f4").reshape(-1, 4); json.dump({"triangles": len(F) + 2 * len(HF), "points": len(P) + len(HX), "texture": SIZE, "materials": len({m_.name for o in shipped for m_ in o.data.materials}), "hair_texture": 1024, "most_bones_per_point": int((W > .001).sum(1).max()), "points_without_bone": bare + int((HX[:, 3:].sum(1) < .99).sum()), "bones": len(A.data.bones), "height_m": round(float(np.ptp(P[:, 2])), 3), "texture_used": round(float((px[:, 1] > .01).mean()), 3), "seconds": round(time.time() - t0)}, open(f"{out}/numbers.json", "w"), indent=1); say("done")

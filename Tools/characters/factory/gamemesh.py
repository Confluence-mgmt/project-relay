"""python gamemesh.py hero.pkl outdir [texture size]      From sculpt to game file: fewer triangles, one texture set, skeleton, FBX.
1. writes the painted colour onto the sculpt's points while everything sits together, so hollows between pieces stay dark
2. drops what nobody can see, reduces every piece to its share of the budget
3. unwraps, moves the pieces apart (so that no ray hits a neighbour) and bakes colour, normal, and metal/roughness
4. joins, adds bones and weights, saves game.pkl for show.py, the FBX and numbers.json for the gates"""
import json, os, pickle, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, bmesh, numpy as np
from mathutils import Vector
from PIL import Image
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree
from factory import paint, scene
from factory.shapes import join, normals

BUDGET = {"skin": 5200, "hair": 350, "gi": 4100, "crimson": 2300, "metal": 5000, "other": 1200}                       # plus the hair cards. Limit 25,000
def kind(name, p):
    if p in ("steel", "gold", "ember") and not name.startswith(("gi_", "tail", "skirt")): return "metal"
    return p if p in ("skin", "hair", "gi", "crimson") else "crimson" if name.startswith("tail") else "gi" if name.startswith(("gi_", "skirt")) else "other"

src, out = sys.argv[1:3]; SIZE = int((sys.argv[3:] or [2048])[0]); os.makedirs(out, exist_ok=True); t0 = time.time(); say = lambda *a: print("STEP", *a, round(time.time() - t0), "s", flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sk, parts = pickle.load(open(src, "rb")); cards = [p for p in parts if p[0] == "lock"]; parts = [p for p in parts if p[0] != "lock"]; s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.device = "CPU"; s.render.threads_mode = "FIXED"; s.render.threads = 2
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
area = [sum(f.area for f in o.data.polygons) for o in high]; kinds = [kind(p[0], p[1]) for p in parts]; share = {}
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
top = np.argsort(-W, 1)[:, :4]; Z = np.zeros_like(W); np.put_along_axis(Z, top, np.take_along_axis(W, top, 1), 1); W = Z / Z.sum(1, keepdims=True)                    # four bones a point, as phones and PCs like it
F = [list(f.vertices) for f in m.polygons]; uv = np.empty(len(m.loops) * 2, "f4"); m.uv_layers[0].data.foreach_get("uv", uv); paint.hair_sheet(f"{out}/hair.png"); HX, HF = join([(q[2], q[3]) for q in cards]); HV = [u for q in cards for u in q[5][2]]; mid = sk.head["Head"] + [0, -.01, .09]
for i, f in enumerate(HF):                                                              # every card looks outwards
    a_, b_, c_ = HX[f[0], :3], HX[f[1], :3], HX[f[3], :3]
    if np.cross(b_ - a_, c_ - a_) @ (a_ - mid) < 0: HF[i] = f[::-1]; HV[i] = HV[i][::-1]
HU = np.concatenate(HV).ravel(); HN = normals(HX, HF); ball = (HX[:, :3] - mid) / np.linalg.norm(HX[:, :3] - mid, axis=1, keepdims=True); HN *= np.sign((HN * ball).sum(1, keepdims=True)); HN = .35 * HN + .65 * ball; HN /= np.linalg.norm(HN, axis=1, keepdims=True)          # shaded like one round mass, as games do
pickle.dump((sk, np.column_stack([P, W]), F, uv, (HX, HF, HU, HN)), open(f"{out}/game.pkl", "wb"))

for o in high: bpy.data.objects.remove(o)
L.location = (0, 0, 0); m.vertices.foreach_set("co", P.astype("f4").ravel()); L.name = "hero"; a = bpy.data.armatures.new("rig"); A = bpy.data.objects.new("rig", a); s.collection.objects.link(A); pick([A], A); bpy.ops.object.mode_set(mode="EDIT"); kids = {}
for b in sk.names: kids.setdefault(sk.parent[b], []).append(b)
for b in sk.names:
    e = a.edit_bones.new(b); e.head = Vector(sk.head[b]); k = [c for c in kids.get(b, []) if not c.startswith("sash")]; tip = sk.head[k[0]] if len(k) == 1 else sk.head["spine_01"] if b == "pelvis" else sk.head["neck_01"] if b == "spine_03" else None
    if tip is None: d = sk.head[b] - sk.head[sk.parent[b]]; tip = sk.head[b] + d / np.linalg.norm(d) * (.18 if b == "Head" else .10)
    e.tail = Vector(tip)
    if sk.parent[b]: e.parent = a.edit_bones[sk.parent[b]]
for n_, b, off in (("chest", "spine_03", (0, -.12, .10)), ("fx_origin", "pelvis", (0, 0, 0))): e = a.edit_bones.new(n_); e.head = Vector(sk.head[b]) + Vector(off); e.tail = e.head + Vector((0, -.05, 0)); e.parent = a.edit_bones[b]
bpy.ops.object.mode_set(mode="OBJECT")
for b, i in sk.col.items():
    g = L.vertex_groups.new(name=b)
    for j in np.nonzero(W[:, i] > .001)[0]: g.add([int(j)], float(W[j, i]), "REPLACE")
hm = bpy.data.meshes.new("hair"); hm.from_pydata(HX[:, :3].tolist(), [], HF); hm.uv_layers.new(name="uv").data.foreach_set("uv", HU.astype("f4")); hm.shade_smooth(); hm.normals_split_custom_set_from_vertices(HN.tolist()); hm.materials.append(bpy.data.materials.new("hair")); K = bpy.data.objects.new("hair", hm); s.collection.objects.link(K); K.vertex_groups.new(name="Head").add(list(range(len(HX))), 1, "REPLACE")
for q in (L, K): q.parent = A; q.modifiers.new("rig", "ARMATURE").object = A
pick([L, K, A], A); bpy.ops.export_scene.fbx(filepath=f"{out}/hero.fbx", use_selection=True, add_leaf_bones=False, bake_anim=False, apply_scale_options="FBX_SCALE_UNITS", object_types={"ARMATURE", "MESH"})
for n_ in ("colour", "normal"):                                                         # a ray that met nothing leaves a black dot: fill it from its neighbours
    q = np.array(Image.open(f"{out}/{n_}.png").convert("RGB"), float); hit = np.array(Image.open(f"{out}/mask.png").convert("RGB"))[..., 1] > 2
    for _ in range(24):
        near = np.zeros_like(q); cnt = np.zeros(hit.shape)
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): h_ = np.roll(hit, d, ax); near += np.roll(q, d, ax) * h_[..., None]; cnt += h_
        new = ~hit & (cnt > 0); q[new] = near[new] / cnt[new][:, None]; hit |= new
    Image.fromarray(q.round().astype("uint8")).save(f"{out}/{n_}.png")
px = np.array(img["mask"].pixels[:], "f4").reshape(-1, 4); json.dump({"triangles": len(F) + 2 * len(HF), "points": len(P) + len(HX), "texture": SIZE, "materials": 2, "hair_texture": 1024, "most_bones_per_point": int((W > .001).sum(1).max()), "points_without_bone": int((W.sum(1) < .99).sum()), "bones": len(sk.names) + 2, "height_m": round(float(np.ptp(P[:, 2])), 3), "texture_used": round(float((px[:, 1] > .01).mean()), 3), "seconds": round(time.time() - t0)}, open(f"{out}/numbers.json", "w"), indent=1); say("done")

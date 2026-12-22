"""Draws solved poses with Blender's Workbench engine, without a window or a graphics card.
  python stage.py job.json      the job names the body, a poses file (npz), the cameras and the picture folder.
The costume is a stand-in built here from the free body: dark gi, crimson sash, oversized steel and gold gauntlets."""
import json, math, sys, time
import bpy  # first: it brings bmesh and mathutils
import bmesh, numpy as np
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from load_body import load
from mathutils import Matrix, Quaternion, Vector

job = json.load(open(sys.argv[-1])); Z = np.load(job["poses"])
B = job["body"]; arm = load(B); body = bpy.data.objects.get(B["mesh"])
if body is None: sys.exit(f"BODY: no mesh called {B['mesh']}")
COSTUME = B.get("costume", False)
scene = bpy.context.scene
for o in list(bpy.data.objects):
    if o.type == "MESH" and o not in (body, *[x for x in bpy.data.objects if x.name in B.get("also", [])]): bpy.data.objects.remove(o)
arm.show_in_front = False; arm.hide_render = True


def paint(name, rgb, metal=0., rough=.7):
    m = bpy.data.materials.new(name); m.diffuse_color = (*rgb, 1); m.metallic = metal; m.roughness = rough; return m
SKIN = paint("skin", (.80, .50, .33)); GI = paint("gi", (.085, .10, .16)); PANTS = paint("pants", (.12, .135, .20))
SASH = paint("sash", (.80, .02, .04)); WRAP = paint("wrap", (.72, .66, .54)); STEEL = paint("steel", (.34, .39, .48), .5, .35)
GOLD = paint("gold", (.95, .58, .12), .5, .3); HAIR = paint("hair", (.018, .016, .022), 0, .4); GLOW = paint("glow", (1., .10, .05))
SHOE = paint("shoe", (.05, .045, .05))

# ---- costume ------------------------------------------------------------------------------------------------------
def shell(name, mat, keep, grow, loose=None):
    """A piece of clothing: a copy of part of the body, pushed outwards."""
    o = body.copy(); o.data = me.copy(); o.name = name; scene.collection.objects.link(o)
    o.data.materials.clear(); o.data.materials.append(mat); bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    ok = [keep(main[i], vt.co) for i, vt in enumerate(bm.verts)]
    for vt in bm.verts:
        vt.co += vt.normal * (grow(vt.co) if callable(grow) else grow)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(ok[vt.index] for vt in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[vt for vt in bm.verts if not vt.link_faces], context="VERTS")
    bm.to_mesh(o.data); bm.free()
    s = o.modifiers.new("thick", "SOLIDIFY"); s.thickness = .012; s.offset = 1
    return o
def part(name, mat, bone, mesh_fn, bevel=.012):
    m = bpy.data.meshes.new(name); b = bmesh.new(); mesh_fn(b); b.to_mesh(m); b.free(); m.materials.append(mat)
    o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); o.parent = arm
    if bevel: v = o.modifiers.new("bevel", "BEVEL"); v.width = bevel; v.segments = 3
    g = o.vertex_groups.new(name=bone); g.add(range(len(m.vertices)), 1, "REPLACE")
    a = o.modifiers.new("arm", "ARMATURE"); a.object = arm
    for p in m.polygons: p.use_smooth = True
    return o
def box(c, s, taper=1.): 
    def f(b):
        bmesh.ops.create_cube(b, size=1)
        for v in b.verts:
            k = taper if v.co.x * (1 if c[0] > 0 else -1) < 0 else 1
            v.co = Vector((c[0]+v.co.x*s[0], c[1]+v.co.y*s[1]*k, c[2]+v.co.z*s[2]*k))
    return f
def cone(a, b_, r1, r2, seg=14):
    def f(b):
        d = Vector(b_) - Vector(a); q = d.to_track_quat("Z", "Y").to_matrix().to_4x4(); q.translation = (Vector(a)+Vector(b_))/2
        bmesh.ops.create_cone(b, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=d.length, matrix=q)
    return f
def dress():
    """The stand-in clothes. Placed by hand on the free body, so they fit no other."""
    global me, main
    me = body.data; me.materials.clear(); me.materials.append(SKIN)
    for o in bpy.data.objects:
        if o.name in ("Eyes", "Eyebrows"): o.data.materials.clear(); o.data.materials.append(HAIR)
    gname = {g.index: g.name for g in body.vertex_groups}
    main = [gname[max(vt.groups, key=lambda g: g.weight).group] if vt.groups else "" for vt in me.vertices]
    flat = [p for p in me.polygons]
    for p in flat: p.use_smooth = True

    leg = lambda b: b[:-2] in ("thigh", "calf")
    shell("pants", PANTS, lambda b, c: (leg(b) and c.z > .24) or b == "pelvis", lambda c: .012 + .030*max(0, min(1, (.80 - c.z)/.35)) * (1 if c.z > .30 else .35))
    shell("vest", GI, lambda b, c: (b.startswith("spine") or (b.startswith("clavicle") and abs(c.x) < .155) or b == "pelvis") and c.z > .97, .014)
    shell("sash", SASH, lambda b, c: (b.startswith("spine") or b == "pelvis") and .955 < c.z < 1.095, .036)
    shell("ankle", WRAP, lambda b, c: b[:-2] == "calf" and .08 < c.z < .29, .009)
    shell("shoes", SHOE, lambda b, c: b[:-2] in ("foot", "ball", "ball_leaf"), .010)
    shell("arms", WRAP, lambda b, c: b[:-2] == "lowerarm" and abs(c.x) > .50, .007)
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()     # no fingers under the gauntlets
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(main[vt.index][:-2] in ("hand",) or any(main[vt.index].startswith(x) for x in ("index", "middle", "ring", "pinky", "thumb")) for vt in f.verts)], context="FACES")
    bm.to_mesh(me); bm.free()

    BIG = 1.32
    def box_(c, s, taper=1.):
        w = Vector((.715*(1 if c[0] > 0 else -1), .065, 1.456)); c = w + (Vector(c)-w)*BIG; return box(tuple(c), tuple(x*BIG for x in s), taper)
    for s, sx in (("l", 1), ("r", -1)):
        y, z = .065, 1.456
        part("fist", STEEL, "hand_"+s, box_((sx*.800, y-.004, z-.012), (.175, .175, .150), .80), .035)
        for i in range(4): part("knuckle", GOLD, "hand_"+s, box_((sx*.892, y-.066+i*.042, z+.012), (.045, .036, .080)), .010)
        part("thumb", STEEL, "hand_"+s, box_((sx*.80, y-.098, z-.035), (.11, .05, .06)), .018)
        part("cuff", STEEL, "lowerarm_"+s, cone((sx*.575, y, z), (sx*.722, y, z), .070, .112, 18), .010)
        part("band", GOLD, "lowerarm_"+s, cone((sx*.700, y, z), (sx*.724, y, z), .116, .118, 18), .004)
        part("line", GLOW, "hand_"+s, box_((sx*.80, y, z+.066), (.10, .022, .012)), .003)
    part("cap", HAIR, "Head", lambda b: bmesh.ops.create_uvsphere(b, u_segments=16, v_segments=10, radius=.112, matrix=Matrix.Translation((0, .036, 1.738)) @ Matrix.Diagonal((.90, 1.08, .92, 1))), 0)
    rng = np.random.default_rng(7)
    for i in range(22):      # hair swept back in clumps
        a = -1.25 + 2.5*(i % 8)/7; up = .10 - .062*(i // 8); r = .028
        p = Vector((math.sin(a)*.088, .036 - math.cos(a)*(.075 - .075*(i//8)), 1.742 + up*.75)); 
        q = p + Vector((math.sin(a)*.060, .155 + .03*rng.random(), .030 + .035*rng.random() - .045*(i//8)))
        part("lock", HAIR, "Head", cone(p, q, r*1.35, .003, 7), 0)

if COSTUME: dress()

# sash tails: two ribbons moved by the solver's little cloth
def ribbon(n):
    m = bpy.data.meshes.new("tail"); m.from_pydata([(0, 0, 0)]*(2*n), [], [(2*i, 2*i+1, 2*i+3, 2*i+2) for i in range(n-1)]); m.materials.append(SASH)
    o = bpy.data.objects.new("tail", m); scene.collection.objects.link(o)
    s = o.modifiers.new("t", "SOLIDIFY"); s.thickness = .012; o.modifiers.new("s", "SUBSURF").render_levels = 2; return o
tails = [ribbon(Z["tails"].shape[2] // 2) for _ in range(Z["tails"].shape[1] if COSTUME else 0)]

# ---- ground, target, light ------------------------------------------------------------------------------------------
stone = [paint(f"stone{i}", tuple(k*x for x in (.60, .58, .52))) for i, k in enumerate((.86, .95, 1.03, 1.10))]
gm = bpy.data.meshes.new("ground"); vs, fs, mi = [], [], []; rng = np.random.default_rng(3); G = 24
for i in range(-G, G):
    for j in range(-G, G):
        ox = .5 if j % 2 else 0; g = .025; n = len(vs)
        vs += [(i+ox+g, j+g, 0), (i+ox+1-g, j+g, 0), (i+ox+1-g, j+1-g, 0), (i+ox+g, j+1-g, 0)]; fs.append((n, n+1, n+2, n+3)); mi.append(int(rng.integers(4)))
n = len(vs); vs += [(-G, -G, -.01), (G, -G, -.01), (G, G, -.01), (-G, G, -.01)]; fs.append((n, n+1, n+2, n+3)); mi.append(4)
gm.from_pydata(vs, [], fs)
for m in stone + [paint("gap", (.36, .36, .32))]: gm.materials.append(m)
for p, k in zip(gm.polygons, mi): p.material_index = k
ground = bpy.data.objects.new("ground", gm); scene.collection.objects.link(ground)
for d in job.get("dummies", []):
    for nm, mat, f in (("post", paint("wood", (.30, .18, .09)), cone((*d, 0), (*d, 1.75), .09, .08)), ("pad", paint("pad", (.50, .42, .30)), cone((*d, .75), (*d, 1.5), .24, .24, 20)),
                       ("rope", SASH, cone((*d, 1.05), (*d, 1.13), .25, .25, 20)), ("foot", stone[0], cone((*d, 0), (*d, .10), .42, .36, 20))):
        m = bpy.data.meshes.new(nm); b = bmesh.new(); f(b); b.to_mesh(m); b.free(); m.materials.append(mat)
        o = bpy.data.objects.new(nm, m); scene.collection.objects.link(o); [setattr(p, "use_smooth", True) for p in m.polygons]
        w = o.modifiers.new("b", "BEVEL"); w.width = .02; w.segments = 2
scene.render.engine = "BLENDER_WORKBENCH"; S = scene.display.shading
S.light = "STUDIO"; S.color_type = "MATERIAL" if COSTUME else "TEXTURE"; S.show_shadows = True; S.shadow_intensity = .5; S.show_cavity = True; S.cavity_type = "BOTH"
S.cavity_ridge_factor = 1.2; S.cavity_valley_factor = 1.2; S.show_object_outline = True; S.object_outline_color = (.03, .03, .05); S.show_specular_highlight = True
scene.display.light_direction = (-.45, -.35, .82); scene.view_settings.view_transform = "Standard"; scene.view_settings.exposure = .85
scene.display.render_aa = "FXAA"  # 8 samples cost four times as much without a graphics card
scene.render.image_settings.file_format = "PNG"; scene.render.image_settings.compression = 15

# ---- pose and draw ----------------------------------------------------------------------------------------------------
F = np.diag([-1., -1., 1.]); names = [str(x) for x in Z["bones"]]
rest = {b.name: np.array(b.matrix_local.to_3x3()) for b in arm.data.bones}; par = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}
for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
def set_pose(k):
    D = {n: F @ np.array(Quaternion(q).to_matrix()) @ F for n, q in zip(names, Z["rot"][k].tolist())}
    for n in names:
        R = D[n] @ rest[n]; p = par[n]
        local = R if p is None else np.linalg.inv(rest[p].T @ rest[n]) @ (D[p] @ rest[p]).T @ R
        if p is None: local = rest[n].T @ R
        arm.pose.bones[n].rotation_quaternion = Matrix(local.tolist()).to_quaternion()
    arm.pose.bones["pelvis"].location = Vector((rest["pelvis"].T @ (F @ Z["hips"][k])).tolist())
    x, y, z, yaw = Z["root"][k]; arm.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw + 180), 4, "Z")
    for o, pts in zip(tails, Z["tails"][k]):
        o.data.vertices.foreach_set("co", np.asarray(pts, "f4").ravel()); o.data.update()
cams = []
for c in job["cameras"]:
    d = bpy.data.cameras.new(c["name"]); d.type = "ORTHO"; d.ortho_scale = c["width"]; d.clip_end = 200; o = bpy.data.objects.new(c["name"], d); scene.collection.objects.link(o)
    o.rotation_euler = (math.radians(90 - c["down"]), 0, math.radians(c["turn"])); cams.append((c, o))
t0 = time.time(); count = 0
for k in range(len(Z["rot"])):
    set_pose(k)
    for i, (c, o) in enumerate(cams):
        back = o.rotation_euler.to_matrix() @ Vector((0, 0, 40)); o.location = Vector(Z["look"][k][i].tolist()) + back
        scene.camera = o; scene.render.resolution_x, scene.render.resolution_y = c["size"]; scene.render.resolution_percentage = 100
        scene.render.filepath = f"{job['out']}/{c['name']}_{k:04d}.png"; bpy.ops.render.render(write_still=True); count += 1
print(f"STAGE {count} pictures in {time.time()-t0:.1f} s", flush=True)

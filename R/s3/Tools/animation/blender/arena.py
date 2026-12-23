"""The film camera: the hero with his own textures in a corner of the map, seen from the game camera, drawn with Cycles.
  python arena.py job.json
Two steps, because the ground is slow and never changes. "part": "plate" draws the clearing once. "part": "frames" draws him, the posts and their shadows on
nothing, only the small piece round him, to lay over the plate. That is exact, because the camera looks straight (SPEC 04, orthographic, 55 degrees down).
Writes plate.png, and for each frame t_0000.png (the piece, with alpha), m_0000.png (his outline) and t_0000.json (where it goes)."""
import json, math, sys, time
import bpy
import numpy as np
from pathlib import Path
from PIL import Image, ImageDraw
HERE = Path(__file__).resolve(); sys.path[:0] = [str(HERE.parent), str(HERE.parent.parent.parent / "characters")]
from load_body import load, textures, Poser
from factory import blender, paint, scene as S
from factory.shapes import block, join, noise, normals, rot, subdivide, lathe
from mathutils import Matrix, Vector

job = json.load(open(sys.argv[-1])); Z = np.load(job["poses"]); out = Path(job["out"]); out.mkdir(parents=True, exist_ok=True)
arm = load(job["body"]); textures(job["body"]); arm.hide_render = True; scn = bpy.context.scene; poser = Poser(arm, Z)
hero = [bpy.data.objects[job["body"]["mesh"]]] + [bpy.data.objects[n] for n in job["body"].get("also", [])]
W, H = job["size"]; K = job["scale"]; DOWN = math.radians(55); half = 1.15

# ---- a clearing on the map: open paving in the middle, wall, posts and bushes at the edge -------------------------------------
rng = np.random.default_rng(11); M = {k: paint.material(k, (-.3, 1.6))[0] for k in ("stone", "moss", "leaf", "bark", "gold", "steel")}
wide, deep = W/K/2 + .6, H/K/2/math.sin(DOWN) + .8; big = max(wide, deep)
def clearing():
    def paving():
        """S.ground for a long, shallow place: worn stones in uneven rows, tinted with moss."""
        A, T, y = [], [], -deep-1
        while y < deep+1:
            h = rng.uniform(.42, .62); x = -wide - rng.uniform(0, .4)
            while x < wide:
                wd = rng.uniform(.45, .95); P, F = block((wd-.02, h-.02, .10), (0, 0, 0), edge=.10, cuts=2); P[:, 0] *= 1+P[:, 1]*rng.uniform(-.10, .10); P = P @ rot("z", rng.uniform(-1.6, 1.6)).T @ rot("x", rng.uniform(-1.4, 1.4)).T @ rot("y", rng.uniform(-1.2, 1.2)).T
                P += (x+wd/2, y+h/2, -.05+rng.uniform(-.012, .006)); P = P + normals(P, F)*(.007*noise(P*2.6, int(rng.integers(50)), 3))[:, None]; A.append((P, F)); q = np.clip(noise(P*1.5, 77, 3)*1.6-.25, 0, 1)[:, None]
                T.append((1-q*(1-np.array([.62, 1., .38])))*rng.uniform(.66, 1.18)*np.array([rng.uniform(.92, 1.08), 1, rng.uniform(.88, 1.05)])); x += wd
            y += h
        return (*join(A), np.concatenate(T))
    P, F, T = paving(); print("ARENA paving", len(P), round(time.process_time()), "s", flush=True); S.mesh("paving", P, F, M["stone"], tint=T)
    n = 110; g = np.linspace(-big*1.3, big*1.3, n); X, Y = np.meshgrid(g, g); q = np.stack([X.ravel(), Y.ravel(), np.zeros(n*n)], 1); q[:, 2] = -.030 + .018*noise(q*.9, 6, 3)
    S.mesh("moss", q, [[i*n+j, i*n+j+1, (i+1)*n+j+1, (i+1)*n+j] for i in range(n-1) for j in range(n-1)], M["moss"])
    P, F, T = [], [], []; k = 0
    for _ in range(1500):
        c = v2 = rng.uniform((-wide, -deep), (wide, deep)); far = max(abs(c[0])/wide, abs(c[1])/deep)
        if rng.random() > .25 + far**3: continue
        for _ in range(int(rng.integers(3, 8))):
            b = np.array([*(c + rng.normal(size=2)*.035), -.02]); L = rng.uniform(.04, .12)*(1 + .5*far); d = np.array([*rng.normal(size=2)*.4, 1]); s = np.cross(d, rng.normal(size=3)); s *= .006/np.linalg.norm(s)
            P += [b-s, b+s, b+d*L*.6+s*.7, b+d*L*.6-s*.7, b+d*L+np.array([d[0], d[1], -.2])*L*.4]; F += [[k, k+1, k+2, k+3], [k+3, k+2, k+4]]; k += 5; x = rng.uniform(.6, 1.5); T += [[x]*3]*5
    S.mesh("grass", np.array(P), F, M["leaf"], tint=np.array(T))
    edge = [((x*wide, deep*rng.uniform(.93, 1.05), .1), (1.1, .8, .9)) for x in (-.9, -.35, .3, .85)] + [((-wide*1.02, y*deep, .1), (.8, 1., .8)) for y in (-.7, .3)] + [((wide*1.02, y*deep, .1), (.8, 1., .8)) for y in (-.4, .5)]
    B = [S.leaves(np.array(c), s, 2600, rng, .085) for c, s in edge]; P, F = join([(b[0], b[1]) for b in B]); S.mesh("bushes", P, F, M["leaf"], tint=np.concatenate([b[2] for b in B]), restn=np.concatenate([b[3] for b in B]))
    for c, s in edge: P, F = block((s[0], s[1], .9*s[2]), c, edge=.6, cuts=2); S.mesh("heart", P, F, M["leaf"], tint=np.ones((len(P), 3))*.12)
    A, T = [], []
    for x in np.arange(-wide, wide, .62):
        if abs(x - wide*.1) < 1.3: continue
        for z in (.14, .40): P, F = block((.60, .34, .25), (0, 0, 0), edge=.14, cuts=2); P = P @ rot("z", rng.uniform(-3, 3)).T + (x + (z > .2)*.3, deep*.80 + rng.uniform(-.02, .02), z); P = P + normals(P, F)*(.012*noise(P*2.4, 3, 3))[:, None]; A.append((P, F)); T.append(np.ones((len(P), 3))*rng.uniform(.6, 1.05))
    P, F = join(A); S.mesh("wall", P, F, M["stone"], tint=np.concatenate(T))
if job['part'] == 'plate': clearing()

# ---- what he hits: a heavy practice post that rocks. Its hinge is at the ground ------------------------------------------------------
posts = []
for i, at in enumerate(job.get("posts", []) if job["part"] == "frames" else []):
    e = bpy.data.objects.new(f"post{i}", None); scn.collection.objects.link(e); made = []
    for prof, mat, tint in (([(0, .30), (.05, .34), (.13, .32), (.16, .20)], "stone", .9), ([(.14, .13), (.8, .15), (1.62, .13), (1.70, .10), (1.72, .02)], "bark", 1.2), ([(.62, .23), (.70, .265), (1.32, .265), (1.42, .22)], "bark", 2.6),
                            ([(.74, .27), (.78, .285), (.82, .27)], "gold", 1), ([(1.22, .27), (1.26, .285), (1.30, .27)], "gold", 1), ([(1.60, .15), (1.66, .165), (1.70, .14)], "gold", 1)):
        P, F = lathe(prof, n=26); P = np.stack([P[:, 1], P[:, 2], P[:, 0]], 1); P = P + normals(P, F)*(.006*noise(P*4, 5, 2))[:, None]; made.append(S.mesh("post", P, F, M[mat], tint=np.ones((len(P), 3))*tint))
    for o in made[1:]: o.parent = e
    made[0].location = (*at, 0); e.location = (*at, 0); posts.append(e)

# ---- others, only to test how he reads in a crowd: a second hero (his own body in blue) and three minions made of simple shapes, all standing still. Or one foe who moves
others = []
if job.get("foe") and job["part"] == "frames":
    who = np.atleast_1d(Z["foe"]); poser.set(int(who[0])); dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    for o in hero:
        c = bpy.data.objects.new("foe", bpy.data.meshes.new_from_object(o.evaluated_get(dg))); c.matrix_world = o.matrix_world.copy(); scn.collection.objects.link(c); others.append(c); m = c.data.materials[0].copy(); c.data.materials[0] = m; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
        for name in ("Base Color", "Emission Color"): l = b.inputs[name].links[0]; src = l.from_socket; h = nt.nodes.new("ShaderNodeHueSaturation"); h.inputs["Hue"].default_value = .06; h.inputs["Saturation"].default_value = 1.2; nt.links.new(src, h.inputs["Color"]); nt.links.new(h.outputs[0], b.inputs[name])
    for x, y in (job.get("crowd") or dict(minions=[]))["minions"]:
        for prof, mat, tint in (([(0, .20), (.10, .27), (.50, .20), (.62, .10)], "moss", 1.4), ([(.58, .05), (.66, .15), (.80, .17), (.94, .12), (1.02, .02)], "bark", 1.6), ([(.42, .23), (.48, .245), (.54, .20)], "gold", 1)):
            P, F = lathe(prof, n=18); P = np.stack([P[:, 1]+x, P[:, 2]+y, P[:, 0]], 1); others.append(S.mesh("minion", P, F, M[mat], tint=np.ones((len(P), 3))*tint))

# ---- light: the same three as the character pictures, moved out for the bigger place, and lamps for the hits ----------------------------
f = 2.2
S.lamp("sun", (-2.6*f, -3.6*f, 5.2*f), 520*f*f*1.25, 1.5*f, (1, .90, .74), (0, 0, .9)); S.lamp("back", (2.6*f, 3.2*f, 3.6*f), 330*f*f, 1.*f, (.42, .72, 1), (0, 0, 1.2)); S.lamp("fill", (3.6*f, -3*f, 1.6*f), 70*f*f, 3*f, (.55, .75, 1), (0, 0, 1))
w = bpy.data.worlds.new("w"); scn.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.10, .22, .27, 1); b.inputs[1].default_value = .55
lamps = []
for i in range(job.get("lamps", 0)): S.lamp(f"hit{i}", (0, 0, -5), 0, .25, (1, 1, 1)); lamps.append(bpy.data.objects[f"hit{i}"])

c = bpy.data.cameras.new("game"); c.type = "ORTHO"; c.ortho_scale = W/K; c.clip_end = 200; cam = bpy.data.objects.new("game", c); scn.collection.objects.link(cam); scn.camera = cam
cam.rotation_euler = (math.pi/2 - DOWN, 0, 0); cam.location = Vector((0, 0, 0)) + cam.rotation_euler.to_matrix() @ Vector((0, 0, 40))
right, up = np.array([1, 0, 0]), np.array([0, math.sin(DOWN), math.cos(DOWN)])
def pixel(p): return np.column_stack([W/2 + (p @ right)*K, H/2 - (p @ up)*K])

s = blender.cycles(); s.cycles.use_denoising = True; s.cycles.max_bounces = 4; s.cycles.transparent_max_bounces = 16; s.cycles.sample_clamp_indirect = 4; s.cycles.use_auto_tile = False
s.render.use_persistent_data = True; s.cycles.seed = 3; s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.exposure = .35
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = W, H, 100; s.render.image_settings.file_format = "PNG"; s.render.image_settings.compression = 15; s.render.use_overwrite = True
def draw(path, samples): s.cycles.samples = samples; s.render.filepath = str(path); bpy.ops.render.render(write_still=True)

t0 = time.time()
if job["part"] == "plate":
    for o in hero: o.hide_render = True
    draw(out/"plate.png", job.get("samples", 24)); print("ARENA plate", round(time.time()-t0), "s", flush=True); sys.exit()
bpy.ops.mesh.primitive_plane_add(size=60); floor = bpy.context.object; floor.is_shadow_catcher = True; s.render.film_transparent = True; s.render.image_settings.color_mode = "RGBA"
s.render.use_border = s.render.use_crop_to_border = True; tiles = {}
for k in job.get("only") or range(len(Z["rot"])):
    if others and len(who) > 1:                      # the foe walks: his own pose first, copied into the blue double
        poser.set(int(who[k])); dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        for o, c in zip(hero, others): e = o.evaluated_get(dg); m = e.to_mesh(); p = np.empty(len(m.vertices)*3, "f4"); m.vertices.foreach_get("co", p); c.data.vertices.foreach_set("co", p); c.data.update(); c.matrix_world = o.matrix_world.copy(); e.to_mesh_clear()
    poser.set(k)
    for i, e in enumerate(posts): ax, ay = Z["tilt"][k][i]; e.rotation_euler = (math.radians(ax), math.radians(ay), 0)
    for i, o in enumerate(lamps): L = Z["lamps"][k][i]; o.location = L[:3]; o.data.color = L[3:6]; o.data.energy = float(L[6])
    dg = bpy.context.evaluated_depsgraph_get(); dg.update(); dots, tri = [], []; mask = Image.new("L", (W, H), 0); pen = ImageDraw.Draw(mask)
    for o in hero:
        e = o.evaluated_get(dg); m = e.to_mesh(); m.calc_loop_triangles(); p = np.empty(len(m.vertices)*3, "f4"); m.vertices.foreach_get("co", p); p = p.reshape(-1, 3) @ np.array(o.matrix_world.to_3x3()).T + np.array(o.matrix_world.translation)
        ix = np.empty(len(m.loop_triangles)*3, "i4"); m.loop_triangles.foreach_get("vertices", ix); px = pixel(p); dots.append(px); [pen.polygon(t, fill=255) for t in px[ix].reshape(-1, 6).tolist()]; e.to_mesh_clear()
    d = np.concatenate(dots); foot = pixel(np.array([Z["root"][k][:3]*[1, 1, 0]]))[0]; pad = .16*K
    lo, hi = np.minimum(d.min(0), foot) - pad, np.maximum(d.max(0), foot) + pad; hi += (.55*K, 0); lo -= (.1*K, .1*K)       # his shadow falls to the right
    if others: q = pixel(np.array([[x+dx, y, z] for x, y in (job.get("crowd") or dict(minions=[]))["minions"]+[Z["root"][who[k % len(who)]][:2].tolist()] for dx in (-.9, 1.2) for z in (0, 1.9)])); lo = np.minimum(lo, q.min(0)); hi = np.maximum(hi, q.max(0))
    for i, at in enumerate(job.get("posts", [])):
        q = pixel(np.array([[*at, 0], [*at, 1.8]])); lo = np.minimum(lo, q.min(0) - .5*K); hi = np.maximum(hi, q.max(0) + .5*K)
    x0, y0 = np.maximum(np.floor(lo), 0).astype(int); x1, y1 = np.minimum(np.ceil(hi), (W, H)).astype(int)
    r = s.render; r.border_min_x, r.border_max_x = (x0+.25)/W, (x1+.25)/W; r.border_min_y, r.border_max_y = (H-y1+.25)/H, (H-y0+.25)/H      # a quarter of a pixel in, or rounding moves the piece by one
    draw(out/f"t_{k:04d}.png", job.get("samples", 8)); mask.crop((int(x0), int(y0), int(x1), int(y1))).save(out/f"m_{k:04d}.png"); tiles[k] = [int(x0), int(y0), int(x1), int(y1)]
    (out/f"t_{k:04d}.json").write_text(json.dumps(tiles[k]))
print(f"ARENA {len(tiles)} frames in {time.time()-t0:.0f} s", flush=True)

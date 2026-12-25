"""The workbench for everything that is not a hero. A thing is a few bones and many hard pieces of stone, iron, bronze and crystal. Every piece
hangs on one bone, so nothing needs soft skin. skin.py paints each thing into one set of pictures. Facing is -y, up is z, his left is +x, metres."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, bmesh, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from factory.shapes import lathe, noise, rot, sweep
from world import skin

#            colour in linear light   metal rough  glow
PAINTS = {
    "stone":  ((.120, .140, .145), 0, .90, 0), "dark":   ((.050, .060, .066), 0, .85, 0), "pale":  ((.235, .240, .220), 0, .85, 0),
    "iron":   ((.085, .100, .125), .6, .45, 0), "steel":  ((.250, .295, .350), .7, .35, 0), "bronze": ((.520, .270, .075), .7, .38, 0),
    "wood":   ((.115, .058, .028), 0, .80, 0), "leather": ((.075, .036, .022), 0, .75, 0), "horn":  ((.330, .240, .135), 0, .60, 0),
    "moss":   ((.060, .125, .022), 0, .95, 0), "fur":    ((.085, .095, .120), 0, .95, 0), "ember": ((1.00, .270, .030), 0, .60, 1.), "coal": ((.030, .022, .020), 0, .95, 0),
    "gold":   ((.800, .480, .120), .8, .30, 0), "hot":    ((1.00, .550, .120), 0, .60, 1.), "scale": ((.250, .060, .025), 0, .60, 0), "shell": ((.120, .150, .120), 0, .85, 0),
    "floor":  ((.150, .160, .160), 0, .90, 0), "hide":   ((.300, .350, .400), 0, .85, 0), "heated": ((.085, .100, .125), .6, .45, 0), "bone": ((.520, .420, .270), 0, .62, 0)}
# The red side is lighter and warmer and trimmed with pale bone, the blue side is deep and trimmed with bronze. So they differ in brightness too, which every eye can see.
BONE = ((.520, .420, .270), 0, .62, 0)
TEAMS = {"blue": dict(enamel=((.026, .072, .230), .25, .45, 0), cloth=((.030, .080, .270), 0, .90, 0), crystal=((.010, .170, .85), 0, .25, 1.), trim=((.520, .270, .075), .7, .38, 0)),
         "red": dict(enamel=((.430, .070, .024), .20, .50, 0), cloth=((.440, .066, .026), 0, .90, 0), crystal=((1.0, .085, .030), 0, .25, 1.), trim=BONE, bronze=BONE, bone=BONE, horn=((.560, .460, .300), 0, .60, 0)),
         None: dict(enamel=((.300, .180, .060), .25, .45, 0), cloth=((.200, .110, .040), 0, .90, 0), crystal=((1.0, .420, .060), 0, .25, 1.))}

unit = lambda a: np.asarray(a, float) / np.linalg.norm(a)

def turn(x=0, y=0, z=0): return rot("z", z) @ rot("y", y) @ rot("x", x)

# ---- shapes: (points, faces) ----------------------------------------------------------------------------------------------------
def box(w, d, h, top=(1, 1), lean=(0, 0)):
    """Centre at its middle. top: how wide and deep the upper end is, lean: how far it is pushed."""
    P = np.array([(x * w / 2, y * d / 2, z * h / 2) for z in (-1, 1) for y in (-1, 1) for x in (-1, 1)], float); P[4:, :2] *= top; P[4:, :2] += lean
    return P, [[0, 2, 3, 1], [4, 5, 7, 6], [0, 1, 5, 4], [2, 6, 7, 3], [0, 4, 6, 2], [1, 3, 7, 5]]

def turned(profile, n=8, squash=(1, 1), a0=0., a1=360., power=2., phase=0.):
    """A lathed piece round z. profile: (z, radius) from the bottom up. A radius of 0 closes the end in a point, any other end gets a lid."""
    if a1 - a0 < 360:
        P, F = lathe(profile, a0, a1, n, squash, power); m = n
    else: P, F = lathe(profile, phase, phase + 360, n, squash, power); m = n
    P = np.stack([P[:, 1], -P[:, 2], P[:, 0]], 1); k = len(profile)
    if a1 - a0 >= 360:
        if profile[0][1] > 1e-6: F = F + [list(range(m))]
        if profile[-1][1] > 1e-6: F = F + [list(range((k - 1) * m, k * m))]
    return P, F

def half(profile, n=8, a0=0., squash=(1, 1)):
    """One half of a turned piece, cut from top to bottom and closed at the cut."""
    m = n // 2 + 1; P, F = turned(profile, m, squash, a0, a0 + 180); k = len(profile); return P, F + [list(range(m)), list(range((k - 1) * m, k * m)), [i * m for i in range(k)] + [i * m + m - 1 for i in range(k)][::-1]]

def gem(r, up, down=None, n=6, waist=0.):
    """A cut crystal standing on its point."""
    down = up * .45 if down is None else down; p = [(-down, 0), (-waist / 2, r)] + ([(waist / 2, r)] if waist else []) + [(up, 0)]; return turned(p, n)

def slab(outline, thick):
    """A flat shape in x and z, thick along y."""
    q = np.array(outline, float); n = len(q); P = np.concatenate([np.column_stack([q[:, 0], np.full(n, s * thick / 2), q[:, 1]]) for s in (-1, 1)])
    return P, [list(range(n)), list(range(n, 2 * n))[::-1]] + [[i, i + n, (i + 1) % n + n, (i + 1) % n] for i in range(n)]

def tube(path, r, n=6, side=(1, 0, 0), flat=1.):
    """A pipe, horn or rope along points. r: one width for all or one for each point."""
    path = np.asarray(path, float); r = np.broadcast_to(np.asarray(r, float), (len(path),)); return sweep(path, side, r, r * flat, [(math.cos(t), math.sin(t)) for t in np.linspace(0, 2 * math.pi, n, endpoint=False)])

def ring(r, w, h, n=16, a0=0., a1=360.):
    """A flat band round z, from angle to angle, closed at its ends."""
    full = a1 - a0 >= 360; t = np.radians(np.linspace(a0, a1, n, endpoint=not full)); P = np.array([(math.sin(a) * q, -math.cos(a) * q, z) for a in t for q, z in ((r - w / 2, -h / 2), (r + w / 2, -h / 2), (r + w / 2, h / 2), (r - w / 2, h / 2))])
    F = [[i * 4 + j, i * 4 + (j + 1) % 4, ((i + 1) % n) * 4 + (j + 1) % 4, ((i + 1) % n) * 4 + j] for i in range(n if full else n - 1) for j in range(4)]; return P, F + ([] if full else [[0, 1, 2, 3], [n * 4 - 1, n * 4 - 2, n * 4 - 3, n * 4 - 4]])

def rock(w, d, h, seed=0, n=1, rough=.16):
    """A broken stone."""
    P, F = box(w, d, h); me = bmesh.new(); V = [me.verts.new(p) for p in P]; [me.faces.new([V[i] for i in f]) for f in F]; bmesh.ops.recalc_face_normals(me, faces=me.faces); bmesh.ops.subdivide_edges(me, edges=me.edges[:], cuts=n, use_grid_fill=True); g = np.random.default_rng(seed)
    P = np.array([v.co for v in me.verts]); s = np.array([w, d, h]) / 2; u = P / s; k = np.abs(u).max(1) / np.linalg.norm(u, axis=1).clip(1e-6); P = P * (.55 + .45 * (k * 1.35).clip(0, 1))[:, None] + g.normal(size=P.shape) * s * rough; me.verts.index_update(); out = P, [[v.index for v in f.verts] for f in me.faces]; me.free(); return out

def flip(shape, axis=0):
    P, F = shape; P = P.copy(); P[:, axis] *= -1; return P, [f[::-1] for f in F]

# ---- the thing -------------------------------------------------------------------------------------------------------------------
class Thing:
    def __init__(self, name, team=None, scale=1., quiet=1.):
        self.scale = scale; self.piece, self.cracks = [], []
        self.name, self.team, self.names, self.parent, self.pivot, self.P, self.F, self.paint, self.edge, self.bone_of, self.smooth, self.tint = name, team, ["root"], [-1], [np.zeros(3)], [], [], [], [], [], [], []
        self.paints = {k: (np.array(v[0]) * quiet + (1 - quiet) * np.dot(v[0], (.25, .60, .15)), *v[1:]) for k, v in (PAINTS | TEAMS[team]).items()}; self.count = 0; self.sockets = {}
    def bone(self, name, parent, at): self.names.append(name); self.parent.append(self.names.index(parent)); self.pivot.append(np.array(at, float) * self.scale)
    def socket(self, name, bone, at): self.sockets[name] = (bone, np.array(at, float) * self.scale)
    def add(self, shape, paint, bone, at=(0, 0, 0), K=None, bevel=0., smooth=False, tint=1., edge=None, mirror=False):
        """One piece. K turns it, at is where its own middle goes. bevel: the width of its worn, bright edges. mirror: once more on his other side, on the bone ending in _r."""
        P, F = shape; P = (P if K is None else P @ np.asarray(K).T) + np.asarray(at, float)
        if mirror: self.add(flip((P, F)), paint, bone[:-2] + "_r" if bone.endswith("_l") else bone, (0, 0, 0), None, bevel, smooth, tint, edge)
        me = bmesh.new(); V = [me.verts.new(p) for p in P]
        for f in F:
            f = list(dict.fromkeys(f))
            if len(f) > 2: me.faces.new([V[i] for i in f])
        bmesh.ops.remove_doubles(me, verts=me.verts[:], dist=1e-5); bmesh.ops.recalc_face_normals(me, faces=me.faces); worn = set()
        if bevel:
            sharp = [e for e in me.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(28)]; worn = {f for f in bmesh.ops.bevel(me, geom=sharp, offset=bevel, segments=1, profile=.5, affect="EDGES", clamp_overlap=True)["faces"]}
        me.verts.index_update(); k = self.count; self.P.append(np.array([v.co for v in me.verts]) * self.scale); self.count += len(me.verts); e = (1.55 if paint in ("steel", "iron", "bronze", "gold", "enamel") else 1.4) if edge is None else edge
        for f in me.faces: self.F.append([v.index + k for v in f.verts]); self.edge.append(e if f in worn else 1.); self.paint.append(paint); self.tint.append(np.ones(3) * tint); self.smooth.append(smooth); self.piece.append(len(self.P) - 1)
        self.bone_of += [self.names.index(bone)] * len(me.verts); me.free(); return self
    def crack(self, *points, wide=.05):
        """A wide, glowing break along points on the surface. It runs on over every stone it meets."""
        p = np.array(points, float) * self.scale; self.cracks += [(a, b, wide * self.scale) for a, b in zip(p, p[1:])]
    def finish(self, light=(.30, .72), dark=.30, reach=.28, seed=5, moss=0., side=512, floor=None, tone=1.):
        """Light first: darker towards the feet, in corners and underneath, brighter on top. Then the paint (skin.py). moss: how much grows on the stone that looks up. side: how many points the pictures have, across and down."""
        P = np.concatenate(self.P); F = self.F; tree = BVHTree.FromPolygons([Vector(p) for p in P], F); g = np.random.default_rng(seed); D = g.normal(size=(18, 3)); D /= np.linalg.norm(D, axis=1, keepdims=True); lo, hi = P[:, 2].min(), P[:, 2].max(); N = []; soft = np.zeros((len(P), 3)); C = []
        for i, f in enumerate(F):
            q = P[f]; n = np.zeros(3)
            for a in range(1, len(f) - 1): n += np.cross(q[a] - q[0], q[a + 1] - q[0])
            soft[f] += n; N.append(n / max(np.linalg.norm(n), 1e-9))
        N = np.array(N); soft /= np.linalg.norm(soft, axis=1, keepdims=True).clip(1e-9)
        for i, f in enumerate(F):
            n = N[i]; mid = P[f].mean(0); H = D * np.sign(D @ n)[:, None]
            for v in f:
                p = P[v] * .985 + mid * .015 + n * .006; far = [tree.ray_cast(Vector(p), Vector(d), reach)[3] for d in H]; w = H @ n; ao = 1 - (w * np.array([0 if x is None else 1 - .6 * x / reach for x in far])).sum() / w.sum(); t = (P[v, 2] - lo) / max(hi - lo, .01); up = (soft[v] if self.smooth[i] else n)[2]
                C.append(np.array([1 + .10 * up, 1, 1 - .10 * up]) * ((1. if self.paints[self.paint[i]][3] else (light[0] + (light[1] - light[0]) * t) * tone * (dark + (1 - dark) * ao)) * (1 + (.34 if up > 0 else .50) * up)))
        C = np.array(C); paints = {k: (np.array(v[0]), *v[1:]) for k, v in self.paints.items()}; uv, colour, glow, surface, dens = skin.paint(P, F, N, self.paint, C * np.repeat(np.array(self.tint), [len(f) for f in F], 0), np.array(self.edge) > 1, self.piece, paints, side, moss, self.cracks, floor, self.smooth)
        self.tris = sum(len(f) - 2 for f in F); self.dens = dens; self.out = dict(points=P, faces=np.concatenate(F), corners=np.array([len(f) for f in F]), uv=uv.astype("f4"), colour=colour, glow=glow, surface=surface, smooth=np.array(self.smooth), bone=np.array(self.bone_of), names=np.array(self.names), parent=np.array(self.parent), pivot=np.array(self.pivot), sockets=np.array(list(self.sockets)), socket_bone=np.array([self.names.index(b) for b, _ in self.sockets.values()], int), socket_at=np.array([a for _, a in self.sockets.values()], float).reshape(-1, 3)); return self
    def save(self, folder): os.makedirs(folder, exist_ok=True); np.savez_compressed(f"{folder}/{self.name}.npz", **self.out); return self

# ---- a thing in Blender ------------------------------------------------------------------------------------------------------------
def material(Z, name):
    """The painted pictures on the engine's plain material: colour, glow, and metal with roughness."""
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; L = t.links.new
    def picture(k, data):
        A = Z[k]; h, w = A.shape[:2]; i = bpy.data.images.new(f"{name}-{k}", w, h); i.colorspace_settings.name = "Non-Color" if data else "sRGB"; px = np.ones((h, w, 4), "f4"); px[..., :3] = A[::-1] / 255.; i.pixels.foreach_set(px.ravel()); i.pack(); n = t.nodes.new("ShaderNodeTexImage"); n.image = i; return n.outputs[0]
    c = picture("colour", False); L(c, b.inputs["Base Color"]); s = t.nodes.new("ShaderNodeSeparateColor"); L(picture("surface", True), s.inputs[0]); L(s.outputs[0], b.inputs["Metallic"]); L(s.outputs[1], b.inputs["Roughness"])
    g = t.nodes.new("ShaderNodeMix"); g.data_type = "RGBA"; g.blend_type = "ADD"; g.inputs["Factor"].default_value = 1.; k = t.nodes.new("ShaderNodeVectorMath"); k.operation = "SCALE"; k.inputs["Scale"].default_value = .15; L(c, k.inputs[0]); L(k.outputs[0], g.inputs[6]); L(picture("glow", False), g.inputs[7]); L(g.outputs[2], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = .80; return m

def load(path): return dict(np.load(path))

def dead(Z):
    """The same thing with its fire out: what a broken gate or core looks like. The engine does the same by turning the glow off."""
    return Z | dict(glow=np.zeros_like(Z["glow"]))

def show(Z, points=None, name="thing"):
    """Puts a finished thing into the scene, at rest or at the given points."""
    P = Z["points"] if points is None else points; me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], [f.tolist() for f in np.split(Z["faces"], np.cumsum(Z["corners"])[:-1])]); me.uv_layers.new(name="UVMap").data.foreach_set("uv", Z["uv"].ravel())
    me.polygons.foreach_set("use_smooth", Z["smooth"]); me.materials.append(material(Z, name)); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

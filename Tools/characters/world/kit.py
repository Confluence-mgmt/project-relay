"""The workbench for everything that is not a hero. A thing is a few bones and many hard pieces of stone, iron, bronze and crystal. Every piece
hangs on one bone, so nothing needs soft skin. There are no pictures: the colours sit on the corners of the faces, so all these things share one
material and thirty minions are cheap to draw. Facing is -y, up is z, his left is +x, metres."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy, bmesh, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from factory.shapes import lathe, noise, rot, sweep

#            colour in linear light   metal rough  glow
PAINTS = {
    "stone":  ((.120, .140, .145), 0, .90, 0), "dark":   ((.050, .060, .066), 0, .85, 0), "pale":  ((.235, .240, .220), 0, .85, 0),
    "iron":   ((.085, .100, .125), .6, .45, 0), "steel":  ((.250, .295, .350), .7, .35, 0), "bronze": ((.520, .270, .075), .7, .38, 0),
    "wood":   ((.115, .058, .028), 0, .80, 0), "leather": ((.075, .036, .022), 0, .75, 0), "horn":  ((.330, .240, .135), 0, .60, 0),
    "moss":   ((.060, .125, .022), 0, .95, 0), "fur":    ((.085, .095, .120), 0, .95, 0), "ember": ((1.00, .270, .030), 0, .60, 1.), "coal": ((.030, .022, .020), 0, .95, 0),
    "gold":   ((.800, .480, .120), .8, .30, 0), "hot":    ((1.00, .550, .120), 0, .60, 1.), "scale": ((.250, .060, .025), 0, .60, 0), "shell": ((.120, .150, .120), 0, .85, 0)}
TEAMS = {"blue": dict(enamel=((.022, .080, .300), .25, .45, 0), cloth=((.025, .085, .360), 0, .90, 0), crystal=((.010, .170, .85), 0, .25, 1.)),
         "red": dict(enamel=((.300, .020, .018), .25, .45, 0), cloth=((.340, .022, .018), 0, .90, 0), crystal=((.85, .022, .016), 0, .25, 1.)),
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
    def __init__(self, name, team=None, scale=1.):
        self.scale = scale
        self.name, self.team, self.names, self.parent, self.pivot, self.P, self.F, self.paint, self.edge, self.bone_of, self.smooth, self.tint = name, team, ["root"], [-1], [np.zeros(3)], [], [], [], [], [], [], []
        self.paints = PAINTS | TEAMS[team]; self.count = 0; self.sockets = {}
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
        for f in me.faces: self.F.append([v.index + k for v in f.verts]); self.edge.append(e if f in worn else 1.); self.paint.append(paint); self.tint.append(np.ones(3) * tint); self.smooth.append(smooth)
        self.bone_of += [self.names.index(bone)] * len(me.verts); me.free(); return self
    def finish(self, light=(.30, .72), dark=.30, reach=.28, seed=5, moss=0.):
        """Paints the light in: darker towards the feet and in corners, brighter on top and on worn edges. moss: how much grows on the stone that looks up."""
        P = np.concatenate(self.P); F = self.F; tree = BVHTree.FromPolygons([Vector(p) for p in P], F); g = np.random.default_rng(seed); D = g.normal(size=(18, 3)); D /= np.linalg.norm(D, axis=1, keepdims=True); lo, hi = P[:, 2].min(), P[:, 2].max(); n1 = noise(P * 2.2, 3, 3); C = []; M = []; tri = 0; memo = {}
        for i, f in enumerate(F):
            q = P[f]; n = np.zeros(3)
            for a in range(1, len(f) - 1): n += np.cross(q[a] - q[0], q[a + 1] - q[0])
            n = n / max(np.linalg.norm(n), 1e-9); tri += len(f) - 2; col, metal, rough, glow = self.paints[self.paint[i]]; col = np.array(col) * self.tint[i]; mid = q.mean(0); M.append((metal, rough)); H = D * np.sign(D @ n)[:, None]
            for v in f:
                p = P[v] * .985 + mid * .015 + n * .006; far = [tree.ray_cast(Vector(p), Vector(d), reach)[3] for d in H]; w = H @ n; ao = 1 - (w * np.array([0 if x is None else 1 - .6 * x / reach for x in far])).sum() / w.sum(); t = (P[v, 2] - lo) / max(hi - lo, .01)
                if glow: C.append((*np.minimum(col * (.55 + .30 * t + .35 * max(n[2], -.4) + (.45 if self.edge[i] > 1 else 0)), 1), glow)); continue
                shade = (light[0] + (light[1] - light[0]) * t) * (dark + (1 - dark) * ao) * (1 + .20 * n[2]) * (1 + .15 * n1[v]) * (1 + (self.edge[i] - 1) * ao); warm = np.array([1 + .10 * n[2], 1, 1 - .10 * n[2]]); c = col * shade * warm
                if moss and self.paint[i] in ("stone", "pale", "shell", "dark"): k = float(np.clip((n[2] - .35) * 1.6 + n1[v] * .9 - 1 + moss, 0, .9)); c = c * (1 - k) + np.array(PAINTS["moss"][0]) * shade * 1.15 * k
                C.append((*c, 0.))
        self.tris = tri; self.out = dict(points=P, faces=np.concatenate(F), corners=np.array([len(f) for f in F]), colour=np.array(C, "f4"), surface=np.array(M, "f4"), smooth=np.array(self.smooth), bone=np.array(self.bone_of), names=np.array(self.names), parent=np.array(self.parent), pivot=np.array(self.pivot), sockets=np.array(list(self.sockets)), socket_bone=np.array([self.names.index(b) for b, _ in self.sockets.values()], int), socket_at=np.array([a for _, a in self.sockets.values()], float).reshape(-1, 3)); return self
    def save(self, folder): os.makedirs(folder, exist_ok=True); np.savez(f"{folder}/{self.name}.npz", **self.out); return self

# ---- a thing in Blender ------------------------------------------------------------------------------------------------------------
def material():
    """The one material of the whole world outside the heroes. Unity needs the same: colour from the corners, their alpha glows, uv is metal and roughness."""
    m = bpy.data.materials.get("world")
    if m: return m
    m = bpy.data.materials.new("world"); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; L = t.links.new; c = t.nodes.new("ShaderNodeAttribute"); c.attribute_name = "Col"; u = t.nodes.new("ShaderNodeUVMap"); u.uv_map = "surface"; s = t.nodes.new("ShaderNodeSeparateXYZ"); L(u.outputs[0], s.inputs[0]); L(s.outputs[0], b.inputs["Metallic"]); L(s.outputs[1], b.inputs["Roughness"])
    L(c.outputs["Color"], b.inputs["Base Color"]); L(c.outputs["Color"], b.inputs["Emission Color"]); k = t.nodes.new("ShaderNodeMath"); k.operation = "MULTIPLY_ADD"; k.inputs[1].default_value = .62; k.inputs[2].default_value = .12; L(c.outputs["Alpha"], k.inputs[0]); L(k.outputs[0], b.inputs["Emission Strength"]); return m

def load(path): return dict(np.load(path))

def dead(Z):
    """The same thing with its fire out: what a broken gate or core looks like. The engine can do the same by dimming what glows."""
    c = Z["colour"].copy(); k = c[:, 3] > 0; c[k, :3] = c[k, :3] * .16 + .02; c[k, 3] = 0; return Z | dict(colour=c)

def show(Z, points=None, name="thing"):
    """Puts a finished thing into the scene, at rest or at the given points."""
    P = Z["points"] if points is None else points; me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], [f.tolist() for f in np.split(Z["faces"], np.cumsum(Z["corners"])[:-1])]); me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER").data.foreach_set("color", Z["colour"].ravel()); me.uv_layers.new(name="surface").data.foreach_set("uv", np.repeat(Z["surface"], Z["corners"], 0).ravel())
    me.polygons.foreach_set("use_smooth", Z["smooth"]); me.materials.append(material()); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

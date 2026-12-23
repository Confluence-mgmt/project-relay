"""Reads a finished body with Blender and writes it as plain numbers for bake.py:  python body_blender.py <hero.fbx> <out.npz>
Everything comes out in the solver's own space: x to his right, y forward, z up."""
import sys
import bpy
import numpy as np

src, out = sys.argv[-2:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
S = np.array([-1., -1., 1.]); got = {}
for name in ("hero", "hair"):
    o = bpy.data.objects[name]; m = o.data; W = np.array(o.matrix_world); m.calc_loop_triangles(); N = np.linalg.inv(W[:3, :3]).T
    m.calc_tangents(uvmap=m.uv_layers[0].name)
    P = np.array([v.co for v in m.vertices]) @ W[:3, :3].T + W[:3, 3]; unit = lambda a: a/np.maximum(np.linalg.norm(a, axis=1, keepdims=True), 1e-9)
    n, t = (unit(np.array([getattr(l, k) for l in m.loops]) @ M.T)*S for k, M in (("normal", N), ("tangent", W[:3, :3])))
    names = [g.name for g in o.vertex_groups]; w = np.zeros((len(P), 4)); b = np.zeros((len(P), 4), int); every = sorted(set(names))
    for v in m.vertices:
        g = sorted(((x.weight, every.index(names[x.group])) for x in v.groups if x.weight > 1e-4), reverse=True)[:4]; s = sum(x for x, _ in g)
        for i, (x, k) in enumerate(g): w[v.index, i], b[v.index, i] = x/s, k
    got.update({f"{name}_{k}": x for k, x in dict(at=P*S, of=np.array([l.vertex_index for l in m.loops]), n=n, t=t, sign=np.array([l.bitangent_sign for l in m.loops]), uv=np.array([d.uv for d in m.uv_layers[0].data]),
                 tri=np.array([x.loops for x in m.loop_triangles]), w=w, b=b, groups=np.array(every)).items()})
np.savez(out, **got); print("BODY", {k: x.shape for k, x in got.items()})

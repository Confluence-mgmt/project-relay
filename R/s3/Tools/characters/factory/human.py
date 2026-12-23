"""The free body. Reads MakeHuman's CC0 base mesh, shape targets and weights and mixes them into one hero's body.
Numpy only. Metres, z up, facing -y, his left is +x, feet on zero."""
import json, os
import numpy as np

HOME = os.environ.get("RELAY_CHAR_HOME", os.path.expanduser("~/.cache/relay-characters"))
DATA = os.path.join(HOME, "makehuman/makehuman/data")


class Human:
    def __init__(self, recipe):
        """recipe: {target path without .target: weight}. 'l-' targets are applied to both sides."""
        v, uv, self.groups, faces, fuv, fg = [], [], [], [], [], []
        g = None
        for line in open(f"{DATA}/3dobjs/base.obj"):
            p = line.split()
            if not p: continue
            if p[0] == "v": v.append([float(x) for x in p[1:4]])
            elif p[0] == "vt": uv.append([float(x) for x in p[1:3]])
            elif p[0] == "g":
                if p[1] not in self.groups: self.groups.append(p[1])
                g = self.groups.index(p[1])
            elif p[0] == "f":
                c = [q.split("/") for q in p[1:]]
                faces.append([int(q[0]) - 1 for q in c]); fuv.append([int(q[1]) - 1 if len(q) > 1 and q[1] else 0 for q in c]); fg.append(g)
        self.v = np.array(v); self.uv = np.array(uv); self.faces, self.fuv, self.fg = faces, fuv, np.array(fg)
        for name, w in recipe.items():
            self.apply(name, w)
            if "/l-" in name: self.apply(name.replace("/l-", "/r-"), w)
        self.v = np.stack([self.v[:, 0], -self.v[:, 2], self.v[:, 1]], 1) * .1
        self.v[:, 2] -= self.v[self.verts("body"), 2].min()
        skel = json.load(open(f"{DATA}/rigs/default.mhskel")); self.bones = skel["bones"]; self.joint_ids = skel["joints"]
        w = json.load(open(f"{DATA}/rigs/default_weights.mhw"))["weights"]
        self.weights = {b: (np.array([i for i, _ in x], int), np.array([y for _, y in x])) for b, x in w.items() if x}

    def apply(self, name, w):
        for line in open(f"{DATA}/targets/{name}.target"):
            p = line.split()
            if len(p) == 4 and p[0][0] != "#": self.v[int(p[0])] += w * np.array([float(x) for x in p[1:]])

    def verts(self, group):
        k = self.groups.index(group); return np.unique([i for f, g in zip(self.faces, self.fg) if g == k for i in f])

    def joint(self, key): return self.v[self.joint_ids[key]].mean(0)

    def part(self, *groups):
        """(verts, faces, corner uvs, original ids) of the named groups, renumbered."""
        ks = [self.groups.index(g) for g in groups]; fi = [i for i, g in enumerate(self.fg) if g in ks]
        ids = np.unique([i for f in fi for i in self.faces[f]]); new = {o: n for n, o in enumerate(ids)}
        return self.v[ids], [[new[i] for i in self.faces[f]] for f in fi], [self.uv[self.fuv[f]] for f in fi], ids


def neighbours(n, faces):
    e = np.concatenate([[(f[i], f[(i + 1) % len(f)]) for i in range(len(f))] for f in faces]); e = np.concatenate([e, e[:, ::-1]])
    return np.unique(e, axis=0)

def smooth(x, edges, times, k=.5):
    n = len(x); deg = np.bincount(edges[:, 0], minlength=n)[:, None].clip(1)
    for _ in range(times):
        s = np.zeros_like(x); np.add.at(s, edges[:, 0], x[edges[:, 1]]); x = x + k * (s / deg - x)
    return x

def exaggerate(v, faces, amount, times=14):
    """Pushes muscles and planes away from a smoothed copy, the way a sculptor sharpens a likeness.
    amount: one number per point."""
    return v + (v - smooth(v, neighbours(len(v), faces), times)) * np.asarray(amount)[:, None]

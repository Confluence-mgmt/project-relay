"""One small skeleton for every hero: names as SPEC 17 and Tools/animation use them. Builds weights from the free body, and poses points."""
import numpy as np

FROM = {  # our bone: (parent, joint the bone starts at, free-body bones it takes over)
    "pelvis": (None, "root____head", ["root", "pelvis.L", "pelvis.R", "spine05"]),
    "spine_01": ("pelvis", "spine04____head", ["spine04"]), "spine_02": ("spine_01", "spine03____head", ["spine03"]),
    "spine_03": ("spine_02", "spine02____head", ["spine02", "spine01", "breast.L", "breast.R"]),
    "neck_01": ("spine_03", "neck01____head", ["neck01", "neck02", "neck03"]), "Head": ("neck_01", "head____head", None)}
for s, S in (("l", "L"), ("r", "R")):
    FROM |= {f"clavicle_{s}": ("spine_03", f"clavicle.{S}____head", [f"clavicle.{S}", f"shoulder01.{S}"]),
             f"upperarm_{s}": (f"clavicle_{s}", f"upperarm01.{S}____head", [f"upperarm01.{S}", f"upperarm02.{S}"]),
             f"lowerarm_{s}": (f"upperarm_{s}", f"lowerarm01.{S}____head", [f"lowerarm01.{S}", f"lowerarm02.{S}"]),
             f"hand_{s}": (f"lowerarm_{s}", f"wrist.{S}____head", [f"wrist.{S}"] + [f"metacarpal{i}.{S}" for i in range(1, 5)] + [f"finger{i}-{j}.{S}" for i in range(1, 6) for j in (1, 2, 3)]),
             f"thigh_{s}": ("pelvis", f"upperleg01.{S}____head", [f"upperleg01.{S}", f"upperleg02.{S}"]),
             f"calf_{s}": (f"thigh_{s}", f"lowerleg01.{S}____head", [f"lowerleg01.{S}", f"lowerleg02.{S}"]),
             f"foot_{s}": (f"calf_{s}", f"foot.{S}____head", [f"foot.{S}"]),
             f"ball_{s}": (f"foot_{s}", f"toe2-1.{S}____head", [f"toe{i}-{j}.{S}" for i in range(1, 6) for j in (1, 2, 3)])}


class Skeleton:
    def __init__(self, human, extra=()):
        """extra: (name, parent, place) for cloth chains."""
        self.names = list(FROM) + [e[0] for e in extra]; self.parent = {k: v[0] for k, v in FROM.items()} | {e[0]: e[1] for e in extra}
        self.head = {k: human.joint(v[1]) for k, v in FROM.items()} | {e[0]: np.array(e[2], float) for e in extra}
        self.col = {n: i for i, n in enumerate(self.names)}
        W = np.zeros((len(human.v), len(self.names))); taken = {b: k for k, v in FROM.items() for b in (v[2] or [])}
        for b, (i, w) in human.weights.items(): W[i, self.col[taken.get(b, "Head")]] += w
        self.W = W / W.sum(1, keepdims=True).clip(1e-9)

    def rigid(self, n, bone): W = np.zeros((n, len(self.names))); W[:, self.col[bone]] = 1; return W

    def pose(self, aims, hips=(0, 0, 0)):
        """aims: {bone: dict(to=(child, direction), turn=[(axis, degrees)], twist=degrees, follow=(bone, share))}. Children follow their parents.
        Returns turning matrices and places, one per bone."""
        R, H = {}, {}
        for b in self.names:
            p = self.parent[b]; r = R[p] if p else np.eye(3); H[b] = H[p] + r @ (self.head[b] - self.head[p]) if p else self.head[b] + np.array(hips)
            a = aims.get(b, {})
            for ax, deg in a.get("turn", []): r = axis_angle({"x": (1, 0, 0), "y": (0, 1, 0), "z": (0, 0, 1)}[ax], deg) @ r
            if "follow" in a: q = R[a["follow"][0]]; q = q @ R[p].T; ang = np.degrees(np.arccos(np.clip((np.trace(q) - 1) / 2, -1, 1))); v = np.array([q[2, 1] - q[1, 2], q[0, 2] - q[2, 0], q[1, 0] - q[0, 1]]); r = (axis_angle(v, ang * a["follow"][1]) if ang > .1 else np.eye(3)) @ r
            if "to" in a:
                d = r @ (self.head[a["to"][0]] - self.head[b]); r = align(d, np.array(a["to"][1], float)) @ r; d = r @ (self.head[a["to"][0]] - self.head[b])
                if "twist" in a: r = axis_angle(d, a["twist"]) @ r
            R[b] = r
        return R, H

    def move(self, X, R, H):
        """Bends points (columns 0-2 place, rest weights)."""
        out = np.zeros((len(X), 3)); W = X[:, 3:3 + len(self.names)]
        for b, i in self.col.items():
            k = W[:, i] > 0
            if k.any(): out[k] += W[k, i:i + 1] * ((X[k, :3] - self.head[b]) @ R[b].T + H[b])
        return out / W.sum(1, keepdims=True).clip(1e-9)


def axis_angle(a, deg):
    a = np.asarray(a, float); a = a / np.linalg.norm(a); t = np.radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K

def align(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); s = np.linalg.norm(v)
    return np.eye(3) if s < 1e-9 else axis_angle(v, np.degrees(np.arctan2(s, a @ b)))

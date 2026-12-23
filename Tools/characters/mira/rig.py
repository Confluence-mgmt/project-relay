"""Mira's skeleton: the shared one, plus a staff that turns in her fist with a bell hanging in its ring, eight beads on arms that nobody sees,
wide sleeves and a braid. Every bone only turns, none moves or grows, because that is all the game keeps of a clip."""
import numpy as np
from factory.skeleton import Skeleton, align, axis_angle

BEADS = 8
ARM = (.62, .58)                                                                           # the two halves of the arm that carries a bead: it reaches from 4 centimetres to 1.2 metres

def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def frame(x, up):
    """Columns x, up, side of a right-handed frame."""
    x = unit(x); u = np.asarray(up, float); u = unit(u - x * (u @ x)); return np.stack([x, u, np.cross(x, u)], 1)

def curl(h, S, bends):
    """Closes the free body's open hand before anything is built on it. bends: {finger 1-5: degrees of its three joints}. Finger 1 is the thumb. As for Kite (T-108)."""
    w = h.joint(f"wrist.{S}____head"); a, b = h.joint(f"finger2-1.{S}____head"), h.joint(f"finger5-1.{S}____head"); fwd = unit((a + b) / 2 - w); across = unit(a - b)
    palm = np.cross(fwd, across); tip = h.joint(f"finger1-3.{S}____tail"); palm = unit(palm * np.sign(palm @ (tip - (w + a) / 2)))
    for f, angles in bends.items():
        for j, deg in enumerate(angles, 1):
            at = h.joint(f"finger{f}-{j}.{S}____head"); d = unit(h.joint(f"finger{f}-{j}.{S}____tail") - at); R = axis_angle(np.cross(d, palm) if f > 1 else np.cross(d, unit(palm - .9 * across)), deg)
            k = np.zeros(len(h.v))
            for q in range(j, 4): i, x = h.weights[f"finger{f}-{q}.{S}"]; k[i] += x
            for q in range(j, 4):
                for end in ("head", "tail"): k[h.joint_ids[f"finger{f}-{q}.{S}____{end}"]] = 1.
            k[h.joint_ids[f"finger{f}-{j}.{S}____head"]] = 0; k = k.clip(0, 1)[:, None]; h.v = h.v * (1 - k) + ((h.v - at) @ R.T + at) * k
    return dict(wrist=w, fwd=fwd, across=across, palm=palm)

def elbow(root, target, l1, l2, hint):
    """Where the joint in the middle goes when the end must be at target. hint: which way it points."""
    d = target - root; L = np.clip(np.linalg.norm(d), abs(l1 - l2) + 1e-3, (l1 + l2) * .998); x = unit(d); a = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = np.asarray(hint, float); h = unit(h - x * (h @ x))
    return root + x * a + h * np.sqrt(max(l1 * l1 - a * a, 0))

def orbit(centre, radius, turn=0., tilt=(0, 0, 1)):
    """Places of the beads on a level or tilted circle."""
    K = frame(tilt, (0, -1, .001)); return [np.asarray(centre) + (K[:, 1] * np.cos(a) + K[:, 2] * np.sin(a)) * radius for a in np.radians(turn + np.arange(BEADS) * 360 / BEADS)]


class Rig(Skeleton):
    """pose() also knows three words, places in metres and in the space of the pose:
    _staff = dict(hand=the right wrist, along=up the shaft, face=where the ring looks, elbow=hint)
    _left  = dict(hand=the left wrist, fwd=where the fingers point, thumb=where the thumb side looks, elbow=hint)
    _beads = eight places, or nothing: then they hang in a circle round her hips. Sleeves and bell hang straight down by themselves."""
    def pose(self, aims, hips=(0, 0, 0)):
        rest = not aims; aims = dict(aims or {}); staff, left, beads = (aims.pop(k, None) for k in ("_staff", "_left", "_beads")); R1, H1 = super().pose(aims, hips); fixed = {}
        def arm(s, wrist, turn, hint):
            u, l, w = f"upperarm_{s}", f"lowerarm_{s}", f"hand_{s}"; l1, l2 = np.linalg.norm(self.head[l] - self.head[u]), np.linalg.norm(self.head[w] - self.head[l]); e = elbow(H1[u], wrist, l1, l2, hint); Rc = R1[f"clavicle_{s}"]
            fixed[u] = align(Rc @ (self.head[l] - self.head[u]), e - H1[u]) @ Rc; r = align(fixed[u] @ (self.head[w] - self.head[l]), wrist - e) @ fixed[u]; x = unit(self.head[w] - self.head[l]); ang = self._twist(r.T @ turn, x)
            fixed[u] = fixed[u] @ axis_angle(self.head[l] - self.head[u], ang * .25); r = align(fixed[u] @ (self.head[w] - self.head[l]), wrist - e) @ fixed[u]; fixed[l] = r @ axis_angle(x, self._twist(r.T @ turn, x) * .62); fixed[w] = turn
        if staff: turn = frame(staff["along"], staff["face"]) @ self.staffframe.T; arm("r", np.array(staff["hand"], float), turn, staff.get("elbow", (-1, .5, -.4))); fixed["staff"] = turn
        if left: arm("l", np.array(left["hand"], float), frame(left["fwd"], left["thumb"]) @ self.handframe.T, left.get("elbow", (1, .5, -.4)))
        R, H = {}, {}
        for b in self.names:
            p = self.parent[b]
            if p is None: R[b], H[b] = R1[b], H1[b]; continue
            H[b] = H[p] + R[p] @ (self.head[b] - self.head[p]); R[b] = fixed[b] if b in fixed else R[p] @ R1[p].T @ R1[b]
            if rest: continue
            if b.startswith("sleeve"): d = R[p] @ self.hang[b]; ax = unit(R[p] @ (self.head[f"hand_{b[-1]}"] - self.head[p])); g = np.array([0, 0, -1.]); g = g - ax * (g @ ax) * .55; n = np.linalg.norm(g); R[b] = align(d, g / n) @ R[p] if n > .2 else R[p]
            if b == "bell": R[b] = align(R[p] @ self.hang[b], np.array([0, 0, -1.])) @ R[p]
        if not rest:
            at = beads or orbit(H["pelvis"] + [0, 0, .10], .62, 12)
            for i, q in enumerate(at): self.carry(R, H, i, np.asarray(q, float))
        return R, H

    def carry(self, R, H, i, want):
        """Two bones that bring bead i to a place."""
        a, b = f"bead_{i}a", f"bead_{i}b"; o = H[a]; d = want - o; side = np.cross(d, (0, 0, 1.)); side = side if np.linalg.norm(side) > 1e-3 else np.array([1., 0, 0]); m = elbow(o, want, *ARM, side); out = self.head[b] - self.head[a]
        R[a] = align(out, m - o); H[b] = m; R[b] = align(out, want - m)

    @staticmethod
    def _twist(q, x):
        """How far the turn q goes round the axis x, in degrees."""
        w = np.sqrt(max(0., 1 + np.trace(q))) / 2; v = np.array([q[2, 1] - q[1, 2], q[0, 2] - q[2, 0], q[1, 0] - q[0, 1]]) / (4 * max(w, 1e-6)); return float(np.degrees(2 * np.arctan2(v @ x, w)) + 180) % 360 - 180

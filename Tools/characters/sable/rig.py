"""Sable's skeleton: the shared one, and a prism that floats. Every bone only turns, none moves or grows, because that is all the game keeps of a clip.
So the prism hangs on two links nobody sees, like a hand on an arm, and its three shards open round the point it stands on."""
import math
import numpy as np
from factory.skeleton import Skeleton, align, axis_angle

def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def elbow(o, target, l1, l2, hint):
    """Where the middle of two links goes when their end must be at target. hint: which way it points."""
    d = target - o; L = np.clip(np.linalg.norm(d), abs(l1 - l2) + 1e-3, (l1 + l2) * .999); x = unit(d); a = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = np.asarray(hint, float); h = unit(h - x * (h @ x)); return o + x * a + h * math.sqrt(max(l1 * l1 - a * a, 0)), o + x * L

class Rig(Skeleton):
    """pose() knows one word more: _prism = dict(at=place, turn=matrix, open=degrees). place is in the world, before she is set on the ground."""
    def pose(self, aims, hips=(0, 0, 0)):
        aims = dict(aims or {}); p = aims.pop("_prism", None); R, H = super().pose(aims, hips)
        if p is None: return R, H
        h = self.head; o = H["orbit_1"]; l1, l2 = np.linalg.norm(h["orbit_2"] - h["orbit_1"]), np.linalg.norm(h["prism"] - h["orbit_2"]); mid, end = elbow(o, np.array(p["at"], float), l1, l2, p.get("hint", (0, .3, -1)))
        R["orbit_1"] = align(h["orbit_2"] - h["orbit_1"], mid - o); R["orbit_2"] = align(h["prism"] - h["orbit_2"], end - mid); H["orbit_2"], H["prism"] = mid, end; R["prism"] = np.asarray(p.get("turn", np.eye(3)))
        for k in range(3):
            b = f"shard_{'abc'[k]}"; a = math.radians(120 * k + 90); out = np.array([math.cos(a), math.sin(a), 0]); H[b] = end + R["prism"] @ (h[b] - h["prism"]); R[b] = R["prism"] @ axis_angle(np.cross([0, 0, 1], out), p.get("open", 0.))
        return R, H

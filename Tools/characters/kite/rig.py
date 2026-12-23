"""Kite's skeleton: the shared one, plus a bow that really bends. The string never gets longer: when it is drawn the limbs give way until both halves
reach the hand. Every bone only turns, none moves or grows, because that is all the game keeps of a clip."""
import numpy as np
from factory.skeleton import Skeleton, align, axis_angle

BOW = ("bow", "bow_up1", "bow_up2", "bow_lo1", "bow_lo2", "string_up", "string_lo")
def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def frame(x, up): x = unit(x); u = np.asarray(up, float); u = unit(u - x * (u @ x)); return np.stack([x, u, np.cross(x, u)], 1)

def curl(h, S, bends, spread=()):
    """Closes the free body's open hand before anything is built on it. bends: {finger 1-5: degrees of its three joints}. Finger 1 is the thumb."""
    w = h.joint(f"wrist.{S}____head"); a, b = h.joint(f"finger2-1.{S}____head"), h.joint(f"finger5-1.{S}____head"); fwd = unit((a + b) / 2 - w); across = unit(a - b); palm = np.cross(fwd, across); tip = h.joint(f"finger1-3.{S}____tail"); palm = unit(palm * np.sign(palm @ (tip - (w + a) / 2)))
    for f, angles in bends.items():
        for j, deg in enumerate(angles, 1):
            at = h.joint(f"finger{f}-{j}.{S}____head"); d = unit(h.joint(f"finger{f}-{j}.{S}____tail") - at); R = axis_angle(np.cross(d, palm) if f > 1 else np.cross(d, unit(palm - .9 * across)), deg)
            k = np.zeros(len(h.v))
            for q in range(j, 4): i, x = h.weights[f"finger{f}-{q}.{S}"]; k[i] += x
            for q in range(j, 4):
                for end in ("head", "tail"): k[h.joint_ids[f"finger{f}-{q}.{S}____{end}"]] = 1.
            k[h.joint_ids[f"finger{f}-{j}.{S}____head"]] = 0; k = k.clip(0, 1)[:, None]; h.v = h.v * (1 - k) + ((h.v - at) @ R.T + at) * k
    return dict(wrist=w, fwd=fwd, across=across, palm=palm)

def elbow(shoulder, target, l1, l2, hint):
    """Where the elbow goes when the hand must be at target. hint: which way it points."""
    d = target - shoulder; L = min(np.linalg.norm(d), (l1 + l2) * .998); x = unit(d); a = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = np.asarray(hint, float); h = unit(h - x * (h @ x)); return shoulder + x * a + h * np.sqrt(max(l1 * l1 - a * a, 0))


class Rig(Skeleton):
    """pose() also knows two words:
    _bow  = dict(hand=place of the left wrist, along=where the arrow points, up=the upper limb, elbow=hint)
    _draw = dict(pull=metres behind the resting string, elbow=hint)        the right hand holds the string
    Without _draw the right arm follows the ordinary aims, or _hand = dict(at=place, fwd=, up=, elbow=)."""
    def limbs(self, deg):
        """The bow in its own rest place, bent: (turns, places) of its bones, relative to the riser."""
        A, U, S = self.bowframe.T; R, H = {}, {}
        for side, s in (("up", 1), ("lo", -1)):
            p, pr = self.head["bow"], np.eye(3); last = "bow"
            for k, share in ((1, .45), (2, .55)):
                b = f"bow_{side}{k}"; H[b] = p + pr @ (self.head[b] - self.head[last]); R[b] = pr @ axis_angle(S, s * deg * share); p, pr, last = H[b], R[b], b
            b = f"string_{side}"; H[b] = p + pr @ (self.head[b] - self.head[last]); R[b] = pr
        return R, H

    def drawn(self, pull):
        """How far the limbs bend for this pull, and the turns of the string halves."""
        A, U, S = self.bowframe.T; nock = self.nock - A * pull; half = np.linalg.norm(self.nock - self.head["string_up"]); lo, hi = 0., 75.
        for _ in range(40):
            mid = (lo + hi) / 2; far = np.linalg.norm(self.limbs(mid)[1]["string_up"] - nock)
            lo, hi = (mid, hi) if far > half else (lo, mid)
        R, H = self.limbs((lo + hi) / 2)
        for side in ("up", "lo"): b = f"string_{side}"; d0 = R[b] @ (self.nock - self.head[b]); R[b] = align(d0, nock - H[b]) @ R[b]
        return R, nock

    def pose(self, aims, hips=(0, 0, 0)):
        aims = dict(aims or {}); bow, draw, hand = (aims.pop(k, None) for k in ("_bow", "_draw", "_hand")); R1, H1 = super().pose(aims, hips); fixed = {}
        def arm(s, wrist, turn, hint):
            u, l, w = f"upperarm_{s}", f"lowerarm_{s}", f"hand_{s}"; l1, l2 = np.linalg.norm(self.head[l] - self.head[u]), np.linalg.norm(self.head[w] - self.head[l]); e = elbow(H1[u], wrist, l1, l2, hint); Rc = R1[f"clavicle_{s}"]; fixed[u] = align(Rc @ (self.head[l] - self.head[u]), e - H1[u]) @ Rc
            r = align(fixed[u] @ (self.head[w] - self.head[l]), wrist - e) @ fixed[u]; x = unit(self.head[w] - self.head[l]); q = r.T @ turn; ang = self._twist(q, x)
            fixed[u] = fixed[u] @ axis_angle(self.head[l] - self.head[u], ang * .25); r = align(fixed[u] @ (self.head[w] - self.head[l]), wrist - e) @ fixed[u]; fixed[l] = r @ axis_angle(x, self._twist(r.T @ turn, x) * .62); fixed[w] = turn
        if bow:
            turn = frame(bow["along"], bow["up"]) @ self.bowframe[:, :3].T; arm("l", np.array(bow["hand"], float), turn, bow.get("elbow", (.3, .2, -1)))
            if draw:
                Rb, nock = self.drawn(draw["pull"]); wrist = np.array(bow["hand"], float); place = wrist + turn @ (nock - self.head["hand_l"]); tr = frame(bow["along"], bow["up"]) @ self.handframe.T; arm("r", place - tr @ (self.hook - self.head["hand_r"]), tr, draw.get("elbow", (-1, .4, .1)))
                fixed |= {b: turn @ r for b, r in Rb.items()}; rest = wrist + turn @ (self.rest - self.head["hand_l"]); fixed["arrow"] = align(tr @ self.arrow, rest - place) @ tr          # the arrow lies on the hand that holds the bow
        if hand: tr = frame(hand["fwd"], hand["up"]) @ self.handframe.T; arm("r", np.array(hand["at"], float), tr, hand.get("elbow", (-.6, .5, -1)))
        R, H = {}, {}
        for b in self.names:
            p = self.parent[b]
            if p is None: R[b], H[b] = R1[b], H1[b]; continue
            H[b] = H[p] + R[p] @ (self.head[b] - self.head[p]); R[b] = fixed[b] if b in fixed else R[p] @ R1[p].T @ R1[b]
        return R, H

    @staticmethod
    def _twist(q, x):
        """How far the turn q goes round the axis x, in degrees."""
        w = np.sqrt(max(0., 1 + np.trace(q))) / 2; v = np.array([q[2, 1] - q[1, 2], q[0, 2] - q[2, 0], q[1, 0] - q[0, 1]]) / (4 * max(w, 1e-6)); return float(np.degrees(2 * np.arctan2(v @ x, w)) + 180) % 360 - 180

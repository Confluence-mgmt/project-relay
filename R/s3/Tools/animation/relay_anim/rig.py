"""From a handful of readable controls (hips, chest, head, hands, feet) to the rotation of every bone.
Arms and legs are solved exactly, so a fist is where the clip file says it is and a planted foot cannot drift."""
import json
from pathlib import Path
import numpy as np
from .m3 import *
from .body import RIG_FILE, SET

BODY = dict(hips=3, hips_rot=3, chest_rot=3, head_rot=3, elbow_r=1, elbow_l=1, fist_r=1, fist_l=1, shrug_r=1, shrug_l=1, back_r=1, back_l=1)
FINGERS = ("index", "middle", "ring", "pinky")
NEEDED = ["root", "pelvis", "spine_01", "spine_02", "spine_03", "neck_01", "Head"] + [f"{b}_{s}" for s in "lr" for b in (
    "clavicle", "upperarm", "lowerarm", "hand", "middle_01", "thigh", "calf", "foot", "ball")]


class Rig:
    def __init__(self, path=RIG_FILE):
        raw = json.loads(Path(path).read_text())["bones"]
        self.names = [b["name"] for b in raw]; self.parent = {b["name"]: b["parent"] for b in raw}
        self.head = {b["name"]: np.array(b["head"]) for b in raw}
        h = self.head; missing = [b for b in NEEDED if b not in h]
        if missing: raise SystemExit(f"{path}: the body has no {', '.join(missing)}. Name them under [bones] in body.toml")
        # Which way the hand points comes from the rest pose itself, so arms may rest in a T, an A or anything between.
        self.hand = {s: unit(h["middle_01_"+s] - h["hand_"+s]) for s in "lr"}
        for s, sx in (("r", 1), ("l", -1)):
            arm = unit(h["hand_"+s] - h["upperarm_"+s])
            if arm[0]*sx < .3 or abs(arm[1]) > .5 or self.hand[s] @ arm < .8:
                raise SystemExit(f"{path}: arm_{s} must rest straight out or down to the side, hand in line, right side at +x")
        self.len = {s: (np.linalg.norm(h["lowerarm_"+s]-h["upperarm_"+s]), np.linalg.norm(h["hand_"+s]-h["lowerarm_"+s]),
                        np.linalg.norm(h["calf_"+s]-h["thigh_"+s]), np.linalg.norm(h["foot_"+s]-h["calf_"+s])) for s in "lr"}

    # -- pieces -------------------------------------------------------------------------------------------------
    def torso(self, c):
        """Rotations and joint positions of hips, spine, neck and head."""
        h, D, P = self.head, {}, {}
        hips, chest, head = ypr(*c["hips_rot"]), ypr(*c["chest_rot"]), ypr(*c["head_rot"])
        D["root"], P["root"] = np.eye(3), v(0, 0, 0)
        D["pelvis"], P["pelvis"] = hips, h["pelvis"] + c["hips"]
        for b, par, r in (("spine_01", "pelvis", slerp(hips, chest, .3)), ("spine_02", "spine_01", slerp(hips, chest, .7)),
                          ("spine_03", "spine_02", chest), ("neck_01", "spine_03", slerp(chest, head, .5)), ("Head", "neck_01", head)):
            D[b], P[b] = r, P[par] + D[par] @ (h[b] - h[par])
        return D, P

    def _limb(self, D, P, up, low, end, root, target, pole, flex, l1, l2, ease=None):
        """Two-bone solve. pole: where elbow or knee points. flex: which way the limb folds in the rest pose."""
        h = self.head
        to = target - root; dist = np.linalg.norm(to); stretch = dist / (l1 + l2)
        d = unit(to)
        if ease and stretch > ease:      # nearly straight limbs slow down instead of snapping straight
            dist = (l1 + l2) * (ease + (.998-ease) * (1 - np.exp(-(stretch-ease) / (.998-ease))))
        dist = min(max(dist, abs(l1 - l2) + .02), (l1 + l2) * .9995)
        pole = unit(pole - d * (pole @ d))
        a = (l1*l1 - l2*l2 + dist*dist) / (2*dist); k = np.sqrt(max(0, l1*l1 - a*a))
        mid = root + d*a + pole*k; tip = root + d*dist
        n = unit(np.cross(d, -pole))
        def turn(b, c, now):
            a0 = unit(h[c] - h[b]); n0 = unit(np.cross(a0, flex)); a1 = unit(now)
            return np.column_stack([a1, n, np.cross(a1, n)]) @ np.column_stack([a0, n0, np.cross(a0, n0)]).T
        D[up], D[low] = turn(up, low, mid - root), turn(low, end, tip - mid)
        P[up], P[low], P[end] = root, mid, tip
        return stretch

    def solve(self, c):
        """c: hips, hips_rot, chest_rot, head_rot, hand_r/l (wrist, author space), elbow, fist, shrug, foot_r/l dicts."""
        h = self.head; D, P = self.torso(c); C = D["spine_03"]; info = {}
        for s, sx in (("r", 1), ("l", -1)):
            up, low, end, cl = "upperarm_"+s, "lowerarm_"+s, "hand_"+s, "clavicle_"+s
            l1, l2, k1, k2 = self.len[s]; T = c["hand_"+s]
            P[cl] = P["spine_03"] + C @ (h[cl] - h["spine_03"]); off = h[up] - h[cl]
            # The shoulder blade slides after the fist. It gives a punch its last ten centimetres and its hunched shoulder.
            near = P[cl] + C @ off; want = C.T @ (T - near); reach = np.linalg.norm(want) / (l1 + l2)
            w = smooth(.55, 1.12, reach); wd = unit(want)
            fwd = np.clip(wd[1], -.6, 1) * 34 * w; lift = np.clip(wd[2], -.4, 1) * 22 * w + c["shrug_"+s]
            D[cl] = C @ axis((0, 0, 1), sx*fwd) @ axis((0, 1, 0), -sx*lift)
            S = P[cl] + D[cl] @ off
            e = np.radians(c["elbow_"+s]); pole = C @ v(sx*np.sin(e), -.35 - c.get("back_"+s, 0.), -np.cos(e))      # back: elbow drawn behind him, a fist chambered at the hip
            info["arm_"+s] = self._limb(D, P, up, low, end, S, T, pole, FWD, l1, l2, .93)
            tw = -sx * c["fist_"+s]; a1 = unit(P[end] - P[low])
            D[end] = axis(a1, tw) @ D[low]; D[low] = axis(a1, tw*.45) @ D[low]
            back = sx * unit(np.cross(self.hand[s], FWD))         # back of the hand in the rest pose
            for f in FINGERS:
                if f"{f}_02_{s}" not in h: continue                # fists that are always closed have no finger bones
                Rf = D[end]
                for i, deg in ((1, 72), (2, 95), (3, 60)):
                    b = f"{f}_0{i}_{s}"; Rf = Rf @ axis((0, 1, 0), sx*deg); D[b] = Rf
            Rt = D[end] @ axis(back, sx*-20) @ axis((0, 1, 0), sx*25)
            for i, deg in ((1, 0), (2, 30), (3, 45)) if f"thumb_01_{s}" in h else ():
                Rt = Rt @ axis(back, sx*deg); D[f"thumb_0{i}_{s}"] = Rt
            # legs
            up, low, end, ball = "thigh_"+s, "calf_"+s, "foot_"+s, "ball_"+s; f = c["foot_"+s]
            H = P["pelvis"] + D["pelvis"] @ (h[up] - h["pelvis"])
            F = ypr(f["yaw"], f["pitch"], f.get("roll", 0))
            B = v(f["x"], f["y"], f["z"] + h[ball][2]); A = B - F @ (h[ball] - h[end])
            knee = ypr(f["knee"], 0, 0) @ v(sx*.12, 1, .15); flat = smooth(40, 75, c["hips_rot"][1]); knee = knee*(1-flat) + (D["pelvis"] @ v(sx*.12, 1, 0))*flat      # lying on his face, knees point down
            if f["z"] > .6: d = unit(A - H); high = smooth(.6, 1., f["z"]); knee = knee*(1-high) + v(sx*.12, -d[2], d[1])*high      # a raised leg: ahead of him the knee points up, over his head it points back
            info["leg_"+s] = self._limb(D, P, up, low, end, H, A, knee, -FWD, k1, k2, None if f.get('down') else .97)
            A = P[end]; D[end] = F; P[ball] = A + F @ (h[ball] - h[end])
            D[ball] = ypr(f["yaw"], min(f["pitch"], 0) + max(f["pitch"], 0) * f.get("toe", 0.), 0)
        for b in self.names:
            p = self.parent[b]
            if b not in D: D[b] = D[p]
            if b not in P: P[b] = P[p] + D[p] @ (h[b] - h[p]) if p else h[b]
        info["knuckles_r"], info["knuckles_l"] = (P["hand_"+s] + D["hand_"+s] @ self.hand[s]*SET.get("knuckles", .13) for s in "rl")
        return dict(D=D, P=P, info=info)

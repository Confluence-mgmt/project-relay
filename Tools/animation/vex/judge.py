"""What must be true of Vex's moves. The workshop's own checks (feet, limbs, jumps, loops, last pose) and what only he has: two blades.
A blade is a bent row of points from the hand to its tip."""
import numpy as np
import motion as M
from motion import checks, v, unit

TIP, RATE = 75., 8                       # metres a second a point may do at most. Samples a tick
ARC = [(q, .15*np.sin(np.pi*q)) for q in np.linspace(.10, 1, 10)]          # along the way from hand to tip, and how far the blade bows out on its back

def blade(f, s):
    """The middle of the blade in one pose, from the guard to the point."""
    H = M.HOLD[s]; p, e = unit(np.array(H["point"])), unit(np.array(H["edge"])); e = unit(e - p*(e @ p)); return f["P"]["blade_"+s] + np.array([p*a*H["long"] - e*b*H["long"] for a, b in ARC]) @ f["D"]["blade_"+s].T

def near(P, A, B):
    """How far points are from the line A to B."""
    q = np.clip((P-A) @ (B-A) / ((B-A) @ (B-A)), 0, 1)[:, None]; return np.linalg.norm(P - A - (B-A)*q, axis=1)

def crossing(f):
    """How deep a blade is in his own body, in metres, and in what."""
    P, D = f["P"], f["D"]; out = []; skull = P["Head"] + D["Head"] @ v(0, .01, .10)
    for s in "rl":
        X = blade(f, s); out.append((f"blade_{s} in his head", .15 - np.linalg.norm(X - skull, axis=1).min())); out.append((f"blade_{s} in his chest", .13 - near(X, P["pelvis"], P["spine_03"]).min()))
        for t in "rl":
            out.append((f"blade_{s} in thigh_{t}", .070 - near(X, P["thigh_"+t], P["calf_"+t]).min())); out.append((f"blade_{s} in calf_{t}", .050 - near(X, P["calf_"+t], P["foot_"+t]).min()))
            if t != s: out.append((f"blade_{s} in arm_{t}", .045 - near(X, P["lowerarm_"+t], P["hand_"+t]).min()))
    return out

def run(clip):
    bad, notes = checks.run(clip); skid = clip.src.get("skid"); T = [i/RATE for i in range(clip.ticks*RATE+1)]; F = [clip.pose(t) for t in T]
    if skid: bad = [x for x in bad if "slides" not in x or not skid[0] <= float(x.split("tick ")[-1]) <= skid[1]]
    worst = max(max(f["info"]["grip_r"], f["info"]["grip_l"]) for f in F)
    for t, f in zip(T, F):
        for s in "rl":
            if f["info"]["grip_"+s] > M.GRIP: bad.append(f"the handle lies {f['info']['grip_'+s]:.0f} degrees askew in fist_{s} at tick {t:g}")
            low = blade(f, s)[:, 2].min()
            if low < -.03 and not clip.src.get("down"): bad.append(f"blade_{s} is {-low:.2f} m in the ground at tick {t:g}")
        for what, deep in crossing(f):
            if deep > 0: bad.append(f"{what}, {deep*100:.0f} cm, at tick {t:g}")
    fast = 0.
    for s in "rl":
        p = np.array([f["info"]["point_"+s] for f in F]); sp = np.linalg.norm(np.diff(p, axis=0), axis=1)*RATE*30; i = int(np.argmax(sp)); fast = max(fast, sp[i])
        if sp[i] > TIP: bad.append(f"the point of blade_{s} jumps at {sp[i]:.0f} m/s, tick {T[i]:g}")
    seen, out = set(), []
    for x in bad:
        k = "".join(c for c in x if not c.isdigit() and c not in ".-")
        if k not in seen: seen.add(k); out.append(x)
    return out, notes + f", point {fast:.0f} m/s, grip {worst:.0f}"

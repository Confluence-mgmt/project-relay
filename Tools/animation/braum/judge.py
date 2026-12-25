"""What must be true of Braum's moves. The workshop's own checks (feet, limbs, jumps, loops, last pose) and what only he has: axe and shield."""
import math
import numpy as np
import motion as M
from motion import checks, v, angle, unit

TIP, SPIN, RATE = 75., 1800., 8                       # metres a second the blade may do at most. Samples a tick

def slides(clip):
    """The furthest a foot drifts while its ball is on the ground, in metres. A braking skid the clip names, skid = [from, to], is not counted."""
    a, b = clip.src.get("skid", [1e9, 1e9]); worst = (0., 0.)
    for s in "rl":
        start = None
        for i in range(clip.ticks*4+1):
            t = i/4; p = clip.pose(t)["P"]["ball_"+s] + clip.where(t)
            if p[2] - M.RIG.head["ball_"+s][2] >= checks.TOUCH or a <= t <= b: start = None; continue
            start = p if start is None else start; worst = max(worst, (float(np.linalg.norm((p-start)[:2])), t))
    return worst

# the axe as points: along the haft and out to the edge, metres from the grip. The shield as a bent plate, the helm as a ball
AXE = np.array([(t, 0.) for t in np.arange(-.40, 1.0, .10)] + [(.60, .36), (.40, .30), (.80, .30), (.28, .20), (.92, .20), (.60, .20), (.60, -.18)])
HELM = np.array([(0, .19, 0), (0, .17, .09), (0, .10, .16), (0, -.10, .17), (.16, .02, 0), (-.16, .02, 0)]) + [0, .02, .13]
def crossing(f):
    """How deep the axe is in the shield, the axe in the helm, and how far the helm comes through the front of the shield, in metres. Nothing below zero."""
    hold = {k: unit(np.array(M.HOLD[k])) for k in ("haft", "edge", "out", "up")}; D, P = f["D"], f["P"]
    def on_shield(X): q = (X - P["shield"]) @ D["shield"]; x, u, o = q @ np.cross(hold["up"], hold["out"]), q @ hold["up"], q @ hold["out"] - .058; return (np.abs(x) < .38) & (np.abs(u) < .58), o + .58*x*x          # inside its outline, and how far in front of its bent face
    A = P["axe"] + (AXE[:, :1]*hold["haft"] + AXE[:, 1:]*hold["edge"]) @ D["axe"].T; H = P["Head"] + HELM @ D["Head"].T; (ia, oa), (ih, oh) = on_shield(A), on_shield(H)
    return np.where(ia, .045 - np.abs(oa), -1).max(), .19 - np.linalg.norm(A - P["Head"] - D["Head"] @ v(0, .02, .13), axis=1).min(), np.where(ih & (oh < .40), oh + .02, -1).max()

def run(clip):
    bad, notes = checks.run(clip); far, when = slides(clip); bad = [x for x in bad if "slides" not in x or "skid" not in clip.src]
    if "skid" in clip.src and far > checks.SLIDE: bad.append(f"a foot slides {far*100:.1f} cm outside its skid at tick {when:g}")
    notes = notes.replace(notes.split(",")[0], f"slide {far*100:.1f} cm"); n = clip.ticks*RATE; T = [i/RATE for i in range(n+1)]; F = [clip.pose(t) for t in T]; hold = [f["info"]["grip_r"] for f in F]; worst = int(np.argmax(hold))
    if hold[worst] > M.GRIP: bad.append(f"the haft lies {hold[worst]:.0f} degrees askew in the fist at tick {T[worst]:g}")
    p = np.array([f["info"]["blade"] for f in F]); s = np.linalg.norm(np.diff(p, axis=0), axis=1)*RATE*30; i = int(np.argmax(s)) if len(s) else 0
    if s[i] > TIP: bad.append(f"the blade jumps at {s[i]:.0f} m/s, tick {T[i]:g}")
    turn = [angle(a["D"]["shield"].T @ b["D"]["shield"])*RATE*30 for a, b in zip(F, F[1:])]; j = int(np.argmax(turn))
    if turn[j] > SPIN: bad.append(f"the shield whips round at {turn[j]:.0f} degrees a second, tick {T[j]:g}")
    low = p[:, 2].min()
    if low < -.12: bad.append(f"the blade is {-low:.2f} m in the ground at tick {T[int(p[:, 2].argmin())]:g}")
    X = np.array([crossing(f) for f in F])
    for k, what in enumerate(("the axe is {} cm inside the shield", "the axe is {} cm inside the helm", "the helm is {} cm through the shield")):
        if X[:, k].max() > 0: bad.append(what.format(round(X[:, k].max()*100)) + f" at tick {T[int(X[:, k].argmax())]:g}")
    for t, f in zip(T, F):
        for b, name in (("Head", "his head"), ("pelvis", "his hips")):           # nothing he holds goes through him
            q = f["P"][b] + (f["D"]["Head"] @ v(0, 0, .12) if b == "Head" else 0); far = np.linalg.norm(f["info"]["blade"] - q)
            if far < .24: bad.append(f"the blade goes through {name} at tick {t:g}"); break
    seen, out = set(), []
    for x in bad:
        k = "".join(c for c in x if not c.isdigit())
        if k not in seen: seen.add(k); out.append(x)
    return out, notes + f", blade {s.max() if len(s) else 0:.0f} m/s, grip {hold[worst]:.0f}"

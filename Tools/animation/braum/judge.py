"""What must be true of Braum's moves. The workshop's own checks (feet, limbs, jumps, loops, last pose) and what only he has: axe and shield."""
import math
import numpy as np
import motion as M
from motion import checks, v, angle, unit

TIP, RATE = 75., 8                       # metres a second the blade may do at most. Samples a tick

def run(clip):
    bad, notes = checks.run(clip); n = clip.ticks*RATE; T = [i/RATE for i in range(n+1)]; F = [clip.pose(t) for t in T]; hold = [max(f["info"]["grip_r"], f["info"]["grip_l"]*0) for f in F]; worst = int(np.argmax(hold))
    if hold[worst] > M.GRIP: bad.append(f"the haft lies {hold[worst]:.0f} degrees askew in the fist at tick {T[worst]:g}")
    p = np.array([f["info"]["blade"] for f in F]); s = np.linalg.norm(np.diff(p, axis=0), axis=1)*RATE*30; i = int(np.argmax(s)) if len(s) else 0
    if s[i] > TIP: bad.append(f"the blade jumps at {s[i]:.0f} m/s, tick {T[i]:g}")
    low = p[:, 2].min()
    if low < -.12: bad.append(f"the blade is {-low:.2f} m in the ground at tick {T[int(p[:, 2].argmin())]:g}")
    for t, f in zip(T, F):
        for b, name in (("Head", "his head"), ("pelvis", "his hips")):           # nothing he holds goes through him
            q = f["P"][b] + (f["D"]["Head"] @ v(0, 0, .12) if b == "Head" else 0); far = np.linalg.norm(f["info"]["blade"] - q)
            if far < .24: bad.append(f"the blade goes through {name} at tick {t:g}"); break
    seen, out = set(), []
    for x in bad:
        k = "".join(c for c in x if not c.isdigit())
        if k not in seen: seen.add(k); out.append(x)
    return out, notes + f", blade {s.max() if len(s) else 0:.0f} m/s, grip {hold[worst]:.0f}"

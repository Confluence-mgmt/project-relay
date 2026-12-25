"""What must be true of Mira's moves. The workshop's own checks (feet, limbs, jumps, loops, last pose) and what only she has: staff, bell and beads."""
import numpy as np
import motion as M
from motion import RIG, checks, v, unit

RATE, GRIP, RING, BEAD = 4, 55., 60., 34.           # samples a tick, degrees the staff may lie askew in her fist, metres a second the ring and a bead may do

def apart(a, b, c, d, n=11):
    """The shortest way between two straight pieces, near enough."""
    s = np.linspace(0, 1, n)[:, None]; X, Y = a + (b-a)*s, c + (d-c)*s; return float(np.linalg.norm(X[:, None] - Y[None], axis=2).min())
def solid(f):
    """Her body as thick lines: (name, from, to, radius)."""
    P, D = f["P"], f["D"]; head = P["Head"] + D["Head"] @ v(0, .0, .12); return [("the belly", P["pelvis"], P["spine_02"], .125), ("the chest", P["spine_02"], P["neck_01"], .130), ("the head", head, head + D["Head"] @ v(0, -.10, .08), .125)] + [(w, P[a+s], P[b+s], r) for s in "rl" for w, a, b, r in (("a thigh", "thigh_", "calf_", .075), ("a shin", "calf_", "foot_", .06))]
def rim(f):
    """Twelve points on the ring of the staff."""
    g = RIG.g; S = f["D"]["staff"]; up, side = S @ unit(g["along"]), S @ np.cross(unit(g["along"]), unit(g["face"])); a = np.linspace(0, 2*np.pi, 12, endpoint=False); return f["info"]["ring"] + np.outer(np.cos(a), up)*.275 + np.outer(np.sin(a), side)*.275
def crossing(f):
    """What goes through what: (words, how deep in metres). Nothing above zero."""
    P, I = f["P"], f["info"]; S = solid(f); neck = I["ring"] - unit(I["ring"] - I["foot"])*.275; R = rim(f); out = [(f"the staff goes through {n}", r + .018 - apart(I["foot"], neck, c, d)) for n, c, d, r in S]
    for n, c, d, r in S:
        s = np.linspace(0, 1, 9)[:, None]; L = c + (d-c)*s; out.append((f"the ring goes through {n}", r + .035 - float(np.linalg.norm(R[:, None] - L[None], axis=2).min()))); out.append((f"a bead goes through {n}", r + .05 - float(np.linalg.norm(I["beads"][:, None] - L[None], axis=2).min())))
    for n, c, d, r in S[:3]: A, E, H = P["upperarm_l"], P["lowerarm_l"], P["hand_l"]; out.append((f"her left forearm goes through {n}", r + .025 - apart(E + (H-E)*.2, H, c, d)))
    return out

def run(clip):
    bad, notes = checks.run(clip); n = clip.ticks*RATE; T = [i/RATE for i in range(n+1)]; F = [clip.pose(t) for t in T]; grip = [f["info"]["grip"] for f in F]; w = int(np.argmax(grip)); down = clip.src.get("ends") == "fallen"
    if clip.loop: bad = [x for x in bad if "bead_" not in x]              # a bead carried once round: measured below, in the world
    if grip[w] > GRIP: bad.append(f"the staff lies {grip[w]:.0f} degrees askew in her fist at tick {T[w]:g}")
    for t, f in zip(T, F):
        I = f["info"]; low = min(I["foot"][2], rim(f)[:, 2].min())
        if low < -.035: bad.append(f"the staff is {-low*100:.0f} cm in the ground at tick {t:g}")
        if I["beads"][:, 2].min() < .05: bad.append(f"a bead is in the ground at tick {t:g}")
        if (not down or t < clip.src.get("lets_go", 1e9)) and t >= clip.src.get("seen_from", 0):          # the walking legs of the bolt are only shown from its release on
            for what, deep in crossing(f):
                if deep > 0: bad.append(f"{what}, {deep*100:.0f} cm at tick {t:g}")
    fast = lambda k: np.linalg.norm(np.diff(np.array([f["info"][k] for f in F]), axis=0), axis=-1)*RATE*30; r, b = fast("ring"), fast("beads").max(1); lim = clip.src.get("limits", {})
    if r.max() > lim.get("ring", RING): bad.append(f"the ring jumps at {r.max():.0f} m/s, tick {T[int(r.argmax())]:g}")
    if b.max() > lim.get("bead", BEAD): bad.append(f"a bead jumps at {b.max():.0f} m/s, tick {T[int(b.argmax())]:g}")
    if clip.loop and np.linalg.norm(F[0]["info"]["beads"] - F[-1]["info"]["beads"], axis=1).max() > .01: bad.append("the beads do not come home over the seam of the loop")
    seen, out = set(), []
    for x in bad:
        k = "".join(c for c in x if not c.isdigit() and c not in ".-")
        if k not in seen: seen.add(k); out.append(x)
    return out, notes + f", grip {grip[w]:.0f}, ring {r.max():.0f} m/s, bead {b.max():.0f} m/s"

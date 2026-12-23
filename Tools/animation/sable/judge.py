"""What must be true of Sable's moves. The workshop's own checks (feet, limbs, jumps, loops, last pose) and what only she has: the prism, and hands that stay out of her body."""
import numpy as np
from motion import RIG, checks, v

RATE, PRISM_SPEED, PRISM_TURN = 4, 22., 70.          # samples a tick, metres a second, degrees in a quarter of a tick
def apart(a, b, c, d, n=9):
    """The shortest way between two straight pieces, near enough."""
    s = np.linspace(0, 1, n)[:, None]; X, Y = a+(b-a)*s, c+(d-c)*s; return float(np.linalg.norm(X[:, None]-Y[None], axis=2).min())
def solid(f):
    """Her body as thick lines: (name, from, to, radius)."""
    P, D = f["P"], f["D"]; head = P["Head"]+D["Head"] @ v(0, .02, .11); return [("the belly", P["pelvis"], P["spine_02"], .115), ("the chest", P["spine_02"], P["spine_03"]+(P["neck_01"]-P["spine_03"])*.5, .125), ("the head", head, head+v(0, 0, .02), .16)]
def crossing(f):
    """What goes through what: (words, how deep in metres). Nothing above zero."""
    P = f["P"]; S = solid(f); T = f["D"]["prism"]; a, b = P["prism"]+T @ v(0, 0, -.33), P["prism"]+T @ v(0, 0, .34); fat = .10+.30*np.sin(np.radians(max(f["info"]["open"], 0))); out = [(f"the prism goes through {n}", r+fat-apart(a, b, c, d)) for n, c, d, r in S]
    for s, side in (("r", "right"), ("l", "left")):
        A, E, H, K = P["upperarm_"+s], P["lowerarm_"+s], P["hand_"+s], P["middle_01_"+s]; out.append((f"the prism goes through her {side} hand", .10+.045-apart(a, b, H, K)))
        for n, c, d, r in S: out.append((f"her {side} forearm goes through {n}", r+.035-apart(E+(H-E)*.15, K, c, d))); out.append((f"her {side} upper arm goes through {n}", r-.015-apart(A+(E-A)*.65, E, c, d)))
    return out
def slides(clip):
    """The furthest a foot drifts while its ball is on the ground, in metres, with the ground she covers."""
    worst = (0., 0.)
    for s in "rl":
        start = None
        for i in range(clip.ticks*RATE+1):
            p = clip.pose(i/RATE)["P"]["ball_"+s]+clip.where(i/RATE)
            if p[2]-RIG.head["ball_"+s][2] >= checks.TOUCH: start = None; continue
            start = p if start is None else start; worst = max(worst, (float(np.linalg.norm((p-start)[:2])), i/RATE))
    return worst

def run(clip):
    bad, notes = checks.run(clip); T = [i/RATE for i in range(clip.ticks*RATE+1)]; F = [clip.pose(t) for t in T]; down = clip.src.get("down", 1e9); far, when = slides(clip)
    if far > checks.SLIDE and not any("slides" in x for x in bad): bad.append(f"a foot slides {far*100:.1f} cm at tick {when:g}")
    for t, f in zip(T, F):
        if f["info"]["reach_prism"] > 1.0: bad.append(f"the prism is asked {f['info']['reach_prism']*100:.0f}% of the way it can float at tick {t:g}")
        low = min((f["P"]["prism"]+f["D"]["prism"] @ v(0, 0, z))[2] for z in (-.35, .36))
        if low < (.0 if t < down else -.02): bad.append(f"the prism is {-low*100:.0f} cm in the ground at tick {t:g}")
        for what, deep in crossing(f):
            if deep > 0 and t < down: bad.append(f"{what}, {deep*100:.0f} cm at tick {t:g}")
    P = np.array([f["P"]["prism"] for f in F]); s = np.linalg.norm(np.diff(P, axis=0), axis=1)*RATE*30; i = int(np.argmax(s)); turn = [checks.angle(a["D"]["prism"].T @ b["D"]["prism"]) for a, b in zip(F, F[1:])]; k = int(np.argmax(turn))
    if s[i] > clip.src.get("limits", {}).get("prism", PRISM_SPEED): bad.append(f"the prism jumps at {s[i]:.0f} m/s, tick {T[i]:g}")
    if turn[k] > PRISM_TURN: bad.append(f"the prism turns {turn[k]:.0f} degrees in a quarter tick at {T[k]:g}")
    seen, out = {}, []
    for x in bad:
        q = "".join(c for c in x if not c.isdigit() and c not in ".-")
        if q not in seen: seen[q] = 1; out.append(x)
    return out, notes+f", prism {s[i]:.0f} m/s"

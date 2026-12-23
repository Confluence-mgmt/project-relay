"""What must be true of Kite's moves. The workshop's own checks (feet, limbs, jumps, loops, last pose) and what only she has: bow, string, arrow."""
import numpy as np
import motion as M
from motion import RIG, checks, v, unit

RATE, WRIST, TIP = 4, 78., 60.           # samples a tick, degrees a wrist may bend, metres a second the end of a limb may do
def slides(clip):
    """The furthest a foot drifts while its ball is on the ground, in metres, with the ground she covers. A braking skid the clip names, skid = [from, to], is not counted."""
    a, b = clip.src.get("skid", [1e9, 1e9]); worst = (0., 0.)
    for s in "rl":
        start = None
        for i in range(clip.ticks*RATE+1):
            t = i/RATE; p = clip.pose(t)["P"]["ball_"+s] + clip.where(t)
            if p[2] - RIG.head["ball_"+s][2] >= checks.TOUCH or a <= t <= b: start = None; continue
            start = p if start is None else start; worst = max(worst, (float(np.linalg.norm((p-start)[:2])), t))
    return worst

def apart(a, b, c, d, n=9):
    """The shortest way between two straight pieces, near enough."""
    s = np.linspace(0, 1, n)[:, None]; X, Y = a + (b-a)*s, c + (d-c)*s; return float(np.linalg.norm(X[:, None] - Y[None], axis=2).min())
def solid(f):
    """Her body as thick lines: (name, from, to, radius)."""
    P, D = f["P"], f["D"]; head = P["Head"] + D["Head"] @ v(0, .02, .11); return [("the belly", P["pelvis"], P["spine_02"], .115), ("the chest", P["spine_02"], P["spine_03"] + (P["neck_01"]-P["spine_03"])*.5, .115), ("the head", head, head + v(0, 0, .02), .135)] + [(w, P[a+s], P[b+s], r) for s in "rl" for w, a, b, r in (("a thigh", "thigh_", "calf_", .070), ("a shin", "calf_", "foot_", .055))]
def crossing(f, arrow=True):
    """What goes through what: (words, how deep in metres). Nothing above zero."""
    P = f["P"]; bones = [("bow", "bow_up1"), ("bow_up1", "bow_up2"), ("bow_up2", "string_up"), ("bow", "bow_lo1"), ("bow_lo1", "bow_lo2"), ("bow_lo2", "string_lo")]; S = solid(f); out = [(f"the bow goes through {n}", r + .012 - min(apart(P[a], P[b], c, d) for a, b in bones)) for n, c, d, r in S]
    if arrow: out += [(f"the arrow goes through {n}", r - .035 - apart(P["arrow"], f["info"]["tip"], c, d)) for n, c, d, r in S if n != "the head"]
    for s, side in (("r", "right"), ("l", "left")):
        A, E, H = P["upperarm_"+s], P["lowerarm_"+s], P["hand_"+s]
        for n, c, d, r in S[:3]: out.append((f"her {side} forearm goes through {n}", r + .030 - apart(E + (H-E)*.15, H, c, d))); out.append((f"her {side} upper arm goes through {n}", r + .005 - apart(A + (E-A)*.6, E, c, d)))
    return out

def run(clip):
    bad, notes = checks.run(clip); far, when = slides(clip); bad = [x for x in bad if "slides" not in x or "skid" not in clip.src]
    if "skid" in clip.src and far > checks.SLIDE: bad.append(f"a foot slides {far*100:.1f} cm outside its skid at tick {when:g}")
    notes = notes.replace(notes.split(",")[0], f"slide {far*100:.1f} cm"); T = [i/RATE for i in range(clip.ticks*RATE+1)]; F = [clip.pose(t) for t in T]; ctl = [clip.controls(t) for t in T]; wrist = [max(f["info"]["wrist_r"], f["info"]["wrist_l"]) for f in F]; w = int(np.argmax(wrist))
    if wrist[w] > WRIST: bad.append(f"a wrist bends {wrist[w]:.0f} degrees at tick {T[w]:g}")
    for t, f, c in zip(T, F, ctl):
        if f["info"]["string"] > .012: bad.append(f"the string does not meet at one point, {f['info']['string']*100:.1f} cm at tick {t:g}")
        if f["info"]["off"] > .025: bad.append(f"her fingers are {f['info']['off']*100:.1f} cm beside the string at tick {t:g}")
        if clip.air is None:
            low = min(f["P"][b][2] for b in ("string_up", "string_lo", "bow_up2", "bow_lo2"))
            if low < .02 and "down" not in clip.src: bad.append(f"the bow is {-low*100:.0f} cm in the ground at tick {t:g}")
        for what, deep in crossing(f, clip.arrow(t)):
            if deep > 0: bad.append(f"{what}, {deep*100:.0f} cm at tick {t:g}")
    tips = np.array([[f["P"]["string_up"], f["P"]["string_lo"]] for f in F]); s = np.linalg.norm(np.diff(tips, axis=0), axis=2).max(1)*RATE*30; i = int(np.argmax(s))
    if s[i] > clip.src.get("limits", {}).get("tip", TIP): bad.append(f"the bow jumps at {s[i]:.0f} m/s, tick {T[i]:g}")
    seen, out = {}, []
    for x in bad:
        k = "".join(c for c in x if not c.isdigit() and c not in ".-")
        if k not in seen: seen[k] = 1; out.append(x)
    return out, notes + f", wrist {wrist[w]:.0f}, bow {s[i]:.0f} m/s"

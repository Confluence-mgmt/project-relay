"""What an eye may miss. Everything is measured on the finished bones, not on the clip file."""
import re
import numpy as np
from .m3 import *
from .clip import RIG

SLIDE = .013        # metres a foot may drift while its ball is on the ground
TOUCH = .02         # the ball counts as on the ground below this height, whatever the clip file says
FULL = .03          # a fist has arrived once it is this close to its furthest reach
EARLY = LATE = .25  # ticks the arrival may differ from the hit
RATE = 4            # samples per tick
LIMIT = dict(elbow=(8, 150), knee=(3, 160), twist=80, neck=85, wrist=35)
SPEED = dict(hand=48., foot=17., Head=16., pelvis=11.)      # metres a second in the hero's own space. Real punches are about 10, drawn ones faster.
                                                          # Set just above the fastest move meant to be there, so a one-frame jump stands out
STEP = dict(limb=50., spine=28.)                           # degrees a bone may turn in a quarter of a tick


def bend(P, a, b, c): return 180 - np.degrees(np.arccos(np.clip(unit(P[a]-P[b]) @ unit(P[c]-P[b]), -1, 1)))


def run(clip):
    n = clip.ticks*RATE; T = [i/RATE for i in range(n+1)]; ctl = [clip.controls(t) for t in T]; F = [clip.lift(RIG.solve(c), t) for c, t in zip(ctl, T)]; bad = []
    root = [clip.where(t) for t in T]; worst = dict(slide=0., stretch=0., speed=0., twist=0.)
    # feet: while a foot is down, the ball stays put on the ground and nothing goes under it
    for s in "rl":
        start = None
        for i, t in enumerate(T):
            p = F[i]["P"]["ball_"+s] + root[i]; f = ctl[i]["foot_"+s]
            if p[2] - RIG.head["ball_"+s][2] < TOUCH:
                key = 0
                if start is None: start = (key, p, t)
                d = float(np.linalg.norm((p - start[1])[:2])); worst["slide"] = max(worst["slide"], d)
                if d > SLIDE: bad.append(f"foot_{s} slides {d*100:.1f} cm at tick {t:g}"); start = (key, p, t)
            else: start = None
            low = min(F[i]["P"]["ball_"+s][2] - RIG.head["ball_"+s][2], (F[i]["P"]["foot_"+s] + F[i]["D"]["foot_"+s] @ v(0, -.05, -.086))[2])
            if low < -.02: bad.append(f"foot_{s} is {-low*100:.1f} cm under the ground at tick {t:g}")
    # limbs: reach, bend and twist
    for t, f in zip(T, F):
        P, D, info = f["P"], f["D"], f["info"]
        for s in "rl":
            for limb in ("arm_", "leg_"):
                worst["stretch"] = max(worst["stretch"], info[limb+s])
                down = limb == "leg_" and ctl[T.index(t)]["foot_"+s]["down"]
                if info[limb+s] > (1.0 if down else 1.15): bad.append(f"{limb}{s} is asked to reach {info[limb+s]*100:.0f}% of its length at tick {t:g}")
            for nm, a, b, c, lim in (("elbow", "upperarm_", "lowerarm_", "hand_", LIMIT["elbow"]), ("knee", "thigh_", "calf_", "foot_", LIMIT["knee"])):
                x = bend(P, a+s, b+s, c+s)
                if not lim[0]-8 <= x <= lim[1]: bad.append(f"{nm}_{s} bends {x:.0f} degrees at tick {t:g}")
            fwd = D["foot_"+s] @ FWD; ahead = D["pelvis"] @ FWD; side = P["calf_"+s] - (P["thigh_"+s] + P["foot_"+s])/2
            if ctl[T.index(t)]["foot_"+s]["z"] < .6 and np.linalg.norm(side) > .06 and unit(side) @ unit(ahead + v(*fwd[:2], 0)) < -.1: bad.append(f"knee_{s} points backwards at tick {t:g}")
        tw = angle(D["pelvis"].T @ D["spine_03"]); worst["twist"] = max(worst["twist"], tw)
        if tw > LIMIT["twist"]: bad.append(f"spine twists {tw:.0f} degrees at tick {t:g}")
        if angle(D["spine_03"].T @ D["Head"]) > LIMIT["neck"]: bad.append(f"neck twists {angle(D['spine_03'].T @ D['Head']):.0f} degrees at tick {t:g}")
        gap = np.linalg.norm(P["foot_r"] - P["foot_l"]); kn = np.linalg.norm(P["calf_r"] - P["calf_l"])
        if gap < .07 or kn < .07: bad.append(f"the legs go through each other at tick {t:g}")
    # pops: too fast between two samples, or a sudden change that starts and stops at once
    pairs = list(zip(F, F[1:])); top_of = {**SPEED, **clip.src.get("limits", {})}          # a clip that is meant to be faster says so itself
    for i, (a, b) in enumerate(pairs):
        for bone, top in (("hand_r", top_of["hand"]), ("hand_l", top_of["hand"]), ("foot_r", top_of["foot"]), ("foot_l", top_of["foot"]), ("Head", top_of["Head"]), ("pelvis", top_of["pelvis"])):
            sp = np.linalg.norm(b["P"][bone] - a["P"][bone])*RATE*30
            if bone.startswith("hand"): worst["speed"] = max(worst["speed"], sp)
            if sp > top: bad.append(f"{bone} jumps at {sp:.0f} m/s, tick {T[i]:g}")
        for bone in ("pelvis", "spine_03", "Head", "upperarm_r", "upperarm_l", "thigh_r", "thigh_l", "calf_r", "calf_l"):
            d = angle(a["D"][bone].T @ b["D"][bone]); top = STEP["limb" if bone[-2:] in ("_r", "_l") else "spine"]
            if d > top: bad.append(f"{bone} turns {d:.0f} degrees in a quarter tick at {T[i]:g}")
    # a jump: one step much larger than the steps on both sides of it. A fast move builds up, a jump does not
    for bone in ("pelvis", "spine_03", "Head", "upperarm_r", "upperarm_l", "lowerarm_r", "lowerarm_l", "thigh_r", "thigh_l", "calf_r", "calf_l", "foot_r", "foot_l"):
        s = [angle(a["D"][bone].T @ b["D"][bone]) for a, b in pairs]
        for i in range(1, len(s)-1):
            if s[i] > 9 and s[i] > 2.4*max(s[i-1], s[i+1]): bad.append(f"{bone} jumps {s[i]:.0f} degrees at tick {T[i]:g}")
    # loop: same pose and same speed over the seam
    if clip.loop:
        for b in RIG.names:
            if angle(F[0]["D"][b].T @ F[-1]["D"][b]) > .5: bad.append(f"loop does not close: {b}")
            v0, v1 = F[1]["P"][b]-F[0]["P"][b], F[-1]["P"][b]-F[-2]["P"][b]
            if np.linalg.norm(v0 - v1) > .035: bad.append(f"loop has a kink at {b}")
    # hits: each fist is furthest forward on its own tick, arrives fast, and really reaches out
    report = []
    for h, s in zip(clip.hits, clip.src.get("hands", [])):
        reach = [f["info"]["knuckles_"+s][1] for f in F]
        speed = max((reach[i+1]-reach[i])*RATE*30 for i in range(int((h-2.5)*RATE), int(h*RATE)))
        report.append(f"{h}:{speed:.0f}m/s")
        at = reach[int(h*RATE)]; fine = np.arange(h-3, h+3.01, .05); far = [clip.pose(t)["info"]["knuckles_"+s][1] for t in fine]
        first = float(fine[np.argmax(np.array(far) >= max(far) - FULL)])
        if not h - EARLY - .001 <= first <= h + LATE + .001: bad.append(f"hit {h}: the fist arrives at tick {first:.2f}")
        if speed < 7: bad.append(f"hit {h}: arrives at only {speed:.1f} m/s")
        if at < .75: bad.append(f"hit {h}: reaches only {at:.2f} m")
        other = F[int(h*RATE)]["info"]["knuckles_"+("l" if s == "r" else "r")][1]
        if at - other < .55: bad.append(f"hit {h}: the other fist is not pulled back")
    # a kick that strikes the ground: high over his head before, and down on its tick
    if "strike" in clip.src:
        k = clip.src["strike"]; heel = [f["P"]["foot_r"][2] for f in F]; low = RIG.head["foot_r"][2]
        if heel[int(k*RATE)] > low + .12: bad.append(f"strike {k}: the heel is still {heel[int(k*RATE)] - low:.2f} m up")
        if max(heel[int((k-4.5)*RATE):int(k*RATE)]) < 2.5: bad.append(f"strike {k}: the leg was never up")
    # the end: a move must hand over in its guard pose, or the next move starts with a twitch. Death and victory end in their own
    last = clip.src.get("ends", "guard")
    if not clip.loop and last in clip.src["poses"]:
        end, want = clip.body.at(clip.ticks), clip.src["poses"][last]
        for k in ("hips", "hips_rot", "chest_rot", "head_rot", "guard_r", "guard_l", "elbow_r", "elbow_l"):
            if k not in want and k.startswith("guard"): continue
            off = float(np.max(np.abs(np.asarray(end[k.replace("guard", "hand")]) - np.asarray(want.get(k, 0), float)))); near = 2. if "rot" in k or "elbow" in k else .01
            if off > near: bad.append(f"the last pose is not guard: {k} is off by {off:.2f}")
    seen, first = set(), []             # say each fault once, with its first moment
    for x in bad:
        what = re.sub(r"[-\d.]+", "#", x)
        if what not in seen: seen.add(what); first.append(x)
    bad = first
    return bad, f"slide {worst['slide']*100:.1f} cm, reach {worst['stretch']*100:.0f}%, twist {worst['twist']:.0f}, fist {worst['speed']:.0f} m/s " + " ".join(report)

"""The Smith and the three camps. Their blows land on the tick the rules name, and what comes before is as long as the rules let a hero see it."""
import math
import numpy as np
from motion import SUB, blend, crumble, play, rules, step, ticks
from minions import add, walk

R = rules()

# ---- camps --------------------------------------------------------------------------------------------------------------------------
LOW = dict(at=(0, .10, -.20), pelvis=(-4, 0, 0), chest=(6, 0, 0), neck=(26, 0, 0), head=(6, 0, 0))
FANG = dict(ready=dict(at=(0, 0, -.04), neck=(8, 0, 0), head=(-6, 0, 0), jaw=(6, 0, 0), tail=(-14, 0, 0)), wait=dict(at=(0, 0, -.07), neck=(14, 0, 6), head=(-10, 0, 0), jaw=(14, 0, 0), tail=(-6, 0, 10)))
FANG["crouch"] = dict(at=(0, .30, -.24), pelvis=(-8, 0, 0), chest=(4, 0, 0), neck=(-22, 0, 0), head=(20, 0, 0), jaw=(34, 0, 0), tail=(-40, 0, 0))
FANG["leap"] = dict(at=(0, -.62, .10), pelvis=(-10, 0, 0), chest=(-6, 0, 0), neck=(-8, 0, 0), head=(-14, 0, 0), jaw=(52, 0, 0), tail=(24, 0, 0), feet=dict(fl=(0, -.95, .38, 0), fr=(0, -.90, .30, 0), bl=(0, -.10, .10, 45), br=(0, -.20, .06, 45)))
FANG["bite"] = dict(at=(0, -1.06, -.12), pelvis=(10, 0, 0), chest=(8, 0, 0), neck=(20, 0, -10), head=(16, 0, -12), jaw=(-2, 0, 0), tail=(10, 0, 0), feet=dict(fl=(0, -1.05, 0), fr=(0, -.95, 0), bl=(0, -.55, 0, 15), br=(0, -.70, 0, 15)))
SHELL = dict(ready=dict(neck=(0, 0, 0)), wait=dict(at=(0, 0, -.03), neck=(8, 0, 8), head=(0, 0, 8)))
SHELL["rear"] = dict(at=(0, .16, .12), pelvis=(-30, 0, 0), neck=(-18, 0, 0), head=(24, 0, 0), feet=dict(fl=(.05, -.05, .62, 40), fr=(-.05, -.05, .62, 40)))
SHELL["slam"] = dict(at=(0, -.04, -.21), pelvis=(6, 0, 0), neck=(24, 0, 0), head=(-10, 0, 0), feet=dict(fl=(.12, -.06, 0), fr=(-.12, -.06, 0), bl=(.08, .06, 0), br=(-.08, .06, 0)))
EMBER = dict(ready=dict(neck=(4, 0, 0), jaw=(6, 0, 0), tail1=(0, 0, 8), tail2=(0, 0, 14), tail3=(-10, 0, 16)), wait=dict(at=(0, 0, -.02), neck=(8, 0, 4), neck2=(-4, 0, 0), jaw=(12, 0, 0), tail1=(0, 0, -8), tail2=(0, 0, -14), tail3=(-10, 0, -16)))
EMBER["breath"] = dict(at=(0, .14, -.06), pelvis=(-8, 0, 0), chest=(-8, 0, 0), neck=(-34, 0, 0), neck2=(-26, 0, 0), head=(46, 0, 0), jaw=(-4, 0, 0), tail1=(16, 0, 0), tail2=(14, 0, 0), tail3=(20, 0, 0))
EMBER["spit"] = dict(at=(0, -.16, -.04), pelvis=(6, 0, 0), chest=(8, 0, 0), neck=(40, 0, 0), neck2=(34, 0, 0), head=(-56, 0, 0), jaw=(52, 0, 0), tail1=(-14, 0, 0), tail2=(-12, 0, 0), tail3=(-24, 0, 0))

def camp_attack(k):
    h, end = R[k]["hit"], R[k]["period"]
    if k == "fang": p = FANG; keys = [(0, p["ready"]), (h * .55, p["crouch"], "out"), (h - 3, add(p["crouch"], at=(0, .34, -.27))), (h - 1, p["leap"], "fast"), (h, p["bite"], "fast"), (h + 9, add(p["bite"], neck=(26, 0, 14), head=(16, 0, 14))), (h + 22, p["ready"])]
    elif k == "shell": p = SHELL; keys = [(0, p["ready"]), (h * .62, p["rear"], "out"), (h - 3, add(p["rear"], at=(0, .17, .14))), (h, p["slam"], "fast"), (h + 12, p["slam"]), (h + 30, p["ready"])]
    else: p = EMBER; keys = [(0, p["ready"]), (h * .7, p["breath"], "out"), (h - 2, add(p["breath"], at=(0, .16, -.08))), (h, p["spit"], "fast"), (h + 7, add(p["spit"], head=(-48, 0, 0))), (h + 24, p["ready"])]
    return ticks(keys + [(end, p["ready"])], end)

GAIT = {"fang": (14, .40, .17, dict(fl=0., br=.08, fr=.5, bl=.58), .03), "shell": (12, .50, .10, dict(fl=0., br=.02, fr=.5, bl=.52), .014), "ember": (11, .42, .10, dict(fl=0., br=.05, fr=.5, bl=.55), .015)}
def camp_walk(k, body, base):
    cycle, stance, lift, order, bob = GAIT[k]
    def pose(q): w, v = math.sin(4 * math.pi * q), math.sin(2 * math.pi * q); p = dict(base); p.update(at=(0, 0, -.06), pelvis=(2 * w, 2.5 * v, 4 * v), neck=(base["neck"][0] + 5 * w, 0, -5 * v), **(dict(chest=(-3 * w, -2 * v, -5 * v), tail=(-6, 0, 14 * v)) if k == "fang" else dict(tail1=(0, 0, 16 * v), tail2=(0, 0, 22 * math.sin(2 * math.pi * q - .9)), tail3=(0, 0, 26 * math.sin(2 * math.pi * q - 1.8))) if k == "ember" else {})); return p
    return walk(body, R["chase"], cycle, stance, lift, pose, -bob, 1, order)

def camp_kneel(k, ready):
    """Blocked: it breaks down in front and shakes its head until the rules let it up again."""
    n = R["kneel"]; down = dict(at=(0, -.10, dict(fang=-.42, shell=-.26, ember=-.26)[k]), pelvis=(16, 5, 0), neck=(30, 0, 14), head=(20, 0, 10)); sway = add(down, neck=(26, 0, -14), head=(16, 0, -12)); return ticks([(0, ready), (4, add(down, neck=(-16, 0, 20)), "out"), (9, down), (n * .4, sway), (n * .7, down), (n - 9, down), (n, ready)], n)

# ---- the Smith ------------------------------------------------------------------------------------------------------------------------
READY = dict(at=(0, 0, -.06), pelvis=(4, 0, 8), chest=(6, 0, 6), head=(-8, 0, -12), arm_l=(-10, -10, 0), fore_l=(-26, 0, 0), arm_r=(-8, 8, 0), fore_r=(-30, 0, 0), hammer=(-22, 0, 0), feet=dict(l=(.06, -.16, 0), r=(-.08, .16, 0)))
WAIT = add(READY, at=(0, 0, -.10), chest=(9, 0, 6), arm_l=(-14, -12, 0), head=(-10, 0, 2), hammer=(-18, 0, 0))
LIFT = dict(at=(0, .16, -.04), pelvis=(-6, 0, -14), chest=(-16, 0, -20), head=(8, 0, 26), arm_r=(-150, 14, 0), fore_r=(-42, 0, 0), hammer=(78, 0, 0), arm_l=(-70, -18, 0), fore_l=(-20, 0, 0), feet=dict(l=(.06, -.20, 0), r=(-.08, .22, 0)))
HELD = add(LIFT, at=(0, .20, -.10), chest=(-20, 0, -24), arm_r=(-160, 14, 0), arm_l=(-84, -10, 0), pelvis=(-8, 0, -16))
SLAM = dict(at=(0, -.40, -.34), pelvis=(22, 0, 12), chest=(34, 0, 14), head=(-28, 0, -22), arm_r=(-72, 2, 0), fore_r=(-4, 0, 0), hammer=(36, 0, 0), arm_l=(34, -24, 0), fore_l=(-30, 0, 0), feet=dict(l=(.06, -.62, 0), r=(-.08, .22, .03, 30)))
STAGGER = dict(at=(0, .34, -.10), pelvis=(-10, 0, -22), chest=(-24, 6, -26), head=(-20, 0, 20), arm_l=(-60, -50, 0), fore_l=(-30, 0, 0), arm_r=(-30, 58, 0), fore_r=(-20, 0, 0), hammer=(-30, 0, 0), feet=dict(l=(.10, .10, 0), r=(-.12, .52, 0)))
KNEEL = dict(at=(0, .10, -.78), pelvis=(10, 0, 0), chest=(30, 0, 0), head=(22, 0, 0), arm_l=(-52, -4, 0), fore_l=(-20, 0, 0), arm_r=(-30, 14, 0), fore_r=(-38, 0, 0), hammer=(46, 0, 0), feet=dict(l=(.10, -.62, 0), r=(-.10, .62, .10, 62)))
def gone(p, *seals): return add(p, **{f"seal_{s}": (0, 0, 0, 0, 0, 0, .001) for s in seals})
def smith_strike(): h = R["smith_windup"]; lock = h - R["smith_lock"]; return ticks([(0, READY), (lock * .7, LIFT), (lock, HELD), (h - 4, add(HELD, at=(0, .23, -.13))), (h, SLAM, "fast"), (h + 4, add(SLAM, at=(0, -.40, -.40))), (h + 14, add(SLAM, at=(0, -.40, -.40))), (h + 34, READY)], h + 34)

def smith_break(body, side, down):
    """A block throws him back and one seal flies off in one piece. down: it was the last one, and he goes on his knee."""
    n = 60 if down else 40; other = ("r",) if down else (); end = KNEEL if down else READY; s = f"seal_{side}"; k = 1 if side == "l" else -1; poses = ticks([(0, SLAM), (3, STAGGER, "out"), (R["smith_return"], add(STAGGER, at=(0, .38, -.14))), (n - 8, end), (n, end)], n)
    for i, p in enumerate(poses): t = i / SUB / 30; p.update(gone({}, *other)); p[s] = (300 * t, 160 * t * k, 0, 1.5 * t * k, 1.2 * t, 4.2 * t - 5 * t * t, max(.001, 1 - (t / .85) ** 3))
    return poses

def moves(kind, body, Z):
    if kind == "smith":
        def loop(a, b, n): return ticks([(0, a), (n * .45, b), (n, a)], n)
        bare = gone(KNEEL, "l", "r"); return dict(wait=play(body, loop(READY, WAIT, 75)), strike=play(body, smith_strike()), seal_1=play(body, smith_break(body, "r", False)), seal_2=play(body, smith_break(body, "l", True)), kneel=play(body, loop(bare, add(bare, chest=(35, 0, 0), at=(0, .10, -.82), head=(28, 0, 0)), 75)), leave=crumble(body, Z, bare, 75, seed=21, push=(0, 0, 0), up=1.4, sink=40), come=tuple(x[::-1] for x in crumble(body, Z, READY, 45, seed=22, push=(0, 0, 0), up=2.4)))
    p = dict(fang=FANG, shell=SHELL, ember=EMBER)[kind]; r = p["ready"]
    return dict(wait=play(body, ticks([(0, r), (24, p["wait"]), (50, r)], 50)), walk=play(body, camp_walk(kind, body, r)), attack=play(body, camp_attack(kind)), kneel=play(body, camp_kneel(kind, r)), die=crumble(body, Z, r, 55, seed=dict(fang=31, shell=32, ember=33)[kind], push=(0, .7, 0), sink=40))

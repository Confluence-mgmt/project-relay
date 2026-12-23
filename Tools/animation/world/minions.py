"""Walk, attack, wait and die for the three lane minions. Everything is drawn while it stands in its place, the match moves it."""
import math
import numpy as np
from motion import SUB, blend, crumble, play, rules, step, ticks

R = rules()

def add(p, **q): return {**p, **q}

# ---- fighter: small, broad and eager. The blade comes down from behind his ear -----------------------------------------------------
F_READY = dict(at=(0, 0, -.035), pelvis=(6, 0, 14), chest=(8, 0, 10), head=(-8, 0, -22), arm_r=(-18, -14, 0), fore_r=(-28, 0, 0), blade=(-28, 0, 0), arm_l=(-6, 8, 0), fore_l=(-8, 0, -8), feet=dict(l=(.03, -.10, 0), r=(-.04, .10, 0)))
F_WAIT = add(F_READY, at=(0, 0, -.045), chest=(11, 0, 10), arm_r=(-14, -10, 0), blade=(-22, 0, 0))
F_BACK = dict(at=(0, .05, -.02), pelvis=(-4, 0, -26), chest=(-14, 0, -30), head=(6, 0, 44), arm_r=(-165, -34, 0), fore_r=(-48, 0, 0), blade=(80, 0, 0), arm_l=(-38, 0, 14), fore_l=(-10, 0, 0), feet=dict(l=(.03, -.10, .04, 8), r=(-.04, .10, 0)))
F_HIT = dict(at=(0, -.32, -.10), pelvis=(16, 0, 16), chest=(26, 0, 14), head=(-24, 0, -26), arm_r=(-72, 8, 0), fore_r=(-6, 0, 0), blade=(24, 0, 0), arm_l=(30, 20, 0), fore_l=(-10, 0, 0), feet=dict(l=(.03, -.40, 0), r=(-.04, .10, .02, 25)))
F_THROUGH = add(F_HIT, at=(0, -.33, -.12), chest=(30, 0, 34), arm_r=(-52, 12, 0), blade=(14, 0, -14))
def fighter_attack(): h = R["fighter"]["hit"]; return [(0, F_READY), (h * .6, F_BACK, "out"), (h, F_HIT, "fast"), (h + 3, F_THROUGH, "out"), (h + 8, F_THROUGH), (h + 20, F_READY), (R["fighter"]["period"], F_READY)]

# ---- archer: stands up straight, the bow does the work -------------------------------------------------------------------------------
S = 24                                                                                                                              # how far the string is drawn, in degrees
A_AIM = dict(at=(0, 0, -.02), pelvis=(2, 0, -10), chest=(3, 0, 6), head=(0, 0, 4), string_l=(0, 0, -S), string_r=(0, 0, S), limb_l=(0, 0, 9), limb_r=(0, 0, -9), bolt=(0, 0, 0, 0, .20, 0, 1), arm_r=(10, 0, 0), feet=dict(l=(.03, -.12, 0), r=(-.05, .10, 0)))
A_WAIT = add(A_AIM, at=(0, 0, -.03), chest=(6, 0, 6))
A_UP = add(A_AIM, chest=(-3, 0, 6), at=(0, .03, -.02))
A_SHOT = add(A_UP, string_l=(0, 0, 5), string_r=(0, 0, -5), limb_l=(0, 0, -7), limb_r=(0, 0, 7), bolt=(0, 0, 0, 0, -.5, 0, .001), chest=(-9, 0, 6), at=(0, .05, -.02))
A_KICK = add(A_SHOT, string_l=(0, 0, 0), string_r=(0, 0, 0), limb_l=(0, 0, 0), limb_r=(0, 0, 0), chest=(-15, 0, 0), bow=(-13, 0, 0), at=(0, .09, -.03), head=(8, 0, 4), bolt=(0, 0, 0, 0, 0, 0, .001))
A_LOAD = add(A_KICK, chest=(14, 0, 14), bow=(10, 0, 0), head=(12, 0, 0), at=(0, 0, -.04), arm_r=(-14, 0, 14), fore_r=(-10, 0, 0))
A_PULL = add(A_LOAD, string_l=(0, 0, -S), string_r=(0, 0, S), limb_l=(0, 0, 9), limb_r=(0, 0, -9), arm_r=(24, 0, 0), fore_r=(0, 0, 0), bolt=(0, 0, 0, 0, .20, 0, .01), chest=(6, 0, 2))
def archer_attack(): h = R["archer"]["hit"]; return [(0, A_AIM), (h - 1, A_UP), (h, A_SHOT, "even"), (h + 3, A_KICK, "out"), (h + 14, A_LOAD), (h + 25, A_PULL), (h + 32, A_AIM, "out"), (R["archer"]["period"], A_AIM)]

# ---- ram: goes up on its hind legs and comes down with everything it has ---------------------------------------------------------------
G_READY = dict(neck=(4, 0, 0), head=(4, 0, 0))
G_WAIT = dict(at=(0, 0, -.02), neck=(12, 0, 0), head=(8, 0, 6))
G_UP = dict(at=(0, .14, -.05), pelvis=(-26, 0, 0), chest=(-10, 0, 0), neck=(-22, 0, 0), head=(38, 0, 0), feet=dict(fl=(0, -.05, .52, 50), fr=(0, .06, .44, 60)))
G_HIT = dict(at=(0, -.74, -.09), pelvis=(14, 0, 0), chest=(8, 0, 0), neck=(22, 0, 0), head=(26, 0, 0), feet=dict(fl=(0, -.90, .05, 0), fr=(0, -.74, .05, 0), bl=(0, -.24, 0, 22), br=(0, -.32, 0, 22)))
G_LAND = add(G_HIT, at=(0, -.78, -.17), neck=(32, 0, 0), feet=dict(fl=(0, -.90, 0), fr=(0, -.74, 0), bl=(0, -.40, 0), br=(0, -.48, .0)))
G_BACK = dict(at=(0, -.30, -.04), neck=(-14, 0, 8), head=(-4, 0, 0), feet=dict(fl=(0, -.40, .10), fr=(0, -.74, 0), bl=(0, -.40, 0), br=(0, -.10, .10)))
def ram_attack(): h = R["ram"]["hit"]; return [(0, G_READY), (h * .55, G_UP, "out"), (h, G_HIT, "fast"), (h + 3, G_LAND, "out"), (h + 12, G_LAND), (h + 22, G_BACK), (h + 32, G_READY), (R["ram"]["period"], G_READY)]

def walk(body, speed, cycle, stance, lift, pose, bob, swing, order=None):
    """One round of steps in 'cycle' ticks. The reach of a step follows from the speed, so no foot slides. pose(q) moves the rest, q from 0 to 1."""
    n = cycle * SUB; reach = speed * stance * cycle / 30 / 2; order = order or dict(l=0., r=.5); out = []
    for i in range(n + 1): q = i / n; p = dict(pose(q)); p["at"] = tuple(np.add(p.get("at", (0, 0, 0)), (0, 0, bob * math.cos(4 * math.pi * (q - stance / 2)))) ); p["feet"] = {s: tuple(np.add(step(body, s, q + k, stance, reach, lift), (0, 0, 0, 0))) for s, k in order.items()}; out.append(p)
    return out

def fighter_walk(b):
    def pose(q): w = math.sin(2 * math.pi * (q + .10)); return dict(at=(0, 0, -.05), pelvis=(14, 0, 12 * w), chest=(8, 3 * w, -22 * w), head=(-16, 0, 10 * w), arm_r=(-20 + 38 * w, -14, 0), fore_r=(-42, 0, 0), blade=(-18, 0, 0), arm_l=(-12 - 22 * w, 8, 0), fore_l=(-8, 0, 0))
    return walk(b, R["march"], 12, .36, .16, pose, -.028, 1)
def archer_walk(b):
    def pose(q): w = math.sin(2 * math.pi * (q + .10)); return dict(at=(0, 0, -.05), pelvis=(12, 0, 10 * w), chest=(6, 2 * w, -12 * w), head=(-12, 0, 4 * w), string_l=(0, 0, -S), string_r=(0, 0, S), limb_l=(0, 0, 9), limb_r=(0, 0, -9), bolt=(0, 0, 0, 0, .20, 0, 1), arm_r=(10, 0, 0), bow=(4 * math.sin(4 * math.pi * q), 0, 0))
    return walk(b, R["march"], 13, .36, .17, pose, -.026, 1)
def ram_walk(b):
    def pose(q): w = math.sin(4 * math.pi * q); v = math.sin(2 * math.pi * q); return dict(at=(0, 0, -.05), pelvis=(2 + 2 * w, 3 * v, 0), chest=(3 * w, -3 * v, 0), neck=(6 + 7 * w, 0, 0), head=(4 - 4 * w, 0, 0))
    return walk(b, R["march"], 14, .40, .16, pose, -.022, 1, dict(fl=0., br=.06, fr=.5, bl=.56))

def wait(a, b, n=45): return ticks([(0, a), (n * .45, b), (n, a)], n)

def moves(kind, body, Z):
    """Every move of one minion: name to (turns, places, sizes). The first and last picture of a move that loops are the same."""
    ready, waits, attack, go = dict(fighter=(F_READY, F_WAIT, fighter_attack, fighter_walk), archer=(A_AIM, A_WAIT, archer_attack, archer_walk), ram=(G_READY, G_WAIT, ram_attack, ram_walk))[kind]
    return dict(wait=play(body, wait(ready, waits)), walk=play(body, go(body)), attack=play(body, ticks(attack(), R[kind]["period"])), die=crumble(body, Z, ready, 50, seed=dict(fighter=3, archer=4, ram=5)[kind], push=(0, .9, 0), sink=36))
HIT = {k: ("attack", R[k]["hit"]) for k in ("fighter", "archer", "ram")}

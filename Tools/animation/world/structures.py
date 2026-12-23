"""Gate and core: the crystal floats, gathers and shoots, and at the end the whole building comes down. The last picture of 'fall' is the broken state."""
import math
import numpy as np
from motion import SUB, crumble, play, rules, ticks

R = rules()

def moves(kind, body, Z):
    def float_(q, k=1.): w = math.sin(2 * math.pi * q); return dict(crystal=(0, 0, 60 * q if kind == "core" else 360 / 7 * q, 0, 0, .07 * w * k), band=(0, 0, -360 * q - 360 / 7 * q), ringa=(0, 0, 0), ringb=(0, 0, 0))
    n = 120 * SUB; idle = [float_(i / n) for i in range(n + 1)]; still = dict(crystal=(0, 0, 0)); h, period = R[kind]["hit"], R[kind]["period"]
    gather = dict(crystal=(0, 0, -18, 0, 0, .16, .90)); shot = dict(crystal=(0, 0, 8, 0, 0, -.05, 1.12)); calm = dict(crystal=(0, 0, 0, 0, 0, 0, 1))
    attack = ticks([(0, calm), (h - 2, gather, "out"), (h, shot, "fast"), (h + 6, calm, "out"), (period, calm)], period)
    if kind == "core": idle = [p | dict(ringa=(8 * math.sin(4 * math.pi * i / n), 0, 0), ringb=(0, 10 * math.sin(4 * math.pi * i / n), 0)) for i, p in enumerate(idle)]
    # the lowest blocks go last, so it sinks into itself; the crystal bursts first
    high = body.pivot[:, 2]; delay = [max(0, int((2 + 9 * (1 - z / high.max())) * SUB)) if i else 0 for i, z in enumerate(high)]; fall = crumble(body, Z, still, 55, seed=11 if kind == "gate" else 13, push=(0, -.15, 0), up=2.2, hold=("root",), delay=delay)
    return dict(idle=play(body, idle), attack=play(body, attack), fall=fall)

"""Gate and core: the crystal floats, gathers and shoots, and at the end the whole building comes down. The last picture of 'fall' is the broken state."""
import math
import numpy as np
from motion import EASE, SUB, crumble, play, rules, turn

R = rules()

def moves(kind, body, Z, team):
    hurt = "stump" in body.names or "fallen" in body.names; ham = [n for n in body.names if n.startswith("ham")]
    def lean(d): return {n: (np.array(turn(z=90 * int(n[3]) + 45)) @ turn(x=-d) @ np.array(turn(z=90 * int(n[3]) + 45)).T) for n in ham}
    def float_(q):
        w = math.sin(2 * math.pi * q)
        if hurt: j = math.sin(6 * math.pi * q) ** 3; return dict(crystal=(3 * w, 2 * j, 5 * w, 0, 0, .05 * w - .03 * abs(j)), band=(0, 0, -4 * w), ringa=(4 * j, 0, -360 * q))
        return dict(crystal=(0, 0, 60 * q if kind == "core" else 360 / 7 * q, 0, 0, .07 * w), band=(0, 0, -360 * q - 360 / 7 * q), ringa=(0, 0, -420 * q))
    n = 120 * SUB; idle = [float_(i / n) for i in range(n + 1)]; still = dict(crystal=(0, 0, 0)); h, period = R[kind]["hit"], R[kind]["period"]
    # the light gathers, and leaves on the tick of the rules. At the core all hammers come down on the heart at that moment
    keys = [(0, 0., (0, 0, 0), 1.), (h - 2, 1., (0, 0, .16), .90), (h, -1., (0, 0, -.05), 1.12), (h + 6, 0., (0, 0, 0), 1.), (period, 0., (0, 0, 0), 1.)]; attack = []
    for t in np.arange(period * SUB + 1) / SUB:
        j = max(i for i, k in enumerate(keys) if k[0] <= t); a, b = keys[j], keys[min(j + 1, len(keys) - 1)]; q = EASE[("out", "fast", "out", "soft", "soft")[j]]((t - a[0]) / (b[0] - a[0])) if b[0] > a[0] else 0; mix = lambda x, y: x + (y - x) * q; back = mix(a[1], b[1]); attack.append(dict(crystal=(0, 0, -18 * back, *(mix(x, y) for x, y in zip(a[2], b[2])), mix(a[3], b[3])), **lean(-7 * back if back > 0 else -9 * back)))
    # the lowest blocks go last, so it sinks into itself; the crystal bursts first. Each side falls in its own way
    high = body.pivot[:, 2]; delay = [max(0, int((2 + 9 * (1 - z / high.max())) * SUB)) if i else 0 for i, z in enumerate(high)]; fall = crumble(body, Z, still, 55, seed=dict(gate=11, core=13)[kind] + (6 if team == "red" else 0), push=(0, -.35, 0), up=2.2, hold=("root",), delay=delay)
    return dict(idle=play(body, idle), attack=play(body, attack), fall=fall)

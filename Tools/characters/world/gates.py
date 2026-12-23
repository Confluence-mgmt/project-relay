"""Gate and core. A gate is an arch with a crystal over it, a core a great crystal in a ring of claws. Every block is a bone of its own, so that the
building can fall apart. Two states are built here, whole and damaged. The broken one is where the pieces of the fall come to rest (Tools/animation/world)."""
import numpy as np
from world.kit import *


def cracks(t, bone, at, K, s=1., seed=0, paint="crystal"):
    """A forked, glowing crack on a flat side."""
    g = np.random.default_rng(seed); p = [np.zeros(2)]
    for i in range(5): p.append(p[-1] + s * np.array([g.uniform(-.16, .16), -.17]))
    for a, b in list(zip(p, p[1:])) + [(p[2], p[2] + s * np.array([.20, -.10])), (p[3], p[3] + s * np.array([-.19, -.06]))]:
        d = b - a; L = np.linalg.norm(d); t.add(gem(.024 * s, L * .6, L * .6, 4), paint, bone, np.asarray(at) + np.asarray(K) @ np.array([*(a + b) / 2, 0])[[0, 2, 1]], np.asarray(K) @ turn(y=np.degrees(np.arctan2(d[0], d[1]))))

def rubble(t, bone, spots, seed=2):
    for i, (x, y, w) in enumerate(spots): t.add(rock(w, w * .8, w * .6, seed + i), "stone" if i % 3 else "dark", bone, (x, y, .40 + w * .24), turn(z=37 * i), bevel=.02)

def gate(team, state="whole"):
    t = Thing(f"gate-{team}-{state}", team); blue = team == "blue"; hurt = state != "whole"; g = np.random.default_rng(3)
    # plinth: two broad steps, as wide as the footprint of the rules
    t.add(turned([(0, 1.98), (.20, 1.95), (.26, 1.88)], 12, phase=15), "dark", "root", bevel=.03)
    for i in range(12): a = np.radians(30 * i); t.add(box(.86, .50, .16, (.94, .9)), "stone", "root", (np.sin(a) * 1.62, -np.cos(a) * 1.62, .32), turn(z=30 * i), bevel=.03, tint=g.uniform(.8, 1.15))
    t.add(turned([(.24, 1.42), (.44, 1.38)], 12, phase=15), "stone", "root", bevel=.03); t.add(ring(1.16, .09, .05, 24), "bronze", "root", (0, 0, .455)); t.add(ring(1.02, .05, .03, 24), "crystal", "root", (0, 0, .455), tint=.4 if hurt else 1)
    for k, s in ((1, "l"), (-1, "r")):                                           # two pylons of three blocks, leaning in
        z = .44
        for i, (w, d, h, x) in enumerate(((.86, 1.10, .80, 1.02), (.74, .94, .74, .98), (.64, .82, .66, .92))):
            if hurt and s == "l" and i == 2: t.bone("l2", "root", (1.0, 0, z)); t.add(rock(.62, .8, .5, 9), "stone", "l2", (.98, .04, z + .12), bevel=.04); break
            b = f"{s}{i}"; t.bone(b, "root", (x * k, 0, z + h / 2)); t.add(box(w, d, h, (.90, .90), (-.04 * k, 0)), "stone", b, (x * k, 0, z + h / 2), bevel=.05, tint=g.uniform(.9, 1.1))
            for y in (-1, 1): t.add(box(w * .46, .08, h * .62, (.85, 1)), "dark" if i != 1 else "enamel", b, (x * k - .02 * k, y * d * .478, z + h / 2), turn(x=5 * y), bevel=.02)
            t.add(box(w * 1.06, d * 1.05, .09), "bronze" if i == 2 else "iron", b, ((x - .035) * k, 0, z + h - .01), bevel=.015); z += h
        if not (hurt and s == "l"):
            t.bone(f"{s}cap", "root", (.95 * k, 0, z + .16))
            if blue: t.add(turned([(-.14, .50), (.02, .50), (.20, .36), (.34, .10)], 10, (1, 1.1)), "enamel", f"{s}cap", (.95 * k, 0, z + .18), bevel=.025); t.add(ring(.49, .07, .09, 14), "bronze", f"{s}cap", (.95 * k, 0, z + .06)); t.add(turned([(0, .08), (.10, .11), (.20, .05), (.34, 0)], 7), "gold", f"{s}cap", (.95 * k, 0, z + .50))
            else:
                t.add(box(.84, 1.0, .26, (.62, .66)), "enamel", f"{s}cap", (.95 * k, 0, z + .17), bevel=.04); t.add(box(.90, 1.06, .08), "bronze", f"{s}cap", (.95 * k, 0, z + .04), bevel=.015)
                for x, y, h in ((0, 0, .72), (.26, .34, .36), (.26, -.34, .36), (-.22, .34, .30), (-.22, -.34, .30)): t.add(turned([(0, .10 if h > .5 else .07), (h, 0)], 5), "steel", f"{s}cap", ((.95 + x) * k, y, z + .20), turn(x=-18 * np.sign(y), y=18 * np.sign(x) * k))
        for y in (-1, 1):                                                              # a banner on each side of each pylon
            if hurt and s == "l": continue
            if hurt and y > 0: L = .55
            else: L = 1.15
            b = f"{s}flag{'f' if y < 0 else 'b'}"; c = np.array([.99 * k, y * .56, 2.10]); t.bone(b, "root", c); t.add(slab([(-.20, 0), (.20, 0), (.20, -L), (0, -L - (.20 if not hurt else -.18)), (-.20, -L - (0 if not hurt else .15))], .03), "cloth", b, c, turn(x=4 * y), bevel=.008); t.add(tube([(-.26, 0, 0), (.26, 0, 0)], .028, 6, (0, 1, 0)), "bronze", b, c); t.add(slab([(0, .16), (.09, 0), (0, -.16), (-.09, 0)], .04), "gold", b, c + (0, y * .035, -.38), turn(x=4 * y))
    # arch: two shoulders and a keystone
    top = 2.64 + .04
    for n, k in (("l", 1), ("r", -1)):
        if hurt and n == "l": t.bone("archl", "root", (.95, -1.2, .5)); t.add(box(.60, .74, .44, (.96, .94)), "stone", "archl", (1.10, -1.25, .66), turn(y=52, z=24), bevel=.05); t.add(turned([(-.14, .42), (.02, .42), (.18, .30), (.28, .10)], 10), "enamel", "archl", (1.45, 1.0, .70), turn(x=128, z=20), bevel=.025, tint=.7); continue
        t.bone(f"arch{n}", "root", (.52 * k, 0, top - .14)); t.add(box(.60, .74, .44, (.96, .94), (-.06 * k, 0)), "stone", f"arch{n}", (.50 * k, 0, top - .16), turn(y=20 * k), bevel=.05); t.add(box(.42, .78, .10), "iron", f"arch{n}", (.50 * k, 0, top - .10), turn(y=20 * k), bevel=.012)
    t.bone("key", "root", (0, 0, top + .02)); t.add(box(.52, .84, .58, (1.22, 1.05)), "pale", "key", (0, 0, top + (-.06 if hurt else .02)), turn(y=14 if hurt else 0), bevel=.05); t.add(gem(.13, .16, .16, 6), "crystal", "key", (0, -.44, top + .04), turn(x=90), tint=.4 if hurt else 1); t.add(turned([(0, .30), (.12, .24), (.16, .14)], 8), "bronze", "key", (0, 0, top + .28), bevel=.015)
    # the eye of the gate: it sees and shoots
    c = np.array([0, 0, 3.95]); r = .40; t.bone("crystal", "root", c); t.add(gem(r, .82, .62, 7, .22), "crystal", "crystal", c, bevel=.03, tint=.42 if hurt else 1.); t.add(gem(r * .62, .55, .45, 5), "crystal", "crystal", c + (.20, .05, -.12), turn(y=20), bevel=.02, tint=.42 if hurt else .9)
    t.bone("band", "crystal", c); t.add(ring(.60, .10, .07, 18, 0 if not hurt else 40, 360 if not hurt else 300), "bronze", "band", c, turn(x=14), bevel=.012)
    for i in range(3 if hurt else 6): a = np.radians(60 * i + 30); t.add(gem(.075, .20, .12, 4), "enamel" if i % 2 else "crystal", "band", c + turn(x=14) @ np.array([np.sin(a) * .62, -np.cos(a) * .62, .06]), turn(x=14))
    if hurt:
        cracks(t, "l0", (1.0, -.56, 1.15), turn(x=5), 1.1, 1, "ember"); cracks(t, "r1", (-.98, -.475, 1.85), turn(x=5), 1., 4, "ember"); cracks(t, "key", (.16, -.45, top + .26), np.eye(3), .8, 5, "ember"); rubble(t, "root", [(1.75, -.55, .42), (1.35, -1.25, .30), (1.9, .1, .26), (-1.3, -1.3, .22), (.5, -1.5, .20), (1.5, .9, .34)])
    t.socket("shot", "crystal", c); return t.finish(light=(.36, .76), reach=.6, moss=.12)

def core(team, state="whole"):
    t = Thing(f"core-{team}-{state}", team); blue = team == "blue"; hurt = state != "whole"; g = np.random.default_rng(8); dim = .42 if hurt else 1.
    t.add(turned([(0, 2.98), (.22, 2.94), (.30, 2.86)], 16, phase=11.25), "dark", "root", bevel=.035)
    for i in range(16): t.add(box(.98, .62, .20, (.94, .9)), "stone", "root", turn(z=22.5 * i) @ np.array([0, -2.50, .38]), turn(z=22.5 * i), bevel=.035, tint=g.uniform(.8, 1.15))
    t.add(turned([(.28, 2.22), (.62, 2.12), (.70, 2.02)], 16, phase=11.25), "stone", "root", bevel=.035); t.add(ring(1.80, .13, .06, 32), "bronze", "root", (0, 0, .71)); t.add(ring(1.58, .07, .04, 32), "crystal", "root", (0, 0, .715), tint=dim); t.add(turned([(.68, 1.30), (.96, 1.12), (1.06, .92)], 12), "iron", "root", bevel=.03)
    for i in range(8): t.add(box(.22, .30, .035), "crystal", "root", turn(z=45 * i + 22.5) @ np.array([0, -1.98, .70]), turn(z=45 * i + 22.5, x=0), tint=dim)
    for i in range(6):                                                              # claws round the crystal
        K = turn(z=60 * i + 30); b = f"claw{i}"; at = lambda p: K @ np.array(p, float); t.bone(b, "root", at((0, -1.75, .7))); short = hurt and i in (1, 4)
        t.add(box(.62, .70, .74, (.82, .80), (0, .08)), "stone", b, at((0, -1.78, 1.02)), K, bevel=.06); t.add(box(.68, .76, .10), "bronze", b, at((0, -1.72, 1.40)), K, bevel=.015); t.add(box(.40, .10, .46, (.8, 1)), "enamel", b, at((0, -2.13, 1.04)), K @ turn(x=-10), bevel=.03)
        if short: t.add(rock(.46, .5, .5, i), "stone", b, at((0, -1.70, 1.60)), K, bevel=.03); continue
        t.bone(f"{b}up", b, at((0, -1.7, 1.42))); t.add(box(.46, .52, .88, (.72, .72), (0, .10)), "stone", f"{b}up", at((0, -1.70, 1.86)), K @ turn(x=0), bevel=.05); t.add(box(.36, .40, .74, (.40, .42), (0, .34)), "enamel" if i % 2 else "iron", f"{b}up", at((0, -1.58, 2.62)), K, bevel=.04); t.add(ring(.27, .08, .10, 8), "bronze", f"{b}up", at((0, -1.60, 2.28)), K, bevel=.01)
        if not blue: t.add(turned([(0, .11), (.50, 0)], 5), "steel", f"{b}up", at((0, -1.86, 2.15)), K @ turn(x=52))
        else: t.add(turned([(-.10, .16), (.02, .17), (.12, .08)], 9), "gold", f"{b}up", at((0, -1.22, 3.02)), K)
    c = np.array([0, 0, 2.55]); t.bone("crystal", "root", c); t.add(gem(.86, 1.55, 1.30, 8, .70), "crystal", "crystal", c, bevel=.06, tint=dim)
    for i in range(5): K = turn(z=72 * i + 20); t.bone(f"shard{i}", "crystal", c + K @ np.array([0, -.62, -.55])); t.add(gem(.30, .95 - .1 * (i % 2), .7, 6, .2), "crystal", f"shard{i}", c + K @ np.array([0, -.62, -.55]), K @ turn(x=24), bevel=.03, tint=dim * .85)
    for n, r, w, K in (("ringa", 1.42, .15, turn(x=24)), ("ringb", 1.18, .11, turn(x=-38, y=20))):
        if hurt and n == "ringb": continue
        t.bone(n, "crystal", c); t.add(ring(r, w, .11, 30, 50 if hurt else 0, 330 if hurt else 360), "gold" if n == "ringa" else "bronze", n, c, K, bevel=.015)
        for i in range(6): a = np.radians(60 * i + 60); t.add(gem(.10, .16, .16, 4), "enamel", n, c + K @ np.array([np.sin(a) * r, -np.cos(a) * r, 0]), K)
    if hurt:
        cracks(t, "claw0", turn(z=30) @ np.array([.16, -2.22, 1.30]), turn(z=30, x=0), 1., 1, "ember"); cracks(t, "claw5", turn(z=330) @ np.array([-.1, -2.22, 1.32]), turn(z=330), 1.1, 6, "ember"); rubble(t, "root", [(2.1, -1.5, .55), (1.3, -2.3, .40), (2.5, -.6, .34), (-1.9, -1.9, .36), (-.4, -2.5, .30), (.6, -2.0, .24), (2.2, 1.0, .5), (-2.4, .8, .4)]); t.add(ring(1.18, .11, .11, 12, 0, 120), "bronze", "root", (.4, -1.2, .80), turn(x=8, z=30), bevel=.015)
    t.socket("shot", "crystal", c); return t.finish(light=(.36, .76), reach=.8, moss=.10)

ALL = {"gate": gate, "core": core}

"""Gate and core. A gate is an arch with a crystal over it, a core a great crystal in a ring of claws. Every block is a bone of its own, so that the
building can fall apart. Two states are built here, whole and damaged. The broken one is where the pieces of the fall come to rest (Tools/animation/world)."""
import numpy as np
from world import skin
from world.kit import *


def pavement(inner, outer, joints, rings, team, runes, hurt):
    """The floor inside a building: stones laid in circles, and between them a road of runes in the light of the team. inner, outer: where the runes run."""
    light = np.array(TEAMS[team]["crystal"][0]); pale = np.array(TEAMS[team]["trim"][0]) * .8
    def paint(W, c, L, nz, mid, fine, on):
        on = on & (nz > .5); r = np.hypot(W[:, 0], W[:, 1]); a = np.arctan2(W[:, 0], -W[:, 1]) / (2 * np.pi) % 1; G = np.zeros_like(c); line = np.full(len(r), 9.); shade = np.ones(len(r)); edges = [0, *rings]
        for i, (lo, hi) in enumerate(zip(edges, edges[1:])):
            k = (r >= lo) & (r < hi); line[k] = np.minimum(r - lo, hi - r)[k]; n = max(1, round(joints * hi)) if lo else 1
            if n > 1: t = a * n + .5 * (i % 2); line[k] = np.minimum(line, np.abs((t + .5) % 1 - .5) / n * 2 * np.pi * r)[k]; shade[k] = (.80 + .42 * (np.sin(np.floor(t % n) * 78.2 + i * 37.7) * 43758.5 % 1))[k]
        gap = skin.smooth(line + .012 * mid, .010, .034); rise = 1 - skin.smooth(line, .035, .085); c = np.where(on[:, None], c * (shade * (.30 + .70 * gap) * (1 + .34 * rise * gap))[:, None], c)
        band = on & (r > inner) & (r < outer); w = (r - inner) / (outer - inner); t = a * runes; u = t % 1 - .5; k = np.floor(t).astype(int) % 5; v = w - .5
        rim = np.minimum(w, 1 - w); mark = np.minimum(np.abs(u) * 1.2, np.where(k % 2 == 0, np.abs(np.abs(v) - .5 * np.abs(u) - .05), np.abs(v - np.where(k == 1, 1, -1) * np.abs(u) * .9))); mark = np.where((np.abs(u) < .30) & (np.abs(v) < .30), mark, 9)
        c = np.where(band[:, None], c * .45, c); c = np.where((band & (rim < .11))[:, None], pale * (.55 + .4 * mid)[:, None] * L, c); lit = band & (mark < .055); fade = np.where(mid > .1, 0, .8) if hurt else np.ones(len(r)); G[lit] = (light * fade[:, None] * .95)[lit]; near = band & (mark < .16) & ~lit; G[near] = (light * fade[:, None] * .16)[near]; return c, G
    return paint

def rubble(t, bone, spots, seed=2):
    for i, (x, y, w) in enumerate(spots): t.add(rock(w, w * .8, w * .6, seed + i), "stone" if i % 3 else "dark", bone, (x, y, .40 + w * .24), turn(z=37 * i), bevel=.02)

def zigzag(a, b, n, sway, seed):
    """Points of a break from a to b."""
    g = np.random.default_rng(seed); a, b = np.array(a, float), np.array(b, float); d = b - a; side = np.cross(d, (0, 0, 1)) if abs(d[2]) < .5 * np.linalg.norm(d) else np.cross(d, (0, 1, 0)); side = side / max(np.linalg.norm(side), 1e-9); return [a + d * i / n + side * (0 if i in (0, n) else g.uniform(-1, 1) * sway) for i in range(n + 1)]

def cap(t, team, bone, c, K, broken=False):
    """What sits on a tower. Blue: a dome in two halves. Red: a flat roof with long spikes of bone."""
    c = np.array(c, float); at = lambda p: c + K @ np.array(p, float)
    if team == "blue":
        for i, b in enumerate((bone, bone + "b")):
            if broken and i: continue
            t.bone(b, "root", c); t.add(half([(-.14, .52), (.04, .52), (.24, .38), (.40, .10)], 12, 180 * i - 90, (1, 1.1)), "enamel", b, c, K, bevel=.022)
        t.add(half([(-.17, .56), (-.06, .56)], 12, -90, (1, 1.1)), "bronze", bone, c, K, bevel=.012)
        if not broken: t.add(half([(-.17, .56), (-.06, .56)], 12, 90, (1, 1.1)), "bronze", bone + "b", c, K, bevel=.012); t.add(turned([(0, .09), (.10, .12), (.20, .05), (.36, 0)], 7), "gold", bone, at((0, 0, .34)), K)
    else:
        t.bone(bone, "root", c); t.add(box(.88, 1.04, .26, (.62, .66)), "enamel", bone, c, K, bevel=.04); t.add(box(.94, 1.10, .09), "bronze", bone, at((0, 0, -.13)), K, bevel=.015)
        for x, y, h in ((0, 0, .95), (.30, .38, .55), (.30, -.38, .55), (-.28, .38, .50), (-.28, -.38, .50)):
            if broken and x < 0: continue
            t.add(turned([(0, .13 if h > .6 else .095), (h * .45, .085 if h > .6 else .055), (h, 0)], 6), "horn", bone, at((x, y, .02)), K @ turn(x=24 * np.sign(y), y=24 * np.sign(x)))

def gate(team, state="whole"):
    t = Thing(f"gate-{team}-{state}", team); blue = team == "blue"; hurt = state != "whole"; g = np.random.default_rng(3); dim = .30 if hurt else 1.
    # plinth: two broad steps, as wide as the footprint of the rules
    t.add(turned([(0, 1.98), (.20, 1.95), (.26, 1.88)], 12, phase=15), "dark", "root", bevel=.03)
    for i in range(12): t.add(box(.86, .50, .16, (.94, .9)), "stone", "root", turn(z=30 * i) @ np.array([0, -1.62, .32]), turn(z=30 * i), bevel=.03, tint=g.uniform(.8, 1.15))
    t.add(turned([(.24, 1.42), (.44, 1.38)], 24, phase=7.5), "floor", "root"); t.add(ring(1.34, .09, .05, 24), "bronze", "root", (0, 0, .45))
    for k, s in ((1, "l"), (-1, "r")):                                           # two towers of three blocks, leaning in. The damaged gate has lost half of one
        z = .44
        for i, (w, d, h, x) in enumerate(((.86, 1.10, .80, 1.02), (.74, .94, .74, .98), (.64, .82, .66, .92))):
            if hurt and s == "l" and i:
                t.bone("stump", "root", (1.0, 0, z))
                for x, y, w, h, a in ((.98, .18, .52, .52, 8), (1.16, -.24, .36, .30, -14), (.78, -.18, .28, .20, 20)): t.add(rock(w, w * 1.1, h, i + int(w * 100)), "stone", "stump", (x, y, z + h * .30), turn(z=a, y=a), bevel=.03)
                break
            b = f"{s}{i}"; t.bone(b, "root", (x * k, 0, z + h / 2)); t.add(box(w, d, h, (.90, .90), (-.04 * k, 0)), "stone", b, (x * k, 0, z + h / 2), bevel=.05, tint=g.uniform(.9, 1.1))
            for y in (-1, 1): t.add(box(w * .46, .08, h * .62, (.85, 1)), "dark" if i != 1 else "enamel", b, (x * k - .02 * k, y * d * .478, z + h / 2), turn(x=5 * y), bevel=.02)
            t.add(box(w * 1.06, d * 1.05, .09), "bronze" if i == 2 else "iron", b, ((x - .035) * k, 0, z + h - .01), bevel=.015); z += h
        if not (hurt and s == "l"): cap(t, team, f"{s}cap", (.95 * k, 0, z + .19), np.eye(3))
        for y in (-1, 1):                                                              # a banner on each side of each tower
            if hurt and s == "l": continue
            b = f"{s}flag{'f' if y < 0 else 'b'}"; c = np.array([.99 * k, y * .56, 2.10]); L = .55 if hurt else 1.15; t.bone(b, "root", c); t.add(slab([(-.20, 0), (.20, 0), (.20, -L), (.05, -L - .10), (-.02, -L + .14), (-.20, -L - .22)] if hurt else [(-.20, 0), (.20, 0), (.20, -L), (0, -L - .20), (-.20, -L)], .03), "cloth", b, c, turn(x=4 * y), bevel=.008); t.add(tube([(-.26, 0, 0), (.26, 0, 0)], .028, 6, (0, 1, 0)), "bronze", b, c)
            if not hurt: t.add(slab([(0, .16), (.09, 0), (0, -.16), (-.09, 0)], .04), "gold", b, c + (0, y * .035, -.38), turn(x=4 * y))
    # the arch: two shoulders and a keystone
    top = 2.68
    for n, k in (("l", 1), ("r", -1)):
        if hurt and n == "l": continue
        t.bone(f"arch{n}", "root", (.52 * k, 0, top - .14)); t.add(box(.60, .74, .44, (.96, .94), (-.06 * k, 0)), "stone", f"arch{n}", (.50 * k, 0, top - .16), turn(y=20 * k), bevel=.05); t.add(box(.42, .78, .10), "iron", f"arch{n}", (.50 * k, 0, top - .10), turn(y=20 * k), bevel=.012)
    if hurt:                                                                            # what broke off lies where it fell
        t.bone("archl", "root", (1.0, -1.3, .6)); t.add(box(.62, .76, .64, (.9, .9)), "stone", "archl", (.98, -1.28, .70), turn(y=58, z=28), bevel=.05); t.add(box(.66, .80, .10), "iron", "archl", (1.24, -1.42, .86), turn(y=58, z=28), bevel=.015); cap(t, team, "lcap", (1.62, .62, .66), turn(z=-20) @ turn(x=30, y=62), True); t.bone("lbit", "root", (.35, -1.15, .6)); t.add(rock(.42, .36, .30, 5), "stone", "lbit", (.32, -1.10, .58), turn(z=24), bevel=.03)
    t.bone("key", "root", (0, 0, top + .02)); K = turn(y=20 if hurt else 0); q = np.array([0, 0, top + (-.10 if hurt else .02)]); t.add(box(.52, .84, .58, (1.22, 1.05)), "pale", "key", q, K, bevel=.05); t.add(gem(.13, .16, .16, 6), "crystal", "key", q + (0, -.44, .02), K @ turn(x=90), tint=dim); t.add(turned([(0, .30), (.12, .24), (.16, .14)], 8), "bronze", "key", q + K @ np.array([0, 0, .26]), K, bevel=.015)
    # the eye of the gate: it sees and shoots
    c = np.array([.16, 0, 3.62]) if hurt else np.array([0, 0, 3.95]); K = turn(x=10, y=36) if hurt else np.eye(3); r = .40; t.bone("crystal", "root", c); t.add(gem(r, .82, .62, 7, .22), "crystal", "crystal", c, K, bevel=.03, tint=dim)
    t.bone("band", "crystal", c); B = K @ turn(x=14); t.add(ring(.62, .12, .08, 12 if hurt else 18, 150, 390 if hurt else 510), "bronze", "band", c, B, bevel=.012)
    for i in range(6): a = np.radians(60 * i + (180 if hurt else 30)); t.add(gem(.085, .22, .14, 4), "enamel" if i % 2 else "crystal", "band", c + B @ np.array([np.sin(a) * .62, -np.cos(a) * .62, .06]), B, tint=dim) if not (hurt and i > 3) else None
    if hurt:
        t.crack(*zigzag((1.05, -.60, 1.22), (.80, -.62, .46), 4, .12, 1), wide=.075); t.crack(*zigzag((.80, -.62, .45), (-.55, .42, .45), 7, .16, 2), wide=.080); t.crack(*zigzag((.10, -.20, .45), (-.45, -1.85, .40), 6, .16, 3), wide=.075); t.crack(*zigzag((-.45, -1.85, .36), (-.5, -1.97, .02), 2, .05, 3), wide=.075); t.crack(*zigzag((.80, -.62, .45), (1.35, -1.30, .40), 3, .10, 4), wide=.060)
        t.crack(*zigzag((-1.18, -.56, .50), (-.86, -.42, 2.60), 7, .13, 5), wide=.070); t.crack(*zigzag((-1.02, -.52, 1.40), (-.68, -.50, 1.05), 3, .06, 6), wide=.050); t.crack(*zigzag((.02, -.42, top + .2), (-.20, -.42, top - .4), 3, .08, 7), wide=.055)
        rubble(t, "root", [(1.75, -.55, .42), (1.45, -1.0, .26), (1.9, .1, .26), (-1.3, -1.3, .22), (.75, -1.62, .24), (1.45, 1.1, .34)])
    t.socket("shot", "crystal", c); return t.finish(light=(.36, .76), reach=.6, moss=.45, side=1024, floor=pavement(.72, 1.10, 9, [.34, .72, 1.10, 1.45], team, 14, hurt))

def core(team, state="whole"):
    """The team's piece of the Smith's forge: its heart lies on a great anvil, and four hammers taller than a gate stand round it and strike."""
    t = Thing(f"core-{team}-{state}", team); blue = team == "blue"; hurt = state != "whole"; g = np.random.default_rng(8); dim = .34 if hurt else 1.
    t.add(turned([(0, 2.98), (.22, 2.94), (.30, 2.86)], 16, phase=11.25), "dark", "root", bevel=.035)
    for i in range(16): t.add(box(.98, .62, .20, (.94, .9)), "stone", "root", turn(z=22.5 * i) @ np.array([0, -2.50, .38]), turn(z=22.5 * i), bevel=.035, tint=g.uniform(.8, 1.15))
    t.add(turned([(.28, 2.22), (.62, 2.12), (.70, 2.06)], 32, phase=5.6), "floor", "root"); t.add(ring(2.02, .10, .06, 32), "bronze", "root", (0, 0, .71))
    # the anvil, broadside to the camera
    t.add(box(2.0, 1.30, .34, (.86, .82)), "iron", "root", (0, 0, .86), bevel=.05); t.add(box(1.20, .82, .52, (.86, .9)), "dark", "root", (0, 0, 1.24), bevel=.05); t.add(box(1.7, 1.04, .30, (1.30, 1.06)), "iron", "root", (-.10, 0, 1.58), bevel=.05); t.add(box(2.28, 1.12, .26), "steel", "root", (-.14, 0, 1.84), bevel=.045)
    t.add(turned([(0, .44), (.36, .38), (.80, .24), (1.10, .06)], 9, (.62, 1.15)), "steel", "root", (.96, 0, 1.80), turn(y=84), bevel=.02); t.add(box(.42, 1.0, .20), "iron", "root", (-1.40, 0, 1.74), bevel=.04); t.add(turned([(-.03, .52), (.03, .52)], 12, (1.25, .85)), "ember", "root", (-.05, 0, 1.965), tint=dim)
    for y in (-1, 1): t.add(box(.90, .07, .30, (.9, 1)), "enamel", "root", (-.10, .54 * y, 1.56), turn(x=-8 * y), bevel=.02); t.add(gem(.13, .15, .15, 6), "crystal", "root", (-.10, .60 * y, 1.56), turn(x=90), tint=dim)
    for a in range(4): t.add(box(.16, .72, .04), "crystal", "root", turn(z=90 * a) @ np.array([0, -1.32, .705]), turn(z=90 * a), tint=dim); t.add(box(.28, .80, .03), "bronze", "root", turn(z=90 * a) @ np.array([0, -1.32, .70]), turn(z=90 * a))
    for i in range(4):                                                              # the hammers
        Z = turn(z=90 * i + 45); lean = Z @ turn(x=-7); b = f"ham{i}"; foot = Z @ np.array([0, -1.86, .70]); at = lambda x, y, z: foot + lean @ np.array([x, y, z]); t.add(box(.78, .78, .44, (.84, .84)), "stone", "root", foot + (0, 0, .18), Z, bevel=.05); t.add(box(.72, .72, .10), "bronze", "root", foot + (0, 0, .42), Z, bevel=.015); t.bone(b, "root", foot); snap = hurt and i == 0
        t.add(turned([(.2, .15), (1.0, .13), (2.1 if not snap else 1.25, .125)], 7), "wood", b, foot, lean)
        for z in (.75, 1.45): t.add(turned([(z - .06, .175), (z + .06, .175)], 7), "bronze", b, foot, lean) if not (snap and z > 1) else None
        if snap: K = turn(z=70) @ turn(x=84); lie = np.array([1.75, -2.05, .80]); b = "fallen"; t.bone(b, "root", lie); H = lambda x, y, z: lie + K @ np.array([x, y, z - 2.35]); t.add(turned([(1.6, .10), (2.1, .125)], 8), "wood", b, H(0, 0, 0), K)
        else: K, H = lean, at
        if blue:
            t.add(turned([(-.62, .36), (.62, .36)], 8), "iron", b, H(0, 0, 2.35), K @ turn(x=90))
            for k in (1, -1): t.add(turned([(.42, .43), (.62, .43), (.72, .32)] if k > 0 else [(-.72, .32), (-.62, .43), (-.42, .43)], 8), "steel", b, H(0, 0, 2.35), K @ turn(x=90), bevel=.02); t.add(turned([(-.05, .39), (.05, .39)], 8), "bronze", b, H(0, .30 * k, 2.35), K @ turn(x=90))
            t.add(turned([(0, .24), (.12, .22), (.24, .06)], 8), "enamel", b, H(0, 0, 2.66), K, bevel=.02)
        else:
            t.add(box(.68, 1.10, .66, (.92, .96)), "iron", b, H(0, 0, 2.35), K, bevel=.06); t.add(box(.80, .30, .78, (.94, .94)), "steel", b, H(0, .56, 2.35), K, bevel=.05); t.add(box(.74, .14, .72), "bronze", b, H(0, .28, 2.35), K, bevel=.015); t.add(box(.52, .62, .10, (.8, .8)), "enamel", b, H(0, -.05, 2.72), K, bevel=.02); t.add(turned([(0, .24), (.45, .13), (.85, 0)], 6), "horn", b, H(0, -.50, 2.35), K @ turn(x=90))
            for x in (1, -1): t.add(turned([(0, .11), (.42, 0)], 5), "horn", b, H(.22 * x, -.30, 2.66), K @ turn(x=28, y=26 * x))
        t.add(gem(.13, .12, .12, 6), "crystal", b, H(.36 if blue else .35, 0, 2.35), K @ turn(y=90), tint=dim); t.add(gem(.13, .12, .12, 6), "crystal", b, H(-.36 if blue else -.35, 0, 2.35), K @ turn(y=90), tint=dim)
    # the heart: raw, forked and glowing, over the hot place on the anvil
    c = np.array([0, 0, 3.05]); K = turn(x=8, y=24) if hurt else np.eye(3); c = c - (0, 0, .30) if hurt else c; t.bone("crystal", "root", c); t.bone("split", "crystal", c); p = [(-.80, 0), (-.18, .48), (.18, .50), (1.12, 0)]
    t.add(half(p, 6, 0), "crystal", "crystal", c, K, bevel=.035, tint=dim); t.add(half(p, 6, 180), "crystal", "split", c + K @ np.array([.10 if hurt else 0, 0, 0]), K @ turn(y=9 if hurt else 0), bevel=.035, tint=dim)
    for i in range(6):
        if hurt and i in (1, 2, 4): continue
        Z = K @ turn(z=60 * i + 30); t.bone(f"shard{i}", "crystal", c + Z @ np.array([0, -.52, -.10])); t.add(gem(.17, .62, .40, 5, .12), "crystal", f"shard{i}", c + Z @ np.array([0, -.52, -.10]), Z @ turn(x=26), bevel=.02, tint=dim * .8)
    t.bone("ringa", "crystal", c); R = K @ turn(x=12); t.add(ring(.98, .13, .10, 22 if hurt else 32, 200, 430 if hurt else 560), "gold" if blue else "bronze", "ringa", c, R)
    for i in range(4 if hurt else 6): a = np.radians(60 * i + 215); t.add(gem(.10, .20, .20, 4), "enamel", "ringa", c + R @ np.array([np.sin(a) * .98, -np.cos(a) * .98, 0]), R)
    if hurt:
        t.crack(*zigzag((-1.3, -2.85, .34), (-.6, -.9, .72), 8, .20, 1), wide=.11); t.crack(*zigzag((-.6, -.9, .72), (1.9, -.9, .70), 9, .18, 2), wide=.10); t.crack(*zigzag((1.9, -.9, .70), (2.8, -1.0, .40), 3, .1, 3), wide=.10); t.crack(*zigzag((.3, -1.0, .70), (.5, -2.9, .36), 7, .18, 4), wide=.10); t.crack(*zigzag((-.6, -.9, .70), (-2.6, .6, .5), 8, .2, 5), wide=.09); t.crack(*zigzag((-.75, -.57, 1.98), (-.35, -.56, 1.0), 5, .10, 6), wide=.075); t.crack(*zigzag((-.75, -.57, 1.97), (-.6, .56, 1.97), 4, .10, 7), wide=.075)
        rubble(t, "root", [(2.3, -1.2, .40), (1.0, -2.5, .40), (2.5, -.4, .34), (-1.9, -1.9, .36), (-.4, -2.5, .30), (.7, -1.7, .24), (2.2, 1.0, .5), (-2.4, .8, .4)])
    t.socket("shot", "crystal", c); return t.finish(light=(.38, .76), reach=.8, moss=.42, side=1024, floor=pavement(1.50, 1.92, 9, [.7, 1.5, 1.92, 2.2], team, 20, hurt))

ALL = {"gate": gate, "core": core}

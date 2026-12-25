"""The three lane minions: small soldiers of the forge, stone bodies in team plate with a crystal heart. The teams differ in shape as well as in colour:
blue is round (shield, fin, domes), red is pointed (kite shield, horns, spikes). Each shows from above what it does: blade and shield, a wide bow, big horns."""
import numpy as np
from world.kit import *


def legs(t, hip, knee, ankle, x, w, foot):
    """Two legs of stone in iron boots. Heights of hip, knee and ankle, x: how far out."""
    for s, k in (("l", 1), ("r", -1)): t.bone(f"thigh_{s}", "pelvis", (x * k, 0, hip)); t.bone(f"shin_{s}", f"thigh_{s}", (x * k, 0, knee)); t.bone(f"foot_{s}", f"shin_{s}", (x * k, 0, ankle))
    t.add(box(w * .95, w * 1.1, hip - knee + .02, (1.1, 1.1)), "dark", "thigh_l", (x, 0, (hip + knee) / 2), bevel=.012, mirror=True)
    t.add(box(w * 1.25, w * 1.35, (knee - ankle) * 1.05, (.80, .80)), "stone", "shin_l", (x, 0, (knee + ankle) / 2), bevel=.015, mirror=True)
    t.add(box(w * 1.05, w * .55, w * .95, (.55, .8)), "enamel", "shin_l", (x, -w * .58, knee + .01), bevel=.012, mirror=True)
    t.add(box(w * 1.3, foot, ankle + .02, (.75, .62), (0, foot * .10)), "iron", "foot_l", (x, -foot * .20, ankle / 2), bevel=.012, mirror=True)

def arm(t, s, at, elbow, hand, w):
    k = 1 if s == "l" else -1; M = lambda p: (p[0] * k, p[1], p[2]); t.bone(f"arm_{s}", "chest", M(at)); t.bone(f"fore_{s}", f"arm_{s}", M(elbow)); t.bone(f"hand_{s}", f"fore_{s}", M(hand))
    for a, b, bone, paint, r in ((at, elbow, f"arm_{s}", "dark", w * .8), (elbow, hand, f"fore_{s}", "stone", w)):
        a, b = np.array(M(a)), np.array(M(b)); d = b - a; L = np.linalg.norm(d); z = -d / L; x = unit(np.cross((0, 1, .01), z)); K = np.stack([x, np.cross(z, x), z], 1); t.add(box(r * .85, r * .85, L * 1.05, (1.2, 1.2) if paint == "dark" else (.80, .80)), paint, bone, (a + b) / 2, K, bevel=.013)
        if paint == "stone": t.add(box(r * 1.15, r * 1.15, L * .30), "bronze", bone, a + d * .72, K, bevel=.010)
    t.add(box(w * 1.0, w * 1.05, w * .95, (.85, .85)), "iron", f"hand_{s}", M(hand), bevel=.014)

def fighter(team):
    t = Thing(f"fighter-{team}", team, quiet=.80); blue = team == "blue"
    t.bone("pelvis", "root", (0, 0, .50)); t.bone("chest", "pelvis", (0, 0, .60)); t.bone("head", "chest", (0, -.03, .93)); legs(t, .46, .27, .10, .135, .125, .27)
    t.add(box(.34, .25, .17, (1.1, 1.05)), "dark", "pelvis", (0, 0, .52), bevel=.02)
    for y in (-1, 1): t.add(slab([(-.11, .57), (.11, .57), (.095, .27), (0, .19), (-.095, .27)], .025), "cloth", "pelvis", (0, .150 * y, 0), bevel=.006)
    t.add(ring(.175, .05, .06, 8), "bronze", "pelvis", (0, 0, .595), bevel=.008)
    t.add(box(.36, .28, .34, (1.42, 1.18), (0, .01)), "stone", "chest", (0, .01, .77), bevel=.035); t.add(box(.36, .10, .24, (1.2, .5)), "enamel", "chest", (0, -.145, .80), turn(x=-5), bevel=.018)
    t.add(gem(.068, .085, .085, 6), "crystal", "chest", (0, -.205, .81), turn(x=90), bevel=.004); t.add(box(.24, .16, .24, (.7, .7)), "iron", "chest", (0, .20, .84), bevel=.02); t.add(gem(.075, .20, .06, 6), "crystal", "chest", (0, .22, .95), turn(x=-28))
    # shoulders carry the team from above
    if blue: t.add(turned([(-.05, .165), (.02, .160), (.09, .11), (.125, .03)], 10), "enamel", "chest", (.335, .01, .925), turn(y=26), bevel=.012, mirror=True); t.add(ring(.165, .035, .045, 10), "bronze", "chest", (.352, .01, .885), turn(y=26), mirror=True)
    else:
        t.add(box(.27, .30, .11, (.72, .62)), "enamel", "chest", (.335, .01, .94), turn(y=22), bevel=.022, mirror=True); t.add(box(.29, .32, .035), "bronze", "chest", (.352, .01, .885), turn(y=22), bevel=.008, mirror=True); t.add(turned([(0, .060), (.25, 0)], 5), "horn", "chest", (.37, .01, .975), turn(y=46), mirror=True)
    arm(t, "r", (.32, .01, .88), (.40, .02, .69), (.40, -.10, .53), .145); arm(t, "l", (.32, .01, .88), (.41, .0, .70), (.36, -.16, .60), .145)
    # head: a big helmet with a dark slit
    t.add(turned([(-.09, .125), (.02, .145), (.09, .135), (.155, .085), (.18, .02)], 10, (1, 1.1)), "steel" if blue else "iron", "head", (0, -.02, 1.05), bevel=.008); t.add(box(.225, .06, .075), "coal", "head", (0, -.150, 1.045), bevel=.01); t.add(box(.052, .03, .030), "crystal", "head", (.052, -.178, 1.05), turn(y=14 if blue else -14), mirror=True)
    t.add(ring(.150, .03, .035, 10), "bronze", "head", (0, -.02, 1.105), bevel=.005); t.add(box(.05, .06, .15, (.7, .8)), "bronze", "head", (0, -.170, 1.10), turn(x=-14), bevel=.008); t.add(box(.17, .07, .09, (1.25, 1.1)), "steel" if blue else "iron", "head", (0, -.125, .965), bevel=.014)
    if blue: t.add(slab([(-.17, .0), (-.13, .13), (0, .20), (.15, .15), (.23, .02), (.10, .04)], .055), "enamel", "head", (0, -.01, 1.17), turn(z=90), bevel=.012)
    else: t.add(tube([(.10, .0, 0), (.23, .0, .02), (.33, -.03, .13), (.33, -.08, .30)], [.058, .054, .036, .003], 6), "horn", "head", (0, -.02, 1.09), mirror=True)
    # blade in the right hand
    t.bone("blade", "hand_r", (-.40, -.10, .53)); g = np.array([-.40, -.10, .53]); t.add(tube([(0, .14, 0), (0, -.20, 0)], .024, 6), "leather", "blade", g); t.add(box(.15, .05, .06), "bronze", "blade", g + (0, -.17, 0), bevel=.010); t.add(turned([(-.03, .03), (.03, .03)], 6), "bronze", "blade", g + (0, .15, 0), turn(x=90))
    if blue: t.add(slab([(-.07, 0), (.08, 0), (.105, .38), (.0, .60), (-.095, .40)], .04), "steel", "blade", g + (0, -.19, 0), turn(z=0) @ turn(x=90), bevel=.012)
    else: t.add(slab([(-.055, 0), (.055, 0), (.07, .20), (.23, .34), (.16, .58), (-.08, .46)], .04), "steel", "blade", g + (0, -.19, 0), turn(x=90), bevel=.012)
    # shield on the left arm
    t.bone("shield", "fore_l", (.38, -.12, .62)); K = turn(z=22) @ turn(x=4); c = np.array([.40, -.24, .66])
    if blue: t.add(turned([(-.02, .255), (.015, .255), (.055, .15), (.07, .03)], 12), "enamel", "shield", c, K @ turn(x=90), bevel=.010); t.add(ring(.25, .045, .055, 12), "bronze", "shield", c, K @ turn(x=90)); t.add(turned([(.03, .10), (.09, .07), (.12, .01)], 8), "bronze", "shield", c, K @ turn(x=90))
    else: t.add(slab([(-.19, .22), (0, .29), (.19, .22), (.17, -.05), (0, -.36), (-.17, -.05)], .055), "bronze", "shield", c, K, bevel=.010); t.add(slab([(-.15, .19), (0, .245), (.15, .19), (.135, -.04), (0, -.29), (-.135, -.04)], .04), "enamel", "shield", c + (.012, -.032, 0), K, bevel=.012); t.add(gem(.06, .05, .05, 4), "bronze", "shield", c + (.02, -.055, .06), K @ turn(x=90))
    t.socket("hit", "blade", g + (0, -.72, 0)); return t.finish(tone=.66)

def archer(team):
    t = Thing(f"archer-{team}", team, quiet=.80); blue = team == "blue"
    t.bone("pelvis", "root", (0, 0, .56)); t.bone("chest", "pelvis", (0, 0, .66)); t.bone("head", "chest", (0, -.02, 1.00)); legs(t, .54, .31, .10, .095, .092, .23)
    t.add(box(.23, .19, .15, (1.1, 1.05)), "dark", "pelvis", (0, 0, .58), bevel=.018); t.add(ring(.125, .045, .05, 8), "bronze", "pelvis", (0, 0, .65), bevel=.007)
    # a coat that opens in front: what tells him from the fighter at first sight
    for a, L in ((58, .33), (110, .37), (180, .40), (250, .37), (302, .33)): K = turn(z=a); t.add(slab([(-.075, .0), (.075, .0), (.115, -L), (.0, -L - .05), (-.115, -L)], .022), "cloth", "pelvis", K @ np.array([0, -.135, .66]), K @ turn(x=-14), bevel=.005)
    t.add(box(.23, .19, .32, (1.45, 1.15)), "stone", "chest", (0, .0, .83), bevel=.028); t.add(box(.13, .05, .30, (1.4, 1)), "leather", "chest", (0, -.12, .84), turn(y=-28), bevel=.01); t.add(gem(.05, .06, .06, 6), "crystal", "chest", (0, -.165, .88), turn(x=90))
    if blue: t.add(turned([(-.05, .12), (.02, .115), (.075, .06), (.09, .02)], 9), "enamel", "chest", (.225, .0, .955), turn(y=30), bevel=.009, mirror=True)
    else: t.add(box(.21, .22, .07, (.55, .6)), "enamel", "chest", (.225, .0, .965), turn(y=28), bevel=.016, mirror=True); t.add(turned([(0, .045), (.20, 0)], 5), "horn", "chest", (.255, .0, .980), turn(y=52), mirror=True)
    arm(t, "l", (.21, .0, .93), (.27, -.14, .78), (.13, -.36, .80), .098); arm(t, "r", (.21, .0, .93), (.31, .02, .74), (.17, -.17, .79), .098)
    # hood
    old = len(t.P)
    t.add(turned([(-.10, .100), (.01, .118), (.08, .105), (.14, .055), (.17, .01)], 9, (1, 1.12)), "cloth", "head", (0, -.015, 1.12), bevel=.006); t.add(tube([(0, .06, .10), (0, .16, .11), (0, .27, .03)], [.075, .055, .004], 6), "cloth", "head", (0, -.02, 1.13)); t.add(turned([(-.02, .088), (.02, .088)], 8, (1, 1.15)), "coal", "head", (0, -.105, 1.095), turn(x=90)); t.add(box(.042, .02, .026), "crystal", "head", (.036, -.130, 1.105), turn(y=14 if blue else -14), mirror=True); t.add(ring(.107, .025, .045, 9, -120, 120), "bronze", "head", (0, -.018, 1.185), bevel=.004)
    if blue: t.add(slab([(-.035, 0), (.035, 0), (.05, .11), (0, .22), (-.05, .11)], .025), "enamel", "head", (.0, -.10, 1.19), turn(x=20), bevel=.008)
    else: t.add(turned([(0, .042), (.25, 0)], 5), "horn", "head", (.080, -.03, 1.20), turn(y=38, x=8), mirror=True)
    for i in range(old, len(t.P)): t.P[i] = (t.P[i] - (0, -.02, 1.0)) * 1.22 + (0, -.02, 1.0)
    # a wide crossbow, held level, so its bow reads from above
    c = np.array([.0, -.36, .86]); t.bone("bow", "chest", c); t.add(box(.062, .62, .072, (.8, 1)), "wood", "bow", c + (0, .07, 0), bevel=.010); t.add(box(.075, .12, .085), "bronze", "bow", c + (0, -.20, .004), bevel=.010); t.add(box(.07, .10, .15, (1, .8)), "wood", "bow", c + (0, .33, -.05), bevel=.012)
    for s, k in (("l", 1), ("r", -1)):
        t.bone(f"limb_{s}", "bow", c + (.03 * k, -.22, .02)); t.add(tube([(.02 * k, 0, 0), (.20 * k, -.07, 0), (.38 * k, -.01, 0), (.52 * k, .14, 0), (.545 * k, .08, 0)], [.042, .046, .036, .020, .004], 6, (0, 0, 1)), "steel" if blue else "horn", f"limb_{s}", c + (0, -.22, .02)); t.add(box(.13, .085, .085), "enamel", f"limb_{s}", c + (.18 * k, -.285, .02), turn(z=16 * k), bevel=.016)
        t.bone(f"string_{s}", "bow", c + (.51 * k, -.09, .03)); t.add(box(.51, .014, .014), "crystal", f"string_{s}", c + (.255 * k, -.09, .03))
    t.bone("bolt", "bow", c + (0, -.12, .05)); t.add(tube([(0, .0, 0), (0, -.26, 0)], .012, 5), "crystal", "bolt", c + (0, -.12, .05)); t.add(gem(.035, .10, .04, 4), "crystal", "bolt", c + (0, -.38, .05), turn(x=90))
    # quiver
    K = turn(y=24, x=-8); q = np.array([-.03, .165, .86]); t.add(turned([(-.17, .055), (.12, .075)], 7), "leather", "chest", q, K, bevel=.008); t.add(turned([(.09, .084), (.13, .084)], 7), "bronze", "chest", q, K)
    for i, (x, y) in enumerate(((0, .03), (-.035, -.02), (.035, -.02))): t.add(gem(.030, .11, .05, 4), "crystal", "chest", q + K @ np.array([x, y, .19 + .02 * i]), K)
    t.socket("fx", "bow", c + (0, -.45, .05)); return t.finish(tone=.66)

def ram(team):
    """Not a cart but a beast: a forged ram that carries its own furnace. Its horns are the widest thing on the road."""
    t = Thing(f"ram-{team}", team, scale=.80, quiet=.80); blue = team == "blue"
    t.bone("pelvis", "root", (0, .30, .72)); t.bone("chest", "pelvis", (0, -.10, .78)); t.bone("neck", "chest", (0, -.42, .88)); t.bone("head", "neck", (0, -.66, .92))
    for n, x, y, up in (("fl", .25, -.32, "chest"), ("fr", -.25, -.32, "chest"), ("bl", .25, .42, "pelvis"), ("br", -.25, .42, "pelvis")):
        b = .06 if n[0] == "b" else -.03; t.bone(f"thigh_{n}", up, (x, y, .64)); t.bone(f"shin_{n}", f"thigh_{n}", (x, y + b, .34)); t.bone(f"foot_{n}", f"shin_{n}", (x, y, .10))
        t.add(box(.18, .22, .36, (1.35, 1.65)), "stone", f"thigh_{n}", (x, y + b * .5, .50), bevel=.03); t.add(box(.13, .14, .28, (1.05, 1.1)), "dark", f"shin_{n}", (x, y + b * .5, .22), bevel=.014); t.add(ring(.085, .05, .06, 7), "bronze", f"shin_{n}", (x, y + b * .8, .29)); t.add(box(.18, .23, .13, (.82, .75), (0, .02)), "iron", f"foot_{n}", (x, y - .02, .065))
    t.add(box(.62, .56, .46, (.78, .86)), "stone", "pelvis", (0, .33, .76), bevel=.09); t.add(box(.74, .58, .54, (.74, .90)), "stone", "chest", (0, -.16, .82), bevel=.10); t.add(box(.32, .34, .34, (.9, .9)), "dark", "neck", (0, -.48, .86), turn(x=18), bevel=.03)
    # plates over the back in the colour of the team, the furnace between them
    for y, bone in ((-.20, "chest"), (.30, "pelvis")):
        for k in (1, -1):
            if blue: t.add(turned([(-.22, .15), (.22, .15)], 7, (1.15, .55)), "enamel", bone, (.19 * k, y, .985), turn(y=30 * k) @ turn(x=90), bevel=.020)
            else: t.add(box(.23, .43, .08, (.86, .80)), "enamel", bone, (.20 * k, y, 1.0), turn(y=26 * k), bevel=.024); t.add(turned([(0, .06), (.24, 0)], 5), "horn", bone, (.29 * k, y - .10, 1.0), turn(y=46 * k)); t.add(turned([(0, .06), (.21, 0)], 5), "horn", bone, (.29 * k, y + .12, 1.0), turn(y=46 * k))
            t.add(box(.035, .46, .06), "bronze", bone, (.305 * k, y, .915), turn(y=26 * k))
    t.add(turned([(-.02, .13), (.07, .15), (.13, .13), (.13, .085), (.06, .08)], 9), "iron", "pelvis", (0, .60, .97), turn(x=-20)); t.add(turned([(0, .082), (.045, .06), (.06, 0)], 7), "ember", "pelvis", (0, .62, 1.03), turn(x=-20))
    t.add(tube([(0, 0, 0), (0, .10, .04), (0, .17, -.06), (0, .18, -.20)], [.07, .06, .05, .015], 6), "dark", "pelvis", (0, .58, .82))
    # what it is for: a tree trunk with an iron head, carried over the back to break a gate
    q = np.array([0, -.10, 1.27]); t.bone("log", "chest", q); t.add(turned([(-.86, .125), (-.80, .145), (.80, .145), (.86, .125)], 7), "wood", "log", q, turn(x=90))
    for y in (-.46, .62): t.add(turned([(-.05, .172), (.05, .172)], 7), "bronze", "log", q + (0, y, 0), turn(x=90))
    for y in (-.18, .44): t.add(box(.36, .12, .22, (.72, 1)), "iron", "log", q + (0, y, -.14))
    t.add(turned([(-.14, .19), (.10, .225), (.20, .20), (.34, .09)] if blue else [(-.14, .19), (.08, .215), (.14, .16), (.46, 0)], 8), "steel", "log", q + (0, -.92, 0), turn(x=90), bevel=.022); t.add(turned([(-.03, .215), (.03, .215)], 8), "bronze", "log", q + (0, -.80, 0), turn(x=90))
    t.add(slab([(-.17, 0), (.17, 0), (.15, .40), (0, .52), (-.15, .40)], .030), "cloth", "log", q + (0, .30, .165), turn(x=90))
    # head: a bronze wedge with a flat, heavy brow
    t.add(box(.31, .36, .30, (.86, .80), (0, .03)), "bronze", "head", (0, -.78, .92), bevel=.035); t.add(box(.20, .20, .19, (1.15, 1.1)), "iron", "head", (0, -.96, .83), turn(x=12), bevel=.026); t.add(box(.27, .12, .19, (.85, .8)), "steel", "head", (0, -.965, 1.0), turn(x=-14), bevel=.024); t.add(box(.030, .075, .045), "crystal", "head", (.152, -.875, .945), turn(x=20), mirror=True); t.add(box(.20, .12, .04, (.7, .7)), "enamel", "head", (0, -.80, 1.085), bevel=.010)
    a = np.linspace(-.3, 4.9, 11); r = np.linspace(.25, .10, 11); w = np.linspace(.105, .034, 11); w[-1] = .006; path = np.stack([.20 + .26 * np.linspace(0, 1, 11) ** .7, .06 + np.sin(a) * r * 1.2, .02 + np.cos(a) * r], 1); path[0] = (.08, -.05, .13)
    t.add(tube(path, w, 6, (1, 0, 0)), "horn", "head", (0, -.74, .97), edge=1, mirror=True)
    for i in (3, 6): d = path[i + 1] - path[i]; x = unit(np.cross((1, 0, 0), d)); t.add(turned([(-.022, w[i] * 1.20), (.022, w[i] * 1.15)], 6), "gold", "head", path[i] + (0, -.74, .97), np.stack([np.cross(x, unit(d)), x, unit(d)], 1), mirror=True)
    t.socket("hit", "log", (0, -1.36, 1.27)); return t.finish(tone=.66)

ALL = {"fighter": fighter, "archer": archer, "ram": ram}

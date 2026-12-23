"""The Smith and the three camps. All of one family: old stone, iron and bronze with fire inside. Amber is nobody's colour, so it is theirs."""
import numpy as np
from world.kit import *


def smith():
    """A giant with a furnace in his chest and a hammer as big as a hero. Two seals ride on his shoulders, where the camera sees them best."""
    t = Thing("smith"); t.bone("pelvis", "root", (0, 0, 1.55)); t.bone("chest", "pelvis", (0, .02, 1.90)); t.bone("head", "chest", (0, -.24, 2.92)); t.bone("jaw", "head", (0, -.42, 2.86))
    for s, k in (("l", 1), ("r", -1)): t.bone(f"thigh_{s}", "pelvis", (.40 * k, 0, 1.45)); t.bone(f"shin_{s}", f"thigh_{s}", (.42 * k, -.02, .84)); t.bone(f"foot_{s}", f"shin_{s}", (.44 * k, .02, .26))
    t.add(box(.46, .50, .74, (1.18, 1.15)), "dark", "thigh_l", (.41, -.01, 1.15), bevel=.05, mirror=True); t.add(box(.52, .54, .66, (.84, .84)), "stone", "shin_l", (.43, .0, .56), bevel=.06, mirror=True); t.add(box(.42, .16, .36, (.6, .8)), "iron", "shin_l", (.43, -.27, .88), turn(x=6), bevel=.035, mirror=True); t.add(box(.60, .62, .10), "bronze", "shin_l", (.43, 0, .33), bevel=.02, mirror=True); t.add(box(.60, .96, .28, (.80, .66), (0, .10)), "iron", "foot_l", (.45, -.14, .14), bevel=.05, mirror=True)
    # hips, belt and a leather apron with bronze studs
    t.add(box(1.02, .74, .52, (1.15, 1.08)), "dark", "pelvis", (0, .02, 1.62), bevel=.07); t.add(ring(.66, .14, .20, 14), "bronze", "pelvis", (0, .02, 1.86), bevel=.025); t.add(gem(.17, .16, .16, 6), "ember", "pelvis", (0, -.72, 1.86), turn(x=90)); t.bone("apron", "pelvis", (0, -.50, 1.74)); t.add(slab([(-.42, 0), (.42, 0), (.50, -.70), (.26, -.98), (0, -.88), (-.26, -.98), (-.50, -.70)], .07), "leather", "apron", (0, -.52, 1.76), turn(x=-6), bevel=.018); t.add(slab([(-.36, -.06), (.36, -.06), (.36, -.13), (-.36, -.13)], .10), "bronze", "apron", (0, -.52, 1.76), turn(x=-6))
    for x in (-.36, .36): t.add(turned([(0, .055), (.05, .02)], 6), "gold", "apron", (x, -.60, 1.18), turn(x=90))
    # the furnace: an open grate in the chest, a chimney on the back
    t.add(box(1.26, .86, .98, (1.36, 1.12), (0, .02)), "stone", "chest", (0, .04, 2.38), bevel=.12); t.add(box(.78, .10, .60, (1.15, 1)), "iron", "chest", (0, -.42, 2.38), turn(x=-5), bevel=.04); t.add(box(.60, .06, .42, (1.15, 1)), "hot", "chest", (0, -.455, 2.38), turn(x=-5), bevel=.01)
    for x in (-.20, 0, .20): t.add(box(.06, .07, .48), "iron", "chest", (x, -.50, 2.38), turn(x=-5, y=6 * np.sign(x)), bevel=.012)
    t.add(box(.86, .14, .10), "bronze", "chest", (0, -.46, 2.69), turn(x=-5), bevel=.02); t.add(box(1.0, .5, .26, (.8, .7)), "dark", "chest", (0, .18, 2.93), bevel=.07)
    for x, h in ((.30, .62), (-.30, .46)): t.add(turned([(-.2, .19), (h - .10, .15), (h - .08, .20), (h, .20), (h, .12), (h - .08, .11)], 9), "iron", "chest", (x, .48, 2.80), turn(x=-14), bevel=.015); t.add(turned([(0, .115), (.05, .05), (.08, 0)], 7), "ember", "chest", np.array([x, .48, 2.80]) + turn(x=-14) @ np.array([0, 0, h - .06]), turn(x=-14))
    # head: low between the shoulders, a brow of iron, a beard of forged plates
    t.add(box(.52, .54, .46, (.80, .80), (0, .03)), "stone", "head", (0, -.40, 3.04), bevel=.07); t.add(box(.56, .20, .15, (.9, .6)), "iron", "head", (0, -.62, 3.15), turn(x=-16), bevel=.03); t.add(box(.12, .06, .07), "hot", "head", (.125, -.675, 3.06), turn(y=16), mirror=True); t.add(box(.13, .15, .19, (.6, .5)), "pale", "head", (0, -.69, 3.02), bevel=.025); t.add(ring(.27, .07, .09, 10), "gold", "head", (0, -.38, 3.26), bevel=.012)
    for i in range(5): a = np.radians(-60 + 30 * i); t.add(turned([(0, .07), (.20 + .06 * (i == 2), 0)], 5), "gold", "head", (np.sin(a) * .27, -.38 - np.cos(a) * .27, 3.28), turn(x=14 * np.cos(a), y=14 * np.sin(a)))
    for x, L, y in ((0, .40, -.72), (.15, .33, -.68), (-.15, .33, -.68), (.27, .26, -.58), (-.27, .26, -.58)): t.add(box(.15, .09, L, (1.15, 1.2)), "bronze" if x == 0 else "iron", "jaw", (x, y, 2.90 - L / 2 + .06), turn(x=-10, y=-14 * x), bevel=.022)
    # shoulders with the two seals
    t.add(turned([(-.16, .46), (.04, .48), (.24, .36), (.34, .16)], 9, (1, 1.05)), "iron", "chest", (.96, .06, 2.78), turn(y=20), bevel=.04, mirror=True); t.add(ring(.47, .08, .10, 12), "bronze", "chest", (.98, .06, 2.70), turn(y=20), bevel=.015, mirror=True)
    for s, k in (("l", 1), ("r", -1)):
        K = turn(y=20 * k); c = np.array([1.08 * k, .02, 3.20]); b = f"seal_{s}"; t.bone(b, "chest", c); t.add(turned([(-.05, .40), (.05, .40)], 8, phase=22.5), "gold", b, c, K, bevel=.02); t.add(turned([(.04, .30), (.07, .30)], 8, phase=22.5), "crystal", b, c, K); t.add(box(.10, .52, .06), "gold", b, c + K @ np.array([0, 0, .09]), K, bevel=.012); t.add(box(.52, .10, .06), "gold", b, c + K @ np.array([0, 0, .09]), K, bevel=.012); t.add(gem(.13, .16, .06, 6), "hot", b, c + K @ np.array([0, 0, .10]), K)
        for i in range(4): a = np.radians(90 * i + 45); t.add(turned([(0, .05), (.13, 0)], 4), "gold", b, c + K @ np.array([np.sin(a) * .39, np.cos(a) * .39, .0]), K @ turn(z=-90 * i - 45) @ turn(x=-78))
    # arms. The right hand holds the hammer
    for s, k in (("l", 1), ("r", -1)):
        M = lambda x, y, z: np.array([x * k, y, z]); t.bone(f"arm_{s}", "chest", M(1.02, .06, 2.62)); t.bone(f"fore_{s}", f"arm_{s}", M(1.16, .08, 1.92)); t.bone(f"hand_{s}", f"fore_{s}", M(1.18, -.12, 1.26))
        t.add(box(.42, .44, .76, (1.1, 1.1)), "dark", f"arm_{s}", M(1.10, .07, 2.24), turn(y=-10 * k), bevel=.05); t.add(box(.60, .62, .72, (.76, .76)), "stone", f"fore_{s}", M(1.17, -.02, 1.62), turn(x=-16), bevel=.07); t.add(box(.66, .68, .12), "bronze", f"fore_{s}", M(1.18, -.09, 1.38), turn(x=-16), bevel=.02); t.add(box(.64, .14, .40, (.7, .9)), "iron", f"fore_{s}", M(1.17, -.32, 1.72), turn(x=-16), bevel=.03); t.add(box(.42, .46, .40, (.95, .95)), "stone", f"hand_{s}", M(1.18, -.14, 1.18), bevel=.06)
        for y in (-.30, -.14, .02): t.add(box(.14, .13, .26), "dark", f"hand_{s}", M(1.02, y, 1.04), turn(y=18 * k), bevel=.03)
    c = np.array([-1.18, -.14, 1.12]); t.bone("hammer", "hand_r", c); t.add(tube([(0, .55, 0), (0, -1.55, 0)], .075, 8, (1, 0, 0)), "wood", "hammer", c)
    for y in (-.9, -.45, .45): t.add(turned([(-.05, .10), (.05, .10)], 8), "bronze", "hammer", c + (0, y, 0), turn(x=90), bevel=.012)
    h = c + (0, -1.62, 0); t.add(box(.62, .66, .74, (.92, .92)), "iron", "hammer", h, bevel=.05)
    for k in (1, -1): t.add(box(.78, .80, .30, (1.08 if k > 0 else .92, 1.08 if k > 0 else .92)), "steel", "hammer", h + (0, 0, .48 * k), bevel=.06); t.add(box(.70, .72, .08), "bronze", "hammer", h + (0, 0, .30 * k), bevel=.014); t.add(slab([(0, .17), (.13, 0), (0, -.17), (-.13, 0)], .05), "ember", "hammer", h + (.315 * k, 0, 0), turn(z=90), bevel=.01)
    t.socket("strike", "hammer", h + (0, 0, -.62)); t.socket("seal_l", "seal_l", (1.08, .02, 3.3)); t.socket("seal_r", "seal_r", (-1.08, .02, 3.3)); return t.finish(light=(.36, .78), reach=.5, moss=.35)

def quad(t, legs, w, paint="stone", foot="dark", toe="horn"):
    """Four legs. legs: name, bone it hangs on, hip, knee, ankle."""
    for n, up, hip, knee, ankle in legs:
        for s, k in (("l", 1), ("r", -1)):
            h, m, a = (np.array([p[0] * k, p[1], p[2]]) for p in (hip, knee, ankle)); b = n + s; t.bone(f"thigh_{b}", up, h); t.bone(f"shin_{b}", f"thigh_{b}", m); t.bone(f"foot_{b}", f"shin_{b}", a)
            for p, q, bone, r, pt, tp in ((h, m, f"thigh_{b}", w * 1.15, paint, 1.45), (m, a, f"shin_{b}", w * .78, foot, 1.25)): d = q - p; L = np.linalg.norm(d); z = -d / L; x = unit(np.cross((0, 1, .001), z)); t.add(box(r, r * 1.15, L * 1.12, (tp, tp)), pt, bone, (p + q) / 2, np.stack([x, np.cross(z, x), z], 1), bevel=r * .13)
            t.add(box(w * 1.15, w * 1.7, a[2] + .02, (.8, .7), (0, w * .1)), paint, f"foot_{b}", (a[0], a[1] - w * .35, a[2] / 2), bevel=w * .12)
            for x in (-.36, 0, .36): t.add(turned([(0, w * .17), (w * .55, 0)], 4), toe, f"foot_{b}", (a[0] + x * w, a[1] - w * 1.1, a[2] * .32), turn(x=78))

def fang():
    """A hound of slate: all shoulders, ridge and jaw."""
    t = Thing("fang", scale=1.12); t.bone("pelvis", "root", (0, .42, .86)); t.bone("chest", "pelvis", (0, .0, .92)); t.bone("neck", "chest", (0, -.44, 1.02)); t.bone("head", "neck", (0, -.80, 1.14)); t.bone("jaw", "head", (0, -.86, 1.04)); t.bone("tail", "pelvis", (0, .74, .92))
    quad(t, (("f", "chest", (.30, -.30, .80), (.32, -.22, .42), (.32, -.30, .10)), ("b", "pelvis", (.27, .50, .78), (.29, .36, .44), (.29, .58, .10))), .17)
    t.add(box(.50, .62, .44, (.86, .92)), "stone", "pelvis", (0, .42, .84), bevel=.08); t.add(box(.72, .66, .60, (.74, .84), (0, .03)), "stone", "chest", (0, -.16, .92), bevel=.11); t.add(box(.40, .44, .40, (.85, .85)), "dark", "neck", (0, -.58, 1.06), turn(x=28), bevel=.05)
    for y, h, b in ((-.52, .30, "neck"), (-.34, .44, "chest"), (-.10, .40, "chest"), (.14, .33, "chest"), (.38, .27, "pelvis"), (.62, .20, "pelvis")): t.add(slab([(-.13, -.06), (.13, -.06), (.05, h * .6), (-.10, h)], .10), "dark", b, (0, y, 1.20 - max(0, y) * .16), turn(z=90, x=0), bevel=.022); t.add(gem(.055, h * .55, .05, 4), "crystal", b, (.14, y, 1.16 - max(0, y) * .16), turn(y=24, x=-24), mirror=True)
    t.add(tube([(0, 0, 0), (0, .24, .12), (0, .46, .10), (0, .66, -.04)], [.11, .10, .08, .005], 6), "dark", "tail", (0, .70, .92)); t.add(box(.42, .34, .32, (.84, .8)), "stone", "head", (0, -.86, 1.20), bevel=.05); t.add(box(.28, .38, .17, (.75, .92)), "stone", "head", (0, -1.12, 1.17), turn(x=6), bevel=.035); t.add(box(.10, .08, .06), "coal", "head", (0, -1.32, 1.20), bevel=.01); t.add(box(.36, .12, .09, (.9, .6)), "iron", "head", (0, -.99, 1.33), turn(x=-18), bevel=.02); t.add(box(.09, .06, .055), "hot", "head", (.135, -1.045, 1.265), turn(y=22, z=16), mirror=True); t.add(slab([(-.08, 0), (.08, 0), (.03, .27)], .07), "dark", "head", (.15, -.76, 1.33), turn(y=18, x=-18), bevel=.014, mirror=True)
    t.add(box(.25, .40, .10, (1.05, 1)), "dark", "jaw", (0, -1.06, 1.01), bevel=.022)
    for y in (-1.27, -1.13): t.add(turned([(0, .034), (.16 if y < -1.2 else .10, 0)], 4), "horn", "head", (.095, y, 1.11), turn(x=180), mirror=True); t.add(turned([(0, .028), (.12, 0)], 4), "horn", "jaw", (.09, y + .04, 1.05), mirror=True)
    t.socket("hit", "head", (0, -1.32, 1.06)); return t.finish(light=(.24, .62), moss=.15)

def shell():
    """A walking hill: six-sided plates of rock, moss on them and fire between them."""
    t = Thing("shell", scale=.82); t.bone("pelvis", "root", (0, .20, .62)); t.bone("neck", "pelvis", (0, -.72, .56)); t.bone("head", "neck", (0, -1.0, .62)); t.bone("tail", "pelvis", (0, .86, .48))
    quad(t, (("f", "pelvis", (.54, -.44, .56), (.66, -.50, .32), (.68, -.52, .11)), ("b", "pelvis", (.52, .52, .54), (.64, .54, .32), (.66, .60, .11))), .24)
    t.add(turned([(-.26, .72), (-.10, .86), (.10, .80), (.30, .52), (.36, .10)], 12, (1, 1.14)), "ember", "pelvis", (0, .06, .74), tint=.55); t.add(turned([(-.30, .60), (-.16, .84)], 12, (1, 1.14)), "dark", "pelvis", (0, .06, .74))
    g = np.random.default_rng(4)
    for n, r, z, tilt, size, h in ((1, 0, 1.12, 0, .38, .24), (6, .52, .96, 34, .335, .24), (12, .84, .65, 68, .27, .20)):
        for i in range(n): a = 360 * i / n + (15 if n == 12 else 0); K = turn(z=a) @ turn(x=tilt); t.add(turned([(-.06, size * 1.02), (h * .55, size * .86), (h * g.uniform(.9, 1.3), size * .36)], 6, phase=30), "shell", "pelvis", turn(z=a) @ np.array([0, -r, 0]) * (1, 1.14, 1) + (0, .06, z), K, bevel=.025, tint=g.uniform(.8, 1.2) * np.array([1, g.uniform(.95, 1.1), .95]))
    for i in range(5): a = 72 * i + 20; t.add(gem(.06, .24, .06, 5), "dark", "pelvis", turn(z=a) @ np.array([0, -.26, 0]) + (0, .06, 1.26), turn(z=a, x=0) @ turn(x=24))
    t.add(tube([(0, .1, .02), (0, -.20, .02), (0, -.42, .06)], [.20, .17, .15], 7), "dark", "neck", (0, -.68, .56)); t.add(box(.40, .42, .32, (.78, .8), (0, .03)), "stone", "head", (0, -1.16, .66), bevel=.06); t.add(box(.28, .22, .18, (.8, .7)), "horn", "head", (0, -1.38, .60), turn(x=16), bevel=.04); t.add(box(.08, .07, .055), "hot", "head", (.165, -1.27, .72), turn(z=20, y=14), mirror=True); t.add(turned([(0, .07), (.20, 0)], 5), "dark", "head", (.13, -1.06, .82), turn(x=-28, y=18), mirror=True); t.add(tube([(0, 0, 0), (0, .22, -.06), (0, .40, -.16)], [.11, .08, .01], 6), "dark", "tail", (0, .84, .46))
    t.socket("slam", "root", (0, 0, .05)); return t.finish(light=(.34, .80), moss=.75, reach=.4)

def ember():
    """A fire drake: a long tail, a tall neck and a fan of flames. The only camp that stands upright, because it shoots."""
    t = Thing("ember", scale=1.15); t.bone("pelvis", "root", (0, .30, .58)); t.bone("chest", "pelvis", (0, -.08, .68)); t.bone("neck", "chest", (0, -.34, .86)); t.bone("neck2", "neck", (0, -.46, 1.22)); t.bone("head", "neck2", (0, -.52, 1.56)); t.bone("jaw", "head", (0, -.58, 1.52)); t.bone("tail1", "pelvis", (0, .56, .54)); t.bone("tail2", "tail1", (0, .92, .40)); t.bone("tail3", "tail2", (.0, 1.26, .28))
    quad(t, (("f", "chest", (.26, -.20, .62), (.42, -.12, .38), (.40, -.24, .09)), ("b", "pelvis", (.26, .36, .54), (.42, .24, .34), (.40, .44, .09))), .14, "scale", "coal")
    t.add(box(.46, .58, .36, (.80, .9)), "scale", "pelvis", (0, .28, .58), bevel=.07); t.add(box(.52, .50, .46, (.72, .84)), "scale", "chest", (0, -.14, .72), bevel=.09); t.add(box(.32, .44, .20, (1.1, 1)), "horn", "chest", (0, -.22, .54), turn(x=20), bevel=.04)
    t.add(tube([(0, .06, -.10), (0, -.06, .14), (0, -.12, .38)], [.21, .16, .135], 7), "scale", "neck", (0, -.34, .86)); t.add(tube([(0, .02, -.04), (0, -.04, .16), (0, -.06, .36)], [.14, .125, .11], 7), "scale", "neck2", (0, -.46, 1.22))
    for z, y, b in ((.92, -.52, "neck"), (1.08, -.57, "neck"), (1.24, -.60, "neck2"), (1.40, -.62, "neck2")): t.add(box(.17, .06, .13, (1.1, 1)), "ember", b, (0, y, z), turn(x=-14), bevel=.012)
    t.add(box(.32, .36, .23, (.8, .8), (0, .02)), "scale", "head", (0, -.64, 1.64), bevel=.045); t.add(box(.22, .32, .12, (.75, .9)), "scale", "head", (0, -.90, 1.62), turn(x=5), bevel=.025); t.add(box(.20, .34, .08), "coal", "jaw", (0, -.84, 1.505), bevel=.018); t.add(box(.15, .28, .05), "hot", "jaw", (0, -.82, 1.555)); t.add(box(.07, .05, .05), "hot", "head", (.12, -.80, 1.70), turn(y=18, z=14), mirror=True); t.add(tube([(0, 0, 0), (.05, .16, .10), (.07, .34, .14), (.05, .46, .24)], [.055, .045, .03, .003], 5), "horn", "head", (.10, -.56, 1.74), mirror=True)
    for i, a in enumerate((-66, -40, -14, 14, 40, 66)): t.add(slab([(-.07, 0), (.07, 0), (.10, .24), (0, .52 - .04 * abs(i - 2.5)), (-.10, .24)], .035), "ember" if i % 2 else "hot", "neck2", (0, -.40, 1.44), turn(x=-26) @ turn(y=a) , bevel=.008, tint=.8)
    for y, z, h, b in ((-.12, .92, .32, "chest"), (.08, .88, .36, "chest"), (.28, .76, .32, "pelvis"), (.46, .72, .26, "pelvis")): t.add(gem(.085, h, .08, 5), "ember", b, (0, y, z), turn(x=-26), tint=.9)
    for a, b, r0, r1, n in (((0, .50, .55), (0, .94, .40), .16, .115, "tail1"), ((0, .90, .41), (0, 1.28, .28), .115, .08, "tail2"), ((0, 1.24, .29), (0, 1.66, .26), .08, .03, "tail3")): t.add(tube([a, tuple(np.add(a, b) / 2), b], [r0, (r0 + r1) / 2, r1], 6), "scale", n); t.add(gem(.05, .20, .04, 4), "ember", n, np.add(a, b) / 2 + (0, 0, r1), turn(x=-34))
    t.add(gem(.10, .30, .14, 5), "hot", "tail3", (0, 1.68, .27), turn(x=-80)); t.socket("shot", "head", (0, -1.10, 1.58)); return t.finish(light=(.34, .80))

ALL = {"smith": smith, "fang": fang, "shell": shell, "ember": ember}

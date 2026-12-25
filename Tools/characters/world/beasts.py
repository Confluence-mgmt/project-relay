"""The Smith and the three camps. All of one family: old stone, iron and bronze with fire inside. Amber is nobody's colour, so it is theirs."""
import numpy as np
from world.kit import *


def smith():
    """A giant with a furnace in his chest, a beard of forged plates and a hammer hot from the fire, as big as a hero. Two seals ride on his shoulders, where the camera sees them best."""
    t = Thing("smith"); t.bone("pelvis", "root", (0, 0, 1.55)); t.bone("chest", "pelvis", (0, .02, 1.90)); t.bone("head", "chest", (0, -.26, 2.86)); t.bone("jaw", "head", (0, -.52, 2.86))
    for s, k in (("l", 1), ("r", -1)): t.bone(f"thigh_{s}", "pelvis", (.40 * k, 0, 1.45)); t.bone(f"shin_{s}", f"thigh_{s}", (.42 * k, -.02, .84)); t.bone(f"foot_{s}", f"shin_{s}", (.44 * k, .02, .26))
    t.add(turned([(-.40, .25), (.05, .33), (.38, .30)], 8), "leather", "thigh_l", (.41, -.01, 1.15), smooth=True, mirror=True); t.add(turned([(-.36, .235), (-.05, .30), (.30, .33), (.38, .30)], 8), "leather", "shin_l", (.43, .0, .60), bevel=.02, mirror=True)
    t.add(slab([(-.20, .22), (0, .34), (.20, .22), (.16, -.30), (-.16, -.30)], .10), "iron", "shin_l", (.43, -.30, .66), turn(x=4), bevel=.03, mirror=True); t.add(turned([(-.05, .36), (.05, .36)], 8), "bronze", "shin_l", (.43, 0, .92), mirror=True)
    # boots with a heel, a thick sole and an iron cap over the toes
    t.add(turned([(0, .29), (.26, .27), (.38, .32)], 8, (1, 1.12)), "leather", "foot_l", (.45, .06, .10), bevel=.02, mirror=True); t.add(box(.50, .62, .30, (.80, .60), (0, .14)), "leather", "foot_l", (.45, -.30, .22), bevel=.05, mirror=True); t.add(turned([(-.02, .30), (.16, .29), (.28, .19), (.33, .06)], 9, (1, 1.12)), "iron", "foot_l", (.45, -.56, .06), bevel=.025, mirror=True); t.add(box(.60, 1.02, .10, (.96, .96)), "coal", "foot_l", (.45, -.22, .05), bevel=.02, mirror=True); t.add(box(.52, .10, .09), "bronze", "foot_l", (.45, -.34, .37), turn(x=24), bevel=.015, mirror=True)
    # hips, belt and a leather apron
    t.add(box(1.02, .74, .52, (1.15, 1.08)), "leather", "pelvis", (0, .02, 1.62), bevel=.07); t.add(ring(.66, .14, .20, 14), "bronze", "pelvis", (0, .02, 1.86), bevel=.025); t.add(turned([(0, .22), (.08, .20), (.12, .12)], 8), "gold", "pelvis", (0, -.68, 1.86), turn(x=90), bevel=.015); t.bone("apron", "pelvis", (0, -.50, 1.74)); t.add(slab([(-.44, 0), (.44, 0), (.54, -.70), (.30, -1.02), (0, -.92), (-.30, -1.02), (-.54, -.70)], .08), "leather", "apron", (0, -.54, 1.76), turn(x=-6), bevel=.018)
    for x in (-.40, .40): t.add(turned([(0, .06), (.05, .02)], 6), "gold", "apron", (x, -.64, 1.18), turn(x=90))
    # the furnace: an open grate in the chest, a chimney on the back
    t.add(box(1.26, .86, .98, (1.36, 1.12), (0, .02)), "stone", "chest", (0, .04, 2.38), bevel=.12); t.add(box(.82, .10, .56, (1.15, 1)), "iron", "chest", (0, -.42, 2.30), turn(x=-5), bevel=.04); t.add(box(.64, .06, .40, (1.15, 1)), "hot", "chest", (0, -.455, 2.30), turn(x=-5), bevel=.01)
    for x in (-.20, 0, .20): t.add(box(.07, .07, .46), "iron", "chest", (x, -.50, 2.30), turn(x=-5, y=6 * np.sign(x)), bevel=.012)
    for k in (1, -1): t.add(slab([(-.12, -.62), (.12, -.62), (.12, .50), (-.12, .50)], .07), "leather", "chest", (.52 * k, -.50, 2.44), turn(x=-6, y=-16 * k), bevel=.015)
    t.add(box(1.24, .62, .26, (.82, .7)), "stone", "chest", (0, .18, 2.93), bevel=.07)
    for x, h in ((.30, .62), (-.30, .46)): t.add(turned([(-.2, .19), (h - .10, .15), (h - .08, .20), (h, .20), (h, .12), (h - .08, .11)], 9), "iron", "chest", (x, .52, 2.80), turn(x=-14), bevel=.015); t.add(turned([(0, .115), (.05, .05), (.08, 0)], 7), "ember", "chest", np.array([x, .52, 2.80]) + turn(x=-14) @ np.array([0, 0, h - .06]), turn(x=-14))
    # the head: few and big shapes. It looks up a little, because everybody sees him from above
    f = turn(x=-20); c = np.array([0, -.52, 3.10]); H = lambda *p: c + f @ np.array(p, float)
    t.add(turned([(-.34, .30), (-.10, .37), (.14, .36), (.30, .24), (.36, .06)], 9, (1, 1.08)), "pale", "head", H(0, .02, .04), f, bevel=.03); t.add(box(.74, .30, .17, (.92, .7), (0, .03)), "iron", "head", H(0, -.27, .13), f @ turn(x=-10), bevel=.04)
    t.add(box(.18, .10, .10, (1.1, .9)), "hot", "head", H(.165, -.38, .015), f @ turn(y=12), bevel=.02, mirror=True); t.add(box(.20, .24, .26, (.55, .5), (0, .05)), "pale", "head", H(0, -.44, -.04), f, bevel=.04); t.add(box(.13, .50, .07, (.7, .9)), "bronze", "head", H(0, .02, .39), f, bevel=.02); t.add(turned([(-.05, .13), (.05, .13)], 8), "bronze", "head", H(.36, .04, .02), f @ turn(y=90), mirror=True)
    for x, L, w, p in ((0, .74, .30, "bronze"), (.25, .60, .24, "iron"), (-.25, .60, .24, "iron"), (.43, .42, .18, "iron"), (-.43, .42, .18, "iron")): t.add(slab([(-w / 2, .04), (w / 2, .04), (w * .56, -L * .55), (0, -L), (-w * .56, -L * .55)], .13), p, "jaw", H(x, -.40 + .30 * abs(x), -.13), f @ turn(x=-24, y=-16 * x), bevel=.03)
    for k in (1, -1): t.add(slab([(0, .06), (.16, .10), (.36, -.02), (.42, -.14), (.18, -.10), (0, -.06)], .10), "iron", "jaw", H(.02 * k, -.50, -.14), f @ (np.diag([k, 1, 1.])), bevel=.025)
    # shoulders with the two seals
    t.add(turned([(-.16, .46), (.04, .50), (.24, .40), (.34, .20)], 10, (1, 1.05)), "iron", "chest", (.98, .06, 2.78), turn(y=20), bevel=.04, mirror=True); t.add(ring(.49, .08, .10, 14), "bronze", "chest", (1.0, .06, 2.70), turn(y=20), mirror=True)
    for s, k in (("l", 1), ("r", -1)):
        K = turn(y=20 * k); c = np.array([1.10 * k, .02, 3.20]); b = f"seal_{s}"; t.bone(b, "chest", c); t.add(turned([(-.05, .42), (.05, .42)], 8, phase=22.5), "gold", b, c, K, bevel=.02); t.add(turned([(.04, .30), (.07, .30)], 8, phase=22.5), "coal", b, c, K); t.add(box(.10, .52, .06), "gold", b, c + K @ np.array([0, 0, .09]), K, bevel=.012); t.add(box(.52, .10, .06), "gold", b, c + K @ np.array([0, 0, .09]), K, bevel=.012); t.add(gem(.17, .18, .06, 6), "hot", b, c + K @ np.array([0, 0, .10]), K)
        for i in range(4): a = np.radians(90 * i + 45); t.add(turned([(0, .06), (.16, 0)], 4), "gold", b, c + K @ np.array([np.sin(a) * .41, np.cos(a) * .41, .0]), K @ turn(z=-90 * i - 45) @ turn(x=-78))
    # arms: stone, with real fists that close round the shaft
    for s, k in (("l", 1), ("r", -1)):
        M = lambda x, y, z: np.array([x * k, y, z]); t.bone(f"arm_{s}", "chest", M(1.02, .06, 2.62)); t.bone(f"fore_{s}", f"arm_{s}", M(1.18, .10, 1.86)); t.bone(f"hand_{s}", f"fore_{s}", M(1.20, -.14, 1.08))
        def limb(a, b, r, paint, bone, **o): a, b = np.array(a), np.array(b); d = b - a; L = np.linalg.norm(d); z = -d / L; x = unit(np.cross((0, 1, .01), z)); t.add(turned([(-L / 2 + p * L, q) for p, q in r], 8), paint, bone, (a + b) / 2, np.stack([x, np.cross(z, x), z], 1), **o)
        A, E, W = M(1.02, .06, 2.62), M(1.18, .10, 1.86), M(1.20, -.14, 1.08); limb(A, E, ((-.02, .19), (.35, .27), (.80, .27), (1, .22)), "stone", f"arm_{s}", smooth=True); limb(E, W, ((.10, .20), (.45, .30), (.80, .33), (1.02, .24)), "iron", f"fore_{s}", bevel=.03); limb(E, W, ((.12, .27), (.24, .27)), "bronze", f"fore_{s}"); limb(E, W, ((.74, .37), (.86, .36)), "bronze", f"fore_{s}")
        for i, y in enumerate((-.21, -.07, .07, .21)): t.add(turned([(-.072, .19), (0, .225 - .012 * abs(i - 1.5)), (.072, .19)], 7), "stone", f"hand_{s}", W + (0, y, 0), turn(x=90))
        t.add(box(.30, .50, .26, (.8, .9)), "stone", f"hand_{s}", W + (.10 * k, 0, .10), bevel=.05); t.add(box(.13, .13, .32, (.8, .8)), "stone", f"hand_{s}", W + (-.16 * k, -.27, .06), turn(y=-34 * k), bevel=.03); t.add(box(.10, .42, .24, (.8, .85)), "iron", f"hand_{s}", W + (.26 * k, 0, .06), turn(y=10 * k), bevel=.03)
    c = np.array([-1.20, -.14, 1.08]); t.bone("hammer", "hand_r", c); t.add(tube([(0, .92, 0), (0, -1.55, 0)], .080, 7, (1, 0, 0)), "wood", "hammer", c)
    for y in (-.95, -.40, .92): t.add(turned([(-.05, .11), (.05, .11)], 8), "bronze", "hammer", c + (0, y, 0), turn(x=90))
    h = c + (0, -1.62, 0); t.add(box(.64, .68, .60, (.96, .96)), "iron", "hammer", h, bevel=.05)
    for k in (1, -1): t.add(turned([(.24, .46), (.56, .50), (.66, .42)] if k > 0 else [(-.66, .42), (-.56, .50), (-.24, .46)], 8, (1, 1.05), phase=22.5), "heated", "hammer", h, bevel=.04); t.add(box(.72, .76, .10), "bronze", "hammer", h + (0, 0, .24 * k), bevel=.02); t.add(slab([(0, .20), (.15, 0), (0, -.20), (-.15, 0)], .06), "hot", "hammer", h + (.33 * k, 0, 0), turn(z=90), bevel=.01)
    t.socket("strike", "hammer", h + (0, 0, -.62)); t.socket("seal_l", "seal_l", (1.10, .02, 3.3)); t.socket("seal_r", "seal_r", (-1.10, .02, 3.3)); return t.finish(light=(.42, .82), reach=.5, moss=.10, side=1024)

def limb(t, a, b, r, paint, bone, n=7, **o):
    """A leg or arm that swells and thins out. r: (how far along, how thick)."""
    a, b = np.array(a, float), np.array(b, float); d = b - a; L = np.linalg.norm(d); z = -d / L; x = unit(np.cross((0, 1, .001), z)); prof = sorted((-(p - .5) * L, q) for p, q in r); t.add(turned(prof, n), paint, bone, (a + b) / 2, np.stack([x, np.cross(z, x), z], 1), smooth=True, **o)

def quad(t, legs, w, paint="stone", foot="dark", toe="horn"):
    """Four legs, thick at the shoulder and thin at the ankle. legs: name, bone it hangs on, hip, knee, ankle."""
    for n, up, hip, knee, ankle in legs:
        for s, k in (("l", 1), ("r", -1)):
            h, m, a = (np.array([p[0] * k, p[1], p[2]]) for p in (hip, knee, ankle)); b = n + s; t.bone(f"thigh_{b}", up, h); t.bone(f"shin_{b}", f"thigh_{b}", m); t.bone(f"foot_{b}", f"shin_{b}", a)
            limb(t, h, m, ((-.22, w * .55), (.05, w * 1.02), (.45, w * .90), (1.0, w * .52), (1.1, w * .34)), paint, f"thigh_{b}"); limb(t, m, a, ((-.14, w * .34), (.10, w * .54), (.6, w * .36), (1.0, w * .34)), paint, f"shin_{b}")
            t.add(box(w * 1.05, w * 1.6, a[2] + .03, (.62, .55), (0, w * .16)), foot, f"foot_{b}", (a[0], a[1] - w * .30, a[2] / 2), bevel=w * .14)
            for x in (-.36, 0, .36): t.add(turned([(0, w * .17), (w * .62, 0)], 4), toe, f"foot_{b}", (a[0] + x * w, a[1] - w * .98, a[2] * .36), turn(x=78))

def fang():
    """A hound of pale ash: all shoulders, ridge and jaw."""
    t = Thing("fang", scale=1.12); t.bone("pelvis", "root", (0, .42, .86)); t.bone("chest", "pelvis", (0, .0, .92)); t.bone("neck", "chest", (0, -.44, 1.02)); t.bone("head", "neck", (0, -.80, 1.14)); t.bone("jaw", "head", (0, -.86, 1.04)); t.bone("tail", "pelvis", (0, .74, .92))
    quad(t, (("f", "chest", (.31, -.30, .84), (.34, -.20, .44), (.34, -.32, .10)), ("b", "pelvis", (.24, .50, .80), (.27, .34, .46), (.27, .60, .11))), .20, "hide", "dark")
    t.add(tube([(0, -.42, .98), (0, -.24, .99), (0, .06, .93), (0, .30, .87)], [.20, .38, .33, .24], 9), "hide", "chest", smooth=True); t.add(tube([(0, .16, .89), (0, .42, .87), (0, .66, .87), (0, .78, .88)], [.20, .27, .22, .08], 8), "hide", "pelvis", smooth=True); t.add(tube([(0, -.26, 1.00), (0, -.50, 1.06), (0, -.78, 1.16)], [.32, .27, .19], 8), "hide", "neck", smooth=True)
    t.add(turned([(-.10, .17), (.06, .21), (.20, .10), (.24, 0)], 6, (1, 1.3)), "dark", "chest", (.27, -.27, 1.10), turn(y=42), bevel=.02, mirror=True)
    for y, h, b in ((-.60, .34, "neck"), (-.40, .50, "chest"), (-.16, .46, "chest"), (.10, .37, "chest"), (.36, .29, "pelvis"), (.60, .21, "pelvis")): t.add(slab([(-.14, -.10), (.14, -.10), (.05, h * .6), (-.12, h)], .10), "dark", b, (0, y, 1.25 - max(0, y) * .26), turn(z=90), bevel=.022); t.add(gem(.050, h * .50, .05, 4), "crystal", b, (.13, y, 1.19 - max(0, y) * .24), turn(y=26, x=-24), mirror=True)
    t.add(tube([(0, 0, 0), (0, .24, .12), (0, .46, .10), (0, .70, -.04)], [.10, .11, .08, .005], 6), "dark", "tail", (0, .70, .88), smooth=True)
    # a big wedge of a head
    t.add(tube([(0, -.68, 1.17), (0, -.86, 1.23), (0, -1.04, 1.21)], [.18, .27, .20], 8), "hide", "head", smooth=True); t.add(box(.31, .46, .20, (.68, .92), (0, .02)), "hide", "head", (0, -1.20, 1.17), turn(x=8), bevel=.05); t.add(box(.13, .10, .08), "coal", "head", (0, -1.44, 1.22), bevel=.02); t.add(box(.48, .16, .11, (.88, .6)), "dark", "head", (0, -1.02, 1.37), turn(x=-20), bevel=.03); t.add(box(.13, .08, .07), "hot", "head", (.165, -1.10, 1.30), turn(y=22, z=16), mirror=True); t.add(slab([(-.10, 0), (.10, 0), (.03, .36)], .08), "dark", "head", (.19, -.80, 1.38), turn(y=22, x=-24), bevel=.016, mirror=True)
    t.add(slab([(-.13, .0), (.13, 0), (.02, -.30)], .05), "dark", "head", (.22, -.86, 1.16), turn(y=-30, z=60), mirror=True, bevel=.01); t.add(box(.28, .44, .11, (1.05, 1)), "dark", "jaw", (0, -1.12, 1.01), bevel=.025)
    for y in (-1.37, -1.20): t.add(turned([(0, .040), (.19 if y < -1.3 else .11, 0)], 4), "horn", "head", (.11, y, 1.11), turn(x=180), mirror=True); t.add(turned([(0, .032), (.13, 0)], 4), "horn", "jaw", (.10, y + .04, 1.05), mirror=True)
    t.socket("hit", "head", (0, -1.42, 1.06)); return t.finish(light=(.42, .82), moss=0, dark=.35)

def shell():
    """A walking hill: slabs of rock grown over each other, moss on them and fire in the gaps."""
    t = Thing("shell", scale=.82); t.bone("pelvis", "root", (0, .20, .62)); t.bone("neck", "pelvis", (0, -.72, .56)); t.bone("head", "neck", (0, -1.0, .62)); t.bone("tail", "pelvis", (0, .86, .48))
    quad(t, (("f", "pelvis", (.54, -.44, .56), (.68, -.52, .32), (.70, -.56, .11)), ("b", "pelvis", (.52, .52, .54), (.66, .56, .32), (.68, .64, .11))), .28, "hide", "dark")
    t.add(turned([(-.26, .72), (-.10, .84), (.08, .76), (.26, .48), (.30, .10)], 12, (1, 1.14)), "ember", "pelvis", (0, .06, .74), tint=.8); t.add(turned([(-.32, .60), (-.16, .84)], 12, (1, 1.14)), "dark", "pelvis", (0, .06, .74))
    g = np.random.default_rng(4); up = lambda x, y: .74 + .34 * np.sqrt(max(0, 1 - (x / 1.0) ** 2 - (y / 1.12) ** 2))
    def plate(x, y, w, d, h, turned_, i): b = "pelvis" if i > 6 else f"slab{i}"; i > 6 or t.bone(b, "pelvis", (x, y + .06, up(x, y))); lean = np.array([x, y * .85, .55 + .2 * h]); z = unit(lean); a = unit(np.cross((0, 1, 0), z)); K = np.stack([a, np.cross(z, a), z], 1) @ turn(z=turned_); t.add(rock(w, d, h, 40 + i, rough=.13), "shell", b, np.array([x, y + .06, up(x, y)]), K, bevel=.035, tint=g.uniform(.75, 1.25) * np.array([1.08, 1, .86]))
    # a ridge of four great slabs, then flanks where no two are alike
    for i, (x, y, w, d, h, a) in enumerate(((.03, -.56, .56, .46, .34, 8), (-.05, -.10, .74, .52, .56, -12), (.06, .38, .62, .44, .46, 14), (-.02, .78, .42, .36, .30, -6), (.55, -.42, .44, .50, .30, 24), (.62, .16, .46, .58, .34, -10), (.50, .66, .40, .38, .26, 30), (-.56, -.34, .48, .62, .34, -18), (-.60, .30, .42, .44, .28, 16), (-.46, .74, .46, .36, .30, -34), (.84, -.10, .30, .40, .22, 0), (-.86, .02, .30, .50, .24, 8), (.30, -.86, .36, .26, .22, 14), (-.30, -.84, .42, .28, .24, -10), (.80, .50, .28, .34, .20, 10), (-.80, .58, .28, .32, .20, -20))): plate(x, y, w, d, h, a, i)
    for x, y, h, a, b in ((-.06, -.16, .42, 6, 1), (.10, .30, .34, -10, 2), (-.02, .66, .24, 8, 3)): t.add(turned([(-.1, .13), (h * .5, .085), (h, 0)], 5), "dark", f"slab{b}", (x, y, up(x, y) + .20), turn(x=-22, y=a), bevel=.014)
    t.add(tube([(0, .1, .02), (0, -.20, .02), (0, -.42, .06)], [.22, .19, .16], 8), "hide", "neck", (0, -.68, .56), smooth=True); t.add(box(.46, .46, .36, (.74, .76), (0, .04)), "hide", "head", (0, -1.18, .67), bevel=.08); t.add(box(.32, .26, .22, (.72, .6)), "horn", "head", (0, -1.42, .60), turn(x=16), bevel=.05); t.add(box(.10, .09, .07), "hot", "head", (.19, -1.30, .74), turn(z=20, y=14), mirror=True); t.add(box(.52, .16, .10, (.8, .7)), "dark", "head", (0, -1.22, .86), turn(x=-12), bevel=.03); t.add(turned([(0, .09), (.28, 0)], 5), "horn", "head", (.17, -1.06, .84), turn(x=-28, y=22), mirror=True); t.add(tube([(0, 0, 0), (0, .22, -.06), (0, .40, -.16)], [.12, .09, .01], 6), "hide", "tail", (0, .84, .46), smooth=True)
    t.paints["hide"] = (np.array((.150, .130, .095)), 0, .9, 0); t.socket("slam", "root", (0, 0, .05)); return t.finish(light=(.42, .84), moss=.62, reach=.4)

def ember():
    """A fire drake: a long tail, a tall neck and a fan of flames. The only camp that stands upright, because it shoots."""
    t = Thing("ember", scale=1.15); t.bone("pelvis", "root", (0, .30, .58)); t.bone("chest", "pelvis", (0, -.08, .68)); t.bone("neck", "chest", (0, -.34, .86)); t.bone("neck2", "neck", (0, -.46, 1.22)); t.bone("head", "neck2", (0, -.52, 1.56)); t.bone("jaw", "head", (0, -.58, 1.52)); t.bone("tail1", "pelvis", (0, .56, .54)); t.bone("tail2", "tail1", (0, .92, .40)); t.bone("tail3", "tail2", (.0, 1.26, .28))
    quad(t, (("f", "chest", (.26, -.20, .62), (.44, -.12, .38), (.42, -.26, .09)), ("b", "pelvis", (.26, .36, .54), (.44, .24, .34), (.42, .46, .09))), .17, "scale", "coal")
    t.add(tube([(0, -.40, .78), (0, -.20, .74), (0, .10, .66), (0, .40, .58), (0, .62, .54)], [.17, .29, .25, .25, .16], 9), "scale", "chest", smooth=True); t.add(tube([(0, .14, .62), (0, .36, .59), (0, .60, .54)], [.22, .27, .16], 9), "scale", "pelvis", smooth=True); t.add(box(.34, .46, .16, (1.1, 1)), "horn", "chest", (0, -.24, .52), turn(x=20), bevel=.04)
    t.add(tube([(0, .06, -.10), (0, -.06, .14), (0, -.12, .38)], [.22, .17, .14], 8), "scale", "neck", (0, -.34, .86), smooth=True); t.add(tube([(0, .02, -.04), (0, -.04, .16), (0, -.06, .36)], [.145, .13, .12], 8), "scale", "neck2", (0, -.46, 1.22), smooth=True)
    for z, y, b in ((.92, -.53, "neck"), (1.08, -.58, "neck"), (1.24, -.61, "neck2"), (1.40, -.63, "neck2")): t.add(box(.18, .06, .13, (1.1, 1)), "horn", b, (0, y, z), turn(x=-14), bevel=.015)
    t.add(tube([(0, -.46, 1.60), (0, -.64, 1.66), (0, -.82, 1.65)], [.12, .195, .15], 8), "scale", "head", smooth=True); t.add(box(.24, .36, .14, (.72, .9)), "scale", "head", (0, -.92, 1.63), turn(x=5), bevel=.035); t.add(box(.34, .12, .08, (.85, .6)), "coal", "head", (0, -.74, 1.78), turn(x=-16), bevel=.02); t.add(box(.22, .38, .08), "coal", "jaw", (0, -.86, 1.505), bevel=.02); t.add(box(.16, .30, .05), "hot", "jaw", (0, -.84, 1.555)); t.add(box(.09, .06, .06), "hot", "head", (.13, -.82, 1.72), turn(y=18, z=14), mirror=True); t.add(tube([(0, 0, 0), (.06, .18, .10), (.09, .40, .15), (.06, .56, .27)], [.065, .055, .036, .003], 6), "horn", "head", (.11, -.56, 1.75), mirror=True)
    for i, a in enumerate((-66, -40, -14, 14, 40, 66)): t.add(slab([(-.07, 0), (.07, 0), (.10, .24), (0, .52 - .04 * abs(i - 2.5)), (-.10, .24)], .035), "ember" if i % 2 else "hot", "neck2", (0, -.40, 1.44), turn(x=-26) @ turn(y=a) , bevel=.008, tint=.8)
    for y, z, h, b in ((-.12, .98, .34, "chest"), (.08, .90, .38, "chest"), (.28, .82, .34, "pelvis"), (.46, .74, .26, "pelvis")): t.add(gem(.085, h, .08, 5), "ember", b, (0, y, z), turn(x=-26), tint=.9)
    for a, b, r0, r1, n in (((0, .46, .56), (0, .94, .40), .19, .13, "tail1"), ((0, .90, .41), (0, 1.28, .28), .13, .09, "tail2"), ((0, 1.24, .29), (0, 1.66, .26), .09, .03, "tail3")): t.add(tube([a, tuple(np.add(a, b) / 2), b], [r0, (r0 + r1) / 2, r1], 7), "scale", n, smooth=True); t.add(gem(.05, .22, .04, 4), "ember", n, np.add(a, b) / 2 + (0, 0, r1), turn(x=-34))
    t.add(gem(.11, .34, .14, 5), "hot", "tail3", (0, 1.68, .27), turn(x=-80)); t.socket("shot", "head", (0, -1.10, 1.58)); return t.finish(light=(.42, .84))

ALL = {"smith": smith, "fang": fang, "shell": shell, "ember": ember}

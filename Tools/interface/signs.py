"""Abilities, specs and upgrades: one simple thing each, drawn as the items are.   python signs.py <folder> [size] [samples] [name ...]"""
import items
from items import *
def turned(pts, deg, at=(0, 0, 0)): return [tuple(rot("y", deg) @ A(p)+A(at)) for p in pts]
def turned2(o, deg, k): return [(p[0]*k, p[2]*k) for p in turned([(x, 0, z) for x, z in o], deg)]
def round_arrow(m="gold", r=.95, y=.15): a = np.linspace(2.1, 7.2, 40); tube([(r*math.cos(t), y, r*math.sin(t)) for t in a], .085, m, n=90); plate([(-.32, 0), (.10, .30), (.10, -.30)], .10, m, at=(r*math.cos(2.1)+.08, y, r*math.sin(2.1)+.02), turn=32, inset=.05)
def shield(at=(0, 0, 0), turn=0, k=1., half=0, tint=1.5):
    """Braum's shield: blue, a white cross, a gold rim. half: only its left (-1) or right (1) side, broken."""
    o = [(-.62, .72), (0, .86), (.62, .72), (.66, .10), (.42, -.52), (0, -.92), (-.42, -.52), (-.66, .10)]
    if half: o = [(x*half, z) for x, z in [(0, .86), (.62, .72), (.66, .10), (.42, -.52), (0, -.92), (.12, -.50), (-.07, -.16), (.13, .16), (-.06, .50)]]
    plate(o, .12, "azure", inset=.12, ridge=.12, at=at, turn=turn, k=k, tint=tint); q = [(x*k, -.05, z*k) for x, z in (o[:5] if half else o+o[:1])]
    for a, b in zip(q, q[1:]): tube(turned([a, tuple((A(a)+A(b))/2), b], turn, at), .075*k, "gold", n=8)
    if not half: [strap(turned(p, turn, at), .085*k, .04, "bone", side=e, n=16, tint=1.5) for p, e in (([(0, -.27*k, .66*k), (0, -.33*k, 0), (0, -.25*k, -.74*k)], (1, 0, 0)), ([(-.52*k, -.24*k, .20*k), (0, -.33*k, .20*k), (.52*k, -.24*k, .20*k)], (0, 0, 1)))]; ball(.15*k, "gold", turned([(0, -.36*k, .20*k)], turn, at)[0])
def axe(at=(0, 0, 0), turn=0, k=1., m="steel"):
    q = lambda x, z, y=0: turned([(x*k, y, z*k)], turn, at)[0]; tube([q(0, .9), q(0, 0), q(0, -1.1)], .075*k, "wood", n=14, tint=1.3); plate([(.02, .32), (.34, .42), (.78, .74), (.96, .20), (.84, -.34), (.34, -.02), (.02, .02)], .09, m, inset=.10, at=q(0, .42), turn=turn, k=k, tint=1.35); plate([(-.02, .26), (-.34, .22), (-.02, .06)], .08, m, inset=.05, at=q(0, .42), turn=turn, k=k, tint=1.3); B((.24*k, .28, .44*k), "gold", q(0, .60), turn, edge=.3); [L([(-.04, .10*k), (0, .12*k), (.04, .10*k)], "leather", q(0, z), turn, n=14, tint=2.) for z in (-.62, -.76, -.90)]
def arrow(at=(0, 0, 0), turn=0, k=1., shaft="wood", head="steel", feather_="green", long=1.):
    """Points to the right at turn 0."""
    q = lambda x, z, y=0: turned([(x*k, y, z*k)], turn, at)[0]; tube([q(-.95*long, 0), q(0, 0), q(.72, 0)], .05*k, shaft, n=10, tint=1.6); plate([(0, -.20), (.44, 0), (0, .20), (.12, 0)], .07, head, inset=.05, ridge=.03, at=q(.64, 0), turn=turn, k=k, tint=1.6)
    for s in (-1, 1): plate([(-.98*long, .02*s), (-1.14*long, .24*s), (-.72*long, .22*s), (-.50*long, .02*s)][::s], .025, feather_, inset=.03, at=at, turn=turn, k=k, tint=1.7)
MASK = [(-.40, .44), (0, .54), (.40, .44), (.46, .02), (.20, -.46), (0, -.56), (-.20, -.46), (-.46, .02)]
def mask(at, k=1., m="bone"): plate(MASK, .10, m, inset=.12, ridge=.14, at=at, k=k, tint=1.25); [plate([(-.12, .0), (0, .10), (.13, .03), (.02, -.07)], .05, "night", at=A(at)+A((s*.18*k, -.24*k, .08*k)), k=k, inset=.02, turn=-10*s, tint=.6) for s in (-1, 1)]; strap([A(at)+A((-.14*k, -.18*k, -.24*k)), A(at)+A((0, -.24*k, -.27*k)), A(at)+A((.14*k, -.18*k, -.24*k))], .03*k, .02, "night", side=(0, 0, 1), n=8, tint=.6)
# ---- Jinwoo ------------------------------------------------------------------------------------------------------------------
def jinwoo_w():
    """The guard: an open hand of steel that says stop."""
    B((.78, .34, .74), "steel", (.02, 0, -.28), edge=.35, tint=1.5); [(B((.17, .26, .40), "steel", (x, -.02, .30), t, edge=.4, tint=1.6), B((.155, .24, h), "steel", (x+.012*t, -.03, .56+h/2), t, edge=.45, tint=1.75)) for x, t, h in ((-.29, -5, .34), (-.09, -1, .44), (.12, 2, .40), (.32, 7, .28))]; B((.18, .28, .52), "steel", (.56, -.04, -.10), 40, edge=.4, tint=1.65); L([(-.16, .44), (-.10, .50), (.10, .46), (.16, .38)], "gold", (0, 0, -.78), n=30); L([(-.30, .52), (-.24, .56), (.10, .44)], "crimson", (0, 0, -.98), n=30, tint=1.2); gem(.15, "gem:1,.60,.10,2.2", (.02, -.24, -.26), 8, 1.2); rivets([(x, -.20, .06) for x in (-.29, -.09, .12, .32)], .055)
def no_escape():
    """Two shackles and the chain between them."""
    for x, z, t in ((-.52, .46, -24), (.52, -.40, -24)): ring(.40, .115, "steel", (x, 0, z), turn=t, squash=1.12, tint=1.5); B((.30, .34, .26), "iron", tuple(A((x, -.04, z))+rot("y", t) @ A((0, 0, -.46 if x < 0 else .46))), t, edge=.3, tint=2.2); ball(.065, "gold", tuple(A((x, -.24, z))+rot("y", t) @ A((0, 0, -.46 if x < 0 else .46))))
    [ring(.125, .05, "gold", (-.27+.18*i, -.06+.05*(i % 2), .0+.045*(1-i)), turn=68, squash=1.5, lean=0 if i % 2 else 42, tint=1.2) for i in range(4)]
def next_():
    """A foe's mask, split, and the arrow that says: again."""
    round_arrow(); [plate([(x*s, z) for x, z in [(.03, .52), (.40, .44), (.46, .02), (.20, -.46), (.03, -.54), (.12, -.22), (-.03, .02), (.12, .26)]], .10, "crimson", inset=.08, ridge=.06, at=(s*.07, -.1, 0), turn=s*9, k=1.12, tint=1.4) for s in (-1, 1)]; [plate([(-.12, .0), (0, .10), (.13, .03), (.02, -.07)], .05, "night", at=(s*.31, -.32, .09), inset=.02, tint=.5) for s in (-1, 1)]
def killing_blow():
    """A fist that breaks what it hits."""
    g = np.random.default_rng(8); [spike((.42*math.cos(t), .1, .42*math.sin(t)), ((1.0+.16*g.uniform())*math.cos(t), .15, (1.0+.16*g.uniform())*math.sin(t)), .15, "crimson", n=5, tint=1.6) for t in np.arange(11)*2*math.pi/11]; B((.88, .60, .74), "steel", (0, -.1, .02), edge=.38, tint=1.5); [B((.20, .30, .36), "steel", (-.32+.215*i, -.44, .14), edge=.42, tint=1.8) for i in range(4)]; B((.52, .26, .22), "steel", (.12, -.46, -.22), -8, edge=.5, tint=1.6); [spike((-.32+.215*i, -.54, .20), (-.32+.215*i, -.86, .24), .07, "gold", n=6) for i in range(4)]
def mountain(): plate([(-.98, -.86), (-.52, .02), (-.30, -.16), (.02, .92), (.34, .20), (.52, .36), (.98, -.86)], .30, "rock", inset=.20, ridge=.12, flat=True, tint=1.8); plate([(-.24, .16), (.02, .92), (.30, .26), (.14, .36), (.03, .16), (-.08, .38)], .10, "bone", at=(0, -.34, .02), inset=.04, tint=1.7)
def reversal():
    """A blow meets a small shield and goes back."""
    a = (-.60, 0, 0); L([(-.10, .02), (-.08, .80), (.0, .86), (.06, .80), (.10, .60), (.17, .34), (.19, .02)][::-1], "steel", a, axis="y", n=48, tint=1.4); ring(.80, .085, "gold", (-.60, -.06, 0)); L([(-.02, .02), (0, .30), (.10, .22), (.16, .02)][::-1], "gold", (-.60, -.18, 0), axis="y", n=30); rivets([(-.60+.56*math.cos(t), -.14, .56*math.sin(t)) for t in np.arange(8)*math.pi/4], .05)
    tube([(1.06, -.36, .50), (.44, -.38, .46), (.10, -.40, .10), (.36, -.38, -.34), (.62, -.36, -.38)], [.05, .09, .12, .125, .125], "glow:1,.42,.06,1.7", n=70); plate([(0, -.34), (.50, 0), (0, .34)], .10, "glow:1,.42,.06,1.7", at=(.58, -.36, -.38), inset=.07)
# ---- Braum -------------------------------------------------------------------------------------------------------------------
def braum_q(): a = np.linspace(2.75, .35, 22); tube([(1.02*math.cos(t)-.05, .25, 1.02*math.sin(t)-.10) for t in a], [.005, .05, .10, .13], "glow:.75,.88,1,1.6", n=60); axe((-.05, -.1, -.10), 40, 1.0)
def braum_w(): shield((0, 0, .03), 0, 1.12)
def braum_e():
    """Shoulder: a horned helmet, head down, coming at you."""
    ball(.58, "steel", (0, 0, .02), s=(1, 1, 1.05), tint=1.5); L([(-.08, .58), (0, .64), (.08, .58)], "gold", (0, 0, -.06), n=36); strap([(0, -.60, .50), (0, -.74, .0), (0, -.58, -.50)], .10, .07, "gold", side=(1, 0, 0), n=14); [plate([(-.17, .02), (.02, .09), (.17, .0), (.0, -.08)], .06, "night", at=(s*.25, -.60, -.18), turn=14*s, inset=.02, tint=.4) for s in (-1, 1)]; [tube([(s*.48, 0, .14), (s*.92, -.05, .20), (s*1.06, -.10, .62), (s*.90, -.20, .98)], [.20, .17, .11, .012], "bone", n=30, tint=1.2) for s in (-1, 1)]; plate([(-.40, 0), (.40, 0), (.22, -.40), (0, -.52), (-.22, -.40)], .14, "steel", at=(0, -.36, -.36), inset=.08, ridge=.10, tint=1.3)
def braum_r():
    """Rampart: a wall of stone with battlements."""
    g = np.random.default_rng(3)
    for j, z in enumerate((-.72, -.36, 0)): [B((.60, .5, .33), "rock", (x, 0, z), edge=.16, tint=2.0*g.uniform(.8, 1.15), rough=.02) for x in ((-.62, 0, .62) if j % 2 == 0 else (-.80, -.31, .31, .80))]
    [B((.42, .56, .42), "rock", (x, 0, .38), edge=.14, tint=2.2, rough=.02) for x in (-.70, 0, .70)]; [B((.48, .62, .10), "gold", (x, 0, .62), edge=.3) for x in (-.70, 0, .70)]
def warrior(): axe((-.24, .05, 0), 38, 1.0, "crimson"); axe((.24, -.12, 0), -38, 1.0)
def vanguard(): shield((0, 0, .02), 0, .92); [spike((x*.72, -.10, z*.80), (x*1.12, -.30, z*1.12), .11, "steel", n=7, tint=1.7) for x, z in ((-.80, .84), (.80, .84), (-.98, .10), (.98, .10), (-.66, -.66), (.66, -.66), (0, 1.05), (0, -1.02))]
def shieldsplitter(): shield((-.14, 0, -.10), -10, .98, -1); shield((.14, 0, -.10), 10, .98, 1); axe((.02, -.42, .10), 4, .92)
def relentless(): round_arrow(); axe((-.02, -.15, 0), 30, .66)
def war_cry():
    """A horn of war."""
    tube([(-.92, 0, .52), (-.55, -.05, .02), (0, -.08, -.32), (.52, -.05, -.10), (.80, 0, .42)], [.05, .11, .20, .30, .42], "bone", n=70, tint=1.1); L([(-.08, .40), (-.02, .48), (.06, .46), (.07, .02)], "gold", (.82, 0, .48), 28, n=40); L([(.075, .36), (.08, .02)], "night", (.82, 0, .48), 28, n=30); [ring(r, .055, "gold", p) for r, p in ((.14, (-.60, -.04, .08)), (.25, (.10, -.08, -.31)))]; tube([(-.70, .1, .16), (-.35, .2, .80), (.40, .2, .82), (.60, .1, .02)], .035, "crimson", n=40, tint=1.5)
def unbreakable():
    """A cut diamond: nothing scratches it."""
    f, k = 12, "gem:.55,.82,1,1.5"; r = lambda n, R, z, o=0: [(R*math.cos((i+o)*2*math.pi/n+.13), R*.72*math.sin((i+o)*2*math.pi/n+.13), z) for i in range(n)]
    a, b, c = r(f, .52, .62), r(f, .98, .24, .5), r(f, .98, .14, .5); P = A(a+b+c+[(0, 0, -.96), (0, 0, .62)]); q = range(f); F = [[i, (i+1) % f, f+i] for i in q]+[[f+i, (i+1) % f, f+(i+1) % f] for i in q]+[[f+i, f+(i+1) % f, 2*f+(i+1) % f, 2*f+i] for i in q]+[[2*f+i, 2*f+(i+1) % f, 3*f] for i in q]+[[i, 3*f+1, (i+1) % f] for i in q]
    P = P @ rot("x", 14).T; add(P, outward(P, F), k, flat=True); [spike((x, -.5, z), (x+dx, -.55, z+dz), .045, "glow:.8,.94,1,2.4", n=4) for x, z in ((-.62, .74),) for dx, dz in ((.26, 0), (-.26, 0), (0, .30), (0, -.30))]
# ---- Kite --------------------------------------------------------------------------------------------------------------------
def kite_q(): tube(turned([(-1.3, .1, 0), (-.5, .1, 0), (.55, .1, 0)], -38), [.005, .05, .11], "glow:.62,1,.35,1.7", n=30); arrow((.06, -.1, .05), -38, 1.12)
def kite_w():
    """Turn: a small round shield of leaves that turns a blow away."""
    [plate([(0, .18), (.24, .36), (.26, .74), (0, 1.06), (-.14, .70), (-.10, .36)], .05, "green", at=(0, .02*i, 0), turn=45*i, inset=.06, ridge=.05, tint=1.9 if i % 2 else 1.4) for i in range(8)]; L([(-.30, .02), (-.28, .20), (-.18, .30), (-.10, .32)], "gold", axis="y", n=30); gem(.12, "gem:.3,1,.4,1.6", (0, -.36, 0), 8, 1.)
def kite_e():
    """Vault: a winged boot over the ground it left."""
    items.shoe("leather", "gold", tall=.10, at=(.10, 0, .26)); [plate([(0, 0), (.20, .10), (.56+.08*i, .30), (.84-.09*i, .58), (.36, .40), (.05, .18)], .03, "green", at=(-.20, -.42-.03*i, .62-.20*i), turn=-122+9*i, inset=.03, k=.95-.10*i, tint=1.8) for i in range(3)]; [tube([(x, .1, -.76), (x+.02, .1, -1.0), (x+.05, .1, -1.2)], [.05, .035, .005], "glow:.62,1,.35,1.7", n=10) for x in (-.40, -.05, .32, .66)]
def kite_r():
    """Rail: one heavy bolt on a drawn bow."""
    P = [(-.10, 0, 1.12), (.22, -.03, .90), (.62, -.06, .44), (.70, -.08, 0), (.62, -.06, -.44), (.22, -.03, -.90), (-.10, 0, -1.12)]; tube(P, [.035, .07, .10, .11, .10, .07, .035], "gold", n=70); [tube([(-.10, 0, s*1.12), (-.42, -.02, s*.56), (-.72, -.04, 0)], .024, "bone", n=10, tint=1.8) for s in (1, -1)]; arrow((.26, -.20, 0), 0, 1.02, "steel", "crimson", "crimson", .95); grip((.70, -.10, .18), (.70, -.10, -.18), .125, pommel=None, wraps=4)
def hunter(): mask((-.46, .1, -.36), .92, "green"); mask((.46, .1, -.36), .92, "crimson"); mask((0, -.15, .42), 1.05, "bone")
def longbow():
    """A tall bow with a long blue string."""
    T = 24; p = turned([(-.12, 0, 1.24), (.26, -.03, .90), (.44, -.06, .40), (.46, -.08, 0), (.44, -.06, -.40), (.26, -.03, -.90), (-.12, 0, -1.24)], T); tube(p, [.03, .065, .09, .10, .09, .065, .03], "wood", n=80, tint=1.7); tube([p[0], tuple((A(p[0])+A(p[-1]))/2), p[-1]], .03, "glow:.20,.60,1,3.4", n=10); g = turned([(.47, -.10, .20), (.47, -.10, -.20)], T); grip(g[0], g[1], .12, pommel=None, wraps=5)
def twin_arrow(): arrow((-.12, .05, .28), -34, 1.0); arrow((.16, -.15, -.26), -34, 1.0, head="gold")
def blood_trail():
    """Prints of a boot, red, one after the other."""
    for x, z, t, k in ((-.42, -.72, 22, .78), (.30, -.18, 26, .92), (-.16, .56, 18, 1.06)): [plate(turned2(o, t, k), .05, "crimson", inset=.045, fine=3, at=(x, 0, z), tint=1.6) for o in ([(-.16, .02), (-.22, .30), (-.10, .52), (.10, .54), (.21, .32), (.15, .02)], [(-.13, -.30), (-.13, -.08), (.13, -.08), (.13, -.30), (0, -.38)])]
def nail(): B((1.7, .8, .30), "rock", (0, .1, -.86), edge=.4, tint=1.8, rough=.05); arrow((-.10, -.16, .18), 62, 1.16, feather_="azure"); [gem(.13+.03*(i % 2), "gem:.45,.85,1,1.0", (x, -.34, -.62), 5, 2.2, turn=t) for i, (x, t) in enumerate(((-.10, -34), (.14, -8), (.42, 6), (.68, 34)))]
def eagle_eye():
    """The head of an eagle."""
    ball(.60, "bone", (-.12, 0, .22), s=(1.02, .8, .92), tint=1.35); tube([(-.30, 0, -.05), (-.46, .05, -.55), (-.55, .1, -1.0)], [.50, .60, .74], "bone", n=30, tint=1.15); [plate([(0, 0), (.14, -.16), (.10, -.44), (-.02, -.60), (-.13, -.40), (-.13, -.14)], .03, "bone" if i % 2 else "leather", at=(-.86+.26*i, -.52+.03*(i % 2), -.42-.05*(i % 2)), inset=.05, tint=1.4) for i in range(5)]
    tube([(.30, -.05, .28), (.66, -.06, .26), (.92, -.05, .02), (.86, -.04, -.26)], [.25, .22, .13, .012], "gold", n=40); strap([(.02, -.50, .50), (.24, -.50, .42), (.44, -.34, .36)], .07, .06, "leather", side=(0, 0, 1), n=12, tint=1.8); ball(.115, "gem:1,.62,.05,2.4", (.17, -.47, .28)); ball(.05, "night", (.20, -.585, .28), tint=.4)
if __name__ == "__main__": items.draw(globals())

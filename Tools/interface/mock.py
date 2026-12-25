"""Puts the full pictures together, for the judge and as the drawing the builders work from.   python3 mock.py <folder with the pieces> <out folder> [ItemTable.cs]
The folder holds: icons/ (finish.py, then abilities.py for the portraits), art/ (shoot.py), film.png (a frame of the game with the heroes), empty.png (the same place without them)."""
import math, sys
from pathlib import Path
import abilities as ab, shop, table
from fight import *
HERE, OUT = Path(sys.argv[1]), Path(sys.argv[2]); HERE_ = Path(__file__).resolve().parents[2]; W, H = 1920, 1080; PX = W/34; art = lambda n: Image.open(HERE/f"art/{n}.png")
at = lambda x, y, z=0: (W/2+x*PX, H/2-(y*math.sin(math.radians(55))+z*math.cos(math.radians(55)))*PX)
I = {f.stem: Image.open(f).convert("RGBA") for f in (HERE/"icons").glob("*.png")}
I |= {k: v.convert("RGBA") for k, v in dict(q=ab.gauntlet(art("q0")), e=ab.step(art("e0")), r=ab.dragon(art("dragon")), jin=I["portrait-jinwoo"], braum=I["portrait-braum"], kite=I["portrait-kite"]).items()}; I["portrait"] = I["jin"]; I["w"] = I["jinwoo_w"]
WHO = [("Braum", 9, 1130, 1390, 1, None, (.15, 2.5)), ("Jinwoo", 9, 520, 1160, 0, 640, (2.95, 2.6)), ("Kite", 8, 930, 1070, 1, None, (-8.4, -1.9)), ("Kite", 8, 330, 1070, 0, 642, (4.95, -1.5))]
MINIONS = [(-5.0, 3.3, 1, .8), (-6.4, 2.5, 1, .8), (-6.9, 3.9, 1, .45), (-3.2, 3.9, 1, .8), (7.4, 3.2, 0, .6), (8.7, 2.1, 0, .6), (9.6, 3.7, 0, 1), (7.6, -3.6, 0, .6), (9.0, -2.6, 0, 1)]
FIGHT = dict(xp=.62, level=9, stats=[("ad", "148", 1), ("ap", "0", 0), ("armor", "68", 1), ("mr", "49", 1), ("as", "1.12", 0), ("haste", "14", 0), ("crit", "0%", 0), ("move", "5.9", 0)], passive=("iron_body", 7), abilities=[("Q", "q", "cool", "3", .45, None), ("W", "w", "ready", None, None, None), ("E", "e", "ready", None, None, (1, 2)), ("R", "r", "cool", "54", .985, None)], hp=787, max=1270, was=914, regen="+1", layers=(7, 10),
    items=[("iron_soles", None, None, None), ("unfallen_sash", .57, "34", None), ("nettle_mail", None, None, None), ("grudgebearer", None, None, "4"), ("hushcloak", .2, "2", None), ("heart_stone", None, None, None)], gold="1,890", buffs=[("grudgebearer", .7, "4", 1), ("rustfang", .4, "2", 0)], **{"layer text": "Iron Body  7 / 10"})
HOME = dict(FIGHT, abilities=[("Q", "q", "ready", None, None, None), ("W", "w", "ready", None, None, None), ("E", "e", "ready", None, None, (2, 2)), ("R", "r", "ready", None, None, None)], hp=1270, was=0, layers=(0, 10), passive=("iron_body", 0), buffs=[], items=[(k, None, None, None) for k in ("iron_soles", "unfallen_sash", "heart_stone", "plate_scrap", None, None)], stats=[("ad", "128", 1), ("ap", "0", 0), ("armor", "51", 1), ("mr", "33", 0), ("as", "1.12", 0), ("haste", "0", 0), ("crit", "0%", 0), ("move", "5.9", 1)], **{"layer text": "Iron Body  0 / 10"})
TIME = lambda c: int(c.split(":")[0])*60+int(c.split(":")[1])
def frame(world, home=False, size=(W, H), k=1., extra=None, early=False, me=None, clock="11:42"):
    """The interface is drawn at 1080 lines and laid on by its edges. k: how large it is in this window. A small window gets a larger share for it, or nobody can read it."""
    out = world.resize(size, Image.LANCZOS).convert("RGBA"); w, h = round(size[0]/k), round(size[1]/k); all_ = Image.new("RGBA", (w, h)); SMALLEST[0] = 0 if k >= 1 else math.ceil(10/k); LARGER[0] = 1. if k >= 1 else 1.22; z = size[0]/W/k
    def group(f, dx, dy): g = Image.new("RGBA", (max(w, W), max(h, H))); f(g); lay(all_, g, (dx, dy))
    if not home:
        for x, y, t, hp in MINIONS: a, b = at(x, y, 1.4); small(all_, a*z, b*z-8, hp, t)
        for n, lv, hp, full, t, was, (x, y) in WHO: a, b = at(x, y, 2.1); overhead(all_, a*z, b*z-24, n, lv, hp, full, t, was)
        dead_ = bool(me and me.get("dead")); a, b = at(-1.76, -.76, 2.95); dead_ or overhead(all_, a*z, b*z, "Jinwoo", 9, 787, 1270, 1, 914, 0, True); dead_ or number(all_, a*z+98, b*z+4, "64", "hurt"); a, b = at(4.95, -1.5, 2.1); dead_ or number(all_, a*z+62, b*z-62, "312", "crit"); a, b = at(2.95, 2.6, 2.1); number(all_, a*z+84, b*z-14, "92")
    young = TIME(clock) < 180; heads = [("jin", -67, 0, 1), ("braum", -30, 24, 1), ("kite", -22, 28, 1)] if home else [("kite", -9, 23.5, 1), ("braum", 0, 28.5, 1), ("jin", 4.5, 29, 0), ("kite", 6, 22, 0), ("jin", -2.5, 24.5, 1)]
    group(lambda g: corner(g, I, dict(sees=[(-46, 26, 16), (-46, -26, 16), (-62, 0, 20), (-20, 26, 17) if home else (0, 24, 19), (-24, 24, 14), (-20, -24, 14)], gates=[(-46, 26, 1), (-46, -26, 1), (46, -26, 0), (-62, 0, 1), (62, 0, 0)], minions=[(-5, 28, 1), (-7, 27, 1), (-9, 28.4, 1), (8, 28, 0), (10, 26, 0), (-14, -26, 1), (-16, -26, 1), (-2, -26, 0), (0, -26, 0)], heads=heads, eye=(-55, 0) if home else (0, 25.6),
        friends=[dict(hp=.81, max=1390, name="Braum", pic="braum", level=4 if young else 9, ult=not young), dict(hp=.87, max=1070, name="Kite", pic="kite", level=4 if young else 8, ult=False)])), w-W, h-H)
    T = dict(score=(14, 11), kda="6 / 2 / 5", farm="87", clock=clock, smith="Now" if early else "4:29" if young else "1:18", seals=1, feed=[] if young else [("jin", ["kite"], "braum", 1), ("kite", [], "jin", 0)], **{"gates left": (2, 2) if young else (2, 1)}); lone = bool(me and me.get("dead"))
    if young: T.update(score=(1, 0), kda="0 / 0 / 1", farm="12")
    group(lambda g: score(g, I, T), w-W, 0); group(lambda g: middle(g, I, T), (w-W)//2, 0); group(lambda g: console(g, I, me or (HOME if home else FIGHT)), (w-W)//2, h-H)
    if not home and not early and not lone: group(lambda g: news(g, I, ("jin", "braum", "Shutdown!", "Jinwoo has slain Braum   +280 gold")), (w-W)//2, 0)
    if extra: extra(all_)
    if early: group(lambda g: smith(g), (w-W)//2, 0); cards(all_, y1=h-12)
    a = np.asarray(all_, "f4")/255; a = np.concatenate([a[..., :3]*a[..., 3:], a[..., 3:]], -1); import cv2; a = cv2.resize(a, size, interpolation=cv2.INTER_AREA) if k != 1 else a; o = np.asarray(out, "f4")[..., :3]/255; SMALLEST[0] = 0; LARGER[0] = 1.; return Image.fromarray((np.clip(o*(1-a[..., 3:])+a[..., :3], 0, 1)*255+.5).astype("u1"))
PRICE, FROM = shop.table(sys.argv[3] if len(sys.argv) > 3 else HERE_/"Game/Packages/com.relay.core/Runtime/Sim/Items/ItemTable.cs")
INTO = [k for k, f in FROM.items() if "heart_stone" in f]
SHOP = dict(gold=1890, prices=PRICE, **{"from": FROM}, have=["plate_scrap", "heart_stone"], pay=dict(nettle_mail=1750, ring_coat=500), where="You are home", spec="Iron Body", next=("ring_coat", "nettle_mail"), share=700/2450, left=1750, build=[("unfallen_sash", "have"), ("iron_soles", "have"), ("nettle_mail", "now"), ("grudgebearer", "later"), ("hushcloak", "later"), ("slowheart", "later")], own=dict(unfallen_sash=1, iron_soles=1, heart_stone=1, plate_scrap=1), star=dict(nettle_mail=3, grudgebearer=4, hushcloak=5, slowheart=6), sel="nettle_mail", role="Tank  ·  finished item",
    stats=[("armor", "17 armor", "51  >  65"), ("health", "65 health", "1,270  >  1,310")], passive=("Sting", ["Enemies who hit you with basic attacks take", "8 + 10% of your armor as magic damage and", "heal 40% less for 3 seconds."]), bag=["iron_soles", "unfallen_sash", "heart_stone", "plate_scrap", None, None])
def shop_open(im):
    shop.draw(im, I, SHOP); shop.tip(im, I, "heart_stone", 1520, 560, SHOP, ("health", "25 health"), INTO); shop.pointer(im, 634, 690)
def shop_word(im): shop.draw(im, I, SHOP); shop.word(im, 7)
UP = [("No Escape", "no_escape", [("Get", "The last punch of Q reaches 4.7 m, not 3.2 m"), ("Good against", "enemies who run away")]), ("Next!", "next_", [("Get", "After a kill or an assist, Q is ready at once"), ("Good against", "groups")])]
SPEC = [("Iron Body", "iron_body", [("Get", "Each hit: +2 armor and magic resist, up to +20"), ("Pay", "Weaker fists, items give 20% less damage"), ("Weak to", "enemies who walk away for 4 s")]), ("Killing Blow", "killing_blow", [("Get", "If all 4 jabs of Q hit, the last punch does 150%"), ("Pay", "10% less health"), ("Weak to", "one block, one step aside")])]
INK = {"Get": (96, 200, 92), "Pay": (240, 104, 82), "Weak to": (160, 162, 166), "Good against": (226, 172, 84)}
def cards(im, what=UP, left=14, y1=1068):
    """The choice: in the corner below on the left, beside the console, where neither the road nor a fight ever is. The first card says that it comes by itself."""
    w = 396; h = 50+19*len(what[0][2]); x = 14; y = y1-2*h-8
    for i, (n, p, lines) in enumerate(what):
        q = y+i*(h+8); place(im, panel(w, h, "dark", cut=8, lift=6, seed=91+i), x, q); icon(im, I[p], x+12, q+12, 48 if len(lines) < 3 else 60, "brass", wide=3); e = write(im, (x+84, q+23), n, "show", 24, (255, 236, 200), "lm", 1, gradient=(236, 186, 110)); key(im, x+w-38, q+11, str(i+1), 26)
        if i == 0: write(im, (x+w-50, q+24), f"taken in {left} s", "strong", 14, (255, 206, 120), "rm", 1); lay(im, bar(w-16, 4, left/15, (222, 170, 84), gloss=0), (x+8, q+h-8))
        for j, (k, t) in enumerate(lines): yy = q+48+19*j; e = write(im, (x+84, yy), k, "strong", 12, INK[k], "lm", 1); write(im, (e+7, yy), t, "text", 12, PARCH, "lm", 1)
def smith(im): w, sx, sy = 400, 960, 64; place(im, panel(w, 40, "dark", cut=9, lift=6, seed=93), sx-w/2, sy-14); lay(im, sign("anvil", 22), (sx-w/2+14, sy-9)); write(im, (sx-w/2+50, sy+6), "The Smith kneels  28 s", "show", 21, (255, 214, 150), "lm", 1); key(im, sx+66, sy-5, "F", 22); write(im, (sx+96, sy+6.5), "hold to claim", "strong", 14, PARCH, "lm", 1)
T3 = lambda rows: [tuple(r) for r in rows]
TEAMS = dict(own="Michael", heads=[("Blue", 14, 2), ("Red", 11, 1)], teams=[T3([("Ole", "braum", 9, "3 / 3 / 8", 71, ["iron_soles", "nettle_mail", "ring_coat"], "Vanguard", 0, True), ("Michael", "jin", 9, "6 / 2 / 5", 87, ["iron_soles", "unfallen_sash", "nettle_mail", "heart_stone"], "Iron Body", 0, False), ("Suki", "kite", 8, "5 / 6 / 4", 102, ["quick_soles", "dead_eye", "twin_string"], "Hunter", 0, False)]),
    T3([("Ann", "braum", 9, "2 / 5 / 6", None, ["still_soles", "unfallen_sash"], "Warrior", 12, None), ("Li", "jin", 9, "6 / 4 / 2", None, ["clear_soles", "ambushers_knife", "stone_maul", "iron_spike"], "Killing Blow", 0, None), ("Rae", "kite", 8, "3 / 5 / 7", None, ["quick_soles", "stormstring"], "Longbow", 0, None)])])
END = dict(TEAMS, teams=[TEAMS["teams"][0], [tuple(list(r[:4])+[h]+list(r[5:7])+[0, None]) for r, h in zip(TEAMS["teams"][1], (66, 79, 95))]])
DEAD = dict(FIGHT, dead=14, hp=0, was=0, regen="", layers=(0, 10), passive=("iron_body", 0), abilities=[(k, n, "locked", None, None, None) for k, n, *_ in FIGHT["abilities"]], buffs=[], **{"layer text": "Iron Body  0 / 10"})
YOUNG = dict(FIGHT, level=4, xp=.35, hp=702, max=980, was=702, passive=("no_spec", ""), layers=(0, 0), buffs=[], gold="310", stats=[("ad", "79", 0), ("ap", "0", 0), ("armor", "34", 0), ("mr", "30", 0), ("as", "1.00", 0), ("haste", "0", 0), ("crit", "0%", 0), ("move", "5.7", 1)], items=[("iron_spike", None, None, None), ("sandals", None, None, None)]+[(None, None, None, None)]*4, abilities=[("Q", "q", "ready", None, None, None), ("W", "w", "ready", None, None, None), ("E", "e", "ready", None, None, (2, 2)), ("R", "r", "locked", None, None, "Level 6")], **{"layer text": "Choose your spec"})
if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True); film, empty = Image.open(HERE/"film.png"), Image.open(HERE/"empty.png")
    frame(film).save(OUT/"1-fight-1920-round3.png"); frame(film, extra=lambda im: table.draw(im, I, TEAMS)).save(OUT/"4-tab-1920.png"); frame(table.dead(Image.open(HERE/"others.png"), 14), me=DEAD, extra=lambda im: table.returns(im, 14, "Slain by Kite  ·  she had 212 health left")).save(OUT/"4-dead-1920.png"); frame(empty, True, me=YOUNG, clock="2:01", extra=lambda im: cards(im, SPEC)).save(OUT/"4-choice-2-00-and-locked-1920.png"); frame(film, size=(1280, 720), k=.75).save(OUT/"1-fight-1280-round3.png"); frame(film, early=True, clock="6:01").save(OUT/"3-choice-and-smith-1920-round3.png"); frame(empty, True, extra=shop_open).save(OUT/"2-shop-1920-round3.png"); frame(empty, True, extra=shop_word).crop((150, 20, 1510, 330)).save(OUT/"2-shop-filter-word-round3.png")

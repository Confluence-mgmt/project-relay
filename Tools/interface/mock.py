"""Puts the full pictures together, for the judge and as the drawing the builders work from.   python3 mock.py <folder with the pieces> <out folder>
The folder holds: icons/ (finish.py), art/ (shoot.py), film.png (a frame of the game with the heroes), empty.png (the same place without them)."""
import math, sys
from pathlib import Path
import abilities as ab, shop
from fight import *
HERE, OUT = Path(sys.argv[1]), Path(sys.argv[2]); W, H = 1920, 1080; PX = W/34; art = lambda n: Image.open(HERE/f"art/{n}.png")
at = lambda x, y, z=0: (W/2+x*PX, H/2-(y*math.sin(math.radians(55))+z*math.cos(math.radians(55)))*PX)
I = {f.stem: Image.open(f).convert("RGBA") for f in (HERE/"icons").glob("*.png")}
I |= {k: v.convert("RGBA") for k, v in dict(q=ab.gauntlet(art("q0")), w=ab.guard(art("w0")), e=ab.step(art("e0")), r=ab.dragon(art("dragon")), jin=ab.face(art("jinwoo"), 3, (.12, .08, .92, .88), colour=(86, 52, 44)), braum=ab.face(art("braum"), 4, (.05, .14, .89, .98), colour=(50, 66, 92)), kite=ab.face(art("kite"), 5, (.08, .10, .92, .94), colour=(64, 78, 52))).items()}; I["portrait"] = I["jin"]
WHO = [("Braum", 9, 1980, 2440, 1, None, (.15, 2.5)), ("Jinwoo", 9, 820, 1980, 0, 1010, (2.95, 2.6)), ("Kite", 8, 1240, 1420, 1, None, (-8.4, -1.9)), ("Kite", 8, 455, 1390, 0, 880, (4.95, -1.5))]
MINIONS = [(-5.0, 3.3, 1, .8), (-6.4, 2.5, 1, .8), (-6.9, 3.9, 1, .45), (-3.2, 3.9, 1, .8), (7.4, 3.2, 0, .6), (8.7, 2.1, 0, .6), (9.6, 3.7, 0, 1), (7.6, -3.6, 0, .6), (9.0, -2.6, 0, 1)]
FIGHT = dict(xp=.62, level=9, stats=[("ad", "148", 1), ("ap", "0", 0), ("armor", "71", 1), ("mr", "58", 1), ("as", "1.12", 0), ("haste", "14", 0), ("crit", "0%", 0), ("move", "5.9", 0)], passive=("iron_body", 7), abilities=[("Q", "q", "cool", "3", .45, None), ("W", "w", "ready", None, None, None), ("E", "e", "ready", None, None, (1, 2)), ("R", "r", "cool", "54", .985, None)], hp=1326, max=2140, was=1540, regen="+9", layers=(7, 10),
    items=[("iron_soles", None, None, None), ("unfallen_sash", .57, "34", None), ("nettle_mail", None, None, None), ("grudgebearer", None, None, "4"), ("hushcloak", .2, "2", None), ("heart_stone", None, None, None)], gold="1,240", buffs=[("grudgebearer", .7, "4", 1), ("rustfang", .4, "2", 0)], **{"layer text": "Iron Body  7 / 10"})
HOME = dict(FIGHT, abilities=[("Q", "q", "ready", None, None, None), ("W", "w", "ready", None, None, None), ("E", "e", "ready", None, None, (2, 2)), ("R", "r", "ready", None, None, None)], hp=2140, was=0, layers=(0, 10), passive=("iron_body", 0), buffs=[], items=[(k, None, None, None) for k in ("iron_soles", "unfallen_sash", "heart_stone", "plate_scrap", None, None)], stats=[("ad", "128", 1), ("ap", "0", 0), ("armor", "71", 1), ("mr", "38", 0), ("as", "1.12", 0), ("haste", "0", 0), ("crit", "0%", 0), ("move", "5.9", 1)], **{"layer text": "Iron Body  0 / 10"})
def frame(world, home=False, size=(W, H), k=1., extra=None):
    """The interface is drawn at 1080 lines and laid on by its edges. k: how large it is in this window. A small window gets a larger share for it, or nobody can read it."""
    out = world.resize(size, Image.LANCZOS).convert("RGBA"); w, h = round(size[0]/k), round(size[1]/k); all_ = Image.new("RGBA", (w, h)); SMALLEST[0] = 0 if k >= 1 else math.ceil(10/k); z = size[0]/W/k
    def group(f, dx, dy): g = Image.new("RGBA", (max(w, W), max(h, H))); f(g); lay(all_, g, (dx, dy))
    if not home:
        for x, y, t, hp in MINIONS: a, b = at(x, y, 1.4); small(all_, a*z, b*z-8, hp, t)
        for n, lv, hp, full, t, was, (x, y) in WHO: a, b = at(x, y, 2.1); overhead(all_, a*z, b*z-24, n, lv, hp, full, t, was)
        a, b = at(-1.76, -.76, 2.95); overhead(all_, a*z, b*z, "Jinwoo", 9, 1326, 2140, 1, 1540, 0, True); number(all_, a*z+98, b*z+4, "64", "hurt"); a, b = at(4.95, -1.5, 2.1); number(all_, a*z+62, b*z-62, "425", "crit"); a, b = at(2.95, 2.6, 2.1); number(all_, a*z+84, b*z-14, "92")
    heads = [("jin", -67, 0, 1), ("braum", -30, 24, 1), ("kite", -22, 28, 1)] if home else [("kite", -9, 23.5, 1), ("braum", 0, 28.5, 1), ("jin", 4.5, 29, 0), ("kite", 6, 22, 0), ("jin", -2.5, 24.5, 1)]
    group(lambda g: corner(g, I, dict(sees=[(-46, 26, 16), (-46, -26, 16), (-62, 0, 20), (-20, 26, 17) if home else (0, 24, 19), (-24, 24, 14), (-20, -24, 14)], gates=[(-46, 26, 1), (-46, -26, 1), (46, -26, 0), (-62, 0, 1), (62, 0, 0)], minions=[(-5, 28, 1), (-7, 27, 1), (-9, 28.4, 1), (8, 28, 0), (10, 26, 0), (-14, -26, 1), (-16, -26, 1), (-2, -26, 0), (0, -26, 0)], heads=heads, eye=(-55, 0) if home else (0, 25.6),
        friends=[dict(hp=.81, max=2440, name="Braum", pic="braum", level=9, ult=True), dict(hp=.87, max=1420, name="Kite", pic="kite", level=8, ult=False)])), w-W, h-H)
    T = dict(score=(14, 11), kda="6 / 2 / 5", farm="87", clock="11:42", smith="1:18", seals=1, feed=[("jin", ["kite"], "braum", 1), ("kite", [], "jin", 0)], **{"gates left": (2, 1)}); group(lambda g: score(g, I, T), w-W, 0); group(lambda g: middle(g, I, T), (w-W)//2, 0); group(lambda g: console(g, I, HOME if home else FIGHT), (w-W)//2, h-H)
    if not home: group(lambda g: news(g, I, ("jin", "braum", "Shutdown!", "Jinwoo has slain Braum   +280 gold")), (w-W)//2, 0)
    if extra: extra(all_)
    a = np.asarray(all_, "f4")/255; a = np.concatenate([a[..., :3]*a[..., 3:], a[..., 3:]], -1); import cv2; a = cv2.resize(a, size, interpolation=cv2.INTER_AREA) if k != 1 else a; o = np.asarray(out, "f4")[..., :3]/255; SMALLEST[0] = 0; return Image.fromarray((np.clip(o*(1-a[..., 3:])+a[..., :3], 0, 1)*255+.5).astype("u1"))
PRICE = dict(iron_spike=210, glow_shard=240, heart_stone=240, plate_scrap=180, woven_charm=250, sandals=180, glass_bead=360, sand_glass=150, leech_tooth=270, fine_needle=210, quick_string=180, iron_soles=700, still_soles=750, quick_soles=660, clear_soles=600, riveted_vest=640, grudgebearer=1860, counterweight=1920, unfallen_sash=1890, nettle_mail=1620, hushcloak=1770, slowheart=1800, oath_banner=1680, stormstring=1590, dead_eye=2040, red_thread=1920, giantfeller=1830, ambushers_knife=1710, nightstep_cloak=1770, rustfang=1650, cinderbook=1800, hollow_star=1740, frostglass=1560, ash_veil=1500, kind_lantern=1380, pactstone=1410)
SHOP = dict(gold=1240, prices=PRICE, pay=dict(nettle_mail=1200, riveted_vest=460), where="You are home", spec="Iron Body", next=("riveted_vest", "nettle_mail"), share=.26, left=1200, build=[("unfallen_sash", "have"), ("iron_soles", "have"), ("nettle_mail", "now"), ("grudgebearer", "later"), ("hushcloak", "later"), ("slowheart", "later")], own=dict(unfallen_sash=1, iron_soles=1, heart_stone=1, plate_scrap=1), star=dict(nettle_mail=3, grudgebearer=4, hushcloak=5, slowheart=6), sel="nettle_mail", role="Tank  ·  finished item",
    stats=[("armor", "60 armor", "71  >  131"), ("health", "250 health", "2,140  >  2,390")], passive=("Sting", ["Who hits you with a basic attack takes 8 + 10%", "of your armor as magic damage and heals 40%", "less for 3 seconds."]), bag=["iron_soles", "unfallen_sash", "heart_stone", "plate_scrap", None, None])
def shop_open(im):
    shop.draw(im, I, SHOP); shop.tip(im, I, "heart_stone", 640, 508, SHOP, ("health", "45 health"), "grudgebearer unfallen_sash hushcloak slowheart rustfang frostglass pactstone".split()); shop.pointer(im, 630, 664)
def shop_word(im): shop.draw(im, I, SHOP); shop.word(im, 7)
if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True); film, empty = Image.open(HERE/"film.png"), Image.open(HERE/"empty.png")
    frame(film).save(OUT/"1-fight-1920-round2.png"); frame(film, size=(1280, 720), k=.75).save(OUT/"1-fight-1280-round2.png"); frame(empty, True, extra=shop_open).save(OUT/"2-shop-1920-round2.png"); frame(empty, True, extra=shop_word).crop((150, 20, 1510, 330)).save(OUT/"2-shop-filter-word-round2.png")

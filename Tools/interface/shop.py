"""The shop, over the running game: what next on the left, everything by kind in the middle, the tree and the price on the right, his own things below."""
from pathlib import Path
import re
from pieces import *
def table(path):
    """Prices and parts, read from the game's own table."""
    low = lambda n: re.sub(r"(?<!^)(?=[A-Z])", "_", n).lower(); got = re.findall(r"\b(?:Part|Middle|Boots|Full)\((\w+), \"[^\"]+\", ([\d_]+)(?:, ItemRole\.\w+, ItemPassive\.\w+)?(?:, From\(([^)]*)\))?", Path(path).read_text()); return {low(n): int(p.replace("_", "")) for n, p, _ in got}, {low(n): [low(x.strip()) for x in f.split(",")] if f else [] for n, _, f in got}
NAMES = dict(iron_spike="Iron Spike", glow_shard="Glow Shard", heart_stone="Heart Stone", plate_scrap="Plate Scrap", woven_charm="Woven Charm", sandals="Sandals", glass_bead="Glass Bead", sand_glass="Sand Glass", leech_tooth="Leech Tooth", fine_needle="Fine Needle", quick_string="Quick String", iron_soles="Iron Soles", still_soles="Still Soles", quick_soles="Quick Soles", clear_soles="Clear Soles", stone_maul="Stone Maul", great_heart="Great Heart", ring_coat="Ring Coat", warded_cloak="Warded Cloak", sworn_hammer="Sworn Hammer", red_axe="Red Axe", tall_candle="Tall Candle", ash_page="Ash Page", twin_string="Twin String",
    grudgebearer="Grudgebearer", counterweight="Counterweight", unfallen_sash="Unfallen Sash", nettle_mail="Nettle Mail", hushcloak="Hushcloak", slowheart="Slowheart", oath_banner="Oath Banner", stormstring="Stormstring", dead_eye="Dead Eye", red_thread="Red Thread", giantfeller="Giantfeller", ambushers_knife="Ambusher's Knife", nightstep_cloak="Nightstep Cloak", rustfang="Rustfang", cinderbook="Cinderbook", hollow_star="Hollow Star", frostglass="Frostglass", ash_veil="Ash Veil", kind_lantern="Kind Lantern", pactstone="Pactstone")
KINDS = [("Fighter", "grudgebearer counterweight unfallen_sash"), ("Tank", "nettle_mail hushcloak slowheart oath_banner"), ("Marksman", "stormstring dead_eye red_thread giantfeller"), ("Assassin", "ambushers_knife nightstep_cloak rustfang"), ("Mage", "cinderbook hollow_star frostglass ash_veil"), ("Support", "kind_lantern pactstone")]
def heading(im, x, y, s, w): e = write(im, (x, y), s, "show", 20, (240, 206, 140), "lm", 1); g = np.zeros((2, max(1, int(x+w-e-12)), 4), "u1"); g[..., :3] = (176, 126, 62); g[..., 3] = np.linspace(170, 0, g.shape[1]); lay(im, Image.fromarray(g, "RGBA"), (e+10, y+1))
def price(im, x, y, n, can=True, size=15, anchor="mm"): write(im, (x, y), f"{n:,}", "strong", size, (255, 216, 108) if can else (142, 140, 134), anchor, 1)
def draw(im, I, s):
    X, Y, W, H = 150, 34, 1352, 806; v = Image.new("RGBA", im.size, (4, 5, 8, 120)); im.alpha_composite(v); P = s["prices"]; gold = s["gold"]
    place(im, panel(W, H, "dark", cut=16, corner=46, lift=9, inlay=5, seed=51), X, Y)
    r = Relief(W, H, seed=52); q = Image.new("RGBA", im.size)      # hollows for the three columns
    def bed(x, y, w, h, a=165): k = Image.new("RGBA", (w, h), (0, 0, 0, 0)); m = mask_shape(w, h, lambda d, z: cutbox(d, z, w, h, 7)); g = np.zeros((h, w, 4), "u1"); g[..., :3] = (9, 10, 14); g[..., 3] = a; k = Image.fromarray(g, "RGBA"); k.putalpha(ImageChops.multiply(m, Image.new("L", (w, h), a))); lay(im, k, (x, y)); d = Image.new("RGBA", (w, h)); ImageDraw.Draw(d).line([(7, 0), (w-7, 0)], fill=(0, 0, 0, 200)); ImageDraw.Draw(d).line([(7, h-1), (w-7, h-1)], fill=(130, 108, 78, 120)); lay(im, d, (x, y))
    lay(im, sign("anvil", 34), (X+22, Y+12)); write(im, (X+68, Y+34), "The Forge", "show", 36, (255, 236, 200), "lm", 2, gradient=(226, 168, 92))
    # search and what to show
    sx = X+326; bed(sx, Y+17, 210, 34, 215); lay(im, sign("find", 17), (sx+6, Y+21)); write(im, (sx+34, Y+34.5), "Search name or stat", "text", 14, (136, 134, 128), "lm", 0)
    for i, k in enumerate(["all", "ad", "ap", "health", "armor", "mr", "as", "crit", "life", "haste", "move"]): x = sx+226+35*i; place(im, panel(30, 30, "dark", cut=5, trim=i == 0, lift=4, seed=60, pad=14), x, Y+19); lay(im, sign(k, 17, "brass" if i == 0 else "steel"), (x+2.5, Y+21.5))
    lay(im, button(32, 32, "steel"), (X+W-50-14, Y+18-14)); lay(im, sign("cross", 14), (X+W-45, Y+23)); write(im, (X+W-66, Y+34), s["where"], "strong", 14, (148, 226, 122), "rm", 1)
    # left: what next
    lx, ly, lw = X+18, Y+64, 292; bed(lx, ly, lw, 650); portrait(im, I["jin"], lx+34, ly+36, 46, "brass", 4); write(im, (lx+68, ly+26), s["spec"], "show", 22, (255, 230, 184), "lm", 1); write(im, (lx+68, ly+48), "Recommended for you", "text", 13, QUIET, "lm", 1)
    y = ly+74; n = s["next"]; bx = Image.new("RGBA", (lw-16, 152)); g = np.linspace(1, 0, 152)[:, None]; a = np.zeros((152, lw-16, 4), "u1"); a[..., :3] = (150, 62, 18); a[..., 3] = (14+34*g); lay(im, Image.fromarray(a, "RGBA"), (lx+8, y)); write(im, (lx+20, y+17), "NEXT", "strong", 12, (255, 190, 110), "lm", 1); icon(im, I[n[0]], lx+22, y+32, 64, "brass", glow=(255, 132, 36), cut=7); write(im, (lx+100, y+42), NAMES[n[0]], "show", 23, PARCH, "lm", 1); write(im, (lx+100, y+64), "for " + NAMES[n[1]], "text", 13, QUIET, "lm", 1); lay(im, coin(18), (lx+96, y+74)); price(im, lx+122, y+87, s["pay"].get(n[0], P[n[0]]), True, 18, "lm")
    lay(im, outline(lw-44, 34), (lx+22-14, y+108-14)); write(im, (lx+lw/2, y+125.5), "Quick buy", "show", 20, (232, 196, 128), "mm", 1); key(im, lx+lw-52, y+114, "V", 22)
    y += 166; heading(im, lx+14, y+8, "Your build", lw-28); y += 24
    for i, (k, st) in enumerate(s["build"]):
        yy = y+62*i
        if st == "now": a = np.zeros((58, lw-16, 4), "u1"); a[..., :3] = (212, 150, 66); a[..., 3] = np.linspace(66, 6, lw-16)[None]; lay(im, Image.fromarray(a, "RGBA"), (lx+8, yy-1))
        icon(im, I[k], lx+20, yy+5, 46, "brass" if st != "later" else "steel", "ready", wide=3); write(im, (lx+78, yy+20), NAMES[k], "strong", 16, PARCH if st != "have" else (170, 214, 150), "lm", 1)
        if st == "have": write(im, (lx+78, yy+40), "you have it", "text", 13, (136, 178, 120), "lm", 1)
        elif st == "now": lay(im, bar(116, 7, s["share"], (232, 168, 60)), (lx+78, yy+37)); write(im, (lx+204, yy+40), f"{s['left']:,} left", "strong", 13, (255, 206, 120), "lm", 1)
        else: price(im, lx+78, yy+40, P[k], gold >= P[k], 14, "lm")
        if i < len(s["build"])-1: ImageDraw.Draw(im).line([(lx+43, yy+56), (lx+43, yy+61)], fill=(150, 112, 60, 255), width=2)
    # middle: everything
    mx, my, mw = X+322, Y+64, 634; bed(mx, my, mw, 650); c = 74; own = s["own"]
    def cell(k, x, y):
        can = gold >= s["pay"].get(k, P[k]); sel = k == s["sel"]; icon(im, I[k], x+9, y, 54, "brass" if can or sel else "steel", "ready" if can else "poor", glow=(255, 176, 70) if sel else None, wide=3, cut=6); price(im, x+36, y+70, s["pay"].get(k, P[k]), can, 14)
        if k in own: lay(im, tick(), (x+50, y-8))
        elif k in s["star"]: b = badge(9); lay(im, b, (x+61-b.width/2, y+2-b.height/2)); write(im, (x+61, y+2.5), str(s["star"][k]), "strong", 12, (255, 222, 150), "mm", 1)
    y = my+20
    for a, b in ((0, 1), (2, 3), (4, 5)):
        for j in (a, b):
            x = mx+16+(0 if j == a else c*4+16)
            ks = KINDS[j][1].split(); heading(im, x+8, y, KINDS[j][0], c*len(ks)-24); [cell(k, x+c*i, y+18) for i, k in enumerate(ks)]
        y += 110
    x = mx+16; heading(im, x+8, y, "Boots", c*4-24); [cell(k, x+c*i, y+18) for i, k in enumerate("iron_soles still_soles quick_soles clear_soles".split())]; y += 108
    for t, q in (("Components", "stone_maul great_heart ring_coat warded_cloak sworn_hammer red_axe tall_candle ash_page twin_string leech_tooth fine_needle"), ("Basic components", "iron_spike glow_shard heart_stone plate_scrap woven_charm sandals glass_bead sand_glass quick_string")):
        heading(im, mx+22, y, t, mw-60)
        for i, k in enumerate(q.split()): xx = mx+15+56*i; can = gold >= s["pay"].get(k, P[k]); icon(im, I[k], xx+7, y+19, 42, "brass" if can else "steel", "ready" if can else "poor", wide=3); price(im, xx+28, y+75, s["pay"].get(k, P[k]), can, 13); k in own and lay(im, tick(), (xx+36, y+11))
        y += 98
    # right: one thing, whole
    rx, ry, rw = X+968, Y+64, 366; bed(rx, ry, rw, 650); k = s["sel"]; icon(im, I[k], rx+20, ry+20, 72, "brass", cut=8); write(im, (rx+108, ry+32), NAMES[k], "show", 29, (255, 236, 200), "lm", 2); write(im, (rx+108, ry+58), s["role"], "text", 14, QUIET, "lm", 1); lay(im, coin(18), (rx+104, ry+72)); e = write(im, (rx+130, ry+85), f"{P[k]:,} total", "strong", 16, QUIET, "lm", 1); write(im, (e+14, ry+85), f"{s['left']:,} left", "strong", 18, (255, 216, 108), "lm", 1); y = ry+120
    for i, (g, t, now) in enumerate(s["stats"]): yy = y+25*i; lay(im, sign(g, 16), (rx+18, yy-12)); e = write(im, (rx+46, yy), t, "strong", 16, PARCH, "lm", 1); write(im, (rx+rw-20, yy), now, "strong", 14, (150, 226, 122), "rm", 1)
    y += 25*len(s["stats"])+4; write(im, (rx+20, y+4), s["passive"][0], "show", 20, (255, 190, 104), "lm", 1)
    for i, t in enumerate(s["passive"][1]): write(im, (rx+20, y+27+20*i), t, "text", 14.5 if False else 15, (212, 206, 190), "lm", 1)
    y += 27+20*len(s["passive"][1])+8; heading(im, rx+20, y, "Built from", rw-40); d = ImageDraw.Draw(im); ty = y+20; cx = rx+rw/2
    L = lambda q: (d.line(q, fill=(16, 12, 9, 255), width=5), d.line(q, fill=(186, 134, 66, 255), width=2)); have = list(s["have"]); wide = lambda k: max(1, sum(wide(c) for c in s["from"].get(k, [])))
    step = min(92, (rw-24)/wide(k)); rows = (ty+2, ty+108, ty+206); size = (56, 48, 42)
    def grow(k, x0, deep):
        """The parts share the width by how many ends they have. Returns the middle of this one."""
        got = deep and k in have; got and have.remove(k); x = x0+wide(k)*step/2; kids = [] if got and deep > 1 else s["from"].get(k, []); at = x0; mid = []
        for c in kids: mid.append(grow(c, at, deep+1)); at += wide(c)*step
        if mid: x = (mid[0]+mid[-1])/2; y0, y1 = rows[deep]+size[deep]+27, rows[deep+1]-5; ym = (y0+y1)/2; L([(x, y0), (x, ym)]); len(mid) > 1 and L([(mid[0], ym), (mid[-1], ym)]); [L([(m, ym), (m, y1)]) for m in mid]
        z = size[deep]; y = rows[deep]; pay = s["left"] if not deep else s["pay"].get(k, P[k]); icon(im, I[k], int(x-z/2), int(y), z, "brass" if got else "steel", "ready", glow=(96, 210, 90) if got else None, wide=3); (lay(im, tick(), (x+z/2-13, y-7)), write(im, (x, y+z+13), "have", "strong", 13, (150, 226, 122), "mm", 1)) if got else price(im, x, y+z+13, pay, gold >= pay, 14); return x
    grow(k, rx+(rw-wide(k)*step)/2, 0)
    # the sum, so that nobody wonders where the rest of the price comes from
    have = list(s["have"]); need = [to_pay(c, P, s["from"], have) for c in s["from"][k]]; join_ = s["left"]-sum(need); yy = ty+316; write(im, (rx+20, yy), "Components", "text", 14, QUIET, "lm", 1); write(im, (rx+rw-20, yy), f"{sum(need):,}", "strong", 14, PARCH, "rm", 1); write(im, (rx+20, yy+20), "Combining", "text", 14, QUIET, "lm", 1); write(im, (rx+rw-20, yy+20), f"{join_:,}", "strong", 14, PARCH, "rm", 1)
    # the foot: what he owns, take back, sell, pay
    fy = Y+H-78; write(im, (X+30, fy+18), "Your items", "show", 19, (240, 206, 140), "lm", 1); write(im, (X+30, fy+40), "right click sells", "text", 13, QUIET, "lm", 1)
    for i, q in enumerate(s["bag"]): x = X+160+58*i; icon(im, I.get(q), x, fy+4, 48, "steel", wide=3)
    x = X+524; lay(im, button(126, 40, "steel"), (x-14, fy+8-14)); lay(im, coin(18), (x+10, fy+15)); write(im, (x+76, fy+28.5), "Sell", "show", 20, PARCH, "mm", 1); x += 140; lay(im, button(126, 40, "steel"), (x-14, fy+8-14)); lay(im, sign("undo", 18), (x+10, fy+14)); write(im, (x+74, fy+28.5), "Undo", "show", 20, PARCH, "mm", 1); key(im, x+100, fy+17, "Z", 20)
    lay(im, coin(34), (X+W-560+30, fy+7)); write(im, (X+W-486, fy+28), f"{gold:,}", "strong", 30, (255, 224, 120), "lm", 2); lay(im, button(366, 54), (rx-14, fy+1-14)); write(im, (rx+122, fy+27), "Buy", "show", 28, (255, 246, 226), "mm", 2); lay(im, coin(26), (rx+170, fy+10)); write(im, (rx+206, fy+28), f"{s['left']:,}", "strong", 24, (255, 232, 140), "lm", 2)
def to_pay(k, price, parts, have):
    """What is left of the price of k when what he has goes into it. Takes it out of have, so that nothing counts twice."""
    if k in have: have.remove(k); return 0
    kids = parts.get(k, []); return price[k]-sum(price[c]-to_pay(c, price, parts, have) for c in kids)
WORDS = dict(all="Everything", ad="Attack damage", ap="Ability power", health="Health", armor="Armor", mr="Magic resist", **{"as": "Attack speed"}, crit="Crit chance", life="Lifesteal", haste="Haste", move="Move speed")
def pointer(im, x, y):
    """Our own mouse: a brass arrowhead."""
    k = 4; g = Image.new("RGBA", (34*k, 40*k)); d = ImageDraw.Draw(g); q = [(3, 3), (27, 17), (16, 20), (11, 31)]; d.polygon([(a*k, b*k) for a, b in q], fill=(20, 14, 8, 255)); d.polygon([(a*k, b*k) for a, b in ((5.5, 6), (23, 16.4), (14.6, 18.6), (10.6, 27))], fill=(238, 190, 104, 255)); d.polygon([(a*k, b*k) for a, b in ((5.5, 6), (14.6, 18.6), (10.6, 27))], fill=(176, 120, 52, 255)); lay(im, g.resize((34, 40), Image.LANCZOS), (x-4, y-4))
def tip(im, I, k, x, y, s, stat, into):
    """What stands under the mouse: the part, what it gives, and what it goes into."""
    rows_ = -(-len(into)//7); w, h = 336, 100+44*rows_; place(im, panel(w, h, "dark", cut=7, lift=5, seed=77), x, y); write(im, (x+18, y+22), NAMES[k], "show", 21, (255, 236, 200), "lm", 1); write(im, (x+w-18, y+23), f"{s['prices'][k]:,}", "strong", 16, (255, 216, 108), "rm", 1); lay(im, sign(stat[0], 15), (x+14, y+34)); write(im, (x+40, y+46), stat[1], "strong", 14, PARCH, "lm", 1); write(im, (x+18, y+72), "Builds into", "text", 13, QUIET, "lm", 1); [icon(im, I[q], x+18+43*(i % 7), y+88+44*(i//7), 36, "steel", wide=2) for i, q in enumerate(into)]
def word(im, i, X=150, Y=34):
    """The word for a filter sign, under the mouse."""
    k = list(WORDS)[i]; x = X+326+226+35*i+15; w = int(font("strong", 14).getlength(WORDS[k]))+24; place(im, panel(w, 28, "dark", cut=5, lift=4, seed=78), x-w//2, Y+56); write(im, (x, Y+70.5), WORDS[k], "strong", 14, PARCH, "mm", 1); pointer(im, x+2, Y+36)
@lru_cache(4)
def tick(): n = 20; g = Image.new("RGBA", (n*4, n*4)); d = ImageDraw.Draw(g); d.ellipse([4, 4, 75, 75], fill=(24, 58, 24, 255), outline=(150, 226, 110, 255), width=6); d.line([(22, 42), (36, 56), (60, 26)], fill=(210, 255, 180, 255), width=9, joint="curve"); return g.resize((n, n), Image.LANCZOS)

"""One full picture of a fight.   python fight.py <picture of the game> <folder of icons> <out.png>      At 1920 x 1080, drawn over a frame of the game."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
from pieces import *
import smallmap
def load(folder, n): f = Path(folder)/f"{n}.png"; return Image.open(f).convert("RGBA") if f.exists() else None
def console(im, I, s):
    x0, y0 = 500, 856; W, H = 920, 224; X = 526
    r = Relief(W, H, seed=11, at=(x0, y0)); body = [(X, 1090), (X, 966), (X+14, 952), (806, 952), (826, 914), (842, 900), (1206, 900), (1222, 914), (1390, 914), (1406, 930), (1406, 1090)]
    m = r.poly(body); r.slab(m, "steel", 8, 7, base=0, dent=1.5); r.slab(r.rim(m, 4.5, 6.6), "brass", 1.8, 1, dent=.1)
    inner = np.where(r.inside(m) > 11, 1., 0); r.carve(inner, 2.6, 2.5, "dark")
    # the middle is one raised slab: what he does stands higher than what he owns
    c = r.poly([(832, 1090), (832, 916), (844, 905), (1202, 905), (1214, 916), (1214, 1090)]); r.slab(c, "steel", 3.6, 4, base=5, dent=1.4); r.slab(r.rim(c, 3.6, 5.0), "brass", 1.2, .8, dent=0)
    r.carve(r.box(X+13, 964, 674, 1070, cut=6), 4.5, 3); r.carve(r.box(839, 999, 1207, 1056, cut=6), 5, 3)
    for x, y in ((X+9, 1072), (X+9, 962), (1398, 1072), (1398, 936), (846, 1068), (1200, 1068)): r.rivet(x, y, 3)
    # the wheel of the portrait
    px, py = 750, 1002; r.slab(r.disc(px, py, 76), "steel", 9, 6, base=5, dent=1.2); r.slab(r.disc(px, py, 74.5, 72.4), "brass", 12, 1.2, base=3, dent=0); r.carve(r.disc(px, py, 69.5), 6, 2.5); r.slab(r.disc(px, py, 61.5, 58), "brass", 7, 1.8, base=5, dent=.1)
    for a in range(0, 360, 60): t = math.radians(a+30); r.slab(r.star(px+73.4*math.cos(t), py+73.4*math.sin(t), 5, 4, t), "brass", 13, 2.2, base=3, dent=0)
    lay(im, r.picture(shadow=16, ember=.8), (x0, y0))
    pie_ring(im, px, py, 68, 63.4, s["xp"], (255, 170, 62)); p = disc_pic(I["portrait"], 116, bool(s.get("dead"))); lay(im, p, (px-58, py-58)); sh = Image.new("RGBA", (124, 124)); d = ImageDraw.Draw(sh); d.ellipse([3, 3, 120, 120], outline=(0, 0, 0, 170), width=4); lay(im, sh.filter(ImageFilter.GaussianBlur(2)), (px-62, py-62)); level(im, px, py+66, s["level"], 17); s.get("dead") and write(im, (px, py), str(s["dead"]), "strong", 52, (255, 246, 228), "mm", 3)
    # stats
    for i, (k, v, up) in enumerate(s["stats"]): x = X+21+66*(i % 2); y = 972+24*(i//2); lay(im, sign(k, 15), (x-4, y-2)); write(im, (x+21, y+9), v, "strong", 15, (150, 232, 120) if up else PARCH, "lm", 1)
    # abilities
    a = s["passive"]; icon(im, I.get(a[0]), 842, 932, 44, "steel"); write(im, (887, 978), str(a[1]), "strong", 16, (255, 226, 150), "rb", 2)
    for i, (k, n, st, sec, share, ch) in enumerate(s["abilities"]):
        x = 899+77*i; icon(im, I[n], x, 914, 70, "brass" if st != "locked" else "steel", st, share, (255, 140, 40) if st == "ready" and ch == "lit" else None, None, wide=4, cut=7)
        if sec: write(im, (x+35, 948), sec, "strong", 30, (255, 246, 228), "mm", 3)
        if st == "locked" and ch: lay(im, sign("lock", 24, "steel"), (x+19, 920)); write(im, (x+35, 961), ch, "strong", 13, (222, 214, 196), "mm", 2)
        key(im, x-6, 971, k, 21, st != "locked")
        if isinstance(ch, tuple):
            for j in range(ch[1]): b = badge(9, "brass"); q = (x+56-j*18, 977); lay(im, b, (q[0]-b.width/2, q[1]-b.height/2)); g = Image.new("RGBA", (16, 16)); ImageDraw.Draw(g).ellipse([2, 2, 13, 13], fill=(120, 214, 255, 255) if ch[1]-1-j < ch[0] else (24, 26, 32, 255)); lay(im, g.filter(ImageFilter.GaussianBlur(.6)), (q[0]-8, q[1]-8))
    # life and the layers of his spec
    b = bar(360, 26, s["hp"]/s["max"], (66, 176, 62), s["was"]/s["max"], s.get("shield", 0)/s["max"], 100, s["max"]); lay(im, b, (843, 1002)); write(im, (1023, 1015), f"{s['hp']} / {s['max']}", "strong", 18, (255, 255, 246), "mm", 2); write(im, (1198, 1015), s["regen"], "text", 13, (206, 236, 190), "rm", 2)
    n, full = s["layers"]; g = 3; w = (360-g*(full-1))/max(full, 1)
    for i in range(full): lay(im, bar(int(w), 12, 1, (232, 168, 60) if i < n else (30, 32, 38), gloss=1 if i < n else .2), (843+i*(w+g), 1035))
    write(im, (1023, 1066), s["layer text"], "strong", 13, (240, 210, 140), "mm", 1)
    # items, gold, recall
    for i, it in enumerate(s["items"]):
        x = 1231+54*(i % 3); y = 930+54*(i//3); n, share, sec, count = it; icon(im, I.get(n), x, y, 46, "steel", "cool" if share else "ready", share, None, sec, wide=3, cut=5)
        if count: write(im, (x+44, y+46), count, "strong", 13, (255, 240, 200), "rb", 2)
    lay(im, button(110, 32), (1231-14, 1040-14)); lay(im, coin(24), (1233, 1040)); write(im, (1264, 1056.5), s["gold"], "strong", 20, (255, 224, 120), "lm", 2); write(im, (1335, 1057), "P", "strong", 13, (255, 236, 200), "rm", 1); lay(im, button(38, 32, "steel"), (1351-14, 1040-14)); lay(im, sign("home", 20), (1356, 1042)); write(im, (1388, 1073), "B", "strong", 11, PARCH, "rb", 1)
    for i, (n, share, t, good) in enumerate(s["buffs"]): x = 846+46*i; portrait(im, I[n], x+14, 876, 32, "brass" if good else "ember", 3); pie_ring(im, x+14, 876, 19.6, 17.4, share, (255, 196, 90) if good else (255, 84, 60)); write(im, (x+30, 899), t, "strong", 17, (255, 246, 226), "rb", 3)
def apart(p, gap, w, h):
    p = p.copy()+np.arange(len(p))[:, None]*.01
    for _ in range(80):
        for i in range(len(p)):
            for j in range(i):
                v = p[i]-p[j]; l = np.hypot(*v)
                if l < gap: v = v/max(l, 1e-6)*(gap-l)*.5; p[i] += v; p[j] -= v
        p = np.clip(p, 13, (w-13, h-13))
    return p
@lru_cache(8)
def tower(own, core):
    """On the small map: a plain shape in the colour of the team with a dark edge. The core is a square on its point."""
    k = 6; n = 20 if core else 16; g = Image.new("RGBA", (n*k, n*k)); d = ImageDraw.Draw(g); c = (110, 176, 255, 255) if own else (255, 104, 84, 255); q = [(.5, .04), (.96, .5), (.5, .96), (.04, .5)] if core else [(.12, .10), (.32, .10), (.32, .24), (.42, .24), (.42, .10), (.58, .10), (.58, .24), (.68, .24), (.68, .10), (.88, .10), (.88, .42), (.76, .50), (.80, .92), (.20, .92), (.24, .50), (.12, .42)]
    p = [(x*n*k, y*n*k) for x, y in q]; d.line(p+p[:2], fill=(8, 10, 16, 255), width=int(3.2*k), joint="curve"); d.polygon(p, fill=c); return g.resize((n, n), Image.LANCZOS)
def corner(im, I, s):
    x, y, w, h = 1536, 856, 360, 200
    place(im, panel(w+24, h+24, "dark", cut=12, corner=46, lift=8, seed=9), x-12, y-12+12); y += 12; m = smallmap.picture(w, h); d = ImageDraw.Draw(m)
    fog = Image.new("L", (w, h), 120); f = ImageDraw.Draw(fog)
    for q in s["sees"]: a, b = smallmap.at(*q[:2]); r = q[2]*w/144; f.ellipse([a-r, b-r, a+r, b+r], fill=0)
    k = Image.new("RGBA", (w, h), (5, 8, 14, 0)); k.putalpha(fog.filter(ImageFilter.GaussianBlur(5))); m.alpha_composite(k); lay(im, m, (x, y))
    for (a, b, t) in s["gates"]: q = smallmap.at(a, b); g = tower(t, abs(a) > 60); lay(im, g, (x+q[0]-g.width/2, y+q[1]-g.height/2))
    d = ImageDraw.Draw(im)
    for a, b, t in s["minions"]: q = smallmap.at(a, b); d.rectangle([x+q[0]-2, y+q[1]-2, x+q[0]+2, y+q[1]+2], fill=BLUE if t else RED, outline=(8, 8, 10))
    true = np.array([smallmap.at(a, b) for _, a, b, _ in s["heads"]], float); p = apart(true, 25, w, h)
    for q, o in zip(true, p):
        if np.hypot(*(q-o)) > 4: d.line([x+q[0], y+q[1], x+o[0], y+o[1]], fill=(240, 236, 220, 200), width=1); d.ellipse([x+q[0]-2, y+q[1]-2, x+q[0]+2, y+q[1]+2], fill=(240, 236, 220))
    for (n, _, _, t), o in zip(s["heads"], p): portrait(im, I[n], x+o[0], y+o[1], 21, "blue" if t else "red", 2, BLUE if t else RED)
    q = smallmap.at(*s["eye"]); c = Image.new("RGBA", im.size); e = ImageDraw.Draw(im); vw, vh = 34*360/144/2, 19.1/.82*360/144/2; e.rectangle([x+q[0]-vw, y+q[1]-vh, x+q[0]+vw, y+q[1]+vh], outline=(240, 240, 236), width=1)
    for i, a in enumerate(s["friends"]):  # his two friends stand over the map, where the eye goes anyway
        X_, Y_ = 1552+178*i, 806; place(im, panel(134, 40, "dark", cut=8, seed=20+i, lift=6), X_+24, Y_-4); lay(im, bar(98, 13, a["hp"], (58, 132, 236) if not a.get("dead") else (60, 60, 64), None, 0, 100, a["max"]), (X_+52, Y_+4)); write(im, (X_+52, Y_+24), a["name"], "strong", 13, PARCH, "lm", 1)
        portrait(im, I[a["pic"]], X_+20, Y_+16, 50, "steel", 5, BLUE, a.get("dead")); level(im, X_+2, Y_+36, a["level"], 11)
        g = badge(8, "brass"); lay(im, g, (X_+146-g.width/2, Y_+28-g.height/2)); o = Image.new("RGBA", (24, 24)); ImageDraw.Draw(o).ellipse([7, 7, 16, 16], fill=(110, 232, 130, 255) if a["ult"] else (40, 42, 48, 255)); lay(im, o.filter(ImageFilter.GaussianBlur(.7)), (X_+146-12, Y_+28-12))
def score(im, I, s):
    X_ = 1536; place(im, panel(392, 38, "dark", cut=9, seed=31, lift=6), X_, -4); x = X_+18
    write(im, (x, 16), str(s["score"][0]), "strong", 21, BLUE, "lm", 1); write(im, (x+32, 16), "vs", "text", 12, QUIET, "lm", 1); write(im, (x+54, 16), str(s["score"][1]), "strong", 21, RED, "lm", 1); lay(im, sign("swords", 18), (x+96, 3)); x = max(x+200, write(im, (x+122, 16), s["kda"], "strong", 17, PARCH, "lm", 1)+14); lay(im, sign("farm", 17), (x, 3)); write(im, (x+24, 16), s["farm"], "strong", 17, PARCH, "lm", 1); write(im, (X_+376, 16), s["clock"], "strong", 21, (255, 246, 226), "rm", 1)
    for i, (a, helps, b, ours) in enumerate(s["feed"]):
        y = 50+48*i; w = 176+30*len(helps); x = 1912-w; g = np.linspace(0, 1, w)[None, :, None]; place(im, panel(w-22, 30, "dark", cut=6, trim=False, lift=4, seed=36), x, y+4)
        portrait(im, I[b], 1912-22, y+19, 40, "red" if ours else "blue", 3, RED if ours else BLUE, True); lay(im, sign("swords", 22), (1912-22-58-13, y+4)); X2 = 1912-22-112
        portrait(im, I[a], X2, y+19, 40, "blue" if ours else "red", 3, BLUE if ours else RED)
        for j, n in enumerate(helps): portrait(im, I[n], X2-40-30*j, y+23, 24, "blue" if ours else "red", 2, BLUE if ours else RED)
def middle(im, I, s):
    # the middle: gates that still stand, and when the Smith wakes
    place(im, panel(296, 46, "dark", cut=12, seed=33, lift=7), 812, -6); [lay(im, tint(sign("gate", 21, "steel"), t, n < s["gates left"][t]), (826+n*28 if t == 0 else 1066-n*28, 6)) for t in (0, 1) for n in range(2)]
    lay(im, sign("anvil", 26), (902, 4)); write(im, (944, 20), s["smith"], "strong", 21, (255, 206, 130), "lm", 2)
    for i in range(2): b = badge(7, "brass"); lay(im, b, (1012+18*i-b.width/2, 20-b.height/2)); o = Image.new("RGBA", (20, 20)); ImageDraw.Draw(o).ellipse([6, 6, 13, 13], fill=(255, 150, 50, 255) if i < s["seals"] else (30, 32, 38, 255)); lay(im, o.filter(ImageFilter.GaussianBlur(.6)), (1012+18*i-10, 10))
def tint(g, t, on): c = np.asarray(g, "f4").copy(); l = c[..., :3].mean(-1, keepdims=True); c[..., :3] = np.clip(l*(np.array([.62, 1.05, 1.9]) if t == 0 else np.array([1.9, .66, .52]))*1.15, 0, 255) if on else l*.42; return Image.fromarray(c.astype("u1"))
def news(im, I, s):
    a, b, head, sub = s; x, y, w = 960, 98, 2*int((int(font("strong", int(13*LARGER[0]+.5)).getlength(sub))+212)/2); r = Relief(w, 80, seed=41); m = r.poly([(56, 18), (w-56, 18), (w-30, 40), (w-56, 62), (56, 62), (30, 40)]); r.slab(m, "steel", 6, 5, base=0, dent=.45); r.slab(r.rim(m, 3.4, 5), "brass", 1.4, 1, dent=0); r.carve(np.where(r.inside(m) > 7, 1., 0), 2.5, 2, "dark"); lay(im, r.picture(shadow=14, ember=.6), (x-w/2, y-40))
    portrait(im, I[a], x-w/2+50, y, 56, "brass", 4, BLUE); portrait(im, I[b], x+w/2-50, y, 56, "steel", 4, RED, True); write(im, (x, y-10), head, "show", 25, (255, 240, 208), "mm", 2, gradient=(255, 204, 120)); write(im, (x, y+11.5), sub, "strong", 13, (222, 216, 200), "mm", 1)
def overhead(im, x, y, name, lv, hp, full, team, was=None, shield=0, me=False, w=112):
    w, tall = (134, 15) if me else (w, 12)
    """Level, name and life over a hero. A mark every hundred, a heavy one every thousand."""
    c = (72, 186, 66) if me else (58, 132, 236) if team else (226, 58, 44); x = int(x-w/2+10); q = panel(w+8, tall+8, "hollow", cut=4, trim=False, lift=4, seed=5, pad=14); place(im, q, x-4, y-4); lay(im, bar(w, tall, hp/full, c, was and was/full, shield/full, 100, full), (x, y)); level(im, x-13, y+tall/2, lv, 16 if me else 14, "brass" if me else "blue" if team else "red"); write(im, (x+w/2, y-15), name, "strong", 14, (255, 236, 170) if me else (214, 230, 255) if team else (255, 214, 204), "mm", 2)
def small(im, x, y, hp, team): x, y = int(x-24), int(y); ImageDraw.Draw(im).rectangle([x-1, y-1, x+48, y+6], fill=(8, 8, 10)); lay(im, bar(48, 6, hp, (70, 146, 240) if team else (222, 66, 50), gloss=.4), (x, y))
def ground_ring(im, x, y, r, colour, wide=2.5, power=1.):
    """Under a hero. His own is gold-white and larger, so that he finds himself at once (R134)."""
    k = 3; n = int(r*2+30); m = Image.new("L", (n*k, n*k), 0); ImageDraw.Draw(m).ellipse([15*k, (n/2-r*.819)*k, (n-15)*k, (n/2+r*.819)*k], outline=255, width=int(wide*k)); m = m.resize((n, n), Image.LANCZOS)
    for q, a in ((m.filter(ImageFilter.GaussianBlur(4)), 1.3*power), (m, power)): c = Image.new("RGBA", (n, n), (*colour, 0)); c.putalpha(q.point(lambda v: min(255, int(v*a)))); lay(im, c, (x-n/2, y-n/2))
def own_area(im, x, y, r): ground_ring(im, x, y, r, (236, 232, 214), 1.3, .42)
def danger(im, x, y, r, share=1.):
    """Only what an enemy is about to hit: a thick red edge with a dark line round it. The strong fill grows from the middle: when it reaches the edge, it lands."""
    k = 2; n = int(r*2+30)*k; yy, xx = np.mgrid[0:n, 0:n]/k-n/k/2+.5/k; d = np.hypot(xx, yy/.819); g = share*(r-4); on = np.clip(r-d, 0, 1); full = np.clip(g-d+.5, 0, 1); front = np.exp(-((d-g)/1.5)**2)*(share < 1); edge = np.clip(3.6-abs(d-r+1.6), 0, 1); dark = np.clip(2.6-abs(d-r-3.4), 0, 1)
    a = np.zeros((n, n, 4), "f4"); a[..., :3] = (214, 24, 16); a[..., 3] = (46+30*np.clip(d/r, 0, 1)**6)*on+full*(74+50*np.clip(d/max(g, 1), 0, 1)**3)
    for m, c in ((front*.9, (255, 146, 110, 240)), (dark, (26, 3, 3, 235)), (edge, (255, 50, 32, 255))): m = m[..., None]; a = a*(1-m)+np.array(c, "f4")*m
    q = Image.fromarray(np.clip(a, 0, 255).astype("u1"), "RGBA").resize((n//k, n//k), Image.LANCZOS); lay(im, q, (x-n/k/2, y-n/k/2))
def number(im, x, y, s, kind="hit"):
    c, g, size = {"hit": ((255, 236, 200), (255, 150, 60), 24), "crit": ((255, 240, 170), (255, 96, 24), 40), "gold": ((255, 236, 140), (240, 180, 50), 20), "hurt": ((255, 120, 100), (226, 40, 30), 22)}[kind]; write(im, (x, y), s, "show", size, c, "mm", 3, gradient=g)

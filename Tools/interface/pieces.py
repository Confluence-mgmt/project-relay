"""The pieces of the screen: frames, slots, bars, the small map, letters. Each piece is a picture of its own, so that Unity can use it as it is."""
import math
from functools import lru_cache
from pathlib import Path
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
from relief import Relief, K, field
from relief import NAMES as _N
NAMES_ = _N.index
F = Path(__file__).resolve().parents[2]/"Game/Assets/Relay/Resources/Interface"
FILES = dict(show="Grenze-SemiBold.ttf", strong="Inter-SemiBold.otf", text="Inter-Medium.otf")
PARCH, QUIET, BRASS, GOLD, EMBER = (242, 232, 207), (160, 158, 150), (222, 170, 84), (255, 206, 92), (255, 122, 40)
BLUE, RED, GREEN = (84, 156, 255), (255, 84, 66), (92, 196, 78)
LARGER = [1.]      # in a small window what counts in a fight is written larger: stacks, keys, seconds, the friends
SMALLEST = [0]      # in a small window the letters stop getting smaller: 10 pixels
@lru_cache(200)
def font(face, size): return ImageFont.truetype(str(F/FILES[face]), size)
def write(im, at, s, face="strong", size=16, fill=PARCH, anchor="la", edge=2, shade=.85, gradient=None):
    """Letters with a dark edge and a soft shadow, so that they stand on any ground."""
    size = int(size*LARGER[0]+.5) if face == "strong" and size <= 17 else size; f = font(face, max(size, SMALLEST[0])); x, y = at; b = ImageDraw.Draw(im).textbbox((x, y), s, font=f, anchor=anchor); p = 8; x0, y0, x1, y1 = b[0]-p, b[1]-p, b[2]+p, b[3]+p; w, h = int(x1-x0), int(y1-y0); m = Image.new("L", (w, h), 0); ImageDraw.Draw(m).text((x-x0, y-y0), s, font=f, anchor=anchor, fill=255); full = m.filter(ImageFilter.MaxFilter(3)) if edge else m; soft = full.filter(ImageFilter.GaussianBlur(edge or 1)) if edge else None
    if edge: k = Image.new("RGBA", (w, h), (4, 4, 6, 0)); k.putalpha(ImageChops.lighter(full.point(lambda v: int(v*shade)), soft.point(lambda v: min(255, int(v*1.5*shade))))); lay(im, k, (int(x0), int(y0+1)))
    c = Image.new("RGBA", (w, h), (*fill, 255))
    if gradient: g = np.linspace(0, 1, h)[:, None, None]; a = np.clip(np.array(fill)*(1-g)+np.array(gradient)*g, 0, 255); c = Image.fromarray(np.broadcast_to(np.dstack([a, np.full((h, 1, 1), 255)]), (h, w, 4)).astype("u1"), "RGBA")
    c.putalpha(m); lay(im, c, (int(x0), int(y0))); return x1-p
def lay(im, p, at, alpha=1.):
    if alpha < 1: p = p.copy(); p.putalpha(p.getchannel("A").point(lambda v: int(v*alpha)))
    x, y = int(round(at[0])), int(round(at[1])); q = p.crop((max(0, -x), max(0, -y), min(p.width, im.width-x), min(p.height, im.height-y))); im.alpha_composite(q, (max(0, x), max(0, y)))
def mask_shape(w, h, f, k=4): m = Image.new("L", (w*k, h*k), 0); f(ImageDraw.Draw(m), k); return m.resize((w, h), Image.LANCZOS)
def cutbox(d, k, w, h, c, fill=255, i=0): d.polygon([(q[0]*k, q[1]*k) for q in ((i+c, i), (w-i-c, i), (w-i, i+c), (w-i, h-i-c), (w-i-c, h-i), (i+c, h-i), (i, h-i-c), (i, i+c))], fill=fill)
# ---- slots -------------------------------------------------------------------------------------------------------------------
RINGS = {"brass": ("brass", None), "steel": ("steel", None), "fighter": ("brass", (150, 58, 24)), "ready": ("brass", (255, 150, 40))}
@lru_cache(300)
def slot(size, rim="brass", glow=None, wide=4, cut=5):
    """The frame of an icon: a carved bed, a metal rim with worn corners. The icon goes in under it."""
    p = 10; r = Relief(size+2*p, size+2*p, seed=size); o = r.box(p-wide, p-wide, p+size+wide, p+size+wide, cut=cut+2); i = r.box(p, p, p+size, p+size, cut=cut); m = np.clip(o-i, 0, 1); r.slab(m, rim, 3.2, wide*.55, "round", base=0, dent=.35)
    for x, y in ((p, p), (p+size, p), (p, p+size), (p+size, p+size)) if wide > 3 else (): q = np.clip(r.star(x, y, wide+3.4, 4)-i*.0, 0, 1)*np.clip(1-i*1., 0, 1); r.slab(q, "steel" if rim == "brass" else "brass", 4.6, 2.5, base=0, dent=.2)
    r.A = np.where(i > .5, 0, np.maximum(m, r.A)); im = r.picture(shadow=5, ember=.7); a = np.asarray(im).copy(); mi = Image.fromarray((r.box(p, p, p+size, p+size, cut=cut)*255).astype("u1")).resize(im.size, Image.BOX); a[..., 3] = np.minimum(a[..., 3], 255-np.asarray(mi)); im = Image.fromarray(a)
    if glow: g = mask_shape(im.width, im.height, lambda d, k: (d.rectangle([(p-wide-1)*k, (p-wide-1)*k, (p+size+wide+1)*k, (p+size+wide+1)*k], fill=255), d.rectangle([(p-1)*k]*2+[(p+size+1)*k]*2, fill=0))); h = g.filter(ImageFilter.GaussianBlur(5)); c = Image.new("RGBA", im.size, (*glow, 0)); c.putalpha(ImageChops.lighter(h.point(lambda v: min(255, int(v*1.5))), g.point(lambda v: int(v*.55)))); im = Image.alpha_composite(im, c)
    return im
def icon(im, pic, x, y, size, rim="brass", state="ready", cool=None, glow=None, text=None, wide=4, cut=5):
    """An icon in its slot. state: ready, cool (with share left and seconds), locked, poor, empty."""
    q = Image.new("RGBA", (size, size), (10, 11, 15, 255))
    if pic is not None: q = pic.convert("RGBA").resize((size, size), Image.LANCZOS)
    a = np.asarray(q, "f4").copy()
    if state in ("locked", "poor", "cool"): g = a[..., :3].mean(-1, keepdims=True); s, l = dict(locked=(.05, .34), poor=(.80, .86), cool=(.70, 1.0))[state]; a[..., :3] = (g+(a[..., :3]-g)*s)*l*(1, 1, 1.06)
    if state == "cool" and cool: yy, xx = np.mgrid[0:size, 0:size]-size/2+.5; t = (np.arctan2(xx, -yy)/(2*math.pi)) % 1; left = t > 1-cool; soft = np.clip((t-(1-cool))*size*1.6+.5, 0, 1); a[..., :3] *= (1-.46*soft)[..., None]; e = np.exp(-((t-(1-cool))*size*1.1)**2)*(np.hypot(xx, yy) > 1); a[..., :3] += e[..., None]*np.array([255, 190, 90])*.55
    e = np.minimum.reduce([*np.mgrid[0:size, 0:size], *(size-1-np.mgrid[0:size, 0:size])]); a[..., :3] *= (1-.55*np.clip(1-e/4, 0, 1))[..., None]; top = np.clip(1-np.mgrid[0:size, 0:size][0]/(size*.5), 0, 1)*(e > 1); a[..., :3] += top[..., None]*(16 if pic is not None else 3)
    q = Image.fromarray(np.clip(a, 0, 255).astype("u1"), "RGBA"); q.putalpha(mask_shape(size, size, lambda d, k: cutbox(d, k, size, size, cut))); lay(im, q, (x, y)); lay(im, slot(size, rim, glow, wide, cut), (x-10, y-10))
    if text: write(im, (x+size/2, y+size/2), text, "strong", int(size*.42), (255, 246, 226), "mm", 3)
def key(im, x, y, s, size=20, lit=True):
    size = int(size*LARGER[0]+.5); w = max(size, int(font("strong", int(size*.72)).getlength(s))+9); r = keycap(w, size, lit); lay(im, r, (x-8, y-8)); write(im, (x+w/2, y+size/2), s, "strong", int(size*.70/LARGER[0]), (255, 226, 160) if lit else (150, 146, 138), "mm", 1)
@lru_cache(60)
def keycap(w, h, lit): r = Relief(w+16, h+16, seed=w); r.slab(r.box(8, 8, 8+w, 8+h, cut=3), "brass" if lit else "steel", 3, 2, base=0, dent=.2); r.slab(r.box(9.6, 9.6, 6.4+w, 6.4+h, cut=2.4), "dark", 1.4, 1.5, base=1.6, dent=.2); return r.picture(shadow=4, ember=.3)
# ---- bars --------------------------------------------------------------------------------------------------------------------
def bar(w, h, now, colour, trail=None, shield=0., per=None, whole=None, back=(12, 13, 17), gloss=1., thick=2):
    """A bar with a light upper half, marks for every hundred and a heavy one for every thousand, and a white trail that follows a hit."""
    y = np.linspace(0, 1, h)[:, None, None]; x = (np.arange(w)[None, :, None]+.5)/w; c = np.array(colour, "f4"); up = np.where(y < .46, 1.22-.5*y, .80+.18*(1-y)); g = c*up+np.exp(-((y-.16)/.10)**2)*34*gloss; g = g*(1-.35*np.clip((y-.80)*5, 0, 1)); b = np.array(back, "f4")*(1+.5*y); a = np.broadcast_to(b, (h, w, 3)).copy()
    if trail: a = np.where((x < trail) & (x >= now), np.array([255, 244, 226])*(1.0-.25*y), a)
    a = np.where(x < now, g, a)
    if shield: a = np.where((x >= now) & (x < now+shield), np.array([206, 220, 236])*(1.08-.35*y), a)
    e = np.exp(-((x-now)*w/1.6)**2)*70*(now < 1); a = a+e
    if per:
        n = int(whole//per)
        for i in range(1, n+1):
            q = int(i*per/whole*w); big = (i*per) % 1000 == 0
            if 0 < q < w-1: a[0:h if big else int(h*.55), q-(1 if big else 0):q+1] *= .10 if big else .34
    return Image.fromarray(np.dstack([np.clip(a, 0, 255), np.full((h, w), 255)]).astype("u1"), "RGBA")
def disc_pic(pic, d, grey=False):
    q = pic.convert("RGBA").resize((d, d), Image.LANCZOS)
    if grey: a = np.asarray(q, "f4").copy(); g = a[..., :3].mean(-1, keepdims=True); a[..., :3] = g*.55; q = Image.fromarray(a.astype("u1"))
    yy, xx = np.mgrid[0:d, 0:d]-d/2+.5; a = np.asarray(q, "f4").copy(); a[..., :3] *= (1-.45*np.clip(np.hypot(xx, yy)/(d/2)*3-2, 0, 1))[..., None]; q = Image.fromarray(a.astype("u1")); q.putalpha(mask_shape(d, d, lambda dr, k: dr.ellipse([0, 0, d*k-1, d*k-1], fill=255))); return q
@lru_cache(60)
def ring(d, mat="steel", wide=5, team=None):
    n = int(d+2*wide+24); c = n/2; r = Relief(n, n, seed=int(d)); r.slab(r.disc(c, c, d/2+wide, d/2-1), mat, 4, wide*.5, base=0, dent=.5)
    if team: r.glow(r.disc(c, c, d/2+2.4, d/2-.7), tuple(int(v*.9) for v in team), .9, 1.5); r.M[r.disc(c, c, d/2+wide, d/2-1) > .5] = 3*0+NAMES_("dark")
    r.A = r.disc(c, c, d/2+wide, d/2-1); return r.picture(shadow=6)
def portrait(im, pic, x, y, d, mat="steel", wide=4, team=None, grey=False): p = disc_pic(pic, int(d), grey); lay(im, p, (x-d/2, y-d/2)); r = ring(int(d), mat, wide, team); lay(im, r, (x-r.width/2, y-r.height/2))
@lru_cache(20)
def badge(r0, mat="brass"): n = int(r0*2+16); r = Relief(n, n, seed=7); c = n/2; r.slab(r.star(c, c, r0, 6, math.pi/6), mat, 4, 2.5, base=0, dent=.3); r.slab(r.star(c, c, r0-2.6, 6, math.pi/6), "dark", 1, 2, base=2, dent=.3); return r.picture(shadow=5)
def level(im, x, y, n, r=15, mat="brass", colour=(255, 236, 196)): b = badge(r, mat); lay(im, b, (x-b.width/2, y-b.height/2)); write(im, (x, y+.5), str(n), "strong", int(r*1.12), colour, "mm", 1)
def pie_ring(im, x, y, r1, r0, share, colour):
    n = int(r1*2+20); k = 4; m = Image.new("L", (n*k, n*k), 0); d = ImageDraw.Draw(m); c = n*k/2; d.pieslice([c-r1*k, c-r1*k, c+r1*k, c+r1*k], -90, -90+360*share, fill=255); d.ellipse([c-r0*k, c-r0*k, c+r0*k, c+r0*k], fill=0); m = m.resize((n, n), Image.LANCZOS); g = Image.new("RGBA", (n, n), (*colour, 0)); g.putalpha(m.filter(ImageFilter.GaussianBlur(4)).point(lambda v: int(v*.8))); lay(im, g, (x-n/2, y-n/2)); g = Image.new("RGBA", (n, n), (*[min(255, int(v*1.15)) for v in colour], 0)); g.putalpha(m); lay(im, g, (x-n/2, y-n/2))
# ---- a plate of forged metal with a trim, for every window -----------------------------------------------------------------------
@lru_cache(60)
def panel(w, h, mat="dark", cut=10, trim=True, lift=6, inlay=5., rivets=True, seed=3, pad=14, corner=0):
    r = Relief(w+2*pad, h+2*pad, seed=seed); a, b = pad, pad; m = r.box(a, b, a+w, b+h, cut=cut); r.slab(m, "steel", lift, 5, base=0, dent=.45); inner = r.box(a+5, b+5, a+w-5, b+h-5, cut=cut*.8); r.carve(inner, 2.5, 2, mat)
    if trim: r.slab(r.rim(m, inlay, inlay+1.8), "brass", 1.6, 1., dent=.1)
    if corner:      # a gusset in each corner: part of the frame, never wider than it
        for sx, x in ((1, a), (-1, a+w)):
            for sy, y in ((1, b), (-1, b+h)): q = np.minimum(r.poly([(x, y), (x+sx*corner, y), (x+sx*(corner-9), y+sy*9), (x+sx*9, y+sy*(corner-9)), (x, y+sy*corner)]), m); r.slab(q, "steel", 3, 3, base=lift, dent=.4); r.slab(r.rim(q, 2.4, 4.0), "brass", 1.2, .8, dent=0); r.rivet(x+sx*(cut*.5+6), y+sy*(cut*.5+6), 2.4)
    return r.picture(shadow=12)
def place(im, p, x, y, pad=14): lay(im, p, (x-pad, y-pad))
@lru_cache(20)
def button(w, h, kind="ember", pad=14):
    r = Relief(w+2*pad, h+2*pad, seed=w); m = r.box(pad, pad, pad+w, pad+h, cut=7); r.slab(m, "brass" if kind != "off" else "steel", 5, 4, base=0, dent=.5); q = r.box(pad+3.5, pad+3.5, pad+w-3.5, pad+h-3.5, cut=5); r.slab(q, {"ember": "ember", "off": "dark", "steel": "dark"}[kind], 2.4, 3, base=2., dent=.7)
    if kind == "ember": y = np.linspace(0, 1, r.H.shape[0], dtype="f4")[:, None]; r.G += (q*np.clip((y-.35)*1.5, 0, 1))[..., None]*np.array([.62, .20, .03], "f4")*.62
    return r.picture(shadow=10)
@lru_cache(8)
def outline(w, h, pad=14):
    r = Relief(w+2*pad, h+2*pad, seed=w); m = r.box(pad, pad, pad+w, pad+h, cut=7); q = np.clip(m-r.box(pad+2, pad+2, pad+w-2, pad+h-2, cut=6), 0, 1); r.slab(q, "brass", 2, 1, base=0, dent=0); r.A = q; return r.picture(shadow=2)
def coin(d):
    r = Relief(d+8, d+8, seed=2); c = (d+8)/2; r.slab(r.disc(c, c, d/2), "brass", 3, 2.2, base=0, dent=.2); r.carve(r.disc(c, c, d/2-2.6), 1.6, 1.2, "brass"); r.slab(np.clip(r.line([(c-d*.17, c-d*.17), (c+d*.17, c+d*.17)], d*.12)+r.line([(c+d*.17, c-d*.17), (c-d*.17, c+d*.17)], d*.12), 0, 1), "brass", 1.8, 1, dent=0); im = r.picture(shadow=3); a = np.asarray(im, "f4").copy(); a[..., :3] = np.clip(a[..., :3]*(1.5, 1.42, 1.1), 0, 255); return Image.fromarray(a.astype("u1"))
# ---- small signs, cut from the same metal --------------------------------------------------------------------------------------------
def sign(name, n=20, mat="brass"): return _sign(name, n, mat)
@lru_cache(200)
def _sign(name, n, mat):
    r = Relief(n+8, n+8, seed=5); P = lambda *q: [(4+x*n, 4+y*n) for x, y in q]; m = np.zeros_like(r.A); add = lambda q: np.maximum(m, q); w = n/20
    if name == "ad": m = np.maximum.reduce([r.poly(P((.95, .05), (.92, .30), (.42, .74), (.28, .60), (.70, .08))), r.line(P((.18, .52), (.50, .84)), 2.6*w), r.line(P((.34, .68), (.08, .94)), 3.2*w)])
    elif name == "ap": m = np.maximum(r.poly(P((.5, .02), (.62, .38), (.98, .5), (.62, .62), (.5, .98), (.38, .62), (.02, .5), (.38, .38))), 0)
    elif name == "armor": m = r.poly(P((.10, .12), (.5, .02), (.90, .12), (.86, .60), (.5, .98), (.14, .60)))
    elif name == "mr": m = np.clip(r.poly(P((.5, 0), (.95, .5), (.5, 1), (.05, .5)))-r.poly(P((.5, .30), (.68, .5), (.5, .70), (.32, .5))), 0, 1)
    elif name == "as": m = np.maximum(r.line(P((.12, .15), (.46, .5), (.12, .85)), 3.6*w), r.line(P((.50, .15), (.84, .5), (.50, .85)), 3.6*w))
    elif name == "haste": m = np.maximum(r.poly(P((.14, .04), (.86, .04), (.54, .5), (.86, .96), (.14, .96), (.46, .5))), 0)
    elif name == "crit": m = np.maximum.reduce([np.clip(r.disc(4+n/2, 4+n/2, n*.40)-r.disc(4+n/2, 4+n/2, n*.27), 0, 1), r.disc(4+n/2, 4+n/2, n*.10), *[r.line(P(a, b), 2.4*w) for a, b in (((.5, 0), (.5, .24)), ((.5, 1), (.5, .76)), ((0, .5), (.24, .5)), ((1, .5), (.76, .5)))]])
    elif name == "move": m = np.maximum(r.poly(P((.20, .04), (.56, .04), (.56, .50), (.92, .66), (.92, .84), (.20, .84))), r.line(P((.16, .94), (.94, .94)), 2.2*w))
    elif name == "health": m = np.maximum.reduce([r.disc(4+n*.29, 4+n*.32, n*.25), r.disc(4+n*.71, 4+n*.32, n*.25), r.poly(P((.07, .42), (.93, .42), (.5, .96)))])
    elif name == "life": m = np.maximum(r.disc(4+n*.5, 4+n*.64, n*.31), r.poly(P((.5, .02), (.78, .52), (.22, .52))))
    elif name == "swords": m = np.maximum.reduce([r.line(P((.08, .08), (.86, .86)), 3*w), r.line(P((.92, .08), (.14, .86)), 3*w), r.line(P((.62, .88), (.90, .60)), 2.6*w), r.line(P((.38, .88), (.10, .60)), 2.6*w)])
    elif name == "farm": m = np.maximum.reduce([r.poly(P((.20, .46), (.5, .10), (.80, .46), (.80, .62), (.20, .62))), r.poly(P((.26, .68), (.74, .68), (.64, .98), (.36, .98)))])
    elif name == "skull": m = np.clip(np.maximum(r.disc(4+n*.5, 4+n*.42, n*.38), r.poly(P((.28, .60), (.72, .60), (.68, .96), (.32, .96))))-r.disc(4+n*.35, 4+n*.46, n*.10)-r.disc(4+n*.65, 4+n*.46, n*.10), 0, 1)
    elif name == "gate": m = np.clip(r.poly(P((.10, .98), (.10, .30), (.24, .30), (.24, .12), (.40, .12), (.40, .24), (.60, .24), (.60, .12), (.76, .12), (.76, .30), (.90, .30), (.90, .98)))-r.poly(P((.36, .98), (.36, .62), (.5, .48), (.64, .62), (.64, .98))), 0, 1)
    elif name == "anvil": m = np.maximum.reduce([r.poly(P((.02, .22), (.28, .16), (.96, .16), (.96, .36), (.66, .52), (.36, .52), (.24, .36))), r.poly(P((.40, .50), (.62, .50), (.70, .74), (.32, .74))), r.poly(P((.18, .74), (.84, .74), (.90, .92), (.12, .92)))])
    elif name == "home": m = np.clip(r.poly(P((.5, .02), (.98, .50), (.84, .50), (.84, .96), (.16, .96), (.16, .50), (.02, .50)))-r.poly(P((.40, .96), (.40, .62), (.60, .62), (.60, .96))), 0, 1)
    elif name == "lock": m = np.clip(np.maximum(r.box(4+n*.14, 4+n*.44, 4+n*.86, 4+n*.98, cut=2*w), np.clip(r.disc(4+n*.5, 4+n*.42, n*.32)-r.disc(4+n*.5, 4+n*.42, n*.19), 0, 1))-r.disc(4+n*.5, 4+n*.68, n*.09), 0, 1)
    elif name == "find": m = np.maximum(np.clip(r.disc(4+n*.42, 4+n*.42, n*.36)-r.disc(4+n*.42, 4+n*.42, n*.24), 0, 1), r.line(P((.66, .66), (.94, .94)), 3.4*w))
    elif name == "undo": m = np.maximum(np.clip(r.disc(4+n*.54, 4+n*.56, n*.38)-r.disc(4+n*.54, 4+n*.56, n*.24), 0, 1)*(1-r.poly(P((0, 0), (.54, 0), (.54, .56), (0, .56)))), r.poly(P((.02, .30), (.54, .02), (.54, .50))))
    elif name == "cross": m = np.maximum(r.line(P((.12, .12), (.88, .88)), 3.4*w), r.line(P((.88, .12), (.12, .88)), 3.4*w))
    elif name == "arrow": m = r.poly(P((.10, .36), (.52, .36), (.52, .10), (.96, .5), (.52, .90), (.52, .64), (.10, .64)))
    elif name == "bot": m = np.clip(np.maximum.reduce([r.box(4+n*.14, 4+n*.26, 4+n*.86, 4+n*.90, cut=3*w), r.line(P((.5, .26), (.5, .06)), 2.4*w), r.disc(4+n*.5, 4+n*.07, n*.08)])-r.disc(4+n*.34, 4+n*.54, n*.09)-r.disc(4+n*.66, 4+n*.54, n*.09)-r.box(4+n*.32, 4+n*.70, 4+n*.68, 4+n*.76), 0, 1)
    elif name == "all": m = np.maximum.reduce([r.box(4+x*n, 4+y*n, 4+(x+.38)*n, 4+(y+.38)*n, cut=1) for x in (.06, .56) for y in (.06, .56)])
    r.slab(m, mat, 3, 1.6*w+.6, base=0, dent=.15); im = r.picture(shadow=3); a = np.asarray(im, "f4").copy(); a[..., :3] = np.clip(a[..., :3]*1.35+8, 0, 255); return Image.fromarray(a.astype("u1"))

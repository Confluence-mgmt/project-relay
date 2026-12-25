"""Tab: both teams face to face, the same place of the map in one row.   And the picture while he is dead."""
from pieces import *
from fight import tint
ROW, HALF = 92, 640
def draw(im, I, s, over=False):
    """s: teams of (name, hero, level, kda, last hits or None, items, spec, seconds dead or 0, ultimate ready or None). What an enemy must not tell is a dash (R115)."""
    W, H = 2*HALF+40, 118+3*ROW; X, Y = 960-W/2, s.get("y", 196); place(im, panel(W, H, "dark", cut=14, corner=44, lift=9, seed=61), X, Y); mid = 960
    for t, (word, kills, gates) in enumerate(s["heads"]):
        c = BLUE if t == 0 else RED; g = -1 if t == 0 else 1; x = mid+g*52; write(im, (x, Y+36), str(kills), "strong", 34, c, "rm" if t == 0 else "lm", 1); write(im, (mid+g*(HALF-10), Y+36), word, "show", 28, c, "lm" if t == 0 else "rm", 1)
        [lay(im, tint(sign("gate", 20, "steel"), t, n < gates), (mid+g*(130+28*n)-14, Y+21)) for n in range(2)]
        for w, x in (("K / D / A", 262), ("Last hits", 344), ("Items", 402)): write(im, (mid+g*(HALF-x), Y+76), w, "text", 12, QUIET, "mm" if w != "Items" else ("lm" if t == 0 else "rm"), 1)
    lay(im, sign("swords", 26), (mid-17, Y+19)); d = ImageDraw.Draw(im)
    for r_ in range(3):
        y = Y+92+ROW*r_; place(im, panel(W-24, ROW-8, "hollow", cut=7, lift=3, trim=False, seed=62+r_), X+12, y); write(im, (mid, y+ROW/2-4), ("Upper", "Jungle", "Lower")[r_], "text", 12, QUIET, "mm", 1)
        for t in (0, 1):
            n, h, lv, kda, hits, items, spec, dead, ult = s["teams"][t][r_]; g = -1 if t == 0 else 1; at = lambda q: mid+g*(HALF-q); cy = y+ROW/2-4; own = n == s["own"]
            if own: a = np.zeros((ROW-12, HALF-40, 4), "u1"); a[..., :3] = (222, 170, 84); a[..., 3] = np.linspace(70, 4, HALF-40)[None]; lay(im, Image.fromarray(a, "RGBA"), (X+16, y+2))
            portrait(im, I[h], at(46), cy, 60, "brass" if own else "steel", 4, BLUE if t == 0 else RED, bool(dead)); level(im, at(46)+g*24, cy+22, lv, 12); dead and write(im, (at(46), cy), str(dead), "strong", 26, (255, 246, 228), "mm", 3)
            if ult is not None: b = badge(8); q = (at(46)+g*26, cy-22); lay(im, b, (q[0]-b.width/2, q[1]-b.height/2)); o = Image.new("RGBA", (24, 24)); ImageDraw.Draw(o).ellipse([7, 7, 16, 16], fill=(110, 232, 130, 255) if ult else (40, 42, 48, 255)); lay(im, o.filter(ImageFilter.GaussianBlur(.7)), (q[0]-12, q[1]-12))
            a = "lm" if t == 0 else "rm"; write(im, (at(92), cy-12), n, "strong", 17, (255, 222, 150) if own else PARCH, a, 1); write(im, (at(92), cy+12), spec, "text", 13, QUIET, a, 1); write(im, (at(262), cy), kda, "strong", 17, PARCH, "mm", 1); write(im, (at(344), cy), "–" if hits is None else str(hits), "strong", 17, PARCH if hits is not None else QUIET, "mm", 1)
            for i in range(6): k = items[i] if i < len(items) else None; x = at(384+39*i) if t == 0 else at(384+39*i)-34; icon(im, I.get(k), int(x), int(cy-17), 34, "steel", wide=2, cut=4)
def dead(world, left):
    """The world without its colour, darker to the edges."""
    a = np.asarray(world.convert("RGB"), "f4"); g = a.mean(-1, keepdims=True); h, w = g.shape[:2]; yy, xx = np.mgrid[0:h, 0:w]; v = np.clip(1.15-np.hypot((xx/w-.5)*1.5, (yy/h-.5)*1.3), .25, 1)[..., None]; return Image.fromarray(np.clip((g*.92+a*.08)*(.92, .97, 1.08)*.72*v, 0, 255).astype("u1"))
def returns(im, left, by, whole=26):
    x, y = 960, 700; place(im, panel(420, 74, "dark", cut=10, lift=7, seed=71), x-210, y-37); write(im, (x, y-13), f"Respawning in {left} s", "show", 28, (255, 236, 200), "mm", 2); write(im, (x, y+12), by, "text", 13, QUIET, "mm", 1); lay(im, bar(396, 4, 1-left/whole, (222, 170, 84), gloss=0), (x-198, y+27))

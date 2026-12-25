"""The screens before and after a match. Places are those of LobbyPlaces.cs, so that the builder moves nothing.   python3 lobby.py <folder with the pieces> <out folder>
The folder holds key.png (our three at the fire) and full/ (each hero whole, on nothing), besides what mock.py needs."""
import sys
from pathlib import Path
from pieces import *
from relief import field
W, H = 1920, 1080; SIDE = (BLUE, RED)
def back(key, dim=.34, blur=9): a = np.asarray(key.convert("RGB").resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(blur)), "f4"); yy = np.linspace(1.15, .75, H)[:, None, None]; g = a.mean(-1, keepdims=True); return Image.fromarray(np.clip((g+(a-g)*.55)*dim*yy*(.92, .98, 1.1)+(5, 7, 11), 0, 255).astype("u1")).convert("RGBA")
def loud(im, r, text, size=26, off=False): x, y, w, h = r; lay(im, button(w, h, "off" if off else "ember"), (x-14, y-14)); write(im, (x+w/2, y+h/2-1), text, "show", size, (255, 246, 226) if not off else (130, 128, 122), "mm", 2)
def quiet(im, r, text, size=22, on=False, off=False, face="show"): x, y, w, h = r; lay(im, button(w, h, "steel" if not off else "off"), (x-14, y-14)); on and im.alpha_composite(Image.new("RGBA", (w-8, h-8), (222, 170, 84, 46)), (x+4, y+4)); write(im, (x+w/2, y+h/2-1), text, face, size, (120, 118, 114) if off else (255, 226, 160) if on else PARCH, "mm", 1)
def title(im, x, y, s, size=40, anchor="lm"): write(im, (x, y), s, "show", size, (255, 238, 206), anchor, 2, gradient=(226, 172, 98))
def text(im, x, y, s, size=17, ink=QUIET, anchor="lm", face="text"): return write(im, (x, y), s, face, size, ink, anchor, 1)
def clock(im, x, y, w, share, h=6): lay(im, bar(w, h, share, (222, 170, 84) if share > .15 else (232, 74, 56), gloss=0), (x, y))
def trouble(im, r, what, todo): x, y, w, h = r; place(im, panel(w, h, "dark", cut=8, lift=5, seed=40), x, y); ImageDraw.Draw(im).rectangle([x+12, y+14, x+15, y+h-14], fill=(236, 92, 70)); text(im, x+30, y+h*.34, what, 17, PARCH, face="strong"); text(im, x+30, y+h*.66, todo, 15)
def statue(im, I, h, x, y, w, tall, dim=False, cut=0, shade=(70, 58, 50)):
    """A hero in a niche: a dark ground, light from above, the hero cut off at the frame."""
    yy, xx = np.mgrid[0:tall, 0:w]; d = np.hypot((xx/w-.5)*1.5, (yy/tall-.30)); g = np.array(shade)*np.clip(1.2-d*1.55, .14, 1)[..., None]; q = Image.fromarray(np.dstack([g, np.full((tall, w), 255)]).astype("u1"), "RGBA"); f = I["full_"+h]; k = w*1.22/f.width; f = f.resize((int(f.width*k), int(f.height*k)), Image.LANCZOS); lay(q, f, ((w-f.width)/2, tall*.05-cut*k))
    a = np.asarray(q, "f4").copy(); a[..., :3] *= np.clip(1.25-.75*np.clip((yy/tall-.62)/.38, 0, 1), 0, 1)[..., None]; a[..., :3] = a[..., :3].mean(-1, keepdims=True)*.42 if dim else a[..., :3]; q = Image.fromarray(np.clip(a, 0, 255).astype("u1"), "RGBA"); q.putalpha(mask_shape(w, tall, lambda dr, z: cutbox(dr, z, w, tall, 6))); lay(im, q, (x, y))
def dusk(key, seed=5):
    """The sky behind our three: dusk, far hills, and the glow of a forge under smoke. Only where the scene has nothing."""
    key = key.convert("RGBA").resize((W, H), Image.LANCZOS); y, x = np.mgrid[0:H, 0:W].astype("f4"); y /= H; x /= W; cloud = field(H, W, seed, 300); fine = field(H, W, seed+1, 90); t = np.clip(y/.62+cloud*.05, 0, 1)[..., None]
    c = np.array([.050, .075, .130])*(1-t)+np.array([.30, .165, .150])*t**2.2+np.array([.09, .12, .19])*(t*(1-t)*2.0); glow = np.exp(-(((x-.66)/.30)**2+((y-.60)/.26)**2))[..., None]; c = c+glow*np.array([.95, .36, .09])*(.62+.10*cloud+.05*fine)[..., None]; c += np.clip(cloud*.6+fine*.25-.35, 0, 1)[..., None]*np.array([.10, .085, .11])*(1-t*.4)
    for j, (h, a, tone) in enumerate(((.50, .085, (.105, .085, .115)), (.57, .055, (.060, .055, .080)))): line = h-np.interp(x[0], np.linspace(0, 1, 60), np.cumsum(np.random.default_rng(seed+j).normal(size=60))*a*.10+a*.5*np.sin(np.linspace(0, 9+j*4, 60))); m = np.clip((y-line[None])*H/2, 0, 1)[..., None]; c = c*(1-m)+(np.array(tone)+glow*np.array([.30, .10, .03])*.7)*m
    import cv2; from finish import kuwahara; c = kuwahara(np.clip(c, 0, 1).astype("f4"), 5); r = np.random.default_rng(3); s = np.zeros((H, W), "f4"); [cv2.circle(s, (int(r.uniform(.30, 1)*W), int(r.uniform(.1, .95)*H)), int(r.choice([1, 1, 2, 3])), float(r.uniform(.4, 1)), -1, cv2.LINE_AA) for _ in range(110)]; spark = (s+cv2.GaussianBlur(s, (0, 0), 6)*2.2)[..., None]*np.array([1., .46, .12])
    k = np.asarray(key, "f4")/255; out = c*(1-k[..., 3:])+k[..., :3]*k[..., 3:]; out = out*(1-.30*np.clip(np.hypot((x-.62)*1.2, (y-.5)*1.1)-.45, 0, 1))[..., None]*1.10+spark*.8; return Image.fromarray((np.clip(out, 0, 1)*255).astype("u1"))
def column(key, head):
    im = key.convert("RGB").resize((W, H), Image.LANCZOS); a = np.asarray(im, "f4"); x = np.arange(W)[None, :, None]; s = np.clip(1.0-(x-430)/520, 0, 1); s = s*s*(3-2*s); a = a*(1-.93*s)+np.array([12, 14, 20])*.93*s; im = Image.fromarray(np.clip(a, 0, 255).astype("u1")).convert("RGBA"); lay(im, sign("anvil", 46), (96, 84)); head and title(im, 100, 266, head); return im
def online(im): ImageDraw.Draw(im).ellipse([100, 1009, 112, 1021], fill=(92, 196, 78)); text(im, 124, 1015, "Connected", 15)
def start(key, I):
    im = column(key, None); write(im, (96, 206), "Relay", "show", 128, (255, 240, 210), "lm", 3, gradient=(222, 160, 84)); text(im, 102, 304, "Three against three. Break their core.", 19, (206, 200, 184))
    loud(im, (100, 372, 560, 76), "Play with friends", 32); [quiet(im, (100, 464+92*i, 560, 76), t, 27) for i, t in enumerate(("Practice against bots", "Settings", "Quit"))]; online(im); return im
def friends(key, I):
    im = column(key, "Play with friends"); text(im, 100, 334, "You get a code. Your friends type it in and are with you."); quiet(im, (100, 372, 560, 76), "Create a room", 27); text(im, 100, 518, "Or type the code of a friend", 24, PARCH, face="show")
    for i in range(6): x = 100+95*i; box(im, x, 560, 85, 100); c = "K7"[i:i+1]; c and write(im, (x+42, 609), c, "show", 46, PARCH, "mm", 2); i == 2 and ImageDraw.Draw(im).rectangle([x+16, 646, x+69, 649], fill=(222, 170, 84))
    loud(im, (100, 680, 370, 64), "Join", 28, off=True); quiet(im, (486, 680, 174, 64), "Paste", 24); online(im); return im
def box(im, x, y, w, h): place(im, panel(w, h, "hollow", cut=7, lift=5, seed=int(w)), x, y)
SEATS = [("Michael", "Solo", "lead", 0), ("Suki", "Jungle", "", 0), (None, "Carry", "", 0), ("Bot", "Solo", "", 1), ("Bot", "Jungle", "", 1), (None, "Carry", "", 1)]
def room(key, I):
    im = back(key); title(im, 160, 54, "Your room"); quiet(im, (1500, 28, 260, 52), "Settings", 20); place(im, panel(1600, 200, "dark", cut=14, corner=44, lift=9, seed=44), 160, 104); text(im, 196, 152, "Room code", 26, (240, 206, 140), face="show"); text(im, 196, 190, "Read it out loud to your"); text(im, 196, 214, "friends, or send it to them.")
    for i, (c, w) in enumerate(zip("K7MXRA", ("Kilo", "Seven", "Mike", "X-ray", "Romeo", "Alfa"))): x = 560+134*i; box(im, x, 122, 118, 126); write(im, (x+59, 184), c, "show", 84, (255, 238, 206), "mm", 3, gradient=(230, 178, 104)); text(im, x+59, 270, w, 15, QUIET, "mm")
    quiet(im, (1420, 134, 300, 60), "Copy code", 24, on=True); quiet(im, (1420, 212, 300, 60), "Hide code", 24)
    for t, (n, w) in enumerate((("Blue", "left side of the map"), ("Red", "right side of the map"))): x = 160+820*t; e = write(im, (x, 376), n, "show", 32, SIDE[t], "lm", 1); text(im, e+14, 380, w, 16)
    for i, (n, role, mark, t) in enumerate(SEATS):
        x, y = 160+i//3*820, 408+i % 3*116; w = 780; place(im, panel(w, 104, "hollow" if n is None else "dark", cut=8, lift=5, trim=n is not None, seed=45+(n is None)), x, y); c = SIDE[t]; ex = x+2 if t == 0 else x+w-8; g = Image.new("RGBA", (6, 80), (*c, 255)); lay(im, g, (ex, y+12))
        d = ImageDraw.Draw(im); cx = x+62; portrait(im, seal(n, c), cx, y+52, 62, "brass" if mark else "steel", 4, None); text(im, x+116, y+38, n or "Free", 26, (255, 222, 150) if mark else PARCH if n else (150, 148, 140), face="show"); text(im, x+116, y+70, role+("  ·  you, the leader" if mark else ""), 15)
        if mark: continue
        two = [("Add bot", "Sit here")] if n is None else [("Take out", "Sit here")] if n == "Bot" else [("Take out", "Ask to swap")]; [quiet(im, (x+w-316+150*j, y+28, 138, 48), b, 15, face="strong") for j, b in enumerate(two[0])]
    quiet(im, (160, 950, 210, 64), "Leave", 24); quiet(im, (386, 950, 230, 64), "Fill with bots", 24); text(im, 660, 982, "Bots", 17); [quiet(im, (716+128*i, 958, 120, 48), t, 15, on=i == 1, face="strong") for i, t in enumerate(("Beginner", "Regular", "Strong"))]
    text(im, 1300, 838, "Two seats are free. Bots can take them.", 16, QUIET, "lm"); loud(im, (1260, 938, 500, 84), "Start the match", 34); return im
@lru_cache(20)
def seal(n, c):
    """Who has no face yet: the first letter, struck into a coin of his team. A bot is a helmet, a free seat stays dark."""
    r = Relief(96, 96, seed=3); r.slab(r.disc(48, 48, 48), "hollow" if n is None else "blue" if c == BLUE else "red", 3, 6, dent=.6); im = r.picture(shadow=0)
    if n == "Bot": g = sign("bot", 50, "steel"); lay(im, g, (48-g.width/2, 46-g.height/2))
    elif n: write(im, (48, 47), n[0], "show", 60, (255, 240, 210), "mm", 2)
    return im
def ready(key, I):
    im = room(key, I); im.alpha_composite(Image.new("RGBA", im.size, (4, 5, 8, 176))); x, y, w, h = 560, 300, 800, 440; place(im, panel(w, h, "dark", cut=16, corner=54, lift=9, seed=47), x, y); title(im, 960, y+66, "Ready to play?", 46, "mm"); text(im, 960, y+116, "Everybody has to say yes.  4 of 6", 17, QUIET, "mm")
    for i, (n, on) in enumerate((("Michael", 0), ("Suki", 1), ("Ole", 0), ("Bot", 1), ("Bot", 1), ("Bot", 1))): c = SIDE[i//3]; portrait(im, seal(n, c), x+105+118*i, y+186, 58, "brass" if on else "steel", 4, c if on else None, not on); on and lay(im, tick2(), (x+121+118*i, y+196)); text(im, x+105+118*i, y+236, n, 15, PARCH if on else QUIET, "mm")
    clock(im, x+60, y+270, w-120, .62, 8); loud(im, (x+60, y+330, 420, 72), "Ready", 34); quiet(im, (x+500, y+330, 240, 72), "Not now", 26); return im
def tick2(): import shop; return shop.tick()
HERO = [("jinwoo", "jin", "Jinwoo", "Fights up close", "Blocks your hit and answers it", "Jungle"), ("braum", "braum", "Braum", "Protects his team", "Stands in front and takes the hits", "Solo"), ("kite", "kite", "Kite", "Shoots from far away", "Strong at a distance, weak up close", "Carry")]
SHADE = dict(jinwoo=(104, 58, 44), braum=(54, 74, 108), kite=(72, 88, 54))
def pick(key, I):
    im = back(key); title(im, 960, 56, "Pick your hero", 46, "mm"); write(im, (960, 112), "24", "strong", 34, (255, 206, 120), "mm", 1); clock(im, 660, 144, 600, 24/35)
    for i, (h, f, n, a, b, role) in enumerate(HERO):
        x, y, w, tall = 374+404*i, 176, 380, 548; on, gone = i == 0, i == 2; place(im, panel(w, tall, "dark", cut=12, corner=38 if on else 0, lift=8, seed=48+i), x, y); statue(im, I, h, x+12, y+12, w-24, 356, gone, shade=SHADE[h])
        if on: g = mask_shape(w+40, tall+40, lambda d, k: d.rectangle([20*k, 20*k, (w+20)*k, (tall+20)*k], outline=255, width=4*k)); q = Image.new("RGBA", g.size, (255, 178, 70, 0)); q.putalpha(ImageChops.lighter(g.point(lambda v: int(v*.8)), g.filter(ImageFilter.GaussianBlur(7)).point(lambda v: min(255, int(v*1.5))))); lay(im, q, (x-20, y-20))
        ink = (150, 148, 142) if gone else PARCH; write(im, (x+26, y+404), n, "show", 38, (150, 148, 142) if gone else (255, 236, 200), "lm", 2); text(im, x+26, y+440, a, 19, ink, face="strong"); text(im, x+26, y+468, b, 16); text(im, x+26, y+514, "Suki plays Kite" if gone else f"Best in: {role}", 15, PARCH if gone else (240, 196, 110), face="strong")
    text(im, 40, 196, "Your team, Blue", 24, BLUE, face="show"); text(im, 1880, 196, "The other team", 24, RED, "rm", "show")
    for t, rows in enumerate(((("Michael", "jin", "looks at Jinwoo", 1), ("Ole", None, "is picking", 0), ("Suki", "kite", "plays Kite", 0)), (("Bot", None, "picks last", 0), ("Bot", None, "picks last", 0), ("Ann", None, "is done", 0)))):
        for i, (n, f, s, own) in enumerate(rows): x, y = (40 if t == 0 else 1580), 224+132*i; place(im, panel(300, 112, "dark", cut=8, lift=5, seed=52+own), x, y); lay(im, Image.new("RGBA", (6, 84), (*SIDE[t], 255)), (x+2 if t == 0 else x+292, y+14)); px = x+62 if t == 0 else x+238; portrait(im, I[f] if f else seal(None if n != "Bot" else n, SIDE[t]), px, y+56, 72, "brass" if own else "steel", 4); a = "lm" if t == 0 else "rm"; tx = x+112 if t == 0 else x+188; text(im, tx, y+42, n, 22, (255, 222, 150) if own else PARCH, a, "show"); text(im, tx, y+70, s, 14, QUIET, a)
    loud(im, (770, 760, 380, 72), "Lock in Jinwoo", 30); text(im, 960, 862, "You can still change your mind until you lock in.", 16, QUIET, "mm"); quiet(im, (40, 976, 200, 64), "Leave", 24); return im
def loading(key, I):
    im = back(key); title(im, 960, 84, "The match begins when everybody is there", 42, "mm"); text(im, 60, 256, "Blue", 32, BLUE, face="show"); text(im, 1860, 256, "Red", 32, RED, "rm", "show"); write(im, (960, 500), "VS", "show", 44, (240, 196, 120), "mm", 2)
    for i, (n, h, role) in enumerate((("Michael", 0, "Solo"), ("Suki", 2, "Jungle"), ("Ole", 1, "Carry"), ("Bot", 1, "Solo"), ("Ann", 0, "Jungle"), ("Bot", 2, "Carry"))):
        x, y, w, tall = 40+i//3*966+i % 3*292, 290, 280, 430; k = HERO[h]; place(im, panel(w, tall, "dark", cut=10, lift=7, seed=55), x, y); statue(im, I, k[0], x+10, y+10, w-20, 300, shade=SHADE[k[0]]); lay(im, Image.new("RGBA", (w-40, 5), (*SIDE[i//3], 255)), (x+20, y+312)); text(im, x+w/2, y+342, n, 25, (255, 222, 150) if i == 0 else PARCH, "mm", "show"); text(im, x+w/2, y+372, k[2], 17, PARCH, "mm", "strong"); text(im, x+w/2, y+398, role, 14, QUIET, "mm")
    text(im, 960, 776, "Looking for your seat in the match", 18, PARCH, "mm"); clock(im, 660, 806, 600, .7); text(im, 960, 838, "If somebody is missing in 42 seconds, all of you go back to the room.", 15, QUIET, "mm"); return im
def menu(im):
    im = im.convert("RGBA"); im.alpha_composite(Image.new("RGBA", im.size, (4, 5, 8, 150))); x, y, w, h = 680, 270, 560, 500; place(im, panel(w, h, "dark", cut=16, corner=54, lift=9, seed=57), x, y); title(im, 960, y+58, "Menu", 44, "mm"); loud(im, (x+60, y+110, 440, 72), "Back to the match", 29); quiet(im, (x+60, y+198, 440, 72), "Settings", 27); quiet(im, (x+60, y+286, 440, 72), "Leave match", 27)
    [text(im, 960, y+396+24*i, t, 15, QUIET, "mm") for i, t in enumerate(("The match goes on while this is open.", "If you leave, a bot plays for you.", "You can come back until the match is over."))]; return im
def result(key, I, teams):
    import table; im = back(key, .42); write(im, (960, 108), "Victory", "show", 128, (255, 240, 206), "mm", 3, gradient=(236, 158, 66)); text(im, 960, 196, "17:42   ·   the core of Red is broken", 18, (206, 200, 184), "mm"); table.draw(im, I, dict(teams, y=250), True); text(im, 960, 700, "Play again with the same friends?", 26, PARCH, "mm", "show")
    for i, (n, on) in enumerate((("Michael", 0), ("Ole", 1), ("Suki", 1), ("Bot", 1), ("Bot", 1), ("Bot", 1))): x = 624+134*i; portrait(im, seal(n, SIDE[i//3]), x, 760, 48, "brass" if on else "steel", 3, SIDE[i//3] if on else None, not on); on and lay(im, tick2(), (x+12, 768)); text(im, x, 804, n, 14, PARCH if on else QUIET, "mm")
    clock(im, 560, 834, 800, .8); loud(im, (620, 870, 380, 76), "Play again", 32); quiet(im, (1020, 870, 280, 76), "Leave", 27); return im
if __name__ == "__main__":
    import mock; HERE, OUT = Path(sys.argv[1]), Path(sys.argv[2]); I = mock.I; key = dusk(Image.open(HERE/"key.png")); I |= {f.stem: Image.open(f).convert("RGBA") for f in (HERE/"full").glob("*.png")}; film = Image.open(HERE/"film.png")
    for n, im in (("5-start", start(key, I)), ("6-room", room(key, I)), ("7-friends", friends(key, I)), ("8-ready", ready(key, I)), ("9-heroes", pick(key, I)), ("10-loading", loading(key, I)), ("11-menu", menu(mock.frame(film))), ("12-result", result(key, I, mock.END))): im.convert("RGB").save(OUT/f"{n}-1920.png")

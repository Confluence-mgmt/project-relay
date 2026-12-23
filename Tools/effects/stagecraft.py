"""Plays the timing table over drawn frames: sprite sheets, fist trails, flames, sparks, pause and shake. This is the reference for what Unity must
show. All of it is quads, one ribbon and curves, so nothing here needs more than Unity's own particle system and trail."""
import json, tomllib
from pathlib import Path
import cv2
import numpy as np
import sheets

HERE = Path(__file__).resolve().parent
S55, C55 = np.sin(np.radians(55)), np.cos(np.radians(55))
RIGHT, UP, EYE = np.array([1., 0, 0]), np.array([0, S55, C55]), np.array([0, -C55, S55])


def v(*a): return np.array(a, float)
def key(points, t): p = np.array(points, float); return float(np.interp(t, p[:, 0], p[:, 1]))


class Sheets:
    def __init__(self, folder):
        self.note = json.loads((Path(folder)/"sheets.json").read_text()); self.cells = {}
        for n, q in self.note.items():
            a = cv2.imread(str(Path(folder)/f"{n}.png"), cv2.IMREAD_UNCHANGED)[..., [2, 1, 0, 3]].astype("f4")/255; w, h = q["cell"]
            self.cells[n] = [np.pad(a[i//q["columns"]*h:(i//q["columns"]+1)*h, i % q["columns"]*w:(i % q["columns"]+1)*w], ((1, 1), (1, 1), (0, 0))) for i in range(q["frames"])]
    def at(self, name, u, loop=False):
        F = self.cells[name]; x = u*len(F) if loop else np.clip(u, 0, .9999)*len(F); i = int(np.floor(x)); w = x-i
        return F[i % len(F)] if not loop else F[i % len(F)]*(1-w)+F[(i+1) % len(F)]*w


class Canvas:
    """A picture in floats, and the straight camera over it."""
    def __init__(self, image, scale, centre=(0., 0.)): self.a = image; self.h, self.w = image.shape[:2]; self.k = scale; self.c = centre
    def px(self, p): return v(self.w/2+(p @ RIGHT)*self.k-self.c[0], self.h/2-(p @ UP)*self.k-self.c[1])
    def quad(self, tex, mid, ex, ey, strength=1., origin="middle"):
        """A flat picture in the world: mid is its place, ex and ey its full width and height as arrows."""
        h, w = tex.shape[:2]; X, Y = self.px(mid+ex)-self.px(mid), self.px(mid+ey)-self.px(mid); o = self.px(mid)
        if origin == "left": o = o+X/2
        if origin == "bottom": o = o+Y/2
        M = np.column_stack([X/w, -Y/h, o-X/2+Y/2]).astype("f4"); c = np.array([o+a*X/2+b*Y/2 for a in (-1, 1) for b in (-1, 1)])
        x0, y0 = np.maximum(np.floor(c.min(0)), 0).astype(int); x1, y1 = np.minimum(np.ceil(c.max(0)), (self.w, self.h)).astype(int)
        if x1-x0 < 2 or y1-y0 < 2 or strength <= .004: return
        M[:, 2] -= (x0, y0); size = max(np.linalg.norm(X)/w, np.linalg.norm(Y)/h)
        if size < .6: f = max(size, .1); tex = cv2.resize(tex, (max(2, int(w*f)), max(2, int(h*f))), interpolation=cv2.INTER_AREA); M[:, 0] *= w/tex.shape[1]; M[:, 1] *= h/tex.shape[0]
        p = cv2.warpAffine(tex, M, (int(x1-x0), int(y1-y0)), flags=cv2.INTER_LINEAR)*strength; r = self.a[y0:y1, x0:x1]; r *= 1-p[..., 3:]; r += p[..., :3]
    def ribbon(self, tex, pts, wide, bright):
        """A trail: the points of the fist, oldest first."""
        P = np.array([self.px(p) for p in pts]); d = np.gradient(P, axis=0); n = np.column_stack([-d[:, 1], d[:, 0]]); L = np.linalg.norm(n, axis=1); n = n/np.maximum(L, 1e-3)[:, None]*self.k; h, w = tex.shape[:2]; A = np.zeros((self.h, self.w, 4), "f4"); m = len(P)
        for i in range(m-1):
            q = np.array([P[i]+n[i]*wide[i], P[i+1]+n[i+1]*wide[i+1], P[i+1]-n[i+1]*wide[i+1], P[i]-n[i]*wide[i]], "f4"); u0, u1 = i/(m-1)*(w-3)+1, (i+1)/(m-1)*(w-3)+1; b = q.min(0).astype(int)-1; e = q.max(0).astype(int)+2; b = np.maximum(b, 0); e = np.minimum(e, (self.w, self.h))
            if (e-b).min() < 2: continue
            T = cv2.getPerspectiveTransform(np.array([[u0, 1], [u1, 1], [u1, h-2], [u0, h-2]], "f4"), q-b.astype("f4")) if abs((q[2]-q[0])[0]*(q[3]-q[1])[1]-(q[2]-q[0])[1]*(q[3]-q[1])[0]) > 2 else None
            if T is None: continue
            s = cv2.warpPerspective(tex, T, tuple(int(x) for x in e-b)); mk = np.zeros((e[1]-b[1], e[0]-b[0]), "u1"); cv2.fillConvexPoly(mk, np.round((q-b)*16).astype("i4"), 255, cv2.LINE_AA, 4); s *= (mk[..., None]/255.)*bright[i]; r = A[b[1]:e[1], b[0]:e[0]]; np.maximum(r, s, out=r)
        self.a *= 1-A[..., 3:]; self.a += A[..., :3]


class Show:
    """events: list of dict(name, t0, root(t), face, hits: [(tick after t0, place, heavy)])  fist(side, t) gives the world place of a fist as drawn."""
    def __init__(self, sheets, fist, root, bone, table="jinwoo.toml"): self.s, self.fist, self.root, self.bone = Sheets(sheets), fist, root, bone; self.t = tomllib.loads((HERE/table).read_text()); self.rows = []; self.flames = []; self.dazes = []
    def play(self, name, t0, face, place=None, turn=0., metres=None, until=None):
        """place: a fixed spot instead of the hero, for hits. metres: how far away the foe is when the blow lands."""
        for i, r in enumerate(self.t.get(name, [])):
            if metres and metres < r.get("beyond", 0) or r.get("beyond") and not metres: continue
            if r.get("hold") and until: r = dict(r, life=until-t0-r["at"])
            if r.get("bridge") and metres: r = dict(r, size=[max(r["size"][0], (metres-.3-r["place"][1])/.62), r["size"][1]])
            self.rows.append((t0+r["at"], r, face+turn, place, i+int(t0*7)))
    def burn(self, name, t0, hits): self.flames.append((name, t0, hits))
    def lamps(self, t, count=2):
        L = []
        for t0, r, face, place, _ in self.rows:
            if "light" in r and 0 <= t-t0 < 5: *c, e = r["light"]; q = (t-t0)/5; L.append([*((place if place is not None else self.root(t0)+FW(face)*r["place"][1]+v(0, 0, r["place"][2]))+v(0, 0, .25)-FW(face)*.35), *c, e*(1-q)**2])
        L = sorted(L, key=lambda x: -x[6])[:count]; return L+[[0, 0, -5, 1, 1, 1, 0]]*(count-len(L))
    def layer(self, cv, t, which):
        for t0, r, face, place, seed in self.rows:
            q = (t-t0)/(r.get("life", 0) or 99)
            if not 0 <= t-t0 or r.get("layer", "over") != which: continue
            fw = FW(face); rt = np.cross(fw, v(0, 0, 1))
            x, y, z = r.get("place", (0, .6, 1.1) if "sparks" in r and place is None else (0, 0, 0))
            if "sparks" in r: self.sparks(cv, r["sparks"], t-t0, fw, place if place is not None else self.root(t0)+fw*y+v(0, 0, z), seed); continue
            if q >= 1: continue
            mid = (place if place is not None else self.root(t if r.get("follow") else t0))+rt*x+fw*y+v(0, 0, z); g0, g1 = r.get("grow", (1, 1)); f0, f1 = r.get("fade", (1, 1))
            size = np.array(r["size"], float)*(key(r["growth"], t-t0+r["at"]-1) if "growth" in r else g0+(g1-g0)*q); st = key(r["strength"], t-t0+r["at"]-1) if "strength" in r else f0+(f1-f0)*q
            tex = self.s.at(r["sheet"], (t-t0)/30*r["fps"]/self.s.note[r["sheet"]]["frames"] if "fps" in r else q, "fps" in r); fl = -1 if r.get("flip") else 1; a = np.radians(r.get("spin", 0)*fl); p = r["plane"]
            if r.get("span"): size[0] = max(.05, np.linalg.norm(self.root(t)-self.root(t0-r["at"])))          # from where he left to where he is, never ahead of him
            if p in ("ground", "flat"): u = fw*np.cos(a)-rt*np.sin(a); w = -rt*np.cos(a)-fw*np.sin(a)
            elif p == "aim": u = unit(fw+v(0, 0, r.get("rise", 0))); w = unit(np.cross(EYE, u))
            elif p == "cam": d = v(fw @ RIGHT, fw @ UP); d /= np.linalg.norm(d); u = RIGHT*d[0]+UP*d[1]; w = np.cross(EYE, u)
            else: u, w = RIGHT, UP
            if p == "up": u = u*fl
            else: w = w*fl
            cv.quad(tex, mid, u*size[0], w*size[1], st, r.get("origin", "middle"))
    def sparks(self, cv, s, t, fw, place, seed):
        rng = np.random.default_rng(seed*31+5); rt = np.cross(fw, v(0, 0, 1))
        for _ in range(s["count"]):
            a, b = np.radians(rng.normal()*s["spread"]*.6), np.radians(rng.uniform(-10, 60)); sp = rng.uniform(*s["speed"]); life = rng.uniform(*s["life"]); q = t/life
            if q >= 1 or t < .8: continue          # the white star first, then what flies off it
            d = (fw*np.cos(a)+rt*np.sin(a))*np.cos(b)+v(0, 0, np.sin(b)); x = t/30; k = 3.2; p = place+d*sp*(1-np.exp(-k*x))/k-v(0, 0, 4.9*1.6*x*x); vel = d*sp*np.exp(-k*x)-v(0, 0, 9.8*1.6*x)
            if p[2] < .02: continue
            vs = vel-EYE*(vel @ EYE); u = unit(vs); cv.quad(self.s.at(s.get("sheet", "streak"), 0), p, u*s["size"][0]*(.35+.65*(1-q))*min(1, np.linalg.norm(vs)/6+.25), np.cross(EYE, u)*s["size"][1]*(1-q*.7)*1.6)
    def bolt(self, cv, t, t0, t1, a, b):
        """What he blocks in the film. Somebody else's shot, not one of his effects."""
        if t0 <= t <= t1: u = unit(b-a); u2 = unit(u-EYE*(u @ EYE)); cv.quad(self.s.at("bolt", (t/30*2) % 1, True), a+(b-a)*(t-t0)/(t1-t0)-u2*.5, u2*1.5, np.cross(EYE, u2)*.62)
    def ghosts(self, cv, t, raw, times):
        """Phantom Step's afterimages: he himself a moment ago, light and shade and all, in crimson (Unity: BakeMesh, his own textures through one colour ramp)."""
        G = self.t["ghosts"]
        for t0 in [f[1] for f in self.flames if f[0] == "e"]:
            for g in G["at"]:
                q = (t-t0-g)/G["life"]
                if not 0 < q < 1: continue
                k = int(np.argmin(np.abs(np.array(times)-t0-g))); m = cv2.imread(str(raw/f"m_{k:04d}.png"), 0).astype("f4")/255; T = cv2.imread(str(raw/f"t_{k:04d}.png"), cv2.IMREAD_UNCHANGED).astype("f4")/255; x0, y0 = json.loads((raw/f"t_{k:04d}.json").read_text())[:2]
                h, w = m.shape; light = np.clip((T[..., :3].mean(-1)-.10)/.55, 0, 1); inner = cv2.erode(m, np.ones((3, 3), "u1")); rim = np.clip(m-cv2.GaussianBlur(inner, (0, 0), .014*cv.k), 0, 1)*1.4; heat = np.clip(.10+.72*light**1.2+.35*rim, 0, .95)
                c = np.stack([np.interp(heat, RSTOPS, RRAMP[:, i]) for i in range(3)], -1); a = np.clip(m*G["fill"]*(1-q)**1.5+rim*G["edge"]*(1-q)**.8*m, 0, 1)[..., None].astype("f4"); R = cv.a[y0:y0+h, x0:x0+w]; R *= 1-a; R += a*c.astype("f4")
    def daze(self, cv, t):
        """The stun sign: small stars that circle over the head."""
        D = self.t["daze"]
        for t0, t1 in self.dazes:
            if not t0 <= t < t1: continue
            grow = min(1, (t-t0)/2, (t1-t)/2); mid = self.bone("Head", t)+v(0, 0, D["above"]); star = []
            cv.quad(self.s.at("halo", .25), mid, RIGHT*D["radius"]*3.1, v(0, 1, 0)*D["radius"]*3.1, .35*grow)
            for i in range(3): a = np.radians(t*D["turn"]+i*120); star.append((mid+v(np.cos(a), np.sin(a), 0)*D["radius"], np.sin(a)))
            for p, far in sorted(star, key=lambda x: -x[1]): s = D["size"]*grow*(1-.18*far); r = np.radians(t*7); cv.quad(self.s.at("star", 0), p, (RIGHT*np.cos(r)+UP*np.sin(r))*s, (UP*np.cos(r)-RIGHT*np.sin(r))*s, 1.)
    def fists(self, cv, t, which):
        """Ribbons that start at the knuckles and lie on the way the fist really came, and flames on a loaded fist."""
        T, W = self.t["trail"], self.t["flames"]; tex = self.s.at("trail", 0); front = lambda p: (p-self.root(t)) @ (EYE*v(1, 1, 0)) >= -.25
        def ribbon(at, end, wide):
            late = max(0., (t-end)/T["after"]); a, b = min(t, end)-T["life"]*(1-late), min(t, end)
            if late >= 1 or b-a < .2: return
            ts = np.linspace(a, b, 18); P = [at(x) for x in ts]; w = np.linspace(0, 1, 18); far = np.linalg.norm(np.diff(P, axis=0), axis=1).sum()
            if far > .12 and front(P[-1]) == (which == "over"): cv.ribbon(tex, P, wide*.5*w**1.15*np.clip((1.12-w)*4, .55, 1), np.clip(w*1.6, 0, 1)*min(1, far*1.4)*(1-late**2))
        for name, t0, hits in self.flames:
            for h, side in hits:
                if h-T["life"] < t < h+T["after"]: ribbon(lambda x, s=side: self.fist(s, x), h, T["width"]*(T["heavy"] if name == "q" and h-t0 > 40 else 1))
            for move, bone, on, off, wide in T["foot"]:
                if move == name and t0+on < t < t0+off+T["after"]: ribbon(lambda x, b=bone: self.bone(b, x), t0+off, wide)
            if name in W["both"] and any(f[0] == name and t0 < f[1] <= t for f in self.flames): continue          # only the last parry counts
            st = key(W[name], t-t0) if name in W and t0 <= t <= t0+W[name][-1][0] else 0
            for side in ("rl" if name in W["both"] else hits[-1][1] if hits else "") if st > .02 else "":
                p = self.fist(side, t); vel = (p-self.fist(side, t-.5))*60; way = unit(v(0, 0, -1.)+vel*.06); u = unit(way-EYE*(way @ EYE)); L, H = W["size"][0]*(.5+.5*st), W["size"][1]*(.5+.5*st)
                if front(p) == (which == "over"): cv.quad(self.s.at("flame", (t/30*18/8+(.4 if side == "l" else 0)) % 1, True), p-u*L*.34, u*L, np.cross(EYE, u)*H, min(.8, st))
    def aura(self, cv, t, solid, x0, y0, over):
        """One skin of light round his own outline. solid: his outline, 0 to 1. over = the rim light on himself, else the skin behind him."""
        A = self.t["aura"]; st = max([key(A[n], t-t0) for n, t0, _ in self.flames if n in A and t0 <= t <= t0+A[n][-1][0]], default=0.)
        if st < .02: return
        pad = 0 if over else int(.45*cv.k); M = np.pad(solid[..., 0], pad); h, w = M.shape; ys = np.nonzero(M.max(1) > .5)[0]
        if not len(ys): return
        if over: e = np.clip(M-cv2.GaussianBlur(M, (0, 0), .035*cv.k), 0, 1)*2*A["rim"]*min(1, st)*np.clip(1.25-(np.arange(h)-ys[0])/(ys[-1]-ys[0]), 0, 1)[:, None]; heat, a = e, None
        yy, xx = np.mgrid[0:h, 0:w].astype("f4"); X, Y = max(0, x0-pad), max(0, y0-pad); cx, cy = X-(x0-pad), Y-(y0-pad); R = cv.a[Y:min(cv.h, y0-pad+h), X:min(cv.w, x0-pad+w)]; cut = (slice(cy, cy+R.shape[0]), slice(cx, cx+R.shape[1]))
        if over: R += e[cut][..., None]*np.array([1., .36, .08], "f4"); return
        up = np.maximum(M, np.roll(M, -int(.05*cv.k*st), 0)); D = cv2.distanceTransform((up < .5).astype("u1"), cv2.DIST_L2, 5)/cv.k; m = 1/cv.k; n = sheets.N1(xx*m*.55, yy*m*.38+t/30*.55)*.65+sheets.N2(xx*m*.6, yy*m*.45+t/30*.8)*.35
        high = np.clip(1.15-(np.arange(h)-ys[0])/(ys[-1]-ys[0]), .28, 1.)[:, None]; E = A["reach"]*st*high*(.30+.95*n**1.3); heat = np.clip(1-D/E, 0, 1)**1.3*.66; f = sheets.fire(heat, .55).astype("f4")*min(.85, .35+.45*st); g = cv2.GaussianBlur(M, (0, 0), .11*cv.k)[..., None]*A["glow"]*min(1.2, st)*high[..., None]
        R *= 1-g[cut]*.55; R += g[cut]*np.array([1., .24, .05], "f4"); R *= 1-f[cut][..., 3:]; R += f[cut][..., :3]


    def ground(self, cv, t, high):
        """Where he really is while he is in the air: a round shadow on his true place, smaller and softer the higher he flies (Unity: blob shadow, never moved)."""
        if high < .05: return
        y, x = np.mgrid[-1:1:64j, -1:1:64j]; a = np.clip(1.15-np.hypot(x, y), 0, 1)**.8*.85; tex = np.dstack([a*0, a*0, a*0, a]).astype("f4"); s = 1.25/(1+.10*high); cv.quad(tex, self.root(t)+v(0, 0, .01), RIGHT*s, v(0, 1, 0)*s, .80/(1+.12*high))
    def beast(self, cv, pic, way, tip, t, high, strength, fade):
        """The dragon: its own picture, light round it, and tongues of fire that stream off its back. high: thickness, 0 to 1."""
        a = pic*strength*fade; soft = cv2.resize(a, None, fx=.25, fy=.25, interpolation=cv2.INTER_AREA); glow = cv2.resize(cv2.GaussianBlur(soft, (0, 0), cv.k*.055), (cv.w, cv.h))+cv2.resize(cv2.GaussianBlur(soft, (0, 0), cv.k*.018), (cv.w, cv.h))*.5; cv.a *= 1-np.clip(glow[..., 3:]*.30, 0, .6); cv.a += glow[..., :3]*np.array([.80, .42, .25], "f4")*.75
        body = min(tip-1.4*high, 6.4*high)
        for i, d in enumerate(np.arange(.2, max(.2, body), .30)):
            s = np.array(tip-1.4*high-d); p = way.at(s); A, L, U = way.frame(s); 
            if p[2] < .15: continue
            sd = -1 if i % 2 else 1; u = unit(A*1.0-L*sd*.55-v(0, 0, .30)); u = unit(u-EYE*(u @ EYE)); q = d/6.4; long = 1.15*high*(1-q*.5); cv.quad(self.s.at("flame", (t/30*2.2+i*.29) % 1, True), p+L*sd*.10*high-u*long*.24, u*long, np.cross(EYE, u)*.46*high*(1-q*.4)*sd, .75*strength*fade*max(0., 1-q*1.25))
        cv.a *= 1-a[..., 3:]; cv.a += a[..., :3]
    def shot(self, cv, t, r, t0, start, face, stop, strength=1.):
        """The fire dragon, nothing but flame. Drawn before the heroes, and once more, faintly, over them. Its middle is where the simulation has the shot."""
        age = t-t0; fw = FW(face); rt = np.cross(fw, v(0, 0, 1)); far = min(age*r["speed"]/30, stop); gone = max(0., age-stop/r["speed"]*30)
        if age < 0 or gone > r["fade"]: return
        fade = (1-gone/r["fade"])*strength; g = min(1, .28+age*.18); o = start+fw*(far-.6*g)+v(0, 0, r["height"]+.55*(1-g)); W = np.array([fw, -rt, v(0, 0, 1)]); L = min(r["length"], far); clock = t/30*2.4
        def spine(s): a = s/r["length"]*r["waves"]*2*np.pi-age*r["turn"]; k = min(1, s/1.2); return np.array([-s, r["side"]*k*np.sin(a), r["up"]*k*np.cos(a*.8)])
        def way(d): return unit((spine(d-.1)-spine(d+.1)) @ W)
        def tongue(p, u, long, wide, i, st=1.): u = unit(u-EYE*(u @ EYE)); cv.quad(self.s.at("flame", (clock+i*.29) % 1, True), p-u*long*.38, u*long, np.cross(EYE, u)*wide*(-1 if i % 2 else 1), fade*st)
        for i, d in enumerate(np.arange(L, .5, -.27)): u = way(d); q = d/r["length"]; s2 = np.cross(v(0, 0, 1), u)*(-1 if i % 2 else 1); tongue(spine(d) @ W+o+s2*.16*g, u-s2*.50-v(0, 0, .25), 1.5*(1-q*.55)*g, .60*(1-q*.4)*g, i)
        if L > .8: w = np.linspace(0, 1, 26); cv.ribbon(self.s.at("trail", 0), [spine(d) @ W+o for d in np.linspace(L, .35, 26)], .34*g*w**.7, np.clip(w*2.5, 0, 1)*fade)
        a = .16*np.sin(age*r["turn"]); u = fw*np.cos(a)+rt*np.sin(a); cv.quad(self.s.at("drake", (t/30*14/8) % 1, True), o, u*r["head"][0]*g, np.cross(v(0, 0, 1), u)*r["head"][1]*g, fade)


RSTOPS = np.array([0., .16, .36, .56, .76, 1.]); RRAMP = np.array([[.10, .00, .02], [.42, .01, .035], [.86, .07, .03], [1.0, .34, .05], [1.0, .74, .22], [1.0, .97, .84]])       # the ramp of sheets.py
def FW(face): a = np.radians(face); return v(-np.sin(a), np.cos(a), 0)
def unit(a): n = np.linalg.norm(a); return a/n if n > 1e-9 else a*0
def bloom(a, k): """URP Bloom, small: only what is brighter than the ground.""" ; g = cv2.resize(np.clip(a-.86, 0, 1), None, fx=.25, fy=.25, interpolation=cv2.INTER_AREA); g = cv2.GaussianBlur(g, (0, 0), k/112*3)+cv2.GaussianBlur(g, (0, 0), k/112*9)*.8; return a+cv2.resize(g, (a.shape[1], a.shape[0]))*.8
def grade(a):
    a = np.clip(a, 0, 1.4); return np.clip(np.where(a > .85, .85+.15*np.tanh((a-.85)/.15*.8)/np.tanh(2.2), a), 0, 1)

"""Plays the timing table over drawn frames: sprite sheets, fist trails, flames, sparks, pause and shake. This is the reference for what Unity must
show. All of it is quads, one ribbon and curves, so nothing here needs more than Unity's own particle system and trail."""
import json, tomllib
from pathlib import Path
import cv2
import numpy as np
import dragon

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
    def __init__(self, sheets, fist, root, bone, table="jinwoo.toml"): self.s, self.fist, self.root, self.bone = Sheets(sheets), fist, root, bone; self.t = tomllib.loads((HERE/table).read_text()); self.rows = []; self.flames = []; self.trails = []
    def play(self, name, t0, face, place=None, turn=0.):
        """place: a fixed spot instead of the hero, for hits."""
        for i, r in enumerate(self.t.get(name, [])): self.rows.append((t0+r["at"], r, face+turn, place, i+int(t0*7)))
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
            vs = vel-EYE*(vel @ EYE); u = unit(vs); cv.quad(self.s.at("streak", 0), p, u*s["size"][0]*(.35+.65*(1-q))*min(1, np.linalg.norm(vs)/6+.25), np.cross(EYE, u)*s["size"][1]*(1-q*.7)*1.6)
    def bolt(self, cv, t, t0, t1, a, b):
        """What he blocks in the film. Somebody else's shot, not one of his effects."""
        if t0 <= t <= t1: u = unit(b-a); u2 = unit(u-EYE*(u @ EYE)); cv.quad(self.s.at("bolt", (t/30*2) % 1, True), a+(b-a)*(t-t0)/(t1-t0)-u2*.5, u2*1.5, np.cross(EYE, u2)*.62)
    def ghosts(self, cv, t, raw, times):
        """Phantom Step's images: his own outline a moment ago, in crimson, left standing on the way (Unity: BakeMesh, one unlit material)."""
        G = self.t["ghosts"]
        for t0 in [f[1] for f in self.flames if f[0] == "e"]:
            for g in G["at"]:
                q = (t-t0-g)/G["life"]
                if not 0 < q < 1: continue
                k = int(np.argmin(np.abs(np.array(times)-t0-g))); m = cv2.imread(str(raw/f"m_{k:04d}.png"), 0); x0, y0 = json.loads((raw/f"t_{k:04d}.json").read_text())[:2]
                m = m.astype("f4")/255; h, w = m.shape; edge = np.clip(m-cv2.GaussianBlur(m, (0, 0), 5)*.86, 0, 1); a = (m*.45+edge*1.1)*G["strength"]*(1-q)**1.2; R = cv.a[y0:y0+h, x0:x0+w]; R *= 1-a[..., None]; R += a[..., None]*(np.array(G["colour"], "f4")+edge[..., None]*np.array([.05, .35, .10], "f4"))
    def fists(self, cv, t, which):
        """The burning fist: a flame on the fist that is about to hit, and a ribbon behind it while it flies. The other hand stays dark, so one shape leads."""
        T, W = self.t["trail"], self.t["flames"]
        for name, t0, hits in self.flames:
            if name not in W: continue
            st = key(W[name], t-t0) if t0 <= t <= t0+W[name][-1][0] else 0
            for side in "rl" if st > .02 else "":
                own = [h for h, s in hits if s == side]; gap = min((max((h-t)/4.5, (t-h)/5) for h in own), default=9); on = np.clip(1.6-gap*1.1, 1 if name in W["both"] else W["rest"], 1)*st
                p = self.fist(side, t); vel = (p-self.fist(side, t-.25))*120; sp = np.linalg.norm(vel); behind = (p-self.root(t)) @ (EYE*v(1, 1, 0)) < -.25; flying = any(-2.4 < t-h < 1.2 for h in own)
                near = min(own, key=lambda h: abs(t-h)) if own else 0; hook = flying and [side, round(near-t0)] not in W["ribbon"]          # a hook has its slash instead
                if hook or on < .03 or behind == (which == "over"): continue
                fast = np.clip((sp-T["speed"][0])/(T["speed"][1]-T["speed"][0]), 0, 1) if flying else 0.
                if flying:
                    ts = np.linspace(t-T["life"], t, 16); pts = [self.fist(side, x) for x in ts]; w = np.linspace(0, 1, 16); far = np.linalg.norm(pts[0]-pts[-1])
                    if far > .25: cv.ribbon(self.s.at("streak", 0), pts, T["width"]*w**.7*(.6+.4*min(st, 1.6)), w**.6*min(1, st)*min(1, far))
                way = unit(vel)*fast-v(0, 0, 1.-.9*fast); u = unit(way-EYE*(way @ EYE)); L = W["size"][0]*(.55+.45*on)*(.72+.7*fast); H = W["size"][1]*(.6+.4*on)
                cv.quad(self.s.at("flame", (t/30*18/8+(.4 if side == "l" else 0)) % 1, True), p-u*L*.40, u*L, np.cross(EYE, u)*H, min(1, .1+.9*on)*(.6 if which == "over" and fast < .3 else 1))
    def aura(self, cv, t):
        """Fighting spirit: tongues of fire that stand on his shoulders, back, head and forearms. Drawn before him, so they edge his outline and hide nothing."""
        A = self.t["aura"]
        for name, t0, _ in self.flames:
            if name not in A or not t0 <= t <= t0+A[name][-1][0]: continue
            st = key(A[name], t-t0)
            for i, (bone, w, h) in enumerate(A["on"]):
                ph = (t/30*A["fps"]/8+i*.37) % 1; p = self.bone(bone, t)+v(0, 0, .02); sway = np.sin(t*.35+i*2.1)*.16; u = unit(-UP+RIGHT*sway); k = st*(.86+.14*np.sin(t*.9+i*1.7)); cv.quad(self.s.at("flame", ph, True), p-u*h*k*.36, u*h*k, np.cross(EYE, u)*w*(.5+.5*k)*(-1 if i % 2 else 1), min(1, st*1.3))


    def shot(self, cv, t, r, t0, start, face, stop):
        """The fire dragon: mesh, coloured by heat, with flames of the flame sheet round it. Its middle is where the simulation has the shot."""
        age = t-t0; fw = FW(face); rt = np.cross(fw, v(0, 0, 1)); far = min(age*r["speed"]/30, stop); gone = max(0., age-stop/r["speed"]*30)
        if age < 0 or gone > r["fade"]: return
        fade = 1-gone/r["fade"]; g = min(1, .28+age*.18); o = start+fw*(far-1.0*g)+v(0, 0, r["height"]+.55*(1-g)); W = np.array([fw, -rt, v(0, 0, 1)]); B = [(P @ W+o, F, H, q) for P, F, H, q in dragon.pieces(age, far)]; hot = self.s.at("flame", (t/30*2.4) % 1, True)
        spots = [(P[:len(P)].mean(0), q) for P, F, H, q in B]
        for i in range(len(spots)-1, 0, -1):          # tongues that stream back from the body, wide as what it hits
            p, q = spots[i]; back = unit(spots[i-1][0]-p); sd = -1 if i % 2 else 1; side = np.cross(v(0, 0, 1), back)*sd; u = unit(back*1.0-side*.55-v(0, 0, .15)); L = 1.55*(1-q*.6)*fade*g; u = u-EYE*(u @ EYE); cv.quad(self.s.at("flame", (t/30*2.4+i*.29) % 1, True), p-u*L*.38+side*.16, u*L, np.cross(EYE, unit(u))*L*.44, .95*fade)
        p0 = o-fw*.1*g; [cv.quad(self.s.at("flame", (t/30*2.4+j*.21) % 1, True), p0-unit(fw-rt*a)*.95*.5*g+rt*a*.35*g, unit(fw-rt*a)*2.0*fade*g, np.cross(EYE, unit(fw-rt*a))*.95*g, .95*fade) for j, a in enumerate((-.75, .75, -.35, .35))]
        ss = 2; tri = []
        for P, F, H, q in B:
            for f, h in zip(F, H):
                c = P[list(f)]; n = np.cross(c[1]-c[0], c[2]-c[0]); l = np.linalg.norm(n)
                if l < 1e-9: continue
                n = n/l; n = n if n @ EYE > 0 else -n; light = .5+.5*(n @ unit(v(-.5, -.35, .8))); flick = .10*np.sin(t*1.7+c[0, 0]*7+c[0, 1]*5); tri.append((c.mean(0) @ EYE, c, np.clip(h*.62+light**2*.50-.05+flick-q*.08, .10, 1.)))
        if not tri or fade < .12: return
        tri.sort(key=lambda x: x[0]); allp = np.concatenate([np.array([cv.px(p) for p in c]) for _, c, _ in tri]); lo = np.maximum(np.floor(allp.min(0))-3, 0).astype(int); hi = np.minimum(np.ceil(allp.max(0))+3, (cv.w, cv.h)).astype(int)
        if (hi-lo).min() < 4: return
        A = np.zeros(((hi[1]-lo[1])*ss, (hi[0]-lo[0])*ss, 4), "f4")
        for _, c, h in tri:
            col = [float(np.interp(h, RSTOPS, RRAMP[:, i])) for i in range(3)]; q = np.array([cv.px(p) for p in c]); m = q.mean(0); q = m+(q-m)*1.03; cv2.fillConvexPoly(A, np.round((q-lo)*ss*16).astype("i4"), (*col, 1.), cv2.LINE_AA, 4)
        A = cv2.resize(A, None, fx=1/ss, fy=1/ss, interpolation=cv2.INTER_AREA)*fade; R = cv.a[lo[1]:lo[1]+A.shape[0], lo[0]:lo[0]+A.shape[1]]; R *= 1-A[..., 3:]; R += A[..., :3]


RSTOPS = np.array([0., .16, .36, .56, .76, 1.]); RRAMP = np.array([[.10, .00, .02], [.42, .01, .035], [.86, .07, .03], [1.0, .34, .05], [1.0, .74, .22], [1.0, .97, .84]])       # the ramp of sheets.py
def FW(face): a = np.radians(face); return v(-np.sin(a), np.cos(a), 0)
def unit(a): n = np.linalg.norm(a); return a/n if n > 1e-9 else a*0
def bloom(a, k): """URP Bloom, small: only what is brighter than the ground.""" ; g = cv2.resize(np.clip(a-.86, 0, 1), None, fx=.25, fy=.25, interpolation=cv2.INTER_AREA); g = cv2.GaussianBlur(g, (0, 0), k/112*3)+cv2.GaussianBlur(g, (0, 0), k/112*9)*.8; return a+cv2.resize(g, (a.shape[1], a.shape[0]))*.8
def grade(a):
    a = np.clip(a, 0, 1.4); return np.clip(np.where(a > .85, .85+.15*np.tanh((a-.85)/.15*.8)/np.tanh(2.2), a), 0, 1)

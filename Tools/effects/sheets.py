#!/usr/bin/env python3
"""Draws Jinwoo's effect pictures as sprite sheets, from numbers alone. Nothing is taken from another game or pack.
  python3 Tools/effects/sheets.py OUT [name ...]      writes OUT/<name>.png and OUT/sheets.json (columns, rows, frames)
Every sheet is premultiplied: colour is already multiplied by alpha, so one blend mode (One, OneMinusSrcAlpha) gives both a hot core that
adds light and a dark crimson edge that stays readable on pale stone. +x in a picture is the way the punch goes, or up for flames."""
import json, sys
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates

# heat 0..1 to colour: edge, crimson, red, orange, gold, white. Few steps, so it looks painted and not like a photo of fire
RAMP = np.array([[.10, .00, .02], [.42, .01, .035], [.86, .07, .03], [1.0, .34, .05], [1.0, .74, .22], [1.0, .97, .84]])
STOPS = np.array([0., .16, .36, .56, .76, 1.])
STONE = np.array([[.16, .15, .14], [.34, .32, .28], [.58, .55, .48], [.80, .77, .68]])


def ss(a, b, x): x = np.clip((x-a)/(b-a), 0, 1); return x*x*(3-2*x)
def out(t, p=3): return 1-(1-np.clip(t, 0, 1))**p
class Noise:
    """Repeating soft noise, 0..1, looked up anywhere."""
    def __init__(self, seed, size=256, blur=9, octaves=3):
        rng = np.random.default_rng(seed); a = sum(gaussian_filter(rng.random((size, size)), blur/2**o, mode="wrap")*2**o*.6**o*blur/9 for o in range(octaves)); lo, hi = np.percentile(a, (1, 99)); self.a, self.n = np.clip((a-lo)/(hi-lo), 0, 1), size
    def __call__(self, x, y): x, y = np.broadcast_arrays(x, y); return map_coordinates(self.a, [np.asarray(y)*self.n % self.n, np.asarray(x)*self.n % self.n], order=1, mode="grid-wrap")
N1, N2, N3 = Noise(1), Noise(2, blur=5), Noise(3, blur=16, octaves=2)

def grid(w, h=None, aspect=1.):
    h = h or w; x = (np.arange(w)+.5)/w*2-1; y = 1-(np.arange(h)+.5)/h*2; X, Y = np.meshgrid(x*aspect, y); return X, Y, np.hypot(X, Y), np.arctan2(Y, X)
def fire(heat, edge=.05, ramp=RAMP, stops=STOPS, eat=0.):
    """A heat field to a picture. The edge is crisp, the inside steps through the painted colours. eat gnaws holes from the cool parts inward but
    leaves the rest hot, so the last scraps glow like embers. Without that they turn dark red and look like blood."""
    left = np.clip(heat-eat, 0, 1); h = np.clip(np.minimum(heat, left*3.2+.10), 0, 1); a = ss(0, edge, left); c = np.stack([np.interp(h, stops, ramp[:, i]) for i in range(3)], -1); return np.dstack([c*a[..., None], a])

def burst(t, big=False, seed=5, n=256):
    """A hit. White star, then it opens into a crown of tongues thrown forward, then loose splinters."""
    X, Y, R, A = grid(n); rng = np.random.default_rng(seed); g = .35+.65*out(t*1.35, 4); h = np.zeros_like(R); k = 19 if big else 13
    for i in range(k):
        a = (i/(k-1)-.5)*2; ang = np.sign(a)*abs(a)**1.15*np.pi*.93 + rng.normal()*.10; ahead = .5+.5*np.cos(ang); L = (.42+.52*ahead**1.3)*rng.uniform(.62, 1.0)*(.38+.62*g); wd = (.085+.05*rng.random())*(1-.72*t)*(1.15 if big else 1)
        u = X*np.cos(ang)+Y*np.sin(ang); w = np.abs(-X*np.sin(ang)+Y*np.cos(ang) + .05*u*u*np.sin(i*2.1)); s0 = L*ss(.12, 1., t)*.88; q = np.clip((u-s0)/(L-s0+1e-4), 0, 1)
        shape = wd*np.minimum(1, (q*6))**.6*(1-q)**.8; h = np.maximum(h, np.where((u > s0) & (u < L), np.clip(1.25-w/np.maximum(shape, 1e-4), 0, 1.25)*(1.06-.75*t), 0))
    point = np.abs((A*(7 if big else 5)/np.pi+.3*np.sin(A*3+seed)) % 1-.5)*2; core = np.clip(1.9-1.4*R/(.30*(.62+.75*point**2.2)*(1-ss(.05, .6, t))+1e-3), 0, 1.5)*(t < .55); front = .5+.5*np.cos(A); r0 = (.18+.46*g)*(.72+.42*front); bow = R-r0-(N1(A/np.pi*.5, .2+seed*.1)-.5)*.05       # a shell of force thrown ahead, not a full circle
    ring = np.clip(1-np.abs(bow)/(.075*front**1.5*(1-t)**1.3+.002), 0, 1)*(1.-.85*t)*ss(.45, .85, front)*(t > .05)
    h = np.maximum.reduce([h, core, ring]); return fire(h, .07, eat=N2(X*.35+seed, Y*.35)*ss(.25, 1., t)*.8)

def thrust(t, n=(384, 192), seed=1, cross=False):
    """The force of a straight punch: a spear of air and fire that leaves the knuckles, splits round its own middle and tears off at the back."""
    w, hh = n; x = (np.arange(w)+.5)/w; y = 1-(np.arange(hh)+.5)/hh*2; X, Y = np.meshgrid(x, y); head = .28+.62*out(t*1.5, 3); tail = 1.02*ss(.10, 1., t)*head; q = np.clip((X-tail)/(head-tail+1e-3), 0, 1)
    flow = N1(X*.55-t*.9+seed*.3, Y*.33+seed*.17)-.5; wide = (.74 if cross else .60)*q**.62*np.sqrt(np.clip(1-q**7, 0, 1))*(1-.35*t); d = np.abs(Y+flow*.30*(1-q))/np.maximum(wide, 1e-3)
    h = np.where((X > tail) & (X < head), np.clip(1.18-d**1.4, 0, 1.2), 0)*(.42+.75*q**1.4); lines = N2(X*.35-t*.6, Y*1.9+seed*.4); h -= ss(.45, .85, lines)*(1-q)*.75; bow = np.clip(1-np.abs(X-head+.03+.42*np.abs(Y)**1.6)/(.055*(1-t)*(1-np.abs(Y)*.95).clip(0)+.003), 0, 1)*(np.abs(Y) < .95); h = np.maximum(h, bow*(1.10-.7*t)*(1-.45*np.abs(Y)))
    return fire(h, .06, eat=ss(.4, 1, t)*N1(X*.5, Y*.3)*.8)

def slash(t, n=320, seed=2):
    """A hook seen from above: a crescent that sweeps counter-clockwise from behind him (bottom right) to the front (+x ... up) and thins out."""
    X, Y, R, A = grid(n); a0, a1 = np.radians(-128), np.radians(16); lead = a0+(a1-a0)*out(t*1.9, 2.4); back = a0+(a1-a0)*ss(.10, 1.05, t); q = np.clip((A-back)/(lead-back+1e-3), 0, 1); on = (A > back) & (A < lead)
    flow = N1(A*.45-t*.5+seed, R*.8)-.5; mid = .74+.05*np.sin(q*3); wide = .21*q**.75*(1-q**9)*(1-.45*t); side = (R-mid)/np.maximum(wide, 1e-3); d = np.where(side > 0, side*1.7, -side*(1+.8*flow)); h = np.where(on, np.clip(1.15-d, 0, 1.15), 0)*(.45+.75*q)
    h -= ss(.5, .85, N2(A*.18+.2*seed-t*.2, R*2.7))*(1-q)*.8*(side < .3); return fire(h, .06, eat=ss(.45, 1, t)*N1(X*.4, Y*.4)*.9)

def ring(t, n=320):
    """A shock wave along the ground."""
    X, Y, R, A = grid(n); r = .16+.76*out(t, 3); stroke = N1(A/np.pi*.5, .8); w = .15*(1-t)**1.2*(.25+1.1*stroke); d = R-r; h = np.where(d < 0, np.clip(1+d/(w*1.5+1e-3), 0, 1), np.clip(1-d/(w*.30+.004), 0, 1))*(1.05-.45*t)
    return fire(h, .10, eat=ss(.15, 1, t)*(1-stroke)*.9+ss(.6, 1, t)*.5)

def fan(t, n=384, reach=1., half=40):
    """The cross reaches further than the fist: an 80 degree fan of force along the ground, exactly as wide and long as what it hits. +x is ahead."""
    x = (np.arange(n)+.5)/n; y = (np.arange(n)+.5)/n*2-1; X, Y = np.meshgrid(x, -y*.70); R, A = np.hypot(X, Y), np.degrees(np.arctan2(Y, X)); inside = ss(half+.6, half-1.5, np.abs(A))
    front = .22+.75*out(t*1.5, 3); rays = N1(A/120+.3, .2)*.6+N1(A/75+.1, R*.25-t*.3)*.5; d = front-R; tail = (.07+.60*ss(.45, .95, rays)**1.4)*(1-.45*t); h = np.where(d > 0, np.clip(1-d/tail, 0, 1)**1.2, 0)*(.62+.45*rays)
    rim = np.clip(1-np.abs(d-.012)/(.026*(1-t)+.004), 0, 1)*(1.-.4*t); side = np.clip(1-np.abs(np.abs(A)-half+1.4)*R/.9, 0, 1)*(R < front)*(R > .3)*.62*(1-t)
    h = np.maximum.reduce([h, rim, side])*inside*ss(.16, .34, R); return fire(h, .10, eat=ss(.25, 1, t)*N1(X*.7, Y*.7)*1.0)

def dust(t, seed=3, n=192):
    """A kicked-up puff: a few round lumps lit from the upper left, with holes that eat it from inside."""
    X, Y, R, A = grid(n); rng = np.random.default_rng(seed); z = np.full_like(R, -1.); g = out(t, 3)
    for i in range(9):
        a = rng.uniform(0, 6.28); d = (.10+.42*rng.random())*(.35+.8*g); c = d*np.cos(a), d*np.sin(a)*.72+.10*g; r = rng.uniform(.17, .30)*(.55+.65*g)*(1-.25*t); q = 1-((X-c[0])**2+(Y-c[1])**2)/(r*(1+.35*(N1(X*.4+i*.13, Y*.4)-.5)))**2; z = np.maximum(z, q*r*3)
    gy, gx = np.gradient(gaussian_filter(np.maximum(z, 0), 1.6)*n/9); light = np.clip(.52+(-gx*.55+gy*.75)*.42, 0, 1); a = ss(0, .16, z-ss(.35, 1, t)*(.25+N1(X*.5, Y*.5))*1.15); a *= .72*(1-ss(.55, 1, t)*.6)
    c = np.stack([np.interp(light, [0, .35, .65, 1], STONE[:, i]) for i in range(3)], -1); return np.dstack([c*a[..., None], a])

def aura(t, n=(256, 320), seed=0):
    """Fighting spirit: tongues of fire that rise round him. Hollow in the middle, because he stands there. Loops."""
    w, hh = n; x = (np.arange(w)+.5)/w*2-1; y = 1-(np.arange(hh)+.5)/hh; X, Y = np.meshgrid(x, y); warp = (N3(X*.35+.5, Y*.55-t)-.5)*.75*(Y**.8); x2 = X+warp; body = .60*np.sqrt(np.clip(1-((Y-.26)/.74)**2, 0, 1))**.8*(Y > -.1)*(1-.45*Y)
    tongues = N1(x2*.55+seed, Y*.42-t)*.9+N2(x2*.6, Y*.5-t*2 % 1)*.35; edge = 1-np.abs(x2)/np.maximum(body, 1e-3); shell = np.clip(edge*2.4, 0, 1)*(1-.62*ss(.28, .62, edge)*(1-ss(.5, .9, Y))); h = shell*(tongues*1.25-.18-.65*Y**1.5)*ss(0, .10, Y)
    h *= 1.05; return fire(np.where(edge > 0, h, 0), .10)

def flame(t, n=(256, 128)):
    """The burning fist. The round end (+x) sits on the knuckles, the tail streams away behind. Loops."""
    w, hh = n; x = (np.arange(w)+.5)/w; y = 1-(np.arange(hh)+.5)/hh*2; X, Y = np.meshgrid(x, y); q = X; warp = (N3(X*.5+t, Y*.2)-.5)*1.1*(1-q)**1.1; body = .62*q**.75*np.sqrt(np.clip(1-((q-.72)/.28).clip(0)**2, 0, 1)); d = np.abs(Y+warp)/np.maximum(body, 1e-3)
    return fire(np.clip(1.15-d, 0, 1.15)*(.35+.75*q**1.3)-ss(.45, .8, N1(X*.6+t, Y*.45))*(1-q)*.9, .08)

def crack(t, n=320, seed=8):
    """Broken ground under the last blow: dark lines, glowing at first, then only dark."""
    X, Y, R, A = grid(n); rng = np.random.default_rng(seed); d = np.full_like(R, 9.)
    def line(p, a, L, w, deep):
        nonlocal d
        for _ in range(int(L/.055)):
            q = p+np.array([np.cos(a), np.sin(a)])*.06; e = q-p; u = np.clip(((X-p[0])*e[0]+(Y-p[1])*e[1])/(e@e), 0, 1); d = np.minimum(d, np.hypot(X-p[0]-e[0]*u, Y-p[1]-e[1]*u)/w); p = q; a += rng.normal()*.34; w *= .90
            if deep and rng.random() < .22: line(p, a+rng.choice((-1, 1))*rng.uniform(.5, .9), L*.45, w*.8, 0)
    for i in range(9): line(np.array([0., 0.]), i/9*6.283+rng.normal()*.18, rng.uniform(.5, .85), .020, 1)
    a = ss(1.2, .5, d)*(1-ss(.55, 1, t)); glow = np.clip(1-t*2.6, 0, 1); halo = np.exp(-d*.55)*glow*.55; c = np.array([.05, .035, .03])*a[..., None]+np.array([1., .36, .06])*(a*glow)[..., None]*1.1+np.array([.85, .10, .02])*halo[..., None]; return np.dstack([np.clip(c, 0, 1), np.clip(a*.85+halo*.5, 0, 1)])

STEEL = np.array([[.05, .06, .10], [.22, .30, .42], [.62, .70, .80], [1., .78, .30], [1., .92, .62], [1., 1., .96]])
def guard(t, n=320):
    """Perfect Counter while it is open: a steel and gold crescent, as wide as what it stops (120 degrees). +x is ahead."""
    X, Y, R, A = grid(n); deg = np.degrees(A); on = ss(61, 57, np.abs(deg)); g = out(t*4, 3); r = .60+.18*g; prof = 1-(np.abs(deg)/64)**2; d = R-r; w = (.115*prof+.012)*(1-.35*t); h = np.where(d > 0, np.clip(1-d/(w*.35), 0, 1), np.clip(1+d/w, 0, 1))
    plates = (np.abs(((deg+60) % 24)-12) > 1.2)*(.75+.25*N2(A*.3, R)); h = h*on*plates*(1-ss(.72, 1, t)); return fire(h*(.88+.12*np.sin(t*18)), .08, STEEL)

def flash(t, n=384):
    """The perfect block. A hard four-pointed star with a ring, white and gold, unlike any red hit of his."""
    X, Y, R, A = grid(n); s = out(t*2.2, 4)*(1-ss(.45, 1, t)); h = np.zeros_like(R)
    for ang, L, wd in ((0, .98, .085), (np.pi/2, .98, .085), (np.pi/4, .56, .05), (-np.pi/4, .56, .05)):
        u, v = np.abs(X*np.cos(ang)+Y*np.sin(ang)), np.abs(-X*np.sin(ang)+Y*np.cos(ang)); L *= .3+.7*s; h = np.maximum(h, np.where(u < L, np.clip(1.4-v/np.maximum(wd*np.clip(1-u/L, 0, 1)**1.7*(1-.7*t), 1e-4), 0, 1.4), 0)*(1.1-.5*t))
    r = .20+.60*out(t*1.4, 3); shard = ss(.35, .62, N2(A/np.pi*.9, .37)); w = (.10*(1-t)**1.3+.004)*(.3+shard); h = np.maximum(h, np.clip(1-np.abs(R-r)/w, 0, 1)*shard*(1-.6*t))          # the ring breaks into plates
    h = np.maximum(h, np.clip(1.6-R/(.24*(1-ss(.1, .6, t))+1e-3), 0, 1.6)*(t < .6)); return fire(h, .07, STEEL, eat=ss(.5, 1, t)*N2(X*.4, Y*.4)*.7)

def streak(t, n=(256, 64)):
    """Speed line for the dash and the slide, and the look of a spark. +x is the head."""
    w, hh = n; x = (np.arange(w)+.5)/w; y = 1-(np.arange(hh)+.5)/hh*2; X, Y = np.meshgrid(x, y); q = np.clip((X-ss(.2, 1, t)*.9)/(1-ss(.2, 1, t)*.9), 0, 1); return fire(np.clip(1.2-np.abs(Y)/np.maximum(.75*q**.8*np.sqrt(1-q**10), 1e-3), 0, 1.2)*q**.8*(1.1-.5*t), .06)

def bolt(t, n=(256, 96)):
    """Somebody else's shot, blue, so the block has something to stop in the film. Not one of Jinwoo's effects."""
    w, hh = n; x = (np.arange(w)+.5)/w; y = 1-(np.arange(hh)+.5)/hh*2; X, Y = np.meshgrid(x, y); q = X; d = np.abs(Y+(N1(X*.6+t, Y*.2)-.5)*.6*(1-q))/np.maximum(.62*q**.9*np.sqrt(np.clip(1-((q-.8)/.2).clip(0)**2, 0, 1)), 1e-3)
    return fire(np.clip(1.2-d, 0, 1.2)*(.4+.7*q), .08, np.array([[.01, .02, .10], [.03, .10, .40], [.08, .35, .85], [.30, .70, 1.], [.75, .95, 1.], [1, 1, 1]]))

SHEETS = dict(bolt=(bolt, 6, 2, True), burst=(burst, 12, 4, False), burst_big=(lambda t: burst(t, True, 9, 320), 12, 4, False), thrust=(thrust, 12, 3, False), thrust_big=(lambda t: thrust(t, (448, 256), 4, True), 12, 3, False), slash=(slash, 12, 4, False), ring=(ring, 12, 4, False), fan=(fan, 12, 4, False),
              dust=(dust, 12, 4, False), aura=(aura, 16, 4, True), flame=(flame, 8, 2, True), crack=(crack, 8, 4, False), guard=(guard, 8, 4, False), flash=(flash, 12, 4, False), streak=(streak, 6, 2, False))
def frames(name): f, n, cols, loop = SHEETS[name]; return [np.clip(f(i/n if loop else (i+.35)/n), 0, 1) for i in range(n)]
def make(folder, names=None):
    from PIL import Image
    folder = Path(folder); folder.mkdir(parents=True, exist_ok=True); note = {}
    for name in SHEETS:
        _, n, cols, loop = SHEETS[name]
        if not names or name in names:
            F = frames(name); h, w = F[0].shape[:2]; big = np.zeros((-(-n//cols)*h, cols*w, 4)); [big.__setitem__((slice(i//cols*h, i//cols*h+h), slice(i % cols*w, i % cols*w+w)), f) for i, f in enumerate(F)]
            Image.fromarray((big*255+.5).astype("u1"), "RGBA").save(folder/f"{name}.png")
        p = folder/f"{name}.png"; w, h = Image.open(p).size; rows = -(-n//cols); note[name] = dict(columns=cols, rows=rows, frames=n, loop=loop, cell=[w//cols, h//rows])
    (folder/"sheets.json").write_text(json.dumps(note, indent=1)); return note

if __name__ == "__main__": make(sys.argv[1], sys.argv[2:]); print("sheets in", sys.argv[1])

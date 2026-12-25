#!/usr/bin/env python3
"""Braum's effect pictures, drawn from numbers with the tools of Tools/effects/sheets.py. Nothing is taken from another game or pack.
  python3 Tools/effects/braum/pictures.py [--unity] OUT      writes OUT/<name>.png and OUT/sheets.json, premultiplied, as Jinwoo's
His things are stone, dust, cold steel and the blue light in his stone. No fire: that is Jinwoo's."""
import functools, sys
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sheets as S
from sheets import N1, N2, N3, STEEL, STONE, fire, grid, out, ss

BLUE = np.array([[.02, .05, .16], [.04, .17, .46], [.10, .42, .86], [.40, .74, 1.], [.80, .94, 1.], [1., 1., 1.]])           # the light in his stone, dark edge first
COLD = np.array([[.05, .07, .12], [.17, .24, .36], [.40, .52, .68], [.68, .79, .90], [.90, .95, 1.], [1., 1., 1.]])           # steel that cuts air
FOE = np.array([[.12, .00, .10], [.40, .02, .22], [.80, .10, .28], [1., .36, .30], [1., .74, .50], [1., .97, .90]])            # somebody else's shot, only for the film

def dyed(f, ramp):
    """One of the shared pictures in his colours."""
    def g(*a, **k):
        old = S.fire; S.fire = functools.partial(old, ramp=ramp)
        try: return f(*a, **k)
        finally: S.fire = old
    return g
def long(w, h, aspect): x = ((np.arange(w)+.5)/w*2-1)*aspect; y = 1-(np.arange(h)+.5)/h*2; return np.meshgrid(x, y)
def stone(light, a): c = np.stack([np.interp(light, [0, .35, .65, 1], STONE[:, i]) for i in range(3)], -1); return np.dstack([c*a[..., None], a])

HALF, FULL = 55., .97                 # degrees to either side, and where in the picture his reach ends. The table makes the picture as large as the rules say
def sweep(t, n=448):
    """What Sweep hits, no more and no less: an arc on the ground. The edge and both ends stand at once, the wind of the axe runs through it from his
    right to his left. +x is ahead, up is his left."""
    X, Y = np.meshgrid((np.arange(n)+.5)/n, (1-(np.arange(n)+.5)/n*2)*.86); R, A = np.hypot(X, Y), np.degrees(np.arctan2(Y, X)); inside = ss(HALF+.5, HALF-.7, np.abs(A))*ss(FULL+.004, FULL-.006, R)
    now = -HALF+2*HALF*ss(-.05, .20, t)+30*ss(.20, 1, t); behind = np.clip((now-A)/(52*(1-.5*t)), 0, 1.2); wind = np.where(A < now, (1-behind).clip(0)**1.6, 0)*ss(.24, .55, R)*(.40+.75*ss(.35, .9, N2(R*1.5+.2, A/420)))*(1-ss(.30, .85, t)); gone = 1-ss(.35, 1., t)
    edge = np.clip(1-np.abs(R-FULL+.010)/.009, 0, 1)*.85*gone; side = np.clip(1-np.abs(np.abs(A)-HALF+.9)*R*np.pi/180/.011, 0, 1)*ss(.12, .30, R)*.72*gone; glow = (np.clip(1-(FULL-R)/.30, 0, 1)**2*.20*gone*inside)[..., None]; edge *= .55+.60*N1(A/70, .4); p = fire(np.maximum.reduce([wind, edge, side])*inside, .10, COLD)*.94; under = glow*(1-p[..., 3:])
    return np.concatenate([p[..., :3]+under*np.array([.62, .76, .92]), p[..., 3:]+under], -1)

def trail(t, n=(256, 96)):
    """The ribbon behind the blade: clean and cold, one bright line where the edge went. +x is at the blade, up is the outer end."""
    w, h = n; X, Y = np.meshgrid((np.arange(w)+.5)/w, 1-(np.arange(h)+.5)/h*2); body = np.clip(1.1-np.abs(Y)**2.2*1.15, 0, 1)*(.26+.56*X**1.3); line = np.clip(1-np.abs(Y-.70)/.13, 0, 1)*(.35+.75*X)
    return fire(np.maximum(body, line), .14, COLD, eat=ss(.35, .85, N2(X*.18, Y*.6))*(1-X)**.7*1.1)*ss(1., .93, X)[..., None]*.92

def zone(wide=(7., 2.), n=(896, 256)):
    X, Y = long(*n, 1.); return X*wide[0]/2, Y*wide[1]/2
def seam(t):
    """Where the wall will stand, from the press on. A bright crack exactly as long as the wall with a bar across each end, in the outline of what it hurts:
    everything within a metre of the line. The light grows until the wall comes. Picture: 7 by 2 metres, the line lies along x."""
    X, Y = zone(); far = np.hypot(np.maximum(np.abs(X)-2.5, 0), Y); bend = .045*(N1(X*.16, .3)-.5)+.02*np.sin(X*9); d = np.abs(Y-bend); on = np.abs(X) < 2.5; w = .020+.050*t*N2(X*.5, .1)
    line = np.where(on, np.clip(1.25-d/w, 0, 1.25), 0)*(.55+.55*t); bars = np.clip(1-np.abs(np.abs(X)-2.47)/.032, 0, 1)*(np.abs(Y) < .27)*(.75+.35*t); halo = np.exp(-(np.where(on, d, 9)/(.10+.16*t))**2)*(.16+.34*t)
    dash = np.clip(1-np.abs(far-.975)/.022, 0, 1)*(np.sin(X*9.5+(np.abs(X) > 2.5)*Y*6) > -.25)*.42*ss(0, .12, t); fill = (far < .975)*(.06+.13*t*(.5+N3(X*.15, Y*.2)))
    p = fire(np.maximum.reduce([line, bars, halo, dash]), .16, BLUE); crackd = np.where(on, ss(.10+.05*t, .03, d), 0)*t*.75; p[..., :3] *= (1-crackd*(line < .5))[..., None]; p[..., 3] = np.maximum(p[..., 3], crackd); under = (fill*(1-p[..., 3]))[..., None]; return np.concatenate([p[..., :3]+under*np.array([.16, .46, .95]), p[..., 3:]+under*.75], -1)
def rumble(t):
    """The tick the wall comes: dust and broken stone thrown out to the edge of what it hurts, on both sides. The same outline as the seam."""
    X, Y = zone(); far = np.hypot(np.maximum(np.abs(X)-2.5, 0), Y); go = .25+.75*out(t*1.6, 3); lump = N2(X*.42, Y*.42+.2)*.6+N1(X*.22, Y*.22)*.6; ringd = np.clip(1-np.abs(far-go*.86)/(.34*(1-.35*t)), 0, 1); a = ss(.30, .75, ringd*.85+lump*.55-ss(.35, 1, t)*.6)*(far < .985)*.80; a = np.maximum(a, np.exp(-(far/.35)**2)*(1-ss(.1, .7, t))*.8)
    return stone(np.clip(.55+(lump-.5)*.9+.15*(far < go*.8), 0, 1), a)

def scrape(t, n=(512, 256)):
    """Two boots dragged over paving: pale scratches with dark grooves between them, dust at the far end. +x is the way he slid."""
    X, Y = long(*n, 1.); a = np.zeros_like(X); g = np.zeros_like(X); front = -.95+1.9*out(t*4, 2)
    for y0, x0, x1, seed in ((.42, -.12, .92, .1), (-.42, -.92, .22, .6)):
        for k in range(7): yy = y0+(k-3)*.055+.02*(N1(X*.25+seed, k*.17)-.5); w = .016+.012*((k*7) % 5)/4; m = np.clip(1.3-np.abs(Y-yy)/w, 0, 1)*ss(x0-.05+.05*(k % 3), x0+.12+.05*(k % 3), X)*ss(x1+.05-.04*(k % 4), x1-.10-.04*(k % 4), X)*(X < front); (a if k % 2 else g)[:] = np.maximum(a if k % 2 else g, m*(.55+.45*(N2(X*.8, k*.3+seed) > .35)))
    fade = 1-ss(.55, 1, t); d = np.maximum(a*.75, g*.70)*fade; return np.dstack([np.where(a >= g, .62, .05)*d, np.where(a >= g, .60, .05)*d, np.where(a >= g, .55, .06)*d, d])

def ward(t, n=384):
    """The first blow is stopped in full. His own sign: the octagon of his shield's stone, hard and blue-white, with four beams. Nothing like Jinwoo's gold star."""
    X, Y, R, A = grid(n); s = .45+.55*out(t*2.4, 4); octo = lambda r: np.maximum.reduce([np.abs(X), np.abs(Y), (np.abs(X)+np.abs(Y))*.7071])/r; o = octo(.52*s); rim = np.clip(1.35-np.abs(o-1)/(.085*(1-.6*t)), 0, 1.35)*(1.05-.45*t); core = np.clip(1.35-R/(.30*(1-ss(.1, .8, t))+1e-3), 0, 1.35)*(t < .8); inner = np.clip(1.2-np.abs(o-.62)/(.05*(1-.7*t)), 0, 1.2)*.60*(1-t)
    beam = np.maximum(np.clip(1.3-np.abs(Y)/(.055*(1-t)*np.clip(1-np.abs(X)/(.98*s), 0, 1)**1.2+1e-4), 0, 1.3)*(np.abs(X) < .98*s), np.clip(1.3-np.abs(X)/(.055*(1-t)*np.clip(1-np.abs(Y)/(.98*s), 0, 1)**1.2+1e-4), 0, 1.3)*(np.abs(Y) < .98*s))
    return fire(np.maximum.reduce([rim, core, inner, beam*(1.1-.5*t)]), .08, BLUE, eat=ss(.55, 1, t)*N2(X*.4, Y*.4)*.7)
def wardring(t, n=320):
    """What runs out from it: an octagon of light along the shield side, 120 degrees, so it says what he stops."""
    X, Y, R, A = grid(n); r = .34+.60*out(t, 3); o = np.maximum.reduce([np.abs(X), np.abs(Y), (np.abs(X)+np.abs(Y))*.7071]); w = (.030*(1-t)**1.2+.004)*(.5+.9*N3(A/np.pi*.5, .4)); on = ss(62, 56, np.abs(np.degrees(A))); return fire(np.clip(1.1-np.abs(o-r)/w, 0, 1.1)*on*(1-.4*t), .10, BLUE, eat=ss(.35, 1, t)*N1(A/np.pi, .3)*.8)
def shine(t, n=192):
    """Light that falls on the stones. In Unity a point light."""
    X, Y, R, A = grid(n); a = np.clip(1-R, 0, 1)**2*(1-t)**1.5; return np.dstack([a*.22, a*.52, a*.95, a*.12])

def dust(t):
    """The shared puff, paler and thinner, the colour of these stones: what a boot beats out of paving, not smoke."""
    p = S.dust(t); a = p[..., 3:]; c = p[..., :3]/np.maximum(a, 1e-3); lum = c.mean(-1, keepdims=True); c = (.46+.62*lum)*np.array([1.0, .975, .90]); a = a*.96; return np.concatenate([c*a, a], -1)

def shot(t, n=(256, 96)):
    """Somebody else's shot, for the film."""
    w, h = n; X, Y = np.meshgrid((np.arange(w)+.5)/w, 1-(np.arange(h)+.5)/h*2); d = np.abs(Y+(N1(X*.6+t, Y*.2)-.5)*.6*(1-X))/np.maximum(.62*X**.9*np.sqrt(np.clip(1-((X-.8)/.2).clip(0)**2, 0, 1)), 1e-3); return fire(np.clip(1.2-d, 0, 1.2)*(.4+.7*X), .08, FOE)

#              picture, frames, columns, loops
SHEETS = dict(sweep=(sweep, 16, 4, False), trail=(trail, 1, 1, False), seam=(seam, 8, 2, False), rumble=(rumble, 10, 2, False), scrape=(scrape, 10, 2, False), ward=(ward, 6, 3, False), wardring=(wardring, 12, 4, False), shine=(shine, 6, 3, False), dust=(dust, 12, 4, False),
              clash=(dyed(S.burst, COLD), 12, 4, False), rock=(S.rock, 1, 1, False), glint=(lambda t: S.streak(t, ramp=COLD), 1, 1, False), spark=(lambda t: S.streak(t, ramp=BLUE), 1, 1, False), shot=(shot, 6, 2, True))
def frames(name):
    f, n, _, loop = SHEETS[name]; return [np.clip(f(i/n if loop else (i+.35)/n), 0, 1) for i in range(n)]
def make(folder, unity=False):
    old = S.SHEETS; S.SHEETS = SHEETS
    try: return S.make(folder, None, unity)
    finally: S.SHEETS = old
if __name__ == "__main__": a = [x for x in sys.argv[1:] if x != "--unity"]; make(a[0], "--unity" in sys.argv); print("Braum's sheets in", a[0])

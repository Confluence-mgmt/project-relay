#!/usr/bin/env python3
"""Mira's effect pictures, drawn from numbers with the tools of Tools/effects/sheets.py. Nothing is taken from another game or pack.
  python3 Tools/effects/mira/pictures.py [--unity] OUT      writes OUT/<name>.png and OUT/sheets.json, premultiplied, as Jinwoo's
Everything is a sound that rings outwards: circles and arcs, pale jade light with a bronze edge. No tongues, no blades, no smoke.
What lies on the ground is made twice: for her own side thin, pale and nearly empty, for the other side filled with a hard red edge (R134)."""
import functools, sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sheets as S
from sheets import N1, N2, N3, fire, grid, out, ss

JADE = np.array([[.01, .12, .09], [.04, .36, .27], [.20, .74, .56], [.60, .95, .80], [.90, 1., .95], [1., 1., 1.]])          # the light in her bell, dark edge first
BRONZE = np.array([[.10, .04, .01], [.36, .16, .04], [.78, .42, .12], [1., .72, .32], [1., .92, .66], [1., 1., .94]])          # the metal while it rings
RED = np.array([[.14, .00, .02], [.46, .01, .04], [.88, .05, .07], [1., .20, .16], [1., .62, .50], [1., .95, .90]])          # her on the other side
FOE = np.array([[.12, .00, .10], [.40, .02, .22], [.80, .10, .28], [1., .36, .30], [1., .74, .50], [1., .97, .90]])          # somebody else's shot, only for the film
EDGE = .94                            # where in the picture of the field its edge lies: the table makes the picture so large that this is the radius of the rules
HALF = 60.                            # degrees to either side that a block of hers stops
LONG, HIGH = 2.4, 1.                  # the picture of the Pulse, in widths of the rules

def add(p, q): return np.concatenate([p[..., :3]*(1-q[..., 3:])+q[..., :3], p[..., 3:]*(1-q[..., 3:])+q[..., 3:]], -1)                 # q lies over p
def flat(a, colour): return np.concatenate([a[..., None]*np.array(colour), a[..., None]], -1)
def line(d, w): return np.clip(1.25-np.abs(d)/w, 0, 1.25)

# ---- shots -------------------------------------------------------------------------------------------------------------------------------------------------
def pulse(t, ramp=JADE, n=(480, 200)):
    """Q. A bell's stroke that flies: a hoop that stands across its way, as wide as what it hits, a white heart in it, and three waves of the sound behind. +x is the way it goes. Loops."""
    X, Y = np.meshgrid((np.arange(n[0])+.5)/n[0]*LONG, (1-(np.arange(n[1])+.5)/n[1]*2)*HIGH/2); hoop = np.hypot((X-2.05)/.19, Y/.47); h = line(hoop-.86, .15)*1.02; heart = np.clip(1.4-np.hypot(X-2.06, Y)/.17, 0, 1.4)
    for k in range(4): u = (k+t)/3; x0 = 1.92-1.75*u; high = max(.02, .44*(1-.62*u)); d = X-x0+.34*(Y/high)**2*.5; h = np.maximum(h, line(d, .060*(1-.5*u))*(np.abs(Y) < high)*np.clip(1.4-1.4*np.abs(Y)/high, 0, 1)**.4*max(0., 1-u)**.8*.86*min(1, u*5+.2))
    thread = np.clip(1.2-np.abs(Y)/.030, 0, 1)*ss(.1, 1.9, X)*(X < 2.05)*.62; veil = flat(np.clip(1-np.abs(Y)/(.40*ss(0, 2., X)+.02), 0, 1)*ss(.2, 2., X)*(X < 2.05)*.24, ramp[2]); return add(veil, fire(np.maximum.reduce([h, heart, thread]), .10, ramp))
def bolt(t, ramp=JADE, n=(288, 96)):
    """The basic blow: one bead of light with a short tail in it, and a small ring that runs back along the tail. Loops. Picture: 3 to 1."""
    X, Y = np.meshgrid((np.arange(n[0])+.5)/n[0]*3, 1-(np.arange(n[1])+.5)/n[1]*2); head = np.clip(1.55-np.hypot(X-2.45, Y)/.40, 0, 1.4); tail = np.clip(1.15-np.abs(Y)/(.42*np.clip(X/2.45, 0, 1)**1.3+1e-3), 0, 1)*(X < 2.45)*np.clip(X/2.45, 0, 1)**1.6*.75; x0 = 2.2-1.8*t; loop = line(np.hypot((X-x0)/.14, Y/(.62*(1-.5*t)))-.8, .24)*(1-t)*.8
    return fire(np.maximum.reduce([head, tail, loop]), .10, ramp)
def shot(t, n=(256, 96)):
    """Somebody else's shot, for the film."""
    w, h = n; X, Y = np.meshgrid((np.arange(w)+.5)/w, 1-(np.arange(h)+.5)/h*2); d = np.abs(Y+(N1(X*.6+t, Y*.2)-.5)*.6*(1-X))/np.maximum(.62*X**.9*np.sqrt(np.clip(1-((X-.8)/.2).clip(0)**2, 0, 1)), 1e-3); return fire(np.clip(1.2-d, 0, 1.2)*(.4+.7*X), .08, FOE)
def trail(t, n=(256, 96)):
    """Behind the ring of her staff: two fine lines, one for each side of the ring, and air between them. +x is at the ring."""
    w, h = n; X, Y = np.meshgrid((np.arange(w)+.5)/w, 1-(np.arange(h)+.5)/h*2); a = np.maximum(line(np.abs(Y)-.80, .11)*(.20+.80*X), np.clip(1-np.abs(Y), 0, 1)**.5*.34*X**1.5); return fire(a, .14, BRONZE, eat=ss(.4, .9, N2(X*.2, Y*.5))*(1-X)*.9)*ss(1., .94, X)[..., None]*.85

# ---- what rings ----------------------------------------------------------------------------------------------------------------------------------------------
def chime(t, ramp=JADE, n=320):
    """A stroke of the bell on the ground: one ring that runs outwards and a thinner one after it."""
    X, Y, R, A = grid(n); h = np.zeros_like(R)
    for k, (late, w, much) in enumerate(((0, .055, 1.05), (.16, .030, .72), (.30, .018, .5))): u = np.clip((t-late)/(1-late), 0, 1); r = .12+.82*out(u, 3); h = np.maximum(h, line(R-r, w*(1-u)**1.1+.004)*much*(1-.55*u)*(t >= late))
    return fire(h, .10, ramp, eat=ss(.45, 1., t)*N3(A/np.pi*.5, .3)*.9)
def knell(t, ramp=JADE, n=256):
    """A hit: a white heart, a ring that opens, and eight beads of light that leave it. All round, where the others tear and splinter."""
    X, Y, R, A = grid(n); g = out(t*1.5, 3); heart = np.clip(1.6-R/(.34*(1-ss(.05, .6, t))+1e-3), 0, 1.4)*(t < .6); ring = line(R-.20-.52*g, .085*(1-t)**1.2+.004)*(1.1-.6*t); inner = line(R-.08-.36*g, .035*(1-t)+.004)*.7*(1-t); h = np.maximum.reduce([heart, ring, inner])
    for i in range(8): a = i*np.pi/4+.39; r = .24+.66*g; h = np.maximum(h, np.clip(1.4-np.hypot(X-np.cos(a)*r, Y-np.sin(a)*r)/(.075*(1-.75*t)), 0, 1.2)*(1.05-.5*t))
    return fire(h, .08, ramp, eat=ss(.6, 1, t)*.5)
def heal(t, n=(256, 384)):
    """Somebody is mended: three hoops rise round the body, each wider and fainter than the last, and motes go up with them. Bottom of the picture: the ground. Nothing of it hides a face for long."""
    w, hh = n; X = ((np.arange(w)+.5)/w*2-1)[None]*1.; Y = (1-(np.arange(hh)+.5)/hh)[:, None]*1.; h = np.zeros((hh, w)); X, Y = np.broadcast_arrays(X, Y); rng = np.random.default_rng(4)
    for k in range(3): u = np.clip(t*1.35-k*.17, 0, 1); y0 = .10+.74*out(u, 2); rx = .58+.22*u; d = np.hypot(X/rx, (Y-y0)/(rx*.24))-1; near = .55+.45*(Y < y0); h = np.maximum(h, line(d, .085*(1-.5*u))*(u > 0)*np.sin(np.pi*min(1, u*.92+.08))**.7*near)
    for _ in range(16): x0, y0, s = rng.uniform(-.7, .7), rng.uniform(0, .45), rng.uniform(.016, .034); u = np.clip(t*1.2-rng.uniform(0, .25), 0, 1); h = np.maximum(h, np.clip(1.4-np.hypot(X-x0*(1+.2*u), (Y-y0-.5*u)*1.5)/s, 0, 1.1)*np.sin(np.pi*u))
    veil = flat(np.clip(1-np.abs(X)/.62, 0, 1)*ss(0, .15, Y)*(1-ss(.25, .95, Y))*.30*np.sin(np.pi*min(1, t*1.1)), JADE[2]); return add(veil, fire(h, .10, JADE))
def ward(t, n=384):
    """W while it is open: bronze hoops linked like a chain, over the 120 degrees it stops and no further. It stands at once and is gone with the rule. +x is ahead."""
    X, Y, R, A = grid(n); deg = np.degrees(A); on = ss(HALF+.6, HALF-.8, np.abs(deg)); h = line(R-.93, .022)*.95+line(R-.60, .012)*.55
    for k in range(7): a = np.radians(-HALF+9+17*k); h = np.maximum(h, line(np.hypot(X-np.cos(a)*.765, Y-np.sin(a)*.765)-.125, .022)*1.05)
    bars = line((np.abs(deg)-HALF+1.4)*R*np.pi/180, .016)*(R > .56)*(R < .95)*.9; g = 1-ss(.75, 1, t); p = fire(np.maximum(h*on, bars*on)*g*(1.0+.15*(t < .2)), .12, BRONZE); return add(flat(on*(R > .58)*(R < .95)*.26*g, JADE[2]), p)
def caught(t, n=384):
    """The blow is caught: the bell answers. A white disc for a moment, then two rings with eight strokes of light between them. Nothing like Jinwoo's star or Braum's octagon."""
    X, Y, R, A = grid(n); g = out(t*1.8, 3); disc = np.clip(1.5-R/(.42*(1-ss(.0, .45, t))+1e-3), 0, 1.4)*(t < .5); r1, r2 = .34+.30*g, .46+.46*g; rays = (np.abs((A/(2*np.pi)*8) % 1-.5) < .055*(1-t))*(R > r1+.03)*(R < r2-.03)*.9; return fire(np.maximum.reduce([disc, line(R-r1, .05*(1-t)+.004)*(1.05-.5*t), line(R-r2, .030*(1-t)+.004)*(.95-.5*t), rays]), .08, JADE, eat=ss(.6, 1, t)*N2(X*.4, Y*.4)*.6)

# ---- E: the beacon -----------------------------------------------------------------------------------------------------------------------------------------------
def clock(t, ramp=JADE, n=256):
    """Round the foot of the beacon: a ring that runs out as its time does, clockwise from the top of the screen. Eight marks, one for each half second of the four."""
    X, Y, R, A = grid(n); gone = ((np.pi/2-A) % (2*np.pi))/(2*np.pi); left = gone > t; h = line(R-.86, .045)*left*.92; h = np.maximum(h, line(R-.86, .018)*.40)
    for k in range(8): a = np.pi/2-k*np.pi/4; h = np.maximum(h, np.clip(1.3-np.hypot(X-np.cos(a)*.86, Y-np.sin(a)*.86)/.060, 0, 1)*(.98 if k/8+.0626 > t else .40))
    return fire(h, .14, ramp)*.85
def pillar(t, n=(160, 448)):
    """She leaves or she comes: a slim light from the ground up, that closes from the sides. Hoops run up in it."""
    w, hh = n; X = ((np.arange(w)+.5)/w*2-1)[None]; Y = (1-(np.arange(hh)+.5)/hh)[:, None]; X, Y = np.broadcast_arrays(X, Y); wide = .62*(1-out(t, 2))+.02; body = np.clip(1.15-np.abs(X)/wide, 0, 1)*(1-ss(.45, 1, Y+.25*t))*ss(0, .04, Y)*(1-.5*t); h = body*.80
    for k in range(4): y0 = ((k/4+t*.9) % 1); h = np.maximum(h, line(np.hypot(X/.72, (Y-y0)/.055)-1, .16)*(1-y0)*(1-t)*.95)
    return fire(h, .12, JADE, eat=ss(.5, 1, t)*N2(X*.3, Y*.8)*.8)
def fold(t, n=288): return chime(1-.94*t, JADE, n)*(1-ss(.8, 1, t))                      # the ring runs home: where she was
def thread(t, n=(384, 64)):
    """The way between the two places, for a moment. +x is where she is now."""
    w, h = n; X, Y = np.meshgrid((np.arange(w)+.5)/w, 1-(np.arange(h)+.5)/h*2); return fire(np.clip(1.2-np.abs(Y)/(.42*(1-t)*(.25+.75*X)+.01), 0, 1.1)*(.25+.75*X)*(X > .9*out(t, 2))*(1-.4*t), .10, JADE)

# ---- R: the field ------------------------------------------------------------------------------------------------------------------------------------------------
def beads(X, Y, r, size): a = np.arange(8)*np.pi/4+np.pi/8; return np.min([np.hypot(X-np.cos(q)*r, Y-np.sin(q)*r) for q in a], 0)/size
def mark(t, n=512):
    """From the press until it stands, only for the one who casts: where it will lie. A thin ring that is drawn round once."""
    X, Y, R, A = grid(n); return fire(line(R-EDGE+.006, .009)*(((np.pi/2-A) % (2*np.pi))/(2*np.pi) < t*1.05)*.75, .2, JADE)*.8
def field(t, n=512):
    """Her side's field: a thin pale ring with eight small hoops on it, almost empty inside. The wave runs from the middle and is at the edge when it beats. Loops once a beat."""
    X, Y, R, A = grid(n); r = EDGE*np.clip(t, 0, 1); wave = line(R-r, .012+.010*t)*(.30+.45*t)+np.clip(1-(r-R)/.16, 0, 1)*(R < r)*.16*(.4+.6*t); b = beads(X, Y, EDGE-.062, .040); h = np.maximum.reduce([line(R-EDGE+.006, .009)*.78, line(b-1, .28)*.72, wave])*(R < EDGE); return add(flat((R < EDGE)*.055, JADE[3]), fire(h, .16, JADE)*.80)
def field_foe(t, n=512):
    """The other side's field: filled, with a hard red edge. Teeth point inwards, dark bands say: not here. The wave comes as a bright front with everything behind it lit."""
    X, Y, R, A = grid(n); inside = R < EDGE; r = EDGE*np.clip(t, 0, 1); front = line(R-r, .016+.018*t)*(.62+.45*t); behind = np.clip(1-(r-R)/.34, 0, 1)*(R < r)*.30*(.35+.65*t); saw = np.abs((A/(2*np.pi)*24) % 1-.5)*2; teeth = (R > EDGE-.030-.085*(1-saw)**1.0)*inside*.62; edge = (R > EDGE-.030)*1.
    fill = flat(inside*(.34+.10*ss(.2, EDGE, R)+.05*N3(X*.4, Y*.4)), (.70, .02, .05)); p = add(fill, fire(np.maximum(front, behind)*inside, .12, RED)); return add(p, fire(np.maximum(edge*.62, teeth)*inside, .02, RED))
def count(t, ramp=JADE, n=128):
    """In the middle of the field: one ring for each beat that is still to come. The outer one goes first."""
    X, Y, R, A = grid(n); left = 3-int(t*3); h = np.clip(1.3-R/.10, 0, 1.1)
    for k in range(3): h = np.maximum(h, line(R-.30-.26*k, .060)*(.95 if k < left else .0))
    return fire(h, .14, ramp)*.9
def beat(t, n=512):
    """The beat for her side: the edge rings and light rises off the whole field for a moment, then it is empty again."""
    X, Y, R, A = grid(n); inside = R < EDGE; h = np.maximum(line(R-EDGE+.012, .030*(1-t)+.004)*(1.05-.6*t), line(R-EDGE*(1-.35*out(t, 2)), .014)*.55*(1-t)); return add(flat(inside*.34*(1-t)**2*ss(-.2, EDGE, R), JADE[3]), fire(h*inside, .12, JADE, eat=ss(.5, 1, t)*N3(A/np.pi*.5, .2)*.8))
def beat_foe(t, n=512):
    """The beat for the other side: the whole field is hit at once, to its hard edge."""
    X, Y, R, A = grid(n); inside = R < EDGE; h = np.maximum(line(R-EDGE+.030, .060*(1-t)+.006)*(1.15-.6*t), (.40+.45*ss(.0, EDGE, R))*(1-t)**1.6); return fire(h*inside, .04, RED, eat=ss(.4, 1, t)*N2(X*.35, Y*.35)*.7)
def shine(t, n=192): X, Y, R, A = grid(n); a = np.clip(1-R, 0, 1)**2*(1-t)**1.5; return np.dstack([a*.34, a*.80, a*.60, a*.10])          # light on the stones. In Unity a point light

red = lambda f: functools.partial(f, ramp=RED)
#              picture, frames, columns, loops
SHEETS = dict(pulse=(pulse, 6, 2, True), pulse_foe=(red(pulse), 6, 2, True), bolt=(bolt, 6, 2, True), bolt_foe=(red(bolt), 6, 2, True), trail=(trail, 1, 1, False), chime=(chime, 12, 4, False), chime_foe=(red(chime), 12, 4, False), knell=(knell, 12, 4, False), knell_foe=(red(knell), 12, 4, False),
              heal=(heal, 12, 4, False), ward=(ward, 6, 3, False), caught=(caught, 8, 4, False), clock=(clock, 16, 4, False), clock_foe=(red(clock), 16, 4, False), pillar=(pillar, 10, 5, False), fold=(fold, 8, 4, False), thread=(thread, 6, 2, False), mark=(mark, 6, 3, False), field=(field, 15, 4, True), field_foe=(field_foe, 15, 4, True),
              count=(count, 3, 3, False), count_foe=(red(count), 3, 3, False), beat=(beat, 8, 4, False), beat_foe=(beat_foe, 8, 4, False), shine=(shine, 6, 3, False), mote=(lambda t: S.streak(t, ramp=JADE), 1, 1, False), shot=(shot, 6, 2, True))
def frames(name): f, n, _, loop = SHEETS[name]; return [np.clip(f(i/n if loop else (i+.35)/n), 0, 1) for i in range(n)]
def make(folder, unity=False):
    old = S.SHEETS; S.SHEETS = SHEETS
    try: return S.make(folder, None, unity)
    finally: S.SHEETS = old
if __name__ == "__main__": a = [x for x in sys.argv[1:] if x != "--unity"]; make(a[0], "--unity" in sys.argv); print("Mira's sheets in", a[0])

#!/usr/bin/env python3
"""The fire dragon of Jinwoo's R, as a small mesh made from numbers: head with open jaw and horns, and a slim body that follows the head's path.
  python3 Tools/effects/dragon.py OUT      writes dragon_head.obj and dragon_body.obj (metres, +x ahead, z up, vertex colour = heat) and dragon.json (how the body moves)
What hits is 2.5 metres wide (SPEC 12). The head with its horns fills most of that, the flames around it fill the rest."""
import json, sys
from pathlib import Path
import numpy as np
from scipy.interpolate import PchipInterpolator

RINGS, LENGTH, RADIUS = 34, 3.9, .25           # body
WAVE = dict(side=.34, up=.14, waves=1.15, speed=.34)      # metres, and how fast the wave runs through the body, in radians a tick


def loft(stations, n=14, fine=3):
    """Rings along x: (x, half width, half height, z), with softened ones in between. A flat-topped oval, so planes catch the light."""
    P, F = [], []; S = np.array(stations, float); k = np.arange(len(S)); S = PchipInterpolator(k, S)(np.linspace(0, len(S)-1, (len(S)-1)*fine+1)); stations = [tuple(q) for q in S]
    for x, w, h, z in stations:
        for i in range(n): a = 2*np.pi*(i+.5)/n; c, s = np.cos(a), np.sin(a); P.append((x, w*np.sign(c)*abs(c)**.8, z+h*np.sign(s)*abs(s)**.8))
    for j in range(len(stations)-1):
        for i in range(n): a, b = j*n+i, j*n+(i+1) % n; F.append((a, b, b+n, a+n))
    F += [tuple(range(n))[::-1], tuple(range((len(stations)-1)*n, len(stations)*n))]; return P, F
def horn(points, r, n=6):
    P, F = [], []
    for j, p in enumerate(points):
        d = np.subtract(points[min(j+1, len(points)-1)], points[max(j-1, 0)]); d = d/np.linalg.norm(d); u = np.cross(d, (0, 0, 1.)); u /= np.linalg.norm(u)+1e-9; w = np.cross(d, u); q = r*(1-j/(len(points)-1))**.8+.004
        P += [tuple(np.array(p)+q*(u*np.cos(a)+w*np.sin(a))) for a in np.arange(n)*2*np.pi/n]
    return P, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(len(points)-1) for i in range(n)]


def head():
    """Points, faces and the heat of each face: 0 dark crimson plates, 1 white fire."""
    parts = [(*loft([(-.62, .24, .24, 0), (-.34, .34, .32, .04), (.0, .40, .32, .07), (.26, .29, .24, .07), (.50, .22, .19, .07), (.78, .20, .15, .06), (1.0, .17, .15, .08), (1.14, .11, .09, .05), (1.20, .03, .03, .02)]), .30),
             (*loft([(-.20, .30, .10, -.26), (.20, .29, .10, -.38), (.60, .17, .09, -.52), (.90, .11, .07, -.60), (1.02, .03, .03, -.60)]), .24), (*loft([(.05, .20, .08, -.18), (.55, .15, .06, -.30), (.85, .09, .03, -.34)]), 1.0)]
    for s in (1, -1):
        parts += [(*horn([(-.12, .30*s, .28), (-.42, .50*s, .46), (-.82, .72*s, .52), (-1.18, .80*s, .44), (-1.52, .74*s, .34)], .12), .80), (*horn([(-.02, .44*s, .06), (-.30, .74*s, .06), (-.62, .98*s, .0), (-.86, 1.08*s, -.06)], .085), .70),
                  (*horn([(-.10, .38*s, -.20), (-.34, .60*s, -.26), (-.62, .76*s, -.32)], .07), .62), (*horn([(.30, .30*s, .30), (.12, .40*s, .40), (-.14, .46*s, .43)], .07), .66), (*loft([(.16, .055, .045, .28), (.24, .075, .05, .28), (.34, .03, .03, .26)], 6), 1.2)]
        P, F, c = parts[-1]; parts[-1] = ([(x, y+.30*s, z) for x, y, z in P], F, c)
        for x in (.62, .78, .93): parts.append((*horn([(x, .19*s, -.06), (x+.02, .19*s, -.24)], .035, 5), 1.1))
    P, F, H = [], [], []
    for p, f, h in parts: k = len(P); P += p; F += [tuple(i+k for i in q) for q in f]; H += [h]*len(f)
    return np.array(P), F, np.array(H)
HEAD = head()
def spine(s, age):
    """Where the body is s metres behind the head: sideways and up. The wave grows towards the tail."""
    a = s/LENGTH*WAVE["waves"]*2*np.pi-age*WAVE["speed"]; g = min(1, s/1.2); return np.array([-s, WAVE["side"]*g*np.sin(a), WAVE["up"]*g*np.cos(a*.8)])
def tube(L, age, grow):
    """The body: one smooth tube with a low crest. Heat runs along it in long streaks, so there are no bands."""
    m, n = RINGS, 12; P, F, H = [], [], []; ds = np.linspace(.30, max(.4, L), m)
    for i, d in enumerate(ds):
        a, b = spine(d-.08, age), spine(d+.08, age); x = a-b; x /= np.linalg.norm(x); y = np.cross((0, 0, 1.), x); y /= np.linalg.norm(y); z = np.cross(x, y); r = RADIUS*grow*(1-(d/LENGTH)**1.6)*min(1, .75+d*.4)+.015
        for k in range(n): t = 2*np.pi*k/n; crest = 1.45 if k == 3 and i % 3 == 0 else 1.; P.append((a+b)/2+r*crest*(y*np.cos(t)*1.05+z*np.sin(t)*.9))
    for i in range(m-1):
        for k in range(n):
            F.append((i*n+k, i*n+(k+1) % n, (i+1)*n+(k+1) % n, (i+1)*n+k)); back = np.sin(2*np.pi*(k+.5)/n); streak = .5+.5*np.sin(k*2.4+ds[i]*2.2-age*1.6+np.sin(ds[i]*3.1+k)); H.append(.34-.22*max(0, back)+.40*max(0, -back)+.34*streak**3)
    return np.array(P), F, np.array(H)
def pieces(age, out):
    """All parts at this age in ticks. out: metres the head has flown, so the body can only be as long as the way behind it. Gives (points, faces, heat)."""
    L = min(LENGTH, out); sway = .16*np.sin(age*WAVE["speed"]); c, s = np.cos(sway), np.sin(sway); grow = min(1, .28+age*.18); P = HEAD[0]*grow @ np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]])
    return [(P, HEAD[1], HEAD[2])] + ([(*tube(L, age, grow),)] if L > .5 else [])

if __name__ == "__main__":
    o = Path(sys.argv[1]); o.mkdir(parents=True, exist_ok=True)
    for n, (P, F, H) in (("dragon_head", HEAD), ("dragon_body", tube(LENGTH, 0, 1.))):
        heat = np.zeros(len(P)); [heat.__setitem__(i, max(heat[i], h)) for f, h in zip(F, H) for i in f]
        (o/f"{n}.obj").write_text("\n".join([f"# Project Relay, {n}. Colour red = heat"]+[f"v {x:.4f} {y:.4f} {z:.4f} {min(1, h):.2f} 0 0" for (x, y, z), h in zip(P, heat)]+["f "+" ".join(str(i+1) for i in f) for f in F])+"\n")
    (o/"dragon.json").write_text(json.dumps(dict(rings=RINGS, length=LENGTH, radius=RADIUS, wave=WAVE, rule="bend dragon_body along spine() of dragon.py in the vertex shader. Heat scrolls backwards"), indent=1)); print("dragon in", o)

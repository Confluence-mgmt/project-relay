"""Kite's shots and marks for the film, simple for now: everything is painted here by numbers, no picture from anywhere. Jade light, saffron feathers.
A shot is an arrow with a long thin tail. Thread leaves its line hanging in the air. Rail shows its lane on the ground first, as wide as the rules hit."""
import sys
from functools import lru_cache
from pathlib import Path
import cv2, numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "effects"))
from stagecraft import EYE, FW, unit, v

JADE, PALE, SAFFRON = np.array([.10, 1., .62]), np.array([.86, 1., .94]), np.array([1., .52, .10])
def glow(a, colour, core=0., body=.35):
    """Strength to a picture: colour outside, almost white where it is strongest."""
    a = np.clip(a, 0, 1)[..., None]; c = colour*(1-a**2) + PALE*a**2*(1-core) + colour*a**2*core; return np.concatenate([c*a*1.25, a*body], -1).astype("f4")
def grid(w, h): return np.meshgrid(np.linspace(0, 1, w), np.linspace(-1, 1, h))
@lru_cache(None)
def art(name):
    if name == "tail": x, y = grid(512, 64); w = np.interp(x, [0, .82, 1], [.05, .30, .02]); return glow((x**1.6*np.exp(-(y/w)**2) + .30*x**3*np.exp(-(y/(w*1.9))**2))*np.minimum(1, (1-x)*14), JADE)
    if name == "feathers":                 # three barbs of saffron light beside the shaft
        x, y = grid(256, 96); a = sum(np.exp(-((np.abs(y) - .75*(1-(x-o)*3.2).clip(0, 1))/.10)**2)*((x > o) & (x < o+.30))*(.5+x*.5) for o in (.05, .32, .60)); return glow(a, SAFFRON, 1.)
    if name == "head": x, y = grid(128, 64); d = np.abs(y) - .55*np.interp(x, [0, .35, 1], [0, 1, 0]); a = 1/(1+np.exp(d*26)); return np.concatenate([(PALE*a[..., None])*1.2, a[..., None]], -1).astype("f4")
    if name == "thread": x, y = grid(1024, 64); a = sum(np.exp(-((y - .55*np.sin(x*44+p))/.10)**2)*.7 for p in (0, np.pi)) + np.exp(-(y/.09)**2); return glow(a*np.minimum(1, (1-x)*30), JADE)
    if name == "lane": x, y = grid(512, 96); edge = np.exp(-((np.abs(y)-.90)/.055)**2); fine = np.exp(-(y/.04)**2)*.7; return glow((edge + fine + .10*(np.abs(y) < .9))*np.interp(x, [0, .03, .85, 1], [0, 1, 1, 0]), JADE, .6, .25)
    if name == "wing":                     # Rail: a hawk in its dive, seen from above. Two swept wings of five feathers, the longest in front
        x, y = grid(512, 256); a = np.exp(-(y/(.05+.10*x))**2)*np.minimum(x*1.4, (1-x)*9).clip(0, 1)
        for i in range(5): long = .92-.13*i; u = np.abs(y)/long; line = .93-.075*i - .62*u**1.35; a += np.exp(-((x-line)/(.020+.018*(1-u).clip(0)))**2)*np.sqrt((1-u).clip(0))*(.95-.10*i)*np.minimum(1, u*8)
        return glow(a, JADE)
    if name == "star": x, y = np.meshgrid(np.linspace(-1, 1, 160), np.linspace(-1, 1, 160)); r = np.hypot(x, y); t = np.arctan2(y, x); return glow(np.exp(-(r/.16)**2) + np.exp(-(np.abs(np.sin(t*3))*r/.035)**2)*(1-r).clip(0)**1.5, JADE)
    if name == "ring":                     # Turn: feathers of light running round her
        x, y = np.meshgrid(np.linspace(-1, 1, 384), np.linspace(-1, 1, 384)); r = np.hypot(x, y); t = np.arctan2(y, x)/(2*np.pi) % 1; a = sum(np.exp(-((r - R - .10*((t*3+o) % 1))/.035)**2)*((t*3+o) % 1)**1.5 for R, o in ((.68, 0), (.55, .4))); return glow(a*(r < .98), SAFFRON, .6)
    if name == "puff": x, y = np.meshgrid(np.linspace(-1, 1, 96), np.linspace(-1, 1, 96)); a = (np.exp(-(x*x+y*y)/.22)*(1-np.hypot(x, y)).clip(0))[..., None]; return np.concatenate([a*[.52, .47, .38], a], -1).astype("f4")
def flat(d): d = unit(d - EYE*(d @ EYE)); return d, np.cross(EYE, d)

def lane(cv, t, t0, t1, root, face, far, wide):
    """Rail's warning, on the ground, under everybody. It is there from the first tick of the windup, and it draws together as the shot comes nearer."""
    if not t0 <= t <= t1 + 3: return
    f = FW(face); u = min((t-t0)/(t1-t0), 1); s = np.interp(t, [t0, t0+2, t1-3, t1, t1+3], [0, .55, .8, 1.2, 0]); up = v(0, 0, .02); cv.quad(art("lane"), root+f*far/2+up, f*far, np.cross(EYE*0+v(0, 0, 1), f)*wide, s)
    for side in (-1, 1): cv.quad(art("lane"), root+f*far/2+up+np.cross(v(0, 0, 1), f)*side*wide*.45*(1-u), f*far, np.cross(v(0, 0, 1), f)*.18, s*.8)
def shot(cv, t, kind, t0, a, b, speed):
    """One of her shots, from a to b at the speed of the rules."""
    way = b-a; n = np.linalg.norm(way); f, side = flat(way); t1 = t0 + n/speed*30; q = a + way*np.clip((t-t0)/(t1-t0), 0, 1); long, thick = dict(basic=(1.5, .24), thread=(2.4, .34), rail=(4.6, .75))[kind]
    if t0 <= t < t0+3: cv.quad(art("star"), a, f*(.7 if kind != "rail" else 1.7), side*(.7 if kind != "rail" else 1.7), 1-(t-t0)/3)
    if kind == "thread" and t0 < t < t1+9: L = np.linalg.norm(q-a); cv.quad(art("thread"), (a+q)/2, f*L, side*(.26*(1-max(0, t-t1)/16)), .75*(1-max(0, t-t1)/9))
    if t0 <= t <= t1:
        gone = np.linalg.norm(q-a); tail = min(long, gone+.3); grown = min(1, (gone+.2)/1.8)          # nothing of it is ever behind the bow
        cv.quad(art("tail"), q-f*tail/2, f*tail, side*thick*2, 1.1)
        if kind == "rail": cv.quad(art("wing"), q-f*.75*grown, f*1.9*grown, side*2.0*grown, 1.1); [cv.quad(art("feathers"), q-f*2.6, f*1.6, side*.7, .8) for _ in [0] if gone > 3.4]
        elif kind == "basic": cv.quad(art("feathers"), q-f*.42, f*.55, side*.26, .9)
        cv.quad(art("head"), q-f*.10, f*(.36 if kind != "rail" else .7), side*(.15 if kind != "rail" else .34), 1)
def light(cv, t, t0, a, b, speed):
    """What Rail throws on the ground below it, so that shot and lane belong together."""
    way = b-a; f = unit(way); u = (t-t0)*speed/30
    if t0 <= t and u <= np.linalg.norm(way): cv.quad(art("tail"), a+f*(u-min(u+.3, 3.2)/2)+v(0, 0, .02), f*min(u+.3, 3.2), np.cross(v(0, 0, 1), f)*1.3, .7)
def spark(cv, t, t0, p, f, big=1.):
    if t0 <= t < t0+5: u = (t-t0)/5; f, side = flat(f); s = big*(.6+.7*u); cv.quad(art("star"), p, f*s, side*s, (1-u)**1.5*1.2); [cv.quad(art("tail"), p+(f*np.cos(w)+side*np.sin(w))*(.15+.7*u)*big, (f*np.cos(w)+side*np.sin(w))*.35*big, (side*np.cos(w)-f*np.sin(w))*.10*big, 1-u) for w in (-1.1, -.5, .1, .6, 1.2)]
def turn(cv, t, t0, t1, root, b):
    """Turn: feathers of light round her from t0, one round until t1. They stand until b, the end of the guard. The hit they turn away blows them outward and they are gone in three ticks, though she spins on: she can be hurt again."""
    if not t0 <= t < b+3: return
    s, u = np.interp(t, [t0, t0+1, b, b+3], [0, 1, 1, 0]), max(0, t-b)/3; big = 2.3*(1 + (.55*u**.5 if b < t1 else 0)); w = np.radians(360*(t-t0)/(t1-t0)); x, y = v(np.cos(w), np.sin(w), 0), v(-np.sin(w), np.cos(w), 0); cv.quad(art("ring"), root+v(0, 0, .55), x*big, y*big, s)
def dust(cv, t, t0, p, seed=0):
    r = np.random.default_rng(seed)
    if t0 <= t < t0+11: u = (t-t0)/11; [cv.quad(art("puff"), p + v(*(d := r.normal(size=2)/2*(.3+u)), .08+.25*u), v(1, 0, 0)*(.35+.6*u), v(0, .82, .57)*(.35+.6*u), .33*(1-u)**1.3) for _ in range(7)]
def foe_shot(cv, t, t0, t1, a, b):
    if t0 <= t <= t1: f, side = flat(b-a); q = a+(b-a)*(t-t0)/(t1-t0); x, y = grid(256, 64); cv.quad(glow(x**1.6*np.exp(-(y/(.12+.3*x))**2), np.array([.95, .16, .14])), q-f*.5, f*1.2, side*.5, 1.1)

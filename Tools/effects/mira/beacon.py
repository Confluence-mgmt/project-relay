#!/usr/bin/env python3
"""E's beacon: a small sister of her staff that stands by itself. A round foot, a stem, a ring with a bell in it and light in both. One mesh, about 2,000 triangles, as tall as her shoulder.
  python3 Tools/effects/mira/beacon.py OUT      writes beacon.obj, standing, with a colour on each point (r g b after x y z).
z up, the ring looks along y. rise() gives the points at any tick: it comes out of the ground turning, the bell swings, and it goes back when its time is over."""
import sys
from pathlib import Path
import numpy as np

HIGH = 1.45                                       # metres
UP, DOWN, USED = 3., 5., 2.5                      # ticks: stands after, is gone after its time, is gone after she took it
JADE, RED = (.20, 1., .68), (1., .05, .05)        # its light, for friend and foe
HANG = np.array([0, 0, 1.335])                    # where the bell hangs

def turned(prof, n=20):
    """A turned piece round z from (radius, height) points."""
    a = np.arange(n)*2*np.pi/n; P = np.array([(r*np.cos(q), r*np.sin(q), z) for r, z in prof for q in a]); return P, [[i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j] for i in range(len(prof)-1) for j in range(n)]
def hoop(mid, R, r, n=36, m=9):
    """A ring that looks along y, fatter below, with eight joints."""
    P, F = [], []
    for i in range(n): a = i*2*np.pi/n; d = np.array([np.sin(a), 0, -np.cos(a)]); w = r*(1+.35*(1+np.cos(a))/2)*(1.16 if (i % (n//4)) == 0 else 1); P += [mid+d*R+d*w*np.cos(b)+np.array([0, w*np.sin(b), 0]) for b in np.arange(m)*2*np.pi/m]
    return np.array(P), [[i*m+j, ((i+1) % n)*m+j, ((i+1) % n)*m+(j+1) % m, i*m+(j+1) % m] for i in range(n) for j in range(m)]

class Beacon:
    def __init__(self):
        mid = np.array([0, 0, 1.12]); parts = [("foot", *turned([(.001, .10), (.16, .10), (.24, .07), (.27, .03), (.27, -.03)][::-1])), ("lamp", *turned([(.185, .098), (.185, .112), (.150, .112), (.150, .098)][::-1])), ("stem", *turned([(.040, .72), (.040, .66), (.026, .60), (.026, .34), (.050, .28), (.034, .22), (.050, .16), (.090, .10)][::-1], 12)), ("neck", *turned([(.034, .88), (.060, .84), (.060, .80), (.030, .74)][::-1], 14)), ("ring", *hoop(mid, .27, .034)),
            ("bell", *turned([(.001, 0), (.030, -.004), (.050, -.030), (.056, -.080), (.074, -.125), (.092, -.150), (.082, -.154)][::-1], 18)), ("tongue", *turned([(.001, -.135), (.024, -.150), (.030, -.175), (.018, -.200), (.001, -.205)][::-1], 10))]
        for k in range(4): a = k*np.pi/2; d = np.array([np.sin(a), 0, -np.cos(a)]); parts += [(f"eye{k}{s}", mid+d*.27+(q*[1, 1, .55])[:, [0, 2, 1]]*[1, s, 1]+[0, s*.040, 0], f) for s in (1, -1) for q, f in [turned([(.026, 0), (.018, .014), (.001, .018)], 8)]] if k else []
        P, F, C, G, B = [], [], [], [], []; at = 0
        for name, p, f in parts:
            glow = name.startswith(("lamp", "tongue", "eye")); p = np.asarray(p, float); hung = name in ("bell", "tongue"); p = p+HANG if hung else p; n = p-p.mean(0); n /= np.linalg.norm(n, axis=1, keepdims=True).clip(1e-6); light = np.clip(.62+.35*n[:, 2]+.25*(p[:, 2]/HIGH), .25, 1.25)[:, None]
            F += [[i+at for i in q] for q in f]; at += len(p); P.append(p); G.append(np.full(len(p), 1. if glow else 0.)); B.append(np.full(len(p), hung)); C.append(np.zeros((len(p), 3)) if glow else np.array([.46, .205, .050])*light*(.45 if name == "stem" else 1.)+(0 if name != "bell" else .02))
        self.P, self.F, self.G, self.hung = np.concatenate(P), F, np.concatenate(G), np.concatenate(B); self.base = np.concatenate(C); self.triangles = sum(len(f)-2 for f in F)
    def colours(self, foe=False): return np.where(self.G[:, None] > 0, RED if foe else JADE, self.base).clip(0, 1)
    def rise(self, t, stands, used=None):
        """The points at tick t since it came. stands: ticks it stays. used: the tick at which she took it, if she did. Before it comes nothing is seen: only the server says where it stands."""
        x = np.clip((t+.6)/UP, 0, 3); up = (1-np.exp(-4.5*x)*np.cos(4.2*x)) if t > -.6 else 0.; end, way = (used, USED) if used is not None and used < stands else (stands, DOWN); gone = np.clip((t-end)/way, 0, 1); up *= 1-gone**1.5; turn = np.radians(200*np.exp(-2.2*x)*(x < 3)+260*gone)
        swing = np.radians(20*np.exp(-max(t, 0)/26)*np.sin(max(t, 0)*.62)+3*np.sin(t*.21)); P = self.P.copy(); q = P[self.hung]-HANG; P[self.hung] = HANG+np.column_stack([q[:, 0]*np.cos(swing)-q[:, 2]*np.sin(swing), q[:, 1], q[:, 0]*np.sin(swing)+q[:, 2]*np.cos(swing)])
        X = np.column_stack([P[:, 0]*np.cos(turn)-P[:, 1]*np.sin(turn), P[:, 0]*np.sin(turn)+P[:, 1]*np.cos(turn), P[:, 2]-(1-up)*(HIGH+.06)]); X[:, 2] = np.maximum(X[:, 2], -.03); return X
    def world(self, t, stands, place, used=None): return np.asarray(place)+self.rise(t, stands, used)

if __name__ == "__main__":
    W = Beacon(); out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    (out/"beacon.obj").write_text("# Mira's beacon, made by Tools/effects/mira/beacon.py\n"+"".join("v %.4f %.4f %.4f %.3f %.3f %.3f\n" % (*p, *c) for p, c in zip(W.P, W.colours()))+"".join("f "+" ".join(str(i+1) for i in f)+"\n" for f in W.F)); print("beacon.obj", W.triangles, "triangles")

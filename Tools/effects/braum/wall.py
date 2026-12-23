#!/usr/bin/env python3
"""Rampart's wall: hewn blocks in two courses and a row of teeth, a gate stone in the middle with his mark. One mesh, about 8,700 triangles.
  python3 Tools/effects/braum/wall.py OUT      writes wall.obj, standing, with a colour on each point (r g b after x y z)
It stands on exactly what the rules block, so its length and width come from them. In the picture x runs along the wall, y is the way he aims, z up.
Every block moves by itself: rise() gives the points at any tick. What is under the ground is laid flat 3 cm below it."""
import sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"characters"))
from factory.shapes import block, noise, normals

HIGH = 1.30                                       # metres, teeth included. It hides 0.9 m of ground behind it from our camera, less than half a hero
STIR, UP, DOWN = 7., 2.5, 5.                      # ticks: the stones stir before, are all up after, and are gone after the end

class Wall:
    def __init__(self, length, width, seed=7):
        g = np.random.default_rng(seed); P, F, C, B, G = [], [], [], [], []; self.at, self.top = [], []; self.length, self.width = length, width; L = length/2
        def stone(u0, u1, z0, z1, deep, tone=1.):
            size = np.array([u1-u0, deep, z1-z0]); p, f = block(size, (0, 0, 0), (1, 1), .13, None, 1); p = np.asarray(p, float); k = len(self.at); n = normals(p, f); rough = noise(p*3.4+k*1.7, 5, 3); bite = np.clip(noise(p*5.5+k*.9, 8, 2)-.45, 0, 1)
            p = np.clip(p + n*(.034*rough-.026-.11*bite)[:, None], -size/2, size/2); mid = np.array([(u0+u1)/2, 0, (z0+z1)/2]); q = p+mid; n = normals(q, f); near = np.sort(np.abs(p)/(size/2), 1)[:, 1]
            shade = .085*tone*(1+.40*noise(q*6, 9, 3)+.22*noise(q*17, 10, 2))*(.55+.45*np.clip(q[:, 2]/.8, 0, 1)); shade = shade*(1-.55*np.clip((near-.80)/.20, 0, 1)*(n[:, 2] < .3))+.13*np.clip((near-.62)/.25, 0, 1)*(n[:, 2] > .25)*(1-bite*2).clip(0)          # dark in the joints, worn pale on the upper edges
            c = shade.clip(.012, .34)[:, None]*np.array([.94, .98, 1.05]); moss = (np.clip(noise(q*2.3, 31, 2)*1.6-.50, 0, 1)*(.35+.65*(n[:, 2] > .4)))[:, None]*.6; c = c*(1-moss)+moss*c.mean(1, keepdims=True)*np.array([.62, 1.15, .42])
            F.extend([[i+sum(len(x) for x in P) for i in q_] for q_ in f]); P.append(q); C.append(c); G.append(np.zeros(len(q))); B.append(np.full(len(q), k)); self.at.append((mid, g.uniform(-1, 1, 3))); self.top.append(z1)
        def light(q, f): F.extend([[i+sum(len(x) for x in P) for i in q_] for q_ in f]); P.append(q); C.append(np.tile([.10, .62, 1.], (len(q), 1))); G.append(np.ones(len(q))); B.append(np.full(len(q), self.gate))
        def course(z0, z1, count, shift, deep, skip=None):
            cut = np.linspace(-L, L, count+1); cut[1:-1] += g.uniform(-.09, .09, count-1)+shift; cut[1:-1] = np.clip(cut[1:-1], -L+.16, L-.16)
            for a, b in zip(cut, cut[1:]):
                parts = [(a, b)] if not skip else [(x, y_) for x, y_ in ((a, min(b, -skip)), (max(a, skip), b)) if y_-x > .10]
                for x, y_ in parts: stone(x+.008, y_-.008, z0, z1-.010, deep-g.uniform(0, .05), g.uniform(.86, 1.10))
        w = width; gate = .44; course(0, .47, 7, .06, w, gate); course(.47, .90, 8, -.05, w-.05, gate)
        for u in np.linspace(-L+.27, L-.27, 7):
            if abs(u) > gate+.25: stone(u-.25, u+.25, .90, HIGH-.12+g.uniform(-.05, .05), w-.11, g.uniform(.95, 1.15))
        self.gate = len(self.at); stone(-gate+.005, gate-.005, 0, HIGH-.02, w, 1.16)
        for face in (-1, 1):                      # his mark on both faces, a strip of light in the stone: three bars under an arch
            a = np.linspace(-1.35, 1.35, 13); arch = np.array([(np.sin(x)*m, .70+np.cos(x)*m) for x in a for m in (.285, .355)]); strips = [arch]+[np.array([(u-w_, lo), (u+w_, lo), (u-w_, hi), (u+w_, hi)]) for u, lo, hi, w_ in ((-.17, .48, .80, .033), (0, .38, .85, .036), (.17, .48, .80, .033))]
            for x in strips: m = len(x)//2; f = [[2*i, 2*i+1, 2*i+3, 2*i+2] for i in range(m-1)]; light(np.column_stack([x[:, 0], np.full(len(x), face*(w/2+.006)), x[:, 1]]), f if face < 0 else [q[::-1] for q in f])
        self.P, self.C, self.G, self.B, self.F = np.concatenate(P), np.concatenate(C).clip(0, 1), np.concatenate(G), np.concatenate(B).astype(int), F; self.triangles = sum(len(f)-2 for f in F); self.mid = np.array([m for m, _ in self.at]); self.top = np.array(self.top); self.own = np.array([r for _, r in self.at])
    def height(self, t, stands):
        """How far each block is out of the ground, 0 to 1 and a little over. t: ticks since the wall came, by the rules. stands: ticks it stays."""
        far = np.abs(self.mid[:, 0])/(self.length/2); own = self.own[:, 0]*.5+.5
        stir = np.clip((t+STIR)/STIR, 0, 1)**2*(.07+.10*own)+.02*np.sin(t*5+own*9)*(t < 0)*(t > -STIR); x = (t+1.0-.35*far-.3*own)/(UP-.6); jump = np.where(x > 0, 1-np.exp(-4.2*np.clip(x, 0, 9))*np.cos(4.4*np.clip(x, 0, 9)), 0); up = np.maximum(np.clip(stir, 0, 1), jump)
        late = np.maximum(t-stands-.8*own, 0); return np.where(late > 0, np.clip(1-(late/(DOWN-1))**1.4, 0, 1), up)*(t > -STIR)
    def rise(self, t, stands):
        """The points at tick t, before they are put where he aimed."""
        h = self.height(t, stands); fall = np.clip((t-stands)/DOWN, 0, 1); move = np.zeros((len(self.at), 3)); move[:, 2] = -(1-h)*(self.top+.04)-.25*fall; tip = np.radians(self.own[:, 1:]*(9*(1-np.clip(h, 0, 1))*(h > 0)+22*fall)[:, None]); Q = self.P-self.mid[self.B]; a, b = tip[self.B].T
        Q = np.column_stack([Q[:, 0]-b*Q[:, 2], Q[:, 1]-a*Q[:, 2], Q[:, 2]+a*Q[:, 1]+b*Q[:, 0]]); X = Q+self.mid[self.B]+move[self.B]; X[:, 2] = np.maximum(X[:, 2], -.03); return X
    def world(self, t, stands, place, face): a = np.radians(face); X = self.rise(t, stands); r, f = np.array([np.cos(a), np.sin(a), 0]), np.array([-np.sin(a), np.cos(a), 0]); return np.asarray(place)+X[:, :1]*r+X[:, 1:2]*f+X[:, 2:]*[0, 0, 1]

def rules():
    sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"animation/braum")); import motion; return motion.RULES
if __name__ == "__main__":
    R = rules(); W = Wall(R["wall_long"], R["wall_wide"]); out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    (out/"wall.obj").write_text("# Braum's Rampart, made by Tools/effects/braum/wall.py\n"+"".join("v %.4f %.4f %.4f %.3f %.3f %.3f\n" % (*p, *c) for p, c in zip(W.P, W.C))+"".join("f "+" ".join(str(i+1) for i in f)+"\n" for f in W.F)); print("wall.obj", W.triangles, "triangles,", len(W.at), "blocks")

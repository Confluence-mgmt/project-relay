"""Plays Braum's table over drawn pictures. The reference for what Unity must show. It is Jinwoo's player (../stagecraft.py) with a ribbon behind a
blade instead of behind a fist, ticks that hang on the rules, and places that belong to the wall."""
import sys, tomllib
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parent)]
import stagecraft as G
from stagecraft import EYE, FW, v

def table(rules, text=None):
    """braum.toml with every tick and size worked out from the rules."""
    T = tomllib.loads(text or (HERE/"braum.toml").read_text()); base = dict(rules, wall_end=rules["wall"]+rules["wall_ticks"])
    for name, rows in T.items():
        if not isinstance(rows, list): continue
        for r in rows:
            if "on" in r: r["at"] = r["at"]+base[r["on"]]
            if "until" in r: r["life"] = base[r["until"]]-r["at"]
            if r.get("unit") == "sweep": r["size"] = [x*rules["sweep_reach"] for x in r["size"]]
    T["trail"]["moves"] = [[m, base[on]+a, base[on]+b] for m, on, a, b in T["trail"]["moves"]]; return T

class Show(G.Show):
    """edge(t): the two ends of the blade in the world, on the haft and at the edge. root(t), bone(name, t): where he and his bones are."""
    def __init__(self, sheets, rules, root, bone, edge): self.s = G.Sheets(sheets); self.root, self.bone, self.edge = root, bone, edge; self.t = table(rules); self.rows, self.flames, self.dazes, self.cuts = [], [], [], []
    def play(self, name, t0, face, place=None):
        for i, r in enumerate(self.t.get(name, [])):
            at = place
            if place is not None: x, y, z = r.get("place", (0, 0, 0)); fw = FW(face); at = np.asarray(place, float)+np.cross(fw, v(0, 0, 1))*x+fw*(y-r.get("back", 0))+v(0, 0, z); r = {k: q for k, q in r.items() if k != "place"}
            if at is not None and r.get("plane") == "ground": at[2] = .02
            self.rows.append((t0+r["at"], r, face+r.get("turn", 0), at, i+int(t0*7)))
        self.cuts += [(t0+a, t0+b) for m, a, b in self.t["trail"]["moves"] if m == name]
    def blade(self, cv, t):
        """The ribbon. It lies between the haft and the edge, on the way the blade really came."""
        T = self.t["trail"]; tex = self.s.at("trail", 0)
        for a, b in self.cuts:
            late = max(0., (t-b)/T["after"]); lo, hi = max(a, min(t, b)-T["life"]*(1-late)), min(t, b)
            if t <= a or late >= 1 or hi-lo < .15: continue
            n = 22; E = np.array([self.edge(x) for x in np.linspace(lo, hi, n)]); w = np.linspace(0, 1, n); P = E.mean(1); px = np.array([cv.px(p) for p in P]); d = np.gradient(px, axis=0); m = np.column_stack([-d[:, 1], d[:, 0]]); m /= np.maximum(np.linalg.norm(m, axis=1), 1e-3)[:, None]; half = np.array([cv.px(x[1])-cv.px(x[0]) for x in E])/2/cv.k
            wide = np.abs((half*m).sum(1)).clip(.05); outer = (half*m).sum(1)[n//2:].mean() > 0; tx = tex if outer else tex[::-1]; cv.ribbon(tx, P, wide*(.35+.65*w**.7), np.clip(w*1.5, 0, 1)*(1-late**2)*min(1, np.linalg.norm(np.diff(P, axis=0), axis=1).sum()*1.5))
    def shot(self, cv, t, t0, t1, a, b):
        """Somebody else's shot, for the film."""
        if t0 <= t <= t1: u = G.unit(b-a); u2 = G.unit(u-EYE*(u @ EYE)); cv.quad(self.s.at("shot", (t/30*2) % 1, True), a+(b-a)*(t-t0)/(t1-t0)-u2*.55, u2*1.5, np.cross(EYE, u2)*.62)

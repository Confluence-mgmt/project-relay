"""Plays Mira's table over drawn pictures. The reference for what Unity must show. It is Jinwoo's player (../stagecraft.py) with ticks that hang on the rules, a ribbon behind the
ring of a staff, shots that fly at the speed of the rules, and two sides: her own sees help, the other danger."""
import sys, tomllib
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parent)]
import stagecraft as G
from stagecraft import EYE, FW, v
import pictures

def table(rules, text=None):
    """mira.toml with every tick and size worked out from the rules. A row with "every" becomes one row for each beat."""
    T = tomllib.loads(text or (HERE/"mira.toml").read_text()); beat = rules["field_every"]; base = dict(rules, field_end=rules["field"]+beat*rules["field_beats"]); unit = dict(field=rules["field_r"]*2/pictures.EDGE, bolt=rules["bolt_wide"])
    for name, rows in T.items():
        if not isinstance(rows, list): continue
        new = []
        for r in rows:
            if "on" in r: r["at"] = r["at"]+base[r["on"]]
            if "until" in r: r["life"] = base[r["until"]]-r["at"]
            if "unit" in r: r["size"] = [x*unit[r["unit"]] for x in r["size"]]
            if r.get("loop") == "beat": r["fps"] = pictures.SHEETS[r["sheet"]][1]/(beat/30)
            new += [dict(r, at=r["at"]+rules["field"]+beat*(k+1)) for k in range(rules["field_beats"])] if "every" in r else [r]
        T[name] = new
    for s in T["shots"].values(): s["size"] = [x*unit[s["unit"]] if "unit" in s else x for x in s["size"]]
    T["trail"]["moves"] = [[m, base[on]+a, base[on]+b] for m, on, a, b in T["trail"]["moves"]]; return T

class Show(G.Show):
    """root(t), bone(name, t): where she and her bones are. ring(t): middle of the ring of her staff, which way it looks, and its near and far side. foe: seen by the other side."""
    def __init__(self, sheets, rules, root, bone, ring, foe=False):
        self.s = G.Sheets(sheets); self.root, self.bone, self.ring = root, bone, ring; self.rules, self.foe = rules, foe; self.t = table(rules); self.rows, self.flames, self.dazes, self.cuts, self.held = [], [], [], [], []
    def seen(self, r, own): return r.get("side") in (None, "foe" if self.foe else "friend") or r.get("side") == "own" and own and not self.foe
    def play(self, name, t0, face, place=None, taken=None, own=True):
        """place: a spot on the ground or in the air instead of her. taken: the tick at which she used the beacon."""
        for i, r in enumerate(self.t.get(name, [])):
            if not self.seen(r, own): continue
            if self.foe and r.get("sheet")+"_foe" in pictures.SHEETS and "side" not in r and name not in ("w", "w_hit", "w_mend", "pulse_heal", "field_heal"): r = dict(r, sheet=r["sheet"]+"_foe")
            at = place
            if at is not None: at = np.array(at, float); at[2] = .02 if r["plane"] == "ground" else at[2] if r["plane"] != "up" else 0.
            end = t0+r["at"]+r["life"]; stop = min(end, taken) if taken is not None and r.get("ends") == "taken" else end; row = (t0+r["at"], r, face, at, i+int(t0*7), stop)
            (self.held if r["plane"] == "ring" else self.rows).append(row)
        self.cuts += [(t0+a, t0+b) for m, a, b in self.t["trail"]["moves"] if m == name]
    def layer(self, cv, t, which):
        old = self.rows; self.rows = [x[:5] for x in old if t < x[5]]
        try: super().layer(cv, t, which)
        finally: self.rows = old
        if which == "over":
            for t0, r, *_ in self.held:              # stands in the ring of the staff and turns with it
                q = (t-t0)/r["life"]
                if 0 <= q < 1: mid, look, a, b = self.ring(t); w = a-b; w = w/np.linalg.norm(w); u = np.cross(look, w); cv.quad(self.s.at(r["sheet"], q), mid, u*r["size"][0], w*r["size"][1], .95)
    def blade(self, cv, t):
        """The ribbon of the ring: it lies between its near and its far side, on the way it really came."""
        T = self.t["trail"]; tex = self.s.at("trail", 0)
        for a, b in self.cuts:
            late = max(0., (t-b)/T["after"]); lo, hi = max(a, min(t, b)-T["life"]*(1-late)), min(t, b)
            if t <= a or late >= 1 or hi-lo < .15: continue
            n = 22; E = np.array([self.ring(x)[2:] for x in np.linspace(lo, hi, n)]); w = np.linspace(0, 1, n); P = E.mean(1); px = np.array([cv.px(p) for p in P]); d = np.gradient(px, axis=0); m = np.column_stack([-d[:, 1], d[:, 0]]); m /= np.maximum(np.linalg.norm(m, axis=1), 1e-3)[:, None]
            half = np.array([cv.px(x[1])-cv.px(x[0]) for x in E])/2/cv.k; wide = np.abs((half*m).sum(1)).clip(.06); cv.ribbon(tex, P, wide*(.35+.65*w**.7), np.clip(w*1.5, 0, 1)*(1-late**2)*.8*min(1, np.linalg.norm(np.diff(P, axis=0), axis=1).sum()*1.5))
    def fly(self, cv, t, kind, t0, a, b, speed):
        """A shot on its way from a to b. Its light on the ground goes with it, so that everybody sees how far it is."""
        way = b-a; far = np.linalg.norm(way); u = way/far; gone = (t-t0)/30*speed
        if not 0 <= gone <= far: return
        S = self.t["shots"][kind]; name = S["sheet"]+("_foe" if self.foe and kind != "shot" else ""); L, H = S["size"]; tex = self.s.at(name, (t/30*S["fps"]/self.s.note[name]["frames"]) % 1, True); nose = a+u*gone; f = G.unit(u-EYE*(u @ EYE)); long = min(L, gone+.45*L); show = min(1, .5+gone)
        side = np.cross(EYE, f); ground = nose*[1, 1, 0]+[0, 0, .02]
        if kind == "pulse": cv.quad(self.s.at("shine", 0), ground-u*L*.2, u*L*1.1, np.cross(v(0, 0, 1), u)*H*1.5, .55)
        cv.quad(tex, nose+f*S["nose"]*L-f*long/2, f*long, side*H, show)
    def leap(self, cv, t, t0, a, b):
        """The second press of E: a line between the two places, gone in five ticks."""
        q = (t-t0)/5
        if 0 <= q < 1: d = (b-a)*[1, 1, 0]; cv.quad(self.s.at("thread", q), (a+b)/2+v(0, 0, .55), d, np.cross(EYE, G.unit(d))*.42, .9)

#!/usr/bin/env python3
"""The fire dragon of Jinwoo's R: a sculpted head with open jaw, antlers and whiskers, a scaled body with forelegs, back blades and a burning mane.
  python3 Tools/effects/dragon.py OUT       writes dragon.obj (stretched out along +x, metres, vertex colour = heat) for Unity
Everything is numbers. The body follows the way its head has flown, so it coils where the way coils. Colour is heat: edges and ridges burn, hollows are dark."""
import sys
from functools import lru_cache
from pathlib import Path
import numpy as np
import sheets

LENGTH, RADIUS = 8.6, .34          # metres of body behind the head, and its thickness
E = np.array([0, -np.cos(np.radians(55)), np.sin(np.radians(55))]); LIGHT = np.array([-.52, -.30, .80])
def unit(a): return a/np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)
def smin(a, b, k): h = np.clip(.5+.5*(b-a)/k, 0, 1); return b*(1-h)+a*h-k*h*(1-h)


def skin(s):
    """The surface where s is 0, as points and triangles: one point in every cell the surface goes through, in the middle of where it cuts the cell's edges."""
    inside = s < 0; C = tuple(np.array(s.shape)-1); at = np.zeros((*C, 3)); cuts = np.zeros(C); I = np.stack(np.meshgrid(*[np.arange(c) for c in C], indexing="ij"), -1)
    cell = lambda a, o: a[o[0]:o[0]+C[0], o[1]:o[1]+C[1], o[2]:o[2]+C[2]]
    for ax in range(3):
        for i in (0, 1):
            for j in (0, 1):
                o = np.insert([i, j], ax, 0); e = o.copy(); e[ax] = 1; a, b = cell(s, o), cell(s, e); c = (a < 0) != (b < 0); q = np.where(c, a/np.where(c, a-b, 1), 0); spot = np.broadcast_to(o.astype(float), (*C, 3)).copy(); spot[..., ax] += q; at += spot*c[..., None]; cuts += c
    on = cuts > 0; P = (I+at/np.maximum(cuts, 1)[..., None])[on]; name = np.full(C, -1); name[on] = np.arange(len(P)); F = []
    for ax in range(3):
        u, w = (ax+1) % 3, (ax+2) % 3; lo = [slice(None)]*3; hi = [slice(None)]*3; lo[ax], hi[ax] = slice(0, -1), slice(1, None); G = np.argwhere(inside[tuple(lo)] != inside[tuple(hi)]); G = G[(G[:, u] > 0) & (G[:, w] > 0) & (G[:, u] < C[u]) & (G[:, w] < C[w])]
        def n(du, dw): H = G.copy(); H[:, u] -= du; H[:, w] -= dw; return name[H[:, 0], H[:, 1], H[:, 2]]
        a, b, c, d = n(1, 1), n(0, 1), n(0, 0), n(1, 0); out = inside[G[:, 0], G[:, 1], G[:, 2]][:, None]; F += [np.where(out, np.stack(x, -1), np.stack(x[::-1], -1)) for x in ((a, b, c), (a, c, d))]
    return P, np.concatenate(F)


@lru_cache(None)
def head(step=.016):
    """The sculpt: round shapes melted together, hollows cut out. Points, faces, how much each point sticks out."""
    lo, hi = np.array([-1.45, -.92, -.66]), np.array([1.16, .92, 1.06]); g = [np.arange(a, b, step) for a, b in zip(lo, hi)]; X, Y, Z = np.meshgrid(*g, indexing="ij"); Y = np.abs(Y)          # left and right alike
    def ball(c, r): return (np.sqrt(((X-c[0])/r[0])**2+((Y-c[1])/r[1])**2+((Z-c[2])/r[2])**2)-1)*min(r)
    def rod(a, b, ra, rb):
        a, b = np.array(a, float), np.array(b, float); d = b-a; q = np.clip(((X-a[0])*d[0]+(Y-a[1])*d[1]+(Z-a[2])*d[2])/(d@d), 0, 1); return np.sqrt((X-a[0]-q*d[0])**2+(Y-a[1]-q*d[1])**2+(Z-a[2]-q*d[2])**2)-(ra+(rb-ra)*q)
    s = ball((-.12, 0, .06), (.40, .30, .26)); s = smin(s, rod((.10, 0, .08), (.72, 0, .02), .205, .125), .10); s = smin(s, ball((.80, 0, .0), (.17, .165, .105)), .06); s = smin(s, ball((.80, .095, .085), (.095, .062, .058)), .035)          # skull, muzzle, nose
    s = smin(s, rod((.30, .13, .235), (-.16, .27, .30), .060, .085), .05); s = smin(s, rod((-.16, .27, .30), (-.42, .37, .36), .080, .012), .04); s = smin(s, ball((-.10, .24, -.06), (.24, .15, .17)), .07); s = smin(s, rod((.22, .05, .24), (.70, .035, .13), .045, .028), .04)          # brow, spike, cheek, bridge
    s = np.maximum(s, -smin(ball((.205, .205, .150), (.105, .070, .060)), ball((.30, .20, .13), (.08, .05, .035)), .03)); s = np.maximum(s, -ball((.885, .080, .075), (.035, .026, .028)))          # eye and nostril
    mouth = np.maximum(np.maximum(-(Z+.055+.10*(X-.1)*0), X*0+(Z+.075)), .0); s = np.maximum(s, -np.maximum(np.maximum(Z-(-.070+.012*np.sin(X*14)), -(Z+.30)), .02-X))          # open under the muzzle
    jaw = smin(rod((-.12, .10, -.16), (.30, .13, -.33), .10, .075), rod((.30, .12, -.33), (.70, .045, -.45), .078, .058), .05); jaw = smin(jaw, rod((.05, 0, -.30), (.64, 0, -.46), .08, .055), .06); jaw = smin(jaw, rod((.62, .0, -.49), (.55, 0, -.62), .045, .008), .04); s = smin(s, jaw, .035)
    for a, b, r in (((.72, .10, -.06), (.735, .098, -.23), .030), ((.58, .115, -.06), (.585, .112, -.155), .020), ((.45, .125, -.06), (.452, .12, -.145), .019), ((.32, .135, -.06), (.32, .13, -.135), .018), ((.66, .068, -.42), (.69, .075, -.26), .026), ((.52, .09, -.38), (.53, .095, -.29), .018), ((.40, .11, -.35), (.41, .115, -.27), .017)): s = np.minimum(s, rod(a, b, r, .003))
    horn = [((-.10, .15, .27), (-.40, .30, .52), .070, .056), ((-.40, .30, .52), (-.82, .44, .66), .056, .042), ((-.82, .44, .66), (-1.30, .46, .62), .042, .006), ((-.44, .32, .54), (-.40, .52, .84), .042, .005), ((-.80, .43, .655), (-.92, .66, .90), .036, .005)]; k = np.minimum.reduce([rod(*h) for h in horn]); s = smin(s, k, .025)
    s = smin(s, rod((-.28, .28, .16), (-.62, .60, .22), .075, .008), .04)          # ear
    P, F = skin(s); P = P*step+lo; nb = np.zeros_like(P); c = np.zeros(len(P))
    Q = P.copy()
    for _ in range(9):          # what sticks out of its smoothed self is a ridge
        nb[:] = 0; c[:] = 0
        for a, b in ((0, 1), (1, 2), (2, 0)): np.add.at(nb, F[:, a], Q[F[:, b]]); np.add.at(nb, F[:, b], Q[F[:, a]]); np.add.at(c, F[:, a], 1); np.add.at(c, F[:, b], 1)
        Q = nb/np.maximum(c, 1)[:, None]
    n = normals(P, F); return P, F, np.clip(((P-Q)*n).sum(1)/.012, -1, 1)
def normals(P, F): f = np.cross(P[F[:, 1]]-P[F[:, 0]], P[F[:, 2]]-P[F[:, 0]]); n = np.zeros_like(P); [np.add.at(n, F[:, i], f) for i in range(3)]; return unit(n)
def grid(m, n, close=True): i, j = np.meshgrid(np.arange(m-1), np.arange(n if close else n-1), indexing="ij"); a, b = i*n+j, i*n+(j+1) % n; return np.concatenate([np.stack([a, b, b+n], -1).reshape(-1, 3), np.stack([a, b+n, a+n], -1).reshape(-1, 3)])


class Way:
    """The way of the head: points in the world, and how far along it each tick is. The body lies on the piece it has already flown."""
    def __init__(self, points, up=None): self.p = np.array(points, float); d = np.linalg.norm(np.diff(self.p, axis=0), axis=1); self.s = np.concatenate([[0], np.cumsum(d)]); self.long = self.s[-1]
    def at(self, s): s = np.clip(s, 0, self.long); return np.stack([np.interp(s, self.s, self.p[:, i]) for i in range(3)], -1)
    def frame(self, s):
        """Ahead, left and up at a place. Up leans outwards in a coil, as an animal does."""
        a = unit(self.at(s+.12)-self.at(s-.12)+1e-9); bend = self.at(s+.35)+self.at(s-.35)-2*self.at(s); u = np.array([0, 0, 1.])-bend*1.6; left = unit(np.cross(u, a)); return a, left, np.cross(a, left)


def heat(N, out, extra): """Light from above, a burning rim, bright ridges, dark hollows."""; face = np.abs(N@E); lit = np.clip(N@unit(LIGHT), 0, 1); return .13+.36*lit**1.8+.62*(1-face)**2.0+.36*np.clip(out, 0, 1)-.24*np.clip(-out, 0, 1)+extra
def colour(h): return np.stack([np.interp(np.clip(h, 0, 1), sheets.STOPS, sheets.RAMP[:, i]) for i in range(3)], -1)


BIG = 1.28          # the head is larger than nature has it, or it is lost from above
def build(way, tip, t, grow=1., wave=1.):
    """The whole dragon with its nose at `tip` metres along its way at time t (ticks). Points, faces, colour with alpha. The number of points never changes."""
    parts = []; tip = min(tip, way.long); neck = tip-1.55*grow; L = max(.05, min(LENGTH*grow, neck)); swing = lambda s: np.minimum(1, np.maximum(0, neck-s)/1.2)*wave
    def place(s): """Middle of the body, with a snake's wave that grows towards the tail."""; a, l, u = way.frame(s); q = swing(s)[..., None]; w = (neck-s)*1.75-t*.42; return way.at(s)+l*(np.sin(w)[..., None]*.30*q)+u*(np.cos(w*.8)[..., None]*.10*q), a, l, u
    # head
    P, F, out = head(); a, l, u = way.frame(np.array(neck+.75*grow)); c = way.at(np.array(neck+.42*grow)); nod = .10*np.sin(t*.5); a2 = a*np.cos(nod)+u*np.sin(nod); u2 = u*np.cos(nod)-a*np.sin(nod); R = np.stack([a2, l, u2]); W = (P*grow*BIG)@R+c; N = normals(P, F)@R; flow = sheets.N1(P[:, 0]*.7+t*.05, P[:, 1]*.8+P[:, 2]*.6)-.5
    inside = ((P[:, 0] > .0) & (P[:, 0] < .74) & (P[:, 2] < -.05) & (P[:, 2] > -.42) & (np.abs(P[:, 1]) < .13))*np.clip(1.2-P[:, 0], .3, 1); tooth = (np.abs(P[:, 2]+.17) < .10)*(np.abs(np.abs(P[:, 1])-.105) < .035)*(P[:, 0] > .28)*.40; antler = np.clip((-P[:, 0]-.10)/.5, 0, 1)*(P[:, 2] > .36)*.40
    h = heat(N, out, flow*.22+inside*.50+tooth+antler); parts.append((W, F, np.column_stack([colour(h), np.ones(len(h))])))
    for s in (1, -1):          # eyes: white hot
        th, ph = np.meshgrid(np.linspace(0, np.pi, 9), np.linspace(0, 2*np.pi, 14, endpoint=False), indexing="ij"); e = np.stack([.215+.078*np.sin(th)*np.cos(ph), s*(.205+.040*np.sin(th)*np.sin(ph)), .150+.040*np.cos(th)], -1).reshape(-1, 3); parts.append(((e*grow*BIG)@R+c, grid(9, 14), np.tile([1., 1., .93, 1.], (len(e), 1))))
    # body: a tube with scales, a pale belly
    m, n = 460, 44; q = np.linspace(0, 1, m); s = neck+.18*grow-q*L; C, A, Lf, U = place(s); r = RADIUS*grow*np.interp(q, [0, .06, .30, .62, .86, 1], [.80, .92, 1.06, .74, .34, .03]); th = np.arange(n)/n*2*np.pi; S, T = np.meshgrid(q*L, th, indexing="ij"); belly = np.clip(-np.sin(T)*1.6-.55, 0, 1)
    row = S/(.120*grow); odd = np.floor(row) % 2; ang = (T/(2*np.pi)*13+odd*.5) % 1-.5; along = row % 1; scale = np.clip(1.15-np.sqrt((ang*1.9)**2+(1-along)**2*.95), 0, 1)*(1-belly)+belly*(np.abs((S/(.10*grow)) % 1-.5)*1.4); bump = scale*.16; Rr = r[:, None]*(1+bump*np.interp(q, [0, .9, 1], [1, 1, 0])[:, None])
    W = C[:, None]+Lf[:, None]*(np.cos(T)*Rr*1.04)[..., None]+U[:, None]*(np.sin(T)*Rr*.96)[..., None]; W = W.reshape(-1, 3); F = grid(m, n)[:, ::-1]; N = normals(W, F); N = N*np.sign((N*(W-np.repeat(C, n, 0))).sum(1))[:, None]
    flow = sheets.N2(S/3.2+t*.045, T/(2*np.pi))-.5; h = heat(N, ((scale-.42)*1.7).ravel(), (flow*.34).ravel()+(belly*.16).ravel()-.10*np.repeat(q, n)); al = np.repeat(np.interp(q, [0, .80, 1], [1, 1, .0]), n)*(1 if L > .15 else 0); parts.append((W, F, np.column_stack([colour(h), al])))
    # blades of fire: along the back, and the mane behind the skull. Thin at the tip, where they fade
    def blade(root, d, side, long, wide, seed, hot):
        k = 9; f = np.linspace(0, 1, k)[:, None]; lick = np.sin(t*.9+seed*2.4+f*4)*.16*f; mid = root+d*long*f+side*(lick*long); w = wide*(1-f)**.75*np.sqrt(np.minimum(1, f*6+.35)); b = np.cross(d, E); b = unit(b+1e-9); W = np.concatenate([mid-b*w, mid, mid+b*w]); i = np.arange(k-1); F = np.concatenate([np.stack([i+a*k, i+1+a*k, i+1+(a+1)*k], -1) for a in (0, 1)]+[np.stack([i+a*k, i+1+(a+1)*k, i+(a+1)*k], -1) for a in (0, 1)])
        c = np.concatenate([hot*.50-.30*f, hot-.40*f, hot*.50-.30*f])[:, 0]; al = np.clip(1.15-np.tile(f[:, 0], 3)**2.2*1.2, 0, 1); parts.append((W, F, np.column_stack([colour(c), al*(1 if L > .15 else 0)])))
    for i in range(50):
        q0 = (i+.5)/50; s0 = np.array(neck-q0*L); C0, A0, L0, U0 = place(s0); r0 = RADIUS*grow*np.interp(q0, [0, .3, .62, .86, 1], [.9, 1.06, .74, .34, .03]); blade(C0+U0*r0*.80, unit(U0*.85-A0*.95+L0*.18*(-1)**i), L0, (.40+.20*np.sin(i*1.7+t*.5))*grow*np.interp(q0, [0, .3, 1], [1.2, 1.1, .45]), .085*grow*np.interp(q0, [0, 1], [1.2, .5]), i, .82)
    ring = np.random.default_rng(3)
    for i in range(66):
        g = ring.uniform(-.35, np.pi+.35); back = ring.uniform(.0, .55); L0, U0 = l*np.cos(g), u*np.sin(g); o = c-a*(.22+back)*grow+(L0+U0)*(.33+.06*ring.random())*grow; blade(o, unit(-a*1.15+(L0*.95+U0*.65)), l*(1 if i % 2 else -1), ring.uniform(.70, 1.35)*grow, ring.uniform(.07, .12)*grow, i*1.3, ring.uniform(.62, 1.0))
    # whiskers and beard
    for s0 in (1, -1):
        k = 26; f = np.linspace(0, 1, k); o = c+(np.array([.78, s0*.14, .02])*grow*BIG)@R; wv = np.sin(t*.55-f*5+s0)*.16*f; mid = o+(l*s0)[None]*((np.sin(f*2.2)*.62)*grow)[:, None]-a[None]*((f**1.5*1.25)*grow)[:, None]+u[None]*((.10+wv)*f*grow*2)[:, None]; w = (.026*(1-f)+.004)*grow; b = unit(np.cross(np.gradient(mid, axis=0), E)); W = np.concatenate([mid-b*w[:, None], mid+b*w[:, None]]); i = np.arange(k-1); F = np.concatenate([np.stack([i, i+1, i+1+k], -1), np.stack([i, i+1+k, i+k], -1)]); parts.append((W, F, np.column_stack([colour(np.tile(.98-.3*f, 2)), np.tile(np.clip(1.2-f, 0, 1), 2)])))
    # forelegs, spread to the sides, claws ahead: one bent tube for the leg, four claws
    def limb(points, radii, hot, on):
        k, n0 = 18, 12; f = np.linspace(0, 1, k); g = np.linspace(0, 1, len(points)); pts = np.array(points); mid = np.stack([np.interp(f, g, pts[:, i]) for i in range(3)], -1); mid[1:-1] = (np.roll(mid, 1, 0)+2*mid+np.roll(mid, -1, 0))[1:-1]/4; mid[1:-1] = (np.roll(mid, 1, 0)+2*mid+np.roll(mid, -1, 0))[1:-1]/4
        d = unit(np.gradient(mid, axis=0)); x = unit(np.cross(d, u)+1e-9); y = np.cross(d, x); z = np.arange(n0)/n0*2*np.pi; rr = np.interp(f, np.linspace(0, 1, len(radii)), radii)*(1+.10*np.cos(f*np.pi*14)*(radii[0] > .08)); W = (mid[:, None]+(x[:, None]*np.cos(z)[None, :, None]+y[:, None]*np.sin(z)[None, :, None])*rr[:, None, None]).reshape(-1, 3); N = unit(W-np.repeat(mid, n0, 0)); parts.append((W, grid(k, n0), np.column_stack([colour(heat(N, np.repeat(np.cos(f*np.pi*14), n0)*.6, hot)), np.full(len(W), on)])))
    for s0 in (1, -1):
        at = np.array(neck-1.10*grow); C0, A0, L0, U0 = place(at); st = np.sin(t*.42+s0*1.2)*.20; on = 1. if L > 1.2*grow else 0.; hip, knee, wrist = C0+L0*s0*.16*grow, C0+(L0*s0*.72-A0*.26+U0*.05)*grow, C0+(L0*s0*.80+A0*(.34+st)-U0*.12)*grow; limb([hip, (hip+knee)/2, knee, (knee+wrist)/2, wrist], np.array([.20, .18, .13, .105, .085])*grow, .04, on); limb([wrist-A0*.05*grow, wrist+A0*.10*grow], np.array([.09, .10])*grow, .10, on)
        for z in (-.75, -.25, .25, .80): d = A0*np.cos(z)+L0*s0*np.sin(z); limb([wrist+d*.05*grow, wrist+(d*.24+U0*.05)*grow, wrist+(d*.40-U0*.10)*grow], np.array([.050, .034, .003])*grow, .42, on)
    k = 0; P, F, C = [], [], []
    for p, f, c0 in parts: P.append(p); F.append(f+k); C.append(c0); k += len(p)
    P, C = np.concatenate(P), np.concatenate(C); C[:, 3] *= np.clip(P[:, 2]/.10, 0, 1); return P, np.concatenate(F), C          # what is still under the ground is not seen

if __name__ == "__main__":
    o = Path(sys.argv[1]); o.mkdir(parents=True, exist_ok=True); P, F, C = build(Way([(x, 0, 0) for x in np.linspace(0, 9, 90)]), 9., 0.); (o/"dragon.obj").write_text("\n".join(["# Project Relay, the fire dragon. Vertex colour = finished colour at rest"]+["v %.4f %.4f %.4f %.3f %.3f %.3f" % (*p, *c[:3]) for p, c in zip(P, C)]+["f %d %d %d" % tuple(f+1) for f in F])+"\n"); print("dragon", len(P), "points", len(F), "triangles in", o)

"""Models every item as a simple thing and draws it.   python items.py <folder> [size] [samples] [name ...]
x right, z up, the eye looks along +y. A thing fills about -1 to 1. Colours come from the painter of Tools/characters, so items and heroes belong together."""
import math, os, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]/"characters"))
import bpy, numpy as np
from factory import blender, paint, scene
from factory.shapes import block, join, lathe, noise, normals, rot, subdivide, sweep
A = np.array
paint.PAINTS |= {  # hollow, shade, body, light, rough, metal, edge, hollow, brush, wear
    "iron":   ((.004, .005, .010), (.022, .027, .040), (.075, .088, .115), (.46, .50, .58), .36, .6, 1.15, .6, .34, 1),
    "rust":   ((.018, .004, .002), (.100, .024, .008), (.330, .095, .025), (.90, .42, .14), .62, .3, 1.1, .6, .5, 1),
    "bronze": ((.030, .010, .004), (.130, .050, .014), (.400, .180, .045), (.95, .62, .26), .32, .55, 1., .6, .3, 1),
    "bone":   ((.090, .050, .030), (.30, .21, .13), (.68, .56, .39), (.98, .92, .76), .5, 0, .6, .6, .2, 0),
    "violet": ((.012, .004, .035), (.050, .016, .130), (.150, .055, .340), (.50, .30, .82), .8, 0, .7, .6, .25, 0),
    "azure":  ((.003, .010, .030), (.012, .045, .130), (.040, .140, .360), (.28, .55, .90), .8, 0, .7, .6, .25, 0),
    "green":  ((.004, .016, .006), (.018, .075, .024), (.060, .230, .060), (.42, .72, .25), .7, 0, .8, .6, .3, 0),
    "night":  ((.002, .002, .006), (.008, .008, .022), (.026, .028, .062), (.16, .20, .36), .8, 0, .8, .6, .2, 0),
    "paper":  ((.12, .07, .035), (.34, .24, .13), (.70, .56, .36), (.96, .88, .68), .9, 0, .5, .6, .2, 0),
    "ice":    ((.010, .060, .120), (.050, .220, .360), (.240, .560, .740), (.86, .98, 1.), .12, .1, 1., .3, .2, 0),
    "rock":   ((.010, .011, .014), (.038, .040, .046), (.110, .112, .118), (.36, .36, .35), .85, 0, 1., .7, .4, 0),
    "wood":   ((.016, .007, .004), (.070, .030, .014), (.200, .095, .040), (.50, .29, .14), .6, 0, .8, .6, .5, 0),
}
MATS = {}
def mat(k):
    if k in MATS: return MATS[k]
    if k.startswith(("glow", "gem")):      # glow:r,g,b,power   gem:r,g,b,power (a stone lit from within)
        kind, v = k.split(":"); r, g, b, p = [float(x) for x in v.split(",")]; p *= .38 if k.startswith("glow") else .16; m = bpy.data.materials.new(k); m.use_nodes = True; n = m.node_tree; s = n.nodes["Principled BSDF"]
        s.inputs["Base Color"].default_value = (r, g, b, 1); s.inputs["Roughness"].default_value = .08 if kind == "gem" else .5; s.inputs["Emission Color"].default_value = (r, g, b, 1); s.inputs["Emission Strength"].default_value = p
        if kind == "gem":
            f = n.nodes.new("ShaderNodeLayerWeight"); f.inputs[0].default_value = .35; q = n.nodes.new("ShaderNodeMapRange"); q.inputs[3].default_value = p*2.2; q.inputs[4].default_value = p*.15; n.links.new(f.outputs["Facing"], q.inputs[0]); n.links.new(q.outputs[0], s.inputs["Emission Strength"]); s.inputs["Coat Weight"].default_value = 1
        MATS[k] = m; return m
    MATS[k] = paint.material(k, (-1.1, 1.1))[0]; return MATS[k]
def add(P, F, m, tint=1., rough=0., flat=False, seed=1):
    P = np.asarray(P, float)[:, :3]
    if rough: P = P + normals(P, F)*(rough*noise(P*1.6, seed, 3))[:, None]
    if flat: F2 = []; Q = []; [(F2.append(list(range(len(Q), len(Q)+len(f)))), Q.extend(P[list(f)])) for f in F]; P, F = np.array(Q), F2
    t = np.ones((len(P), 3))*np.asarray(tint); o = scene.mesh("p", P, F, mat(m), tint=t, **(dict(curv=np.full(len(P), .15)) if flat else {}))
    if flat: o.data.shade_flat()
    return o
TILT = lambda deg: rot("y", deg)          # turns in the picture plane, clockwise for the eye
def put(P, at=(0, 0, 0), turn=0, k=1.): return np.asarray(P)[:, :3]*k @ TILT(turn).T + A(at)
def L(prof, m, at=(0, 0, 0), turn=0, n=40, tint=1., squash=(1, 1), axis="z", power=2., cuts=0, **k):
    """profile of (height, radius), turned round the upright axis"""
    P, F = lathe(prof, n=n, squash=squash, power=power); P = np.stack([P[:, 1], P[:, 2], P[:, 0]], 1) if axis == "z" else np.stack([P[:, 1], -P[:, 0], P[:, 2]], 1) if axis == "y" else P
    if cuts: P, F = subdivide(P, F, cuts)
    return add(put(P, at, turn), F, m, tint, **k)
def B(size, m, at=(0, 0, 0), turn=0, edge=.2, tint=1., taper=(1, 1), cuts=2, lean=0, yaw=0, **k): P, F = block(size, edge=edge, cuts=cuts, taper=taper); return add(put(P @ rot("x", lean).T @ rot("z", yaw).T, at, turn), F, m, tint, **k)
def ball(r, m, at=(0, 0, 0), s=(1, 1, 1), **k): a = np.linspace(0, np.pi, 18); P, F = lathe([(-r*math.cos(x), max(r*math.sin(x), 1e-3)) for x in a], n=36); return add(np.stack([P[:, 1], P[:, 2], P[:, 0]], 1)*A(s)+A(at), F, m, **k)
def smooth_path(pts, n=48):
    """Through the points, softly (Catmull-Rom)."""
    p = A(pts, float); p = np.vstack([2*p[0]-p[1], p, 2*p[-1]-p[-2]]); out = []; m = len(p)-3
    for t in np.linspace(0, m-1e-6, n): i = int(t); u = t-i; a, b, c, d = p[i:i+4]; out.append(.5*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3))
    return A(out)
CIRC = [(math.cos(a), math.sin(a)) for a in np.linspace(0, 2*math.pi, 13)[:-1]]
def tube(pts, r, m, n=48, side=(0, 1, 0), **k):
    p = smooth_path(pts, n); r = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(np.atleast_1d(r))), np.atleast_1d(r)); P, F = sweep(p, side, r, r, CIRC); return add(P, F, m, **k)
STRIP = [(-1, 0), (-.6, .5), (0, .7), (.6, .5), (1, 0), (.6, -.5), (0, -.7), (-.6, -.5)]
def strap(pts, w, th, m, n=48, side=(0, 1, 0), **k): p = smooth_path(pts, n); w = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(np.atleast_1d(w))), np.atleast_1d(w)); P, F = sweep(p, side, w, np.full(n, th), STRIP); return add(P, F, m, **k)
def plate(outline, depth, m, inset=.12, ridge=0., at=(0, 0, 0), turn=0, tint=1., k=1., fine=0, **kw):
    """A flat thing cut from an outline (x, z), with a chamfer round it and, with ridge, a raised middle: blades, leaves, shields, shards."""
    o = A(outline, float); a = np.sum(o[:, 0]*np.roll(o[:, 1], -1)-np.roll(o[:, 0], -1)*o[:, 1]); o = o if a > 0 else o[::-1]; c = o.mean(0); n = len(o)
    if fine: o = smooth_path(np.vstack([o, o[:1]]), n*fine)[:-1]; n = len(o)
    t = np.roll(o, -1, 0)-np.roll(o, 1, 0); t /= np.linalg.norm(t, axis=1, keepdims=True)+1e-9; N = np.column_stack([-t[:, 1], t[:, 0]]); i = o+N*inset; P = []; F = []
    for y, ring in ((0, o), (-depth, i), (depth, i)): P += [(x, y, z) for x, z in ring]
    q = lambda r, j: r*n+j % n
    for j in range(n): F += [[q(0, j), q(0, j+1), q(1, j+1), q(1, j)], [q(0, j+1), q(0, j), q(2, j), q(2, j+1)]]
    P += [(*i.mean(0),)[:1]+(-depth-ridge,)+(i.mean(0)[1],), (i.mean(0)[0], depth+ridge, i.mean(0)[1])]
    for j in range(n): F += [[q(1, j), q(1, j+1), 3*n], [q(2, j+1), q(2, j), 3*n+1]]
    return add(put(A(P), at, turn, k), F, m, tint, **kw)
def sword(line, w, m, depth=.05, at=(0, 0, 0), turn=0, edge="steel", fuller=True, notch=0., seed=1, side=0., **k):
    """A blade along a line of (x, z): dark flat, bright ground edge, a groove. w: half width along it. side: how far the ridge sits to one edge."""
    n = 60; p = smooth_path([(x, 0, z) for x, z in line], n); W = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(w)), w); T = np.gradient(p, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); S = np.column_stack([T[:, 2], T[:, 1]*0, -T[:, 0]]); g = np.random.default_rng(seed); cut = np.zeros(n)
    if notch: cut[g.integers(6, n-6, 9)] = notch
    sec = [(-1, 0), (-.62, .7), (-.2, .8), (0, .45 if fuller else 1), (.2, .8), (.62, .7), (1, 0), (.62, -.7), (0, -1), (-.62, -.7)]; P = []
    for i in range(n): c = S[i]*W[i]*side; P += [p[i]+c+S[i]*a*(W[i]-(cut[i] if a > .9 else 0))+A((0, -b*depth*min(1, W[i]/max(w)*1.6), 0)) for a, b in sec]
    m_ = len(sec); F = [[i*m_+j, i*m_+(j+1) % m_, (i+1)*m_+(j+1) % m_, (i+1)*m_+j] for i in range(n-1) for j in range(m_)]; P = put(A(P), at, turn); sharp = [f for f in F if any(q % m_ in (0, 6) for q in f)]; inner = [f for f in F if not any(q % m_ in (0, 6) for q in f)]
    add(P, inner, m, **k); return add(P, sharp, edge, tint=1.15)
def gem(r, m, at=(0, 0, 0), sides=6, h=1.6, top=.55, turn=0, squash=.7, spin=0): P, F = lathe([(-r*h, .002), (r*(top-1)*h*.55, r), (r*top*h*.5, r*.96), (r*h, .002)], n=sides); P = np.stack([P[:, 1], P[:, 2]*squash, P[:, 0]], 1) @ rot("z", spin+17).T; return add(put(P, at, turn), F, m, flat=True)
def ring(R, r, m, at=(0, 0, 0), lean=0, turn=0, squash=1., **k):
    a = np.linspace(0, 2*np.pi, 49)[:-1]; P = A([((R+r*c)*math.cos(t), r*s, (R+r*c)*math.sin(t)*squash) for t in a for c, s in CIRC]); n = len(CIRC); q = len(a); F = [[i*n+j, ((i+1) % q)*n+j, ((i+1) % q)*n+(j+1) % n, i*n+(j+1) % n] for i in range(q) for j in range(n)]; return add(put(P @ rot("x", lean).T, at, turn), F, m, **k)
def spike(a, b, r, m, n=7, **k):
    a, b = A(a, float), A(b, float); d = b-a; H = np.linalg.norm(d); d /= H; s = np.cross(d, (.3, 1, .2)); s /= np.linalg.norm(s); u = np.cross(d, s); P = [a+d*H*h+(s*math.cos(t)+u*math.sin(t))*r*q for h, q in ((0, 1), (.35, .78), (.75, .34), (1, .02)) for t in np.linspace(0, 2*np.pi, n+1)[:-1]]; return add(P, [[i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j] for i in range(3) for j in range(n)], m, **k)
def rivets(pts, r, m="gold"): [ball(r, m, p, s=(1, .6, 1)) for p in pts]
def grip(a, b, r, m="leather", pommel="gold", wraps=7):
    a, b = A(a, float), A(b, float); tube([a, (a+b)/2, b], r, m, n=12)
    for i in range(wraps): c = a+(b-a)*(i+.5)/wraps; ang = math.degrees(math.atan2(b[0]-a[0], b[2]-a[2])); L([(-.03, r*.9), (-.015, r*1.18), (.015, r*1.18), (.03, r*.9)], m, c, ang+12, tint=1.5, n=16)
    if pommel: ball(r*1.75, pommel, b)
def heart(k=1.): t = np.linspace(0, 2*np.pi, 40)[:-1]; return np.column_stack([16*np.sin(t)**3, 13*np.cos(t)-5*np.cos(2*t)-2*np.cos(3*t)-np.cos(4*t)+2])/17*k

# ---- the eleven parts --------------------------------------------------------------------------------------------------------
def iron_spike():
    sword([(-.75, -.72), (-.1, -.1), (.92, .90)], [.16, .27, .20, .10, .01], "iron", depth=.16, fuller=False); L([(-.08, .20), (-.05, .27), (.05, .27), (.08, .20)], "bronze", (-.66, 0, -.63), 45, power=4, n=24); B((.42, .3, .3), "iron", (-.80, 0, -.77), -45, edge=.3)
def glow_shard():
    G = "gem:.42,.10,.95,1.6"; gem(.40, G, (0, 0, .08), 6, 2.25, turn=14); gem(.24, G, (-.48, .1, -.25), 5, 2.2, turn=-22); gem(.21, G, (.50, -.05, -.30), 5, 2.3, turn=36); gem(.13, G, (.16, -.3, -.55), 5, 2.0, turn=24); B((1.15, .8, .42), "rock", (0, .1, -.80), edge=.5, rough=.10)
def heart_stone():
    plate(heart(.80), .20, "gem:.95,.03,.07,.85", inset=.17, ridge=.16, fine=0, flat=False); P = heart(.94); tube([(x, .04, z) for x, z in np.vstack([P[::3], P[:1]])], .075, "bronze", n=90); [B((.15, .2, .30), "gold", (x, -.10, z), t, edge=.3) for x, z, t in ((-.70, -.05, -22), (.70, -.05, 22), (0, -.90, 90))]
def plate_scrap():
    plate([(-.85, .62), (-.2, .80), (.35, .70), (.80, .80), (.72, .1), (.86, -.42), (.30, -.62), (.12, -.92), (-.42, -.66), (-.80, -.72), (-.68, 0)], .09, "steel", inset=.10, ridge=.17, turn=-8); sword([(-.66, .30), (0, .05), (.66, .22)], [.05, .06, .05], "iron", depth=.24, fuller=False); rivets([(-.62, -.13, .50), (.56, -.13, .56), (.58, -.13, -.30), (-.60, -.13, -.50)], .085)
def woven_charm():
    c = ["azure", "steel"]
    for s, y in ((45, -.02), (-45, .06)):
        for i, d in enumerate(np.linspace(-.42, .42, 4)): u = rot("y", s) @ A((d, 0, -.72)); w = rot("y", s) @ A((d, 0, .72)); strap([u+(0, y, 0), (u+w)/2+(0, y-.06*(1 if (i+(s > 0)) % 2 else -1), 0), w+(0, y, 0)], .105, .05, c[i % 2], n=20, side=tuple(rot("y", s) @ A((1, 0, 0))), tint=1.3)
    P = [rot("y", 90*i) @ A((1.02, 0, 0)) for i in range(5)]; [tube([P[i], (P[i]+P[i+1])/2, P[i+1]], .075, "gold", n=10) for i in range(4)]; [ball(.12, "bronze", p) for p in P[:4]]; gem(.20, "gem:.10,.45,1,1.6", (0, -.18, 0), 8, 1.)
def shoe(m="leather", trim="gold", tall=0., wing=None, at=(0, 0, 0)):
    """A boot from the side, toe to the right."""
    P, F = [], []; secs = [(-.62, .30, -.80, -.30), (-.50, .30, -.84, .10), (-.25, .28, -.84, .02), (.05, .27, -.84, -.22), (.35, .28, -.84, -.38), (.62, .26, -.84, -.48), (.82, .18, -.82, -.58), (.90, .05, -.78, -.66)]; n = 16
    for x, w, lo, hi in secs: P += [(x, math.cos(a)*w, (lo+hi)/2+math.sin(a)*(hi-lo)/2*(1 if math.sin(a) > 0 else 1.)) for a in np.linspace(0, 2*np.pi, n+1)[:-1]]
    F = [[i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j] for i in range(len(secs)-1) for j in range(n)]+[list(range(n))[::-1], list(range((len(secs)-1)*n, len(secs)*n))]; P, F = subdivide(A(P), F, 1); add(P+A(at), F, m)
    h = .72+tall; Q, G = lathe([(-.62, .30), (-.2, .325), (.25, .34), (h, .40), (h+.02, .34), (h-.12, .30)], n=26); Q = np.stack([Q[:, 1]*1.02-.30, Q[:, 2], Q[:, 0]], 1); add(Q+A(at), G, m)
    a = np.linspace(-.62, .90, 14); strap([(x+at[0], at[1], -.88+(max(0, x-.55)**2)*.5) for x in a], .34, .07, "night", n=20, tint=1.6)
    L([(-.07, .40), (-.04, .45), (.04, .455), (.07, .41)], trim, (at[0]-.30, at[1], at[2]+h-.03), n=30)
def sandals():
    a = np.linspace(-.85, .85, 9)
    for dx, dz, y in ((-.10, .28, .35), (.10, -.28, -.3)):
        o = [(-.86, -.12), (-.70, -.24), (-.1, -.20), (.45, -.29), (.84, -.10), (.80, .16), (.40, .26), (-.1, .15), (-.70, .22), (-.88, .08)]; plate([(x+dx, z+dz) for x, z in o], .10, "wood", inset=.05, fine=3, at=(0, y, 0), turn=-14); plate([(x*.9+dx, z*.86+dz) for x, z in o], .13, "leather", inset=.05, fine=3, at=(0, y-.02, 0), turn=-14, tint=1.8)
        for x0, x1 in ((.42, .12), (-.45, -.20)): q = [put(A([(x0+dx, y-.12, dz-.26)]), turn=-14)[0], put(A([((x0+x1)/2+dx, y-.42, dz)]), turn=-14)[0], put(A([(x1+dx, y-.12, dz+.22)]), turn=-14)[0]]; strap(q, .085, .035, "leather", n=20, side=(1, 0, 0), tint=1.3); ball(.07, "gold", q[1]+A((0, -.05, 0)))
def glass_bead():
    ball(.72, "gem:.95,.10,.05,.9"); ball(.30, "glow:1,.75,.35,7", (0, -.45, 0), s=(1, .5, 1)); ring(.80, .075, "gold", lean=0); ring(.80, .05, "bronze", lean=78, turn=20); [L([(-.12, .10), (0, .14), (.12, .10)], "gold", (.84*math.cos(a), -.05, .84*math.sin(a)), -math.degrees(a)+90, n=16) for a in (.6, 2.2, 3.7, 5.3)]
def sand_glass():
    G = "gem:.35,.75,.85,.25"; L([(-.62, .40), (-.45, .42), (-.15, .16), (0, .07), (.15, .16), (.45, .42), (.62, .40)], G, turn=12, n=40); L([(-.60, .43), (-.42, .34), (-.30, .02)], "glow:1,.62,.18,2.2", (0, -.02, 0), 12); L([(.18, .06), (.36, .39), (.40, .03)], "glow:1,.62,.18,1.6", (0, -.16, 0), 12)
    for z in (-.72, .72): c = rot("y", 12) @ A((0, 0, z)); L([(-.10, .52), (-.06, .60), (.06, .60), (.10, .52), (.11, .01)], "bronze", c, 12); L([(-.11, .01), (-.10, .52)], "bronze", c, 12)
    for x, y in ((-.48, -.22), (.48, -.22), (0, .5)): u = rot("y", 12); tube([u @ A((x, y, -.68)), u @ A((x*1.04, y, 0)), u @ A((x, y, .68))], [.05, .075, .05], "gold", n=20)
def leech_tooth():
    tube([(-.38, 0, .72), (-.34, -.05, .2), (-.02, -.05, -.42), (.52, 0, -.90)], [.36, .33, .21, .012], "bone", n=40); tube([(.02, -.06, -.36), (.26, -.05, -.66), (.52, -.02, -.90)], [.235, .15, .03], "crimson", n=20, tint=1.4); L([(-.16, .36), (-.12, .45), (.10, .46), (.16, .36), (.17, .01)], "gold", (-.40, 0, .74), -4); ring(.17, .05, "gold", (-.41, 0, 1.0)); ball(.13, "gem:.95,.02,.05,1.6", (-.39, -.42, .74)); ball(.10, "gem:.95,.02,.05,1.1", (.70, -.1, -.52), s=(1, 1, 1.4))
def fine_needle():
    for (a, b, r) in (((-.86, 0, .58), (.84, 0, -.80), .055), ((-.60, .15, .86), (.95, .1, -.36), .042), ((-.98, .1, .16), (.42, .1, -.98), .042)): spike(a, b, r*1.6, "steel", n=9, tint=1.5); ball(r*2.6, "gold", a); ball(r*1.6, "gem:.90,.12,.50,1.6", A(a)+(0, -r*2.4, 0))
    strap([(-.55, -.12, -.10), (-.2, -.18, .25), (.05, -.12, .42)], .13, .05, "leather", side=(.6, 0, -.6), tint=1.5)
def quick_string():
    for i in range(5): ring(.56-.015*i, .062, "gold" if i % 2 else "bone", (-.02+.03*i, -.10*i+.2, .03*i-.02), lean=8*i-14, turn=i*11, squash=.86)
    tube([(.42, -.2, -.40), (.75, -.25, -.55), (.60, -.25, -.92), (.95, -.2, -.90)], .05, "gold"); strap([(-.62, -.35, .12), (-.52, -.42, .02), (-.44, -.35, -.10)], .15, .05, "leather", side=(.6, 0, .6), tint=1.6); strap([(.40, -.35, .52), (.44, -.42, .40), (.52, -.35, .28)], .14, .05, "leather", side=(.6, 0, .6), tint=1.6); ball(.13, "glow:1,.85,.25,4", (.95, -.2, -.90))
def riveted_vest():
    torso("leather", 1.6); [strap([(s*.40, -.22, .66), (s*.34, -.38, .1), (s*.36, -.26, -.66)], .13, .05, "steel", side=(1, 0, 0), n=20, tint=1.1) for s in (-1, 1)]; strap([(-.60, -.14, -.36), (0, -.42, -.44), (.60, -.14, -.36)], .10, .05, "iron", side=(0, 0, 1), n=20, tint=1.6); rivets([(s*.37, -.47, z) for s in (-1, 1) for z in (.44, .10, -.20)], .065); B((.24, .16, .24), "gold", (0, -.46, -.44), edge=.4)
# ---- boots -------------------------------------------------------------------------------------------------------------------
def iron_soles():
    shoe("steel", "gold"); [strap([(x, -.33, -.84), (x+.03, -.30, z), (x+.05, 0, z+.07), (x+.03, .30, z)], .13, .05, "iron", side=(1, 0, 0), n=20, tint=1.5) for x, z in ((.60, -.52), (.38, -.42), (.14, -.27))]; plate([(-.64, .72), (-.60, -.15), (-.28, -.42), (.04, -.12), (.10, .72), (-.27, .92)], .07, "steel", at=(0, -.36, 0), inset=.07, ridge=.08); rivets([(-.50, -.47, .6), (-.05, -.47, .6), (-.28, -.47, -.2)], .06)
def still_soles():
    shoe("azure", "steel"); [ring(.40, .045, "gold", (-.30, 0, z), lean=90) for z in (-.05, .25)]; gem(.17, "gem:.2,.6,1,1.8", (-.28, -.42, .48), 8, 1.2); strap([(.10, -.32, -.80), (.14, -.30, -.30), (.17, 0, -.18)], .10, .05, "gold", side=(1, 0, 0), n=16)
def quick_soles():
    shoe("leather", "gold"); [plate([(0, 0), (.22, .10), (.62+.10*i, .32+.02*i), (.92-.09*i, .62-.04*i), (.40, .42), (.05, .20)], .03, "bone", at=(-.34-.02*i, -.40-.03*i, .32-.20*i), turn=-118+9*i, inset=.03, k=1.05-.12*i, tint=(1.1, 1., .75)) for i in range(4)]; ball(.12, "gem:1,.75,.1,1.6", (-.32, -.46, .28)); strap([(.12, -.32, -.80), (.16, -.30, -.30), (.19, 0, -.18)], .08, .05, "gold", side=(1, 0, 0), n=16)
def clear_soles():
    shoe("night", "bronze"); G = "gem:.1,.85,.75,1.5"; [gem(.13, G, (x, -.34, z), 6, 1.7, turn=t) for x, z, t in ((-.30, .40, 0), (-.10, .12, 24), (-.48, .10, -20), (.45, -.52, 62))]; strap([(-.62, -.05, -.62), (0, -.36, -.66), (.85, -.1, -.70)], .06, .03, "glow:.1,.9,.75,3", side=(0, 0, 1), n=30)
# ---- fighter -----------------------------------------------------------------------------------------------------------------
def grudgebearer():
    plate([(-.38, -.46), (-.62, .30), (-.44, .92), (.10, 1.10), (.42, .96), (.30, .60), (.44, .42), (.34, .1), (.42, -.12), (.12, -.52)], .11, "iron", inset=.12, ridge=.03, turn=34, at=(.10, 0, .10)); sword([(-.20, -.44), (-.38, .3), (-.1, .92)], [.05, .06, .02], "glow:1,.22,.03,5", depth=.17, at=(.12, 0, .10), turn=34, edge="glow:1,.22,.03,5"); B((.80, .30, .20), "gold", (-.28, 0, -.36), 34, edge=.35); grip((-.34, 0, -.44), (-.70, 0, -.95), .10); plate(heart(.17), .10, "gem:1,.05,.04,2", at=(-.27, -.17, -.36), turn=34, inset=.03)
def counterweight():
    q = lambda P: put(A([P]), turn=16)[0]
    L([(-.92, .02), (-.90, .56), (-.80, .68), (-.10, .54), (.02, .40), (.04, .02)], "iron", turn=16, n=8, tint=1.7); L([(-.10, .70), (-.05, .75), (.08, .72), (.12, .64)], "gold", q((0, 0, -.76)), 16, n=8); L([(-.05, .55), (0, .60), (.07, .54)], "gold", q((0, 0, -.12)), 16, n=8); L([(0, .40), (.10, .34), (.20, .16), (.22, .02)], "gold", q((0, 0, .02)), 16, n=8)
    ring(.20, .075, "steel", q((0, 0, .36)), turn=16, tint=1.3); [ring(.135, .055, "steel", q((0, 0, .62+.20*i)), lean=78 if i % 2 == 0 else 0, turn=16, squash=1.3, tint=1.3) for i in range(3)]
    f = q((0, -.60, -.42)); plate([(-.20, -.24), (-.24, .10), (-.10, .28), (.14, .28), (.24, .08), (.20, -.24)], .06, "glow:1,.33,.04,4", at=f, turn=16, inset=.04); [B((.10, .10, .22), "iron", f+put(A([(x, -.09, .06)]), turn=16)[0], 16, edge=.4) for x in (-.13, 0, .13)]
def unfallen_sash():
    strap([(-.95, .25, .30), (-.50, -.2, .20), (0, -.36, .12), (.50, -.2, .22), (.95, .25, .36)], [.24, .27, .20, .27, .24], .10, "crimson", side=(0, 0, 1), tint=1.25); strap([(-.95, .20, .46), (0, -.33, .26), (.95, .22, .52)], .035, .13, "gold", side=(0, 0, 1)); strap([(.02, -.40, .05), (-.16, -.44, -.35), (-.42, -.35, -.65), (-.40, -.30, -1.0)], [.12, .24, .28, .33], .06, "crimson", side=(1, 0, .3), tint=1.4); strap([(.08, -.40, .05), (.28, -.48, -.30), (.30, -.38, -.62), (.56, -.30, -.92)], [.12, .22, .25, .30], .06, "crimson", side=(1, 0, -.2), tint=1.1)
    B((.42, .34, .40), "crimson", (.02, -.42, .10), 12, edge=.6, tint=1.6); ring(.28, .06, "gold", (.02, -.58, .10)); plate(heart(.15), .07, "gem:1,.55,.1,2", at=(.02, -.64, .10), inset=.03); [strap([(x-.16, -.36, z), (x+.16, -.40, z-.02)], .04, .10, "gold", side=(0, 0, 1), n=8) for x, z in ((-.42, -.90), (.50, -.84))]
# ---- tank --------------------------------------------------------------------------------------------------------------------
def torso(m, tint=1.): plate([(-.52, .80), (-.24, .62), (0, .54), (.24, .62), (.52, .80), (.74, .50), (.62, .05), (.54, -.62), (.0, -.88), (-.54, -.62), (-.62, .05), (-.74, .50)], .16, m, inset=.13, ridge=.20, fine=2, tint=tint)
def nettle_mail():
    torso("green", 1.15); [strap([(-.55*w, -.24, z), (0, -.44, z-.10), (.55*w, -.24, z)], .055, .05, "bronze", side=(0, 0, 1), n=20) for z, w in ((.28, 1.05), (-.06, .95), (-.40, .9))]
    for s in (-1, 1):
        ball(.30, "iron", (s*.66, -.02, .60), s=(1.1, 1, .8)); [spike((s*(.66+.14*c), -.12, .62+.10*u), (s*(.66+.62*c), -.30, .62+.72*u), .085, "bone", tint=(.9, 1.1, .6)) for c, u in ((.95, .25), (.65, .8), (.05, 1.))]; [spike((s*.52, -.15, z), (s*.98, -.25, z+.16), .07, "bone", tint=(.9, 1.1, .6)) for z in (.08, -.28)]
    gem(.15, "gem:.4,1,.15,2", (0, -.48, .22), 6, 1.4)
def hood(m, inner, trim):
    a = np.linspace(-2.2, 2.2, 21); P = []; rows = [(.78, .30, .16), (.62, .56, .10), (.30, .66, -.16), (0, .70, -.18), (-.40, .86, -.12), (-.92, 1.0, 0)]
    for z, r, y in rows: P += [(r*math.sin(t)*(1 if abs(t) < 9 else 0), r*.62*math.cos(t)+.10, z+(.10*math.cos(t) if z > .5 else 0)) for t in a]
    n = len(a); F = [[i*n+j, i*n+j+1, (i+1)*n+j+1, (i+1)*n+j] for i in range(len(rows)-1) for j in range(n-1)]; P, F = subdivide(A(P), F, 1); P = P+normals(P, F)*(.035*np.sin(np.arctan2(P[:, 0], P[:, 1])*11)*np.clip(.4-P[:, 2], 0, 1))[:, None]; add(P, F, m, tint=1.2); ball(.52, inner, (0, .05, .28), s=(.86, .6, .95)); add(P*A((.95, .9, .97)), F, inner)
    for s in (-1, 1): e = [A((r*math.sin(2.2*s), r*.62*math.cos(2.2)+.06, z)) for z, r, y in rows]; tube(e, .045, trim, n=40)
def hushcloak():
    hood("azure", "night", "steel"); tube([(-.24, -.10, .80), (0, -.10, .86), (.24, -.10, .80)], .045, "steel", n=12); [ball(.055, "glow:.35,.8,1,9", (x, -.42, .30), s=(1.7, 1, .6)) for x in (-.16, .16)]; ring(.17, .05, "gold", (0, -.50, -.36)); gem(.12, "gem:.2,.6,1,2", (0, -.52, -.36), 8, 1.1); [strap([(s*.42, -.42, -.40), (s*.2, -.50, -.36), (s*.1, -.50, -.36)], .05, .04, "gold", side=(0, 0, 1), n=10) for s in (-1, 1)]
def slowheart():
    plate(heart(.88), .24, "rock", inset=.20, ridge=.14, rough=.03); C = "glow:.35,1,.25,5"
    for q in ([(0, .55), (.10, .28), (-.10, .08), (.06, -.22), (-.02, -.62)], [(-.10, .08), (-.36, .22), (-.52, .42)], [(.06, -.22), (.34, -.05), (.50, .24)]): tube([(x, -.36+.12*abs(x)+.04*abs(z), z) for x, z in q], [.05, .045, .02], C, n=26)
    for s in (-1, 1): strap([(s*.95, .10, .30), (s*.62, -.34, .02), (s*.14, -.40, -.62), (0, -.2, -.98)], .07, .06, "iron", side=(s*.4, 0, .8), tint=1.8); ball(.09, "gold", (s*.62, -.40, .02))
def oath_banner():
    tube([(-.62, 0, -1.05), (-.58, 0, 0), (-.54, 0, 1.0)], .055, "wood", n=12); spike((-.54, 0, .92), (-.53, 0, 1.25), .11, "gold", n=8); tube([(-.72, -.05, .84), (.1, -.05, .88), (.86, -.05, .84)], .05, "gold", n=12)
    n, m = 14, 18; P = [(-.60+1.36*i/(n-1), -.06-.09*math.sin(i*.9+j*.25)*j/m, .82-1.45*j/(m-1)-(.30*(1-abs(i/(n-1)-.5)*2) if j > m-3 else 0)) for j in range(m) for i in range(n)]; F = [[j*n+i, j*n+i+1, (j+1)*n+i+1, (j+1)*n+i] for j in range(m-1) for i in range(n-1)]; add(P, F, "azure", tint=1.3)
    tube([(P[(m-1)*n+i][0], -.08+P[(m-1)*n+i][1]*.5, P[(m-1)*n+i][2]) for i in range(n)], .035, "gold", n=40); tube([(-.34, -.24, .28), (.10, -.28, .55), (.52, -.24, .28), (.42, -.24, -.20), (.10, -.26, -.42), (-.22, -.24, -.20), (-.34, -.24, .28)], .05, "gold", n=50); plate([(-.12, 0), (0, -.34), (.12, 0), (0, .34)], .05, "gold", at=(.10, -.26, .06), inset=.03); plate([(-.24, 0), (0, -.09), (.24, 0), (0, .09)], .05, "gold", at=(.10, -.27, .12), inset=.03)
# ---- marksman ----------------------------------------------------------------------------------------------------------------
def stormstring():
    tube([(-.55, 0, .98), (-.30, -.05, .80), (.42, -.10, .55), (.60, -.12, 0), (.42, -.10, -.55), (-.30, -.05, -.80), (-.55, 0, -.98)], [.035, .06, .095, .10, .095, .06, .035], "bronze", n=70); grip((.60, -.12, .20), (.60, -.12, -.20), .115, pommel=None, wraps=5); z = [.92, .66, .50, .22, .08, -.20, -.38, -.62, -.92]; x = [-.52, -.38, -.60, -.30, -.52, -.26, -.50, -.36, -.52]; [tube([(x[i], -.05, z[i]), ((x[i]+x[i+1])/2, -.05, (z[i]+z[i+1])/2), (x[i+1], -.05, z[i+1])], .035, "glow:1,.86,.25,8", n=6) for i in range(8)]
    [plate([(0, -.02), (.20, .12), (.50, .10), (.20, -.10)], .03, "gold", at=(.44, -.14, s*.52), turn=-s*42, inset=.02) for s in (-1, 1)]; spike((-.30, -.2, .02), (1.02, -.2, .02), .045, "steel", tint=1.5); plate([(0, -.10), (.28, 0), (0, .10), (.06, 0)], .05, "steel", at=(.80, -.2, .02), inset=.02)
def dead_eye():
    L([(-.30, .62), (-.24, .80), (-.05, .84), (.10, .78), (.12, .60)], "bronze", axis="y"); L([(-.02, .60), (.14, .58), (.20, .50)], "iron", axis="y", tint=1.6); L([(.05, .52), (.14, .42), (.20, .28), (.22, .02)], "gem:.95,.06,.04,1.1", axis="y"); plate([(0, -.30), (.09, 0), (0, .30), (-.09, 0)], .04, "glow:1,.80,.30,9", at=(0, -.26, 0), inset=.02); [B((.10, .22, .34), "steel", (.88*math.sin(a), -.06, .88*math.cos(a)), math.degrees(a), edge=.3, tint=1.4) for a in (0, math.pi/2, math.pi, -math.pi/2)]; rivets([(.71*math.sin(a), -.12, .71*math.cos(a)) for a in np.arange(8)*math.pi/4+.39], .055, "gold")
def red_thread():
    R = rot("y", 18); [L([(-.10, .30), (-.08, .56), (.06, .56), (.10, .44), (.11, .02)] if s > 0 else [(-.11, .02), (-.10, .44), (-.06, .56), (.08, .56), (.10, .30)], "wood", R @ A((0, 0, s*.66)), 18, tint=1.3) for s in (-1, 1)]; [L([(-.06, .40), (0, .47), (.06, .40)], "crimson", R @ A((0, 0, z)), 18+4*math.sin(z*40), tint=1.5 if i % 2 else 1.1) for i, z in enumerate(np.linspace(-.50, .50, 11))]
    tube([(.30, -.38, -.20), (.70, -.45, -.05), (.92, -.4, -.50), (.50, -.45, -.85), (-.1, -.5, -.75), (-.55, -.5, -.95)], .035, "glow:.95,.04,.05,1.6", n=60); spike((-.95, -.52, .75), (.55, -.62, -.62), .06, "steel", n=8, tint=1.6); ring(.09, .03, "steel", (-.98, -.52, .82), turn=-40, squash=1.6)
def giantfeller():
    for s in (1, -1): plate([(.06, .30), (.26, .34), (.62, .66), (.80, .52), (.92, .02), (.80, -.50), (.60, -.62), (.26, -.28), (.06, -.26)] if s > 0 else [(-.06, .26), (-.26, .22), (-.52, .40), (-.62, 0), (-.52, -.36), (-.26, -.18), (-.06, -.22)], .10, "steel", inset=.12, at=(.20, 0, .42), turn=30)
    g = rot("y", 30); q = lambda x, z: tuple(g @ A((x, 0, z))+A((.20, 0, .42))); tube([q(0, .52), q(0, -.4), q(0, -1.55)], [.075, .08, .075], "wood", n=20); B((.34, .32, .66), "bronze", q(0, .02), 30, edge=.3); gem(.13, "gem:1,.4,.05,2.4", A(q(0, .03))+(0, -.20, 0), 6, 1.4, turn=30); spike(q(0, .4), q(0, .86), .10, "gold", n=8); [L([(-.05, .08), (-.02, .11), (.02, .11), (.05, .08)], "gold", q(0, z), 30, n=20) for z in (-.55, -.85, -1.2)]; ball(.12, "gold", q(0, -1.55))
# ---- assassin ----------------------------------------------------------------------------------------------------------------
def ambushers_knife():
    sword([(-.22, -.18), (.12, .22), (.36, .66), (.30, 1.08)], [.17, .20, .17, .01], "night", depth=.09, edge="steel", at=(.12, 0, 0), turn=6, tint=2.2); sword([(-.10, -.02), (.20, .34), (.38, .78)], [.03, .035, .01], "glow:.55,.12,1,6", depth=.12, at=(.10, 0, 0), turn=6, edge="glow:.55,.12,1,6"); tube([(-.50, -.05, .18), (-.22, -.08, -.10), (.12, -.05, -.42)], [.03, .09, .03], "gold", n=20); spike((-.44, -.05, .14), (-.62, -.05, .40), .06, "gold"); spike((.08, -.05, -.38), (.34, -.05, -.48), .06, "gold"); grip((-.22, 0, -.14), (-.66, 0, -.80), .095, "violet"); gem(.10, "gem:.6,.15,1,2.4", (-.20, -.17, -.12), 6, 1.2)
def nightstep_cloak():
    n, m = 25, 14; P = []
    for j in range(m):
        t = j/(m-1); [P.append(((i/(n-1)-.5)*(.62+1.25*t**.8)+.12*math.sin(t*3)+.10*t*t, .10-.16*math.cos(i*1.15+t*1.2)*(.35+t), .74-1.62*t+(.16*math.cos(i*1.15)*t*t if j == m-1 else 0))) for i in range(n)]
    F = [[j*n+i, j*n+i+1, (j+1)*n+i+1, (j+1)*n+i] for j in range(m-1) for i in range(n-1)]; P, F = subdivide(A(P), F, 1); t = np.clip((.74-P[:, 2])/1.7, 0, 1)[:, None]; add(P, F, "violet", tint=A((.55, .6, .9))*(1-t)+A((1.7, 1.1, 1.7))*t); [ball(.30, "iron", (s*.36, -.02, .68), s=(1.1, .9, .62), tint=1.4) for s in (-1, 1)]; [spike((s*.50, -.1, .74), (s*.98, -.1, 1.02), .10, "steel") for s in (-1, 1)]
    a = np.linspace(.7, 5.6, 22); tube([(.02+.27*math.cos(x+.55), -.34, .42+.27*math.sin(x+.55)) for x in a], [.015, .08, .10, .08, .015], "glow:.80,.70,1,2.2", n=44); tube([(-.36, -.22, .62), (0, -.32, .66), (.36, -.22, .62)], .045, "gold", n=16)
def rustfang():
    o = [(-.20, -.42), (-.26, .5), (-.10, 1.02), (.10, .86), (.30, .80), (.16, .62), (.36, .52), (.18, .34), (.38, .22), (.18, .06), (.36, -.08), (.16, -.20), (.18, -.42)]; plate(o, .10, "rust", inset=.09, turn=38, at=(.10, 0, .06), ridge=.02); sword([(-.06, -.4), (-.09, .4), (-.04, .8)], [.05, .05, .01], "iron", depth=.15, at=(.10, 0, .06), turn=38, edge="iron"); tube([(-.56, -.02, -.02), (-.24, -.10, -.34), (.12, -.02, -.60)], [.05, .10, .05], "iron", n=16, tint=1.6); grip((-.24, 0, -.36), (-.72, 0, -.94), .10, pommel="rust"); [ball(.05, "gem:.6,1,.1,1.6", p, s=(1, 1, 1.4)) for p in ((.70, -.1, .30), (.86, -.1, .02))]
# ---- mage --------------------------------------------------------------------------------------------------------------------
def cinderbook():
    T = -14; yaw = rot("z", 24); W = lambda P: put(A(P) @ yaw.T, turn=T)
    def b(size, at, m, **k): P, F = block(size, at, edge=k.pop("edge", .12), cuts=2); add(W(P), F, m, **k)
    b((1.22, .09, 1.60), (0, -.24, 0), "crimson", tint=.75); b((1.22, .09, 1.60), (0, .24, 0), "crimson", tint=.6); b((1.10, .40, 1.46), (.04, 0, 0), "paper"); b((.12, .56, 1.60), (-.60, 0, 0), "leather", edge=.4)
    for x, z in ((.48, .66), (.48, -.66), (-.48, .66), (-.48, -.66)): b((.30, .14, .32), (x, -.26, z), "gold", edge=.4)
    P = [W([(.32*math.cos(a), -.32, .32*math.sin(a)*1.1)])[0] for a in np.linspace(0, 2*math.pi, 9)]; tube(P, .05, "gold", n=50); F_ = [(0, -.26), (.17, -.12), (.15, .08), (.05, .30), (.02, .12), (-.08, .16), (-.16, -.06), (-.12, -.20)]; Q = put(A([(0, 0, 0)])); c = W([(0, -.34, 0)])[0]; plate(F_, .06, "glow:1,.38,.05,7", at=c, turn=T, inset=.03, k=1.05); [ball(.03, "glow:1,.5,.1,10", p) for p in ((.55, -.6, .95), (.30, -.6, 1.02), (.75, -.6, .72), (-.10, -.5, .98))]
def hollow_star():
    a = np.arange(10)*math.pi/5; r = [1.05, .52]*5; G = "gem:.45,.12,.95,1.0"
    for i in range(5): t = 72*i; plate([(-.30, .42), (0, 1.08), (.30, .42), (0, .33)], .14, G, turn=t, inset=.09, ridge=.05, flat=True)
    ring(.40, .10, "iron", tint=1.6); ring(.40, .045, "gold", (0, -.10, 0)); ball(.13, "glow:.85,.60,1,10"); [ball(.045, "gold", (.62*math.sin(q+.63), -.02, .62*math.cos(q+.63))) for q in a[::2]]
def frostglass():
    P = [(.52*math.cos(t), 0, .34+.62*math.sin(t)) for t in np.linspace(0, 2*np.pi, 13)]; plate([(x*.95, z*.95+.017) for x, _, z in P[:-1]], .04, "ice", inset=.10, fine=2); tube(P, .075, "steel", n=60, tint=1.4); grip((0, 0, -.36), (0, 0, -.95), .09, "azure", "steel"); I = "gem:.45,.85,1,.9"
    [gem(.10+.03*(i % 3), I, (.58*math.cos(t), -.08, .34+.68*math.sin(t)), 5, 2.4, turn=90-math.degrees(t)) for i, t in enumerate(np.linspace(-.6, 3.7, 9))]; [tube([(0, -.09, .30), (.2*math.cos(t), -.09, .30+.2*math.sin(t)), (.36*math.cos(t), -.09, .30+.40*math.sin(t))], .018, "glow:.8,.97,1,3", n=6) for t in (.5, 1.7, 2.6, 4.0, 5.2)]
def ash_veil():
    o = [(-.46, .92), (0, 1.02), (.46, .92), (.62, .50), (.50, -.02), (.18, -.52), (0, -.60), (-.18, -.52), (-.50, -.02), (-.62, .50)]; plate(o, .12, "iron", inset=.10, ridge=.10, fine=2, tint=(1.5, 1.4, 1.7)); plate([(-.10, .86), (.10, .86), (.05, .20), (.12, -.30), (0, -.42), (-.12, -.30), (-.05, .20)], .10, "gold", inset=.04, at=(0, -.20, 0))
    for s in (1, -1): plate([(-.20, -.02), (-.06, .13), (.20, .15), (.10, -.08), (-.04, -.12)][::s] if s > 0 else [(.20, -.02), (.06, .13), (-.20, .15), (-.10, -.08), (.04, -.12)], .05, "glow:1,.30,.03,9", at=(s*.30, -.24, .36), inset=.03, k=1.15); strap([(s*.62, -.06, .60), (s*.80, .05, .30), (s*.78, .05, -.25)], [.07, .10, .04], .05, "violet", tint=1.6)
    for i in range(6): x = -.55+.22*i; tube([(x*.80, -.22, .02-.30*(1-abs(x))), (x*.9+.06*math.sin(i*2), -.30, -.52), (x*1.15+.10*math.cos(i*3), -.24, -1.05)], [.11, .15, .03], "violet", n=24, tint=(.75+.35*(i % 2), .62, .95))
# ---- support -----------------------------------------------------------------------------------------------------------------
def kind_lantern():
    L([(-.52, .30), (-.30, .44), (.20, .44), (.42, .30)], "gem:1,.62,.18,1.1", n=6); ball(.18, "glow:1,.85,.45,14", (0, -.2, -.05), s=(1, 1, 1.5)); L([(-.20, .30), (-.14, .54), (-.02, .56), (.02, .40)], "bronze", (0, 0, -.60), n=6); L([(0, .56), (.06, .58), (.22, .34), (.40, .12), (.46, .02)], "bronze", (0, 0, .36), n=6); [tube([(.45*math.cos(t), .45*math.sin(t), -.62), (.50*math.cos(t), .50*math.sin(t), -.1), (.45*math.cos(t), .45*math.sin(t), .40)], .045, "gold", n=12) for t in np.arange(6)*math.pi/3]; tube([(-.40, 0, .52), (-.36, 0, .92), (0, 0, 1.10), (.36, 0, .92), (.40, 0, .52)], .045, "iron", n=30, tint=1.8); ball(.08, "gold", (0, -.05, .84)); plate(heart(.12), .05, "gold", at=(0, -.50, -.70), inset=.02)
def pactstone():
    """Two halves of one stone, one warm and one cold, tied together."""
    for s_, c, g in ((-1, (1.5, 1.05, .70), "glow:1,.45,.08,5"), (1, (.62, .95, 1.5), "glow:.15,.6,1,5")):
        plate([(s_*.05, .92), (s_*.42, .90), (s_*.78, .55), (s_*.86, .02), (s_*.66, -.55), (s_*.30, -.92), (s_*.05, -.84)], .26, "rock", at=(s_*.05, 0, 0), inset=.17, ridge=.10, tint=c, flat=True); tube([(s_*.24, -.40, .62), (s_*.50, -.42, .40), (s_*.30, -.44, .20)], .035, g, n=16); tube([(s_*.24, -.42, -.55), (s_*.48, -.42, -.42), (s_*.30, -.40, -.75)], .035, g, n=16)
    for z in (.10, -.08, -.26): strap([(-.98, .15, z+.06), (-.55, -.36, z+.03), (0, -.46, z), (.55, -.36, z-.03), (.98, .15, z-.06)], .075, .06, "leather", side=(0, 0, 1), tint=1.9)
    ring(.24, .075, "gold", (-.13, -.58, -.07)); ring(.24, .075, "gold", (.13, -.62, -.07))
ALL = [k for k, v in list(globals().items()) if callable(v) and getattr(v, "__code__", None) and v.__code__.co_argcount == 0 and v.__module__ == "__main__" and k not in ("main",)]
def main():
    out = Path(sys.argv[1]); size = int((sys.argv[2:] or [512])[0]); samples = int((sys.argv[3:] or [32])[0]); want = sys.argv[4:] or ALL; out.mkdir(parents=True, exist_ok=True)
    for name in want:
        MATS.clear(); bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; globals()[name]()
        # one light for every thing: warm key upper left, ember from below right, cold edge from behind
        scene.lamp("key", (-2.6, -3.6, 4.0), 210, 1.0, (1, .90, .76), (0, 0, 0)); scene.lamp("ember", (2.8, -1.6, -2.2), 120, 1.2, (1, .42, .14), (0, 0, 0)); scene.lamp("edge", (2.2, 3.0, 3.0), 260, .8, (.45, .72, 1), (0, 0, 0)); scene.lamp("left", (-3.0, 2.6, .5), 110, .8, (.7, .8, 1), (0, 0, 0))
        w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.20, .24, .32, 1); b.inputs[1].default_value = .32
        scene.camera((0, 0, .0), 8, 10, 9); d = s.camera.data; d.type = "ORTHO"; d.ortho_scale = 2.45
        s.render.film_transparent = True; s.render.image_settings.color_mode = "RGBA"; scene.render(str(out/f"{name}.png"), size, size, samples, .15); print("ITEM", name, flush=True)
if __name__ == "__main__": main()

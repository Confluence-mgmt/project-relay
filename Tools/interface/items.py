"""Models every item as a simple thing and draws it.   python items.py <folder> [size] [samples] [name ...]
x right, z up, the eye looks along +y. A thing fills about -1 to 1. Colours come from the painter of Tools/characters, so items and heroes belong together."""
import math, os, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]/"characters"))
import bpy, numpy as np
from factory import blender, paint, scene
from factory.shapes import block, join, lathe, noise, normals, rot, subdivide, sweep
A = np.array
paint.PAINTS |= {
    "gold":   ((.20, .075, .014), (.50, .23, .045), (.74, .41, .075), (1., .80, .36), .30, .34, .8, .35, .15, 1),  # hollow, shade, body, light, rough, metal, edge, hollow, brush, wear
    "iron":   ((.004, .005, .010), (.022, .027, .040), (.075, .088, .115), (.46, .50, .58), .36, .6, 1.15, .6, .34, 1),
    "steel_cloth": ((.030, .031, .036), (.090, .092, .104), (.240, .245, .270), (.62, .63, .68), .9, 0, .7, .7, .15, 0),
    "rust":   ((.018, .004, .002), (.100, .024, .008), (.330, .095, .025), (.90, .42, .14), .62, .3, 1.1, .6, .5, 1),
    "bronze": ((.050, .024, .014), (.190, .095, .050), (.480, .280, .130), (.95, .72, .42), .34, .35, 1., .6, .3, 1),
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
        kind, v = k.split(":"); r, g, b, p = [float(x) for x in v.split(",")]; p *= .24 if k.startswith("glow") else .045; m = bpy.data.materials.new(k); m.use_nodes = True; n = m.node_tree; s = n.nodes["Principled BSDF"]
        s.inputs["Base Color"].default_value = (r, g, b, 1); s.inputs["Roughness"].default_value = .08 if kind == "gem" else .5; s.inputs["Emission Color"].default_value = (r, g, b, 1); s.inputs["Emission Strength"].default_value = p
        if kind == "gem":
            f = n.nodes.new("ShaderNodeLayerWeight"); f.inputs[0].default_value = .35; q = n.nodes.new("ShaderNodeMapRange"); q.inputs[3].default_value = p*2.2; q.inputs[4].default_value = p*.15; n.links.new(f.outputs["Facing"], q.inputs[0]); n.links.new(q.outputs[0], s.inputs["Emission Strength"]); s.inputs["Coat Weight"].default_value = 1
        MATS[k] = m; return m
    if k.startswith("glass"):      # clear glass with a colour in it
        r, g, b = [float(x) for x in k.split(":")[1].split(",")]; m = bpy.data.materials.new(k); m.use_nodes = True; q = m.node_tree.nodes["Principled BSDF"]; q.inputs["Base Color"].default_value = (r, g, b, 1); q.inputs["Roughness"].default_value = .02; q.inputs["Transmission Weight"].default_value = .85; q.inputs["IOR"].default_value = 1.25; q.inputs["Coat Weight"].default_value = 1; MATS[k] = m; return m
    MATS[k] = paint.material(k, (-1.1, 1.1))[0]; return MATS[k]
def add(P, F, m, tint=1., rough=0., flat=False, seed=1, coat=False):
    P = np.asarray(P, float)[:, :3]
    if rough: P = P + normals(P, F)*(rough*noise(P*1.6, seed, 3))[:, None]
    if flat: F2 = []; Q = []; [(F2.append(list(range(len(Q), len(Q)+len(f)))), Q.extend(P[list(f)])) for f in F]; P, F = np.array(Q), F2
    t = np.ones((len(P), 3))*np.asarray(tint); o = scene.mesh("p", P, F, mat(m), tint=t, **(dict(curv=np.full(len(P), .15)) if flat else {}))
    if flat: o.data.shade_flat()
    if coat: c = mat(m).copy(); c.node_tree.nodes["Principled BSDF"].inputs["Coat Weight"].default_value = 1; c.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .12; o.data.materials[0] = c
    return o
TILT = lambda deg: rot("y", deg)          # turns in the picture plane, clockwise for the eye
def outward(P, F):
    """Round things must show their outside, or the painter takes them for a hollow and paints them black."""
    P = np.asarray(P, float)[:, :3]; c = P.mean(0); v = sum(np.dot(P[f[0]]-c, np.cross(P[f[1]]-c, P[f[2]]-c)) for f in F); return F if v > 0 else [list(f)[::-1] for f in F]
def put(P, at=(0, 0, 0), turn=0, k=1.): return np.asarray(P)[:, :3]*k @ TILT(turn).T + A(at)
def L(prof, m, at=(0, 0, 0), turn=0, n=40, tint=1., squash=(1, 1), axis="z", power=2., cuts=0, **k):
    """profile of (height, radius), turned round the upright axis"""
    P, F = lathe(prof, n=n, squash=squash, power=power); P = np.stack([P[:, 1], P[:, 2], P[:, 0]], 1) if axis == "z" else np.stack([P[:, 1], -P[:, 0], P[:, 2]], 1) if axis == "y" else P
    if cuts: P, F = subdivide(P, F, cuts)
    return add(put(P, at, turn), outward(P, F), m, tint, **k)
def B(size, m, at=(0, 0, 0), turn=0, edge=.2, tint=1., taper=(1, 1), cuts=2, lean=0, yaw=0, **k): P, F = block(size, edge=edge, cuts=cuts, taper=taper); return add(put(P @ rot("x", lean).T @ rot("z", yaw).T, at, turn), F, m, tint, **k)
def ball(r, m, at=(0, 0, 0), s=(1, 1, 1), **k): a = np.linspace(0, np.pi, 18); P, F = lathe([(-r*math.cos(x), max(r*math.sin(x), 1e-3)) for x in a], n=36); return add(np.stack([P[:, 1], P[:, 2], P[:, 0]], 1)*A(s)+A(at), outward(np.stack([P[:, 1], P[:, 2], P[:, 0]], 1), F), m, **k)
def smooth_path(pts, n=48):
    """Through the points, softly (Catmull-Rom)."""
    p = A(pts, float); p = np.vstack([2*p[0]-p[1], p, 2*p[-1]-p[-2]]); out = []; m = len(p)-3
    for t in np.linspace(0, m-1e-6, n): i = int(t); u = t-i; a, b, c, d = p[i:i+4]; out.append(.5*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3))
    return A(out)
CIRC = [(math.cos(a), math.sin(a)) for a in np.linspace(0, 2*math.pi, 13)[:-1]]
def tubeward(path, P, F):
    n = len(path); m = (len(P))//n; f = F[(n//2)*m]; c = path[n//2]; o = np.cross(P[f[1]]-P[f[0]], P[f[2]]-P[f[0]]); return F if np.dot(o, P[f[0]]-c) > 0 else [list(q)[::-1] for q in F]
def tube(pts, r, m, n=48, side=(0, 1, 0), **k):
    p = smooth_path(pts, n); r = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(np.atleast_1d(r))), np.atleast_1d(r)); P, F = sweep(p, side, r, r, CIRC); return add(P, tubeward(p, P, F), m, **k)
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
    a = np.linspace(0, 2*np.pi, 49)[:-1]; P = A([((R+r*c)*math.cos(t), r*s, (R+r*c)*math.sin(t)*squash) for t in a for c, s in CIRC]); n = len(CIRC); q = len(a); F = outward(P, [[i*n+j, ((i+1) % q)*n+j, ((i+1) % q)*n+(j+1) % n, i*n+(j+1) % n] for i in range(q) for j in range(n)]); return add(put(P @ rot("x", lean).T, at, turn), F, m, **k)
def spike(a, b, r, m, n=7, **k):
    a, b = A(a, float), A(b, float); d = b-a; H = np.linalg.norm(d); d /= H; s = np.cross(d, (.3, 1, .2)); s /= np.linalg.norm(s); u = np.cross(d, s); P = [a+d*H*h+(s*math.cos(t)+u*math.sin(t))*r*q for h, q in ((0, 1), (.35, .78), (.75, .34), (1, .02)) for t in np.linspace(0, 2*np.pi, n+1)[:-1]]; return add(P, outward(P, [[i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j] for i in range(3) for j in range(n)]), m, **k)
def rivets(pts, r, m="gold"): [ball(r, m, p, s=(1, .6, 1)) for p in pts]
def grip(a, b, r, m="leather", pommel="gold", wraps=7):
    a, b = A(a, float), A(b, float); tube([a, (a+b)/2, b], r, m, n=12)
    for i in range(wraps): c = a+(b-a)*(i+.5)/wraps; ang = math.degrees(math.atan2(b[0]-a[0], b[2]-a[2])); L([(-.03, r*.9), (-.015, r*1.18), (.015, r*1.18), (.03, r*.9)], m, c, ang+12, tint=1.5, n=16)
    if pommel: ball(r*1.75, pommel, b)
def heart(k=1.): t = np.linspace(0, 2*np.pi, 40)[:-1]; return np.column_stack([16*np.sin(t)**3, 13*np.cos(t)-5*np.cos(2*t)-2*np.cos(3*t)-np.cos(4*t)+2])/17*k

# ---- the eleven parts --------------------------------------------------------------------------------------------------------
def iron_spike():
    """A big square nail."""
    T = 42; q = lambda x, z: rot("y", T) @ A((x, 0, z)); P, F = lathe([(-1.12, .015), (-.70, .17), (.55, .20), (.62, .20)], n=4); P = np.stack([P[:, 1], P[:, 2], P[:, 0]], 1) @ rot("z", 20).T; add(put(P, turn=T), F, "iron", 2.3, flat=True)
    B((.74, .62, .20), "iron", q(0, .72), T, edge=.35, tint=2.6, rough=.02); B((.50, .44, .10), "iron", q(0, .86), T, edge=.5, tint=2.2, rough=.03)
def glow_shard():
    G = "gem:.42,.10,.95,1.6"; gem(.40, G, (0, 0, .08), 6, 2.25, turn=14); gem(.24, G, (-.48, .1, -.25), 5, 2.2, turn=-22); gem(.21, G, (.50, -.05, -.30), 5, 2.3, turn=36); gem(.13, G, (.16, -.3, -.55), 5, 2.0, turn=24); B((1.15, .8, .42), "rock", (0, .1, -.80), edge=.5, rough=.10)
def heart_stone():
    plate(heart(.80), .20, "gem:.95,.03,.07,.85", inset=.17, ridge=.16, fine=0, flat=False); P = heart(.94); tube([(x, .04, z) for x, z in np.vstack([P[::3], P[:1]])], .075, "bronze", n=90); [B((.15, .2, .30), "gold", (x, -.10, z), t, edge=.3) for x, z, t in ((-.70, -.05, -22), (.70, -.05, 22), (0, -.90, 90))]
def plate_scrap():
    """A torn shoulder piece: three curved plates one under the other."""
    for i, (r, z) in enumerate(((.98, -.50), (.86, -.16), (.70, .20))):
        n, m = 25, 9; P = []; a = np.linspace(-1.28, 1.28, n)
        for j in range(m): t = j/(m-1); P += [(r*(1+.05*t)*math.sin(x), -r*.62*math.cos(x)-.05*t, z+.62*math.cos(x*.9)*.55-.36*t-(.10*abs(math.sin(x*7+i)) if j == m-1 and i == 0 else 0)) for x in a]
        F = [[j*n+k, (j+1)*n+k, (j+1)*n+k+1, j*n+k+1] for j in range(m-1) for k in range(n-1)]; add(P, F, "steel", tint=1.25-.08*i, rough=.012); tube([P[(m-1)*n+k] for k in range(n)], .035 if i else .02, "steel", n=60, tint=1.7); tube([P[k] for k in range(n)], .03, "gold", n=60) if i == 2 else None; rivets([A(P[4*n+k])*A((1.03, 1.05, 1)) for k in (3, n-4)], .06)
    ball(.34, "steel", (0, -.12, .60), s=(1.5, 1.2, .62), tint=1.35)
def woven_charm():
    """A charm to hang over a bed: a hoop, a woven net, three feathers."""
    c = A((0, 0, .32)); ring(.62, .075, "leather", c, tint=2.4); n = 9
    for k, (r0, r1) in enumerate(((.58, .43), (.43, .28), (.28, .13))):
        for i in range(n): a0 = 2*math.pi*(i+k*.5)/n; a1 = a0+math.pi/n; a2 = a0+2*math.pi/n; p = lambda r, a: c+A((r*math.cos(a), -.03, r*math.sin(a))); [spike2(p(r0, x), p(r1, a1), .016, "bone") for x in (a0, a2)]
    gem(.13, "gem:.10,.45,1,1.6", c+A((0, -.10, 0)), 8, 1.0); [ball(.05, "azure", c+A((.62*math.cos(t), -.08, .62*math.sin(t))), tint=1.6) for t in np.arange(6)*math.pi/3+.5]
    for x, z, t, m, k in ((-.46, -.18, 10, "azure", .92), (.46, -.18, -10, "azure", .92), (0, -.32, 0, "bone", 1.1)): tube([(x, 0, z+.16), (x, -.03, z), (x, -.03, z-.06)], .02, "leather", n=8); ball(.06, "gold", (x, -.04, z-.04)); feather((x, -.05, z-.08), 180+t, k, m)
def spike2(a, b, r, m): P, F = sweep(A([a, (A(a)+A(b))/2, b]), (0, 1, 0), [r]*3, [r]*3, CIRC[::3]); add(P, F, m, tint=1.2)
def feather(at, turn, k, m): plate([(0, 0), (.10, .08), (.17, .30), (.13, .52), (.02, .74), (-.10, .54), (-.16, .30), (-.10, .08)], .02, m, inset=.05, ridge=.03, fine=3, at=at, turn=turn, k=k, tint=1.5)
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
    """Five round glass beads on a cord, white stripes round each."""
    q = [(-.78, .30, .27, "azure"), (-.50, -.22, .33, "crimson"), (.04, -.44, .38, "green"), (.57, -.20, .33, "gold"), (.80, .32, .27, "violet")]; tube([(-.52, .1, .92), (-.80, .05, .55)]+[(x, 0, z) for x, z, _, _ in q]+[(.82, .05, .58), (.50, .1, .92)], .04, "leather", n=60, tint=2.6)
    for x, z, r, c in q: ball(r, c, (x, 0, z), tint=2.2, coat=True); [ring(r*.93, r*.10, "bone", (x, h*r, z), lean=70, turn=30, tint=1.6) for h in (0,)]; ball(r*.17, "bone", (x-r*.35, -r*.82, z+r*.42), s=(1.3, .4, .8), tint=2.)
def sand_glass():
    G = "gem:.35,.75,.85,.25"; L([(-.62, .40), (-.45, .42), (-.15, .16), (0, .07), (.15, .16), (.45, .42), (.62, .40)], G, turn=12, n=40); L([(-.60, .43), (-.42, .34), (-.30, .02)], "glow:1,.62,.18,2.2", (0, -.02, 0), 12); L([(.18, .06), (.36, .39), (.40, .03)], "glow:1,.62,.18,1.6", (0, -.16, 0), 12)
    for z in (-.72, .72): c = rot("y", 12) @ A((0, 0, z)); L([(-.10, .52), (-.06, .60), (.06, .60), (.10, .52), (.11, .01)], "bronze", c, 12); L([(-.11, .01), (-.10, .52)], "bronze", c, 12)
    for x, y in ((-.48, -.22), (.48, -.22), (0, .5)): u = rot("y", 12); tube([u @ A((x, y, -.68)), u @ A((x*1.04, y, 0)), u @ A((x, y, .68))], [.05, .075, .05], "gold", n=20)
def leech_tooth():
    tube([(-.38, 0, .72), (-.34, -.05, .2), (-.02, -.05, -.42), (.52, 0, -.90)], [.36, .33, .21, .012], "bone", n=40); tube([(.02, -.06, -.36), (.26, -.05, -.66), (.52, -.02, -.90)], [.235, .15, .03], "crimson", n=20, tint=1.4); L([(-.16, .36), (-.12, .45), (.10, .46), (.16, .36), (.17, .01)], "gold", (-.40, 0, .74), -4); ring(.17, .05, "gold", (-.41, 0, 1.0)); ball(.13, "gem:.95,.02,.05,1.6", (-.39, -.42, .74)); ball(.10, "gem:.95,.02,.05,1.1", (.70, -.1, -.52), s=(1, 1, 1.4))
def fine_needle():
    """One long needle with an eye and a drop of poison at its point."""
    a, b = A((.80, 0, .92)), A((-.72, 0, -.74)); spike(a, b, .115, "steel", n=9, tint=2.0); ring(.17, .06, "steel", (.87, 0, 1.0), turn=43, squash=1.7, tint=1.9); L([(-.05, .13), (0, .18), (.05, .13)], "gold", (.66, 0, .77), 43, n=20); L([(-.04, .11), (0, .16), (.04, .11)], "gold", (.50, 0, .59), 43, n=20)
    ball(.17, "gem:.35,.95,.10,1.4", (-.78, -.05, -.90), s=(1, 1, 1.15)); tube([(.92, 0, 1.06), (1.0, -.1, .55), (.70, -.15, .10), (.98, -.1, -.40)], .03, "violet", n=30, tint=2.4)
def quick_string():
    """A hank of new bowstring, tied in the middle, a loop at each end."""
    for i in range(7): x = (i-3)*.085; k = 1-.05*abs(i-3); tube([(x*.4, -.05*(i % 2), 0), (x+.34*k, -.08*(i % 2), .42), (x*1.2+.12, 0, .86*k), (x-.24*k, .05, .50), (x*.4, 0, 0), (x+.24*k, 0, -.50), (x*1.2-.12, -.05, -.86*k), (x-.34*k, -.08*(i % 2), -.42), (x*.4, -.05, 0)], .040, "bone", n=90, tint=1.25 if i % 2 else 1.05)
    [L([(-.05, .20), (0, .24), (.05, .20)], "crimson", (0, -.02, z), n=20, tint=1.6) for z in (-.13, -.045, .045, .13)]; tube([(.10, -.2, -.02), (.52, -.25, .02), (.80, -.2, -.24)], .036, "bone", n=24); ring(.13, .036, "bone", (.88, -.18, -.38), squash=1.3)
def iron_body():
    """The sign of Jinwoo's spec: a chest of iron."""
    plate([(-.40, .86), (-.18, .70), (0, .64), (.18, .70), (.40, .86), (.86, .74), (.98, .38), (.70, .16), (.60, -.30), (.46, -.92), (0, -1.0), (-.46, -.92), (-.60, -.30), (-.70, .16), (-.98, .38), (-.86, .74)], .20, "steel", inset=.14, ridge=.10, fine=2, tint=1.2)
    [ball(.36, "steel", (s*.33, -.18, .30), s=(1.05, .62, .74), tint=1.35) for s in (-1, 1)]; [ball(.17, "steel", (s*.17, -.26, z), s=(1, .62, .74), tint=1.3) for s in (-1, 1) for z in (-.14, -.40, -.66)]; [ball(.28, "gold", (s*.82, -.08, .52), s=(1, .8, 1)) for s in (-1, 1)]; tube([(-.44, -.16, -.90), (0, -.30, -.96), (.44, -.16, -.90)], .06, "gold", n=20)
# ---- the nine middle parts -----------------------------------------------------------------------------------------------------
def stone_maul():
    """A block of stone on a short grip."""
    T = 32; q = lambda x, z: tuple(rot("y", T) @ A((x, 0, z))+A((.06, 0, 0))); tube([q(0, .55), q(0, -.3), q(0, -1.08)], [.10, .105, .10], "wood", n=14, tint=1.3); B((1.62, .92, .86), "rock", q(0, .42), T, edge=.22, tint=2.0, rough=.05); [B((.17, .99, .93), "iron", q(x, .42), T, edge=.3, tint=2.2) for x in (-.36, .36)]
    [L([(-.05, .13), (0, .15), (.05, .13)], "leather", q(0, z), T, n=16, tint=2.) for z in (-.42, -.56, -.70, -.84)]; ball(.15, "iron", q(0, -1.10), tint=1.6)
def great_heart():
    """An amber heart that glows, held in a heavy iron ring."""
    ring(.88, .15, "iron", tint=2.3); ring(.88, .05, "gold", (0, -.15, 0)); [B((.30, .36, .24), "iron", (.88*math.cos(a), -.02, .88*math.sin(a)), 90-math.degrees(a), edge=.35, tint=1.7) for a in (math.pi/4, 3*math.pi/4, 5*math.pi/4, 7*math.pi/4)]; plate(heart(.58), .22, "gem:1,.30,.02,4", at=(0, -.10, -.02), inset=.12, ridge=.14); plate(heart(.25), .06, "glow:1,.62,.15,3", at=(0, -.42, 0), inset=.05)
def ring_coat():
    """A long coat of plain iron rings, belted."""
    o = [(-.30, 1.0), (0, .86), (.30, 1.0), (.62, .88), (.60, .46), (.46, .10), (.62, -.60), (.74, -.98), (.40, -1.05), (0, -.98), (-.40, -1.05), (-.74, -.98), (-.62, -.60), (-.46, .10), (-.60, .46), (-.62, .88)]; plate(o, .13, "night", inset=.08, ridge=.05, tint=2.)
    for j, z in enumerate(np.arange(-.98, .92, .118)):
        w = np.interp(z, (-1.0, -.6, .10, .46, .9), (.66, .56, .40, .54, .54))
        for x in np.arange(-w, w+.01, .128):
            u = x+.064*(j % 2)
            if abs(u) < .28-(.92-z)*1.2 or abs(u) > w: continue
            ring(.058, .019, "iron", (u, -.21+.08*abs(u), z), lean=14, tint=2.8)
    strap([(-.46, -.10, .08), (0, -.32, .02), (.46, -.10, .08)], .085, .05, "leather", side=(0, 0, 1), n=20, tint=2.2); B((.22, .12, .22), "gold", (0, -.34, .02), edge=.4); tube([(-.30, -.12, 1.0), (0, -.22, .84), (.30, -.12, 1.0)], .06, "leather", n=20, tint=2.)
def warded_cloak():
    """A pale cloak with a woven charm sewn on it."""
    n, m = 25, 14; P = []
    for j in range(m): t = j/(m-1); P += [((i/(n-1)-.5)*(1.02*min(1, .62+t*4)+.95*t**.9), .10-.13*math.cos(i*1.15)*(.35+t), .86-1.80*t) for i in range(n)]
    F = [[j*n+i, j*n+i+1, (j+1)*n+i+1, (j+1)*n+i] for j in range(m-1) for i in range(n-1)]; P, F = subdivide(A(P), F, 1); add(P, [list(f)[::-1] for f in F], "paper", tint=.95); tube([(-.98, -.02, -.94), (0, -.05, -.98), (.98, -.02, -.94)], .05, "azure", n=30, tint=1.6); tube([(-.36, .02, .86), (0, -.18, .94), (.36, .02, .86)], .10, "azure", n=20, tint=1.5)
    c = A((0, -.30, .02)); plate([(-.46, 0), (0, -.46), (.46, 0), (0, .46)], .05, "azure", at=c, inset=.05, tint=.8); [strap([c+A((d-.20, -.09, d+.20)), c+A((d, -.11, d)), c+A((d+.20, -.09, d-.20))], .035, .02, "steel", side=(.7, 0, .7), n=8, tint=1.7) for d in (-.13, 0, .13)]; [strap([c+A((d-.20, -.12, -d-.20)), c+A((d, -.13, -d)), c+A((d+.20, -.12, -d+.20))], .035, .02, "bone", side=(.7, 0, -.7), n=8, tint=1.3) for d in (-.13, 0, .13)]
    q = [c+A(p) for p in ((-.48, -.02, 0), (0, -.02, -.48), (.48, -.02, 0), (0, -.02, .48), (-.48, -.02, 0))]; [tube([q[i], (q[i]+q[i+1])/2, q[i+1]], .04, "gold", n=8) for i in range(4)]; ball(.11, "gold", (0, -.20, .90))
def sworn_hammer():
    """A slim war hammer, an hourglass in its head."""
    T = 30; q = lambda x, z, y=0: tuple(rot("y", T) @ A((x, y, z))+A((.18, 0, .30))); tube([q(0, .1), q(0, -.6), q(0, -1.62)], [.065, .07, .065], "steel", n=14, tint=1.5); [L([(-.05, .09), (0, .11), (.05, .09)], "gold", q(0, z), T, n=16) for z in (-.42, -1.05, -1.5)]
    [B((.13, .44, .52), "gold", q(x, .28), T, edge=.35) for x in (-.27, .27)]; P, F = lathe([(-.24, .20), (-.16, .20), (0, .045), (.16, .20), (.24, .20)], n=24); add(put(P, q(0, .28), T), outward(P, F), "ice", tint=1.3); B((.52, .08, .50), "night", q(0, .28, .12), T, edge=.1); ball(.11, "glow:1,.62,.15,3", q(0, .13, -.16), s=(1, .8, .7)); [tube([q(-.27, z, -.2), q(0, z, -.22), q(.27, z, -.2)], .03, "gold", n=8) for z in (.06, .50)]
    B((.42, .40, .46), "steel", q(.52, .28), T, edge=.25, tint=1.5); B((.12, .48, .56), "steel", q(.76, .28), T, edge=.3, tint=1.8); spike(q(-.30, .28), q(-.98, .10), .19, "steel", n=6, tint=1.7); spike(q(0, .48), q(0, .92), .09, "steel", n=6, tint=1.7)
def red_axe():
    """A one-handed axe with a red blade."""
    T = 28; q = lambda x, z: tuple(rot("y", T) @ A((x, 0, z))+A((-.10, 0, .10))); tube([q(.04, .80), q(0, 0), q(-.06, -.6), q(.03, -1.22)], [.085, .08, .09, .10], "wood", n=24, tint=1.3); plate([(-.10, .30), (.18, .30), (.50, .56), (.86, .74), (.96, .20), (.90, -.32), (.66, -.72), (.46, -.42), (.18, -.10), (-.10, -.10)], .11, "crimson", inset=.10, at=q(0, .34), turn=T, tint=1.15); sword([(.84, .78), (1.0, .20), (.92, -.34), (.66, -.76)], [.02, .08, .08, .02], "steel", depth=.05, at=q(0, .34), turn=T, tint=1.7)
    B((.34, .32, .52), "steel", q(-.02, .44), T, edge=.3, tint=1.4); [L([(-.05, .11), (0, .13), (.05, .11)], "leather", q(-.03, z), T, n=16, tint=2.2) for z in (-.62, -.76, -.90, -1.04)]
def tall_candle():
    """A tall candle with a blue flame on a brass dish."""
    L([(-.98, .02), (-.97, .52), (-.88, .60), (-.84, .52), (-.88, .20), (-.70, .24), (-.66, .20)], "gold"); ring(.17, .05, "gold", (.66, 0, -.84)); L([(-.86, .22), (.24, .20), (.30, .17), (.26, .02)], "bone", tint=1.25, n=30); [tube([(.20*math.sin(t), -.20*math.cos(t), .26), (.225*math.sin(t), -.225*math.cos(t), .0), (.225*math.sin(t), -.225*math.cos(t), z)], [.05, .045, .065], "bone", n=14, tint=1.3) for t, z in ((-.7, -.30), (.2, -.08), (1.0, -.44))]; tube([(0, 0, .24), (.01, 0, .34), (0, 0, .42)], .022, "night", n=6)
    L([(.30, .02), (.42, .17), (.56, .19), (.80, .10), (1.10, .005)], "glow:.10,.42,1,5", n=24); L([(.36, .01), (.44, .085), (.54, .09), (.74, .005)], "glow:.75,.93,1,9", at=(0, -.14, 0), n=16)
def ash_page():
    """One page, its edge burnt, its writing still glowing."""
    g = np.random.default_rng(4); e = [(-.62+.0*i, z) for i, z in enumerate(np.linspace(.92, -.70, 9))]+[(x, -.92) for x in np.linspace(-.46, .40, 7)]+[(.66, z) for z in np.linspace(-.55, .92, 9)]+[(x, .98) for x in np.linspace(.46, -.44, 6)]; o = [(x+g.uniform(-.06, .06), z+g.uniform(-.06, .06)) for x, z in e]
    plate([(x*1.10, z*1.07) for x, z in o], .02, "night", inset=.02, turn=9, at=(0, .06, 0), tint=1.3); plate(o, .03, "paper", inset=.03, turn=9, tint=(.52, .46, .42)); R = rot("y", 9); [tube([R @ A((x, -.09, z+.02*math.sin(x*21+z*9))) for x in np.linspace(-.42, w, 9)], .034, "glow:1,.30,.03,12", n=30) for z, w in ((.42, .40), (.20, .28), (-.02, .42), (-.24, .18), (-.46, .36))]; gem(.10, "gem:.55,.15,1,2", tuple(R @ A((-.02, -.10, .70))), 6, 1.3); [ball(r, "glow:1,.4,.06,7", p) for r, p in ((.035, (.86, -.2, .50)), (.028, (.92, -.2, .10)), (.03, (-.80, -.2, -.72)))]
def twin_string():
    """Two bowstrings twisted into one, a loop at each end."""
    d = A((.72, 0, .72)); u = A((-.7071, 0, .7071)); t = np.linspace(-1, 1, 60); [tube([d*x*.86+u*.085*math.sin(x*17+f)+A((0, -.085*math.cos(x*17+f), 0)) for x in t], .068, m, n=260, tint=c) for f, m, c in ((0, "bone", 1.25), (math.pi, "leather", 3.2))]
    [ring(.17, .06, m, tuple(d*s*1.05), turn=45, squash=1.35, tint=1.3) for s, m in ((1, "bone"), (-1, "bone"))]; [L([(-.07, .17), (-.03, .20), (.03, .20), (.07, .17)], "gold", tuple(d*s*.84), 45, n=20) for s in (-1, 1)]
# ---- boots -------------------------------------------------------------------------------------------------------------------
def iron_soles():
    shoe("steel", "gold"); [strap([(x, -.33, -.84), (x+.03, -.30, z), (x+.05, 0, z+.07), (x+.03, .30, z)], .13, .05, "iron", side=(1, 0, 0), n=20, tint=1.5) for x, z in ((.60, -.52), (.38, -.42), (.14, -.27))]; plate([(-.64, .72), (-.60, -.15), (-.28, -.42), (.04, -.12), (.10, .72), (-.27, .92)], .07, "steel", at=(0, -.36, 0), inset=.07, ridge=.08); rivets([(-.50, -.47, .6), (-.05, -.47, .6), (-.28, -.47, -.2)], .06)
def still_soles():
    """Heavy and rooted: a dark boot chained to a stone."""
    shoe("azure", "steel"); B((1.72, .82, .30), "rock", (.13, 0, -.94), edge=.35, tint=1.9, rough=.03); [ring(.12, .042, "steel", (-.62+.19*i, -.36, -.12-.05*i), lean=0 if i % 2 else 70, turn=100, squash=1.2, tint=1.7) for i in range(5)]; strap([(-.64, -.12, -.06), (-.30, -.40, -.12), (.04, -.12, -.10)], .09, .05, "gold", side=(0, 0, 1), n=20); strap([(.36, -.30, -.80), (.38, -.29, -.44), (.40, 0, -.34)], .08, .05, "steel", side=(1, 0, 0), n=16, tint=1.5)
def quick_soles():
    shoe("leather", "gold"); [plate([(0, 0), (.22, .10), (.62+.10*i, .32+.02*i), (.92-.09*i, .62-.04*i), (.40, .42), (.05, .20)], .03, "bone", at=(-.34-.02*i, -.40-.03*i, .32-.20*i), turn=-118+9*i, inset=.03, k=1.05-.12*i, tint=(1.1, 1., .75)) for i in range(4)]; ball(.12, "gem:1,.75,.1,1.6", (-.32, -.46, .28)); strap([(.12, -.32, -.80), (.16, -.30, -.30), (.19, 0, -.18)], .08, .05, "gold", side=(1, 0, 0), n=16)
def clear_soles():
    """A light low shoe of clear glass."""
    shoe("glass:.55,.92,.95", "gold", tall=-.62); strap([(-.62, -.05, -.62), (0, -.36, -.66), (.85, -.1, -.70)], .05, .03, "gold", side=(0, 0, 1), n=30); plate([(0, -.18), (.20, 0), (0, .18), (-.20, 0)], .06, "gem:.1,.85,.75,2", at=(.18, -.38, -.22), turn=20, inset=.05); [plate([(0, -.10), (.03, 0), (0, .10), (-.03, 0)], .02, "bone", at=p, inset=.01, k=k, tint=1.6) for p, k in (((.72, -.4, .10), 2.2), ((.98, -.4, -.18), 1.3))]
# ---- fighter -----------------------------------------------------------------------------------------------------------------
def grudgebearer():
    plate([(-.38, -.46), (-.62, .30), (-.44, .92), (.10, 1.10), (.42, .96), (.30, .60), (.44, .42), (.34, .1), (.42, -.12), (.12, -.52)], .11, "iron", inset=.12, ridge=.03, turn=34, at=(.10, 0, .10)); sword([(-.20, -.44), (-.38, .3), (-.1, .92)], [.05, .06, .02], "glow:1,.22,.03,5", depth=.17, at=(.12, 0, .10), turn=34, edge="glow:1,.22,.03,5"); B((.80, .30, .20), "gold", (-.28, 0, -.36), 34, edge=.35); grip((-.34, 0, -.44), (-.70, 0, -.95), .10); plate(heart(.17), .10, "gem:1,.05,.04,2", at=(-.27, -.17, -.36), turn=34, inset=.03)
def counterweight():
    """A merchant's iron weight with a handle, scales on its face."""
    T = 10; q = lambda x, y, z: put(A([(x, y, z)]), turn=T)[0]; P, F = lathe([(-.88, .02), (-.87, .98), (-.78, 1.10), (.20, .76), (.30, .66), (.31, .02)], n=4); P = np.stack([P[:, 1]*.94, P[:, 2]*.6, P[:, 0]], 1) @ rot("z", 0).T; P = np.stack([P[:, 0], P[:, 1], P[:, 2]], 1); R = rot("z", 45); P0, F0 = lathe([(-.88, .02), (-.87, 1.20), (-.76, 1.34), (.18, .92), (.30, .80), (.31, .02)], n=4); P0 = np.stack([P0[:, 1], P0[:, 2], P0[:, 0]], 1) @ R.T; P0[:, 1] *= .55; add(put(P0, turn=T), F0, "iron", 2.5, flat=True)
    tube([q(-.34, 0, .24), q(-.40, 0, .62), q(0, 0, .96), q(.40, 0, .62), q(.34, 0, .24)], .10, "steel", n=40, tint=1.4); S = lambda pts, r: tube([q(x, -.60+.14*z, z) for x, z in pts], r, "gold", n=16)
    S([(0, -.70), (0, -.35), (0, .02)], .045); S([(-.40, -.10), (0, -.03), (.40, -.18)], .04); S([(-.20, -.70), (0, -.72), (.20, -.70)], .045)
    for s, z in ((-1, -.12), (1, -.20)): S([(s*.40, z), (s*.52, z-.26)], .02); S([(s*.40, z), (s*.28, z-.26)], .02); S([(s*.56, z-.27), (s*.40, z-.37), (s*.24, z-.27)], .045)
def unfallen_sash():
    strap([(-.95, .25, .30), (-.50, -.2, .20), (0, -.36, .12), (.50, -.2, .22), (.95, .25, .36)], [.24, .27, .20, .27, .24], .10, "crimson", side=(0, 0, 1), tint=1.25); strap([(-.95, .20, .46), (0, -.33, .26), (.95, .22, .52)], .035, .13, "gold", side=(0, 0, 1)); strap([(.02, -.40, .05), (-.16, -.44, -.35), (-.42, -.35, -.65), (-.40, -.30, -1.0)], [.12, .24, .28, .33], .06, "crimson", side=(1, 0, .3), tint=1.4); strap([(.08, -.40, .05), (.28, -.48, -.30), (.30, -.38, -.62), (.56, -.30, -.92)], [.12, .22, .25, .30], .06, "crimson", side=(1, 0, -.2), tint=1.1)
    B((.42, .34, .40), "crimson", (.02, -.42, .10), 12, edge=.6, tint=1.6); ring(.28, .06, "gold", (.02, -.58, .10)); plate(heart(.15), .07, "gem:1,.55,.1,2", at=(.02, -.64, .10), inset=.03); [strap([(x-.16, -.36, z), (x+.16, -.40, z-.02)], .04, .10, "gold", side=(0, 0, 1), n=8) for x, z in ((-.42, -.90), (.50, -.84))]
# ---- tank --------------------------------------------------------------------------------------------------------------------
def torso(m, tint=1.): plate([(-.52, .80), (-.24, .62), (0, .54), (.24, .62), (.52, .80), (.74, .50), (.62, .05), (.54, -.62), (.0, -.88), (-.54, -.62), (-.62, .05), (-.74, .50)], .16, m, inset=.13, ridge=.20, fine=2, tint=tint)
def nettle_mail():
    """A shirt of dark violet leaves, a bramble wound across it."""
    o = [(-.34, .78), (0, .62), (.34, .78), (.66, .66), (1.02, .10), (.74, -.10), (.56, .16), (.56, -.86), (.28, -.94), (0, -.86), (-.28, -.94), (-.56, -.86), (-.56, .16), (-.74, -.10), (-1.02, .10), (-.66, .66)]; plate(o, .15, "steel", inset=.10, ridge=.10, tint=1.25)
    for j, z in enumerate(np.arange(.56, -.86, -.19)):
        w = .46 if z < .12 else .46+.44*max(0, 1-abs(z-.36)*2.0)
        for x in np.arange(-w, w+.01, .215): plate([(-.12, .10), (.12, .10), (.13, -.06), (0, -.24), (-.13, -.06)], .022, "violet", inset=.03, ridge=.02, at=(x+.107*(j % 2), -.25-.012*j+.09*abs(x), z), tint=(.70, .85, 1.0))
    tube([(-.34, -.14, .78), (0, -.24, .60), (.34, -.14, .78)], .055, "gold", n=20); tube([(x, -.20, -.90+.05*math.cos(x*9)) for x in np.linspace(-.54, .54, 9)], .045, "gold", n=30)
    v = smooth_path([(-.88, -.20, .30), (-.40, -.40, .42), (.10, -.44, .10), (-.12, -.44, -.30), (.34, -.42, -.52), (.62, -.24, -.86)], 60); tube(v[::4], .062, "crimson", n=80, tint=1.1)
    for i in range(3, 58, 6): d = (-1)**(i//6); t = v[i+1]-v[i-1]; t /= np.linalg.norm(t); s = np.cross(t, (0, 1, 0))*d; spike(v[i], v[i]+s*.24+t*.08+A((0, -.10, 0)), .055, "crimson", n=6, tint=2.2)
def hood(m, inner, trim):
    a = np.linspace(-2.2, 2.2, 21); P = []; rows = [(.78, .30, .16), (.62, .56, .10), (.30, .66, -.16), (0, .70, -.18), (-.40, .86, -.12), (-.92, 1.0, 0)]
    for z, r, y in rows: P += [(r*math.sin(t)*(1 if abs(t) < 9 else 0), r*.62*math.cos(t)+.10, z+(.10*math.cos(t) if z > .5 else 0)) for t in a]
    n = len(a); F = [[i*n+j, i*n+j+1, (i+1)*n+j+1, (i+1)*n+j] for i in range(len(rows)-1) for j in range(n-1)]; P, F = subdivide(A(P), F, 1); P = P+normals(P, F)*(.035*np.sin(np.arctan2(P[:, 0], P[:, 1])*11)*np.clip(.4-P[:, 2], 0, 1))[:, None]; add(P, F, m, tint=1.2); ball(.52, inner, (0, .05, .28), s=(.86, .6, .95)); add(P*A((.95, .9, .97)), F, inner)
    for s in (-1, 1): e = [A((r*math.sin(2.2*s), r*.62*math.cos(2.2)+.06, z)) for z, r, y in rows]; tube(e, .045, trim, n=40)
def hushcloak():
    hood("azure", "night", "steel"); tube([(-.24, -.10, .80), (0, -.10, .86), (.24, -.10, .80)], .045, "steel", n=12); [ball(.055, "glow:.35,.8,1,9", (x, -.42, .30), s=(1.7, 1, .6)) for x in (-.16, .16)]; ring(.17, .05, "gold", (0, -.50, -.36)); gem(.12, "gem:.2,.6,1,2", (0, -.52, -.36), 8, 1.1); [strap([(s*.42, -.42, -.40), (s*.2, -.50, -.36), (s*.1, -.50, -.36)], .05, .04, "gold", side=(0, 0, 1), n=10) for s in (-1, 1)]
def slowheart():
    """A tortoise from above, a heart on its shell."""
    G = "green"; [ball(.27, G, (s*.66, .05, z), s=(1.25, .6, .8), tint=1.2) for s in (-1, 1) for z in (.44, -.50)]; ball(.32, G, (0, .02, .96), s=(.85, .7, 1.1), tint=1.35); [ball(.045, "night", (s*.13, -.17, 1.02)) for s in (-1, 1)]; spike((0, .1, -.72), (0, .1, -1.12), .09, G)
    P, F = lathe([(0, .82), (.10, .86), (.22, .80), (.42, .58), (.54, .30), (.58, .02)], n=40); P = np.stack([P[:, 1]*.92, -P[:, 0], P[:, 2]*1.02], 1); add(P, F, "wood", tint=1.2); ring(.80, .075, G, (0, -.08, 0), squash=1.08, tint=1.3)
    for i in range(6): t = i*math.pi/3+math.pi/6; plate([(-.21, -.15), (.21, -.15), (.31, .16), (-.31, .16)], .05, "leather", at=(.57*math.cos(t)*.92, -.34, .57*math.sin(t)), turn=90-math.degrees(t), inset=.05, ridge=.04, tint=(1.9, 1.8, 1.2))
    plate(heart(.36), .10, "gem:.25,.95,.45,1.6", at=(0, -.60, -.02), inset=.08, ridge=.07)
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
    """A sickle, rusted through, with teeth."""
    a = np.linspace(-.55, 2.75, 40); c = A((.10, 0, .26)); o = [(c[0]+.86*math.cos(t), c[2]+.80*math.sin(t)) for t in a]; k = [(c[0]+(.86-.40*math.sin(math.pi*min(1, (3.05-t)/3.6))**.8-(.09 if i % 5 == 0 else 0))*math.cos(t), c[2]+(.80-.40*math.sin(math.pi*min(1, (3.05-t)/3.6))**.8-(.09 if i % 5 == 0 else 0))*math.sin(t)) for i, t in enumerate(a)]
    n = len(a); P = [(x, 0, z) for x, z in o]+[((x*.45+u*.55), y, (z*.45+w*.55)) for y in (-.09, .09) for (x, z), (u, w) in zip(o, k)]+[(x, 0, z) for x, z in k]; F = []
    for i in range(n-1): F += [[i, i+1, n+i+1, n+i], [n+i, n+i+1, 3*n+i+1, 3*n+i], [i+1, i, 2*n+i, 2*n+i+1], [2*n+i+1, 2*n+i, 3*n+i, 3*n+i+1]]
    add(P, F, "rust", tint=.85); s = A((o[0][0]*.5+k[0][0]*.5, 0, o[0][1]*.5+k[0][1]*.5)); L([(-.09, .10), (-.05, .15), (.05, .15), (.09, .10)], "iron", s, 40, n=20, tint=2.2); grip(s, s+A((-.62, 0, -.78)), .095, pommel="iron")
# ---- mage --------------------------------------------------------------------------------------------------------------------
def cinderbook():
    T = -14; yaw = rot("z", 24); W = lambda P: put(A(P) @ yaw.T, turn=T)
    def b(size, at, m, **k): P, F = block(size, at, edge=k.pop("edge", .12), cuts=2); add(W(P), F, m, **k)
    b((1.22, .09, 1.60), (0, -.24, 0), "crimson", tint=.75); b((1.22, .09, 1.60), (0, .24, 0), "crimson", tint=.6); b((1.10, .40, 1.46), (.04, 0, 0), "paper"); b((.12, .56, 1.60), (-.60, 0, 0), "leather", edge=.4)
    for x, z in ((.48, .66), (.48, -.66), (-.48, .66), (-.48, -.66)): b((.30, .14, .32), (x, -.26, z), "gold", edge=.4)
    P = [W([(.32*math.cos(a), -.32, .32*math.sin(a)*1.1)])[0] for a in np.linspace(0, 2*math.pi, 9)]; tube(P, .05, "gold", n=50); F_ = [(0, -.26), (.17, -.12), (.15, .08), (.05, .30), (.02, .12), (-.08, .16), (-.16, -.06), (-.12, -.20)]; Q = put(A([(0, 0, 0)])); c = W([(0, -.34, 0)])[0]; plate(F_, .06, "glow:1,.38,.05,7", at=c, turn=T, inset=.03, k=1.05); [ball(.03, "glow:1,.5,.1,10", p) for p in ((.55, -.6, .95), (.30, -.6, 1.02), (.75, -.6, .72), (-.10, -.5, .98))]
def hollow_star():
    """A star with nothing in its middle."""
    a = np.arange(8)*math.pi/4; [plate([(-.24, .30), (0, 1.12 if i % 2 == 0 else .72), (.24, .30), (0, .22)], .13, "violet" if i % 2 else "azure", at=(0, 0, 0), turn=45*i, inset=.09, ridge=.08, tint=2.2) for i in range(8)]; ring(.42, .11, "steel", tint=1.8); ring(.42, .05, "gold", (0, -.11, 0)); ball(.30, "night", (0, .12, 0), s=(1, .3, 1), tint=.5); ring(.31, .025, "glow:.65,.55,1,5", (0, -.06, 0))
def frostglass():
    """A hand mirror, frozen at the edge."""
    c = .36; t = np.linspace(0, 2*np.pi, 25)[:-1]; plate([(.54*math.cos(x), c+.62*math.sin(x)) for x in t], .04, "ice", inset=.05, tint=1.1); tube([(.60*math.cos(x), 0, c+.68*math.sin(x)) for x in np.linspace(0, 2*np.pi, 25)], .085, "steel", n=80, tint=1.8); grip((0, 0, -.42), (0, 0, -1.0), .10, "azure", "steel")
    [strap([(x-.16, -.09, z-.20), (x, -.09, z), (x+.16, -.09, z+.20)], [.01, .05, .01], .01, "bone", side=(.7, 0, -.7), tint=1.6, n=10) for x, z in ((-.16, .52), (.02, .44))]
    I = "gem:.55,.88,1,1.2"; [gem(r, I, (x, -.12, z), 5, 2.4, turn=u) for r, x, z, u in ((.15, -.56, .02, -48), (.11, -.34, -.18, -24), (.17, .54, -.02, 50), (.11, .30, -.20, 22), (.10, .66, .30, 74), (.09, -.68, .28, -72))]
def ash_veil():
    """A still pale face under a grey veil. The hem still burns."""
    hood("steel_cloth", "steel_cloth", "steel_cloth"); ball(.44, "bone", (0, -.16, .24), s=(.82, .74, 1.16), tint=1.25); tube([(0, -.10, -.10), (0, -.10, -.50)], [.20, .24], "bone", tint=1.05, n=8); plate([(-.62, -.50), (0, -.34), (.62, -.50), (.80, -.98), (-.80, -.98)], .12, "violet", at=(0, -.30, 0), inset=.08, ridge=.08, tint=1.5)
    [tube([(s*.09, -.50, .24), (s*.19, -.49, .205), (s*.28, -.42, .25)], [.012, .030, .012], "night", n=14) for s in (-1, 1)]; tube([(0, -.50, .26), (0, -.56, .08)], [.02, .05], "bone", n=8, tint=1.2); tube([(-.10, -.47, -.05), (0, -.50, -.065), (.10, -.47, -.05)], [.012, .035, .012], "crimson", n=12, tint=1.2)
    tube([(-.40, -.30, .52), (0, -.54, .56), (.40, -.30, .52)], .045, "gold", n=24); gem(.10, "gem:1,.35,.05,2", (0, -.60, .56), 6, 1.4); [tube([(s*.44, -.40, .30), (s*.60, -.46, -.20), (s*.74, -.50, -.70), (s*.90, -.40, -.98)], .035, "glow:1,.32,.04,5", n=40) for s in (-1, 1)]
# ---- support -----------------------------------------------------------------------------------------------------------------
def kind_lantern():
    L([(-.52, .30), (-.30, .44), (.20, .44), (.42, .30)], "gem:1,.62,.18,1.1", n=6); ball(.18, "glow:1,.85,.45,14", (0, -.2, -.05), s=(1, 1, 1.5)); L([(-.20, .30), (-.14, .54), (-.02, .56), (.02, .40)], "bronze", (0, 0, -.60), n=6); L([(0, .56), (.06, .58), (.22, .34), (.40, .12), (.46, .02)], "bronze", (0, 0, .36), n=6); [tube([(.45*math.cos(t), .45*math.sin(t), -.62), (.50*math.cos(t), .50*math.sin(t), -.1), (.45*math.cos(t), .45*math.sin(t), .40)], .045, "gold", n=12) for t in np.arange(6)*math.pi/3]; tube([(-.40, 0, .52), (-.36, 0, .92), (0, 0, 1.10), (.36, 0, .92), (.40, 0, .52)], .045, "iron", n=30, tint=1.8); ball(.08, "gold", (0, -.05, .84)); plate(heart(.12), .05, "gold", at=(0, -.50, -.70), inset=.02)
def pactstone():
    """A standing stone with two joined rings on it."""
    plate([(-.62, -.78), (-.66, .20), (-.52, .72), (-.14, 1.02), (.26, .94), (.58, .60), (.66, .05), (.60, -.78)], .26, "rock", inset=.13, ridge=.03, tint=(2.0, 1.95, 1.9), rough=.03); B((1.62, .86, .30), "rock", (0, 0, -.92), edge=.4, tint=1.4, rough=.05)
    ring(.31, .085, "gold", (-.19, -.36, .20), lean=5); ring(.31, .085, "steel", (.19, -.41, .20), lean=-5, tint=1.7); [strap([(x, -.33, -.60), (x+.05, -.33, -.48), (x, -.33, -.36)], .03, .02, "night", side=(1, 0, 0), n=8) for x in (-.36, -.12, .12, .36)]
ALL = [k for k, v in list(globals().items()) if callable(v) and getattr(v, "__code__", None) and v.__code__.co_argcount == 0 and v.__module__ == "__main__" and k not in ("main",)]
def main():
    out = Path(sys.argv[1]); size = int((sys.argv[2:] or [512])[0]); samples = int((sys.argv[3:] or [32])[0]); want = sys.argv[4:] or ALL; out.mkdir(parents=True, exist_ok=True)
    for name in want:
        MATS.clear(); bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; globals()[name]()
        # one light for every thing: warm key upper left, ember from below right, cold edge from behind
        scene.lamp("key", (-2.6, -3.6, 4.0), 210, 1.0, (1, .90, .76), (0, 0, 0)); scene.lamp("ember", (2.8, -1.6, -2.2), 120, 1.2, (1, .42, .14), (0, 0, 0)); scene.lamp("edge", (2.2, 3.0, 3.0), 260, .8, (.45, .72, 1), (0, 0, 0)); scene.lamp("front", (.3, -5, .8), 95, 3.0, (.92, .96, 1), (0, 0, 0)); scene.lamp("left", (-3.0, 2.6, .5), 110, .8, (.7, .8, 1), (0, 0, 0))
        w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.20, .24, .32, 1); b.inputs[1].default_value = .32
        scene.camera((0, 0, .0), 8, 10, 9); d = s.camera.data; d.type = "ORTHO"; d.ortho_scale = 2.45
        s.render.film_transparent = True; s.render.image_settings.color_mode = "RGBA"; scene.render(str(out/f"{name}.png"), size, size, samples, .15); print("ITEM", name, flush=True)
if __name__ == "__main__": main()

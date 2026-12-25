"""Ability pictures: a hero in the middle of his move, drawn by shoot.py, and the force of it painted round him."""
import math
import numpy as np, cv2
from PIL import Image
from finish import paint, noise, kuwahara
N = 512
def grid(cx, cy): y, x = np.mgrid[0:N, 0:N].astype("f4"); return x-cx*N, y-cy*N
def screen(c, l): return 1-(1-np.clip(c, 0, 1))*(1-np.clip(l, 0, 1))
HOT = [(0, (.10, .01, 0)), (.35, (.75, .12, .02)), (.65, (1, .48, .08)), (.88, (1, .86, .42)), (1, (1, .99, .88))]; COLD = [(0, (0, .02, .10)), (.35, (.05, .22, .75)), (.65, (.20, .62, 1)), (.88, (.66, .93, 1)), (1, (1, 1, 1))]; GOLD = [(0, (.10, .04, 0)), (.35, (.62, .30, .04)), (.65, (1, .68, .18)), (.88, (1, .92, .55)), (1, (1, 1, .92))]; LEAF = [(0, (.02, .06, 0)), (.35, (.18, .42, .04)), (.65, (.55, .86, .18)), (.88, (.88, 1, .55)), (1, (1, 1, .9))]
def ramp(v, table): v = np.clip(v, 0, 1); return np.stack([np.interp(v, [t for t, _ in table], [c[i] for _, c in table]) for i in range(3)], -1).astype("f4")
def burst(cx, cy, r, seed, spikes=26, thin=.5):
    x, y = grid(cx, cy); a = np.arctan2(y, x); d = np.hypot(x, y)/(r*N); q = np.random.default_rng(seed); s = np.zeros((N, N), "f4")
    for _ in range(spikes): t = q.uniform(-math.pi, math.pi); w = q.uniform(.03, .10)*thin; l = q.uniform(.5, 1.25); da = np.abs((a-t+math.pi) % (2*math.pi)-math.pi); s = np.maximum(s, np.clip(1-da/(w*(1-np.clip(d/l, 0, 1)*.85)+1e-4), 0, 1)*np.clip(1-d/l, 0, 1)*1.5)
    return np.clip(s+np.exp(-(d/.30)**2)*1.2, 0, 1)
def streaks(cx, cy, seed, n=60, inner=.35, outer=1.1, w=.012):
    x, y = grid(cx, cy); a = np.arctan2(y, x); d = np.hypot(x, y)/N; q = np.random.default_rng(seed); s = np.zeros((N, N), "f4")
    for _ in range(n): t = q.uniform(-math.pi, math.pi); r0 = q.uniform(inner, .55); da = np.abs((a-t+math.pi) % (2*math.pi)-math.pi)*d; s = np.maximum(s, np.clip(1-da/(w*q.uniform(.4, 1.3)*np.clip((d-r0)*4, 0, 1)+1e-4), 0, 1)*(d > r0)*q.uniform(.3, 1))
    return s
def swoosh(pts, w, seed=1):
    """A brushed trail: a soft dark tail and a bright edge."""
    m = np.zeros((N, N), "f4"); p = np.array(pts, float)*N; t = np.linspace(0, 1, 90); u = np.linspace(0, 1, len(p)); x, y = np.interp(t, u, p[:, 0]), np.interp(t, u, p[:, 1])
    k = np.ones(13)/13; pad = lambda v: np.convolve(np.pad(v, 6, mode="edge"), k, "valid"); x, y = pad(x), pad(y)
    for i in range(89): cv2.line(m, (int(x[i]), int(y[i])), (int(x[i+1]), int(y[i+1])), float(t[i])**1.4, max(1, int(w*N*math.sin(math.pi*min(1, t[i]*.62+.12)))), cv2.LINE_AA)
    return cv2.GaussianBlur(m, (0, 0), 3)*(1+.35*noise(N, seed, 60))
def ghost(im, dx, dy, k, table, power):
    a = np.asarray(im.convert("RGBA").resize((N, N), Image.LANCZOS), "f4")/255; M = np.float32([[k, 0, (1-k)*N/2+dx*N], [0, k, (1-k)*N/2+dy*N]]); a = cv2.warpAffine(a, M, (N, N)); l = (a[..., :3].mean(-1)*.85+.12)*a[..., 3]; e = cv2.GaussianBlur(a[..., 3], (0, 0), 6); return ramp(np.clip(l*1.1, 0, 1), table)*(a[..., 3:]*power)+ramp(e*(1-a[..., 3])*1.4, table)*power*.5
# ---- one thing, one idea: the same hand as the items --------------------------------------------------------------------------
def fit(im, size, at=(.5, .5), turn=0):
    """The thing alone, turned, so large (share of the picture) and there."""
    im = im.convert("RGBA").rotate(turn, Image.BICUBIC, expand=True); im = im.crop(im.getbbox()); k = N*size/max(im.size); im = im.resize((int(im.width*k), int(im.height*k)), Image.LANCZOS); out = Image.new("RGBA", (N, N)); out.paste(im, (int(at[0]*N-im.width/2), int(at[1]*N-im.height/2))); return out
def picture(im, kind, seed, behind=None, over=None, size=256):
    import finish
    old = finish.ground
    if behind is not None: finish.ground = lambda *a, **k: screen(old(*a, **k), behind)
    try: return paint(im, kind, seed, size, fill=0, over=over)
    finally: finish.ground = old
def gauntlet(im):
    """Hundred Fists: the gauntlet, and the blow behind it."""
    s = sum(swoosh([(1.05, y), (.75, y), (.42, y)], w, i) for i, (y, w) in enumerate(((.24, .05), (.80, .06), (.52, .10)))); return picture(fit(im, .95, (.47, .5), 8), "ability", 11, ramp(np.clip(s, 0, 1)*.62, HOT)*.8)
def step(im):
    """A boot that is already somewhere else: two pale steps behind it."""
    a = np.asarray(im.convert("RGBA"), "f4")/255; a[..., :3] = np.clip(a[..., :3]**.62*1.12, 0, 1); im = fit(Image.fromarray((a*255).astype("u1")), .84, (.57, .5)); g = ghost(im, -.17, .0, 1, COLD, .60)+ghost(im, -.33, .0, 1, COLD, .34); return picture(im, "step", 3, np.clip(g, 0, 1))
def dragon(im):
    a = np.asarray(im.convert("RGBA"), "f4")/255; a[..., :3] = a[..., :3]**1.25*.92; return picture(fit(Image.fromarray((a*255).astype("u1")), 1.22, (.40, .50)), "ability", 21, ramp(burst(.62, .5, .6, 5, 14, .5)*.34, HOT)*.6)
def lic(c, al, seed, length=11):
    """Brush marks that follow the form: noise smeared along the edges of the picture."""
    g = cv2.GaussianBlur((c*al).mean(-1).astype("f4"), (0, 0), 5); gx, gy = cv2.Sobel(g, cv2.CV_32F, 1, 0, ksize=5), cv2.Sobel(g, cv2.CV_32F, 0, 1, ksize=5); jx, jy, jj = (cv2.GaussianBlur(v, (0, 0), 7) for v in (gx*gx, gy*gy, gx*gy)); a = .5*np.arctan2(2*jj, jx-jy)+math.pi/2; vx, vy = np.cos(a).astype("f4"), np.sin(a).astype("f4")
    n = cv2.GaussianBlur(np.random.default_rng(seed).normal(size=(N, N)).astype("f4"), (0, 0), 1.7); n /= n.std(); y, x = np.mgrid[0:N, 0:N].astype("f4"); out = np.zeros((N, N), "f4")
    for t in range(-length, length+1): out += cv2.remap(n, x+vx*t, y+vy*t, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
    return out/out.std()
def face(im, seed=1, zoom=None, size=512, colour=(58, 62, 74), eyes=(.5, .5)):
    """A portrait: large flat strokes that follow the form, warm light against cold shadow, one lit edge. The face is the lightest thing."""
    im = im.convert("RGBA"); im = im.crop([int(v*im.width) for v in zoom]) if zoom else im; a = np.asarray(im.resize((N, N), Image.LANCZOS), "f4")/255; al = a[..., 3:]; pre = np.concatenate([a[..., :3]*al, al], -1); small, large = kuwahara(pre, 2)*.8+pre*.2, kuwahara(kuwahara(pre, 6), 4); x, y = grid(*eyes); near = np.exp(-(np.hypot(x, y*1.25)/N/.19)**4)[..., None]; p = large*(1-near)+small*near      # fine only where eyes and mouth are
    al = np.clip(p[..., 3:], 0, 1); c = np.clip(p[..., :3]/np.maximum(al, 1e-3), 0, 1)**.84*1.12; l = c.mean(-1, keepdims=True); t = np.clip((l-.12)/.62, 0, 1); t = t*t*(3-2*t); c = c*(.52+.66*t); c = c*(np.array([.86, .95, 1.20])*(1-t)+np.array([1.07, 1.0, .91])*t); g = c.mean(-1, keepdims=True); c = g+(c-g)*1.12
    c = c*(1+.055*lic(c, al, seed)[..., None]*(1-.55*near)); edge = np.clip(al[..., 0]-cv2.warpAffine(cv2.GaussianBlur(al[..., 0], (0, 0), 2.2), np.float32([[1, 0, -5], [0, 1, 3]]), (N, N), borderMode=cv2.BORDER_REPLICATE), 0, 1)[..., None]; c += edge*np.array([.42, .62, .92])*.75
    d = np.hypot(*grid(.40, .30))/N; bg = np.array(colour, "f4")/255*(np.clip(1.25-d*1.6, .10, 1.1)*(1+.12*noise(N, seed, 160)))[..., None]; bg = kuwahara(np.clip(bg, 0, 1), 9); out = bg*(1-.5*cv2.GaussianBlur(al[..., 0], (0, 0), 11)[..., None])*(1-al)+np.clip(c, 0, 1)*al; out = np.clip(out, 0, 1); out = np.clip(out+(out-cv2.GaussianBlur(out, (0, 0), 2.2))*.55, 0, 1); return Image.fromarray((out*255+.5).astype("u1")).resize((size, size), Image.LANCZOS)
FACES = dict(jinwoo=dict(seed=3, zoom=(.17, .13, .87, .83), colour=(120, 66, 46), eyes=(.68, .53)), braum=dict(seed=4, zoom=(.08, .20, .80, .92), colour=(58, 80, 120), eyes=(.50, .60)), kite=dict(seed=5, zoom=(.10, .12, .86, .88), colour=(82, 100, 58), eyes=(.40, .56)))

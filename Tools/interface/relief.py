"""Forged metal by numbers: shapes are laid on each other as heights, then lit once from the upper left. Nothing is drawn by hand, so every size is sharp.
All places are in pixels of the finished picture; everything is worked out twice as fine and made smaller at the end."""
import math
import numpy as np, cv2
from PIL import Image, ImageDraw
from scipy.spatial import cKDTree
K = 2
MATS = {  # colour, how much it mirrors, how broad the shine is, how worn the edges look
    "steel":  ((62, 66, 75), .85, 26, 1.0), "dark": ((36, 39, 47), .60, 22, .9), "brass": ((176, 118, 46), 1.05, 30, .9), "stone": ((74, 70, 68), .12, 8, .9), "hollow": ((13, 14, 18), .10, 10, .1), "leather": ((66, 40, 27), .22, 12, .5), "blue": ((38, 74, 128), .55, 20, .7), "red": ((128, 38, 30), .55, 20, .7), "ember": ((150, 58, 18), .6, 18, .8)}
NAMES = list(MATS)
def field(h, w, seed, size):
    r = np.random.default_rng(seed); out = np.zeros((h, w), "f4"); amp = 1.
    for o in range(4): s = max(2., size/2**o); out += amp*cv2.resize(r.normal(size=(int(h/s)+3, int(w/s)+3)).astype("f4"), (w, h), interpolation=cv2.INTER_CUBIC); amp *= .5
    return out/out.std()
def curve(t, kind):
    t = np.clip(t, 0, 1); return np.sqrt(np.clip(1-(1-t)**2, 0, 1)) if kind == "round" else t if kind == "flat" else t*t*(3-2*t)
class Relief:
    def __init__(s, w, h, seed=1, at=(0, 0)):
        s.w, s.h, s.at = w, h, at; s.H = np.zeros((h*K, w*K), "f4"); s.M = np.zeros((h*K, w*K), "u1"); s.A = np.zeros((h*K, w*K), "f4"); s.G = np.zeros((h*K, w*K, 3), "f4"); s.seed = seed; r = np.random.default_rng(seed)
        n = max(20, int(w*h/130)); pts = r.uniform((0, 0), (h*K, w*K), (n, 2)); yy, xx = np.mgrid[0:h*K, 0:w*K]; d = cKDTree(pts).query(np.stack([yy.ravel(), xx.ravel()], 1), workers=1)[0].reshape(h*K, w*K).astype("f4"); s.dents = np.clip(d/(11*K), 0, 1)**2; s.soft = field(h*K, w*K, seed+1, 90*K); s.fine = field(h*K, w*K, seed+2, 5*K)
    # shapes give masks
    def _p(s, q): return [((x-s.at[0])*K*4, (y-s.at[1])*K*4) for x, y in q]
    def _draw(s, f):
        im = Image.new("L", (s.w*K*2, s.h*K*2), 0); f(ImageDraw.Draw(im), lambda q: [(x/2, y/2) for x, y in s._p(q)]); return np.asarray(im.resize((s.w*K, s.h*K), Image.BOX), "f4")/255
    def poly(s, q): return s._draw(lambda d, p: d.polygon(p(q), fill=255))
    def box(s, x0, y0, x1, y1, cut=0, r=0):
        if r: return s._draw(lambda d, p: d.rounded_rectangle([*p([(x0, y0)])[0], *p([(x1, y1)])[0]], r*K*2, fill=255))
        c = cut; return s.poly([(x0+c, y0), (x1-c, y0), (x1, y0+c), (x1, y1-c), (x1-c, y1), (x0+c, y1), (x0, y1-c), (x0, y0+c)])
    def disc(s, x, y, r, r0=0): return s._draw(lambda d, p: (d.ellipse([*p([(x-r, y-r)])[0], *p([(x+r, y+r)])[0]], fill=255), r0 and d.ellipse([*p([(x-r0, y-r0)])[0], *p([(x+r0, y+r0)])[0]], fill=0)))
    def star(s, x, y, r, n, turn=0): return s.poly([(x+r*math.cos(a), y+r*math.sin(a)) for a in np.arange(n)*2*math.pi/n+turn])
    def line(s, q, w): return s._draw(lambda d, p: d.line(p(q), fill=255, width=int(w*K*2), joint="curve"))
    @staticmethod
    def inside(m): return cv2.distanceTransform((m > .5).astype("u1"), cv2.DIST_L2, 5)/K
    def rim(s, m, a, b): d = s.inside(m); return np.clip((d-a)*K+.5, 0, 1)*np.clip((b-d)*K+.5, 0, 1)
    # work on the metal
    def slab(s, m, mat, lift=5., bevel=5., kind="round", base=None, dent=1.):
        d = s.inside(m); on = m > .5; under = s.H if base is None else base; h = under+lift*curve(d/bevel, kind)+dent*(s.dents*.9+s.fine*.05)*curve(d/3, "flat"); s.H = np.where(on, h, s.H); s.M[on] = NAMES.index(mat); s.A = np.maximum(s.A, m); return s
    def carve(s, m, depth=5., bevel=3., mat="hollow", kind="soft"): d = s.inside(m); on = m > .5; s.H = np.where(on, s.H-depth*curve(d/bevel, kind), s.H); s.M[on] = NAMES.index(mat) if mat else s.M[on]; return s
    def glow(s, m, colour=(255, 110, 30), power=1., spread=6):
        c = np.array(colour, "f4")/255; s.G += (np.clip(m, 0, 1)[..., None]*c*power); q = cv2.GaussianBlur(np.clip(m, 0, 1), (0, 0), spread*K); s.G += q[..., None]*c*power*1.1; return s
    def rivet(s, x, y, r=3., mat="brass"): m = s.disc(x, y, r+1.4); s.carve(m, 1.6, 1.4, None); return s.slab(s.disc(x, y, r), mat, r*1.1, r, dent=0)
    def light(s, dark=1., ember=.5):
        H = s.H; gx = cv2.Sobel(H, cv2.CV_32F, 1, 0, ksize=3)/8*K*1.0; gy = cv2.Sobel(H, cv2.CV_32F, 0, 1, ksize=3)/8*K*1.0; n = np.sqrt(gx*gx+gy*gy+1); nx, ny, nz = -gx/n, -gy/n, 1/n
        base = np.array([MATS[k][0] for k in NAMES], "f4")[s.M]/255; mirror, power, wear = (np.array([MATS[k][i] for k in NAMES], "f4")[s.M] for i in (1, 2, 3))
        L = np.array([-.46, -.62, .64]); L /= np.linalg.norm(L); dif = np.clip(nx*L[0]+ny*L[1]+nz*L[2], 0, 1); hv = L+np.array([0, 0, 1]); hv /= np.linalg.norm(hv); sp = np.clip(nx*hv[0]+ny*hv[1]+nz*hv[2], 0, 1)**power
        yy = np.linspace(0, 1, H.shape[0], dtype="f4")[:, None]; sky = np.clip(-ny*1.4+.18, 0, 1); below = np.clip(ny*1.3, 0, 1)*np.clip(1.1-nz, 0, 1)*2
        wide = cv2.GaussianBlur(H, (0, 0), 9*K); near = cv2.GaussianBlur(H, (0, 0), 1.6*K); hollow = np.clip((wide-H)/11, 0, 1); edge = np.clip((H-near)*1.1, 0, 1)*np.clip(.55+.45*s.soft+.25*s.fine, 0, 1.3)*wear; crack = np.clip((near-H)*.8, 0, 1)
        tone = np.clip(1+.13*s.soft+.05*s.fine, .5, 1.5)*(1.12-.30*yy); c = base*(tone*(.34+.80*dif))[..., None]; c += (mirror*sky*.17)[..., None]*np.array([.80, .92, 1.15], "f4")*(.4+base*1.6); c += (mirror*sp*.36)[..., None]*(base*1.7+np.array([.16, .14, .11], "f4")); c += (below*ember*mirror)[..., None]*np.array([.62, .22, .06], "f4")*.9
        c += edge[..., None]*(base*1.5+np.array([.13, .12, .11], "f4")); c *= (1-.62*hollow)[..., None]*(1-.55*crack)[..., None]*dark; c += s.G; c = c/(1+np.clip(c-.75, 0, None)*.9); return np.clip(c, 0, 1)
    def picture(s, shadow=8, **k):
        c = s.light(**k); a = s.A[..., None]; q = cv2.GaussianBlur(cv2.copyMakeBorder(s.A, 40, 40, 40, 40, cv2.BORDER_REPLICATE if False else cv2.BORDER_CONSTANT), (0, 0), shadow*K/2)[40:-40, 40:-40][..., None]*.75 if shadow else a*0; g = np.clip(s.G.max(-1, keepdims=True), 0, 1)*(1-a)*.0
        al = np.clip(a+q*(1-a)+g, 0, 1); rgb = np.where(al > 0, c*a/np.maximum(al, 1e-4), 0); out = np.concatenate([rgb, al], -1); out[..., :3] *= al; out = cv2.resize(out, (s.w, s.h), interpolation=cv2.INTER_AREA); out[..., :3] /= np.maximum(out[..., 3:], 1e-4); return Image.fromarray((np.clip(out, 0, 1)*255+.5).astype("u1"), "RGBA")

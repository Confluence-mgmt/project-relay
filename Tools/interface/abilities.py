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

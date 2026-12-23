"""The small map, painted from the numbers of the real one (SPEC 04): two roads, the camps, the paths between them, the pit in the middle."""
import numpy as np, cv2
from PIL import Image
from relief import field
from finish import kuwahara
X, Y = 72, 40
def picture(w=360, h=200, k=4):
    W, H = w*k, h*k; yy, xx = np.mgrid[0:H, 0:W].astype("f4"); s = W/(2*X); P = lambda x, y: (int((x+X)*s), int((Y-y)*s)); road = np.zeros((H, W), "u1"); path = road.copy(); pit = road.copy(); base = road.copy(); wall = road.copy(); brush = road.copy()
    L = lambda m, q, t: cv2.polylines(m, [np.array([P(*p) for p in q])], False, 255, int(t*s), cv2.LINE_AA)
    for a in (1, -1): L(road, [(-62, 0), (-46, 26*a), (46, 26*a), (62, 0)], 8)
    for b in (1, -1):
        cv2.circle(base, P(62*b, 0), int(11*s), 255, -1, cv2.LINE_AA); L(path, [(62*b, 0), (39*b, 0), (0, 0)], 5)
        for a in (1, -1):
            cv2.circle(path, P(27*b, 13*a), int(5.5*s), 255, -1, cv2.LINE_AA); L(path, [(39*b, 0), (27*b, 13*a), (46*b, 26*a)], 4.6); L(path, [(27*b, 13*a), (15*b, 19*a), (9*b, 26*a)], 4.6); L(path, [(27*b, 13*a), (7*b, 6*a), (0, 0)], 4.6); cv2.rectangle(wall, P(25*b, 7.5*a), P(17*b, 4.5*a), 255, -1); cv2.rectangle(brush, P(18*b, 20.5*a), P(12*b, 17.5*a), 255, -1)
        cv2.circle(path, P(39*b, 0), int(5.5*s), 255, -1, cv2.LINE_AA)
    cv2.circle(pit, P(0, 0), int(9*s), 255, -1, cv2.LINE_AA); f = lambda m, q=2.: cv2.GaussianBlur(m.astype("f4")/255, (0, 0), q*k/2)[..., None]; n1, n2, n3 = field(H, W, 3, 40*k), field(H, W, 4, 7*k), field(H, W, 5, 3*k)
    C = lambda *c: np.array(c, "f4")/255
    tree = C(20, 38, 28)*(1+.30*n1+.34*n2+.20*n3)[..., None]+np.clip(n2-.7, 0, 1)[..., None]*C(26, 46, 20); open_ = np.maximum.reduce([f(road), f(path), f(pit), f(base)]); shade = np.roll(open_[..., 0], (-3*k//2, -2*k//2), (0, 1)); c = tree
    c = c*(1-f(path))+C(84, 78, 56)*(1+.10*n2+.10*n3)[..., None]*f(path); c = c*(1-f(road))+C(128, 116, 92)*(1+.07*n2+.12*n3)[..., None]*f(road); c = c*(1-f(base))+C(112, 112, 116)*(1+.06*n2+.10*n3)[..., None]*f(base); c = c*(1-f(pit))+C(66, 42, 34)*(1+.12*n2+.10*n3)[..., None]*f(pit)
    r = np.hypot(xx-W/2, yy-H/2)/s; c += np.exp(-((r-8.6)/.8)**2)[..., None]*C(190, 84, 28)*.8+np.exp(-(r/4)**2)[..., None]*C(160, 60, 16)*.5; c = c*(1-f(brush))+C(66, 112, 44)*(1+.3*n3)[..., None]*f(brush); c = c*(1-f(wall))+C(96, 98, 104)*(1+.1*n3)[..., None]*f(wall)
    e = np.clip(open_[..., 0]-shade, 0, 1)[..., None]; c = c*(1-.55*e)
    for b, q in ((-1, C(40, 90, 190)), (1, C(190, 52, 40))): d = np.hypot(xx-P(62*b, 0)[0], yy-P(62*b, 0)[1])/s; c += np.exp(-(d/13)**2)[..., None]*q*.42
    edge = np.minimum.reduce([xx, yy, W-1-xx, H-1-yy])/(9*k); c *= (.45+.55*np.clip(edge, 0, 1))[..., None]; c = np.clip(kuwahara(np.clip(c, 0, 1), k)*1.28, 0, 1); return Image.fromarray((np.clip(c, 0, 1)*255).astype("u1")).resize((w, h), Image.LANCZOS).convert("RGBA")
def at(x, y, w=360, h=200): return (x+X)*w/(2*X), (Y-y)*h/(2*Y)

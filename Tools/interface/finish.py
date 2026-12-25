"""Turns a drawn thing into a painted icon: brush strokes, a ground in the colour of its kind, light and dark pulled apart.   python finish.py <folder of pictures> <out folder>"""
import sys, math
from pathlib import Path
import numpy as np, cv2
from PIL import Image
KIND = {  # colour of the ground behind the thing: dark corner, lit middle, sparks
    "fighter": ((26, 9, 6), (150, 58, 24), (255, 150, 60)), "tank": ((7, 18, 14), (44, 104, 74), (150, 230, 160)), "marksman": ((24, 17, 5), (150, 108, 34), (255, 214, 110)), "assassin": ((14, 7, 24), (84, 44, 138), (190, 140, 255)), "mage": ((8, 10, 32), (48, 66, 172), (150, 170, 255)),
    "support": ((5, 20, 26), (36, 118, 128), (160, 240, 230)), "boots": ((20, 14, 9), (112, 82, 54), (230, 190, 130)), "middle": ((20, 14, 12), (112, 84, 66), (230, 200, 170)), "part": ((13, 14, 18), (74, 80, 94), (190, 200, 220)), "ability": ((26, 6, 3), (190, 62, 14), (255, 170, 60)), "guard": ((16, 13, 8), (170, 118, 36), (255, 226, 140)), "step": ((6, 10, 24), (46, 92, 170), (170, 214, 255)), "wall": ((6, 12, 24), (44, 88, 150), (170, 210, 255)), "bow": ((14, 18, 6), (110, 130, 40), (230, 250, 140))}
OF = dict(grudgebearer="fighter", counterweight="fighter", unfallen_sash="fighter", nettle_mail="tank", hushcloak="tank", slowheart="tank", oath_banner="tank", **dict.fromkeys("stone_maul great_heart ring_coat warded_cloak sworn_hammer red_axe tall_candle ash_page twin_string leech_tooth fine_needle".split(), "middle"), stormstring="marksman", dead_eye="marksman", red_thread="marksman", giantfeller="marksman", ambushers_knife="assassin", nightstep_cloak="assassin", rustfang="assassin", cinderbook="mage", hollow_star="mage", frostglass="mage", iron_body="guard", **dict.fromkeys("jinwoo_w no_escape next_ killing_blow mountain reversal".split(), "guard"), **dict.fromkeys("braum_q braum_w braum_e braum_r warrior vanguard shieldsplitter relentless war_cry unbreakable".split(), "wall"), **dict.fromkeys("kite_q kite_w kite_e kite_r hunter longbow twin_arrow blood_trail nail eagle_eye".split(), "bow"), ash_veil="mage", kind_lantern="support", pactstone="support", iron_soles="boots", still_soles="boots", quick_soles="boots", clear_soles="boots")
def kuwahara(a, r):
    """Of the four squares round a point the calmest one gives the colour. It makes flat strokes with hard edges, like a loaded brush."""
    a = a.astype("f4"); k = 2*r+1; g = a[..., :3].mean(-1); box = lambda x, dx, dy: cv2.warpAffine(cv2.blur(x, (r+1, r+1)), np.float32([[1, 0, dx*r/2], [0, 1, dy*r/2]]), (a.shape[1], a.shape[0]), borderMode=cv2.BORDER_REFLECT); best = None
    for dx in (-1, 1):
        for dy in (-1, 1):
            m = box(a, dx, dy); m1 = box(g, dx, dy); v = box(g*g, dx, dy)-m1*m1
            if best is None: best, var = m.copy(), v
            else: t = v < var; best[t] = m[t]; var = np.minimum(var, v)
    return best
def noise(n, seed, s):
    r = np.random.default_rng(seed); out = np.zeros((n, n), "f4")
    for o in range(4): k = max(2, int(n/s*2**o)); out += cv2.resize(r.normal(size=(k+2, k+2)).astype("f4"), (n, n), interpolation=cv2.INTER_CUBIC)/2**o
    return out/out.std()
def ground(n, kind, seed, at=(.46, .42), rays=0., embers=26):
    dark, mid, spark = (np.array(c, "f4")/255 for c in KIND[kind]); y, x = np.mgrid[0:n, 0:n].astype("f4")/n; d = np.hypot(x-at[0], y-at[1]); w = noise(n, seed, n*.5)*.10+noise(n, seed+9, n*.12)*.035; t = np.clip(1.10-d*1.75+w, 0, 1)[..., None]; c = dark*(1-t)+mid*t**1.25
    a = np.arctan2(y-at[1], x-at[0])
    if rays: q = np.random.default_rng(seed).normal(size=64); beam = np.interp((a+math.pi)/(2*math.pi)*64, np.arange(65), np.append(q, q[0])); c += (np.clip(beam*.5+.2, 0, 1)*np.clip(d*2.2, 0, 1)*np.clip(1.25-d*1.2, 0, 1)*rays)[..., None]*spark*.55
    r = np.random.default_rng(seed+3); s = np.zeros((n, n), "f4")
    for _ in range(embers): px, py = r.uniform(0, n, 2); cv2.ellipse(s, (int(px), int(py)), (max(1, int(n*r.uniform(.003, .010))), max(1, int(n*r.uniform(.002, .005)))), r.uniform(0, 180), 0, 360, float(r.uniform(.4, 1)), -1, cv2.LINE_AA)
    s = s+cv2.GaussianBlur(s, (0, 0), n*.012)*1.6; c += s[..., None]*spark*.8; return kuwahara(np.clip(c, 0, 1), max(2, n//90))
def paint(im, kind, seed=1, size=256, brush=1., glow=.55, fill=.94, rays=0., over=None, tone=1., zoom=None):
    n = 512; im = im.convert("RGBA"); im = im.crop([int(v*im.width) for v in zoom]) if zoom else im; b = im.getbbox() or (0, 0, *im.size)
    if fill: im = im.crop(b); k = n*fill/max(im.size); im = im.resize((max(1, int(im.width*k)), max(1, int(im.height*k))), Image.LANCZOS); q = Image.new("RGBA", (n, n)); q.paste(im, ((n-im.width)//2, (n-im.height)//2)); im = q
    else: im = im.resize((n, n), Image.LANCZOS)
    a = np.asarray(im, "f4")/255; al = a[..., 3:]; rgb = a[..., :3]; r = max(1, int(5*brush)); p = np.concatenate([rgb*al, al], -1); p = kuwahara(p, r)*.72+p*.28; al = np.clip(p[..., 3:], 0, 1); rgb = p[..., :3]/np.maximum(al, 1e-3); rgb = np.clip(rgb, 0, 1)**tone*(1.06-.06*tone)
    l = rgb.mean(-1, keepdims=True); rgb = l+(rgb-l)*1.08; rgb = np.clip(rgb, 0, 1); rgb = rgb*rgb*(3-2*rgb)*.55+rgb*.5; soft = cv2.GaussianBlur(rgb, (0, 0), 5); rgb = np.clip(rgb+(rgb-soft)*.5, 0, 1); y = np.linspace(1.10, .84, n, dtype="f4")[:, None, None]; rgb *= y
    bg = ground(n, kind, seed, rays=rays); halo = cv2.GaussianBlur(al[..., 0], (0, 0), 20)[..., None]; near = cv2.GaussianBlur(np.roll(al[..., 0], (10, 7), (0, 1)), (0, 0), 7)[..., None]; dark, mid, spark = (np.array(c, "f4")/255 for c in KIND[kind]); c = bg+halo*(1-halo)*mid*glow*2.4; c = c*(1-.80*near); ink = cv2.GaussianBlur(cv2.dilate(al[..., 0], np.ones((5, 5))), (0, 0), 1.6)[..., None]; c = c*(1-.80*ink)
    c = c*(1-al)+rgb*al
    hot = np.clip(rgb.max(-1, keepdims=True)-.80, 0, 1)*np.clip((rgb.max(-1, keepdims=True)-rgb.min(-1, keepdims=True))*2.2-.3, 0, 1)*al; c += cv2.GaussianBlur(hot*rgb, (0, 0), 14)*1.3+cv2.GaussianBlur(hot*rgb, (0, 0), 4)*.35
    if over is not None: c = over(c)
    yy, xx = np.mgrid[0:n, 0:n].astype("f4")/n-.5; c *= (1-.55*np.clip(np.hypot(xx, yy)*1.75-.62, 0, 1)**1.3)[..., None]; out = Image.fromarray((np.clip(c, 0, 1)*255+.5).astype("u1")).resize((size, size), Image.LANCZOS)
    s = np.asarray(out, "f4"); return Image.fromarray(np.clip(s+(s-cv2.GaussianBlur(s, (0, 0), 1.1))*.55, 0, 255).astype("u1"))
if __name__ == "__main__":
    src, out = Path(sys.argv[1]), Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True)
    for i, f in enumerate(sorted(src.glob("*.png"))): paint(Image.open(f), OF.get(f.stem, "part"), seed=i*7+1).save(out/f.name)

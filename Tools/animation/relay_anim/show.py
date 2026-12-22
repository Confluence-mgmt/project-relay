"""Pictures for judging: contact sheets and short videos, from the game camera and close up."""
import json, os, subprocess, tempfile, shutil
from pathlib import Path
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
from .m3 import *
from .clip import RIG

HOME = Path(os.environ.get("RELAY_ANIM_HOME", Path.home() / ".cache/relay-animation"))
HERE = Path(__file__).parent.parent
GAME = dict(name="game", down=55, turn=0)          # SPEC 04: orthographic, 55 degrees down, north up
def project(cam, look, p):
    """World point to picture point. An orthographic camera makes this one matrix."""
    a, b = np.radians(cam["turn"]), np.radians(cam["down"]); d = np.asarray(p, float) - look
    right = v(np.cos(a), np.sin(a), 0); fwd = v(-np.sin(a), np.cos(a), 0); up = fwd*np.sin(b) + v(0, 0, np.cos(b))
    w, h = cam["size"]; k = w / cam["width"]; return np.array([w/2 + (d@right)*k, h/2 - (d@up)*k])


class Cloth:
    """Sash tails: chains of points that hang, lag and swing. Only for the picture, Unity uses its own spring bones."""
    def __init__(self, n=9, length=.62): self.n, self.seg, self.p = n, length/(n-1), None
    def step(self, anchors, dt, floor=.03):
        if self.p is None: self.p = [np.array([a + d*self.seg*i for i in range(self.n)]) for a, d, _ in anchors]; self.o = [p.copy() for p in self.p]
        for p, o, (a, d, _) in zip(self.p, self.o, anchors):
            vel = (p - o) * .93; o[:] = p; self.t = getattr(self, 't', 0) + dt; k = np.arange(self.n)[:, None]
            wave = np.sin(self.t*21 - k*.9) * k/self.n * np.linalg.norm(vel, axis=1)[:, None]*.10     # cloth flutters with speed
            p += vel + v(0, 0, -9.8*1.1)*dt*dt + wave*v(.35, .35, 1); p[0] = a; p[1] = a + d*self.seg
            for _ in range(8):
                for i in range(1, self.n):
                    e = p[i]-p[i-1]; q = e * (1 - self.seg/max(1e-6, np.linalg.norm(e)))
                    if i <= 2: p[i] -= q
                    else: p[i-1] += q*.5; p[i] -= q*.5
                p[0] = a; p[:, 2] = np.maximum(p[:, 2], floor)
    def strips(self, anchors, w=.055):
        return np.array([[q for i, x in enumerate(p) for q in (x - s*w*(.75+.5*i/self.n), x + s*w*(.75+.5*i/self.n))] for p, (_, _, s) in zip(self.p, anchors)])


def anchors(pose, M, root):
    out = []; H, P = pose["D"]["pelvis"], pose["P"]["pelvis"]
    for x, yy in ((-.10, -.165), (-.02, -.18)):
        out.append((root + M @ (P + H @ v(x, yy, .06)), M @ H @ unit(v(x*1.2, -.55, -.8)), M @ H @ v(1, 0, 0)))
    return out


def pack(moments):
    """moments: list of (pose, root xyz, facing, look points). Tails are simulated between them at a fine step by the caller."""
    return dict(bones=np.array(RIG.names), rot=np.array([[quat(m["pose"]["D"][b]) for b in RIG.names] for m in moments]),
                hips=np.array([m["pose"]["P"]["pelvis"] - RIG.head["pelvis"] for m in moments]),
                root=np.array([[*m["root"], m["face"]] for m in moments]), tails=np.array([m["tails"] for m in moments]), look=np.array([m["look"] for m in moments]))


def simulate(at, times, cams, look, fine=4):
    """at(t) gives pose, root, facing. Runs the sash from two loops before the first moment, so it is already moving."""
    cloth = Cloth(); out = []; t = times[0] - 24; step = 1/fine; want = list(times)
    while want:
        pose, root, face = at(t); M = ypr(face, 0, 0); A = anchors(pose, M, root); cloth.step(A, step/30)
        if abs(t - want[0]) < step/2 + 1e-9:
            out.append(dict(pose=pose, root=root, face=face, tails=cloth.strips(A), look=[look(want[0], root, c) for c in cams], t=want.pop(0)))
        t += step
    return out


def draw(moments, cams, folder, dummies=()):
    folder = Path(folder); shutil.rmtree(folder, ignore_errors=True); folder.mkdir(parents=True)
    np.savez(folder / "poses.npz", **pack(moments))
    (folder / "job.json").write_text(json.dumps(dict(body=str(HOME / "assets/Superhero_Male_FullBody.gltf"), poses=str(folder / "poses.npz"), out=str(folder), cameras=cams, dummies=list(dummies))))
    r = subprocess.run(["nice", "-n", "5", str(HOME / "venv/bin/python"), str(HERE / "blender/stage.py"), str(folder / "job.json")], capture_output=True, text=True)
    if "STAGE" not in r.stdout: raise SystemExit(r.stdout[-3000:] + r.stderr[-3000:])
    return next(x for x in r.stdout.splitlines() if x.startswith("STAGE"))


# ---- effects drawn over the picture: hand trails and a small contact spark -----------------------------------------------
def effects(img, cam, look, at, t, hits, hands, big, strength=1.):
    W, H = img.size; k = W / cam["width"]; ss = 2; glow = Image.new("RGB", (W*ss, H*ss)); core = Image.new("RGB", (W*ss, H*ss)); g, c = ImageDraw.Draw(glow), ImageDraw.Draw(core)
    _, root, face = at(t); used = False
    for h, s in zip(hits, hands):
        heavy = h == big; born, tail, stay = (h-2.4, 3.4, 3.) if heavy else (h-1.7, 2.2, 1.6)
        if not born <= t <= h + stay + tail*.5: continue
        used = True; end = min(t, h+.2); start = max(born, t - tail*(1. if t < h else 1 - (t-h)/(stay+tail*.5)*.75)); pts = []
        if end - start < .15: continue
        for x in np.linspace(start, end, 22):
            pose, r, f = at(x); M = ypr(f, 0, 0); pts.append(project(cam, look, root*.8 + r*.2 + M @ pose["info"]["knuckles_"+s]) * ss)
        pts = np.array(pts); fade = 1. if t <= h else max(0, 1 - (t-h)/(stay+tail*.5)); wide = (.115 if heavy else .070) * k * ss
        d = np.gradient(pts, axis=0); n = np.column_stack([-d[:, 1], d[:, 0]]); n /= np.maximum(1e-6, np.linalg.norm(n, axis=1))[:, None]
        for lay, colour, m in ((g, (255, 40, 18), 1.35), (c, (255, 176, 120), .50)):
            for i in range(len(pts)-1):
                a0, a1 = i/(len(pts)-1), (i+1)/(len(pts)-1); w0, w1 = wide*m*a0**.8, wide*m*a1**.8; b = (a1**1.5)*fade*strength
                lay.polygon([tuple(pts[i]+n[i]*w0), tuple(pts[i+1]+n[i+1]*w1), tuple(pts[i+1]-n[i+1]*w1), tuple(pts[i]-n[i]*w0)], fill=tuple(int(x*b) for x in colour))
        if t >= h - .01 and t < h + (3.5 if heavy else 2.):
            q = (t-h)/(3.5 if heavy else 2.); pose, r, f = at(h); M = ypr(f, 0, 0); p = project(cam, look, root + M @ (pose["info"]["knuckles_"+s] + v(0, .10, 0)))*ss
            fw = project(cam, look, root + M @ v(0, 1, 0)) - project(cam, look, root); fa = np.arctan2(fw[1], fw[0]); R = (.55 if heavy else .27)*k*ss*(.55+.65*q)
            for i in range(9 if heavy else 6):
                a = fa + (i/(8 if heavy else 5) - .5)*(2.5 if heavy else 2.2); L = R*(1 if i % 2 else .62); e = p + L*np.array([np.cos(a), np.sin(a)]); sd = np.array([-np.sin(a), np.cos(a)])*R*.075*(1-q)
                st = p + L*q*.7*np.array([np.cos(a), np.sin(a)]); c.polygon([tuple(st+sd), tuple(e), tuple(st-sd)], fill=tuple(int(x*(1-q*.6)) for x in (255, 226, 180))); g.line([tuple(st), tuple(e)], fill=(200, 60, 20), width=max(1, int(R*.10)))
    if not used: return img
    glow = glow.filter(ImageFilter.GaussianBlur(.035*k*ss)).resize((W, H), Image.LANCZOS); core = core.filter(ImageFilter.GaussianBlur(.008*k*ss)).resize((W, H), Image.LANCZOS)
    return ImageChops.screen(ImageChops.screen(img, glow), core)


def font(n):
    for f in ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",):
        if Path(f).exists(): return ImageFont.truetype(f, n)
    return ImageFont.load_default(n)


def video(folder, pattern, fps, out, crf=20):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(fps), "-i", f"{folder}/{pattern}", "-c:v", "libx264", "-preset", "slow", "-crf", str(crf), "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(out)], check=True)

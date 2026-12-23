"""The short film: the clips joined the way the game will join them. Legs follow the path, the chest follows the punch,
and one eases into the other over a few ticks."""
import shutil
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from .m3 import *
from . import show as S, gait
from .clip import Clip, RIG, blend, join
from .tracks import curve

FPS, SPEED = 60, 5.5/30


def turn(keys): return lambda t, f=curve([(a, b, "soft", "soft") for a, b in keys]): float(f(t)[0])


class Run:
    """Runs along a heading. While Q is on, the chest points at the locked aim and the legs keep running."""
    def __init__(self, start, heading, aim, q, ticks):
        self.q0, self.q, self.run, self.heading, self.aim, self.ticks = q, Clip("jinwoo_q", 0), Clip("jinwoo_run"), turn(heading), aim, ticks
        fine = np.arange(-60, ticks+61, .25); h = np.radians([self.heading(t) for t in fine]); p = np.zeros((len(fine), 3))
        for i in range(1, len(fine)): p[i] = p[i-1] + v(-np.sin(h[i]), np.cos(h[i]), 0)*SPEED*.25
        self.fine, self.p = fine, p - p[240] + v(*start, 0)
        both = {**self.run.src.get("style", {}), **self.q.src.get("style", {})}; self.legs = gait.Legs(self.path, self.face, self.travel, gait.Style(**both))
        self.slow = gait.Legs(self.path, self.face, self.travel, gait.Style(**self.run.src.get("style", {})))
    def path(self, t): return v(*(np.interp(t, self.fine, self.p[:, i]) for i in range(3)))
    def weight(self, t): return smooth(self.q0-.5, self.q0+2, t) * (1 - smooth(self.q0+53, self.q0+59, t))
    def face(self, t):
        h = self.heading(t); return h + ((self.aim - h + 180) % 360 - 180) * smooth(self.q0-1.5, self.q0+3, t) * (1 - smooth(self.q0+52, self.q0+60, t))
    def travel(self, t): return self.heading(t) - self.face(t)
    def at(self, t):
        w = self.weight(t); q = min(max(t - self.q0, 0), 57); a, b = self.slow.at(t), self.legs.at(t)
        legs = {k: (blend_foot(a[k], b[k], w) if k.startswith("foot") else a[k] + (b[k]-a[k])*w) for k in b}
        return RIG.solve(join(blend(self.run.body.at(t % 19), self.q.body.at(q), w), legs)), self.path(t), self.face(t)
    hits = property(lambda self: [self.q0 + h for h in self.q.hits]); hands = property(lambda self: self.q.src["hands"])
def blend_foot(a, b, w): return {k: (a[k] if k in ("down", "step") else a[k] + (b[k]-a[k])*w) for k in a}


class Stand:
    def __init__(self, at, face, ticks, q=6): self.c, self.p, self.f, self.ticks, self.q0 = Clip("jinwoo_q"), v(*at, 0), face, ticks, q
    def at(self, t): return self.c.pose(min(max(t-self.q0, 0), 57)), self.p, self.f
    hits = property(lambda self: [self.q0 + h for h in self.c.hits]); hands = property(lambda self: self.c.src["hands"])


def run(out, fps=FPS, only=None):
    """only: draw one shot (0 to 3), so a long film can be made in pieces. The film is put together when all four exist."""
    out = Path(out); out.mkdir(parents=True, exist_ok=True)
    # (name, scene, centre of the game camera or None to follow, ring positions)
    shots = [("Q standing still", Stand((-1.0, -.6), -62, 66), [(.24, .06)]),
             ("Running, Q straight ahead", Run((-6.2, -1.6), [(0, -78), (60, -78)], -78, 14, 80), []),
             ("Q while running sideways", Run((3.2, -3.6), [(0, 8), (60, 12), (90, 20)], -80, 8, 72), []),
             ("Q while backing away", Run((-1.5, .6), [(0, 100), (90, 100)], -80, 4, 62), [])]
    # the last shot backs away the whole time: face the aim from the start
    shots[3][1].face = lambda t: -80.; shots[3][1].travel = lambda t: 180.
    game = dict(S.GAME, width=34*860/1920, size=[860, 540]); close = dict(name="close", down=20, turn=0, width=2.75, size=[420, 540]); n = 0; frames = S.HOME / "work/reel_frames"
    frames.mkdir(parents=True, exist_ok=True)
    for i, (title, sc, posts) in enumerate(shots):
        if only is not None and i != only: continue
        for old in frames.glob(f"s{i}_*.png"): old.unlink()
        aim = sc.at(sc.q0 + 20)[2]; close_i = dict(close, turn=aim + (128 if i != 3 else 118)); cams = [game, close_i]
        mid = np.mean([sc.at(t)[1] for t in np.linspace(0, sc.ticks, 9)], axis=0)
        look = lambda t, root, cam: ((mid if posts else root) + v(0, 0, .5)) if cam["name"] == "game" else root + v(-np.sin(np.radians(sc.at(t)[2])), np.cos(np.radians(sc.at(t)[2])), 0)*.22 + v(0, 0, .86)
        times = [k*30/fps for k in range(int(sc.ticks*fps/30))]; m = S.simulate(sc.at, times, cams, look); tmp = S.HOME / f"work/reel_{i}"
        print(title, S.draw(m, cams, tmp, posts), flush=True)
        for k, mo in enumerate(m):
            fr = Image.new("RGB", (1284, 540), (18, 18, 20))
            for j, (cam, x) in enumerate(zip(cams, (0, 864))):
                im = Image.open(tmp / f"{cam['name']}_{k:04d}.png").convert("RGB"); fr.paste(S.effects(im, cam, mo["look"][j], sc.at, mo["t"], sc.hits, sc.hands, sc.hits[-1], .75 if j else 1.), (x, 0))
            d = ImageDraw.Draw(fr); d.text((14, 12), title, font=S.font(18), fill="white", stroke_width=2, stroke_fill="black"); d.text((14, 514), "Game camera, real size", font=S.font(13), fill="white", stroke_width=2, stroke_fill="black")
            d.text((876, 514), "Close up", font=S.font(13), fill="white", stroke_width=2, stroke_fill="black"); fr.save(frames / f"s{i}_{k:05d}.png")
    if any(not list(frames.glob(f"s{i}_*.png")) for i in range(4)): return
    joined = S.HOME / "work/reel_joined"; shutil.rmtree(joined, ignore_errors=True); joined.mkdir()
    for n, f in enumerate(sorted(frames.glob("s*.png"))): (joined / f"f_{n:05d}.png").symlink_to(f)
    S.video(joined, "f_%05d.png", fps, out / "jinwoo_q_reel.mp4", 21); print(out / "jinwoo_q_reel.mp4", (out / "jinwoo_q_reel.mp4").stat().st_size // 1024, "KB", n+1, "frames")

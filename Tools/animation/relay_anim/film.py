"""A film of whole fights: his moves joined as the game joins them, on his own body, with effects, seen from the game camera.
  python3 Tools/animation/anim.py film <take> <folder> [draw|show] [fps] [part/parts]
draw makes the pictures of him (slow: Blender). show lays the effects over them and writes the film (fast), so effects can be tuned without drawing again.
A take is a list of moves with start ticks. Hits stay on the simulation's ticks: only the drawn pose waits on a hit, then it catches up."""
import json, subprocess, sys, tomllib
from functools import lru_cache
from pathlib import Path
import numpy as np
from .m3 import *
from . import body, gait, show as S
from .clip import Clip, Stepped, RIG, mix
FX = body.TOOL.parent / "effects"; sys.path.insert(0, str(FX))
SIZE, SCALE = (1280, 720), 112           # 112 pixels a metre is twice the real size at 1920 wide
PLATE = body.HOME / f"work/plate-{SIZE[0]}x{SIZE[1]}-{SCALE}/plate.png"      # the ground, drawn once and used by every film. Delete it to draw it again
LOOK = tomllib.loads((FX / "jinwoo.toml").read_text())["look"]


class Take:
    """moves: (start, clip, effect name or None, confirmed hits?). path: root(t). face(t) in degrees. post: what he hits."""
    def __init__(self, ticks, moves, path, face, post=None, blends=None, extra=(), shots=(), bolts=(), blocks=(), crowd=None, foe=None, metres=None, beast=None, shakes=()):
        self.ticks, self.path, self.face, self.post, self.extra = ticks, path, face, post, extra; self.crowd = crowd; self.beast = beast; self.shakes = shakes; self.shake = Clip("jinwoo_w_hit") if shakes else None; self.foe, self.metres = foe, metres or {}; self.shots, self.bolts, self.blocks = list(shots), list(bolts), list(blocks); self.moves = []; self.hits = []; self.blend = blends or {}
        for t0, name, fx, lands in moves:
            base, _, d = name.partition("@"); c = Stepped(base, self.metres[t0][0]) if t0 in self.metres else Clip(base, int(d) if d else None)
            if d: c.legs = gait.Legs(path, face, lambda t, d=float(d): d, gait.Style(**c.src.get("style", {})))
            if c.src["legs"] == "run": c.legs = gait.Legs(lambda t: path(t), face, lambda t: 0., gait.Style(**c.src.get("style", {}))); c.shift = t0
            self.moves.append((t0, c, fx))
            if lands: self.hits += [(t0+h, s, fx, h == max(c.hits) and len(c.hits) > 1) for h, s in zip(c.hits, c.src.get("hands", "r"*9))]
        for t0, start, f, stop in self.shots: self.hits.append((t0+(stop-1.)/18*30, None, "r", True))      # the dragon meets somebody
        self.waits = [(h, LOOK["pause_heavy"] if big else LOOK["pause_light"]) for h, s, _, big in self.hits if s] + [(h, 1.5) for h in self.blocks]
    def picture(self, t):
        """The tick whose pose is drawn at tick t."""
        for h, p in self.waits:
            if h <= t < h+p: return h+(t-h)*.10
            if h+p <= t < h+p+3: return h+p*.10+(t-h-p)/3*(3+p*.9)
        return t
    def controls(self, t):
        i = max(k for k, m in enumerate(self.moves) if m[0] <= max(t, self.moves[0][0]))
        def one(k):
            t0, c, _ = self.moves[k]; q = t-t0
            if c.src["legs"] == "run":
                from .clip import join
                return join(c.body.at((t) % c.ticks), c.legs.at(t))
            if c.direction is not None:
                from .clip import join
                return join(c.body.at(min(max(q, 0), c.ticks)), c.legs.at(t))
            return c.controls(q % c.ticks if c.loop else min(max(q, 0), c.ticks))
        c = one(i); t0 = self.moves[i][0]; n = self.blend.get(i, 3); c = mix(one(i-1), c, 1-(1-min(1, (t-t0)/n))**2 if n else 1) if i and t-t0 < n else c
        for h in self.shakes:          # a parried blow, laid on top of whatever he does (Unity: an additive layer)
            if 0 < t-h < self.shake.ticks: a, b = self.shake.controls(0), self.shake.controls(t-h); c = {k: (x if k.startswith("foot") else x+b[k]-a[k]) for k, x in c.items()}
        return c
    @lru_cache(4000)
    def at(self, t):
        q = self.picture(t); root = self.path(t); shake = v(0, 0, 0)
        for h, p in self.waits:
            if h <= t < h+p+1: shake = FWD_of(self.face(t))*.018*np.cos((t-h)*np.pi*2)*(1-(t-h)/(p+1))*(1.6 if p > 2 else 1)
        t0, c, _ = self.moves[max(k for k, m in enumerate(self.moves) if m[0] <= max(q, self.moves[0][0]))]; pose = RIG.solve(self.controls(q))
        return c.lift(pose, min(max(q-t0, 0), c.ticks)), root+shake, self.face(t)
    def fist(self, side, t): pose, root, face = self.at(t); return root + ypr(face, 0, 0) @ pose["info"]["knuckles_"+side]
    def bone(self, b, t): pose, root, face = self.at(t); return root + ypr(face, 0, 0) @ pose["P"][b]
    def tilt(self, t):
        if self.post is None: return [0., 0.]
        fw = FWD_of(self.face(t)); a = 0.
        for h, _, _, big in self.hits:
            if t >= h: q = (t-h)/30; a += LOOK["flinch"][1 if big else 0]*np.exp(-q*(5 if big else 9))*np.cos(q*(19 if big else 30))*min(1, (t-h)/.4+.35)
        return [-fw[1]*a, fw[0]*a]
    def contact(self, h, side):
        """Where the hit shows: on the near side of what he hits, at the height of his fist."""
        if self.foe: p = self.foe(h)[1] - FWD_of(self.face(h))*.30; return v(p[0], p[1], self.fist(side, h)[2])
        if side is None: return v(*(self.post - FWD_of(self.face(h))[:2]*.30), 1.15)
        p = self.fist(side, h-.01); return v(*(self.post - FWD_of(self.face(h))[:2]*.30), p[2]) if self.post is not None else p
def FWD_of(face): a = np.radians(face); return v(-np.sin(a), np.cos(a), 0)


class Beast:
    """The dragon of a take. nose(t): where its nose is at tick t, from t0 on. grow(t): its size. It ends at t1 and burns out in `fade` ticks."""
    def __init__(self, nose, t0, t1, grow, fade=3.5, free=0.):
        import dragon; from scipy.ndimage import gaussian_filter1d; self.d, self.t0, self.t1, self.grow, self.fade, self.free = dragon, t0, t1, grow, fade, free; self.T = np.arange(t0, t1+.01, .125); P = gaussian_filter1d(np.array([nose(t) for t in self.T]), 5, axis=0, mode="nearest"); self.way = dragon.Way(P)
    def on(self, t): return self.t0 <= t <= self.t1+self.fade
    def tip(self, t): return float(np.interp(min(t, self.t1), self.T, self.way.s))
    def out(self, t): return t-self.free          # ticks since the simulation let it go
    def left(self, t): return 1-max(0., t-self.t1)/self.fade
    def build(self, t): return self.d.build(self.way, self.tip(t), t, self.grow(t))


def approach(start, stop, t1, speed=5.5/30, brake=4.):
    """Runs in a straight line at full speed and stops within a few ticks at t1."""
    start, stop = np.array(start, float), np.array(stop, float); d = unit(stop-start); far = np.linalg.norm(stop-start); t0 = t1 - brake/2 - far/speed + 0.
    def path(t):
        x = t-t0; full = far/speed-brake/2
        s = x*speed if x < full else far-speed*brake/2*(1-min(1, (x-full)/brake))**2
        return v(*(start+d*s), 0)
    return path


def takes(name):
    name, _, cut = name.partition("-")      # two-140: only the first 140 ticks
    if cut: t = takes(name); t.ticks = int(cut); return t
    if name == "one":        # runs in, stands, two basic attacks, Q
        face = -108.; fw = FWD_of(face)[:2]; post = v(1.55, -.55); stop = post - fw*1.52; path = approach(stop - fw*6.6, stop, 34)
        return Take(226, [(0, "jinwoo_run", None, False), (34, "jinwoo_idle", None, False), (76, "jinwoo_basic_r", "basic", True), (98, "jinwoo_idle", None, False), (106, "jinwoo_basic_l", "basic", True), (128, "jinwoo_idle", None, False),
                          (134, "jinwoo_q", "q", True), (191, "jinwoo_idle", None, False)], path, lambda t: face, post, {1: 5, 3: 0, 5: 0, 7: 0})
    if name == "two":        # blocks a shot, steps in and out, Dragon Kick, victory
        A = v(-3.7, .55, 0); right = -100.; B = A + FWD_of(right)*4.5; back = right+180.; C = B + FWD_of(back)*4.5; aim = -97.; r0 = 88; land = C + FWD_of(aim)*2.0; post = (land + FWD_of(aim)*4.6)[:2]
        def path(t):
            if t < 56: return A+(B-A)*min(max((t-49)/7, 0), 1)
            if t < 74: return B+(C-B)*min(max((t-67)/7, 0), 1)
            return C+(land-C)*min(max((t-r0-6)/18, 0), 1)
        def face(t):
            f = right
            for t0, a in ((66, back), (76, aim-360 if aim-back < -180 else aim)): f = f+(a-f)*smooth(t0-1, t0+1.5, t)
            return f
        kick = r0+27; start = land + FWD_of(aim)*.9; gone = float(np.linalg.norm(post-start[:2]))
        return Take(222, [(0, "jinwoo_idle", None, False), (9, "jinwoo_w", "w", False), (17, "jinwoo_w_hold", None, False), (34, "jinwoo_w_down", None, False), (42, "jinwoo_idle", None, False), (49, "jinwoo_e", "e", False), (67, "jinwoo_e", "e", False), (80, "jinwoo_idle", None, False), (r0, "jinwoo_r", "r", False), (r0+45, "jinwoo_idle", None, False), (146, "jinwoo_victory", "victory", False)],
                    path, face, post, {1: 1, 2: 0, 3: 0, 4: 4, 5: 1, 6: 2, 8: 2, 9: 0}, shots=[(kick, start, aim, gone)], bolts=[(9, 17, A + FWD_of(right)*7.5 + v(0, 0, 1.15), A + FWD_of(right)*.75 + v(0, 0, 1.15))], shakes=[17])
    if name == "crowd":      # not a film but a test of reading: the end of Q with a second hero and three minions close by
        base = takes("one"); fw = FWD_of(-108.); return Take(226, [(0, "jinwoo_idle", None, False), (134, "jinwoo_q", "q", True), (191, "jinwoo_idle", None, False)], lambda t: base.path(200), base.face, base.post, crowd=dict(hero=([float(x) for x in base.post], 60.), minions=[[1.25, .95], [2.75, -1.5], [.1, -1.9]]))
    if name == "three":      # stunned, then falls
        p = v(-.3, .1, 0); return Take(160, [(0, "jinwoo_idle", None, False), (24, "jinwoo_stun", None, False), (78, "jinwoo_death", None, False)], lambda t: p, lambda t: -125., None, {1: 2, 2: 2})
    if name == "four":       # Q while he runs: ahead, then again to the side
        aim = -90.; go = FWD_of(aim)*5.5/30; return Take(71, [(0, "jinwoo_run", None, False), (8, "jinwoo_q@0", "q", False), (65, "jinwoo_run", None, False)], lambda t: v(-6.6, .3, 0)+go*t, lambda t: aim, None, {1: 2, 2: 4})
    if name in ("r_a", "r_b", "r_c"):      # Dragon Kick at a foe who stands: three directions
        aim = -96.; fw = FWD_of(aim); sd = v(fw[1], -fw[0], 0); start = v(-3.9, -.75, 0); r0 = 12; land = start+fw*2.; stand = land+fw*4.7; shot = land+fw*.9; far = 4.7-.9-.3; end = r0+27+far/18*30-1.2
        path = lambda t: start+(land-start)*min(max((t-r0-6)/18, 0), 1); sim = lambda t: shot+fw*max(0., t-r0-27)*.6+fw*.8
        if name == "r_a":       # out of the ground where the heel struck
            def nose(t): q = t-r0-27; up = min(1., max(0., q)/4.); return land+fw*1.05+v(0, 0, 3.*q/2) if q < 0 else (land+fw*1.05)*(1-smooth(0, 1, up))+sim(t)*smooth(0, 1, up)+v(0, 0, 1.75*np.sin(min(1, q/3.2)*np.pi/2)-.35*smooth(3, 6, q))
            beast = Beast(nose, r0+19, end, lambda t: 1., free=r0+27)
        elif name == "r_c":     # wakes with the leap, coils round him, dives into the ground under his heel, and bursts out of it along the aim
            crack = land+fw*1.05
            def nose(t):
                q = t-r0; a = 2*np.pi*(q-8)/8.5+np.pi; r = 1.20-.15*smooth(16, 22, q); coil = path(t)+v(0, 0, .5+2.6*smooth(8, 18, q))+(fw*np.cos(a)+sd*np.sin(a))*r
                if q < 27: w = smooth(20.5, 24.5, q); return coil*(1-w)+(crack+v(0, 0, 1.9-3.2*smooth(22.5, 26.4, q)+.9*smooth(26.4, 27, q)))*w
                up = min(1., (q-27)/4.); return crack*(1-smooth(0, 1, up))+sim(t)*smooth(0, 1, up)+v(0, 0, -.2+1.95*np.sin(min(1, (q-27)/3.2)*np.pi/2)-.35*smooth(30, 33, q))
            beast = Beast(nose, r0+8, end, lambda t: .42+.58*smooth(14, 26, t-r0), free=r0+27)
        else:                   # wakes with the leap, coils round him, and leaves along his leg
            def nose(t):
                q = t-r0; a = 2*np.pi*(q-8)/9.5+np.pi; r = 1.15-.25*smooth(18, 24, q); coil = path(t)+v(0, 0, .5+2.2*smooth(8, 19, q)-1.0*smooth(20, 26, q))+(fw*np.cos(a)+sd*np.sin(a))*r; w = smooth(22.5, 27, q); return coil*(1-w)+(sim(t)+v(0, 0, 1.3))*w
            beast = Beast(nose, r0+8, end, lambda t: .42+.58*smooth(16, 28, t-r0), free=r0+27)
        k = Clip("jinwoo_idle"); return Take(78, [(0, "jinwoo_idle", None, False), (r0, "jinwoo_r_a" if name == "r_c" else "jinwoo_"+name, "r_a" if name == "r_c" else name, False), (r0+45, "jinwoo_idle", None, False)], path, lambda t: aim, None, {1: 2, 2: 0}, foe=lambda t: (k.pose(t % 66), stand, aim+180), beast=beast, extra=[lambda show: show.play("r_hit", end, aim, stand-fw*.35+v(0, 0, 1.15))])
    if name == "guard":      # stands ready and sways, puts the block up, parries three, walks with it, parries one more, arms down, stands ready
        aim = -98.; fw = FWD_of(aim); A = v(-3.4, .3, 0); go = 102; stop = 146; path = lambda t: A+fw*min(max(t-go, 0), stop-go)*.10; hits = [82, 91, 97, 126]; hit = lambda h: (h-7, h, path(h)+fw*7+v(0, 0, 1.25), path(h)+fw*.9+v(0, 0, 1.25))
        return Take(226, [(0, "jinwoo_idle", None, False), (66, "jinwoo_w", "w", False), (74, "jinwoo_w_hold", None, False), (go, "jinwoo_w_walk", None, False), (stop, "jinwoo_w_hold", None, False), (152, "jinwoo_w_down", None, False), (160, "jinwoo_idle", None, False)], path, lambda t: aim, None, {1: 1, 2: 0, 3: 4, 4: 4, 5: 0, 6: 4}, shakes=hits, bolts=[hit(h) for h in hits], blocks=[])
    if name == "step":       # the same punches at a foe who stands and at one who walks off: then the match moves him, and he steps into the blow
        aim = -100.; fw = FWD_of(aim); p = v(-2.6, .35, 0); run, idle = Clip("jinwoo_run"), Clip("jinwoo_idle"); long, hit = 40, 14
        kinds = [("r", 0.), ("r", 5.0), ("l", 5.0), ("r", 5.5), ("l", 5.5)]; moves, metres = [], {}          # right or left, and how fast the foe runs, metres a second
        gone = lambda sp: 2.35-2.0 if sp else 0.; mine = lambda sp: max(0., 2.0+sp*6/30-2.35) if sp else 0.
        for i, (side, sp) in enumerate(kinds): t0 = i*long; moves += [(t0, "jinwoo_idle", None, False), (t0+hit-6, f"jinwoo_basic_{side}", "basic", True), (t0+hit+16, "jinwoo_idle", None, False)]; metres[t0+hit-6] = (mine(sp), 2.0+gone(sp))
        def foe(t): i = min(int(t//long), len(kinds)-1); q = t-i*long-(hit-6); sp = kinds[i][1]; return (idle.pose(max(0, q+hit) % 66), p+fw*2.0, aim+(0 if sp else 180)) if q < 0 or not sp else (run.pose(q % 19), p+fw*(2.0+q*sp/30), aim)
        def path(t): i = min(int(t//long), len(kinds)-1); q = t-i*long-(hit-6); return p+fw*mine(kinds[i][1])*min(max(q/6, 0), 1)
        return Take(long*len(kinds), moves, path, lambda t: aim, None, {k: (0 if k % 3 == 0 else 2 if k % 3 == 1 else 4) for k in range(len(moves))}, foe=foe, metres=metres)
    raise SystemExit(f"no take called {name}")


def events(take, show):
    """The moves and their hits, handed to the timing table."""
    for t0, c, fx in take.moves:
        if not fx: continue
        show.play(f"basic_{c.src['hands'][0]}" if fx == "basic" else fx, t0, take.face(t0), metres=take.metres.get(t0, (0, None))[1], until=next((m[0] for m in take.moves if m[1].name == "jinwoo_w_down" and m[0] > t0), None)); show.burn(fx, t0, [(h, s) for h, s, _, _ in take.hits if s and t0 <= h <= t0+c.ticks])
    for h, s, fx, big in take.hits: show.play("r_hit" if fx == "r" else "q_heavy" if big else "basic_hit" if fx == "basic" else fx+"_hit", h, take.face(h), take.contact(h, s))
    ends = [m[0] for m in take.moves[1:]] + [take.ticks]; show.dazes = [(t0, t1) for (t0, c, _), t1 in zip(take.moves, ends) if c.name == "jinwoo_stun"]
    for h in take.shakes: show.play("w_parry", h, take.face(h)); show.burn("w_parry", h, [])
    for f in take.extra: f(show)


def fingerprint(take, times): import hashlib; return hashlib.sha256(repr([np.round(take.at(t)[0]["P"]["hand_r"], 3).tolist() for t in times[::7]]).encode()).hexdigest()[:10]


def run(name, folder, step="all", fps=60, part="1/1", only=None, samples=8):
    from stagecraft import Show, Canvas, bloom, grade
    import cv2, sheets as sheetmaker
    folder = Path(folder); (folder/"raw").mkdir(parents=True, exist_ok=True); take = takes(name); times = only or [k*30/fps for k in range(int(take.ticks*fps/30))]; pics = folder/"sheets"
    if not (pics/"sheets.json").exists() or (pics/"sheets.json").stat().st_mtime < (FX/"sheets.py").stat().st_mtime: sheetmaker.make(pics)
    show = Show(pics, take.fist, take.path, take.bone); events(take, show); W, H = SIZE
    if step in ("all", "draw"):
        k0, n = (int(x) for x in part.split("/")); m = S.simulate(take.at, times, [], lambda *a: v(0, 0, 0)); mine = list(range(len(times)))[k0-1::n]
        n1 = len(m)
        if take.foe: m += S.simulate(take.foe, times, [], lambda *a: v(0, 0, 0)); n1 = np.arange(n1, len(m))
        if take.crowd: at, turn = take.crowd["hero"]; m += S.simulate(lambda t: (Clip("jinwoo_idle").pose(t % 72), v(*at, 0), turn), [0], [], lambda *a: v(0, 0, 0))
        Z = S.pack(m); np.savez(folder/"raw"/f"poses{k0}.npz", **Z, tilt=np.array([[take.tilt(t)] for t in times]), lamps=np.array([show.lamps(t) for t in times]), foe=n1)
        job = body.job(poses=str(folder/"raw"/f"poses{k0}.npz"), out=str(folder/"raw"), size=[W, H], scale=SCALE, posts=[take.post.tolist()] if take.post is not None and not take.crowd else [], crowd=take.crowd, foe=bool(take.foe or take.crowd), lamps=2, samples=samples, only=mine, part="frames")
        for p in (["plate"] if k0 == 1 and not PLATE.exists() else []) + ["frames"]:
            f = folder/"raw"/f"job{k0}{p}.json"; f.write_text(json.dumps(dict(job, part=p, samples=28 if p == "plate" else samples, out=str(PLATE.parent if p == "plate" else folder/"raw"))))
            r = subprocess.run(["nice", "-n", "5", str(body.HOME/"venv/bin/python"), str(body.TOOL/"blender/arena.py"), str(f)], capture_output=True, text=True); print("\n".join(x for x in r.stdout.splitlines() if x.startswith("ARENA")), flush=True)
            if r.returncode: raise SystemExit(r.stderr[-2500:])
        if take.beast:
            mine2 = [k for k in mine if take.beast.on(times[k])]; B = [take.beast.build(times[k]) for k in mine2]
            if B: np.savez(folder/"raw"/f"beast{k0}.npz", P=np.array([b[0] for b in B], "f4"), C=np.array([b[2] for b in B], "f4"), F=B[0][1]); f = folder/"raw"/f"beast{k0}.json"; f.write_text(json.dumps(dict(points=str(folder/"raw"/f"beast{k0}.npz"), size=[W, H], scale=SCALE, out=str(folder/"raw"), names=[f"g_{k:04d}" for k in mine2]))); r = subprocess.run(["nice", "-n", "5", str(body.HOME/"venv/bin/python"), str(body.TOOL/"blender/glow.py"), str(f)], capture_output=True, text=True); print(r.stdout.strip().splitlines()[-1] if r.returncode == 0 else r.stderr[-2000:], flush=True)
    if step in ("all", "show", "join"):
        raw = folder/"raw"; out = folder/"film"; out.mkdir(exist_ok=True); plate = cv2.imread(str(PLATE)).astype("f4")[..., ::-1]/255; plate = plate[..., :3]
        grey = plate.mean(-1, keepdims=True); plate = (grey+(plate-grey)*.72)*v(1.03, 1., .97).astype("f4"); yy, xx = np.mgrid[0:H, 0:W]; plate *= (1-.30*np.clip(np.hypot((xx/W-.5)*1.5, (yy/H-.5)*1.5)-.35, 0, 1))[..., None].astype("f4")
        soft = np.minimum(np.minimum(xx, W-1-xx), np.minimum(yy, H-1-yy)); names = []
        a0, n0 = (int(x) for x in part.split("/"))
        for k, t in enumerate(times):
            if step == "join" or k % n0 != a0-1: continue
            cv = Canvas(np.ascontiguousarray(plate.astype("f4").copy()), SCALE); show.layer(cv, t, "under"); [show.shot(cv, t, show.t["dragon"], *x) for x in take.shots]; show.fists(cv, t, "under"); mv = max((m for m in take.moves if m[0] <= t), key=lambda m: m[0]); show.ground(cv, t, float(mv[1].air(take.picture(t)-mv[0])[0]) if mv[1].air else 0.); g = None
            if take.beast and take.beast.on(t) and (raw/f"g_{k:04d}.png").exists(): g = cv2.imread(str(raw/f"g_{k:04d}.png"), cv2.IMREAD_UNCHANGED).astype("f4")[..., [2, 1, 0, 3]]/255; g[..., :3] *= g[..., 3:]; show.beast(cv, g, take.beast.way, take.beast.tip(t), t, take.beast.grow(t), 1., take.beast.left(t))
            show.ghosts(cv, t, raw, times)
            x0, y0, x1, y1 = json.loads((raw/f"t_{k:04d}.json").read_text()); T = cv2.imread(str(raw/f"t_{k:04d}.png"), cv2.IMREAD_UNCHANGED).astype("f4")/255; h, w = T.shape[:2]; a = T[..., 3:]; r = np.arange(w)[None, :, None]; q = np.arange(h)[:, None, None]
            solid = cv2.imread(str(raw/f"m_{k:04d}.png"), 0).astype("f4")[..., None]/255; assert solid.shape[:2] == (h, w), f"frame {k}: piece and outline differ in size"; edge = np.clip(np.minimum(np.minimum(r+1, w-r), np.minimum(q+1, h-q))/26, 0, 1); a = a*np.maximum(edge, solid); show.aura(cv, t, solid, x0, y0, False); R = cv.a[y0:y0+h, x0:x0+w]; R *= 1-a; R += T[..., 2::-1]*a; show.aura(cv, t, solid, x0, y0, True)
            show.fists(cv, t, "over"); [show.shot(cv, t, show.t["dragon"], *x, strength=show.t["dragon"]["cover"]) for x in take.shots]; [show.bolt(cv, t, *x) for x in take.bolts]; veil = 0 if g is None else (.08+.16*smooth(0, 3, take.beast.out(t)))*take.beast.left(t); cv.a = cv.a if g is None else cv.a*(1-g[..., 3:]*veil)+g[..., :3]*veil; show.layer(cv, t, "over"); show.daze(cv, t); img = grade(bloom(cv.a, SCALE)); dx = dy = 0.
            for hh, _, _, big in take.hits:
                if hh <= t < hh+3: j = LOOK["shake_heavy" if big else "shake_light"]*SCALE*(1-(t-hh)/3)**2; f = FWD_of(take.face(t)); dx += j*f[0]*np.cos((t-hh)*3.2); dy -= j*f[1]*np.cos((t-hh)*3.2)
            if abs(dx)+abs(dy) > .2: img = cv2.warpAffine(img.astype("f4"), np.array([[1, 0, dx], [0, 1, dy]], "f4"), (W, H), borderMode=cv2.BORDER_REPLICATE)
            f = out/f"f_{k:05d}.png"; cv2.imwrite(str(f), (img[..., ::-1]*255+.5).astype("u1"), [cv2.IMWRITE_PNG_COMPRESSION, 1]); names.append(f)
        if not only and (step == "join" or n0 == 1): S.video(out, "f_%05d.png", fps, folder/f"{name}.mp4", 18); print(folder/f"{name}.mp4")
        return names, times, take


def sheet(names, times, take, out, cols=5, crop=(560, 420)):
    from PIL import Image, ImageDraw
    w, h = crop; rows = -(-len(names)//cols); big = Image.new("RGB", (cols*w, rows*h)); d = ImageDraw.Draw(big)
    for i, (f, t) in enumerate(zip(names, times)):
        im = Image.open(f); r = take.path(t); x = SIZE[0]/2 + r[0]*SCALE + 90; y = SIZE[1]/2 - r[1]*SCALE*np.sin(np.radians(55)) - 40; x0 = int(np.clip(x-w/2, 0, SIZE[0]-w)); y0 = int(np.clip(y-h/2, 0, SIZE[1]-h))
        big.paste(im.crop((x0, y0, x0+w, y0+h)), (i % cols*w, i//cols*h)); m = max((m for m in take.moves if m[0] <= t), key=lambda m: m[0]); hit = any(abs(t-q[0]) < .01 for q in take.hits)
        d.text((i % cols*w+10, i//cols*h+8), f"{m[1].name.replace('jinwoo_', '')} {t-m[0]:g}"+(" HIT" if hit else ""), font=S.font(20), fill=(255, 220, 90) if hit else "white", stroke_width=2, stroke_fill="black")
    big.save(out, quality=88)

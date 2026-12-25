"""Kite beside Jinwoo and Braum on the map's ground, from the game camera at twice its real size, 60 frames a second, every move with its name and her shots.
  python film.py <folder> [draw|join|sheet] [ticks...]      what is drawn already is not drawn again: delete <folder>/raw after a change of a move
Moves are joined as the game joins them. The other two only stand there: JINWOO and BRAUM are the folders of their finished files, BRAUM_MOVES his Tools/animation/braum.
Needs Blender, the three finished heroes and the workshop's ground picture."""
import json, os, subprocess, sys
from functools import lru_cache
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; TOOLS = HERE.parents[1]; HOME = Path(os.environ.get("RELAY_ANIM_HOME", Path.home()/".cache/relay-animation")); PY = str(HOME/"venv/bin/python"); W, H, K, FPS = 1280, 720, 112, 2          # pictures a tick
S55 = np.sin(np.radians(55)); SPOT = (1.35, .95)                                         # the other two are drawn here once and moved as pictures
OTHERS = dict(jinwoo=(os.environ.get("JINWOO", "/home/claude/keep/jinwoo-t075"), "", "jinwoo_idle"), braum=(os.environ.get("BRAUM", "/home/claude/keep/braum-body/files"), os.environ.get("BRAUM_MOVES", str(HERE.parent/"braum")), "braum_idle"))
NAMES = dict(run="Run", idle="Idle", shot="Basic shot", shot_walk="Basic shot, walking", q="Q  Thread", w="W  Turn", w_walk="W  Turn, running", e="E  Vault", r="R  Rail", stun="Stunned", victory="Victory", death="Death")

def stand(out, game, moves, name, face=100.):
    """One of the other two in his idle. In a process of his own, because the workshop knows one body at a time."""
    sys.path[:0] = [str(HERE.parent), moves or str(HERE)]
    if moves: import motion
    from relay_anim import clip as C, show as S; from relay_anim.m3 import v, ypr; sys.path.insert(0, str(HERE)); sys.modules.pop("skin", None); import skin
    c = C.Clip(name) if not moves else motion.load(name); parts, names = skin.skin(game); R = ypr(face, 0, 0); at = v(*SPOT, 0); pts = [[] for _ in parts]
    for f in S.simulate(lambda t: (c.pose(t % c.ticks), at, face), [q/FPS for q in range(c.ticks*FPS)], [], lambda *a: v(0, 0, 0)): [pts[i].append(p @ R.T + at) for i, p in enumerate(skin.bend(parts, names, C.RIG, f["pose"]))]
    np.savez(out, **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)})

class Scene:
    """One take: her moves one after the other, (name, ticks, blend, from which tick of the clip), where she starts and looks, where the other two stand."""
    def __init__(self, M, start, face, foes, moves):
        self.M, self.start, self.face, self.foes = M, np.array([*start, 0.]), float(face), foes; t = 0; self.S = []; self.over, self.under = [], []          # what is painted above and below the heroes: functions of (canvas, tick)
        for n, d, *b in moves: b = [*b, *(4, 0)[len(b):]]; self.S.append((t, n, M.load("kite_"+n), *b)); t += d
        self.ticks = t
    def at(self, name, nr=0): return [x[0] for x in self.S if x[1].split("@")[0] == name][nr]
    def now(self, q): return max(k for k, x in enumerate(self.S) if x[0] <= max(q, 0))
    def local(self, k, q): s, _, c, _, o = self.S[k]; u = q-s+o; return u % c.ticks if c.loop else min(max(u, 0), c.ticks)
    def place(self, q):
        from relay_anim.m3 import ypr
        p = self.start.copy(); R = ypr(self.face, 0, 0); q = min(max(q, 0), self.ticks)
        for k, (s, _, c, _, o) in enumerate(self.S):
            if q > s: end = self.S[k+1][0] if k+1 < len(self.S) else self.ticks; u = min(q, end)-s+o; p = p + R @ (c.where(u if c.loop else min(u, c.ticks)) - c.where(o))
        return p
    @lru_cache(9000)
    def solved(self, q):
        q = min(max(q, 0), self.ticks); i = self.now(q); one = lambda k: self.S[k][2].controls(self.local(k, q)); s, _, c, b, _ = self.S[i]; x = one(i)
        if i and b and q-s < b: x = self.M.C.mix(one(i-1), x, 1-(1-(q-s)/b)**2)
        return c.lift(self.M.RIG.solve(x), self.local(i, q))
    def arrow(self, q): i = self.now(q); return self.S[i][2].arrow(self.local(i, q))
    def world(self, q, p): from relay_anim.m3 import ypr; return self.place(q) + ypr(self.face, 0, 0) @ p

class Painter:
    """shots.py, loaded only when something is painted: the tests ask for the story and have no opencv."""
    def __getattr__(self, name): return lambda *a: getattr(__import__("shots"), name)(*a)

def story():
    """The film. Every shot leaves on the tick of the rules, at their speed, as far as they say."""
    import motion as M; from relay_anim.m3 import v; X = Painter(); R = M.RULES; E = -90.; fw = v(1, 0, 0); chest = v(0, 0, 1.15); out = []
    def take(*a): s = Scene(M, *a); out.append(s); return s
    def let_go(s, nr_t, kind, on=None):
        t = nr_t + dict(basic=R["basic"], thread=R["thread"], rail=R["rail"])[kind]; a = s.world(t, s.solved(float(t))["info"]["tip"]); speed = dict(basic=R["arrow"], thread=R["thread_speed"], rail=R["rail_speed"])[kind]
        b = v(*s.foes[on], 0)+chest-fw*.3 if on else s.place(t)+fw*dict(thread=R["thread_far"], rail=R["rail_far"])[kind]+v(0, 0, a[2]); s.over.append(lambda cv, q: X.shot(cv, q, kind, t, a, b, speed))
        for foe in [on] if on else [f for f in s.foes if kind == "thread"]: p = v(*s.foes[foe], 0)+chest-fw*.3; hit = t+(p-a)[0]/speed*30; s.over.append(lambda cv, q, hit=hit, p=p: X.spark(cv, q, hit, p, fw, 1.6 if kind == "rail" else 1.))
    def spin(s, move):          # the guard is over with the first hit from any side (T-105), so the ring ends there and not with the spin
        t = s.at(move); hit = t+round(R["turn"]*.6); p = s.place(t+R["turn"]*.6)+v(.55, 0, 1.05); far = p+v(6, 0, 0); s.guard = (t, min(hit, t+R["turn"])); s.over += [lambda cv, q: X.turn(cv, q, t, t+R["turn"], s.place(q), s.guard[1]), lambda cv, q: X.foe_shot(cv, q, hit-9, hit, far, p), lambda cv, q: X.foe_shot(cv, q, hit, hit+9, p, p+v(-2.4, 5, 0)), lambda cv, q: X.spark(cv, q, hit, p, -fw)]
    s = take((-5.9, -.2), E, dict(jinwoo=(2.6, -.2), braum=(3.4, -2.0)), [("run", 27, 0), ("idle", 34), ("shot", R["period"], 3), ("shot", R["period"], 3), ("idle", 10)]); let_go(s, s.at("shot"), "basic", "jinwoo"); let_go(s, s.at("shot", 1), "basic", "jinwoo")
    go = R["basic"]+1; walk = lambda d: [("shot", go, 3), (f"shot_walk@{d}", R["period"]-go, 3, go)]          # she stands to shoot and may walk from the next tick
    s = take((-1.0, -1.4), E, dict(jinwoo=(3.7, 1.9), braum=(3.9, -1.5)), [("idle", 6, 0), *walk(90), *walk(180), *walk(-90), *walk(0), ("idle", 8)]); [let_go(s, s.at("shot", k), "basic", "braum" if k in (0, 3) else "jinwoo") for k in range(4)]
    s = take((-4.2, -.3), E, dict(jinwoo=(.6, -.25), braum=(2.9, -.45)), [("idle", 10, 0), ("q", 25, 3), ("idle", 12)]); let_go(s, s.at("q"), "thread")
    s = take((-3.9, -.3), E, dict(jinwoo=(2.4, 1.3), braum=(3.2, -1.6)), [("idle", 12, 0), ("w", 22-15+R["turn"], 3), ("idle", 16), ("e", 22, 3), ("idle", 12)]); spin(s, "w")
    e = s.at("e"); a, b = s.place(e), s.place(e+R["land"]); s.over += [lambda cv, q: X.dust(cv, q, e+R["go"], a, 1), lambda cv, q: X.dust(cv, q, e+R["land"], b, 2)]
    s = take((-5.3, -.4), E, dict(jinwoo=(3.6, 1.7), braum=(4.4, -1.8)), [("run", 12, 0), ("w_walk@0", 22-15+R["turn"], 3), ("run", 14, 3), ("idle", 10)]); spin(s, "w_walk")
    s = take((-4.4, .2), E, dict(jinwoo=(3.4, .15), braum=(1.6, -2.0)), [("idle", 8, 0), ("r", 46, 3), ("idle", 8)]); r, s5 = s.at("r"), s; let_go(s, r, "rail", "jinwoo"); s.under.append(lambda cv, q: X.lane(cv, q, r, r+R["rail"], s5.place(r), E, R["rail_far"], R["width"])); s.under.append(lambda cv, q: X.light(cv, q, r+R["rail"], s5.place(r)+fw*.9, v(*s5.foes["jinwoo"], 0), R["rail_speed"]))
    side = dict(jinwoo=(-2.6, .3), braum=(2.4, .3)); take((0, -.2), 180., side, [("stun", 44, 0)]); take((0, -.2), 180., side, [("victory", 84, 0)]); take((0, .1), E, side, [("death", 62, 0)]); return out

def points(folder):
    from relay_anim import show; from relay_anim.m3 import v, ypr; import skin, motion as M
    parts, names = skin.skin(M.body.HOME/"assets/kite/game.pkl"); pts = [[] for _ in parts]
    for s in story():                    # each take by itself, or her hair would fly at every cut
        R = ypr(s.face, 0, 0)
        for f, q in zip(show.simulate(lambda q: (s.solved(max(q, 0.)), s.place(q), s.face), [q/FPS for q in range(s.ticks*FPS)], [], lambda *a: v(0, 0, 0)), range(s.ticks*FPS)): [pts[i].append(p @ R.T + f["root"]) for i, p in enumerate(skin.bend(parts, names, M.RIG, f["pose"], s.arrow(q/FPS)))]
    np.savez(folder/"kite.npz", **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)}); env = {k: x for k, x in os.environ.items() if k != "RELAY_ANIM_BODY"}
    for who, (files, moves, clip) in OTHERS.items(): subprocess.run([PY, str(HERE/"film.py"), str(folder), "stand", str(folder/f"{who}.npz"), f"{files}/game.pkl", moves, clip], check=True, env=env)

def tile(out, folder, name, k, move=(0, 0)):
    """Lays one drawn hero with the shadow over the picture."""
    import cv2
    n = folder/"raw"/name/f"game_{k:04d}"; a = cv2.imread(f"{n}.png", cv2.IMREAD_UNCHANGED).astype("f4")/255; x, y = json.loads(Path(f"{n}.json").read_text()); h, w = a.shape[:2]; r, q = np.arange(w)[None, :, None], np.arange(h)[:, None, None]; soft = np.where(a[..., :3].max(-1, keepdims=True) > .02, 1, np.clip(np.minimum(np.minimum(r+1, w-r), np.minimum(q+1, h-q))/12, 0, 1))     # a shadow cut by the edge fades out
    t = a[..., 3:]*soft; c = a[..., :3]*t; x, y = x+int(round(move[0])), y+int(round(move[1])); x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x+w, W), min(y+h, H)
    if x1 > x0 and y1 > y0: s = (slice(y0-y, y1-y), slice(x0-x, x1-x)); R = out[y0:y1, x0:x1]; R *= 1-t[s]; R += c[s]

def main():
    folder = Path(sys.argv[1]); step = (sys.argv[2:] or ["all"])[0]; folder.mkdir(parents=True, exist_ok=True)
    if step == "stand": return stand(*sys.argv[3:7])
    sys.path[:0] = [str(HERE), str(TOOLS/"effects")]; import motion as M, cv2; from stagecraft import Canvas, bloom, grade
    takes = story(); starts = np.cumsum([0]+[s.ticks for s in takes]); want = [int(float(x)*FPS) for x in sys.argv[3:]] or list(range(int(starts[-1])*FPS)); find = lambda k: (lambda i: (i, k-int(starts[i])*FPS))(int(np.searchsorted(starts, k/FPS, "right")-1))
    if step != "join":
        points(folder)
        for who, look in (("jinwoo", OTHERS["jinwoo"][0]), ("braum", OTHERS["braum"][0]), ("kite", str(M.body.HOME/"assets/kite"))):
            n = len(np.load(folder/f"{who}.npz")["p0"]); raw = folder/"raw"/who; todo = [k for k in (want if who == "kite" else sorted({k % n for k in want})) if not (raw/f"game_{k:04d}.png").exists()]
            if not todo: continue
            (folder/"job.json").write_text(json.dumps(dict(actors=[dict(folder=look, points=str(folder/f"{who}.npz"))], crop=True, cams=[dict(name="game", turn=0, down=55, width=W/K, look=[0, 0, 0])], size=[W, H], engine="cycles", samples=6, out=str(raw), frames=todo))); r = subprocess.run([PY, "-I", str(HERE.parent/"braum/draw.py"), str(folder/"job.json")], capture_output=True, text=True)
            if "DRAWN" not in r.stdout: raise SystemExit(r.stdout[-1000:] + r.stderr[-3000:])
            print("drawn", who, len(todo), flush=True)
    size = {w: len(np.load(folder/f"{w}.npz")["p0"]) for w in OTHERS}; plate = cv2.imread(str(HOME/f"work/plate-{W}x{H}-{K}/plate.png")).astype("f4")[..., :3]/255; grey = plate.mean(-1, keepdims=True); plate = grey + (plate-grey)*.72
    def pic(k, label=True):
        i, q = find(k); s, t = takes[i], q/FPS; cv = Canvas(np.ascontiguousarray(plate[..., ::-1]).copy(), K); [f(cv, t) for f in s.under]; bgr = np.ascontiguousarray(cv.a[..., ::-1]); who = sorted([(s.place(t)[1], "kite")] + [(p[1], n) for n, p in s.foes.items()], reverse=True)          # who stands further away is drawn first
        for _, n in who: tile(bgr, folder, n, *((k,) if n == "kite" else (k % size[n], ((s.foes[n][0]-SPOT[0])*K, -(s.foes[n][1]-SPOT[1])*K*S55))))
        cv.a = np.ascontiguousarray(bgr[..., ::-1]); [f(cv, t) for f in s.over]; a = (grade(bloom(cv.a, K))[..., ::-1]*255+.5).astype("u1").copy()
        for colour, thick in (((0, 0, 0), 7), ((255, 255, 255), 2)): cv2.putText(a, NAMES[s.S[s.now(t)][1].split("@")[0]] if label else "", (36, 668), cv2.FONT_HERSHEY_SIMPLEX, 1.15, colour, thick, cv2.LINE_AA)
        return a
    if step == "sheet":
        cols, w, h = 4, 800, 450; big = np.zeros((-(-len(want)//cols)*h, cols*w, 3), "u1")
        for n, k in enumerate(want): i, q = find(k); c = cv2.resize(pic(k), (w, h), interpolation=cv2.INTER_AREA); m = takes[i].S[takes[i].now(q/FPS)]; cv2.putText(c, f"{m[1]} {q/FPS-m[0]+m[4]:g}", (8, 24), cv2.FONT_HERSHEY_SIMPLEX, .7, (255, 255, 255), 2, cv2.LINE_AA); big[n//cols*h:(n//cols+1)*h, n % cols*w:(n % cols+1)*w] = c
        cv2.imwrite(str(folder/"sheet.jpg"), big, [cv2.IMWRITE_JPEG_QUALITY, 88]); return
    out = folder/"kite-beside-jinwoo-and-braum.mp4"; ff = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "bgr24", "-s", f"{W}x{H}", "-r", str(30*FPS), "-i", "-", "-c:v", "libx264", "-crf", "19", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(out)], stdin=subprocess.PIPE)
    for k in want: ff.stdin.write(pic(k).tobytes())
    ff.stdin.close(); ff.wait(); print(out)
if __name__ == "__main__": main()

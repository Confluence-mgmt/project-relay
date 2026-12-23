"""Braum beside Jinwoo on the map's ground, with his effects, from the game camera at twice its real size, 60 frames a second, every move with its name.
  python film.py <folder> [draw|join|sheet] [ticks...]      what is drawn already is not drawn again: delete <folder>/raw after a change of a move
Moves are joined as the game joins them. Needs Blender, both heroes' finished files and the workshop's ground picture."""
import json, os, subprocess, sys
from functools import lru_cache
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; TOOLS = HERE.parents[1]; PY = lambda: str(Path(os.environ.get("RELAY_ANIM_HOME", Path.home()/".cache/relay-animation"))/"venv/bin/python"); W, H, K = 1280, 720, 112; FPS = 2          # pictures a tick
NAMES = dict(run="Run", idle="Idle", basic_chop="Basic blow 1", basic_back="Basic blow 2", q="Q  Sweep", w="W  Shield up", w_hold="W  Held shield", w_walk="W  Walking behind it", w_hit="W  Blow on the shield", w_down="W  Shield down", e="E  Shoulder charge", r="R  Rampart", stun="Stunned", victory="Victory", death="Death")
JINWOO = Path(os.environ.get("JINWOO", "/home/claude/keep/jinwoo-t075")); LOOP = 66          # ticks of his idle
HOME = (1.35, .95)                                                                     # where Jinwoo is drawn. The film moves the finished picture to where he stands

def jinwoo(out, ticks, at, face):
    """Jinwoo in his fighting idle. In a process of his own, because the workshop knows one body at a time."""
    sys.path[:0] = [str(HERE.parent), str(HERE)]
    from relay_anim import clip as C, show as S; from relay_anim.m3 import v, ypr; import skin
    c = C.Clip("jinwoo_idle"); parts, names = skin.skin(JINWOO/"game.pkl"); m = S.simulate(lambda t: (c.pose(t % c.ticks), v(*at, 0), face), [q/FPS for q in range(ticks*FPS)], [], lambda *a: v(0, 0, 0)); R = ypr(face, 0, 0); pts = [[] for _ in parts]
    for f in m: [pts[i].append(p @ R.T + v(*at, 0)) for i, p in enumerate(skin.bend(parts, names, C.RIG, f["pose"]))]
    np.savez(out, **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)})

class Scene:
    """One take: his moves one after the other, (name, ticks, blend), where he starts, where he looks, where Jinwoo stands, and what happens in it."""
    def __init__(self, M, start, face, foe, moves):
        self.M, self.start, self.face, self.foe = M, np.array([*start, 0.]), float(face), foe; t = 0; self.S = []
        for n, d, *b in moves: self.S.append((t, n, M.load("braum_"+n), b[0] if b else 4)); t += d
        self.ticks = t; self.hits, self.events, self.shots, self.wall = [], [], [], None          # hits: (tick, how long his pose waits)
    def at(self, name, nr=0): return [s for s, n, _, _ in self.S if n.split("@")[0] == name][nr]
    def end(self, k): return self.S[k+1][0] if k+1 < len(self.S) else self.ticks
    def place(self, q):
        from relay_anim.m3 import v, ypr
        p = self.start.copy(); go = lambda deg, m: ypr(self.face+deg, 0, 0) @ v(0, m, 0)
        for k, (s, n, c, _) in enumerate(self.S):
            u = min(max(q-s, 0), self.end(k)-s)
            if n == "run": p = p + go(0, u*5/30)
            elif "@" in n: p = p + go(float(n.split("@")[1]), u*2.5/30)
            elif n == "e": p = p + go(0, c.where(u)[1])
        return p
    def drawn(self, q):
        """The tick whose pose is drawn: it waits a moment on a hit and catches up. Rules and root never wait."""
        for h, p in self.hits:
            if h <= q < h+p: return h+(q-h)*.12
            if h+p <= q < h+p+3: return h+p*.12+(q-h-p)/3*(3+p*.88)
        return q
    def controls(self, q):
        q = min(max(q, 0), self.ticks); i = max(k for k, x in enumerate(self.S) if x[0] <= q); one = lambda k: (lambda s, c: c.controls((q-s) % c.ticks if c.loop else min(max(q-s, 0), c.ticks)))(self.S[k][0], self.S[k][2]); c = one(i); s, _, _, b = self.S[i]
        return self.M.C.mix(one(i-1), c, 1-(1-(q-s)/b)**2) if i and b and q-s < b else c
    @lru_cache(9000)
    def solved(self, q): return self.M.RIG.solve(self.controls(self.drawn(q)))
    def world(self, q, p): from relay_anim.m3 import ypr; return self.place(q) + ypr(self.face, 0, 0) @ p
    def edge(self, q):
        """The haft end and the far end of the blade."""
        M, f = self.M, self.solved(round(q, 2)); h, e = (M.unit(np.array(M.HOLD[k])) for k in ("haft", "edge")); D, P = f["D"]["axe"], f["P"]["axe"]; return np.array([self.world(q, P + D @ (h*.60 + e*r)) for r in (.02, .40)])

def story():
    """The film: five takes. What hits, what is stopped and where the wall comes hang on the rules."""
    import motion as M; from relay_anim.m3 import v; R = M.RULES; E = -90.; fw = v(1, 0, 0)
    a = Scene(M, (-5.95, -.35), E, (1.05, -.30), [("run", 30, 0), ("idle", 42), ("basic_chop", 27), ("idle", 8), ("basic_back", 27), ("idle", 8), ("q", 26), ("idle", 10)]); body = v(1.05, -.30, 1.15)-fw*.32
    for n, h, e, p in (("basic_chop", R["basic"], "basic_hit", 1.2), ("basic_back", R["basic"], "basic_hit", 1.2), ("q", R["sweep"], "sweep_hit", 1.6)): t = a.at(n); a.events += [(t, n, None), (t+h, e, body)]; a.hits.append((t+h, p))
    b = Scene(M, (-1.7, -.9), E, (-3.7, 1.3), [("idle", 8, 0), ("w", 9, 0), ("w_hold", 9, 0), ("w_hit", 10, 2), ("w_hold", 8, 3), ("w_hit", 10, 2), ("w_walk@90", 18, 4), ("w_walk@-90", 18, 4), ("w_down", 9, 3), ("idle", 8, 3)])
    for k, e in enumerate(("block_first", "block_later")): t = b.at("w_hit", k); p = b.world(t, b.solved(t)["P"]["shield"])+fw*.16; b.events.append((t, e, p)); b.shots.append((t-9, t, p+fw*6, p+fw*.5)); b.hits.append((t, 1.6 if not k else .8))
    c = Scene(M, (.3, 2.05), 180., (-2.9, 2.0), [("idle", 8, 0), ("r", 40), ("idle", 66)]); t = c.at("r"); ahead = 2.9; mid = c.place(0)+v(0, -ahead, 0); up = t+R["wall"]; c.wall = (up, R["wall_ticks"], mid); c.events += [(t, "seam", mid), (t, "r", None), (up, "wall_up", mid), (up+R["wall_ticks"], "wall_down", mid)]
    p = mid+v(.55, -R["wall_wide"]/2-.05, .75); c.shots.append((up+30, up+38, p+v(0, -4, 0), p+v(0, -.5, 0))); c.events.append((up+38, "wall_shot", p))
    d = Scene(M, (-3.6, -.8), E, (1.42, -.72), [("idle", 12, 0), ("e", 26, 0), ("idle", 14)]); t = d.at("e"); d.events += [(t, "e", None), (t+R["stop"], "e_hit", v(1.42, -.72, 1.1)-fw*.42)]; d.hits.append((t+R["stop"], 1.8))
    e = Scene(M, (-.6, -.4), E, (1.7, 1.2), [("stun", 48, 0), ("idle", 8, 5), ("victory", 78), ("death", 58, 3)]); e.events.append((e.at("death"), "death", None)); return [a, b, c, d, e]

def points(folder):
    from relay_anim import show; from relay_anim.m3 import v, ypr; import skin
    takes = story(); M = takes[0].M; parts, names = skin.skin(M.body.HOME/"assets/braum/game.pkl"); pts = [[] for _ in parts]
    for s in takes:                      # each take by itself, or his cloth would fly at every cut
        R = ypr(s.face, 0, 0); m = show.simulate(lambda q: (s.solved(max(q, 0.)), s.place(q), s.face), [q/FPS for q in range(s.ticks*FPS)], [], lambda *a: v(0, 0, 0))
        for f in m: [pts[i].append(p @ R.T + f["root"]) for i, p in enumerate(skin.bend(parts, names, M.RIG, f["pose"]))]
    np.savez(folder/"braum.npz", **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)}); env = {k: x for k, x in os.environ.items() if k != "RELAY_ANIM_BODY"}
    subprocess.run([PY(), str(HERE/"film.py"), str(folder), "jinwoo", str(LOOP)], check=True, env=env)
    sys.path.insert(0, str(TOOLS/"effects/braum")); import wall
    w = wall.Wall(M.RULES["wall_long"], M.RULES["wall_wide"]); s = next(x for x in takes if x.wall); up, stands, mid = s.wall; np.savez(folder/"wall-shape.npz", colour=w.C, glow=w.G, faces=np.concatenate([np.array(f) for f in w.F]), corners=[len(f) for f in w.F]); np.savez(folder/"wall.npz", p0=np.array([w.world(still(q/FPS-up, stands), stands, mid, s.face) for q in range(s.ticks*FPS)], "f4"))
def still(t, stands): return 6. if 6 <= t <= stands else t                             # it does not move while it stands: one picture is enough

def tile(out, folder, name, k, move=(0, 0)):
    """Lays one drawn piece with its shadow over the picture."""
    import cv2
    n = folder/"raw"/name/f"game_{k:04d}"; a = cv2.imread(f"{n}.png", cv2.IMREAD_UNCHANGED).astype("f4")/255; x, y = json.loads(Path(f"{n}.json").read_text()); h, w = a.shape[:2]; r, q = np.arange(w)[None, :, None], np.arange(h)[:, None, None]; soft = np.where(a[..., :3].max(-1, keepdims=True) > .02, 1, np.clip(np.minimum(np.minimum(r+1, w-r), np.minimum(q+1, h-q))/12, 0, 1))     # a shadow cut by the edge fades out
    t = a[..., 3:]*soft; c = a[..., :3]*t; x, y = x+int(round(move[0])), y+int(round(move[1])); x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x+w, W), min(y+h, H)
    if x1 > x0 and y1 > y0: s = (slice(y0-y, y1-y), slice(x0-x, x1-x)); R = out[y0:y1, x0:x1]; R *= 1-t[s]; R += c[s]

def main():
    folder = Path(sys.argv[1]); step = (sys.argv[2:] or ["all"])[0]; folder.mkdir(parents=True, exist_ok=True)
    if step == "jinwoo": return jinwoo(folder/"jinwoo.npz", int(sys.argv[3]), HOME, 118.)
    sys.path[:0] = [str(HERE), str(TOOLS/"effects/braum")]; import motion as M, cv2, play, pictures; from stagecraft import Canvas, bloom, grade
    takes = story(); starts = np.cumsum([0]+[s.ticks for s in takes]); total = int(starts[-1])*FPS; want = [int(float(x)*FPS) for x in sys.argv[3:]] or list(range(total)); find = lambda k: (lambda i: (i, k-int(starts[i])*FPS))(int(np.searchsorted(starts, k/FPS, "right")-1))
    def wallpic(k):
        i, q = find(k); s = takes[i]
        if not s.wall: return None
        up, stands, _ = s.wall; t = q/FPS-up; return None if t < -7 or t > stands+5 else int((up+6)*FPS) if 6 <= t <= stands else q
    if step != "join":
        points(folder)
        for who, look, frames in (("jinwoo", dict(folder=str(JINWOO)), sorted({k % (LOOP*FPS) for k in want})), ("braum", dict(folder=str(M.body.HOME/"assets/braum")), want), ("wall", dict(shape=str(folder/"wall-shape.npz")), sorted({wallpic(k) for k in want}-{None}))):
            raw = folder/"raw"/who; todo = [k for k in frames if not (raw/f"game_{k:04d}.png").exists()]
            if not todo: continue
            job = dict(actors=[dict(look, points=str(folder/f"{who}.npz"))], crop=True, cams=[dict(name="game", turn=0, down=55, width=W/K, look=[0, 0, 0])], size=[W, H], engine="cycles", samples=6, out=str(raw), frames=todo); (folder/"job.json").write_text(json.dumps(job)); r = subprocess.run([PY(), "-I", str(HERE/"draw.py"), str(folder/"job.json")], capture_output=True, text=True)
            if "DRAWN" not in r.stdout: raise SystemExit(r.stdout[-1000:] + r.stderr[-3000:])
    pictures.make(folder/"sheets"); shows = []
    for s in takes:
        w = play.Show(folder/"sheets", M.RULES, s.place, None, s.edge); shows.append(w)
        for t, n, p in s.events: w.play(n, t, s.face, p)
    plate = cv2.imread(str(M.body.HOME/f"work/plate-{W}x{H}-{K}/plate.png")).astype("f4")[..., :3]/255; grey = plate.mean(-1, keepdims=True); plate = grey + (plate-grey)*.72; name = lambda k: (lambda i, q: max((m for m in takes[i].S if m[0] <= q/FPS), key=lambda m: m[0]))(*find(k))
    def pic(k, label=True):
        i, q = find(k); s, show, t = takes[i], shows[i], q/FPS; cv = Canvas(np.ascontiguousarray(plate[..., ::-1]).copy(), K); show.layer(cv, t, "under"); back = 0.
        for h, e, _ in s.events: back += {"basic_hit": .07, "sweep_hit": .12, "e_hit": .20}.get(e, 0)*(np.exp(-(t-h)*.35)*min(1, (t-h)*1.2) if t >= h else 0)          # what he hits is thrown back a little and comes home
        rgb = cv.a; bgr = np.ascontiguousarray(rgb[..., ::-1]); tile(bgr, folder, "jinwoo", k % (LOOP*FPS), ((s.foe[0]-HOME[0]+back)*K, -(s.foe[1]-HOME[1])*K*np.sin(np.radians(55)))); tile(bgr, folder, "braum", k); w = wallpic(k)
        if w is not None: tile(bgr, folder, "wall", w)
        cv.a = np.ascontiguousarray(bgr[..., ::-1]); show.blade(cv, t); [show.shot(cv, t, *x) for x in s.shots]; show.layer(cv, t, "over"); a = (grade(bloom(cv.a, K))[..., ::-1]*255+.5).astype("u1").copy(); text = NAMES[name(k)[1].split("@")[0]]
        for colour, thick in (((0, 0, 0), 7), ((255, 255, 255), 2)): cv2.putText(a, text if label else "", (36, 668), cv2.FONT_HERSHEY_SIMPLEX, 1.15, colour, thick, cv2.LINE_AA)
        return a
    if step == "sheet":
        w, h = 560, 400; cols = 4; big = np.zeros((-(-len(want)//cols)*h, cols*w, 3), "u1")
        for n, k in enumerate(want):
            i, q = find(k); s = takes[i]; x, y, _ = s.place(q/FPS)+([0, -1.4, 0] if s.wall else [.7, 0, 0]); cx = int(np.clip(W/2 + x*K - w/2, 0, W-w)); cy = int(np.clip(H/2 - y*K*np.sin(np.radians(55)) - 50 - h/2, 0, H-h)); c = pic(k, False)[cy:cy+h, cx:cx+w].copy(); m = name(k)
            for colour, thick in (((0, 0, 0), 4), ((255, 255, 255), 1)): cv2.putText(c, f"{m[1]} {q/FPS-m[0]:g}", (8, 22), cv2.FONT_HERSHEY_SIMPLEX, .6, colour, thick, cv2.LINE_AA)
            big[n//cols*h:(n//cols+1)*h, n % cols*w:(n % cols+1)*w] = c
        cv2.imwrite(str(folder/"sheet.jpg"), big, [cv2.IMWRITE_JPEG_QUALITY, 90]); return
    out = folder/"braum-beside-jinwoo.mp4"; ff = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "bgr24", "-s", f"{W}x{H}", "-r", str(30*FPS), "-i", "-", "-c:v", "libx264", "-crf", "18", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(out)], stdin=subprocess.PIPE)
    for k in want: ff.stdin.write(pic(k).tobytes())
    ff.stdin.close(); ff.wait(); print(out)
if __name__ == "__main__": main()

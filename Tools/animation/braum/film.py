"""Braum beside Jinwoo on the map's ground, from the game camera at twice its real size, 60 frames a second, every move with its name.
  python film.py <folder> [draw|join|sheet] [ticks...]      draw goes on where it stopped
Moves are joined as the game joins them. No effects yet: his are not made. Needs Blender, both heroes' finished files and the workshop's ground picture."""
import json, os, subprocess, sys
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; PY = lambda: str(Path(os.environ.get("RELAY_ANIM_HOME", Path.home()/".cache/relay-animation"))/"venv/bin/python"); W, H, K = 1280, 720, 112; FPS = 2;          # pictures a tick
NAMES = dict(run="Run", idle="Idle", basic_chop="Basic blow 1", basic_back="Basic blow 2", q="Q  Sweep", w="W  Shield up", w_hold="W  Held shield", w_walk="W  Walking behind it", w_hit="W  Blow on the shield", w_down="W  Shield down", e="E  Shoulder charge", r="R  Rampart (the wall itself is not drawn yet)", stun="Stunned", victory="Victory", death="Death")
 JINWOO = Path(os.environ.get("JINWOO", "/home/claude/keep/jinwoo-t075"))

def jinwoo(out, ticks, at, face):
    """Jinwoo in his fighting idle. In a process of his own, because the workshop knows one body at a time."""
    sys.path[:0] = [str(HERE.parent), str(HERE)]
    from relay_anim import clip as C, show as S; from relay_anim.m3 import v, ypr; import skin
    c = C.Clip("jinwoo_idle"); parts, names = skin.skin(JINWOO/"game.pkl"); m = S.simulate(lambda t: (c.pose(t % c.ticks), v(*at, 0), face), [q/FPS for q in range(ticks*FPS)], [], lambda *a: v(0, 0, 0)); R = ypr(face, 0, 0); pts = [[] for _ in parts]
    for f in m: [pts[i].append(p @ R.T + v(*at, 0)) for i, p in enumerate(skin.bend(parts, names, C.RIG, f["pose"]))]
    np.savez(out, **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)})

def story():
    """(from tick, clip, blend in ticks), his place and his facing at every tick. One long scene: comes in, strikes, blocks, charges, raises the wall, is stunned, wins."""
    import motion as M; from relay_anim.m3 import v, smooth
    E = M.load("braum_e"); a = -90.; fw = v(1, 0, 0); left = v(0, 1, 0); run = 5/30; walk = 2.5/30; t = 0; S = []; add = lambda n, d, b=4: (S.append((t, n, b)), t+d)[1]
    t = add("braum_run", 40, 0); i0 = t; t = add("braum_idle", 50); t = add("braum_basic_chop", 27); t = add("braum_idle", 10); t = add("braum_basic_back", 27); t = add("braum_idle", 10); t = add("braum_q", 26); t = add("braum_idle", 12); t = add("braum_w", 9, 0); t = add("braum_w_hold", 10, 0)
    w1 = t; t = add("braum_w_walk@90", 18, 4); w2 = t; t = add("braum_w_walk@-90", 18, 4); t = add("braum_w_down", 9, 3); t = add("braum_idle", 8, 3); t = add("braum_r", 40); t = add("braum_idle", 12); e0 = t; t = add("braum_e", 26, 0); t = add("braum_idle", 10); t = add("braum_stun", 44, 3); t = add("braum_idle", 6, 5); t = add("braum_victory", 84, 4)
    def place(q): return v(-6.95, -.35, 0) + fw*(run*min(q, i0) + (0 if q < e0 else E.where(min(q-e0, E.ticks))[1])) + left*walk*(min(max(q-w1, 0), 18) - min(max(q-w2, 0), 18))
    clips = [(s, M.load(n), b) for s, n, b in S]
    def controls(q):
        i = max(k for k, x in enumerate(clips) if x[0] <= max(q, 0)); one = lambda k: (lambda s, c: c.controls((q-s) % c.ticks if c.loop else min(max(q-s, 0), c.ticks)))(*clips[k][:2]); c = one(i); s, _, b = clips[i]
        return M.C.mix(one(i-1), c, 1-(1-(q-s)/b)**2) if i and b and q-s < b else c
    return M, S, t, place, (lambda q: a), controls

def points(folder):
    from relay_anim import show; import skin
    M, S, n, place, face, controls = story(); from relay_anim.m3 import v, ypr
    parts, names = skin.skin(M.body.HOME/"assets/braum/game.pkl"); m = show.simulate(lambda q: (M.RIG.solve(controls(q)), place(q), face(q)), [q/FPS for q in range(n*FPS)], [], lambda *a: v(0, 0, 0)); pts = [[] for _ in parts]
    for q, f in enumerate(m): R = ypr(face(q/FPS), 0, 0); [pts[i].append(p @ R.T + f["root"]) for i, p in enumerate(skin.bend(parts, names, M.RIG, f["pose"]))]
    np.savez(folder/"braum.npz", **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)}); env = {k: x for k, x in os.environ.items() if k != "RELAY_ANIM_BODY"}
    subprocess.run([PY(), str(HERE/"film.py"), str(folder), "jinwoo", "66"], check=True, env=env); (folder/"story.json").write_text(json.dumps(dict(moves=[[s, x] for s, x, _ in S], ticks=n, path=[place(q/FPS)[:2].tolist() for q in range(n*FPS)])))

def join(folder, k, plate, loop):
    """One picture: the ground, Jinwoo, and Braum, who always walks in front of him."""
    import cv2
    out = plate.copy()
    for who, f in (("jinwoo", k % loop), ("braum", k)):
        n = folder/"raw"/who/f"game_{f:04d}"; a = cv2.imread(f"{n}.png", cv2.IMREAD_UNCHANGED).astype("f4")/255; x, y = json.loads(Path(f"{n}.json").read_text()); h, w = a.shape[:2]; r, q = np.arange(w)[None, :, None], np.arange(h)[:, None, None]; soft = np.where(a[..., :3].max(-1, keepdims=True) > .02, 1, np.clip(np.minimum(np.minimum(r+1, w-r), np.minimum(q+1, h-q))/12, 0, 1))     # a shadow cut by the edge fades out
        t = a[..., 3:]*soft; R = out[y:y+h, x:x+w]; R[:] = R*(1-t) + a[..., :3]*t
    return out.clip(0, 1)

def main():
    folder = Path(sys.argv[1]); step = (sys.argv[2:] or ["all"])[0]; folder.mkdir(parents=True, exist_ok=True)
    if step == "jinwoo": return jinwoo(folder/"jinwoo.npz", int(sys.argv[3]), (1.35, .95), 118.)
    sys.path.insert(0, str(HERE)); import motion as M, cv2
    if step in ("all", "draw", "sheet"): points(folder)
    st = json.loads((folder/"story.json").read_text()); want = [int(float(x)*FPS) for x in sys.argv[3:]] or list(range(st["ticks"]*FPS)); loop = 66*FPS
    if step in ("all", "draw", "sheet"):
        for who, look, frames in (("jinwoo", JINWOO, sorted({k % loop for k in want})), ("braum", M.body.HOME/"assets/braum", want)):
            raw = folder/"raw"/who; todo = [k for k in frames if not (raw/f"game_{k:04d}.png").exists() or (step == "sheet" and who == "braum")]
            if not todo: continue
            job = dict(actors=[dict(folder=str(look), points=str(folder/f"{who}.npz"))], crop=True, cams=[dict(name="game", turn=0, down=55, width=W/K, look=[0, 0, 0])], size=[W, H], engine="cycles", samples=6, out=str(raw), frames=todo); (folder/"job.json").write_text(json.dumps(job)); r = subprocess.run([PY(), "-I", str(HERE/"draw.py"), str(folder/"job.json")], capture_output=True, text=True)
            if "DRAWN" not in r.stdout: raise SystemExit(r.stdout[-1000:] + r.stderr[-3000:])
    plate = cv2.imread(str(M.body.HOME/f"work/plate-{W}x{H}-{K}/plate.png")).astype("f4")[..., :3]/255; grey = plate.mean(-1, keepdims=True); plate = grey + (plate-grey)*.72; name = lambda k: max((m for m in st["moves"] if m[0] <= k/FPS), key=lambda m: m[0])
    def pic(k, label=True):
        a = (join(folder, k, plate, loop)*255+.5).astype("u1").copy(); text = NAMES[name(k)[1][6:].split("@")[0]]
        for colour, thick in (((0, 0, 0), 7), ((255, 255, 255), 2)): cv2.putText(a, text if label else "", (36, 668), cv2.FONT_HERSHEY_SIMPLEX, 1.15, colour, thick, cv2.LINE_AA)
        return a
    if step == "sheet":
        w, h = 420, 340; cols = 5; big = np.zeros((-(-len(want)//cols)*h, cols*w, 3), "u1")
        for i, k in enumerate(want):
            x, y = st["path"][k]; cx = int(np.clip(W/2 + x*K + 40 - w/2, 0, W-w)); cy = int(np.clip(H/2 - y*K*np.sin(np.radians(55)) - 70 - h/2, 0, H-h)); c = pic(k, False)[cy:cy+h, cx:cx+w].copy(); m = name(k); cv2.putText(c, f"{m[1][6:]} {k/FPS-m[0]:g}", (8, 20), cv2.FONT_HERSHEY_SIMPLEX, .55, (0, 0, 0), 4, cv2.LINE_AA); cv2.putText(c, f"{m[1][6:]} {k/FPS-m[0]:g}", (8, 20), cv2.FONT_HERSHEY_SIMPLEX, .55, (255, 255, 255), 1, cv2.LINE_AA); big[i//cols*h:(i//cols+1)*h, i % cols*w:(i % cols+1)*w] = c
        cv2.imwrite(str(folder/"sheet.jpg"), big, [cv2.IMWRITE_JPEG_QUALITY, 90]); return
    out = folder/"braum-beside-jinwoo.mp4"; ff = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "bgr24", "-s", f"{W}x{H}", "-r", str(30*FPS), "-i", "-", "-c:v", "libx264", "-crf", "18", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(out)], stdin=subprocess.PIPE)
    for k in want: ff.stdin.write(pic(k).tobytes())
    ff.stdin.close(); ff.wait(); print(out)
if __name__ == "__main__": main()

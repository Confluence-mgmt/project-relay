"""Braum beside Jinwoo on the map's ground, from the game camera at twice its real size.   python film.py <folder> [draw|join|sheet] [ticks...]
Moves are joined as the game joins them. No effects yet: his are not made. Needs Blender, both heroes' finished files and the workshop's ground picture."""
import json, os, subprocess, sys
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; PY = lambda: str(Path(os.environ.get("RELAY_ANIM_HOME", Path.home()/".cache/relay-animation"))/"venv/bin/python"); W, H, K = 1280, 720, 112; JINWOO = Path(os.environ.get("JINWOO", "/home/claude/keep/jinwoo-t075"))

def jinwoo(out, ticks, at, face):
    """Jinwoo in his fighting idle. In a process of his own, because the workshop knows one body at a time."""
    sys.path[:0] = [str(HERE.parent), str(HERE)]
    from relay_anim import clip as C, show as S; from relay_anim.m3 import v, ypr; import skin
    c = C.Clip("jinwoo_idle"); parts, names = skin.skin(JINWOO/"game.pkl"); m = S.simulate(lambda t: (c.pose(t % c.ticks), v(*at, 0), face), list(range(ticks)), [], lambda *a: v(0, 0, 0)); R = ypr(face, 0, 0); pts = [[] for _ in parts]
    for f in m: [pts[i].append(p @ R.T + v(*at, 0)) for i, p in enumerate(skin.bend(parts, names, C.RIG, f["pose"]))]
    np.savez(out, **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)})

def story():
    """(from tick, clip, blend in ticks), his place and his facing at every tick. One long scene: comes in, strikes, blocks, charges, raises the wall, is stunned, wins."""
    import motion as M; from relay_anim.m3 import v, smooth
    E = M.load("braum_e"); a = -90.; fw = v(1, 0, 0); left = v(0, 1, 0); run = 5/30; walk = 2.5/30; t = 0; S = []; add = lambda n, d, b=4: (S.append((t, n, b)), t+d)[1]
    t = add("braum_run", 34, 0); i0 = t; t = add("braum_idle", 34); t = add("braum_basic_chop", 27); t = add("braum_basic_back", 27, 2); t = add("braum_idle", 10); t = add("braum_q", 24); t = add("braum_idle", 14); w0 = t; t = add("braum_w", 9, 0); t = add("braum_w_hold", 14, 0); h1 = t-8
    w1 = t; t = add("braum_w_walk@90", 24, 4); w2 = t; t = add("braum_w_walk@-90", 24, 4); t = add("braum_w_hit", 10, 2); t = add("braum_r", 36, 3); t = add("braum_idle", 14); e0 = t; t = add("braum_e", 26, 0); t = add("braum_idle", 8); t = add("braum_stun", 44, 3); t = add("braum_idle", 8, 5); t = add("braum_victory", 78, 4); t = add("braum_death", 56, 3)
    def place(q): return v(-5.15, -.35, 0) + fw*(run*min(q, i0) + (0 if q < e0 else E.where(min(q-e0, E.ticks))[1])) + left*walk*(min(max(q-w1, 0), 24) - min(max(q-w2, 0), 24))
    clips = [(s, M.load(n), b) for s, n, b in S]
    def controls(q):
        i = max(k for k, x in enumerate(clips) if x[0] <= max(q, 0)); one = lambda k: (lambda s, c: c.controls((q-s) % c.ticks if c.loop else min(max(q-s, 0), c.ticks)))(*clips[k][:2]); c = one(i); s, _, b = clips[i]
        return M.C.mix(one(i-1), c, 1-(1-(q-s)/b)**2) if i and b and q-s < b else c
    return M, S, t, place, (lambda q: a), controls

def points(folder):
    from relay_anim import show; import skin
    M, S, n, place, face, controls = story(); from relay_anim.m3 import v, ypr
    parts, names = skin.skin(M.body.HOME/"assets/braum/game.pkl"); m = show.simulate(lambda q: (M.RIG.solve(controls(q)), place(q), face(q)), list(range(n)), [], lambda *a: v(0, 0, 0)); pts = [[] for _ in parts]
    for q, f in enumerate(m): R = ypr(face(q), 0, 0); [pts[i].append(p @ R.T + f["root"]) for i, p in enumerate(skin.bend(parts, names, M.RIG, f["pose"]))]
    np.savez(folder/"braum.npz", **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)}); env = {k: x for k, x in os.environ.items() if k != "RELAY_ANIM_BODY"}
    subprocess.run([PY(), str(HERE/"film.py"), str(folder), "jinwoo", str(n)], check=True, env=env); (folder/"story.json").write_text(json.dumps(dict(moves=[[s, x] for s, x, _ in S], ticks=n, path=[place(q)[:2].tolist() for q in range(n)])))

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
    if step == "jinwoo": return jinwoo(folder/"jinwoo.npz", int(sys.argv[3]), (1.95, .85), 118.)
    sys.path.insert(0, str(HERE)); import motion as M, cv2
    if step in ("all", "draw", "sheet"): points(folder)
    st = json.loads((folder/"story.json").read_text()); want = [int(x) for x in sys.argv[3:]] or list(range(st["ticks"])); loop = 66
    if step in ("all", "draw", "sheet"):
        for who, look, frames in (("jinwoo", JINWOO, sorted({k % loop for k in want})), ("braum", M.body.HOME/"assets/braum", want)):
            raw = folder/"raw"/who; todo = [k for k in frames if not (raw/f"game_{k:04d}.png").exists() or (step == "sheet" and who == "braum")]
            if not todo: continue
            job = dict(actors=[dict(folder=str(look), points=str(folder/f"{who}.npz"))], crop=True, cams=[dict(name="game", turn=0, down=55, width=W/K, look=[0, 0, 0])], size=[W, H], engine="cycles", samples=6, out=str(raw), frames=todo); (folder/"job.json").write_text(json.dumps(job)); r = subprocess.run([PY(), "-I", str(HERE/"draw.py"), str(folder/"job.json")], capture_output=True, text=True)
            if "DRAWN" not in r.stdout: raise SystemExit(r.stdout[-1000:] + r.stderr[-3000:])
    plate = cv2.imread(str(M.body.HOME/f"work/plate-{W}x{H}-{K}/plate.png")).astype("f4")[..., :3]/255; grey = plate.mean(-1, keepdims=True); plate = grey + (plate-grey)*.72; pic = lambda k: (join(folder, k, plate, loop)*255+.5).astype("u1"); name = lambda k: max((m for m in st["moves"] if m[0] <= k), key=lambda m: m[0])
    if step == "sheet":
        w, h = 420, 340; cols = 5; big = np.zeros((-(-len(want)//cols)*h, cols*w, 3), "u1")
        for i, k in enumerate(want):
            x, y = st["path"][k]; cx = int(np.clip(W/2 + x*K + 40 - w/2, 0, W-w)); cy = int(np.clip(H/2 - y*K*np.sin(np.radians(55)) - 70 - h/2, 0, H-h)); c = pic(k)[cy:cy+h, cx:cx+w].copy(); m = name(k); cv2.putText(c, f"{m[1][6:]} {k-m[0]}", (8, 20), cv2.FONT_HERSHEY_SIMPLEX, .55, (0, 0, 0), 4, cv2.LINE_AA); cv2.putText(c, f"{m[1][6:]} {k-m[0]}", (8, 20), cv2.FONT_HERSHEY_SIMPLEX, .55, (255, 255, 255), 1, cv2.LINE_AA); big[i//cols*h:(i//cols+1)*h, i % cols*w:(i % cols+1)*w] = c
        cv2.imwrite(str(folder/"sheet.jpg"), big, [cv2.IMWRITE_JPEG_QUALITY, 90]); return
    out = folder/"braum-beside-jinwoo.mp4"; ff = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "bgr24", "-s", f"{W}x{H}", "-r", "30", "-i", "-", "-c:v", "libx264", "-crf", "18", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(out)], stdin=subprocess.PIPE)
    for k in want: ff.stdin.write(pic(k).tobytes())
    ff.stdin.close(); ff.wait(); print(out)
if __name__ == "__main__": main()

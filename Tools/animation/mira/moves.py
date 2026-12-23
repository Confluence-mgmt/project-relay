#!/usr/bin/env python3
"""Mira's moves.   check [clip]    look <clip> <out.jpg> <tick> ...    body <her game.pkl or sculpt.pkl>
check needs only numpy. The pictures need Blender (Tools/animation/setup.sh) and her finished files (Tools/characters/mira), as body.toml says. ENGINE=cycles draws without a screen."""
import json, os, subprocess, sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))

def write_body(file):
    """rig.json from the finished hero: every joint, and where staff, bell, beads and sleeves are."""
    import pickle; sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "characters")); sk = pickle.load(open(file, "rb"))[0]; T = np.array([-1, -1, 1.]); s3 = sk.head["spine_03"]
    def r(x): return [round(float(q), 5) + 0. for q in np.asarray(x)*T]
    bones = [("root", None, np.zeros(3))] + [(b, sk.parent[b] or "root", sk.head[b]) for b in sk.names] + [("chest", "spine_03", s3 + [0, -.12, .10]), ("fx_origin", "spine_03", s3 + [0, -.45, .10])] + [(f"middle_01_{q}", f"hand_{q}", p) for q, p in sk.fist.items()]          # as factory/gamemesh.py names them
    held = {k: (x if isinstance(x, float) else [r(q) for q in x] if k == "beads" else r(x)) for k, x in sk.held.items()}
    (Path(__file__).resolve().parent/"rig.json").write_text("{\n\"source\": \"Project Relay, Tools/characters/mira (T-142)\",\n\"held\": " + json.dumps(held) + ",\n\"bones\": [\n" + ",\n".join(json.dumps(dict(name=n, parent=p, head=r(h))) for n, p, h in bones) + "\n]\n}\n"); print(len(bones), "bones")

def draw(name, ticks, out, face=-90., cols=7, size=300, near=145):
    """Each tick twice: from the game camera at 1.6 times its real size, and close up from the front."""
    sys.path.append(str(Path(__file__).resolve().parent.parent/"braum")); import motion as M, skin; from motion import body, load, v, ypr; from PIL import Image, ImageDraw; from relay_anim.show import font
    c = load(name); parts, names = skin.skin(body.HOME/"assets/mira/game.pkl"); W = ypr(face, 0, 0); fr = c.frames(4); roots = []; pts = [[] for _ in parts]; n = c.ticks
    for t in ticks:
        q = t % n if c.loop else min(max(t, 0), n); r = W @ c.where(t); roots.append(r)
        for i, p in enumerate(skin.bend(parts, names, M.RIG, fr[int(round(q*4))])): pts[i].append(p @ W.T + r)
    tmp = body.HOME/"work"/("mira_" + name.replace("@", "_")); tmp.mkdir(parents=True, exist_ok=True); np.savez(tmp/"p.npz", **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)})
    fw = W @ v(0, 1, 0); look = [(r + fw*.25 + v(0, 0, 1.0)).tolist() for r in roots]; cams = [dict(name="game", turn=0, down=55, width=size/90, look=look), dict(name="near", turn=face + near, down=12, width=3.3, look=look)]
    (tmp/"job.json").write_text(json.dumps(dict(actors=[dict(folder=str(body.HOME/"assets/mira"), points=str(tmp/"p.npz"))], cams=cams, size=[size, size], engine=os.environ.get("ENGINE", "clay"), samples=4, out=str(tmp), frames=list(range(len(ticks))))))
    r = subprocess.run([str(body.HOME/"venv/bin/python"), "-I", str(M.HERE.parent/"braum/draw.py"), str(tmp/"job.json")], capture_output=True, text=True)
    if "DRAWN" not in r.stdout: raise SystemExit(r.stdout[-1500:] + r.stderr[-3000:])
    cols = min(cols, len(ticks)); rows = -(-len(ticks)//cols); big = Image.new("RGB", (cols*size, rows*2*size), (52, 58, 52)); d = ImageDraw.Draw(big); land = set(c.src["lands"].values())
    for k, t in enumerate(ticks):
        for j, cam in enumerate(("game", "near")): im = Image.open(tmp/f"{cam}_{k:04d}.png").convert("RGBA"); big.paste(im, (k % cols*size, (k//cols*2+j)*size), im)
        d.text((k % cols*size+8, k//cols*2*size+6), f"{name[5:]} {t:g}" + (" *" if t in land else ""), font=font(17), fill=(255, 220, 90) if t in land else "white", stroke_width=2, stroke_fill="black")
    big.save(out, quality=88); return big

def main():
    a = sys.argv[1:] or ["check"]
    if a[0] == "body": return write_body(a[1])
    if a[0] == "check":
        import motion as M, judge; bad = 0
        for n in a[1:] or M.ALL: p, notes = judge.run(M.load(n)); bad += len(p); print(f"{n:22} {'ok  ' if not p else 'FAIL'} {notes}"); [print("   -", x) for x in p[:14]]
        print(f"Mira's moves: {'PASSED' if not bad else 'FAILED'}"); sys.exit(bool(bad))
    if a[0] == "look": draw(a[1], [float(x) for x in a[3:]], a[2])
if __name__ == "__main__": main()

#!/usr/bin/env python3
"""Braum's moves.   check [clip]    look <clip> <out.jpg> <tick> ...    sheet <folder>    body
check needs only numpy. The pictures need Blender (Tools/animation/setup.sh) and his finished files (Tools/characters/braum), as body.toml says."""
import json, subprocess, sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
import motion as M
from motion import C, body, load, v, ypr

def draw(name, ticks, out, face=-90., cols=6, size=300):
    """Each tick twice: from the game camera at 1.6 times its real size, and close up from the front."""
    from PIL import Image, ImageDraw
    import skin
    from relay_anim.show import font
    c = load(name); parts, names = skin.skin(body.HOME / "assets/braum/game.pkl"); W = ypr(face, 0, 0); fr = c.frames(4); roots = []; pts = [[] for _ in parts]; n = c.ticks
    for t in ticks:
        q = t % n if c.loop else min(max(t, 0), n); r = W @ c.where(t); roots.append(r)
        for i, p in enumerate(skin.bend(parts, names, M.RIG, fr[int(round(q*4))])): pts[i].append(p @ W.T + r)
    tmp = body.HOME / "work" / ("braum_" + name.replace("@", "_")); tmp.mkdir(parents=True, exist_ok=True); np.savez(tmp / "p.npz", **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)})
    fw = W @ v(0, 1, 0); look = [(r + fw*.35 + v(0, 0, .85)).tolist() for r in roots]; cams = [dict(name="game", turn=0, down=55, width=size/90, look=look), dict(name="near", turn=face + 145, down=12, width=3.3, look=look)]
    (tmp / "job.json").write_text(json.dumps(dict(actors=[dict(folder=str(body.HOME / "assets/braum"), points=str(tmp / "p.npz"))], cams=cams, size=[size, size], engine="clay", out=str(tmp), frames=list(range(len(ticks))))))
    r = subprocess.run([str(body.HOME / "venv/bin/python"), "-I", str(M.HERE / "draw.py"), str(tmp / "job.json")], capture_output=True, text=True)
    if "DRAWN" not in r.stdout: raise SystemExit(r.stdout[-1500:] + r.stderr[-3000:])
    cols = min(cols, len(ticks)); rows = -(-len(ticks)//cols); big = Image.new("RGB", (cols*size, rows*2*size)); d = ImageDraw.Draw(big); land = set(c.src["lands"].values())
    for k, t in enumerate(ticks):
        for j, cam in enumerate(("game", "near")): big.paste(Image.open(tmp / f"{cam}_{k:04d}.png").convert("RGB"), (k % cols*size, (k//cols*2 + j)*size))
        d.text((k % cols*size + 8, k//cols*2*size + 6), f"{name[6:]} {t:g}" + (" *" if t in land else ""), font=font(17), fill=(255, 220, 90) if t in land else "white", stroke_width=2, stroke_fill="black")
    big.save(out, quality=88); return big

def main():
    a = sys.argv[1:] or ["check"]
    if a[0] == "check":
        import judge; bad = 0
        for n in a[1:] or M.ALL: p, notes = judge.run(load(n)); bad += len(p); print(f"{n:22} {'ok  ' if not p else 'FAIL'} {notes}"); [print("   -", x) for x in p[:12]]
        print(f"Braum's moves: {'PASSED' if not bad else 'FAILED'}"); sys.exit(bool(bad))
    if a[0] == "look": draw(a[1], [float(x) for x in a[3:]], a[2])
if __name__ == "__main__": main()

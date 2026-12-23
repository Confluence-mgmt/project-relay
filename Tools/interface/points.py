"""Bends a hero into poses of his clips and writes the points for shoot.py.
  python points.py <folder of his moves> <his game folder> <out.npz> <face> <clip:tick[:x:y]> ...     (his moves: Tools/animation/braum or kite)"""
import sys
from pathlib import Path
import numpy as np
mine, files, out, face, *want = sys.argv[1:]; sys.path[:0] = [mine, str(Path(mine).parent), str(Path(mine).parents[1]/"characters")]
import motion as M, skin
parts, names = skin.skin(Path(files)/"game.pkl"); pts = [[] for _ in parts]
for w in want:
    clip, t, *at = w.split(":"); f = face; x, y, *g = [float(q) for q in at] or (0, 0); W = M.ypr(float(g[0]) if g else float(face), 0, 0); c = M.load(clip); fr = c.frames(4); q = min(float(t), c.ticks); more = [c.arrow(q)] if hasattr(c, "arrow") else []
    for i, p in enumerate(skin.bend(parts, names, M.RIG, fr[int(round(q*4))], *more)): pts[i].append(p @ W.T + W @ c.where(q)*0 + [x, y, 0])
np.savez(out, **{f"p{i}": np.array(p, "f4") for i, p in enumerate(pts)}); print("POINTS", [np.array(p).shape for p in pts])

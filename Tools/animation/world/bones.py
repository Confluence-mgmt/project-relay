"""python bones.py <folder of things>     writes bones.json: hinges, sockets, triangles and one box for each piece. With it the moves can be checked on any machine, without Blender."""
import json, sys
from pathlib import Path
import numpy as np

FILE = Path(__file__).with_name("bones.json")
def note(folder):
    out = {}
    for f in sorted(Path(folder).glob("*.npz")):
        Z = dict(np.load(f)); r = lambda a: np.round(np.asarray(a, float), 4).tolist(); out[f.stem] = dict(names=Z["names"].tolist(), parent=Z["parent"].tolist(), pivot=r(Z["pivot"]), sockets=Z["sockets"].tolist(), socket_bone=Z["socket_bone"].tolist(), socket_at=r(Z["socket_at"]), triangles=int((Z["corners"] - 2).sum()), boxes=[[r(Z["points"][Z["bone"] == i].min(0)), r(Z["points"][Z["bone"] == i].max(0))] if (Z["bone"] == i).any() else None for i in range(len(Z["names"]))])
    FILE.write_text("{\n" + ",\n".join(f'"{k}": {json.dumps(v, separators=(",", ":"))}' for k, v in out.items()) + "\n}\n")
def things():
    """Every thing as the moves need it, with the eight corners of each piece's box in place of its points."""
    out = {}
    for k, v in json.loads(FILE.read_text()).items():
        P, b = [], []
        for i, q in enumerate(v["boxes"]):
            if q: P += [[q[x][0], q[y][1], q[z][2]] for x in (0, 1) for y in (0, 1) for z in (0, 1)]; b += [i] * 8
        out[k] = {n: np.array(v[n]) for n in ("names", "parent", "pivot", "sockets", "socket_bone", "socket_at")} | dict(points=np.array(P), bone=np.array(b), triangles=v["triangles"])
    return out
if __name__ == "__main__": note(sys.argv[1])

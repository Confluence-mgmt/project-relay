"""Packs the pieces of the interface into the one picture that PartPen draws from.
    python3 Tools/unity/atlas.py <folder with parts.csv and a PNG for each line>
parts.csv: name,pad,left,top,right,bottom. All in pixels at 1080 lines, the pictures are twice as large. pad: how far the shadow hangs out on each side.
The other four: what never stretches, counted from the thing itself. All 0: the picture is only made larger or smaller as a whole.
Writes Resources/Interface/atlas.png and atlas.bytes (see PartBook). The same pieces always give the same files."""
import csv, sys
from pathlib import Path
import numpy as np
from PIL import Image
SIZE, ONE, GAP = 2048, 2, 8     # GAP: so far a small copy of the picture (mipmap) may reach into the neighbour
OUT = Path(__file__).resolve().parents[2]/"Game/Assets/Relay/Resources/Interface"


def grown(a, by):
    """The edge goes on outside, and see-through points take the colour of their neighbours. Otherwise a dark seam shows in the small copies."""
    a = np.pad(a, ((by, by), (by, by), (0, 0)), mode="edge").astype("f4")
    colour, known = a[..., :3].copy(), a[..., 3] > 8
    for _ in range(by*2):
        near = np.zeros_like(colour); count = np.zeros(known.shape, "f4")
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            k = np.roll(known, (dy, dx), (0, 1)); near += np.roll(colour, (dy, dx), (0, 1))*k[..., None]; count += k
        new = ~known & (count > 0); colour[new] = near[new]/count[new][:, None]; known = known | new
    a[..., :3] = colour
    return (a+.5).astype("u1")


def pack(sizes):
    """Shelves, the highest first. Good enough: the pieces are few and most have the same size."""
    x = y = high = 0; places = {}
    for name, (w, h) in sorted(sizes.items(), key=lambda s: (-s[1][1], -s[1][0], s[0])):
        if x+w > SIZE: x, y, high = 0, y+high, 0
        if y+h > SIZE or w > SIZE: raise SystemExit(f"atlas: no room for {name}")
        places[name] = (x, y); x += w; high = max(high, h)
    return places


def make(folder):
    rows = {r["name"]: r for r in csv.DictReader(open(folder/"parts.csv"))}
    cells = {n: grown(np.asarray(Image.open(folder/f"{n}.png").convert("RGBA")), GAP) for n in rows}
    atlas = np.zeros((SIZE, SIZE, 4), "u1"); lines = [f"{SIZE} {SIZE} {ONE}"]
    places = pack({n: (c.shape[1], c.shape[0]) for n, c in cells.items()})
    for n in sorted(rows):
        (x, y), c, r = places[n], cells[n], rows[n]; h, w = c.shape[:2]; atlas[y:y+h, x:x+w] = c
        lines.append(" ".join([n, str(x+GAP), str(y+GAP), str(w-2*GAP), str(h-2*GAP), *(r[k] for k in ("pad", "left", "top", "right", "bottom"))]))
    used = sum(c.shape[0]*c.shape[1] for c in cells.values())/SIZE**2
    return Image.fromarray(atlas), "\n".join(lines)+"\n", used


if __name__ == "__main__":
    image, table, used = make(Path(sys.argv[1]))
    image.save(OUT/"atlas.png"); (OUT/"atlas.bytes").write_text(table)
    print(f"atlas: {table.count(chr(10))-1} pieces, {used:.0%} of {SIZE} x {SIZE}")

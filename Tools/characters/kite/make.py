"""python make.py sculpt kite-sculpt.pkl | game kite-sculpt.pkl folder [texture size]
Runs the shared factory for Kite: her module and her colours are put in place first, so nothing shared needs to know her."""
import os, pickle, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE); sys.path.insert(0, TOOLS)
import bpy
from kite import kite
sys.modules["heroes.kite"] = kite

if __name__ == "__main__":
    what, *given = sys.argv[1:]; t0 = time.time()
    if what == "sculpt": sk, parts = kite.build(); pickle.dump((sk, parts), open(given[0], "wb")); print("kite", len(parts), "parts", sum(len(p[2]) for p in parts), "points", round(time.time() - t0), "s")
    elif what == "game":
        path = os.path.join(TOOLS, "factory/gamemesh.py"); text = open(path).read(); sys.argv = ["gamemesh.py", *given]
        if '"BUDGET"' not in text:          # until Braum's two lines for a hero's own budget are on main (T-101)
            a, b = '"other": 1200}', "area = [sum(f.area for f in o.data.polygons) for o in high]"; assert a in text and b in text
            text = text.replace(a, a + ' | getattr(paint, "BUDGET", {})', 1).replace(b, 'area = [sum(f.area for f in o.data.polygons) * getattr(paint, "MORE", {}).get(o.name.split(".")[0], 1) for o in high]', 1)
        exec(compile(text, path, "exec"), {"__name__": "__main__", "__file__": path})

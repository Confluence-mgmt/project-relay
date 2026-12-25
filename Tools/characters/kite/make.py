"""python make.py sculpt kite-sculpt.pkl | game kite-sculpt.pkl folder [texture size]
Runs the shared factory for Kite: her module and her colours are put in place first, so nothing shared needs to know her."""
import os, pickle, runpy, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE); sys.path.insert(0, TOOLS)
import bpy
from kite import kite
sys.modules["heroes.kite"] = kite

if __name__ == "__main__":
    what, *given = sys.argv[1:]; t0 = time.time()
    if what == "sculpt": sk, parts = kite.build(); pickle.dump((sk, parts), open(given[0], "wb")); print("kite", len(parts), "parts", sum(len(p[2]) for p in parts), "points", round(time.time() - t0), "s")
    elif what == "game":
        if not os.path.basename(given[0]).startswith("kite-"): sys.exit(f"{given[0]}: the file must be called kite-something.pkl. The factory finds her face paint by that name, and without it she comes out with no brows and no strokes")
        sys.argv = ["gamemesh.py", *given]; runpy.run_path(os.path.join(TOOLS, "factory/gamemesh.py"), run_name="__main__")

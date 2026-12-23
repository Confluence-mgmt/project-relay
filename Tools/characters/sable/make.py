"""python make.py sculpt sable-sculpt.pkl | game sable-sculpt.pkl folder [texture size]
Runs the shared factory for Sable: her module and her colours are put in place first, so nothing shared needs to know her."""
import os, pickle, runpy, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE); sys.path.insert(0, TOOLS)
import bpy
from sable import finish, sable
sys.modules["heroes.sable"] = sable

if __name__ == "__main__":
    what, *given = sys.argv[1:]; t0 = time.time()
    if what == "sculpt": sk, parts = sable.build(); pickle.dump((sk, parts), open(given[0], "wb")); print("sable", len(parts), "parts", sum(len(p[2]) for p in parts), "points", sum(sum(len(f) - 2 for f in p[5][1]) for p in parts if p[5] and p[0] != "skin"), "light triangles", round(time.time() - t0), "s")
    elif what == "game":
        sys.argv = ["gamemesh.py", *given]; finish.finish(runpy.run_path(os.path.join(TOOLS, "factory/gamemesh.py"), run_name="__main__"))

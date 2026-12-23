"""python make.py sculpt vex-sculpt.pkl | game vex-sculpt.pkl folder [texture size]
Runs the shared factory for Vex: his module and his colours are put in place first, so nothing shared needs to know him."""
import os, pickle, runpy, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE); sys.path.insert(0, TOOLS)
import bpy
from vex import finish, vex
sys.modules["heroes.vex"] = vex

if __name__ == "__main__":
    what, *given = sys.argv[1:]; t0 = time.time()
    if what == "sculpt": sk, parts = vex.build(); pickle.dump((sk, parts), open(given[0], "wb")); print("vex", len(parts), "parts", sum(len(p[2]) for p in parts), "points", round(time.time() - t0), "s")
    elif what == "game": sys.argv = ["gamemesh.py", *given]; finish.finish(runpy.run_path(os.path.join(TOOLS, "factory/gamemesh.py"), run_name="__main__"))

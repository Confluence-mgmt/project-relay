"""python make.py sculpt out-braum.pkl | game braum-sculpt.pkl folder | clay sculpt.pkl out.png azimuth [bust]
Runs the shared factory for Braum: his module and his colours are put in place first, so nothing shared needs to know him."""
import os, pickle, runpy, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE); sys.path.insert(0, TOOLS)
import bpy
from braum import braum, finish
sys.modules["heroes.braum"] = braum

if __name__ == "__main__":
    what, *given = sys.argv[1:]; t0 = time.time()
    if what == "sculpt":
        sk, parts = braum.build(); pickle.dump((sk, parts), open(given[0], "wb")); print("braum", len(parts), "parts", sum(len(p[2]) for p in parts), "points", round(time.time() - t0), "s")
    elif what == "game": sys.argv = ["gamemesh.py", *given]; finish.finish(runpy.run_path(os.path.join(TOOLS, "factory/gamemesh.py"), run_name="__main__"))

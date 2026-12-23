"""python make.py sculpt mira-sculpt.pkl | game mira-sculpt.pkl folder [texture size]
Runs the shared factory for Mira: her module and her colours are put in place first, so nothing shared needs to know her."""
import os, pickle, runpy, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE); sys.path.insert(0, TOOLS)
import bpy
from mira import mira
sys.modules["heroes.mira"] = mira

if __name__ == "__main__":
    what, *given = sys.argv[1:]; t0 = time.time()
    if what == "sculpt":
        sk, parts = mira.build(); parts = [(a, b, X.astype("f4"), F, T.astype("f4"), low) for a, b, X, F, T, low in parts]; pickle.dump((sk, parts), open(given[0], "wb"))
        print("mira", len(parts), "parts", sum(len(p[2]) for p in parts), "points,", sum(2 * len(p[5][1]) for p in parts if p[5] and p[0] != "skin"), "triangles in light versions", round(time.time() - t0), "s")
    elif what == "game":
        sys.argv = ["gamemesh.py", *given]; runpy.run_path(os.path.join(TOOLS, "factory/gamemesh.py"), run_name="__main__")

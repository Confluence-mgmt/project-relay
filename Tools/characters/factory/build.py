"""python build.py jinwoo out.pkl      Builds a hero's sculpt from heroes/<name>.py and keeps it in one file for the next steps."""
import importlib, os, pickle, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import bpy  # noqa: F401  first: it brings mathutils

name, out = sys.argv[1:3]; t0 = time.time(); sk, parts = importlib.import_module("heroes." + name).build()
pickle.dump((sk, parts), open(out, "wb")); print(name, len(parts), "parts", sum(len(p[2]) for p in parts), "points", round(time.time() - t0), "s")

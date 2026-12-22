"""Clips to FBX files in Tools/animation/fbx."""
import json, subprocess
import numpy as np
from . import show as S
from .m3 import *
from .clip import RIG


def run(names, load):
    work = S.HOME / "work/fbx"; work.mkdir(parents=True, exist_ok=True); out = S.HERE / "fbx"; out.mkdir(exist_ok=True); jobs = []
    for n in names:
        c = load(n); label = n.replace("@-", "_right").replace("@", "_left").replace("_left0", "_forward").replace("_left180", "_back"); fr = c.frames(2); P = lambda b: np.array([f["P"][b] for f in fr])
        np.savez(work / f"{label}.npz", bones=np.array(RIG.names), rot=np.array([[quat(f["D"][b]) for b in RIG.names] for f in fr]), hips=P("pelvis") - RIG.head["pelvis"], hand_r=P("hand_r"), foot_l=P("foot_l"), head=P("Head"))
        jobs.append(dict(name=label, poses=str(work / f"{label}.npz"), out=str(out / f"{label}.fbx")))
    (work / "job.json").write_text(json.dumps(dict(body=str(S.HOME / "assets/Superhero_Male_FullBody.gltf"), clips=jobs, verify=True)))
    r = subprocess.run(["nice", "-n", "5", str(S.HOME / "venv/bin/python"), str(S.HERE / "blender/export_fbx.py"), str(work / "job.json")], capture_output=True, text=True)
    print("\n".join(x for x in r.stdout.splitlines() if x.startswith("FBX")))
    if r.returncode or "read back" not in r.stdout: raise SystemExit(r.stdout[-2000:] + r.stderr[-3000:])

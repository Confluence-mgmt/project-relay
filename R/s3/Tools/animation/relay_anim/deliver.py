"""Clips to FBX files in Tools/animation/fbx, and a note of which clip each file was made from."""
import hashlib, json, subprocess
import numpy as np
from . import body, clip as C
from .m3 import *

OUT = body.TOOL / "fbx"; NOTE = OUT / "made-from.json"
POINTS = ("hand_l", "hand_r", "foot_l", "foot_r", "ball_l", "ball_r", "Head", "pelvis")


def label(n): return n.replace("@-", "_right").replace("@", "_left").replace("_left0", "_forward").replace("_left180", "_back")
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()[:16]


def stale(name, fingerprint):
    """Why the FBX of this clip can not be trusted, or nothing."""
    f = OUT / f"{label(name)}.fbx"; note = json.loads(NOTE.read_text()) if NOTE.exists() else {}; made = note.get(label(name))
    if made is None or not f.exists(): return "has no FBX yet. Run anim.py fbx"
    if made["clip"] != fingerprint: return "changed after its FBX was made. Run anim.py fbx"
    if made["file"] != digest(f): return "has an FBX that is not the one we checked. Run anim.py fbx"


def run(names, load):
    work = body.HOME / "work/fbx"; work.mkdir(parents=True, exist_ok=True); OUT.mkdir(exist_ok=True); jobs, prints = [], {}
    for n in names:
        fr = load(n).frames(2); P = lambda b: np.array([f["P"][b] for f in fr]); l = label(n); prints[l] = C.fingerprint(fr)
        np.savez(work / f"{l}.npz", bones=np.array(C.RIG.names), rot=np.array([[quat(f["D"][b]) for b in C.RIG.names] for f in fr]),
                 hips=P("pelvis") - C.RIG.head["pelvis"], **{"at_"+b: P(b) for b in POINTS})
        jobs.append(dict(name=l, poses=str(work / f"{l}.npz"), out=str(OUT / f"{l}.fbx")))
    (work / "job.json").write_text(json.dumps(body.job(clips=jobs)))
    r = subprocess.run(["nice", "-n", "5", str(body.HOME / "venv/bin/python"), str(body.TOOL / "blender/export_fbx.py"), str(work / "job.json")], capture_output=True, text=True)
    print("\n".join(x for x in r.stdout.splitlines() if x.startswith("FBX read back")))
    if r.returncode or "FBX all read back" not in r.stdout: raise SystemExit(r.stdout[-1500:] + r.stderr[-3000:])
    note = json.loads(NOTE.read_text()) if NOTE.exists() else {}
    note.update({l: dict(clip=p, file=digest(OUT / f"{l}.fbx")) for l, p in prints.items()}); NOTE.write_text(json.dumps(note, indent=1, sort_keys=True) + "\n")

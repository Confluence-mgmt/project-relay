"""The one body setting, body.toml, for the solver, the pictures and the FBX files."""
import os, tomllib
from pathlib import Path

TOOL = Path(__file__).resolve().parent.parent
HOME = Path(os.environ.get("RELAY_ANIM_HOME", Path.home() / ".cache/relay-animation"))
FILE = Path(os.environ.get("RELAY_ANIM_BODY", TOOL / "body.toml")).resolve()
SET = tomllib.loads(FILE.read_text())
RIG_FILE = FILE.parent / SET["rig"]
def job(**more):
    """What the Blender scripts need to know about the body."""
    return dict(body=dict(SET, model=str(HOME / SET["model"])), **more)

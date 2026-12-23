"""python3 measure.py game.pkl      Writes rig.json: his skeleton, and how his blades lie in his hands, from the finished body. Once for each new body."""
import json, pickle, sys
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent

def write_rig(game):
    """His skeleton and the way his blades lie in his hands, from the finished body (game.pkl) to rig.json."""
    import pickle
    sys.path.insert(0, str(HERE.parents[1] / "characters")); sk = pickle.load(open(game, "rb"))[0]; F = np.array([-1, -1, 1.]); r = lambda x: [round(float(q), 5) for q in np.asarray(x)*F]; H = dict(sk.head)
    H["root"] = np.zeros(3); parent = dict(sk.parent, root=None, pelvis="root"); H["chest"], parent["chest"] = H["spine_03"] + [0, -.12, .10], "spine_03"; H["fx_origin"], parent["fx_origin"] = H["spine_03"] + [0, -.45, .10], "spine_03"
    for s in "lr": H["middle_01_"+s], parent["middle_01_"+s] = sk.fist[s], "hand_"+s
    names = ["root"] + sk.names + ["chest", "fx_origin", "middle_01_l", "middle_01_r"]; blades = {s: dict(point=r(sk.bladeframe[s] @ [*sk.blade["point"], 0]), edge=r(sk.bladeframe[s][:, 0]), long=round(float(sk.blade["long"]), 4)) for s in "lr"}
    (HERE / "rig.json").write_text(json.dumps(dict(source="Project Relay, Tools/characters/vex (T-141)", blades=blades, bones=[dict(name=n, parent=parent[n], head=r(H[n])) for n in names]), indent=0)); print("BODY", len(names), "bones", blades)

if __name__ == "__main__": write_rig(sys.argv[1])

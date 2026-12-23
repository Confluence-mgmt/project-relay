"""Poses to points: hangs a hero's finished skin (game.pkl from Tools/characters) on solved poses, for any picture. Numpy only."""
import pickle, sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "characters"))

def skin(game):
    """[(points, weights)] for the body and, if he has it, his hair. Bone names. Everything turned from Blender's -y to the workshop's y."""
    sk, X, F, uv, hair = pickle.load(open(game, "rb")); T = np.array([-1, -1, 1.]); return [(np.asarray(x)[:, :3]*T, np.asarray(x)[:, 3:3+len(sk.names)]) for x in (X, hair[0]) if len(x)], sk.names

def bend(parts, names, rig, f):
    """The skin in one pose, in his own space."""
    out = []
    for P, W in parts:
        Q = np.zeros_like(P)
        for i, b in enumerate(names):
            k = W[:, i] > 0
            if k.any(): Q[k] += W[k, i:i+1]*((P[k] - rig.head[b]) @ f["D"][b].T + f["P"][b])
        out.append((Q/W.sum(1, keepdims=True).clip(1e-9)).astype("f4"))
    return out

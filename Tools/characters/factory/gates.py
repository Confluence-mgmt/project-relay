"""python gates.py folder      The gates that a machine can judge. Any FAIL stops the hero. Numpy and Pillow only.
folder holds numbers.json, colour.png, game.pkl from gamemesh.py, and game.png + maskgame.png from show.py (the real camera)."""
import json, os, pickle, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import numpy as np
from PIL import Image, ImageFilter

LUM = np.array([.2126, .7152, .0722])

def picture(p): return np.asarray(Image.open(p).convert("RGB"), float) / 255

def budget(n):
    yield "triangles, at most 25,000 (SPEC 17)", n["triangles"], n["triangles"] <= 25000
    yield "materials, at most 2", n["materials"], n["materials"] <= 2
    yield "texture side, at most 2048", n["texture"], n["texture"] <= 2048
    yield "bones on one point, at most 4", n["most_bones_per_point"], n["most_bones_per_point"] <= 4
    yield "points without a bone, none", n["points_without_bone"], n["points_without_bone"] == 0
    yield "texture area in use, at least 45%", n["texture_used"], n["texture_used"] >= .45

def values(height, colour):
    """height 0 feet to 1 head, colour 0..1 per point. The rules are from Valve's Dota 2 character guide."""
    L = colour @ LUM; lo, hi = L[height < .33].mean(), L[height > .66].mean(); flat = colour.max(1) - colour.min(1)
    yield "upper body lighter than legs, at least 1.25 times", round(hi / lo, 2), hi / lo >= 1.25
    yield "upper body has more contrast than legs", round(L[height > .66].std() / L[height < .33].std(), 2), L[height > .66].std() > L[height < .33].std()
    yield "pure black or white, under 2% of points", round(float(((L < .012) | (L > .97)).mean()), 4), ((L < .012) | (L > .97)).mean() < .02
    yield "strong colour only in small places, under 25%", round(float((flat > .55).mean()), 3), (flat > .55).mean() < .25

def readability(shot, mask):
    """At true size: tall enough, and different from the ground next to him."""
    m = mask > .5; y = np.nonzero(m.any(1))[0]; h = y.max() - y.min() + 1; ring = np.asarray(Image.fromarray((m * 255).astype("uint8")).filter(ImageFilter.MaxFilter(13)), float) > 127; ring &= ~m; L = shot @ LUM
    yield "pixels tall from the game camera, 60 to 95", int(h), 60 <= h <= 95
    d = np.abs(shot[m] - shot[ring].mean(0)).sum(1); yield "pixels that differ clearly from the ground, at least 55%", round(float((d > .22).mean()), 3), (d > .22).mean() >= .55
    up = m.copy(); up[(y.min() + y.max()) // 2:] = False; yield "light and dark inside the upper body, spread at least 0.12", round(float(L[up].std()), 3), L[up].std() >= .12

def run(folder):
    n = json.load(open(f"{folder}/numbers.json")); out = list(budget(n)); sk, X, F, uv, _ = pickle.load(open(f"{folder}/game.pkl", "rb")); tex = picture(f"{folder}/colour.png"); s = len(tex); c = np.concatenate([np.asarray(f) for f in F]); px = np.clip((uv.reshape(-1, 2) * s).astype(int), 0, s - 1); z = X[c, 2]
    out += values((z - z.min()) / np.ptp(z), tex[s - 1 - px[:, 1], px[:, 0]])
    have = all(os.path.exists(f"{folder}/{f}") for f in ("game.png", "maskgame.png"))
    if not have: out.append(("pictures from the game camera, game.png and maskgame.png", "missing", False))
    else: out += readability(picture(f"{folder}/game.png"), np.asarray(Image.open(f"{folder}/maskgame.png").getchannel("A"), float) / 255)
    return out

if __name__ == "__main__":
    bad = 0
    for what, value, ok in run(sys.argv[1]): print("ok  " if ok else "FAIL", what, "->", value); bad += not ok
    print("gates:", "passed" if not bad else f"{bad} failed"); sys.exit(bool(bad))

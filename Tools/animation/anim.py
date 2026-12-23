#!/usr/bin/env python3
"""The animation workshop. See README.md.
  anim.py check [clip]          feet, pops, loops, limbs, hit ticks. Needs only numpy
  anim.py sheet <clip> [out]    contact sheet and short video from the game camera and close up
  anim.py look <clip> <out.jpg> <tick> ...   the same for a few ticks only, quickly
  anim.py fbx [clip]            writes the FBX files, reads every frame back and notes what they were made from
  anim.py film <take> <folder> [draw|show] [fps] [part/parts]      the film with effects from the game camera (relay_anim/film.py)
  anim.py stills <take> <folder> all|draw|show <tick> ...          a contact sheet of single moments of a take
  anim.py body                  reads the skeleton of the body named in body.toml
  anim.py reel [out]            Jinwoo runs, throws Q while running, and runs on
Clips: jinwoo_run, jinwoo_q, and jinwoo_q@0 @45 @90 @135 @180 @-135 @-90 @-45 for Q while running that way (degrees to his left)."""
import sys, time
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))

DIRS = (0, 45, 90, 135, 180, -135, -90, -45)
ALL = ["jinwoo_idle", "jinwoo_run", "jinwoo_basic_r", "jinwoo_basic_l", "jinwoo_basic_r_step", "jinwoo_basic_l_step", "jinwoo_w", "jinwoo_w_hold", "jinwoo_w_hit", "jinwoo_w_down", "jinwoo_e", "jinwoo_r", "jinwoo_stun", "jinwoo_death", "jinwoo_victory", "jinwoo_q"] + [f"{n}@{d}" for n in ("jinwoo_q", "jinwoo_w_walk") for d in DIRS]
def load(name):
    from relay_anim import clip as C
    base, _, d = name.partition("@"); return C.Clip(base, int(d) if d else None)

def sheet(name, out):
    import numpy as np
    from PIL import Image, ImageDraw
    from relay_anim import show as S
    from relay_anim.m3 import ypr, v
    c = load(name); out = Path(out); out.mkdir(parents=True, exist_ok=True); tmp = S.HOME / "work" / name.replace("@", "_"); label = name.replace("@", "_")
    face = -60. if not c.loop else -90.
    n = c.ticks; at = lambda t: (c.pose(t % n if c.loop else min(max(t, 0), n)), ypr(face, 0, 0) @ c.where(t), face)
    game = dict(S.GAME, width=288*34/1920, size=[288, 256]); close = dict(name="close", down=16, turn=face + 128, width=2.9, size=[288, 256])
    look = lambda t, root, cam: root + ypr(face, 0, 0) @ v(0, .25, 0) + v(0, 0, .82)
    if c.loop: ticks = [round(n*i/6)/2 for i in range(12)]
    elif c.direction is not None: ticks = [0, 3, 5, 8, 11, 14, 18, 23, 28, 32, 37, 41, 44.5, 46.5, 48, 51, 54]; ticks.insert(11, 39)
    else: ticks = [0, 2.5, 4, 5, 7, 9, 11, 12.5, 13.5, 14, 16, 18, 21.5, 23, 27, 30.5, 32, 35, 38, 41, 44, 46, 46.5, 47.5, 48, 50, 54, 57]
    cams = [game, close]; every = [i/2 for i in range(2*n + (0 if c.loop else 1))]; m = S.simulate(at, every, cams, look); print(S.draw(m, cams, tmp))
    cols = 6 if c.loop or c.direction is not None else 7; rows = -(-len(ticks)//cols); W, H = 288, 256; big = Image.new("RGB", (cols*W, rows*2*H)); d = ImageDraw.Draw(big); f = S.font(17)
    film = tmp / 'film'; film.mkdir(exist_ok=True)
    for k, mo in enumerate(m):
        i = ticks.index(mo['t']) if mo['t'] in ticks else None; both = Image.new('RGB', (2*W, H))
        for j, cam in enumerate(cams):
            im = Image.open(tmp / f"{cam['name']}_{k:04d}.png").convert("RGB")
            if c.hits: im = S.effects(im, cam, mo["look"][j], at, mo["t"], c.hits, c.src["hands"], c.hits[-1], .8 if j else 1.)
            both.paste(im, (j*W, 0))
            if i is None: continue
            x, y = (i % cols)*W, (i//cols*2 + j)*H; big.paste(im, (x, y)); hit = mo["t"] in c.hits
            if not j: d.text((x+8, y+6), f"{mo['t']:.3g}" + (" HIT" if hit else ""), font=f, fill=(255, 210, 90) if hit else (255, 255, 255), stroke_width=2, stroke_fill=(0, 0, 0))
        for again in range(4 if c.loop else 1): both.save(film / f"f_{k + again*len(m):04d}.png")
    S.video(film, "f_%04d.png", 60, out / f"{label}.mp4"); big.save(out / f"{label}.jpg", quality=86); print(out / f"{label}.jpg")

def look(name, ticks, out):
    """A quick look at a few ticks: game camera at twice its real size, and close up from the front. For working on poses."""
    from PIL import Image, ImageDraw
    from relay_anim import show as S
    from relay_anim.m3 import ypr, v
    c = load(name); face = -112.; W, H = 300, 300; game = dict(S.GAME, width=W/88, size=[W, H]); close = dict(name="close", down=14, turn=face + 150, width=3.4, size=[W, H])
    n = c.ticks; at = lambda t: (c.pose(t % n if c.loop else min(max(t, 0), n)), ypr(face, 0, 0) @ c.where(t), face); m = S.simulate(at, sorted(ticks), [game, close], lambda t, r, cam: r + ypr(face, 0, 0) @ v(0, .35, 0) + v(0, 0, .85))
    tmp = S.HOME / "work" / ("look_" + name.replace("@", "_")); S.draw(m, [game, close], tmp); cols = min(6, len(ticks)); rows = -(-len(ticks)//cols); big = Image.new("RGB", (cols*W, rows*2*H)); d = ImageDraw.Draw(big)
    for k, mo in enumerate(m):
        for j in (0, 1): big.paste(Image.open(tmp / f"{('game', 'close')[j]}_{k:04d}.png").convert("RGB"), (k % cols*W, (k//cols*2 + j)*H))
        d.text((k % cols*W + 8, k//cols*2*H + 6), f"{mo['t']:g}" + (" HIT" if mo["t"] in c.hits else ""), font=S.font(18), fill=(255, 220, 90), stroke_width=2, stroke_fill="black")
    big.save(out, quality=88)

def read_body():
    """The new body's skeleton, from the model named in body.toml to its rig file."""
    import json, subprocess
    from relay_anim import body
    f = body.HOME / "work/body.json"; f.parent.mkdir(parents=True, exist_ok=True)
    f.write_text(json.dumps(body.job(out=str(body.RIG_FILE), source=body.SET.get("source", body.SET["model"]))))
    r = subprocess.run([str(body.HOME / "venv/bin/python"), str(body.TOOL / "blender/dump_rig.py"), str(f)], capture_output=True, text=True)
    print("\n".join(x for x in (r.stdout + r.stderr).splitlines() if x.startswith("BODY")) or r.stderr[-2000:])
    if r.returncode: sys.exit(1)
    from relay_anim.rig import Rig
    Rig(); print("the solver accepts this body")

def main():
    a = sys.argv[1:] or ["check"]; t = time.time()
    if a[0] == "check":
        from relay_anim import checks, deliver, clip as C
        bad = 0
        for n in a[1:] or ALL:
            c = load(n); p, notes = checks.run(c); mark = C.fingerprint(c.frames()); old = deliver.stale(n, mark); p += [old] if old else []
            bad += len(p); print(f"{n:16} {'ok  ' if not p else 'FAIL'} {mark}  {notes}"); [print("   -", x) for x in p[:12]]
        print(f"animation check: {'PASSED' if not bad else 'FAILED'}"); sys.exit(bool(bad))
    if a[0] == "body": read_body()
    if a[0] == "look": look(a[1], [float(x) for x in a[3:]], a[2])
    if a[0] == "sheet": sheet(a[1], a[2] if len(a) > 2 else "/tmp/animation-rounds")
    if a[0] == "fbx":
        from relay_anim import deliver; deliver.run(a[1:] or ALL, load)
    if a[0] == "film":
        from relay_anim import film; film.run(a[1], a[2], a[3] if len(a) > 3 else "all", int(a[4]) if len(a) > 4 else 60, a[5] if len(a) > 5 else "1/1")
    if a[0] == "stills":
        from relay_anim import film; got = film.run(a[1], a[2], a[3], only=[float(x) for x in a[4:]], samples=5)
        if got: film.sheet(*got, Path(a[2])/"sheet.jpg")
    if a[0] == "reel":
        from relay_anim import reel; reel.run(a[1] if len(a) > 1 else "/tmp/animation-rounds", int(a[2]) if len(a) > 2 else 60, int(a[3]) if len(a) > 3 else None)
    print(f"{time.time()-t:.0f} s")
if __name__ == "__main__": main()

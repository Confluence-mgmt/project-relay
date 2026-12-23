"""Builds the sounds, checks them and lays them under a film.
  python3 Tools/sound/make.py fetch                          # once: the recordings of sources.toml, from their maker's own pages, fingerprints compared. 15 MB outside the repo
  python3 Tools/sound/make.py made [name ...]                # writes made/*.wav and made/sources.json
  python3 Tools/sound/make.py table                          # writes docs/sound/TABLE.md: every sound, its numbers and its sources
  python3 Tools/sound/make.py pictures out.png               # every sound as a picture: time across, pitch up
  python3 Tools/sound/make.py film in.mp4 out.mp4            # lays them under the film of T-093, and compares the hits of sound and picture"""
import hashlib, json, os, subprocess, sys, tomllib
from pathlib import Path
import numpy as np
import dsp, recipes
HERE = Path(__file__).resolve().parent; MADE = HERE/"made"; TABLE = tomllib.loads((HERE/"sounds.toml").read_text()); SOUNDS = TABLE["sounds"]; FROM = tomllib.loads((HERE/"sources.toml").read_text())
sha = lambda b: hashlib.sha256(b).hexdigest()


def fetch():
    git = dsp.HOME/"maker"; dsp.HOME.mkdir(parents=True, exist_ok=True)
    if not git.exists(): subprocess.run(["git", "clone", "-q", "--filter=blob:none", "--no-checkout", FROM["repository"], str(git)], check=True)
    for name, f in FROM["files"].items():
        data = subprocess.run(["git", "-C", str(git), "show", f"{FROM['commit']}:{f['path']}"], capture_output=True, check=True).stdout
        if sha(data) != f["sha256"]: raise SystemExit(f"{name}: not the file we checked")
        (dsp.HOME/f"{name}.wav").write_bytes(data)
    print(len(FROM["files"]), "recordings in", dsp.HOME)


def place(x, mark):
    """Moves the sound so that its blow sits exactly on the mark."""
    d = dsp.n(mark/1000)-int(round(dsp.onset(x, mark)/1000*dsp.RATE)); return np.concatenate([np.zeros(d), x]) if d > 0 else dsp.fade(x[-d:], .002, .02) if d < 0 else x


def made(names):
    book = json.loads((MADE/"sources.json").read_text()) if (MADE/"sources.json").exists() else {}; MADE.mkdir(exist_ok=True)
    for s in names or SOUNDS:
        t = SOUNDS[s]
        for k in range(t["takes"]):
            dsp.USED.clear(); x = dsp.finish(getattr(recipes, s)(k), t["level"], t["mark"])
            if t["mark"]: x = place(x, t["mark"])
            elif dsp.onset(x, 0) > 3: x = place(x, 2)
            p = MADE/f"{s}_{k+1}.wav"; dsp.save(x, p); book[p.name] = dict(sha256=sha(p.read_bytes()), recordings=sorted(dsp.USED)); print(line(s, k), flush=True)
    for name in [q for q in book if not (MADE/q).exists()]: del book[name]
    (MADE/"sources.json").write_text(json.dumps(dict(sorted(book.items())), indent=1)+"\n")


def line(s, k):
    x = dsp.wav(MADE/f"{s}_{k+1}.wav"); b = dsp.bands(x); return f"{s}_{k+1:<2} {len(x)/48:5.0f} ms  loud {dsp.loud(x):6.1f} peak {dsp.peak(x):5.1f} blow at {dsp.onset(x, SOUNDS[s]['mark']):6.1f} ms  " + "  ".join(f"{n} {v:.0%}" for n, v in b.items()) + f"  middle {dsp.middle(x):.0f} Hz"


def table():
    book = json.loads((MADE/"sources.json").read_text()); out = ["# Every sound, measured", "", "Written by `python3 Tools/sound/make.py table`. Do not edit. Loudness: loudest 200 ms, LUFS. Heard: that, plus what the game turns it down by. Weight: share of", "energy from 60 to 250 Hz. Bite: 1000 to 5000 Hz. Blow: ms from its mark, worst take. A recording is one of Versilian Studios' (CC0, `Tools/sound/sources.toml`), the rest is made by code.", "", "| Sound | Takes | Length, ms | Loudness | Heard | Weight | Bite | Blow | Recordings in it |", "|---|---:|---:|---:|---:|---:|---:|---:|---|"]
    for s, t in SOUNDS.items():
        X = [dsp.wav(MADE/f"{s}_{k+1}.wav") for k in range(t["takes"])]; B = [dsp.bands(x) for x in X]; mean = lambda key: f"{np.mean([b[key] for b in B]):.0%}"; rec = sorted({r for k in range(t["takes"]) for r in book[f"{s}_{k+1}.wav"]["recordings"]}); L = [dsp.loud(x) for x in X]
        out.append(f"| `{s}` | {t['takes']} | {max(map(len, X))/48:.0f} | {min(L):.1f} to {max(L):.1f} | {t['level']+t['volume']:.1f} | {mean('60 to 250')} | {mean('1000 to 5000')} | {max(abs(dsp.onset(x, t['mark'])-t['mark']) for x in X):.1f} | {', '.join(rec) or 'none, all code'} |")
    (HERE.parents[1]/"docs/sound").mkdir(parents=True, exist_ok=True); (HERE.parents[1]/"docs/sound/TABLE.md").write_text("\n".join(out)+"\n")


def pictures(out):
    from PIL import Image, ImageDraw
    W, H, C = 300, 170, 8; tiles = []; r = np.linspace(0, 1, 256); ink = np.stack([255*np.clip(r*2.6-.2, 0, 1), 255*np.clip(r*2.6-1.1, 0, 1), 255*np.clip(np.where(r < .4, r*1.6, 2.8*r-1.6), 0, 1)], 1).astype("u1")
    for s, t in SOUNDS.items():
        for k in range(t["takes"]):
            x = np.pad(dsp.wav(MADE/f"{s}_{k+1}.wav"), (512, 1024)); w = np.hanning(1024); hop = max(16, len(x)//W); S = np.array([np.abs(np.fft.rfft(x[i:i+1024]*w)) for i in range(0, len(x)-1024, hop)]).T; f = np.geomspace(40, 16000, H-18)[::-1]; q = np.clip((20*np.log10(S[(f/dsp.RATE*1024).astype(int)]+1e-9)-32)/-60, -1, 1); q = np.clip(1+(20*np.log10(S[(f/dsp.RATE*1024).astype(int)]/S.max()+1e-9))/60, 0, 1)
            im = Image.new("RGB", (W, H), "black"); im.paste(Image.fromarray(ink[(q*255).astype(int)]).resize((W-4, H-18)), (0, 18)); d = ImageDraw.Draw(im); d.text((3, 3), f"{s}_{k+1}  {(len(x)-1536)/48:.0f} ms", fill="white")
            for hz in (100, 1000, 5000): y = 18+int(np.argmin(np.abs(f-hz))); d.line((0, y, 8, y), fill="cyan")
            tiles.append(im)
    big = Image.new("RGB", (W*C, H*-(-len(tiles)//C))); [big.paste(im, (i % C*W, i//C*H)) for i, im in enumerate(tiles)]; big.save(out)


if __name__ == "__main__":
    what, rest = (sys.argv[1:2] or ["help"])[0], sys.argv[2:]
    if what == "fetch": fetch()
    elif what == "made": made(rest)
    elif what == "table": table()
    elif what == "pictures": pictures(rest[0])
    elif what == "film": import film; film.run(*rest)
    else: print(__doc__)

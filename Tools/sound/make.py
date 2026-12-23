#!/usr/bin/env python3
"""Makes every sound file from the recipes.
  python3 Tools/sound/fetch.py                  once: the recordings, outside the repo
  python3 Tools/sound/make.py [name ...]        writes Tools/sound/ogg/*.ogg, unity.csv and made.json (loudness, peak, length, checksum of each file)"""
import csv, hashlib, json, subprocess, sys, tomllib
from pathlib import Path
import dsp, recipes
HERE = Path(__file__).resolve().parent; TABLE = tomllib.loads((HERE/"sounds.toml").read_text()); EVENTS = {k: v for k, v in TABLE.items() if k != "mix"}
def names(event): c = EVENTS[event]["files"]; return [f"{event}_{'abcd'[i]}" if c > 1 else event for i in range(c)]
def make(event, i): e = EVENTS[event]; return dsp.finish(getattr(recipes, e.get("recipe", event))(*e.get("call", []), i))
def write(x, path):
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "f32le", "-ar", str(dsp.RATE), "-ac", "1", "-i", "-", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", "-c:a", "libvorbis", "-q:a", "6", str(path)], input=x.astype("f4").tobytes(), check=True)
def main(only):
    out = HERE/"ogg"; out.mkdir(exist_ok=True); note = json.loads((HERE/"made.json").read_text()) if (HERE/"made.json").exists() else {}
    for ev in EVENTS:
        for i, name in enumerate(names(ev)):
            if only and ev not in only: continue
            f = out/f"{name}.ogg"; write(make(ev, i), f); back = dsp.read(f); dsp.read.cache_clear(); note[name] = dict(loudness=round(dsp.loud(back), 1), peak=round(dsp.peak(back), 1), ms=round(len(back)/dsp.RATE*1000), sha256=hashlib.sha256(f.read_bytes()).hexdigest()[:16]); print(f"{name:16} {note[name]['loudness']:6} LUFS  peak {note[name]['peak']:5}  {note[name]['ms']} ms", flush=True)
    good = {n for e in EVENTS for n in names(e)}; note = {k: note[k] for k in sorted(note) if k in good}; [f.unlink() for f in out.glob("*.ogg") if f.stem not in good]; (HERE/"made.json").write_text(json.dumps(note, indent=1)+"\n")
    with open(HERE/"unity.csv", "w", newline="") as f:
        w = csv.writer(f, lineterminator="\n"); w.writerow("event files volume_db volume pitch_low pitch_high priority voices start at_tick duck_db duck_ms".split())
        for ev, e in EVENTS.items(): p = 2**(e["pitch"]/12); at = e.get("at", "hit"); w.writerow([ev, " ".join(n+".ogg" for n in names(ev)), e["volume"], round(dsp.db(e["volume"]), 3), round(1/p, 3), round(p, 3), e["priority"], e["voices"], e["start"], " ".join(map(str, at)) if isinstance(at, list) else at, e.get("duck", 0), e.get("hold", 0)])
if __name__ == "__main__": main(sys.argv[1:])

#!/usr/bin/env python3
"""Fetches the recordings named in sources.toml into a folder outside the repo: ~/.cache/relay-sound, or $RELAY_SOUND_HOME. About 200 MB, no account.
The Internet Archive's robots.txt allows this. Each file must have the checksum we wrote down, or it is not kept."""
import hashlib, os, tomllib, urllib.parse, urllib.request
from pathlib import Path
HOME = Path(os.environ.get("RELAY_SOUND_HOME", Path.home() / ".cache/relay-sound")); SOURCES = tomllib.loads((Path(__file__).resolve().parent / "sources.toml").read_text())
def main():
    HOME.mkdir(parents=True, exist_ok=True)
    for name, s in SOURCES.items():
        if not isinstance(s, dict): continue
        f = HOME / f"{name}.wav"
        if f.exists() and hashlib.sha1(f.read_bytes()).hexdigest() == s["sha1"]: continue
        with urllib.request.urlopen(f"https://archive.org/download/{s['item']}/{urllib.parse.quote(s['file'])}", timeout=120) as r: data = r.read()
        if hashlib.sha1(data).hexdigest() != s["sha1"]: raise SystemExit(f"{name}: not the file we checked. Nothing was kept")
        f.write_bytes(data); print(name, len(data)//1024, "KB", flush=True)
    print("sound: ready in", HOME)
if __name__ == "__main__": main()

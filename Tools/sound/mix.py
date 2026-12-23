#!/usr/bin/env python3
"""Plays the table over the films of Tools/animation, on the simulation's ticks. The reference for what Unity must do: volume, pitch, ducking, order.
  python3 Tools/sound/mix.py OUT FILM_FOLDER       the films one, two-140, lunge and three as mp4 in FILM_FOLDER give OUT/jinwoo-with-sound.mp4
  python3 Tools/sound/mix.py OUT                   only the sound: a board of every event by name, and a test with closed eyes
"""
import json, subprocess, sys
from pathlib import Path
import numpy as np
import dsp
from make import EVENTS, HERE, TABLE, names
MIX = TABLE["mix"]; TICK = 1/30


class Desk:
    """All sounds of a scene, then one pass of ducking by priority."""
    def __init__(self, seconds, seed=1): self.long, self.rng, self.cues, self.last = seconds, np.random.default_rng(seed), [], {}
    def play(self, event, t, side=0., stop=None):
        """t in seconds. side: -1 left to 1 right. stop: fades out within 40 ms from there."""
        files = names(event); pool = [f for f in files if f != self.last.get(event)] or files; f = pool[self.rng.integers(len(pool))]; self.last[event] = f; self.cues.append((t, event, f, side, stop))
    def move(self, name, t0, **k):
        at = EVENTS[name]["at"]; [self.play(name, t0+a*TICK, **k) for a in (at if isinstance(at, list) else [at])]
    def render(self, bed=True):
        N = dsp.n(self.long); buses = {p: np.zeros((N, 2)) for p in range(1, 6)}; duck = np.zeros((6, N))
        for t, ev, f, side, stop in sorted(self.cues):
            e = EVENTS[ev]; x = dsp.read(HERE/"ogg"/f"{f}.ogg"); x = dsp.pitch(x, self.rng.uniform(-1, 1)*e["pitch"]) if e["pitch"] else x
            if stop is not None: k = max(0, dsp.n(stop-t)); w = dsp.n(.04); x = x[:k+w].copy(); x[k:] *= np.linspace(1, 0, len(x[k:]))
            a = dsp.n(t); x = x[:max(0, N-a)]; ang = (side*.6+1)*np.pi/4; buses[e["priority"]][a:a+len(x)] += np.outer(x*dsp.db(e["volume"]), (np.cos(ang)*1.414, np.sin(ang)*1.414))
            if "duck" in e:
                h, r = dsp.n(e["hold"]/1000), dsp.n(MIX["release"]/1000); c = np.concatenate([np.linspace(0, 1, dsp.n(.004)), np.ones(h), np.linspace(1, 0, r)])*e["duck"]; c = c[:max(0, N-a)]
                for p in range(e["priority"]+1, 6): duck[p, a:a+len(c)] = np.minimum(duck[p, a:a+len(c)], c)
                duck[0, a:a+len(c)] = np.minimum(duck[0, a:a+len(c)], np.minimum(c, 0)*0+MIX["ambience"]*(c/e["duck"]))
        out = sum(b*dsp.db(duck[p])[:, None] for p, b in buses.items())
        if bed:          # a little wind, so that the sounds stand somewhere. Not one of the files
            w = np.stack([dsp.band(np.random.default_rng(s).normal(size=N), 120, 600, 1) for s in (5, 6)], 1); out += w/np.sqrt((w**2).mean())*dsp.db(-52)*dsp.db(duck[0])[:, None]*(1+.4*np.sin(np.arange(N)/dsp.RATE*1.1))[:, None]
        return out
def true_peak(x): return max(dsp.peak(x[:, i]) for i in (0, 1))
def wav(x, path): subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "f32le", "-ar", str(dsp.RATE), "-ac", "2", "-i", "-", "-c:a", "pcm_s16le", str(path)], input=x.astype("f4").tobytes(), check=True)
def whole(path): r = subprocess.run(["ffmpeg", "-hide_banner", "-i", str(path), "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr; return " ".join(x.strip() for x in r.split("Summary:")[-1].splitlines() if x.strip().startswith(("I:", "LRA:", "Peak:")))


def score(desk, take, t0, until=None):
    """Turns one take of Tools/animation/relay_anim/film.py into sounds. Hits come from the take itself, which has them from the simulation."""
    end = until or take.ticks; at = lambda t: t0+t*TICK; side = lambda t: float(np.clip(take.path(t)[0]/5.7, -1, 1)); steps = {"jinwoo_run": 9.5}
    for i, (t, clip, fx) in enumerate(take.moves):
        stop = min(take.moves[i+1][0] if i+1 < len(take.moves) else end, end); name = clip.name; s = dict(side=side(t))
        if t >= end: continue
        if name in steps: [desk.play("step", at(q), side=side(q)) for q in np.arange(np.ceil(t/9.5)*9.5, stop, 9.5)]
        if fx == "basic":
            desk.move("basic_swing", at(t), **s); m = take.metres.get(t, (0, None))[1]
            if m and m > 2.3: desk.move("basic_far", at(t), **s)
        if fx == "q": desk.move("q_swing", at(t), **s); desk.move("q_load", at(t), **s)
        if fx == "w": desk.move("w_raise", at(t), **s)
        if fx == "w_block": desk.play("perfect_block", at(t), **s); desk.move("w_power", at(t), **s)
        if fx == "e": desk.move("e_dash", at(t), **s); desk.move("e_stop", at(t), side=side(t+7))
        if fx == "r":
            for x in ("r_leap", "r_spin", "r_launch", "r_land"): desk.move(x, at(t), **s)
            desk.play("r_fly", at(t+EVENTS["r_fly"]["at"]), side=side(t+27), stop=at(min([h for h, _, f, _ in take.hits if f == "r"], default=t+52)))
        if name == "jinwoo_stun": desk.play("stunned", at(t), **s)
        if name == "jinwoo_death": [desk.move(x, at(t), **s) for x in ("death", "death_knees", "death_fall")]
        if name == "jinwoo_victory": desk.move("clash", at(t), **s); desk.play("w_power", at(t+34.5), **s)
    for h, _, fx, big in take.hits:
        if h >= end: continue
        start = max(t for t, c, f in take.moves if f == fx and t <= h); q = [x for x, _, f, _ in take.hits if f == fx and start <= x <= h]; s = dict(side=side(h)+.12)
        desk.play({"basic": "basic_hit", "r": "r_hit"}.get(fx) or ("q_cross" if big else f"q_hit_{len(q)}"), at(h), **s)


BOARD = [("Basic attack, three times", [("basic_swing", -.13), ("basic_hit", 0)], 3), ("Hundred Fists", None, 1), ("Guard, nothing came", [("w_raise", 0), ("w_miss", .2)], 2), ("Perfect block", [("w_raise", -.1), ("perfect_block", 0), ("w_power", .2)], 2), ("He is hit", [("hurt", 0)], 3), ("Phantom Step", [("e_dash", 0), ("e_stop", .233)], 2),
         ("Dragon Kick kills", None, 1), ("Stunned", [("stunned", 0)], 1), ("Death", [("death", 0), ("death_knees", .467), ("death_fall", 1.1)], 1), ("Minion hit", [("basic_swing", -.13), ("minion_hit", 0)], 3), ("Last hit, gold", [("basic_swing", -.13), ("minion_hit", 0), ("gold", .12)], 3), ("Gate hit", [("basic_swing", -.13), ("gate_hit", 0)], 3)]
def board(desk, t):
    """Every event by name, for the ear. Gives back what to write on the screen and when."""
    text = []
    for title, cues, times in BOARD:
        a = t; t += .35
        if title == "Hundred Fists": desk.move("q_swing", t); desk.move("q_load", t); [desk.play(f"q_hit_{i+1}", t+x*TICK) for i, x in enumerate((5, 14, 23, 32))]; desk.play("q_cross", t+48*TICK); t += 2.7
        elif title == "Dragon Kick kills":
            for x in ("r_leap", "r_spin", "r_launch", "r_land"): desk.move(x, t)
            desk.play("r_fly", t+28*TICK, stop=t+37*TICK); desk.play("r_hit", t+37*TICK); desk.play("r_execute", t+37.5*TICK); t += 3.4
        else:
            for _ in range(times): [desk.play(e, t+dt) for e, dt in cues]; t += .62+max(dt for _, dt in cues)+(1.2 if times < 3 else 0)
        text.append((title, a, t))
    return text, t
def closed_eyes(out):
    """Twelve moments in the noise of a fight, in a random order. Can you tell which ones are the perfect blocks? The answer is in a second file."""
    r = np.random.default_rng(20); order = list(r.permutation(["perfect_block"]*4+["w_miss"]*4+["hurt"]*4)); d = Desk(2.2*len(order)+1.5, 9)
    for i in range(int(d.long/.34)): d.play(("basic_hit", "minion_hit", "gate_hit", "q_hit_2", "minion_hit")[r.integers(5)], i*.34+r.uniform(0, .15), side=r.uniform(-1, 1)) if r.random() < .8 else None
    for i, e in enumerate(order): t = 1.+i*2.2; d.play("w_raise", t-.12); d.play(e, t)
    x = d.render(); wav(x, out/"closed-eyes.wav"); (out/"closed-eyes-answers.txt").write_text("\n".join(f"{i+1:2}. at {1+i*2.2:4.1f} s  {e}" for i, e in enumerate(order))+"\n")


def main(out, films=None):
    out = Path(out); out.mkdir(parents=True, exist_ok=True); closed_eyes(out); d = Desk(60, 4); text, end = board(d, 0.); d.long = end+.8; wav(d.render(), out/"board.wav"); (out/"board.json").write_text(json.dumps(text)); print("board", whole(out/"board.wav"))
    if not films: return
    sys.path.insert(0, str(HERE.parent/"animation")); from relay_anim import film; parts, t = [], 0.; d = Desk(120, 3)
    for f in ("one", "two-140", "lunge", "three"):
        k = film.takes(f); secs = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "stream=duration", "-of", "csv=p=0", f"{films}/{f}.mp4"], capture_output=True, text=True).stdout); assert abs(secs-k.ticks*TICK) < .06, (f, secs, k.ticks); score(d, k, t); parts.append(f"{films}/{f}.mp4"); t += secs
    start = t; text, end = board(d, t); d.long = end+.8; x = d.render(); p = true_peak(x); wav(x, out/"mix.wav"); print(f"film {whole(out/'mix.wav')}  peak {p:.1f}"); (out/"cues.txt").write_text("\n".join(f"{t:7.3f}  {f:16} {e}" for t, e, f, *_ in sorted(d.cues))+"\n")
    from PIL import Image, ImageDraw, ImageFont
    font = lambda s: ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", s); cards = []; subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", f"{films}/one.mp4", "-frames:v", "1", str(out/"back.png")], check=True); back = Image.open(out/"back.png").convert("RGB").point(lambda v: v*.35)
    for i, (title, a, b) in enumerate(text): im = back.copy(); g = ImageDraw.Draw(im); g.text((640, 340), title, font=font(54), fill="white", anchor="mm"); g.text((640, 420), "only the sound", font=font(20), fill=(190, 190, 190), anchor="mm"); im.save(out/f"card{i}.png"); cards += ["-loop", "1", "-framerate", "60", "-t", f"{(b if i < len(text)-1 else end+.8)-a:.4f}", "-i", str(out/f"card{i}.png")]
    ins = [y for p in parts for y in ("-i", p)]+cards; n = len(parts)+len(text); subprocess.run(["ffmpeg", "-y", "-v", "error", *ins, "-i", str(out/"mix.wav"), "-filter_complex", "".join(f"[{i}:v]fps=60,format=yuv420p,setsar=1[v{i}];" for i in range(n))+"".join(f"[v{i}]" for i in range(n))+f"concat=n={n}:v=1[o]", "-map", "[o]", "-map", f"{n}:a", "-c:v", "libx264", "-crf", "19", "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", str(out/"jinwoo-with-sound.mp4")], check=True); print(out/"jinwoo-with-sound.mp4")
if __name__ == "__main__": main(*sys.argv[1:])

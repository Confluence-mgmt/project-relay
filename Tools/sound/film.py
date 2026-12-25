"""Lays the sounds under the film of T-093 the way the game would play them, then compares sound and picture: every blow must be heard on the frame that shows it."""
import subprocess, tomllib
from pathlib import Path
import numpy as np
import dsp, mix
from dsp import RATE, db, n
HERE = Path(__file__).resolve().parent; GAME = HERE.parents[1]/"Game/Assets/Relay/Resources/Sound"; TABLE = tomllib.loads((HERE/"sounds.toml").read_text()); SOUNDS, MOVES = TABLE["sounds"], TABLE["moves"]; FPS = 60


class Desk:
    """What the game's mixer does: never the same take twice, a little pitch by chance, volume, distance, and the big blows push the rest down."""
    def __init__(self, seconds): self.quiet = np.zeros(n(seconds)); self.big = np.zeros(n(seconds)); self.r = np.random.default_rng(89); self.last = {}; self.starts = []; self.heard = []
    def play(self, name, t, take=None, metres=0., mine=True, check=True):
        s = SOUNDS[name]; k = take if take is not None else int(self.r.choice([q for q in range(s["takes"]) if q != self.last.get(name) or s["takes"] == 1])); self.last[name] = k
        tune = self.r.uniform(-1, 1)*s["pitch"]; x = dsp.pitch(dsp.wav(GAME/f"{name}_{k+1}.wav"), tune)*db(s["volume"]+mix.volume(metres, mine)); hz = mix.dull(metres); x = dsp.band(x, None, hz) if hz < 17000 else x
        a = n(t-s["mark"]/1000/2**(tune/12)); x = x[max(0, -a):]; a = max(0, a); big = s.get("ducks", False); bus = self.big if big else self.quiet; bus[a:a+len(x)] += x[:len(bus)-a]
        if big and mine: self.starts.append(t)
        if check: self.heard.append((name, t))
    def move(self, name, t, hits=True, slow=1., metres=0., mine=True, check=True, skip=()):
        for r in MOVES[name]:
            if "at" not in r or (r.get("hit") and not hits) or r["sound"] in skip: continue
            self.play(r["sound"], t+r["at"]/30*slow, r["hit"]-1 if SOUNDS[r["sound"]].get("in_order") else None, metres, mine, check and bool(r.get("hit") or r["sound"] in ("r_kick",)))
    def out(self):
        d = TABLE["mix"]["duck"]; g = np.zeros(len(self.quiet)); t = np.arange(len(g))/RATE
        for s in self.starts: g = np.minimum(g, d["by"]*np.interp(t-s, [-1e-3, d["down"], d["hold"], d["hold"]+d["back"]], [0, 1, 1, 0]))
        return dsp.limit(self.quiet*db(g)+self.big, db(-1.7))


def fight(desk):
    """The takes of Tools/animation/relay_anim/film.py, in the order and at the frames where they stand in the film."""
    T = lambda frame, tick: frame/FPS+tick/30
    desk.move("w", T(0, 30))                                                                # guard: up on 30, blows on 42, 49, 55 and 82
    for i, q in enumerate((42, 49, 55, 82)): desk.play("guard_hit" if i else "perfect", T(0, q))
    lands = np.ceil((42+(6.5-.9-.3)/18*30-1.2)*2)/2; desk.move("r", T(320, 30)); desk.play("r_hit", T(320, lands))                          # Dragon Kick, the dragon arrives: the first frame that shows it
    slow = lambda tick: (496+(tick*2-54)*4)/FPS; desk.move("r", slow(30), slow=4.); desk.play("r_hit", slow(lands))          # and again four times slower: the sounds keep their speed
    for q in (76, 106): desk.move("basic", T(784, q))
    desk.move("q", T(784, 134))
    for i in range(5): desk.move("basic", T(1236, 40*i+8))
    for q in (16, 48): desk.move("e", T(1636, q))
    desk.play("stun", T(1952, 24), check=False); desk.play("death", T(1952, 78+14), check=False)


BOARD = [("A miss", [("swing", 0)]), ("The same punch lands", [("swing", -.027), ("basic_hit", 0)]), ("His first blow is blocked", [("perfect", 0)]), ("The next ones too", [("guard_hit", 0), ("guard_hit", .3), ("guard_hit", .6)]),
         ("Punches on minions, the last one pays", [("minion_hit", 0), ("minion_hit", .5), ("minion_hit", 1.), ("gold", 1.08)]), ("Punches on a gate", [("gate_hit", 0), ("gate_hit", .5), ("gate_hit", 1.)]), ("The dragon finishes someone off", [("r_hit", 0), ("r_kill", 0)]),
         ("Q, mine", "q"), ("Q, someone else beside me", ("q", 4, False)), ("Q, someone else at the edge of the screen", ("q", 17, False))]
def board(desk, t0):
    """What the film does not show, over a still picture with a line of text."""
    lines = []; t = t0
    for text, what in BOARD:
        if isinstance(what, list): [desk.play(s, t+.5+d, check=False) for s, d in what]; long = .5+max(d for _, d in what)+1.1
        else: name, metres, mine = (what, 0, True) if isinstance(what, str) else what; desk.move(name, t+.4, metres=metres, mine=mine, check=False); long = 3.1
        lines.append((text, t, t+long)); t += long
    return lines, t


def compare(film, sound, heard):
    """For each blow: the first frame that shows its flash (most of the dots that are white one frame after the tick and were dark before), and the moment at which the sound is up."""
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", film, "-vf", "crop=1280:640:0:0,scale=640:320,format=gray", "-f", "rawvideo", "-"], capture_output=True, check=True).stdout; A = np.frombuffer(raw, "u1").reshape(-1, 320, 640); rows = []
    x = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", sound, "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True).stdout, "f4").astype(float)
    for name, t in heard:
        f = int(round(t*FPS)); flash = (A[f+1] > 215) & (A[f-4:f-1].max(0) < 170); jump = [int((A[q][flash] > 215).sum()) for q in range(f-3, f+4)]; seen = f-3+int(np.argmax(np.array(jump) > flash.sum()*.5)); rows.append((name, t*1000, seen/FPS*1000, dsp.onset(x, t*1000, 30), max(jump)))
    return rows


def run(film, out):
    probe = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", film], capture_output=True, text=True, check=True).stdout)
    desk = Desk(probe+60); fight(desk); lines, end = board(desk, probe); x = desk.out()[:n(end)]; out = Path(out); dsp.save(x, out.with_suffix(".wav"))
    font = subprocess.run(["fc-match", "-f", "%{file}", "DejaVu Sans:bold"], capture_output=True, text=True, check=True).stdout
    text = ",".join(f"drawtext=fontfile={font}:fontsize=34:fontcolor=white:borderw=3:bordercolor=black@0.7:x=(w-tw)/2:y=h/2-20:text='{s}':enable='between(t,{a:.3f},{b-.05:.3f})'" for s, a, b in lines)
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", film, "-i", str(out.with_suffix(".wav")), "-filter_complex", f"[0:v]tpad=stop_mode=clone:stop_duration={end-probe:.3f},drawbox=enable='gte(t,{probe:.3f})':color=black@0.8:t=fill,{text},format=yuv420p[v]", "-map", "[v]", "-map", "1:a", "-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-t", f"{end:.3f}", str(out)], check=True)
    print("blow          on tick, ms   seen, ms  heard, ms   heard after seen, ms")
    for name, t, seen, ear, size in compare(film, str(out), desk.heard): print(f"{name:12} {t:12.1f} {seen:10.1f} {ear:10.1f} {ear-seen:+10.1f}   ({size} white dots)")
    print(f"film: loudest 200 ms {dsp.loud(x):.1f} LUFS, true peak {dsp.peak(x):.1f} dB, {end:.1f} s")

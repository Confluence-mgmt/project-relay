"""The small set of tools every sound here is built with. Mono, 48,000 samples a second, plain numpy and scipy, the same result every time."""
import os, subprocess
from functools import lru_cache
from pathlib import Path
import numpy as np
from scipy.signal import butter, fftconvolve, lfilter, resample_poly, sosfilt

RATE = 48000; HOME = Path(os.environ.get("RELAY_SOUND_HOME", Path.home() / ".cache/relay-sound"))
LEVEL, PEAK = -18., -1.5          # every finished file: its loudest 200 ms at this loudness (LUFS, K-weighted), its true peak never above this (dB)


def n(seconds): return int(round(seconds*RATE))
def db(x): return 10**(x/20)
@lru_cache(None)
def read(path):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True); return np.frombuffer(r.stdout, "f4").astype(float)
def band(x, low=None, high=None, order=2):
    if low: x = sosfilt(butter(order, low, "high", fs=RATE, output="sos"), x)
    if high: x = sosfilt(butter(order, high, "low", fs=RATE, output="sos"), x)
    return x
def fade(x, start=.002, end=.03):
    x = x.copy(); a, b = min(n(start), len(x)), min(n(end), len(x)); x[:a] *= np.linspace(0, 1, a); x[len(x)-b:] *= np.cos(np.linspace(0, np.pi/2, b))**2; return x
def pitch(x, semitones):
    """Like a tape: lower is also slower. That is what makes a small thing sound big."""
    if not semitones: return x
    f = 2**(semitones/12); t = np.arange(0, len(x)-1, f); return np.interp(t, np.arange(len(x)), x)
def cut(name, at, long, tune=0., low=None, high=None, end=None, back=False):
    """One hit out of a recording. at = its loudest moment in seconds. Starts 6 ms before that, comes back with its peak at 1."""
    x = read(HOME/f"{name}.wav"); a = max(0, n(at-.006)); x = pitch(x[a:a+n(long*2**(tune/12))], tune); x = band(x, low, high); x = fade(x, .002, end or min(.12, long*.4)); x = x/np.abs(x).max(); return x[::-1] if back else x
def rng(seed): return np.random.default_rng(seed)
def noise(long, seed, low=None, high=None): x = band(rng(seed).normal(size=n(long)), low, high); return x/np.abs(x).max()
def crack(seed, long=.014, low=1800, high=9500): """The first milliseconds: what makes a hit sharp."""; x = noise(long, seed, low, high)*np.exp(-np.arange(n(long))/n(long*.28)); return fade(x, .0003, .004)
def drop(start, stop, long, curve=5.):
    """Weight: a low tone that falls fast. You feel it more than you hear it."""
    t = np.arange(n(long))/RATE; f = stop+(start-stop)*np.exp(-t/long*curve*2); return fade(np.sin(2*np.pi*np.cumsum(f)/RATE)*np.exp(-t/long*curve*.7), .001, .02)
def ring(parts, long, seed=0):
    """Struck metal or glass: parts = (frequency, strength, seconds until it has faded to a third)."""
    t = np.arange(n(long))/RATE; p = rng(seed).uniform(0, 6.28, len(parts)); return fade(sum(a*np.sin(2*np.pi*f*t+q)*np.exp(-t/d) for (f, a, d), q in zip(parts, p)), .0008, .05)
def air(long, seed, start, top, stop, peak=.6, wide=.9, sharp=2.):
    """Something fast going past: noise in a band that rises to its peak and falls again. Made in short overlapping pieces."""
    N = n(long); hop, W = 256, 1024; x = rng(seed).normal(size=N+W); out = np.zeros(N+W); w = np.hanning(W); f = np.fft.rfftfreq(W, 1/RATE)+1
    for i in range(0, N, hop):
        q = i/N; c = start*(top/start)**(q/peak) if q < peak else top*(stop/top)**((q-peak)/(1-peak)); g = (q/peak)**sharp if q < peak else ((1-q)/(1-peak))**(sharp*.8); out[i:i+W] += np.fft.irfft(np.fft.rfft(x[i:i+W]*w)*np.exp(-(np.log2(f/c)/wide)**2*2))*g
    out = out[W//2:N+W//2]; return fade(out/np.abs(out).max(), .003, .02)
def drive(x, k): """Warmth. Measured from the sound's own peak, so a stack of layers is not crushed flat."""; m = np.abs(x).max(); return np.tanh(x/m*k)/np.tanh(k)*m
def shape(x, points): """Volume over time: (seconds, 0 to 1)."""; p = np.array(points, float); return x*np.interp(np.arange(len(x))/RATE, p[:, 0], p[:, 1])
def room(x, wet, long=.35, seed=99, high=5200):
    """A short stone yard round it. The same one for everything, so all sounds stand in one place."""
    t = np.arange(n(long))/RATE; ir = band(rng(seed).normal(size=len(t)), 250, high)*np.exp(-t/long*6.); ir[:n(.008)] = 0; ir /= np.sqrt((ir**2).sum()); y = fftconvolve(x, ir); y[:len(x)] = y[:len(x)]*wet+x; y[len(x):] *= wet; return y
def snap(x, dbs, long=.030):
    """Lifts the first milliseconds, so the blow bites before it booms."""
    g = np.zeros(len(x)); k = n(long); g[:k] = np.linspace(1, 0, k)[:len(x)]**1.5; return x*db(dbs*g)
def layers(*rows):
    """rows: (sound, volume in dB, start in ms)."""
    out = np.zeros(max(len(x)+n(ms/1000) for x, _, ms in rows))
    for x, g, ms in rows: a = n(ms/1000); out[a:a+len(x)] += x*db(g)
    return out

# ---- loudness, as ITU-R BS.1770 measures it (the K curve), but over 200 ms, because a punch is over before the usual 400 ms are
K1 = ([1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, .73248077421585]); K2 = ([1., -2., 1.], [1, -1.99004745483398, .99007225036621])
def loud(x, window=.2):
    y = lfilter(*K2, lfilter(*K1, np.concatenate([x, np.zeros(n(window))])))**2; c = np.cumsum(np.concatenate([[0], y])); w = n(window); return -.691+10*np.log10(max(1e-12, (c[w:]-c[:-w]).max()/w))
def peak(x): return 20*np.log10(max(1e-9, np.abs(resample_poly(x, 4, 1)).max()))
def limit(x, top):
    """Turns down only the moments that are too high, 1.5 ms ahead of them, and lets go over 40 ms."""
    from scipy.ndimage import maximum_filter1d, uniform_filter1d
    need = maximum_filter1d(np.abs(x), n(.003)); g = np.minimum(1, top/np.maximum(need, 1e-9)); out = np.empty_like(g); r = np.exp(-1/n(.040)); v = 1.
    for i, q in enumerate(g): v = q if q < v else 1-(1-v)*r if 1-(1-v)*r < q else q; out[i] = v
    return x*uniform_filter1d(out, n(.0015))
def finish(x):
    """Clean, trimmed, and as loud as every other file."""
    x = band(x, 32); e = np.abs(x) > np.abs(x).max()*db(-52); x = x[max(0, np.argmax(e)-n(.001)):len(x)-np.argmax(e[::-1])]; x = fade(x, .0005, .025)
    for _ in range(6): x = x*db(LEVEL-loud(x)); x = limit(x, db(PEAK-.25)) if peak(x) > PEAK-.1 else x
    while peak(x) > PEAK: x = x*db(PEAK-.05-peak(x))
    return x

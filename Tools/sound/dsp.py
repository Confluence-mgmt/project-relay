"""The small set of tools every sound here is built with. Mono, 48,000 samples a second, plain numpy and scipy, the same result every time."""
import os, wave
from functools import lru_cache
from pathlib import Path
import numpy as np
from scipy.signal import butter, fftconvolve, lfilter, resample_poly, sosfilt

RATE = 48000; HOME = Path(os.environ.get("RELAY_SOUND_HOME", Path.home() / ".cache/relay-sound"))
PEAK = -1.5          # no file's true peak is ever above this, in dB


def n(seconds): return int(round(seconds*RATE))
def db(x): return 10**(x/20)
def wav(path):
    """Any PCM file as one channel at our rate."""
    with wave.open(str(path)) as f: c, w, r, raw = f.getnchannels(), f.getsampwidth(), f.getframerate(), f.readframes(f.getnframes())
    if w == 2: x = np.frombuffer(raw, "<i2")/32768
    else: b = np.frombuffer(raw, "u1").reshape(-1, 3).astype("i4"); x = ((b[:, 0] << 8 | b[:, 1] << 16 | b[:, 2] << 24) >> 8)/8388608
    x = x.reshape(-1, c).mean(1); return x if r == RATE else resample_poly(x, RATE//np.gcd(RATE, r), r//np.gcd(RATE, r))
def save(x, path):
    with wave.open(str(path), "wb") as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE); f.writeframes(np.round(np.clip(x, -1, 1)*32767).astype("<i2").tobytes())
USED = set()          # which recordings went into the sound that is being made. make.py writes them down beside the file
@lru_cache(None)
def _read(name): return wav(HOME/f"{name}.wav")
def read(name): USED.add(name); return _read(name)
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
def finish(x, level, mark=None):
    """Clean, trimmed, and exactly as loud as the table says. mark: where the blow is, in ms, if it is not the start. Then nothing is cut off in front."""
    x = band(x, 38, None, 3); e = np.abs(x) > np.abs(x).max()*db(-46); a = 0 if mark else max(0, np.argmax(e)-n(.0008)); x = fade(x[a:len(x)-np.argmax(e[::-1])], .0004, .025)
    for _ in range(12):
        x = x*db(level-loud(x)); p = peak(x)
        if p <= PEAK: break
        x = limit(x, db(PEAK-.4))
    return x*db(min(0, PEAK-peak(x)))

# ---- what the tests and the pictures measure
def level_curve(x, ms=1.): w = n(ms/1000); return np.sqrt(np.convolve(x**2, np.ones(w)/w)[:len(x)])
def onset(x, near, reach=45):
    """The moment of the blow in ms: where the sound, close to `near`, first comes within 10 dB of its loudest there. That is the edge an ear takes for the hit."""
    a = max(0, n((near-reach)/1000)); y = level_curve(x)[a:n((near+reach)/1000)]; return (a+int(np.argmax(y > y.max()*db(-10))))/RATE*1000
def bands(x):
    X = np.abs(np.fft.rfft(x))**2; f = np.fft.rfftfreq(len(x), 1/RATE); s = X.sum(); e = (0, 60, 250, 1000, 5000, 24001); names = ("below 60", "60 to 250", "250 to 1000", "1000 to 5000", "above 5000")
    return {k: float(X[(f >= a) & (f < b)].sum()/s) for k, a, b in zip(names, e, e[1:])}
def higher(a, b):
    """How many semitones b lies above a: how far its picture of tones must be slid down to lie on that of a."""
    f = np.geomspace(150, 9000, 1700); step = 12*np.log2(f[1]/f[0]); A, B = (np.interp(f, np.fft.rfftfreq(RATE, 1/RATE), np.abs(np.fft.rfft(x, RATE))) for x in (a, b)); A, B = (np.log(q+q.max()*1e-3) for q in (A, B)); s = range(-int(14/step), int(14/step)+1)
    fit = [np.corrcoef(A[max(0, -k):len(f)-max(0, k)], B[max(0, k):len(f)-max(0, -k)])[0, 1] for k in s]; return s[int(np.argmax(fit))]*step
def middle(x): X = np.abs(np.fft.rfft(x))**2; f = np.fft.rfftfreq(len(x), 1/RATE); m = f > 200; return float(np.exp((np.log(f[m])*X[m]).sum()/X[m].sum()))      # where the sound sits above its bass, in hertz

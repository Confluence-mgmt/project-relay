"""The recipe of every sound. A recording is one struck drum, block or piece of iron from sources.toml, everything else is made here from numbers.
DRY: contact and wood, gone at once. CHI: the same blow a little deeper, and behind it air, a low glow and fire. k is the take: each has its own pitch, time and grain."""
from dsp import *
UP = (0., -.9, .8, -.45, 1.3)          # semitones of the takes
CAJON = ("Cajon_hit1_fff_rr1", "Cajon_hit1_fff_rr2", "Cajon_hit3_f_rr1"); SLAP = ("slapstick_rr2", "slapstick_rr3", "slapstick_rr1"); DRUM = ("BDrumNew_hit_v7_rr1_Sum", "BDrumNew_hit_v7_rr2_Sum")
MUTED = ("HDrumL_HitMuted_v3_rr1_Sum", "HDrumL_HitMuted_v3_rr2_Sum"); ANVIL = ("Anvil_Hit1_v3_rr1_Mid", "Anvil_Hit2_v3_rr1_Mid", "Anvil_Hit3_v3_rr1_Mid")


# ---- parts
def hit(name, long, tune=0, low=None, high=None, end=None):
    """One recording from its first contact on."""
    x = read(name); a = max(0, np.argmax(np.abs(x) > np.abs(x).max()*.12)-n(.0008)); x = band(pitch(x[a:a+n(long*2**(tune/12))], tune), low, high); x = fade(x, .0005, end or long*.6); return x/np.abs(x).max()
def cloth(long, seed, flap=26, low=350, high=2600):
    t = np.arange(n(long))/RATE; w = .55+.45*np.sin(2*np.pi*np.cumsum(flap*(1+.6*t/long))/RATE+seed); return fade(noise(long, seed, low, high)*w, .004, long*.6)
def flesh(long, seed, low=300, high=1900): return fade(noise(long, seed, low, high)*np.exp(-np.arange(n(long))/n(long*.25)), .0004, long*.3)
def grit(long, seed, count, low=500, high=5000):
    """Broken stone or a sole on stone: many small dry clicks, dense first, then few."""
    r = rng(seed); out = np.zeros(n(long+.06))
    for _ in range(count):
        a = n(long*r.beta(1, 3.2)); k = n(r.uniform(.004, .022)); f = r.uniform(low, high); g = band(r.normal(size=k+400), f*.6, min(f*1.7, 16000))[400:]*np.exp(-np.arange(k)/(k*.25)); out[a:a+k] += g/np.abs(g).max()*r.uniform(.15, 1)*(1-a/len(out))
    return out/np.abs(out).max()
def glow(long, base=110, rise=0., up=.012, fall=.33):
    """The force itself: the middle of a gong an octave down, and under it a few close low tones that beat against each other."""
    t = np.arange(n(long))/RATE; g = band(pitch(read("gong_fff")[n(.12):][:n(long*.5)], -12)[:n(long)], 160, 1100); g = np.pad(g, (0, n(long)-len(g))); g /= np.abs(g).max(); f = 2**(rise*t/12)
    s = sum(a*np.sin(2*np.pi*np.cumsum(base*m*f)/RATE+p) for m, a, p in ((1, 1, 0), (1.012, .8, 1), (1.5, .5, 2), (1.507, .45, .4), (2.01, .3, 3))); return fade((g*.8+s/3.4)*np.exp(-t/(long*fall)), up, long*.4)
def flame(long, seed, low=140, high=1500, up=.02):
    t = np.arange(n(long))/RATE; q = np.arange(0, long+.03, .028); w = np.interp(t, q, rng(seed).uniform(.35, 1, len(q))); return fade(noise(long, seed, low, high)*w, up, long*.6)
def bite(x, mid, top): """Lifts what a laptop can play: the knock of the body and the slap of the skin."""; return x+band(x, 260, 1100)*(db(mid)-1)+band(x, 1100, 5500)*(db(top)-1)
def steel(long, base, seed, glide=1.): """A struck bar. Its tones are no neat multiples of each other, that is what makes it steel and not a bell."""; return ring([(base, .8, long*.30), (base*1.52, 1, long*.26), (base*2.31, .8, long*.20), (base*3.42, .5, long*.13), (base*4.9, .25, long*.07)], long, seed)


# ---- the moves
def swing(k):
    u = UP[k]; long = .105+.006*k; return layers((air(long, 300+k, 420, 1500*2**(u/12), 700, .55, .7), 0, 0), (cloth(long, 310+k, 30), -8, 6))
def basic_hit(k):
    u = UP[k]; x = layers((hit(SLAP[k % 3], .045, -5+u, 700, 5200), -9, 0), (hit(CAJON[k % 2], .14, -2+u), 0, 0), (flesh(.07, 320+k), -7, 0), (hit(DRUM[k % 2], .13, 3+u, 60, 900), -5, (0, 1, 0, 2, 1)[k]), (drop(160, 70, .10), -8, 1)); return room(drive(bite(x, 9, 9), 1.5), .035, .14)
def jab(k):
    """Lighter and higher than a punch, and each one climbs."""
    u = 1+2*k; x = layers((hit(SLAP[1], .035, -3+u, 800, 7000), -8, 0), (hit(CAJON[1], .10, 0+u), 0, 0), (flesh(.05, 340+k, 400, 2400), -8, 0), (hit(DRUM[(k+1) % 2], .09, 5+u*.6, 80, 700), -7, 0)); return room(drive(bite(x, 8, 9), 1.4), .03, .12)
def q_last(k):
    u = (0, -.5, .5)[k]; x = layers((hit(SLAP[k], .06, -7+u, 500, 4800), -6, 0), (hit(CAJON[1-k % 2], .22, -6+u, None, 4200), 0, 0), (hit(MUTED[k % 2], .28, -4+u), -5, 1), (flesh(.13, 360+k, 240, 1500), -6, 0), (hit(DRUM[1-k % 2], .32, -3+u, 48, 700), 0, 0), (drop(120, 46, .28), -4, 1),
        (air(.30, 365+k, 750, 1000, 240, .10, .9), -11, 10), (glow(.62, 123*2**(u/12)), -9, 9), (flame(.40, 368+k, 200), -18, 18)); return room(snap(drive(bite(x, 8, 10), 1.7), 2.5), .08, .3)
def guard_up(k):
    u = UP[k]; return room(layers((cloth(.11, 400+k, 34, 500, 3200), -9, 0), (hit("HDrumS_HitMuted_v3_rr1_Sum" if k % 2 else "HDrumS_HitMuted_v3_rr2_Sum", .09, 2+u, 140), 0, 85), (hit(SLAP[k], .03, -4+u, 600, 4200), -9, 85), (flesh(.05, 405+k, 400, 2600), -8, 85)), .03, .12)
def guard_hit(k):
    u = UP[k]; x = layers((hit("Darbuka_1_hit_vl2_rr1", .10, -3+u, 240), -4, 0), (hit(CAJON[k % 2], .09, 4+u, 260), 0, 0), (hit(SLAP[k % 3], .03, 1+u, 1200, 7000), -7, 0), (hit(ANVIL[k % 3], .09, 2+u, 1800, 9000, .07), -13, 1), (drop(210, 120, .06), -11, 0)); return room(drive(bite(x, 4, 6), 1.3), .03, .12)
def perfect(k):
    u = (0, .35, -.35)[k]; x = layers((crack(420+k), -5, 0), (hit(ANVIL[k], .42, -1+u, 900, 11000, .3), -2, 0), (steel(.55, 1310*2**(u/12), 421+k), -3, 0), (hit("Darbuka_1_hit_vl2_rr1", .12, -4+u, 150), -4, 0), (hit(DRUM[k % 2], .16, 2, 70, 600), -6, 0), (glow(.40, 220*2**(u/12), 2.), -13, 6)); return room(x, .07, .3)
def dash(k):
    u = UP[k]; return room(layers((hit(MUTED[k % 2], .08, 3+u, 110, 2500), -2, 0), (grit(.05, 430+k, 14, 900, 5500), -8, 0), (air(.17, 433+k, 700, 2100*2**(u/12), 600, .3, .7), -5, 8), (cloth(.17, 436+k, 38, 500, 3400), -10, 15), (grit(.07, 439+k, 20, 700, 4500), -6, 216), (hit("HDrumS_HitMuted_v3_rr1_Sum", .06, -1+u, 120, 1600), -8, 217)), .03, .12)
def r_leap(k):
    """Push off, then it climbs for the nine ticks until the heel falls, and stops dead before it does."""
    long = .30; t = np.arange(n(long))/RATE; climb = glow(long, 98, 28, .03, 9.)*(t/long)**1.2; climb[-n(.012):] *= np.linspace(1, 0, n(.012)); u = (0, .5)[k]
    return layers((hit(MUTED[k % 2], .12, -2+u, 70), 0, 0), (hit(DRUM[k % 2], .14, 1+u, 60, 700), -3, 0), (grit(.09, 440+k, 26, 700, 4500), -7, 0), (climb/np.abs(climb).max(), -5, 12), (shape(noise(long, 442+k, 300, 1800), [(0, .1), (long*.9, 1), (long, 0)]), -17, 12))
def r_flip(k):
    def flap(seed, top): return air(.085, seed, 500, top, 700, .35, .7)
    return layers((flap(450+k, 1700), -2, 0), (cloth(.08, 452+k, 40), -7, 0), (flap(454+k, 2300), 0, 105-6*k), (cloth(.08, 456+k, 46), -6, 105-6*k))
def r_kick(k):
    u = (0, -.6)[k]; x = layers((hit(SLAP[2], .08, -9+u, 450, 4600), -7, 0), (hit(CAJON[0], .28, -9+u, None, 3800), 0, 0), (hit(DRUM[k], .50, -6+u, 42, 800), 1, 0), (hit("bassdrum_hit_ff", .70, -3+u, 42, 420, .6), -4, 0), (flesh(.20, 380+k, 180, 1400), -5, 0), (grit(.42, 381+k, 70, 500, 4200), -12, 14), (drop(104, 40, .42), -4, 1),
        (air(.50, 382+k, 240, 900, 260, .22, 1., .8), -9, 24), (flame(.70, 383+k, 150, 1500), -13, 30), (glow(.85, 92*2**(u/12), 3), -8, 14)); return room(snap(drive(bite(x, 7, 7), 1.8), 2.5), .09, .35)
def r_dragon(k):
    long = .88; t = np.arange(n(long))/RATE; body = glow(long, 138*(1, 1.04)[k], 5, .001, 3.); wave = .75+.25*np.sin(2*np.pi*(5.5+3*t)*t+k)
    return shape(layers((body*wave, 0, 0), (flame(long, 460+k, 260, 2600, .001), -9, 0), (air(long, 462+k, 500, 1300, 700, .6, .8, .7), -8, 0)), [(0, .85), (.5, 1), (.75, .8), (long, 0)])
def r_hit(k):
    u = (0, .6)[k]; x = layers((crack(470+k, .012, 1500, 8000), -8, 0), (hit(CAJON[k], .24, -5+u, None, 4500), 0, 0), (hit(DRUM[1-k], .34, -2+u, 48, 800), 0, 0), (flesh(.16, 471+k, 260, 1900), -5, 0), (drop(140, 52, .28), -5, 1), (air(.45, 472+k, 1300, 1700, 320, .06, 1.), -6, 4), (flame(.55, 473+k, 260, 2600), -11, 8), (glow(.65, 147*2**(u/12), -4), -8, 6)); return room(snap(drive(bite(x, 6, 7), 1.6), 2), .09, .35)
def r_kill(k):
    """The seal under a life: one low struck gong with steel on top."""
    return room(layers((hit(DRUM[0], .4, -5, 45, 500), -2, 0), (glow(1.1, 73.4, 0, .001, .30), 0, 0), (steel(.9, 587, 480), -9, 2), (hit(ANVIL[1], .5, -7, 500, 6000, .4), -13, 2)), .1, .35)
def stun(k):
    long = .60; t = np.arange(n(long))/RATE; u = (0, .7)[k]; f = 2**((u-3*t/long)/12); tone = sum(a*np.sin(2*np.pi*np.cumsum(b*f*(1+.006*np.sin(2*np.pi*7*t+p)))/RATE) for b, a, p in ((620, 1, 0), (657, .9, 2), (1250, .25, 1)))*np.exp(-t/.22)
    return room(layers((hit(CAJON[2], .12, -3+u, 95, 1900), 0, 0), (hit(MUTED[k], .16, -2+u, 95, 900), -4, 0), (fade(tone/np.abs(tone).max(), .006, .2), -8, 6)), .05, .2)
def death(k):
    """Cloth as he is thrown back, knees on tick 14, the body on 33.5, and what he carried goes out."""
    u = (0, -.7)[k]; knees, falls = 14/30*1000, 33.5/30*1000
    return room(bite(layers((cloth(.22, 490+k, 18), -14, 40), (hit(MUTED[0], .12, -3+u, 80, 1800), -6, knees), (hit(MUTED[1], .10, -1+u, 90, 2200), -9, knees+27), (cloth(.2, 492+k, 16), -16, falls-190), (hit(DRUM[k], .30, -4+u, 50, 700), 0, falls), (hit(CAJON[k], .16, -9+u, None, 2600), -2, falls), (flesh(.12, 494+k, 220, 1400), -7, falls), (grit(.10, 496+k, 18, 500, 3000), -13, falls+30), (glow(.52, 92, -5, .02, .4), -12, falls+6)), 5, 7), .05, .2)
def minion_hit(k):
    u = UP[k]+2; x = layers((hit(CAJON[k % 2], .075, 2+u, 150), 0, 0), (hit(SLAP[k % 3], .025, -1+u, 900, 5500), -9, 0), (flesh(.045, 500+k, 450, 2600), -7, 0)); return room(bite(x, 4, 5), .02, .1)
def gate_hit(k):
    u = UP[k]; x = layers((hit(CAJON[k % 2], .26, -9+u, None, 3200), 0, 0), (hit("TomH_HitM_v4_rr1_Mid", .30, -7+u, 70, 1800), -4, 0), (hit(DRUM[1-k % 2], .26, -2+u, 55, 700), -3, 0), (hit("BrakeDrum1_Hammer_v3_rr1_Mid", .20, -5+u, 500, 5200, .16), -15, 3), (grit(.16, 510+k, 16, 600, 3500), -14, 25)); return room(drive(bite(x, 6, 6), 1.5), .06, .25)
def gold(k):
    u = 2**(UP[k]/12); coin = lambda f, s: ring([(f, 1, .040), (f*1.41, .7, .030), (f*2.17, .4, .016)], .17, s); return layers((coin(3150*u, 520+k), 0, 0), (coin(3790*u, 525+k), -2, (46, 54, 40)[k]), (crack(530+k, .005, 4000, 12000), -14, 0))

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


# ---- Kite: a light bow
def string(long, base, seed, bright=1.): """A plucked string that is stopped soon: neat multiples, the high ones gone first."""; return ring([(base*m*(1+.0004*m*m), bright**m/m, long*.30/m**.6) for m in range(1, 9)], long, seed)
def arrow_shot(k):
    u = UP[k]; return room(layers((string(.10, 196*2**(u/12), 600+k), -3, 0), (crack(605+k, .006, 1500, 7000), -8, 0), (hit(CAJON[2], .05, 7+u, 300), -5, 0), (air(.09, 610+k, 2600, 3400, 1500, .15, .7), -9, 4)), .02, .08)
def arrow_hit(k):
    u = UP[k]; return room(layers((hit(SLAP[k % 3], .03, 4+u, 1400, 9000), -6, 0), (hit("HDrumS_HitMuted_v3_rr1_Sum" if k % 2 else "HDrumS_HitMuted_v3_rr2_Sum", .07, 5+u, 200), -1, 0), (flesh(.04, 615+k, 700, 3600), -6, 0)), .02, .08)
def thread_shot(k):
    u = (0, .5, -.5)[k]; return room(layers((string(.22, 147*2**(u/12), 620+k), -2, 0), (crack(623+k, .008, 1400, 8000), -6, 0), (hit(CAJON[k % 2], .08, 4+u, 220), -3, 0), (air(.26, 626+k, 2400, 3300, 900, .12, .6), -8, 3), (fade(ring([(880*2**(u/12), 1, .12), (883*2**(u/12), .8, .12), (1760*2**(u/12), .3, .07)], .34, 629+k), .01, .15), -13, 6)), .05, .2)
def thread_hit(k):
    u = (0, .6, -.6)[k]; return room(layers((hit(SLAP[k], .04, 1+u, 1100, 8000), -5, 0), (hit(CAJON[k % 2], .10, 3+u, 160), 0, 0), (flesh(.07, 632+k, 500, 3000), -6, 0), (ring([(880*2**(u/12), 1, .05), (1320*2**(u/12), .5, .03)], .13, 635+k), -14, 2)), .03, .12)
def turn(k): return layers((cloth(.20, 640+k, 30, 600, 4200), 0, 0), (air(.19, 642+k, 900, 2600, 1100, .45, .7), -4, 0))
def vault(k):
    u = UP[k]; return room(layers((hit("HDrumS_HitMuted_v3_rr2_Sum", .06, 4+u, 160, 3000), -3, 0), (cloth(.20, 645+k, 34, 600, 3800), -8, 10), (air(.18, 648+k, 900, 2400, 1000, .4, .7), -9, 15), (hit("HDrumS_HitMuted_v3_rr1_Sum", .06, 2+u, 150, 2600), -4, 265), (grit(.05, 651+k, 10, 1200, 6000), -13, 266)), .03, .12)
def rail_aim(k):
    long = .79; t = np.arange(n(long))/RATE; f = 2**(12*(t/long)**1.4/12); r = rng(655); ticks = np.zeros(n(long))
    for i in range(16): a = n(.03+.62*(i/16)**.8+r.uniform(0, .008)); q = noise(.010, 660+i, 800+40*i, 3400)*np.exp(-np.arange(n(.010))/n(.002)); ticks[a:a+len(q)] += q*(.35+.65*i/16)
    tone = sum(a*np.sin(2*np.pi*np.cumsum(b*f)/RATE+p) for b, a, p in ((330, 1, 0), (332, .8, 1), (660, .4, 2), (990, .15, 0)))*(t/long)**1.3; tone[-n(.02):] *= np.linspace(1, 0, n(.02))
    return layers((hit(CAJON[2], .06, 4, 250), -9, 0), (ticks/np.abs(ticks).max(), -8, 0), (tone/np.abs(tone).max(), 0, 0))
def rail_shot(k):
    u = (0, -.5)[k]; return room(snap(layers((crack(680+k, .012, 1500, 9000), -3, 0), (string(.30, 98*2**(u/12), 682+k, 1.05), -3, 0), (hit(CAJON[k], .16, -2+u, 90), 0, 0), (hit(DRUM[k], .20, 0+u, 60, 700), -4, 0), (air(.50, 684+k, 3200, 3600, 600, .06, .8), -8, 3), (fade(ring([(660*2**(u/12), 1, .16), (663*2**(u/12), .8, .16), (1320*2**(u/12), .4, .1)], .5, 686+k), .004, .2), -12, 5)), 2), .08, .3)
def rail_hit(k):
    u = (0, .5)[k]; return room(snap(drive(bite(layers((hit(SLAP[k], .05, -2+u, 900, 7500), -5, 0), (hit(CAJON[1-k], .18, -2+u), 0, 0), (hit(DRUM[k], .22, 0+u, 55, 800), -2, 0), (flesh(.10, 690+k, 400, 2600), -5, 0), (ring([(660*2**(u/12), 1, .12), (990*2**(u/12), .5, .07)], .3, 692+k), -13, 3), (air(.22, 694+k, 1800, 2200, 500, .06, .9), -11, 4)), 6, 7), 1.5), 2), .07, .28)


# ---- Braum, plain: wood and iron
IRON = "BrakeDrum1_Hammer_v3_rr1_Mid"
def heavy_swing(k): u = UP[k]; return layers((air(.165, 700+k, 220, 760*2**(u/12), 380, .5, .8), 0, 0), (cloth(.15, 703+k, 16, 250, 1600), -7, 8))
def bash_hit(k):
    u = UP[k]; return room(drive(bite(layers((hit("TomH_HitM_v4_rr1_Mid", .16, -5+u, 80, 1500), -3, 0), (hit(CAJON[k % 2], .16, -5+u), 0, 0), (hit(IRON, .11, -2+u, 600, 6000, .09), -13, 0), (hit(DRUM[k % 2], .16, 0+u, 60, 700), -4, 0), (flesh(.08, 706+k, 260, 1700), -6, 0)), 7, 8), 1.5), .04, .16)
def bash_big(k):
    u = (0, -.6)[k]; return room(snap(drive(bite(layers((hit("HDrumL_Hit_v3_rr1_Sum", .28, -3+u, 60, 1200), -5, 0), (hit(CAJON[1-k], .24, -8+u, None, 3600), 0, 0), (hit(IRON, .18, -6+u, 450, 5000, .15), -12, 0), (hit(DRUM[k], .28, -4+u, 48, 700), -1, 0), (flesh(.12, 710+k, 220, 1400), -5, 0)), 7, 8), 1.7), 2), .06, .24)
def brace(k): u = (0, .5)[k]; return room(bite(layers((cloth(.07, 714+k, 18, 300, 1800), -12, 0), (hit("TomH_HitM_v4_rr1_Mid", .13, -9+u, 80, 1400), 0, 1), (hit(IRON, .13, -9+u, 500, 4500, .1), -9, 2), (grit(.08, 716+k, 18, 600, 3800), -9, 6)), 6, 6), .05, .18)
def shoulder(k):
    u = (0, .5)[k]; step = lambda i: hit(MUTED[(i+k) % 2], .10, -3+u-i, 70, 1800); return room(layers((step(0), -3, 0), (grit(.05, 720+k, 14, 700, 4000), -10, 0), (step(1), 0, 95), (grit(.06, 722+k, 18, 700, 4000), -9, 96), (air(.18, 724+k, 260, 900, 420, .4, .8), -7, 90)), .04, .14)
def rampart(k):
    u = (0, -.5)[k]; return room(snap(drive(bite(layers((hit(CAJON[k], .26, -10+u, None, 3000), -1, 0), (hit(DRUM[k], .45, -6+u, 42, 700), 0, 0), (hit("HDrumL_Hit_v3_rr1_Sum", .40, -7+u, 55, 900), -5, 0), (grit(.60, 728+k, 150, 350, 3600), -5, 4), (drop(110, 44, .35), -6, 1)), 6, 7), 1.6), 2), .08, .32)


# ---- the field
def minion_clash(k): u = UP[k]; return room(layers((hit(ANVIL[k % 3], .05, 5+u, 2200, 9500, .04), -10, 0), (hit(CAJON[k % 2], .045, 9+u, 500), -2, 0), (hit(SLAP[k % 3], .02, 3+u, 1200, 7000), -8, 0)), .02, .07)
def minion_shot(k): u = UP[k]; return room(layers((string(.06, 330*2**(u/12), 740+k), -2, 0), (air(.07, 743+k, 1500, 2300, 900, .2, .7), -5, 2)), .02, .07)
def gate_shot(k): u = UP[k]; return room(bite(layers((string(.18, 73*2**(u/12), 746+k, 1.1), -1, 0), (hit("TomH_HitM_v4_rr1_Mid", .16, -7+u, 70, 1500), 0, 0), (crack(749+k, .008, 1200, 6000), -9, 0), (air(.16, 752+k, 700, 1500, 500, .15, .8), -8, 5)), 5, 5), .05, .2)
def camp_strike(k): u = UP[k]; return room(drive(bite(layers((hit(MUTED[k % 2], .16, -4+u, 65), -1, 0), (hit(CAJON[k % 2], .14, -7+u, None, 3000), 0, 0), (flesh(.10, 755+k, 220, 1500), -4, 0), (hit(DRUM[k % 2], .16, -2+u, 55, 700), -4, 0)), 6, 7), 1.5), .04, .15)
def slam(k): u = (0, -.7)[k]; return room(snap(drive(bite(layers((hit(DRUM[k], .40, -4+u, 62, 700), 0, 0), (hit(CAJON[k], .22, -10+u, None, 2600), 0, 0), (hit("bassdrum_hit_ff", .5, -3+u, 45, 420, .45), -5, 0), (grit(.35, 758+k, 60, 400, 3200), -9, 8)), 6, 6), 1.6), 2), .07, .28)
def gate_fall(k):
    crash = lambda i, tune: hit(CAJON[i % 3], .22, tune, None, 3400); rows = [(crash(i, -8+1.5*(i % 4)), -2-1.6*i, at) for i, at in enumerate((0, 90, 210, 300, 440, 610, 760))]
    return room(snap(drive(bite(layers(*rows, (hit(DRUM[0], .5, -6, 42, 700), 0, 0), (hit(DRUM[1], .5, -8, 42, 600), -3, 300), (grit(.9, 762, 220, 350, 3800), -5, 10), (hit(IRON, .6, -9, 350, 4500, .5), -13, 440), (hit(ANVIL[1], .5, -11, 400, 4200, .4), -17, 760), (flame(1.1, 763, 150, 900), -20, 30)), 6, 6), 1.5), 2), .09, .4)
def takedown(k): return room(layers((hit(DRUM[1], .38, -5, 45, 600), -1, 0), (hit("HDrumL_Hit_v3_rr1_Sum", .35, -5, 60, 900), -4, 0), (steel(.55, 784, 766), -8, 1), (steel(.45, 1175, 767), -12, 70), (glow(.5, 98), -12, 5)), .08, .3)


# ---- the Smith: a great hammer on a great anvil
def great(long, tune, take=0, low=140): """An anvil as large as a house."""; return hit(ANVIL[take], long, tune, low, 6500, long*.75)
def smith_warn(k): return room(layers((great(1.1, -14), -2, 0), (hit(DRUM[0], .4, -5, 60, 400), -5, 0), (great(1.0, -14, 1), -5, 640), (hit(DRUM[1], .35, -8, 42, 400), -7, 640), (glow(1.6, 73.4, 0, .002, .4), -9, 5)), .16, .45)
def smith_windup(k):
    long = .84; t = np.arange(n(long))/RATE; scrape = band(rng(770).normal(size=n(long)), 700, 5200)*(.5+.5*np.sign(np.sin(2*np.pi*np.cumsum(16+34*t/long)/RATE)))*(t/long)**.8; scrape = fade(band(scrape, 600, 4000), .002, .03); return layers((hit(IRON, .3, -10, 300, 4000, .25), -4, 0), (scrape/np.abs(scrape).max(), -5, 0), (shape(ring([(311, 1, 9.), (469, .7, 9.), (723, .4, 9.)], long, 771), [(0, .1), (long*.95, 1), (long, 0)]), -7, 0))
def smith_strike(k): u = (0, -.6)[k]; return room(snap(drive(layers((crack(774+k, .012, 1200, 7000), -5, 0), (great(.95, -10+u, k), -1, 0), (hit(IRON, .5, -10+u, 250, 5000, .4), -8, 0), (hit(DRUM[k], .55, -4+u, 62, 700), 1, 0), (hit(CAJON[k], .28, -11+u, None, 3000), -2, 0), (grit(.5, 776+k, 80, 400, 3400), -10, 15), (drop(120, 56, .40), -6, 1), (air(.6, 778+k, 300, 1000, 260, .2, 1., .8), -10, 25)), 1.5), 2.5), .12, .4)
def seal_break(k):
    u = (0, .8)[k]; r = rng(780+k); shards = [(ring([(f := float(r.uniform(2200, 6800)), 1, .05), (f*1.47, .6, .03)], .16, 790+i), -8-.5*i, float(12+430*r.beta(1.1, 2.4))) for i in range(16)]
    return room(snap(layers((crack(782+k, .016, 1800, 11000), -2, 0), (hit(ANVIL[2-k], .35, 2+u, 900, 10000, .3), -4, 0), (hit(CAJON[k], .18, -4+u), -2, 0), (hit(DRUM[k], .30, -2+u, 50, 700), -2, 0), (steel(.6, 932*2**(u/12), 784+k), -8, 1), *shards), 2), .10, .35)
def smith_kneel(k): return room(drive(bite(layers((hit(DRUM[0], .5, -5, 62, 600), 0, 0), (hit(CAJON[1], .3, -12, None, 2400), 0, 0), (hit(IRON, .7, -12, 250, 3600, .6), -9, 4), (great(.8, -17, 2), -9, 8), (grit(.5, 800, 90, 350, 3000), -8, 10), (hit(MUTED[0], .3, -7, 60, 900), -5, 230)), 5, 6), 1.5), .12, .4)
def claim_start(k): return room(layers((steel(.45, 392, 803), -2, 0), (hit(ANVIL[0], .3, -7, 400, 5000, .25), -9, 0), (glow(.45, 98), -10, 4)), .08, .3)
def claim_broken(k): return room(layers((hit(MUTED[1], .16, -4, 70, 1400), 0, 0), (hit(IRON, .14, -6, 400, 3200, .1), -7, 0), (steel(.12, 370, 804), -9, 0)), .05, .2)
def claimed(k): return room(layers(*[x for i, (f, at) in enumerate(((392, 0), (587, 190), (784, 380))) for x in ((steel(1.1 if i == 2 else .6, f, 806+i), -3+i, at), (hit(ANVIL[i], .5, -9+3*i, 350, 6000, .4), -9, at), (hit(DRUM[i % 2], .3, -4, 48, 600), -5, at))], (glow(1.2, 98, 0, .002, .4), -9, 380)), .14, .45)


# ---- the interface
def window_open(k): return room(layers((cloth(.09, 820, 40, 900, 5200), -5, 0), (hit(CAJON[2], .05, 5, 300), 0, 0), (hit(CAJON[2], .04, 9, 400), -5, 45)), .03, .1)
def window_close(k): return room(layers((hit(CAJON[2], .04, 9, 400), -5, 0), (hit(CAJON[2], .05, 4, 300), 0, 42), (cloth(.07, 821, 36, 700, 4200), -8, 20)), .03, .1)
def coins(u, seed, at): return [(ring([(f*u, 1, .045), (f*u*1.41, .7, .03), (f*u*2.17, .4, .016)], .16, seed+i), -5-i*1.2, t) for i, (f, t) in enumerate(zip((2900, 3500, 3150, 3950), at))]
def buy(k): return room(layers((hit(CAJON[0], .09, 1+(0, .8)[k], 180), 0, 0), (hit(CAJON[2], .05, 6, 250), -6, 60), *coins((1, 1.05)[k], 824+10*k, (4, 48, 85, 130))), .03, .12)
def sell(k): return room(layers(*coins(.94, 846, (0, 40, 95)), (hit(CAJON[2], .06, 3, 200), -2, 120)), .03, .12)
def refused(k): return room(layers((hit(MUTED[0], .07, 1, 120, 1200), 0, 0), (hit(MUTED[1], .07, -1, 120, 1100), -2, 75)), .02, .08)
def choose(k): return room(layers((hit(DRUM[0], .35, -3, 48, 600), -1, 0), (hit(CAJON[1], .15, -4), -3, 0), (steel(.75, 587, 850), -4, 2), (glow(.6, 147, 0, .002), -9, 2)), .1, .35)
def victory(k):
    """Three blows that climb, and the last one stays."""
    return room(layers(*[x for i, (f, at) in enumerate(((294, 0), (440, 260), (587, 520))) for x in ((steel(1.6 if i == 2 else .7, f, 860+i), -4+i, at), (steel(1.4 if i == 2 else .5, f*2, 863+i), -12, at), (hit(DRUM[i % 2], .5, -4, 44, 600), 0, at), (hit("HDrumL_Hit_v3_rr1_Sum", .4, -3, 60, 1000), -5, at), (hit(CAJON[i % 2], .18, -5), -6, at))], (glow(1.9, 73.4, 0, .003, .45), -3, 520), (glow(1.7, 110, 0, .003, .45), -7, 520), (air(.9, 868, 700, 1400, 500, .15, 1.), -18, 520)), .16, .5)
def defeat(k):
    """Two that fall, and it goes out."""
    return room(layers((hit(DRUM[0], .5, -7, 42, 500), 0, 0), (steel(.8, 294, 870), -7, 0), (glow(.8, 73.4, 0, .003), -7, 0), (hit(DRUM[1], .6, -9, 42, 450), 0, 480), (hit(CAJON[1], .3, -12, None, 1800), -6, 480), (steel(1.3, 220, 871), -8, 480), (glow(1.7, 55*1.5, -1, .003, .45), -3, 480)), .16, .5)


# ---- signs and the clock of the match
def reed(f, long, up=.004, shake=0., bright=.62):
    """A blown reed: only odd multiples, with a hard edge when it warns and a soft one when it is a horn."""
    t = np.arange(n(long))/RATE; p = 2*np.pi*f*np.cumsum(1+shake*np.sin(2*np.pi*5.2*t))/RATE; x = sum(bright**((m-1)/2)/m**.5*np.sin(m*p+m) for m in range(1, 14, 2) if m*f < 9000); return fade(x/np.abs(x).max(), up, min(.05, long*.4))
def danger_deadly(k): return room(bite(layers((reed(622, .085), -2, 0), (reed(740, .085), -1, 105), (reed(932, .17), 0, 210), (crack(900, .008), -10, 0), (crack(901, .008), -10, 105), (crack(902, .008), -9, 210), (hit(DRUM[0], .16, 0, 60, 600), -4, 0), (hit(DRUM[1], .20, -2, 60, 600), -3, 210)), 2, 2), .05, .2)
def danger_aimed(k): return room(layers((reed(622, .08), -1, 0), (reed(740, .13), 0, 110), (crack(904, .008), -11, 0), (crack(905, .008), -11, 110)), .05, .2)
def danger_gate(k):
    creak = noise(.22, 906, 500, 2600)*(.5+.5*np.sign(np.sin(2*np.pi*np.cumsum(np.linspace(22, 46, n(.22)))/RATE))); return room(layers((reed(311, .20), 0, 0), (reed(415, .10), -9, 0), (fade(band(creak, 500, 2600), .001, .05), -9, 20), (hit(CAJON[0], .10, -5, 90), -5, 0)), .05, .2)
def low_health(k): beat = lambda i, tune: hit(DRUM[i], .16, tune, 62, 420); return room(bite(layers((beat(0, 2), 0, 0), (beat(1, -1), -2, 170), (reed(233, .34, .03, .004), -8, 30)), 5, 3), .06, .2)
def crit(k): u = UP[k]; return room(layers((crack(910+k, .012, 2200, 12000), 0, 0), (hit(SLAP[k], .06, 5+u, 1500, 11000), -1, 0), (hit(ANVIL[k], .13, 5+u, 2600, 12000, .1), -9, 1), (drop(420, 220, .05), -14, 0)), .04, .14)
def item_sign(k): f = 988*2**(UP[k]/12); return room(layers((ring([(f, 1, .07), (f*2.76, .35, .03)], .22, 915+k), 0, 0), (ring([(f*.75, 1, .08), (f*2.07, .3, .03)], .22, 918+k), -3, 55), (crack(921+k, .005, 2500, 9000), -14, 0)), .06, .2)
def horn(f, long, at, loud=0): """Far away: soft in, dull, and the hill gives it back."""; return (band(reed(f, long, .09, .003, .5), 90, 1500), loud, at)
def horn_wave(k): return room(layers(horn(147, 1.05, 0), horn(220, .95, 25, -7), horn(294, .8, 40, -14)), .35, .5, high=1800)
def horn_rams(k): return room(layers(horn(110, .62, 0), horn(165, .6, 15, -7), horn(147, .95, 560), horn(220, .9, 580, -7), (hit(DRUM[0], .35, -6, 55, 380), -6, 40), (hit(DRUM[1], .35, -8, 55, 380), -5, 580)), .35, .5, high=1800)
def overtime(k): return room(layers((great(1.5, -19), -1, 0), (hit(DRUM[0], .45, -5, 55, 500), -2, 0), horn(147, 1.3, 120, -5), horn(175, 1.2, 420, -6), horn(220, 1.1, 720, -6), (great(1.1, -19, 1), -5, 720), (glow(1.8, 73.4, 0, .003, .45), -9, 5)), .22, .5)
def recall(k):
    long = 1.0; t = np.arange(n(long))/RATE; tone = sum(a*np.sin(2*np.pi*np.cumsum(f*2**(5*(t/long)**1.5/12))/RATE+p) for f, a, p in ((294, 1, 0), (296, .7, 1), (441, .6, 2), (588, .3, .5)))*(.35+.65*t/long); return room(layers((hit(CAJON[2], .05, 6, 250), -12, 0), (fade(tone/np.abs(tone).max(), .002, .45), -1, 0), (flame(long, 925, 700, 3600, .002), -19, 0)), .1, .3)
def recall_home(k): return room(layers(*[(steel(.9, f, 927+i), -4-i, at) for i, (f, at) in enumerate(((440, 0), (587, 70), (880, 140)))], (glow(.9, 147, 0, .002, .4), -6, 0), (hit(DRUM[1], .2, -1, 62, 500), -8, 0)), .14, .4)
def recall_broken(k): return room(layers((hit(MUTED[0], .10, 0, 100, 1500), -1, 0), (ring([(440, 1, .05), (443, .8, .05)], .16, 930), -3, 0), (ring([(330, 1, .07), (332, .8, .07)], .2, 931), -3, 80)), .05, .2)
def ping(k): u = 2**((0, -2)[k]/12); bar = lambda f, s: ring([(f, 1, .06), (f*2.76, .4, .025), (f*5.4, .15, .01)], .2, s); return room(layers((bar(1175*u, 935), -2, 0), (bar(1568*u, 936), 0, 85), (crack(937, .004, 3000, 9000), -15, 0)), .05, .2)

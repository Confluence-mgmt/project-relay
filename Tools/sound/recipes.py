"""Every sound as a recipe. Four layers, as the best do it: crack (the first milliseconds), body (what was hit), weight (low), tail (air, fire, stone).
Timing: a hit starts on its first sample, so it can be started on the hit tick. For a swing the table says how long before the hit it starts."""
from dsp import *

def fire(seed, long=.45, tune=0): at = (1.84, 9.93, 14.06, 12.31)[seed % 4]; return cut("torch_pulled_back_and", at, long, tune, 140, 7000, long*.7)
def fist(k): """What the fist meets: cloth and muscle."""; return [cut("big_fight_punches", 3.13, .24), cut("big_fight_punches", 5.53, .22), cut("big_fight_punches", 7.99, .20), cut("padded_punches", 1.46, .20), cut("padded_punches", 2.00, .18)][k % 5]
def meat(k): return cut("soft_punches", (1.61, 6.96, 4.99, 3.52)[k % 4], .24, -2)
def steel(k, tune=0, long=.16): """The gauntlet itself, short and dry, so it says Jinwoo and not sword."""; return cut("metal_hits_against_metal", (.58, 2.92, 5.15, 8.08, 12.83)[k % 5], long, tune-3, 500, 6500, long*.8)

def basic_swing(k): return layers((air(.17, 10+k, 380, 1500+120*k, 700, .72, .8), 0, 0), (cut("sword_whooshes_2", (2.50, 4.71, 14.49)[k], .16, -7), -7, 30), (cut("tent_or_tarp_whoosh", 8.84, .12, 2+k), -12, 20))
def basic_hit(k): return room(layers((crack(20+k), -5, 0), (fist(k), 0, 1), (meat(k), -4, 3), (steel(k), -11, 0), (drop(165-6*k, 62, .13), -7, 2), (fire(k, .30), -15, 25)), .10)
def basic_far(k): """The spear of fire that bridges a long lunge."""; return layers((air(.30, 60, 300, 2100, 600, .55, 1.0), -2, 0), (fire(1, .42, 3), -2, 10))
def q_hit(i, k):
    """Four blows, each a little higher and a little harder: the ear counts along and knows that something comes."""
    up = (0, 2, 4, 7)[i]; x = layers((crack(30+4*i+k, .012), -5+i*.5, 0), (pitch(fist(k+i), up*.8), 0, 1), (meat(k+1), -5, 2), (steel(k+i, up+2, .13), -10+i, 0), (drop(170+14*i, 60+5*i, .11), -6, 2), (ring([(392*2**(up/12), .7, .05), (784*2**(up/12), .4, .035)], .16, k), -15, 1), (fire(k+i, .22, up), -14+i, 15))
    return room(x, .08)
def q_swing(k): return pitch(basic_swing(k), 3)
def q_load(k):
    """Breath in: everything is pulled towards him, rises, and stops short. The hole before the blow makes the blow."""
    a = air(.38, 71, 160, 900, 1500, .96, .9, 1.4); t = np.arange(n(.38))/RATE; hum = np.sin(2*np.pi*np.cumsum(62*2**(t/.38*1.1))/RATE)*(t/.38)**1.5; return fade(layers((a, -3, 0), (hum, -5, 0), (cut("torch_pulled_back_and", 9.93, .38, 0, 150, 6000, .1, back=True), -5, 0)), .02, .006)
def q_cross(k):
    x = layers((crack(80+k, .034, 1300, 11000), 3, 0), (cut("whip_cracks", 7.14, .16, 3+k, 900), 0, 0), (noise(.16, 85+k, 2200, 9000)*np.exp(-np.arange(n(.16))/n(.045)), -7, 4), (cut("big_fight_punches", (3.13, 5.53, 3.13)[k], .28, (-4, -3, -5.5)[k]), 0, 1), (fist(k+3), -3, 9), (steel(k+1, -4, .30), -7, 0), (cut("dull_explosion", .04, .65, -2-k*.5, None, 5000, .5), -4, 4), (drop(125, 40, .36, 5), -4, 3),
               (cut("heavy_stone_falling_onto", (4.57, 2.66, 6.68)[k], .50, 0, 150), -10, 45), (fire(k, .60, -3), -10, 40))
    return room(snap(drive(x, 1.3), 4), .16, .6)
def w_raise(k): """Arms up: leather and cloth, no metal. Metal is kept for the block that works."""; return layers((cut("tent_or_tarp_whoosh", 8.84, .16, -2), 0, 0), (cut("padded_punches", 3.33, .12, -5, None, 2200), -6, 45), (air(.14, 90, 250, 700, 400, .4), -9, 0))
def w_miss(k): """The opening closes and nothing came: a dull breath out, going down."""; return layers((air(.26, 91, 650, 480, 170, .15, .7), 0, 0), (cut("tent_or_tarp_whoosh", 11.83, .14, -4, None, 1200), -7, 10))
BLOCK = [(1318.5, 1., .50), (1322.5, .5, .55), (1975.5, .85, .44), (2637, .45, .34), (3951, .38, .24), (5274, .24, .15), (6645, .15, .10)]          # a clean fifth: E, B and their octaves
def perfect_block(k):
    """Known with closed eyes: the only clean, high, ringing sound he has. A hard clang, a bell in a fifth that stays, and low weight under it."""
    x = layers((crack(100, .010, 2500, 12000), -4, 0), (cut("single_sword_hits", 3.46, .20, -1, 900), -3, 0), (cut("blacksmith_hitting_anvil_with", 8.78, .22, 2, 700), -5, 0), (ring(BLOCK, 1.15, 4), 1, 1), (cut("large_sword_rings", 5.38, .60, 0, 2000, None, .5), -11, 3), (drop(190, 60, .18), -4, 0), (meat(2), -9, 0))
    return room(x, .16, .7, high=9000)
def w_power(k): """He tears the arms open and takes the strength: fire catches."""; return room(layers((cut("flare_whoosh", .28, .60, 5, None, None, .4), -6, 0), (cut("lighting_of_torch", 9.01, .70, 1, 200, None, .5), 0, 5), (fire(3, .60, 4), -5, 20), (air(.40, 95, 200, 1400, 500, .3, 1.), -8, 0), (drop(70, 95, .30, 2), -8, 0)), .10)
def e_dash(k): return layers((air(.27, 110+k, 500, 2300+150*k, 380, .24, .8, 1.3), 0, 0), (cut("large_sword_whooshes", (9.98, 11.95, 13.87)[k], .22, -4), -5, 0), (cut("tent_or_tarp_whoosh", 13.16, .12, 1+k), -8, 5), (drop(120, 60, .10), -10, 0))
def e_stop(k): return layers((cut("quick_steps_on_gravel", 7.03, .16, -1), 0, 0), (cut("footsteps_on_hard_stone", 4.31, .08, -4), -3, 0))
def r_leap(k): return room(layers((cut("heavy_stone_falling_onto", 4.87, .30, 2), -4, 0), (drop(140, 48, .22), -2, 0), (air(.34, 120, 220, 1300, 500, .45), -4, 10), (cut("tent_or_tarp_whoosh", 13.16, .14), -9, 15)), .12)
def r_spin(k):
    """One turn in the air: two passes, each faster, over a rumble that climbs until the kick."""
    t = np.arange(n(.62))/RATE; hum = drive(np.sin(2*np.pi*np.cumsum(70*2**(t/.62*1.4))/RATE), 3)*(t/.62)**1.3; return fade(layers((air(.32, 130, 260, 1100, 420, .55), -4, 0), (air(.27, 131, 380, 1900, 700, .6), 0, 310), (hum, -9, 0), (cut("torch_pulled_back_and", 9.65, .60, -2, 100, 5000, .1, back=True), -5, 0)), .02, .03)
def r_launch(k):
    """The kick lets the dragon go: a crack, a boom, and the roar of a lion slowed until it is far too big."""
    roar = shape(cut("short_lion_roars", .91, .75, -5, 70, 4000, .4), [(0, .2), (.05, 1), (.5, 1), (1.6, 0)]); return room(drive(layers((crack(140, .030, 1300, 10000), 2, 0), (cut("whip_cracks", 9.00, .18, 1, 700), -1, 0), (cut("dull_explosion", .04, .5, -1), -3, 2), (drop(130, 42, .30, 5), -6, 0), (drive(roar, 2.6), 0, 12), (band(drive(roar, 6.), 700, 5000), -8, 12), (cut("lighting_of_torch", 9.01, .8, 0, 500), -6, 5)), 1.25), .18, .7)
def r_fly(k): """Runs as long as the dragon flies: 15 metres are 25 ticks. Cut it with a fade of 40 ms when it hits."""; return fade(layers((shape(cut("dragon_spits_flame", .60, 1.0, 5, 120, 5000, .3), [(0, .6), (.15, 1), (1, .8)]), 0, 0), (air(.95, 150, 300, 800, 350, .4, 1.1, .7), -7, 0)), .03, .15)
def r_hit(k): return room(drive(layers((crack(160+k, .040, 1100, 10000), 4, 0), (noise(.35, 165, 1800, 8000)*np.exp(-np.arange(n(.35))/n(.09)), -6, 6), (cut("whip_cracks", 7.14, .16, -1, 700), 0, 0), (cut("dull_explosion", .04, .8, -3, None, 5000, .6), -3, 2), (cut("big_crisp_explosions", 3.19, 1.1, 2, 90, None, .9), 0, 0), (fist(k), -4, 0), (drop(110, 36, .45, 4.5), -4, 2), (cut("small_rockslide", 4.79, .9, 0, 400), -8, 90), (cut("lighting_of_torch", 9.01, .9, -2, 300), -6, 30)), 1.3), .18, .8)
def r_execute(k): """Only on a confirmed death: one deep gong. It says 'over'."""; return room(layers((cut("gong_hit", .32, 1.9, -5, 50, 3500, 1.2), 0, 0), (drop(75, 30, .8, 3), -3, 0), (crack(170, .012), -14, 0)), .15, .8)
def r_land(k): return room(layers((cut("heavy_stone_falling_onto", 2.66, .34, -1), -2, 0), (cut("body_fall_on_dirt", 4.93, .25, -3), -3, 0), (drop(110, 42, .20), -3, 0)), .12)
def stunned(k):
    """Out on his feet: a dull knock, then two glass tones that lie too close together, so they beat, and sink."""
    t = np.arange(n(1.1))/RATE; f = 1-.10*t/1.1; wob = sum(a*np.sin(2*np.pi*np.cumsum(h*f*(1+.012*np.sin(2*np.pi*5.5*t)))/RATE) for h, a in ((740, 1.), (752, .9), (1108, .4), (1123, .35)))*np.exp(-t/.45); return room(layers((meat(0), -3, 0), (crack(180, .008), -14, 0), (fade(wob/2.6, .02, .2), -4, 40)), .2, .6)
def death(k):
    """The blow that ends it: a deep horn that sinks, with enough overtones for a laptop, and his breath going out."""
    t = np.arange(n(1.0))/RATE; f = np.cumsum(196*2**(-t*1.1))/RATE; horn = sum(a*np.sin(2*np.pi*f*h) for h, a in ((1, 1.), (1.5, .55), (2, .5), (3, .35), (4, .2)))*np.exp(-t/.42)
    return room(snap(layers((crack(190, .020, 900, 6000), -4, 0), (fist(0), 0, 0), (meat(1), -5, 2), (fade(horn/2.6, .008, .25), -3, 6), (air(.7, 191, 900, 700, 180, .1, .8, .7), -14, 60)), 3), .2, .8)
def death_knees(k): return layers((cut("fight_and_body_falls", 4.56, .30, -1), 0, 0), (cut("metal_clank_and_ring", 1.06, .12, -5), -14, 5))
def death_fall(k): return room(layers((cut("body_fall_on_dirt", 4.93, .50, -2), 0, 0), (cut("fight_and_body_falls", 16.07, .30, -2), -4, 5), (cut("metal_hits_against_metal", 3.24, .20, -5), -11, 30), (drop(90, 40, .18), -5, 0)), .12)
def hurt(k): """Someone hits him: dull, no crack and no metal, so it cannot be taken for his own blow."""; return layers((cut("padded_hits", (3.17, 6.95, 10.74)[k], .20, -1, None, 1800), 0, 0), (drop(120, 60, .10), -7, 0), (cut("tent_or_tarp_whoosh", 11.83, .10, 0), -12, 10))
def minion_hit(k): """Small: wood and cloth, little weight."""; return layers((crack(200+k, .006), -14, 0), (cut("thumps_on_large_hollow", (.54, 9.20, 14.89)[k], .11, 5+k), 0, 0), (cut("short_quick_hits", (1.37, 3.03, 5.92)[k], .12, 2), -4, 0))
def gate_hit(k): """Big, wooden, shut: the whole door answers."""; return room(layers((crack(210+k, .010, 900, 6000), -9, 0), (cut("battering_ram_hits_castle", (.39, 1.23, 7.08)[k], .60, -2), 0, 0), (cut("wooden_barrel_drop_several", (1.40, 7.03, 18.60)[k], .22, -4), -3, 2), (steel(k, -5, .12), -14, 0), (drop(95, 45, .20), -4, 0)), .15, .5)
def gold(k):
    """Coins and two small steps up. Always the same two notes: it means one thing."""
    return layers((cut("metal_clanking_coins", (1.60, 1.46, 3.01)[k], (.14, .16, .16)[k], 1, 1500), -3, 0), (ring([(1568, .7, .06), (3136, .25, .04)], .22, k), -7, 0), (ring([(2093, .8, .10), (4186, .25, .05)], .36, k), -5, 65))
def step(k): return layers((cut("footsteps_on_hard_stone", (.13, .85, 2.92, 5.05)[k], .09, -3, None, 4500), 0, 0), (cut("tent_or_tarp_whoosh", 11.17, .09, 1), -14, 0))
def clash(k): """Victory: gauntlet on gauntlet, once."""; return room(layers((crack(220, .010), -8, 0), (cut("metal_hits_against_metal", 10.44, .35, -3), 0, 0), (cut("single_large_sword_hits", 23.43, .45, -4), -7, 0), (drop(130, 50, .22), -3, 0)), .2, .7)

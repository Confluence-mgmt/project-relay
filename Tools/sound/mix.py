"""How loud and how dull a sound is, from how far away it is and whose it is. The game does the same: these few lines are the rule, sounds.toml has the numbers."""
import math, tomllib
from pathlib import Path
M = tomllib.loads((Path(__file__).parent/"sounds.toml").read_text())["mix"]


def volume(metres, mine, minion=False):
    """dB. Full near by, 6 dB down at `half`, and gone at `silent`, without a step anywhere."""
    base = 0. if mine else M["minion"] if minion else M["other_hero"]
    if metres >= M["silent"]: return -120.
    q = min(1., max(0., (metres-M["full"])/(M["silent"]-M["full"]))); h = (M["half"]-M["full"])/(M["silent"]-M["full"])
    return base + 20*math.log10(max(1e-6, (1-q)**(math.log10(db6)/math.log10(1-h))))
db6 = 10**(-6/20)


def dull(metres):
    a, b = M["dull"]; q = min(1., max(0., (metres-M["full"])/(M["silent"]-M["full"]))); return round(a*(b/a)**q)

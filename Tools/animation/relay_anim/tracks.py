"""Keys to curves. A key says how a move arrives and how it leaves, which is what makes a punch snap:
  soft  the curve levels out here (a pose the eye should read)      fast  full speed through this key (a fist landing)
  a number does the same by degree: 0 is level, 1 is straight, up to 3."""
import numpy as np

SPEED = dict(soft=None, level=0., fast=2.0, line=1.)


def curve(keys, period=None):
    """keys: list of (t, value array, arrive, leave) sorted by t. Returns f(t)."""
    T = np.array([k[0] for k in keys], float); V = np.array([np.atleast_1d(k[1]) for k in keys], float); n = len(T)
    if n == 1: return lambda t: V[0]
    S = (V[1:] - V[:-1]) / (T[1:] - T[:-1])[:, None]
    def between(a, b, wa, wb):   # level at every turn, never beyond the authored poses
        return np.where(a * b <= 0, 0, (wa + wb) * a * b / np.where(a * b <= 0, 1, wa * b + wb * a))
    tin, tout = np.zeros_like(V), np.zeros_like(V)
    for i in range(n):
        before = S[i-1] if i else (S[-1] if period else None); after = S[i] if i < n-1 else (S[0] if period else None)
        soft = np.zeros(V.shape[1])
        if before is not None and after is not None:
            soft = between(before, after, T[i]-T[i-1] if i else T[-1]-T[-2], T[i+1]-T[i] if i < n-1 else T[1]-T[0])
        for tan, how, slope in ((tin, keys[i][2], before), (tout, keys[i][3], after)):
            how = SPEED.get(how, how); tan[i] = soft if how is None or slope is None else slope * how
    if period: tout[-1], tin[0] = tout[0], tin[-1]
    def f(t):
        if period: t = T[0] + (t - T[0]) % period
        t = min(max(t, T[0]), T[-1]); i = min(int(np.searchsorted(T, t, "right")) - 1, n - 2); i = max(i, 0)
        d = T[i+1] - T[i]; u = (t - T[i]) / d
        return ((1+2*u)*(1-u)**2)*V[i] + (u*(1-u)**2*d)*tout[i] + (u*u*(3-2*u))*V[i+1] + (u*u*(u-1)*d)*tin[i+1]
    return f


def table(points):
    """A soft curve through (t, value) pairs."""
    f = curve([(t, y, "soft", "soft") for t, y in points]); return lambda t: float(f(t)[0])

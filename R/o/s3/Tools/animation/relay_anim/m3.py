"""Small vector maths. Matrices are 3x3 numpy arrays, angles are degrees, space is x right, y forward, z up."""
import numpy as np

UP, FWD = np.array([0., 0., 1.]), np.array([0., 1., 0.])
def v(*a): return np.array(a, float)
def unit(a):
    n = np.linalg.norm(a)
    return a / n if n > 1e-9 else a * 0
def axis(ax, deg):
    x, y, z = ax; c, s = np.cos(np.radians(deg)), np.sin(np.radians(deg)); C = 1 - c
    return np.array([[c+x*x*C, x*y*C-z*s, x*z*C+y*s], [y*x*C+z*s, c+y*y*C, y*z*C-x*s], [z*x*C-y*s, z*y*C+x*s, c+z*z*C]])
def ypr(yaw, pitch, roll):
    """yaw + turns left seen from above, pitch + leans forward, roll + leans right."""
    return axis((0, 0, 1), yaw) @ axis((1, 0, 0), -pitch) @ axis((0, 1, 0), roll)
def quat(m):
    """w, x, y, z of a rotation matrix."""
    t = np.trace(m)
    if t > 0:
        s = np.sqrt(t + 1) * 2
        q = [s / 4, (m[2, 1]-m[1, 2])/s, (m[0, 2]-m[2, 0])/s, (m[1, 0]-m[0, 1])/s]
    else:
        i = int(np.argmax(np.diag(m))); j, k = (i+1) % 3, (i+2) % 3
        s = np.sqrt(max(1e-12, 1 + m[i, i] - m[j, j] - m[k, k])) * 2
        q = [0., 0., 0., 0.]; q[0] = (m[k, j]-m[j, k])/s; q[i+1] = s/4; q[j+1] = (m[j, i]+m[i, j])/s; q[k+1] = (m[k, i]+m[i, k])/s
    q = np.array(q); return q / np.linalg.norm(q)
def rot(q):
    w, x, y, z = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-w*z), 2*(x*z+w*y)], [2*(x*y+w*z), 1-2*(x*x+z*z), 2*(y*z-w*x)],
                     [2*(x*z-w*y), 2*(y*z+w*x), 1-2*(x*x+y*y)]])
def slerp(a, b, t):
    qa, qb = quat(a), quat(b); d = float(qa @ qb)
    if d < 0: qb, d = -qb, -d
    if d > .9995: q = qa + (qb - qa) * t
    else:
        th = np.arccos(d); q = (np.sin((1-t)*th)*qa + np.sin(t*th)*qb) / np.sin(th)
    return rot(q / np.linalg.norm(q))
def angle(m): return float(np.degrees(np.arccos(np.clip((np.trace(m) - 1) / 2, -1, 1))))
def smooth(a, b, x):
    x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)

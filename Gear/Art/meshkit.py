"""Small mesh helpers shared by build_glasses.py and build_clipboard.py. Unity space: x right, y up, z forward."""
import math


def px(x0, y0, x1, y1):
    """A pixel rect of gear_atlas.png's 512-unit layout (y down) as a uv rect (y up)."""
    return (x0 / 512, 1 - y1 / 512, x1 / 512, 1 - y0 / 512)


class M:
    def __init__(s): s.v = []; s.n = []; s.uv = []; s.t = []
    def vert(s, p, n, uv):
        l = math.sqrt(sum(c * c for c in n)) or 1; s.v.append(p); s.n.append([c / l for c in n]); s.uv.append(uv); return len(s.v) - 1
    def tri(s, a, b, c):
        A, B, C = s.v[a], s.v[b], s.v[c]; u = [B[i] - A[i] for i in range(3)]; w = [C[i] - A[i] for i in range(3)]
        cr = (u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0])
        nn = [s.n[a][i] + s.n[b][i] + s.n[c][i] for i in range(3)]
        # Unity: clockwise seen from outside, i.e. the left-handed cross product points outwards
        s.t += [a, b, c] if sum(cr[i] * nn[i] for i in range(3)) > 0 else [a, c, b]
    def quad(s, a, b, c, d): s.tri(a, b, c); s.tri(a, c, d)
    def grid(s, rows, closed_u=False):
        for A, B in zip(rows, rows[1:]):
            m = len(A)
            for j in range(m if closed_u else m - 1): s.quad(A[j], A[(j + 1) % m], B[(j + 1) % m], B[j])


def uvin(r, u, v): return (r[0] + (r[2] - r[0]) * u, r[1] + (r[3] - r[1]) * v)
def sub(a, b): return [a[i] - b[i] for i in range(3)]
def cross(a, b): return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]
def unit(a): l = math.sqrt(sum(c * c for c in a)) or 1; return [c / l for c in a]


def tube(m, pts, half_w, half_h, rect, up=(0, 1, 0), caps=True):
    """Rounded bar along a path; half sizes may be functions of 0..1 along it."""
    rows = []; N = len(pts)
    for i, p in enumerate(pts):
        d = unit(sub(pts[min(i + 1, N - 1)], pts[max(i - 1, 0)])); sd = unit(cross(up, d)); u2 = unit(cross(d, sd)); t = i / (N - 1)
        a = half_w(t) if callable(half_w) else half_w; b = half_h(t) if callable(half_h) else half_h; row = []
        for q in range(8):
            g = math.pi / 8 + q * math.pi / 4; cx = math.copysign(abs(math.cos(g)) ** .6, math.cos(g)); cy = math.copysign(abs(math.sin(g)) ** .6, math.sin(g))
            row.append(m.vert([p[j] + sd[j] * a * cx + u2[j] * b * cy for j in range(3)], [sd[j] * cx / a + u2[j] * cy / b for j in range(3)], uvin(rect, q / 8, t)))
        rows.append(row)
        if caps and i in (0, N - 1):
            s = -1 if i == 0 else 1; cap = [m.vert(m.v[r], [c * s for c in d], m.uv[r]) for r in row]
            for q in range(1, 7): m.tri(cap[0], cap[q], cap[q + 1])
    m.grid(rows, True)

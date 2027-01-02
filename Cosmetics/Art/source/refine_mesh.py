"""Splits the long edges of the coat's skirt so the cloth bends as finely as the pockets on it.

The game skins single points: over one large flat cloth triangle a small pocket panel takes another shape when a leg
bends, and the cloth comes through the pocket. build_coat.py calls refine(); running this file refines mesh.json in place
(nothing happens the second time).
"""
import json, math, os, sys

MAX_EDGE, TOP = 0.03, 1.05   # metres; only below TOP (the skirt and the hips)


def refine(d, max_edge=MAX_EDGE, top=TOP):
    three = lambda k: [d[k][i:i + 3] for i in range(0, len(d[k]), 3)]
    P, N, A, AN = three("positions"), three("normals"), three("anchors"), three("anchorNormals")
    U = [d["uvs"][i:i + 2] for i in range(0, len(d["uvs"]), 2)]
    I, T = list(d["anchorIndex"]), three("triangles")
    key = lambda p: tuple(round(c, 4) for c in p)
    anchors = {(key(a), tuple(round(c, 3) for c in n)): i for i, (a, n) in enumerate(zip(A, AN))}
    mid = lambda a, b: [(x + y) / 2 for x, y in zip(a, b)]
    def unit(v): l = math.sqrt(sum(c * c for c in v)) or 1; return [round(c / l, 3) for c in v]
    # decided by position, so both sides of a texture seam split alike and no gap opens
    long_ = lambda i, j: P[i][1] < top and P[j][1] < top and math.dist(P[i], P[j]) > max_edge
    for _ in range(8):
        made, out, split = {}, [], False
        def half(i, j):
            k = (min(i, j), max(i, j))
            if k not in made:
                a, n = [round(c, 4) for c in mid(A[I[i]], A[I[j]])], unit(mid(AN[I[i]], AN[I[j]]))
                ak = (key(a), tuple(n))
                if ak not in anchors: anchors[ak] = len(A); A.append(a); AN.append(n)
                made[k] = len(P)
                P.append([round(c, 4) for c in mid(P[i], P[j])]); N.append(unit(mid(N[i], N[j]))); U.append([round(c, 5) for c in mid(U[i], U[j])]); I.append(anchors[ak])
            return made[k]
        for t in T:
            m = [long_(t[e], t[(e + 1) % 3]) for e in range(3)]; n = sum(m)
            if n == 0: out.append(t); continue
            split = True
            if n == 3:
                a, b, c = t; x, y, z = half(a, b), half(b, c), half(c, a); out += [[a, x, z], [x, b, y], [z, y, c], [x, y, z]]
            elif n == 1:
                e = m.index(True); a, b, c = t[e], t[(e + 1) % 3], t[(e + 2) % 3]; x = half(a, b); out += [[a, x, c], [x, b, c]]
            else:
                e = (m.index(False) + 1) % 3; a, b, c = t[e], t[(e + 1) % 3], t[(e + 2) % 3]; x, y = half(a, b), half(b, c); out += [[a, x, c], [x, y, c], [x, b, y]]
        T = out
        if not split: break
    flat = lambda r: [c for v in r for c in v]
    return {"positions": flat(P), "normals": flat(N), "uvs": flat(U), "triangles": flat(T), "anchorIndex": I, "anchors": flat(A), "anchorNormals": flat(AN)}



def hide_covered(d, margin=0.006):
    """Puts the cloth that lies wholly under a hip pocket last and sets "shown" to the number of triangles before it.

    Nobody sees that cloth, so the game does not draw it and it cannot come through; the fit still uses it.
    """
    P = [d["positions"][i:i + 3] for i in range(0, len(d["positions"]), 3)]
    A = [d["anchors"][i:i + 3] for i in range(0, len(d["anchors"]), 3)]; I = d["anchorIndex"]
    T = [d["triangles"][i:i + 3] for i in range(0, len(d["triangles"]), 3)]
    on = [math.dist(p, A[i]) < 2e-4 for p, i in zip(P, I)]
    hip = lambda p: .74 < p[1] < .93 and abs(p[0]) > .06 and p[2] > .03
    panels = [[P[i] for i in t] for t in T if all(hip(P[i]) for i in t) and all(math.dist(P[i], A[I[i]]) > .004 for i in t)]
    def under(x, y, z):
        for a, b, c in panels:
            det = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(det) < 1e-9: continue
            u = ((b[1] - c[1]) * (x - c[0]) + (c[0] - b[0]) * (y - c[1])) / det; v = ((c[1] - a[1]) * (x - c[0]) + (a[0] - c[0]) * (y - c[1])) / det
            if u >= 0 and v >= 0 and u + v <= 1 and -.002 < u * a[2] + v * b[2] + (1 - u - v) * c[2] - z < .03: return True
        return False
    ok = {}
    def covered(i):
        k = tuple(P[i])
        if k not in ok: x, y, z = P[i]; ok[k] = hip(P[i]) and all(under(x + dx, y + dy, z) for dx, dy in ((0, 0), (margin, 0), (-margin, 0), (0, margin), (0, -margin)))
        return ok[k]
    hidden = [all(on[i] for i in t) and all(covered(i) for i in t) for t in T]
    order = [t for t, h in zip(T, hidden) if not h] + [t for t, h in zip(T, hidden) if h]
    return dict(d, triangles=[i for t in order for i in t], shown=len(T) - sum(hidden))


if __name__ == "__main__":
    f = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "mesh.json")
    d = json.load(open(f)); r = hide_covered(refine(d))
    json.dump(r, open(sys.argv[2] if len(sys.argv) > 2 else f, "w"), separators=(',', ':'))
    print("coat: %d hidden under the pockets; triangles %d -> %d, points %d -> %d" % (len(r["triangles"]) // 3 - r["shown"], len(d["triangles"]) // 3, len(r["triangles"]) // 3, len(d["anchorIndex"]), len(r["anchorIndex"])))

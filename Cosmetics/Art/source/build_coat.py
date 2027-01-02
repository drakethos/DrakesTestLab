# Builds the lab coat (mesh + atlas) around the Valheim player body and writes what TestLab embeds.
#   blender-5.3 -b LabCoat.blend -P build_coat.py -- --out <Cosmetics/Art> [--previews <folder>] [--fast]
# LabCoat.blend only supplies the body ("Visual.body_0", exported from the Player prefab); it is never saved.
# Space: Blender X = Unity X, Blender Y = Unity Z (front of the character = +Y), Blender Z = Unity Y (up).
#
# How: a loose shell is grown off the skin (torso + arms) and merged with a flared skirt, folds are pushed into it, it is
# reduced to game size and the openings (neck, V, front slit, back vent, hem, wrists) are cut with clean edges. Collar,
# lapels, pockets, placket and buttons are strips laid on that shell. Each vertex remembers the shell point it hangs on
# (its anchor), so the game fits and skins a pocket exactly like the cloth under it. Seams are painted from 3D positions
# and the shading (ambient occlusion) is baked into the atlas.
import bpy, bmesh, json, math, os, sys, time
T0 = time.time()
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
def opt(name, default=None): return argv[argv.index(name) + 1] if name in argv else default
OUT = os.path.abspath(opt("--out", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")))
PREV = opt("--previews")
FAST = "--fast" in argv
SIZE = 1024

# ---------------- cut lines ----------------
HEM = 0.60                 # mid-thigh: long enough to be a coat, above the knee so a stride does not tear it
V_BOTTOM = 1.27            # top button
V_X, V_TOP = 0.088, 1.60   # half-width of the opening where it meets the neck
LAST_BUTTON = 0.955
BUTTONS = (1.245, 1.15, 1.055, 0.96)
WRIST = Vector((0.535, -0.05, 1.045)); ARM = Vector((0.55, 0.0, -0.835)).normalized()
NECK_C, NECK_R = (0.0, -0.036), (0.103, 0.121)
SHELL_TRIS = 2200 if FAST else 5200

sc = bpy.context.scene
body = bpy.data.objects["Visual.body_0"]
for o in list(bpy.data.objects):
    if o not in (body, bpy.data.objects.get("Visual.body_1")): bpy.data.objects.remove(o)
col = sc.collection


def link(me, name):
    ob = bpy.data.objects.new(name, me); col.objects.link(ob); return ob


def apply(ob, kind, **kw):
    m = ob.modifiers.new("m", kind)
    for k, v in kw.items(): setattr(m, k, v)
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); ob.modifiers.clear(); ob.data = me


def smooth(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


# ---------------- shell: grown skin + skirt ----------------
bm = bmesh.new(); bm.from_mesh(body.data); bm.transform(body.matrix_world)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0015)
bm.normal_update()
for v in bm.verts:
    arm = smooth(0.22, 0.30, abs(v.co.x)); chest = smooth(1.0, 1.3, v.co.z)
    v.co += v.normal * (0.019 + 0.007 * arm + 0.003 * (1 - chest))
# skirt: stacked ellipses from the waist to below the hem, a closed solid
NS = 72; rings = []
for z in np.linspace(1.12, HEM - 0.06, 26):
    t = min(1.0, max(0.0, (1.12 - z) / (1.12 - HEM)))
    rx = 0.196 + 0.085 * t ** 0.85; ry = 0.158 + 0.075 * t ** 0.85; cy = -0.006 - 0.012 * t
    rings.append([bm.verts.new((rx * math.sin(a), cy + ry * math.cos(a), z)) for a in np.linspace(0, 2 * math.pi, NS, endpoint=False)])
for a, b in zip(rings, rings[1:]):
    for j in range(NS): bm.faces.new((a[j], b[j], b[(j + 1) % NS], a[(j + 1) % NS]))
bm.faces.new(rings[0]); bm.faces.new(rings[-1][::-1])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("shell"); bm.to_mesh(me); bm.free()
shell = link(me, "Shell")
apply(shell, 'REMESH', mode='VOXEL', voxel_size=0.007)
# keep the outside only
bm = bmesh.new(); bm.from_mesh(shell.data); seen = set(); parts = []
for v in bm.verts:
    if v in seen: continue
    stack = [v]; seen.add(v); comp = []
    while stack:
        q = stack.pop(); comp.append(q)
        for e in q.link_edges:
            w = e.other_vert(q)
            if w not in seen: seen.add(w); stack.append(w)
    parts.append(comp)
parts.sort(key=len, reverse=True); print("components", [len(p) for p in parts[:5]])
bmesh.ops.delete(bm, geom=[v for p in parts[1:] for v in p], context='VERTS')
bm.to_mesh(shell.data); bm.free()
apply(shell, 'SMOOTH', factor=0.5, iterations=14)

# folds
bm = bmesh.new(); bm.from_mesh(shell.data); bm.normal_update()
elbow = Vector((0.385, -0.06, 1.29))
for v in bm.verts:
    x, y, z = v.co; phi = math.atan2(x, y + 0.01); d = 0.0
    k = smooth(0.98, HEM, z)
    d += k * (0.0085 * math.sin(7 * phi + 1.3 * math.sin(2 * phi) + 2.0 * z) + 0.004 * math.sin(13 * phi + 4 * z + 1)) * (1 - smooth(0.30, 0.34, abs(x)))
    ax = abs(x); p = Vector((ax, y, z)); s = (p - elbow).dot(ARM); q = p - elbow - ARM * s
    if ax > 0.25:                                        # sleeve creases: rings that lean, strongest inside the elbow
        lean = q.x * 0.8 + q.y * 0.9
        amp = 0.0052 * math.exp(-(s / 0.075) ** 2) + 0.0032 * math.exp(-((s - 0.19) / 0.05) ** 2)
        d += amp * math.sin((s + lean) * 2 * math.pi / 0.047 + (0.6 if x > 0 else 1.9))
    t = smooth(0.19, 0.24, ax) * (1 - smooth(0.30, 0.36, ax))   # pull lines from the armpit
    d += 0.0035 * t * math.sin((z * 0.8 + ax * 0.9 + y * 0.3) * 2 * math.pi / 0.055)
    b = math.exp(-((z - 1.12) / 0.06) ** 2) * (1 - smooth(0.2, 0.25, ax))
    d += 0.0028 * b * math.sin(z * 2 * math.pi / 0.05 + 2.2 * math.sin(phi * 2))
    v.co += v.normal * d
bm.to_mesh(shell.data); bm.free()
HI = shell.data.copy()
hb = bmesh.new(); hb.from_mesh(HI); hb.normal_update(); hb.verts.ensure_lookup_table(); hb.faces.ensure_lookup_table()
HITREE = BVHTree.FromBMesh(hb)


def hi_normal(p):
    loc, n, i, _ = HITREE.find_nearest(p)
    f = hb.faces[i]; acc = Vector()
    for v in f.verts: acc += v.normal / ((v.co - loc).length + 1e-4)
    return acc.normalized()


n = len(shell.data.polygons) * 2
apply(shell, 'DECIMATE', ratio=SHELL_TRIS / n)

# ---------------- cuts ----------------
MC = bpy.data.materials.new("cutter"); MS = bpy.data.materials.new("shell")
shell.data.materials.clear(); shell.data.materials.append(MS)


def prism(points, axis, lo, hi, name):
    """Closed prism: 2D points extruded along an axis ('y': points are x,z; 'z': points are x,y)."""
    b = bmesh.new(); A = []; B = []
    for u, w in points:
        A.append(b.verts.new((u, lo, w) if axis == 'y' else (u, w, lo))); B.append(b.verts.new((u, hi, w) if axis == 'y' else (u, w, hi)))
    b.faces.new(A); b.faces.new(B[::-1])
    for i in range(len(A)): b.faces.new((A[i], B[i], B[(i + 1) % len(A)], A[(i + 1) % len(A)]))
    bmesh.ops.recalc_face_normals(b, faces=b.faces); m = bpy.data.meshes.new(name); b.to_mesh(m); b.free()
    m.materials.append(MC); return link(m, name)


def half_space(origin, normal, name, size=2.0):
    b = bmesh.new(); bmesh.ops.create_cube(b, size=size); m = bpy.data.meshes.new(name); b.to_mesh(m); b.free(); m.materials.append(MC)
    ob = link(m, name); q = Vector(normal).to_track_quat('Z', 'Y'); ob.rotation_mode = 'QUATERNION'; ob.rotation_quaternion = q
    ob.location = Vector(origin) + Vector(normal).normalized() * size / 2; return ob


cutters = [
    half_space((0, 0, HEM), (0, 0, -1), "hem"),
    half_space(WRIST, ARM, "wr", 0.36), half_space((-WRIST.x, WRIST.y, WRIST.z), (-ARM.x, ARM.y, ARM.z), "wl", 0.36),
    prism([(NECK_C[0] + NECK_R[0] * math.sin(a), NECK_C[1] + NECK_R[1] * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)], 'z', 1.45, 2.2, "neck"),
    prism([(-0.0006, V_BOTTOM - 0.002), (0.0006, V_BOTTOM - 0.002), (V_X, V_TOP), (V_X, 2.0), (-V_X, 2.0), (-V_X, V_TOP)], 'y', 0.0, 1.0, "v"),
    prism([(-0.0006, LAST_BUTTON - 0.03), (0.0006, LAST_BUTTON - 0.03), (0.020, HEM - 0.1), (-0.020, HEM - 0.1)], 'y', 0.0, 1.0, "slit"),
    prism([(-0.0006, 0.80), (0.0006, 0.80), (0.009, HEM - 0.1), (-0.009, HEM - 0.1)], 'y', -1.0, 0.0, "vent"),
]
for c in cutters:
    apply(shell, 'BOOLEAN', operation='DIFFERENCE', solver='EXACT', object=c, material_mode='TRANSFER'); bpy.data.objects.remove(c)
bm = bmesh.new(); bm.from_mesh(shell.data)
cut = {i for i, m in enumerate(shell.data.materials) if m and m.name.startswith("cutter")}
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in cut], context='FACES')
# what the cuts orphaned (head, hands, legs): keep the largest piece
left = set(bm.verts); best = []
while left:
    v = left.pop(); st = [v]; comp = [v]
    while st:
        for e in st.pop().link_edges:
            for w in e.verts:
                if w in left: left.discard(w); st.append(w); comp.append(w)
    if len(comp) > len(best): best = comp
bs = set(best); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in bs], context='VERTS')
bmesh.ops.triangulate(bm, faces=bm.faces)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0022)
bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=0.001)
bmesh.ops.triangulate(bm, faces=bm.faces)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
if sum(f.normal.dot(hi_normal(f.calc_center_median())) for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
bm.normal_update()
TREE = BVHTree.FromBMesh(bm)
print("shell tris", len(bm.faces), "%.0fs" % (time.time() - T0))

# ---------------- collect: positions, normals, part, anchor ----------------
V = []; F = []            # V: (pos, normal, anchorPos, anchorNormal); F: (ids, part)
SHELL, LAPEL, COLLAR, POCKET, BUTTON, PEN_A, PEN_B, RIM, PLACKET = range(9)


def add(p, nrm, anchor=None):
    if anchor is None:
        loc = TREE.find_nearest(p)[0]; anchor = (loc, hi_normal(loc))
    V.append((Vector(p), Vector(nrm).normalized(), Vector(anchor[0]), Vector(anchor[1]))); return len(V) - 1


ids = {}
for v in bm.verts:
    nn = hi_normal(v.co); ids[v] = add(v.co, nn, (v.co.copy(), nn))
for f in bm.faces: F.append((tuple(ids[v] for v in f.verts), SHELL))
# cloth thickness: every open edge turns 6 mm inwards
for e in bm.edges:
    if len(e.link_faces) != 1: continue
    f = e.link_faces[0]; l = next(l for l in f.loops if l.edge == e); a, b = l.vert, l.link_loop_next.vert
    na, nb = V[ids[a]][1], V[ids[b]][1]; out = (b.co - a.co).cross(f.normal).normalized()
    q = [add(a.co, out, (a.co, na)), add(b.co, out, (b.co, nb)), add(b.co - nb * 0.006, out, (b.co, nb)), add(a.co - na * 0.006, out, (a.co, na))]
    F.append(((q[1], q[0], q[3], q[2]), RIM))


def on_front(x, z, off=0.0):
    """Point on the shell straight in front of (x, z), lifted by off."""
    loc, *_ = TREE.ray_cast(Vector((x, 1.0, z)), Vector((0, -1, 0)))
    if loc is None or loc.y < -0.02: loc = TREE.find_nearest(Vector((x, 0.13, z)))[0]
    return loc + hi_normal(loc) * off, loc


def panel(P, part, border=True):
    """Grid of lifted points P[row][col] = (pos, anchorPos); adds side walls down to the shell so it has thickness."""
    nr, nc = len(P), len(P[0]); g = [[None] * nc for _ in range(nr)]
    ref = P[nr // 2][nc // 2]; flip = None
    for r in range(nr):
        for c in range(nc):
            p = P[r][c][0]
            du = P[r][min(c + 1, nc - 1)][0] - P[r][max(c - 1, 0)][0]; dv = P[min(r + 1, nr - 1)][c][0] - P[max(r - 1, 0)][c][0]
            nn = du.cross(dv)
            nn = nn.normalized() if nn.length > 1e-9 else hi_normal(p)
            if flip is None:
                m = P[nr // 2]; k = nc // 2
                t = (P[nr // 2][min(k + 1, nc - 1)][0] - P[nr // 2][k - 1][0]).cross(P[min(nr // 2 + 1, nr - 1)][k][0] - P[nr // 2 - 1][k][0])
                flip = -1 if t.dot(P[nr // 2][k][2] if len(P[0][0]) > 2 else hi_normal(ref[0])) < 0 else 1
            a = P[r][c][1]; g[r][c] = add(p, nn * flip, (a, hi_normal(a)))
    def quad(a, b, c, d): F.append(((a, b, c, d) if flip > 0 else (d, c, b, a), part))
    for r in range(nr - 1):
        for c in range(nc - 1): quad(g[r][c], g[r][c + 1], g[r + 1][c + 1], g[r + 1][c])
    if not border: return
    loop = [(0, c) for c in range(nc)] + [(r, nc - 1) for r in range(1, nr)] + [(nr - 1, c) for c in range(nc - 2, -1, -1)] + [(r, 0) for r in range(nr - 2, 0, -1)]
    mid = sum((P[r][c][0] for r, c in loop), Vector()) / len(loop)
    for (r0, c0), (r1, c1) in zip(loop, loop[1:] + loop[:1]):
        A, B = P[r0][c0], P[r1][c1]
        if (A[0] - B[0]).length < 1e-6: continue
        nA = V[g[r0][c0]][1]; nB = V[g[r1][c1]][1]; out = (B[0] - A[0]).cross(nA) * flip
        an = lambda X: (X[1], hi_normal(X[1]))
        lo = lambda X, m: X[0] - m * min(0.012, max(0.002, (X[0] - X[1]).dot(m) + 0.001)) if (X[0] - X[1]).length < 0.03 else X[0] - m * 0.004
        q = [add(A[0], out, an(A)), add(B[0], out, an(B)), add(lo(B, nB), out, an(B)), add(lo(A, nA), out, an(A))]
        F.append(((q[1], q[0], q[3], q[2]) if flip > 0 else (q[0], q[1], q[2], q[3]), RIM))


# lapels: from the top button up the V, widening to a point under the collar notch
def v_edge(z): return max(0.0, V_X * (z - V_BOTTOM) / (V_TOP - V_BOTTOM))
NOTCH = 1.505
for s in (-1, 1):
    rows = []
    for b in np.linspace(0, 1, 13):
        z0 = V_BOTTOM + 0.004 + (NOTCH - V_BOTTOM) * b; w = 0.010 + 0.082 * b ** 0.8; row = []
        for a in np.linspace(0, 1, 6):
            x = v_edge(z0) - 0.003 + w * a; z = z0 + 0.030 * a * b ** 2
            p, an = on_front(s * x, z, 0.0055 + 0.0045 * math.sin(math.pi * min(1, a * 1.0)) + (0.004 * (1 - a)))
            row.append((p, an))
        rows.append(row)
    panel(rows, LAPEL)

# collar: starts above the notch, runs up the V edge, round the back of the neck and down the other side; stands, then folds down
half = []
for z in np.linspace(NOTCH + 0.022, 1.575, 4): half.append((v_edge(z) - 0.002, z, None))
a0 = math.atan2(V_X / NECK_R[0], 1) + 0.12
path = []
for x, z, _ in half: path.append(('v', x, z))
for a in np.linspace(math.radians(62), math.pi, 13): path.append(('n', a, 0))
full = [(k, u, w, 1) for k, u, w in path] + [(k, u, w, -1) for k, u, w in path[-2::-1]]
N = len(full); rows = []
for i, (k, u, w, s) in enumerate(full):
    t = min(i, N - 1 - i)                               # 0 at the tips
    stand = 0.020 * smooth(3, 9, t); fall = 0.050 + 0.004 * smooth(4, 12, t) + 0.006 * (1 - smooth(0, 2, t))
    if k == 'v':
        p0, an = on_front(s * u, w, 0.007); outw = Vector((s * 0.95, 0, 0.16)).normalized()
    else:
        d = Vector((s * math.sin(u) * NECK_R[0], math.cos(u) * NECK_R[1], 0))
        o = Vector((d.x * 1.02, NECK_C[1] + d.y * 1.02, 2.0)); loc, *_ = TREE.ray_cast(o, Vector((0, 0, -1)))
        if loc is None: loc = TREE.find_nearest(Vector((o.x, o.y, 1.62)))[0]
        p0, an = loc + Vector((0, 0, 0.002)), loc; outw = Vector((d.x / NECK_R[0] ** 2, d.y / NECK_R[1] ** 2, 0)).normalized()
    row = []
    base = p0 + outw * 0.001
    if stand > 0.004: row_pts = [base, base + Vector((0, 0, stand * 0.6)) + outw * 0.000, base + Vector((0, 0, stand)) + outw * 0.004]
    else: row_pts = [base, base + outw * 0.004, base + outw * 0.008]
    top = row_pts[-1]
    for f in (0.12, 0.4, 0.7, 1.0):
        q = top + outw * (fall * f) + Vector((0, 0, 0.0015 * math.sin(math.pi * f)))
        if k == 'v':
            qq, aa = on_front(q.x, q.z, 0.0085 - 0.002 * f)
        else:
            q.z -= (0.006 + stand) * f ** 1.4
            loc, nn, *_ = TREE.find_nearest(q); hn = hi_normal(loc); h = (q - loc).dot(hn); lift = 0.0085 - 0.003 * f
            qq = loc + hn * (min(h, lift + stand * (1 - f) ** 2) if h > lift else lift); aa = loc
        row_pts.append(qq)
    for j, q in enumerate(row_pts):
        loc = TREE.find_nearest(q)[0]; row.append((q, an if j < 3 else loc))
    rows.append(row)
panel(rows, COLLAR)


def patch(cx, cz, w, h, s, part, off=0.0065, nu=5, nv=5, taper=0.0, point=0.0):
    rows = []
    for b in np.linspace(0, 1, nv):
        row = []
        for a in np.linspace(-1, 1, nu):
            x = cx + a * w / 2 * (1 - taper * b); z = cz + h / 2 - h * b - point * (1 - abs(a)) * b ** 3
            p, an = on_front(s * x, z, off); row.append((p, an))
        rows.append(row)
    panel(rows, part)


patch(0.118, 1.355, 0.092, 0.105, -1, POCKET, point=0.010)               # breast pocket (wearer's left)
for s in (-1, 1): patch(0.135, 0.835, 0.128, 0.150, s, POCKET, off=0.0075, nu=6, nv=6, point=0.0)
for s in (-1, 1): patch(0.135, 0.912, 0.136, 0.026, s, POCKET, off=0.0125, nu=6, nv=3)      # pocket welts
# pens in the breast pocket
for k, (px, part) in enumerate(((0.098, PEN_A), (0.114, PEN_B))):
    c, an = on_front(-px, 1.412, 0.008); up = Vector((0, 0, 1)); n0 = hi_normal(an); side = up.cross(n0).normalized(); up = n0.cross(side)
    ringsP = []
    for h in (-0.022, 0.016, 0.019):
        r = 0.0045 if h < 0.018 else 0.0025
        ringsP.append([add(c + up * h + side * (r * math.cos(t)) + n0 * (r * math.sin(t)), side * math.cos(t) + n0 * math.sin(t), (an, n0)) for t in np.linspace(0, 2 * math.pi, 6, endpoint=False)])
    for A, B in zip(ringsP, ringsP[1:]):
        for j in range(6): F.append(((B[j], B[(j + 1) % 6], A[(j + 1) % 6], A[j]), part))
    F.append((tuple(ringsP[-1][::-1]), part))
# placket (the overlapping front edge) and buttons
rows = []
for z in np.linspace(V_BOTTOM + 0.006, LAST_BUTTON - 0.030, 12):
    rows.append([on_front(x, z, 0.0045) for x in (-0.019, 0.0, 0.019)])
panel(rows, PLACKET)
for z in BUTTONS:
    c, an = on_front(0.0, z, 0.0048); n0 = hi_normal(an); sx = Vector((0, 0, 1)).cross(n0).normalized(); sz = n0.cross(sx)
    prof = ((0.0125, 0.0), (0.0125, 0.0035), (0.0095, 0.005), (0.0085, 0.0038)); prev = None
    for r, h in prof:
        ring = [add(c + sx * r * math.cos(t) + sz * r * math.sin(t) + n0 * h, (sx * math.cos(t) + sz * math.sin(t)) * (0.8 if h < 0.004 else 0.3) + n0, (an, n0)) for t in np.linspace(0, 2 * math.pi, 10, endpoint=False)]
        if prev:
            for j in range(10): F.append(((prev[j], prev[(j + 1) % 10], ring[(j + 1) % 10], ring[j]), BUTTON))
        prev = ring
    F.append((tuple(prev), BUTTON))

# ---------------- object, uv ----------------
me = bpy.data.meshes.new("LabCoat"); me.from_pydata([v[0][:] for v in V], [], [f[0] for f in F]); me.update()
attr = me.attributes.new("part", 'INT', 'FACE'); attr.data.foreach_set("value", [f[1] for f in F])
for p in me.polygons: p.use_smooth = True
coat = link(me, "LabCoat")
me.normals_split_custom_set_from_vertices([v[1][:] for v in V])
bpy.context.view_layer.objects.active = coat
for o in bpy.data.objects: o.select_set(o == coat)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.004, area_weight=0.3)
bpy.ops.object.mode_set(mode='OBJECT')
me = coat.data

# ---------------- texture: 3D position / part per texel ----------------
me.calc_loop_triangles(); uvd = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uvd); uvd = uvd.reshape(-1, 2)
part = np.zeros(len(me.polygons), int); me.attributes["part"].data.foreach_get("value", part)
co = np.array([v.co[:] for v in me.vertices])
pos = np.full((SIZE, SIZE, 3), np.nan, np.float32); pid = np.full((SIZE, SIZE), -1, int); edge = np.full((SIZE, SIZE), 1.0, np.float32)
for lt in me.loop_triangles:
    t = uvd[list(lt.loops)] * SIZE; x0, y0 = np.maximum(np.floor(t.min(0)).astype(int) - 2, 0); x1, y1 = np.minimum(np.ceil(t.max(0)).astype(int) + 2, SIZE - 1)
    yy, xx = np.mgrid[y0:y1 + 1, x0:x1 + 1]; px, py = xx + .5, yy + .5
    den = (t[1, 1] - t[2, 1]) * (t[0, 0] - t[2, 0]) + (t[2, 0] - t[1, 0]) * (t[0, 1] - t[2, 1])
    if abs(den) < 1e-9: continue
    l1 = ((t[1, 1] - t[2, 1]) * (px - t[2, 0]) + (t[2, 0] - t[1, 0]) * (py - t[2, 1])) / den; l2 = ((t[2, 1] - t[0, 1]) * (px - t[2, 0]) + (t[0, 0] - t[2, 0]) * (py - t[2, 1])) / den; l3 = 1 - l1 - l2
    size = math.sqrt(abs(den)); eps = min(3.0, 1.6 / max(size, 0.5))
    mn = np.minimum(np.minimum(l1, l2), l3); P3 = co[list(lt.vertices)]
    ok = mn >= -eps; ins = mn >= -1e-4; sub = pid[y0:y1 + 1, x0:x1 + 1]
    use = ins | (ok & (sub < 0)); L = np.dstack([l1, l2, l3])[use]
    pos[y0:y1 + 1, x0:x1 + 1][use] = L @ P3; sub[use] = part[lt.polygon_index]
cov = pid >= 0; print("atlas use %.0f%%" % (100 * cov.mean()))

# ---------------- AO bake ----------------
sc.render.engine = 'CYCLES'; sc.cycles.samples = 12 if FAST else 32; sc.cycles.device = 'CPU'
ao = bpy.data.images.new("ao", SIZE // 2, SIZE // 2, float_buffer=True); mat = bpy.data.materials.new("LabCoat"); mat.use_nodes = True
nt = mat.node_tree; tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = ao; nt.nodes.active = tn
coat.data.materials.clear(); coat.data.materials.append(mat)
sc.world = sc.world or bpy.data.worlds.new("W"); sc.world.light_settings.distance = 0.22
shell.hide_render = True; bpy.data.objects.remove(shell)
if bpy.data.objects.get("Visual.body_1"): bpy.data.objects["Visual.body_1"].hide_render = True
for o in bpy.data.objects: o.select_set(o == coat)
bpy.ops.object.bake(type='AO', margin=4)
A = np.array(ao.pixels[:], np.float32).reshape(SIZE // 2, SIZE // 2, 4)[..., 0].repeat(2, 0).repeat(2, 1)


def blur(a, n):
    for _ in range(n): a = (np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1) + 2 * a) / 6
    return a


A = blur(A, 2)
# ---------------- paint ----------------
rng = np.random.default_rng(5); P = np.nan_to_num(pos); X, Y, Z = P[..., 0], P[..., 1], P[..., 2]; AX = np.abs(X)
def vnoise(scale, seed):
    r = np.random.default_rng(seed); g = r.normal(0, 1, (48, 48, 48)).astype(np.float32); q = P / scale + 100.0; i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f); o = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * (f[..., 2] if dz else 1 - f[..., 2])
                o = o + w * g[(i[..., 0] + dx) % 48, (i[..., 1] + dy) % 48, (i[..., 2] + dz) % 48]
    return o
yy, xx = np.mgrid[0:SIZE, 0:SIZE]
weave = ((xx // 2 + yy // 2) % 2) * 0.5 * 0.4 + rng.random((SIZE, SIZE)) * 0.6
cloth = np.array((0.735, 0.725, 0.690), np.float32)
rgb = np.ones((SIZE, SIZE, 3), np.float32) * cloth
rgb *= (0.955 + 0.05 * weave)[..., None] * (1 + 0.022 * vnoise(0.09, 1) + 0.014 * vnoise(0.03, 2))[..., None]
# a little honest wear: hem, cuffs and pocket mouths are greyer and warmer
sl = (AX - WRIST.x) * ARM.x + (Y - WRIST.y) * ARM.y + (Z - WRIST.z) * ARM.z       # 0 at the wrist, negative up the arm
sleeve = (AX > 0.27) & (Z > 1.0)
wear = np.clip(1 - (Z - HEM) / 0.07, 0, 1) * ~sleeve + np.clip(1 + sl / 0.05, 0, 1) * sleeve
wear = np.clip(wear * (0.75 + 0.35 * vnoise(0.035, 3)), 0, 1)
rgb *= 1 - wear[..., None] * np.array((0.10, 0.125, 0.17), np.float32)
height = weave * 0.25


def line(dist, mask, width=0.0016, dark=0.70, dash=None):
    """A stitched seam where |dist| (metres) is small; dash = coordinate along it for stitches."""
    m = mask & cov & (np.abs(dist) < width)
    if dash is not None: m &= (np.mod(dash, 0.0105) < 0.0068)
    rgb[m] *= dark; height[m] -= 0.9


body_ = (pid == SHELL); torso = body_ & ~sleeve
front, back = torso & (Y > -0.02), torso & (Y <= -0.02)
line(Z - HEM - 0.020, torso, dash=X + Y); line(Z - HEM - 0.0245, torso, dark=0.86)
line(sl + 0.052, body_ & sleeve, width=0.0022, dark=0.62); line(sl + 0.046, body_ & sleeve, dash=Y * 1.2 + Z)
line(sl + 0.007, body_ & sleeve, dash=Y * 1.2 + Z)
arm = AX - (0.222 + 0.022 * np.clip((Z - 1.42) / 0.16, -1, 1))                       # armhole
line(arm, body_ & (Z > 1.33), width=0.0022, dark=0.60); line(arm + 0.0065, body_ & (Z > 1.33), dash=Y + Z)
line(X, back, width=0.0018, dark=0.70); line(Y + 0.02 + 0.03 * np.clip((1.3 - Z), 0, .3), torso & (AX > 0.12) & (Z < 1.38), width=0.0018, dark=0.70)
line(Z - 1.505 + 0.02 * np.cos(X * 9), back & (AX < 0.23), width=0.002, dark=0.64); line(Z - 1.499 + 0.02 * np.cos(X * 9), back & (AX < 0.23), dash=X)   # back yoke
line(AX - 0.022, front & (Z < LAST_BUTTON - 0.03), dash=Z)                       # open front edge
# pockets: double stitch just inside the border
bp = pid == POCKET; cx, cz, w, h = 0.118, 1.355, 0.092, 0.105; brst = bp & (Z > 1.2)
line(np.abs(AX - cx) - (w / 2 - 0.005), brst, dash=Z); line(Z - (cz + h / 2 - 0.016), brst, dash=X); line(Z - (cz - h / 2 - 0.010 * (1 - np.abs(AX - cx) / (w / 2)) + 0.006), brst, dash=X)
hip = bp & (Z < 1.2); line(np.abs(AX - 0.135) - 0.059, hip & (Z < 0.897), dash=Z); line(Z - 0.7655, hip, dash=X); line(Z - 0.9035, hip, dash=X)
line(AX - 0.0145, pid == PLACKET, dash=Z)
rgb[(pid == PLACKET)] *= 1.02
lz = (pid == LAPEL); u = AX - np.clip(V_X * (Z - V_BOTTOM) / (V_TOP - V_BOTTOM), 0, 1); wl = 0.010 + 0.082 * np.clip((Z - V_BOTTOM) / (NOTCH - V_BOTTOM), 0, 1) ** 0.8
line(u - wl + 0.009, lz & (Z < NOTCH - 0.004), dash=Z)
rgb[pid == RIM] *= 0.88
rgb[pid == BUTTON] = np.array((0.47, 0.44, 0.38), np.float32) * (0.92 + 0.1 * rng.random((SIZE, SIZE)))[..., None][pid == BUTTON]
for zb in BUTTONS:
    for dx in (-0.0024, 0.0024):
        for dz in (-0.0024, 0.0024): rgb[(pid == BUTTON) & ((X - dx) ** 2 + (Z - zb - dz) ** 2 < 0.0012 ** 2)] = (0.10, 0.09, 0.08)
rgb[pid == PEN_A] = (0.16, 0.30, 0.72); rgb[pid == PEN_B] = (0.78, 0.16, 0.13)
A = np.where((pid == PEN_A) | (pid == PEN_B) | (pid == BUTTON), np.maximum(A, 0.8), A)
shade = 0.42 + 0.58 * np.clip(A, 0, 1) ** 1.15                                      # baked soft shadow, slightly blue
tint = np.array((1.0, 0.985, 0.96), np.float32); k = shade[..., None]
rgb = rgb * (k * tint + (1 - k) * 0.10 * np.array((0.8, 0.95, 1.25), np.float32))
stray = ~cov
for _ in range(6):                                                                    # gutters take the neighbour's colour
    for ax_, d in ((0, 1), (0, -1), (1, 1), (1, -1)):
        src = np.roll(~stray, d, ax_); need = stray & src; rgb[need] = np.roll(rgb, d, ax_)[need]; stray &= ~need
rgb[stray] = cloth * 0.8


def save(a, name):
    im = bpy.data.images.new("o_" + name, a.shape[1], a.shape[0], alpha=True); im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel())
    im.filepath_raw = os.path.join(OUT, name); im.file_format = 'PNG'; im.save(); return im
img = save(np.dstack([rgb, np.ones((SIZE, SIZE), np.float32)]), "atlas.png")
hh = blur(height, 1); gy, gx = np.gradient(hh); nm = np.dstack([-gx * 0.55, -gy * 0.55, np.ones_like(gx)]); nm /= np.linalg.norm(nm, axis=2, keepdims=True)
nimg = save(np.dstack([nm * 0.5 + 0.5, np.ones_like(gx)]).reshape(SIZE // 2, 2, SIZE // 2, 2, 4).mean((1, 3)), "atlas_n.png")

# ---------------- export (Blender x,y,z -> Unity x,z,y; winding reversed) ----------------
akey = {}; aP = []; aN = []; vkey = {}; pos_ = []; nor_ = []; uv_ = []; ai = []; tris = []
for lt in me.loop_triangles:
    t = []
    for li in lt.loops:
        vi = me.loops[li].vertex_index; p, nn, ap, an = V[vi]; k2 = (vi, round(uvd[li][0], 5), round(uvd[li][1], 5))
        if k2 not in vkey:
            ak = tuple(round(c, 4) for c in ap)
            if ak not in akey: akey[ak] = len(akey); aP.extend((ap.x, ap.z, ap.y)); aN.extend((an.x, an.z, an.y))
            vkey[k2] = len(vkey); pos_ += [p.x, p.z, p.y]; nor_ += [nn.x, nn.z, nn.y]; uv_ += [k2[1], k2[2]]; ai.append(akey[ak])
        t.append(vkey[k2])
    if len(set(t)) == 3: tris += [t[0], t[2], t[1]]
R4 = lambda s, n: [round(float(v), n) for v in s]
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from refine_mesh import refine, hide_covered  # the skirt bends as finely as its pockets
json.dump(hide_covered(refine({"positions": R4(pos_, 4), "normals": R4(nor_, 3), "uvs": R4(uv_, 5), "triangles": tris, "anchorIndex": ai, "anchors": R4(aP, 4), "anchorNormals": R4(aN, 3)})),
          open(os.path.join(OUT, "mesh.json"), "w"), separators=(',', ':'))
print("coat: %.0fs" % (time.time() - T0), "coat: verts", len(vkey), "tris", len(tris) // 3, "anchors", len(akey))

# ---------------- previews ----------------
if PREV:
    os.makedirs(PREV, exist_ok=True)
    b = nt.nodes["Principled BSDF"]; ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = img; nt.links.new(ti.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 0.95
    chest = os.path.join(OUT, "chest.png"); skin = bpy.data.materials.new("skin"); skin.use_nodes = True; sn = skin.node_tree; sb = sn.nodes["Principled BSDF"]; sb.inputs["Roughness"].default_value = .8
    ci = sn.nodes.new("ShaderNodeTexImage"); ci.image = bpy.data.images.load(chest); mx = sn.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.inputs[6].default_value = (.50, .33, .25, 1)
    sn.links.new(ci.outputs[1], mx.inputs[0]); sn.links.new(ci.outputs[0], mx.inputs[7]); sn.links.new(mx.outputs[2], sb.inputs["Base Color"])
    body.data.materials.clear(); body.data.materials.append(skin); body.hide_render = False
    sun = link(bpy.data.lights.new("s", 'SUN'), "s"); sun.data.energy = 2.6; sun.rotation_euler = (math.radians(48), 0, math.radians(150)); sun.data.angle = 0.1
    fill = link(bpy.data.lights.new("s2", 'SUN'), "s2"); fill.data.energy = 1.0; fill.rotation_euler = (math.radians(60), 0, math.radians(-40))
    sc.world.use_nodes = True; bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (.35, .38, .45, 1); bg.inputs[1].default_value = .7
    cam = link(bpy.data.cameras.new("c"), "c"); sc.camera = cam; cam.data.lens = 60
    sc.render.resolution_x = 560; sc.render.resolution_y = 760; sc.view_settings.view_transform = 'Standard'; sc.cycles.samples = 16; sc.cycles.use_denoising = False
    for name, yaw, dist, tz in (("front", 0, 3.3, 1.12), ("three", 38, 3.3, 1.12), ("side", 90, 3.3, 1.12), ("back", 180, 3.3, 1.12), ("close", 14, 1.7, 1.42)):
        a = math.radians(yaw); T = Vector((0, 0, tz)); cam.location = T + Vector((-dist * math.sin(a), dist * math.cos(a), .15))
        cam.rotation_euler = (T - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(PREV, name + ".png"); bpy.ops.render.render(write_still=True)
    body.hide_render = True; sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'; sc.render.resolution_x = sc.render.resolution_y = 512; sc.cycles.samples = 32
    T = Vector((0, 0, 1.115)); cam.location = T + Vector((-.55, 4.2, .35)); cam.rotation_euler = (T - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 125
    sc.render.filepath = os.path.join(PREV, "coat_icon.png"); bpy.ops.render.render(write_still=True)

# Models the lab clipboard and writes Gear/Art/clipboard.json, which TestLab embeds.
#   python3 build_clipboard.py [--out <Gear/Art>]        or, for pictures and the icon:
#   blender-5.3 -b -P build_clipboard.py -- --out <Gear/Art> --previews <folder>
# Metres, its own space: x right, y up (clip at the top), z = the paper side; origin in the middle of the board.
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from meshkit import M, px, tube, uvin
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
def opt(n, d=None): return argv[argv.index(n) + 1] if n in argv else d
OUT = os.path.abspath(opt("--out", HERE))
PAPER, BOARD, STEEL = px(2, 2, 298, 418), px(324, 4, 508, 196), px(324, 224, 508, 296)
EDGE, PENCIL, WOOD, LEAD, RUBBER, BRASS = (px(i * 32 + 4, 442, i * 32 + 28, 494) for i in range(6))
m = M()


def slab(w, h, r, z0, z1, bevel, rect, seg=5):
    """A board with rounded corners and softened edges."""
    def ring(inset, z, n_out, nz):
        row = []
        for q in range(4):
            cx = (w / 2 - r) * (1 if q in (0, 3) else -1); cy = (h / 2 - r) * (1 if q < 2 else -1)
            for i in range(seg + 1):
                a = math.pi / 2 * (q + i / seg); x = cx + (r - inset) * math.cos(a); y = cy + (r - inset) * math.sin(a)
                row.append(m.vert([x, y, z], [math.cos(a) * n_out, math.sin(a) * n_out, nz], uvin(rect, .5 + x / w * .98, .5 + y / h * .98)))
        return row
    for z, zb, nz in ((z1, z1 - bevel, 1), (z0, z0 + bevel, -1)):
        flat = ring(bevel, z, 0, nz); c = m.vert([0, 0, z], [0, 0, nz], uvin(rect, .5, .5))
        for i in range(len(flat)): m.tri(c, flat[i], flat[(i + 1) % len(flat)])
        m.grid([ring(bevel, z, .5, nz), ring(0, zb, 1, nz * .5)], True)
    m.grid([ring(0, z0 + bevel, 1, 0), ring(0, z1 - bevel, 1, 0)], True)


def sheet(w, h, cy, z, tilt, curl, rect, nx=6, ny=9, back=None):
    """A page: lies on the pile, its free lower corners lift a little."""
    c, s = math.cos(tilt), math.sin(tilt)
    def P(u, v):
        x, y = (u - .5) * w, (v - .5) * h; d = max(0, (1 - v) - .45) / .55; e = max(0, u - .35) / .65
        lift = curl * (d * d * (.25 + e * e)) + .0008 * math.sin(v * 9) * d
        return [c * x - s * (y - h / 2), cy + h / 2 + s * x + c * (y - h / 2), z + lift]
    rows = []
    for j in range(ny + 1):
        row = []
        for i in range(nx + 1):
            u, v = i / nx, j / ny; a = P(u, v); du = [P(u + .01, v)[k] - a[k] for k in range(3)]; dv = [P(u, v + .01)[k] - a[k] for k in range(3)]
            n = [du[1] * dv[2] - du[2] * dv[1], du[2] * dv[0] - du[0] * dv[2], du[0] * dv[1] - du[1] * dv[0]]
            row.append(m.vert(a, n, uvin(rect, 1 - u, v)))  # seen from the front +x is on the left: unflipped, the writing is mirrored
        rows.append(row)
    m.grid(rows)


slab(.232, .322, .017, -.0042, .0030, .0014, BOARD)
sheet(.208, .286, -.012, .0036, .022, .004, EDGE, 3, 4)
sheet(.208, .286, -.011, .0046, -.013, .008, EDGE, 4, 6)
sheet(.208, .286, -.010, .0056, .004, .020, PAPER)
# clip: base plate, a rolled spring barrel and the pressing jaw, a hanging ring at the top
def plate(y0, y1, w0, w1, prof, rect):
    rows = []; N = 8
    for t, z, nz, ny in prof:
        y = y0 + (y1 - y0) * t; w = w0 + (w1 - w0) * t; rows.append([m.vert([w * (i / N - .5), y, z], [0, ny, nz], uvin(rect, .05 + .9 * i / N, t)) for i in range(N + 1)])
    m.grid(rows)
    for s in (0, N):                                   # close the sides down to the board
        a = [r[s] for r in rows]; sd = -1 if s == 0 else 1
        top = [m.vert(m.v[i], [sd, 0, 0], m.uv[i]) for i in a]; low = [m.vert([m.v[i][0], m.v[i][1], .0032], [sd, 0, 0], m.uv[i]) for i in a]
        m.grid([top, low])
    for r, ny in ((rows[0], prof[0][3]), (rows[-1], prof[-1][3])):
        sg = -1 if r is rows[0] else 1; top = [m.vert(m.v[i], [0, sg, 0], m.uv[i]) for i in r]; low = [m.vert([m.v[i][0], m.v[i][1], .0032], [0, sg, 0], m.uv[i]) for i in r]; m.grid([top, low])
plate(.112, .158, .112, .092, [(0, .0088, .6, -.8), (.06, .0105, .9, -.4), (.30, .0110, 1, -.1), (.50, .0155, .8, -.6), (.66, .0195, 1, 0), (.84, .0185, .8, .6), (1, .0110, .4, .9)], STEEL)
tube(m, [[x, .1465, .0150] for x in (-.054, -.030, 0, .030, .054)], .0066, .0066, STEEL, up=(0, 1, 0))
ringp = []
for i in range(13):
    a = math.pi * i / 12; ringp.append([.0175 * math.cos(a), .154 + .0225 * math.sin(a), .0125])
tube(m, ringp, .0024, .0024, STEEL, up=(0, 0, 1))
for s in (-1, 1): tube(m, [[s * .036, .124, .0105], [s * .036, .124, .0126]], .0042, .0042, BRASS)
# a pencil tucked under the clip, on the right as you read the page (-x), clear of the tick marks
def along(t): return [-.0905 - .006 * t, .126 - .205 * t, .0128 + .001 * t]
P = lambda a, b, n=4: [along(a + (b - a) * i / n) for i in range(n + 1)]
tube(m, P(-.03, .02), .0041, .0041, RUBBER, up=(0, 0, 1)); tube(m, P(.02, .07), .0043, .0043, BRASS, up=(0, 0, 1))
tube(m, P(.07, .90), .0040, .0040, PENCIL, up=(0, 0, 1))
tube(m, P(.90, .975), lambda t: .0040 - .0026 * t, lambda t: .0040 - .0026 * t, WOOD, up=(0, 0, 1)); tube(m, P(.975, 1.0), lambda t: .0014 - .0011 * t, lambda t: .0014 - .0011 * t, LEAD, up=(0, 0, 1))
r4 = lambda k, n: [round(c, n) for v in getattr(m, k) for c in v]
json.dump({"positions": r4("v", 5), "normals": r4("n", 3), "uvs": r4("uv", 4), "triangles": m.t}, open(os.path.join(OUT, "clipboard.json"), "w"), separators=(',', ':'))
print("clipboard: tris", len(m.t) // 3)

if "--previews" in argv:
    import bpy
    from mathutils import Vector
    PREV = opt("--previews"); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    me = bpy.data.meshes.new("c"); me.from_pydata([(-v[0], -v[2], v[1]) for v in m.v], [], [m.t[i:i + 3][::-1] for i in range(0, len(m.t), 3)]); me.update()
    # x is negated: Unity is left-handed, Blender right-handed, and the picture must read like the game
    uv = me.uv_layers.new()
    for l in me.loops: uv.data[l.index].uv = m.uv[l.vertex_index]
    for p in me.polygons: p.use_smooth = True
    me.normals_split_custom_set_from_vertices([(n[0], -n[2], n[1]) for n in m.n])
    mt = bpy.data.materials.new("c"); mt.use_nodes = True; nt = mt.node_tree; t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(OUT, "gear_atlas.png")); b = nt.nodes["Principled BSDF"]
    nt.links.new(t.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .55; me.materials.append(mt); o = bpy.data.objects.new("c", me); sc.collection.objects.link(o)
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 48; sc.cycles.use_denoising = False; sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'; sc.view_settings.view_transform = 'Standard'
    for rot, e in (((.9, .35, 0), 3.0), ((1.2, -.9, 0), .8)):
        s = bpy.data.objects.new("s", bpy.data.lights.new("s", 'SUN')); s.data.energy = e; s.rotation_euler = rot; sc.collection.objects.link(s)
    sc.world = bpy.data.worlds.new("W"); sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.45, .47, .52, 1)
    cam = bpy.data.objects.new("c2", bpy.data.cameras.new("c2")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 80; sc.render.resolution_x = sc.render.resolution_y = 512
    for n, loc in (("clipboard_icon", (-.22, -.92, .12)), ("cb_angle", (.5, -.7, -.25))):
        cam.location = loc; T = Vector((0, 0, .005)); cam.rotation_euler = (T - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(PREV, n + ".png"); bpy.ops.render.render(write_still=True)

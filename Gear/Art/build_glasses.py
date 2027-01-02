# Models the lab glasses and writes Gear/Art/glasses.json, which TestLab embeds.
#   blender-5.3 -b -P build_glasses.py [-- --out <Gear/Art>] [--body LabCoat.blend --previews <folder>]
# Units are metres in the glasses' own space: x right, y up, z forward, origin between the eyes on the frame's front plane.
# Fitted to the Player prefab's head: eyes 3.5 cm off centre, head 15 cm wide at the eyes, ears ~14 cm behind the frame.
# Safety spectacles: rounded acetate frame wrapped to the face, saddle bridge with nose pads, metal hinges, temples that
# splay to the ears and hook down behind them. The lens is its own mesh (its own material in game).
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from meshkit import M, cross, px, sub, tube, unit, uvin
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
def opt(n, d=None): return argv[argv.index(n) + 1] if n in argv else d
OUT = os.path.abspath(opt("--out", os.path.dirname(os.path.abspath(__file__))))

EYE, W, H = 0.0365, 0.0575, 0.0445     # lens centre, inner lens size
RIM_W, RIM_D = 0.0052, 0.0075          # rim thickness seen from the front, and depth
BLACK, METAL, LENS = px(330, 330, 406, 406), px(334, 232, 498, 288), px(420, 324, 508, 412)


def wrap(x): return -3.2 * x * x                      # the front curves back round the face


def outline(k, grow=0.0):
    """Rounded, slightly dropped lens shape (right eye): flatter on top, fuller at the outer lower corner."""
    a = 2 * math.pi * k; c, s_ = math.cos(a), math.sin(a); e = 2 / 2.7
    x = math.copysign(abs(c) ** e, c) * W / 2; y = math.copysign(abs(s_) ** e, s_) * H / 2
    if y < 0: x *= 1 - 0.14 * (-y / (H / 2)); y *= 1.0
    if y > 0 and x > 0: y *= 1 + 0.06 * x / (W / 2)
    n = unit([math.copysign(abs(c) ** (2 - e), c) / W, math.copysign(abs(s_) ** (2 - e), s_) / H, 0])
    return x + n[0] * grow, y + n[1] * grow, n


frame, lens = M(), M()
SEG = 28


for side in (-1, 1):
    def P(x, y, z): X = side * (EYE + x); return [X, y, z + wrap(X)]
    # rim: a rounded-rectangle section swept round the lens
    prof = [(0, 1), (.28, 1.0), (.75, 1.0), (1, .55), (1, -.6), (.75, -1), (0, -1)]
    nrm = [(-.5, 1), (0, 1), (.45, 1), (1, .35), (1, -.35), (.45, -1), (-.5, -1)]
    rows = []
    for (g, d), (ng, nd) in zip(prof + prof[:1], nrm + nrm[:1]):
        row = []
        for k in range(SEG):
            thick = RIM_W * (1.0 + 0.30 * max(0, math.sin(2 * math.pi * k / SEG)))          # heavier brow line
            x, y, n = outline(k / SEG, g * thick); row.append(frame.vert(P(x, y, d * RIM_D / 2), [side * n[0] * ng, n[1] * ng, nd], uvin(BLACK, k / SEG, .5 + d * .4)))
        rows.append(row)
    frame.grid(rows, True)
    # lens: gently domed disc, front and back
    for face, zo in ((1, 0.0012), (-1, -0.0004)):
        ctr = lens.vert(P(0, 0, zo + 0.0016), [0, 0, face], uvin(LENS, .5, .5)); prev = None
        for r in (.5, 1.0):
            row = []
            for k in range(SEG):
                x, y, n = outline(k / SEG, 0.0008); X = side * (EYE + x * r)
                row.append(lens.vert(P(x * r, y * r, zo + 0.0016 * (1 - r * r)), [X * 6.4 * face + x * side * 6 * face, y * 6 * face, face], uvin(LENS, .5 + side * x * r / W * .98, .5 + y * r / H * .98)))
            for k in range(SEG):
                if prev: lens.quad(prev[k], prev[(k + 1) % SEG], row[(k + 1) % SEG], row[k])
                else: lens.tri(ctr, row[k], row[(k + 1) % SEG])
            prev = row
    # end piece, hinge, temple: out to the ear (x .087), then hooked down behind it
    hx = EYE + W / 2 + RIM_W; hz = wrap(hx); hy = 0.0095
    tube(frame, [[side * (hx - .004), hy, hz + .0005], [side * (hx + .003), hy, hz - .001], [side * (hx + .0062), hy, hz - .006]], .0032, .0052, BLACK)
    tube(frame, [[side * (hx + .0066), hy, hz - .004], [side * (hx + .0072), hy, hz - .013]], .0026, .0038, METAL)
    pts = []
    for i in range(9):
        t = i / 8; pts.append([side * (hx + .0070 + (.0905 - hx - .0070) * (1 - (1 - t) ** 2)), hy + .002 * t, hz - .011 - (.146 + hz - .011) * t])
    e = pts[-1]
    for t in (.35, .7, 1.0): pts.append([e[0] - side * .004 * t, e[1] - .030 * t ** 1.5, e[2] - .015 * t])
    tube(frame, pts, .0021, lambda t: .0046 - .0018 * min(1, t * 1.6) + .0012 * max(0, (t - .75) / .25), BLACK)
    for f, zf in ((0.003, .0043), (-0.003, .0043)):                                          # two rivets on the front
        c = P(W / 2 + .0036, hy + f, RIM_D / 2 + .0002); tube(frame, [c, [c[0], c[1], c[2] + .0009]], .0011, .0011, METAL, up=(0, 1, 0))
    # nose pad
    tube(frame, [P(-W / 2 - .0006, -.004, -.004), P(-W / 2 - .0000, -.010, -.0085), P(-W / 2 + .0024, -.0165, -.0085)], .0016, .0030, METAL, up=(0, 0, 1))
# saddle bridge: a raised keyhole arch
bx = EYE - W / 2 - .0005
tube(frame, [[x, .0055 + .0052 * math.cos(x / bx * math.pi / 2), wrap(x) + .0012 * math.cos(x / bx * math.pi / 2)] for x in [bx * (i / 4 - 1) for i in range(9)]], .0030, .0032, BLACK)

r4 = lambda m, k, n: [round(c, n) for v in getattr(m, k) for c in v]
json.dump({k: {"positions": r4(m, "v", 5), "normals": r4(m, "n", 3), "uvs": r4(m, "uv", 4), "triangles": m.t} for k, m in (("frame", frame), ("lens", lens))},
          open(os.path.join(OUT, "glasses.json"), "w"), separators=(',', ':'))
print("glasses: frame tris", len(frame.t) // 3, "lens tris", len(lens.t) // 3)

if "--previews" in argv:
    import bpy
    from mathutils import Vector
    PREV = opt("--previews"); bpy.ops.wm.open_mainfile(filepath=os.path.abspath(opt("--body"))); sc = bpy.context.scene
    for o in list(bpy.data.objects):
        if not o.name.startswith("Visual.body"): bpy.data.objects.remove(o)
    at = Vector((0, float(opt("--z", ".160")), float(opt("--y", "1.787"))))
    def mk(m, name, colr, alpha=1.0, rough=.35):
        me = bpy.data.meshes.new(name); me.from_pydata([(v[0] + at.x, v[2] + at.y, v[1] + at.z) for v in m.v], [], [m.t[i:i + 3][::-1] for i in range(0, len(m.t), 3)]); me.update()
        for p in me.polygons: p.use_smooth = True
        me.normals_split_custom_set_from_vertices([(n[0], n[2], n[1]) for n in m.n]); mt = bpy.data.materials.new(name); mt.use_nodes = True; b = mt.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*colr, 1); b.inputs["Alpha"].default_value = alpha; b.inputs["Roughness"].default_value = rough; me.materials.append(mt); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o
    objs = [mk(frame, "frame", (.02, .02, .022)), mk(lens, "lens", (.35, .85, .85), .28, .1)]
    sk = bpy.data.materials.new("sk"); sk.use_nodes = True; sk.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.5, .33, .25, 1); bpy.data.objects["Visual.body_0"].data.materials[0] = sk
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False
    for rot, e in (((.85, 0, 2.7), 2.5), ((1.0, 0, -.6), 1)):
        s = bpy.data.objects.new("s", bpy.data.lights.new("s", 'SUN')); s.data.energy = e; s.rotation_euler = rot; sc.collection.objects.link(s)
    sc.world = sc.world or bpy.data.worlds.new("W"); sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.4, .42, .48, 1)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 75; sc.render.resolution_x = sc.render.resolution_y = 520; sc.view_settings.view_transform = 'Standard'
    for n, loc in (("front", (0, 1.05, 1.80)), ("three", (.62, .85, 1.86)), ("side", (1.0, .06, 1.80)), ("top", (.25, .55, 2.45))):
        T = Vector((0, .06, 1.78)); cam.location = loc; cam.rotation_euler = (T - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(PREV, "g_" + n + ".png"); bpy.ops.render.render(write_still=True)
    # icon: the glasses alone, three-quarter view
    for o in list(bpy.data.objects):
        if o.name.startswith("Visual.body"): bpy.data.objects.remove(o)
    objs[1].data.materials[0].node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = .75; objs[1].data.materials[0].node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = (.3, .85, .85, 1); objs[1].data.materials[0].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = .35
    objs[0].data.materials[0].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.035, .035, .04, 1)
    T = at + Vector((0, -.055, -.004)); cam.location = T + Vector((.34, .60, .30)); cam.rotation_euler = (T - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 105
    sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = 256; sc.cycles.samples = 64; sc.render.filepath = os.path.join(PREV, "glasses_icon.png"); sc.render.image_settings.color_mode = 'RGBA'; bpy.ops.render.render(write_still=True)

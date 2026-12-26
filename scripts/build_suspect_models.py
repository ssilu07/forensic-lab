"""Builds the suspect GLBs of Case 02 and later in the same stylised look as the Case 01 suspects.

  blender -b --factory-startup -P scripts/build_suspect_models.py -- Assets/ForensicLab/Models/Suspects_Board [Name ...]

Without names it builds all of them.

Coordinates below are glTF/Unity style: x = side, y = up, z = forward (the way the suspect faces), in metres.
Each GLB has a "Body" and a "Head" node; SuspectProceduralAnimator turns "Head" towards the camera.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.abspath(ARGS[0])
NECK = Vector((0, 1.54, 0))
to_bl = lambda v: Vector((v[0], -v[2], v[1]))
mats, parts = {}, {}


def mat(name, rgb, rough=0.8, metal=0.0):
    """rgb is 0-255 sRGB."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    lin = [((c / 255 + 0.055) / 1.055) ** 2.4 if c > 10 else c / 255 / 12.92 for c in rgb]
    b.inputs["Base Color"].default_value = (*lin, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    mats[name] = m


def emit(bm, material, group):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(40):
            e.smooth = False
    me = bpy.data.meshes.new("m")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mats[material])
    o = bpy.data.objects.new("p", me)
    bpy.context.scene.collection.objects.link(o)
    parts.setdefault(group, []).append(o)


def ball(pos, r, material, group="Head", cuts=(), seg=20, tilt=0):
    """Ellipsoid. cuts = [(point, normal)] removes everything on the normal's side."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg * 2 // 3), radius=1)
    r = (r, r, r) if isinstance(r, (int, float)) else r
    bm.transform(Matrix.Translation(to_bl(pos)) @ Matrix.Rotation(tilt, 4, "X") @ Matrix.Diagonal((r[0], r[2], r[1], 1)))
    for p, n in cuts:
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:],
                               plane_co=to_bl(p), plane_no=to_bl(n), clear_outer=True)
    emit(bm, material, group)


def box(pos, size, material, group="Body", roll=0, yaw=0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bm.transform(Matrix.Translation(to_bl(pos)) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Rotation(roll, 4, "Y")
                 @ Matrix.Diagonal((size[0], size[2], size[1], 1)))
    emit(bm, material, group)


def tube(a, b, ra, rb, material, group="Body", seg=16):
    a, b = to_bl(a), to_bl(b)
    d = b - a
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=ra, radius2=rb, depth=d.length)
    bm.transform(Matrix.Translation((a + b) / 2) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4())
    emit(bm, material, group)


def ring(pos, R, r, material, group="Head", flat=False, scale=(1, 1)):
    """Torus; flat=True lies horizontally, otherwise it faces forward."""
    bm = bmesh.new()
    n, k = 24, 8
    vs = []
    for i in range(n):
        a = 2 * math.pi * i / n
        for j in range(k):
            b = 2 * math.pi * j / k
            u, v, w = (R + r * math.cos(b)) * math.cos(a) * scale[0], (R + r * math.cos(b)) * math.sin(a) * scale[1], r * math.sin(b)
            p = (u, w, v) if flat else (u, v, w)
            vs.append(bm.verts.new(to_bl(Vector(pos) + Vector(p))))
    for i in range(n):
        for j in range(k):
            bm.faces.new([vs[i * k + j], vs[((i + 1) % n) * k + j], vs[((i + 1) % n) * k + (j + 1) % k], vs[i * k + (j + 1) % k]])
    emit(bm, material, group)


def shell(rings, material, group="Body", gap=None, grow=0.0, seg=36, w=1.0):
    """Lathe of (y, rx, rz). gap(y) = half-width in metres left open at the front (jackets, coats, V-necks)."""
    bm = bmesh.new()
    rows = []
    for y, rx, rz in rings:
        rx, rz = rx * w + grow, rz + grow
        g = math.asin(min(0.95, max(0.0, gap(y)) / rx)) if gap else 0.0
        n = seg + 1 if gap else seg
        rows.append([bm.verts.new(to_bl((rx * math.sin(t), y, rz * math.cos(t))))
                     for t in (g + (2 * math.pi - 2 * g) * i / seg for i in range(n))])
    n = len(rows[0])
    for a, b in zip(rows, rows[1:]):
        for i in range(n if not gap else n - 1):
            bm.faces.new([a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]])
    emit(bm, material, group)


def limb(path, material, group="Body", seg=18):
    """One continuous sleeve through [(point, radius)], so no joints show under hard light."""
    pts = [to_bl(p) for p, _ in path]
    bm = bmesh.new()
    rows = []
    for i, (p, rad) in enumerate(zip(pts, (r for _, r in path))):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        u = d.cross(Vector((0, 1, 0))).normalized()
        v = d.cross(u)
        rows.append([bm.verts.new(p + (u * math.cos(a) + v * math.sin(a)) * rad)
                     for a in (2 * math.pi * k / seg for k in range(seg))])
    for a, b in zip(rows, rows[1:]):
        for k in range(seg):
            bm.faces.new([a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]])
    bm.faces.new(rows[0]); bm.faces.new(rows[-1])
    emit(bm, material, group)


def face_z(y):
    """Front surface of the head at height y."""
    t = max(0.0, (1.65 - y) / .127)
    return .100 * math.sqrt(1 - t * t) + .012 * t


def skull(jaw):
    """Head and jaw as a single surface; a smaller jaw value gives a narrower chin."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=24, radius=1)
    narrow = .30 - (jaw - .063) * 12
    for v in bm.verts:
        x, z, y = v.co.x, -v.co.y, v.co.z
        t = max(0.0, -y)
        v.co = to_bl((x * .092 * (1 - narrow * t * t), 1.65 + y * (.127 if y < 0 else .111), z * .100 + .012 * t))
    emit(bm, "Skin", "Head")


TORSO = [(0.86, .168, .108), (1.00, .160, .106), (1.16, .176, .116), (1.30, .190, .118), (1.38, .188, .110),
         (1.44, .160, .094), (1.48, .108, .076), (1.505, .062, .062)]


def figure(torso, sleeve, legs, shoes, w=1.0, arm=1.0, hand="Skin", skirt=False):
    shell(TORSO, torso, w=w)
    for s in (-1, 1):
        sh, el, wr = (s * .182 * w, 1.378, 0), (s * .234 * w, 1.15, -.005), (s * .222 * w, .93, .055)
        side = Vector(sh) + Vector((-s * .030, .052 * arm, 0))
        mid = lambda p, q, t: tuple(Vector(p).lerp(Vector(q), t))
        limb([(side, .012), (tuple(Vector(sh) + Vector((-s * .016, .040 * arm, 0))), .038 * arm),
              (sh, .056 * arm), (mid(sh, el, .25), .057 * arm), (mid(sh, el, .8), .049 * arm),
              (mid(sh, el, .97), .0465 * arm), (mid(el, wr, .08), .046 * arm), (mid(el, wr, .3), .044 * arm), (wr, .037 * arm)], sleeve)
        ball((wr[0], .895, .066), (.030, .046, .034), hand, "Body")
        if not skirt:
            tube((s * .085, .90, 0), (s * .092, .06, 0), .084, .056, legs)
        else:
            tube((s * .07, .45, 0), (s * .07, .06, 0), .045, .032, "Skin")
        ball((s * .092, .035, .035), (.047, .037, .115), shoes, "Body", cuts=[((0, 0, 0), (0, -1, 0))])
    if skirt:
        shell([(.90, .168, .108), (.75, .195, .135), (.42, .185, .135)], torso)
    tube((0, 1.46, -.004), (0, 1.58, 0), .055, .050, "Skin")


def head(brow="Hair", brow_tilt=0.0, brow_h=.006, lips="Lips", eye=(70, 50, 35), jaw=.070, mouth=.023, lashes=False):
    mat("Iris", eye, .4)
    skull(jaw)
    ball((0, 1.628, .103), (.013, .020, .018), "Skin", seg=14)
    for s in (-1, 1):
        ball((s * .092, 1.638, -.004), (.011, .025, .016), "Skin", seg=12)
        ball((s * .035, 1.655, .083), (.0165, .0125, .0115), "EyeWhite", seg=16)
        ball((s * .034, 1.655, .0915), (.0075, .0080, .0045), "Iris", seg=12)
        ball((s * .034, 1.655, .0945), (.0038, .0042, .0028), "Pupil", seg=10)
        ball((s * .035, 1.662, .084), (.0180, .0095, .0125), "Pupil" if lashes else "Skin", seg=14,
             cuts=[((0, 1.662, 0), (0, -1, 0))])
        box((s * .036, 1.684, .091), (.034, brow_h, .008), brow, "Head", roll=s * brow_tilt, yaw=s * .25)
    ball((0, 1.590, face_z(1.590) + .0005), (mouth, .0052, .0065), lips, seg=14)


def cap(material="Hair", grow=.009, front=1.700, slope=.9, back=1.60):
    """Scalp hair: hairline at `front` over the forehead, dropping to `back` at the nape."""
    ball((0, 1.652, -.006), (.092 + grow, .111 + grow, .100 + grow), material, seg=30,
         cuts=[((0, front, .085), (0, -1, slope)), ((0, back, 0), (0, -1, 0))])


def glasses(material="Frame"):
    for s in (-1, 1):
        ring((s * .036, 1.654, .107), .022, .0022, material)
        tube((s * .058, 1.658, .104), (s * .094, 1.652, .0), .0018, .0018, material, "Head", 6)
    tube((-.014, 1.657, .108), (.014, 1.657, .108), .002, .002, material, "Head", 6)


def common(skin, hair, lips):
    mat("Skin", skin, .62); mat("Hair", hair, .72); mat("Lips", lips, .5)
    mat("EyeWhite", (242, 244, 246), .25); mat("Pupil", (14, 14, 18), .3)


def victoria():
    common((236, 200, 178), (205, 196, 184), (160, 38, 52))
    mat("Gown", (112, 18, 42), .45); mat("GownTrim", (72, 10, 28), .5); mat("Pearl", (245, 238, 226), .2); mat("Gold", (212, 168, 76), .3, .7)
    figure("Gown", "Gown", "Gown", "GownTrim", w=.90, arm=.80, skirt=True)
    shell([(1.435, .165, .099), (1.485, .108, .080), (1.510, .068, .066)], "Skin", w=.90, grow=.001)
    shell([(1.405, .182, .108), (1.440, .164, .099), (1.462, .140, .092)], "GownTrim", w=.91, grow=.005)
    for i in range(22):
        a = 2 * math.pi * i / 22
        ball((.099 * math.sin(a), 1.487 - .015 * math.cos(a), .004 + .088 * math.cos(a)), .0082, "Pearl", "Body", seg=10)
    head(lashes=True, eye=(70, 110, 140), jaw=.064, brow_h=.004, brow_tilt=.10)
    cap(front=1.712, slope=.8, grow=.012)
    ball((0, 1.755, -.055), (.058, .050, .055), "Hair")
    ring((0, 1.728, -.040), .058, .006, "Gold", flat=True)
    for s in (-1, 1):
        ball((s * .098, 1.607, .0), (.006, .013, .006), "Pearl", seg=10)


def julian():
    common((222, 176, 146), (38, 26, 20), (158, 92, 82))
    mat("ChefWhite", (232, 232, 228), .85); mat("Buttons", (28, 28, 34), .4); mat("Scarf", (122, 20, 38), .7)
    mat("Apron", (30, 32, 40), .85); mat("Shoes", (22, 20, 20), .5); mat("Gold", (212, 168, 76), .3, .7)
    figure("ChefWhite", "ChefWhite", "Apron", "Shoes", w=1.02)
    shell([(.62, .185, .125), (.86, .176, .114), (1.075, .168, .110)], "Apron", grow=.006)
    shell([(1.060, .169, .110), (1.085, .170, .111)], "Buttons", grow=.010)
    for s in (-1, 1):
        for i, y in enumerate((1.15, 1.22, 1.29, 1.36)):
            x = s * (.040 + .006 * i)
            z = (.1155 if y < 1.32 else .110) * math.sqrt(1 - (x / .19) ** 2)
            ball((x, y, z), (.0095, .0095, .006), "Buttons", "Body", seg=12)
    shell([(1.462, .098, .080), (1.500, .082, .078), (1.532, .064, .064)], "Scarf", grow=.006)
    box((-.016, 1.425, .108), (.030, .075, .010), "Scarf", roll=.28); box((.018, 1.430, .108), (.028, .065, .010), "Scarf", roll=-.32)
    ball((0, 1.468, .100), (.019, .017, .014), "Scarf", "Body", seg=12)
    ball((.105, 1.335, .098), (.011, .011, .005), "Gold", "Body", seg=12)
    head(eye=(60, 40, 25), brow_h=.0085, brow_tilt=-.10)
    cap(front=1.716, slope=1.3, back=1.605, grow=.010)
    for s in (-1, 1):
        ball((s * .017, 1.603, .100), (.021, .0065, .0085), "Hair", seg=14)
        ball((s * .038, 1.606, .092), (.009, .0045, .0055), "Hair", seg=10)
    ball((0, 1.556, .078), (.017, .017, .012), "Hair", seg=12)


def claire():
    common((240, 206, 184), (134, 58, 28), (186, 78, 78))
    mat("Blazer", (24, 98, 100), .8); mat("Blouse", (240, 232, 214), .75); mat("Shoes", (30, 26, 30), .5)
    mat("Frame", (60, 34, 22), .35); mat("Gold", (212, 168, 76), .3, .7)
    figure("Blouse", "Blazer", "Blazer", "Shoes", w=.90, arm=.82)
    shell(TORSO[:-1], "Blazer", w=.90, grow=.012, gap=lambda y: .012 + max(0, y - 1.10) * .19)
    for s in (-1, 1):
        box((s * .050, 1.485, .062), (.044, .012, .050), "Blouse", roll=s * -.55, yaw=s * .5)
    ball((0, 1.105, .122), (.010, .010, .005), "Gold", "Body", seg=10)
    ball((.108, 1.350, .104), (.014, .014, .006), "Gold", "Body", seg=8)
    head(lashes=True, eye=(60, 120, 80), jaw=.063, brow_h=.0045, brow_tilt=-.06)
    cap(front=1.708, slope=1.0, grow=.015)
    # chin-length bob: an outer shell opened over the face
    ball((0, 1.625, -.012), (.113, .125, .112), "Hair", seg=32,
         cuts=[((0, 0, .030), (0, 0, 1)), ((0, 1.555, 0), (0, -1, -.15))])
    for s in (-1, 1):
        ball((s * .090, 1.622, .034), (.022, .066, .034), "Hair", seg=16)
    glasses()


def nadia():
    common((112, 70, 48), (20, 16, 16), (122, 52, 54))
    mat("LabCoat", (236, 240, 244), .8); mat("Scrubs", (18, 108, 122), .85); mat("Shoes", (34, 36, 44), .5)
    mat("Badge", (250, 250, 250), .4); mat("BadgeBlue", (22, 86, 170), .4); mat("Gold", (212, 168, 76), .3, .7)
    figure("Scrubs", "LabCoat", "Scrubs", "Shoes", w=.92, arm=.86)
    shell([(1.425, .150, .100), (1.485, .108, .078), (1.508, .066, .064)], "Skin", w=.80, grow=.001)
    shell([(.52, .200, .140), (.72, .188, .128)] + TORSO[:-1], "LabCoat", w=.92, grow=.013, gap=lambda y: .045 + max(0, y - 1.15) * .10)
    for s in (-1, 1):
        box((s * .083, 1.405, .098), (.034, .120, .010), "LabCoat", roll=s * .30, yaw=s * .35)
    box((-.105, 1.175, .124), (.052, .068, .006), "Badge", yaw=-.45); box((-.106, 1.196, .1265), (.050, .018, .006), "BadgeBlue", yaw=-.45)
    head(lashes=True, eye=(48, 28, 18), jaw=.067, brow_h=.0055, mouth=.025)
    cap(front=1.712, slope=1.0, grow=.012)
    ball((0, 1.775, -.045), (.088, .074, .080), "Hair", seg=24)
    ring((0, 1.742, -.030), .070, .008, "BadgeBlue", flat=True)
    for s in (-1, 1):
        ball((s * .099, 1.605, 0), .0065, "Gold", seg=10)


def viktor():
    common((226, 184, 160), (112, 110, 108), (160, 104, 94))
    mat("Uniform", (34, 40, 52), .85); mat("Vest", (18, 20, 25), .7); mat("Pouch", (44, 48, 46), .8)
    mat("Patch", (200, 156, 34), .5); mat("Boots", (16, 15, 15), .5); mat("Steel", (150, 156, 164), .35, .6)
    figure("Uniform", "Uniform", "Uniform", "Boots", w=1.12, arm=1.16)
    shell([(1.00, .162, .108), (1.16, .178, .118), (1.30, .186, .120), (1.375, .160, .113)], "Vest", w=1.12, grow=.018)
    for s in (-1, 1):
        box((s * .098, 1.425, .060), (.052, .030, .115), "Vest", roll=s * .45)
        box((s * .070, 1.075, .134), (.078, .090, .034), "Pouch", yaw=s * .30)
        box((s * .070, 1.110, .143), (.082, .026, .034), "Vest", yaw=s * .30)
    box((0, 1.075, .142), (.050, .085, .030), "Pouch")
    box((.072, 1.300, .134), (.088, .032, .010), "Patch", yaw=.30)
    box((-.082, 1.290, .138), (.040, .078, .026), "Steel", yaw=-.35); tube((-.094, 1.325, .134), (-.094, 1.405, .128), .005, .004, "Boots")
    ring((0, 1.520, .002), .058, .012, "Uniform", "Body", flat=True)
    head(brow="Hair", eye=(110, 130, 145), jaw=.078, brow_h=.0095, brow_tilt=.22, mouth=.026)
    cap(front=1.722, slope=1.2, back=1.635, grow=.0045)
    tube((.052, 1.668, .078), (.058, 1.622, .080), .0022, .0016, "Lips", "Head", 6)


def devon():
    common((190, 132, 96), (34, 24, 20), (142, 82, 72))
    mat("Coverall", (44, 92, 138), .85); mat("Hivis", (232, 196, 28), .4); mat("Tee", (206, 208, 210), .9)
    mat("HardHat", (206, 92, 26), .9); mat("Boots", (62, 42, 26), .6); mat("Badge", (246, 246, 246), .4); mat("Zip", (164, 170, 176), .35, .6)
    figure("Tee", "Coverall", "Coverall", "Boots", w=1.0)
    shell(TORSO[:-1], "Coverall", grow=.010, gap=lambda y: .003 + max(0, y - 1.31) * .42)
    for a, b in ((1.075, 1.110),):
        shell([(a, .168, .112), (b, .171, .114)], "Hivis", grow=.014)
    for s in (-1, 1):
        tube((s * .112, 1.262, .106), (s * .108, 1.405, .097), .013, .013, "Hivis")
        box((s * .062, 1.455, .072), (.062, .012, .052), "Coverall", roll=s * -.65, yaw=s * .5)
        tube((s * .2335, 1.175, -.004), (s * .2285, 1.205, -.003), .0525, .0535, "Hivis")
    tube((0, .95, .120), (0, 1.30, .130), .003, .003, "Zip", "Body", 6)
    box((.070, 1.215, .127), (.056, .036, .006), "Badge", yaw=.35)
    head(eye=(74, 50, 28), brow_h=.007, brow_tilt=-.16)
    cap(front=1.690, slope=1.2, grow=.006)
    cap("HardHat", front=1.712, slope=.35, back=1.68, grow=.018)
    ring((0, 1.708, -.007), .1045, .0105, "HardHat", flat=True, scale=(1.0, 1.06))
    ball((0, 1.558, .078), (.024, .020, .016), "Hair", seg=14)
    for s in (-1, 1):
        ball((s * .014, 1.604, .099), (.016, .0045, .006), "Hair", seg=12)


def meera():
    common((184, 128, 94), (30, 24, 26), (150, 62, 66))
    mat("Kurta", (22, 74, 92), .7); mat("Trim", (206, 160, 70), .35, .6); mat("Shawl", (128, 34, 62), .75); mat("Shoes", (52, 34, 28), .5)
    mat("Frame", (40, 28, 30), .35); mat("Silver", (150, 146, 150), .7)
    figure("Kurta", "Kurta", "Kurta", "Shoes", w=.91, arm=.84, skirt=True)
    shell([(.405, .187, .137), (.440, .186, .136)], "Trim", grow=.006)
    shell([(1.440, .164, .098), (1.482, .110, .078), (1.500, .070, .066)], "Trim", w=.91, grow=.003)
    # shawl over one shoulder
    limb([((.150, 1.445, .010), .040), ((.120, 1.400, .092), .036), ((.075, 1.250, .126), .034), ((.045, 1.080, .124), .032), ((.040, .900, .132), .026)], "Shawl")
    limb([((.150, 1.445, .010), .040), ((.120, 1.400, -.085), .036), ((.085, 1.240, -.122), .034), ((.070, 1.050, -.120), .030)], "Shawl")
    head(lashes=True, eye=(52, 32, 20), jaw=.065, brow_h=.0055)
    cap(front=1.710, slope=.9, grow=.011)
    ball((0, 1.690, -.108), (.052, .050, .045), "Hair")
    for s in (-1, 1):
        ball((s * .070, 1.725, .040), (.022, .012, .045), "Silver", seg=12)
        ball((s * .098, 1.604, .0), (.006, .015, .006), "Trim", seg=10)
    glasses()


def anton():
    common((228, 188, 164), (168, 164, 158), (164, 104, 94))
    mat("Shirt", (74, 98, 128), .85); mat("Apron", (146, 118, 82), .9); mat("Trousers", (56, 52, 50), .85); mat("Shoes", (62, 42, 28), .6)
    mat("PaintRed", (168, 44, 36), .6); mat("PaintBlue", (36, 84, 150), .6); mat("PaintGold", (212, 164, 60), .5); mat("Frame", (60, 40, 26), .35)
    figure("Shirt", "Shirt", "Trousers", "Shoes", w=1.02, arm=1.0)
    shell([(.60, .184, .126), (.86, .176, .114), (1.075, .168, .110)], "Apron", grow=.007)
    box((0, 1.195, .122), (.200, .250, .016), "Apron")
    for s in (-1, 1):
        tube((s * .090, 1.310, .122), (s * .070, 1.470, .066), .009, .009, "Apron")
        box((s * .050, 1.485, .062), (.046, .013, .050), "Shirt", roll=s * -.55, yaw=s * .5)
    for i, (x, y, c) in enumerate(((-.06, 1.22, "PaintRed"), (.03, 1.15, "PaintBlue"), (.07, 1.25, "PaintGold"), (-.02, 1.28, "PaintBlue"), (.05, 1.11, "PaintRed"))):
        ball((x, y, .130), (.010 + i % 2 * .005, .009, .003), c, "Body", seg=10)
    head(eye=(92, 120, 138), brow_h=.0095, brow_tilt=.10, jaw=.072)
    cap(front=1.735, slope=1.4, back=1.600, grow=.010)
    # full short beard
    ball((0, 1.578, .034), (.074, .052, .070), "Hair", seg=26, cuts=[((0, 1.602, .060), (0, 1, .25))])
    for s in (-1, 1):
        ball((s * .018, 1.604, .101), (.021, .0060, .0085), "Hair", seg=14)
        ball((s * .083, 1.612, .018), (.012, .036, .024), "Hair", seg=12)
    ball((0, 1.590, .107), (.020, .0045, .005), "Lips", seg=12)
    glasses()


def rosa():
    common((206, 152, 116), (62, 34, 22), (178, 58, 62))
    mat("Jacket", (36, 52, 96), .8); mat("Blouse", (238, 238, 232), .8); mat("Scarf", (226, 168, 40), .7); mat("Shoes", (26, 26, 32), .5)
    mat("Badge", (248, 248, 248), .4); mat("BadgeRed", (176, 40, 44), .4)
    figure("Blouse", "Jacket", "Jacket", "Shoes", w=.89, arm=.82)
    shell(TORSO[:-1], "Jacket", w=.89, grow=.012, gap=lambda y: .008 + max(0, y - 1.16) * .24)
    shell([(1.455, .108, .084), (1.492, .086, .078), (1.524, .062, .062)], "Scarf", w=.92, grow=.008)
    box((.022, 1.415, .114), (.034, .090, .010), "Scarf", roll=-.24); ball((.010, 1.462, .100), (.018, .016, .014), "Scarf", "Body", seg=12)
    box((-.085, 1.310, .118), (.056, .032, .006), "Badge", yaw=-.38); box((-.086, 1.320, .1195), (.054, .010, .006), "BadgeRed", yaw=-.38)
    head(lashes=True, eye=(74, 46, 26), jaw=.065, brow_h=.0055, brow_tilt=-.08, mouth=.025)
    cap(front=1.706, slope=.9, grow=.013)
    for i in range(6):  # ponytail over the back
        ball((0, 1.700 - i * .052, -.118 - .012 * math.sin(i * 1.1)), (.036 - i * .0035, .040, .032 - i * .003), "Hair", seg=14)
    ring((0, 1.706, -.104), .020, .008, "Scarf")
    for s in (-1, 1):
        ball((s * .088, 1.640, .040), (.014, .046, .018), "Hair", seg=12)


def farah():
    common((214, 166, 134), (44, 30, 32), (168, 52, 74))
    mat("Coat", (24, 86, 66), .75); mat("Shawl", (196, 122, 58), .8); mat("Dress", (40, 34, 44), .8); mat("Shoes", (30, 24, 26), .45)
    mat("Gold", (212, 168, 76), .3, .7); mat("Amber", (206, 104, 24), .25)
    figure("Dress", "Coat", "Dress", "Shoes", w=.91, arm=.86, skirt=True)
    shell([(.50, .204, .146), (.75, .198, .138)] + TORSO[:-1], "Coat", w=.91, grow=.013, gap=lambda y: .030 + max(0, y - 1.10) * .16)
    shell([(1.350, .205, .128), (1.415, .188, .116), (1.462, .140, .096), (1.500, .096, .080)], "Shawl", w=.93, grow=.018)
    for i in range(9):
        a = (i - 4) * .20
        ball((.105 * math.sin(a), 1.432 - .052 * math.cos(a), .132 * math.cos(a) + .010), .0105, "Amber", "Body", seg=10)
    head(lashes=True, eye=(56, 84, 62), jaw=.065, brow_h=.0060, brow_tilt=.06)
    cap(front=1.712, slope=.7, grow=.015)
    ball((0, 1.640, -.030), (.112, .135, .098), "Hair", seg=30, cuts=[((0, 0, .012), (0, 0, 1)), ((0, 1.535, 0), (0, -1, 0))])
    for s in (-1, 1):
        ball((s * .098, 1.628, .018), (.017, .070, .030), "Hair", seg=14)
        ring((s * .108, 1.592, .030), .012, .0026, "Gold")


def greta():
    common((242, 212, 194), (218, 190, 132), (176, 80, 80))
    mat("Uniform", (30, 40, 74), .8); mat("Shirt", (238, 240, 244), .8); mat("Tie", (156, 30, 40), .6); mat("Silver", (188, 192, 198), .3, .7)
    mat("Shoes", (20, 20, 24), .45); mat("Peak", (14, 14, 18), .3)
    figure("Shirt", "Uniform", "Uniform", "Shoes", w=.95, arm=.90)
    shell([(.78, .188, .128)] + TORSO[:-1], "Uniform", w=.95, grow=.012, gap=lambda y: .003 + max(0, y - 1.24) * .27)
    limb([((0, 1.478, .080), .014), ((0, 1.440, .106), .012), ((0, 1.330, .124), .018), ((0, 1.240, .126), .020)], "Tie", seg=10)
    for s in (-1, 1):
        for y in (1.02, 1.12, 1.22):
            ball((s * .040, y, .124), (.009, .009, .005), "Silver", "Body", seg=10)
        box((s * .135, 1.442, .0), (.076, .010, .056), "Silver", roll=s * .40)
        box((s * .046, 1.485, .064), (.042, .013, .050), "Shirt", roll=s * -.55, yaw=s * .5)
    head(lashes=True, eye=(78, 124, 168), jaw=.067, brow_h=.0050, brow_tilt=.14)
    cap(front=1.700, slope=.9, grow=.010)
    ball((0, 1.625, -.104), (.046, .042, .036), "Hair")
    # uniform cap with a peak
    ball((0, 1.752, -.006), (.128, .036, .128), "Uniform", seg=30)
    shell([(1.712, .104, .114), (1.752, .110, .120)], "Uniform", "Head", grow=.002)
    shell([(1.714, .106, .116), (1.728, .107, .117)], "Tie", "Head", grow=.003)
    ball((0, 1.712, .095), (.074, .010, .060), "Peak", seg=20, cuts=[((0, 0, .085), (0, 0, -1))], tilt=.22)
    ball((0, 1.748, .122), (.014, .014, .006), "Silver", seg=12)


def ravi():
    common((166, 112, 80), (22, 18, 20), (132, 74, 66))
    mat("Tuxedo", (24, 24, 30), .6); mat("Lapel", (10, 10, 14), .25); mat("Shirt", (242, 242, 240), .8); mat("Shoes", (12, 12, 14), .2)
    mat("Rose", (176, 30, 48), .6); mat("Studs", (212, 168, 76), .3, .7)
    figure("Shirt", "Tuxedo", "Tuxedo", "Shoes", w=.97, arm=.92)
    shell([(.80, .186, .126)] + TORSO[:-1], "Tuxedo", w=.97, grow=.012, gap=lambda y: .006 + max(0, y - 1.12) * .24)
    for s in (-1, 1):
        limb([((s * .022, 1.140, .134), .008), ((s * .062, 1.290, .124), .015), ((s * .090, 1.410, .096), .016), ((s * .080, 1.475, .058), .010)], "Lapel", seg=10)
        ball((s * .026, 1.492, .092), (.027, .017, .010), "Lapel", "Body", seg=14)
    ball((0, 1.492, .097), (.009, .010, .009), "Lapel", "Body", seg=10)
    for y in (1.22, 1.30, 1.38):
        ball((0, y, .126 if y < 1.33 else .116), .006, "Studs", "Body", seg=8)
    ball((.108, 1.350, .112), (.018, .018, .012), "Rose", "Body", seg=12)
    head(eye=(50, 32, 20), brow_h=.0085, brow_tilt=-.08, jaw=.068)
    cap(front=1.722, slope=1.2, back=1.590, grow=.012)
    ball((.028, 1.748, .040), (.062, .030, .050), "Hair", seg=20, tilt=.3)  # swept quiff
    ball((-.030, 1.752, .020), (.052, .026, .056), "Hair", seg=20)
    for s in (-1, 1):
        ball((s * .015, 1.605, .101), (.018, .0045, .0065), "Hair", seg=12)
        ball((s * .087, 1.630, .012), (.010, .030, .016), "Hair", seg=10)


def kabir():
    common((178, 122, 86), (24, 20, 20), (140, 80, 70))
    mat("Jersey", (26, 78, 168), .75); mat("Stripe", (244, 152, 34), .6); mat("White", (240, 240, 238), .8); mat("Shoes", (226, 228, 230), .6)
    mat("CapBlue", (18, 50, 116), .8)
    figure("Jersey", "Jersey", "White", "Shoes", w=1.05, arm=1.05)
    shell([(1.225, .184, .117), (1.262, .187, .118)], "Stripe", w=1.05, grow=.004)
    shell([(.885, .168, .108), (.915, .166, .107)], "Stripe", w=1.05, grow=.005)
    for s in (-1, 1):
        tube((s * .197, 1.200, -.004), (s * .234 * 1.02, 1.232, -.004), .001, .001, "Stripe")
        box((s * .046, 1.482, .066), (.050, .014, .050), "White", roll=s * -.55, yaw=s * .5)
        limb([((s * .225, 1.29, -.002), .0600), ((s * .230, 1.265, -.003), .0595)], "Stripe")
    ball((.088, 1.335, .116), (.020, .022, .006), "White", "Body", seg=12)
    head(eye=(58, 38, 22), brow_h=.0090, brow_tilt=-.10, jaw=.074, mouth=.025)
    cap(front=1.700, slope=1.1, grow=.006)
    cap("CapBlue", front=1.712, slope=.35, back=1.670, grow=.016)
    ball((0, 1.706, .104), (.066, .009, .062), "CapBlue", seg=20, cuts=[((0, 0, .080), (0, 0, -1))], tilt=.12)
    ball((0, 1.745, .100), (.018, .016, .007), "Stripe", seg=12)
    ball((0, 1.570, .040), (.070, .040, .062), "Hair", seg=24, cuts=[((0, 1.590, .060), (0, 1, .35))])  # trimmed beard
    for s in (-1, 1):
        ball((s * .015, 1.604, .100), (.017, .0040, .0060), "Hair", seg=12)


def tomas():
    common((198, 142, 106), (124, 116, 106), (150, 88, 76))
    mat("Shirt", (190, 172, 130), .9); mat("Overall", (52, 88, 52), .9); mat("Boots", (60, 44, 30), .7); mat("Brass", (196, 156, 72), .35, .6)
    mat("Straw", (206, 172, 104), .95); mat("Band", (92, 50, 30), .8); mat("Glove", (150, 104, 60), .85)
    figure("Shirt", "Shirt", "Overall", "Boots", w=1.08, arm=1.08, hand="Glove")
    shell([(.80, .188, .128), (.90, .172, .114), (1.10, .170, .114)], "Overall", w=1.08, grow=.010)
    box((0, 1.205, .128), (.215, .220, .018), "Overall"); box((0, 1.190, .139), (.110, .090, .008), "Overall")
    for s in (-1, 1):
        limb([((s * .095, 1.300, .130), .014), ((s * .098, 1.400, .104), .015), ((s * .092, 1.462, .030), .015), ((s * .080, 1.420, -.090), .015), ((s * .060, 1.200, -.130), .015)], "Overall", seg=10)
        ball((s * .094, 1.300, .142), (.011, .011, .005), "Brass", "Body", seg=10)
        box((s * .050, 1.485, .064), (.048, .014, .052), "Shirt", roll=s * -.55, yaw=s * .5)
    head(eye=(84, 62, 38), brow_h=.0105, brow_tilt=.16, jaw=.076, mouth=.024)
    cap(front=1.705, slope=1.0, back=1.605, grow=.008)
    # wide straw hat
    ball((0, 1.722, -.006), (.205, .013, .205), "Straw", seg=36)
    shell([(1.722, .108, .114), (1.790, .098, .104), (1.822, .078, .082), (1.830, .001, .001)], "Straw", "Head", grow=.004)
    shell([(1.730, .110, .116), (1.758, .106, .112)], "Band", "Head", grow=.006)
    for s in (-1, 1):
        ball((s * .019, 1.603, .101), (.024, .0085, .0095), "Hair", seg=14)
        ball((s * .042, 1.594, .092), (.010, .012, .007), "Hair", seg=10)


def grace():
    common((108, 68, 46), (24, 18, 18), (138, 50, 58))
    mat("Jacket", (214, 146, 34), .75); mat("Tee", (34, 36, 44), .9); mat("Jeans", (42, 58, 88), .9); mat("Shoes", (232, 232, 230), .6)
    mat("Headset", (22, 22, 26), .35); mat("Foam", (12, 12, 14), .95); mat("Pass", (246, 246, 246), .4); mat("PassRed", (190, 36, 44), .4)
    figure("Tee", "Jacket", "Jeans", "Shoes", w=.91, arm=.88)
    shell(TORSO[:-1], "Jacket", w=.91, grow=.014, gap=lambda y: .040 + max(0, y - 1.10) * .10)
    for s in (-1, 1):
        tube((s * .062, 1.468, .074), (s * .010, 1.215, .126), .0035, .0035, "PassRed", "Body", 8)
    box((0, 1.175, .128), (.058, .080, .005), "Pass"); box((0, 1.202, .1305), (.056, .020, .005), "PassRed")
    head(lashes=True, eye=(44, 28, 20), jaw=.066, brow_h=.0055, brow_tilt=-.05, mouth=.026)
    cap(front=1.712, slope=1.0, grow=.014)
    # short natural curls
    for i in range(40):
        a, h = i * 2.39996, .15 + .85 * (i / 39)
        r = math.sqrt(max(0, 1 - h * h))
        x, z = .102 * r * math.sin(a), -.018 + .106 * r * math.cos(a)
        if z > .052 and h < .62:
            continue
        ball((x, 1.668 + .112 * h, z), .025, "Hair", seg=10)
    # broadcast headset
    ring((0, 1.675, -.004), .118, .007, "Headset", scale=(1.0, 1.06))
    for s in (-1, 1):
        ball((s * .112, 1.640, -.002), (.018, .034, .032), "Foam", seg=16)
        ball((s * .124, 1.640, -.002), (.010, .022, .022), "Headset", seg=14)
    limb([((.118, 1.622, .018), .0035), ((.092, 1.592, .080), .0032), ((.046, 1.580, .116), .0032)], "Headset", "Head", seg=8)
    ball((.040, 1.580, .119), (.011, .008, .009), "Foam", seg=10)


CAST = {"LadyVictoria": (victoria, .97), "JulianMoreau": (julian, 1.02), "ClaireBeaumont": (claire, .96),
        "NadiaOkafor": (nadia, .98), "ViktorKrol": (viktor, 1.06), "DevonReyes": (devon, 1.0),
        "MeeraIyer": (meera, .97), "AntonBrandt": (anton, 1.03), "RosaDelgado": (rosa, .97),
        "FarahQureshi": (farah, .98), "GretaLindqvist": (greta, 1.0), "RaviMenon": (ravi, 1.02),
        "KabirAnand": (kabir, 1.04), "TomasPereira": (tomas, 1.02), "GraceWhitlock": (grace, .98)}

for name, (build, scale) in CAST.items():
    if ARGS[1:] and name not in ARGS[1:]:
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats.clear(); parts.clear()
    build()
    root = bpy.data.objects.new(f"Suspect_{name}", None)
    bpy.context.scene.collection.objects.link(root)
    root.scale = (scale,) * 3
    for group in ("Head", "Body"):
        objs = parts[group]
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active
        o.name = o.data.name = group
        if group == "Head":  # pivot at the neck so the head can turn
            o.data.transform(Matrix.Translation(-to_bl(NECK)))
            o.location = to_bl(NECK)
        o.parent = root
    path = os.path.join(OUT, f"Suspect_{name}.glb")
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", export_yup=True, export_texcoords=False)
    print("BUILT", path, os.path.getsize(path), "tris", sum(len(p.vertices) - 2 for o in root.children for p in o.data.polygons))

"""Blender 4.5 – Paper City, folded paper cast. Run in an empty background session."""

import sys
from pathlib import Path
from math import cos, sin, tau, radians

import bpy
import bmesh
from mathutils import Vector as V, Matrix

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[2]
FBX = PROJECT / "Assets/Design/PaperCity/Resources/City/Cast"
INK, PAPER, ROSE, GOLD = "291F32", "FFF2D6", "E76367", "FFBB39"
RIM = "FFE1AA"
SIDES = ((-1, "R"), (1, "L"))
parts = {}


def material(rgb):
    name = "City_" + rgb
    m = bpy.data.materials.get(name)
    if not m:
        m = bpy.data.materials.new(name)
        channels = (int(rgb[i : i + 2], 16) / 255 for i in (0, 2, 4))
        m.diffuse_color = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in channels] + [1]
        m.roughness = 0.83
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = m.diffuse_color
        bsdf.inputs["Roughness"].default_value = m.roughness
    return m


def part(name="Body", pivot=(0, 0, 0)):
    global points, polys, colors
    points, polys, colors = [], [], []
    parts[name] = (V(pivot), points, polys, colors)


def shape(vertices, faces):
    start = len(points)
    points.extend(map(V, vertices))
    for indices, color in faces:
        polys.append(tuple(i + start for i in indices))
        colors.append(color)


def skin(rings, color, caps=None):
    n = len(rings[0])
    last = n * (len(rings) - 1)
    caps = caps or (color, color)
    faces = [(range(n), caps[0]), (range(last, last + n), caps[1])]
    for k in range(0, last, n):
        for i in range(n):
            a, b = k + i, k + (i + 1) % n
            faces.append(((a, b, b + n, a + n), color))
    shape([v for ring in rings for v in ring], faces)


def cut(c, w, d, trim=0.35):
    x, y, z = c
    return [
        (x + u * w, y + v * d, z)
        for u, v in (
            (trim - 1, -1),
            (1 - trim, -1),
            (1, trim - 1),
            (1, 1 - trim),
            (1 - trim, 1),
            (trim - 1, 1),
            (-1, 1 - trim),
            (-1, trim - 1),
        )
    ]


def block(color, *rows, trim=0.35):
    skin([cut((x, y, z), w, d, trim) for x, y, z, w, d in rows], color)


def diamond(ring, peak, underside, color, back=None):
    n = len(ring)
    shape(
        [*ring, peak, underside],
        [((i, (i + 1) % n, n + s), c) for s, c in enumerate([color, back or color]) for i in range(n)],
    )


def sheet(color, outline, delta=(0, 0.009, 0), back=PAPER, edge=RIM):
    skin([outline, [V(p) + V(delta) for p in outline]], edge, (color, back))


def flap(color, outline, delta, back=PAPER, edge=RIM):
    # Lift the outer ply off its base so the two do not share a depth value.
    sheet(color, [V(p) - V(delta) * 0.25 for p in outline], delta, back, edge)


def tube(color, a, b, r, end=None, n=8):
    axis = (V(b) - V(a)).normalized()
    x = axis.orthogonal().normalized()
    y = axis.cross(x)
    ring = [x * cos(i * tau / n) + y * sin(i * tau / n) for i in range(n)]
    skin([[V(c) + v * s for v in ring] for c, s in [(a, r), (b, end if end is not None else r)]], color)


def spot(color, center, width, height, n=12, depth=0.006):
    x, y, z = center
    sheet(
        color,
        [(x + width * cos(tau * i / n), y, z + height * sin(tau * i / n)) for i in range(n)],
        (0, depth, 0),
        color,
        color,
    )


def stroke(color, a, b, width, tip=None):
    cross = (V(b) - V(a)).cross(V((0, 1, 0))).normalized()
    d, e = cross * width, cross * (width if tip is None else tip)
    sheet(color, [V(a) - d, V(a) + d, V(b) + e, V(b) - e], (0, 0.004, 0), color, color)


def eyes(y, z, spread, size, angry=False, blush=True):
    for s, _ in SIDES:
        x = spread * s
        spot(INK, (x, y, z), 0.71 * size, size)
        spot(PAPER, (x - 0.19 * size, y - 0.003, z + 0.42 * size), 0.22 * size, 0.22 * size, 7)
        if angry:
            stroke(
                INK,
                (x - 1.42 * size * s, y - 0.005, z + 0.52 * size),
                (x + 1.5 * size * s, y - 0.005, z + 1.77 * size),
                size * 0.29,
                size * 0.21,
            )
        if blush:
            for i in range(3):
                u = x + s * (0.68 + i * 0.46) * size
                stroke(ROSE, (u, y, z - size * 1.52), (u + 0.43 * size, y, z - size * 0.71), size * 0.14, size * 0.1)


def smile(y, z, width, happy=1):
    path = [(width * t, y, z + width * 0.48 * t * t * happy) for t in (-1, -0.66, -0.33, 0, 0.33, 0.66, 1)]
    for a, b in zip(path, path[1:]):
        stroke(INK, a, b, 0.012)


def inlay(color, outline, normal, lift=0.007):
    front = [V(p) + normal * lift for p in outline]
    sheet(color, front, -normal * (lift + 0.002), color, color)


def facet(a, b, c, out):
    a, b, c = map(V, (a, b, c))
    normal = (b - a).cross(c - a).normalized()
    return normal if normal.dot(V(out)) >= 0 else -normal


def crease(color, a, b, normal, width=0.006, taper=0.65):
    a, b = V(a), V(b)
    cross = (b - a).normalized().cross(normal) * width
    inlay(color, [a + cross, b + cross * taper, b - cross * taper, a - cross], normal)


def hatch(a, b, c, out, color=PAPER):
    # Three tapered brush strokes anchored on a folded triangle.
    a, b, c = map(V, (a, b, c))
    normal = facet(a, b, c, out)
    for i in range(3):
        start = a.lerp(b, 0.25 + 0.24 * i)
        crease(color, start.lerp(c, 0.13), start.lerp(c, 0.65 - 0.12 * i), normal, 0.012, 0.22)


def blossom(center, radius, normal, color, petals=5):
    u = normal.orthogonal().normalized()
    v = normal.cross(u)
    center = V(center)
    for i in range(petals):
        a = tau * i / petals
        axis = (u * cos(a) + v * sin(a)) * radius
        width = axis.cross(normal) * 0.33
        inlay(
            color,
            [center + axis * 0.15, center + axis * 0.65 + width, center + axis, center + axis * 0.65 - width],
            normal,
        )


def turn_yaw(first, center, degrees):
    pivot = V(center)
    rot = Matrix.Rotation(radians(degrees), 3, "Z")
    points[first:] = [pivot + rot @ (v - pivot) for v in points[first:]]


def Frog():
    pea, leaf, moss, lime = "9AC83E", "73A83E", "43753C", "C1D957"
    block("F9D886", (0, 0.06, 0.12, 0.19, 0.32), (0, -0.06, 0.40, 0.35, 0.37), (0, -0.15, 0.63, 0.36, 0.33))
    diamond(
        [(-0.38, 0.05, 0.45), (0, 0.57, 0.23), (0.38, 0.05, 0.45), (0, -0.36, 0.71)],
        (0, 0.12, 0.73),
        (0, 0.02, 0.17),
        leaf,
        moss,
    )
    block(
        pea,
        (0, -0.31, 0.52, 0.33, 0.23),
        (0, -0.31, 0.62, 0.48, 0.30),
        (0, -0.35, 0.81, 0.45, 0.26),
        (0, -0.25, 0.94, 0.33, 0.21),
    )
    for s, _ in SIDES:
        # The back is a tucked double kite. Its pale reverse stops before the legs.
        spine, tail, shoulder = (0, -0.024, 0.872), (0, 0.572, 0.202), (s * 0.409, -0.064, 0.653)
        peak = (s * 0.218, 0.254, 0.671)
        diamond([spine, shoulder, (s * 0.385, 0.334, 0.328), tail], peak, (s * 0.2, 0.12, 0.44), pea, leaf)
        flap(leaf, [spine, tail, peak], (0, -0.019, -0.021), moss, lime)
        normal = facet(spine, tail, peak, (0, 1, 1))
        crease(lime, V(spine).lerp(peak, 0.085), V(tail).lerp(peak, 0.085), normal, 0.016)
        hatch(spine, peak, tail, (0, 1, 1), PAPER)
        diamond(
            [(0, -0.08, 0.82), (s * 0.427, -0.154, 0.772), (s * 0.284, -0.055, 0.549)],
            (s * 0.242, 0.025, 0.711),
            (s * 0.141, -0.19, 0.686),
            pea,
            leaf,
        )
        block(
            leaf,
            (s * 0.266, -0.29, 0.80, 0.17, 0.22),
            (s * 0.282, -0.29, 1.05, 0.157, 0.18),
            (s * 0.275, -0.24, 1.17, 0.085, 0.12),
        )
        diamond(
            [(s * 0.126, -0.122, 0.88), (s * 0.402, -0.122, 0.88), (s * 0.276, -0.116, 1.163)],
            (s * 0.261, -0.019, 0.997),
            (s * 0.281, -0.214, 1.02),
            pea,
            moss,
        )
        spot(PAPER, (s * 0.275, -0.502, 0.983), 0.132, 0.14, 7, 0.087)
        spot(INK, (s * 0.259, -0.515, 0.99), 0.069, 0.093)
        spot(PAPER, (s * 0.259 - 0.021, -0.52, 1.035), 0.019, 0.022)
        for i in range(3):
            x = s * (0.218 + i * 0.037)
            stroke(ROSE, (x, -0.618, 0.709), (x + 0.032, -0.618, 0.772), 0.011)
        a, b, c = (s * 0.21, -0.37, 0.51), (s * 0.33, -0.54, 0.07), (s * 0.425, -0.485, 0.28)
        diamond([a, b, (s * 0.46, -0.44, 0.05), (s * 0.43, -0.25, 0.37)], c, (s * 0.286, -0.33, 0.24), pea, leaf)
        hatch(b, c, a, (s, -1, 0))
        sheet(
            lime,
            [
                (s * x, y, 0.025 if i > 0 else 0.125)
                for i, (x, y) in enumerate(
                    (
                        (0.36, -0.41),
                        (0.206, -0.682),
                        (0.325, -0.62),
                        (0.375, -0.773),
                        (0.44, -0.633),
                        (0.577, -0.71),
                        (0.476, -0.519),
                    )
                )
            ],
            (0, 0, -0.024),
            leaf,
        )
    sheet(
        INK,
        [
            (-0.16, -0.619, 0.756),
            (-0.11, -0.619, 0.664),
            (0, -0.619, 0.63),
            (0.108, -0.619, 0.667),
            (0.159, -0.619, 0.762),
        ],
        (0, 0.014, 0),
        INK,
        INK,
    )
    sheet(
        ROSE,
        [(-0.099, -0.623, 0.682), (0, -0.623, 0.646), (0.092, -0.623, 0.683), (0, -0.623, 0.703)],
        (0, 0.005, 0),
        ROSE,
        ROSE,
    )
    for s, side in SIDES:
        part("hind_" + side, (s * 0.29, 0.16, 0.29))
        hip = (s * 0.19, 0.08, 0.23)
        ankle = (s * 0.34, 0.54, 0.11)
        knee = (s * 0.59, 0.135, 0.777)
        rim = (s * 0.775, 0.391, 0.425)
        fold = (s * 0.484, 0.465, 0.492)
        diamond([hip, ankle, rim, knee], (s * 0.56, -0.075, 0.417), fold, pea, leaf)
        flap(pea, [knee, fold, rim], (0, -0.017, -0.015), moss, lime)
        hatch(fold, rim, knee, (s, 1, 1))
        crease(lime, knee, rim, facet(knee, rim, fold, (s, 1, 1)), 0.009)
        flap(moss, [rim, fold, ankle], (0, -0.023, -0.01), leaf, lime)
        diamond(
            [ankle, (s * 0.73, 0.41, 0.42), (s * 0.81, 0.60, 0.075), (s * 0.52, 0.632, 0.047)],
            (s * 0.668, 0.485, 0.129),
            (s * 0.635, 0.61, 0.187),
            leaf,
            moss,
        )
        sheet(
            lime,
            [
                (s * x, y, z)
                for x, y, z in (
                    (0.483, 0.57, 0.121),
                    (0.475, 0.744, 0.012),
                    (0.574, 0.69, 0.012),
                    (0.663, 0.806, 0.012),
                    (0.705, 0.696, 0.012),
                    (0.816, 0.756, 0.012),
                    (0.736, 0.51, 0.11),
                )
            ],
            (0, 0, -0.012),
            leaf,
        )


def Turtle():
    teal, aqua, blue, indigo = "3E9985", "74C5AC", "3F66AB", "243469"
    block(teal, (0, 0, 0.12, 0.31, 0.39), (0, 0.04, 0.30, 0.523, 0.556), (0, 0, 0.62, 0.31, 0.39))
    for s, _ in SIDES:
        for t in (-1, 1):
            block(
                teal,
                (s * 0.50, t * 0.442, 0, 0.16, 0.169),
                (s * 0.459, t * 0.416, 0.135, 0.172, 0.177),
                (s * 0.291, t * 0.228, 0.37, 0.14, 0.145),
            )
            a, b, c = (s * 0.381, t * 0.626, 0.014), (s * 0.598, t * 0.631, 0.014), (s * 0.467, t * 0.563, 0.267)
            sheet(aqua, [a, b, c], (0, -t * 0.06, -0.017), teal, PAPER)
            hatch(a, b, c, (s, t, 1))
    diamond(
        [(-0.14, 0.42, 0.18), (0.14, 0.42, 0.18), (0, 0.839, 0.16)], (0, 0.57, 0.36), (0, 0.60, 0.128), aqua, teal
    )
    block(
        teal,
        (0.05, -0.417, 0.28, 0.126, 0.165),
        (0.139, -0.493, 0.71, 0.188, 0.196),
        (0.156, -0.501, 0.926, 0.161, 0.148),
    )
    block(
        aqua,
        (0.184, -0.54, 0.533, 0.149, 0.153),
        (0.194, -0.581, 0.635, 0.289, 0.227),
        (0.194, -0.566, 0.893, 0.293, 0.242),
        (0.157, -0.542, 1.021, 0.17, 0.166),
    )
    for s, _ in SIDES:
        diamond(
            [
                (0.177 + s * 0.133, -0.48, 0.926),
                (0.185 + s * 0.285, -0.564, 0.885),
                (0.175 + s * 0.236, -0.502, 0.625),
            ],
            (0.178 + s * 0.31, -0.457, 0.754),
            (0.175 + s * 0.211, -0.629, 0.808),
            aqua,
            teal,
        )
    start = len(points)
    eyes(-0.818, 0.802, 0.125, 0.056)
    smile(-0.819, 0.701, 0.065)
    points[start:] = [v + V((0.194, 0, 0)) for v in points[start:]]
    n = 8

    def rim(r, z):
        return [V((r * sin((i + 0.5) * tau / n), 0.091 + r * cos((i + 0.5) * tau / n), z)) for i in range(n)]

    # Narrow gaps between overlapping scale panels expose the dark lining.
    skin([rim(0.64, 0.305), rim(0.692, 0.44), rim(0.524, 0.827), rim(0.288, 1.012)], indigo)
    skin([rim(0.65, 0.301), rim(0.713, 0.357), rim(0.697, 0.427)], GOLD)
    a, b, c = rim(0.746, 0.37), rim(0.591, 0.821), rim(0.334, 1.017)
    for i in range(n):
        j = (i + 1) % n
        center = (a[i] + a[j] + b[j] + b[i]) * 0.25
        out = V((center.x, center.y - 0.091, 0.354)).normalized()
        tile = [p.lerp(center, 0.072) for p in (a[i], a[j], b[j], b[i])]
        p, q, r, t = tile
        peak = center + out * 0.092
        diamond(tile, peak, center - out * 0.048, blue if i % 2 else "345394", indigo)
        normal = facet(p, q, peak, out)
        crease("8DBBDF", p.lerp(peak, 0.074), q.lerp(peak, 0.074), normal, 0.011, 1)
        if i % 2:
            hatch(q, p, peak, out)
        else:
            blossom((q + r + peak) / 3, 0.066, facet(q, r, peak, out), GOLD)
        scale = [b[i], b[j], c[j], c[i]]
        mid = sum(scale, V()) * 0.25
        scale = [v.lerp(mid, 0.075) + out * 0.017 for v in scale]
        sheet("5A85C7" if i % 2 else blue, scale, -out * 0.031, indigo, "8DBBDF")
        normal = facet(*scale[:3], out)
        blossom(mid + out * 0.017, 0.075, normal, GOLD, 6)
    top = [V((v.x * 0.925, 0.091 + (v.y - 0.091) * 0.925, 1.027)) for v in c]
    skin([rim(0.309, 0.998), top], indigo, (indigo, blue))
    blossom((0, 0.091, 1.027), 0.159, V((0, 0, 1)), GOLD, 6)


def Crane():
    coral, red, pink = "EF554F", "AE3143", "FF8667"
    diamond(
        [
            (-0.223, -0.19, 0.353),
            (0, -0.395, 0.128),
            (0.223, -0.19, 0.353),
            (0.204, 0.118, 0.31),
            (0, 0.404, 0.22),
            (-0.204, 0.118, 0.31),
        ],
        (0, 0.019, 0.761),
        (0, -0.033, 0),
        coral,
        PAPER,
    )
    block(PAPER, (0, -0.139, 0, 0.086, 0.175), (0, -0.233, 0.383, 0.146, 0.204), (0, -0.377, 1.029, 0.076, 0.085))
    for s, _ in SIDES:
        diamond(
            [(0, -0.296, 1.056), (s * 0.084, -0.333, 0.993), (s * 0.124, -0.146, 0.372), (0, -0.013, 0.348)],
            (s * 0.038, -0.163, 0.674),
            (s * 0.01, -0.313, 0.564),
            INK,
            red,
        )
        sheet(RIM, [(s * 0.118, -0.09, 0.368), (0, -0.26, 0.934), (0, 0.01, 0.355)], (0, -0.019, 0), GOLD)
    tail = [(-0.11, 0.141, 0.296), (0.109, 0.141, 0.296), (0.013, 0.764, 1.026)]
    diamond(tail, (0, 0.415, 0.762), (0, 0.472, 0.617), coral, red)
    for s, _ in SIDES:
        sheet(pink, [(0.013, 0.764, 1.026), (s * 0.148, 0.361, 0.335), (0, 0.474, 0.605)], (0, -0.019, 0), red)
    first = len(points)
    block(
        PAPER,
        (0, -0.423, 0.921, 0.091, 0.132),
        (0, -0.454, 1.037, 0.137, 0.172),
        (0, -0.451, 1.16, 0.135, 0.17),
        (0, -0.421, 1.229, 0.09, 0.11),
    )
    block(coral, (0, -0.43, 1.165, 0.129, 0.15), (0, -0.421, 1.245, 0.085, 0.106))
    diamond(
        [(-0.091, -0.54, 1.028), (0.091, -0.54, 1.028), (0, -0.847, 0.927)],
        (0, -0.601, 1.121),
        (0, -0.581, 0.978),
        INK,
    )
    for s, _ in SIDES:
        sheet(
            INK,
            [
                (s * 0.134, -0.518, 1.105),
                (s * 0.137, -0.317, 1.164),
                (s * 0.089, -0.278, 1.093),
                (s * 0.077, -0.287, 0.968),
                (s * 0.128, -0.42, 1.027),
            ],
            (-s * 0.024, 0, 0),
            red,
            INK,
        )
        tube(INK, (s * 0.133, -0.54, 1.114), (s * 0.144, -0.54, 1.114), 0.039, n=10)
        tube(PAPER, (s * 0.143, -0.545, 1.129), (s * 0.146, -0.545, 1.129), 0.01, n=8)
        hatch((s * 0.139, -0.493, 1.019), (s * 0.139, -0.568, 1.019), (s * 0.139, -0.394, 1.108), (s, 0, 0), ROSE)
        crease(GOLD, (s * 0.063, -0.628, 1.045), (0, -0.811, 0.958), V((s, 0, 0)), 0.005, 0.3)
    turn_yaw(first, (0, -0.377, 1), -61)
    for s, side in SIDES:
        part("wing_" + side, (s * 0.119, 0, 0.39))
        ridge = (s * 0.471, -0.126, 0.693)
        root = (s * 0.108, -0.26, 0.352)
        elbow = (s * 0.179, -0.34, 0.592)
        tip = (s * 0.845, 0.272, 1.143)
        fan = (s * 0.336, 0.409, 0.391)
        foot = (s * 0.116, 0.136, 0.279)
        back = (s * 0.382, 0.235, 0.728)
        diamond([root, elbow, tip, fan, foot], ridge, back, coral, red)
        flap(pink, [elbow, tip, ridge], (0, 0, -0.016), red)
        flap(coral, [tip, fan, back], (0, -0.014, -0.011), red)
        normal = facet(tip, fan, back, (0, 1, 1))
        crease(RIM, V(tip).lerp(back, 0.085), V(fan).lerp(back, 0.085), normal, 0.007, 1)
        hatch(back, fan, tip, (0, 1, 1))
        normal = facet(elbow, tip, back, (0, 1, 1))
        blossom((V(elbow) + V(tip) + V(back)) / 3, 0.083, normal, PAPER)
        normal = facet(elbow, ridge, tip, (0, -1, 1))
        blossom((V(elbow) + V(ridge) + V(tip)) / 3, 0.068, normal, PAPER)
        crease(PAPER, V(elbow).lerp(ridge, 0.096), V(tip).lerp(ridge, 0.096), normal, 0.009)
        hatch(root, elbow, ridge, (0, -1, 1))
        sheet(red, [root, ridge, (s * 0.221, 0.114, 0.272)], (-s * 0.013, 0, 0.011), PAPER, pink)
        flap(red, [fan, foot, back], (-s * 0.019, -0.012, 0), PAPER, pink)


def Lion():
    red, russet, orange = "CC4D28", "9F3526", "FA9B33"
    block(GOLD, (0, 0.161, 0.251, 0.21, 0.33), (0, 0.116, 0.423, 0.327, 0.489), (0, 0.082, 0.719, 0.281, 0.387))
    for s, _ in SIDES:
        for t in (-1, 1):
            block(
                orange,
                (0.268 * s, 0.111 + t * 0.379, 0, 0.114, 0.139),
                (0.255 * s, 0.15 + t * 0.379, 0.118, 0.117, 0.13),
                (0.214 * s, 0.14 + t * 0.32, 0.429, 0.117, 0.113),
            )
            a, b, c = (
                (s * 0.146, 0.119 + t * 0.532, 0.056),
                (s * 0.363, 0.119 + t * 0.528, 0.057),
                (s * 0.324, 0.103 + t * 0.39, 0.372),
            )
            sheet(GOLD, [a, b, c], (0, -t * 0.023, -0.026), orange)
            hatch(a, b, c, (0, t, 1))
        diamond(
            [(0, 0.34, 0.717), (s * 0.309, 0.312, 0.498), (s * 0.233, 0.502, 0.396), (0, 0.594, 0.432)],
            (s * 0.151, 0.51, 0.601),
            (s * 0.104, 0.362, 0.396),
            GOLD,
            orange,
        )
    tube(GOLD, (0, 0.48, 0.39), (0.412, 0.805, 0.647), 0.056, 0.048, 5)
    tube(GOLD, (0.412, 0.805, 0.647), (0.451, 0.771, 0.891), 0.047, 0.042, 5)
    diamond(
        [(0.305, 0.784, 0.897), (0.459, 0.79, 1.066), (0.562, 0.74, 0.92), (0.461, 0.775, 0.784)],
        (0.423, 0.679, 0.926),
        (0.463, 0.878, 0.925),
        red,
        russet,
    )

    def ring(r, y, i):
        a = tau * i / 12
        return V((r * sin(a), y, 0.796 + r * cos(a)))

    skin(
        [
            [ring(radius, y, i) for i in range(12)]
            for radius, y in ((0.282, -0.477), (0.487, -0.297), (0.405, -0.047), (0.274, 0.093))
        ],
        russet,
    )
    for i in range(12):
        a, b, c, d = (
            ring(0.411, -0.414, i - 0.58),
            ring(0.581, -0.256, i),
            ring(0.411, -0.414, i + 0.58),
            ring(0.306, 0.119, i),
        )
        front, back = ring(0.352, -0.537, i), ring(0.424, 0.101, i)
        color = red if i % 2 else "E96A2E"
        diamond([a, b, c, d], front, back, color, russet)
        flap(color, [b, c, back], (0, -0.013, 0), russet, orange)
        crease(orange, b, back, facet(b, c, back, (0, 1, 1)), 0.008)
        if i % 3 == 0:
            hatch(a, front, b, (0, -1, 0))
            hatch(c, back, b, (0, 1, 0))
    block(
        orange,
        (0, -0.442, 0.556, 0.181, 0.14),
        (0, -0.47, 0.73, 0.339, 0.206),
        (0, -0.47, 0.997, 0.311, 0.206),
        (0, -0.392, 1.13, 0.215, 0.165),
    )
    for s, _ in SIDES:
        diamond(
            [(s * 0.183, -0.542, 1.025), (s * 0.358, -0.552, 1.186), (s * 0.39, -0.553, 0.958)],
            (s * 0.285, -0.628, 1.041),
            (s * 0.311, -0.382, 1.012),
            GOLD,
        )
        sheet(
            red,
            [(s * 0.275, -0.625, 1.047), (s * 0.348, -0.579, 1.147), (s * 0.367, -0.585, 1.016)],
            (0, 0.021, 0),
            orange,
            ROSE,
        )
        for i in range(3):
            x = s * (0.163 + i * 0.026)
            stroke(ROSE, (x, -0.682, 0.804), (x + 0.019, -0.682, 0.842), 0.009)
    eyes(-0.686, 0.898, 0.145, 0.051, False, False)
    block("FFDC91", (0, -0.66, 0.594, 0.095, 0.085), (0, -0.69, 0.706, 0.185, 0.108), (0, -0.67, 0.811, 0.136, 0.116))
    sheet(INK, [(-0.085, -0.812, 0.815), (0.085, -0.812, 0.815), (0, -0.812, 0.727)], (0, 0.028, 0), INK, INK)
    smile(-0.811, 0.685, 0.082)


def Broom():
    amber, straw, ribbon, purple = "E48C2D", "FFC342", "903872", "5B265D"
    block(amber, (0, 0, 0.047, 0.479, 0.259), (0, 0, 0.51, 0.309, 0.239), (0, 0, 0.776, 0.112, 0.12))
    tube("AB6433", (0, 0, 0.6), (0.27, 0.075, 1.428), 0.095, 0.079)
    tube(ribbon, (0.18, 0.05, 1.155), (0.196, 0.054, 1.202), 0.091)
    tube(purple, (0.16, 0.045, 1.096), (0.167, 0.047, 1.115), 0.091)
    tube(GOLD, (0.244, 0.066, 1.349), (0.254, 0.071, 1.38), 0.087)
    tube("F5A33B", (0, 0, 0.63), (0.057, 0.014, 0.865), 0.14, 0.103)

    def straw_at(j, r, d, z):
        a = tau * j / 18
        return V((sin(a) * r, -cos(a) * d, z))

    for i in range(18):
        base = 0.02 * (abs(i % 3 - 1))
        left = straw_at(i - 0.59, 0.635, 0.368, base + 0.009)
        right = straw_at(i + 0.59, 0.635, 0.368, base + 0.009)
        center = straw_at(i, 0.638, 0.394, base)
        top = straw_at(i, 0.157, 0.128, 0.753)
        color = straw if i % 2 else "FFAC31"
        diamond(
            [top, left, center, right],
            straw_at(i, 0.412, 0.267, 0.428),
            straw_at(i, 0.325, 0.189, 0.292),
            color,
            amber,
        )
        a, b = (p.lerp(top, 0.76) for p in (left, right))
        normal = facet(left, right, a, (left.x, left.y, 1))
        sheet(color, [a, left, right, b], -normal * 0.022, amber, RIM)
        crease(GOLD, left.lerp(right, 0.096), a.lerp(b, 0.096), normal, 0.009)
        if i % 3:
            hatch(left, right, straw_at(i, 0.412, 0.267, 0.428), (left.x, left.y, 1))
    sheet(
        straw,
        [
            (-0.255, -0.331, 0.228),
            (-0.176, -0.331, 0.528),
            (0, -0.331, 0.636),
            (0.188, -0.331, 0.518),
            (0.267, -0.331, 0.215),
            (0, -0.331, 0.14),
        ],
        (0, 0.086, 0.04),
        amber,
    )
    eyes(-0.344, 0.407, 0.102, 0.049, True)
    smile(-0.348, 0.279, 0.066)
    for s, _ in SIDES:
        a, b, c, d = (
            (0, -0.232, 0.721),
            (s * 0.302, -0.237, 0.915),
            (s * 0.382, -0.189, 0.866),
            (s * 0.386, -0.206, 0.622),
        )
        mid = (s * 0.225, -0.364, 0.751)
        diamond([a, b, c, d], mid, (s * 0.243, -0.042, 0.725), ribbon, purple)
        crest = facet(b, c, mid, (0, -1, 1))
        crease(ROSE, b, mid, crest, 0.01)
        normal = facet(d, a, mid, (0, -1, 0))
        crease(purple, d, mid, normal, 0.032, 0.14)
        sheet(
            purple,
            [
                (0, -0.226, 0.703),
                (s * 0.399, -0.316, 0.371),
                (s * 0.391, -0.264, 0.516),
                (s * 0.524, -0.237, 0.511),
                (s * 0.142, -0.18, 0.742),
            ],
            (0, 0.026, 0),
            ribbon,
            ribbon,
        )
    block(ribbon, (0, -0.256, 0.633, 0.074, 0.069), (0, -0.263, 0.72, 0.093, 0.092), (0, -0.238, 0.805, 0.067, 0.077))
    spot(GOLD, (0, -0.369, 0.728), 0.062, 0.069, 4, 0.038)
    spot(purple, (0, -0.378, 0.728), 0.032, 0.036, 4, 0.012)


def Clip():
    orange, coral, wine = "F55A38", "FF8052", "B82D2A"
    pivot = (0, 0, 0.46)
    tube(wine, (0, -0.207, 0.46), (0, 0.207, 0.46), 0.107, n=12)
    for s, _ in SIDES:
        c = V((0, s * 0.225, 0.46))
        ring = [c + V((sin(i * tau / 20), 0, cos(i * tau / 20))) * 0.098 for i in range(20)]
        for a, b in zip(ring, ring[1:] + ring[:1]):
            tube("EDD39B", a, b, 0.024, n=6)
        for t in (1, -1):
            tube("EDD39B", c + V((0.098 * t, 0, 0)), c + V((0.214 * t, 0, 0.26 * t)), 0.022)
        tube(INK, (0, s * 0.21, 0.46), (0, s * 0.222, 0.46), 0.066, n=12)
    for t, name in [(1, "upper"), (-1, "lower")]:
        part(name, pivot)

        def jaw(x, z, y=-0.185):
            return V((x, y, 0.46 + t * z))

        profile = [
            (-0.777, 0.221),
            (-0.717, 0.388),
            (-0.483, 0.455),
            (-0.13, 0.321),
            (0.769, 0.39),
            (0.791, 0.213),
            (0.117, 0.017),
            (-0.118, 0.015),
            (-0.254, 0.13),
            (-0.498, 0.197),
        ]

        def profile_at(y):
            return [jaw(x, z, y) for x, z in profile]

        skin([profile_at(-0.185), profile_at(0.185)], wine, (orange, coral))
        # Fold the wrapper around the outside edge, leaving the clamping faces dark.
        for j in (0, 1, 2, 3, 4):
            a, b = profile_at(-0.185)[j : j + 2]
            c, d = profile_at(0.185)[j : j + 2]
            normal = facet(a, b, d, (0, 0, t) if j in (1, 2, 3) else (-1 if j == 0 else 1, 0, 0))
            inlay(coral, [a, b, d, c], normal, 0.008)
            for u in (0.15, 0.79):
                crease(RIM, a.lerp(c, u) + normal * 0.009, b.lerp(d, u) + normal * 0.009, normal, 0.012, 1)
        for i in (0, 1, 3):
            a, b = profile_at(-0.198)[i : i + 2]
            crease(RIM, a, b, V((0, -1, 0)), 0.01, 0.8)
        sheet(
            coral,
            [jaw(x, z, -0.193) for x, z in [(-0.117, 0.321), (0.769, 0.39), (0.791, 0.213), (0.104, 0.05)]],
            (0, 0.009, 0),
            wine,
        )
        crease(wine, jaw(-0.117, 0.321, -0.2), jaw(-0.191, 0.098, -0.2), V((0, -1, 0)), 0.011, 1)
        crease(RIM, jaw(-0.132, 0.321, -0.2), jaw(-0.206, 0.098, -0.2), V((0, -1, 0)), 0.006, 1)
        for i in range(3):
            x = 0.422 + 0.074 * i
            stroke(PAPER, jaw(x, 0.216 + i * 0.018, -0.203), jaw(x + 0.076, 0.308 + i * 0.01, -0.203), 0.013, 0.006)
        for x in (-0.69, -0.651) if t == 1 else (-0.68, -0.619, -0.558):
            stroke(PAPER, jaw(x, 0.248, -0.201), jaw(x + 0.032, 0.282, -0.201), 0.009, 0.004)
        if t == 1:
            for x in (-0.58, -0.329):
                spot(INK, (x, -0.202, 0.759), 0.039, 0.056)
                spot(PAPER, (x - 0.012, -0.207, 0.782), 0.009, 0.01)
                s = -1 if x < -0.5 else 1
                stroke(INK, (x - 0.056 * s, -0.211, 0.787), (x + 0.081 * s, -0.211, 0.873), 0.018, 0.014)


def Eraser():
    pink, red, navy = "F88290", "CE4B63", "344D7E"
    for s, _ in SIDES:
        block(red, (0.216 * s, -0.027, 0, 0.127, 0.193), (0.191 * s, 0, 0.188, 0.107, 0.154))
        diamond(
            [(0.106 * s, -0.211, 0.023), (0.341 * s, -0.211, 0.018), (0.274 * s, -0.147, 0.17)],
            (0.243 * s, -0.245, 0.085),
            (0.205 * s, -0.131, 0.066),
            pink,
            red,
        )
    block(
        pink,
        (0, 0, 0.135, 0.317, 0.231),
        (0, 0, 0.213, 0.371, 0.244),
        (0, 0, 1.118, 0.371, 0.244),
        (0.031, 0.01, 1.242, 0.288, 0.195),
        trim=0.16,
    )
    block(PAPER, (0, 0, 0.145, 0.38, 0.257), (0, 0, 0.682, 0.38, 0.257), trim=0.151)
    block(navy, (0, 0, 0.193, 0.392, 0.264), (0, 0, 0.635, 0.392, 0.264), trim=0.151)
    for z in (0.234, 0.342):
        sheet(
            PAPER,
            [
                (-0.331, -0.269, z),
                (-0.331, -0.269, z + 0.052),
                (0.331, -0.269, z + 0.265),
                (0.331, -0.269, z + 0.213),
            ],
            (0, 0.007, 0),
            PAPER,
            PAPER,
        )
        for s in (-1, 1):
            inlay(
                PAPER,
                [
                    (s * 0.392, -0.222, z + 0.17),
                    (s * 0.392, -0.222, z + 0.215),
                    (s * 0.392, 0.222, z + 0.084),
                    (s * 0.392, 0.222, z + 0.035),
                ],
                V((s, 0, 0)),
            )
    sheet(
        "5478AF",
        [
            (-0.33, 0.27, 0.198),
            (-0.33, 0.27, 0.628),
            (0.119, 0.27, 0.628),
            (0.272, 0.27, 0.413),
            (0.112, 0.27, 0.197),
        ],
        (0, -0.011, 0),
        PAPER,
        RIM,
    )
    blossom((0.04, 0.274, 0.412), 0.124, V((0, 1, 0)), PAPER, 6)
    sheet(RIM, [(0.208, -0.269, 0.634), (0.33, -0.301, 0.517), (0.33, -0.269, 0.634)], (0, 0.026, 0), PAPER)
    hatch((0.196, -0.118, 1.242), (0.227, 0.145, 1.242), (-0.213, -0.131, 1.242), (0, 0, 1))
    eyes(-0.254, 0.956, 0.138, 0.059, True)
    smile(-0.258, 0.826, 0.079, -1)


def Queen():
    plum, velvet, purple, red, skincolor = "591E4B", "913472", "BB508F", "AB304E", "FFD1A2"
    block(plum, (0, 0.037, 0.016, 0.494, 0.38), (0, 0, 0.513, 0.131, 0.143), (0, 0, 0.667, 0.227, 0.162))
    n = 14

    def hem(i, r, z):
        return (sin(i * tau / n) * r, -cos(i * tau / n) * r * 0.82, z)

    for i in range(n):
        diamond(
            [hem(i, 0.125, 0.571), hem(i - 0.63, 0.541, 0.026), hem(i, 0.571, 0), hem(i + 0.63, 0.541, 0.026)],
            hem(i, 0.377, 0.228),
            hem(i, 0.306, 0.201),
            velvet if i % 2 else purple,
            plum,
        )
    for s, _ in SIDES:
        diamond(
            [
                (s * 0.153, -0.086, 0.683),
                (s * 0.382, 0.096, 0.597),
                (s * 0.64, 0.351, 0.019),
                (s * 0.238, -0.126, 0.115),
            ],
            (s * 0.46, -0.108, 0.239),
            (s * 0.252, 0.256, 0.351),
            red,
            plum,
        )
        a, b, c = (s * 0.153, -0.086, 0.683), (s * 0.238, -0.126, 0.115), (s * 0.46, -0.108, 0.239)
        normal = facet(a, b, c, (0, -1, 0))
        crease(GOLD, b, a, normal, 0.011)
        crease(GOLD, b, c, normal, 0.012)
        for pos, size in ((0.25, 0.04), (0.44, 0.035), (0.63, 0.024)):
            stem = V(b).lerp(c, 0.36).lerp(V(a), pos)
            blossom(stem, size, normal, GOLD, 4)
        block(
            plum,
            (s * 0.236, 0, 0.78, 0.073, 0.118),
            (s * 0.31, 0, 0.954, 0.122, 0.168),
            (s * 0.238, 0, 1.155, 0.111, 0.123),
        )
        diamond(
            [(0, -0.081, 0.61), (s * 0.296, -0.124, 0.616), (s * 0.243, -0.091, 0.794), (0, -0.153, 0.793)],
            (s * 0.111, -0.266, 0.69),
            (s * 0.128, 0.171, 0.726),
            PAPER,
            RIM,
        )
    block(
        skincolor,
        (0, -0.051, 0.755, 0.187, 0.134),
        (0, -0.066, 0.849, 0.238, 0.196),
        (0, -0.066, 1.105, 0.238, 0.196),
        (0, -0.024, 1.216, 0.179, 0.146),
    )
    block(plum, (0, 0.076, 0.795, 0.252, 0.146), (0, 0.024, 1.074, 0.304, 0.209), (0, -0.017, 1.239, 0.256, 0.219))
    diamond(
        [(-0.285, -0.247, 1.156), (-0.107, -0.284, 1.049), (0.257, -0.239, 1.158), (0, -0.171, 1.256)],
        (-0.08, -0.344, 1.169),
        (-0.091, -0.127, 1.115),
        velvet,
        plum,
    )
    eyes(-0.269, 0.945, 0.107, 0.044, True)
    smile(-0.273, 0.839, 0.049)
    for i in range(8):

        def crown(j, r, z):
            return (r * sin(j * tau / 8), -0.02 - r * cos(j * tau / 8), z)

        diamond(
            [
                crown(i - 0.5, 0.308, 1.178),
                crown(i, 0.335, 1.53 if i % 2 == 0 else 1.451),
                crown(i + 0.5, 0.308, 1.178),
            ],
            crown(i, 0.319, 1.249),
            crown(i, 0.22, 1.202),
            GOLD,
            "E28020",
        )
    skin([[crown(i - 0.5, r, z) for i in range(8)] for r, z in [(0.294, 1.127), (0.308, 1.21)]], "D97722")
    skin([[crown(i - 0.5, r, z) for i in range(8)] for r, z in [(0.304, 1.137), (0.309, 1.168)]], GOLD)
    for s, _ in SIDES:
        for i in range(3):
            begin = (s * (0.035 + i * 0.047), -0.05, 0.746)
            left = (s * (0.05 + i * 0.078), -0.19, 0.676)
            right = (s * (0.116 + i * 0.075), -0.172, 0.662)
            diamond(
                [left, begin, right],
                (s * (0.077 + i * 0.077), -0.273, 0.596),
                (s * (0.086 + i * 0.076), -0.184, 0.649),
                PAPER,
                RIM,
            )
    spot(GOLD, (0, -0.344, 1.222), 0.067, 0.084, 4, 0.061)
    spot(ROSE, (0, -0.35, 1.222), 0.045, 0.061, 4, 0.022)
    spot(GOLD, (0, -0.256, 0.553), 0.068, 0.081, 4, 0.102)
    spot(red, (0, -0.271, 0.553), 0.034, 0.051, 4, 0.03)
    tube(velvet, (-0.135, -0.073, 0.647), (-0.383, -0.259, 0.547), 0.122, 0.069, 5)
    tube(skincolor, (-0.329, -0.211, 0.557), (-0.416, -0.285, 0.555), 0.058, 0.061, 6)
    tube("925238", (-0.38, -0.278, 0.345), (-0.493, -0.305, 0.913), 0.035, 0.037, 6)
    tube(GOLD, (-0.465, -0.306, 0.736), (-0.496, -0.311, 0.926), 0.069, 0.063, 6)
    tube(RIM, (-0.496, -0.311, 0.926), (-0.513, -0.313, 1.018), 0.063, 0.01, 6)
    tube(INK, (-0.512, -0.313, 1.0), (-0.519, -0.315, 1.04), 0.019, 0.005, 6)


# Locked stage footprints, in Blender's X, Y, Z order.
CAST = {
    Frog: (1.632, 1.579, 1.17),
    Turtle: (1.3949, 1.661, 1.078),
    Crane: (1.69, 1.611, 1.245),
    Lion: (1.162, 1.689, 1.377),
    Broom: (1.2566, 0.73, 1.4522),
    Clip: (1.568, 0.4973, 0.91),
    Eraser: (0.784, 0.533, 1.242),
    Queen: (1.28, 0.9364, 1.53),
}


def mesh_for(name, pivot, vertices, faces, colors, collection):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([v - pivot for v in vertices], [], faces)
    palette = list(dict.fromkeys(colors))
    for rgb in palette:
        mesh.materials.append(material(rgb))
    for face, color in zip(mesh.polygons, colors):
        face.material_index = palette.index(color)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges), name
    assert min(f.calc_area() for f in bm.faces) > 1e-10, name
    uv = bm.loops.layers.uv.new("Paper")
    for f in bm.faces:
        n = f.normal
        axis = max(range(3), key=lambda j: abs(n[j]))
        for loop in f.loops:
            v = loop.vert.co + pivot
            loop[uv].uv = (v[(axis + 1) % 3], v[(axis + 2) % 3])
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    assert not mesh.validate(), name
    ob = bpy.data.objects.new(name, mesh)
    ob.location = pivot
    collection.objects.link(ob)
    return ob


def export(model):
    name = model.__name__
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    parts.clear()
    part()
    model()
    vertices = [v for pivot, verts, faces, palette in parts.values() for v in verts]
    for axis, size in enumerate(CAST[model]):
        values = [p[axis] for p in vertices]
        origin = min(values) if axis == 2 else 0
        scale = size / (max(values) - min(values))
        for p in vertices:
            p[axis] = (p[axis] - origin) * scale
    objects = []
    for key, args in parts.items():
        ob = mesh_for(name if key == "Body" else key, *args, col)
        ob.select_set(True)
        objects.append(ob)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(
        filepath=str(FBX / (name + ".fbx")),
        use_selection=True,
        object_types={"MESH"},
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_anim=False,
        mesh_smooth_type="OFF",
        use_triangles=True,
    )
    for ob in objects:
        ob.select_set(False)
    return objects


def position(rows, view="Front"):
    for i, group in enumerate(rows):
        offset = V(((i % 4 - 1.5) * 2.12, 1.93 if i < 4 else -1.93, 0))
        angle = {"Front": 22, "Back": 157, "Table": (166, 180, 192, 166, 10, 0, -10, 10)[i]}[view]
        rot = Matrix.Rotation(radians(angle), 4, "Z")
        for ob in group:
            ob.matrix_world = Matrix.Translation(offset) @ rot @ Matrix.Translation(parts_pivots[ob.name])


def preview(rows):
    scene = bpy.context.scene
    bpy.ops.mesh.primitive_plane_add(size=70, location=(0, 0, -0.002))
    bpy.context.object.data.materials.append(material("DFCDB4"))
    scene.world = bpy.data.worlds.new("Sky")
    scene.world.color = (0.56, 0.65, 0.82)
    for loc, power, radius in [((-3, -4, 7), 700, 4.2), ((4, 3, 5), 550, 3.8)]:
        bpy.ops.object.light_add(type="AREA", location=loc)
        lamp = bpy.context.object
        lamp.data.energy = power
        lamp.data.shape = "DISK"
        lamp.data.size = radius
        lamp.rotation_euler = (-V(loc)).to_track_quat("-Z", "Y").to_euler()
    bpy.ops.object.camera_add(location=(0, -12, 8.35))
    scene.camera = bpy.context.object
    scene.camera.rotation_euler = (V((0, 0, 0.635)) - scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = 8.55
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 4
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 2000
    scene.render.resolution_y = 1120
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    for view in ("Table", "Front", "Back"):
        position(rows, view)
        scene.render.filepath = str(HERE / (view + ".png"))
        bpy.ops.render.render(write_still=True)


def verify():
    for model in CAST:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        name = model.__name__
        bpy.ops.import_scene.fbx(filepath=str(FBX / (name + ".fbx")), use_anim=False)
        objects = list(bpy.context.selected_objects)
        vertices = [ob.matrix_world @ v.co for ob in objects for v in ob.data.vertices]
        x, y, z = zip(*vertices)
        dims = tuple(round(max(axis) - min(axis), 4) for axis in (x, y, z))
        print(
            "CHECK",
            name,
            dims,
            len(vertices),
            "vertices",
            [(o.name, tuple(round(a, 3) for a in o.location)) for o in objects],
        )
        assert abs(min(z)) < 0.0001 and (V(dims) - V(CAST[model])).length < 0.0002, name
        assert all((o.location - parts_pivots[o.name]).length < 0.0001 for o in objects), name
        assert all(p.area > 1e-10 for o in objects for p in o.data.polygons), name
        assert all(o.data.uv_layers.active and not o.data.validate() for o in objects)
        assert all(m.name.startswith("City_") for o in objects for m in o.data.materials)
        ink = [
            (o.matrix_world @ p.center).y
            for o in objects
            for p in o.data.polygons
            if o.data.materials[p.material_index].name == "City_" + INK
        ]
        assert min(ink) < -0.17 and sum(ink) < 0, name


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    FBX.mkdir(parents=True, exist_ok=True)
    rows = [export(m) for m in CAST]
    parts_pivots = {ob.name: ob.location.copy() for group in rows for ob in group}
    position(rows)
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "Cast.blend"), compress=True)
    verify()
    if "--preview" in sys.argv:
        bpy.ops.wm.open_mainfile(filepath=str(HERE / "Cast.blend"))
        rows = [list(bpy.data.collections[m.__name__].objects) for m in CAST]
        preview(rows)

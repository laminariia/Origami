"""An individually posed heart-leaf vine in a wheel-thrown cachepot."""
from math import cos, sin, radians, tau, pi
from random import Random
from surfaces import Form, Vector, Z, arc


def stem(f, root, base, a):
    """Cubic petiole: nearly vertical at the soil, swept at the blade."""
    start = Vector((root.x, root.y, 48))
    ctrl = start.lerp(base, .48)+Vector((-4*sin(a), 4*cos(a), 5))
    high = base.lerp(start, .33)+Z*8
    points = [start*(1-t)**3+ctrl*(3*(1-t)**2*t)+high*(3*t*t*(1-t))+base*t**3
              for t in arc(7, 0, 1)]
    f.wire(points, [1.32, 1.24, 1.2, 1.09, 1.03, .97, .87, .7], 'Stem', 7)


def blade(f, index, angle, reach, height, pitch, length, breadth, roll, yaw, light):
    """Closed blade with individually drooping tip, raised shoulders and fine midrib."""
    a, e, bank = radians(angle), radians(pitch), radians(roll)
    axis = Vector((cos(a), sin(a), 0))
    base = axis*reach + Z*height
    stem(f, (axis*11)*(1 if reach > 22 else .36), base, a)
    a += radians(yaw)
    axis = Vector((cos(a), sin(a), 0))
    tangent = Vector((-sin(a), cos(a), 0))
    forward = axis*cos(e) + Z*sin(e)
    up = Z*cos(e)-axis*sin(e)
    side = tangent*cos(bank)+up*sin(bank)
    up = forward.cross(side)
    curvature = .092+.024*sin(index)
    # distance along blade, half width, and setback at the heart-shaped lobes
    stations = [(0, .45, .105), (.057, .78, .122), (.17, .948, .06),
                (.29, 1, .025), (.43, .965, 0), (.58, .816, 0), (.725, .59, 0),
                (.862, .32, 0), (.941, .127, 0), (1, .012, 0)]
    rows = []
    for t, width, setback in stations:
        def point(u):
            x = length*(t-setback*(1.9*abs(u)-.91*u*u))
            y = breadth*.5*(u*width+.116*sin(pi*t)*sin(index))
            ridge = .108*abs(u)-.118*abs(u)**3
            wave = .023*sin(t*9+u*2.7+index)*abs(u)**2
            z = length*(curvature*sin(pi*t)-.103*t**5) + width*breadth*(ridge+wave)
            return base + forward*x + side*y + up*z
        row = [point(u) for u in (-1, -.76, -.37, 0, .37, .76, 1)]
        rows.append(row)
    f.skin([row+[p-up*.29 for p in row[::-1]] for row in rows],
           'LeafLight' if light else 'Leaf')
    vein = [row[3]+up*.07 for row in rows[:-1]]
    f.wire(vein, [.53, .47, .41, .36, .34, .27, .21, .16, .1], 'Stem', 5)
    for k in (1, 3, 5):
        for d in (-1, 1):
            # Two tapering flanks of a very fine vein. End within the leaf.
            r = .211-(k-.5)*.021
            f.wire([rows[k][3], rows[k+1][3+d]+up*.062, rows[k+2][3+2*d]],
                   [r, r*.78, .047], 'Stem', 4)


def plant():
    f = Form('Plant', 'Clay Glaze Soil Leaf LeafLight Stem')
    # Thick-edged saucer, bare terracotta foot, dipped glaze.
    f.turned([(27, 0), (30.4, .26), (32.7, 1.6), (34.08, 3.65), (34.68, 6.16),
              (34.67, 7.07), (34.33, 7.89), (33.4, 8.44), (32.47, 8.4),
              (31.7, 7.93), (31.11, 6.85), (30.52, 4.65), (29, 3.41), (27, 3.28)],
             'Clay', 48)
    profile = [(23.7, 3.24), (25.5, 3.48), (26.31, 4), (26.74, 4.8),
               (26.77, 7.79), (27.07, 8.91), (27.72, 10.1), (28.2, 10.62),
               (29.38, 12.62), (30.36, 16.25), (30.6, 18.11),
               (31.57, 34.13), (31.66, 41.98), (31.61, 43.27), (31.52, 43.82),
               (31.61, 44.37), (31.82, 50.84), (32.29, 54.07), (32.19, 54.91),
               (31.69, 55.8), (30.79, 56.26), (29.8, 56.25), (28.96, 55.73),
               (28.44, 54.88), (28.42, 53.88), (28.49, 46)]
    rings = []
    for r, z in profile:
        rows = []
        for a in arc(72)[:-1]:
            # Slight waver at lip, hand-carved flutes in the body.
            radius = r+(.51*cos(a*18) if 15 < z < 44 else 0)
            rows.append((radius*cos(a), radius*sin(a), z+.19*sin(3*a)*z/56))
        rings.append(rows)
    f.skin(rings, ['Clay']*9+['Glaze']*(len(rings)-10))
    f.turned([(28.59, 45.8), (28.59, 49.82), (26.98, 50.82), (22, 51.26), (13, 51.38)],
             'Soil', 28)
    rng = Random(21)
    for k in range(25):
        a, r = rng.random()*tau, 12+15*rng.random()
        radius = .72+1.29*rng.random()
        f.bead((r*cos(a), r*sin(a), 51.21-.89*(r/26)**4), radius,
               'Clay' if k%4==0 else 'Soil', 7, 5, height=radius*.69)
    # azimuth, reach, node height, pitch, length, width, roll, yaw, fresh growth
    layout = [
        (-106, 34, 69, -40, 43, 30, -15, 11, False),
        (-53, 38, 71, -18, 40, 24, 17, -12, False),
        (11, 36, 72, -21, 48, 34, 9, 18, False),
        (105, 33, 69, -20, 42, 34, -7, -15, False),
        (174, 36, 70, -21, 47, 31, 15, 13, True),
        (-146, 32, 85, 3, 48, 34, 13, -2, False),
        (-70, 21, 89, -12, 38, 28, -6, -8, True),
        (-14, 26, 93, -5, 46, 31, -15, -12, False),
        (48, 27, 88, 14, 44, 31, -11, 12, True),
        (137, 26, 93, 1, 46, 29, 17, 7, False),
        (18, 12, 107, 22, 38, 25, -23, -8, False),
        (85, 14, 107, 47, 36, 28, 12, -9, False),
        (163, 8, 106, 32, 35, 29, 17, -4, True),
        (-115, 9, 110, -11, 38, 26, -10, -6, False),
        (-58, 12, 72, -16, 25, 16, -24, 21, True),
        (-155, 9, 93, -23, 24, 19, 17, 26, False),
    ]
    for i, leaf in enumerate(layout):
        blade(f, i, *leaf)
    return f

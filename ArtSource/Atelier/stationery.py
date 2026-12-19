"""Working desk and the tools that fit the maple tray."""
from surfaces import Form, X, Y, Z, arc, rounded
from math import cos, sin, pi, tau


def star(f, x, y, z, w, h, slot):
    with f.at((x, y, z)):
        f.inlay([(cos(a)*w*(.38 if i%2 else 1), sin(a)*h*(.38 if i%2 else 1))
                 for i, a in enumerate(arc(8)[:-1])], slot)


def desk():
    # The long bench spans the widest view without moving the folding plane.
    f = Form('Desk', 'Oak Walnut')
    width, depth = 2800, 1440
    centre = 200
    with f.at((0,centre,0)):
        f.plate(width-16, depth-16, 28, -35, -28, 1.8, 'Walnut')
        f.plate(width-42, depth-42, 18, -38, -35, 1, 'Walnut')
    for s in (-1, 1):
        with f.at((0,centre+s*642,0)):
            f.plate(2576, 32, 4, -111, -38, 2, 'Walnut')
        with f.at((s*1320,centre,0)):
            f.plate(32, 1220, 4, -111, -38, 2, 'Walnut')
        for t in (-1, 1):
            with f.at((s*1320,centre+t*642,0)):
                f.skin([rounded(w,w,7,z,4) for w,z in
                        [(47,-740),(52,-736),(68,-116),(68,-38)]], 'Walnut')
    # Rotate vertical faces so the grain follows the timber.
    for i, face in enumerate(f.faces):
        pts = [f.vertices[j] for j in face]
        if len(pts) != 4 or abs(pts[1].z-pts[2].z) < .01:
            continue
        if min(p.z for p in pts) < -111:
            f.uv[i] = [(.5+p.z/1760, .38+.1*s) for p,(s,t) in zip(pts,f.uv[i])]
        else:
            edge = pts[1]-pts[0]
            axis = 0 if abs(edge.x) > abs(edge.y) else 1
            f.uv[i] = [(.5+p[axis]/1760, .91+p.z/880) for p in pts]
    # Mill a stepped undercut and a narrow, faceted roundover after glue-up.
    # Subpixel join lines are in the mipmapped normal map to avoid aliasing.
    profile = [(6,-28), (2,-25), (.55,-23), (0,-21), (0,-6),
               (.3,-4.1), (1.7,-2.35), (4.8,-.62), (7.2,0)]
    start = len(f.faces)
    with f.at((0,centre,0)):
        f.skin([rounded(width-2*k, depth-2*k, 36-k, z, 8) for k,z in profile],
               'Oak', flat=True)
    for i in range(start,len(f.faces)):
        pts = [f.vertices[j] for j in f.faces[i]]
        if i < start+2:
            f.uv[i] = [(.5+p.x/1760, .5+(p.y-185)/880) for p in pts]
        else:
            edge = pts[1]-pts[0]
            axis = 0 if abs(edge.x)>abs(edge.y) else 1
            f.uv[i] = [(.5+p[axis]/1760, .94+p.z/880) for p in pts]
    return f


def mat():
    f = Form('Mat', 'Linen Binding Thread', (368, 302))
    # Continuous convex binding around a level panel.
    prof = [(1.8, 0), (.72, .26), (.22, .82), (0, 1.65), (0, 2.45),
            (.3, 3.42), (.86, 4), (1.7, 4.27), (3.3, 4.27), (4.25, 4.12),
            (4.68, 3.94), (5, 3.88), (5.5, 4)]
    f.skin([rounded(368-2*k, 302-2*k, 17-k, z, 12) for k, z in prof],
           ['Binding']*11+['Linen'], flat=True, ends=('Binding', 'Linen'))
    # A saddle stitch follows the rounded corners at an even pitch.
    def stitch(x, y, a):
        with f.at((x, y, 4), spin=a):
            contour = [(-1.68, 0), (-1.38, -.28), (1.27, -.28), (1.68, 0),
                       (1.38, .28), (-1.27, .28)]
            row = f.add([(u, v, -.06) for u, v in contour])
            l, r = f.add([(-1.12, 0, .22), (1.12, 0, .22)])
            for tri in [(0, 1, l), (1, 2, l), (2, r, l), (2, 3, r), (3, 4, r),
                        (4, 5, r), (5, l, r), (5, 0, l)]:
                # The two crest vertices always follow the six edge vertices.
                f.face([row[i] if i < 6 else i for i in tri], 'Thread')
            f.face(row[::-1], 'Thread')
    for s in (-1, 1):
        for i in range(66):
            stitch((i-32.5)*334/66, s*143.2, 0)
        for i in range(53):
            stitch(s*176.2, (i-26)*268/53, pi/2)
        for t in (-1, 1):
            for a in arc(3, 0, pi/2)[:-1]:
                a += pi/12
                stitch(s*(167+9.2*cos(a)), t*(134+9.2*sin(a)), s*t*a+pi/2)
    return f


def tray():
    f = Form('Tray', 'Maple Felt Brass', (92, 212))
    # Single milled cavity. Rolled lips and the scooped foot catch a grazing light.
    prof = [(2, 0), (.9, .27), (.25, .92), (0, 1.92), (0, 8.44),
            (.21, 9.18), (.74, 9.73), (1.47, 10), (2.24, 10), (3, 9.76),
            (3.63, 9.13), (3.87, 8.37), (3.87, 3.38), (4.08, 2.65),
            (4.7, 2.07), (5.42, 1.9)]
    f.skin([rounded(92-2*k, 212-2*k, 12-k, z, 8) for k, z in prof], 'Maple', flat=True)
    # One scooped piece of maple, cut lengthwise from a single board.
    for i, face in enumerate(f.faces):
        pts = [f.vertices[j] for j in face]
        if i < 2 or abs(pts[2].z-pts[1].z) < .02:
            f.uv[i] = [(.41+p.y/1760, .40+p.x/880) for p in pts]
        elif abs(pts[1].y-pts[0].y) > abs(pts[1].x-pts[0].x):
            f.uv[i] = [(.41+p.y/1760, .40+(46*(1 if p.x>0 else -1)+p.z)/880) for p in pts]
        else:
            f.uv[i] = [(.19+p.x/1760, .31+p.z/880) for p in pts]
    f.plate(82.54, 202.54, 7.24, 1.88, 2.5, .25, 'Felt')
    for x in (-44.12, 44.12):
        for y in (-83, 83):
            with f.at((x, y, 10)):
                f.turned([(1.01, -.25), (1.01, .01), (.83, .11), (.52, .16)], 'Brass', 12)
    return f


def pencil():
    f = Form('Pencil', 'Lacquer Cedar Graphite Brass Rubber')
    with f.at((0, -87.5, 3.925), (0, 1, .004016)):
        # Shaved facets yield six shallow scallops where the round sharpened
        # wood meets the hexagonal lacquered shaft.
        facets = []
        for i in range(6):
            a = i*tau/6
            for t, r in [(-.14, 4.305), (-.06, 4.45), (0, 4.49), (.06, 4.45), (.14, 4.305),
                         (pi/6, 3.995)]:
                facets.append((r*cos(a+t), r*sin(a+t), r))
        def ring(z, r=None):
            return [(x*(r/k if r else 1), y*(r/k if r else 1), z) for x, y, k in facets]
        edge = [(x, y, 17.4+5.1*(k-4)) for x, y, k in facets]
        rings = [ring(0, .145), ring(.16, .264), ring(4.5, 1.17), edge,
                 ring(150.7), ring(151.46), ring(152.44), ring(153.14), ring(154.3), ring(155.1, 3.8)]
        f.skin(rings, 'Graphite Graphite Cedar Lacquer Brass Lacquer Brass Lacquer Lacquer'.split())
        # Crimped ferrule, rose eraser.
        profile = [(3.9, 154.36), (4.38, 154.36), (4.51, 154.58), (4.51, 155.2)]
        for base in (155.6, 163.6):
            for k in range(3):
                profile += [(4.42, base+k), (4.55, base+k+.23), (4.55, base+k+.57)]
        profile += [(4.49, 166.76), (4.25, 166.95), (3.98, 166.95),
                    (3.98, 173.85), (3.84, 174.35), (3.5, 174.74), (2.94, 175)]
        f.turned(profile, ['Brass']*(len(profile)-5)+['Rubber']*4)
        # Foil stamp on the flat facing up, with a matching rule.
        with f.at((0, -4.01, 133), -Y):
            star(f, 0, 0, 0, 1.54, 3.22, 'Brass')
            star(f, -.48, -5.3, 0, .8, 1.37, 'Brass')
            with f.at((0, -17, 0)):
                f.plate(.51, 16, .24, -.1, .02, .04, 'Brass', 2, 1)
    return f


def marker():
    f = Form('Marker', 'Ivory Ink Grip FeltTip')
    with f.at((0, -61, 6.5), Y):
        profile = []
        slots = []
        def band(slot, coords):
            slots.extend([slot]*(len(coords)-int(not profile)))
            profile.extend(coords)
        band('FeltTip', [(.32, 0), (.84, .19), (1.27, .66), (1.48, 1.32),
                         (1.67, 2.68), (1.67, 5.18)])
        band('Ink', [(2.41, 5.18), (2.68, 5.47), (3.18, 8.26), (3.18, 9.06)])
        band('Ivory', [(3.71, 9.06), (3.91, 9.28), (4.55, 14), (4.82, 15.1),
                       (5.23, 15.65), (6.14, 16.26), (6.34, 16.74), (6.34, 17.58)])
        band('Ink', [(6.5, 17.82), (6.5, 18.93), (6.23, 19.3)])
        for k in range(4):
            t = 19.3+1.64*k
            band('Grip', [(6.46, t+.24), (6.46, t+.97), (6.21, t+1.34), (6.21, t+1.64)])
        band('Grip', [(6.48, 26.31), (6.48, 28.1), (6.02, 34.8), (6.02, 38.14),
                      (6.21, 41.52), (6.48, 44.18), (6.48, 45.52), (6.26, 45.84)])
        band('Ivory', [(6.5, 46.14), (6.5, 48.16)])
        band('Ink', [(6.5, 48.96)])
        band('Ivory', [(6.5, 50.33)])
        band('Ink', [(6.5, 50.82)])
        band('Ivory', [(6.5, 107.75), (6.45, 108.51)])
        band('Ink', [(6.45, 109.63)])
        band('Ivory', [(6.38, 111.54), (6.06, 111.92)])
        band('Ink', [(6.21, 112.25), (6.21, 116.9), (6.03, 118.75), (5.32, 120.23),
                     (4.17, 121.26), (2.7, 122), (1.79, 122), (1.67, 121.65)])
        f.turned(profile, slots)
        start_print = len(f.vertices)
        with f.at((0, -6.55, 72.2), -Y):
            # A four-pointed sparkle and two ink drops are pad printed on the barrel.
            star(f, 0, 0, 0, 2.5, 4.44, 'Ink')
            star(f, 1.79, -4.26, 0, .93, 1.88, 'Ink')
            star(f, -.91, 5.3, 0, .77, 1.16, 'Ink')
            with f.at((0, 18.6, 0)):
                f.plate(.74, 16.4, .36, -.16, 0, .06, 'Ink', 3, 1)
        for v in f.vertices[start_print:]:
            a, radius = v.x/6.5, v.z-6.5
            v.x, v.z = sin(a)*radius, 6.5+cos(a)*radius
    return f


def cap():
    f = Form('Cap', 'Ink Ivory')
    with f.at((0, -17, 8), Y):
        prof = [(3.6, 0), (4.74, .22), (5.9, .94), (6.93, 2.05), (7.5, 3.4),
                (7.73, 5), (7.73, 6.03), (7.73, 6.76), (7.87, 8.17),
                (7.87, 30.39), (8, 31.12), (8, 33.44), (7.78, 33.86),
                (7.5, 34), (7.07, 34), (6.78, 33.71), (6.69, 33.3),
                (6.69, 30.76), (6.61, 30.55), (6.61, 5.28), (6.22, 4.06),
                (5.27, 2.92), (3.94, 2.31)]
        bands = ['Ink']*(len(prof)-1)
        bands[6] = 'Ivory'
        f.turned(prof, bands)
        # The sprung clip is cantilevered from a foot near the closed end.
        with f.at((0, -7.78, 6.7), -Y):
            f.plate(4, 4.8, 1.5, -1.05, 2.21, .71, 'Ink')
        with f.at((0, -9.61, 16), -Y):
            f.plate(3.84, 24.2, 1.9, -.79, .76, .64, 'Ink')
            star(f, 0, -6.91, .79, 1.24, 2.5, 'Ivory')
        f.bead((0, -8.97, 26.53), 1.34, 'Ink', n=12, m=6, height=1.6)
    return f


def eraser():
    f = Form('Eraser', 'Rubber Sleeve Print')
    with f.at((0, 0, .525)):
        f.plate(48, 19.92, 2.77, 0, 10.54, 1.32, 'Rubber', 8, 3)
    with f.at((3.55, 0, 5.795), X):
        loops = [rounded(w, d, r, t, 5) for w, d, r, t in [
            (11.34, 20.86, 1.81, -15.85), (11.5, 21, 1.9, -15.74),
            (11.5, 21, 1.9, 15.74), (11.34, 20.86, 1.81, 15.85),
            (10.56, 20.03, 1.41, 15.85), (10.56, 20.03, 1.41, -15.85)]]
        f.skin(loops, 'Sleeve Sleeve Sleeve Print Sleeve Print'.split(), loop=True)
    # A wraparound band, leaf stamp and a tiny four-point star.
    for x, w in [(-9.85, 1.84), (-7.81, .61)]:
        with f.at((x, 0, 5.795), X):
            loops = [rounded(s, d, r, t, 5) for s, d, r, t in [
                (11.59, 21.08, 1.95, -w/2), (11.59, 21.08, 1.95, w/2),
                (11.4, 20.88, 1.87, w/2), (11.4, 20.88, 1.87, -w/2)]]
            f.skin(loops, 'Print', loop=True)
    with f.at((5, 0, 11.595)):
        f.inlay([(-6, -2.7), (-1.5, -1.5), (6, 4), (-1.8, -.06)], 'Print')
        f.inlay([(-1.16, -2), (6.2, 3.62), (2.9, -4.8)], 'Print')
        f.inlay([(-6.48, -2.31), (-2.03, .4), (6.08, 4.58), (-3.81, 2.44)], 'Print')
        star(f, 7.88, -2.11, 0, 1.48, 2.13, 'Print')
    return f

"""Paper goods, bent wire and upholstered sewing notions."""
from math import pi, tau, sin, cos, sqrt, radians
from surfaces import Form, Vector, Z, arc


def clip():
    f = Form('Clip', 'Steel')
    points = [(-5.4, -3.49, .49)]
    points += [(9+3.49*cos(a), 3.49*sin(a), .49) for a in arc(16, -pi/2, pi/2)]
    points += [(-9.01+2.94*cos(a), .55+2.94*sin(a), .49) for a in arc(16, pi/2, 1.5*pi)]
    points += [(6.44+2.34*cos(a), -.05+2.34*sin(a), .49) for a in arc(14, -pi/2, pi/2)]
    points += [(-7.23, 2.29, .49)]
    f.wire(points, .49, 'Steel', 10)
    for p in (points[0], points[-1]):
        f.bead(p, .492, 'Steel', 10, 6)
    return f


def tape():
    f = Form('Tape', 'Washi Core Print')
    # Paper tube and a continuous stack of wound layers. The ridges catch
    # grazing light, without a dark printed line on every turn.
    prof = [(15.65, 0), (24.47, 0), (24.85, .13), (25, .48), (25, 13.51),
            (24.87, 13.83), (24.4, 14)]
    for k in range(5):
        r = 23.88-1.42*k
        prof.extend([(r+.2, 14), (r, 13.91), (r-.16, 14)])
    prof.extend([(16.9, 14), (16.71, 13.92)])
    slots = ['Washi']*(len(prof)-1)+['Core']*6
    prof.extend([(15.69, 13.92), (15.36, 13.78), (15.19, 13.49),
                 (15.19, .45), (15.32, .15)])
    f.turned(prof, slots, 56, loop=True)
    # A short, curled free end. Its root is buried under the final turn.
    def strip(t, z, offset):
        return (3+12*t, -24.44-.8*t-.3*t*t+offset, z+.19*t*t)
    f.skin([[strip(t, z, d) for d,z in ((0,.17),(.17,.17),(.17,13.89),(0,13.89))]
            for t in (0, .13, .33, .72, 1)], 'Washi')
    # Tiny alternating blossoms under the wax.
    for i, a in enumerate(arc(14)[:-1]):
        if i == 11:
            continue
        with f.at((0, 0, 7+(-1)**i*.91), spin=a):
            for j in range(5):
                angle = j*tau/5 + i*.27
                radius = 4.2 if i%2 else 3.38
                outline = [(.24, -.1), (.55, -.25), (.95, -.2), (1, 0), (.95, .2), (.55, .25), (.24, .1)]
                def petal(r):
                    ring = []
                    for x, y in outline:
                        phi = radius*(x*cos(angle)-y*sin(angle))/25
                        h = radius*(x*sin(angle)+y*cos(angle))
                        ring.append((r*cos(phi), r*sin(phi), h))
                    return ring
                f.skin([petal(24.77), petal(25.085)], 'Print')
    return f


def swatches():
    f = Form('Swatches', 'Paper Terracotta Sage Ochre Print')
    layers = [('Paper', 4), ('Terracotta', 3), ('Ochre', 2), ('Sage', 3), ('Paper', 4)]
    z = 0
    for i, (stock, count) in enumerate(layers):
        for j in range(count):
            with f.at((.22*sin(z*2), .21*cos(z*2), z), spin=.014*sin(z*4)+.003*i):
                f.plate(76, 76, .64, 0, .255, .055, stock, 2, 1)
            z += .255
    for x, y, a, stock in [(-1.3, .7, -4, 'Ochre'), (1.3, 1.2, 0, 'Terracotta'),
                             (-.9, -.9, -9, 'Paper'), (.7, 1, 5, 'Sage')]:
        with f.at((x, y, z), spin=radians(a)):
            f.plate(76, 76, .72, 0, .38, .09, stock, 2, 1)
            if stock == 'Sage':
                # Overlapping fan motifs printed on the top sheet.
                for row in range(6):
                    for cell in range(4-row%2):
                        cx = (cell-1.5+.5*(row%2))*16
                        cy = -25+row*9
                        for r in (3.1, 5.12, 7.12):
                            # Upper semicircle with a flat join to the next fan.
                            outline = [(cx+radius*cos(a), cy+radius*sin(a))
                                       for radius, start, end in [(r, 0, pi), (r-.61, pi, 0)]
                                       for a in arc(8, start, end)]
                            with f.at((0, 0, .422)):
                                f.inlay(outline, 'Print')
        z += .38
    return f


def pincushion():
    f = Form('Pincushion', 'Wool Thread Maple Steel Coral Jade Ochre')
    # Shallow, lathe-turned maple saucer.
    f.turned([(20.7, 0), (22, .18), (23, .79), (23.3, 1.43), (23.3, 1.98),
              (24, 2.63), (26.5, 3.22), (28.1, 4.48), (28.74, 6.09),
              (28.86, 7.11), (28.67, 8.02), (27.94, 8.65), (27, 8.78),
              (26.15, 8.53), (25.58, 8.12), (25.2, 7.1)], 'Maple', 40)
    def surface(angle, latitude):
        # Indent the stuffed segments below each tight cotton string.
        lobes = (.5-.5*cos(7*angle))**.45
        r = (28.22+2.85*lobes)*cos(latitude)
        h = 16+(13.51+2.04*lobes)*sin(latitude)-3.54*max(0, sin(latitude))**17
        return Vector((r*cos(angle), r*sin(angle), h))
    elevations = arc(15, -.738, 1.512)
    f.skin([[surface(a, e) for a in arc(84)[:-1]] for e in elevations], 'Wool')
    for a in arc(7)[:-1]:
        f.wire([surface(a, e) for e in elevations], .59, 'Thread', n=7)
    with f.at((0, 0, 27.01)):
        f.turned([(4.7, 0), (5.54, .52), (5.7, 1.53), (5.4, 2.52),
                  (4.73, 2.94), (3.25, 2.94), (2.89, 2.46)], 'Maple', 20)
        for x in (-1.11, 1.11):
            f.wire([(x, -1.3, 2.22), (x, -.93, 2.97), (x, .93, 2.97),
                    (x, 1.3, 2.22)], .54, 'Thread')
    pins = [(36, 15, 16, .44, 'Jade'), (76, 19, 21, .22, 'Ochre'),
            (136, 12, 15, .41, 'Coral'), (186, 16, 22, .51, 'Jade'),
            (225, 21, 13, .41, 'Ochre'), (300, 11, 15, .3, 'Coral')]
    for angle, r, length, tilt, enamel in pins:
        a = radians(angle)
        p = surface(a, .5*pi-r/29)
        q = p+Vector((tilt*cos(a), tilt*sin(a), 1)).normalized()*length
        f.wire([p-3*Z, q], .33, 'Steel', 7)
        f.bead(q, 2.31, enamel, 12, 8)
    return f



def crane():
    """Traditional folded crane: central diamond, tucked pockets and folded beak."""
    f = Form('Crane', 'Paper Coral')
    # The undersides of each paper fold remain pale. Model a real edge so
    # a mobile camera can see each panel from either side with culling on.
    def fold(points, thickness=.21, color='Coral', back='Paper'):
        points = list(map(Vector, points))
        n = (points[1]-points[0]).cross(points[2]-points[0]).normalized()
        a = f.add(points)
        b = f.add([p-thickness*n for p in points])
        f.face(a, color)
        f.face(b[::-1], back)
        for k, edge in enumerate(a):
            f.face([edge, a[k-1], b[k-1], b[k]], back)

    # Central diamond with four facets tapering to a low, stable base.
    f.skin([[(2.8, 0, 0), (0, 5, 0), (-2.8, 0, 0), (0, -5, 0)],
            [(7, 0, 14), (0, 14, 14), (-7, 0, 14), (0, -14, 14)],
            [(.45, 0, 25.3), (0, .8, 25.3), (-.45, 0, 25.3), (0, -.8, 25.3)]],
           'Coral', flat=True)
    for s in (-1, 1):
        # Paired swept wings, with asymmetric folds along the crests.
        root = (s*5.5, 0, 13)
        front, back = (s*2.7, -15.6, 12.5), (s*2.7, 16.3, 12.5)
        tip = (s*37.6, 3.8, 34.8)
        ridge = (s*17.82, .7, 16.9)
        def outward(*verts, **kw):
            fold(verts if s > 0 else verts[::-1], **kw)
        outward(front, ridge, root)
        outward(root, ridge, back)
        outward(ridge, front, tip)
        outward(back, ridge, tip)
        # Reverse folds under the wing, running down to the table.
        low = (s*6, .2, .14)
        outward(front, low, ridge)
        outward(ridge, low, back)
        outward((s*2, -13.1, 12), (s*2, 13, 12), (s*6, .2, 0), back='Coral')
        # Pale tucked face inside the crown.
        outward((s*4.5, -4, 14), (s*6.82, -.4, 15.46), (s*4.5, 4, 14),
                color='Paper', back='Paper')
    # The neck, tail and beak are separate folded spindles.
    def kite(base, point):
        ids = f.add([*base, point])
        f.face(ids[:-1], 'Coral')
        for k in range(4):
            f.face([ids[k], ids[(k+1)%4], ids[4]], 'Paper' if k==1 else 'Coral')
    kite([(0, 15.22, 12), (2.31, 10.1, 14), (0, 6, 14), (-2.31, 10.1, 14)],
         (0, 36, 46.5))
    neck = [[(0, -15.4, 11.6), (2.67, -11.2, 13), (0, -6.5, 14), (-2.67, -11.2, 13)],
            [(0, -25.1, 54.34), (.92, -23.8, 55.74),
             (0, -21.15, 57.96), (-.92, -23.8, 55.74)]]
    f.skin(neck, 'Coral')
    kite([(0, -21, 58.26), (1.84, -23.76, 55.86), (0, -24.21, 52.22), (-1.84, -23.76, 55.86)],
         (0, -33.82, 47.1))
    return f

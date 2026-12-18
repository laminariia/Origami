"""Hand-thrown pencil mug and articulating enamel task lamp."""
from math import cos, sin, radians, pi, tau
from surfaces import Form, Vector, X, Y, Z, arc


def cup():
    f = Form('Cup', 'Ceramic Glaze Cedar Coral Jade Ochre Graphite')
    profile = [(20, 0), (23, .2), (24.4, .94), (25, 2), (25, 3.8),
               (26, 4.7), (28.4, 6), (30, 8), (31, 11), (31.46, 15),
               (31.49, 18.21), (31.51, 19.56), (31.72, 22.56), (31.8, 24.7),
               (32.06, 55), (32.16, 61), (32.21, 64.5), (32.17, 66.61),
               (31.9, 67.36), (31.29, 68), (30.38, 68.36), (29.66, 68.42),
               (28.71, 68.12), (28.19, 67.5), (27.83, 66.41), (27.69, 59),
               (27.22, 16.23), (26.73, 11), (24.51, 8.33), (20, 7)]
    f.turned(profile, ['Glaze' if k<10 or k==12 or 16<=k<25 else 'Ceramic'
                       for k in range(len(profile)-1)], 44)
    # A slipped and pulled ear, pinched thin near the lower joint.
    points = [(29, 0, 15), (35, 0, 16), (42, 0, 18.5), (48, 0, 23),
              (52, 0, 29), (54.3, 0, 36), (54.63, 0, 42), (53.5, 0, 48),
              (50.23, 0, 53), (45.54, 0, 55.8), (40, 0, 56.9), (34, 0, 56.4), (29, 0, 55.1)]
    f.wire(points, [6, 4.7, 4.16, 4, 4, 4.3, 4.5, 4.61, 4.65, 4.66, 4.72, 4.95, 6], 'Ceramic', 12)
    # Hand-painted petals around the belly.
    for i, a in enumerate(arc(13)[:-1]):
        if not i:
            continue
        with f.at((0, 0, 40.2+3*sin(i*1.6)), spin=a):
            for j in range(5):
                ang = j*tau/5 + i*.27
                contour = [(1.31, -.34), (3.4, -1.32), (5.4, -.92), (6.2, 0),
                           (5.4, .92), (3.4, 1.32), (1.31, .34)]
                rows = []
                for r in (31.42, 32.16):
                    rows.append([(r*cos((x*cos(ang)-y*sin(ang))/32),
                                  r*sin((x*cos(ang)-y*sin(ang))/32),
                                  x*sin(ang)+y*cos(ang)) for x,y in contour])
                f.skin(rows, 'Glaze' if i%2 else 'Ochre')
    # A loose ring of sharpened pencils, plus a long graphite pencil near the centre.
    for i, (angle, length, color) in enumerate([(6, 122, 'Jade'), (57, 141, 'Coral'),
                                                (89, 128, 'Graphite'), (137, 147, 'Ochre'),
                                                (172, 115, 'Jade'), (209, 137, 'Coral'),
                                                (260, 119, 'Ochre'), (314, 134, 'Jade'),
                                                (78, 151, 'Graphite')]):
        a = radians(angle)
        normal = Vector((cos(a), sin(a), 0))
        start = normal*15 + Z*7.37
        direct = normal*.14 + Z
        if i==8:
            start, direct = Z*7.39, Z+.039*X
        with f.at(start, direct, spin=angle):
            f.turned([(3.2, 0), (3.92, .8), (3.92, length-19), (3.92, length-18.2),
                      (3.92, length-15.44), (1.29, length-3.98),
                      (.33, length-.23), (.17, length)],
                     [color, color, 'Ceramic', color, 'Cedar', color, color], 8)
    return f



def lamp():
    f = Form('Lamp', 'Enamel Brass Porcelain Bulb Cord')
    # Slightly domed circular foot, brass reveal and toggle switch.
    base = [(40, 0), (42, .3), (43, 1), (44, 2.8), (44.24, 4.12), (44.24, 5.34),
            (44.38, 6), (44.24, 8), (43.71, 9.5), (42, 11.4), (38.72, 13.42),
            (34.5, 14.66), (29, 15.54), (20, 16.08), (11.4, 16.4)]
    f.turned(base, ['Cord']*2+['Enamel']*2+['Brass']+['Enamel']*9, 44)
    with f.at((12, -16, 15.71), (.06,-.06,1)):
        f.turned([(6, 0), (6.34, .55), (6.1, 1.65), (4.72, 2.29),
                  (3.87, 2.29), (3.66, 1.82)], 'Brass', 20)
        with f.at((0, 0, 1), (0,.39,1)):
            f.turned([(1.89, 0), (1.83, 6), (2.41, 7.72), (2.41, 9),
                      (1.96, 9.89), (1.21, 10.44)], ['Brass']*2+['Cord']*3, 16)
    # Braided cable and rubber strain relief at the back, leading off the table.
    with f.at((0, 41, 6), Y):
        f.turned([(4.62, 0), (4.38, 4.5), (3.62, 8.53), (2.87, 9.31)], 'Cord', 14)
    wire = [(0, 48, 6), (0, 56, 5.4), (2, 65, 3.2), (7.12, 72.21, 1.93)]
    wire += [(23+24.47*cos(a), 54+24.47*sin(a), 1.92) for a in arc(7, 2.1, .86)]
    wire += [(66+40*cos(a), 102+40*sin(a), 1.92) for a in arc(11, 4.13, 5.27)]
    wire += [(114, 94, 1.92), (128, 113, 1.92), (141, 146, 1.92), (152, 187, 1.92),
             (169, 234, 1.92), (186, 278, 1.92), (198, 332, 1.92)]
    f.wire(wire, 1.92, 'Cord', 8)
    with f.at((0, 18, 15.3)):
        f.turned([(13.5, 0), (13.5, 1.34), (11.18, 2.44), (8.23, 3.07),
                  (7.34, 3.97), (7.34, 9.21), (6.79, 10.51)], 'Brass', 24)
    mount = Vector((0, 18, 23))
    elbow = Vector((0, 51, 153))
    hinge = Vector((0, -23, 212))
    for k, (p, q) in enumerate([(mount, elbow), (elbow, hinge)]):
        h = (q-p).length
        with f.at(p, q-p):
            f.turned([(5.15, 0), (5.15, 12.41), (4.99, 13.62), (4.59, 14.31),
                      (4.59, h-11), (4.96, h-10.63), (5.16, h-9.78), (5.16, h)],
                     ['Brass']*3+['Enamel']+['Brass']*3, 20)
    for p in (elbow, hinge):
        with f.at(p, X):
            f.turned([(5, -8), (7.65, -7.76), (8.67, -6.41), (8.67, 6.41),
                      (7.65, 7.76), (5, 8)], 'Brass', 24)
            for s in (-1, 1):
                with f.at((0, 0, 7.85*s), Z*s, .57):
                    f.turned([(4.66, 0), (4.66, 1.07), (4.03, 1.88)], 'Enamel', 20)
                    f.plate(1.25, 6.6, .61, 1.81, 2.03, .08, 'Brass', 2)
    # Opaque enamel outside and warm matte porcelain inside a rolled bell.
    up = Vector((0, .56, 1)).normalized()
    with f.at(hinge-up*81, up):
        prof = [(56.1, 0), (57.21, .53), (57.75, 1.7), (57.5, 2.97),
                (56.53, 3.97), (55.08, 4.4), (53.44, 5.65), (51.67, 8.8),
                (47.05, 21.63), (42.5, 31.7), (38.08, 39.1), (32.71, 45.3),
                (26.68, 49.94), (20.74, 53.42), (16.88, 55.74),
                (15.37, 57.87), (15.29, 61.3), (14.63, 62.31), (11, 62.5),
                (10.45, 59.33), (12.27, 55.15), (16.02, 52.78), (24.92, 48.32),
                (31.08, 43.46), (36.01, 37.86), (40.39, 30.55), (44.98, 20.42),
                (51.46, 3.7), (52.19, 1.72), (53.87, .31)]
        f.turned(prof, ['Brass']*5+['Enamel']*13+['Porcelain']*12, 48, loop=True)
        f.turned([(10.82, 59), (11.87, 63), (11.76, 64.2), (10.47, 65.49),
                  (8.61, 66.01), (7.22, 67.74), (6.32, 71.4), (6.32, 78)], 'Brass', 24)
        f.turned([(10.27, 33), (11.42, 34.52), (11.47, 40.36), (11.1, 41.56),
                  (10.1, 42.34), (10.1, 58.16)], 'Porcelain', 24)
        f.turned([(4.57, -8.92), (9.13, -7.45), (13.14, -4.97), (16.65, -1.08),
                  (19.1, 3.79), (19.98, 9), (19.42, 14.87), (17.38, 19.1),
                  (13.38, 23.82), (10.02, 27.1), (8.38, 31.6), (8.38, 34)], 'Bulb', 32)
    return f

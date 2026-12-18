"""Parametric surfaces in millimetres. Blender 5.3, no dependencies."""
from math import cos, sin, pi, tau, sqrt
from contextlib import contextmanager
import bpy
import bmesh
from mathutils import Matrix, Vector

X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


def arc(count, start=0, stop=tau):
    return [start + (stop-start)*i/count for i in range(count+1)]


def rounded(w, d, r, z, n=6):
    """CCW boundary, starting at right-hand tangent of upper-right corner."""
    assert min(w, d) > 2*r > 0
    return [((w/2-r)*sx+r*cos(a), (d/2-r)*sy+r*sin(a), z)
            for i, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1)))
            for a in arc(n, i*pi/2, (i+1)*pi/2)]


def colour(hex_rgb):
    return tuple(((int(hex_rgb[i:i+2], 16)/255+.055)/1.055)**2.4 for i in (0, 2, 4))+(1,)


def palette(definitions):
    for line in definitions.splitlines():
        if not line.strip():
            continue
        name, rgb, roughness, *metallic = line.split()
        mat = bpy.data.materials.new('MAT_'+name)
        mat.use_nodes = True
        node = mat.node_tree.nodes.get('Principled BSDF')
        node.inputs['Base Color'].default_value = mat.diffuse_color = colour(rgb)
        node.inputs['Roughness'].default_value = mat.roughness = float(roughness)
        if metallic:
            node.inputs['Metallic'].default_value = mat.metallic = float(metallic[0])


class Form:
    """One edit-friendly mesh per prop. Section lists remain the source of truth."""

    def __init__(self, name, materials, plan=None):
        self.name = name
        self.slots = materials.split()
        self.plan = plan
        self.vertices, self.faces, self.uv, self.regions = [], [], [], []
        self.space = Matrix.Identity(4)

    @contextmanager
    def at(self, point=(0, 0, 0), direction=Z, spin=0):
        """Orient the local Z spindle along direction, with roll in radians."""
        old = self.space
        self.space = (old @ Matrix.Translation(Vector(point))
                      @ Z.rotation_difference(Vector(direction)).to_matrix().to_4x4()
                      @ Matrix.Rotation(spin, 4, 'Z'))
        try:
            yield
        finally:
            self.space = old

    def add(self, pts):
        first = len(self.vertices)
        self.vertices.extend(self.space @ Vector(p) for p in pts)
        return list(range(first, len(self.vertices)))

    def face(self, ids, slot, uv=None):
        self.faces.append(ids)
        self.regions.append(self.slots.index(slot))
        if uv is None:
            # Planar mapping on the dominant axis for flat ends, prints and bevels.
            pts = [self.vertices[i] for i in ids]
            normals = [(a - pts[0]).cross(b - pts[0]) for a, b in zip(pts[1:], pts[2:])]
            normal = sum(normals, Vector())
            axis = max(range(3), key=lambda i: abs(normal[i]))
            u, v = [(1, 2), (0, 2), (0, 1)][axis]
            w, h = self.plan if self.plan and axis == 2 else (100, 100)
            uv = [(.5 + p[u]/w, .5 + p[v]/h) for p in pts]
        self.uv.append(uv)

    def skin(self, rings, slots, *, loop=False, flat=False, ends=None):
        """Bridge rings. UV follows developed arc length with a single seam."""
        count = len(rings[0])
        assert all(len(r) == count for r in rings)
        ids = [self.add(r) for r in rings]
        if isinstance(slots, str):
            slots = [slots]*(len(rings)-1+int(loop))
        assert len(slots) == len(rings)-1+int(loop)
        if loop:
            ids.append(ids[0])
        else:
            bottom, top = ends or (slots[0], slots[-1])
            self.face(ids[0][::-1], bottom)
            self.face(ids[-1], top)
        ref = max(ids, key=lambda row: (self.vertices[row[0]]-self.vertices[row[count//2]]).length)
        s = [0]
        for j in range(count):
            dist = self.vertices[ref[j]] - self.vertices[ref[(j+1) % count]]
            s.append(s[-1] + dist.length/100)
        t = 0
        for a, b, slot in zip(ids, ids[1:], slots):
            delta = sum((self.vertices[i]-self.vertices[j]).length for i, j in zip(a, b))/count
            t1 = t+delta/100
            for j in range(count):
                k = (j+1) % count
                uv = None if flat else [(s[j], t), (s[j+1], t), (s[j+1], t1), (s[j], t1)]
                self.face([a[j], a[k], b[k], b[j]], slot, uv)
            t = t1

    def turned(self, profile, slots, n=32, phase=0, **opts):
        self.skin([[(r*cos(a), r*sin(a), z) for a in arc(n, phase, phase+tau)[:-1]]
                   for r, z in profile], slots, **opts)

    def plate(self, w, d, r, z0, z1, bevel, slot, n=6, segments=2):
        """Rounded rectangular slab with elliptical edge rolls."""
        assert r > bevel > 0 and z1-z0 > 2*bevel
        rings = []
        for top, z in enumerate([z0+bevel, z1-bevel]):
            for a in arc(segments, (top-1)*pi/2, top*pi/2):
                k = bevel*(1-cos(a))
                rings.append(rounded(w-2*k, d-2*k, r-k, z+bevel*sin(a), n))
        self.skin(rings, slot, flat=True)

    def bead(self, point, r, slot, n=12, m=8, height=None):
        with self.at(point):
            self.turned([(r*cos(a), (height or r)*sin(a)) for a in arc(m, -pi/2, pi/2)[1:-1]], slot, n)

    def wire(self, points, radius, slot, n=8, loop=False):
        pts = [Vector(p) for p in points]
        if isinstance(radius, (int, float)):
            radius = [radius]*len(pts)
        assert len(radius) == len(pts)
        rings = []
        direction = None
        for i, p in enumerate(pts):
            prev = pts[i-1] if i or loop else p
            nxt = pts[(i+1) % len(pts)] if i+1 < len(pts) or loop else p
            tangent = ((p-prev).normalized() + (nxt-p).normalized()).normalized()
            if direction is None:
                h = tangent.orthogonal().normalized()
            else:
                h = direction.rotation_difference(tangent) @ h
            b = tangent.cross(h)
            rings.append([p+radius[i]*(cos(a)*h+sin(a)*b) for a in arc(n)[:-1]])
            direction = tangent
        self.skin(rings, slot, loop=loop)

    def inlay(self, outline, slot, thickness=.08):
        """Slightly embossed flat inlay with a closed back."""
        self.skin([[(x,y,-thickness) for x,y in outline], [(x,y,0) for x,y in outline]], slot, flat=True)

    def finish(self, collection):
        mesh = bpy.data.meshes.new('SM_'+self.name)
        mesh.from_pydata(self.vertices, [], self.faces)
        for label in self.slots:
            mesh.materials.append(bpy.data.materials['MAT_'+label])
        assert set(self.regions) == set(range(len(self.slots))), self.name
        layer = mesh.uv_layers.new(name='Surface')
        for f, m, uv in zip(mesh.polygons, self.regions, self.uv):
            f.material_index = m
            f.use_smooth = True
            for i, coord in zip(f.loop_indices, uv):
                layer.data[i].uv = coord
        mesh.update()
        assert not mesh.validate(), self.name+' needed repairs'
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        for edge in bm.edges:
            assert edge.is_manifold and edge.is_contiguous, self.name+' open edge'
            edge.smooth = self.name != 'Crane' and edge.calc_face_angle() < .83
        # Freeze the triangulation on export, after the profile and UV passes.
        bmesh.ops.triangulate(bm, faces=list(bm.faces), quad_method='BEAUTY', ngon_method='BEAUTY')
        bm.to_mesh(mesh)
        bm.free()
        mesh.transform(Matrix.Scale(.001, 4))
        mesh.update()
        assert min(f.area for f in mesh.polygons) > 1e-14, self.name+' zero area'
        ob = bpy.data.objects.new(mesh.name, mesh)
        collection.objects.link(ob)
        return ob

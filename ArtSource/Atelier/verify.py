"""Round-trip validation of the exported FBX files, run with Blender --background."""
import sys
from pathlib import Path
import math
import bpy
import bmesh

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import build


def verify():
    forms = (recipe() for recipe in build.KIT)
    wanted = {f.name: f.slots for f in forms}
    total = 0
    issues = []
    for name, slots in wanted.items():
        path = build.OUT/(name+'.fbx')
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(path), use_anim=False)
        ob, = bpy.data.objects
        mesh = ob.data
        assert ob.name == 'SM_'+name and len(mesh.uv_layers) == 1
        assert [m.name for m in mesh.materials] == ['MAT_'+s for s in slots], name
        assert not mesh.validate(), name
        assert all(abs(q-1) < 1e-5 for q in ob.scale), name
        assert len(mesh.vertices) < 65535
        bm = bmesh.new()
        bm.from_mesh(mesh)
        assert all(e.is_contiguous and e.is_manifold for e in bm.edges), name
        assert all(v.link_faces for v in bm.verts)
        assert all(len(f.verts)==3 and f.calc_area()>1e-14 for f in bm.faces), name
        uv = bm.loops.layers.uv.active
        for face in bm.faces:
            a,b,c = [l[uv].uv for l in face.loops]
            area = abs((b-a).cross(c-a))
            if not math.isfinite(area) or area < 1e-13:
                issues.append((name, face.index, area))
        bm.free()
        total += len(mesh.polygons)
        print(f'{name:14} {len(mesh.polygons):6} tris {len(slots)} materials')
    print(f'{len(wanted)} meshes, {total} tris, {len(issues)} UV problems')
    assert not issues, issues[:8]


if __name__ == '__main__':
    verify()

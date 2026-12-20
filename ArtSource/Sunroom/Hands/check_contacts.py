"""Blender 4.5: run in background with Hands_v02.blend open and --python-exit-code 1."""
from collections import Counter
from math import atan2, cos, degrees, radians, sin, tan
import bpy
from mathutils.bvhtree import BVHTree


scene = bpy.context.scene
deps = bpy.context.evaluated_depsgraph_get()
rig = scene.objects["Puppet"]
assert len(rig.pose.bones) == 34
assert (scene.frame_start, scene.frame_end, scene.render.fps) == (0, 144, 30)
for side, name, begin, end in [("R", "ChessPawn", 44, 96), ("L", "Knight", 38, 83)]:
    obj = scene.objects["Hand." + side]
    piece = scene.objects[name]
    scene.frame_set(0)
    reference = piece.matrix_world.copy()
    shape = BVHTree.FromObject(piece, deps)
    grip = rig.pose.bones[piece.parent_bone]
    mesh = obj.evaluated_get(deps).data
    skin = [list(f.vertices) for f in mesh.polygons if f.material_index == 0]
    # Of the two open fabric loops, only the elbow edge is far from the wrist.
    wrist = rig.pose.bones["Wrist." + side].head
    edges = Counter(e for p in mesh.polygons if p.material_index >= 3 for e in p.edge_keys)
    hem = {i for edge, n in edges.items() if n == 1 for i in edge
           if (mesh.vertices[i].co - wrist).length > .1}
    assert hem, (side, "missing sleeve edge")
    lowest_angle = 180
    yaw = radians(4)
    groups = {g.name: g.index for g in obj.vertex_groups}
    tips = [[v.index for v in mesh.vertices if any(g.group == groups[digit + "3." + side]
             and g.weight > .99 for g in v.groups)] for digit in ("Thumb", "Index")]
    base = [v.co.copy() for v in piece.evaluated_get(deps).data.vertices if v.co.z < .00025]
    assert base and all(tips)
    peak, gap, clearance = 0, 0, 1
    for frame in range(145):
        scene.frame_set(frame)
        world = piece.matrix_world
        if not begin <= frame <= end:
            assert max(abs(a - b) for r, s in zip(reference, world) for a, b in zip(r, s)) < 1e-6, (side, frame, "drift")
        assert (world.translation - grip.head).length < 1e-6, (side, frame, "anchor")
        bottom = min((world @ v).z for v in base)
        assert bottom >= -.00002, (side, frame, "table", bottom)
        if frame in (0, begin, end, 144):
            assert bottom < .00006, (side, frame, "floating", bottom)
        peak = max(peak, bottom)
        mesh = obj.evaluated_get(deps).data
        points = [v.co.copy() for v in mesh.vertices]
        minimum = min(v.z for v in points)
        clearance = min(clearance, minimum)
        assert minimum > 0, (side, frame, "skin below tabletop", minimum)
        # A lower ray at 67 degrees includes margin beyond pitch 33 + half of 63 FOV.
        for i in hem:
            p = points[i]
            forward = (p.y + .515) * cos(yaw) + abs(p.x) * sin(yaw)
            angle = degrees(atan2(.455 - p.z, forward))
            assert angle > 67, (side, frame, "sleeve edge visible", angle)
            lowest_angle = min(lowest_angle, angle)
        if frame in (0, 144):
            assert all(.455-v.z > tan(radians(64.5)) * (v.y + .515 + abs(v.x)*.07)
                       for v in points), (side, frame, "visible at idle")
        inverse = world.inverted()
        hand = BVHTree.FromPolygons([inverse @ v for v in points], skin)
        assert not hand.overlap(shape), (side, frame, "piece penetration")
        assert not hand.overlap(hand), (side, frame, "skin overlap")
        if begin <= frame <= end:
            for ids in tips:
                d = min(shape.find_nearest(inverse @ points[i])[3] for i in ids)
                gap = max(gap, d)
                assert d < .00005, (side, frame, "contact gap", d)
    if side == "R":
        assert .039 < peak < .044
    else:
        assert peak < .00006
    print(f"{name} | 145 frames | max gap {gap*1000:.3f} mm | min clearance {clearance*1000:.2f} mm | peak lift {peak*1000:.2f} mm | hem {lowest_angle:.2f} deg")

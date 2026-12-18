"""Neutral studio proof renders with the material slots that travel with the FBX."""
from math import radians
import bpy
from mathutils import Vector
from surfaces import colour


def render(models, views, out):
    out.mkdir(exist_ok=True, parents=True)
    s = bpy.context.scene
    s.world = bpy.data.worlds.new('North light')
    s.world.use_nodes = True
    s.world.node_tree.nodes.get('Background').inputs[0].default_value = (.58, .62, .68, 1)
    s.render.engine = 'CYCLES'
    s.render.threads_mode = 'FIXED'
    s.render.threads = 4
    s.cycles.samples = 8
    s.cycles.max_bounces = 3
    s.cycles.use_denoising = True
    s.view_settings.view_transform = 'AgX'
    s.view_settings.look = 'AgX - Medium High Contrast'
    for pos, power, size, tint in [((-.31, -.12, .48), 6.4, .26, (1, .87, .68)),
                                    ((.18, .35, .43), 3.4, .31, (.7, .82, 1))]:
        lamp = bpy.data.lights.new('Softbox', 'AREA')
        lamp.energy, lamp.color, lamp.shape, lamp.size = power, tint, 'DISK', size
        ob = bpy.data.objects.new(lamp.name, lamp)
        s.collection.objects.link(ob)
        ob.location = pos
        ob.rotation_euler = (-Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    data = bpy.data.cameras.new('Studio lens')
    s.camera = cam = bpy.data.objects.new('Proof', data)
    s.collection.objects.link(cam)
    cam.data.clip_start = .001
    cam.data.clip_end = 10
    data.type = 'ORTHO'

    def place(label, x, y, z, angle=0, colors=None):
        inst = models[label].copy()
        s.collection.objects.link(inst)
        inst.location = (x*.001, y*.001, z*.001)
        inst.rotation_euler.z = radians(angle)
        inst.hide_render = False
        if colors:
            for slot in inst.material_slots:
                if slot.name[4:] in colors:
                    rgb = colour(colors[slot.name[4:]])
                    m = slot.material.copy()
                    slot.link = 'OBJECT'
                    slot.material = m
                    m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value = rgb
        instances.append(inst)

    for model in models.values():
        model.hide_render = True

    def tray(x, y, z):
        place('Tray', x, y, z)
        place('Pencil', x-32, y, z+2.5)
        for k, colors in enumerate([{}, {'Ink':'198889', 'Grip':'36A6A9', 'FeltTip':'166267'},
                                    {'Ink':'8BAF3E', 'Grip':'A2BE52', 'FeltTip':'5E802A'}]):
            place('Marker', x-12+20*k, y+10, z+2.5, colors=colors)
            place('Cap', x-12+20*k, y-74, z+2.5, colors=colors)
        place('Eraser', x+8, y+85, z+2.5)

    for view in views:
        instances = []
        place('Desk', 0, 0, -4)
        width, height = 1200, 920
        target = (0, 0, 0)
        if view == 'tools':
            width, height = 980, 1250
            eye, span = (.19, -.22, .45), .188
            place('Mat', 0, 0, -4)
            tray(0, 0, 0)
        elif view == 'notions':
            eye, span = (.101, -.51, .632), .231
            place('Mat', 0, 0, -4)
            place('Tape', 49, 37, 0)
            place('Swatches', -48, 14, 0, -15)
            place('Clip', -33, -50, 0, 21)
            place('Pincushion', 33, -43, 0)
        elif view == 'desk':
            width, height = 1700, 1050
            eye, span = (.034, -.48, .84), .819
            target = (0, .031, 0)
            place('Lamp', -275, 160, -4, 17)
            place('Plant', 302, 162, -4, 28)
            place('Cup', 334, 0, -4, -62)
            place('Crane', 112, 184, -4, -49)
            place('Swatches', -273, -103, -4, -11)
            place('Tape', -252, -7, -4, 8)
            place('Pincushion', 259, -156, -4, -26)
            place('Clip', -172, 44, 0, 29)
            place('Clip', -158, 19, 0, -66, {'Steel':'DE7D5B'})
            place('Mat', -22, 0, -4)
            tray(228, 0, -4)
        else:
            eye, span = (.55, -.47, .31), .112
            target = (0, 0, .023)
            if view in ('Plant', 'Cup', 'Lamp'):
                target, span = (0, 0, .078), .257
            if view == 'Lamp':
                target, span = (0, -.031, .105), .319
            place(view, 0, 0, -4)
        cam.location = Vector(eye)+Vector(target)
        cam.rotation_euler = (-Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
        data.ortho_scale = span*max(1, height/width)
        s.render.resolution_x, s.render.resolution_y = width, height
        s.render.filepath = str(out/(view+'.png'))
        bpy.ops.render.render(write_still=True)
        for ob in instances:
            bpy.data.objects.remove(ob, do_unlink=True)

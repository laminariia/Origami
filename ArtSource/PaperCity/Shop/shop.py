"""Blender 4.5: run -b --factory-startup -P ArtSource/PaperCity/Shop/shop.py -- --preview."""
from math import cos, sin, tau, radians
from pathlib import Path
import sys

import bpy
from mathutils import Vector as V

HERE = Path(__file__).resolve().parent
FBX = HERE.parents[2] / "Assets/Design/PaperCity/Resources/City/Shop/Stationery.fbx"
sys.path.insert(0, str(HERE.parent / "Cast"))
from cast import skin, block, diamond, sheet, tube, spot, stroke, part, parts, mesh_for

INK, CREAM, GOLD, CORAL = "23484B", "FFF2D4", "F8B949", "B83F38"
WING, FEATHER, TEAL, EYE = "19434C", "368682", "4FADA1", "212337"
DARK, WOOD, HONEY = "543343", "925440", "CB9565"
OWL = V((4.59, 0, 0))


def box(rgb, x, y, z, width, depth, height):
    block(rgb, (x, y, z-height/2, width/2, depth/2),
          (x, y, z+height/2, width/2, depth/2), trim=.015)


def owl():
    part("Vest")
    block(FEATHER, (0, 0, 1.8, 1.12, .68), (0, 0, 3.35, 1.65, 1.02), (0, 0, 4.98, 1.19, .87))
    for s in (-1, 1):
        diamond([(0,-1.03,4.27), (s*1.07,-.9,4.95), (s*1.18,-.97,3.38), (0,-1.07,2.1)],
                (s*.45,-1.17,3.72), (s*.5,-.87,3.6), CREAM, GOLD)
        diamond([(s*.77,-1.25,4.43),(s*1.35,-1,4.11),(s*.82,-1.19,3.6),(s*.24,-1.23,2.72)],
                (s*.87,-1.41,3.97), (s*.96,-.95,3.82), TEAL, WING)
        sheet(WING,[(s*.86,-1.44,3.85),(s*.55,-1.48,3.62),(s*.24,-1.28,2.79),
                    (s*1.02,-1.19,3.55)], (0,.025,0))
        for i in range(3):
            x = s*(.37+i*.18)
            z = 4.08-i*.1
            stroke(GOLD,(x,-1.49,z),(x+s*.08,-1.49,z-.05),.022)
    for z in (3.81,3.43,3.05):
        spot(WING,(0,-1.23,z),.096,.093,8,.2)
        spot(GOLD,(0,-1.24,z+.013),.07,.064,8)
    for s, name in ((-1,"Wave"), (1,"Wing")):
        part(name, (s*1.17, -.21, 4.39))
        diamond([(s*1.04,-.52,4.73),(s*1.83,-.2,4.36),(s*2.08,-1.01,2.97),
                 (s*1.45,-1.52,3.04),(s*.9,-.85,4.03)],
                (s*1.45,-1.47,3.97), (s*1.43,.34,3.89), WING, INK)
        for i in range(3):
            x, z = 1.05+i*.244, 4.53-i*.128
            diamond([(s*x,-1.02,z), (s*(x+.32),-1.11,z-.26),
                     (s*(x+.427),-1.42,3.14+i*.095), (s*(x-.06),-1.4,z-.63)],
                    (s*(x+.19),-1.62,z-.63), (s*(x+.12),-.48,z-.67),
                    (TEAL, FEATHER, "2D6568")[i], WING)
    part("Yara", (0, 0, 4.7))
    block(WING, (0,0,4.37,1.08,.75), (0,0,5.25,1.91,1.07),
          (0,0,6.51,1.8,1.08), (0,0,7.23,1.1,.77))
    for s in (-1, 1):
        diamond([(s*.57,-.68,6.98),(s*2.11,-.53,7.89),(s*1.8,-.4,6.34),(s*1.23,-.83,6.03)],
                (s*1.51,-1,6.96), (s*1.33,.16,6.77), FEATHER, WING)
        sheet(TEAL,[(s*2.1,-.551,7.876),(s*1.49,-1.04,6.86),(s*.55,-.73,6.97)],
              (0,.022,0),INK)
        diamond([(s*.86,-.98,6.85),(s*1.86,-.84,7.52),(s*1.57,-1,6.5)],
                (s*1.34,-1.07,6.96), (s*1.4,-.54,6.99), HONEY, WING)
        for i in range(3):
            x, z = 1.46+i*.06, 5.57-i*.21
            diamond([(s*(x-.31),-.89,z+.38),(s*(x+.42),-.64,z+.11),
                     (s*(x+.18),-.92,z-.33),(s*(x-.55),-.95,z-.2)],
                    (s*(x+.11),-1.04,z+.04), (s*x,-.5,z), FEATHER if i==0 else TEAL)
        x = s*.82
        spot("F2CC93", (x,-1.141,5.81), 1.035, 1.093, 9, .44)
        spot(CREAM, (x,-1.16,5.83), .99, 1.06, 9, .41)
        spot("AD6331", (x,-1.201,5.8), .772, .792, 16, .055)
        spot(GOLD, (x,-1.219,5.83), .757, .765, 16, .026)
        spot(CREAM, (x,-1.234,5.835), .679, .69, 16, .037)
        for i in range(3):
            u = s*(1.025+i*.094)
            stroke("DF725B",(u,-1.26,5.02+i*.026),(u+.06,-1.26,5.15+i*.026),.019,.025)
        for i in range(2):
            u = x-.35+i*.12
            stroke("FFFFFF",(u,-1.29,6.15),(u+.164,-1.29,6.36),.022)
        tube("AD6331",(s*1.56,-1.23,5.83),(s*1.88,-.82,5.85),.045)
        diamond([(0,-1.28,6.46), (s*.58,-1.26,6.9), (s*1.62,-1.08,7.08),
                 (s*.86,-1.26,6.74)],(s*.57,-1.39,6.79), (s*.64,-.8,6.73), TEAL, INK)
    diamond([(-.45,-1.09,7.11),(0,-.96,7.29),(.45,-1.09,7.11),(0,-1.302,6.45)],
            (0,-1.43,6.99), (0,-.57,6.92), FEATHER, WING)
    tube(GOLD,(-.17,-1.29,5.83),(.17,-1.29,5.83),.065)
    diamond([(-.285,-1.32,5.57),(0,-1.29,5.94),(.285,-1.32,5.57),(0,-1.42,5.14)],
            (0,-1.82,5.55), (0,-1.04,5.49), GOLD, CORAL)
    for s in (-1, 1):
        diamond([(0,-1.35,4.53),(s*.96,-1.27,4.97),(s*.96,-1.19,4.25)],
                (s*.64,-1.62,4.55), (s*.59,-.76,4.55), CORAL)
        sheet("F1684A", [(s*.086,-1.51,4.54),(s*.88,-1.39,4.87),(s*.556,-1.65,4.58)],
              (0,.012,0), CORAL, CORAL)
    spot("8C372A", (0,-1.61,4.56), .244, .245, 6, .32)
    spot(GOLD, (0,-1.625,4.58), .212, .203, 6, .021)
    spot(CORAL, (0,-1.64,4.58), .09, .09, 4)
    part("Eyes", (0,-1.265,5.815))
    for s in (-1,1):
        x = s*.82
        spot(EYE, (x-.09,-1.26,5.81), .226, .32)
        spot(CREAM, (x-.154,-1.28,5.93), .077, .081)
        spot(CREAM, (x-.032,-1.276,5.697), .031, .031, 7)


def lantern(x, z):
    y = 1.48
    tube(DARK, (x,y,z+.48), (x,y,10.6), .038)
    for k in (-1,1):
        tube(WOOD,(x,y,z+k*.54),(x,y,z+k*.645),.346,n=10)
        tube(GOLD,(x,y,z+k*.529),(x,y,z+k*.55),.358,n=10)
    tube(CORAL,(x,y,z-.62),(x,y,z-1.11),.028)
    tube(GOLD,(x,y,z-.77),(x,y,z-.87),.073)
    tube(CORAL,(x,y,z-.9),(x,y,z-1.21),.074,.159)
    def ring(r, h):
        return [(x+sin(i*tau/12)*r,y+cos(i*tau/12)*r,z+h) for i in range(12)]
    rows = [ring(.291,-.545)]
    for k in range(-4,5):
        h = k*.108
        radius = .514-h*h*.68
        rows.extend([ring(radius-.051,h-.044),ring(radius,h+.018)])
    skin(rows+[ring(.291,.545)], "FFCE69")
    for s in (-1,1):
        sheet("FFF2AC", [(x,y-.536,z+s*.349), (x-.119,y-.538,z),
                         (x+.119,y-.538,z)], (0,.021,0), GOLD, GOLD)


def envelopes(x, y, z, w, h):
    box("E8BE8A",x,y,z,w,.348,h)
    f = y-.188
    for s in (-1,1):
        sheet("F9DDA9", [(x+s*w*.49,f,z+h*.49), (x+s*w*.49,f,z-h*.48),
                           (x,f,z-h*.12)], (0,.016,0), HONEY, HONEY)
    sheet(CREAM,[(x-w*.49,f-.01,z+h*.49), (x+w*.49,f-.01,z+h*.49),
                 (x,f-.11,z-h*.19)],(0,.026,0), HONEY, HONEY)
    spot(CORAL,(x,f-.126,z-h*.117),h*.154,h*.15,8,.12)
    spot(GOLD,(x,f-.135,z-h*.117),h*.073,h*.065,4)


def store():
    part("Shop")
    box(DARK, 0, 4.5, 4, 45, .2, 22)
    for x in range(-14, 17, 3):
        box(WOOD, x, 3.96, 4, .18, 1, 16)
        box("A86846", x, 3.418, 4, .077, .096, 16)
    for z in (2, 4, 6, 8, 10):
        box(WOOD, 0, 3.82, z, 32, 1.55, .22)
        box(HONEY, 0, 3.04, z+.07, 32, .1, .081)
        box("673741", 0, 3.04, z-.088, 32, .109, .058)
        for x in range(-11, 12, 3):
            spot(HONEY, (x,2.967,z-.015), .048, .052, 6, .028)

    part("Stock")
    bindings = ("75404A", "A15C46", "AE7850", "427578", "B98158", "80403C")
    for col in range(-4,4):
        for row in range(3):
            x, z = -12.5+3*(col+4), 2.118+2*row
            style = (col+row)%3
            if style == 0:
                for i in range(5):
                    a, h = x-1+i*.462, .96+.129*((i*3+row)%5)
                    box(bindings[(i+2*row)%6],a,3.8,z+h/2,.447,.933,h)
                    for d in (.14, h-.165):
                        box(HONEY,a,3.32,z+d,.452,.059,.044)
                    box("DFAD76",a,3.318,z+.6*h,.26,.061,.215)
            if style == 1:
                for i in range(2):
                    a=x-.638+i*1.275
                    box(bindings[(col+2*i)%6],a,3.84,z+.418,1.207,1.049,.835)
                    box(HONEY,a,3.76,z+.824,1.24,1.064,.146)
                    box("D6AA79",a,3.291,z+.433,.519,.1,.25)
                    spot(DARK,(a,3.22,z+.45),.109,.064,8,.08)
                envelopes(x+.34,3.52,z+1.236,1.087,.663)
            if style == 2:
                for i in range(6):
                    a, h = x+(-.854,.0,.854,-.424,.424,0)[i], z+(.395,.395,.395,1.03,1.03,1.605)[i]
                    r = .37 if i<5 else .28
                    tube(bindings[(i+row)%6],(a,3.25,h),(a,4.14,h),r,n=10)
                    spot(HONEY,(a,3.239,h),r*.904,r*.904,10,.058)
                    spot("673741",(a,3.23,h),r*.682,r*.682,10,.019)
                    spot(HONEY,(a,3.219,h),r*.58,r*.58,10,.031)
                    spot(DARK,(a,3.212,h),r*.306,r*.306,10,.03)

    part("Bunting")
    for j in range(4):
        base = -11.2+j*5.61
        def cord(k):
            return (base+k*.623,2.26,9.3-.751*sin(k*tau/18))
        for i in range(9):
            tube("E4BD83",cord(i),cord(i+1),.019,n=5)
            x,y,z = cord(i+.5)
            low = z-.522-.156*(i%2)
            diamond([(x-.244,y,z+.043),(x+.244,y,z+.043),(x,y-.192,low)],
                    (x,y-.142,z-.149), (x,y+.16,z-.158),
                    (CORAL, "D59E57", "3C7C77")[(j+i)%3], DARK)
            if i%2:
                spot("FFD99E",(x,y-.166,z-.174),.071,.084,4)

    part("Lanterns")
    for x,z in [(-7.376,6.52),(1.959,7.63),(7.41,6.57)]:
        lantern(x,z)

    part("Counter")
    box(WOOD, 0, -3.49, -1.32, 34, 3.7, 8)
    box(HONEY, 0, -3.5, 2.82, 34, 3.83, .35)
    box("E6B777",0,-3.5,3.012,34,3.928,.078)
    box(DARK,0,-5.356,2.55,34,.083,.176)
    box("9B4E3D",0,-5.37,2.5,34,.16,.061)
    box("C98150",0,-5.4,2.752,34,.178,.065)
    for k in range(-12,13):
        x = k*1.012
        diamond([(x-.47,-5.486,2.467),(x+.47,-5.486,2.467),(x,-5.62,1.95)],
                (x,-5.709,2.356), (x,-5.319,2.199), "85443B", DARK)
        spot("D2915C",(x,-5.721,2.363),.086,.092,4)
        spot("AC5F41",(x,-5.739,2.363),.039,.042,4)
    for i in range(3):
        box(("BE714F","DCAB73", "FFE2AB")[i], 4.54-i*.131, -3.61, 3.105+i*.091, 1.95, 1.261, .09)
    envelopes(4.434,-3.93,3.577,1.568,.583)
    for i in range(2):
        a = 2.61+i*.51
        tube("D88132",(a,-3.01,3.051),(a,-3.01,3.16+.179*i),.262,n=12)
        for j in range(2*i+1):
            tube(GOLD,(a,-3.01,3.117+.089*j),(a,-3.01,3.144+.089*j),.264,n=12)
    block(INK, (6.41,-3.52,3.054,.441,.326), (6.41,-3.52,3.47,.438,.319), (6.41,-3.52,3.619,.243,.218))
    tube(GOLD,(6.41,-3.52,3.62),(6.41,-3.52,3.718),.304,n=10)
    spot(GOLD,(6.41,-3.85,3.326),.11,.162,4)
    tube("F8DAA4",(6.41,-3.52,3.71),(7.112,-3.49,5.046),.042,.016)
    for s in (-1, 1):
        diamond([(6.546,-3.52,3.96), (6.875+s*.325,-3.582,4.42-s*.194),
                 (7.164,-3.5,5.169), (6.875,-3.54,4.552)],
                (6.891+s*.126,-3.647,4.58), (6.95+s*.11,-3.41,4.62),
                CREAM if s<0 else "D9B386", HONEY)


def atelier():
    scene = bpy.context.scene
    bpy.ops.object.camera_add(location=(0,-18,6.075))
    camera = scene.camera = bpy.context.object
    camera.rotation_euler = (radians(85),0,0)
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = 16
    scene.world = bpy.data.worlds.new("Sky")
    scene.world.color = (.35,.32,.38)
    for loc, power, color in [((-3,-7,11),1250,(1,.91,.77)), ((7,-4,8),455,(1,.78,.49))]:
        bpy.ops.object.light_add(type="AREA",location=loc)
        light = bpy.context.object
        light.data.energy = power
        light.data.color = color
        light.data.size = 5
        light.rotation_euler = (V((3,0,4))-light.location).to_track_quat("-Z","Y").to_euler()
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 4
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.render.filepath = "//Shop.png"


def verify():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(FBX), use_anim=False)
    for obj in bpy.context.selected_objects:
        assert obj.data.uv_layers.active and not obj.data.validate(), obj.name
        assert all(m.name.startswith("City_") for m in obj.data.materials), obj.name
        print("CHECK", obj.name, tuple(round(i, 2) for i in obj.location), len(obj.data.polygons))
    head = bpy.data.objects["Yara"]
    assert abs(head.location.x - OWL.x) < .001 and abs(head.location.z - 4.7) < .001
    eyes = bpy.data.objects["Eyes"]
    pupils = [f for f in eyes.data.polygons if eyes.data.materials[f.material_index].name == "City_"+EYE]
    assert pupils and max((eyes.matrix_world @ f.center).y for f in pupils) < -1.2
    # Match the 1440-wide HUD and the whole purchase gesture, including idle head tilt.
    for obj, first, last in ((head, -4.3, 7.3), (bpy.data.objects["Wave"], 12, 57)):
        points = [obj.matrix_world @ v.co - obj.location for v in obj.data.vertices]
        xs = []
        for i in range(101):
            a = radians(first + (last-first)*i/100)
            xs.extend(720 + 100*(obj.location.x+p.x*cos(a)+p.z*sin(a)) for p in points)
        print("GAPS", obj.name, round(min(xs)-882, 1), round(1440-max(xs), 1))
        assert min(xs) >= 892 and max(xs) <= 1430, obj.name


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    FBX.parent.mkdir(parents=True, exist_ok=True)
    owl()
    bird = set(parts)
    store()
    for name, args in parts.items():
        ob = mesh_for(name, *args, bpy.context.collection)
        if name in bird:
            ob.location += OWL
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=str(FBX), object_types={'MESH'},
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             apply_scale_options='FBX_SCALE_ALL', bake_anim=False, use_triangles=True)
    atelier()
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE/"Shop.blend"), compress=True)
    if "--preview" in sys.argv:
        bpy.ops.render.render(write_still=True)
    verify()

"""Blender 4.5. Run with -b --factory-startup --python-exit-code 1 --python this-file.
Coordinates on the paper template are (right, away from the party, up), metres.
"""
from pathlib import Path
from math import cos, sin, tau, pi
from random import Random
import sys
import bpy
from mathutils import Vector

source = Path(__file__).resolve().parent
target = source.parents[2] / "Assets/Design/PaperCity/Resources/City/Stage"
target.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
rng = Random(1976)
scene = bpy.context.scene
paper = {}
cream, ivory, ochre, ink = "F6DAA6", "FFF1CE", "E6A559", "284752"
pine, teal, mint = "355F59", "538679", "85AE88"
red, clay, saffron = "A1443E", "D66748", "F3BC56"
lake, blue, shadow = "53949A", "3A757D", "36545F"


def flat(label, ink, pts):
    # One editable piece per assembly. Keep each fold a separate planar face.
    points, faces, colours = paper.setdefault(label, ([], [], []))
    faces.append(tuple(range(len(points), len(points)+len(pts))))
    points.extend([(-x, -z, y) for x, z, y in pts])
    colours.append(ink)


def solid(label, tint, path, h, depth, cut=None):
    top = [(x,z,h) for x,z in path]
    base = [(x,z,h-depth) for x,z in path]
    flat(label,tint,top)
    flat(label,cut or tint,list(reversed(base)))
    for i in range(len(top)):
        flat(label,cut or tint,[base[i-1], base[i], top[i], top[i-1]])


def rect(label, tint, x, z, h, w, d, depth=.02, cut=None):
    solid(label,tint,[(x+dx*w/2,z+dz*d/2) for dx,dz in ((-1,-1),(1,-1),(1,1),(-1,1))],h,depth,cut)


def strip(label, tint, x, z, y, w, h):
    flat(label,tint,[(x-w/2,z,y),(x+w/2,z,y),(x+w/2,z,y+h),(x-w/2,z,y+h)])


def bow(label, tint, x, z, y, w, h, slant=.0, count=10):
    path=[(x-w/2,z,y),(x+w/2,z,y)]
    path += [(x+cos(i*pi/count)*w*.5,z+slant*sin(i*pi/count),y+h-w*.5+sin(i*pi/count)*w*.5)
             for i in range(count+1)]
    flat(label,tint,path)


def rosette(label,tints,x,z,h,r,n,peak,angle=0):
    for i in range(n*2):
        rim=[]
        for j in (i,i+1):
            a=angle+j*pi/n
            size=r*(.43 if j%2 else 1)
            rim.append((x+cos(a)*size,z+sin(a)*size,h+peak*(.23 if j%2 else 0)))
        flat(label,tints[i%len(tints)],[(x,z,h+peak),*rim])


def panel(name,x,z,w,d,cut,h,depth,tint,side):
    path=[(-w+cut,-d),(w-cut,-d),(w,-d+cut),(w,d-cut),
          (w-cut,d),(-w+cut,d),(-w,d-cut),(-w,-d+cut)]
    solid(name,tint,[(x+a,z+b) for a,b in path],h,depth,side)


# A deckle-edged stationery folio. The central page is kept clear for action.
rect("Canal",lake,0,0,-.29,70,70,.4)
for i,(w,d,h,tint,edge) in enumerate([
        (5.34,4.90,-.18,"744B42","614339"),(5.31,4.84,-.13,ochre,"B56844"),
        (5.20,4.82,-.10,"E6C399","B58660"),(5.23,4.79,-.08,ivory,"D7AD7D"),
        (5.18,4.76,-.06,"FBEDCB","B17F58"),(5.21,4.71,-.03,"F9E8C6","CCA173"),
        (5.15,4.67,0,"F4E0BC","DDB488")]):
    panel("Folio" if i<6 else "Page",0,0,w,d,.38,h,.12 if not i else .025,tint,edge)

for s in (-1,1):
    for x,w in [(4.91,.039),(4.83,.012)]:
        rect("Gilt",ochre,s*x,0,.002,w,8.29,.001)
    for z,d in [(4.43,.039),(4.35,.012)]:
        rect("Gilt",ochre,0,s*z,.002,9.21,d,.001)
    for t in (-1,1):
        x,z=s*4.76,t*4.23
        rosette("Gilt",("D69752","F0C781"),x,z,.004,.26,4,.015)
        for k in range(3):
            rosette("Gilt",("DBA96C","F5D99A"),x-s*(k*.22+.4),z,.004,.079,4,.008)
        # Scored fold on the mitred corners.
        flat("Gilt","EAC992",[(x+s*.37,z-t*.30,.003),(x+s*.34,z,.003),(x,z+t*.42,.003),
                                 (x-s*.32,z+t*.42,.003)])
for side in (-1,1):
    for i in range(190):
        x=side*rng.uniform(5.6,15)
        z=rng.uniform(-6,7)
        w=rng.uniform(.09,.79)
        t=rng.choice(("74ABAA","78B4B2","A5CCBE","468890"))
        flat("Ripples",t,[(x-w,z,-.276),(x,z-.048,-.274),(x+w,z,-.276),(x-.04,z+.04,-.274)])


def flower(x,z,y,r,tint):
    scale=rng.uniform(.75,1.1)
    for i in range(8):
        a=tau*i/8
        petal=[(x+r*cos(a+phase)*ratio,z+r*sin(a+phase)*ratio,y+r*rise*scale)
               for phase,ratio,rise in [(0,.12,0),(-.38,.68,.16),(0,1,.54),(.38,.68,.16)]]
        flat("Petals",tint,petal[:3])
        flat("Petals",cream if tint==ivory else clay,[petal[0],petal[2],petal[3]])
    rosette("Petals",(saffron,ochre),x,z,y+.025,r*.29,8,.12)


def leaf(x,z,y,r,angle,colours):
    def p(a,b,h):
        return x+r*(a*cos(angle)-b*sin(angle)),z+r*(a*sin(angle)+b*cos(angle)),y+r*h
    base=p(0,0,0)
    tip=p(1,0,.52)
    crease=p(.56,0,.51)
    for i,s in enumerate((-1,1)):
        edge=p(.49,s*.3,.26)
        line=[base,edge,tip,crease][::(-s)]
        flat("Folded leaves",colours[i],line[:2]+[line[3]])
        flat("Folded leaves",colours[i],[line[1],line[2],line[3]])


def tree(x,z,h,w):
    rect("Orchard","905842",x,z,h*.67,.12,.15,h*.76)
    for i in range(3):
        y=h*(.20+i*.20)
        r=w*(1-.18*i)
        count=9
        ring=[(x+cos(tau*k/count)*r,z+sin(tau*k/count)*r,y+(.055 if k%2 else 0))
              for k in range(count)]
        for k in range(count):
            flat("Orchard",(pine,teal,"63937B",mint)[(k+2*i)%4],[ring[k-1],ring[k],(x,z,y+h*.45)])


def garden(x,z,factor=1):
    for i in range(11):
        a=tau*i/11
        choices=((pine,teal),("568C70","94B675"),("326967","578E80"),("559090","A0C2A1"))
        leaf(x,z,.02+(.025*i),rng.uniform(.54,1.1)*factor,a,rng.choice(choices))
    flower(x-.18,z-.06,.50*factor,.41*factor,ivory)
    flower(x+.34*factor,z+.20,.42*factor,.3*factor,"E98B59")


for s in (-1,1):
    for x,z,w,d in [(7.6,1.9,1.55,3.8),(7.7,-3.9,2.1,2.16),(10.2,.9,1.2,6)]:
        panel("Island",x*s,z,w,d,.58,-.06,.22,pine,shadow)
        panel("Island",x*s,z,w-.08,d-.08,.6,0,.06,"83A373",teal)
    for i in range(9):
        tree(s*rng.uniform(6.7,9.1),rng.uniform(.4,4.8),rng.uniform(1,2.45),rng.uniform(.4,.8))
    for x,z,r in [(6.33,-2.36,1.2),(6.9,-1.7,.95),(6.57,-3.23,1.05),
                  (5.86,3.85,.89),(7.05,.74,1.02),(7.4,-3.1,1.1),(8.3,-1.4,1.2)]:
        garden(x*s,z,r)
    # Folded ferry.
    x,z=5.64*s,.85*s-.72
    for side in (-1,1):
        edge=[(x+side*.12,z-.42,-.22),(x+side*.12,z+.42,-.22),
              (x+side*.22,z+.8,.04),(x+side*.21,z-.8,.04)]
        flat("Ferries",ivory if side<0 else cream,edge)
        flat("Ferries",ochre,[(x,z-.5,-.06),(x,z+.39,-.06),(x+side*.13,z,.44)])
    flat("Ferries",red,[(x,z-.62,.04),(x,z-.14,.39),(x,z-.1,.04)])

# Paper town beyond the canal, drawn in layers like an open pop-up book.
rect("Quay",cream,0,8.8,-.012,42,6,.22,ochre)
rect("Quay",red,0,5.78,.075,40,.12,.15)
rect("Quay",ivory,0,5.75,.10,40,.17,.05)
for i in range(-24,25):
    rect("Quay","D3AF88",i*.56,5.59,-.085,.11,.14,.29)
for i in range(-14,15):
    x=1.2*i
    z=rng.uniform(10.8,12.4)
    h=rng.uniform(2.6,5.9)
    tint=rng.choice(("98B6A1","75A4A0","9ABDB0","82ACA4"))
    flat("Hills",tint,[(x-3.1,z,-.28),(x+2.6,z,-.28),(x,z,h)])
    flat("Hills","7C9FA0",[(x,z-.05,-.28),(x+2.6,z,-.28),(x,z,h)])
    flat("Hills",ivory,[(x-.79,z-.10,h*.72),(x-.24,z-.10,h*.78),
                         (x+.16,z-.10,h*.68),(x+.65,z-.10,h*.74),(x,z-.1,h)])


def window(x,z,y,w,h,tint,light):
    bow("Windows",cream,x,z,y,w+.105,h+.09)
    bow("Windows",tint,x,z-.013,y+.04,w,h)
    rect("Windows",ivory,x,z-.044,y+.055,w+.18,.135,.064,cream)
    if light:
        strip("Windows",light,x,z-.035,y+.07,w*.71,h*.55)
        strip("Windows",tint,x,z-.038,y+.04,.035,h*.75)


def house(x,z,w,h,tint,roof):
    d=1.55
    front=z-d/2
    rect("Houses",tint,x,z,h,w,d,h+.06)
    for side in (-1,1):
        flat("Gables",tint,[(x-w/2,z+side*d/2,h),(x+w/2,z+side*d/2,h),(x,z+side*d/2,h+w*.48)])
        rect("Trim",ochre,x+(w/2-.05)*side,front-.022,h,.1,.055,h)
        def roof_at(t,dz):
            return x+side*(w*.5+.14)*t,z+dz,h+w*.50-(w*.50+.095)*t
        for k in range(5):
            f=k*.22
            pts=[roof_at(t,b) for t,b in ((f,-.94),(f+.254,-.94),(f+.254,.94),(f,.94))]
            pts=[(px,pz,py+s) for (px,pz,py),s in zip(pts,(0,.043,.043,0))]
            flat("Eaves",roof if k%2==0 else red if roof==clay else blue,pts[::side])
            flat("Eaves",cream,[pts[0],pts[1],(pts[1][0],pts[1][1],pts[1][2]-.064),
                                  (pts[0][0],pts[0][1],pts[0][2]-.064)])
    rect("Trim",cream,x,front-.035,h-.03,w,.093,.05)
    rect("Trim",ochre,x,front-.023,.20,w,.08,.08)
    for side in (-1,1):
        window(x+w*.29*side,front-.02,.34,w*.155,min(.57,h*.54),shadow,"F6B964")
    bow("Doors",ink,x,front-.021,0,w*.244,.81)
    strip("Doors",roof,x,front-.033,0,w*.192,.56)
    rect("Doors",saffron,x+.047,front-.047,.31,.06,.058,.06)
    if h>1.55:
        for i in (-1,0,1):
            window(x+w*.29*i,front-.02,h-.67,w*.155,.43,ink,"FFE399")
    window(x,front-.02,h+.06,w*.115,w*.17,red,None)
    rect("Chimneys",tint,x-w*.26,z+.2,h+w*.47,.245,.242,.62)
    rect("Chimneys",cream,x-w*.26,z+.2,h+w*.49,.3,.28,.085)


for s in (-1,1):
    for i in range(6):
        w=(1.68,1.97,1.88)[i%3]
        x=s*(2.53+i*2.04)
        house(x,7.36+rng.uniform(-.42,.3),w,rng.uniform(1.05,2.16),
              (cream,"E5A672","90B4AD","E8C490","DA8F67")[i%5],clay if i%3!=1 else teal)
        tree(x-s*w*.52,6.42,rng.uniform(.9,1.77),rng.uniform(.29,.50))


def tower(x,z,h,w):
    rect("Towers","E7A463",x,z,h,w,w,h+.07)
    rect("Towers",ivory,x,z,h+.03,w+.1,w+.1,.18)
    rect("Towers",red,x,z,h-.18,w+.074,w+.074,.076)
    window(x,z-w*.5-.02,h-.86,w*.32,.48,ink,"FFD88A")
    rect("Towers",cream,x,z,.4,w+.075,w+.075,.48,ochre)
    for i in range(8):
        edge=[(x+w*.85*cos(j*pi/4),z+w*.85*sin(j*pi/4),h+.04) for j in (i,i+1)]
        flat("Spire",red if i%2 else clay,[*edge,(x,z,h+1.12)])
    rect("Finial",ochre,x,z,h+1.65,.038,.038,.78)
    flat("Finial",clay,[(x,z,h+1.63),(x+.58,z,h+1.43),(x,z,h+1.32)])


for x in (-1.01,1.01):
    tower(x,6.67,1.76,.7)
rect("Post office",red,0,6.57,1.62,1.5,.7,1.69)
bow("Post office",cream,0,6.19,-.015,1.24,1.22)
bow("Post office",shadow,0,6.17,-.015,1.09,1.13)
bow("Post office",teal,0,6.14,0,.94,1)
strip("Post office",blue,0,6.12,0,.041,.95)
for i in range(5):
    rect("Post office",cream,(i-2)*.28,6.57,1.81,.16,.71,.22)
# Letter seal above the arch and a bridge of individually scored planks.
strip("Mail",cream,0,6.11,1.26,.77,.33)
flat("Mail",ivory,[(-.39,6.09,1.6),(0,6.08,1.35),(.39,6.09,1.6)])
for i in range(12):
    a=i*pi/12
    rect("Bridge","E3BA88" if i%2 else "EAC695",0,4.68+i*.105,sin(a)*.12+.025,1.62,.105,.083)
    for s in (-1,1):
        rect("Bridge",red,s*.78,4.68+i*.105,.21+sin(a)*.12,.08,.108,.073)
for s in (-1,1):
    for j in range(4):
        rect("Bridge",red,s*.78,4.68+j*.38,.24+sin(j*pi/3)*.10,.091,.09,.38)

def export(name):
    bpy.ops.object.select_all(action="DESELECT")
    group=bpy.data.collections.new(name)
    scene.collection.children.link(group)
    for label,(pts,faces,colours) in paper.items():
        mesh=bpy.data.meshes.new(label)
        mesh.from_pydata(pts,[],faces)
        assert not mesh.validate(),label
        slots={}
        for p,c in zip(mesh.polygons,colours):
            if c not in slots:
                mat=bpy.data.materials.get("City_"+c)
                if mat is None:
                    mat=bpy.data.materials.new("City_"+c)
                    mat.diffuse_color=[*(pow(v/255,2.2) for v in bytes.fromhex(c)),1]
                    mat.roughness=.76
                slots[c]=len(slots)
                mesh.materials.append(mat)
            p.material_index=slots[c]
        obj=bpy.data.objects.new(label,mesh)
        group.objects.link(obj)
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(target / (name+".fbx")), use_selection=True,
                             object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', bake_anim=False)
    paper.clear()
    return group


stage=export("Piazza")

# Each shape pivots about the centre crease in a camera-facing plane.
for s,label in [(-1,"GuardL"),(1,"GuardR")]:
    for y,colour in [(0,"D6F8FF"),(-.01,"3982B5"),(-.022,"8CE1EC")]:
        size=1+y*12
        flat(label,colour,[(s*x*size,y+abs(x)*.27,h*size)
                           for x,h in ((0,-.63),(.37,-.29),(.52,.38),(0,.57))])
    flat(label,"2D649B",[(0,-.042,-.49),(s*.35,.078,.24),(0,-.042,.4)])
for s,label in [(-1,"MendL"),(1,"MendR")]:
    flat(label,"52BE8F",[(0,0,-.12),(s*.42,.09,.26),(s*.64,.21,.6),(s*.18,.12,.43)])
    flat(label,"B7F1B4",[(0,-.012,-.12),(s*.64,.18,.6),(s*.18,.08,.42)])
    strip(label,"F1FFCD",s*.31,-.02,.52,.33,.09)
    strip(label,"F1FFCD",s*.31,-.024,.40,.09,.33)
for i in range(13):
    a=tau*i/13
    radius=rng.uniform(.85,1.14)
    def ray(t,v):
        return cos(a)*t+sin(a)*v,-.08*(i%3),sin(a)*t-cos(a)*v
    flat("Burst",(ivory,"F8AC3C","F57942")[i%3],[ray(.49,0),ray(radius,.06),ray(radius*.82,-.038)])
for i in range(5):
    a=tau*i/5
    flat("Petal",("FCB945",ivory)[i%2],[(cos(a)*.34,0,sin(a)*.34),
            (cos(a-.41)*.15,.048,sin(a-.41)*.15),(0,-.07,0),(cos(a+.41)*.15,.048,sin(a+.41)*.15)])
for s in (-1,1):
    flat("Dart",ivory if s<0 else saffron,[(0,.49,.05),(s*.23,-.33,0),(0,-.17,.102)])
    flat("Dart",clay,[(0,.49,.05),(0,-.17,.102),(s*.048,-.4,-.14)])
effects=export("Response")
effects.hide_viewport=effects.hide_render=True
bpy.ops.object.select_all(action='DESELECT')
scene.camera=bpy.data.objects.new("Overview",bpy.data.cameras.new("Overview"))
scene.collection.objects.link(scene.camera)
yaw=-5*pi/180
pitch=34*pi/180
pivot=Vector((0,0,.33))
scene.camera.location=pivot+14.8*Vector((sin(yaw)*cos(pitch),cos(yaw)*cos(pitch),sin(pitch)))
scene.camera.rotation_euler=(pivot-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.lens=38.5
scene.camera.data.shift_y=-.01
scene.world=bpy.data.worlds.new("Morning")
scene.world.color=(.61,.69,.8)
scene.view_settings.view_transform="Standard"
sun=bpy.data.objects.new("Window",bpy.data.lights.new("Morning",type='SUN'))
scene.collection.objects.link(sun)
sun.location=(8,6,12)
sun.rotation_euler=(-sun.location).to_track_quat('-Z','Y').to_euler()
sun.data.energy=2.25
sun.data.angle=.13
sun.data.color=(1,.932,.84)
scene.render.resolution_x=1440
scene.render.resolution_y=900
scene.render.resolution_percentage=100
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.max_bounces=2
scene.cycles.use_denoising=True
scene.render.image_settings.file_format='PNG'
scene.render.filepath="//Overview.png"
bpy.ops.wm.save_as_mainfile(filepath=str(source/"Piazza.blend"),compress=True)
if "--preview" in sys.argv:
    bpy.ops.render.render(write_still=True)

for name,children in [("Piazza",set(stage.objects.keys())),("Response",set(effects.objects.keys()))]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(target / (name+".fbx")),use_anim=False)
    models=list(bpy.context.scene.objects)
    assert children=={m.name for m in models},name
    assert all(c.name.startswith('City_') for m in models for c in m.data.materials)
    if name=="Piazza":
        assert abs(bpy.data.objects['Page'].dimensions.x-10.30)<.001
        assert min((m.matrix_world@v.co).y for m in models if m.name=="Post office" for v in m.data.vertices)<-6
    print(name,len(models),'meshes',sum(len(m.data.polygons) for m in models),'faces, round trip verified')

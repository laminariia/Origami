"""Generate all original atelier meshes. See README.md for preview and export options."""
import sys
import argparse
from pathlib import Path
from math import pi
import bpy
from mathutils import Matrix

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
OUT = PROJECT/'Assets'/'Design'/'FirstPlayable'/'Atelier'
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True

import stationery
import notions
import botany
import furniture
from surfaces import palette

# A sunlit craft desk. Pale oak, sage linen and a family of fired glazes.
# Prints, thread, lacquer and brass pick up the warm light in small accents.
PREVIEW = """
Oak CC915D .54
Walnut 754032 .46
Linen 94AA8D .82
Binding 507565 .79
Thread EED4A1 .73
Maple E5B57D .49
Felt 82624C .82
Brass D69A47 .28 1
Lacquer F5BC42 .26
Cedar E3AA76 .68
Graphite 343339 .35 .35
Rubber EE907C .79
Ivory FFF4DA .33
Ink D95143 .24
Grip E7695A .49
FeltTip AA2D32 .81
Sleeve 1E6265 .61
Print FFE8B6 .44
Washi D36F58 .61
Core BE9064 .71
Steel BFC6C7 .27 1
Paper FFF4DA .73
Terracotta D56A4D .56
Sage 73A897 .61
Ochre F2B03E .36
Wool C74439 .81
Coral ED674E .31
Jade 369A8B .30
Ceramic FFEBD1 .27
Glaze 2B7773 .22
Clay C26942 .71
Soil 4E3023 .91
Leaf 35815A .48
LeafLight 81AC5B .51
Stem 90AF58 .61
Enamel 39756A .27
Porcelain FFF8ED .23
Bulb FFE7A8 .35
Cord 523328 .69
"""


def write_fbx(ob, path):
    # The Blender preview looks from -Y. Preserve that view after the
    # right-to-left-handed conversion at import in Unity.
    flip = Matrix.Diagonal((-1, -1, 1, 1))
    ob.data.transform(flip)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True,
                             object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', bake_anim=False,
                             mesh_smooth_type='OFF', use_triangles=True)
    ob.select_set(False)
    ob.data.transform(flip)


KIT = [stationery.desk, stationery.mat, stationery.tray, stationery.pencil,
       stationery.marker, stationery.cap, stationery.eraser,
       notions.clip, notions.tape, notions.swatches, notions.pincushion, notions.crane,
       botany.plant, furniture.cup, furniture.lamp]


def main(args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    collection = bpy.data.collections.new('COL_Geo')
    bpy.context.scene.collection.children.link(collection)
    palette(PREVIEW)
    objects = {}
    if args.export:
        OUT.mkdir(exist_ok=True, parents=True)
    for recipe in KIT:
        if args.only and recipe.__name__ not in args.only:
            continue
        model = recipe()
        ob = model.finish(collection)
        objects[model.name] = ob
        bpy.context.view_layer.update()
        dims = [round(v*1000, 3) for v in ob.dimensions]
        base = round(min(v.co.z for v in ob.data.vertices)*1000, 3)
        print(f'{model.name:12} {len(ob.data.polygons):6} tris {dims}, base {base}')
        if args.export:
            write_fbx(ob, OUT/(model.name+'.fbx'))
    if args.preview:
        import preview
        preview.render(objects, args.preview, PROJECT/'tmp')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--export', action='store_true')
    parser.add_argument('--only', nargs='*')
    parser.add_argument('--preview', nargs='+')
    main(parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []))

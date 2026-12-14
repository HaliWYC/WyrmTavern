"""Render the eight standard Ferry views from the edited .blend, with no source changes."""
from pathlib import Path
import bpy, math, sys, argparse, json
import runpy
ap=argparse.ArgumentParser()
ap.add_argument('dest',type=Path)
ap.add_argument('--size',type=int,default=4)
ap.add_argument('--keys',default='1-40')
ap.add_argument('--rows',default='0,1,2,3,4,5,6,7')
ap.add_argument('--tga',action='store_true')
ap.add_argument('--part',choices=['Body','Face','Hair','Beard','Overlay'],
                help='Bake one interchangeable part. Hair and beard use the face as a depth mask.')
ap.add_argument('--variant',choices=['Arthur','Hunter','Guard','Base','Hair','Outfit'])
a=ap.parse_args(sys.argv[sys.argv.index('--')+1:])
a.dest.mkdir(parents=True,exist_ok=True)
sc=bpy.context.scene
character=sc.get('Character','Arthur')
variant=a.variant or character
if variant!=character and (character!='Arthur' or variant not in ('Base','Hair','Outfit')):
    ap.error(f'Cannot bake {variant} from {character}.blend')
(a.dest/'part.json').write_text(json.dumps({'part':a.part,'character':character}))
dressed=variant in (character,'Outfit')
for key,visible in [('03 Chestnut',variant in (character,'Hair')),('04 Doublet',dressed),('07 Boots',dressed),('09 Base',not dressed)]:
    bpy.data.collections[key].hide_render=not visible
    bpy.data.collections[key].hide_viewport=not visible
if a.part:
    # A cuff replaces the arm it covers. Bare and dressed bodies include their
    # matching hands, trousers, feet and neck. Never draw skin under a sleeve.
    if variant!=character and not (a.part=='Body' and variant=='Base'):
        ap.error('Use the character file for a part, or Arthur --variant Base --part Body')
    if a.part=='Beard' and character=='Arthur' or a.part=='Overlay' and character!='Hunter':
        ap.error('No such layer on this model')
    for collection in sc.collection.children:
        index=int(collection.name[:2])
        if index in (1,8):continue
        collection.hide_render=False
        collection.hide_viewport=False
        for obj in collection.objects:
            if index==2 and obj.name!='Neck':
                visible=a.part!='Body'
            elif index==3:
                visible=a.part=='Hair'
            elif index==10:
                visible=a.part=='Beard'
            else:
                visible=a.part in ('Body','Overlay') and index in ((2,4,5,6,7) if dressed else (2,5,6,9))
            obj.hide_render=not visible
if a.part=='Overlay':
    # Only the pack can pass in front of the head on the rear views. Its
    # overlap is tested against real geometry, never a fixed screen rectangle.
    hold=bpy.data.materials.new("Depth only")
    hold.use_nodes=True
    nodes=hold.node_tree.nodes
    nodes.clear()
    hold.node_tree.links.new(nodes.new('ShaderNodeHoldout').outputs[0],nodes.new('ShaderNodeOutputMaterial').inputs[0])
    for obj in sc.objects:
        if obj.type=='MESH' and not obj.name.startswith(('Hunter pack','Pack ','Feather')):
            obj.data.materials[0]=hold
    # Preserve the actual ponytail silhouette where it passes the carrier.
    for obj in bpy.data.collections['03 Chestnut'].objects:
        obj.hide_render=False
if not a.part and '10 Beard' in bpy.data.collections:
    bpy.data.collections['10 Beard'].hide_render=False
sc.render.resolution_x=112*a.size
sc.render.resolution_y=144*a.size
sc.cycles.samples=1
sc.render.use_persistent_data=True
if a.tga:sc.render.image_settings.file_format='TARGA_RAW'
def srgb(c):
    return round(255*(12.92*c if c<.0031308 else 1.055*c**(1/2.4)-.055))
palette={}
for mat in bpy.data.materials:
    if not mat.node_tree:continue
    nodes=mat.node_tree.nodes
    ramp=next((n for n in nodes if n.type=='VALTORGB'),None)
    emit=next((n for n in nodes if n.type=='EMISSION'),None)
    if not emit:continue
    values=[p.color for p in ramp.color_ramp.elements] if ramp else [emit.inputs[0].default_value]
    palette[mat.name]=[''.join('%02x'%srgb(c) for c in color[:3]) for color in values]
(a.dest/'palette.json').write_text(json.dumps(palette,indent=2))
degrees=runpy.run_path(str(Path(__file__).with_name('GameView.py')))['ANGLES']
rig=bpy.data.objects['Arthur']
frames=[]
for entry in a.keys.split(','):
    n=[int(s) for s in entry.split('-')]
    frames.extend(range(n[0],n[-1]+1))
# Every layer sees the same geometry and pose, including the depth
# references for the fringe, beard and pack. Only the root turns.
for r in map(int,a.rows.split(',')):
    rig.rotation_euler.z=math.radians(degrees[r])
    for k in frames:
        sc.frame_set(k)
        suffix='tga' if a.tga else 'png'
        sc.render.filepath=str((a.dest/f'{r}-{k-1:02d}.{suffix}').resolve())
        bpy.ops.render.render(write_still=True)
print('BAKED',len(a.rows.split(','))*len(frames))

"""Build the original Arthur turntable, walk and run study in a fresh Blender process.
All vertices, seams, locks and face details are real geometry. Units below are cm.
Only use with --background --factory-startup. The bake reads the saved .blend.
"""
import bpy, sys, math, argparse, runpy
from pathlib import Path
from math import sin, cos, pi, radians, sqrt, copysign
from mathutils import Vector, Matrix, Euler

parser=argparse.ArgumentParser()
parser.add_argument('destination',type=Path)
parser.add_argument('--character',choices=['Arthur','Hunter','Guard'],default='Arthur')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
if not bpy.app.background or bpy.data.filepath:
    raise RuntimeError('Run in a fresh, background-only Blender process.')
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.name=args.character+' | Ferry Landing'
sc['Character']=args.character
sc.render.engine='CYCLES'
sc.cycles.device='CPU'
sc.cycles.samples=4
sc.cycles.use_denoising=False
sc.cycles.max_bounces=0
sc.cycles.transparent_max_bounces=20
sc.cycles.pixel_filter_type='BOX'
sc.view_settings.view_transform='Standard'
sc.render.dither_intensity=0
sc.render.film_transparent=True
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGBA'
sc.render.resolution_x=672
sc.render.resolution_y=864
sc.render.resolution_percentage=100
sc.render.filepath='//'+args.character+'-Render.png'
sc.world=bpy.data.worlds.new('Neutral studio')
sc.world.color=(.13,.095,.085)
# One centimetre is one output texel on the camera plane.
V=lambda v:Vector(v)*.01
def rgb(c):
    def linear(v):
        v=int(v,16)/255
        return v/12.92 if v<.04045 else ((v+.055)/1.055)**2.4
    return (*[linear(c[i:i+2]) for i in (0,2,4)],1)
pal={
 'Skin':'a6564b d98665 f3ae7f ffce99 ffdbab',
 'Blush':'cf715e ec8b72 f99e7c',
 'Ear':'924847 bd6556 e4936a',
 'Brow':'4a2730 69372c',
 'Iris':'251927 3a2330',
 'Honey':'8d4834 be693e',
 'Milk':'fff1c4',
 'Ivory':'eccec0 fff2dc',
 'Lip':'84403b 9e5042',
 'Hair':'312032 502c36 773e34 9e5538 b96842',
 'Fringe':'392334 563036 804335 a85b39 c77546',
 'Undercoat':'302032 492834 693634',
 'Copper':'c27140 e99955 f9bd73',
 'Linen':'72525c af8272 d9b88e f5dfb3 fff0cd',
 'Folds':'775258 a27561 cda075 eeca8b',
 'Wine':'361e36 59253c 823042 b13d46 ce5b4e',
 'Hem':'713534 a65237 cf804e ecaf67',
 'Breeches':'252032 37354c 4d5065 636d80',
 'Binding':'322130 4d2b32 6b3830 874b32',
 'Russet':'302033 512d35 733c32 9b5535 bc7548',
 'Sole':'241a29 382334 503037',
 'Gold':'804128 b1662d e69c3b f7c854 ffe7a4',
 'Ink':'271a29'
}
if args.character!='Arthur':
    # Costume scripts use the same procedural primitives and bind pose.
    costume=Path(__file__).with_name(args.character+'.py')
    exec(compile(costume.read_text(encoding='utf-8'),str(costume),'exec'),globals())
    palette(pal)
mats={}
for name,colors in pal.items():
    stops=colors.split()
    mat=bpy.data.materials.new(name)
    mats[name]=mat
    mat.diffuse_color=rgb(stops[int(.62*len(stops))])
    if not mat.use_nodes: mat.use_nodes=True
    tree=mat.node_tree
    tree.nodes.clear()
    def node(t,x,y):
        n=tree.nodes.new(t)
        n.location=(x,y)
        return n
    link=tree.links.new
    out=node('ShaderNodeOutputMaterial',480,0)
    emit=node('ShaderNodeEmission',245,0)
    emit.inputs['Color'].default_value=rgb(stops[0])
    link(emit.outputs[0],out.inputs[0])
    if len(stops)>1:
        norm=node('ShaderNodeNewGeometry',-620,0)
        dot=node('ShaderNodeVectorMath',-425,0)
        dot.operation='DOT_PRODUCT'
        dot.inputs[1].default_value=Vector((-.52,-.52,.68)).normalized()
        link(norm.outputs['Normal'],dot.inputs[0])
        add=node('ShaderNodeMath',-240,0)
        add.operation='MULTIPLY_ADD'
        add.inputs[1].default_value=.5
        add.inputs[2].default_value=.5
        link(dot.outputs['Value'],add.inputs[0])
        ramp=node('ShaderNodeValToRGB',-40,0)
        r=ramp.color_ramp
        r.interpolation='CONSTANT'
        r.elements.remove(r.elements[1])
        r.elements[0].color=rgb(stops[0])
        thresholds={2:[.61],3:[.44,.73],4:[.38,.60,.81],5:[.36,.55,.73,.92],
                    6:[.35,.5,.64,.79,.92],7:[.26,.4,.545,.695,.84,.957]}[len(stops)]
        # Keep the lit cheek a single plane and the warm sheen of the
        # hair confined to the tops of the locks. Matte cloth catches less light.
        thresholds={
            'Skin':[.27,.45,.66,.975], 'Hair':[.27,.48,.73,.962],
            'Fringe':[.27,.48,.73,.962], 'Linen':[.3,.47,.65,.94],
            'Wine':[.31,.53,.69,.95], 'Russet':[.29,.5,.69,.945],
        }.get(name,thresholds)
        for pos,color in zip(thresholds,stops[1:]):
            r.elements.new(pos).color=rgb(color)
        link(add.outputs[0],ramp.inputs[0])
        link(ramp.outputs[0],emit.inputs[0])
# Each part's vertices follow its bone. Geometry stays editable in the bind pose.
groups={}
for title in ['01 Controls','02 Face','03 Chestnut','04 Doublet','05 Hands','06 Breeches','07 Boots','08 Camera','09 Base','10 Beard']:
    col=bpy.data.collections.new(title)
    sc.collection.children.link(col)
    groups[int(title[:2])]=col
arm=bpy.data.armatures.new('Arthur • FK')
rig=bpy.data.objects.new('Arthur',arm)
groups[1].objects.link(rig)
arm.display_type='STICK'
rig.show_in_front=False
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
def joint(name,base,tip,parent=None):
    b=arm.edit_bones.new(name)
    b.head=V(base)
    b.tail=V(tip)
    if parent:b.parent=arm.edit_bones[parent]
joint('Root',(0,0,0),(0,0,10))
joint('Pelvis',(0,0,33),(0,0,44),'Root')
joint('Chest',(0,0,44),(0,0,65),'Pelvis')
joint('Look',(0,0,69),(0,0,73),'Chest')
joint('Head',(0,0,69),(0,0,101),'Look')
joint('Blink',(0,-21,93.5),(0,-21,102),'Head')
for s,k in [(-1,'.R'),(1,'.L')]:
    joint('UpperArm'+k,(s*16,0,62),(s*21,0,50.5),'Chest')
    joint('Forearm'+k,(s*21,0,50.5),(s*23,-2,39),'UpperArm'+k)
    joint('Hand'+k,(s*23,-2,39),(s*23,-3,34),'Forearm'+k)
    joint('Thigh'+k,(s*8,0,34),(s*9,0,20),'Pelvis')
    joint('Shin'+k,(s*9,0,20),(s*9.5,0,6),'Thigh'+k)
    joint('Foot'+k,(s*9.5,0,6),(s*9.5,-9,4),'Shin'+k)
bpy.ops.object.mode_set(mode='OBJECT')
rig.select_set(False)
group,bone=2,'Head'
def mesh(name,verts,faces,mat):
    m=bpy.data.meshes.new(name)
    # Real local origins make each detachable piece easy to edit or replace.
    center=sum((Vector(p) for p in verts),Vector())/len(verts)
    m.from_pydata([V(Vector(p)-center) for p in verts],[],faces)
    m.update()
    o=bpy.data.objects.new(name,m)
    groups[group].objects.link(o)
    o.location=V(center)
    o.parent=rig
    m.materials.append(mats[mat])
    for p in m.polygons:p.use_smooth=True
    o.vertex_groups.new(name=bone).add(list(range(len(verts))),1,'REPLACE')
    o.modifiers.new('FK','ARMATURE').object=rig
    return o
def sp(x,k):
    return copysign(abs(x)**k,x)
def shell(name,loops,mat):
    n=len(loops[0])
    faces=[]
    for i in range(len(loops)-1):
        for j in range(n):
            a=i*n+j
            b=i*n+(j+1)%n
            faces.append((a,b,b+n,a+n))
    last=n*(len(loops)-1)
    faces.extend([tuple(reversed(range(n))),tuple(range(last,last+n))])
    return mesh(name,[p for r in loops for p in r],faces,mat)
def rings(name,profile,mat,k=1,n=48):
    # sections are (z, horizontal radius, depth radius, horizontal/depth offset)
    loops=[]
    for z,w,d,*xy in profile:
        x,y=xy or (0,0)
        loops.append([(x+w*sp(cos(t*2*pi/n),k),y+d*sp(sin(t*2*pi/n),k),z) for t in range(n)])
    return shell(name,loops,mat)
def oval(name,c,r,mat,k=1,rot=(0,0,0),n=20):
    R=Euler(tuple(map(radians,rot))).to_matrix()
    loops=[]
    for i in range(n//2+1):
        v=(i/(n//2)-.5)*(pi-.003)
        cv,sv=sp(cos(v),k),sp(sin(v),k)
        loops.append([Vector(c)+R@Vector((r[0]*cv*sp(cos(t*2*pi/n),k),r[1]*cv*sp(sin(t*2*pi/n),k),r[2]*sv)) for t in range(n)])
    return shell(name,loops,mat)
def smooth_path(path,steps=3):
    # Interpolate the radius as well as the centreline so that highlights
    # continue around locks, garment folds and tapered facial lines.
    if len(path)<3:return path
    curve=[]
    for i in range(len(path)-1):
        a,b,c,d=[path[max(0,min(len(path)-1,i+k))] for k in (-1,0,1,2)]
        for j in range(steps):
            t=j/steps
            curve.append(tuple(y+.5*t*((z-x)+t*((2*x-5*y+4*z-w)+t*(3*(y-z)+w-x)))
                          for x,y,z,w in zip(a,b,c,d)))
    curve.append(path[-1])
    return curve

def sweep(name,path,mat,axis=(1,0,0),n=12):
    path=smooth_path(path)
    # Tapered cross sections orthogonal to a curved centreline.
    loops=[]
    for i,(x,y,z,w,d) in enumerate(path):
        tangent=Vector(path[min(i+1,len(path)-1)][:3])-Vector(path[max(0,i-1)][:3])
        t=tangent.normalized()
        a=Vector(axis)
        a=(a-a.dot(t)*t).normalized()
        b=t.cross(a)
        loops.append([Vector((x,y,z))+a*(w*cos(j*2*pi/n))+b*(d*sin(j*2*pi/n)) for j in range(n)])
    return shell(name,loops,mat)
def piping(name,pts,r,mat,axis=(0,1,0)):
    return sweep(name,[(*p,r,r) for p in pts],mat,axis,10)


# Hair, ears and all face parts share one sphere. Model only the
# sockets and the tip of the nose into the front hemisphere.
exec(compile(Path(__file__).with_name('FaceSurface.py').read_text(), 'FaceSurface.py', 'exec'))

def sculpt_face():
    obj=oval('Cheeks',(0,0,HEAD_Z),(RADIUS,)*3,'Skin',n=160)
    for v in obj.data.vertices:
        if v.co.y<0:
            v.co.y-=.01*relief(v.co.x*100,HEAD_Z+v.co.z*100)
    obj.data.update()
sculpt_face()
bone='Chest'
rings('Neck',[(61,7.4,7),(69,7.4,7),(76,7.4,7)],'Skin')
bone='Head'
def feature(name,x,z,rx,rz,offset,mat,power=1,thickness=.25):
    # Place the feature just above the same surface in every view.
    loops=[]
    for i in range(13):
        angle=(i/12-.5)*(pi-.002)
        arc=sp(cos(angle),power)
        loop=[]
        for j in range(32):
            az=j*pi/16
            u=x+rx*arc*sp(cos(az),power)
            v=z+rz*sp(sin(angle),power)
            depth=offset+thickness*arc*sp(-sin(az),power)
            loop.append((u,cheek_y(u,v)-depth,v))
        loops.append(loop)
    return shell(name,loops,mat)
def pencil(name,pts,mat):
    offset=.69 if name=='Mouth' else .42
    sweep(name,[(x,cheek_y(x,z)-offset,z,w,.42) for x,z,w in pts],mat,(0,0,1))
for s in (-1,1):
    oval('Ear',(25.7*s,-1.3,89.4),(5.2,4.5,6.4),'Skin',.96,(0,-s*12,0),32)
    oval('Concha',(28*s,-4.7,89.4),(2.25,1.12,3.7),'Ear',1,(0,-s*16,24*s),28)
    oval('Helix',(27.9*s,-5.3,87.7),(1.3,.85,1.7),'Skin')
    bone='Blink'
    feature('White',(EYE_X-.12)*s,EYE_Z-.35,4.18,5.17,.12,'Ivory',.82,thickness=.085)
    feature('Eye',EYE_X*s,EYE_Z,2.88,5.36,.24,'Iris',.82,thickness=.10)
    feature('Iris',EYE_X*s,EYE_Z-2.61,1.78,1.57,.34,'Honey',.86,thickness=.095)
    feature('Pupil',EYE_X*s,EYE_Z+.45,2.13,3.44,.43,'Ink',.89,thickness=.095)
    feature('Catchlight',EYE_X*s-.64,EYE_Z+2.30,1.03,1.02,.54,'Milk',thickness=.095)
    bone='Head'
    pencil('Eyebrow',[(s*5.8,102,.38),(s*7.5,102.45,1.08),
        (s*10.2,102.7,1.12),(s*12.7,102.45,.88),(s*14.64,101.64,.22)],'Brow')
feature('Nose',0,88.63,1.58,.82,.15,'Blush')
pencil('Mouth',[(-3.4,84.2,.52),(-2.34,83.55,.88),(0,83.3,.94),
        (2.34,83.55,.88),(3.4,84.2,.52)],'Lip')
group=3
# Scalp with a rising forehead hairline and a much lower nape.
loops=[]
for i in range(25):
    loop=[]
    for j in range(80):
        a=j*pi/40
        forehead=max(0,-sin(a))
        low=-.88+1.46*forehead**1.09
        v=low+(1.565-low)*(i/24)
        loop.append((29.25*cos(v)*cos(a),.18+29.35*cos(v)*sin(a),97.8+28.1*sin(v)))
    loops.append(loop)
# Tuck the hairline into the skull rather than capping the uneven
# outline with one flat polygon that intersects the temples.
loops.insert(0,[(x*.85,y*.85,HEAD_Z+(z-HEAD_Z)*.88) for x,y,z in loops[0]])
shell('Chestnut • crown',loops,'Undercoat')
# Broad locks, cut across a side part. Points narrow at the ends.
def lock(name,pts,mat='Hair',axis=(1,0,0)):
    pts=[(x*1.05,y*(1.205 if y<0 else 1.076),98+(z-98)*1.03,w*1.045,d*1.06) for x,y,z,w,d in pts]
    return sweep(name,pts,mat,axis,24)
for i in range(-3,4):
    a=i*.42
    u,v=sin(a),cos(a)
    def section(rad,z,w,d,drift=0):
        return (rad*u+v*drift,2+rad*v-u*drift,z,w,d)
    lock('Nape',[section(15,117,5,3),section(23,108,7.4,4.4),section(25,97,7.3,3.5),
      section(23,87,6,3,1.7),section(20,78+abs(i)*1.7,3.7,1.7,3),
      section(22,74+abs(i)*1.9+(i%2)*3,.35,.32,6)],'Undercoat' if i%2 else 'Hair',(v,-u,0))
    lock('Crown sweep',[section(1,123,2,2),section(13,120,5.3,4.6),section(23,113,7,4.5),
       section(26.5,104,7,4,1),section(27,98,5,3,3),section(29.5,90+abs(i)+(i%2)*3,.25,.27,7)],
       'Hair' if i%3 else 'Fringe',(v,-u,0))
for s in (-1,1):
    lock('Temple',[(s*17,-8,117,6,5),(s*22,-12,110,7,5),(s*23.5,-13,103,5,4),
        (s*23.5,-13.8,93,3.1,2.6),(s*23,-13.8,88,.29,.3)],'Undercoat',(0,1,0))
    lock('Side flick',[(s*14,-2,119,6,6),(s*22,-5,115,7,5.5),(s*26,-6,109,8,5),
        (s*27.3,-6,102,6.5,4.6),(s*31,-4,96,.24,.26)],'Hair',(0,1,0))
    lock('Side curl',[(s*21,-10,115,5,4),(s*24,-12,107,6.2,5),
        (s*26,-11,102,5.5,4.5),(s*29.5,-7,96,.2,.2)],'Fringe',(0,1,0))
lock('Forelock',[(10,-3,122,5.8,4.8),(6,-10,121,10,6.2),(1,-17,118,11,6),
    (-5,-19.4,118.3,9.6,5),(-10,-20,116.4,7.8,4.3),(-16,-19.8,112.2,5.6,2.9),(-21,-17,103.5,.2,.3)],'Fringe')
lock('Parting',[(10,-4,122,6,5),(14,-12,117,7.5,5.8),(17,-17,112,6,5),
    (20,-16,108,4,3),(20.4,-16.9,102.4,.24,.28)])
lock('Fringe',[(8,-13,117,5,4),(7,-18,117,7,5),(4,-20,116,6.6,4),
    (1,-21.6,113.6,4.7,3),(-4,-22.8,108.5,.16,.23)])
lock('Flick',[(8,-1,122,4.5,3.7),(0,-4,124,7,5.4),(-10,-6,122,7,4.5),
    (-20,-7,117,6,3),(-29,-5,116,.4,.3)],'Hair',(0,1,0))
lock('Flick',[(14,1,121,4.2,3.5),(12,-5,125,5,4),
    (7,-8,129,3,2.5),(1,-8,134,.16,.12)],'Fringe',(0,1,0))
lock('Sidelock',[(-1,-9,120,7,5),(-11,-13,117,8.4,6),(-19,-15,112,6.4,5),
    (-23,-15,109,5,3),(-31,-13,105,.2,.2)])
# A broken stroke across the forelock follows the volume as the head turns.
lock('Glint',[(2.5,-19.65,124,.15,.12),(-.9,-21.19,123.14,1.17,.73),
    (-4.7,-21.85,122.17,1.23,.74),(-7,-22.46,121.45,.18,.12)],'Copper')
lock('Glint', [(-7.55,-22.53,121.2,.14,.12),(-8.96,-22.64,120.58,.86,.66),
    (-11.35,-22.72,119.18,.12,.12)],'Copper')
lock('Windswept',[(9,2,121,6,4),(16,2,122,5,4),(22,3,122,3,2.4),(25,5,123.3,.1,.1)],'Hair',(0,1,0))
lock('Cowlick',[(2,3,120,6,5),(-3,2,125,5,3),(-6,0,128,3,1.7),(-12,-2,130,.1,.1)],'Hair',(0,1,0))
# The doublet follows a pear-shaped waist. The overlap of the shirt, lapels
# and belt is sculpted into the front so it survives an oblique projection.
group,bone=4,'Chest'
rings('Doublet',[(26.75,17.1,13.55),(27.66,18.45,14.36),(33,16.4,12.7),(39,16,13),(48,16.5,13.1),
    (56,17.8,12.7),(61,18.3,11.4),(64,15,9.8),(66,9,8.4),(67,7.4,7.1)],'Wine',.87)
rings('Bound hem',[(26.7,17.2,13.58),(27.64,18.6,14.54),(28.48,18.33,14.28)],'Hem',.87)
rings('Standing collar',[(60,10.2,9.5),(63,10.65,10.48),(67,9.65,9.2),(68,8.95,8.38)],'Linen',.85)
rings('Shirt V',[(46,1,.55,0,-13),(49,4,1.6,0,-12.8),(57,8,2.4,0,-11.3),
    (63,8.2,2,0,-9.7),(65,6,1.4,0,-8.3)],'Linen')
for s in (-1,1):
    piping('Piping',[(s*10,-8,64),(s*9,-11.6,59),(s*6,-13,52),(s*1,-13.5,46),(.35*s,-13.25,39)],.85,'Hem')
    sweep('Lapel',[(s*7,-7.3,66,1.9,1.5),(s*6.2,-10.7,62,4.4,2.4),
        (s*5.8,-12.5,59.7,3.7,1.7),(s*7.3,-14.6,54.6,.3,.25)],'Linen')
    piping('Back yoke',[(s*15,7,59),(s*9,11.62,55),(0,13.15,51)],.74,'Hem')
    piping('Stitch',[(s*8,11.8,53),(s*4,13.12,51.2),(0,13.37,48.9)],.49,'Hem')
    piping('Collar stitch',[(s*9.6,-9.65,61),(s*10.34,-11.6,57),(s*6.9,-12.9,51)],.63,'Hem')
# The pair of clasps sits above the belt, clear of the moving sleeves.
for s in [-1,1]:
    oval('Lapel clasp', (6.8*s,-13,49.8),(1.56,1.36,1.72),'Gold',.66,(0,45,0))
oval('Copper button',(0,13.33,50.85),(1.72,.85,1.87),'Gold',.67,(0,45,0))
for z in (42,47,52,57):
    oval('Stud',(0,-14.4 if z>50 else -13.6,z),(1.4,1,1.35),'Gold',.74)
for s in [-1,1]:
    piping('Shirt ties',[(s*3,-14,57),(-s*2.15,-14.8,53.2)],.64,'Russet')
rings('Belt',[(30.6,17,13),(31.5,17.65,13.7),(37,17.6,13.63),(38,16.6,13)],'Binding',.85)
for z in (31.7,36.8):
    rings('Welt',[(z-.32,17.65,13.7),(z+.32,17.65,13.8)],'Russet',.85)
oval('Buckle',(0,-14,34.3),(5.15,1.25,4.52),'Gold',.34)
oval('Opening',(0,-15.23,34.3),(3.26,.44,2.73),'Sole',.35)
piping('Prong',[(-.15,-15.85,34.35),(4.3,-15.85,34.35)],.69,'Gold')
oval('Purse',(-13.94,-9.3,30),(5.7,3.8,5.84),'Russet',.58,(0,5,-38))
oval('Flap',(-14.8,-11.2,32.4),(6,3.35,3.44),'Binding',.57,(0,5,-38))
oval('Purse clasp',(-17.5,-13.9,31.5),(1.22,.85,1.26),'Gold')


group,bone=6,'Pelvis'
oval('Seat',(0,0,30),(15.2,10.3,9.36),'Breeches',.8)
group,bone=9,'Chest'
rings('Torso',[(33,14.7,10.7),(39,15,11.5),(46,15.3,12.4),(53,15.3,11.8),
    (60,17,10.7),(63,16.2,10),(65,12,8.2),(66.3,7.5,7)],'Skin',.92)
oval('Navel',(0,-11.95,43),(1.08,.4,.67),'Blush')
bone='Pelvis'
rings('Waistband',[(32,15.7,11.5),(34,16.1,12.4),(38,16,12.25),(39,15.5,12)],'Breeches',.89)
piping('Waist stitch',[(-9,-10.6,36),(-5,-12.18,33),(-2,-12.18,31)],.95,'Russet')
for s,k in [(-1,'.R'),(1,'.L')]:
    group,bone=4,'UpperArm'+k
    def piece(title,rows,mat,power=1):
        return rings(title+k,[(z,w,d,s*x,y) for z,w,d,x,y in rows],mat,power,36)
    piece('Sleeve',[(49.3,5.7,5.8,21,0),(52.3,7.52,7.43,20.4,0),(55,8.28,8.4,19.5,0),
          (58,8.2,8.3,18.5,0),(62,7.6,7.8,16.5,0),(65,5.62,6,16,0),(66,2,3,15,0)],'Linen')
    piece('Cuff lining',[(47.45,5.8,5.8,21,0),(48.35,7,7,21,0),(50.9,7.5,7.4,20.5,0),(52.7,6,6,20.4,0)],'Folds')
    piece('Rolled cuff',[(48.9,7.15,7.15,21,0),(49.66,7.82,7.64,21,0),(51.44,7.94,7.6,20.6,0),(52.35,7.22,7.44,20.3,0)],'Linen')
    group,bone=5,'Forearm'+k
    piece('Forearm',[(36.5,3.75,4.14,23,-2),(40,4.24,4.47,23,-1.6),(45,5.36,5.65,21.9,-.48),(49,5.47,5.62,21,0),(51.4,5.1,5.12,20.75,0),(53.5,3.47,3.61,20.7,0)],'Skin')
    # A narrow leather wristband leaves the elbow and knuckles readable
    # at map scale. It belongs to the doublet, never to the bare hands.
    group=4
    piece('Wristband',[(39.86,4.67,4.98,23,-1.56),(40.52,5.14,5.35,22.89,-1.39),
        (42.34,5.43,5.72,22.47,-1.09),(42.84,5.04,5.45,22.36,-.98)],'Russet')
    piece('Wrist welt',[(40,4.78,5.05,23,-1.56),(40.96,5.3,5.57,22.8,-1.34)],'Binding')
    oval('Rivet'+k,(s*27.02,-4.41,41.7),(1.02,.97,.93),'Gold')
    group,bone=5,'Hand'+k
    oval('Palm'+k,(23.25*s,-2.6,35.9),(5.16,6.15,5.03),'Skin',.8,(8,0,0))
    for i in range(3):
        oval('Knuckle'+k,(s*(23.51+.41*i),-6.1+3.4*i,32.56+.23*i),(4.05,2.28,2.94),'Skin',.79)
    oval('Thumb'+k,(s*21.65,-7.54,36.5),(2.88,2.94,4.03),'Skin',.9,(24,-s*15,0))
    piping('Thumb crease'+k,[(s*22.5,-9.3,35.6),(s*22.8,-8.5,34.4),(s*21.5,-8.2,33.4)],.55,'Blush')
    for y in (-4.4,-1.1):
        piping('Finger crease'+k,[(s*27.84,y,33.7),(s*27.52,y,32.2),(s*26.6,y,31)],.47,'Ear')
    group,bone=9,'UpperArm'+k
    piece('Upper arm',[(45.3,4.72,4.8,21,0),(48,5.63,5.86,21,0),(55,6,6.5,19,0),
           (60,6.7,6.8,17,0),(64,5.2,5.23,16,0),(66,2,2,16,0)],'Skin')
    bone='Shin'+k
    piece('Calf',[(4,4.77,4.91,9.5,0),(9,4.9,5.3,9.5,0),(14,5.74,6.2,9.2,0),(20,5.8,5.95,9,0)],'Skin')
    bone='Foot'+k
    piece('Bare foot',[(0,5.3,8.68,9.5,-3.02),(1,6.15,8.5,9.5,-2.55),(3.4,6.67,8.65,9.5,-2.8),
           (5.54,6,7.6,9.5,-2),(7.4,4.98,5.5,9.5,-.6),(9,4.5,4.5,9.5,0)],'Skin',.84)
    for idx in range(3):
        oval('Toe tip'+k,(s*(6.25+3.45*idx),-10.1+.28*idx,2.8),(2.43-.24*idx,2.1,2.37-.24*idx),'Skin')
    group,bone=6,'Thigh'+k
    # The top stays beneath the belt. Give the moving knee its own
    # volume while blending the waistband to the pelvis through the hem.
    trousers=piece('Breeches',[(15.6,5.54,5.4,9,0),(18,6.82,6.53,9,0),(20,7.35,7.27,9,0),
        (22,7.73,7.62,9,0),(24,7.8,7.95,8.8,0),(26,7.84,8.3,8.6,0),
        (29,7.82,8.54,8.3,0),(33,7.32,8,8,0),(36,6.9,6,8,0)],'Breeches',.93)
    waist=trousers.vertex_groups.new(name='Pelvis')
    for v in trousers.data.vertices:
        z=(trousers.location.z+v.co.z)*100
        t=min(1,max(0,(z-18)/11))
        blend=t*t*(3-2*t)
        waist.add([v.index],blend,'REPLACE')
        trousers.vertex_groups[bone].add([v.index],1-blend,'REPLACE')
    group,bone=7,'Shin'+k
    piece('Boot',[(3.5,5.6,5.7,9.5,-.4),(7,6.26,6.5,9.5,0),(11.45,6,6.25,9.3,0),
          (17,7.24,7.35,9,0),(20.2,6.84,6.9,9,0)],'Russet',.88)
    piece('Turnover',[(12.8,6.6,6.88,9.3,0),(14.25,7.55,7.93,9.15,0),
          (17.4,7.8,8.08,9,0),(18.26,7.25,7.4,9,0)],'Binding',.9)
    piece('Edging',[(16.55,7.9,8.2,9,0),(17.19,7.86,8.28,9,0),(17.88,7.78,8.08,9,0)],'Russet',.9)
    bone='Foot'+k
    piece('Sole',[(0,6.83,9.14,9.6,-3.06),(.8,7.53,9.73,9.6,-3.2),(2.55,7.58,9.8,9.6,-3.22),
          (3.31,7.29,9.4,9.6,-3.24)],'Sole',.73)
    piece('Toe',[(2.85,7.1,9.25,9.6,-3.2),(4.2,7.35,9.42,9.6,-3.2),(6,7.1,9,9.6,-3),
          (8.1,6.44,7.5,9.5,-2),(10,5.72,6,9.4,-.54),(11,4,4.8,9.4,-.2)],'Russet',.83)
    piece('Instep',[(7.72,6.41,7.68,9.5,-2.1),(8.85,6.41,7.16,9.5,-1.58),
          (9.5,6.15,6.68,9.5,-1.3)],'Binding',.83)
    oval('Stud'+k,(s*15.3,-4.15,8.82),(1,1.18,1.07),'Gold')
if args.character!='Arthur':
    dress()
groups[9].hide_render=True
groups[9].hide_viewport=True
# Orthographic projection: 30 degrees above the floor gives a 2:1 board.
cam=bpy.data.cameras.new('Ferry • 2 to 1')
camera=bpy.data.objects.new('Arthur | Orthographic',cam)
groups[8].objects.link(camera)
sc.camera=camera
cam.type='ORTHO'
cam.ortho_scale=1.44
# Leave three texels for the extended toe and the outline in the 144-high cel.
target=Vector((0,0,.57/cos(pi/6)))
camera.location=target+Vector((0,-cos(pi/6),.5))*6
camera.rotation_euler=(pi/3,0,0)
def pose(name,rot=(0,0,0),move=(0,0,0),scale=(1,1,1)):
    pb=rig.pose.bones[name]
    rest=pb.bone.matrix_local.to_3x3()
    pb.rotation_mode='QUATERNION'
    pb.rotation_quaternion=(rest.inverted()@Euler(tuple(map(radians,rot))).to_matrix()@rest).to_quaternion()
    pb.location=rest.inverted()@V(move)
    pb.scale=scale
    for key in ('rotation_quaternion','location','scale'):
        pb.keyframe_insert(data_path=key,frame=f,group=name)
# Local -Y is forward. Each pitch is the orientation of the sole relative
# to the floor, not relative to the shin. Positive pitch rolls onto the toe.
# Stance targets advance by exactly stride/16. After toe-off the ankle
# follows the return curve until the next contact on this same foot.
WALK={
    'stride':48., 'duration':704, 'stance':9,
    'pitch':(-9,-3,0,0,0,0,1,5,11,16,19,16,9,1,-4,-8),
    'lift':(0,0,0,0,0,0,0,0,0,.70,1.52,2.28,2.66,2.33,1.62,.85),
    'swing':(11.72,10.26,6.52,1.43,-4.02,-8.81,-11.64),
    'drop':(2.08,2.48,2.01,1.24,.72,.57,.93,1.54),
}
# Keep the hip high through push-off. The trailing ankle continues behind
# the pelvis during flight, then the heel folds as the other foot takes weight.
# Reaching backwards before lifting gives the thigh room to extend.
RUN={
    'stride':72., 'duration':512, 'stance':6,
    'pitch':(-4,-1,0,1,5,12,20,29,35,36,30,20,10,2,-3,-5),
    'lift':(0,0,0,0,0,0,0.94,2.06,3.66,4.25,4.63,4.14,3.08,3.76,4.03,2.75),
    'swing':(13.83,17.26,17.91,15.8,11.71,6.56,-0.24,-6.8,-11.43,-12.79),
    'drop':(2.26,2.77,2.38,1.44,0.33,-0.34,-0.54,0.56),
}
sc['StrideCM']=WALK['stride']
sc['RunStrideCM']=RUN['stride']
sc['WalkCycleMs']=WALK['duration']
sc['RunCycleMs']=RUN['duration']

def foot_target(k,s,phase,height,gait):
    pitch=gait['pitch'][phase]
    yaw=s*3
    foot=V((s*9.5,0,6))
    turn=Euler((radians(pitch),0,radians(yaw))).to_matrix()
    sole=bpy.data.objects['Sole'+k]
    ground=min((turn@(v.co+sole.location-foot)).z*100 for v in sole.data.vertices)
    if phase<gait['stance']:
        # Rotate around the ground contact at the heel or toe. Keep the
        # centre of stance directly below the hips for both gaits.
        edge=6.08 if pitch<0 else -12.2
        ground_pos=(phase-(gait['stance']-1)/2)*gait['stride']/16
        reach=ground_pos+edge*(1-cos(radians(pitch)))-6*sin(radians(pitch))
    else:
        reach=gait['swing'][phase-gait['stance']]
    depth=34+height+ground-gait['lift'][phase]
    distance=math.hypot(reach,depth)
    if distance>28.001:raise ValueError(f'Ankle out of reach at {f}/{phase}: {distance}')
    bend=math.acos(min(1,distance/28))
    # Take the forward-facing solution throughout contact, load and flight.
    hip=math.atan2(reach,depth)-bend
    knee=2*bend
    ankle=Matrix.Rotation(-hip-knee,3,'X')@turn
    return math.degrees(hip),math.degrees(knee),tuple(map(math.degrees,ankle.to_euler()))

for f in range(1,41):
    running=f>=25
    moving=running or 2<=f<=17
    gait=RUN if running else WALK
    i=f-(25 if running else 2)
    cycle=i*pi/8
    # In a run the extremes of arm swing occur in flight, before contact.
    arm_phase=cycle+(.68 if running else .14)
    swing=cos(arm_phase) if moving else 0
    height=-gait['drop'][i%8] if moving else 0
    inhale=(f-19)/5 if 20<=f<=24 else 0
    shift=(.65*sin(cycle+.5) if running else .92*sin(cycle)) if moving else 0
    pose('Pelvis',move=(shift,0,height))
    lean=(10.5+1.45*cos(2*cycle-.49)) if running else (3.2 if moving else 0)
    pose('Chest',(lean,0,(7.5 if running else 4.6)*swing),move=(0,0,1.27*inhale))
    chest=rig.pose.bones['Chest']
    rest=chest.bone.matrix_local.to_3x3()
    chest_rot=rest @ chest.rotation_quaternion.to_matrix() @ rest.inverted()
    gaze=chest_rot.inverted() @ Matrix.Rotation(radians(-5 if running else -9),3,'X')
    pose('Head',tuple(map(math.degrees,gaze.to_euler())),
         move=(0,-2.35 if running else -3.14 if moving else -4.08,.56*inhale))
    lid={18:.53,19:.092}.get(f,1)
    pose('Blink',move=(0,-.83*(1-lid),(lid-1)*2.4),scale=(1,lid,1))
    for s,k in [(-1,'.R'),(1,'.L')]:
        leg=knee=0
        ankle=(0,0,s*3)
        if moving:
            phase=(i+(8 if s<0 else 0))%16
            leg,knee,ankle=foot_target(k,s,phase,height,gait)
        pose('Thigh'+k,(leg,0,0),move=(-shift,0,0))
        pose('Shin'+k,(knee,0,0))
        pose('Foot'+k,ankle)
        # Upper arm leads. Flex the elbow for the return, soften the wrist
        # and bring the forearm across the chest on the forward drive.
        if running:
            upper=16+s*35*cos(arm_phase+.14)
            elbow=-56+s*14*cos(arm_phase-.47)
            wrist=7-s*7*cos(arm_phase-.72)
        elif moving:
            upper=4+s*23*cos(arm_phase+.15)
            elbow=-18+s*12.5*cos(arm_phase-.52)
            wrist=4-s*4.5*cos(arm_phase-.76)
        else:
            upper=4-.9*inhale
            elbow=-7-1.2*inhale
            wrist=1
        pose('UpperArm'+k,(upper,-s*(6+1.1*inhale),0))
        pose('Forearm'+k,(elbow,0,-s*8 if running else 0))
        pose('Hand'+k,(wrist,0,-s*7))

for frame,label in [(1,'Rest'),(2,'Walk L'),(4,'Load'),(6,'Pass'),(10,'Walk R'),(14,'Pass'),
                    (18,'Blink'),(20,'Inhale'),(24,'Peak'),(25,'Run L'),(31,'Flight'),
                    (33,'Run R'),(39,'Flight')]:
    sc.timeline_markers.new(label,frame=frame)
sc.frame_start=25
sc.frame_end=40
sc.render.fps=32
sc.render.fps_base=1.024
sc.frame_set(1)
runpy.run_path(str(Path(__file__).with_name('GameView.py')))['install_game_view'](rig,groups[2])
rig.select_set(True)
bpy.context.view_layer.update()
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        v=area.spaces.active
        v.overlay.show_overlays=False
        v.shading.type='MATERIAL'
        v.shading.use_scene_world=True
        v.shading.use_scene_lights=True
        v.shading.color_type='MATERIAL'
        v.shading.light='FLAT'
        v.shading.show_cavity=False
        v.shading.cavity_type='WORLD'
        v.shading.show_object_outline=False
        v.region_3d.view_distance=2.15
        v.region_3d.view_location=Vector((0,0,.67))
        v.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
        v.region_3d.view_perspective='CAMERA'
        v.region_3d.view_camera_zoom=0
bpy.context.preferences.filepaths.save_version=0
sc['Guide']='01 rest / 02-17 walk / 18-19 lids / 20-24 inhale / 25-40 run. Rotate Arthur about Z in 45° steps. The front portrait is 0 degrees.'
bpy.ops.wm.save_as_mainfile(filepath=str(args.destination.resolve()),compress=True)
print(args.character,len(bpy.data.objects),'objects,',len(arm.bones),'bones')


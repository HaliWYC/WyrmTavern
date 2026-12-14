"""Build the measured ferry tavern as a self-contained glTF 2.0 model (metres)."""
from collections import defaultdict
from pathlib import Path
import json
import math
import random
import struct

ROOT = Path(__file__).resolve().parent
D = 17.94
rng = random.Random(730)
palette = {
    'plaster':'c7a982', 'plaster-light':'d6ba93', 'plaster-shadow':'b69876',
    'stone-dark':'534f46', 'stone':'817b6c', 'sandstone':'a69376',
    'stone-a':'898370', 'stone-b':'918b78', 'stone-c':'7d796b', 'stone-d':'877e6b',
    'oak':'95623d','oak-edge':'ad794c','oak-gold':'bf8c57','oak-dark':'68472f',
    'endgrain':'7c5537','beam':'765139','beam-edge':'8d6547','wood-shadow':'54402f',
    'linen':'777751','linen-hem':'9b9773','madder':'8f403a','madder-light':'aa5347',
    'madder-shadow':'763632','rope':'bda078','iron':'514f46','brass':'bc9657',
    'door':'835b3f','window':'edc481','lead':'736149','ceramic':'a79171',
    'cup':'866345','bread':'ba925a','wall-stone':'a1917b','glass':'e8ba75',
    'shelf-a':'926640','shelf-b':'946942','shelf-c':'8e6340','board-seam':'6c4b34',
}
gl = {'asset':{'version':'2.0','generator':'Wyrm Tavern hall model builder'},
      'scene':0,'scenes':[{'name':'Ferry landing tavern','nodes':[]}],
      'nodes':[], 'meshes':[], 'materials':[], 'cameras':[], 'buffers':[],
      'bufferViews':[], 'accessors':[]}
blob = bytearray()

def linear(c):
    c = int(c,16) / 255
    return c/12.92 if c <= .04045 else ((c+.055)/1.055)**2.4

material_ids = {}
for name, hex_color in palette.items():
    rgb = [linear(hex_color[n:n+2]) for n in (0,2,4)]
    m = {'name':name,'doubleSided':True,'pbrMetallicRoughness':
         {'baseColorFactor':rgb+[1.0],'roughnessFactor':.91,'metallicFactor':0.0}}
    if name in ('window','glass'):
        m['emissiveFactor'] = [c*.16 for c in rgb]
    material_ids[name] = len(gl['materials']); gl['materials'].append(m)

def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(a):
    n = math.sqrt(dot(a,a))
    return tuple(v/n for v in a) if n else (0,1,0)

def world(p): return (-p[0],p[1],p[2])

def accessor(data, ncomp, component, fmt, gltype, target, bounds=False):
    while len(blob)%4: blob.append(0)
    offset = len(blob)
    flat = [v for p in data for v in p] if ncomp>1 else data
    blob.extend(struct.pack('<'+str(len(flat))+fmt, *flat))
    view=len(gl['bufferViews']); gl['bufferViews'].append(
        {'buffer':0,'byteOffset':offset,'byteLength':len(blob)-offset,'target':target})
    info={'bufferView':view, 'componentType':component, 'count':len(data),'type':gltype}
    if bounds:
        info['min']=[min(p[i] for p in data) for i in range(ncomp)]
        info['max']=[max(p[i] for p in data) for i in range(ncomp)]
    idx=len(gl['accessors']);gl['accessors'].append(info);return idx

class Part:
    def __init__(self,name,cut=False):
        self.name, self.cut, self.groups = name,cut,defaultdict(lambda:([],[],[]))
    def face(self,pts,col,inside=None):
        verts=[world(p) for p in pts]
        normal=unit(cross(sub(verts[1],verts[0]),sub(verts[2],verts[0])))
        if inside and dot(normal,sub(verts[0],world(inside)))<0:
            verts.reverse();normal=tuple(-v for v in normal)
        pos,norm,indices=self.groups[col]; k=len(pos)
        pos.extend(verts);norm.extend([normal]*len(verts))
        for i in range(1,len(verts)-1):indices.extend((k,k+i,k+i+1))
    def box(self,x0,x1,y0,y1,z0,z1,col):
        if x0>=x1 or y0>=y1 or z0>=z1: raise ValueError((self.name,x0,x1,y0,y1,z0,z1))
        p=[(x,y,z) for y in (y0,y1) for z in (z0,z1) for x in (x0,x1)]
        ctr=((x0+x1)/2,(y0+y1)/2,(z0+z1)/2)
        for f in [(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)]:
            self.face([p[i] for i in f],col,ctr)
    def beam(self,a,b,width,depth,col):
        axis=unit(sub(b,a)); v=unit(cross(axis,(0,1,0) if abs(axis[1])<.95 else (1,0,0)))
        w=unit(cross(axis,v))
        ring=lambda p:[tuple(p[j]+sw*v[j]*width/2+sd*w[j]*depth/2 for j in range(3)) for sw,sd in [(-1,-1),(-1,1),(1,1),(1,-1)]]
        ar,br=ring(a),ring(b);c=tuple((x+y)/2 for x,y in zip(a,b))
        self.face(ar,col,c);self.face(br,col,c)
        for i in range(4):self.face((ar[i],ar[(i+1)%4],br[(i+1)%4],br[i]),col,c)
    def drum(self,x,z,levels,col,n=12):
        rings=[[(x+r*math.cos(k*math.tau/n),h,z+r*math.sin(k*math.tau/n)) for k in range(n)] for h,r in levels]
        ctr=(x,(levels[0][0]+levels[-1][0])/2,z)
        self.face(rings[0],col,ctr);self.face(rings[-1],col,ctr)
        for i in range(len(rings)-1):
            for k in range(n):
                self.face((rings[i][k],rings[i][(k+1)%n],rings[i+1][(k+1)%n],rings[i+1][k]),col,ctr)
    def finish(self):
        prim=[]
        for col,(p,n,i) in self.groups.items():
            indfmt='H' if len(p)<65536 else 'I'
            prim.append({'attributes':{'POSITION':accessor(p,3,5126,'f','VEC3',34962,True),
                                       'NORMAL':accessor(n,3,5126,'f','VEC3',34962)},
                         'indices':accessor(i,1,5123 if indfmt=='H' else 5125,indfmt,'SCALAR',34963),
                         'material':material_ids[col], 'mode':4})
        mesh=len(gl['meshes']);gl['meshes'].append({'name':self.name,'primitives':prim})
        node={'name':self.name,'mesh':mesh}
        if self.cut:node['extras']={'hideInOverview':True}
        gl['scenes'][0]['nodes'].append(len(gl['nodes']));gl['nodes'].append(node)

# A handful of independently selectable mesh nodes, with grouped surfaces by material.
floor=Part('Flagstone floor')
floor.box(-.12,12.12,-.15,-.018,-.1,D+.1,'stone-dark')
for row in range(32):
    z=row*.57
    if z>=D: break
    x=-.36 if row%2 else 0
    while x<12:
        width=rng.choice([.72,.8,.94,1.03,1.12])
        xa=max(x,0)+.009;xb=min(x+width,12)-.009
        if xb-xa>.045:
            floor.box(xa,xb,-.021,rng.uniform(-.008,0),z+.007,min(D,z+.57)-.007,rng.choice(['stone-a','stone-b','stone-c','stone-d']))
        x+=width
floor.finish()

def plaster_end(part,z0,z1,openings):
    intervals=sorted((x-w/2,x+w/2,h) for x,w,h in openings)
    start=0
    for a,b,h in intervals:
        if a>start:part.box(start,a,0,4.18,z0,z1,'plaster')
        part.box(a,b,h,4.18,z0,z1,'plaster-light')
        start=b
    if start<12:part.box(start,12,0,4.18,z0,z1,'plaster')
    for x in [0,2.05,4.1,8.25,10.15,11.9]:
        if not any(a-.1<x<b+.1 for a,b,h in intervals):
            part.box(x,x+.13,0,4.2,z0-.045,z1+.045,'beam')
    part.box(0,12,3.78,3.98,z0-.05,z1+.05,'beam')

def doorway(part,x,z,width,height,inward):
    # Arched head, narrow plank lines and a ring latch on the indoor face.
    a=width/2-.11
    for k in range(12):
        l=-a+2*a*k/12;r=-a+2*a*(k+1)/12
        mid=(l+r)/2
        h=height-.48+.34*math.sqrt(max(0,1-(mid/a)**2))
        part.box(x+l,x+r-.009,.016,h,z-.048,z+.048, 'door' if k%3 else 'endgrain')
    zf=z+inward*.065
    def plane(xa,xb,ya,yb,zz,d,col):part.box(xa,xb,ya,yb,zz-d,zz+d,col)
    for side in (-1,1):
        a0=x+side*(width/2-.08)
        for i in range(6):plane(a0-.105,a0+.105,i*(height-.44)/6,i*(height-.44)/6+(height-.44)/6-.008,zf,.095,'sandstone')
    for i in range(11):
        ang=math.pi*i/10
        cx=x+math.cos(ang)*(width/2-.05);cy=height-.46+math.sin(ang)*.39
        plane(cx-.105,cx+.105,cy-.11,cy+.11,zf,.095,'sandstone')
    for y in (.53,1.38):
        plane(x-width*.36,x+width*.36,y,y+.052,zf+inward*.05,.02,'iron')
    plane(x+.23*width,x+.23*width+.06,.87,.96,zf+inward*.055,.035,'brass')

entrance=Part('South street wall and entrance',True)
plaster_end(entrance,-.15,0,[(6,2,2.55)])
doorway(entrance,6,-.03,1.98,2.55,1);entrance.finish()
threshold=Part('Street entrance flush threshold and wall sill')
for k in range(4):
    threshold.box(5+k*.5+.004,5.5+k*.5-.004,-.045,.004,-.23,.20,'sandstone')
for a,b in [(0,4.96),(7.04,12)]:
    threshold.box(a,b,0,.10,-.09,.045,'wall-stone')
    threshold.box(a,b,.10,.126,-.082,.039,'beam-edge')
for x in (5,7):
    threshold.box(x-.075,x+.075,0,.234,-.14,.06,'sandstone')
threshold.finish()
rear=Part('North service wall with doors')
plaster_end(rear,D,D+.15,[(3.075,1,2.1),(7.075,1,2.1)])
for x in (3.075,7.075):doorway(rear,x,D+.025,.99,2.12,-1)
rear.finish()

walls=Part('Side walls and windows')
for x,direction in [(0,1),(12,-1)]:
    outer=x-.14 if direction==1 else x
    for i in range(6):
        z=i*D/6
        walls.box(outer,outer+.14,0,4.18,z,z+D/6,rng.choice(['plaster','plaster','plaster-light']))
    inner=x+direction*.04
    walls.box(inner-.07,inner+.07,0,.37,0,D,'wall-stone')
    walls.box(inner-.055,inner+.055,.38,.46,0,D,'beam')
    for z in [.25,3.38,6.56,9.70,12.86,16.0,17.75]:
        walls.box(inner-.064,inner+.064,0,4.22,z-.085,z+.085,'beam')
    walls.box(inner-.065,inner+.065,3.8,4.00,0,D,'beam')
    if x!=12:continue
    for z in (2.04,7.50,13.04):
        w,h=.83,1.28
        walls.box(11.88,12.01,1.12,2.65,z-w/2-.08,z+w/2+.08,'oak-dark')
        walls.box(11.85,11.89,1.24,1.24+h,z-w/2,z+w/2,'window')
        for s in (-1,0,1):
            zz=z+s*w*.30
            walls.box(11.83,11.85,1.24,2.52,zz-.016,zz+.016,'lead')
        for h0 in (1.62,2.06,2.44):
            walls.box(11.83,11.85,h0,h0+.024,z-w/2,z+w/2,'lead')
        walls.box(11.72,12.05,1.09,1.19,z-w/2-.14,z+w/2+.14,'sandstone')
walls.finish()

roof=Part('Ceiling joists and upper fixtures',True)
roof.box(-.1,12.1,4.18,4.29,-.1,D+.15,'wood-shadow')
for z in (.24,3.38,6.56,9.70,12.86,16.0,17.72):
    roof.box(0,12,3.78,4.13,z-.12,z+.12,'beam')
    for x,dx in ((.16,1),(11.84,-1)):
        roof.beam((x,3.23,z),(x+dx*.86,3.85,z),.14,.15,'beam-edge')
for x in (2.05,4.1,6,8.25,10.15):roof.box(x-.065,x+.065,4.025,4.19,0,D,'beam-edge')
for z in (3.5,8.2,12.7):
    roof.beam((6,4.1,z),(6,3.46,z),.025,.025,'iron')
    roof.box(5.89,6.11,3.18,3.45,z-.11,z+.11,'glass')
    for h in [3.16,3.43]:roof.box(5.86,6.14,h,h+.043,z-.14,z+.14,'iron')
roof.finish()

def tableset(x,z,index):
    p=Part(f'Guest table {index} and benches')
    for k in range(4):
        l=x-.425+k*.2125
        p.box(l+.003,l+.208,.738,.797,z-1.2,z+1.2,('oak','oak-edge','oak','oak-gold')[k])
    for zz in [z-.91,z+.91]:
        p.box(x-.33,x+.33,.06,.738,zz-.07,zz+.07,'beam')
        p.box(x-.42,x+.42,.04,.11,zz-.115,zz+.115,'endgrain')
    p.box(x-.065,x+.065,.29,.38,z-.98,z+.98,'endgrain')
    for side in (-1,1):
        bx=x+side*.78
        p.box(bx-.17,bx+.17,.39,.455,z-1.13,z+1.13,'oak-edge')
        for zz in [z-.81,z+.81]:
            p.box(bx-.092,bx+.092,.016,.39,zz-.075,zz+.075,'beam')
    for side in (-1,1):
        a=x+side*.22;b=z+side*.47
        p.drum(a,b,[(.80,.076),(.84,.064),(.957,.074)],'cup',10)
        p.drum(a-.14,b+.20,[(.799,.063),(.83,.116)],'ceramic',10)
    p.finish()
for index,(x,z) in enumerate([(3.5,5.5),(9,4.2),(3.5,10.8),(9,10.8)],1):tableset(x,z,index)

stair=Part('West stair to upper floor')
for i in range(14):
    z=4.4+i*.218
    h=(i+1)*.179
    stair.box(.02,1.20,h-.060,h+.012,z-.018,z+.225,'oak-edge')
for x in (.11,1.10):
    stair.beam((x,.085,4.45),(x,2.46,7.49),.12,.16,'beam')
stair.box(.02,1.20,2.47,2.54,7.45,7.96,'oak-edge')
for i in (0,3,6,9,13):
    z=4.4+i*.218
    stair.box(1.10,1.17,(i+1)*.179,(i+1)*.179+.81,z,z+.07,'beam')
stair.beam((1.14,.96,4.43),(1.14,3.31,7.34),.09,.09,'oak-edge')
for z in (7.49,7.91):stair.box(1.105,1.175,2.52,3.34,z-.035,z+.035,'beam')
stair.box(1.09,1.19,3.31,3.39,7.33,7.96,'oak-edge')
stair.finish()

bar=Part('Continuous oak bar and open undercounter')
bar.box(1.25,12,.884,1.0,15,16.08,'oak-edge')
for i in range(5):
    za=15+i*.216
    bar.box(1.251,11.999,1.0,1.006,za+.002,za+.213,('oak-edge','oak','oak-edge','oak-gold','oak-edge')[i])
bar.box(1.25,12,.825,.916,15,15.10,'beam')
bar.box(1.25,12,.865,.889,15.97,16.08,'beam')
bar.box(1.29,11.96,.04,.858,15.085,15.18,'wood-shadow')
for i in range(37):
    a=1.29+i*10.66/37
    bar.box(a+.005,a+10.66/37-.005,.085,.825,15.055,15.088,'oak' if i%3 else 'endgrain')
for xx in (1.36,3.05,4.16,5.83,7.20,8.48,10.16,11.86):
    bar.box(xx-.075,xx+.075,.05,.856,15.02,15.09,'beam')
bar.box(1.26,11.98,.058,.144,15.14,16.08,'oak-dark')
bar.box(1.27,11.97,.144,.149,15.185,16.055,'board-seam')
for i in range(25):
    a=1.27+10.70*i/25
    bar.box(a+.004,a+10.70/25-.004,.149,.151,15.212,16.045,
            ('shelf-a','shelf-b','shelf-a','shelf-c')[i%4])
# Front of the owner's storage begins at z16.08. All frame work stays outside the active opening.
for x in [1.34,11.91]:
    bar.box(x-.065,x+.065,.015,.87,15.12,16.035,'beam')
bar.box(11.32,12,.905,1.006,16.08,16.70,'oak')
bar.box(11.86,12,0,.907,16.07,16.68,'beam')
bar.finish()

mats=Part('Appraisal cloths 1.62m by 0.72m')
for x in (1.25+211/64,1.25+334/64):
    mats.box(x,x+1.62,1.006,1.009,15.18,15.90,'linen-hem')
    mats.box(x+.016,x+1.604,1.009,1.010,15.197,15.883,'linen')
mats.finish()

frame=Part('Four counter posts and high crossbeam')
xs=(1.37, 1.25+186/64,1.25+463/64,11.88)
for i,x in enumerate(xs):
    frame.box(x-.12,x+.12,0,.085,14.99,15.22,'sandstone')
    frame.box(x-.09,x+.09,.085,3.12,15.00,15.18,'beam-edge')
    for s in (-1,1):
        if (i==0 and s<0) or (i==3 and s>0):continue
        frame.beam((x,2.53,15.09),(x+s*.47,3.02,15.09),.13,.13,'beam')
frame.box(1.25,12,2.98,3.18,14.98,15.21,'beam-edge')
for a,b in [(xs[0],xs[1]),(xs[2],xs[3])]:
    frame.beam((a,2.69,15.14),(b,2.69,15.14),.046,.046,'oak-dark')
frame.finish()
cloth=Part('Madder wool swags')
for a,b,drop in zip(xs,xs[1:],(.40,.25,.43)):
    for j in range(30):
        def cloth_point(t,k):
            shape=max(0, math.sin(math.pi*t))**.83
            y=3.085-shape*(drop*.42+drop*.60*k)
            z=14.955-.034*math.sin(k*math.pi*3)*shape
            return (a+(b-a)*t,y,z)
        for k,c in enumerate(('madder-shadow','madder','madder-light','madder')):
            cloth.face([cloth_point(j/30,k/4),cloth_point((j+1)/30,k/4),cloth_point((j+1)/30,(k+1)/4),cloth_point(j/30,(k+1)/4)],c)
cloth.finish()
keg=Part('Tap barrel behind counter')
keg.box(5.70,6.30,0,.27,17.47,17.92,'beam')
keg.drum(6,17.64,[(.27,.238),(.37,.27),(.58,.295),(.80,.255),(.87,.232)],'oak',14)
for h,r in ((.36,.276),(.73,.277)):keg.drum(6,17.64,[(h,r),(h+.041,r)],'iron',14)
keg.finish()

def camera(name,eye,target,settings):
    e,t=world(eye),world(target)
    back=unit(sub(e,t)); right=unit(cross((0,1,0),back)); up=unit(cross(back,right))
    matrix=list(right)+[0]+list(up)+[0]+list(back)+[0]+list(e)+[1]
    k=len(gl['cameras']);gl['cameras'].append({'name':name,**settings})
    gl['scenes'][0]['nodes'].append(len(gl['nodes']));gl['nodes'].append({'name':name,'camera':k,'matrix':matrix})
camera('TradeCamera',(6.4,1.75,17.45),(6.4,1.75-math.tan(math.radians(14.5))*4,13.45),
       {'type':'perspective','perspective':{'aspectRatio':1.5,'yfov':math.radians(76),'znear':.035,'zfar':60}})
camera('HallCamera',(6,21,-5.5),(6,.80,9.0),
       {'type':'orthographic','orthographic':{'xmag':8.4,'ymag':8.4,'znear':.1,'zfar':65}})
def grid(name,corners,cols,rows):
    cs=list(map(world,corners))
    return {'name':name,'cols':cols,'rows':rows,'corners':cs,'origin':cs[0],
            'u':sub(cs[1],cs[0]),'v':sub(cs[3],cs[0])}
xm=1.25+211/64
grids={'table':grid('Central trade mat',[(xm+1.62,1.012,15.18),(xm,1.012,15.18),(xm,1.012,15.90),(xm+1.62,1.012,15.90)],9,4),
       'bay':grid('Owner storage, trial frontage',[(7.86,.74,16.079),(5.70,.74,16.079),(5.70,.20,16.079),(7.86,.20,16.079)],12,3)}
gl['scenes'][0]['extras']={'grids':grids, 'metresPerCell':.18, 'hallToWorld':'[-x, y, z]',
    'extentMetres':[12,17.94],'clearStorageDepthMetres':.81,
    'cutaway':'HallCamera omits nodes with extras.hideInOverview.'}
while len(blob)%4:blob.append(0)
gl['buffers'].append({'byteLength':len(blob)})
data=json.dumps(gl,separators=(',',':')).encode();data+=b' '*(-len(data)%4)
raw=struct.pack('<4sII',b'glTF',2,28+len(data)+len(blob))+struct.pack('<I4s',len(data),b'JSON')+data+struct.pack('<I4s',len(blob),b'BIN\0')+blob
(ROOT/'ferry-hall.glb').write_bytes(raw)
if __name__=='__main__':
    print(f'{len(gl["meshes"])} meshes, {len(gl["cameras"])} cameras, {len(raw):,} bytes')

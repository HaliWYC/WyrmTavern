"""把总图、海岸修形、街坊及路口变成可重放的地形种子。两端共用同一套铺设函数。"""
import gzip
import json
import math
from pathlib import Path
import subprocess
import sys

from PIL import Image,ImageDraw,ImageFilter
import numpy as np
import contourpy

HERE = Path(__file__).resolve().parent
TARGET = HERE.parents[3]/'Assets/GameData/Map/HumanRealms'
sys.path.insert(0,str(HERE.parent))
from 城图衔接 import integrated_land, MAPS


def city_seed(city, geography, meters):
    # 遮挡图只用于判断落点，不会作为贴图显示。海岸修形按实际着色顺序覆盖。
    cx,cy = city['x'],city['y']
    radius = max(6, math.ceil(max(abs(city[k]) for k in ('minX','maxX','minY','maxY'))/meters+1))
    n = 192 if radius<=8 else 288
    scale = n / (2*radius)
    pixels = Image.new('L',(n,n),ord('~'))
    draw = ImageDraw.Draw(pixels)

    def world(s):
        p=s['points']
        return [((x-cx+radius)*scale,(y-cy+radius)*scale) for x,y in zip(p[::2],p[1::2])]

    def local(s):
        p=s['points']
        return [((x/meters+radius)*scale,(y/meters+radius)*scale) for x,y in zip(p[::2],p[1::2])]

    for s in geography:
        if s['maxX']<cx-radius or s['maxY']<cy-radius or s['minX']>cx+radius or s['minY']>cy+radius:
            continue
        if s['closed']:
            color={'mainland':'.','island':'.','bank':'.','lake':'=' if s['id']!='lake-01' else '*',
                   'sea':'~','channel':'='}[s['kind']]
            draw.polygon(world(s),ord(color))
        else:
            draw.line(world(s),ord('|'),width=max(1,round(s['width']*scale)),joint='curve')

    streets=[]
    for s in city['shapes']:
        kind=s['kind']
        if s['id'].startswith(('land-','surface-园圃')) and s['closed']:
            draw.polygon(local(s),ord({'estuary':'=','water':'*','sea':'~','field':'f','forest':'w'}.get(kind,'g')))
    for s in city['shapes']:
        k=s['kind']
        if s['id'].startswith('sanctuary-approach-') or s['id'].startswith('land-'):
            continue
        if s['closed'] and k in ('district','outline','building','quay','landmark','water'):
            draw.polygon(local(s),ord('=' if k=='water' else '#'))
        if k in ('road','lane','bridge','wall','water','stair') and not s['closed']:
            draw.line(local(s),ord('#'),width=2,joint='curve')
        if k=='road' and s['id'].startswith('line-'):
            p=s['points']
            # 双端仅收录从城里向城外延伸的道路，保留路口既有切向。
            for pairs in (p[:4],p[-2:]+p[-4:-2]):
                x,y,u,v=[q/meters for q in pairs]
                if math.hypot(x,y)>.82 and (x-u)*x+(y-v)*y>0:
                    streets.append([round(t,4) for t in (x,y,x-u,y-v)])
    return [city['id'][4:],cx,cy,radius,n,pixels.tobytes().decode('ascii'),streets]


def simplify(line, tol):
    """保留林界、田界的主要折角。"""
    a,b=line[0],line[-1]
    d=b-a
    q=line-a
    t=np.clip(q.dot(d)/max(d.dot(d),1.e-8),0,1)
    dist=((q-t[:,None]*d)**2).sum(1)
    j=dist.argmax()
    if dist[j]<=tol*tol:
        return [a]
    return simplify(line[:j+1],tol)+simplify(line[j:],tol)


def simple_ring(points):
    """去除折回的交叉边。保留每个控制点，避免凹面在 Unity 三角化时缺角。"""
    ring=list(zip(points[::2],points[1::2]))
    def side(a,b,c):
        return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    n=len(ring)
    for _ in range(n):
        for i in range(n-2):
            a,b=ring[i:i+2]
            for j in range(i+2,n):
                c,d=ring[j],ring[(j+1)%n]
                if side(a,b,c)*side(a,b,d)<0 and side(c,d,a)*side(c,d,b)<0:
                    ring[i+1:j+1]=reversed(ring[i+1:j+1])
                    break
            else:continue
            break
        else:return [v for pt in ring for v in pt]
    raise ValueError('地形边线未能闭合')


def districts(seeds):
    """按地貌场追踪大片林区与耕地，低地沿河道留出水面。"""
    land=np.array([list(line) for line in seeds['cover']])
    # 林带随坡度和洼地起伏，沿山谷断开。覆盖图只决定物候，不沿栅格边缘画林线。
    y,x=np.indices(land.shape,dtype=float)
    u=x+.93*np.sin(.23*y)+3.1*np.sin(.087*x+.15*y)
    v=y+1.9*np.sin(.17*x+.09*y)+1.45*np.sin(.45*y-.15*x)
    density=(np.cos(.282*u+.13*v)+np.sin(.30*v-.073*u)
             +.83*np.sin(.253*u-.228*v)+.61*np.cos(.098*u+.173*v)
             +.56*np.cos(.64*u+.34*v)+.34*np.sin(.32*u-.63*v))
    out=[]
    for code,label,threshold in [('w','oak',.51),('t','pine',.54),('f','field',.71),('m','wet',.68),('d','sand',.60)]:
        cover=((land==code)&(density>.43)).astype('uint8')*255
        im=Image.fromarray(cover).filter(ImageFilter.GaussianBlur(1.55))
        contours=contourpy.contour_generator(z=np.pad(np.array(im),1),line_type='Separate')
        regions=[]
        for line in contours.lines(255*threshold):
            # 等值线顺向为外廓，逆向为内部空地。跳过微小孤岛与空洞。
            area=sum(x*v-u*y for (x,y),(u,v) in zip(line,line[1:]))/2
            if area<9:continue
            tol=.65
            ring=simplify(line,tol)
            while len(ring)>60:
                tol*=1.24
                ring=simplify(line,tol)
            if len(ring)<4:continue
            regions.append((area,[round((float(v)-.5)*2.5,1) for pt in ring for v in pt]))
        for area,ring in sorted(regions,reverse=True)[:34 if code=='w' else 19]:
            out.append([label,simple_ring(ring)])
    return out


def fringe(towns):
    """城郊洼地和山脚的实际可用地。沿起伏追踪整片地块，折回避开水面、城墙和城图原有地块。"""
    result={}
    for name,_,_,radius,n,chars,_ in towns:
        if name=='crown-c2':continue
        realm=name.split('-')[0]
        land=np.frombuffer(chars.encode(),dtype='uint8').reshape(n,n)==ord('.')
        # 在水岸与街坊周围预留转折余量，密集城镇不做补点。
        clear=np.array(Image.fromarray(land.astype('uint8')*255).filter(ImageFilter.MinFilter(5)))
        step=radius*2/n
        coord=(np.arange(n)+.5)*step-radius
        y,x=np.meshgrid(coord,coord,indexing='ij')
        angle=sum((i+5)*ord(c) for i,c in enumerate(name))*.17
        u=x*math.cos(angle)+y*math.sin(angle)
        v=y*math.cos(angle)-x*math.sin(angle)
        h=(np.sin(v*2.52+np.sin(1.8*u)+.48*np.cos(v*2.8-u*.5))+
           .58*np.cos(u*2.2+v)+.36*np.sin(4*v-2.8*u)+.32*np.sin(4.3*u+3.4*v)+.19*np.sin(6.22*u-7*v))
        h*=np.clip((.87-np.hypot(x,y)/radius)*5,0,1)
        # 正坡和负坡之间留出共享的谷地。不采用正方形的城幅作为地块边缘。
        crop={'central':'field','green':'field','lakes':'field','tide':'field',
              'crags':'rock','crown':'rock','isles':'high','mesa':'sand','gorge':'rock'}[realm]
        second={'mesa':'rock','gorge':'high','lakes':'wet'}.get(realm,'forest')
        areas=[]
        for sense,kind in ((1,crop),(-1,second)):
            z=np.minimum(np.minimum(sense*h,(.84-np.hypot(u,v)/radius)*6),clear/128-.6)
            cg=contourpy.contour_generator(x=coord,y=coord,z=z,line_type='Separate')
            for line in cg.lines(.27 if kind=='forest' else .42):
                area=np.sum(line[:-1,0]*line[1:,1]-line[:-1,1]*line[1:,0])*.5
                if area<.82 or area>radius*radius*.49:continue
                tol=.079
                ring=simplify(line,tol)
                while len(ring)>45:
                    tol*=1.16
                    ring=simplify(line,tol)
                if len(ring)<5:continue
                dist=np.linalg.norm(line,axis=1).min()
                areas.append((area/(1+dist*.85),kind,[round(float(v),2) for pt in ring for v in pt]))
        result[name]=[[kind,simple_ring(p)] for score,kind,p in sorted(areas,reverse=True)[:6 if realm in ('central','green') else 4]]
    return result


def surfaces(data):
    # 地形材质按单城原稿读取。保留米制边界，按原序叠绘，盐田和港池保持原状。
    records=json.loads((MAPS/'人类九国地理底稿.json').read_text())
    keys={c['id']:c['detailSketch'] for r in records['kingdoms'] for c in r['cities']}
    result={}
    for city in data['cities']:
        plan=json.loads((MAPS/keys[city['id']]).read_text())
        if 'land' not in plan:continue
        paint=integrated_land(plan)
        items=[]
        for s in city['shapes']:
            if not s['id'].startswith('land-'):continue
            spec=paint[int(s['id'].split('-')[1])]
            items.append([spec.get('material',spec['type']),simple_ring(s['points'])])
        result[city['id'][4:]]=items
    return result


def compile_art():
    src=(HERE/'像素林地.js').read_text()+'\n'+(HERE/'铺设地形.js').read_text()
    for name in ['雪山','山系','林冠','田野','松冠','阔叶']:
        marker='/* '+name+' */'
        assert src.count(marker)==1,marker
        src=src.replace(marker,(HERE/(name+'.js')).read_text())
    return src


def prepare(data):
    seeds=json.loads((HERE/'地貌分布.json').read_text())
    meters=data['metersPerUnit']/data['cityScale']
    seeds['inputMeters']=meters
    seeds['surfaces']=surfaces(data)
    seeds['zones']=districts(seeds)
    seeds['towns']=[city_seed(c,data['geography'],meters) for c in data['cities']]
    seeds['fringe']=fringe(seeds['towns'])
    seeds['iceLake']=next(s['points'] for s in data['geography'] if s['id']=='lake-01')
    lohi=next(c for c in data['cities'] if c['id']=='nvp-crown-c2')
    steps=next(s for s in lohi['shapes'] if s['id']=='sanctuary-approach-1')
    seeds['stair']=[round(x/meters,6) for x in steps['points']]
    shrine=next(s for s in data['labels'] if s['id']=='nvp-crown-sanctuary')
    assert math.dist([lohi['x']+seeds['stair'][-2],lohi['y']+seeds['stair'][-1]],[shrine['x'],shrine['y']])<.00001
    return seeds


def export(data):
    seeds=json.dumps(prepare(data),separators=(',',':'))
    (HERE/'地形种子.json').write_text(seeds+'\n')
    print('地形种子压缩后',len(gzip.compress(seeds.encode())))
    program=compile_art()+'''
const input=JSON.parse(require("fs").readFileSync(0,"utf8"))
const bake=require(process.argv[1])
process.stdout.write(JSON.stringify(bake(buildTerrain(input),woodcut)))
'''
    result=subprocess.run(['node','-e',program,str(HERE/'林地装版.cjs')],input=seeds,stdout=subprocess.PIPE,text=True,check=True).stdout
    bands=json.loads(result)['bands']
    cells=set()
    forests={0:[],1:[]}

    for b in bands:
        assert not (b.get('underWater') and b['above'])
        assert 0<=b['opacity']<=1 and 0<=b['start']<=b['end']
        assert len(b['icons'])%4==0 and sorted(b['icons'][2::4])==b['icons'][2::4]
        cells.update(b['icons'][::4])
        if 'groves' in b:
            assert b['page']==int(not b.get('underWater')) and not b['above']
            assert len(b['groves'])%8==0 and not b['icons'] and not b['paths']
            for j in range(0,len(b['groves']),8):
                x,y,w,h,u,v,tw,th=b['groves'][j:j+8]
                assert w>0 and h>0 and tw>0 and th>0 and u>0 and v>0
                forests[int(b['stop']==0)].append((x,y,w,h))

        for path in b['paths']:
            assert len(path['points'])%2==0 and len(path['points'])>=(6 if path['closed'] else 4)
            assert all(map(math.isfinite,path['points']))
            assert 0<=path['alpha']<=1 and 0<=path['rgb']<=0xffffff
            assert len(path['points']) <= (120000 if path['closed'] else 60000)
    assert forests[0] and forests[0]==forests[1]
    print(len(forests[1]),"片林地，概览与近景同址")
    # 近景只允许路标、石堆和石灯，不能重新铺设山峰、整丛林地或农田小图标。
    assert cells <= {28,29,30},cells
    assert cells.issuperset({28,29,30}),cells
    assert any(b.get('underWater') and b['paths'] for b in bands)
    (TARGET/'TerrainDetail.json').write_text(result+'\n')
    print(len(bands),'层',sum(len(b['icons'])//4 for b in bands),'个图案',sum(len(b['paths']) for b in bands),'笔地形')


if __name__=='__main__':
    export(json.loads((TARGET/'Atlas.json').read_text()))

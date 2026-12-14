"""随身地图的街坊简图。勘测底稿、室内和剧情地址不在这里修改。"""
import math
import random
import re
from zlib import crc32

import numpy as np
from PIL import Image, ImageDraw

from .落位 import COLOUR, RANGE, RECT
from .街路避让 import reroute

IMPERIAL = 'nvp-central-c1'
LAKE = 'nvp-crown-c2'
# 屋面、庭院树、仓前货垛的宽高。单位是本城常见民居的尺度。
SIZES = [(10,7),(8,6),(12,7),(8,8),(6,6),(5,5),(15,8)]
PITCHES = (0,40,46,36,12,16,17,22,16)


def vertices(s):
    return list(zip(s['points'][::2],s['points'][1::2]))


def zone(key):
    if re.search('park|garden|meadow|园圃',key):
        return 0
    if re.search('palace|royal|market|church|school|temple|noble|court|arena|office|forum-square|plaza|stage|baths|games|theatre|enclosure|阶下广场|码头岸场',key):
        return 2
    if re.search('port|dock|quay|harbour|boat|grain|canal|仓|港|船|埠|下港',key):
        return 3
    return 1


def palette(city,s):
    k,key=s['kind'],s['id']
    if s.get('roof') or key.startswith('land-'):
        return 0
    if not s['closed']:
        return {'bridge':8,'road':6,'lane':7}.get(k,0)
    if k=='field' or k=='forest':
        return 1
    if (k=='landmark' and key=='palace') or k=='stair':
        return 4
    if k not in ('outline','district','quay'):
        return 0
    if k=='quay':
        return 5
    use=zone(key)
    if use==2 or s.get('use') in ('church','royal','civic','market'):
        return 4
    if city['kingdomId']=='nvp-crown':
        return 2
    if use==3 or s.get('use')=='port':
        return 5
    if city['kingdomId'] in ('nvp-mesa','nvp-gorge','nvp-crags'):
        return 3
    return 1


def order(s):
    # 同一主次路组先落一遍路缘。桥面跨在河道上，城门在城墙上。
    k,key=s['kind'],s['id']
    if key.startswith('land-'):return 0
    if s.get('roof'):
        return 24 if k=='landmark' else 22
    if k=='outline':return 2
    if k=='district':
        if key in ('grid-capital','harbour-city','forum-city','terrace-city','canal-city'):return 3
        return 5 if s['level']==2 else 4
    if k=='landmark' and key=='palace':return 4.5
    if k in ('forest','field'):return 6
    return {'terrain':1,'water':8,'quay':9,'lane':10,'road':11,'stair':12,
            'bridge':13,'wall':21,'landmark':25}.get(k,7)


def ordinary(s):
    return (s['id'].startswith(('roof-','domestic-annexes-')) or
            bool(re.search(r'(?:-rows|-market-roofs|-stalls|boat-yard-roofs)(?:-\d+)?$',s['id'])))


class Lots:
    # 只用于测量地块是否适合排屋。房屋四角以外也检查覆盖区，防止跨过狭窄的巷道。
    def __init__(self,city,unit):
        self.city=city
        self.unit=unit
        self.scale=min(2.5/unit,4900/(city['maxX']-city['minX']),4100/(city['maxY']-city['minY']))
        self.x=city['minX']-4/self.scale
        self.y=city['minY']-4/self.scale
        self.dim=(math.ceil((city['maxX']-self.x)*self.scale)+5,math.ceil((city['maxY']-self.y)*self.scale)+5)
        self.mask=Image.new('L',self.dim)
        self.pen=ImageDraw.Draw(self.mask)
        self.imperial=city['id']==IMPERIAL
        self.blue=city['id']==LAKE

    def px(self,p):
        return [(round((x-self.x)*self.scale),round((y-self.y)*self.scale)) for x,y in p]

    def reserve(self,s,margin=0):
        pts=self.px(vertices(s))
        if s['closed']:
            if s['kind']!='wall':self.pen.polygon(pts,0)
            pts=pts+[pts[0]]
        w=max(1,math.ceil((s.get('width',0)+2*margin)*self.scale)+1)
        self.pen.line(pts,0,width=w,joint='curve')

    def hide_conflicts(self):
        if self.blue:return
        shapes=self.city['shapes']
        self.pen.rectangle((0,0,*self.dim),1)
        for s in shapes:
            if s['kind'] in ('lane','road','wall','bridge') or (s.get('roof') and not ordinary(s)):
                self.reserve(s)
        for s in shapes:
            if not s.get('roof') or not ordinary(s):continue
            pts=self.px(vertices(s))
            x,y=map(min,zip(*pts))
            a,b=map(max,zip(*pts))
            sample=Image.new('L',(a-x+1,b-y+1))
            ImageDraw.Draw(sample).polygon([(u-x,v-y) for u,v in pts],1)
            inside=np.asarray(sample)>0
            occupied=np.asarray(self.mask.crop((x,y,a+1,b+1)))==0
            if np.count_nonzero(occupied & inside)>.12*np.count_nonzero(inside):
                s['concealed']=True

    def prepare(self):
        self.pen.rectangle((0,0,*self.dim),0)
        shapes=self.city['shapes']
        for s in shapes:
            key=s['id']
            if s['kind']!='district' or not s['closed']:continue
            if self.imperial:
                z=zone(key)
                if 'market' in key:
                    z=4
                if s['level']==2 or key in ('grid-capital','harbour-city','forum-city','terrace-city','canal-city'):
                    z=0
            elif self.blue:
                z=zone(key)
            else:
                z={'garden':0,'royal':2,'civic':2,'church':2,'port':3,'market':4}.get(s.get('use'),1)
            if re.search('plaza|forum-square|arena|stage|阶下广场|码头岸场',key):z=0
            self.pen.polygon(self.px(vertices(s)),z)
        for s in shapes:
            if s.get('concealed'):continue
            if s.get('roof') or s['kind'] in ('road','lane','stair','bridge','wall','water','sea','estuary','quay','field','forest','landmark'):
                self.reserve(s,self.unit*(1.5 if s['kind']=='landmark' else .9))
        return np.array(self.mask)

    def fill(self):
        city=self.city
        room=self.prepare()
        rng=random.Random(crc32(city['id'].encode()))
        base=8*RANGE.index(city['kingdomId'][4:])
        # 王庭与教堂只在外围补少量低矮附屋和院树。正殿前、码头岸场和广场保留空地。
        # 采样最小间隔来自当地民居的尺度，转角和狭地宁可留空。
        angle={0:0,8:-13,16:-21,24:-12,32:-8,40:16,48:3,56:-17,64:-22}[base]
        if self.blue:angle=37
        u=self.unit
        count=0
        rows=[]
        for j in range(math.ceil(self.dim[1]/(self.scale*u*8))):
            for i in range(math.ceil(self.dim[0]/(self.scale*u*9))):
                x=round((self.x/u+9*i+rng.randrange(4))*2)/2
                y=round((self.y/u+8*j+rng.randrange(3))*2)/2
                ix,iy=self.px([(x*u,y*u)])[0]
                if 0<=ix<room.shape[1] and 0<=iy<room.shape[0] and room[iy,ix]:
                    rows.append((x,y,ix,iy))
        rng.shuffle(rows)
        for x,y,ix,iy in rows:
            z=room[iy,ix]
            if not z:continue
            roll=rng.random()
            if z==2 and roll>.165:continue
            if self.imperial and roll>.4:continue
            if self.blue and roll>.62:continue
            if roll>.76:continue
            tree=roll<(.045 if z==2 else .075)
            if tree:
                size=rng.choice([3,4,4])
                cell=rng.choice({8:[115,116],16:[118],24:[117,118],48:[117]}.get(base,[105,105,114]))
            elif z==2:
                cell,size=base+3,1
            elif z==3 and roll>.57:
                cell,size=rng.choice([119,120]),5
            elif z==4:
                cell,size=rng.choice([base+7,base+7,base+2,base+1]),rng.choice([0,1])
            else:
                cell=base+(rng.choice([1,2,3,4,7]) if z==3 else rng.choice([1,1,2,2,3]))
                size=rng.choice([0,1,1,2])
                if self.imperial and z==1 and rng.random()<.38:cell,size=80,6
            w,h=SIZES[size]
            if self.imperial:
                angle=-20 if x< -350 else 16 if x>390 else 0
            a=0 if tree else angle+(90 if rng.random()<.18 else 0)
            co,si=math.cos(math.radians(a)),math.sin(math.radians(a))
            pts=[(u*(x+dx*co-dy*si),u*(y+dx*si+dy*co))
                 for dx,dy in [(-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2)]]
            corners=self.px(pts)
            left,top=map(min,zip(*corners))
            right,bottom=map(max,zip(*corners))
            if left<1 or top<1 or right>=room.shape[1]-1 or bottom>=room.shape[0]-1:continue
            if not room[top-1:bottom+2,left-1:right+2].all():continue
            room[top-1:bottom+2,left-1:right+2]=0
            city['shapes'].append(dict(id=f'block-{count}',kind='building',level=3,closed=True,
                points=[round(v,2) for p in pts for v in p],roof=cell,roofUV=RECT,rgb=COLOUR[cell]))
            count+=1


def compose(city,plan):
    imperial,blue=city['id']==IMPERIAL,city['id']==LAKE
    unit=11 if imperial else 1.7 if blue else plan['kmWidth']
    wards={'ward-'+w['name']:w['type'] for w in plan.get('wards',[]) if 'type'in w}
    for s in city['shapes']:
        if s['id'] in wards:s['use']=wards[s['id']]
        tile=palette(city,s)
        if tile:
            s.update(paving=tile,pitch=round(PITCHES[tile]*unit,3))
    lots=Lots(city,unit)
    lots.hide_conflicts()
    reroute(city)
    lots.fill()
    for s in city['shapes']:s.pop('use',None)
    city['shapes'].sort(key=lambda s:(order(s),s.get('paving',0)))


def street_page(city,anchor,scale,unit,rotation=0):
    """局部图原点在城心东南的米数。网页的矩阵一次性还原整组偏移和朝向。"""
    blocks,roads=[],[]
    for s in city['shapes']:
        if s['id'].startswith('block-'):
            p=vertices(s)
            a,b=p[:2]
            wh=(round(math.dist(a,b)/unit),round(math.dist(b,p[2])/unit))
            x,y=[round((i+j)/unit) for i,j in zip(a,p[2])]
            degrees=round(math.degrees(math.atan2(b[1]-a[1],b[0]-a[0])))
            blocks.append((x,y,s['roof'],SIZES.index(wh),degrees))
        if s.get('paving') in (6,7,8):
            # 洛希的底稿保留原有分组路径，避免重复存一份未改过的坐标。
            if rotation:continue
            pts=[round((n-anchor[i%2])/scale,2) for i,n in enumerate(s['points'])]
            roads.append([s['paving'],round(s['width']/scale,3),*pts])
    packed=[]
    u=v=0
    for x,y,cell,size,angle in sorted(blocks):
        packed.extend((x-u,y-v,cell,size,angle))
        u,v=x,y
    return dict(x=-anchor[0]/scale,y=-anchor[1]/scale,angle=-rotation,unit=unit/scale,
                blocks=packed,roads=roads)

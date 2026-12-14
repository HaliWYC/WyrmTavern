"""从九国总图和 31 份城图重建 Unity 图集。需要 Python 3、Pillow、NumPy 和 fontTools。"""
import json
import math
from pathlib import Path

from fontTools.pens.basePen import BasePen
from fontTools.svgLib.path import parse_path
from PIL import Image, ImageDraw

from 城图衔接 import CITY_SCALE, integrated_land, surveyed_world
from 城郊河网 import connect
from 地形绘制.导出地形 import export as export_terrain
from 城内建筑.落位 import bind as bind_buildings
from 城内建筑.街坊 import compose

from 政治图层 import draw_politics
from 绘制注记 import load_city_names

HERE = Path(__file__).resolve().parent
MAPS = HERE.parent
ASSETS = MAPS.parent.parent / "Assets"
OUTPUT = ASSETS / "GameData/Map/HumanRealms/Atlas.json"
ART = ASSETS / "Art/UI/Map/HumanRealmsTerrain.png"


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


class SamplePath(BasePen):
    """Preserve compound subpaths and sample curves before Unity renders them."""
    def __init__(self):
        super().__init__(None)
        self.parts = []
        self.points = []

    def _moveTo(self, pt):
        self.points = [pt]

    def _lineTo(self, pt):
        self.points.append(pt)

    def curve(self, controls, end):
        vertices = [self.points[-1], *controls, end]
        # A distance-independent bound prevents wildly undersampling gently
        # curved world paths that are later multiplied by 2700 metres per unit.
        segments = 8 if len(controls) == 1 else 12
        for i in range(1, segments + 1):
            t = i / segments
            points = vertices
            while len(points) > 1:
                points = [(x0+(x1-x0)*t,y0+(y1-y0)*t)
                          for (x0,y0),(x1,y1) in zip(points,points[1:])]
            self.points.append(points[0])

    def _qCurveToOne(self, control, end):
        self.curve([control], end)

    def _curveToOne(self, a, b, end):
        self.curve([a, b], end)

    def _closePath(self):
        self.parts.append((self.points, True))
        self.points = []

    def _endPath(self):
        self.parts.append((self.points, False))
        self.points = []


def svg_parts(path):
    pen = SamplePath()
    parse_path(path, pen)
    return pen.parts


def compact(value, digits=2):
    value=round(value,digits)
    return int(value) if value.is_integer() else value


def mean(points):
    return tuple(sum(pair[i] for pair in points)/len(points) for i in (0,1))


def rotated(points, cx, cy, degrees, w=1, h=1):
    angle=math.radians(degrees)
    c,s=math.cos(angle),math.sin(angle)
    return [(cx+c*w*x-s*h*y, cy+s*w*x+c*h*y) for x,y in points]


BOX = [(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]


class CityPlate:
    def __init__(self, source, name, kingdom):
        self.source=source
        self.world=source['point']
        self.shapes=[]
        self.id=source['id']
        self.name=name
        self.kingdom=kingdom
        self.project=lambda p:p

    def add(self, key, kind, level, points, closed, name='', width=0, label=None):
        if not points:return
        # Some SVG writers append the first vertex immediately before Z.
        clean=[]
        for vertex in points:
            pt=tuple(compact(float(n)) for n in self.project(vertex))
            if not clean or clean[-1]!=pt:clean.append(pt)
        if closed and len(clean)>1 and clean[-1]==clean[0]:clean.pop()
        if len(clean)<(3 if closed else 2):return
        shape=dict(id=key,kind=kind,level=level,closed=closed,
                   points=[n for pt in clean for n in pt])
        if width:shape['width']=compact(float(width))
        if name:
            lx,ly=self.project(label) if label else mean(clean)
            shape.update(name=name,labelX=compact(float(lx)),labelY=compact(float(ly)))
        self.shapes.append(shape)

    def path(self,key,kind,level,svg,name='',width=0,label=None):
        for i,(points,closed) in enumerate(svg_parts(svg)):
            self.add(key if not i else f'{key}-{i}',kind,level,points,closed,
                     name if not i else '',width,label)

    def finish(self):
        xs=[x for s in self.shapes for x in s['points'][::2]]
        ys=[y for s in self.shapes for y in s['points'][1::2]]
        return dict(id=self.id,name=self.name,kingdomId=self.kingdom,
                    x=self.world[0],y=self.world[1],minX=min(xs),minY=min(ys),
                    maxX=max(xs),maxY=max(ys),shapes=self.shapes)


def regular_city(plate, d):
    meters=d['kmWidth']   # local width is 1000; kmWidth also equals metres per local unit
    ox,oy=d['anchor']
    plate.project=lambda p:((p[0]-ox)*meters,(p[1]-oy)*meters)
    for i,obj in enumerate(integrated_land(d)):
        # A whole-sheet ground swatch would paint a rectangle across the world.
        # All geographic features inside the sheet keep their original contours.
        if i==0:continue
        mat=obj.get('material',obj['type'])
        # 水面与城外共用填色，接河处不描横线。
        kind={'water':'estuary','sea':'sea','ice':'water','field':'field',
              'forest':'forest','wet':'field'}.get(mat,'terrain')
        plate.path('land-'+str(i),kind,1,obj['d'])
    for i,ward in enumerate(d['wards']):
        key='ward-'+ward['name']
        plate.path(key+'-footprint','outline',0,ward['d'])
        plate.path(key,'forest' if ward['type']=='garden' else 'district',1,
                   ward['d'],ward['name'],label=ward.get('label'))
    types={'road':('road',1,6),'wall':('wall',1,4.8),'bridge':('bridge',2,6),
           'ridge':('terrain',1,2.2),'water':('water',1,7),'lane':('lane',2,3),
           'tunnel':('lane',2,4),'stair':('stair',2,5.5),'aqueduct':('water',2,3.8)}
    for i,line in enumerate(d['lines']):
        kind,level,width=types[line['type']]
        plate.path(line.get('id',f'line-{i}'),kind,level,line['d'],line.get('name',''),
                   line.get('width',width)*meters)
    for i,site in enumerate(d['sites']):
        x,y=site['x'],site['y']
        is_seat=site.get('seat') or site.get('featured') or site['kind'] in ('palace','gate')
        kind='landmark' if is_seat else 'building'
        outline=rotated(BOX,x,y,site.get('angle',0),site['w'],site['h'])
        plate.add(site.get('id','site-'+site['name']),kind,2 if is_seat else 3,
                  outline,True,site['name'],label=(x,y))
    used_plots={s.get('plotId') for s in d['sites']}
    for lot in d.get('plots',[]):
        if lot['id'] not in used_plots:
            plate.path('plot-'+lot['id'],'field',2,lot['d'],lot.get('name',''),label=lot.get('label'))
    # The authored royal-seat map fills housing wards with a rotated 33×26
    # pattern. Reuse its four roof positions and leave alleys and landmarks open.
    # These anonymous use-of-land symbols have no authored address or title.
    style=d.get('styleKey') or d['realm']
    angle={'波赫洛亚':-13,'阿拉塔':-21,'玛舒拉':-12,'斯刻里亚':-8,'克瑞提亚':16,
           '霍沙兰':3,'阿瓦利恩':-17,'阿卡缇亚':-22,'bridge':12,'grain':-8,'dike':-27}[style]
    roof_mask=Image.new('1',(1001,661))
    pen=ImageDraw.Draw(roof_mask)
    for ward in d['wards']:
        if ward['type'] in ('home','craft','port','market'):
            for pts,_ in svg_parts(ward['d']):
                pen.polygon(pts,fill=1)
    for line in d['lines']:
        if line['type']!='ridge':
            for pts,_ in svg_parts(line['d']):
                pen.line(pts,fill=0,width=max(3,round(line.get('width',5)+3)))
    for site in d['sites']:
        pen.polygon(rotated(BOX,site['x'],site['y'],site.get('angle',0),site['w']+4,site['h']+4),fill=0)
    for sx in range(-330,1300,33):
        for sy in range(-330,1020,26):
            for n,(dx,dy) in enumerate([(6,6),(20,7),(11,20),(26,20)]):
                if n==3 and style in ('阿卡缇亚','阿瓦利恩'):continue
                cx,cy=rotated([(sx+dx,sy+dy)],0,0,angle)[0]
                corners=rotated(BOX,cx,cy,angle,9.2,5.4)
                if all(0<=x<1001 and 0<=y<661 and roof_mask.getpixel((int(x),int(y)))
                       for x,y in [*corners,(cx,cy)]):
                    plate.add(f'roof-{sx}-{sy}-{n}','building',3,corners,True)


def imperial_city(plate,d,meters_per_world):
    cs=d['coordinateSystem']
    dx,dy=[(a-b)*meters_per_world for a,b in zip(cs['worldOrigin'],plate.world)]
    scale=cs['metersPerUnit']
    plate.project=lambda p:(dx+scale*p[0],dy+scale*p[1])
    styles={'city':('outline',0),'borough':('district',1),'terrace':('terrain',1),
            'district':('district',1),'palaceGround':('landmark',2),'garden':('forest',2),
            'river':('water',1),'pond':('water',2),'lake':('water',1),'cityWall':('wall',1),
            'wall':('wall',1),'road':('road',1),'street':('lane',2),'footpath':('lane',2),
            'bridge':('bridge',2),'quay':('quay',2),'court':('district',2),
            'building':('building',3),'gate':('landmark',2),'landing':('quay',2),'well':('landmark',3)}
    # 帝都五片城区分批补绘，同一层沿用原始顺序。后补的坊底与宫院不能压住旧屋面。
    order=('terrace','city','borough','district','river','lake','palaceGround','court',
           'garden','quay','landing','pond','road','street','footpath','bridge','building','cityWall','wall','well','gate')
    for feature in sorted(d['features'],key=lambda f:order.index(f['kind']) if f['kind'] in order else len(order)):
        style=styles.get(feature['kind'])
        if not style:continue  # narrative sight lines and off-sheet directions belong to design views
        kind,level=style
        width=feature.get('widthM',{'water':16,'wall':14,'road':15,'lane':6,'bridge':9}.get(kind,0))
        if 'path' in feature:
            plate.path(feature['id'],kind,level,feature['path'],feature.get('name',''),width,
                       feature.get('labelPoint'))
        elif 'point' in feature:
            x,y=feature['point']
            size=1.2 if feature['kind']=='well' else 3.0
            plate.add(feature['id'],kind,level,rotated(BOX,x,y,0,size,size),
                      True,feature.get('name',''),label=(x,y))


def blue_lake(plate,d,meters_per_world,church):
    cs=d['coordinateSystem']
    dx,dy=[(a-b)*meters_per_world for a,b in zip(cs['worldPoint'],plate.world)]
    a,b,c,e,tx,ty=cs['localToEastSouthMatrix']
    plate.project=lambda p:(dx+a*p[0]+c*p[1]+tx,dy+b*p[0]+e*p[1]+ty)
    districts={r['surfaceId']:r for r in d['districts']}
    for surface in d['surfaces']:
        key=surface['id']
        kind={'urban':'outline','built':'district','garden':'field','square':'district','stairs':'stair'}[surface['kind']]
        obj=districts.get(key,{})
        plate.add('surface-'+key,kind,0 if kind=='outline' else 1,surface['ring'],True,
                  obj.get('name',''),label=obj.get('labelPoint'))
    for street in d['streets']:
        main=street['kind']=='main'
        plate.add('street-'+street['id'],'road' if main else 'lane',1 if main else 2,
                  street['line'],False,street['id'] if main else '',street['widthM'])
    for i,pier in enumerate(d['waterfront']):
        plate.add(f'pier-{i}','quay',2,pier['ring'],True)
    for i,tread in enumerate(d['firstFlight']['treads']):
        plate.add(f'tread-{i}','stair',3,tread,False,width=.32)
    homes=d['draftFrontages']
    templates={int(k):svg_parts(path)[0][0] for k,path in homes['templateOutline'].items()}
    for i,props in enumerate(homes['footprints']):
        x,y,angle,w,h,form=props[:6]
        plate.add(f'frontage-{i}','building',3,rotated(templates[form],x,y,angle,w,h),True)
    for i,ring in enumerate(homes['backyards']):
        plate.add(f'yard-{i}','field',3,ring,True)
    for i,point in enumerate(d['connections']):
        x,y=point['point']
        plate.add(f'connection-{i}','landmark',2,rotated(BOX,x,y,0,6,6),True,point['name'],label=(x,y))
    # The approach is authored in atlas coordinates beyond the municipal plate.
    plate.project=lambda p:((p[0]-plate.world[0])*meters_per_world,
                            (p[1]-plate.world[1])*meters_per_world)
    sanctuary=church['sanctuary']
    for i,shape in enumerate(sanctuary['approach']['geometry']['shapes']):
        plate.path(f'sanctuary-approach-{i}','stair',2,shape['path'],
                   sanctuary['approach']['name'] if i==1 else '',6 if i==1 else 2)


def world_geography(world):
    """Authoritative, unrounded world coordinates for shores and watercourses."""
    geo = world["geography"]
    geography = []
    for kind, items in (("mainland", [geo["mainland"]]), ("island", geo["islands"]),
                        ("lake", geo["inlandWaters"]), ("course", geo["watercourses"])):
        for item in items:
            for index, (points, closed) in enumerate(svg_parts(item["path"])):
                if closed and points[-1] == points[0]:
                    points = points[:-1]
                xs, ys = zip(*points)
                geography.append(dict(
                    id=item["id"] if index == 0 else f'{item["id"]}-{index}',
                    kind=item["kind"] if kind == "course" else kind,
                    name=item.get("name", ""), closed=closed,
                    width=item.get("channelMaskWidth", 0),
                    minX=min(xs), minY=min(ys), maxX=max(xs), maxY=max(ys),
                    points=[value for point in points for value in point]
                ))
    return geography


def add_shores(geography, key, layers):
    for idx, (kind, points) in enumerate(layers):
        xs, ys = zip(*points)
        geography.append(dict(id=f'{key}-shore-{idx}', kind=kind, closed=True, width=0,
                              minX=min(xs), minY=min(ys), maxX=max(xs), maxY=max(ys),
                              points=[round(n, 6) for p in points for n in p]))


def export():
    world, patches = surveyed_world()
    geography = world_geography(world)
    names=load_city_names(world)
    coord=world['coordinateSystem']
    scale=1000*coord['kmPerUnit']
    labels, cities=[],[]

    def label(key,name,kind,point,name_en=''):
        entry=dict(id=key,name=name,kind=kind,x=point[0],y=point[1])
        if name_en:
            entry['nameEn']=name_en
        labels.append(entry)

    for realm in world['kingdoms']:
        label(realm['id'],realm['name'],'kingdom',realm['labelPoint'],realm['nameEn'])
        for region in realm['regions']:
            label(region['id'],region['shortName'],'region',region['labelPoint'])
        if realm['church']:
            sanctuary=realm['church']['sanctuary']
            label(realm['id']+'-sanctuary',sanctuary['name'],'sanctuary',sanctuary['point'])
        for city in realm['cities']:
            capital=city['isCapital']
            name=names.get(city['id'],city['oldLabel'])
            name_en=city['nameEn'] if city['id'] in names else ''
            label(city['id'],name,'capital' if capital else 'city',city['point'],name_en)
            plate=CityPlate(city,name,realm['id'])
            plan=load(MAPS/city['detailSketch'])
            if 'features' in plan:imperial_city(plate,plan,scale)
            elif 'draftFrontages' in plan:blue_lake(plate,plan,scale,realm['church'])
            else:
                regular_city(plate,plan)
                layers = patches.get(city['id']) or connect(city, plan, geography, scale, CITY_SCALE, svg_parts)
                add_shores(geography, city['id'], layers)
            entry=plate.finish()
            if 'draftFrontages' in plan:
                # 保留原测绘边界、朝圣路线和题名。旧山肩辅助线和横档由地形层的岩壁、石级接替。
                entry['shapes']=[s for s in entry['shapes'] if not s['id'].startswith('sanctuary-approach-')
                                 or s['id']=='sanctuary-approach-1']
            if name_en:
                entry['nameEn']=name_en
            entry['description']=city.get('role','')
            bind_buildings(entry,plan)
            compose(entry,plan)
            cities.append(entry)
    for key,kind in [('watercourses','river'),('mountainRanges','ridge'),('inlandWaters','lake')]:
        for item in world['geography'][key]:
            if not item.get('name'):continue
            point=item.get('labelPoint') or mean(svg_parts(item['path'])[0][0])
            label(item['id'],item['name'],kind,point)
    borders = draw_politics(world, svg_parts, ART.parent)
    data=dict(width=coord['width'],height=coord['height'],metersPerUnit=scale,cityScale=CITY_SCALE,
              cities=cities,labels=labels,borders=borders,geography=geography)
    export_terrain(data)
    OUTPUT.write_text(json.dumps(data,ensure_ascii=False,separators=(',',':'))+'\n',encoding='utf-8')
    Image.open(HERE/'无字地理画芯.webp').save(ART,compress_level=7)
    print(f'{len(cities)} 座城市，{sum(len(c["shapes"]) for c in cities)} 笔城图，{len(labels)} 处注记。')


if __name__=='__main__':
    export()

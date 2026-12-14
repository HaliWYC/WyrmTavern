"""将图格绑定到原有测绘多边形，Unity 和网页共用格号。"""
import json
import re
from pathlib import Path
from zlib import crc32

RANGE = ['central', 'crown', 'crags', 'gorge', 'tide', 'isles', 'mesa', 'lakes', 'green']
ROOT = Path(__file__).parent
GRID = json.loads((ROOT / '图格索引.json').read_text())['cells']
CELL = {s['name']: s['id'] for s in GRID}
COLOUR = {s['id']: s['rgb'] for s in GRID}
RECT = [0, 0, 1, 0, 1, 1, 0, 1]


def form_for_site(site, base):
    form = site.get('form')
    if site['kind']=='bridge' and site['h']>site['w']:
        return CELL['upright-bridge']
    if site['kind']=='dock' and site['w']>=4*site['h'] and not form=='slipway':
        return CELL['stone-quay']
    key = {'beacon':'beacon','sluice':'sluice','sluice-court':'sluice','slipway':'slip',
           'saltern':'salt','nursery':'garden','stone-bridge':'bridge','water-divider':'pool',
           'pack-yard':'yard','gauge':'gauge','timber-yard':'yard','heat-court':'forge'}.get(form)
    if key:
        return CELL[key]
    if form in ('grain-pits','granary'):
        return base+4
    if form == 'weigh-house':
        return base+7
    kind = site['kind']
    if kind == 'cistern':
        return CELL['well' if '井' in site['name'] else 'pool']
    if kind in ('dock','bridge'):
        return CELL['pier' if kind == 'dock' else 'bridge']
    if kind == 'temple':
        return base+6
    if kind == 'tower':
        return CELL['cupola']
    return base+{'gate':8,'hall':4,'school':5,'market':7,'court':5,'workshop':3,
                 'palace':6,'house':2,'stage':7}[kind]


def city_cells(plan, city):
    base = RANGE.index(city['kingdomId'].removeprefix('nvp-'))*8
    sites = {s.get('id','site-'+s['name']):s for s in plan['sites']}
    for s in city['shapes']:
        key = s['id']
        if key.startswith('roof-'):
            # 同一屋排选用不同侧翼与天窗。跨设备、切页或更改题名不重新分配。
            roll = crc32((city['id']+'/'+key).encode()) % 12
            local = [1,2,1,3,2,1,4,2,3,1,2,5][roll]
            if base in (40,48) and roll in (4,7,9):
                local=5
            if base == 56 and roll<6:
                local=1+roll%2
            yield s,base+local,RECT
        elif key in sites:
            yield s,form_for_site(sites[key],base),RECT


def blue_cells(plan, city):
    homes = plan['draftFrontages']['footprints']
    # 保留洛希两种转角屋的院落缺口。原稿四个模板的首边都是迎街侧。
    corners = {2:[0,0,1,0,1,1,.6,1,.6,.62,0,.62], 3:[0,0,1,0,1,.76,.75,.76,.75,1,0,1]}
    for s in city['shapes']:
        if s['id'].startswith('yard-'):
            yield s,CELL['woodshed-yard' if crc32(s['id'].encode())%2 else 'snow-yard'],RECT
        if s['id'].startswith('pier-') and len(s['points'])==8:
            yield s,CELL['jetty'],RECT
        if not s['id'].startswith('frontage-'):
            continue
        i = int(s['id'].split('-')[1])
        x,y,a,w,h,form,tone,ward,use=homes[i]
        if form in corners:
            slot = (73 if form==2 else 75)+int(tone==2)
        elif use == 'mixed':
            slot=15
        elif use == 'other':
            slot=12 if w>h else 11
        else:
            slot=([9,10,11] if form==0 else [10,12,9])[tone]
        yield s,slot,corners.get(form,RECT)


def feature_key(key, lookup):
    if key in lookup:
        return key
    return key.rpartition('-')[0]


def imperial_cell(key,role,roll):
    if key in ('home-gallery','hall-gallery'):
        return CELL[key]
    school = key.removeprefix('church-')
    if 'church-' in key and not key.endswith('-wing'):
        return CELL[school]
    if key=='harbour-cistern':
        return CELL['pool']
    if key=='forum-baths':
        return CELL['bath']
    if key in ('great-arena','harbour-track','music-yard','canal-stage','forum-stage'):
        return CELL['arena']
    if key.startswith('slipway-'):
        return CELL['slip']
    if role=='dome' or key=='harbour-cistern-pillars':
        return CELL['cupola']
    if role=='gateway' or key.endswith('-door'):
        return 8
    if key.startswith(('axial-hall','palace-ward','noble-','secretariat','gov-wing','heir-house','west-palais','south-palais')):
        return 104 if 'hall' not in key or key.endswith('halls') else 77
    if role in ('formal','basilica') or key=='harbour-great-hall':
        return 77 if key in ('audience-hall','council-room') else 78
    if 'workshop' in key:
        return CELL['forge']
    if any(k in key for k in ('market','stalls','awning','shops')):
        return [7,79,7,79,3][roll%5]
    if any(k in key for k in ('granary','grain','stores','port-','portico','gallery','galleries','-wings')):
        return [2,4,4,104][roll%4]
    if 'home' in key or key.endswith('-rows'):
        return [1,2,80,3,1,4,80,2,3,1][roll%10]
    if role in ('clinic','school','civic'):
        return 5
    return [1,2,3,4][roll%4]


def imperial_cells(plan, city):
    lookup = {f['id']:f for f in plan['features']}
    for s in city['shapes']:
        if s['kind'] not in ('building','landmark') or s['id']=='palace':
            continue
        key = feature_key(s['id'],lookup)
        f = lookup[key]
        if f['kind']=='gate':
            cell = CELL['central-gate']
        elif f['kind']=='well':
            cell = CELL['well']
        else:
            cell = imperial_cell(key,f.get('role'),crc32(s['id'].encode()))
        p = s['points']
        uv = RECT
        if len(p)!=8:
            # 浴院、教会和剧场按原多边形裁切，不把外接矩形当建筑轮廓。
            lo=[min(p[i::2]) for i in range(2)]
            span=[max(p[i::2])-lo[i] for i in range(2)]
            uv=[round((v-lo[j%2])/span[j%2],5) for j,v in enumerate(p)]
        yield s,cell,uv


def bind(city,plan):
    iterator = imperial_cells if 'features' in plan else blue_cells if 'draftFrontages' in plan else city_cells
    for shape,cell,uv in iterator(plan,city):
        yard = shape['kind']=='field' and shape['id'].startswith('yard-')
        pier = shape['kind']=='quay' and shape['id'].startswith('pier-')
        assert shape['closed'] and (yard or pier or shape['kind'] in ('building','landmark')),shape['id']
        assert cell in COLOUR and len(uv)==len(shape['points']),shape['id']
        shape.update(roof=cell,roofUV=uv,rgb=COLOUR[cell])
    for s in city['shapes']:
        if s['kind']=='building' and 'roof' not in s:
            raise ValueError('建筑未落位 '+city['name']+' '+s['id'])


def web_index(atlas,seats,features,blue_plan,capital_origin,capital_scale):
    from .街坊 import street_page, SIZES, PITCHES
    blue=blue_plan['draftFrontages']['footprints']
    cities={c['id']:c for c in atlas['cities']}
    palace={}
    grounds={}
    central=cities['nvp-central-c1']
    lohi=cities['nvp-crown-c2']
    def offset(city,origin):
        return [(v-city[k])*atlas['metersPerUnit'] for k,v in zip(('x','y'),origin)]
    imperial=street_page(central,offset(central,capital_origin),capital_scale,11)
    lake_sheet=street_page(lohi,offset(lohi,blue_plan['coordinateSystem']['worldPoint']),1,1.7,36.86989765)
    for s in cities['nvp-central-c1']['shapes']:
        if s['id'].startswith('block-'):continue
        key=feature_key(s['id'],features)
        if 'roof' in s:
            palace.setdefault(key,[]).append(0 if s.get('concealed') else s['roof'])
        if s.get('paving') and s['closed']:
            grounds[key]=s['paving']
    lake=[s['roof'] for s in cities['nvp-crown-c2']['shapes'] if s['id'].startswith('frontage-')]
    annexes = {key:[s['roof'] for s in cities['nvp-crown-c2']['shapes']
                    if s['id'].startswith(key+'-') and 'roof' in s] for key in ('yard','pier')}
    assert len(blue)==len(lake)
    for p in seats:
        index=0
        tiles=[]
        sites={s.get('id','site-'+s['name']):s for s in p['sites']}
        city=cities[p['cityId']]
        p['streets']=street_page(city,[-n*p['kmWidth'] for n in p['anchor']],p['kmWidth'],p['kmWidth'])
        p['lines']=[v for v in p['lines'] if v['type'] not in ('road','lane','bridge','tunnel')]
        wards={s['id']:s.get('paving') for s in city['shapes']}
        for w in p['wards']:
            w['paper']=wards.get('ward-'+w['name']) or 1
        for s in city['shapes']:
            if 'roof' not in s or s['id'].startswith('block-') or s.get('concealed'):
                continue
            if s['id'] in sites:
                sites[s['id']]['roof']=s['roof']
            else:
                sx,sy,n=map(int,re.fullmatch(r'roof-(-?\d+)-(-?\d+)-(\d+)',s['id']).groups())
                cur=((sx+330)//33*52+(sy+330)//26)*4+n
                assert cur>=index
                tiles.extend([cur-index,s['roof']])
                index=cur
        p['roofs']=tiles
    return dict(blue=[lake[i] for tone in range(3) for i,f in enumerate(blue) if f[6]==tone],
                imperial=palace,**annexes,grounds=grounds,capital=imperial,
                lohi=lake_sheet,pitches=PITCHES,sizes=SIZES)

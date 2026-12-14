"""九国总图的城图投影。单城米制底稿、旅行距离和世界城点保持原值。"""
import json
import re
from pathlib import Path

from 城郊地貌 import extend_land

MAPS = Path(__file__).resolve().parent.parent
CITY_SCALE = 2


def enlarged(point, center):
    return [round(c + (x - c) * CITY_SCALE, 8) for x, c in zip(point, center)]


def vertices(d):
    # 地理底稿海岸和各处港区的陆缘都是有序折线。
    if re.search('[a-zA-Z]', d.strip('MZ')):
        raise ValueError('岸线须为单段折线')
    return [(float(x), float(y)) for x, y in re.findall(r'(-?[\d.]+),(-?[\d.]+)', d)]


def path(points, closed=True):
    return 'M' + ' '.join(f'{x},{y}' for x, y in points) + ('Z' if closed else '')


def city_point(city, plan, pos, meters):
    return tuple(round(a + (v - o) * plan['kmWidth'] * CITY_SCALE / meters, 6)
                 for a, v, o in zip(city['point'], pos, plan['anchor']))


def surveyed_world():
    world = json.loads((MAPS / '人类九国地理底稿.json').read_text(encoding='utf-8'))
    geo = world['geography']
    meters = 1000 * world['coordinateSystem']['kmPerUnit']
    cities = {c['id']: c for r in world['kingdoms'] for c in r['cities']}
    for realm in world['kingdoms']:
        if not realm['church']:
            continue
        sanctuary = realm['church']['sanctuary']
        x, y = sanctuary['point']
        host = min(realm['cities'], key=lambda c: (x-c['point'][0])**2 + (y-c['point'][1])**2)
        sanctuary['point'] = enlarged(sanctuary['point'], host['point'])

    coasts = {c['id']: c for c in [geo['mainland'], *geo['islands']]}
    patches = {}
    # 锚点之间用城图实测岸线替换粗折线。填海面沿岬角向外延伸，陆侧收在山脚。
    # 每组先写海岸沿原路径行进的顺序，然后分别从末端沿外海、内陆返回。
    def harbour(key, coast, start, end, runs, water, hills):
        city = cities['nvp-' + key]
        plan = json.loads((MAPS / city['detailSketch']).read_text(encoding='utf-8'))
        ring = vertices(coasts[coast]['path'])
        line = []
        for part in runs:
            if isinstance(part, list):
                layer, first, last = part
                points = vertices(plan['land'][layer]['d'])
                a, b = points.index(first), points.index(last)
                # 一侧是原图的矩形纸边，另一侧才是实测的岸线。
                arc = points[a:b+1] if a < b else points[b:a+1][::-1]
                if any(x in (0,1000) and y in (0,660) for x,y in arc[1:-1]):
                    arc = points[a:] + points[:b+1] if a > b else (points[b:] + points[:a+1])[::-1]
                line.extend(arc)
            else:
                line.append(part)
        xy = lambda ps: [city_point(city, plan, p, meters) for p in ps]
        i, j = ring.index(start), ring.index(end)
        assert i < j
        coasts[coast]['path'] = path(ring[:i+1] + xy(line) + ring[j:])
        plates = patches.setdefault(city['id'], [])
        plates.append(('sea', xy(line + water)))
        plates.append(('bank', xy(line + hills)))

    # 瑙西托北面的内外港、法罗斯白崖。
    harbour('tide-c1','mainland',(268.3,380.0),(255.2,386.6),
            [(1061,-398),(1020,-154),(915,0),[1,(871,47),(0,462)],
             (-167,470),(-378,415),(-573,396)],
            [(-608,178),(-410,55),(-313,-174),(185,-288),(513,-476),(853,-575)],
            [(-412,575),(-224,593),(-140,734),(134,769),(344,886),(610,814),(822,850),
             (1199,634),(1326,411),(1250,262),(1295,33)])
    harbour('tide-c3','mainland',(85.3,285.3),(98.0,276.0),
            [(32,1050),(114,835),[1,(215,660),(1000,245)],(1136,210),(1347,93)],
            [(1420,297),(1303,469),(1055,569),(823,839),(512,875),(308,1097)],
            [(1261,-148),(1065,-276),(754,-209),(539,-300),(157,-258),(-78,-99),(-159,246),(-100,442),(-144,764)])
    # 萨利纳外海与盐堤内侧的水池从同一个西口连通。
    harbour('tide-c4','mainland',(221.3,406.9),(211.7,416.3),
            [(1388,-128),(1161,-54),[1,(1000,25),(0,255)],(-105,317),
             [4,(0,269),(0,470)],(-185,554),(-290,828),(-354,1244)],
            [(-800,921),(-866,214),(-630,-373),(55,-555),(945,-475),(1541,-344)],
            [(159,1129),(551,984),(818,869),(1199,624),(1495,293)])
    # 克诺萨：两条实测岸线组成一处深入主岛的狭长港湾。
    harbour('isles-c1','island-07',(116.4,442.6),(105.7,455.0),
            [(1206,-263),(1162,-109),(1090,57),[2,(1000,238),(615,0)],
             (534,-68),(499,-174),(423,-194),(340,-103),[1,(303,0),(212,660)],(158,817),(-71,986)],
            [(353,965),(726,750),(1025,619),(1368,340),(1447,12),(1388,-266)],
            [(-226,684),(-132,463),(-215,230),(-142,-86),(142,-184),(244,-393),(604,-584),
             (828,-507),(1115,-515)])
    harbour('isles-c2','island-02',(66.0,341.9),(59.2,347.9),
            [(1240,-63),(1160,64),[1,(1000,149),(552,660)],(421,821),(124,982),(-161,1115)],
            [(377,1126),(714,970),(1047,725),(1187,414),(1448,168)],
            [(-249,571),(-133,339),(-220,-8),(50,-216),(455,-192),(806,-296),(1018,-258)])
    harbour('isles-c3','island-17',(176.1,638.2),(162.6,636.9),
            [(1410,503),(1240,612),(1104,515),[1,(1000,510),(0,504)],(-179,475),(-343,495),(-635,244)],
            [(-742,635),(-507,806),(-126,846),(130,978),(434,957),(695,1087),(957,1014),(1499,886)],
            [(-437,-165),(-95,-233),(140,-146),(438,-107),(602,-255),(985,-199),(1302,-91)])
    # 扎克罗两湾之间留完整的鞍部。南湾绕东面岬角出海。
    harbour('isles-c4','island-12',(46.7,528.2),(59.1,537.3),
            [(-148,-530),(103,-191),[1,(307,0),(856,0)],(957,-163),(1288,32),(1503,281),
             (1591,502),(1480,751),(1261,858),(963,785),[1,(677,660),(184,660)],
             (142,872),(316,1025),(576,1006),(954,1156),(1414,1242),(1778,1127),(2079,1253)],
            [(1856,748),(1934,537),(1560,16),(1211,-386),(899,-531),(423,-474),(187,-587)],
            [(1617,1688),(806,1624),(174,1393),(-136,1032),(-282,390),(-197,23),(-389,-336)])
    # 瑙西托内港支汊向湿地上游逐渐收窄。
    key = 'nvp-tide-c1'
    plan = json.loads((MAPS / cities[key]['detailSketch']).read_text())
    patches[key].append(('channel', [city_point(cities[key],plan,p,meters) for p in
           [(1000,287),(1086,272),(1184,230),(1241,225),(1358,149),(1245,234),(1186,240),(1089,289),(1000,305)]]))

    # 洛希城图的 s=0 为栈桥接岸线。只把这段湖岸投影到新码头，保留湖头、湖尾。
    blue = next(l for l in geo['inlandWaters'] if l['id']=='lake-01')
    shore = vertices(blue['path'])
    i = shore.index((844.9, 82.2))
    assert shore[i+1] == (842.8, 85.0)
    origin = cities['nvp-crown-c2']['point']
    shore[i:i+2] = [enlarged(p, origin) for p in shore[i:i+2]]
    blue['path'] = path(shore)

    center = cities['nvp-central-c1']['point']
    lake = next(l for l in geo['inlandWaters'] if l['id']=='capital-sacred-lake')
    lake['path'] = path([enlarged(p, center) for p in vertices(lake['path'])])
    lake['labelPoint'] = enlarged(lake['labelPoint'], center)
    for river in geo['watercourses']:
        if river['id'] not in ('nvp-mainriver','nvp-lakeflow'):
            continue
        # 两河汇口与帝都同步，向外连续接回原河道。
        points = []
        for x,y in vertices(river['path']):
            distance = max(abs(x-center[0]), abs(y-center[1]))
            weight = min(1, max(0, (20-distance)/16))**2
            a,b = enlarged((x,y),center)
            points.append((round(x+(a-x)*weight,5),round(y+(b-y)*weight,5)))
        river['path'] = path(points, False)
    return world, patches


def integrated_land(plan):
    # 海城的主陆块已经写入海岸图层。独立图中的矩形纸边不再参与渲染。
    land = plan['land']
    if plan['cityId'] == 'nvp-tide-c4':
        # 萨利纳盐堤两侧的海水已沿外海绘制，堤后的十二口盐池仍属城图。
        # 内湾仍需压住泥滩。沿西口折返到外海，避免潮滩在纸边截断港池。
        basin = dict(land[4], type='sea')
        basin['d'] = path(vertices(basin['d']) + [(-185,554),(-264,430),(-105,317)])
        land = [land[0], land[2], land[3], basin, *land[5:]]
    elif land[0].get('material', land[0]['type']) == 'water':
        land = [land[0], *(obj for obj in land[1:] if obj.get('material', obj['type']) != 'ground')]
    return extend_land(plan, land)

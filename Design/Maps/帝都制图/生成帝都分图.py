"""洛格瑞恩帝都分图的离线生成入口。使用 Python 3 与 Pillow。

示例：
    python3 Design/Maps/帝都制图/生成帝都分图.py ./logres-capital.html

输出是对话地图使用的可交互 HTML 片段，可直接由浏览器打开；独立打开时
桌面宿主的保存接口可省略。城名、辖区与里程由上一级目录的底稿提供。
"""

import argparse
import base64
import io
import json
import math
import random
import re
from pathlib import Path
from xml.sax.saxutils import quoteattr
from PIL import Image
work = Path(__file__).resolve().parent
maps = work.parent
world = json.loads((maps / '人类九国地理底稿.json').read_text(encoding='utf-8'))
plan = json.loads((maps / '洛格瑞恩-帝都布局草图.json').read_text(encoding='utf-8'))
# The outer body and the five underlying city districts precede ordinary ward geometry.
boros = [f for f in plan['features'] if f['kind'] == 'borough']
secondary = [f for f in plan['features'] if f.get('secondary')]
data = [f for f in plan['features'] if f['kind'] != 'borough' and not f.get('secondary')]
body_index = next(i for i, f in enumerate(data) if f['id'] == 'city-body') + 1
data[body_index:body_index] = boros + secondary
# Cartographic layers are independent from the order in which an area was drafted.
def draw_order(feature):
    kind, role = feature['kind'], feature.get('role','')
    if kind=='terrace': return 0
    if kind=='city': return 1
    if kind=='borough': return 2
    if feature.get('secondary'): return 3
    if kind=='district': return 4
    if kind in ('river','lake','channel','canal','basin','palaceGround'): return 5
    if role=='arenaFloor': return 11
    if kind in ('court','garden','quay','pier','yard','square','plaza'): return 6
    if kind in ('pond','well'): return 7
    if kind in ('road','street','footpath','stairs','ramp','ferry','lane'): return 8
    if kind=='bridge': return 9
    if kind in ('building','hall','house','wing','gallery','gatehouse'): return 10
    if kind=='wall': return 12
    return 13

data.sort(key=draw_order)
byid = {f['id']: f for f in data}
draft = plan['namingDraft']
loc = plan['coordinateSystem']
origin = loc['worldOrigin']
k = loc['worldUnitsPerLocalUnit']
kings = next((realm for realm in world['kingdoms'] if realm['id'] == 'nvp-central'))

def j(value):
    return json.dumps(value, ensure_ascii=False, separators=(',', ':'))

def paint(name):
    return 'var(--lc-' + name + ')'

def banks(source, ox, oy, scale):
    """沿用九国底稿中两河的干流方向，将帝都近景河岸接入城外。"""
    streams = []

    def paint_path(d, fill, edge='none', sz=0):
        return '<path d="' + d + '" fill="' + fill + '" stroke="' + edge + '" stroke-width="' + str(sz) + '" stroke-linejoin="round" stroke-linecap="round"/>'

    def patches(corners):
        return paint_path('M' + ' '.join((f'{x:.1f},{y:.1f}' for (x, y) in corners)) + 'Z', 'var(--lc-water)', 'var(--lc-water-ink)', 0.75)

    def line_strip(points, half):
        left = []
        right = []
        for (i, (x, y)) in enumerate(points):
            a = points[max(0, i - 1)]
            b = points[min(len(points) - 1, i + 1)]
            dx = b[0] - a[0]
            dy = b[1] - a[1]
            d = math.hypot(dx, dy)
            left.append((x - half * dy / d, y + half * dx / d))
            right.append((x + half * dy / d, y - half * dx / d))
        return patches(left + right[::-1])
    conv = lambda xy: ((float(xy[0]) - ox) / scale, (float(xy[1]) - oy) / scale)
    for river in source['geography']['watercourses'][:2]:
        pts = [conv(pair) for pair in re.findall('([\\d.]+),([\\d.]+)', river['path'])]
        center = min(range(len(pts)), key=lambda i: math.dist(pts[i], (937, 1058)))
        if river['id'] == 'nvp-mainriver':
            west = [(-90, 875), (-390, 798)] + pts[center + 2:center + 7]
            east = [(1288, 1036), (1530, 1034)] + [p for p in reversed(pts[center - 6:center]) if p[0] > 1600]
            streams.extend([line_strip(west, 16.65), line_strip(east, 16)])
        elif river['id'] == 'nvp-lakeflow':
            tail = [(1170, 1255)] + [p for p in reversed(pts[max(0, center - 6):center]) if p[0] > 1200]
            streams.append(line_strip(tail, 14))
    # Continuation marks carry the incoming tributaries through the margin of the city sheet.
    # Their mapped sections and confluences are supplied by the authoritative fine-scale plan.
    for feature_id in ('forum-hillwater','terrace-crosswater'):
        feature=byid.get(feature_id)
        if not feature or not feature.get('centerline'): continue
        pairs=re.findall(r'(-?[\d.]+),(-?[\d.]+)',feature['centerline'])
        if len(pairs)<2: continue
        (x,y),(east,south)=[tuple(map(float,p)) for p in pairs[:2]]
        distance=math.hypot(east-x,south-y)
        if not distance: continue
        u,v=(east-x)/distance,(south-y)/distance
        points=[(x-u*1800,y-v*1800),(x-u*530-v*48,y-v*530+u*48),(x-u*140,y-v*140),(x,y),(east,south)]
        streams.append(line_strip(points,feature['widthM']/loc['metersPerUnit']/2))
    return ''.join(streams)


def tag(t, attrs, body=''):
    a = ''.join((f' {k}={quoteattr(str(v))}' for (k, v) in attrs.items() if v is not None))
    return '<' + t + a + '>' + body + '</' + t + '>' if body else '<' + t + a + '/>'

def path(d, fill='none', stroke='none', w=0, **other):
    return tag('path', dict(d=d, fill=paint(fill) if fill != 'none' and (not fill.startswith('url')) else fill, stroke=paint(stroke) if stroke != 'none' else stroke, **{'stroke-width': w, 'stroke-linejoin': 'round', 'stroke-linecap': 'round'}, **other))

def circle(cx, cy, r, fill, **other):
    return tag('circle', {'cx': round(cx, 2), 'cy': round(cy, 2), 'r': r, 'fill': paint(fill), **other})

def grp(attrs, body):
    return tag('g', attrs, body)

def orchard(tid):
    return tag('pattern', dict(id=tid, width=12, height=14, patternUnits='userSpaceOnUse', patternTransform='rotate(-18)'), circle(2, 3, 1.7, 'green') + circle(8, 10, 1.3, 'green'))

def geom():
    """按统一的十米制局部坐标生成道路、街坊及固定建筑底面。"""
    defs = ''
    arr = []
    defs += orchard('lrTree')
    for f in data:
        id = f['id']
        kind = f['kind']
        role = f.get('role', '')
        d = f.get('path')
        p = f.get('point')
        w = f.get('width', f.get('widthUnits', None))
        art = ''
        if isinstance(w, (str, list, dict)):
            w = None
        if f.get('widthM'):
            w = f['widthM'] / loc['metersPerUnit']
        if d:
            if kind == 'city':
                art = path(d, 'stone', 'line', 0.8)
            elif kind == 'borough':
                art = path(d, 'borough-land', 'none')
            elif kind == 'district':
                art = path(d, 'stone', 'none' if f.get('secondary') else 'line', 0.48, **{'fill-rule': 'evenodd'})
            elif kind == 'terrace':
                art = ''
                rng = random.Random(id)
                if role == 'high':
                    for i in range(66):
                        x = 160 + i * 14
                        y = 749 + 0.075 * (x - 180) + 33 * math.sin((x - 50) / 345)
                        art += path(f'M{x:.1f},{y:.1f}q-1,8 -4,{rng.uniform(12, 23):.1f}', 'none', 'line', 0.7, opacity='.42')
                    for off in [0, 14, 36]:
                        art += path(f'M92,{733 + off}Q310,{818 + off} 542,{819 + off}T973,{820 + off}Q1070,{823 + off} 1193,{789 + off}', 'none', 'line', 0.63, opacity='.39')
                else:
                    for off in [0, 9]:
                        art += path(f'M-92,{845 + off}Q320,{940 + off} 571,{946 + off}T938,{1012 + off}Q1100,{999 + off} 1323,{985 + off}', 'none', 'line', 0.72, opacity='.5')
            elif kind in ('river', 'lake', 'canal', 'basin', 'channel'):
                art = path(d, 'water', 'water-ink', 0.75 if kind == 'river' else 1.1)
                if kind in ('canal', 'channel') and not d.rstrip().lower().endswith('z'):
                    art = path(d,'none','water-ink',(w or 4) + 1.6) + path(d,'none','water', w or 4)
                if id == 'main-water' and '1300,1019 1300,1051' in d:
                    (a, b) = d.split('1300,1019 1300,1051')
                    art = path(d, 'water') + path(a + '1300,1019', 'none', 'water-ink', 0.75) + path('M1300,1051' + b.rstrip('Z'), 'none', 'water-ink', 0.75)
            elif kind in ('palaceGround', 'court', 'garden', 'square', 'plaza', 'quay', 'pier', 'yard'):
                att = {'palaceGround': ('palace-yard', 'palace-ink', 1.4), 'court': ('paper', 'line', 0.65), 'garden': ('green', 'line', 0.48), 'quay': ('stone', 'line', 1.0), 'pier': ('roof', 'line', 0.7), 'square': ('paper', 'line', 0.68), 'plaza': ('paper', 'line', 0.68), 'yard': ('stone', 'line', 0.65)}
                (fill, edge, wt) = att[kind]
                art = path(d, fill, edge, wt)
                if kind == 'garden':
                    art += path(d, 'url(#lrTree)')
            elif kind in ('road', 'street', 'footpath', 'lane', 'stairs', 'bridge', 'ramp'):
                wt = w or {'road': 4.5, 'street': 2.8, 'footpath': 1.55, 'lane': 1.5, 'stairs': 2, 'bridge': 3.1, 'ramp': 3.2}[kind]
                if role == 'avenue' or id in ('cross-avenue', 'north-south-avenue', 'royal-approach', 'audience-route'):
                    art = path(d, 'none', 'line', wt + 2.4, opacity='.88') + path(d, 'none', 'avenue', wt) + path(d, 'none', 'paper', wt * 0.21, opacity='.57')
                else:
                    art = path(d, 'none', 'line', wt + 1.1, opacity='.75') + path(d, 'none', 'paper', wt)
            elif kind == 'wall':
                thick = 2 if role == 'palace' else 3
                art = path(d, 'none', 'palace-ink' if role == 'palace' else 'line', thick) + path(d, 'none', 'stone', 0.6)
            elif kind == 'sightline':
                art = path(d, 'none', 'water-ink', 0.8, **{'stroke-dasharray': '2 2', 'opacity': '.94'})
            elif kind in ('building', 'hall', 'house', 'wing', 'gallery', 'gatehouse'):
                art = path(d, 'palace' if role not in ('shops', 'civic') else 'roof', 'palace-ink', 0.8)
            elif kind in ('gate', 'window', 'landing', 'door'):
                art = path(d, 'stone', 'palace-ink', 1.15)
            else:
                art = path(d, 'stone' if 'z' in d.lower() else 'none', 'line', 0.65)
        elif p:
            s = 3.1 if kind == 'gate' else 1.9
            if kind == 'gate':
                art = tag('rect', dict(x=p[0] - s, y=p[1] - s, width=s * 2, height=s * 2, fill=paint('paper'), stroke=paint('ink'), **{'stroke-width': 1.5}))
            else:
                art = circle(*p, s, 'paper', stroke=paint('water-ink' if kind == 'window' else 'palace-ink'), **{'stroke-width': 0.9})
        if art:
            marker = f.get('labelPoint') or f.get('point')
            attrs = {'data-lr-shape': id, 'data-lr-kind': kind, 'data-lr-role': role, 'data-lr-borough': f.get('boroughId') or (id if kind == 'borough' else None), 'data-lr-route': '1' if f.get('crossBorough') or f.get('primaryRoute') else None, 'data-lr-exclusive': '1' if f.get('exclusiveFootprints') else None, 'data-lr-point': ','.join((str(n) for n in marker)) if marker else None}
            arr.append((f, grp(attrs, art)))
    return (tag('defs', {}, defs), arr)

def terrain_region():
    """从九国地貌原图取同一投影的地形、水系、国界和四城。"""
    b = [0, 0, 1000, 680]
    r = Image.open(maps / '九国地貌图层.webp')
    crop = r.resize((930, 632), Image.Resampling.LANCZOS)
    stream = io.BytesIO()
    crop.save(stream, format='WEBP', quality=55, method=6)
    href = 'data:image/webp;base64,' + base64.b64encode(stream.getvalue()).decode()
    art = tag('rect', dict(x=-1000, y=-1000, width=4000, height=4000, fill=paint('water'))) + tag('image', dict(x=b[0], y=b[1], width=b[2], height=b[3], href=href, preserveAspectRatio='none'))
    art += path(kings['boundaryPath'], 'none', 'line', 0.7, **{'stroke-dasharray': '2 2'})
    for r in world['geography']['watercourses']:
        if r['kind'] in ('river', 'tributary', 'stream'):
            art += path(r['path'], 'none', 'water-ink', 1.05 if r['kind'] == 'river' else 0.72 if r['kind'] == 'tributary' else 0.33, opacity='.88')
    for c in kings['cities']:
        art += circle(*c['point'], 2 if c['isCapital'] else 1.4, 'paper', stroke=paint('ink'), **{'stroke-width': 0.85})
    labels = []
    names = {i['cityId']: i for i in draft['cities']}
    for c in kings['cities']:
        entry = names[c['id']]
        name = c['name']
        status = ' 正式名为' if entry.get('confirmed') else ' 当前方案为'
        labels.append(dict(id='king-' + c['id'], name=name, p=c['point'], levels=['kingdom'], rank=100 if c['isCapital'] else 88, slot='point', description=c['role'] + status + name + '。'))
    for r in kings['regions']:
        labels.append(dict(id=r['id'], name=r['shortName'], p=r['labelPoint'], levels=['kingdom'], rank=55, description=r['landforms']))
    return (art, labels)

def public_shapes(*, include_margins=True, pixel_roofs=False):
    """选择各缩放层的公开标注，并叠加宫院、街块和临水建筑轮廓。"""
    (defs, shapes) = geom()
    arr = []
    labels = []
    ranking = {'sacred-lake': 99, 'palace': 96, 'window': 98, 'audience-hall': 97, 'outer-court': 93, 'archive': 92, 'quay-ward': 85, 'west-landing': 88, 'east-landing': 79, 'boat-yard': 80, 'lake-market': 91, 'north-grain': 78, 'church-wards': 86, 'housing-wing': 83, 'service-court': 77, 'lake-room': 88, 'east-houses': 85, 'night-kitchen': 81, 'inner-court': 85, 'garden': 90, 'reception-gate': 79, 'postern': 67, 'guilds': 74, 'west-houses': 75, 'south-houses': 61}
    ranking.update({'royal-residences': 106, 'noble-estates': 103, 'east-market': 110, 'west-market': 109, 'play-quarter': 103, 'church-wards': 96, 'lake-market': 81, 'palace': 112, 'sacred-lake': 111, 'west-houses': 90, 'south-houses': 92, 'boat-yard': 94, 'west-landing': 93, 'quay-ward': 94, 'great-arena': 105, 'north-park': 83, 'west-civic': 69, 'entertainment': 102, 'east-trade': 93, 'west-wall-homes': 89, 'old-city': 67})
    ranking.update({'forum-square':122,'harbour-great-hall':122,'terrace-office-palace':122,'canal-fair-bridge':122,'axial-hall-1':115,'terrace-mid-bridge':97,'harbour-track':91,'forum-baths':94,'canal-night-market':98})
    for (f, body) in shapes:
        id = f['id']
        kind = f['kind']
        # 总图已有逐像素屋面，只保留露天庭院的线影。独立分图仍用原有的矢量瓦顶。
        if (kind == 'court' or kind == 'building' and not pixel_roofs) and f.get('path') and (f.get('role') not in ('roofRows', 'colonnade', 'arcade', 'woodenStand')) and (f['path'].upper().count('M') == 1):
            d = f['path']
            xy = list(map(float, re.findall('-?\\d+(?:\\.\\d+)?', d)))
            p = list(zip(xy[::2], xy[1::2]))
            lx = min((v[0] for v in p))
            hx = max((v[0] for v in p))
            ly = min((v[1] for v in p))
            hy = max((v[1] for v in p))
            cp = 'lrClip' + id
            defs = defs.replace('</defs>', tag('clipPath', dict(id=cp), tag('path', dict(d=d))) + '</defs>')
            more = ''
            if kind == 'building':
                if len(p) >= 4:
                    (ax, ay) = p[0]
                    (bx, by) = p[1]
                    (cx, cy) = p[2]
                    (dx, dy) = p[3]
                    m1 = ((ax + dx) / 2, (ay + dy) / 2)
                    m2 = ((bx + cx) / 2, (by + cy) / 2)

                    def lerp(a, b, t):
                        return tuple((x + (y - x) * t for (x, y) in zip(a, b)))
                    a = lerp(m1, m2, 0.16)
                    b = lerp(m1, m2, 0.84)
                    fmt = lambda x: ','.join((f'{v:.1f}' for v in x))
                    more += path(f'M{fmt(a)}L{fmt(b)} {fmt(p[2])} {fmt(p[3])}Z', 'palace-ink', opacity='.32')
                    more += path('M' + fmt(p[0]) + 'L' + fmt(a) + ' ' + fmt(p[3]) + 'M' + fmt(a) + 'L' + fmt(b) + ' ' + fmt(p[1]) + 'M' + fmt(b) + 'L' + fmt(p[2]), 'none', 'palace-ink', 0.58)
            else:
                for y in range(math.floor(ly), math.ceil(hy), 4):
                    more += path(f'M{lx:.1f},{y}l{hx - lx:.1f},{-0.14 * (hx - lx):.1f}', 'none', 'line', 0.21, opacity='.45')
            body += grp({'clip-path': 'url(#' + cp + ')'}, more)
        arr.append(body)
        p = f.get('labelPoint', f.get('point'))
        lev = list(f['levels'])
        if not p and id in {'east-market-roofs', 'east-market-spine', 'east-market-delivery', 'east-awning', 'noble-1', 'noble-garden', 'noble-street', 'noble-4-door', 'heir-house', 'west-palais', 'south-palais', 'royal-orchard', 'royal-pond', 'music-stage', 'rehearsal-yard', 'arena-grandstand', 'spectator-plaza', 'festival-stalls', 'slipway-1', 'grain-port-roofs', 'shipyard-ferry', 'dock-well'}:
            first = re.split('[mM]', f.get('path', ''))[1].split('Z')[0]
            numbers = list(map(float, re.findall('-?\\d+(?:\\.\\d+)?', first)))
            points = list(zip(numbers[::2], numbers[1::2]))
            if points:
                p = [round(sum((x for (x, y) in points)) / len(points), 2), round(sum((y for (x, y) in points)) / len(points), 2)]
            lev = [v for v in lev if v != 'city']
        if not p and f.get('boroughId') and (id in ranking or f.get('primaryRoute') or kind in ('bridge','river')):
            # Label a waterway or road halfway along its centreline, not halfway over its bounding box.
            d = f.get('centerline') or f.get('path', '')
            numbers = list(map(float, re.findall(r'-?\d+(?:\.\d+)?', d.split('Z')[0])))
            vertices = list(zip(numbers[::2],numbers[1::2]))
            if d.endswith('Z') and vertices:
                p=[round(sum(x for x,y in vertices)/len(vertices),2),round(sum(y for x,y in vertices)/len(vertices),2)]
            lengths = [math.dist(start,end) for start,end in zip(vertices,vertices[1:])]
            halfway = sum(lengths)/2
            for start,end,length in zip(vertices,vertices[1:],lengths):
                if p: break
                if length and halfway <= length:
                    portion=halfway/length
                    p=[round(a+(b-a)*portion,2) for a,b in zip(start,end)]
                    break
                halfway-=length
        if not p:
            continue
        name = f['name']
        borough = f.get('boroughId')
        if borough and f.get('labelPoint') and borough not in lev and kind in ('district','garden','building','court','square','plaza','bridge','quay','lake'):
            lev.append(borough)
        rank = 150 if kind == 'borough' else ranking.get(id, 90 if f.get('majorLandmark') or f.get('landmark') else 64 if kind == 'district' else 48)
        if borough and kind == 'borough':
            lev = ['city']
        if id == 'palace':
            lev = [q for q in lev if q != 'palace']
        if id in ['cargo-landing-east', 'cargo-landing-west']:
            continue
        if id in ['school', 'healers', 'night-kitchen', 'market-hall']:
            lev = [q for q in lev if q != 'city']
        if kind == 'direction':
            continue
        if not lev:
            continue
        if f.get('secondary'):
            lev = [v for v in lev if v != 'city']
        if lev == ['city'] and rank < 70 and (kind not in ('district', 'river')):
            continue
        labels.append(dict(id=id, name=name, p=p, levels=lev, rank=rank, borough=borough or (id if kind=='borough' else ''), kind=kind, slot='point' if kind in ('gate','building') or f.get('majorLandmark') or id in ('palace', 'great-arena', 'music-yard', 'west-market', 'east-market', 'royal-residences', 'noble-estates', 'east-landing', 'west-landing') or f.get('role') == 'church' else '', water=kind in ('river', 'lake'), description=f.get('description') or f['name'] + '在本轮帝都草图中的位置。'))
    # 单城纸图要接画图外的河段。大陆图的城外河段由总图水系连续绘制。
    margin = banks(world, *origin, k) if include_margins else ''
    return (defs, margin + ''.join(arr), labels)

def city_drawing(*, include_margins=True, pixel_roofs=False):
    """把同一份几何、候选地名和相机范围填入可离线显示的模板。"""
    (defs, city, labs) = public_shapes(include_margins=include_margins, pixel_roofs=pixel_roofs)
    views = {n: r['viewBox'] for (n, r) in plan['views'].items()}
    views['kingdom'] = [292, 217, 390, 254]
    viewNames = {n: v.get('name', n) for (n, v) in plan['views'].items() if n not in ('city', 'shore', 'palace')}
    if 'palace-axis' in views and 'palace-complex' not in views:
        views['palace-complex']=views.pop('palace-axis')
        viewNames['palace-complex']=viewNames.pop('palace-axis')
        for label in labs:
            if 'palace-axis' in label['levels']:
                label['levels']=['palace-complex' if v=='palace-axis' else v for v in label['levels']]
    target = {'royal-residences': 'royal', 'noble-estates': 'nobles', 'west-market': 'westMarket', 'east-market': 'eastMarket', 'great-arena': 'entertainment', 'play-quarter': 'entertainment', 'church-wards': 'churches', 'west-landing': 'harbour', 'east-landing': 'harbour', 'quay-ward': 'harbour', 'boat-yard': 'harbour', 'south-houses': 'commons', 'west-houses': 'commons', 'west-wall-homes': 'commons', 'workers-homes': 'commons', 'archive': 'palaceOffice', 'royal-administration': 'palaceOffice', 'palace': 'palace', 'sacred-lake': 'shore'}
    if 'palace-complex' in views:
        target.update(dict.fromkeys(('northern-palace-enclosure','southern-office-enclosure','axial-hall-1','official-frontgate','palatial-frontgate'),'palace-complex'))
    for f in boros:
        target[f['id']] = f['id']
    for item in labs:
        f = byid[item['id']]
        subsections = [c for c in f['levels'] if c in viewNames and c not in {b['id'] for b in boros}]
        if subsections:
            target.setdefault(item['id'], next((x for x in subsections if x.startswith('parish-')), subsections[0]))
    summary = dict(views=views, viewNames=viewNames, targets=target, labels=labs,
                   designReferences={b['id']:b.get('historicalModel', {'grid-capital':'长安','forum-city':'罗马','harbour-city':'君士坦丁堡','terrace-city':'洛阳','canal-city':'汴梁'}[b['id']]) for b in boros},
                   boroughs=[b['id'] for b in boros], boroughAreas={b['id']:b['areaKm2'] for b in boros}, metres=loc['metersPerUnit'],
                   area=plan['cityEnvelope']['enclosedKm2'], spanKm=plan['cityEnvelope']['spanKm'],
                   titleNames=[draft['cities'][0]['confirmed'], draft['palaceAndLake']['lake']['confirmed'], draft['palaceAndLake']['palace']['confirmed']])
    return defs,city,labs,summary


def build_fragment():
    defs,city,labels,summary = city_drawing()
    kingdom, country_labels = terrain_region()
    summary['labels'] = country_labels + labels
    previous = plan['cityEnvelope'].get('previousDraft', {})
    oldline = ''
    if previous.get('path'):
        oldline = path(previous['path'], 'none', 'old-boundary', 4, **{'stroke-dasharray': '14 8', 'opacity': '.95', 'data-old-logres-border': '', 'style': 'display:none'})
    graphics = defs + grp({'data-lr-country':'', 'style':'display:none'}, kingdom) + grp({'data-lr-local':''}, city + oldline)
    return ((work/'帝都模板.html.in').read_text(encoding='utf-8')
            .replace('__GRAPHICS__', graphics)
            .replace('__LOGRES_DATA__', j(summary))
            .replace('__ART_FUNCTION__', (work/'绘制街坊.js').read_text(encoding='utf-8')))

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description='根据地理底稿与帝都布局生成可缩放的洛格瑞恩分图。')
    parser.add_argument('output', type=Path, help='输出 HTML 路径')
    args = parser.parse_args()
    args.output.write_text(build_fragment(), encoding='utf-8')

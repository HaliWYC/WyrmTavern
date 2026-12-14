"""核对 Unity 和九国交互地图共用的城图。只检查简图笔迹，不替代地点场景中的寻路。"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from 街路避让 import PASSAGES

ROOT = Path(__file__).resolve().parents[4]
ATLAS = ROOT / 'Assets/GameData/Map/HumanRealms/Atlas.json'
SHEET = ROOT / 'Assets/Art/UI/Map/HumanRealmsBuildingRoofs.png'
# 赫罗恩的圆顶、水池立柱、看台、乐台是下方主体的组成部分。
COMPONENTS = [('harbour-great-hall', 'harbour-drum'), ('harbour-cistern', 'harbour-cistern-pillars'),
              ('great-arena', 'arena-grandstand'), ('music-yard', 'music-stage')]


def points(s):
    return list(zip(s['points'][::2], s['points'][1::2]))


def box(p, r=0):
    x, y = zip(*p)
    return min(x)-r, min(y)-r, max(x)+r, max(y)+r


def intersects(a, b):
    return a[0] < b[2] and b[0] < a[2] and a[1] < b[3] and b[1] < a[3]


def sample(bounds):
    x, y, right, bottom = bounds
    step = max(right-x, bottom-y) / 96
    dy, dx = np.indices((math.ceil((bottom-y)/step), math.ceil((right-x)/step)))
    return x+(dx+.5)*step, y+(dy+.5)*step, step


def visible(s, tiles, x, y, step):
    # 四边屋面按对角线分片恢复 UV。转角屋和院场的 UV 在整个地块内为仿射变换。
    p = points(s)
    uv = list(zip(s['roofUV'][::2], s['roofUV'][1::2]))
    result = np.zeros(x.shape, bool)
    tile = tiles[s['roof']-1]
    for j in range(1, len(p)-1):
        a, b = p[0]
        u, v = p[j][0]-a, p[j][1]-b
        m, n = p[j+1][0]-a, p[j+1][1]-b
        det = u*n-v*m
        if abs(det) < 1e-7:
            continue
        l = (n*(x-a)-m*(y-b))/det
        r = (u*(y-b)-v*(x-a))/det
        i, k = [np.clip((96*((1-l-r)*uv[0][d]+l*uv[j][d]+r*uv[j+1][d])).astype(int), 0, 95)
                for d in (0, 1)]
        result |= (l >= 0) & (r >= 0) & (l+r <= 1) & tile[k, i]
    if len(p) > 4:
        mask = Image.new('1', x.shape[::-1])
        ImageDraw.Draw(mask).polygon([((a-x[0, 0])/step, (b-y[0, 0])/step) for a, b in p], fill=1)
        result &= np.asarray(mask)
    return result


def overlaps(city, tiles):
    roofs, roads = [], []
    for s in city['shapes']:
        if s.get('concealed'):
            continue
        p = points(s)
        if s.get('roof'):
            roofs.append((s, box(p)))
        if s['kind'] in ('road', 'lane'):
            radius = s['width']/2
            roads.extend((s['id'], a, b, radius, box((a, b), radius)) for a, b in zip(p, p[1:]))
    for i, (s, bounds) in enumerate(roofs):
        for other, area in roofs[:i]:
            if not intersects(bounds, area):
                continue
            keys = (s['id'], other['id'])
            if city['id'] == 'nvp-central-c1' and any(
                    base in keys and any(k == part or k.startswith(part+'-') for k in keys)
                    for base, part in COMPONENTS):
                continue
            small, large = sorted([(s, bounds), (other, area)], key=lambda v:
                                  (v[1][2]-v[1][0])*(v[1][3]-v[1][1]))
            grid = sample(small[1])
            ink = visible(small[0], tiles, *grid)
            ratio = (ink & visible(large[0], tiles, *grid)).sum()/max(1, ink.sum())
            if ratio > .01:
                yield (*keys, '建筑重叠' if ratio > .03 else '建筑边沿', ratio)
        # 允许道路从城门、桥梁与栈桥通过。尽端接在门槛边时单独列出。
        if s['roof'] in PASSAGES or s['kind'] in ('field', 'quay'):
            continue
        coverage = {}
        for key, (a, b), (u, v), radius, area in roads:
            if not intersects(bounds, area):
                continue
            if not coverage:
                x, y, step = sample(bounds)
                ink = visible(s, tiles, x, y, step)
            dx, dy = u-a, v-b
            t = np.clip(((x-a)*dx + (y-b)*dy)/max(dx*dx+dy*dy, .0001), 0, 1)
            d = (x-a-t*dx)**2 + (y-b-t*dy)**2
            if key not in coverage:
                coverage[key] = [np.zeros_like(ink), False]
            coverage[key][0] |= ink & (d < radius**2)
            coverage[key][1] |= bool(np.any(ink & (d < max(.65*step, .2*radius)**2)))
        for key, (hit, centre) in coverage.items():
            ratio = hit.sum()/max(1, ink.sum())
            if ratio > .01:
                yield (s['id'], key, '压住道路' if centre or ratio > .08 else '接触路缘', ratio)


def main(path):
    with Image.open(SHEET) as sheet:
        mask = np.asarray(sheet.convert('RGBA').getchannel('A')) > 0
    tiles = mask.reshape(-1, 96, 8, 96).transpose(0, 2, 1, 3).reshape(-1, 96, 96)
    cities = json.loads(path.read_text())['cities']
    errors = edges = 0
    for city in cities:
        for a, b, kind, ratio in overlaps(city, tiles):
            print(f"{city['name']} {kind} {ratio:.1%}  {a} / {b}")
            if kind in ('压住道路', '建筑重叠'):
                errors += 1
            else:
                edges += 1
    print(f"共核对 {len(cities)} 城，{errors} 处疑似遮挡，{edges} 处边沿接触。")
    return int(errors > 0)


if __name__ == '__main__':
    sys.exit(main(Path(sys.argv[1]) if len(sys.argv) > 1 else ATLAS))

"""将独立城图的裁纸边换成接入总图的山脚、林缘及田界。"""

from math import ceil, hypot, pi, sin
from random import Random
import re

from 城郊河网 import BRANCHES


def _points(path):
    # 单城地形均为 M … [L …] Z 折线，布兰诺南岸有小数坐标。
    return [(float(x), float(y)) for x, y in re.findall(r'(-?[\d.]+),(-?[\d.]+)', path)]


def _edge(a, b):
    for axis, extent in ((0, 1000), (1, 660)):
        if a[axis] == b[axis] and a[axis] in (0, extent):
            return axis, a[axis]


def _shorelines(plan):
    """记录每侧的河口和临海陆段，给伸出图框的陆地留下退岸距离。"""
    ocean = plan['land'][0]['type'] == 'water'
    shores = {}
    for item in plan['land'][1:]:
        kind = item.get('material', item['type'])
        if kind not in ('water', 'ice') and not (ocean and kind == 'ground'):
            continue
        ring = _points(item['d'])
        for a, b in zip(ring, ring[1:] + ring[:1]):
            side = _edge(a, b)
            if not side:
                continue
            low, high = sorted((a[1-side[0]], b[1-side[0]]))
            shores.setdefault(side, []).append((kind, low, high))
    return shores


def _margin(key, side, t, shores):
    limit = 136
    intervals = [row[1:] for row in shores.get(side, ()) if row[0] == 'ground']
    if intervals and not any(lo <= t <= hi for lo, hi in intervals):
        return 0
    for kind, low, high in shores.get(side, ()):
        if kind == 'ground':
            # 一整边陆地没有海岸限制。岛屿的两只岬角可分占同一侧。
            if low <= t <= high:
                if low > 0:
                    limit = min(limit, (t-low)*.7)
                if high < (660 if side[0] == 0 else 1000):
                    limit = min(limit, (high-t)*.7)
        else:
            limit = min(limit, .65*max(low-t, t-high))
    # 分汊沿东岸或北岸掠过时，最窄处未必在原图的河口上。
    branch = BRANCHES.get(key, [])
    x, y = (side[1], t) if side[0] == 0 else (t, side[1])
    inside = False
    for a, b in zip(branch, branch[1:] + branch[:1]):
        dx, dy = b[0]-a[0], b[1]-a[1]
        u = max(0, min(1, ((x-a[0])*dx + (y-a[1])*dy)/(dx*dx + dy*dy)))
        limit = min(limit, .67*hypot(x-a[0]-u*dx, y-a[1]-u*dy))
        if (a[1] > y) != (b[1] > y) and x < a[0] + (y-a[1])*dx/dy:
            inside = not inside
    if inside:
        return 0
    # 扎克罗南湾贴着岬角向东折返。
    if key == 'isles-c4' and side == (1, 660) and t > 677:
        limit = min(limit, .23*(t-677))
    return limit


def _rim(a, b, side, kind, key, shores, rng):
    axis, value = side
    start, end = a[1-axis], b[1-axis]
    span = abs(end-start)
    step = {'forest': 36, 'rock': 65, 'chalk': 65, 'wet': 47, 'field': 74}.get(kind, 82)
    segments = max(4, ceil(span/step))
    depth = min(117, span*rng.uniform(.33, .66))
    phase = rng.random()*2*pi
    for i in range(1, segments):
        u = (i + rng.uniform(-.2, .2))/segments
        t = start + u*(end-start)
        # 整段先向外收成坡脚，再随地形起伏。河口边上的泥滩向内收口。
        height = depth*sin(pi*u)**.66*(.88 + .18*sin(3*pi*u + phase) + rng.uniform(-.16, .16))
        margin = _margin(key, side, t, shores)
        if margin <= 0:
            height = -min(31, height*.31)*(.7 + .3*sin(pi*u))
        else:
            height = min(height, margin*rng.uniform(.77, 1))
        z = value + (height if value else -height)
        yield (z, t) if axis == 0 else (t, z)


def extend_land(plan, land):
    """只替换临边地形的直线段。城内坐标、地层次序和独立城图均保持原值。"""
    result = list(land)
    shores = _shorelines(plan)
    key = plan['cityId'].removeprefix('nvp-')
    for index, item in enumerate(land[1:], 1):
        kind = item.get('material', item['type'])
        if kind in ('water', 'ice', 'sea'):
            continue
        ring = _points(item['d'])
        pairs = list(zip(ring, ring[1:] + ring[:1]))
        sides = [_edge(a, b) for a, b in pairs]
        if not any(sides):
            continue
        rng = Random(f"{plan['cityId']}-{index}-{kind}")
        outline = []
        for i, (a, b) in enumerate(pairs):
            # 两条连续的裁切边共用一个直角，绕过它直接连接相邻地形。
            if not (sides[i-1] and sides[i]):
                outline.append(a)
            if sides[i]:
                outline.extend(_rim(a, b, sides[i], kind, key, shores, rng))
        path = 'M' + ' '.join(f'{round(x, 1):g},{round(y, 1):g}' for x, y in outline) + 'Z'
        result[index] = dict(item, d=path)
    return result

"""在城市原有米制坐标内，给贯穿屋面的街段留出通行空间。"""
from collections import defaultdict
from heapq import heappop, heappush
from math import dist, hypot

# 门、泊埠、桥闸、船台和通廊仍可与路径相接。
PASSAGES = {8, 16, 24, 32, 40, 48, 56, 64, 72, 89, 90, 91, 92, 99, 106, 107, 108, 109, 112}


def _points(shape):
    p = shape['points']
    return list(zip(p[::2], p[1::2]))


class _Eaves:
    """以前檐为横轴的局部包围盒。屋面图格边缘有约 4% 的透明留白。"""
    def __init__(self, shape):
        pts = _points(shape)
        x, y = pts[0]
        dx, dy = pts[1][0] - x, pts[1][1] - y
        length = hypot(dx, dy)
        self.u, self.v = dx / length, dy / length
        self.x = self.y = 0
        xs, ys = zip(*(self.local(p) for p in pts))
        self.x, self.y = self.world((min(xs)+max(xs))/2, (min(ys)+max(ys))/2)
        self.w, self.h = (max(xs)-min(xs))*.47, (max(ys)-min(ys))*.47
        self.reach = hypot(self.w, self.h)

    def local(self, p):
        x, y = p[0]-self.x, p[1]-self.y
        return x*self.u+y*self.v, y*self.u-x*self.v

    def world(self, x, y):
        return self.x+x*self.u-y*self.v, self.y+x*self.v+y*self.u

    def intersects(self, a, b, pad):
        # 线段与两对平行檐边的参数区间同时相交时才需要绕行。
        if not (min(a[0],b[0])-self.reach-2*pad <= self.x <= max(a[0],b[0])+self.reach+2*pad
                and min(a[1],b[1])-self.reach-2*pad <= self.y <= max(a[1],b[1])+self.reach+2*pad):
            return False
        lo, hi = 0, 1
        for x, y, radius in zip(self.local(a), self.local(b), (self.w+pad, self.h+pad)):
            if max(x,y) <= -radius or min(x,y) >= radius:
                return False
            if abs(x-y) > .0001:
                t, u = (-radius-x)/(y-x), (radius-x)/(y-x)
                lo, hi = max(lo,min(t,u)), min(hi,max(t,u))
                if hi <= lo:
                    return False
        return True

    def exits(self, pad, p=None):
        w, h = self.w+pad+.2, self.h+pad+.2
        for sign in (-1, 1):
            yield self.world(sign*w, -h)
            yield self.world(sign*w, h)
            if p is not None:
                x,y = self.local(p)
                yield self.world(sign*w, min(h, max(-h,y)))
                yield self.world(min(w, max(-w,x)), sign*h)


def _clear_node(p, neighbors, pad, roofs):
    """相同顶点的主街和支巷共用一个新路口。落在屋内的尽端退到临街屋檐。"""
    if len(neighbors)==1:
        # 支巷端点已接在外墙时保持原位置。若终点埋在建筑内，沿来路回退到檐边，
        # 不横移至建筑的另一面，也不把后方的门前空地留成断路。
        hit = [r for r in roofs if r.intersects(p,p,pad)]
        if not any(r.intersects(p,p,0) for r in hit):
            return p
        a = neighbors[0]
        if not any(r.intersects(a,a,pad) for r in hit):
            lo,hi = a,p
            for _ in range(16):
                mid = ((lo[0]+hi[0])/2,(lo[1]+hi[1])/2)
                if any(r.intersects(mid,mid,pad) for r in hit):
                    hi = mid
                else:
                    lo = mid
            return lo
    hit = [r for r in roofs if r.intersects(p,p,pad)]
    if not hit:
        return p
    choices = [q for r in hit for q in r.exits(pad,p)
               if not any(o.intersects(q,q,pad) for o in roofs)]
    if not choices:
        return p
    def cost(q):
        return .55*dist(p,q) + sum(dist(q,n) for n in neighbors)/len(neighbors)
    return min(choices, key=cost)


def _bypass(a, b, pad, roofs):
    """只为受阻的一段查找沿檐的最短折线，最多尝试三圈相邻建筑。"""
    obstacles = [r for r in roofs if r.intersects(a,b,pad)
                 and not r.intersects(a,a,pad) and not r.intersects(b,b,pad)]
    if not obstacles:
        return [b]
    for _ in range(3):
        corners = [p for r in obstacles for p in r.exits(pad)]
        # 使用局部可视图，不改变长街其余各段。
        pending = [(0, a, [])]
        seen = set()
        while pending:
            length, at, path = heappop(pending)
            if at in seen:
                continue
            seen.add(at)
            if at == b:
                break
            for next_pt in [b, *corners]:
                if next_pt not in seen and not any(r.intersects(at,next_pt,pad) for r in obstacles):
                    heappush(pending,(length+dist(at,next_pt), next_pt, [*path,next_pt]))
        else:
            break
        # 绕行不得再切入另一栋屋宅。过度绕远的街段交回原图。
        if length > 1.8*dist(a,b)+4*pad:
            break
        more = [r for r in roofs if r not in obstacles and not r.intersects(a,a,pad) and not r.intersects(b,b,pad)
                and any(r.intersects(p,q,pad) for p,q in zip([a,*path], path))]
        if not more:
            return path
        obstacles.extend(more)
    return [b]


def reroute(city):
    if city['id']=='nvp-crown-c2':
        return
    roads, roofs, portals, entry = [], [], [], set()
    junctions = defaultdict(list)
    clearance = defaultdict(float)
    for s in city['shapes']:
        if s.get('concealed'):
            continue
        if s['kind'] in ('road','lane'):
            pts = _points(s)
            pad = s.get('width',1)*.51
            roads.append((s,pts,pad))
            for a,b in zip(pts,pts[1:]):
                junctions[a].append(b)
                junctions[b].append(a)
                for p in (a,b):
                    clearance[p] = max(clearance[p],pad)
        elif s.get('roof') and s['kind'] in ('building','landmark'):
            (portals if s['roof'] in PASSAGES else roofs).append(_Eaves(s))
        elif s['kind']=='bridge':
            entry.update(_points(s))
    # 只移动被房屋遮住的路口；桥头及门洞锚点保留原坐标。
    nodes = {}
    for p, neighbors in junctions.items():
        if p in entry or any(r.intersects(p,p,0) for r in portals):
            nodes[p] = p
        else:
            nodes[p] = _clear_node(p,neighbors,clearance[p],roofs)
    # 北台枢纽位于西院四翼之间。保留出入院门的支巷，把共用路口移到东翼外。
    if (city['id']=='nvp-central-c1' and (-2879,-4704) in nodes
            and any(s['id']=='west-palais-halls' and not s.get('concealed') for s in city['shapes'])):
        nodes[-2879,-4704] = (-2730,-4704)
    movable = {q for p,q in nodes.items() if p!=q and len(junctions[p])==2}
    for road, pts, pad in roads:
        line = [nodes[pts[0]]]
        for i,p in enumerate(pts[1:],1):
            # 屋内连续的折点不构成路口。保留两端，用一次贴檐绕行取代穿过整片商场的旧线。
            if i < len(pts)-1 and len(junctions[p])==2 and nodes[p]!=p and any(
                    r.intersects(p,p,0) and any(r.intersects(q,q,0) for q in junctions[p])
                    for r in roofs):
                continue
            q = nodes[p]
            if dist(line[-1],q) > .1:
                for tip in _bypass(line[-1], q, pad, roofs):
                    # 屋角恰在原折点后方时，省去来回折返的短段。共用路口保持连接。
                    if len(line)>1 and line[-1] in movable:
                        a,b = line[-2:]
                        if dist(a,tip) < max(dist(a,b),dist(b,tip)) and not any(
                                r.intersects(a,tip,pad) for r in roofs):
                            line.pop()
                    line.append(tip)
        if line != pts and len(line)>1:
            road['points'] = [round(n,2) for p in line for n in p]

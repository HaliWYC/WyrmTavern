"""以九国坐标底稿复绘无字画芯。运行 python3 绘制地理画芯.py（Pillow、NumPy、contourpy）。"""
import json
import math
import random
import re
from pathlib import Path

from 城图衔接 import surveyed_world

import contourpy
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
DATA, _ = surveyed_world()
GEO = DATA["geography"]
W, H = DATA["coordinateSystem"]["width"], DATA["coordinateSystem"]["height"]
S = 4
SIZE = (W * S, H * S)
rng = random.Random(83127)
noise_rng = np.random.default_rng(83127)
Y, X = np.mgrid[:H, :W].astype("f")
RESAMPLE = Image.Resampling


def paths(svg):
    for group in re.split("[Mm]", svg)[1:]:
        yield [(float(a), float(b)) for a, b in re.findall(r"(-?[\d.]+),(-?[\d.]+)", group)]


def coordinates(points, scale=S):
    return [(round(x * scale), round(y * scale)) for x, y in points]


def shape_mask(items, width=W, height=H, scale=1):
    im = Image.new("L", (width, height))
    pen = ImageDraw.Draw(im)
    for svg in items:
        for part in paths(svg):
            pen.polygon(coordinates(part, scale), fill=255)
    return im


def field(step):
    w, h = math.ceil(W / step) + 1, math.ceil(H / step) + 1
    grid = Image.fromarray(noise_rng.integers(0, 256, (h, w), dtype=np.uint8))
    return (np.asarray(grid.resize((W, H), RESAMPLE.BICUBIC), dtype="f") / 127.5 - 1)


def soft(mask, blur=10):
    return np.asarray(mask.filter(ImageFilter.GaussianBlur(blur)), dtype="f") / 255


def blend(base, tint, weight):
    weight = np.clip(weight, 0, 1)[..., None]
    return base * (1 - weight) + np.array(tint) * weight


def rgb(arr):
    return Image.fromarray(np.uint8(np.clip(arr, 0, 255))).resize(SIZE, RESAMPLE.BICUBIC)


def sample(grid, x, y):
    return grid[min(max(round(y), 0), H - 1), min(max(round(x), 0), W - 1)]


def distance_to_land(mask):
    d = np.where(np.asarray(mask) != 0, 0.0, 1e4).astype("f")
    xs = np.arange(W, dtype="f")
    for rows, step in ((range(1, H), 1), (range(H - 2, -1, -1), -1)):
        for j in rows:
            prev = d[j - step]
            v = np.minimum(d[j], prev + 1)
            v[1:] = np.minimum(v[1:], prev[:-1] + 1.414)
            v[:-1] = np.minimum(v[:-1], prev[1:] + 1.414)
            v = xs + np.minimum.accumulate(v - xs)
            d[j] = (xs + np.minimum.accumulate(v[::-1] - xs))[::-1]
    return d


# 远景仅保留纸面、水深与地貌底色。林冠、田畴和山脊均由分级几何层绘制。
def stroke(pen, pts, color, w=0.35):
    pen.line(coordinates(pts), fill=color, width=max(1, round(w*S)), joint="curve")


def poly(pen, pts, color):
    pen.polygon(coordinates(pts), fill=color)


def lerp(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)


def wobble(color, spread):
    amount = rng.uniform(-spread, spread)
    return tuple(min(255, max(0, round(v + amount))) for v in color)


def path_samples(points, spacing):
    points = np.array(points)
    d = np.r_[0, np.cumsum(np.hypot(*np.diff(points, axis=0).T))]
    ts = np.arange(0, d[-1], spacing)
    return list(zip(np.interp(ts, d, points[:,0]), np.interp(ts, d, points[:,1])))


coasts = [GEO["mainland"]["path"]] + [i["path"] for i in GEO["islands"]]
landmask = shape_mask(coasts)
lakemask = shape_mask([lake["path"] for lake in GEO["inlandWaters"]])
dry = np.asarray(landmask).astype(bool) & ~np.asarray(lakemask).astype(bool)
city_clear = np.ones_like(X)
zone = {}
for nation in DATA["kingdoms"]:
    name = nation["id"].split("-")[-1]
    region_paths = [r["areaPath"] for r in nation["regions"]]
    zone[name] = soft(shape_mask(region_paths), 18)
    for i, r in enumerate(nation["regions"], 1):
        zone[name + str(i)] = soft(shape_mask([r["areaPath"]]), 10)
    for city in nation["cities"]:
        x, y = city["point"]
        city_clear = np.minimum(city_clear, np.clip((np.hypot(X-x, Y-y) - 3) / 8, 0, 1))

broad, patch, blot, grain = [field(k) for k in (80, 28, 8, 2.7)]
# A cross-border vegetation / relief field, with small irregular clearings.
pine = np.clip(zone["crown3"]*.90 + zone["crags2"]*.12, 0, 1)
wood = np.clip(zone["green"]*.98 + zone["green1"]*.18 + zone["tide4"]*.38 +
               zone["crags2"]*.28 + zone["isles4"]*.7 + zone["central4"]*.30 +
               zone["crown4"]*.23 + zone["gorge3"]*.15 + zone["lakes4"]*.27, 0, 1)
wood *= np.clip(.48 + 1.08*patch + .76*blot, .02, 1)
forest = np.maximum(wood, pine * (.78 + .2*blot))
snow = np.clip(zone["crown1"] + zone["crown2"]*.68 + zone["crags1"]*.16, 0, 1)
paper = np.broadcast_to((222,205,162), (H,W,3)).astype("f")
for tint, mask in [
    ((218,192,141), zone["central"]*.58), ((215,181,134), zone["crags"]*.52),
    ((164,160,122), zone["crags1"]*.66), ((200,149,102), zone["mesa"]*.88),
    ((183,115,83), zone["mesa1"]*.54), ((206,167,117), zone["gorge"]*.55),
    ((187,131,99), zone["gorge2"]*.72), ((177,180,134), zone["lakes"]*.72),
    ((187,191,155), zone["tide"]*.4), ((151,164,126), zone["green"]*.76),
    ((106,139,113), forest*.75), ((182,190,169), zone["crown"]*.74),
    ((224,228,211), snow), ((229,206,151), zone["isles"]*.59)]:
    paper = blend(paper, tint, mask)
texture = 9*broad + 5*patch + 3*blot + 1.5*grain
# The wash follows folded relief and small eroded valleys under the copperplate
# marks. Source river beds lower the neighbouring slopes continuously.
riverbeds = Image.new("L",(W,H))
riverpen=ImageDraw.Draw(riverbeds)
for water in GEO["watercourses"]:
    for points in paths(water["path"]):
        riverpen.line(coordinates(points,1),fill=255,width=3)
river_dist=distance_to_land(riverbeds)
altitude = (17 + 12*broad + 13*patch + 3.5*blot)
fold = np.abs(np.sin(X*.021+Y*.089+2.5*broad+1.3*patch+.38*blot))
mountain_wash = zone["crags"] + zone["crown1"] + zone["gorge"]*.48 + zone["green"]*.38
spine = np.clip(mountain_wash,0,1)
altitude += (49*fold + 19*patch)*spine + (28*np.abs(np.sin(.041*X+.046*Y+patch*2.7)))*zone["mesa"]
altitude *= .18+.82*(1-np.exp(-river_dist/15))
dy,dx=np.gradient(altitude)
relief=np.clip(1.8*dx+2.5*dy,-18,17)
# Patches of exposed limestone and reflected slope light belong to the wash;
# the line map remains readable even as the city detail progressively fades in.
paper = paper + ((relief + 2.8*blot)*(.50+.65*spine))[...,None]*np.array([1.0,.92,.74])
terrain = rgb(paper + texture[...,None])
land_pen = ImageDraw.Draw(terrain)
coast_d = distance_to_land(landmask)
sea = np.broadcast_to((132,161,157), (H,W,3)).astype("f")
sea = blend(sea, (185,197,174), .80*np.exp(-coast_d/27))
sea = blend(sea, (88,122,130), .68*np.clip((coast_d-25)/110,0,1))
ocean = rgb(sea + (5*broad+2.8*patch+2*blot+grain)[...,None])
sea_pen = ImageDraw.Draw(ocean)
# 城外近景沿用同一幅地貌底色，树冠、山脊与水纹留到运行时分级绘制。
plain = ocean.copy()
plain.paste(terrain, (0, 0), shape_mask(coasts, *SIZE, scale=S))
plain.save(HERE.parents[2]/"Assets/Art/UI/Map/HumanRealmsTerrainPaper.png",compress_level=5)
del plain

# Faint soundings and uneven copperplate shore echoes sit outside the exact coast.
cg = contourpy.contour_generator(z=coast_d + .26*blot*np.minimum(coast_d,8)/8, line_type="Separate")
for level, color, width in [(6.6,(138,160,145),.25),(10.8,(160,177,157),.27),
                            (17,(150,170,155),.23)]:
    for contour in cg.lines(level):
        if len(contour)>6:
            stroke(sea_pen, contour, color, width)
for _ in range(5100):
    x,y = rng.uniform(0,W),rng.uniform(0,H)
    dd = sample(coast_d,x,y)
    if dd<8 or rng.random()>.50+.23*sample(patch,x,y):
        continue
    length = rng.uniform(2.0,11.5)
    base = wobble((134,158,147) if dd<35 else (108,139,138),4)
    stroke(sea_pen,[(x,y),(x+length*.27,y+.23),(x+length*.72,y-.14),(x+length,y)],base,.30)
    if rng.random()<.36:
        stroke(sea_pen,[(x+length*.56,y+.9),(x+length*1.25,y+.9)],base,.24)


def free(x,y):
    return sample(dry,x,y) and rng.random()<sample(city_clear,x,y)


suitability = (zone["central"]*.88+zone["tide1"]*.6+zone["lakes3"]*.72+
                   zone["crags3"]*.32+zone["mesa3"]*.2)


def strata(x, y, size, color, elevation):
    """An outcropping with a broken upper rim and a striated escarpment."""
    w,h=size,elevation
    v=[-.08,.14,.18,.24,.35,.39,.60,.72,.77,.94,1.0]
    top = [(x+(i-.5)*w, y+rng.uniform(-.17,.17)*h-math.sin(i*math.pi)*h*.28) for i in v]
    bottom = [(a+rng.uniform(-.08,.08)*h,b+h*(.40+.60*math.sin(i*math.pi))) for (a,b),i in zip(top,v)]
    poly(land_pen,top+bottom[::-1],wobble(color,5))
    stroke(land_pen,top,wobble(tuple(c-29 for c in color),5),.48)
    stroke(land_pen,[(a,b-.55) for a,b in top[1:-1]],wobble(tuple(c+21 for c in color),3),.37)
    for i in range(1,len(top)-1):
        a,b = top[i], bottom[i]
        stroke(land_pen,[a,lerp(a,b,.5),(b[0]-.16*h,b[1]+.12*h)],
               wobble(tuple(c-21 for c in color),6),.26)
    stroke(land_pen,bottom[2:-2],wobble(tuple(c-14 for c in color),5),.27)


# Fragmentary contour strokes only appear on steeper inclines; clipping them
# by slope leaves open paper room between the ridges and along the floodplain.
relief_lines=contourpy.contour_generator(z=altitude,line_type="Separate")
for elevation in (31,40,49,59,70,82):
    for line in relief_lines.lines(elevation):
        if len(line)<18:continue
        for off in range(rng.randint(0,12),len(line)-5,rng.randint(19,36)):
            seg=line[off:off+rng.randint(5,18)]
            x,y=seg[len(seg)//2]
            if not sample(dry,x,y) or sample(river_dist,x,y)<3.8 or not free(x,y):continue
            intensity=sample(spine,x,y) + sample(zone["mesa"],x,y)*.62
            if rng.random()>intensity*.65:continue
            col=tuple(int(c) for c in paper[round(y),round(x)])
            stroke(land_pen,seg,tuple(max(0,c-21) for c in col),.33)
            if len(seg)>6:
                stroke(land_pen,[(p[0]-.25,p[1]-.50) for p in seg[1:-2]],
                       tuple(min(255,c+15) for c in col),.27)

# Sparse background hill contours in broad valley and island interiors.
hill_weight = zone["crags"]*.85 + zone["central4"]*.82 + zone["tide4"]*.9 + zone["isles"]*.75 + zone["lakes4"]*.65 + zone["green"]*.68
for _ in range(5200):
    x,y=rng.uniform(0,W),rng.uniform(0,H)
    if not free(x,y) or rng.random()>sample(hill_weight,x,y)*.38:continue
    w,h=rng.uniform(3,12),rng.uniform(.8,4.5)
    arc=[(x-w*.6,y),(x-w*.26,y-h*.54),(x-w*.07,y-h*.91),
         (x+w*.08,y-h),(x+w*.27,y-h*.52),(x+w*.56,y-h*.17)]
    col=wobble((153,149,119),11)
    stroke(land_pen,arc,col,.35)
    stroke(land_pen,[(x+w*.08,y-h*.74),(x+.24*w,y-.17*h),(x+.38*w,y)],col,.24)

# Sweep mesa cliff bands across the arid northwest. Long near-parallel lines on
# the southern fans follow wind-shaped slopes and gradually disappear at springs.
for _ in range(6800):
    x,y=rng.uniform(0,W),rng.uniform(0,H)
    if not free(x,y):continue
    if rng.random()<sample(zone["mesa1"],x,y)*.52:
        strata(x,y,rng.uniform(6,21),(185,142,107),rng.uniform(1.4,6.2))
    elif rng.random()<sample(zone["mesa"],x,y)*.72:
        w=rng.uniform(5,17)
        s=[(x-w*.61,y+.18*w),(x-w*.3,y+.06*w),(x,y),(x+w*.25,y-.02*w),(x+w*.52,y-.10*w)]
        stroke(land_pen,s,wobble((167,133,100),10),.32)
        if rng.random()<.46:
            stroke(land_pen,[(a,b+.8) for a,b in s[1:-1]],(229,192,141),.46)

# The broken basalt rim and tilted lip have a recognisable open shape on the sheet.
def crater(cx,cy,rx,ry):
    ar = np.linspace(-.18,5.48,54)
    wall=[(cx+math.cos(t)*rx*(1+.048*math.sin(5*t)),
           cy+math.sin(t)*ry*(1+.068*math.cos(7*t))) for t in ar]
    low=[(x, y + (2.8+3.5*(i/len(wall))) * (1+.28*math.sin(i*.86))) for i,(x,y) in enumerate(wall)]
    poly(land_pen,wall+low[::-1],(157,113,89))
    stroke(land_pen,wall,(106,84,66),.65)
    for f in (.33,.66):
        stroke(land_pen,[lerp(a,b,f) for a,b in zip(wall,low)],(183,139,101),.44)
    for j in range(0,len(wall),2):
        x,y=wall[j]
        stroke(land_pen,[(x,y+.3),lerp(wall[j],low[j],.66)],(122,96,74),.36)
    for f in (.64,.8):
        stroke(land_pen,[(cx+(x-cx)*f,cy+(y-cy)*f+1) for x,y in wall[8:-4]],
               (172,131,97),.34)
# Long radial gullies cut the slopes below the broken crater. Ink the lee wall
# of each wash and leave sunlit ridges open, as in a shaded-relief engraving.
for k in range(112):
    ang = rng.uniform(0,2*math.pi)
    direction=np.array([math.cos(ang),math.sin(ang)*.68])
    normal=np.array([-direction[1],direction[0]])
    foot=np.array([185+19*math.cos(ang),74+8.8*math.sin(ang)])
    length=rng.uniform(4.3,29)*(1+.24*math.sin(ang*5))
    phase=rng.uniform(-1,1)
    gullies=[foot+direction*length*f+normal*(.65*math.sin(f*6+phase)+f*math.sin(ang*7)*2.5)
             for f in (0,.18,.38,.55,.73,1)]
    stroke(land_pen,gullies,wobble((154,114,86),10),.48)
    stroke(land_pen,[(a-.3,b-.55) for a,b in gullies[1:]],wobble((210,166,118),8),.40)
crater(185,73,19,9)

# The red canyon is cut into the banks of the designated transnational river.
main_pts=next(paths(GEO["watercourses"][0]["path"]))
gorge_banks=zone["gorge1"]+zone["gorge2"]
for i,(x,y) in enumerate(path_samples(main_pts,4.7)):
    if sample(gorge_banks,x,y)<.32:continue
    for side in (-1,1):
        if rng.random()<.22:continue
        off=rng.uniform(4.8,11.5)
        xx,yy=x+side*off*.46,y+side*off
        if free(xx,yy):
            strata(xx,yy,rng.uniform(9.0,21),(180,135,105),rng.uniform(2.0,5.5))
# Along the entrenched meanders, show the cliff ABOVE the bank: a light cap,
# scalloped face, then the talus. The varying setbacks keep each waterway clear.
centreline=np.array(path_samples(main_pts,2.5))
tangent=np.gradient(centreline,axis=0)
normal=np.stack([-tangent[:,1],tangent[:,0]],axis=1)
normal/=np.maximum(np.linalg.norm(normal,axis=1)[:,None],.0001)
for idx in range(8,len(centreline)-12,8):
    x,y=centreline[idx]
    if sample(gorge_banks,x,y)<.53:continue
    side=-1 if math.sin(idx*.058)>.18 else 1
    length=rng.randint(5,10)
    pts=centreline[idx:idx+length]
    vec=normal[idx:idx+length]*side
    setback=4.5+2.5*math.sin(idx*.08)
    bank=pts+vec*setback
    upper=bank+vec*(2.9+np.sin(np.arange(len(pts))*.86+idx)*.6)[:,None]
    if any(sample(city_clear,*point)<.6 for point in upper):continue
    poly(land_pen,[*upper,*bank[::-1]],wobble((176,122,90),7))
    stroke(land_pen,upper,(142,101,79),.51)
    stroke(land_pen,upper+vec*.65,(221,179,127),.51)
    stroke(land_pen,bank,(165,123,95),.37)
    for j in range(1,length-1):
        stroke(land_pen,[upper[j],lerp(upper[j],bank[j],.76)],(156,111,85),.29)
# Similar river terraces, coastal chalk and south-facing hillside terraces differ
# in both face colour and the width and depth of their parallel ledges.
for _ in range(7500):
    x,y=rng.uniform(0,W),rng.uniform(0,H)
    if not free(x,y):continue
    if rng.random()<sample(zone["gorge"],x,y)*.48:
        strata(x,y,rng.uniform(5,20),(189,151,118),rng.uniform(.8,3))
    elif rng.random()<sample(zone["crags3"],x,y)*.76:
        w=rng.uniform(3,10)
        for j in range(rng.randint(2,4)):
            pts=[(x-w*.7+j*.35,y+j),(x-w*.15,y-.8+j),(x+w*.32,y-.6+j),(x+w*.63-j*.33,y-1.2+j)]
            stroke(land_pen,pts,wobble((163,154,117),5),.37)
    elif rng.random()<sample(zone["tide2"],x,y)*.56:
        strata(x,y,rng.uniform(5,14),(207,196,159),rng.uniform(1.8,4.7))

# 记录真实分水线。两侧坡面和支脉以这套坐标生成。
ridges = []
for ridge in GEO["mountainRanges"]:
    for points in paths(ridge["path"]):
        ridges.append([int(ridge["id"]=="nvp-northridge"), [n for point in points for n in point]])
for spur in [[416,65,430,88,449,99,466,112], [553,61,570,86,611,102,631,128],
             [744,51,752,82,772,108], [837,29,810,49,800,73], [916,39,935,61,939,89]]:
    ridges.append([1,spur])

# Marsh tufts, ripple beds and gravel-rimmed wet meadows between the lake basins.
marsh = zone["lakes2"] + .36*zone["lakes1"] + .28*zone["tide3"]
for _ in range(14000):
    x,y=rng.uniform(0,W),rng.uniform(0,H)
    if not free(x,y) or rng.random()>sample(marsh,x,y)*.61:continue
    w=rng.uniform(1.4,4.2)
    stroke(land_pen,[(x-1.1*w,y+.35),(x,y+.32),(x+w,y+.15)],(155,163,131),.26)
    for j in range(rng.randint(3,7)):
        pos=x+rng.uniform(-.9,.9)*w
        ht=rng.uniform(.9,3.1)
        stroke(land_pen,[(pos,y),(pos+.11*ht,y-.64*ht),(pos+.37*ht,y-ht)],
               wobble((120,137,102),10),.39)

# 河网和湖岸始终由两端直接绘制为矢量。纸面只画旱地和海水，
# 避免近景出现一条实测岸线和一条放大后模糊的印刷岸线。
hi_mask=shape_mask(coasts,*SIZE,scale=S)
ocean.paste(terrain,(0,0),hi_mask)
del terrain, hi_mask
# Very fine irregular paper tooth remains continuous through land, water and ink.
result=np.asarray(ocean).copy()
for row in range(0,H*S,90):
    patch_out=result[row:row+90]
    fiber=noise_rng.normal(0,2.0,(*patch_out.shape[:2],1)).astype(np.int16)
    patch_out[:]=np.clip(patch_out.astype(np.int16)+fiber,0,255)
Image.fromarray(result).save(HERE/"无字地理画芯.webp",quality=90,method=5)
# 从实际的地貌场采样。每格 2.5 舆图单位，保留整条山脉的走向。
biome = np.full(dry.shape, 'p', dtype='<U1')
for kind, mask in [('f',suitability>.48),('h',hill_weight>.38),('d',zone['mesa']>.4),
                   ('r',zone['gorge']>.38),('c',zone['crags']>.42),('i',zone['isles']>.36),
                   ('w',wood>.17),('t',pine>.22),('m',marsh>.34),('s',snow>.21)]:
    biome[mask] = kind
biome[~dry] = '~'
biome[np.asarray(lakemask)>0] = '='
seeds = dict(cover=[''.join(row) for row in biome[np.arange(1, H, 2.5).astype(int)][:, np.arange(1,W,2.5).astype(int)]],
             ridges=ridges)
(HERE/'地形绘制/地貌分布.json').write_text(json.dumps(seeds,separators=(',',':'))+'\n',encoding='utf8')

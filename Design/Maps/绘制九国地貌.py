"""重绘九国总图的地貌插画。

在仓库根目录执行 python3 Design/Maps/绘制九国地貌.py。需要 NumPy 和 Pillow。
山脊、河流、地区与岛岸取自同目录的地理底稿。图形沿用九国总图的左上原点，
在城市近景中可对齐同一坐标。传入 --svg 文件名即可额外生成单个自包含 SVG 图层。
"""

import argparse
import base64
import json
import math
import random
import re
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


def paint_terrain(source):
    pixels_per_unit = 2
    (raster_width, raster_height) = (source['coordinateSystem']['width'] * pixels_per_unit,
        source['coordinateSystem']['height'] * pixels_per_unit)
    rng = random.Random(48636)
    geography = source['geography']
    # 城市内的微型水体由城市矢量图绘制，六座湖泽主湖按稳定编号定位。
    inland_waters = {body['id']: body for body in geography['inlandWaters'] if not body.get('cityId')}
    marsh_lakes = [inland_waters[f'lake-{index:02d}'] for index in range(2, 8)]
    watercourses = {body['id']: body for body in geography['watercourses']}
    ranges = {ridge['id']: ridge for ridge in geography['mountainRanges']}
    islands = {island['id']: island for island in geography['islands']}

    def rings(path):
        return [[tuple(map(float, pair)) for pair in re.findall('([-\\d.]+),([-\\d.]+)',
            part)] for part in path.split('M') if part.strip()]

    def pix(points):
        return [(round(x * pixels_per_unit), round(y * pixels_per_unit)) for (x, y) in points]

    def masks(paths):
        canvas = Image.new('L', (raster_width, raster_height))
        pen = ImageDraw.Draw(canvas)
        for path in paths:
            for ring in rings(path):
                if len(ring) > 2:
                    pen.polygon(pix(ring), fill=255)
        return canvas

    def dimensionless(canvas):
        return np.asarray(canvas, dtype=np.float32) / 255.0

    def smooth(canvas, dist):
        return dimensionless(canvas.filter(ImageFilter.GaussianBlur(pixels_per_unit * dist)))

    def stroke_mask(polys, radius):
        canvas = Image.new('L', (raster_width, raster_height))
        pen = ImageDraw.Draw(canvas)
        for points in polys:
            pen.line(pix(points), fill=255, width=round(radius * 2 * pixels_per_unit), joint='curve')
        return canvas

    land = masks([geography['mainland']['path']] + [o['path'] for o in islands.values()])
    wet = stroke_mask([rings(o['path'])[0] for o in watercourses.values()], 2.8)
    for o in inland_waters.values():
        ImageDraw.Draw(wet).polygon(pix(rings(o['path'])[0]), fill=255)
    paths = {r['id'].removeprefix('nvp-'): r['areaPath'] for k in source['kingdoms'] for r in k['regions']}

    def zone(ids, blur):
        return smooth(masks([paths[i] for i in ids.split()]), blur)

    (Y, X) = np.ogrid[:raster_height, :raster_width]
    Y = Y.astype(np.float32) / pixels_per_unit
    X = X.astype(np.float32) / pixels_per_unit
    texture_rng = np.random.default_rng(849)

    def noise(period):
        canvas = Image.fromarray(texture_rng.integers(0, 255, (int(680 / period) + 2,
            int(1000 / period) + 2), dtype=np.uint8))
        return dimensionless(canvas.resize((raster_width, raster_height), Image.Resampling.BICUBIC)) - 0.5

    broad_noise = noise(55)
    patch_noise = noise(21)
    grain_noise = noise(8)
    fine_noise = noise(2)

    def ell(x, y, rx, ry):
        return np.exp(-(((X - x) / rx) ** 2 + ((Y - y) / ry) ** 2)).astype(np.float32)

    def rgb(hexcode):
        return tuple(bytes.fromhex(hexcode.lstrip('#')))

    def tint(color, weight):
        nonlocal base
        weight = np.clip(weight, 0, 1)
        base += (np.asarray(rgb(color), np.float32) - base) * weight[..., None]
    base = np.empty((raster_height, raster_width, 3), np.float32)
    base[:] = rgb('d6c69b')
    plains = zone('central-d1 central-d2 central-d3 lakes-d3 tide-d1', 20)
    gorge = zone('gorge-d1 gorge-d2 gorge-d3', 21)
    dune = zone('mesa-d1 mesa-d2 mesa-d3', 20)
    crags = zone('crags-d1 crags-d2', 24)
    terraces = zone('crags-d3', 19)
    crown = zone('crown-d1 crown-d2', 22)
    pines = zone('crown-d3', 17)
    woods = zone('green-d1 green-d2 green-d3', 19)
    marsh = zone('lakes-d1 lakes-d2 tide-d3', 12)
    tide = zone('tide-d1 tide-d2 tide-d3 tide-d4 isles-d1 isles-d2 isles-d3 isles-d4', 11)
    lava = ell(194, 63, 91, 48) * 0.92 + ell(138, 12, 56, 48) * 0.53
    oasis = ell(259, 151, 59, 18) * 0.87 + ell(302, 130, 25, 13) * 0.5
    river_banks = smooth(wet, 6)
    ridgepts = rings(ranges['nvp-northridge']['path'])[0]
    ridge = smooth(stroke_mask([ridgepts], 15), 13)
    tint('b3bc84', plains * (0.77 + broad_noise * 0.32))
    tint('acb083', terraces * 0.78)
    tint('aaa285', crags * 0.64)
    tint('85897d', ridge * 0.48)
    tint('e4ad61', dune * (0.94 + patch_noise * 0.12))
    tint('786d69', lava * (0.88 + patch_noise * 0.24))
    tint('91ad78', oasis)
    tint('bf886b', gorge * (0.83 + broad_noise * 0.29))
    tint('b89671', zone('gorge-d3', 20) * 0.47)
    tint('b5c7b8', zone('crown-d4', 12) * 0.76)
    tint('8baa97', pines * (0.87 + patch_noise * 0.22))
    tint('d6e4e5', crown * (1 + patch_noise * 0.14))
    tint('86a992', marsh * (0.86 + patch_noise * 0.19))
    wet_lakes = masks([o['path'] for o in marsh_lakes])
    lake_shallows = smooth(wet_lakes, 5.8)
    tint('71a89a', np.minimum(1, lake_shallows * 1.9) * (0.98 + grain_noise * 0.12))
    tint('bebd9b', tide * 0.52)
    tint('749676', woods * (0.97 + patch_noise * 0.2))
    tint('c3c684', plains * river_banks * 0.69)
    # Fine sloping valley lines and irregular washes keep landforms continuous across borders.
    phase = X * 0.15 + Y * 0.21 + 4 * broad_noise + 2 * patch_noise
    engrave = np.maximum(0, np.cos(phase)) ** 14 * (0.42 * ridge + 0.13 * terraces + 0.15 * gorge) * (1 + 1.15 * patch_noise)
    tint('686852', engrave)
    lum = 15 * broad_noise + 10 * patch_noise + 6 * grain_noise + 2.5 * fine_noise
    base += lum[..., None]
    canvas = Image.fromarray(np.uint8(np.clip(base, 0, 255)))
    pen = ImageDraw.Draw(canvas)

    def polygon(points, color):
        pen.polygon(pix(points), fill=color)

    def line(points, color, width=1):
        pen.line(pix(points), fill=color, width=max(1, round(pixels_per_unit * width)), joint='curve')

    def color(c, change=0):
        return tuple((max(0, min(255, round(v + change))) for v in rgb(c)))

    def at(arr, x, y):
        return float(arr[min(raster_height - 1, max(0, int(y * pixels_per_unit))), min(raster_width - 1,
            max(0, int(x * pixels_per_unit)))])
    landarr = dimensionless(land)
    wetarr = dimensionless(wet)

    def dry(x, y):
        inside = 0 <= x < source['coordinateSystem']['width'] and 0 <= y < source['coordinateSystem']['height']
        return inside and at(landarr, x, y) > 0.65 and at(wetarr, x, y) < 0.25

    def offset(x, y, points, r):
        return [(x + u * r, y + v * r) for (u, v) in points]

    def peak(x, y, r, snow=False):
        """沿山脊绘制不对称的三面峰体，积雪覆盖峰顶与背光侧的上缘。"""
        aspect = rng.uniform(0.84, 1.24)

        def p(u, v):
            return (x + u * r * aspect, y + v * r)
        j = rng.uniform(-0.11, 0.11)
        ht = rng.uniform(0.82, 1.12)
        A = p(-0.97, 0.03)
        B = p(-0.52, -0.34)
        C = p(-0.39 + j, -0.28)
        T = p(j, -ht)
        E = p(0.23, -0.58)
        F = p(0.4, -0.47)
        K = p(0.93, 0.08)
        toe = p(0.16, 0.15)
        ledge = p(0.09, -0.56)
        left = p(-0.13, -0.34)
        shift = rng.uniform(-10, 9)
        slope = ['c4bc91', '9b977c', '79796a', '6c736c'] if not snow else ['f7f9ed', 'c0d1d0', '8da7af', '728c9a']
        polygon([A, B, C, T, E, F, K, toe, p(-0.4, 0.11)], color(slope[0], shift))
        polygon([T, E, F, K, toe, ledge], color(slope[2], shift))
        polygon([T, ledge, left, p(-0.3, 0.06), A, B, C], color(slope[1], shift))
        polygon([T, E, F, p(0.51, -0.23), p(0.29, -0.33), p(0.21, -0.29)], color(slope[1], shift))
        polygon([T, p(-0.04, -0.52), p(-0.22, -0.42), left, ledge], color(slope[0], min(3, shift)))
        line([A, B, C, T, E, F], color(slope[3], 7 + shift), 0.56)
        line([ledge, p(0.19, -0.25), toe], color(slope[3], 12 + shift), 0.6)
        if snow:
            polygon([C, T, E, p(0.29, -0.55), p(0.2, -0.51), p(0.14, -0.58), p(0.08, -0.48), p(0.055,
                -0.64), p(-0.04, -0.55), p(-0.12, -0.6), p(-0.17, -0.48), p(-0.21, -0.5)], '#fafbf4')
        else:
            for z in (0, 0.1, 0.2):
                line([p(0.36 + z, -0.47 + z), p(0.56 + z, -0.14 + z * 0.3)], color(slope[3], shift + 11), 0.48)

    def tree(x, y, r, pine):
        shift = rng.uniform(-12, 11)
        if pine:
            polygon(offset(x, y, [(-0.1, 0.11), (0.1, 0.11), (0.08, -0.43), (-0.03, -0.42)], r), '#675e45')
            outline = [(-0.48, -0.1), (-0.23, -0.38), (-0.34, -0.36), (-0.13, -0.64), (-0.24, -0.61),
                (-0.02, -1.13), (0.22, -0.62), (0.14, -0.64), (0.36, -0.38), (0.25, -0.4), (0.48, -0.12),
                (0.12, -0.07)]
            polygon(offset(x, y, outline, r), color('416653', shift))
            polygon(offset(x, y, [(-0.02, -1.13), (-0.04, -0.64), (-0.14, -0.37), (-0.11, -0.39), (-0.21,
                -0.19), (-0.48, -0.1), (-0.23, -0.38), (-0.34, -0.36), (-0.13, -0.64), (-0.24, -0.61)], r),
                color('77917a', shift))
        else:
            line(offset(x, y, [(0, 0.04), (-0.03, -0.44)], r), color('6d6248', shift), 0.86)
            points = [(-0.5, -0.19), (-0.62, -0.38), (-0.56, -0.56), (-0.41, -0.6), (-0.4, -0.76), (-0.19,
                -0.88), (0, -0.85), (0.12, -0.98), (0.34, -0.93), (0.42, -0.78), (0.53, -0.69), (0.5, -0.6),
                (0.64, -0.46), (0.58, -0.26), (0.4, -0.18), (0.25, -0.24), (0.12, -0.15), (-0.03, -0.21),
                (-0.2, -0.13)]
            polygon(offset(x, y, points, r), color('42694f', shift))
            polygon(offset(x, y, [(-0.5, -0.23), (-0.58, -0.41), (-0.5, -0.54), (-0.35, -0.57), (-0.36,
                -0.7), (-0.15, -0.84), (0, -0.79), (0.14, -0.92), (0.34, -0.85), (0.34, -0.7), (0.21, -0.62),
                (0.26, -0.52), (0.1, -0.56), (-0.01, -0.43), (-0.16, -0.46), (-0.21, -0.31), (-0.38, -0.36)],
                r), color('86a06a', shift))

    def dune_mark(x, y, w):
        h = w * rng.uniform(0.21, 0.37)
        ang = rng.uniform(-0.33, -0.12)

        def p(u, v):
            return (x + u * w, y + u * w * ang + v * h)
        outer = [p(-0.98, 0.4), p(-0.74, 0.02), p(-0.33, -0.3), p(0.04, -0.55), p(0.34, -0.49), p(0.65,
            -0.23), p(1, 0.23)]
        polygon(outer + [p(0.52, -0.09), p(0.14, -0.12), p(-0.33, 0.07)], color('c18b4e', rng.uniform(-7, 6)))
        line(outer[:6], color('fee1a0', rng.uniform(-7, 5)), 1.5)
        line([p(-0.8, 0.49), p(-0.48, 0.27), p(-0.2, 0.24)], '#d49a59', 0.7)

    def mesa(x, y, r):
        p = lambda a, b: (x + a * r, y + b * r)
        shift = rng.uniform(-12, 9)
        top = [p(-1, -0.12), p(-0.78, -0.39), p(-0.52, -0.38), p(-0.4, -0.47), p(0.43, -0.47), p(0.54,
            -0.37), p(0.71, -0.35), p(0.95, -0.1)]
        polygon(top + [p(0.91, 0.07), p(0.25, 0.18), p(-0.8, 0.08)], color('695e5b', shift))
        polygon([p(-0.91, -0.16), p(-0.53, -0.36), p(-0.4, -0.42), p(0.43, -0.43), p(0.61, -0.34), p(0.36,
            -0.26), p(-0.19, -0.19)], color('a69a84', shift))
        line([p(-0.77, -0.12), p(-0.37, -0.17), p(0.02, -0.15), p(0.44, -0.23)], color('c4a781', shift), 0.64)
        for a in [-0.57, -0.29, 0.22, 0.55]:
            line([p(a, -0.16), p(a - 0.05, 0.05)], color('514c4d', shift), 0.65)

    def field(x, y, r):
        a = rng.uniform(-0.5, 0.2)
        b = rng.uniform(0.37, 0.65)
        h = rng.uniform(0.48, 0.8)
        q = rng.choice(['c1b87a', 'c7bd82', 'b9b786', 'd0bc7c', 'aab282', 'c9ae72', 'b1ab74'])

        def p(u, v):
            return (x + (u + v * b) * r, y + (a * u + v) * r)
        polygon([p(-1, -h), p(0.15, -h), p(0.27, -0.12), p(0.18, 0.42), p(-0.85, 0.6)], color(q))
        for n in range(1, 5):
            f = n / 5
            line([p(-0.87 + f, -h + 0.03), p(-0.83 + f, 0.44)], color(q, 8), 0.48)

    def reed(x, y, r):
        shift = rng.uniform(-8, 8)
        for (a, b) in [(-0.8, -0.58), (-0.36, -0.87), (0, -1), (0.37, -0.89), (0.71, -0.51)]:
            line([(x + a * r * 0.2, y), (x + a * r * 0.7, y + b * r * 0.75), (x + a * r, y + b * r)],
                color('687c59', shift), 0.72)
        line([(x - r * 0.8, y + 0.4), (x + r * 0.5, y + 0.5)], color('a5b9a3', shift), 0.65)

    def cliff(x, y, w, red=True):
        h = w * rng.uniform(0.18, 0.29)
        shift = rng.uniform(-9, 9)
        dx = rng.choice([-0.15, 0.08, 0.21])

        def p(u, v):
            return (x + w * u, y + u * w * dx + h * v)
        lip = [p(-1, 0), p(-0.76, -0.17), p(-0.43, -0.2), p(-0.26, -0.43), p(0.21, -0.36), p(0.44, -0.61),
            p(0.63, -0.51), p(0.91, -0.78)]
        front = [p(0.82, -0.2), p(0.52, 0.16), p(0.39, 0.14), p(0.15, 0.49), p(-0.16, 0.51), p(-0.32, 0.75),
            p(-0.68, 0.78), p(-0.85, 0.61)]
        cols = ('a2614c', 'e2ab7d', 'c88a67') if red else ('9a9b83', 'f1e3bf', 'c4baa2')
        polygon(lip + front, color(cols[0], shift))
        line(lip, color(cols[1], shift), 1.55)
        line([p(-0.66, 0.39), p(-0.37, 0.34), p(-0.2, 0.17), p(0.18, 0.05), p(0.46, -0.19)], color(cols[2],
            shift), 0.8)
        for a in [-0.7, -0.4, 0.24, 0.51]:
            line([p(a, -0.02), p(a - 0.05, 0.36)], color(cols[2], shift), 0.66)
    # Fill lowland plots first; feature clusters follow terrain and retain clear rivers.
    for _ in range(1450):
        (x, y) = (rng.uniform(0, 1000), rng.uniform(145, 565))
        if not dry(x, y):
            continue
        f = max(at(plains, x, y) * 0.74, at(terraces, x, y) * 0.37)
        if rng.random() < f * (0.8 + 0.6 * at(patch_noise, x, y)):
            field(x, y, rng.uniform(5, 12))
    for _ in range(410):
        (x, y) = (rng.uniform(0, 393), rng.uniform(-5, 295))
        if not dry(x, y):
            continue
        intensity = at(dune, x, y) * (1 - min(0.96, at(lava, x, y))) * (1 - min(0.96, at(oasis, x, y)))
        if rng.random() < intensity * 0.97:
            dune_mark(x, y, rng.uniform(7, 17))
    for _ in range(130):
        (x, y) = (rng.uniform(65, 350), rng.uniform(-10, 150))
        if dry(x, y) and rng.random() < at(lava, x, y) * 0.72:
            mesa(x, y, rng.uniform(7, 19))
    # The crater's broken rim surrounds the mapped landmark.
    for (x, y, r) in [(178, 78, 9), (188, 74, 8), (198, 78, 7), (199, 85, 5), (181, 88, 5)]:
        mesa(x, y, r)
    maincourse = rings(watercourses['nvp-mainriver']['path'])[0]
    for _ in range(660):
        (x, y) = (rng.uniform(615, 1000), rng.uniform(140, 428))
        if dry(x, y) and rng.random() < at(gorge, x, y) * (0.1 + 0.8 * at(river_banks, x, y)):
            cliff(x, y, rng.uniform(7, 16))
    for _ in range(120):
        (x, y) = (rng.uniform(0, 315), rng.uniform(229, 295))
        if dry(x, y) and rng.random() < at(tide, x, y) * 0.3:
            cliff(x, y, rng.uniform(5, 11), False)
    for _ in range(620):
        (x, y) = (rng.uniform(130, 1000), rng.uniform(340, 599))
        if dry(x, y) and rng.random() < at(marsh, x, y) * 0.6:
            reed(x, y, rng.uniform(3, 7))
    # Swales, reeds and compact planted orchards supply the lake system's own scale.
    for _ in range(280):
        (x, y) = (rng.uniform(632, 987), rng.uniform(451, 581))
        if not dry(x, y) or rng.random() > at(marsh, x, y) * 0.5:
            continue
        w = rng.uniform(3, 9)
        line([(x - w, y), (x - w * 0.5, y - 0.6), (x, y - 0.35), (x + w * 0.7, y + 0.4)], '#a8c3b0', 0.9)
    for (cx, cy) in [(616, 458), (641, 455), (660, 465), (705, 506), (761, 535), (832, 510), (862, 542),
        (705, 565)]:
        for row in range(3):
            for col in range(4):
                (x, y) = (cx + col * 3.5 + row * 0.9, cy + row * 3 + col * 0.4)
                if dry(x, y):
                    tree(x, y, 2.7, False)
    # Handfuls of related trees have light-filled gaps between stands.
    groves = []
    for x0 in range(4, 1000, 13):
        for y0 in range(0, 680, 14):
            (x, y) = (x0 + rng.uniform(-6, 6), y0 + rng.uniform(-7, 7))
            if not dry(x, y):
                continue
            p = at(pines, x, y)
            w = at(woods, x, y)
            garden = 0.48 * at(oasis, x, y)
            if w > 0.2:
                wt = w * (0.7 + 1.45 * at(patch_noise, x, y))
                evergreen = False
            elif p > 0.17:
                wt = p * (0.77 + 0.86 * at(patch_noise, x, y))
                evergreen = True
            elif garden > 0.13:
                wt = garden
                evergreen = False
            else:
                continue
            if rng.random() >= wt:
                continue
            for _ in range(rng.randint(3, 7)):
                (tx, ty) = (x + rng.uniform(-9, 9), y + rng.uniform(-7, 7))
                if dry(tx, ty):
                    groves.append((ty, tx, rng.uniform(4.8, 9.2), evergreen))
    for (y, x, r, conifer) in sorted(groves):
        tree(x, y, r, conifer)
    # The crown and its western continuation use one common crest, independent of the frontier.
    peaks = []
    for (n, i) in enumerate(range(1, len(ridgepts) - 1, 4)):
        (x0, y0) = ridgepts[i]
        if x0 > 827 and x0 < 869 and n % 2:
            continue
        for row in range(2):
            (x, y) = (x0 + rng.uniform(-4, 4), y0 + row * 13 + rng.uniform(1, 6))
            if dry(x, y):
                size = rng.uniform(13, 22) * (1 + 0.29 * (x > 685))
                peaks.append((y, x, size, x > 703 + rng.uniform(-21, 15)))
    for _ in range(160):
        (x, y) = (rng.uniform(345, 1005), rng.uniform(-6, 140))
        if dry(x, y) and rng.random() < 0.39 * max(at(ridge, x, y), at(crown, x,
            y)) and (x < 824 or x > 868 or y < 54):
            peaks.append((y, x, rng.uniform(8, 15), x > 720))
    # In the gorge, the red scarps face the channel; paired low benches trace its bends.
    reach = [(x, y) for (x, y) in maincourse if y > 194 and x > 657]
    reach = [tuple(np.mean(reach[max(0, i - 3):min(len(reach), i + 4)], axis=0)) for i in range(len(reach))]

    def ledge_band(points, side, offset, width):
        if len(points) < 5:
            return
        inner = []
        outer = []
        for (i, (x, y)) in enumerate(points):
            (ax, ay) = points[max(0, i - 1)]
            (bx, by) = points[min(len(points) - 1, i + 1)]
            (dx, dy) = (bx - ax, by - ay)
            length = math.hypot(dx, dy) or 1
            (nx, ny) = (dy / length * side, -dx / length * side)
            front = math.sin(i * 0.55) * 0.7 + math.sin(i * 0.25) * 1.25
            amp = width * max(0, math.sin(math.pi * i / (len(points) - 1))) ** 0.55
            inner.append((x + nx * (offset + front), y + ny * (offset + front)))
            outer.append((x + nx * (offset + front + amp), y + ny * (offset + front + amp)))
        polygon(inner + list(reversed(outer)), rng.choice(['#975d4c', '#a46850', '#ac7354']))
        line(outer, '#f0c297', 1.55)
        line(inner, '#8a5848', 0.85)
    for side in (-1, 1):
        for start in range(0, len(reach) - 6, 15):
            count = rng.randint(11, 16)
            ledge_band(reach[start:start + count], side, rng.uniform(5, 8), rng.uniform(4.1, 6.7))
        for start in range(3, len(reach) - 5, 14):
            ledge_band(reach[start:start + 7], side, rng.uniform(13, 18), rng.uniform(2, 4))
    # Split sandbars inside the forked delta; the waterways themselves stay above the relief.
    for (x, y, w) in [(321, 356, 8), (308, 354, 5), (299, 363, 9), (286, 352, 6), (285, 370, 7), (272, 365, 4)]:
        if dry(x, y):
            polygon([(x - w, y + 0.7), (x - w * 0.4, y - 1.6), (x + w, y - 1.1), (x + w * 0.5, y + 1.3), (x,
                y + 2.1)], '#c1b98e')
            line([(x - w * 0.7, y + 0.1), (x, y - 0.8), (x + w * 0.6, y - 0.9)], '#e2cf9c', 0.8)
    # Wind-swept folded spurs run south from the main divide into the highland basins.
    for spine in [[(455, 66), (450, 80), (439, 95), (435, 108)], [(542, 58), (554, 72), (568, 83)], [(614,
        77), (603, 89), (589, 103)], [(682, 85), (684, 101), (700, 116)]]:
        for (x, y) in spine:
            if dry(x, y):
                peaks.append((y, x, rng.uniform(9, 15), x > 710))
    for (y, x, r, snow) in sorted(peaks):
        peak(x, y, r, snow)
    # Paint wetland islets as low, silt-banked beds pinned to the recorded lakeshores.
    wetland_rng = random.Random(6451)
    for lake in marsh_lakes:
        shore = rings(lake['path'])[0]
        center = np.mean(shore, axis=0)
        for anchor in range(4, len(shore) - 1, 9):
            (sx, sy) = shore[anchor]
            (lx, ly) = (sx - center[0], sy - center[1])
            length = math.hypot(lx, ly) or 1
            width = wetland_rng.uniform(3.4, 6.8)
            depth = wetland_rng.uniform(1.2, 2.4)
            (x, y) = (sx + lx / length * 3.7, sy + ly / length * 3.7)
            if not dry(x, y):
                continue
            polygon([(x - width, y + 0.7), (x - width * 0.45, y - depth), (x + width * 0.25,
                y - depth - 0.4), (x + width, y - 0.3), (x + width * 0.5, y + 1.4), (x, y + depth * 0.9)], '#93a47b')
            line([(x - width + 0.2, y + 0.8), (x - width * 0.22, y + depth * 0.85), (x + width * 0.48,
                y + 1.28)], '#c5c49a', 0.95)
            for mark in range(2):
                hx = x + (mark - 0.5) * width * 0.62
                for (tx, ty) in [(-0.55, -0.58), (-0.1, -1), (0.4, -0.74)]:
                    line([(hx, y), (hx + tx * 2.2, y + ty * 3.7)], '#657e61', 0.8)
    # Small beaches and reefs follow the existing island shoreline. The shallow reef wash
    # works on both sea themes because it leaves most water fully transparent.
    rgba = canvas.convert('RGBA')
    alpha = Image.fromarray(np.uint8(landarr * 234)).filter(ImageFilter.GaussianBlur(0.5 * pixels_per_unit))
    rgba.putalpha(alpha)
    isle = masks([o['path'] for o in islands.values()])
    near = smooth(isle, 5.8)
    reef = np.clip(near * (1 - landarr) * 1.85, 0, 0.71) * np.clip((Y - 250) / 145, 0.06, 1)
    reef_layer = Image.new('RGBA', (raster_width, raster_height), (98, 171, 162, 0))
    reef_layer.putalpha(Image.fromarray(np.uint8(reef * 240)))
    reef_pen = ImageDraw.Draw(reef_layer)
    for _ in range(3100):
        (x, y) = (rng.uniform(0, 292), rng.uniform(363, 680))
        if at(reef, x, y) > 0.083 and at(landarr, x, y) < 0.15:
            w = rng.uniform(2, 8)
            reef_pen.line(pix([(x - w * 0.5, y + 1), (x, y), (x + w * 0.5, y + 0.35)]), fill=(163, 207, 185,
                152), width=pixels_per_unit)
    # Broken, concentric reefs hug the exposed halves of the southern islands.
    # Their crests lie offshore; a translucent turquoise shelf keeps the channels open.
    for number in range(9, 21):
        island = islands[f'island-{number:02d}']
        shore = rings(island['path'])[0]
        (mx, my) = np.mean(shore, axis=0)
        for start in range(2, len(shore) - 6, 12):
            points = []
            end = min(len(shore), start + 8)
            for (n, (sx, sy)) in enumerate(shore[start:end]):
                (dx, dy) = (sx - mx, sy - my)
                length = math.hypot(dx, dy) or 1
                step = 3.8 + 0.5 * math.sin(n * 0.7)
                points.append((sx + dx / length * step, sy + dy / length * step))
            if len(points) < 4:
                continue
            reef_pen.line(pix(points), fill=(70, 145, 139, 164), width=round(pixels_per_unit * 1.25))
            reef_pen.line(pix([(x - 0.28, y - 0.67) for (x, y) in points]), fill=(198, 220, 192, 217),
                width=round(pixels_per_unit * 0.8))
    out = Image.alpha_composite(reef_layer, rgba)
    return out.resize((round(raster_width * 0.75), round(raster_height * 0.75)), Image.Resampling.LANCZOS)

def main():
    directory = Path(__file__).resolve().parent
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--geography", type=Path, default=directory / "人类九国地理底稿.json")
    parser.add_argument("--output", type=Path, default=directory / "九国地貌图层.webp")
    parser.add_argument("--svg", type=Path, help="Also write a self-contained SVG group for the atlas.")
    args = parser.parse_args()
    source = json.loads(args.geography.read_text(encoding="utf-8"))
    image = paint_terrain(source)
    image.save(args.output, "WEBP", quality=84, method=6, alpha_quality=90)

    if args.svg:
        payload = base64.b64encode(args.output.read_bytes()).decode("ascii")
        frame = source["coordinateSystem"]
        args.svg.write_text(
            '<g id="wyrm-natural-terrain" pointer-events="none" aria-hidden="true">'
            f'<image x="0" y="0" width="{frame["width"]}" height="{frame["height"]}" '
            f'preserveAspectRatio="none" href="data:image/webp;base64,{payload}"/></g>',
            encoding="utf-8",
        )


if __name__ == "__main__":
    main()

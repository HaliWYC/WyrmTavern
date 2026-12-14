"""九国羊皮纸上的领土色、旗面织纹和共享陆界。所有坐标均沿用地理底稿。"""
from collections import defaultdict
from math import dist
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw

SCALE = 3
FLAGS = Path(__file__).resolve().parents[3] / 'Assets/Art/Heraldry/CommonFlags'


def geography_masks(world, svg_parts):
    coord = world['coordinateSystem']
    size = (coord['width'] * SCALE, coord['height'] * SCALE)
    geo = world['geography']

    def pixels(points):
        return [(round(x * SCALE), round(y * SCALE)) for x, y in points]

    dry = Image.new('L', size)
    brush = ImageDraw.Draw(dry)
    for land in [geo['mainland'], *geo['islands']]:
        for points, _ in svg_parts(land['path']):
            brush.polygon(pixels(points), fill=255)
    for lake in geo['inlandWaters']:
        for points, _ in svg_parts(lake['path']):
            brush.polygon(pixels(points), fill=0)
    for stream in geo['watercourses']:
        for points, _ in svg_parts(stream['path']):
            brush.line(pixels(points), fill=0, width=max(1, round(SCALE * stream['channelMaskWidth'])))

    owners = Image.new('L', size)
    rings_by_id = {}
    for index, realm in enumerate(world['kingdoms'], start=1):
        rings = svg_parts(realm['boundaryPath'])
        rings_by_id[realm['id']] = [points for points, closed in rings if closed]
        claim = Image.new('1', size)
        for ring in rings_by_id[realm['id']]:
            part = Image.new('1', size)
            ImageDraw.Draw(part).polygon(pixels(ring), fill=1)
            claim = ImageChops.logical_xor(claim, part)
        owners.paste(index, (0, 0, *size), ImageChops.multiply(dry, claim.convert('L')))
    return dry, owners, rings_by_id


def shared_frontiers(world, rings_by_id, dry):
    """Trace each shared edge once; coastlines, open water and unclaimed land get no stroke."""
    claims = defaultdict(list)
    for realm in world['kingdoms']:
        if realm['boundaryKind'] == 'maritime':
            continue
        for ring in rings_by_id[realm['id']]:
            for p, q in zip(ring, ring[1:] + ring[:1]):
                if p != q:
                    claims[tuple(sorted((p, q)))].append(realm['id'])
    pairs = defaultdict(list)
    for segment, realms in claims.items():
        if len(set(realms)) == 2:
            pairs[tuple(sorted(set(realms)))].append(segment)
    boundaries = []
    for (a, b), edges in sorted(pairs.items()):
        neighbors = defaultdict(set)
        for p, q in edges:
            neighbors[p].add(q)
            neighbors[q].add(p)
        index = 0
        while neighbors:
            start = next((p for p, others in neighbors.items() if len(others) == 1), next(iter(neighbors)))
            chain = [start]
            p = start
            while p in neighbors:
                q = min(neighbors[p])
                for first, second in ((p, q), (q, p)):
                    neighbors[first].remove(second)
                    if not neighbors[first]:
                        del neighbors[first]
                chain.append(q)
                p = q
            for run in dry_runs(chain, dry):
                boundaries.append(dict(id=f'{a}-{b}-{index}', kind='border', closed=False,
                                       points=[value for pt in run for value in pt]))
                index += 1
    return boundaries


def dry_runs(chain, dry):
    # River crossings interrupt the ink strokes. Keep the authored vertices in
    # each run; add samples only beside water so zooming retains the precise geometry.
    width, height = dry.size
    current = []
    for p, q in zip(chain, chain[1:]):
        steps = max(1, round(dist(p, q) * 2))
        previous_dry = bool(current)
        for i in range(steps + 1):
            t = i / steps
            pos = (round(p[0] + (q[0] - p[0]) * t, 3), round(p[1] + (q[1] - p[1]) * t, 3))
            x, y = (round(v * SCALE) for v in pos)
            is_dry = 0 <= x < width and 0 <= y < height and dry.getpixel((x, y)) != 0
            if is_dry:
                if (i == 0 or i == steps or not previous_dry) and (not current or current[-1] != pos):
                    current.append(pos)
                last_dry = pos
            elif current:
                if previous_dry and current[-1] != last_dry:
                    current.append(last_dry)
                if len(current) >= 2:
                    yield current
                current = []
            previous_dry = is_dry
    if len(current) >= 2:
        yield current


def dashed_strokes(points, dash=4.8, gap=3.0):
    """Keep dash phase across vertices and give each dash one continuous casing."""
    drawing = True
    remaining = dash
    stroke = []
    for p, q in zip(points, points[1:]):
        length = dist(p, q)
        along = 0
        def point(offset):
            t = offset / length
            return tuple(round((a + (b - a) * t) * SCALE) for a, b in zip(p, q))

        while length - along > 1e-8:
            step = min(remaining, length - along)
            if drawing:
                if not stroke:
                    stroke.append(point(along))
                stroke.append(point(along + step))
            along += step
            remaining -= step
            if remaining < 1e-8:
                if drawing:
                    yield stroke
                    stroke = []
                drawing = not drawing
                remaining = dash if drawing else gap
    if stroke:
        yield stroke


def edge_fade(coord, inner):
    t = np.clip((1 - np.abs(coord)) / (1 - inner), 0., 1.)
    return t * t * (3 - 2 * t)


def ink_impression(flag, dimensions):
    """Transfer the dyed cloth and woven charges separately onto the map paper."""
    width, height = dimensions
    cloth = np.asarray(flag.convert('RGBA').resize(dimensions, Image.Resampling.LANCZOS)).copy()
    rgb = cloth[:, :, :3].astype('float32')
    # Dye is the most common coarse colour of the central cloth. Differently
    # coloured stitches (pale metal, dark edging and secondary dyes) get more ink.
    crop = rgb[height // 8:7 * height // 8:3, width // 8:7 * width // 8:3]
    bins = (crop // 32).astype('int32')
    keys = bins[:, :, 0] * 64 + bins[:, :, 1] * 8 + bins[:, :, 2]
    field = np.median(crop[keys == np.bincount(keys.ravel(), minlength=512).argmax()], axis=0)
    contrast = np.sqrt(np.mean((rgb - field) ** 2, axis=2))
    coverage = .30 + .48 * np.clip((contrast - 13) / 105, 0., 1.)
    dx = np.linspace(-1, 1, width)[None, :]
    dy = np.linspace(-1, 1, height)[:, None]
    fade = edge_fade(dx, .58) * edge_fade(dy, .52)
    cloth[:, :, 3] = np.rint(cloth[:, :, 3] * coverage * fade).astype('uint8')
    # Soften intensely saturated silk and warm it towards unpainted parchment.
    luminance = .25 * rgb[:, :, 0] + .6 * rgb[:, :, 1] + .15 * rgb[:, :, 2]
    cloth[:, :, :3] = np.clip(rgb * .82 + luminance[:, :, None] * .12 + np.array([14, 11, 7]), 0, 255)
    return Image.fromarray(cloth)


def frontier_ink(dry, borders):
    ink = Image.new('RGBA', dry.size)
    strokes = []
    for border in borders:
        coords = border['points']
        strokes.extend(dashed_strokes(list(zip(coords[::2], coords[1::2]))))
    pen = ImageDraw.Draw(ink)
    for color, width in [((250, 233, 193, 210), 2.8), ((75, 48, 51, 239), 1.12)]:
        for stroke in strokes:
            pen.line(stroke, fill=color, width=round(width * SCALE), joint='curve')
    ink.putalpha(ImageChops.multiply(ink.getchannel('A'), dry))
    return ink


def ink_flag(realm, mask):
    layout = realm['flagImprint']
    width = round(layout['width'] * SCALE)
    with Image.open(FLAGS / (realm['id'] + '.png')) as flag:
        imprint = ink_impression(flag, (width, round(width * 2 / 3)))
    x, y = [round(v * SCALE) for v in layout['center']]
    left, top = x - imprint.width // 2, y - imprint.height // 2
    box = (left, top, left + imprint.width, top + imprint.height)
    imprint.putalpha(ImageChops.multiply(imprint.getchannel('A'), mask.crop(box)))
    return imprint, (left, top)


def draw_politics(world, svg_parts, output):
    dry, owners, rings = geography_masks(world, svg_parts)
    borders = shared_frontiers(world, rings, dry)
    atlas_size = tuple(value // SCALE for value in owners.size)
    double_atlas = tuple(value * 2 for value in atlas_size)
    fill = Image.new('RGBA', owners.size)
    imprints = Image.new('RGBA', owners.size)
    for index, realm in enumerate(world['kingdoms'], start=1):
        mask = owners.point(lambda v: 255 if v == index else 0)
        fill.paste(realm['mapTint'], (0, 0, *owners.size), mask)
        imprint, position = ink_flag(realm, mask)
        imprints.alpha_composite(imprint, position)
    for image, name, dimensions in (
        (fill, 'HumanRealmsTerritories.png', atlas_size),
        (imprints, 'HumanRealmsFlagImprints.png', double_atlas),
        (frontier_ink(dry, borders), 'HumanRealmsOverviewBorders.png', double_atlas),
    ):
        image.resize(dimensions, Image.Resampling.LANCZOS).save(output / name, optimize=True)
    return borders

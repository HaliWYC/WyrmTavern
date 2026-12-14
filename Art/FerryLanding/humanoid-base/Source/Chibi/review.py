"""Render the currently bound wardrobe, its four directions and the hall-scale gait review."""
from functools import lru_cache
import json
import math
import re

from PIL import Image, ImageDraw, ImageFont
from bind import ART, DATA as PARTS, MOTIONS, ROOT, SLOTS, SOURCE
from wardrobe_pixels import GRID


STUDY = SOURCE.parents[1]
CHIBI = ART / 'Chibi'
PEOPLE = (('BaseHuman', '底模'), ('Hunter', '猎人'), ('Veteran', '老兵'), ('Craftsman', '工匠'))
INK, GOLD, FAINT, GROUND, TILE = '#f5e9d8', '#e4b782', '#c8b9a9', '#272625', '#32302d'


@lru_cache(None)
def font(size):
    return ImageFont.truetype(str(ROOT / 'Assets/Art/UI/Menu/Fonts/LXGWWenKaiLite-Medium.ttf'), size)


def words(draw, xy, label, size, color=INK, anchor="lm"):
    draw.text(xy, label, font=font(size), fill=color, anchor=anchor)


def build_hall():
    plan = json.loads((ROOT / 'Assets/GameData/Map/FerryTavern/entrance-view-layout.json').read_text())
    scale = plan.get('artworkScale', 1)
    hall = Image.new('RGBA', (round(plan['width']/scale), round(plan['height']/scale)), plan['background'])
    order = ('Ground Bottom', 'Ground Middle', 'Ground Top', 'Stuff1', 'Instance', 'Front1')
    tiles = {}
    for layer in sorted(plan['layers'], key=lambda row: (order.index(row['sortingLayer']), row['order'])):
        for obj in layer['tiles']:
            name = obj['tile']
            if name not in tiles:
                with Image.open(ROOT / 'Assets/Art/FerryTavern/Tiles' / (name + '.png')) as image:
                    tiles[name] = image.convert('RGBA')
            tile = tiles[name]
            size = (round(obj['width']/scale) if 'width' in obj else tile.width,
                    round(obj['height']/scale) if 'height' in obj else tile.height)
            if size != tile.size:
                tile = tile.resize(size, Image.Resampling.NEAREST)
            origin = (math.floor(obj['x']/scale - tile.width / 2 + .5), round(obj['y']/scale) - tile.height)
            hall.alpha_composite(tile, origin)
    return hall.convert('RGB'), plan.get('artworkPpu', plan['ppu'])


@lru_cache(None)
def guid_index(directory, suffix):
    paths = {}
    for meta in directory.rglob('*' + suffix + '.meta'):
        guid = re.search(r'^guid: (\w+)', meta.read_text(), re.M)[1]
        paths[guid] = meta.with_suffix('')
    return paths


@lru_cache(None)
def layers(person):
    data = (PARTS / (person + 'Appearance.asset')).read_text()
    by_guid = guid_index(PARTS, '.asset')
    result = {}
    for name in SLOTS:
        guid = re.search(r'^    ' + name + r': \{.*?guid: (\w+)', data, re.M)
        if guid:
            path = by_guid[guid[1]]
            if path.parent != PARTS / 'Chibi':
                raise ValueError(f'{person}: stale {name} layer ({path})')
            result[name] = path
    if 'outfit' in result:
        override = re.search(r'^  fittedBody: \{.*?guid: (\w+)',
                             result['outfit'].read_text(), re.M)
        if override:
            result['body'] = by_guid[override[1]]
    return list(result.values())


@lru_cache(None)
def read_clip(part, motion):
    data = part.read_text()
    raw = re.search(r'^  - motion: ' + str(MOTIONS.index(motion)) + r'\n(.*?)(?=^  - motion:|\Z)',
                    data, re.M | re.S)[1]
    guid = re.search(r'texture: \{.*?guid: (\w+)', raw)[1]
    with Image.open(guid_index(CHIBI, '.png')[guid]) as source:
        texture = source.convert('RGBA')
    count = int(re.search(r'framesPerFacing: (\d+)', raw)[1])
    cols = int(re.search(r'columns: (\d+)', raw)[1])
    rows = (count * 4 + cols - 1) // cols
    foot = re.search(r'footInCell: \{x: (-?\d+), y: (-?\d+)\}', raw)
    return texture, count, cols, (texture.width // cols, texture.height // rows), (int(foot[1]), int(foot[2]))


@lru_cache(None)
def artwork_scale(person):
    data = layers(person)[0].read_text()
    scale = re.search(r'^  artworkScale: ([\d.]+)', data, re.M)
    return float(scale[1]) if scale else 1.


def figure(person, facing=0, motion='Idle', frame=0):
    # Every part has its own atlas crop but shares a point on the floor.
    ratio = artwork_scale(person)
    canvas = Image.new('RGBA', (round(800 / ratio), round(680 / ratio)))
    ax, ay = round(400 / ratio), round(580 / ratio)
    for part in layers(person):
        texture, count, cols, (w, h), (fx, fy) = read_clip(part, motion)
        cell = facing * count + frame
        x, y = (cell % cols) * w, (cell // cols) * h
        canvas.alpha_composite(texture.crop((x, y, x+w, y+h)), (ax-fx, ay-h+fy))
    return canvas


def stamp(image, sprite, x, foot, scale):
    width, height = (round(v*scale) for v in sprite.size)
    im = sprite.resize((width, height), Image.Resampling.NEAREST)
    image.paste(im, (x-width//2, foot-round(height*580/680)), im)


def hall_review():
    scene, ppu = build_hall()
    # Crop only the image margins. One original map pixel is one review pixel.
    paper = Image.new('RGB', (1080, 625), GROUND)
    draw = ImageDraw.Draw(paper)
    words(draw, (28, 32), '渡口酒馆 · 大厅角色试装', 25, INK)
    words(draw, (1050, 32), '原地图比例', 18, FAINT, 'rm')
    paper.paste(scene.crop((36, 48, 1116, 600)), (0, 62))
    xs = (177, 391, 605, 819)
    for (name, _), x in zip(PEOPLE, xs):
        stamp(paper, figure(name), x, 462, (44/32)*ppu*artwork_scale(name)/500)
    for x, (_, label) in zip(xs, PEOPLE):
        words(draw, (x, 485), label, 19, '#33261d', 'mm')
    paper.save(STUDY / 'chibi-hall.png')


def movement_review():
    scene, ppu = build_hall()
    # Keep both silhouettes against the very same floor throughout the loop.
    floor = scene.crop((485, 326, 925, 533))
    frames, times = [], []
    names = ('正面', '朝左', '背面', '朝右')
    for motion, title in (('Idle','待机'), ('Walk', '步行'), ('Run', '奔跑')):
        count = read_clip(layers('Hunter')[0], motion)[1]
        # The sprite cadence here matches the active body asset, in GIF centiseconds.
        data = layers('BaseHuman')[0].read_text()
        block = re.search(r'^  - motion: ' + str(MOTIONS.index(motion)) + r'\n(.*?)(?=^  - motion:|\Z)',
                          data, re.M | re.S)[1]
        seconds = [float(s) for s in re.findall(r'^    - ([\d.eE+-]+)$', block, re.M)]
        assert len(seconds) == count
        for facing in (0, 3, 2, 1):
            panel = Image.new('RGB', (440, 250), GROUND)
            panel.paste(floor, (0, 43))
            words(ImageDraw.Draw(panel), (16, 21), '猎人　·　老兵', 19, INK)
            words(ImageDraw.Draw(panel), (424, 21), title + '　' + names[facing], 17, GOLD, 'rm')
            for frame in range(count):
                page = panel.copy()
                for name, x in (('Hunter', 152), ('Veteran', 288)):
                    stamp(page, figure(name, facing, motion, frame), x, 184, (44/32)*ppu*artwork_scale(name)/500)
                frames.append(page)
                times.append(10*(round(sum(seconds[:frame+1])*100)-round(sum(seconds[:frame])*100)))
    sample = Image.new('RGB', (440, 1000))
    for i, frame in enumerate((0, 10, len(frames)//2, -1)):
        sample.paste(frames[frame], (0, 250*i))
    palette = sample.quantize(colors=256)
    indexed = [p.quantize(palette=palette, dither=Image.Dither.NONE) for p in frames]
    indexed[0].save(STUDY / 'chibi-motion.gif', save_all=True, append_images=indexed[1:],
                    duration=times, loop=0, disposal=1)


def gait_poses():
    """Enlarge the actually bound frames without filtering away the toe or heel."""
    paper = Image.new('RGB', (1024, 745), GROUND)
    draw = ImageDraw.Draw(paper)
    words(draw, (24, 31), '渡口酒馆 · 步态分解', 26, INK)
    columns = (217, 442, 667, 892)
    for x, caption in zip(columns, ('向前迈出', '落地承重', '重心向前', '后脚蹬离')):
        words(draw, (x, 81), caption, 19, GOLD, 'mm')
    for row, (motion, label, poses) in enumerate((
        ('Walk', '步行', (7, 0, 2, 4)), ('Run', '奔跑', (9, 0, 2, 4)),
    )):
        baseline = 307 + row * 226
        words(draw, (22, baseline-100), label, 22, INK)
        draw.line((100, baseline+1, 1005, baseline+1), fill='#716253')
        for x, frame in zip(columns, poses):
            stamp(paper, figure('Hunter', 3, motion, frame), x, baseline, .56)

    for col, (person, view, motion, frame, caption) in enumerate((
        ('BaseHuman', 0, 'Walk', 0, '迎面 · 前掌着地'),
        ('Hunter', 3, 'Walk', 4, '侧面 · 靴尖蹬地'),
        ('Veteran', 2, 'Run', 4, '背面 · 靴跟抬起'),
        ('BaseHuman', 2, 'Run', 6, '背面 · 赤足回收'),
    )):
        x = 21 + col * 248
        draw.rectangle((x, 563, x+237, 724), fill=TILE)
        image = figure(person, view, motion, frame)
        cx, ground = image.width//2, round(580/artwork_scale(person))
        foot = image.crop((cx-97, ground-83, cx+97, ground+40))
        paper.paste(foot,(x+22,573),foot)
        words(draw, (x+118, 704), caption, 17, GOLD, 'mm')
    paper.save(STUDY / 'chibi-gait-poses.png')


def pixel_detail():
    # The preview reads the Unity-bound idle sheets. Its figure canvas puts the
    # sole at (240,348), on the same pixel grid as the atlas frame.
    paper = Image.new('RGB', (1000, 450), '#28232a')
    draw = ImageDraw.Draw(paper)
    words(draw, (28, 31), '渡口酒馆 · 人物像素原稿', 24)
    for x, label in ((28, '原寸 · 猎人、老兵、工匠'), (329, '猎人 · 3 倍'), (612, '眉眼与箭羽 · 8 倍')):
        words(draw, (x, 77), label, 17, GOLD)
    for person, left in zip(('Hunter', 'Veteran', 'Craftsman'), (27, 120, 213)):
        figure_image = figure(person)
        native = figure_image.resize((figure_image.width//GRID, figure_image.height//GRID),
                                     Image.Resampling.NEAREST)
        native = native.crop(native.getbbox())
        paper.paste(native, (left + (83 - native.width)//2, 292-native.height), native)
        if person == 'Hunter':
            portrait = native
    bigger = portrait.resize((portrait.width*3, portrait.height*3), Image.Resampling.NEAREST)
    paper.paste(bigger, (432-bigger.width//2, 424-bigger.height), bigger)
    detail = portrait.crop((4, 18, 48, 54)).resize((352, 288), Image.Resampling.NEAREST)
    paper.paste(detail, (614, 108), detail)
    paper.save(STUDY / 'chibi-pixel-detail.png')


if __name__ == '__main__':
    hall_review()
    movement_review()
    gait_poses()
    pixel_detail()

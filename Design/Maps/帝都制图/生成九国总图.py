"""按地理底稿坐标将九国各城接入交互地图。

示例：python3 Design/Maps/帝都制图/生成九国总图.py /tmp/human-realms-atlas.html
"""

import argparse
import base64
import gzip
import io
import json
import re
import sys
from pathlib import Path
from PIL import Image

import 生成帝都分图 as capital
SEAT_FOLDER = Path(__file__).resolve().parent.parent / '诸国王都'
sys.path.insert(0, str(SEAT_FOLDER))
from 生成王都图册 import load_plans
sys.path.insert(0, str(SEAT_FOLDER.parent / '洛格瑞恩诸城'))
from 生成三城图册 import load_towns
sys.path.insert(0, str(SEAT_FOLDER.parent / '八国诸城'))
from 生成八国城镇图册 import load_provinces

PLATE_FOLDER = SEAT_FOLDER.parent / '九国舆图'
sys.path.insert(0, str(PLATE_FOLDER))
from 城内建筑.落位 import web_index
from 城图衔接 import CITY_SCALE, enlarged, path, surveyed_world
from 地形绘制.导出地形 import compile_art
from 绘制注记 import SEAL_OFFSETS, load_city_names


def pack_bytes(data):
    # Use 85 printable characters safe in both an SVG text node and a JS string.
    return '~' + base64.b85encode(data).decode('ascii').translate(str.maketrans('<>&', '.:/'))


def encode_layer(text):
    return pack_bytes(gzip.compress(text.encode('utf-8'), mtime=0))


def pack_city_paths(city):
    """小窗按原小数位差分保存帝都的直线轮廓。曲线、相对命令及特殊格式均按原文保留。"""
    stream = bytearray()
    number = r'-?(?:0|[1-9]\d*)(?:\.\d{0,3}[1-9])?'
    point = rf'{number},{number}'
    part = rf'M{point}(?: {point})*Z?'
    attribute = rf' d="({part}(?: {part})*)"'

    def write(n):
        word = 2 * abs(n) - (n < 0)
        while word >= 128:
            stream.append(word % 128 + 128)
            word >>= 7
        stream.append(word)

    def compact(match):
        path = match[1]
        if len(path) < 36 or re.search(r'-0(?![.\d])', path):
            return match[0]
        digits = max((len(f) for f in re.findall(r'\.(\d+)', path)), default=0)
        scale = 10 ** digits
        parts = path.split(' M')
        write(digits)
        write(len(parts))
        last = [0, 0]
        for ring in parts:
            points = ring.strip('MZ').split()
            write(-len(points) if ring.endswith('Z') else len(points))
            for pair in points:
                for axis, value in enumerate(pair.split(',')):
                    n = round(float(value) * scale)
                    if str(n / scale if n % scale else n // scale) != value:
                        raise ValueError('城图坐标无法无损编码 ' + value)
                    write(n - last[axis])
                    last[axis] = n
        return ' d="@"'

    if ' d="@"' in city:
        raise ValueError('帝都底图已包含坐标占位符')
    markup = re.sub(attribute, compact, city)
    payload = pack_bytes(gzip.compress(stream, mtime=0))
    return """await (async()=>{
 const paths=await inflateMap('__SVG__');
 const data=new Blob([mapBytes('__XY__')]).stream().pipeThrough(new DecompressionStream('gzip'));
 const bytes=new Uint8Array(await new Response(data).arrayBuffer());
 let cursor=0;
 function read(){
  let word=0,shift=1,byte;
  do{
   if(cursor>=bytes.length)throw Error('帝都轮廓坐标不完整');
   byte=bytes[cursor++];word+=(byte%128)*shift;shift*=128;
  }while(byte>=128);
  return word%2?-(word+1)/2:word/2;
 }
 const svg=paths.replaceAll(' d="@"',()=>{
  const scale=10**read(),count=read(),parts=[];
  let x=0,y=0;
  for(let k=0;k<count;k++){
   const length=read(),points=[];
   for(let n=0;n<Math.abs(length);n++){
    x+=read();y+=read();points.push(x/scale+','+y/scale);
   }
   parts.push('M'+points.join(' ')+(length<0?'Z':''));
  }
  return ' d="'+parts.join(' ')+'"';
 });
 if(cursor!==bytes.length)throw Error('帝都轮廓坐标数量不符');
 return svg;
})()""".replace('__SVG__', encode_layer(markup)).replace('__XY__', payload)


def pack_widget(atlas):
    # Keep the widget within its byte budget without discarding texels. SVG and CSS
    # compress well as text; already-compressed WebPs are smaller as binary Base85.
    prefix = '<script>\n(async () => {'
    markup, script = atlas.split(prefix, 1)
    images = []

    def extract_image(match):
        images.append(pack_bytes(base64.b64decode(match.group(1))))
        return 'urn:wyrm-map:raster'

    markup = re.sub(r'data:image/webp;base64,([A-Za-z0-9+/=]+)', extract_image, markup)
    setup = """
 const imageData = __BYTES__;
 let imageIndex = 0;
 const template = document.createElement('template');
 const markup = await inflateMap('__MARKUP__');
 template.innerHTML = markup.replaceAll('urn:wyrm-map:raster', () => {
  const bytes = mapBytes(imageData[imageIndex++]);
  const chunks = [];
  for (let i = 0; i < bytes.length; i += 8192)
   chunks.push(String.fromCharCode(...bytes.subarray(i, i + 8192)));
  return 'data:image/webp;base64,' + btoa(chunks.join(''));
 });
 document.getElementById('wyrm-map-mount').replaceWith(template.content);
 const mapPage=document.getElementById('wyrm-human-realms'),hostInk=getComputedStyle(mapPage);
 for(const [key,value] of Object.entries(__DEFAULT_INK__)){
  if(!hostInk.getPropertyValue(key).trim())mapPage.style.setProperty(key,value);
 }
"""
    # 离开宿主预览小窗时，洛希的屋顶和山肩仍需宿主配色。仅补空缺值。
    shell = (PLATE_FOLDER / '离线阅图.html.in').read_text(encoding='utf-8')
    colors = dict(re.findall(r'(--[a-z-]+):\s*(#[0-9a-fA-F]{6})\b', shell))
    setup = setup.replace('__DEFAULT_INK__', json.dumps(colors, separators=(',', ':')))
    setup = setup.replace('__BYTES__', json.dumps(images, separators=(',', ':')))
    setup = setup.replace('__MARKUP__', encode_layer(markup))
    script = '\n'.join(line.lstrip() for line in script.splitlines() if line.strip() and not line.lstrip().startswith('//'))
    return '<section id="wyrm-map-mount"></section>\n' + prefix + setup + script


def webp(image, quality):
    with io.BytesIO() as output:
        image.save(output, format='WEBP', quality=quality, method=6)
        return base64.b64encode(output.getvalue()).decode('ascii')


def lossless_webp(image):
    with io.BytesIO() as output:
        image.save(output, format='WEBP', lossless=True, exact=True, method=6)
        return base64.b64encode(output.getvalue()).decode('ascii')


def terrain_layers(art, standalone):
    folder = PLATE_FOLDER / '地形绘制'
    with Image.open(art / 'HumanRealmsTerrainSymbols.png') as sheet:
        if sheet.size != (1024, 512):
            raise ValueError('地形图集应为 8 列 4 行，每格 128 × 128')
        # 只嵌入地图实际使用的路标、石堆和灯。沿用原图格坐标及透明边界。
        source = sheet.convert('RGBA')
        overlay = Image.new('RGBA', source.size)
        for cell in [28,29,30]:
            x,y = cell%8*128,cell//8*128
            overlay.paste(source.crop((x,y,x+128,y+128)),(x,y))
        symbols = lossless_webp(overlay)
    with Image.open(art / 'HumanRealmsTerrainPaper.png') as source:
        if source.width * 680 != source.height * 1000:
            raise ValueError('近景地形底色必须与 1000 × 680 的地理底稿等比')
        paper = source.convert('RGB')
        if not standalone:
            paper.thumbnail((1000, 680), Image.Resampling.LANCZOS)
    seeds = json.loads((folder / '地形种子.json').read_text(encoding='utf-8'))
    return {
        '__TERRAIN_PAPER__': webp(paper, 90 if standalone else 75),
        '__TERRAIN_SYMBOLS__': symbols,
        '__TERRAIN_SEEDS__': encode_layer(json.dumps(seeds, ensure_ascii=False, separators=(',', ':'))),
        '__TERRAIN_LAYOUT__': compile_art(),
        '__TERRAIN_RENDERER__': (folder / '网页渲染.js').read_text(encoding='utf-8'),
    }


def legend_symbols(path):
    names = ('town', 'capital', 'imperial', 'sanctuary')
    with Image.open(path) as source:
        sheet = source.convert('RGBA')
        if sheet.size != (128, 32):
            raise ValueError('图例母稿应包含四个横排的 32 × 32 图格')
        entries = []
        for i, name in enumerate(names):
            tile = sheet.crop((32 * i, 0, 32 * i + 32, 32))
            entries.append(f'<image id="legend-{name}" width="32" height="32" '
                           f'style="image-rendering:pixelated" href="data:image/webp;base64,{lossless_webp(tile)}"/>')
    return '<defs>' + ''.join(entries) + '</defs>'


def menu_emblem(path, size):
    with Image.open(path) as image:
        emblem = image.convert('RGBA')
        emblem = emblem.crop(emblem.getchannel('A').getbbox())
        emblem.thumbnail((size, size), Image.Resampling.NEAREST)
        return lossless_webp(emblem)


def paint_overview(atlas, source, standalone):
    with Image.open(source) as image:
        if image.width * 680 != image.height * 1000:
            raise ValueError(f'九国画芯必须与 1000 × 680 的地理底稿等比：{source}')
        terrain = image.convert('RGB')
    marker = '__REALM_TERRAIN__'
    if standalone:
        return atlas.replace(marker, base64.b64encode(source.read_bytes()).decode('ascii'))
    for width in (2000, 1700, 1500, 1250, 1000, 800):
        if width > terrain.width:
            continue
        reduced = terrain.resize((width, width * 680 // 1000), Image.Resampling.LANCZOS)
        for quality in (79, 66, 53):
            data = webp(reduced, quality)
            result = atlas.replace(marker, data)
            widget = pack_widget(result)
            if len(widget.encode('utf-8')) <= 990_000:
                return widget
    raise ValueError('底图超过交互地图的内嵌容量')


def pack_realm_data(atlas, world):
    # The original declarations share lines with other objects and DOM bindings.
    atlas = re.sub(r'(?<=[>\'])H4sI[A-Za-z0-9+/]+={0,2}(?=[<\'])',
                   lambda m: pack_bytes(base64.b64decode(m.group())), atlas)
    decoder = json.JSONDecoder()
    realms = {k['id']: k for k in world['kingdoms']}
    by_key = {}
    lakeside = next(c['name'] for c in realms['nvp-crown']['cities'] if c['id'] == 'nvp-crown-c2')
    atlas = atlas.replace('__LAKESIDE_TITLE__', lakeside)
    for name in ('geo', 'landNotes', 'atlas', 'nav'):
        match = re.search(r'\b' + name + r'=(?=\{")', atlas)
        start = match.end()
        value, size = decoder.raw_decode(atlas[start:])
        if name == 'geo':
            for area in value['kingdoms']:
                realm = realms[area['geomId']]
                by_key[area['key']] = realm
                area['label'] = realm['labelPoint']
                area['identity'] = realm['overview']
                # These keys also restore a previously selected city. Only its title changes.
                by_id = {city['id']: city for city in realm['cities']}
                if {c['id'] for c in area['cities']} != by_id.keys():
                    raise ValueError(f"总图与地理底稿的城点不一致 {realm['name']}")
                for c in area['cities']:
                    city = by_id[c['id']]
                    if c['name'] != city['oldLabel'] or c['point'] != city['point']:
                        raise ValueError(f"城址或历史索引不匹配 {c['id']}")
        elif name == 'landNotes':
            for realm in realms.values():
                for region in realm['regions']:
                    value[region['name']] = [region['landforms'], region['travel']]
        elif name == 'atlas':
            for key, area in value.items():
                realm = by_key[key]
                area['intro'], area['journey'] = realm['overview'], realm['journey']
                area['cities'] = {c['oldLabel']: c['role'] for c in realm['cities']}
                if realm['church']:
                    area['sanctuary']['point'] = realm['church']['sanctuary']['point']
                    area['sanctuary']['note'] = realm['church']['sanctuary']['description']
                notes = {l['name']: l['description'] for r in realm['regions'] for l in r['landmarks']}
                for lm in area['landmarks']:
                    if lm['name'] in notes:
                        lm['note'] = notes[lm['name']]
        elif name == 'nav':
            for item in value['labels']:
                if item.get('target') == 'city':
                    item['name'] = lakeside
            for stop in value['stops']:
                if stop['id'] == 'lakeside':
                    stop['name'] = lakeside + '近郊'
                if stop['id'] == 'basin':
                    stop['note'] = f'北面的融水汇入冰封的蓝湖。沿东岸往南找，{lakeside}与上山石阶落在湖尾附近。'
        packed = encode_layer(json.dumps(value, ensure_ascii=False, separators=(',', ':')))
        atlas = atlas[:start] + f"JSON.parse(await inflateMap('{packed}'))" + atlas[start + size:]
    maplines = []
    def move_mapline(match):
        maplines.append(match.group(1))
        return f'data-mapline-id="{len(maplines) - 1}"'

    atlas = re.sub(r'data-mapline="([^"]+)"', move_mapline, atlas)
    return atlas.replace('__REALM_MAPLINES__', encode_layer(json.dumps(maplines)))


def political_texture(path, width, quality, standalone):
    with Image.open(path) as image:
        if image.width * 680 != image.height * 1000:
            raise ValueError(f'政治图层与地理图幅比例不同：{path}')
        image.thumbnail((width, width * 680 // 1000), Image.Resampling.LANCZOS)
        if standalone:
            return webp(image, quality)
        # Use a compact per-layer ink palette on the card. Leave all coastlines,
        # flag silhouettes and border patterns at their existing spatial resolution.
        ink = image.convert('RGBA').quantize(256, method=Image.Quantize.FASTOCTREE)
        return lossless_webp(ink.convert('RGBA'))


def shared_borders(data):
    paths = []
    for border in data['borders']:
        points = border['points']
        coordinates = ' '.join(f'{x:g},{y:g}' for x, y in zip(points[::2], points[1::2]))
        paths.append(f'<path d="M{coordinates}" vector-effect="non-scaling-stroke"/>')
    return encode_layer(''.join(paths))


def place_symbols(sheet_path, index):
    columns, rows = index['columns'], index['rows']
    native = index['cellSize']
    with Image.open(sheet_path) as source:
        image = source.convert('RGBA')
    if native != 128 or image.size != (native * columns, native * rows):
        raise ValueError('城池图集尺寸与地点索引不一致')
    # Each tile keeps its own native pixel grid and palette in both web maps.
    symbols, ids, cells = [], set(), set()
    for entry in index['entries']:
        key, cell = entry['id'], entry['cell']
        if (not re.fullmatch(r'[a-zA-Z0-9_-]+', key) or key in ids or cell in cells
                or not isinstance(cell, int) or not 0 <= cell < columns * rows):
            raise ValueError(f'城池图集的地点编号或格号无效：{entry}')
        ids.add(key)
        cells.add(cell)
        y, x = divmod(cell, columns)
        tile = image.crop((x * native, y * native, (x + 1) * native, (y + 1) * native))
        symbols.append(f'<symbol id="ink-place-{key}" viewBox="0 0 {native} {native}">'
                       f'<image width="{native}" height="{native}" '
                       f'href="data:image/webp;base64,{lossless_webp(tile)}"/></symbol>')
    return ''.join(symbols)


def roof_symbols(sheet_path):
    index = json.loads((PLATE_FOLDER / '城内建筑/图格索引.json').read_text(encoding='utf-8'))
    n, cols = index['size'], index['cols']
    with Image.open(sheet_path) as sheet:
        assert sheet.size == (cols * n, index['rows'] * n)
        image = sheet.convert('RGBA')
    symbols = [f'<image id="building-page" width="{image.width}" height="{image.height}" '
               f'style="image-rendering:pixelated" href="data:image/webp;base64,{lossless_webp(image)}"/>']
    for cell in index['cells']:
        key = cell['id']
        y, x = divmod(key - 1, cols)
        symbols.append(f'<symbol id="building-{key}" viewBox="{x*n} {y*n} {n} {n}" '
                       'overflow="hidden" preserveAspectRatio="none"><use href="#building-page"/></symbol>')
    return ''.join(symbols)


def build_atlas(source=PLATE_FOLDER / '无字地理画芯.webp', standalone=False):
    folder = Path(__file__).resolve().parent
    atlas = (folder / '九国总图模板.html.in').read_text(encoding='utf-8')
    world, _ = surveyed_world()
    menu = folder.parents[2] / 'Assets/Art/UI/Menu'
    city_template = (folder / '帝都模板.html.in').read_text(encoding='utf-8')
    palette_start = city_template.index('#logres-capital-plan,#wyrm-human-realms{')
    palette_end = city_template.index('</style>', palette_start)
    defs, shapes, labels, details = capital.city_drawing(include_margins=False, pixel_roofs=True)
    projection = capital.plan['coordinateSystem']
    anchor = next(c['point'] for realm in world['kingdoms'] for c in realm['cities']
                  if c['id'] == 'nvp-central-c1')
    x, y = enlarged(projection['worldOrigin'], anchor)
    scale = projection['worldUnitsPerLocalUnit'] * CITY_SCALE
    city = (f'<g data-logres-drawing="">{defs}'
            f'<g data-lr-local="" transform="translate({x} {y}) scale({scale:.12f})">'
            f'{shapes}</g></g>')
    borough_notes = {}
    for district in capital.plan['features']:
        if district['kind'] == 'borough':
            model = district.get('historicalModel', '')
            caption = f'布局原型为{model}，' if model else ''
            borough_notes[district['id']] = f"{caption}约 {district['areaKm2']:g} 平方公里。{district['description']}"
    data = dict(names=load_city_names(world), views=details['views'], viewNames=details['viewNames'],
                labels=[[mark['id'], mark['name'], mark['p'], mark['levels'],
                         mark['rank'], int(mark['water'])] for mark in labels],
                origin=[x, y], unit=scale,
                targets=details['targets'], boroughs=details['boroughs'], boroughNotes=borough_notes)
    seats = [{k: v for k, v in plan.items() if k not in ('sources', 'section', 'route', 'model')}
             for plan in load_plans() + load_towns() + load_provinces()]
    for plan in seats:
        plan['worldScale'] *= CITY_SCALE
        # 地块、田界及岸面由与 Unity 相同的程序绘制。只保留计划中的图纸底色供城图识别。
        plan['land'] = plan['land'][:1]
        if not standalone:
            # 小窗只显示题名。未显示的城史和选址说明留在底稿、完整离线页中，给地形画面留出容量。
            for key in ('logic', 'seats'):
                plan.pop(key, None)
            for key in ('lines', 'wards', 'sites', 'plots', 'mapLabels'):
                if key in plan:
                    plan[key] = [{k: v for k, v in item.items() if k != 'note'} for item in plan[key]]
    seat_atlas = (SEAT_FOLDER / '总图王都近景.js').read_text(encoding='utf-8')
    waterways = world['geography']
    lake = next(item for item in waterways['inlandWaters'] if item['id'] == 'capital-sacred-lake')
    art = menu.parent / 'Map'
    map_data = menu.parents[2] / 'GameData' / 'Map' / 'HumanRealms'
    atlas_data = json.loads((map_data / 'Atlas.json').read_text(encoding='utf-8'))
    places = json.loads((map_data / 'PlaceIcons.json').read_text(encoding='utf-8'))
    if atlas_data.get('cityScale') != CITY_SCALE:
        raise ValueError('请先重新导出 Unity 地图，确保城幅比例与沿岸数据同步')
    city_widths = {city['id']: (city['maxX'] - city['minX']) * CITY_SCALE for city in atlas_data['cities']}
    icons = place_symbols(art / 'HumanRealmsPlaceIcons.png', places)
    icons += roof_symbols(art / 'HumanRealmsBuildingRoofs.png')
    lake_plan = PLATE_FOLDER.parent / '蓝湖城-码头至朝圣石阶草图.json'
    blue = json.loads(lake_plan.read_text(encoding='utf-8'))
    roof_map = web_index(atlas_data, seats, {f['id'] for f in capital.plan['features']}, blue,
                         projection['worldOrigin'], projection['metersPerUnit'])
    with Image.open(art / 'HumanRealmsStreetPaper.png') as page:
        for k in range(8):
            ix, iy = k % 4 * 128, k // 4 * 128
            ink = page.crop((ix, iy, ix+128, iy+128)).convert('RGB')
            icons += (f'<image id="street-tile-{k+1}" width="128" height="128" style="image-rendering:pixelated" '
                      f'href="data:image/webp;base64,{lossless_webp(ink)}"/>')
    roof_index = encode_layer(json.dumps(roof_map, separators=(',', ':')))
    renderer = "const buildingArt=JSON.parse(await inflateMap('" + roof_index + "'));\n" + """
 function stampRoof(parent,cell,x,y,width,height,transform){
  const attrs={href:'#building-'+cell,x,y,width,height,'pointer-events':'none','data-roof':cell};
  if(transform)attrs.transform=transform;
  return sEl('use',attrs,parent);
 }
"""
    renderer += (PLATE_FOLDER / '城内建筑/街面.js').read_text(encoding='utf-8')
    seats_json = json.dumps(seats, ensure_ascii=False, separators=(',', ':'))
    shore = []
    for water in waterways['inlandWaters']:
        water_color = '#c5d9d5' if water.get('surface') == 'ice' else '#86adae'
        shore.append(f'<path d="{water["path"]}" fill="{water_color}" stroke-width=".9" vector-effect="non-scaling-stroke"/>')
    channels = [f'<path d="{river["path"]}" fill="none" stroke="#86adae" stroke-width="{river["channelMaskWidth"]}" data-course="{river["kind"]}" vector-effect="non-scaling-stroke"/>'
                for river in waterways['watercourses']]
    channels.extend(shore)
    colors = {'sea': '#a9baad', 'bank': '#dec99c', 'channel': '#86adae'}
    for item in atlas_data['geography']:
        if item['kind'] not in colors:
            continue
        d = path(zip(item['points'][::2],item['points'][1::2]))
        color = colors[item['kind']]
        channels.append(f'<path id="{item["id"]}" d="{d}" fill="{color}" stroke="none"/>')
    for coast in [waterways['mainland'], *waterways['islands']]:
        channels.append(f'<path d="{coast["path"]}" fill="none" stroke="#738f85" '
                        'stroke-width=".9" vector-effect="non-scaling-stroke"/>')
    survey = '<g id="regional-water" fill="none" stroke="#829e97" stroke-linejoin="round" stroke-linecap="round">' + ''.join(channels) + '</g>'
    atlas = pack_realm_data(atlas, world)
    replacements = {
        **terrain_layers(art, standalone),
        '__POLITICAL_WASH__': political_texture(art / 'HumanRealmsTerritories.png', 1000, 78, standalone),
        '__FLAG_IMPRINTS__': political_texture(art / 'HumanRealmsFlagImprints.png', 2000 if standalone else 1000, 84, standalone),
        '__OVERVIEW_BORDERS__': political_texture(art / 'HumanRealmsOverviewBorders.png', 2000 if standalone else 1100, 88, standalone),
        '__SHARED_BORDERS__': shared_borders(atlas_data),
        '__IMPERIAL_LAKE__': json.dumps(dict(name=lake['name'], point=lake['labelPoint'],
                                             note=lake['description']),ensure_ascii=False),
        '__LEGEND_PAPER__': menu_emblem(menu / 'parchment-background.png', 250),
        '__INK_GLYPHS__': legend_symbols(PLATE_FOLDER / '像素原件/地图图例.png'),
        '__PLACE_ICONS__': icons,
        '__ROOF_RENDERER__': renderer,
        '__CITY_SCALE__': str(CITY_SCALE),
        '__CITY_WIDTHS__': json.dumps(city_widths, separators=(',', ':')),
        '__SEAL_OFFSETS__': json.dumps(SEAL_OFFSETS, separators=(',', ':')),
        '__SURVEY_WATER__': encode_layer(survey),
        '__CITY_DATA__': encode_layer(json.dumps(data, ensure_ascii=False, separators=(',', ':'))),
        '__CITY_PALETTE__': city_template[palette_start:palette_end],
        '__CITY_ILLUSTRATION__': (folder / '绘制街坊.js').read_text(encoding='utf-8'),
        "await inflateMap('__CITY_GEOMETRY__')": (f"await inflateMap('{encode_layer(city)}')"
                                                  if standalone else pack_city_paths(city)),
        '__SEAT_ILLUSTRATION__': (SEAT_FOLDER / '绘制王都.js').read_text(encoding='utf-8'),
        '__SEAT_ATLAS__': seat_atlas.replace('__SEAT_PLANS__', encode_layer(seats_json)),
    }
    for marker, content in replacements.items():
        if atlas.count(marker) != 1:
            raise ValueError(f'九国地图模板缺少唯一插槽 {marker}')
        atlas = atlas.replace(marker, content)
    return paint_overview(atlas, source, standalone)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description='生成可进入九国各城近景的离线总图')
    parser.add_argument('output', type=Path)
    parser.add_argument('--standalone', action='store_true', help='将地图嵌入可直接用浏览器打开的阅图页')
    args = parser.parse_args()
    atlas = build_atlas(standalone=args.standalone)
    if args.standalone:
        shell = (PLATE_FOLDER / '离线阅图.html.in').read_text(encoding='utf-8')
        if shell.count('<!--ATLAS-->') != 1:
            raise ValueError('离线阅图模板需要一个地图插槽')
        atlas = shell.replace('<!--ATLAS-->', atlas)
    args.output.write_text(atlas, encoding='utf-8')

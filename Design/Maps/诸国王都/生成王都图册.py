"""从王都布局与九国原点生成独立图册。供九国总图复用同一批地物与比例。"""
import argparse
import json
import math
from pathlib import Path

FOLDER = Path(__file__).resolve().parent
LORE = '../../剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.5.txt'


def city_title(city):
    """图册用地理底稿里的现用题名。保留旧检索键供九国总图定位。"""
    return {k: city[k] for k in ('name', 'nameEn', 'oldLabel')}


def name_sources():
    return json.loads((FOLDER.parent / '九国舆图/城市双语登记.json').read_text(encoding='utf-8'))


def notes_title(city, record):
    if record['name'] != city['name'] or record['nameEn'] != city['nameEn']:
        raise ValueError(f"{city['name']}的地理底稿与双语登记不一致")
    if city['oldLabel'] == city['name']:
        return city['name'] + '（工作标签）'
    return f"{city['name']} / {city['nameEn']}"


def name_reference(record):
    if record.get('confirmation'):
        return f"[后续命名确认](../九国舆图/{record['confirmation']})"
    line = record.get('detailLine', record['sourceLine'])
    return f"[v2.5 §3.6.4]({LORE}#L{line})"

# 本表选取一段能在草图上循路辨认的街区，各项沿用布局 JSON 的街区名。
WARD_ROUTES = {
    '波赫洛亚': ('关门驿院', '高阶冬库', '岩屏下议场', '内坡王庭'),
    '阿拉塔': ('隘口驮站', '西扇矿工街', '校秤与矿市', '靠山旧采场'),
    '玛舒拉': ('侧沟脚店与低仓', '折坡脚夫里', '桥市与听讯庭', '上阶背阴岩廊'),
    '斯刻里亚': ('外港卸货埠', '验货与通译街', '换货市', '港契王庭'),
    '克瑞提亚': ('主岛候潮埠', '岛际货市', '公共庭街', '坡顶王廷'),
    '霍沙兰': ('东道驮队院', '老台集市', '王庭与议水院', '分水庭', '崖脚守泉院'),
    '阿瓦利恩': ('东湖浅船埠', '秤棚果酪市', '王堤议水街', '下河转船街'),
    '阿卡缇亚': ('运木坡坊', '鞍部谷货市', '界石公庭', '分脊王庭'),
}


def check_plan(plan, realm, city, coordinates):
    name = realm['name']
    if name not in WARD_ROUTES or plan['realm'] != name or plan['cityId'] != city['id']:
        raise ValueError(f'{name}的王都城点与地理底稿不符')
    x, y = city['point']
    if not (0 <= x <= coordinates['width'] and 0 <= y <= coordinates['height']):
        raise ValueError(f'{name}的城点超出九国画幅')
    if not math.isfinite(plan['kmWidth']) or plan['kmWidth'] <= 0:
        raise ValueError(f'{name}的图幅宽度必须为正数')
    points = [plan['anchor'], *(w['label'] for w in plan['wards']),
              *((s['x'], s['y']) for s in plan['sites'])]
    if any(len(p) != 2 or not (0 <= p[0] <= 1000 and 0 <= p[1] <= 660) for p in points):
        raise ValueError(f'{name}的城点、街区标签或建筑中心超出局部画幅')
    if not set(WARD_ROUTES[name]) <= {w['name'] for w in plan['wards']}:
        raise ValueError(f'{name}的街区路线使用了布局中不存在的名称')

    church = realm['church']
    inside = church['seatCityId'] == city['id']
    seats = [s for s in plan['sites'] if s.get('seat')]
    if len(seats) != int(inside):
        raise ValueError(f'{name}的总部标记与地理底稿的驻城不符')
    km_per_unit = coordinates['kmPerUnit']
    scale = plan['kmWidth'] / 1000 / km_per_unit
    if inside:
        offset = [seats[0]['x'] - plan['anchor'][0], seats[0]['y'] - plan['anchor'][1]]
        point = [c + delta * scale for c, delta in zip(city['point'], offset)]
        if math.dist(point, church['sanctuary']['point']) * km_per_unit > 0.001:
            raise ValueError(f'{name}的总部建筑中心距底稿位置超过一米')
    return scale


def load_plans():
    world = json.loads((FOLDER.parent / '人类九国地理底稿.json').read_text(encoding='utf-8'))
    result = []
    for realm in world['kingdoms']:
        if realm['id'] == 'nvp-central':
            continue
        city = next(c for c in realm['cities'] if c.get('isCapital'))
        plan = json.loads((FOLDER / (realm['name'] + '.json')).read_text(encoding='utf-8'))
        plan.update(worldPoint=city['point'], **city_title(city),
                    worldScale=check_plan(plan, realm, city, world['coordinateSystem']))
        result.append(plan)
    names = {p['realm'] for p in result}
    city_ids = {p['cityId'] for p in result}
    if len(result) != 8 or names != set(WARD_ROUTES) or len(city_ids) != 8:
        raise ValueError('图册须与九国底稿中洛格瑞恩以外的八座王都逐一对应')
    return result


def book(plans, imperial=False, *, provinces=False):
    template = (FOLDER / '王都图册.html.in').read_text(encoding='utf-8')
    art = (FOLDER / '绘制王都.js').read_text(encoding='utf-8')
    data = json.dumps(plans, ensure_ascii=False, separators=(',', ':')).replace('<', r'\u003c')
    options = {
        '__BOOK_ID__': 'imperial-town-plans' if imperial else 'eight-thrones',
        '__BOOK_TITLE__': '洛格瑞恩的三座城' if imperial else '八国王都布局',
        '__GALLERY_TITLE__': '三城并览' if imperial else '八城并览',
        '__MAP_LABEL__': '城市街区、道路与扩建地块' if imperial else '王都街区平面',
        '__DETAIL_HEADING__': '城址、路线与历史图据' if imperial else '城址、教会与历史图据',
        '__BOOK_STATE__': 'logres-towns' if imperial else 'royal-seats',
        '__PLOT_TOGGLE__': ('<label class="form-check"><input type="checkbox" checked '
                            'class="form-check-input" data-show-plots>标出预留地</label>') if imperial or provinces else '',
        '__COUNTRY_FILTER__': '',
        '__SHARED_DRAWING__': art,
        '__EIGHT_PLANS__': data,
    }
    if provinces:
        options.update({
            '__BOOK_ID__': 'eight-realm-cities',
            '__BOOK_TITLE__': '八国城镇图册',
            '__GALLERY_TITLE__': '本国各城',
            '__MAP_LABEL__': '街区、建筑与通行路线',
            '__DETAIL_HEADING__': '城址、路线与历史图据',
            '__BOOK_STATE__': 'provincial-cities',
            '__COUNTRY_FILTER__': '<label class="form-label">王国 <select data-kingdom class="form-select"></select></label>',
        })
    for key, value in options.items():
        template = template.replace(key, value)
    return template


def source_notes(plans):
    registry = name_sources()
    original = '../../剧情/恶龙酒馆_世界观与主线剧情全稿_Codex.txt'
    chapters = {}
    for number, line in enumerate((FOLDER / original).read_text(encoding='utf-8').splitlines(), 1):
        words = line.split()
        if words and words[0].startswith('4.') and words[0][2:].isdigit():
            chapters[words[0]] = number
    lines = ['# 八国王都布局与历史图据', '',
             '八座王都沿用九国底稿的城点。中英文名采用[整合稿 v2.5 的现用方案](../九国舆图/城市双语登记.json)，旧图标签仅供检索。瑙西托与克诺萨的王都选址仍待核准。街区、宫院和日常路线为设计提案。[九国地理底稿](../人类九国地理底稿.json) · [八城全图](八国王都全图.png)', '',
             '## 八城的尺度与原型', '',
             '下表为北向草图**整张画幅**的宽、高，包含城外水面、山坡或田野。尺寸取自本轮局部制图比例，城墙面积、行走耗时和人口仍待另行测算。放大后的成片屋顶表示居住密度，有名称的宫院、仓栈、石阶和码头各有图上位置。', '',
             '| 王国 | 王都方案 | 九国图旧标 | 草图宽 × 高（公里） | 历史参照 |',
             '| --- | --- | --- | ---: | --- |']
    for p in plans:
        title = notes_title(p, registry[p['cityId']])
        lines.append(f"| {p['realm']} | {title} | {p['oldLabel']} | {p['kmWidth']:g} × {p['kmWidth'] * .66:g} | {p['model']} |")
    lines += ['', '遗址测绘、发掘平面与探沟图用于判断可核实的空间关系。复原平面、立面、鸟瞰画和三维模型包含研究者对残缺部分的推断。哈图沙的城墙实拍记录的是现场复建段。各城下方列出所用图版以及实际借取的关系。', '']
    for p in plans:
        lines += [f"## {p['name']} · {p['realm']}王都", '',
                  p['logic'], '', p['seats'], '',
                  '**沿途街区**　' + ' → '.join(WARD_ROUTES[p['realm']]), '',
                  '**沿途设施与走法**　' + p['route'], '',
                  '**历史图据与取材**', '']
        for r in p['sources']:
            lines += [f"- {r['visual']} {r['take']} [{r['title']}]({r['url']})"]
        section = p['section']
        lines += ['', f"[布局坐标]({p['realm']}.json) · {name_reference(registry[p['cityId']])} · [旧稿第四卷 {section}]({original}#L{chapters[section]})", '']
    return '\n'.join(lines)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description='生成王都交互图册，可选同时输出带图据的设计稿。')
    parser.add_argument('output', type=Path)
    parser.add_argument('--notes', type=Path)
    args = parser.parse_args()
    plans = load_plans()
    args.output.write_text(book(plans), encoding='utf-8')
    if args.notes:
        args.notes.write_text(source_notes(plans), encoding='utf-8')

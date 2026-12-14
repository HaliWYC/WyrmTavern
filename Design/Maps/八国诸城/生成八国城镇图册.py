"""按九国地理底稿加载外围城市，校验教会投影，生成可缩放的城镇图册与逐城图据。"""
import argparse
import json
import math
import re
import sys
from pathlib import Path

FOLDER = Path(__file__).resolve().parent
MAPS = FOLDER.parent
sys.path.insert(0, str(MAPS / '洛格瑞恩诸城'))
from 生成三城图册 import read_town, book
from 生成王都图册 import LORE, name_reference, name_sources, notes_title


def read_world():
    return json.loads((MAPS / '人类九国地理底稿.json').read_text(encoding='utf-8'))


def load_provinces(world=None):
    world = world or read_world()
    towns = []
    seen = set()
    for k in world['kingdoms']:
        for c in k['cities']:
            path = MAPS / c['detailSketch']
            if c['id'] in seen or not path.is_file():
                raise ValueError(f"{k['name']}的{c['name']}城点重复或缺少城图")
            seen.add(c['id'])
            if path.parent.parent != FOLDER:
                continue
            p = read_town(k, c, world['coordinateSystem'])
            church = k['church']
            seats = [s for s in p['sites'] if s.get('seat')]
            if len(seats) != int(church['seatCityId'] == c['id']):
                raise ValueError(f"{c['name']}的教会总部与底稿不符")
            if seats:
                site = seats[0]
                pos = [a + (site[axis] - o) * p['worldScale']
                       for a, o, axis in zip(c['point'], p['anchor'], ('x', 'y'))]
                if (site['name'] != church['sanctuary']['name'] or
                    math.dist(pos, church['sanctuary']['point']) * world['coordinateSystem']['kmPerUnit'] > .001):
                    raise ValueError(f"{c['name']}的总部名称或地理投影不符")
            towns.append(p)
    return towns


def design_notes(world, plans):
    registry = name_sources()
    chapters = {m[1]: n for n, line in enumerate((MAPS.parent / '剧情' / '恶龙酒馆_世界观与主线剧情全稿_Codex.txt').read_text(encoding='utf-8').splitlines(), 1)
                if (m := re.match(r'^(4\.\d+)\s', line))}
    plan_by_id = {p['cityId']: p for p in plans}
    lines = ['# 帝国城市索引与八国城镇布局', '',
             f'九国地理底稿保留 31 处城址，点城名可打开对应城图。[整合稿 v2.5 §3.6.4]({LORE}#L1039) 与[后续命名确认](../九国舆图/灰帆港与石门城命名提案.md)合用，赫罗恩、阿尔戈、阿布尔已定名，28 处使用现用方案。旧标签用于检索既有文件。街区和建筑为布局草图，放大后沿用同一城点与北向。',
             '', '[十八城高清全图](八国城镇全图.png) · [城市双语登记](../九国舆图/城市双语登记.json) · [九国地理底稿](../人类九国地理底稿.json) · [八国王都](../诸国王都/八国王都布局与图据.md) · [洛格瑞恩三城](../洛格瑞恩诸城/三城布局与图据.md)', '',
             '| 王国 | 王都 | 其他主要城市 | 教会总部所在城市 |', '| --- | --- | --- | --- |']
    for k in world['kingdoms']:
        def entry(c):
            title = notes_title(c, registry[c['id']])
            return f"[{title}](../{c['detailSketch']})"
        capital = next(c for c in k['cities'] if c['isCapital'])
        others = '、'.join(entry(c) for c in k['cities'] if not c['isCapital'])
        ch = k['church']
        seat = (ch['sanctuary']['name'] + ' · ' + next(c['name'] for c in k['cities'] if c['id'] == ch['seatCityId'])) if ch else '八派在帝都设驻堂'
        lines.append(f"| {k['name']} | {entry(capital)} | {others} | {seat} |")
    lines += ['', '旧图的石门城对应阿布尔 / Abul，灰帆港对应阿尔戈 / Argo。两处保留原城址及历史检索键。', '',
              '下列各城均有两处临街预留地。图中青绿虚线为院界，圆点为接街入口。单栋建筑可在同城的 `sites` 中登记，并以 `plotId` 关联院地。道路、水岸和街区共用原有坐标。图幅宽度包含近郊和水面，屋群纹理表示街坊疏密。', '']
    for k in world['kingdoms']:
        cities = [c for c in k['cities'] if c['id'] in plan_by_id]
        if not cities:
            continue
        section = plan_by_id[cities[0]['id']]['section']
        lines += ['## ' + k['name'], '', f"[旧稿第四卷 {section}](../../剧情/恶龙酒馆_世界观与主线剧情全稿_Codex.txt#L{chapters[section]})", '']
        for c in cities:
            p = plan_by_id[c['id']]
            record = registry[c['id']]
            label = f"旧图标签「{p['oldLabel']}」" if p['oldLabel'] != p['name'] else '沿用工程标签'
            lines += [f"### {c['name']}", '', f"{label} · {name_reference(record)}", '',
                      p['logic'], '', p['seats'], '', '**进城路线**　' + p['route'], '',
                      '**预留院地**', '', *(f"- **{lot['name']}**　{lot['note']}" for lot in p['plots']), '',
                      '**历史原型与图据**　' + p['model'], '']
            for src in p['sources']:
                lines.append(f"- {src['visual']} {src['take']} [{src['title']}]({src['url']})")
            lines += ['', f"北向全幅宽 {p['kmWidth']:g} 公里。[编辑城图](../{c['detailSketch']})", '']
    return '\n'.join(lines)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description='生成八国外围城市的街区平面与图据')
    parser.add_argument('output', type=Path)
    parser.add_argument('--notes', type=Path)
    args = parser.parse_args()
    world = read_world()
    plans = load_provinces(world)
    args.output.write_text(book(plans, provinces=True), encoding='utf-8')
    if args.notes:
        args.notes.write_text(design_notes(world, plans), encoding='utf-8')

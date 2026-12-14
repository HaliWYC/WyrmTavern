"""将洛格瑞恩三座外围城市登记到同一比例尺，输出交互图册及图据。"""
import argparse
import json
import math
import sys
from pathlib import Path

FOLDER = Path(__file__).resolve().parent
MAPS = FOLDER.parent
sys.path.insert(0, str(MAPS / '诸国王都'))
from 生成王都图册 import book, city_title, name_reference, name_sources, notes_title


def read_town(kingdom, city, coordinates):
    source = MAPS / city['detailSketch']
    p = json.loads(source.read_text(encoding='utf-8'))
    if p['cityId'] != city['id'] or p['realm'] != kingdom['name']:
        raise ValueError(f"{source.name}与总图城点不一致")
    width = p['kmWidth']
    if not math.isfinite(width) or width <= 0:
        raise ValueError(f"{city['name']}的图幅宽度无效")
    plot_ids = {lot['id'] for lot in p['plots']}
    if len(plot_ids) != len(p['plots']) or any(not key for key in plot_ids):
        raise ValueError(f"{city['name']}的地块编号为空或重复")
    for site in p['sites']:
        if 'plotId' in site and site['plotId'] not in plot_ids:
            raise ValueError(f"{site['name']}引用了不存在的地块")
    pts = [p['anchor'], *(w['label'] for w in p['wards']), *([s['x'],s['y']] for s in p['sites']),
           *(lot[key] for lot in p['plots'] for key in ('label','access'))]
    if any(len(pt) != 2 or not (0 <= pt[0] <= 1000 and 0 <= pt[1] <= 660) for pt in pts):
        raise ValueError(f"{source.name}的入口或标记超出了图幅")
    if 'focusBox' in p:
        x,y,w,h = p['focusBox']
        if min(x,y) < 0 or min(w,h) <= 0 or x+w > 1000 or y+h > 660:
            raise ValueError(f"{source.name}的城区视窗超出了图幅")
    p.update(**city_title(city), worldPoint=city['point'], sketchFile=source.name,
             worldScale=width/1000/coordinates['kmPerUnit'])
    return p


def load_towns():
    geography = json.loads((MAPS / '人类九国地理底稿.json').read_text(encoding='utf-8'))
    kingdom = next(k for k in geography['kingdoms'] if k['id'] == 'nvp-central')
    towns = []
    for city in kingdom['cities']:
        if city.get('isCapital'):
            continue
        towns.append(read_town(kingdom, city, geography['coordinateSystem']))
    return towns


def design_notes(towns):
    registry = name_sources()
    lines = ['# 洛格瑞恩三城布局与图据', '',
             '帝都外围的三座城市分别照看跨河大桥、收储平原粮食和维护堤防。城名采用 v2.5 的现用方案，原图文件名保留功能标签，便于查找。城内分区、路网和图幅尺度仍为草图。成排的小屋顶示意街坊疏密，可逐栋定位的设施列在图册的「建筑与入口」中。[旧稿第四卷 4.3](../../剧情/恶龙酒馆_世界观与主线剧情全稿_Codex.txt#L443) · [四城命名讨论](../洛格瑞恩-四城命名与帝都布局.md) · [三城并排图](洛格瑞恩三城全图.png)', '']
    for p in towns:
        record = registry[p['cityId']]
        lines += ['## ' + notes_title(p, record), '', f"旧图标签「{p['oldLabel']}」 · {name_reference(record)}", '',
                  f"北向图幅宽 {p['kmWidth']:g} 公里，含近郊。{p['logic']}",
                  '', p['seats'], '', '**从城外走进去**　' + p['route'], '', '**可添建筑的院地**', '']
        for plot in p['plots']:
            lines.append(f"- **{plot['name']}**　{plot['note']}")
        lines += ['', '**历史图据**', '']
        for s in p['sources']:
            lines.append(f"- {s['visual']} {s['take']} [{s['title']}]({s['url']})")
        lines += ['', f"[可编辑的城图]({p['sketchFile']})", '']
    lines += ['## 日后加一栋建筑', '',
              '在图册的「定位」里选择一块可增建地，绿色虚线标出院界，圆点标出接街的门口。每块地在城市 JSON 的 `plots` 中有稳定的 `id`、边界 `d` 和入口 `access`。街道、街区轮廓、水面、实有建筑分层保存。', '',
              '沿用现有院地时，在同城 `sites` 增加一项，按相邻设施填 `name`、`kind`、`x/y`、`w/h` 和 `note`，再把 `plotId` 指向该院。将建筑轮廓收在院内，门面朝登记的入口；图册和九国总图会显示新建筑，并收起该处的预留标识。将来要在别处增设设施，也可以直接按其地形与街面放置。', '',
              '用本目录的 [图册生成器](生成三城图册.py) 重绘三城 HTML，`--notes 路径` 同时更新本页；再用[九国总图生成器](../帝都制图/生成九国总图.py)同步可放大近景。', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description='由共享的城区坐标绘制洛格瑞恩三城')
    parser.add_argument('output', type=Path)
    parser.add_argument('--notes', type=Path)
    args = parser.parse_args()
    plans = load_towns()
    args.output.write_text(book(plans, imperial=True), encoding='utf-8')
    if args.notes:
        args.notes.write_text(design_notes(plans), encoding='utf-8')

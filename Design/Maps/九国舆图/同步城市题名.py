"""按城点 ID 同步公开题名和地理底稿。--check 还核对 Unity 导出、教会落点与地点索引。"""
import argparse
import json
from pathlib import Path

from 城图衔接 import CITY_SCALE, enlarged

HERE = Path(__file__).resolve().parent
MAPS = HERE.parent
DATA = MAPS.parents[1] / 'Assets/GameData/Map/HumanRealms'


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def check_atlas(realm_names, cities):
    atlas = read(DATA / 'Atlas.json')
    if atlas.get('cityScale') != CITY_SCALE:
        raise ValueError('城图的投影比例需要与总图同步')
    labels = {item['id']: item for item in atlas['labels']}
    sheets = {item['id']: item for item in atlas['cities']}
    icons = {item['id'] for item in read(DATA / 'PlaceIcons.json')['entries']}
    temples = {key for key, item in labels.items() if item['kind'] == 'sanctuary'}
    if sheets.keys() != cities.keys() or icons != cities.keys() | temples:
        raise ValueError('城图、圣所和图例 ID 不一致')
    for key, item in realm_names.items():
        if (labels[key]['name'], labels[key]['nameEn']) != (item['name'], item['nameEn']):
            raise ValueError(f'{key} 国名不一致')
        if item['church']:
            sanctuary = item['church']['sanctuary']
            node = labels[key + '-sanctuary']
            x, y = sanctuary['point']
            host = min(item['cities'], key=lambda c: (x-c['point'][0])**2 + (y-c['point'][1])**2)
            if node['name'] != sanctuary['name'] or [node['x'], node['y']] != enlarged((x,y), host['point']):
                raise ValueError(f'{key} 圣所错位')
    for key, city in cities.items():
        if sheets[key]['kingdomId'] != city['kingdomId'] or labels[key]['kind'] != ('capital' if city['isCapital'] else 'city'):
            raise ValueError(f'{key} 所属国家或城市类型不一致')
        for node in [labels[key], sheets[key]]:
            if (node['name'], node.get('nameEn', '')) != (city['name'], city['nameEn']):
                raise ValueError(f'{key} 中英文题名不一致')
            if [node['x'], node['y']] != city['point']:
                raise ValueError(f'{key} 城址不一致')


def main(check):
    register = read(HERE / '城市双语登记.json')
    glossary = read(MAPS.parent / '剧情/双语专名登记.json')
    source = MAPS / '人类九国地理底稿.json'
    world = read(source)
    titles, cities = {}, {}
    realms = {k['id']: k for k in world['kingdoms']}
    for realm_id, realm in realms.items():
        if realm['name'] != glossary[realm_id]['name']:
            raise ValueError(f'{realm_id} 地图国家与登记不一致')
        realm['nameEn'] = glossary[realm_id]['nameEn']
        church = realm['church']
        if church:
            recorded = glossary['church.' + realm_id]
            if (church['name'], church['seatCityId']) != (recorded['name'], recorded['seatCityId']):
                raise ValueError(f'{realm_id} 教会驻地不一致')
        for city in realm['cities']:
            key = city['id']
            entry = register[key]
            seat = church['name'] if church and church['seatCityId'] == key else None
            if (key in titles or entry['kingdomId'] != realm_id or entry['kingdom'] != realm['name']
                    or entry['kingdomEn'] != realm['nameEn'] or entry['church'] != seat
                    or entry['isCapital'] != city['isCapital'] or entry['oldLabel'] != city['oldLabel']):
                raise ValueError(f'{key} 城点、旧标签或职能不符')
            # 历史图名与条件候选均留在设计索引，只有现用专名进入公开译名字段。
            label_only = entry['useLegacyLabel']
            if label_only and entry['name'] != city['oldLabel']:
                raise ValueError(f'{key} 仍应使用原标签')
            if not label_only and (not entry['name'] or not entry['nameEn']):
                raise ValueError(f'{key} 现用专名须同时登记中英文')
            titles[key] = '' if label_only else entry['name']
            city.update(name=entry['name'], nameEn=entry['nameEn'], nameStatus=entry['status'])
            cities[key] = dict(kingdomId=realm_id, **city)
            if label_only:
                cities[key]['nameEn'] = ''
            plan = read(MAPS / city['detailSketch'])
            plan_key = plan.get('cityId') or plan.get('parent', {}).get('cityId')
            if plan_key and plan_key != key:
                raise ValueError(f'{key} 错接城图 {plan_key}')
    if titles.keys() != register.keys() or len({c['name'] for c in cities.values()}) != len(cities):
        raise ValueError('有遗漏城点或重名，须核对迁移表')
    for path, obj in [(source, world), (HERE / '城市题名.json', titles)]:
        if read(path) != obj:
            if check:
                raise ValueError(f'须同步 {path}')
            path.write_text(json.dumps(obj, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    if check:
        check_atlas(realms, cities)
    print(f'核对 {len(realms)} 国、{len(cities)} 个城点，其中 {sum(bool(x) for x in titles.values())} 项使用专名。')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check', action='store_true')
    main(parser.parse_args().check)

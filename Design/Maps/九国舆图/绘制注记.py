"""九国舆图的城绘、疆界和题名。所有锚点使用地理底稿的原始坐标。"""

import json
import math
import re
from collections import defaultdict
from html import escape
from pathlib import Path


CITY_REGISTER = Path(__file__).with_name("城市题名.json")
POINT = re.compile(r"(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)")
FONT = "'Songti SC','Noto Serif CJK SC','Source Han Serif SC','STSong',serif"


def load_city_names(world):
    """取按城点 ID 登记的当前方案。空项由地图沿用原标签，条件候选不进入显示名。"""
    register = json.loads(CITY_REGISTER.read_text(encoding="utf-8"))
    cities = {c["id"]: c for kingdom in world["kingdoms"] for c in kingdom["cities"]}
    if register.keys() != cities.keys():
        raise ValueError(f"城市题名表与城址不一致 {sorted(register.keys() ^ cities.keys())}")
    names = {}
    for key, value in register.items():
        city = cities[key]
        if not isinstance(value, str) or (value.strip() or city["oldLabel"]) != city["name"]:
            raise ValueError(f"{key} 的题名和地理底稿不一致，请先运行同步城市题名.py")
        if value.strip():
            names[key] = value.strip()
    return names


# 城绘都以正门正中的地面为锚。灰棕为墨，陶红为屋顶，暖白为日照的墙面。
GLYPHS = """
<defs>
  <g id="ink-town" stroke="#483324" stroke-width=".48" stroke-linejoin="round" stroke-linecap="round">
    <path d="M-5.1,.65 Q-.8,-.2 5.3,.38 M-3.1,1.25l4.4,-.19" fill="none" opacity=".69" stroke-width=".36"/>
    <path d="M-4.15,-.2v-2.65l2.1,-1.34 2.01,1.18v3z" fill="#d8b489"/>
    <path d="M-4.86,-2.92l2.1,-2.61 1.65,.12 1.8,2.54-3.42,-.32-2.13,.63z" fill="#95664a"/>
    <path d="M-1.69,-.04v-5.27L.74,-6.45l1.71,1.02v5.29z" fill="#f0d9a4"/>
    <path d="M-2.16,-5.12l1.45,-2.65.96,-.42 2.81,2.88-2.97,-.31z" fill="#93543b"/>
    <path d="M-.06,-5.5l-.65,-2.27 M.17,-.18v-1.65q.48,-1 1.02,-.16v1.74 M-.54,-4.62v.72" fill="none"/>
    <path d="M2,-.07v-2.78l1.17,-1.05 1.61,.9v2.67z" fill="#e6c798"/>
    <path d="M1.54,-2.76l1.16,-1.89.82,-.22 1.83,2.06-1.8,-.26z" fill="#ad7953"/>
    <path d="M3.87,-1.94v.74 M-3.4,-1.77v.76" fill="none" stroke-width=".35"/>
  </g>
  <g id="ink-capital" stroke="#473022" stroke-width=".49" stroke-linejoin="round" stroke-linecap="round">
    <path d="M-7.6,.72q5.2,-.95 14.7,-.34 M-5.5,1.36l7.5,-.14" fill="none" stroke-width=".39" opacity=".79"/>
    <path d="M-4.7,-1.45V-6.5l1.63,-1.32 1.68,1.29v5.13z M1.23,-1.69v-5.27l1.81,-1.24 1.6,1.32v5.18z" fill="#e0c392"/>
    <path d="M-5.18,-6.24l1.44,-2.6.64,-.55 2.18,3.09-1.87,-.39z M.68,-6.71l1.68,-2.79.79,-.45 2,3.41-1.94,-.51z" fill="#93573d"/>
    <path d="M-1.64,-2.79v-5.09l1.7,-1.24L1.8,-7.83v4.99z" fill="#efd9a8"/>
    <path d="M-2.06,-7.7l1.35,-2.61.76,-.55 2.21,3.19L.13,-8.15z" fill="#915137"/>
    <path d="M.06,-10.81v-2.15l2.14,.55-2.04,.49 M-3.32,-5.51v1.35 M.11,-6.75v1.46 M2.96,-5.8v1.17" fill="none" stroke-width=".41"/>
    <path d="M-6.7,-.7v-3.3l1.35,-.35v.83l1.22,-.18v-.7l1.28,-.17v.79l1.34,-.18v-.91l1.37,-.16 1.4,.12v.87l1.36,.13v-.75l1.26,.15v.72l1.29,.15v-.8l1.3,.28V-.69L.03,.18z" fill="#ebcf9f"/>
    <path d="M-1.22,.02v-1.55q1.17,-2.31 2.38,0v1.58z" fill="#624735"/>
    <path d="M-6.15,-2.68l4.13,-.57 M2.04,-3.25l4.1,.57 M-5.29,-1.42l1.28,-.14 M3.34,-1.77l1.43,.18" fill="none" stroke-width=".27"/>
  </g>
  <g id="ink-imperial" stroke="#463022" stroke-width=".53" stroke-linejoin="round" stroke-linecap="round">
    <path d="M-11.4,1.06Q-.85,-.11 11.7,.77 M-8.5,1.71l8.3,-.18m1.5,.03 4.4,.12" fill="none" stroke-width=".42" opacity=".74"/>
    <path d="M-7.7,-1.79v-4.45l2.75,-1.36 2.18,1.04v4.83z M3.1,-1.71v-4.95l2.21,-1.11 2.47,1.14v5.29z" fill="#ddb783"/>
    <path d="M-8.54,-6.12q1.88,-.1 2.61,-2.41l1.2,-.36q.85,1.83 2.92,2.39l-3.34,.56z M2.05,-6.43q1.7,-.32 2.49,-2.54l1.12,-.26q.96,2.03 2.97,2.68l-3.12,.36z" fill="#995637"/>
    <path d="M-3.63,-3.4v-5.67l3.57,-1.38 3.84,1.25v5.9z" fill="#f1d69a"/>
    <path d="M-4.83,-8.68q2.81,-.49 3.78,-2.93l1.25,-.49q1.37,2.49 4.67,3.22L.04,-8.4z" fill="#9a5437"/>
    <path d="M-.02,-11.94v-1.55l1.95,.42-1.8,.43 M-2.3,-7.71v2.09 M-.03,-7.93v2.17 M2.24,-7.71v2.1" fill="none" stroke-width=".49"/>
    <path d="M-10.32,-.85v-2.67l1.05,-1.3 1.62,-.2 1.12,.89v.45l3.81,-.53v-1.34l2.53,-.66 2.8,.47v1.48l4.08,.41v-.49l1.07,-1.1 1.4,.11 1.12,1.24v3.14L.03,.36z" fill="#edcf98"/>
    <path d="M-4,-4.58q1.56,-.32 2.44,-1.71l1.44,-.4q1.65,1.63 3.99,1.93l-3.63,.38z M-10.62,-3.58l1.48,-1.74 1.16,-.25 1.67,1.45 M6.31,-4l1.52,-1.55 1.29,.08 1.55,1.89" fill="#925035"/>
    <path d="M-1.51,.11v-1.89q1.43,-2.47 2.8,-.13v2.12z" fill="#614331"/>
    <path d="M-8.67,-3.08v1.21 M8.45,-3.26v1.2 M-6.63,-2.16l3.86,-.43 M2.83,-2.6l3.41,.41 M-2.96,-.5v-1.07 M2.54,-.49v-.94" fill="none" stroke-width=".35"/>
  </g>
  <g id="ink-sanctuary" stroke-linejoin="round">
    <path d="M0,-4.85 .93,-1.27 3.64,.05 1.07,1.14 0,4.47 -1.01,1.26 -3.71,.05 -1.05,-1.27Z" stroke="#e9d8aa" stroke-width="1.35" fill="#ecd4a1"/>
    <path d="M0,-4.85 .93,-1.27 3.64,.05 1.07,1.14 0,4.47 -1.01,1.26 -3.71,.05 -1.05,-1.27Z" stroke="#5d412d" stroke-width=".51" fill="#c48b43"/>
    <path d="M0,-3.92v3.91l-2.79,.04 1.95,-1.06z M0,.01v3.36l.78,-2.38 1.93,-.9z" fill="#735337"/>
    <path d="M0,-1l.94,1.03-.98,1.17-.86,-1.17z" fill="#fae8b4"/>
  </g>
</defs>"""


# 编辑偏移只作用于制图注记，坐标不写回地理底稿。偏移保证圣所与其城镇可以分别读出。
SEAL_OFFSETS = {
    "nvp-crown": (10, -11), "nvp-crags": (-12, -10), "nvp-gorge": (12, -9),
    "nvp-tide": (-10, -10), "nvp-isles": (10, -9), "nvp-mesa": (10, -11),
    "nvp-lakes": (-11, -9), "nvp-green": (10, -11),
}

# (题名类别、基线中点、角度、字号、字距)。文字随底稿中的同 id 条目更新。
PHYSICAL_PLATES = {
    "nvp-northridge": ("ridge", 633, 68, 12, 9, 2.4),
    "nvp-greenridge": ("ridge", 666, 544, 11, 8.2, 2),
    "nvp-mainriver": ("river", 562, 339, -7, 9, 2.1),
    "nvp-lakeflow": ("river", 563, 419, 34, 8.2, 1.5),
    "nvp-stoneflow": ("river", 461, 212, 68, 8.1, 1.2),
    "west-bay": ("sea", 178, 366, -11, 12.3, 3.2),
    "lake-01": ("water", 878, 68, -5, 7.9, 1.1),
    "coastal-lagoon": ("water", 238, 429, 4, 7.7, .9),
    "nvp-crown-d1": ("earth", 862, 32, -7, 7.8, 1.5),
    "nvp-mesa-d1": ("earth", 178, 68, -7, 7.9, 1.4),
    "nvp-crags-d3": ("earth", 433, 185, -12, 7.8, 1.4),
    "nvp-central-d2": ("earth", 441, 255, 4, 7.8, 1.4),
    "nvp-gorge-d2": ("earth", 764, 268, -13, 7.9, 1.3),
    "nvp-lakes-d1": ("earth", 730, 489, 7, 7.8, 1.3),
    "nvp-green-d1": ("earth", 434, 550, -8, 7.9, 1.4),
}

COUNTRY_ANGLES = {"nvp-central": -4, "nvp-crown": -6, "nvp-crags": 4, "nvp-gorge": -5,
                  "nvp-tide": -7, "nvp-isles": -12, "nvp-mesa": 4, "nvp-lakes": 3,
                  "nvp-green": -4}


def boundaries_svg(kingdoms):
    rings = {}
    ownership = defaultdict(set)
    for kingdom in kingdoms:
        if kingdom["boundaryKind"] == "maritime":
            continue
        vertices = [tuple(map(float, pair)) for pair in POINT.findall(kingdom["boundaryPath"])]
        edges = list(zip(vertices, vertices[1:] + vertices[:1]))
        rings[kingdom["id"]] = edges
        for edge in edges:
            ownership[tuple(sorted(edge))].add(kingdom["id"])

    # 同一组接壤折线印一次。单边轮廓由海岸或图幅裁边表现。
    shared = []
    emitted = set()
    for edges in rings.values():
        continuing = False
        for a, b in edges:
            edge = tuple(sorted((a, b)))
            if len(ownership[edge]) < 2 or edge in emitted or a == b:
                continuing = False
                continue
            if not continuing:
                shared.append(f"M{a[0]:g},{a[1]:g}L")
            shared.append(f"{b[0]:g},{b[1]:g} ")
            continuing = True
            emitted.add(edge)
    paths = [f'<g id="ink-boundaries" fill="none" stroke-linejoin="round" stroke-linecap="round">'
             f'<path id="ink-land-frontiers" d="{"".join(shared)}" stroke="#84553d" '
             f'stroke-width=".82" stroke-dasharray="2.8 2.15" opacity=".72"/>']
    for kingdom in kingdoms:
        if kingdom["boundaryKind"] == "maritime":
            paths.append(f'<path d="{escape(kingdom["boundaryPath"], quote=True)}" stroke="#715f4d" '
                         'stroke-width=".69" stroke-dasharray=".65 3.7" opacity=".57"/>')
    return "".join(paths) + "</g>"


def label_box(x, y, width, height, angle=0):
    """从字面外接矩形计算旋转后的占位，在有正式题名后继续避让其他题签。"""
    sin, cos = math.sin(math.radians(angle)), math.cos(math.radians(angle))
    corners = [(x + dx * cos - dy * sin, y + dx * sin + dy * cos)
               for dx in (-width / 2, width / 2) for dy in (-height, height * .12)]
    return (min(p[0] for p in corners), min(p[1] for p in corners),
            max(p[0] for p in corners), max(p[1] for p in corners))


def intersects(box, other):
    return box[0] < other[2] and other[0] < box[2] and box[1] < other[3] and other[1] < box[3]


def inscription(value, x, y, angle, size, spacing, kind, arc=0):
    # 同一字号保留完整可选汉字，字面沿轻微的圆弧排列。
    colors = {"realm": "#493126", "earth": "#654b36", "ridge": "#634c3c",
              "sea": "#375a5b", "river": "#355a5c", "water": "#3b5c61", "city": "#402c22"}
    halo = 2.5 if kind == "realm" else 1.45
    common = (f'font-size="{size:g}" fill="{colors[kind]}" stroke="#eeddb4" '
              f'stroke-opacity=".76" stroke-width="{halo}" stroke-linejoin="round" '
              f'paint-order="stroke fill" text-anchor="middle"')
    if arc:
        chars = []
        half = (len(value) - 1) * (size + spacing) / 2
        for i, char in enumerate(value):
            dx = i * (size + spacing) - half
            ratio = dx / max(1, half)
            dy = arc * ratio ** 2
            tangent = math.degrees(math.atan(2 * arc * ratio / max(1, half)))
            chars.append(f'<text transform="translate({dx:.2f} {dy:.2f}) rotate({tangent:.2f})" '
                         f'{common}>{escape(char)}</text>')
        text_content = "".join(chars)
    else:
        text_content = f'<text letter-spacing="{spacing:g}" {common}>{escape(value)}</text>'
    return (f'<g data-ink-label="{escape(value, quote=True)}" transform="translate({x:g} {y:g}) '
            f'rotate({angle:g})">{text_content}</g>')


def place_city_label(city, value, occupied):
    x, y = city["point"]
    size, track = (8.1, .48) if city["isCapital"] else (7.5, .36)
    width = len(value) * (size + track)
    clearance = 14.3 if city["isCapital"] else 7.7
    step = width / 2 + clearance
    offsets = [(step, -.7), (-step, -.7), (0, 9.7),
               (step, 5.5), (-step, 5.5), (0, -15.2),
               (step, -8.5), (-step, -8.5), (0, 18)]
    best = None
    for dx, dy in offsets:
        box = label_box(x + dx, y + dy, width + 2, size + 1)
        overlap = sum(intersects(box, other) for other in occupied)
        overflow = max(0, 3 - box[0], box[2] - 997, 3 - box[1], box[3] - 677)
        score = overlap + overflow
        if best is None or score < best[0]:
            best = (score, box, dx, dy)
        if score == 0:
            break
    _, box, dx, dy = best
    occupied.append(box)
    return inscription(value, x + dx, y + dy, 0, size, track, "city")


def annotation_svg(world, *, working_names=False):
    """返回可嵌入的 <g>。印刷默认仅题正式城名；工作图可显式开启底稿的原型标记。"""
    names = load_city_names(world)
    kingdoms = world["kingdoms"]
    marks, seals, countries, natural, city_names, occupied = [], [], [], [], [], []
    for kingdom in kingdoms:
        kingdom_id = kingdom["id"]
        x, y = kingdom["labelPoint"]
        name = kingdom["name"]
        size = 19 if kingdom_id == "nvp-central" else 16.4
        if kingdom_id == "nvp-isles":
            size = 14.7
            # 原底稿的标点夹在两座港之间，向北让出背风港的题名位置。
            y -= 8
        angle = COUNTRY_ANGLES.get(kingdom_id, 0)
        track = 2.4 if kingdom_id == "nvp-central" else 1.8
        countries.append(inscription(name, x, y, angle, size, track, "realm", arc=1.35))
        occupied.append(label_box(x, y, len(name) * (size + track) + 3, size + 2, angle))
        for city in kingdom["cities"]:
            cx, cy = city["point"]
            if city["isCapital"]:
                symbol = "imperial" if kingdom_id == "nvp-central" else "capital"
            else:
                symbol = "town"
            radius = {"imperial": 12.1, "capital": 8.2, "town": 5.8}[symbol]
            high = 8.6 if symbol == "town" else 14
            occupied.append((cx - radius, cy - high, cx + radius, cy + 1.75))
            rank = {"imperial": "帝都", "capital": "王都", "town": "城市"}[symbol]
            caption = names.get(city["id"], f'{kingdom["name"]} · {rank}')
            if working_names and city["id"] not in names:
                caption += "（工作标记 · " + city["name"] + "）"
            marks.append(f'<g data-city-id="{city["id"]}" transform="translate({cx:.8f} {cy:.8f})">'
                         f'<title>{escape(caption)}</title><use href="#ink-{symbol}"/></g>')
        if kingdom.get("church"):
            shrine = kingdom["church"]["sanctuary"]
            cx, cy = shrine["point"]
            dx, dy = SEAL_OFFSETS.get(kingdom_id, (10, -10))
            occupied.append((cx + dx - 4.4, cy + dy - 4.9, cx + dx + 4.4, cy + dy + 4.8))
            # 城镇刻印最后盖住引线起点。星芒错印到邻近空白处，指线仍落在圣所的真实坐标。
            seals.append(f'<g data-sanctuary-for="{kingdom_id}" transform="translate({cx:.8f} {cy:.8f})">'
                         f'<title>{escape(kingdom["church"]["school"])} · {escape(shrine["name"])}</title>'
                         f'<path d="M0,0 Q{dx*.58:.2f},{dy*.2:.2f} {dx},{dy}" fill="none" '
                         f'stroke="#f2dfb1" stroke-width="1.44" opacity=".86"/>'
                         f'<path d="M0,0 Q{dx*.58:.2f},{dy*.2:.2f} {dx},{dy}" fill="none" '
                         f'stroke="#70523a" stroke-width=".57"/>'
                         f'<use href="#ink-sanctuary" x="{dx}" y="{dy}"/></g>')
    geographical_names = {}
    for features in world["geography"].values():
        if isinstance(features, list):
            for feature in features:
                if isinstance(feature, dict) and feature.get("name"):
                    geographical_names[feature["id"]] = feature["name"]
    for kingdom in kingdoms:
        geographical_names.update({r["id"]: r["shortName"] for r in kingdom["regions"]})
    for feature_id, (kind, x, y, angle, size, track) in PHYSICAL_PLATES.items():
        value = geographical_names.get(feature_id)
        if value:
            natural.append(inscription(value, x, y, angle, size, track, kind))
            occupied.append(label_box(x, y, len(value) * (size + track), size + 1, angle))
    # 正式城名拥有排版优先级。工作图中临时题签再避开正式题签。
    cities = [city for k in kingdoms for city in k["cities"]]
    for city in sorted(cities, key=lambda c: (c["id"] not in names, not c["isCapital"])):
        value = names.get(city["id"], city["name"] if working_names else "")
        if value:
            city_names.append(place_city_label(city, value, occupied))
    return (f'<g id="ink-annotations" font-family="{FONT}">{GLYPHS}{boundaries_svg(kingdoms)}'
            f'<g id="ink-physical-names">{"".join(natural)}</g>'
            f'<g id="ink-country-names" font-weight="700">{"".join(countries)}</g>'
            f'<g id="ink-sanctuaries">{"".join(seals)}</g>'
            f'<g id="ink-city-marks">{"".join(marks)}</g>'
            f'<g id="ink-city-names">{"".join(city_names)}</g></g>')

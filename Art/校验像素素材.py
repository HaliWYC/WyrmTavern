"""核对正式像素贴图的导入方式、轮廓覆盖率，以及城镇图集与可编辑原稿的对应关系。"""
import json
import re
from collections import Counter
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "Assets/Art"
PLACES = ROOT / "Design/Maps/九国舆图/地点图记/像素母稿"
# 等距大厅只允许制图脚本规定的光影和指示层色阶。人物、衣装、墙体仍逐像素检查硬边。
HALL_OVERLAYS = {
    "grid": {18, 136}, "selected": {59, 239}, "target": {87},
    "light": set(range(9, 91, 9)), "shadow": {75, 138},
    "shadow-bar": {56, 96}, "shadow-stairs": {56, 96}, "shadow-barrels": {80, 120},
    **{f"shadow-{name}": {80, 115, 120, 126, 158} for name in ("cards", "supper", "table")},
}
PAPER_MAP = {
    f"UI/Map/HumanRealms{layer}.png"
    for layer in ("Terrain", "TerrainPaper", "Territories", "FlagImprints", "OverviewBorders")
}
COVERAGE = {
    "FerryTavern/Trade/Keeper/trade-grid.png",
    "FerryTavern/Tiles/window-light.png", "FerryTavern/Tiles/hall-staff-gate.png",
    *(f"FerryTavern/Tiles/shadow-{name}.png" for name in ("stair", "small", "table")),
    "UI/Trade/parchment.png", "UI/Menu/injury-meridians.png",
    *(f"UI/Menu/Icons/injury-{part}.png" for part in ("torso", "feet", "hands", "head")),
}


def imported_setting(meta, key):
    return int(re.search(rf"^\s*{key}: (-?\d+)\s*$", meta, re.MULTILINE)[1])


def check_texture(path, stats):
    relative = path.relative_to(ART).as_posix()
    stats["贴图"] += 1
    if relative in PAPER_MAP:
        stats["制图底层"] += 1
        return
    meta = Path(str(path) + ".meta").read_text()
    if imported_setting(meta, "filterMode") != 0 or imported_setting(meta, "nPOTScale") != 0:
        raise ValueError(f"{relative} 未按原尺寸点采样")
    default, *platforms = meta.split("  - serializedVersion:")
    effective = [p for p in platforms if "buildTarget: DefaultTexturePlatform" in p or "overridden: 1" in p]
    if any(imported_setting(p, "textureCompression") for p in effective):
        raise ValueError(f"{relative} 导入时会发生有损压缩")
    with Image.open(path) as texture:
        if max(texture.size) > min(imported_setting(p, "maxTextureSize") for p in [default, *effective]):
            raise ValueError(f"{relative} 导入器会缩小原图")
        histogram = texture.convert("RGBA").getchannel("A").histogram()
    if path.parent == ART / "FerryTavern/Isometric" and path.stem in HALL_OVERLAYS:
        if {i for i in range(1, 255) if histogram[i]} != HALL_OVERLAYS[path.stem]:
            raise ValueError(f"{relative} 透明色阶与等距大厅绘制脚本不符")
        stats["有分级透明的纹理"] += 1
    elif sum(histogram[1:255]):
        if relative not in COVERAGE and not relative.startswith("UI/Menu/Frames/"):
            raise ValueError(f"{relative} 出现半透明像素，请核对轮廓或特效层")
        stats["有分级透明的纹理"] += 1
    else:
        stats["实色或硬边透明"] += 1


def check_forests():
    """核对图页顺序、留边、地块覆盖和概览与近景的对应关系。"""
    data = json.loads((ROOT / "Assets/GameData/Map/HumanRealms/TerrainDetail.json").read_text())
    source = (ROOT / "Assets/Resources/UI/HumanRealmsMap.asset").read_text()
    pages = re.search(r"^  forestPages:\n((?:  - .*\n?)+)", source, re.MULTILINE)
    bindings = re.findall(r"guid: (\w+)", pages[1]) if pages else []
    if len(bindings) != 2:
        raise ValueError("随身地图需要大区和城郊两页林地")
    total = 0
    for page, name in enumerate(("Ranges", "Outskirts")):
        path = ART / "UI/Map" / f"HumanRealmsForest{name}.png"
        meta = Path(str(path) + ".meta").read_text()
        if "guid: " + bindings[page] not in meta or imported_setting(meta, "enableMipMap"):
            raise ValueError(f"{name} 林地引用或多级纹理设置错误")
        with Image.open(path) as image:
            alpha = image.getchannel("A")
        near, far, bounds = {}, {}, []
        for band in data["bands"]:
            if "groves" not in band or band["page"] != page:
                continue
            level = far if band["stop"] else near
            for i in range(0, len(band["groves"]), 8):
                x, y, w, h, u, v, tw, th = band["groves"][i:i+8]
                key = (x, y, w, h)
                if key in level or not (0 < u < u+tw < alpha.width and 0 < v < v+th < alpha.height):
                    raise ValueError(f"{name} 林地重复或越界 {key}")
                if not alpha.crop((u, v, u+tw, v+th)).getbbox():
                    raise ValueError(f"{name} 林地无像素 {key}")
                if any(u+tw >= l and v+th >= t and u <= r and v <= b for l, t, r, b in bounds):
                    raise ValueError(f"{name} 林地图格重叠或缺少留边 {key}")
                bounds.append((u, v, u+tw, v+th))
                level[key] = (tw, th)
        if not near or near != {k: (w * 4, h * 4) for k, (w, h) in far.items()}:
            raise ValueError(f"{name} 的远近地块存在缺失或错位")
        total += len(near)
    return total


def check_streets(config, cities):
    """Unity 将街面图集按行读回，单格循环采样。街道和院地不能误用屋面。"""
    path = ART / "UI/Map/HumanRealmsStreetPaper.png"
    meta = Path(str(path) + ".meta").read_text()
    guid = re.search(r"^guid: (\w+)", meta, re.MULTILINE)[1]
    if ("streetPaper: {fileID: 2800000, guid: " + guid not in config or
            imported_setting(meta, "enableMipMap") or imported_setting(meta, "isReadable") != 1):
        raise ValueError("街面图集引用或读回设置错误")
    with Image.open(path) as source:
        page = source.convert("RGBA")
    if page.size != (512, 256) or page.getchannel("A").getextrema() != (255, 255):
        raise ValueError("街面图集尺寸或不透明度错误")
    tiles = {page.crop((x, y, x+128, y+128)).tobytes()
             for x in range(0, 512, 128) for y in (0, 128)}
    if len(tiles) != 8:
        raise ValueError("街面图格重复")
    lines = {"road": 6, "lane": 7, "bridge": 8}
    for city in cities:
        for s in city["shapes"]:
            tile = s.get("paving", 0)
            if s.get("concealed") and (s["kind"] != "building" or not s.get("roof")):
                raise ValueError(f"{city['name']} 隐藏了非房屋图层 {s['id']}")
            if not s["closed"] and tile != lines.get(s["kind"], 0):
                raise ValueError(f"{city['name']} 路面种类错误 {s['id']}")
            if tile and (s.get("roof") or not 1 <= tile <= (5 if s["closed"] else 8)
                         or not s.get("pitch", 0) > 0):
                raise ValueError(f"{city['name']} 街面落位错误 {s['id']}")


def check_building_sheet():
    """检查一格一画、纯白采样角、原地块与每个采样点的配对。"""
    path = ART / "UI/Map/HumanRealmsBuildingRoofs.png"
    meta = Path(str(path) + ".meta").read_text()
    config = (ROOT / "Assets/Resources/UI/HumanRealmsMap.asset").read_text()
    guid = re.search(r"^guid: (\w+)", meta, re.MULTILINE)[1]
    if ("buildingRoofs: {fileID: 2800000, guid: " + guid not in config or
            imported_setting(meta, "enableMipMap") or imported_setting(meta, "wrapU") != 1 or
            imported_setting(meta, "wrapV") != 1):
        raise ValueError("建筑图集引用或采样设置错误")
    grid = json.loads((ROOT / "Design/Maps/九国舆图/城内建筑/图格索引.json").read_text())
    n, cols, rows = grid["size"], grid["cols"], grid["rows"]
    with Image.open(path) as sheet:
        page = sheet.convert("RGBA")
    if (n, cols) != (96, 8) or page.size != (cols*n, rows*n) or page.getpixel((0, rows*n-1)) != (255,)*4:
        raise ValueError("建筑图格尺寸或左下白色采样点不符")
    colours, seen = {}, set()
    for cell in grid["cells"]:
        key = cell["id"]
        y, x = divmod(key-1, cols)
        tile = page.crop((x*n, y*n, x*n+n, y*n+n))
        bounds = tile.getchannel("A").getbbox()
        pixels = tile.tobytes()
        if (not bounds or min(bounds[:2]) < 1 or max(bounds[2:]) >= n or
                key in colours or pixels in seen or not 1 <= key <= rows*cols):
            raise ValueError(f"建筑格重复、空白或缺少留边 {cell['name']}")
        colours[key] = cell["rgb"]
        seen.add(pixels)
    atlas = json.loads((ROOT / "Assets/GameData/Map/HumanRealms/Atlas.json").read_text())
    check_streets(config, atlas["cities"])
    count = 0
    for city in atlas["cities"]:
        for shape in city["shapes"]:
            kind, key, cell = shape["kind"], shape["id"], shape.get("roof")
            if cell is None and kind != "building":
                continue
            allowed = (kind in ("building", "landmark") or
                       kind == "field" and key.startswith("yard-") or
                       kind == "quay" and key.startswith("pier-"))
            uv = shape.get("roofUV", [])
            if (not allowed or not shape["closed"] or cell not in colours or shape.get("rgb") != colours[cell]
                    or len(uv) != len(shape["points"]) or not all(0 <= v <= 1 for v in uv)):
                raise ValueError(f"{city['name']} 的建筑图格或轮廓坐标错误 {key}")
            count += 1
    return f"{len(seen)} 格，{count} 处"


def check_marker_sheet():
    index = json.loads((ROOT / "Assets/GameData/Map/HumanRealms/PlaceIcons.json").read_text())
    step = index["cellSize"]
    big = 256
    with Image.open(ART / "UI/Map/HumanRealmsPlaceIcons.png") as source:
        sheet = source.convert("RGBA")
    with Image.open(ART / "UI/Map/HumanRealmsPlaceDetails.png") as source:
        details = source.convert("RGBA")
    if sheet.size != (index["columns"] * step, index["rows"] * step):
        raise ValueError("概览图集尺寸与索引不一致")
    if details.size != (index["columns"] * big, index["rows"] * big):
        raise ValueError("高清图集尺寸与索引不一致")
    fingerprints = set()
    reference_palette = None
    atlas = json.loads((ROOT / "Assets/GameData/Map/HumanRealms/Atlas.json").read_text())
    sites = {c["id"] for c in atlas["cities"]}
    sites.update(s["id"] for s in atlas["labels"] if s["kind"] == "sanctuary")
    if Counter(e["id"] for e in index["entries"]) != Counter(sites):
        raise ValueError("城址、圣所和图记未一一对应")
    for entry in index["entries"]:
        key = entry["id"]
        if set(entry) != {"id", "cell"}:
            raise ValueError(f"{key} 的图记索引只应指定地点和图格")
        with Image.open(PLACES / (key + ".png")) as icon:
            if icon.mode != "P" or icon.size != (step, step) or icon.info.get("transparency") != 0:
                raise ValueError(f"{key} 概览应使用 128 图格和透明索引 0")
            reference_palette = reference_palette or icon.getpalette()
            if icon.getpalette() != reference_palette:
                raise ValueError(f"{key} 的色板与整套图记不一致")
            expected = icon.convert("RGBA")
        y, x = divmod(entry["cell"], index["columns"])
        actual = sheet.crop((x * step, y * step, (x + 1) * step, (y + 1) * step))
        if expected.tobytes() != actual.tobytes():
            raise ValueError(f"{key} 的图集与原稿不符")
        if actual.tobytes() in fingerprints or not actual.getbbox():
            raise ValueError(f"{key} 的概览图记为空或与另一个地点重复")
        fingerprints.add(actual.tobytes())
        with Image.open(PLACES.parent / "高清像素母稿" / (key + ".png")) as master:
            if (master.size != (big, big) or master.mode != "P" or master.info.get("transparency") != 0
                    or master.getpalette() != reference_palette):
                raise ValueError(f"{key} 须用整套图记共用的 256 索引色网格")
            original = master.convert("RGBA")
            # 检测 2 倍或 4 倍复制的像素块，包括整体平移过的旧图。
            data = master.tobytes()
            for axis in (data, master.transpose(Image.Transpose.TRANSPOSE).tobytes()):
                changes = [0, 0]
                for i, (a, b) in enumerate(zip(axis, axis[1:]), 1):
                    if a != b and i % big:
                        changes[i % 2] += 1
                if min(changes) < 0.15 * sum(changes):
                    raise ValueError(f"{key} 的色块边缘集中在倍增网格，请检查母稿")
        cell = details.crop((x * big, y * big, (x + 1) * big, (y + 1) * big))
        if original.tobytes() != cell.tobytes():
            raise ValueError(f"{key} 的高清图集与 256 母稿不符")
    return len(index["entries"])


if __name__ == "__main__":
    counts = Counter()
    for asset in sorted(ART.rglob("*.png")):
        check_texture(asset, counts)
    for label, count in counts.items():
        print(f"{label} {count}")
    print(f"逐格与图集相符的地点 {check_marker_sheet()}")
    print(f"概览与近景同址的林地 {check_forests()}")
    print(f"城内建筑与设施 {check_building_sheet()}")

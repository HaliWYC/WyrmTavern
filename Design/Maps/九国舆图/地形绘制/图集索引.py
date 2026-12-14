"""从装版脚本的格序生成 Unity 地形切片、资源引用和中文对照图。需 Node 与 Pillow。"""

import json
import re
import subprocess
from pathlib import Path
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parents[3] / "Assets"
ART = ASSETS / "Art/UI/Map"
DATA = ASSETS / "GameData/Map/HumanRealms"
MAP = ASSETS / "Resources/UI/HumanRealmsMap.asset"
SYMBOLS = ART / "HumanRealmsTerrainSymbols.png"
PAPER = ART / "HumanRealmsTerrainPaper.png"
DETAIL = DATA / "TerrainDetail.json"
SIZE, COLS, ROWS = 128, 8, 4

# 对照图按题材分组，Unity 和地图使用装版脚本中的格号。
GROUPS = (
    ("山地", "#905137", (
        ("snowSpire", "雪峰"), ("snowMassif", "群峰冰斗"), ("snowShelf", "积雪崖台"),
        ("granite", "高山"), ("crag", "层岩峡壁"), ("mesa", "红土台地"),
        ("foothill", "丘陵"), ("dunes", "沙丘"))),
    ("林木", "#52613e", (
        ("fir", "冷杉"), ("pines", "松林"), ("snowFir", "雪杉"), ("frostWood", "覆雪针林"),
        ("oak", "橡树"), ("grove", "橡树林"), ("cypress", "柏树"), ("palm", "椰林"))),
    ("水岸", "#3e6669", (
        ("willow", "垂柳"), ("reeds", "香蒲"), ("spring", "山泉瀑布"), ("riffle", "浅滩水纹"),
        ("shoal", "浅礁"), ("stacks", "海蚀柱"), ("breakers", "浪花"), ("floes", "浮冰"))),
    ("沿途", "#714536", (
        ("field", "麦田"), ("pasture", "牧场围栏"), ("heather", "山花"), ("post", "路标"),
        ("snowRocks", "覆雪乱石"), ("cairn", "石堆路标"), ("lantern", "引路灯"), ("steps", "朝圣石阶"))),
)


def meta(asset):
    return asset.with_name(asset.name + ".meta")


def guid(asset):
    # Unity 的已有 GUID 不随重绘改变。初次生成时同一路径给出同一标识。
    path = meta(asset)
    if path.exists():
        return re.search(r"^guid: ([a-f0-9]{32})$", path.read_text(), re.M)[1]
    return uuid5(NAMESPACE_URL, "WyrmTavern/Assets/" + asset.relative_to(ASSETS).as_posix()).hex


def write_if_changed(path, text):
    if not path.exists() or path.read_text() != text:
        path.write_text(text, encoding="utf-8")


def sprite_meta(keys):
    # 沿用地点图集的导入设置。图案按名称分配 ID，调整格序仍能保留引用。
    template = meta(ART / "HumanRealmsPlaceIcons.png").read_text()
    settings = template[template.index("  externalObjects:"):template.index("    sprites:")]
    for key, value in {"spriteMode": 2, "enableMipMap": 0, "filterMode": 0,
                       "textureCompression": 0, "spritePixelsToUnits": SIZE}.items():
        settings = re.sub(rf"{key}: \d+", f"{key}: {value}", settings)
    entries, sprites, table = [], [], []
    identifier = guid(SYMBOLS)
    for i, key in enumerate(keys):
        # PNG 的第一行位于顶端，Sprite 的 rect 从左下角量起。
        row, col = divmod(i, COLS)
        sprite_id = uuid5(NAMESPACE_URL, identifier + "/" + key).hex
        local_id = int(sprite_id[:15], 16)
        entries.append(f"  - first:\n      213: {local_id}\n    second: {key}")
        table.append(f"      {key}: {local_id}")
        sprites.append(f"""    - serializedVersion: 2
      name: {key}
      rect:
        serializedVersion: 2
        x: {col * SIZE}
        y: {(ROWS - 1 - row) * SIZE}
        width: {SIZE}
        height: {SIZE}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      spriteID: {sprite_id}
      internalID: {local_id}
      outline: []
      physicsShape: []
      vertices: []
      indices:""")
    return "\n".join([
        "fileFormatVersion: 2", f"guid: {identifier}", "TextureImporter:", "  internalIDToNameTable:",
        *entries, settings + "    sprites:", *sprites, "    outline: []", "    physicsShape: []",
        "    nameFileIdTable:", *table, "  userData:", "  assetBundleName:", "  assetBundleVariant:", ""
    ])


def register(keys):
    write_if_changed(meta(SYMBOLS), sprite_meta(keys))
    for asset, template in [(PAPER, ART / "HumanRealmsTerrain.png"), (DETAIL, DATA / "PlaceIcons.json")]:
        text = re.sub(r"^guid: .+$", f"guid: {guid(asset)}", meta(template).read_text(), flags=re.M)
        if asset == PAPER:
            text = re.sub(r"filterMode: \d+", "filterMode: 1", text)
            text = re.sub(r"textureCompression: \d+", "textureCompression: 0", text)
        write_if_changed(meta(asset), "\n".join(line.rstrip() for line in text.splitlines()) + "\n")

    data = MAP.read_text()
    for field, asset, file_id in [("terrainSymbols", SYMBOLS, 2800000), ("terrainPaper", PAPER, 2800000),
                                  ("terrainDetail", DETAIL, 4900000)]:
        reference = f"  {field}: {{fileID: {file_id}, guid: {guid(asset)}, type: 3}}"
        if f"\n  {field}:" in data:
            data = re.sub(rf"^  {field}: .*", reference, data, flags=re.M)
        else:
            data = data.rstrip("\n") + "\n" + reference + "\n"
    write_if_changed(MAP, data)


def catalog(sheet, keys):
    """按图集原尺寸排印，使用游戏菜单的霞鹜文楷。"""
    def font(size):
        return ImageFont.truetype(str(ASSETS / "Art/UI/Menu/Fonts/LXGWWenKaiLite-Medium.ttf"), size)

    page = Image.new("RGB", (1520, 952), "#f5eddb")
    pen = ImageDraw.Draw(page)
    ink, rule = "#39291e", "#c6af8e"
    pen.text((46, 56), "九国舆图 · 地形图记", font=font(44), fill=ink, anchor="lm")
    pen.text((1474, 59), "三十二幅   ·   每格 128 × 128 像素", font=font(24),
             fill="#735e49", anchor="rm")
    group_font, label_font = font(30), font(24)
    for row, (name, tint, cells) in enumerate(GROUPS):
        top = 104 + row * 202
        pen.rectangle((36, top, 1484, top + 201), fill=("#f1e7d3", "#f6eedd")[row % 2])
        pen.line((36, top, 1484, top), fill=rule)
        pen.line((125, top + 20, 125, top + 182), fill="#d5c1a4")
        for offset, char in enumerate(name):
            pen.text((80, top + 80 + 37 * offset), char, font=group_font, fill=tint, anchor="mm")
        for y in (top + 42, top + 158):
            pen.polygon([(80, y - 4), (84, y), (80, y + 4), (76, y)], fill=tint)
        for column, (key, title) in enumerate(cells):
            sy, sx = divmod(keys.index(key), COLS)
            image = sheet.crop((sx * SIZE, sy * SIZE, (sx + 1) * SIZE, (sy + 1) * SIZE))
            center = 210 + column * 170
            page.paste(image, (center - SIZE // 2, top + 16), image)
            pen.text((center, top + 168), title, font=label_font, fill=ink, anchor="mm")
    pen.line((36, 912, 1484, 912), fill=rule)
    page.save(HERE / "地形素材一览.png", optimize=True)


if __name__ == "__main__":
    keys = json.loads(subprocess.check_output(["node", "装版.mjs"], cwd=HERE))
    labels = [key for _, _, group in GROUPS for key, _ in group]
    if sorted(labels) != sorted(keys) or len(set(keys)) != COLS * ROWS:
        raise ValueError("格号重复或对照图缺少题名")
    with Image.open(SYMBOLS) as sheet:
        if sheet.size != (COLS * SIZE, ROWS * SIZE):
            raise ValueError("地形图集尺寸与切片不符")
        catalog(sheet.convert("RGBA"), keys)
    register(keys)
    print(f"已核对 {len(keys)} 个图格，并生成地形素材一览及 Unity 索引。")

"""从现用图记重绘两张图表，并更新离线图册中的母稿与地图图格。"""

import argparse
import base64
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


HERE = Path(__file__).resolve().parent
PAPER, INK, MUTED, RULE = "#f5eddb", "#3c2f28", "#756150", "#ccba9e"
FONTS = (
    "/System/Library/Fonts/Supplemental/Songti.ttc",
    "/usr/share/fonts/opentype/noto/NotoSerifCJK-Regular.ttc",
)


def font(size):
    for path in FONTS:
        if Path(path).is_file():
            return ImageFont.truetype(path, size)
    raise RuntimeError("图例题名需要宋体或 Noto Serif CJK。")


def draw_icon(page, key, cx, cy, size):
    path = HERE / ("高清像素母稿" if size > 128 else "像素母稿") / f"{key}.png"
    with Image.open(path) as source:
        icon = source.convert("RGBA").resize((size, size), Image.Resampling.NEAREST)
        page.paste(icon, (cx - icon.width // 2, cy - icon.height // 2), icon)


def all_places(realms):
    page = Image.new("RGB", (1380, 1670), PAPER)
    pen = ImageDraw.Draw(page)
    pen.text((46, 22), "九国城池与圣堂", font=font(44), fill=INK)
    pen.text((1332, 54), "31 座城市  ·  8 处圣堂", font=font(22), fill=MUTED, anchor="rm")
    pen.line((40, 98, 1340, 98), fill=RULE, width=2)
    columns = [310, 519, 728, 937, 1218]
    for x, title in ((310, "帝都 · 王都"), (728, "各地城市"), (1218, "教会总部")):
        pen.text((x, 120), title, font=font(20), fill=MUTED, anchor="mm")
    realm_font, town_font = font(29), font(23)
    for row, realm in enumerate(realms):
        top = 143 + row * 161
        pen.rectangle((35, top, 1345, top + 160), fill=("#f1e8d6", "#f6eedd")[row % 2])
        pen.line((40, top, 1340, top), fill=RULE)
        pen.line((1072, top + 14, 1072, top + 146), fill="#dfd0b9")
        pen.text((52, top + 72), realm["name"], font=realm_font, fill=INK, anchor="lm")
        places = [(i, city["id"], city["name"]) for i, city in enumerate(realm["cities"])]
        shrine = (realm.get("church") or {}).get("sanctuary")
        if shrine:
            places.append((4, realm["id"] + "-sanctuary", shrine["name"]))
        for col, key, label in places:
            draw_icon(page, key, columns[col], top + 67, 128)
            pen.text((columns[col], top + 140), label, font=town_font, fill=INK, anchor="mm")
    pen.line((40, 1593, 1340, 1593), fill=RULE)
    pen.text((44, 1615), "四芒铜印标示圣所。地点题名沿用地理底稿，含工作名。", font=font(19), fill=MUTED)
    page.save(HERE / "九国城池与圣堂图例.png", optimize=True)


def city_sizes(realms):
    page = Image.new("RGB", (1020, 448), PAPER)
    pen = ImageDraw.Draw(page)
    names = {c["id"]: c["name"] for r in realms for c in r["cities"]}
    samples = (
        ("帝都", "nvp-central-c1", 96),
        ("王都", "nvp-crown-c1", 74),
        ("城市", "nvp-central-c2", 58),
    )
    for i, (rank, key, display_size) in enumerate(samples):
        cx = 170 + i * 340
        if i:
            pen.line((cx - 170, 22, cx - 170, 414), fill=RULE)
        pen.text((cx, 37), f"{rank} · {names[key]}", font=font(25), fill=INK, anchor="mm")
        draw_icon(page, key, cx, 177, 256)
        pen.line((cx - 88, 307, cx + 88, 307), fill=RULE)
        draw_icon(page, key, cx, 363, display_size)
    pen.text((510, 423), "下排为同一地图视角下的相对大小", font=font(17), fill=MUTED, anchor="mm")
    page.save(HERE / "城池三级图记对照.png", optimize=True)


def sync_gallery(realms, check):
    """保留每处的两张 Unity 实拍，只从现役目录取图。"""
    path = HERE / "高清原图与地图实拍.html"
    head, marker, rest = path.read_text(encoding="utf-8").partition("const records=")
    data, end, tail = rest.partition(";\nconst byId")
    if not marker or not end:
        raise ValueError("图册中未找到图记数据")
    rows = json.loads(data)
    names = {c["id"]: c["name"] for r in realms for c in r["cities"]}
    for realm in realms:
        shrine = (realm.get("church") or {}).get("sanctuary")
        if shrine:
            names[realm["id"] + "-sanctuary"] = shrine["name"]
    if len(rows) != len(names) or {row["key"] for row in rows} != set(names):
        raise ValueError("图册与九国底稿中的地点不一致，请补齐实拍后再生成")

    def embed(folder, key):
        raw = (HERE / folder / f"{key}.png").read_bytes()
        return "data:image/png;base64," + base64.b64encode(raw).decode("ascii")

    records = []
    for row in rows:
        key = row["key"]
        record = {k: row[k] for k in ("key", "realm", "name", "english", "caption", "pin", "near")}
        record["name"] = names[key]
        record["mini"] = embed("像素母稿", key)
        _, region, district = row["img"]
        record["img"] = [embed("高清像素母稿", key), region, district]
        records.append(record)
    if records != rows:
        if check:
            raise ValueError("图册中的地点和图记需要同步")
        payload = json.dumps(records, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
        path.write_text(head + marker + payload + end + tail, encoding="utf-8")
    print(f"已核对 {len(records)} 处图记的母稿、地图图格和题名。")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="只核对图册，不写文件")
    check = parser.parse_args().check
    kingdoms = json.loads((HERE.parents[1] / "人类九国地理底稿.json").read_text(encoding="utf-8"))["kingdoms"]
    sync_gallery(kingdoms, check)
    if not check:
        all_places(kingdoms)
        city_sizes(kingdoms)

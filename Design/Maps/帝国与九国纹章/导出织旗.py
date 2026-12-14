"""按整数像素倍率将索引色母稿导出为 Unity 的 768 × 512 通用旗。"""

import argparse
from io import BytesIO
from pathlib import Path

from PIL import Image


HERE = Path(__file__).resolve().parent
MASTERS = HERE / "织旗像素母稿"
SPRITES = HERE.parents[2] / "Assets/Art/Heraldry/CommonFlags"
FLAG_IDS = (
    "empire", "nvp-central", "nvp-crown", "nvp-crags", "nvp-gorge",
    "nvp-tide", "nvp-isles", "nvp-mesa", "nvp-lakes", "nvp-green",
)


def render(master):
    native_size = (384, 256)
    with Image.open(master) as image:
        if image.mode != "P" or image.size != native_size or "transparency" in image.info:
            width, height = native_size
            raise ValueError(f"{master.name} 需要 {width} × {height} 的不透明索引色母稿")
        texture = image.resize((768, 512), Image.Resampling.NEAREST)
        output = BytesIO()
        texture.save(output, format="PNG", optimize=True)
        return output.getvalue()


def has_same_pixels(target, png):
    if not target.exists():
        return False
    with Image.open(target) as actual, Image.open(BytesIO(png)) as expected:
        return (
            actual.size == expected.size
            and actual.convert("RGBA").tobytes() == expected.convert("RGBA").tobytes()
        )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="逐像素核对游戏贴图与母稿")
    args = parser.parse_args()
    mismatches = []
    for flag_id in FLAG_IDS:
        target = SPRITES / f"{flag_id}.png"
        png = render(MASTERS / target.name)
        if has_same_pixels(target, png):
            continue
        if args.check:
            mismatches.append(target.name)
        else:
            target.write_bytes(png)
    if mismatches:
        raise SystemExit("需要重新导出 " + "、".join(mismatches))
    print("已核对十面通用旗" if args.check else "已导出十面通用旗")


if __name__ == "__main__":
    main()

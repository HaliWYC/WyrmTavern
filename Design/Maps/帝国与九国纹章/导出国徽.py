"""将帝国与九国的透明像素盾徽母稿按两倍最近邻导出为独立 Unity 精灵。"""

import argparse
from io import BytesIO
from pathlib import Path

from PIL import Image

from 导出织旗 import FLAG_IDS as REALM_IDS, has_same_pixels


HERE = Path(__file__).resolve().parent
MASTERS = HERE / "国徽像素母稿"
SPRITES = HERE.parents[2] / "Assets/Art/Heraldry/CoatsOfArms"


def export_pixels(master):
    with Image.open(master) as image:
        clear = image.info.get("transparency")
        if image.mode != "P" or image.size != (384, 512) or not isinstance(clear, int):
            raise ValueError(f"{master.name} 需要 384 × 512 的单透明索引母稿")
        if image.convert("RGBA").getchannel("A").getextrema() != (0, 255):
            raise ValueError(f"{master.name} 需要可见盾徽与透明背景")
        output = BytesIO()
        image.resize((768, 1024), Image.Resampling.NEAREST).save(
            output, format="PNG", transparency=clear, optimize=True
        )
        return output.getvalue()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="只核对游戏精灵的像素和透明度")
    args = parser.parse_args()
    mismatches = []
    for realm in REALM_IDS:
        target = SPRITES / f"{realm}.png"
        png = export_pixels(MASTERS / target.name)
        if has_same_pixels(target, png):
            continue
        if args.check:
            mismatches.append(target.name)
        else:
            target.write_bytes(png)
    if mismatches:
        raise SystemExit("需要重新导出 " + "、".join(mismatches))
    print("已核对十面国徽" if args.check else "已导出十面国徽")


if __name__ == "__main__":
    main()

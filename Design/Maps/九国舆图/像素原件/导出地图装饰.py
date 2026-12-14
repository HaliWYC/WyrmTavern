"""把可逐格编辑的地图原件无损导出为已有 Unity 贴图尺寸。"""
import argparse
from pathlib import Path

from PIL import Image, ImageChops


HERE = Path(__file__).resolve().parent
ART = HERE.parents[3] / "Assets/Art/UI/Map"
EXPORTS = (
    ("地图图例.png", (128, 32), 4, "HumanRealmsSymbols.png"),
    ("龙栖驿亭.png", (418, 418), 3, "WyrmInnEngraving.png"),
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    for name, size, scale, filename in EXPORTS:
        with Image.open(HERE / name) as native:
            if native.mode != "P" or native.size != size or native.info.get("transparency") != 0:
                raise ValueError(f"{name} 的格数或透明索引不正确")
            rendered = native.resize(tuple(n * scale for n in size), Image.Resampling.NEAREST)
            if args.check:
                with Image.open(ART / filename) as asset:
                    diff = ImageChops.difference(rendered.convert("RGBA"), asset.convert("RGBA"))
                    if asset.size != rendered.size or any(band.getbbox() for band in diff.split()):
                        raise ValueError(f"{filename} 与母稿逐格不符")
            else:
                rendered.save(ART / filename, optimize=True)


if __name__ == "__main__":
    main()

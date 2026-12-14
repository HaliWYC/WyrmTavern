"""从 256 格索引母稿生成地图用图和两套图集。--check 只核对，不写文件。"""
import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parents[3] / 'Assets'
INDEX = ASSETS / 'GameData/Map/HumanRealms/PlaceIcons.json'
ART = ASSETS / 'Art/UI/Map'
MASTER_SIZE = 256


def overview(master, size):
    """以覆盖面积决定边缘，选用同一格内最具代表性的原稿实色。等距时按固定顺序取样。"""
    if size != 128:
        raise ValueError("地图图格应为 128 × 128")
    samples = np.asarray(master).reshape(size, 2, size, 2).transpose(0, 2, 1, 3)
    samples = samples.reshape(size, size, 4)
    opaque = samples != 0
    count = opaque.sum(axis=-1, dtype=np.int32)
    palette = np.array(master.getpalette(), dtype=np.int32).reshape(-1, 3)
    colors = palette[samples]
    total = (colors * opaque[..., None]).sum(axis=-2, dtype=np.int32)
    # 用整数分子比较距离。均值只参与选色，最终图片没有插值色。
    diff = colors * count[:, :, None, None] - total[:, :, None, :]
    score = (diff * diff).sum(axis=-1, dtype=np.int32)
    score[~opaque] = np.iinfo(np.int32).max
    chosen = np.take_along_axis(samples, score.argmin(axis=-1, keepdims=True), axis=-1)[:, :, 0]
    chosen[count < 2] = 0
    result = Image.frombytes('P', (size, size), chosen.tobytes())
    result.putpalette(master.getpalette())
    return result


def publish(path, expected, check):
    if not check:
        expected.save(path, transparency=0, optimize=True)
        return
    with Image.open(path) as actual:
        if (actual.mode != 'P' or actual.size != expected.size or actual.info.get('transparency') != 0
                or actual.getpalette() != expected.getpalette() or actual.tobytes() != expected.tobytes()):
            raise ValueError(f'图格或色表与 256 母稿不符 {path}')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check', action='store_true')
    check = parser.parse_args().check
    index = json.loads(INDEX.read_text(encoding='utf-8'))
    columns, rows, size = index['columns'], index['rows'], index['cellSize']
    seen, icons = set(), {}
    sheet = Image.new('P', (columns * size, rows * size))
    details = Image.new('P', (columns * MASTER_SIZE, rows * MASTER_SIZE))
    for entry in index['entries']:
        key, cell = entry['id'], entry['cell']
        if key in icons or cell in seen or not 0 <= cell < columns * rows:
            raise ValueError(f'地点图格重复或越界 {key} / {cell}')
        with Image.open(HERE / '高清像素母稿' / f'{key}.png') as master:
            if master.mode != 'P' or master.info.get('transparency') != 0 or master.size != (MASTER_SIZE,) * 2:
                raise ValueError(f'{key} 应当使用透明索引 0 及 256 格原生网格')
            if not seen:
                sheet.putpalette(master.getpalette())
                details.putpalette(master.getpalette())
            if master.getpalette() != sheet.getpalette():
                raise ValueError(f'{key} 与公共色表不一致')
            row, column = divmod(cell, columns)
            icons[key] = overview(master, size)
            for src, dest, step in [(master, details, MASTER_SIZE), (icons[key], sheet, size)]:
                bounds = src.getbbox()
                if not bounds or min(*bounds[:2], step - bounds[2], step - bounds[3]) < 1:
                    raise ValueError(f'{key} 的 {step} 图格须留透明像素')
                dest.paste(src, (column * step, row * step))
        seen.add(cell)
    for key, icon in icons.items():
        publish(HERE / '像素母稿' / f'{key}.png', icon, check)
    publish(ART / 'HumanRealmsPlaceIcons.png', sheet, check)
    publish(ART / 'HumanRealmsPlaceDetails.png', details, check)
    print(f'{"已核对" if check else "已拼合"} {len(icons)} 个地点，母稿 {MASTER_SIZE}，地图图格 {size}。')


if __name__ == '__main__':
    main()

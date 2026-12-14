"""Registered wardrobe pixels. One painted square spans three rig texels."""
from functools import lru_cache

import numpy as np
from PIL import Image


GRID = 3
# Shared ramps keep a face, a removable beard and the moving parts of a coat
# the same colour in every facing. Metal and the eyes each have a bright tip.
SWATCHES = """
291820 361c22 432329 542c2c 65372e 784538 89523d 9c6446 b17b56
5b2928 74362d 914535 ad5840 c3714e d4875b e49768 eca374 f1b785 f8ce9a
834334 9f5740 b96b49 e5a06c
692d30 883839 a34a42 c5604c df8058
504033 68523b 816545 9b7a51 b39267 d0b18a e6caa0 f8e2b2
48402c 5e5031 76633a 8e7945 a99254 c4ad68 dec780 f3dda0
36313b 47404c 5b535e 736974 8c8087 a99a9b c6b9b5 e2d4c9 f7ede0
414652 545b64 68757b 819096 9caaac bac6c4 dbe1d6
"""
PALETTE = np.array([list(bytes.fromhex(c)) for c in SWATCHES.split()], dtype=np.uint8)


@lru_cache(maxsize=1)
def colour_table():
    # The lookup is fixed across all sprites; it never adapts to an individual
    # pose. Match on the centre of each RGB bin, weighting luminance in green.
    bins = np.indices((32, 32, 32)).reshape(3, -1).T * 8 + 4
    colours = PALETTE.astype(np.int32)
    table = np.empty(len(bins), dtype=np.uint8)
    for start in range(0, len(bins), 1024):
        delta = bins[start:start+1024, None] - colours
        distances = (delta * delta) @ (3, 5, 2)
        table[start:start+1024] = np.argmin(distances, axis=1)
    for index, (red, green, blue) in enumerate((colours // 8).tolist()):
        table[(red * 32 + green) * 32 + blue] = index
    return table


def finish_cells(samples):
    rgb = samples[:, :, :3].astype(np.uint16) >> 3
    index = (rgb[:, :, 0] * 32 + rgb[:, :, 1]) * 32 + rgb[:, :, 2]
    result = np.zeros(samples.shape, dtype=np.uint8)
    solid = samples[:, :, 3] >= 128
    result[solid, :3] = PALETTE[colour_table()[index[solid]]]
    result[solid, 3] = 255
    return Image.fromarray(result)


def registered_frame(image):
    """Keep a common sample centre for all interchangeable layers."""
    if image.width % GRID or image.height % GRID:
        raise ValueError(f'Unregistered wardrobe frame: {image.size}')
    samples = np.asarray(image)[GRID//2::GRID, GRID//2::GRID]
    return finish_cells(samples).resize(image.size, Image.Resampling.NEAREST)


def posed_frame(box, image):
    """Rasterise a deformed silhouette on the stage grid before atlas packing."""
    if not box:
        return None, None
    left, top, right, bottom = box
    left -= left % GRID
    top -= top % GRID
    right += -right % GRID
    bottom += -bottom % GRID
    tile = Image.new('RGBA', (right - left, bottom - top))
    tile.paste(image, (box[0] - left, box[1] - top))
    tile = registered_frame(tile)
    bounds = tile.getbbox()
    if not bounds:
        return None, None
    return (left + bounds[0], top + bounds[1], left + bounds[2], top + bounds[3]), tile.crop(bounds)


def check_atlas(sheet, width, height, foot, label):
    """The sheet's tile origin may cut a square; its sole always lies on-grid."""
    permitted = {(*map(int, rgb), 255) for rgb in PALETTE} | {(0, 0, 0, 0)}
    colours = sheet.getcolors(len(permitted))
    if colours is None or any(colour not in permitted for _, colour in colours):
        raise ValueError(f'{label}: wardrobe palette or coverage mismatch')
    pixels = np.array(sheet).view(np.uint32).reshape(sheet.height, sheet.width)
    # Ignore seams between independently registered cells. Within each cell
    # only a boundary on the stage grid can carry a change of colour.
    x = np.arange(1, sheet.width) % width
    y = np.arange(1, sheet.height) % height
    locked_x = (x != 0) & ((x - foot['x']) % GRID != 0)
    locked_y = (y != 0) & ((y + foot['y'] - height) % GRID != 0)
    if (np.any(pixels[:, 1:][:, locked_x] != pixels[:, :-1][:, locked_x])
            or np.any(pixels[1:][locked_y] != pixels[:-1][locked_y])):
        raise ValueError(f'{label}: paint crosses the shared {GRID}×{GRID} grid')

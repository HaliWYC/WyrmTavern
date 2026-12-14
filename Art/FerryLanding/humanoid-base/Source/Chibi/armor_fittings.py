"""Fit reusable armor drawings to a registered outfit before posing its limbs."""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageOps


def outfit_recipes(layer_root):
    recipes = {}
    for path in sorted(layer_root.glob('*Outfit/fit.json')):
        recipe = json.loads(path.read_text())
        template = recipe['template']
        pieces = recipe['pieces']
        if not isinstance(template, str) or not template.endswith('Outfit'):
            raise ValueError(f'{path}: template must name a registered outfit')
        if not isinstance(pieces, list) or not pieces:
            raise ValueError(f'{path}: give the armor pieces in drawing order')
        if any(not isinstance(piece, str) or not piece or piece in ('.', '..') or
               Path(piece).name != piece for piece in pieces):
            raise ValueError(f'{path}: each piece must name a folder in Armor')
        recipes[path.parent.name] = (template, pieces)
    return recipes


def fit_outfit(template_views, pieces, armor_root, size):
    fitted = {}
    for view, registered in template_views.items():
        canvas = Image.fromarray(registered[:-1].reshape(size[1], size[0], 4))
        for piece in pieces:
            directory = armor_root / piece
            cover = directory / (view + '.cover.png')
            if cover.is_file():
                with Image.open(cover) as cut:
                    if cut.mode != 'L' or cut.size != size:
                        raise ValueError(f'{cover}: use a registered grayscale coverage mask of size {size}')
                    canvas.putalpha(ImageChops.multiply(canvas.getchannel('A'), ImageOps.invert(cut)))
            with Image.open(directory / (view + '.png')) as art:
                if art.mode != 'RGBA' or art.size != size:
                    raise ValueError(f'{art.filename}: use a registered transparent drawing of size {size}')
                canvas = Image.alpha_composite(canvas, art)
        rgba = np.array(canvas)
        rgba[rgba[:, :, 3] == 0] = 0
        fitted[view] = np.vstack((rgba.reshape(-1, 4), np.zeros((1, 4), dtype=np.uint8)))
    return fitted

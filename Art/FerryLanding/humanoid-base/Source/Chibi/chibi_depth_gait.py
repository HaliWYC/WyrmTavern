"""Pose the approaching and departing character from the registered wardrobe drawings.

The hem stays with the torso. Both legs are drawn behind it, with separate shin,
instep and sole surfaces. All coordinates refer to the original 336 × 432 image.
"""
from functools import lru_cache
import math

import numpy as np
from PIL import Image
from wardrobe_pixels import GRID


HEMS = {
    ('Body', 'Front'): (((112,337),(126,344),(153,346),(162,342),(169,334),(178,345),(206,346),(224,341)),349),
    ('Body', 'Back'): (((112,336),(127,343),(152,343),(164,337),(170,330),(178,342),(209,343),(225,339)),348),
    ('Hunter', 'Front'): (((109,322),(125,326),(153,331),(163,329),(169,318),(176,328),(193,331),(220,327)),342),
    ('Hunter', 'Back'): (((109,325),(128,327),(146,334),(154,331),(169,342),(181,339),(201,328),(222,326)),346),
    ('Veteran', 'Front'): (((105,329),(113,333),(139,337),(146,330),(165,332),(187,332),(216,330),(230,327)),341),
    ('Veteran', 'Back'): (((104,326),(124,330),(147,332),(170,333),(198,332),(219,329),(231,326)),341),
    ('Craftsman', 'Front'): (((104,337),(117,342),(141,347),(166,348),(194,347),(217,343),(229,338)),352),
    ('Craftsman', 'Back'): (((101,336),(116,341),(144,344),(161,344),(168,337),(176,344),(202,344),(219,340),(233,336)),350),
}


def garment(name):
    if name == 'Body':
        return name
    if name.endswith('Outfit'):
        return name.removesuffix('Outfit')
    return None


@lru_cache(None)
def hemline(family, view):
    outline, _ = HEMS.get((family, view), HEMS['Body', view])
    x, y = zip(*outline)
    return np.interp(np.arange(336), x, y)


def foot_colours(forefoot, skin):
    # Pick the material colours from this item in its own lighting. The broad
    # tread is darker than the vamp, with just a small pad/heel catching light.
    solid = forefoot[forefoot[:, :, 3] > 230, :3]
    if not len(solid):
        return None
    mid = np.median(solid, axis=0)
    if skin:
        return np.array([mid*(.76,.59,.62), mid*(.89,.76,.75), mid*(.97,.87,.84)], np.uint8)
    return np.array([mid*(.48,.57,.62), mid*(.62,.71,.72), mid*(.76,.84,.80)], np.uint8)


def foot_lane_outset(source, split):
    """Minimum fixed spacing that keeps both painted soles distinct when they pass."""
    inside_edges = []
    for lo, hi, inward in ((76, split, 1), (split, 260, -1)):
        ankle = np.flatnonzero(source[364,lo:hi,3] > 195)
        heel = np.flatnonzero(np.any(source[374:391,lo:hi,3] > 128, axis=0))
        if not len(ankle) or not len(heel):
            return 0
        axis = lo + (ankle[0] + ankle[-1]) / 2
        radius = (heel[-1] - heel[0] + 1) / 2
        inside_edges.append(axis + inward * radius)
    gap = inside_edges[1] - inside_edges[0]
    # Leave a whole transparent painted cell between the two shoes when one
    # passes the other. A one-texel opening vanishes on the wardrobe grid.
    return max(0, math.ceil((GRID - gap) / 2))


def leg_pixels(source, view, family, left, pose, dx, dy, cloth_edge, thigh_travel):
    """Return one shin and a rolling foot on a small registered pixel canvas."""
    lift, heel, toe = (pose[key] for key in ('lift','heel','toe'))
    sole = pose[view]
    tread_turn = toe if view == 'Front' else heel
    if view == 'Front':
        thickness = 34 - 9 * heel + 7 * toe
    else:
        thickness = 34 + 11 * heel - 5 * toe
    ankle = sole - thickness
    split = 169
    gap = 4
    lo, hi = (76, split) if left else (split, 260)
    foot_rows = source[374:391,lo:hi,3]
    filled_x = np.where(foot_rows.max(axis=0) > 195)[0]
    if not len(filled_x):
        return None
    centre = lo + (filled_x[0] + filled_x[-1]) / 2
    half_width = (filled_x[-1] - filled_x[0] + 1) / 2
    ankle_x = np.where(source[364,lo:hi,3] > 195)[0]
    axis = lo + (ankle_x[0] + ankle_x[-1])/2 if len(ankle_x) else centre
    y0 = 302 + dy
    x0 = lo - 12
    x1 = hi + 12
    y1 = math.ceil(sole) + 2
    if y1 <= y0:
        return None
    y, x = np.mgrid[y0:y1,x0:x1]
    _, thigh = HEMS.get((family,view), HEMS['Body',view])
    # The proximal shin disappears behind the hem on recovery, while the ankle
    # and shoe keep their thickness. An extended shin reveals more upper leg.
    sy = np.interp(y, [y0, ankle-14, ankle, sole-thickness*.58, sole-8, sole],
                   [thigh-2, 350, 365, 378, 390, 398]) if ankle-14 > y0 else np.interp(
                       y, [ankle,sole-thickness*.58,sole-8,sole], [365,378,390,398])
    thigh_span = np.flatnonzero(source[thigh,lo:hi,3] > 0)
    top = int(round(hemline(family, view)[round(axis)])) + 1
    # Carry the painted trouser and boot rows from their own hem to the
    # ankle. Repeating a row from the boot cuff made an extended leg
    # look like a thin, dark bar, even on a broad pair of trousers.
    root = top + dy + (cloth_edge[round(axis)] if cloth_edge is not None else 0)
    leg_length = max(1., ankle - root)
    section = np.clip((y - root) / leg_length, 0, 1)
    trouser_y = top + (365 - top) * section
    if cloth_edge is not None and ankle > root + 3:
        # The trouser cuff belongs to the moving knee even where a
        # stiff apron or coat conceals the top of the thigh.
        cuff = 351
        knee = np.clip(cuff + dy + 1.45 * thigh_travel,
                       root + .24 * leg_length, root + .86 * leg_length)
        trouser_y = np.interp(y, [root, knee, ankle], [top, cuff, 365])
    sy = np.where(y < ankle, trouser_y, sy)
    sy = np.clip(np.rint(sy).astype(int), 0, source.shape[0]-1)
    # A foot swinging towards/away from the camera points along the line of
    # travel. Correct the lateral flare in the original relaxed upright stance.
    # Both the approaching toe and the departing heel stay on the same
    # lane as their ankle. Only the upper thigh follows the pelvis.
    outset = foot_lane_outset(source, split)
    foot_x = axis + (-outset if left else outset)
    root_y = hemline(family, view)[round(axis)] + dy
    hip_weight = np.clip((min(root_y + 12, ankle) - y) / 12, 0, 1)
    # The cuff, ankle and heel have different centres in the relaxed
    # drawing. Register each whole row to the track as it passes the knee.
    # Clip the coat edges before measuring the covered thigh. Below the
    # instep, move the painted foot as a whole to keep its round shape.
    solid = source[top:378, lo:hi, 3] > 195
    if len(thigh_span) and top < thigh:
        solid[:thigh-top, :thigh_span[0]] = False
        solid[:thigh-top, thigh_span[-1]+1:] = False
    rows = np.flatnonzero(solid.any(axis=1))
    first_x = lo + solid[rows].argmax(axis=1)
    last_x = hi - 1 - solid[rows, ::-1].argmax(axis=1)
    row_mid = (first_x + last_x) / 2
    rest_x = np.interp(sy, np.append(top + rows, 378), np.append(row_mid, centre))
    xmove = foot_x - rest_x + (dx + axis - foot_x) * hip_weight
    # Pitch and perspective are expressed by exposing faces, not widening or
    # flattening the footprint. The back view narrows gently at the lifted heel.
    nx = (x-foot_x) / half_width
    sole_progress = np.clip((y-ankle)/thickness, 0, 1)
    shrink = 1 - (.09 if view == 'Back' else .03)*tread_turn*sole_progress
    sx = np.rint(centre+(x-xmove-centre)/shrink).astype(int)
    pixels = source[sy, np.clip(sx, lo, hi-1)].copy()
    pixels[(sx<lo)|(sx>=hi)|(y>sole)] = 0
    if len(thigh_span):
        # The jacket can still occupy the sides of the rest row. Restrict
        # the hidden root to the width of the first unobstructed thigh.
        pixels[(sy < thigh) & ((sx < lo+thigh_span[0]) | (sx > lo+thigh_span[-1]))] = 0

    # Turn the bottom surface towards the viewer. A lightly stepped arch and
    # rounded heel pad are painted inside the shoe's existing dark silhouette.
    band = tread_turn*(22 if view == 'Back' else 10)
    if band >= 3:
        edge = sole - 5 - band + np.floor(np.abs(nx)*3)*1.8
        interior = (y >= edge) & (y <= sole-gap) & (np.abs(nx) < .81) & (pixels[:,:,3]>220)
        if family == 'Body':
            # Keep the native dark rim of the heel/toes intact when the sole
            # turns towards the camera. Painting over that rim creates a
            # second bright foot-shaped stripe just below the first outline.
            skin = pixels[:,:,:3].astype(int)
            interior &= (skin[:,:,0]>113) & (skin[:,:,1]>56) & (skin[:,:,0]-skin[:,:,1]>34)
        colours = foot_colours(source[376:388, max(lo,round(centre-half_width*.54)):min(hi,round(centre+half_width*.54))],family=='Body')
        if colours is not None:
            patch_y = np.floor((y-edge)/3)*3
            patch_x = np.floor(np.abs(nx)*5)/5
            shades = np.where((patch_y<band*.67) & (patch_x<.8),1,0)
            shades[(patch_y < band*.40) & (patch_x < .58)] = 2
            pixels[interior,:3] = colours[shades[interior]]
    return (x0, y0), Image.fromarray(pixels)

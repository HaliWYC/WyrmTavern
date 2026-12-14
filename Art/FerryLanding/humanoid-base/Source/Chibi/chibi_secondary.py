"""Follow-through of loose fittings, sampled on the body clip's playback clock."""
import math

import numpy as np


# Non-looping clips carry their own acceleration and settling accents.
IMPULSES = {
    'Strike': (0., -.20, -.42, .74, .90, -.42, -.18, 0.),
    'Hit': (0., -.78, -.95, .38, .17, 0.),
    'Dodge': (0., -.27, -.92, .25, .32, 0.),
    'Jump': (0., -.28, .25, .91, .65, -.47, -.20, 0.),
    'Guard': (0., -.18, -.38, .12, .10, 0.),
    'Down': (0., -.14, -.31, -.64, -.85, .39, .12, 0.),
}


def secondary_swing(motion, frame, lag=0.):
    """Signed deflection of an accessory on a combat pose, with lag in frames."""
    keys = IMPULSES.get(motion)
    if keys is None or (frame == len(keys)-1 and keys[-1] == 0):
        return 0.
    return float(np.interp(frame-lag, range(len(keys)), keys))


# Tie and free tip on the original 336 x 432 hairstyle, with the width of
# its painted lock. The short-cropped veteran and concealed front ties stay fixed.
HAIR_TIPS = {
    ('HunterHair', 'Front'): ((217, 177), (239, 207), 15),
    ('HunterHair', 'Right'): ((124, 163), (92, 191), 17),
    ('HunterHair', 'Back'): ((168, 184), (168, 226), 19),
    ('CraftsmanHair', 'Right'): ((137, 173), (115, 197), 17),
    ('CraftsmanHair', 'Back'): ((169, 183), (169, 213), 17),
}


def loose_hair(pixels, name, view, motion, frame):
    tip = HAIR_TIPS.get((name, view))
    if tip is None:
        return pixels
    sway = secondary_swing(motion, frame, lag=1.4)
    if abs(sway) < .01:
        return pixels
    (ax, ay), (tx, ty), width = tip
    length = math.hypot(tx-ax, ty-ay)
    ux, uy = (tx-ax)/length, (ty-ay)/length
    pad = width+12
    x0, x1 = min(ax,tx)-pad, max(ax,tx)+pad+1
    y0, y1 = min(ay,ty)-pad, max(ay,ty)+pad+1
    y, x = np.mgrid[y0:y1, x0:x1]
    dx, dy = x-ax, y-ay
    along = dx*ux + dy*uy
    across = abs(dx*uy-dy*ux)
    bend = np.clip((along-5)/(length*.68), 0., 1.)
    bend *= np.clip((width+9-across)/8., 0., 1.)
    if name == 'HunterHair' and view == 'Front':
        # The braid shares its inner ink edge with the cheek/shoulder underlay.
        # Keep the join and its antialias pixels registered as the outer tip bends.
        bend *= np.clip((x-225)/15., 0., 1.)
    angle = math.radians(14) * sway * bend
    if view == 'Front':
        angle = -angle
    cs, sn = np.cos(angle), np.sin(angle)
    # Sample the entire moving outline, including its transparent neighbours.
    # The hairline, tie, ear and face retain their original pixels.
    sx = np.rint(ax+cs*dx+sn*dy).astype(int)
    sy = np.rint(ay-sn*dx+cs*dy).astype(int)
    result = pixels.copy()
    result[:-1].reshape(432,336,4)[y0:y1,x0:x1] = pixels[sy*336+sx]
    return result


def pose_hair_layers(layers, view, motion, frame):
    posed = layers.copy()
    for name, aspect in HAIR_TIPS:
        if aspect == view and name in layers:
            views = layers[name]
            posed[name] = {**views, view: loose_hair(views[view], name, view, motion, frame)}
    return posed

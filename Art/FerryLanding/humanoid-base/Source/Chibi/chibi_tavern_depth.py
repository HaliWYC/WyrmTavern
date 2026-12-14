"""Front and back projections of the tavern's eight-pose walk and ten-pose run."""
import math

import numpy as np
from PIL import Image

from bake_motion import TAVERN_GAITS
from chibi_depth_gait import garment, hemline, leg_pixels
from chibi_depth_torso import upper_layers
from chibi_outfit_motion import stitch_lining


# One left-foot cycle. Reach is along the floor; lift is clearance beneath the sole.
WALK = TAVERN_GAITS['Walk']['depth']
RUN = TAVERN_GAITS['Run']['depth']

# Last fixed row under the waistband, followed by how freely the lower panel
# rides over the thighs. The tab at the back of the hunter's cloak covers the
# centre of the coat; its point and the quiver remain on the shoulder rig.
WAISTS = {
    ('Body', 'Front'): (((0,300),(335,300)), .90),
    ('Body', 'Back'): (((0,300),(335,300)), .90),
    ('Hunter', 'Front'): (((0,293),(182,293),(199,299),(216,294)), .83),
    ('Hunter', 'Back'): (((100,296),(127,305),(151,327),(163,343),(180,343),
                          (198,330),(216,311),(236,296)), .83),
    ('Veteran', 'Front'): (((0,291),(148,291),(153,303),(180,303),(185,291)), .47),
    ('Veteran', 'Back'): (((0,300),(335,300)), .47),
    ('Craftsman', 'Front'): (((0,288),(335,288)), .64),
    ('Craftsman', 'Back'): (((0,291),(335,291)), .64),
}


def thigh_cloth(family, view, thighs):
    x = np.arange(336)
    pins, ease = WAISTS.get((family, view), WAISTS['Body', view])
    pinned = np.interp(x, *zip(*pins))
    edge = hemline(family, view)
    # Each cuff takes its own thigh's projection. Ease continuously across
    # the crotch or a single apron front, so its centre stays one piece.
    blend = np.clip((x - 146) / 46, 0, 1)
    blend = blend * blend * (3 - 2 * blend)
    shift = ((1 - blend) * thighs[True] + blend * thighs[False]) * ease
    room = np.maximum(edge - pinned, 0)
    shift *= np.clip((room - 3) / 21, 0, 1)
    return pinned, edge, np.clip(shift, -.38 * room, .38 * room)


def stitch_lap(image, edge, dx, dy):
    # A fine opening enclosed by both legs and the cloth is the hidden
    # crotch lining. Keep the open space between the legs and around the arms.
    mid = 169 + dx
    y = round(edge[169] + dy)
    stitch_lining(image, (mid - 14, y - 20, mid + 15, y + 30))


def render_depth(layers, view, motion, frame):
    from bake_motion import OFFSET

    cycle = WALK if motion == 'Walk' else RUN
    count = len(cycle['reach'])
    angle = frame * math.tau / count
    dy = cycle['hip'][frame % (count // 2)]
    dx = round(math.sin(angle) * (2 if motion == 'Walk' else 3))
    toward_camera = 1 if view == 'Front' else -1
    arm_phase = -math.cos(angle) * toward_camera
    feet = []
    thighs = {}
    for left, at in ((True, frame), (False, (frame + count // 2) % count)):
        reach = cycle['reach'][at]
        depth = reach * .7 * toward_camera
        foot = {key: cycle[key][at] for key in ('heel', 'toe', 'lift')}
        foot[view] = 398 + depth - foot['lift']
        if view == 'Front':
            foot[view] += max(0, -reach) * foot['heel'] * .16
        # Project the lower thigh onto the sprite, relative to the moving hip.
        thighs[left] = .36 * (depth - dy) - .19 * foot['lift']
        feet.append((depth, left, foot))
    feet.sort(key=lambda step: step[0])
    laps = {name: thigh_cloth(garment(name), view, thighs) for name in layers if garment(name)}
    upper = upper_layers(layers, view, motion, frame, dx, dy,
                         (arm_phase, -arm_phase), count, laps)

    result = {}
    for name, views in layers.items():
        image = upper[name]
        family = garment(name)
        if family:
            top = image
            image = Image.new('RGBA', (336, 462))
            source = views[view][:-1].reshape(432, 336, 4)
            for _, left, foot in feet:
                leg = leg_pixels(source, view, family, left, foot, dx, dy,
                                 cloth_edge=None if family == 'Body' else laps[name][2],
                                 thigh_travel=thighs[left])
                if leg:
                    offset, pixels = leg
                    image.alpha_composite(pixels, offset)
            image.alpha_composite(top)
            stitch_lap(image, laps[name][1] + laps[name][2], dx, dy)
        box = image.getbbox()
        if box:
            x, y = OFFSET
            result[name] = ((box[0] + x, box[1] + y, box[2] + x, box[3] + y), image.crop(box))
        else:
            result[name] = (None, None)
    return result

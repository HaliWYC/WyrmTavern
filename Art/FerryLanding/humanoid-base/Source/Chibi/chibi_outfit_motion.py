"""Pose loose tailoring within its registered wardrobe drawing, before the body pose.

Coordinates are in the same 112 × 144 rest space as the character rig. The masks
include a narrow band of the adjoining cloth so a moving hem has continuous ink.
Arms and legs are drawn separately by the locomotion baker.
"""
from functools import lru_cache
import math

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from chibi_secondary import secondary_swing


# (outline, attachment, free end, horizontal throw, vertical throw), in rig units.
# A line through the attachment perpendicular to the hanging direction stays pinned.
CLOTH = {
    ('Hunter','Front'): (
        (((25,72),(38,66),(54,76),(56,82),(43,88),(37,91),(27,98),(22,98)),(51,77),(26,95), 3.0,1.4),
        (((54,77),(70,64),(85,75),(88,97),(78,94),(69,91),(70,101),(61,93),(55,83)),(56,78),(71,98), 3.3,-1.5),),
    ('Hunter','Right'): (
        (((34,64),(53,64),(67,71),(73,79),(72,85),(63,85),(53,89),(45,99),(41,112),(34,111)),(65,78),(39,108), 4.6,2.3),),
    ('Hunter','Back'): (
        (((24,76),(34,67),(47,65),(57,72),(66,68),(77,69),(87,79),(86,96),(77,96),(61,112),(53,114),(43,104),(25,93)),(55,76),(56,110), 4.0,1.9),),
    ('Veteran','Front'): (
        (((39,96),(49,96),(48,107),(46,114),(36,113),(36,108)),(44,96),(40,111), 3.7,1.1),),
    ('Veteran','Right'): (
        (((58,94),(66,95),(66,112),(61,115),(56,113),(56,107)),(61,96),(61,112), 3.5,1.1),),
    ('Craftsman','Front'): (
        (((39,91),(72,91),(72,102),(76,114),(69,117),(45,117),(35,114),(38,104)),(55,92),(55,114), 2.8,1.2),),
    ('Craftsman','Right'): (
        (((61,91),(76,91),(77,116),(68,118),(57,115),(55,108)),(67,92),(65,115), 3.5,1.5),),
    ('Craftsman','Back'): (
        (((37,92),(76,92),(78,113),(69,117),(56,115),(50,117),(34,115)),(55,93),(56,115), 2.7,1.2),
        (((54,94),(58,95),(63,105),(62,109),(57,110),(55,103),(52,109),(47,109),(48,103)),(55,95),(54,108), 2.2,.9),),
}
# Segment on the painted quiver centreline, half-width, and actual fixed strap.
# The front and side drawings only show the fletching above the collar.
QUIVER = {
    'Front': ((27,60),(37,77),5.8,(36,75)),
    'Right': ((38,62),(46,76),4.8,(44,74)),
    'Back': ((83.5,63),(55.6,102),6.7,(68,84)),
}

# Source-space window includes travel at every silhouette edge and excludes feet.
SCALE = 3
X0, X1, Y0, Y1 = 17*SCALE, 95*SCALE, 52*SCALE, 123*SCALE
YY, XX = np.mgrid[Y0:Y1,X0:X1]
X, Y = (XX+.5)/SCALE, (YY+.5)/SCALE


def stitch_lining(image, box, ink=None):
    """Back a tiny, fully enclosed fabric seam with ink from the same garment."""
    patch = np.array(image.crop(box))
    alpha = np.pad(patch[:, :, 3], 1)
    # Flood the exterior first. Check diagonals too before touching a hole
    # so a narrow opening between two swinging limbs can show the floor.
    weak = alpha < 100
    region = Image.fromarray(weak.astype(np.uint8)*255).copy()
    ImageDraw.floodfill(region, (0,0), 0)
    interior = np.asarray(region) != 0
    def pocket(y, x, threshold, limit):
        cells = {(y,x)}
        queue = [(y,x)]
        for row,col in queue:
            if row==0 or col==0 or row==alpha.shape[0]-1 or col==alpha.shape[1]-1:
                return None
            for dy in (-1,0,1):
                for dx in (-1,0,1):
                    cell = (row+dy,col+dx)
                    if cell not in cells and alpha[cell] < threshold:
                        cells.add(cell)
                        if len(cells)>limit:
                            return None
                        queue.append(cell)
        return cells
    for y,x in np.argwhere(interior):
        if alpha[y,x] >= 100:
            continue
        seam = pocket(y,x,100,4)
        if not seam:
            continue
        # Include dim antialias pixels of the same enclosed stitch. The
        # allowance never grows into an opening connected to the background.
        seam = pocket(y,x,225,16) or seam
        sy,sx = np.array(sorted(seam)).T
        if ink is None:
            rim = {(r+dy,c+dx) for r,c in seam for dy,dx in ((-1,0),(0,-1),(0,1),(1,0))
                   if alpha[r+dy,c+dx] >= 225}
            if not rim:
                rim = {(r+dy,c+dx) for r,c in seam for dy in range(-2,3) for dx in range(-2,3)
                       if 0 < r+dy < alpha.shape[0]-1 and 0 < c+dx < alpha.shape[1]-1
                       and alpha[r+dy,c+dx] >= 225}
            if not rim:
                continue
            ry,rx = np.array(sorted(rim)).T
            colours = patch[ry-1,rx-1]
            colour = colours[np.argmin(colours[:,:3].sum(axis=1))]
        else:
            colour = ink
        patch[sy-1,sx-1] = colour
        alpha[sy,sx] = 255
    image.paste(Image.fromarray(patch), box[:2])


@lru_cache(None)
def rest_fields(family, view):
    dx = np.zeros_like(X)
    dy = np.zeros_like(Y)
    for polygon, pin, tip, throw_x, throw_y in CLOTH.get((family,view),()):
        mask = Image.new('L',(X1-X0,Y1-Y0))
        ImageDraw.Draw(mask).polygon([(round(x*SCALE-X0),round(y*SCALE-Y0)) for x,y in polygon],fill=255)
        coverage = np.asarray(mask.filter(ImageFilter.GaussianBlur(2.3*SCALE))) / 255.
        along_x, along_y = tip[0]-pin[0], tip[1]-pin[1]
        hang = np.clip(((X-pin[0])*along_x+(Y-pin[1])*along_y)/(along_x**2+along_y**2),0.,1.)
        weight = coverage * hang**1.3
        dx += throw_x*weight
        dy += throw_y*weight
    if family != 'Hunter':
        return dx, dy, None
    a,b,r,pin = QUIVER[view]
    ux,uy = b[0]-a[0], b[1]-a[1]
    t = np.clip(((X-a[0])*ux+(Y-a[1])*uy)/(ux*ux+uy*uy),0.,1.)
    distance = np.hypot(X-a[0]-t*ux,Y-a[1]-t*uy)
    skirt = 9. if view == 'Back' else 6.
    weight = np.clip((r+skirt-distance)/skirt,0,1)
    # A rigid case follows its belt anchorage; the cloak can move behind it.
    fade = 1 - weight
    return dx*fade, dy*fade, (X-pin[0], Y-pin[1], weight)


@lru_cache(64)
def source_indices(family, view, motion, frame, stride_frames=None):
    if stride_frames is None:
        slow = secondary_swing(motion,frame,lag=1.4)
        fast = secondary_swing(motion,frame,lag=.55)
    else:
        # The case tracks each footfall through its strap. The cloth tip
        # responds later and continues travelling as the shoulder rises.
        phase = math.tau * frame / stride_frames
        slow = .68*math.sin(phase-.95) + .32*math.cos(2*phase-1.55)
        fast = .74*math.sin(phase-.25) + .26*math.cos(2*phase-.55)
        slow *= .52 if motion == 'Walk' else 1.35
        fast *= .50 if motion == 'Walk' else 1.20
    if abs(slow)+abs(fast)<.001 or (family,view) not in CLOTH:
        return None
    cloth_x, cloth_y, quiver = rest_fields(family,view)
    side = -1 if view == 'Back' else 1
    dx = cloth_x * slow * side
    dy = cloth_y * fast
    if quiver is not None:
        x,y,weight = quiver
        angle = math.radians(7.5)*fast*side
        co,si = math.cos(angle)-1., math.sin(angle)
        dx += (x*co-y*si)*weight
        dy += (x*si+y*co)*weight
        if stride_frames is not None:
            clasp = {'Front': (53.5,78.), 'Back': (55.,76.), 'Right': (73.,78.5)}[view]
            # Keep the buckle and the narrow fastening fixed in the chest
            # coordinate system, including throughout the silhouette blend.
            pin_distance = np.minimum(np.hypot(X-clasp[0],Y-clasp[1]),
                                      np.hypot(x,y))
            fixed = np.clip((pin_distance-3.)/3.,0,1)
            dx *= fixed
            dy *= fixed
    # Invert the local displacement before acquiring a single native paint sample.
    # The fixed-point refinement keeps the edge of a rigid object on its arc.
    sx,sy = XX,YY
    for _ in range(5):
        x = np.clip(sx-X0,0,X1-X0-1.001)
        y = np.clip(sy-Y0,0,Y1-Y0-1.001)
        col,row = x.astype(int), y.astype(int)
        u,v = x-col,y-row
        def field(values):
            top = values[row,col]*(1-u)+values[row,col+1]*u
            bot = values[row+1,col]*(1-u)+values[row+1,col+1]*u
            return (top*(1-v)+bot*v)*SCALE
        sx,sy = XX-field(dx), YY-field(dy)
    return np.rint(sx).astype(int),np.rint(sy).astype(int)


def outfit_surface(pixels, name, view, motion, frame, stride_frames=None):
    if not name.endswith('Outfit'):
        return pixels
    lookup = source_indices(name.removesuffix('Outfit'), view, motion, frame, stride_frames)
    if lookup is None:
        return pixels
    flat = pixels.ndim == 2
    source = pixels[:-1].reshape(432,336,4) if flat else pixels
    output = pixels.copy()
    image = output[:-1].reshape(source.shape) if flat else output
    sx,sy = lookup
    image[Y0:Y1,X0:X1] = source[sy,sx]
    return output

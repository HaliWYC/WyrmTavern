"""Pose a single arm on either side of the original front/back tailoring.

The shoulder, elbow and wrist have different projected excursions. Hands and
head fittings keep their original paint throughout the stride. A forearm is
cut out of the torso before posing so it never draws over a second resting fist.
"""
import numpy as np
from PIL import Image, ImageFilter


# y, medial edge of the screen-left arm, medial edge of the screen-right arm.
# Hunter's critical points are the *lower* edges of the cape: arrow fletching,
# cape and clasp must continue to move with the chest rather than with a wrist.
SEAMS = {
    ('Body', 'Front'): ((224,114,223),(244,129,207),(266,133,204),(282,131,205),(298,126,209),(315,122,213),(326,112,224)),
    ('Body', 'Back'): ((225,115,224),(246,130,207),(267,133,204),(282,132,206),(297,126,210),(317,122,215),(330,111,227)),
    ('Hunter', 'Front'): ((269,91,245),(271,107,232),(281,121,216),(295,122,214),(314,122,214),(326,118,218),(331,111,225)),
    ('Hunter', 'Back'): ((272,85,252),(278,98,240),(287,111,225),(300,119,216),(317,121,214),(328,116,219),(332,109,226)),
    ('Veteran', 'Front'): ((238,89,248),(247,113,226),(256,120,216),(271,119,215),(287,116,217),(307,115,219),(323,112,221),(327,101,231)),
    ('Veteran', 'Back'): ((238,90,248),(245,111,228),(257,122,214),(275,122,214),(290,119,216),(308,119,218),(323,114,223),(330,105,230)),
    ('Craftsman','Front'): ((221,100,238),(238,118,218),(254,119,215),(272,118,216),(285,117,216),(303,117,216),(315,112,220),(322,99,234)),
    ('Craftsman','Back'): ((221,101,236),(238,119,216),(253,120,214),(272,120,215),(288,118,216),(304,118,216),(317,113,221),(323,99,234)),
}
GRID_Y, GRID_X = np.ogrid[:432, :336]


def contour_elbow(warped):
    # The bent elbow exposes a round outer plane. Foreshortening the native
    # fingertip/forearm steps can otherwise turn one step into a long, thin
    # spur. Carry the edge ink to the rounded contour without softening it.
    solid = warped[:,:,3]>128
    rows = np.flatnonzero(solid.any(axis=1))
    if len(rows)<8:
        return warped
    start = solid[rows].argmax(axis=1)
    end = solid.shape[1]-1-np.flip(solid[rows],axis=1).argmax(axis=1)
    def median_edge(samples):
        spans=np.lib.stride_tricks.sliding_window_view(np.pad(samples,3,mode='edge'),7)
        return np.median(spans,axis=1).astype(int)
    left, right = median_edge(start), median_edge(end)
    result=warped.copy()
    for i,y in enumerate(rows[3:-3],3):
        if end[i]-start[i]<14 or (left[i]==start[i] and right[i]==end[i]):
            continue
        positions=np.arange(warped.shape[1])
        shift=np.interp(positions,[left[i]+1,left[i]+6,right[i]-6,right[i]-1],
                        [start[i]-left[i],0,0,end[i]-right[i]])
        src=np.clip(np.rint(positions+shift).astype(int),0,len(positions)-1)
        result[y]=warped[y,src]
    return result


def translated(source, dx, dy):
    image = Image.new('RGBA', (336,432))
    image.paste(Image.fromarray(source), (int(dx),int(dy)))
    return image


def arm_patch(source, selected, side, forward, view, motion, shoulder, elbow, wrist):
    # Positive forward means swinging towards the camera, independent of facing.
    # The fist foreshortens at the elbow as it comes towards us. The planted
    # side of the body sees only the back of the receding arm.
    run = motion.startswith('Run')
    towards, away = max(0.,forward), max(0.,-forward)
    inside = 1 if side==0 else -1
    # When seen from behind, the fist passing towards the viewer is swinging
    # *back*. It stays low past the hip; the opposite arm bends out of sight.
    advance,recover = (towards,away) if view=='Front' else (away,towards)
    at_elbow_x = inside*((3 if run else 1.5)*advance - (6 if run else 3)*recover)
    at_wrist_x = inside*((19 if run else 10)*advance - (5 if run else 2)*recover)
    at_elbow_y = -(9 if run else 3)*advance - (4 if run else 2)*recover
    at_elbow_y = max(at_elbow_y,-.5*(elbow-shoulder))
    at_wrist_y = -(3 if run else 0) - (21 if run else 9)*advance - (8 if run else 3)*recover
    at_wrist_y = max(at_wrist_y,at_elbow_y-.45*(wrist-elbow))
    # Interpolate the attachment, elbow, wrist and palm. Keeping the palm's
    # rows together lets a single block carry the knuckles and their outline.
    ys, xs = np.where(selected & (source[:,:,3]>0))
    if not xs.size:
        return None
    xmin,xmax = max(0,xs.min()-24), min(336,xs.max()+25)
    ymin,ymax = max(0,ys.min()-33), min(432,ys.max()+4)
    y,x = np.mgrid[ymin:ymax,xmin:xmax]
    joint_y = [0,shoulder,elbow,wrist,431]
    pose_y = np.array(joint_y) + (0,0,at_elbow_y,at_wrist_y,at_wrist_y)
    sy = np.interp(y,pose_y,joint_y)
    xoffset = np.interp(sy,joint_y,[0,0,at_elbow_x,at_wrist_x,at_wrist_x])
    # Respect the stepped native paint. A variable one-texel hairline where
    # the elbow turns would flicker at map scale and look like a second edge.
    sx = np.clip(x-2*np.rint(xoffset/2).astype(int),0,335)
    sy = np.clip(y-2*np.rint((y-sy)/2).astype(int),0,431)
    patch=source[sy,sx].copy()
    patch[~selected[sy,sx]]=0
    return Image.fromarray(contour_elbow(patch)), (xmin,ymin)


def arm_ink(source, selected):
    """Separate the hand from the adjacent torso ink in the resting drawing."""
    # At the armpit a translucent gap separates two contours. Cutting only
    # at the seam can pick up a short section of the torso on the lifted hand.
    ink = selected & (source[:,:,3] > 48)
    result = selected.copy()
    rows = np.flatnonzero(ink.any(axis=1))
    if not len(rows):
        return result
    widths = []
    for y in rows:
        xs = np.flatnonzero(ink[y])
        runs = np.split(xs, np.flatnonzero(np.diff(xs)>1)+1)
        palm = max(runs,key=len)
        widths.append(len(palm))
        if len(runs) > 1 and len(palm) >= 8:
            result[y,:max(0,palm[0]-1)] = False
            result[y,palm[-1]+2:] = False
    # The diagonal coat join continues past the flat fingertips on the guards'
    # gloves and the apron. Leave the pointed strand behind with the clothes.
    for i in range(max(1,len(rows)-8), len(rows)):
        if widths[i] <= 8 and widths[i-1] >= widths[i]*3 and widths[i-1] >= 16:
            result[rows[i]:] = False
            break
    return result


def place_lap(torso, pinned, edge, shift):
    # Sample between the fixed belt and each posed trouser/coat hem. Cut the
    # rest legs first; neither the leg paint nor the fists travel with the lap.
    torso[GRID_Y > edge] = 0
    height = np.maximum(1., edge - pinned)
    stretch = (GRID_Y - pinned) / np.maximum(1., height + shift)
    source_y = GRID_Y - np.rint(shift * np.clip(stretch, 0., 1.)).astype(int)
    posed = torso[np.clip(source_y, 0, 431), GRID_X]
    # A translucent wrist-edge texel can be left on the cloth side of the
    # cut. Retain the antialiasing attached to the lap's opaque contour.
    band = posed[int(pinned.min()):int(np.max(edge + shift)) + 2]
    neighbours = Image.fromarray(band[:, :, 3]).filter(ImageFilter.MaxFilter(3))
    band[np.asarray(neighbours) <= 127] = 0
    return posed


def upper_layers(layers, view, motion, frame, dx, dy, arm_phases, stride_frames, laps):
    from chibi_outfit_motion import outfit_surface
    result = {}
    for name,views in layers.items():
        source=views[view][:-1].reshape(432,336,4)
        if name!='Body' and not name.endswith('Outfit'):
            result[name] = translated(source,dx,dy)
            continue
        family=name.removesuffix('Outfit')
        seams=SEAMS.get((family,view),SEAMS['Body',view])
        yy,left,right=zip(*seams)
        mask_y=(GRID_Y>=yy[0]) & (GRID_Y<=yy[-1])
        edges=[np.interp(GRID_Y[:,0],yy,column)[:,None] for column in (left,right)]
        arms=[mask_y & (GRID_X<=edges[0]), mask_y & (GRID_X>=edges[1])]
        torso=source.copy()
        # Allow a narrow shared seam underneath the upper arm. This strip
        # tapers away at the armpit and cannot leave a second cuff or hand.
        joint=np.interp(GRID_Y[:,0],(yy[0],yy[1],yy[3]),(0,5,0))[:,None]
        torso[mask_y & ((GRID_X<edges[0]-joint)|(GRID_X>edges[1]+joint))]=0
        torso = place_lap(torso, *laps[name])
        core=Image.fromarray(torso)
        frame_image=Image.new('RGBA',core.size)
        front_arms=[]
        for side,selected in enumerate(arms):
            forward=arm_phases[side]
            # The cape conceals the shoulder. Pin the sleeve where it first
            # emerges from the cape to keep the hem and quiver complete.
            shoulder=yy[0]+1
            elbow=max(shoulder+9,275)
            wrist=max(elbow+20,298)
            patch=arm_patch(source,arm_ink(source,selected),side,forward,view,motion,shoulder,elbow,wrist)
            if patch is None:
                continue
            if forward>0:
                front_arms.append(patch)
            else:
                frame_image.alpha_composite(*patch)
        frame_image.alpha_composite(core)
        for front_arm in front_arms:
            frame_image.alpha_composite(*front_arm)
        painted = np.asarray(frame_image)
        if name == 'HunterOutfit':
            # The tip crosses the sleeve seam. Sample that seam as a whole
            # so a strip of the resting hem cannot remain on the moving arm.
            painted = outfit_surface(painted,name,view,motion,frame,stride_frames)
        result[name]=translated(painted,dx,dy)
    return result

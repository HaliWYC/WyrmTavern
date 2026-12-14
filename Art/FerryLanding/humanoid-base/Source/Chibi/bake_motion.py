"""Bake the registered 336×432 chibi wardrobe into point-filtered four-direction clips.

Run after exporting Layers/<part>/{Front,Right,Back}.png. Pixels are sampled once,
with the same pose map for every part. Frame zero of Idle is the painted master.
"""
import argparse
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image
from armor_fittings import fit_outfit, outfit_recipes
from chibi_secondary import pose_hair_layers
from wardrobe_pixels import posed_frame


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
ART = ROOT / 'Assets/Art/Characters/HumanoidBase/Chibi'
W, H = 112, 144
FOOT = (56, 133)  # upper-left coordinates; sole row 132 is visible
SCALE = 3  # one rig coordinate / painted square spans three texture texels
ARTWORK_SCALE = 5 / SCALE
# Workspace includes room for a forward lunge and a complete fall to either side.
STAGE = (294 * SCALE, 206 * SCALE)
OFFSET = ((STAGE[0] // 2) - FOOT[0] * SCALE, 27 * SCALE)
STAGE_FOOT = (STAGE[0] // 2, FOOT[1] * SCALE + OFFSET[1])
SEAM = 109
MOTIONS = ('Idle', 'Walk', 'Run', 'Strike', 'Hit', 'Down', 'Dodge', 'Jump', 'Guard')
TAVERN_GAITS = json.loads((HERE / 'TavernGait/locomotion.json').read_text())
# Signed anticipation, accent and recovery are deliberately timed independently.
# The action player already knows which final frames to hold and when to return.
ACTION = {
    'Strike': [0, -.35, -.65, .90, 1., .52, .14, 0],
    'Hit': [0, .94, 1., .56, .17, 0],
    'Down': [0, .08, .24, .52, .91, 1., .97, 1.],
    'Dodge': [0, .35, 1., .84, .35, 0],
    'Jump': [0, -.32, .22, .85, 1., .62, -.20, 0],
    'Guard': [0, .5, .90, 1., .46, 0],
}


# Frame durations in milliseconds, in the same order as each action above.
ACTION_FRAME_MS = {
    'Strike': [65, 78, 87, 42, 77, 54, 78, 91],
    'Hit': [37, 62, 76, 66, 84, 90],
    'Down': [70, 78, 92, 83, 68, 68, 85, 130],
    'Dodge': [46, 84, 65, 83, 76, 88],
    'Jump': [55, 85, 45, 70, 85, 65, 85, 75],
    'Guard': [55, 65, 65, 155, 85, 70],
}


def ramp(values, lo, hi):
    return np.clip((values-lo)/(hi-lo), 0, 1)


def upper_points(x, y, view, motion, frame):
    profile = view == 'Right'
    front = view == 'Front'
    # Crown, eyes and jaw travel together. Shoulder and elbow controls begin
    # below the jaw so different hairlines and headwear share a rigid skull.
    head = 1 - ramp(y, 65, SEAM)
    hand = ramp(y, 73, 98) * (1 - ramp(y, 104, SEAM))
    side_arm = 1 - ramp(abs(x-53), 6, 23)
    arm = hand * (side_arm if profile else ramp(abs(x-56), 10, 18))
    side = np.where(x < 56, 1., -1.) * (1. if front else -1.)
    dx, dy = np.zeros_like(x), np.zeros_like(y)
    if motion == 'Idle':
        breath = (1-math.cos(frame*math.tau/10))*.5
        dy -= breath * (1.2*head + 1.6*arm)
    else:
        k = ACTION[motion][frame]
        if motion == 'Strike':
            dx += k * (head * (7 if profile else 3) + arm * (9 if profile else 2))
            dy -= k * arm * (7 if profile else 8*side)
        elif motion == 'Hit':
            dx -= k * (head * (10 if profile else 4) + 2 * arm)
            dy += k * (2 - head)
        elif motion == 'Down':
            dy += 2 * math.sin(k * math.pi)
        elif motion == 'Dodge':
            dx -= k * (10 + 7*head)
            dy += k * (1 + 5*head)
        elif motion == 'Jump':
            dy -= k * 21
            dy -= max(k,0) * arm * 6
        elif motion == 'Guard':
            dx += k * (head * (2 if profile else 0) + arm * (6 if profile else np.sign(56-x)*5))
            dy += k * (2 - 11*arm)
    return x + dx, y + dy


def leg_points(x, y, motion, frame, near):
    influence = ramp(y, SEAM, 125)
    dx, dy = np.zeros_like(x), np.zeros_like(y)
    if motion != 'Idle':
        k = ACTION[motion][frame]
        if motion == 'Dodge':
            dx -= k*(10 - influence*(4 if near else 1))
            dy += k*(1 + .8*influence)
        elif motion == 'Jump':
            dy -= k*21 + max(k,0)*influence*(4 if near else 6)
            dx += max(k,0)*influence*(2 if near else -2)
        elif motion in ('Guard', 'Hit'):
            dy += 2*k*(1-influence)
        elif motion == 'Down':
            dy += 2*math.sin(k*math.pi)
    return x + dx, y + dy


def fall(x, y, view, motion, frame):
    if motion != 'Down':
        return x, y
    k = ACTION[motion][frame]
    angle = (-85 if view == 'Right' else (-74 if view == 'Front' else 76)) * math.pi/180*k
    cs, sn = math.cos(angle), math.sin(angle)
    rx, ry = x-56, y-129
    # As the knees give way, bring the hips down over the occupied cell.
    # At rest the feet and head lie to either side of the cell centre.
    centre_shift = 46 * sn * ramp(k, .12, 1.)
    return 56+rx*cs-ry*sn-centre_shift, 129+rx*sn+ry*cs-6*k


def head_basis(motion, count):
    # From image-space offsets in a resting head to offsets in each pose.
    # Every non-fall head only translates. Reflection conjugates the matrix.
    if motion in TAVERN_GAITS:
        return [[[1, 0, 0, 1] for _ in range(count)] for _ in range(4)]
    result = []
    for facing in ('Front','Left','Back','Right'):
        view = 'Right' if facing == 'Left' else facing
        vectors = []
        for frame in range(count):
            x,y = np.array([55.,56.,55.]),np.array([51.,51.,52.])
            u,v = fall(*upper_points(x,y,view,motion,frame),view,motion,frame)
            mirror = -1 if facing == 'Left' else 1
            vectors.append([round(float(value),7) for value in
                            (u[1]-u[0], mirror*(u[2]-u[0]), mirror*(v[1]-v[0]), v[2]-v[0])])
        result.append(vectors)
    return result


def mesh_map(xmarks, ymarks, deform):
    """Rasterize source-to-destination triangles into a reusable nearest-texel lookup."""
    x, y = np.meshgrid(np.asarray(xmarks, dtype=float), np.asarray(ymarks, dtype=float))
    dest_x, dest_y = deform(x, y)
    src = np.stack((x,y),axis=-1) * SCALE
    dst = np.stack((dest_x,dest_y),axis=-1)*SCALE + OFFSET
    # -1 points to a transparent sample appended to every source.
    minimum = np.maximum(0, np.floor(dst.min(axis=(0,1))).astype(int))
    maximum = np.minimum(STAGE, np.ceil(dst.max(axis=(0,1))).astype(int))
    width, height = maximum-minimum
    lookup = np.full((height, width), -1, np.int32)
    dst -= minimum
    for iy in range(len(ymarks)-1):
        for ix in range(len(xmarks)-1):
            for indices in (((0,0),(0,1),(1,0)),((1,1),(1,0),(0,1))):
                s0,s1,s2 = (src[iy+i,ix+j] for i,j in indices)
                d0,d1,d2 = (dst[iy+i,ix+j] for i,j in indices)
                a,b = d1-d0,d2-d0
                det = a[0]*b[1]-a[1]*b[0]
                if abs(det) < .0001:
                    continue
                lo = np.maximum(0,np.floor(np.minimum(np.minimum(d0,d1),d2)).astype(int))
                hi = np.minimum((width,height),np.ceil(np.maximum(np.maximum(d0,d1),d2)).astype(int))
                if np.any(lo >= hi):
                    continue
                sy,sx = np.mgrid[lo[1]:hi[1],lo[0]:hi[0]]
                vx,vy = sx+.5-d0[0], sy+.5-d0[1]
                u,v = (vx*b[1]-vy*b[0])/det,(a[0]*vy-a[1]*vx)/det
                inside = (u>=-1e-7) & (v>=-1e-7) & (u+v<=1.0000001)
                sample_x = np.floor(s0[0] + u*(s1[0]-s0[0]) + v*(s2[0]-s0[0])).astype(int)
                sample_y = np.floor(s0[1] + u*(s1[1]-s0[1]) + v*(s2[1]-s0[1])).astype(int)
                patch = lookup[lo[1]:hi[1],lo[0]:hi[0]]
                patch[inside] = (np.clip(sample_y,0,H*SCALE-1)*(W*SCALE)+np.clip(sample_x,0,W*SCALE-1))[inside]
    return tuple(minimum), lookup


def maps(view, motion, frame):
    # For a stationary and action silhouette, keep the profile exactly as painted.
    profile = view == 'Right'
    for near in (False, True):
        if profile and not near:
            continue
        first_half = near == (view == 'Front')
        xmarks = [0,56,112] if profile else ([0,42,56] if first_half else [56,70,112])
        transform = lambda x,y: fall(*leg_points(x,y,motion,frame,near),view,motion,frame)
        yield mesh_map(xmarks,[SEAM,112,114,120,123,128,133,144],transform), profile and not near
    transform = lambda x,y: fall(*upper_points(x,y,view,motion,frame),view,motion,frame)
    yield mesh_map([0,30,38,45,52,56,61,67,74,82,112],
                   [0,33,61,65,70,77,85,91,98,101,104,SEAM],transform),False


def read_layers(root, overrides=None, recipes=None):
    recipes = outfit_recipes(root) if recipes is None else recipes
    layers = {}
    for directory in sorted(root.iterdir()):
        if not directory.is_dir() or directory.name in recipes:
            continue
        views = {}
        for view in ('Front','Right','Back'):
            path = directory / (view+'.png')
            if overrides is not None:
                replacement = overrides / directory.name / path.name
                if replacement.is_file():
                    path = replacement
            with Image.open(path) as file:
                if file.size != (W*SCALE,H*SCALE):
                    raise ValueError(f'{file.filename}: expected {(W*SCALE,H*SCALE)}, got {file.size}')
                rgba = np.asarray(file.convert('RGBA')).copy()
            rgba[rgba[:,:,3]==0] = 0
            views[view] = np.vstack((rgba.reshape(-1,4), np.zeros((1,4),dtype=np.uint8)))
        layers[directory.name] = views
    if 'Body' not in layers:
        raise ValueError('Missing registered Body layer.')
    for name, (template, pieces) in recipes.items():
        if template in recipes or template not in layers or template.removesuffix('Outfit') + 'Body' not in layers:
            raise ValueError(f'{name}: {template} requires an original outfit and its fitted body')
        layers[name] = fit_outfit(layers[template], pieces, root.parent / 'Armor', (W*SCALE, H*SCALE))
    return layers


def render(layers, view, motion, frame):
    if motion in ('Walk', 'Run'):
        if view == 'Right':
            from chibi_tavern_stride import render_profile
            return render_profile(layers, motion, frame)
        from chibi_tavern_depth import render_depth
        return render_depth(layers, view, motion, frame)
    planes = list(maps(view, motion, frame))
    from chibi_outfit_motion import outfit_surface
    frames = {}
    posed = layers if motion == 'Idle' else pose_hair_layers(layers,view,motion,frame)
    for name, views in posed.items():
        dest = Image.new('RGBA',STAGE)
        surface = views[view] if motion == 'Idle' else outfit_surface(views[view],name,view,motion,frame)
        for (origin, lookup), shaded in planes:
            sample = surface[lookup]
            if shaded:
                sample[:,:,:3] = (sample[:,:,:3].astype(np.uint16)*87//100).astype(np.uint8)
            tile = Image.fromarray(sample)
            dest.alpha_composite(tile, tuple(origin))
        box = dest.getbbox()
        frames[name] = (box, dest.crop(box)) if box else (None, None)
    return frames


def reflect(pair):
    box,image=pair
    if box is None:
        return None,None
    return ((STAGE[0]-box[2],box[1],STAGE[0]-box[0],box[3]),
            image.transpose(Image.Transpose.FLIP_LEFT_RIGHT))


def check_foot_lanes(frames, resting, label):
    # The bottom few rows can be asymmetric ink on the last toe. Follow the
    # whole connected toe cap or heel just above them, even under a long apron.
    from chibi_depth_gait import foot_lane_outset
    source = resting[:-1].reshape(H * SCALE, W * SCALE, 4)
    outset = foot_lane_outset(source, 169)
    centres = []
    for start, end in ((76, 169), (169, 260)):
        ankle = np.flatnonzero(source[364, start:end, 3] > 195)
        if not len(ankle):
            raise ValueError(f'{label}: ankle missing from the registered standing drawing')
        axis = OFFSET[0] + start + (ankle[0] + ankle[-1]) / 2
        centres.append(axis + (-outset if start < 169 else outset))
    tracks = [[], []]
    for frame, (box, image) in enumerate(frames):
        mask = np.asarray(image)[:, :, 3] > 128
        for foot, anchor in enumerate(centres):
            x = round(anchor) - box[0]
            rows = np.flatnonzero(mask[:, x])
            if rows.size < 8:
                raise ValueError(f'{label} frame {frame}: missing sole at {anchor}')
            sole = mask[rows[-1] - 7]
            if not sole[x]:
                raise ValueError(f'{label} frame {frame}: broken sole at {anchor}')
            gaps = np.flatnonzero(~sole)
            left = gaps[gaps < x][-1] + 1 if np.any(gaps < x) else 0
            right = gaps[gaps > x][0] - 1 if np.any(gaps > x) else len(sole) - 1
            tracks[foot].append((box[0] + (left + right) / 2, box[1] + rows[-1]))
    for anchor, track in zip(centres, tracks):
        x, y = np.asarray(track).T
        if np.max(np.abs(x - anchor)) > 2 or np.ptp(x) > 2 or np.ptp(y) < 2:
            raise ValueError(f'{label}: foot leaves its lane, merges or loses forward travel at {anchor}')
    left_y = np.asarray(tracks[0])[:, 1]
    right_y = np.asarray(tracks[1])[:, 1]
    if np.max(np.abs(left_y - np.roll(right_y, len(frames) // 2))) > 2:
        raise ValueError(f'{label}: feet must alternate half a cycle apart')


def bake_motion(layers, output, motion, times, stride, outfit_fits=None, registered_parts=None):
    order = ('Front', 'Left', 'Back', 'Right')
    frames = {name: {view:[] for view in order} for name in layers}
    outfit_fits = outfit_fits or {}
    groups = [({k:v for k,v in layers.items() if k not in outfit_fits}, {})]
    # The registered cut owns the joint tracks and the near/far occlusion.
    # Pose each fitted variant through that same cut, including combat actions.
    for name, template in outfit_fits.items():
        groups.append(({template: layers[name]}, {template: name}))
    for group, output_names in groups:
        for view in ('Front','Right','Back'):
            for index in range(len(times)):
                for part, pair in render(group,view,motion,index).items():
                    name = output_names.get(part, part)
                    pair = posed_frame(*pair)
                    frames[name][view].append(pair)
                    if view == 'Right':
                        frames[name]['Left'].append(reflect(pair))
    if motion in ('Walk', 'Run'):
        # Check the visible feet of each registered cut. A fitted accessory
        # can deliberately cover a boot or ankle on its parent cut.
        for part in layers:
            if part == 'Body' or (part.endswith('Outfit') and part not in outfit_fits):
                for view in ('Front', 'Back'):
                    check_foot_lanes(frames[part][view], layers[part][view], f'{part}/{view}/{motion}')
    columns = 4 if motion == 'Down' else 8
    rows = math.ceil(4*len(times)/columns)
    out = output/motion
    out.mkdir(parents=True,exist_ok=True)
    plan = {'framesPerFacing':len(times), 'columns':columns,'directionOrder':['Down','Left','Up','Right'],
            'frameSeconds':times,'stridePixels':stride,'headBasis':head_basis(motion,len(times)), 'parts':{}}
    if motion in ('Walk', 'Run'):
        # Both gait loops start with the near heel on the ground.
        plan['nearContactFrame'] = 0
    for name, facing_frames in frames.items():
        ordered = [pair for view in order for pair in facing_frames[view]]
        boxes = [box for box, _ in ordered if box is not None]
        if not boxes:
            raise ValueError(f'{name}/{motion} has no painted direction')
        left,top = np.min(boxes,axis=0)[:2].tolist()
        right,bottom = np.max(boxes,axis=0)[2:].tolist()
        radius = max(STAGE_FOOT[0]-left,right-STAGE_FOOT[0])+2
        top,bottom = top-2,bottom+2
        # Keep a registered atlas rectangle when the new silhouette fits it.
        # This retains all existing UVs and the common sole across outfits.
        previous = (registered_parts or {}).get(name)
        if previous:
            old_radius = previous['footInCell']['x']
            old_bottom = STAGE_FOOT[1] + previous['footInCell']['y']
            old_top = old_bottom - previous['cell'][1]
            if (left >= STAGE_FOOT[0]-old_radius and right <= STAGE_FOOT[0]+old_radius
                    and top+2 >= old_top and bottom-2 <= old_bottom):
                radius, top, bottom = old_radius, old_top, old_bottom
        if STAGE_FOOT[0]-radius < 0 or STAGE_FOOT[0]+radius > STAGE[0] or top<0 or bottom>STAGE[1]:
            raise ValueError(f'{name}/{motion}: animation exceeds working canvas')
        cell = (2*radius,bottom-top)
        foot = {'x':radius, 'y':bottom-STAGE_FOOT[1]}
        if max(cell[0]*columns,cell[1]*rows)>4096:
            raise ValueError(f'{name}/{motion}: atlas exceeds the Unity import limit')
        sheet = Image.new('RGBA',(cell[0]*columns,cell[1]*rows))
        for index,(box,image) in enumerate(ordered):
            if box:
                x = (index%columns)*cell[0] + box[0]-STAGE_FOOT[0]+radius
                y = (index//columns)*cell[1] + box[1]-top
                sheet.paste(image,(x,y))
        sheet.save(out/(name+'.png'))
        plan['parts'][name] = {'cell':list(cell), 'footInCell':foot}
    plan.update(plan['parts']['Body'])
    return plan


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--motions',nargs='+',choices=MOTIONS,help='Rebake selected actions into an existing layout.')
    parser.add_argument('--source',type=Path,default=HERE/'Layers')
    parser.add_argument('--art',type=Path,default=ART)
    parser.add_argument('--layout',type=Path,default=HERE/'motion-layout.json')
    args=parser.parse_args()
    recipes = outfit_recipes(args.source)
    outfit_fits = {name: template for name, (template, _) in recipes.items()}
    layers=read_layers(args.source, recipes=recipes)
    layout={'artworkScale':ARTWORK_SCALE,'parts':list(layers),'motions':{}}
    if outfit_fits:
        layout['outfitFits'] = outfit_fits
    previous = json.loads(args.layout.read_text()) if args.layout.exists() else {}
    if args.motions:
        if (previous['parts'] != layout['parts'] or previous['artworkScale'] != ARTWORK_SCALE
                or previous.get('outfitFits', {}) != outfit_fits):
            raise ValueError('Rebake all motions when modifying the wardrobe or paint scale.')
        layout = previous
    for motion in args.motions or MOTIONS:
        if motion in TAVERN_GAITS:
            source = TAVERN_GAITS[motion]
            times, stride = source['frameSeconds'], source['stridePixels']
            if motion in ('Walk', 'Run'):
                for projection in ('profile', 'depth'):
                    for joint, poses in source[projection].items():
                        expected = len(times) // 2 if joint == 'hip' else len(times)
                        if len(times) % 2 or len(poses) != expected:
                            raise ValueError(f'{motion}/{projection}/{joint} is out of step with the body')
        else:
            times=[ms/1000 for ms in ACTION_FRAME_MS[motion]]
            if len(times)!=len(ACTION[motion]):
                raise ValueError(f'Check the timing of all {motion} poses.')
            stride=0
        registered_parts = previous.get('motions', {}).get(motion, {}).get('parts')
        layout['motions'][motion]=bake_motion(layers,args.art,motion,times,stride,outfit_fits,registered_parts)
        print(f'{motion}: {len(times)} frames per direction',flush=True)
    args.layout.write_text(json.dumps(layout,indent=2)+'\n')


if __name__=='__main__':
    main()

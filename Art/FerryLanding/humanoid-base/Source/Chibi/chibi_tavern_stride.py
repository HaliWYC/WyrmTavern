"""Anatomical pieces and original side-view walk/run poses for the tavern figures.

Coordinates use the 112 x 144 rig. The portrait samples stay at full paint resolution.
The master only exposes one complete profile limb. Paint the hidden thigh and torso
once, then articulate the far and near limbs separately underneath the original hem.
"""
import math

import numpy as np
from PIL import Image
from bake_motion import TAVERN_GAITS
from chibi_profile_gait import across, attach, flatten, make_mask, masked, normalize, rotate, values


# The right edge of each visible boot follows the near boot's ink line. Its
# neighbour in the idle painting belongs to the other foot and is excluded.
# All point chains below are pairs (height, x) except hem, which is (x,height).
PEOPLE = {
    'Body': {
        'hem': [(0,108),(43,108),(47,114),(50,116),(64,116),(68,114),(75,112),(112,110)],
        'boot': [(100,70),(115,70),(120,69),(123,70),(127,76),(134,76)],
        'waist_center_x': 61.0, 'leg': (55,55,55), 'join': 116,
        'arm': [(73,51,55),(76,49,59),(81,46,61),(85,45,60),(89,44,56.5),
                (92,43,56),(97,43,56),(101,45,60),(105,46,61),(108,47,59),(110.7,51,55)],
        'underarm': [(73,60,60),(78,65,65),(84,66,66),(89,65,65),(95,65,65),
                     (100,66,66),(106,65,65),(110,65,65),(114,63,63)],
        'back': [(72,53),(83,51),(94,50),(103,47),(112,46)],
        'joints': ((54,77.5),(49.5,93),(53,105.3)),
    },
    'Hunter': {
        'hem': [(0,111),(45,111.8),(48,108),(57,109.5),(65,109.5),(70,108.8),(112,110)],
        'boot': [(101,66),(111,65.8),(115,64),(120.5,63.5),(123,63.5),(125,67),
                 (127,69.4),(129,70),(132,68),(135,65)],
        'waist_center_x': 61.75, 'leg': (54.5,55,55), 'join': 112,
        'arm': [(85,54.5,60),(88,51.5,62),(90.5,50,63.2),(95,50,63.8),(97,50,64),
                (100,51,65.5),(104,51.5,66.2),(107.8,54,64.5),(109,56,62.5)],
        'underarm': [(85,63,67),(90,65,69),(95,66,69),(100,68,70),
                     (107,68,70),(110,65,69)],
        'back': [(81,47),(93,45),(103,45),(110,47)],
        'joints': ((54,79),(56,92),(58,104)),
        'cape': [(29,60),(88,60),(88,84),(73,83),(65,84),(58,87.4),(53,90),
                 (49,93),(44,99),(40.5,105),(40,111),(29,111)],
    },
    'Veteran': {
        'hem': [(0,110),(48,110),(55,109),(59,111),(59.5,113.5),(66,113.5),
                (69,110),(76,110),(112,110)],
        'boot': [(102,66),(112,65),(116,64),(121.5,63),(123.5,64.5),(125,66.5),
                 (127,69),(130,69),(133,67),(135,65)],
        'waist_center_x': 63.5, 'leg': (53.5,54,54), 'join': 115,
        'arm': [(70,48,51),(72,46,54),(75,44.5,58),(79,43.8,60),(83,41.5,57.8),
                (87,40,55.5),(92,40,54.5),(95,43,54.8),(98.5,42,57),
                (103,41.5,57.7),(106,43,56),(109.5,47,54),(110,49,53)],
        'underarm': [(70,58,60),(77,65,66),(83,64,64),(88,64,65),(95,64,65),
                     (98,60,72),(104,60,72),(108,59,72),(111,58,69)],
        'back': [(70,52),(80,50),(94,48),(109,49)],
        'joints': ((52,75),(48.2,91.5),(49,104)),
    },
    'Craftsman': {
        'hem': [(0,111),(45,112),(48,113),(51,109.5),(54,109.5),(55,112.8),
                (64,115.8),(73,115.8),(80,114),(112,112)],
        'boot': [(102,66),(115.5,65),(119,63.5),(123.2,63.5),(124.5,65.5),
                 (126.5,68),(128.5,69.5),(130.5,69.4),(133.5,66)],
        'waist_center_x': 62.8333, 'leg': (53.3,54,54), 'join': 116,
        'arm': [(69.5,49,55),(72,46,59),(75,43.5,62.5),(79.5,42.7,63),
                (82,40.5,62.8),(87,40.2,62.2),(90.5,40.5,59),(92,44,57),
                (96,44,58),(101,44,60.5),(104.5,44.5,60),(107,47,57),(108,50,54)],
        'underarm': [(70,58,63),(76,64,64),(83,67,66),(90,64,64),(94,61,62),
                     (99,65,64),(105,65,64),(109,65,64),(114,61,63)],
        'back': [(69,51),(82,48),(94,45),(109,45)],
        'joints': ((53,75),(50,90),(51.7,103)),
    },
}
# Phases are heel contact, loading, passing, toe off and recovery for one
# foot. The support foot advances backwards one floor displacement per frame.
# (world x offset, sole clearance, pitch in degrees, sole pivot from heel to toe)
WALK_FEET = TAVERN_GAITS['Walk']['profile']['foot']
RUN_FEET = TAVERN_GAITS['Run']['profile']['foot']
# Shoulder and forearm rotation are sampled independently, half a cycle apart
# for the near and far arms. Hip bob repeats once per step.
WALK_ARMS = TAVERN_GAITS['Walk']['profile']['arm']
RUN_ARMS = TAVERN_GAITS['Run']['profile']['arm']
WALK_BOB = TAVERN_GAITS['Walk']['profile']['hip']
RUN_BOB = TAVERN_GAITS['Run']['profile']['hip']


def separate(rgba, person, rig, bare_foot=None):
    s = rig.SCALE
    h,w = rgba.shape[:2]
    yy,xx = np.mgrid[0:h,0:w]
    x,y = (xx+.5)/s,(yy+.5)/s
    arm = person['arm']
    arms = make_mask([(lo,at) for at,lo,hi in arm] +
                     [(hi,at) for at,lo,hi in reversed(arm)],(w,h),s)
    leg_right = values(y, person['boot'])
    hem = values(x, person['hem'])
    join = person['join']
    leg_x = person['leg'][0]
    leg = masked(rgba, (y >= join) & (x >= leg_x-12) & (x <= leg_right))
    if person is PEOPLE['Hunter']:
        # A few translucent samples of the trailing cloak share the top row
        # with the green trousers. Keep them on the cloak when the hip opens.
        leg[(y < join+1) & (x < 45)] = 0
    # The kilt/apron hides each thigh in the master. Continue the exposed
    # trousers or skin towards the hip, so they also exist when the knee bends.
    first = np.flatnonzero(leg[join*s,:,3] > 128)
    first = first[(first > (leg_x-13)*s) & (first < (leg_x+18)*s)]
    if not len(first):
        raise ValueError('Missing painted leg seam')
    # A short thigh is about as thick as the visible trouser/skin seam in
    # this wardrobe. Carry that measured width back under the hem for each
    # figure, with a slight taper towards the knee.
    hip_radius = (first[-1] + 1 - first[0]) * .54
    for row in range(99*s, join*s):
        v = row/s
        t = np.clip((v-102)/(join-102), 0., 1.)
        cap_radius = hip_radius * math.sqrt(1 - (max(0., 103-v)/4.5)**2)
        left = round((1-t)*(leg_x*s-cap_radius) + t*first[0])
        right = round((1-t)*(leg_x*s+cap_radius) + t*(first[-1]+1))
        # Continue the actual edges into the hidden part of the thigh so the
        # knee bends through one uninterrupted silhouette.
        band = np.linspace(first[0], first[-1], right-left).round().astype(int)
        leg[row,left:right] = rgba[join*s,band]
    # The far trouser shared this edge in the side painting. Restore its
    # outline to the isolated hunter's leg so the two greens read as two
    # rounded legs when the leading knee passes in front of the rear one.
    if person is PEOPLE['Hunter']:
        seam_ink = rgba[join*s, first[0]+s//2, :3].astype(float)
        for row in range(99*s, 120*s):
            span = np.flatnonzero(leg[row,:,3] > 128)
            if not len(span):
                continue
            width = min(len(span), 2*s)
            edge = span[-width:]
            shade = np.linspace(.32, 1., width)[:,None]
            colour = leg[row,edge,:3].astype(float)
            leg[row,edge,:3] = np.minimum(colour, colour*(1-shade)+seam_ink*shade)
    torso = masked(rgba, y < hem)
    # Expose a clean torso when the sleeve and fist swing away. The ink that
    # surrounded the resting fist lies *outside* its cutout. Register a clean
    # edge beyond that ink and borrow colours from the garment in the same row.
    rows, edge_x, paint_x = np.asarray(person['underarm']).T
    for at in range(int(arm[0][0]*s), math.ceil(max(v for _,v in person['hem'])*s)):
        level = (at + .5) / s
        left = round(values(level, person['back']) * s)
        edge = round(np.interp(level, rows, edge_x) * s)
        sample_x = round(np.interp(level, rows, paint_x) * s)
        # Do not extend the chest or apron past its original forward edge.
        filled = np.flatnonzero(rgba[at,:,3] > 192)
        if not len(filled):
            continue
        edge = min(edge, filled[-1] - s)
        torso[at,:edge] = 0
        dst = np.arange(left, edge)
        dst = dst[y[at,dst] < hem[at,dst]]
        if not len(dst):
            continue
        # The apron buckle is in front of the hidden chest, and the trailing
        # corner of the veteran's belt hangs over the opposite side. Sample
        # the neighbouring leather or mail behind these fittings.
        paint_y = at
        if person is PEOPLE['Craftsman'] and 74 <= level < 85:
            paint_y, sample_x = 89*s, 66*s
        if person is PEOPLE['Veteran'] and 97 <= level < 110:
            paint_y, sample_x = (99 + int((level-97)*.55))*s, 73*s
        band = rgba[paint_y, max(0,sample_x-s):sample_x+s+1]
        colours = band[band[:,3] > 192, :3]
        if len(colours):
            colour = np.median(colours,axis=0).astype(np.uint8)
        else:
            # A narrower replacement costume may end before the swatch.
            nearest = filled[np.argmin(np.abs(filled - sample_x))]
            colour = rgba[at,nearest,:3]
        torso[at,dst] = (*colour,255)
        # A broad, slightly shaded plane turns into the edge of the body.
        # Keep the pixel steps large enough to read at the hall camera size.
        shadow = dst[dst - left < (edge-left)*.32]
        torso[at,shadow,:3] = (colour.astype(np.uint16)*92//100).astype(np.uint8)
        ink = dst[dst-left < s]
        torso[at,ink,:3] = np.minimum(colour,(68,41,38))

    bare = person is PEOPLE['Body'] if bare_foot is None else bare_foot
    beneath_shorts = flatten(leg.copy()) if bare else None
    if bare:
        # The standing drawing shows the near side of the shorts. Lay its
        # fabric around a single thigh so each leg carries its own rolled hem.
        # The rise stays with the hips and covers the two sleeve attachments.
        cloth = torso.copy()
        for row in range(99*s, join*s):
            span = np.flatnonzero(leg[row,:,3] > 128)
            if not len(span):
                continue
            # Ink and fabric are sampled at their original height. Keep the
            # slight uphill curve of the hem as it wraps around the thigh.
            width = span[-1] - span[0] + 1
            xlo, xhi = span[0]-s, span[-1]+s+1
            dst = np.arange(xlo, xhi)
            src_x = (person['waist_center_x']*s
                     + (dst-(span[0]+span[-1])*.5) * (29*s / (width+2*s))).round().astype(int)
            fabric = cloth[max(row,103*s),src_x]
            if row < 111*s:
                # Skin above the cuff is inside the trousers. Clear the
                # hidden stroke before painting its cloth replacement.
                leg[row] = 0
            visible = fabric[:,3] > 16
            solid = np.flatnonzero(fabric[:,3] > 128)
            # The cloth on each side of the cuff is a single span; a stray
            # antialias texel from the far side cannot form a second seam.
            if len(solid):
                groups = np.split(solid, np.flatnonzero(np.diff(solid)>1)+1)
                band = max(groups,key=len)
                visible &= (dst >= dst[band[0]]-1) & (dst <= dst[band[-1]]+1)
            leg[row,dst[visible]] = fabric[visible]
        # The near and far openings supply the ink all the way to the knee.
        # At the hip the common rise tapers towards the centre of the crotch.
        crotch = 102.6 + 3.1 * np.maximum(0,1-((x-person['waist_center_x'])/12)**2)
        torso[y > crotch] = 0

    # A narrow allowance on the inside of the lap uses an actual dark cloth
    # colour from this waist, including for a newly registered garment.
    swatch = torso[101*s:105*s, round((person['waist_center_x']-6)*s):round(person['waist_center_x']*s)]
    sewn = swatch[swatch[:,:,3] >= 225]
    lining = sewn[np.argsort(sewn[:,:3].sum(axis=1))[len(sewn)//8]] if len(sewn) else None
    ankle_x=person['leg'][2]
    # A separate foot can turn without collapsing the heel between two
    # nearly opposing bones. Round its top where the ankle enters the shoe.
    cap=np.sqrt(np.maximum(0.,1-((x-ankle_x)/7.8)**2))
    shoe=masked(leg,y >= 124.4-3.6*cap)
    # Follow the existing near-leg ink through the calf. Round only the
    # overlap underneath the separately articulated ankle and shoe.
    ankle_row = np.flatnonzero(leg[120*s,:,3] > 128)
    ankle_center = (ankle_row[0] + ankle_row[-1] + 1) / (2*s)
    ankle_radius = (ankle_row[-1] - ankle_row[0] + 1) / (2*s)
    ankle_cap = np.sqrt(np.maximum(0.,1-((x-ankle_center)/ankle_radius)**2))
    upper_leg=masked(leg, y < 120.0+5.3*ankle_cap)
    sole_y,sole_x=np.nonzero(shoe[:,:,3] > 128)
    sole=np.column_stack(((sole_x+.5)/s,(sole_y+.5)/s))
    turned_shoe=shoe.copy()
    # Show the lower sidewall and underside at toe-off. Their colours come
    # from each material, and the edge turns continuously around the heel.
    pad, ink = ((164,96,70),(74,37,39)) if bare else ((88,53,42),(52,32,37))
    for col in np.flatnonzero(np.any(shoe[:,:,3]>128,axis=0)):
        ys=np.flatnonzero(shoe[:,col,3]>128)
        if len(ys)<s or ys[-1]<127*s:
            continue
        bottom=ys[-1]
        prominence=max(0.,1-((col/s-ankle_x-3)/15)**2)
        band = round(2*s*prominence)
        if band and len(ys) > band+s:
            # Roll the pad into view inside the painted outline. Extending a
            # second ink line below the old sole made a double heel at toe-off.
            exposed = ys[(ys > bottom-band-s) & (ys <= bottom-s)]
            turned_shoe[exposed,col,:3] = pad
            turned_shoe[ys[ys > bottom-s],col,:3] = ink
    cape = np.zeros((h,w),bool)
    if 'cape' in person:
        cape = make_mask(person['cape'],(w,h),s) & (y < hem)
    return {'core': flatten(torso), 'leg': flatten(upper_leg), 'shoe':flatten(shoe),
            'turnedShoe':flatten(turned_shoe),'sole':sole, 'arm': flatten(masked(rgba,arms & ~cape)),
            'cape':flatten(masked(rgba,cape)) if 'cape' in person else None,
            'lining':lining, 'beneathShorts':beneath_shorts}


def torso_offset(motion,frame,y):
    run=motion=='Run'
    bob=(RUN_BOB if run else WALK_BOB)
    amount=np.clip((104-y)/32,0,1)
    # The head remains rigid above the shoulders. The chest leans from the hip.
    return amount*(6.6 if run else .8),bob[frame%len(bob)] - (.55*amount if run else 0)


def leg_map(person,motion,frame,near,rig,sole,include_thigh=False):
    run=motion=='Run'
    keys=RUN_FEET if run else WALK_FEET
    phase=(frame + (0 if near else len(keys)//2)) %len(keys)
    step,lift,angle,grip=keys[phase]
    hip_x,knee_x,ankle_x=person['leg']
    # The painted thigh sits behind the waist in profile. Register its pivot
    # before solving both bones so the knee follows the actual hip.
    pelvis_shift = person['waist_center_x'] - hip_x
    hip = np.array([person['waist_center_x'],102.8]) + torso_offset(motion,frame,102.8)
    ankle_rest=np.array([ankle_x,125.1])
    # Roll about the load-bearing heel, then the ball of the foot. The shoe
    # itself is a rigid painted wedge: heel, instep, toe cap and sole turn together.
    heel=ankle_x-6.4
    toe=ankle_x+(17.5 if person is PEOPLE['Body'] else 14.2)
    floor=np.array([heel+grip*(toe-heel),132.6])
    radians=math.radians(angle)
    foot_pos=floor+np.array([step,-lift])
    # Sole profiles and heel radii vary between the bare base and the three
    # sorts of boot. Normalize the real loaded silhouette to the floor.
    sample=sole-floor
    max_y=(sample[:,0]*math.sin(radians)+sample[:,1]*math.cos(radians)).max()
    foot_pos[1]=132.7-lift-max_y
    ankle=foot_pos+rotate(ankle_rest-floor,radians)
    if lift:
        # In flight the toe has left its ground pivot. Move the ankle along
        # its own recovery arc so a broad chibi foot cannot drive the knee
        # upward through the hem. Preserve the drawn instep/heel section.
        ankle[0]=ankle_rest[0]+step
    legvec=ankle-hip
    thigh,shin=12.5,11.4
    distance=max(.01,np.linalg.norm(legvec))
    unit=legvec/distance
    length=min(distance,thigh+shin-.01)
    along=(thigh**2-shin**2+length**2)/(2*length)
    side=math.sqrt(max(0,thigh**2-along**2))
    knee=hip+along*unit+side*across(unit)
    # A passing knee must still sit below the hip even on the deepest fold.
    # Catch a bad recovery key before it can spread to the wardrobe atlases.
    if knee[1] - hip[1] < .45 * thigh:
        raise ValueError(f'{motion} phase {phase + 1}: thigh folds back along the waist')
    knee_rest=np.array([knee_x,115.])
    saxis=across(normalize(ankle-knee))
    source=[(hip_x,97.8),(hip_x,102.8),tuple(knee_rest),tuple(ankle_rest),(ankle_x,129.)]
    dest=[hip-(knee-hip)*.37,hip,knee,ankle,ankle+normalize(ankle-knee)*3.9]
    qaxis = across(normalize(knee-hip))
    # Intersect the two outer edges at a bent knee, as for a stroked
    # polyline. A unit bisector would shrink its width in both limbs.
    knee_axis = normalize(qaxis+saxis)
    knee_axis /= max(.90, np.dot(knee_axis,saxis))
    axes=[qaxis,qaxis,knee_axis,saxis,saxis]
    cuff_delta = None
    if person is PEOPLE['Body'] or person is PEOPLE['Hunter']:
        # These trouser openings are cut across the thigh. The folded shin
        # must not turn either opening into a pointed flap.
        tilt = np.clip(math.atan2(qaxis[1],qaxis[0]), -math.radians(17), math.radians(17))
        cuff_delta = np.array([math.cos(tilt),math.sin(tilt)]) - knee_axis

    def move_foot(x,y):
        cx,cy=x-ankle_rest[0],y-ankle_rest[1]
        c,s=math.cos(radians),math.sin(radians)
        return ankle[0]+c*cx-s*cy,ankle[1]+s*cx+c*cy

    def pose_leg(x,y):
        thigh_x,thigh_y=attach(x,y,source,dest,axes)
        if cuff_delta is not None:
            # Taper to the hip above and the instep below. The seam stays
            # attached through the transition from the trousers to the boot.
            cuff_weight = np.interp(y, [102.8, knee_rest[1], 122.4], [0., 1., 0.])
            seam_x = np.interp(y, [102.8, knee_rest[1], ankle_rest[1]], person['leg'])
            across_cuff = cuff_weight * (x-seam_x)
            thigh_x += cuff_delta[0] * across_cuff
            thigh_y += cuff_delta[1] * across_cuff
        if person is PEOPLE['Body']:
            # Both upper sleeves are sewn into the same rise. Weight their
            # tops to the waist and their cuffs fully to the independent leg.
            w=np.clip((y-102.8)/8.2,0,1)
            hip_x_offset,hip_y_offset=torso_offset(motion,frame,y)
            tx=x+pelvis_shift+hip_x_offset
            ty=y+hip_y_offset
            thigh_x=tx+(thigh_x-tx)*w
            thigh_y=ty+(thigh_y-ty)*w
        # The lower calf rolls into the instep. Both cutouts use exactly
        # the shoe transform at their shared ankle, including during toe-off.
        instep_x,instep_y=move_foot(x,y)
        cuff=np.clip((y-117.)/(ankle_rest[1]-117.),0.,1.)
        return thigh_x+(instep_x-thigh_x)*cuff,thigh_y+(instep_y-thigh_y)*cuff
    leg=rig.mesh_map([34,46,54,62,82],[97.8,102.8,106,108,111,115,118,122.4,125.1,129],
                     pose_leg)
    foot=rig.mesh_map([34,82],[120,137],move_foot)
    if include_thigh:
        return leg,foot,angle,knee - (knee_x, knee_rest[1]+torso_offset(motion,frame,103)[1])
    return leg,foot,angle


def over_thighs(person, motion, frame, thigh_offsets, rig):
    """Bend one continuous tunic or apron across the two independently posed thighs."""
    far, near = thigh_offsets
    waist = person['waist_center_x']
    belt = 98.5
    hem_y = max(height for _,height in person['hem'])
    # Quilted mail is stiffer than cloth. The apron has room in front of
    # the leg and its pocket sits above the free edge.
    knee_follow = .57 if person is PEOPLE['Veteran'] else .78

    def deform(x,y):
        body_x, body_y = torso_offset(motion,frame,y)
        hanging = np.clip((y-belt)/(hem_y-belt),0,1)
        hanging *= hanging
        across_hem = np.clip((x-waist)/13,-1,1)
        # Most of the visible surface touches the near thigh. As either
        # knee passes the other, the leading and trailing edges open around
        # both legs, while the waist and the pocket attachment stay sewn on.
        spread = np.abs(near[0]-far[0]) * .5
        reach = .72*near[0] + .28*far[0] + .58 * across_hem * spread
        lift = .72*near[1] + .28*far[1] - .21 * np.maximum(0,across_hem) * spread
        return (x+body_x + knee_follow*hanging*reach,
                y+body_y + knee_follow*hanging*lift)

    return rig.mesh_map([0,35,waist-11,waist,waist+11,86,112],
                        [0,60,72,belt,102,104,108,hem_y,144],deform)


def check_ankle(shin, shin_map, shoe, shoe_map, angle, pose):
    """Only the painted shoe may reach below its sole; the ankle must join it."""
    shin_origin, shin_lookup = shin_map
    foot_origin, foot_lookup = shoe_map
    shin_mask = shin[:,3][shin_lookup] > 128
    foot_mask = shoe[:,3][foot_lookup] > 128
    normal = np.array((-math.sin(math.radians(angle)), math.cos(math.radians(angle))))

    def outer_edge(mask, origin):
        rows, cols = np.nonzero(mask)
        if not len(cols):
            raise ValueError(f'{pose}: missing painted shin or foot')
        return np.max(cols * normal[0] + rows * normal[1]) + np.dot(origin, normal)

    overhang = outer_edge(shin_mask, shin_origin) - outer_edge(foot_mask, foot_origin)
    if overhang > 1.0:
        raise ValueError(f'{pose}: lower leg protrudes {overhang:.1f} pixels below its own sole')
    left, top = np.maximum(shin_origin, foot_origin)
    right, bottom = np.minimum(shin_origin + np.array(shin_mask.shape[::-1]),
                               foot_origin + np.array(foot_mask.shape[::-1]))
    shin_join = shin_mask[top-shin_origin[1]:bottom-shin_origin[1],
                         left-shin_origin[0]:right-shin_origin[0]]
    foot_join = foot_mask[top-foot_origin[1]:bottom-foot_origin[1],
                         left-foot_origin[0]:right-foot_origin[0]]
    if right <= left or bottom <= top or not np.any(shin_join & foot_join):
        raise ValueError(f'{pose}: foot is detached from its own ankle')


def arm_map(person,motion,frame,near,rig):
    run=motion=='Run'
    track=RUN_ARMS if run else WALK_ARMS
    phase=(frame+(0 if near else len(track)//2))%len(track)
    swing,follow=track[phase]
    shoulder,elbow,hand = np.array(person['joints'],float)
    upper=elbow-shoulder; fore=hand-elbow
    anchor=shoulder+torso_offset(motion,frame,shoulder[1])
    # Elbow swings about the shoulder; flexion draws the hand up in front of it.
    # Even in forward extension the near fist stays attached to its own sleeve.
    humerus=rotate(upper,math.radians(-(9+35*swing if run else 3+19*swing)))
    radius=rotate(fore,math.radians(-(43+27*follow if run else 13+14*follow)))
    e=anchor+humerus; wrist=e+radius
    r1=rotate((1.,0.),math.atan2(humerus[1],humerus[0])-math.atan2(upper[1],upper[0]))
    r2=rotate((1.,0.),math.atan2(radius[1],radius[0])-math.atan2(fore[1],fore[0]))
    cap=shoulder-np.array([0,9.])
    tip=hand+np.array([0.,8.])
    source=[cap,shoulder,elbow,hand,tip]
    dest=[anchor+rotate((0.,-9.),math.atan2(r1[1],r1[0])),anchor,e,wrist,
          wrist+rotate((0.,8.),math.atan2(r2[1],r2[0]))]
    axes=[r1,r1,normalize(r1+r2),r2,r2]
    marks=sorted({65.,float(shoulder[1]),float(elbow[1]),float(hand[1]),115.,82.,96.})
    return rig.mesh_map([35,43,51,58,67],marks,lambda x,y:attach(x,y,source,dest,axes))


_PREPARED = None


def render_profile(layers,motion,frame):
    import bake_motion as rig
    from chibi_outfit_motion import outfit_surface, stitch_lining
    global _PREPARED
    if _PREPARED is None or _PREPARED[0] is not layers:
        parts={}
        for name,view in layers.items():
            family=name.removesuffix('Outfit')
            if name == 'Body' or name.endswith('Outfit'):
                rgba=view['Right'][:-1].reshape(rig.H*rig.SCALE,rig.W*rig.SCALE,4)
                fit = PEOPLE.get(family, PEOPLE['Body'])
                parts[name]=separate(rgba,fit,rig,bare_foot=(name == 'Body'))
        _PREPARED=layers,parts
    parts=_PREPARED[1]
    def torso_map(x,y):
        dx,dy=torso_offset(motion,frame,y)
        return x+dx,y+dy
    torso=rig.mesh_map([0,56,112],[0,60,72,104,144],torso_map)
    frames={}
    for name,views in layers.items():
        dest=Image.new('RGBA',rig.STAGE)
        def put(pixels, space, darken=False, tuck_shorts=False):
            origin,lookup=space
            sample=pixels[lookup]
            if tuck_shorts:
                # When the spent leg folds behind the hip, the cuff rolls
                # up against the waistband. Only the worn cloth tucks in;
                # the foot and the exposed rear calf keep their own track.
                y,x=np.mgrid[:lookup.shape[0],:lookup.shape[1]]
                x=(origin[0]+x+.5-rig.OFFSET[0])/rig.SCALE
                y=(origin[1]+y+.5-rig.OFFSET[1])/rig.SCALE
                waist_top=96+torso_offset(motion,frame,96)[1]
                stop=waist_top+np.clip((53-x)*.85,0,6)
                folded=(lookup>=0)&(lookup < person['join']*rig.SCALE * rig.W*rig.SCALE)
                fold=folded & (y<stop)
                sample[fold]=part['beneathShorts'][lookup[fold]]
            if darken:
                # Fixed depth value. An occluded limb doesn't change lighting
                # as it swings forwards and backwards.
                sample[:,:,:3]=(sample[:,:,:3].astype(np.uint16)*83//100).astype(np.uint8)
            dest.alpha_composite(Image.fromarray(sample),tuple(origin))
        if name in parts:
            part=parts[name]
            person=PEOPLE.get(name.removesuffix('Outfit'), PEOPLE['Body'])
            put(part['arm'],arm_map(person,motion,frame,False,rig),True)
            thigh_offsets = []
            for near in (False,True):
                leg,foot,angle,thigh=leg_map(person,motion,frame,near,rig,part['sole'],include_thigh=True)
                thigh_offsets.append(thigh)
                shoe = part['turnedShoe'] if angle >= 23 else part['shoe']
                check_ankle(part['leg'], leg, shoe, foot, angle,
                            f'{name}/Right/{motion}/{frame + 1}/{"near" if near else "far"}')
                put(part['leg'],leg,not near,tuck_shorts=name=='Body')
                put(shoe,foot,not near)
            core, cape = part['core'], part['cape']
            if name == 'HunterOutfit':
                # Both overlapping garment pieces must take the same pose;
                # otherwise a second resting cloak edge shows under the arm.
                period = len(RUN_FEET if motion == 'Run' else WALK_FEET)
                core = outfit_surface(core,name,'Right',motion,frame,period)
                cape = outfit_surface(cape,name,'Right',motion,frame,period)
            cloth_map = over_thighs(person,motion,frame,thigh_offsets,rig) if name.endswith('Outfit') else torso
            put(core,cloth_map)
            put(part['arm'],arm_map(person,motion,frame,True,rig))
            if cape is not None:
                put(cape,torso)
            bx,by=rig.OFFSET
            bob=torso_offset(motion,frame,103)[1]
            y0=round((96+bob)*rig.SCALE)+by
            y1=round((117+bob)*rig.SCALE)+by
            stitch_lining(dest,(bx+40*rig.SCALE,y0,bx+81*rig.SCALE,y1),part['lining'])
        else:
            put(views['Right'],torso)
        box=dest.getbbox()
        frames[name]=(box,dest.crop(box)) if box else (None,None)
    return frames

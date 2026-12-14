"""Register the drawn character turnaround and separate it into interchangeable parts."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from wardrobe_pixels import registered_frame

HERE = Path(__file__).resolve().parent
WIDTH, HEIGHT = 112, 144
NAMES = ('Body', 'Hunter', 'Veteran', 'Craftsman')
FACES = ('Front', 'Right', 'Back')
# The full sheet uses a common line of sight. Map pupils, jaw, waist,
# knee and floor marks onto the shared rig, allowing extra room for hair.
REGISTRATION = {
    'Body': ((231,554,853), ((119,160,232,294,339), (114,160,232,294,340), (119,159,232,294,338))),
    'Hunter': ((231,554,853), ((476,516,604,665,711), (475,518,604,665,711), (476,517,604,665,711))),
    'Veteran': ((234,554,853), ((818,854,940,1011,1064), (815,851,940,1011,1064), (817,853,940,1011,1064))),
    'Craftsman': ((234,554,853), ((1180,1217,1309,1372,1427), (1174,1212,1309,1372,1426), (1180,1217,1309,1372,1427))),
}
CROP_ROWS = ((21,354),(371,726),(733,1077),(1084,1444))


# A 112×144 drawing occupies the original 336×432 registration canvas. The
# sole is on scanline 399 in rig space; colour and coverage use 3×3 cells.
SIZE = (336, 432)
FLOOR = 399
EYE_X = {'Body': (171,212,169), 'Hunter': (168,219,170),
         'Veteran': (169,220,172), 'Craftsman': (168,220,168)}


def crop_native(master, name, view):
    row, col = NAMES.index(name), FACES.index(view)
    centres, marks = REGISTRATION[name]
    floor = marks[col][-1]
    left, top = centres[col]-168, floor-FLOOR
    crop = master.crop((left, top, left+SIZE[0], top+SIZE[1]))
    a = np.array(crop)
    ymin,ymax = CROP_ROWS[row]
    yy = np.arange(SIZE[1])+top
    a[(yy<ymin)|(yy>=ymax)] = 0
    # Remove isolated low-opacity specks in the master's generous margins.
    solid = Image.fromarray(np.uint8(a[:,:,3]>=130)*255).copy()
    ImageDraw.floodfill(solid, (168,247), 128)
    core = Image.fromarray(np.uint8(np.asarray(solid)==128)*255)
    if core.getbbox() is None:
        raise ValueError(f'Invalid body seed: {name}/{view}')
    silhouette = core.filter(ImageFilter.MaxFilter(5))
    a[:,:,3] *= np.asarray(silhouette)>0
    # The image export leaves flat paint at ~99% opacity. Restore continuous
    # opaque paint inside the silhouette so one layer can truly cover another.
    interior=np.asarray(core.filter(ImageFilter.MinFilter(3)))>0
    a[:,:,3][interior & (a[:,:,3]>180)]=255
    a[a[:,:,3]==0]=0
    result=Image.fromarray(a)
    return result.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if view=='Right' else result


def trace_coordinates(name,view):
    j=FACES.index(view)
    eye,jaw,belt,knee,floor=REGISTRATION[name][1][j]
    yy = np.arange(SIZE[1])+floor-FLOOR+.5
    grid_y = np.interp(yy,(eye-52/.295,eye,jaw,belt,knee,floor,floor+34),
                       (0,52,65,91,114,133,144))
    sx = np.interp(grid_y,(0,65,80,144),(.296,.296,.32,.32))
    grid_x = 56 + (np.arange(SIZE[0])+.5-168)*sx[:,None]
    return np.floor(grid_x).astype(int).clip(0,WIDTH-1),np.floor(grid_y).astype(int).clip(0,HEIGHT-1)[:,None]


# Each trace follows the lower edge of the head on the art. Feather tips and
# raised pauldrons are outside this line and belong to the coat.
HEAD_EDGE = {
    ('Hunter','Front'): [(0,54),(36,54),(41,57),(42,61),(46,62),(51,67),(55,70),(58,69),(61,65),(67,63),(70,60),(73,63),(79,67),(81,63),(80,54),(112,54)],
    ('Hunter','Right'): [(0,52),(31,52),(31,63),(36,63),(40,61),(44,58),(47,61),(51,62),(54,62),(59,63),(63,65),(69,67),(75,64),(80,60),(85,54),(112,54)],
    ('Hunter','Back'): [(0,55),(37,55),(41,60),(45,62),(50,64),(53,69),(56,71),(59,69),(63,64),(68,63),(71,60),(74,57),(78,54),(112,54)],
    ('Veteran','Front'): [(0,60),(36,59),(41,60),(42,66),(46,71),(51,73),(57,75),(63,73),(68,70),(70,67),(70,62),(75,60),(112,60)],
    ('Veteran','Right'): [(0,62),(40,61),(44,64),(50,67),(55,67),(59,69),(64,72),(71,75),(75,74),(80,73),(83,70),(83,63),(86,60),(112,60)],
    ('Veteran','Back'): [(0,61),(38,61),(43,63),(48,65),(54,66),(61,67),(67,65),(71,63),(75,61),(112,61)],
    ('Craftsman','Front'): [(0,62),(38,61),(42,62),(43,66),(47,69),(52,70),(59,71),(65,69),(68,67),(70,62),(74,61),(112,61)],
    ('Craftsman','Right'): [(0,61),(39,60),(39,67),(44,67),(49,64),(52,64),(57,65),(61,68),(67,70),(74,71),(79,69),(82,67),(82,61),(85,60),(112,60)],
    ('Craftsman','Back'): [(0,61),(39,61),(44,62),(49,64),(53,68),(57,71),(61,68),(64,64),(69,63),(74,61),(112,61)],
}
# Boundaries between the hairline, visible cheeks and ears, traced in the
# canonical frame. The nose and outer ear come from the common body.
FRINGE_FRONT=[(81,26),(81,53),(73,56),(70,55),(69,49),(68,45),(66,42),(62,41),(58,42),(56,44),(53,43),(50,42),(47,42),(45,44),(44,47),(44,53),(42,57),(40,58),(35,53),(30,45),(30,23)]
FRINGE_RIGHT=[(77,26),(79,38),(76,43),(73,42),(69,41),(65,42),(63,46),(62,50),(60,51),(57,50),(55,51),(53,53),(53,56),(54,59),(57,61),(57,63),(48,63),(45,60),(42,64),(37,66),(28,64),(28,25)]
VETERAN_FRINGES={
    'Front': [[(35,28),(73,26),(73,37),(66,38),(64,37),(60,36),(59,34),(54,34),(57,38),(56,39),(53,38),(48,37),(46,39),(44,42),(44,48),(43,51),(40,52),(35,49)],
              [(63,35),(70,35),(77,41),(78,50),(73,52),(69,50),(69,45),(68,41)]],
    'Right': [[(35,29),(69,29),(69,34),(65,35),(60,36),(57,38),(60,40),(63,43),(62,46),(61,51),(58,51),(55,50),(53,52),(52,55),(54,59),(56,61),(56,66),(51,66),(43,62),(37,57)]],
}

BEARD = {
    ('Hunter','Front'): [(52,63),(54,62),(56,63),(57,62),(59,64),(59,67),(57,70),(54,70),(52,67)],
    ('Hunter','Right'): [(68,62),(72,62),(74,61),(77,60),(78,62),(76,64),(76,66),(74,67),(70,67),(68,66)],
    ('Veteran','Front'): [(40,57),(42,58),(44,60),(47,61),(49,60),(52,58),(56,59),(60,58),(63,60),(67,61),(69,58),(71,57),(72,64),(70,68),(67,72),(61,75),(52,75),(46,73),(42,69)],
    ('Veteran','Right'): [(58,57),(60,59),(63,61),(66,61),(69,58),(72,57),(76,58),(80,59),(81,62),(79,64),(81,66),(84,68),(83,72),(79,75),(73,75),(66,73),(60,70),(57,66)],
    ('Craftsman','Front'): [(40,57),(43,57),(46,59),(49,59),(52,57),(56,57),(59,57),(62,58),(65,59),(68,58),(70,56),(72,57),(71,64),(69,68),(65,71),(55,72),(47,70),(43,67)],
    ('Craftsman','Right'): [(59,57),(62,58),(64,60),(67,60),(70,57),(74,57),(77,57),(80,59),(80,61),(78,63),(80,64),(82,65),(82,68),(78,71),(72,72),(66,70),(61,67),(58,64)],
}


def polygon(points):
    mask = Image.new('1', (WIDTH, HEIGHT))
    ImageDraw.Draw(mask).polygon(points, fill=1)
    return np.asarray(mask)


def cut(image, mask):
    rgba=np.array(image)
    rgba[~mask]=0
    return Image.fromarray(rgba)


# Apertures in native texels measured from the eye anchor. The old face trace
# extended out to the skin/ink edge of the donor's ears and jaw. Transporting
# those disjoint strokes to another head printed a second partial outer contour.
EXPRESSION = {
    'Front': (((-38,-27),(-15,-32),(15,-32),(39,-26),(41,4),(33,17),(21,23),
               (-21,23),(-33,18),(-40,6)), ((-17,20),(17,20),(17,30),(-17,30))),
    'Right': (((-18,-28),(7,-28),(13,-22),(13,-5),(11,12),(-12,15),(-19,4)),),
}


def separate_expression(parts, actor, bare, name, view, body):
    # The silver ring and its exposed crown form one removable hairstyle.
    if view == 'Back':
        parts['Hair'].alpha_composite(parts['Face'])
        parts['Face'] = Image.new('RGBA', SIZE)
        return
    i = FACES.index(view)
    def eye(role):
        marks = REGISTRATION[role][1][i]
        return EYE_X[role][i], FLOOR + marks[0] - marks[-1]
    ex, ey = eye(name)
    bx, by = eye('Body')
    mask = Image.new('1', SIZE)
    for outline in EXPRESSION[view]:
        ImageDraw.Draw(mask).polygon([(ex+x, ey+y) for x,y in outline], fill=1)
    mask = np.asarray(mask)
    face = np.asarray(parts['Face'])
    painted = face[:,:,3] > 0
    blank = Image.new('RGBA', SIZE)
    blank.paste(bare, (ex-bx, ey-by))
    skin = np.array(blank)
    y,x = np.ogrid[:SIZE[1],:SIZE[0]]
    r,g,b = np.moveaxis(skin[:,:,:3].astype(int),2,0)
    warm_skin = (r>=153) & (g>85) & (r-g>35) & (g-b>28)
    # The donor's unpainted brow/eyelid pixels need skin behind them, even
    # when the wearer's original eye or eyebrow falls under that exact spot.
    skin[mask & (y<ey+17) & ~warm_skin,:3] = skin[ey+18,ex+7,:3]
    skin[painted] = face[painted]
    skin[~mask | (~painted & (np.asarray(actor)[:,:,3] < 255))] = 0
    parts['Face'] = Image.fromarray(skin)
    # Give the remaining seam paint to the fitting it joins so the outline
    # leaves with the beard or sideburn.
    fringe = ~mask & painted
    chin = (y>ey+(9 if view=='Front' else 7)) & (abs(x-ex)<(55 if view=='Front' else 28))
    if view == 'Right':
        # The nose and lip are part of the wearer's profile. They can never
        # ride out with a beard or ride around the ear with the sideburn.
        nose = fringe & (x > ex-8) & (y > ey-17)
        body.paste(cut(Image.fromarray(face), nose), (0,0), Image.fromarray(nose))
        fringe &= ~nose
    for slot, region in (('Beard',fringe & chin),('Hair',fringe & ~chin)):
        edge = cut(Image.fromarray(face), region)
        edge.alpha_composite(parts[slot])
        parts[slot] = edge
    if view == 'Right':
        # The side brim of a beard follows the painted whiskers. The iris,
        # nose bridge, ear and exposed cheek belong to the head above it.
        whiskers={
          'Hunter': ((170,260),(210,230),(215,209),(223,203),(230,197),(237,194),(241,206),(258,220)),
          'Veteran': ((165,190),(174,174),(179,170),(185,165),(193,171),(200,176),(209,168),(217,163),(225,163),(234,164),(241,170),(247,171),(258,179)),
          'Craftsman': ((167,190),(175,174),(181,165),(187,160),(194,165),(202,170),(206,171),(212,165),(220,160),(231,160),(239,165),(247,164),(258,177)),
        }
        edge=np.interp(np.arange(SIZE[0]), *zip(*whiskers[name]))
        a=np.array(parts['Beard'])
        move=(a[:,:,3]>0) & (y<edge)
        for owner, region in ((parts['Face'], move & mask), (body, move & ~mask)):
            owner.paste(cut(Image.fromarray(a),region), (0,0), Image.fromarray(region))
        a[move]=0
        parts['Beard']=Image.fromarray(a)


def native_masks(portrait,name,view):
    ix,iy=trace_coordinates(name,view)
    y=np.arange(HEIGHT)[:,None]
    x=np.arange(WIDTH)
    edge_x,edge_y=zip(*HEAD_EDGE[name,view])
    head=(y <= np.interp(x,edge_x,edge_y))[iy,ix]
    pixels=np.asarray(portrait)
    r,g,b=np.moveaxis(pixels[:,:,:3].astype(float),2,0)
    if view=='Back':
        if name in ('Hunter','Craftsman'):
            # Trace the native garment colour directly around the hanging
            # lock. A few olive/yellow texels run inside the coarse hair trace.
            cloth = ((r < 1.51*g) & (g-b>9)) if name=='Hunter' else ((g>78) & (g>1.55*b) & (r<1.99*g))
            for col in range(143,195):
                bottom = np.flatnonzero(head[:,col])[-1]+1
                lo,hi=bottom-10,bottom+9
                sample = cloth[lo:hi,col]
                solid = np.flatnonzero(sample[:-2] & sample[1:-1] & sample[2:])
                if len(solid):
                    head[lo:hi,col] = np.arange(hi-lo)<solid[0]
        hair=head.copy()
        # The old soldier's crown is bald. Keep the round patch of warm
        # scalp separate from the rim of silver hair for beard/hair swaps.
        if name=='Veteran':
            scalp=(iy>=33)&(iy<=47)&(ix>43)&(ix<68)&(r-g>45)&(g-b>24)
            hair &= ~scalp
        beard=np.zeros_like(head)
    else:
        fringes=VETERAN_FRINGES[view] if name=='Veteran' else [
            FRINGE_FRONT if view=='Front' else FRINGE_RIGHT]
        hair=np.logical_or.reduce([polygon(p) for p in fringes])[iy,ix]
        if name=='Hunter' and view=='Front':
            hair |= polygon([(70,53),(75,55),(80,58),(82,64),(81,67),(74,65),(69,61)])[iy,ix]
        if view=='Right' and name=='Craftsman':
            hair |= polygon([(34,54),(47,54),(53,60),(54,63),(51,64),(45,67),(38,69),(34,65)])[iy,ix]
        hair &= head
        # Keep intact ears and the exposed forehead with the face. On this
        # sheet warm skin and cool silver are distinct painted ramp families.
        skin=(r>150)&(g>.56*r)&(g-b>22)
        hair &= ~skin | ((name!='Veteran') & (iy<43))
        beard=polygon(BEARD[name,view])[iy,ix] & head & ~hair
        if name!='Hunter':
            silver=(r-g<59)&(g-b<28)&(r>80)&(iy>55)&(iy<74)
            jaw_zone=polygon([(40,55),(70,55),(74,61),(71,73),(64,76),(47,76),(40,70)])[iy,ix] if view=='Front' else polygon([(56,54),(78,54),(85,63),(84,75),(67,76),(57,68)])[iy,ix]
            beard |= silver & head & jaw_zone & ~hair
            # Take the outline of the grey beard with it. Its lower ink extends
            # beyond the chin into the collar for both bearded characters.
            low=75 if name=='Veteran' else 72
            if view=='Front':
                region=polygon([(40,56),(71,56),(72,63),(71,69),(67,low),(60,low+2),(50,low+2),(44,low-2),(40,68)])[iy,ix]
            else:
                region=polygon([(57,54),(79,54),(84,61),(85,69),(81,low),(72,low+2),(65,low),(59,low-3),(55,65)])[iy,ix]
            paint=(r>84)&(r-g<56)&(g-b<27)&(r>g+8)&(g>b+2)
            seeds=region & paint & (pixels[:,:,3]>30)
            border=np.asarray(Image.fromarray(seeds).convert('L').filter(ImageFilter.MaxFilter(15)))>0
            outline=(r<119)&(g<86)&(b<92)&(r>g)&(r>b)
            extra=region & (seeds|(outline&border)) & ~hair
            head |= extra
            beard |= extra
        else:
            beard &= ~skin
        # The cap is lifted as one piece, including its ink and the narrow
        # forehead skin between locks. A shaved role exposes the clean scalp.
        hair |= head & (iy<45)
        if name=='Craftsman' and view=='Right':
            tail=(ix<50)&(iy>=60)&(iy<=68)
            head |= tail
            hair |= tail
        if name=='Hunter' and view=='Front':
            tip=(ix>=72)&(ix<=82)&(iy>=59)&(iy<=67)&(r>1.43*g)&(b>.44*g)
            head |= tip
            hair |= tip
        if name=='Hunter' and view=='Right':
            quiver=(ix<52)&(iy>=59)&((r>g+14)&(g>b+30))
            head &= ~quiver
            hair &= ~quiver
        if name=='Veteran' and view=='Right':
            # Carry the outline of the beard past the tip of the side collar.
            yy,xx=np.ogrid[:SIZE[1],:SIZE[0]]
            collar_edge=np.interp(yy, [211,220,229], [217,222,226])
            corner=(yy>=212)&(yy<=224)&(xx>collar_edge+1)&(xx<249)&(pixels[:,:,3]>0)
            head |= corner
            beard |= corner
    # A jaw-ink tip or hair strand can extend beyond the coarse head trace.
    # Keep the coat's connected silhouette and transfer those islands to
    # their movable parent, including the faint pixels immediately outside.
    alpha = pixels[:,:,3]
    coat = Image.fromarray(np.uint8((~head) & (alpha>24))*255).copy()
    ImageDraw.floodfill(coat, (168,266), 128)
    connected = Image.fromarray(np.uint8(np.asarray(coat)==128)*255)
    around_coat = np.asarray(connected.filter(ImageFilter.MaxFilter(3))) > 0
    islands = Image.fromarray(np.uint8(np.asarray(coat)==255)*255)
    near_island = np.asarray(islands.filter(ImageFilter.MaxFilter(5))) > 0
    fringe = (~head) & (alpha>0) & near_island & (~around_coat) & (np.arange(SIZE[1])[:,None] < 236)
    head |= fringe
    if view == 'Back':
        hair |= fringe
    else:
        along_hair = np.asarray(Image.fromarray(np.uint8(hair & (alpha>24))*255).filter(
            ImageFilter.MaxFilter(17))) > 0
        hair |= fringe & along_hair
        beard |= fringe & ~along_hair
    if name=='Craftsman' and view=='Right':
        # The dark piping below the tied hair belongs to the shirt collar.
        yy,xx=np.ogrid[:SIZE[1],:SIZE[0]]
        collar_piping=(xx>=142)&(xx<=147)&(yy>=195)&(yy<=199)
        hair &= ~collar_piping
        head &= ~collar_piping
        beard &= ~collar_piping
    return head,hair,beard


def bald_underlay(bare,own,name,view):
    # All roles reuse the original clean head. Register the pupils to the
    # wardrobe's native position and retain enough neck to meet the collar.
    j=FACES.index(view)
    cols=REGISTRATION['Body'][1][j]
    base_y=FLOOR-cols[-1]+cols[0]
    marks=REGISTRATION[name][1][j]
    eye=FLOOR-marks[-1]+marks[0]
    delta=(EYE_X[name][j]-EYE_X['Body'][j],eye-base_y)
    if view=='Front': edge=[(0,214),(96,214),(116,214),(131,217),(144,220),(149,235),(190,235),(196,222),(211,214),(234,210),(336,210)]
    elif view=='Right': edge=[(0,196),(126,196),(144,212),(158,218),(161,231),(189,231),(191,220),(212,220),(228,209),(250,199),(336,199)]
    else: edge=[(0,210),(106,210),(129,211),(140,220),(145,234),(192,234),(198,220),(217,210),(336,210)]
    xs,ys=zip(*edge)
    x=np.arange(SIZE[0])
    neck_edge=np.interp(x,xs,ys)
    # Continue a narrow wedge of the original upper chest to the collar.
    # Full beards cover this strip, but the bare chin needs it on removal.
    neck_x = 175 if view=='Right' else 168
    neck_edge=np.maximum(neck_edge,265 - .80*np.abs(x-neck_x))
    neck=np.arange(SIZE[1])[:,None]<=neck_edge
    layer=Image.new('RGBA',SIZE)
    layer.paste(cut(bare,neck),delta)
    # Where the source has fractional coverage, the finishing artwork must
    # own the edge once. This prevents doubling dark ink at any zoom.
    result=np.array(layer)
    result[np.asarray(own)[:,:,3]<255]=0
    # Fitting can strand faint edge pixels outside the clean skull, visible
    # when its matching hair is removed. Keep the connected head and its rim.
    painted = Image.fromarray(np.uint8(result[:,:,3] > 24) * 255).copy()
    ImageDraw.floodfill(painted, (168 + delta[0], base_y + delta[1]), 128)
    head = Image.fromarray(np.uint8(np.asarray(painted) == 128) * 255)
    result[np.asarray(head.filter(ImageFilter.MaxFilter(3))) == 0] = 0
    return Image.fromarray(result)


COLLARS = {
    # Native staircase of the neckline and a clean textile swatch nearby.
    ('Hunter', 'Front'): ([(143,200),(156,205),(166,210),(176,209),(190,199)], (126,211,141,220)),
    ('Hunter', 'Right'): ([(180,196),(192,199),(202,202),(207,206),(215,219)], (172,211,185,221)),
    ('Veteran', 'Front'): ([(115,197),(133,197),(146,201),(157,203),(180,203),(194,199),(215,193)], (117,231,138,241)),
    ('Veteran', 'Right'): ([(153,194),(168,194),(185,197),(200,200),(213,205),(222,220),(226,229)], (150,212,163,226)),
    ('Craftsman', 'Front'): ([(119,194),(136,192),(150,198),(161,202),(176,202),(190,198),(207,191),(218,196)], (154,218,170,228)),
    ('Craftsman', 'Right'): ([(162,188),(179,192),(193,195),(204,200),(211,208),(218,224)], (158,211,172,223)),
}


def repair_collar(coat, actor, cover, name, view):
    """Paint the neckline revealed when a beard is shortened or removed."""
    if (name, view) not in COLLARS:
        return coat
    outline, swatch = COLLARS[name, view]
    rgba = np.array(coat)
    y, x = np.indices(rgba.shape[:2])
    neckline = np.rint(np.interp(x, *zip(*outline)))
    depth = y - neckline
    shown = (cover & (np.asarray(actor)[:,:,3] == 255) & (rgba[:,:,3] == 0)
             & (x >= outline[0][0]) & (x <= outline[-1][0]) & (depth >= 0))
    # Extend a two-dimensional piece of the actual cloth. Extending an edge
    # pixel in each column produced thin transparent lines in a shaved collar.
    x0, y0, x1, y1 = swatch
    cloth = np.asarray(actor)[y0 + (y-y0) % (y1-y0), x0 + (x-x0) % (x1-x0), :3].copy()
    if name == 'Craftsman':
        # The apron straps continue under the beard on top of the ochre shirt.
        if view == 'Front':
            strap = np.minimum(np.abs(x-133), np.abs(x-200))
        else:
            strap = np.abs(x - (181 + (y-200)*.84))
        cloth[strap < 10] = (86,42,38)
        cloth[strap < 6] = (156,65,51)
    cloth[depth < 5] = np.rint(cloth[depth < 5].astype(float) * .75)
    cloth[depth < 2] = (63,39,40)
    rgba[shown,:3] = cloth[shown]
    rgba[shown,3] = 255
    return Image.fromarray(rgba)


def back_collar(coat, actor, hair, name):
    """Continue the back neckline under a removable ponytail, using its own tailoring."""
    c=np.array(coat)
    opaque=np.asarray(actor)[:,:,3]==255
    # Fill only texels hidden by the opaque native lock. Extend the palette
    # from both shoulders and the exposed fabric below. Sampling each column
    # separately would leave vertical hair-shaped stripes on a shaved head.
    neckline=199 if name=='Hunter' else 186
    y,x=np.mgrid[neckline:neckline+42,138:201]
    top=neckline+np.rint(4*np.clip(1.-((x-169)/29.)**2,0,1))
    patch=c[neckline:neckline+42,138:201]
    hidden=(y>=top) & hair[y,x] & opaque[y,x] & (patch[:,:,3]==0)
    # Continue the surrounding pigment into the gap. Ignore the transparent
    # skin opening above the collar when collecting neighbours.
    colours=patch[:,:,:3].astype(float)
    known=patch[:,:,3]>225
    column=np.arange(patch.shape[1])
    first_fabric=np.argmax(known & (y>=top),axis=0)
    swatch=patch[np.minimum(first_fabric+7,patch.shape[0]-1),column,:3]
    swatch=np.asarray(Image.fromarray(swatch[None,:,:]).filter(ImageFilter.GaussianBlur(4)))[0]
    pigment=np.broadcast_to(swatch, colours.shape)
    for _ in range(45):
        valid=np.pad(known,1,mode='edge')
        paint=np.pad(colours,((1,1),(1,1),(0,0)),mode='edge')
        neighbours=(valid[:-2,1:-1].astype(int)+valid[2:,1:-1]+valid[1:-1,:-2]+valid[1:-1,2:])
        mixed=(paint[:-2,1:-1]*valid[:-2,1:-1,None]+paint[2:,1:-1]*valid[2:,1:-1,None]+
               paint[1:-1,:-2]*valid[1:-1,:-2,None]+paint[1:-1,2:]*valid[1:-1,2:,None])
        take=hidden & (neighbours>0)
        colours[take]=.76*mixed[take]/neighbours[take,None]+.24*pigment[take]
        known |= take
    patch[hidden,:3]=np.rint(colours[hidden]).astype(np.uint8)
    patch[hidden,3]=255
    return Image.fromarray(c)


def write_part(group, name, view, image):
    out=HERE/group/name
    out.mkdir(exist_ok=True,parents=True)
    registered_frame(image).save(out/(view+'.png'))


def main():
    with Image.open(HERE/'wardrobe-master.png') as source:
        frames={(n,v):crop_native(source,n,v) for n in NAMES for v in FACES}
    for view in FACES:
        bare=frames['Body',view]
        write_part('Layers','Body',view,bare)
        write_part('Actors','Body',view,bare)
        for name in NAMES[1:]:
            actor=frames[name,view]
            head,hair,beard=native_masks(actor,name,view)
            body=bald_underlay(bare,actor,name,view)
            # Assign the brow, beard and collar outlines to their own layers.
            parts={'Face':cut(actor,head & ~hair & ~beard),
                   'Outfit':cut(actor,~head), 'Beard':cut(actor,beard),
                   'Hair':cut(actor,hair)}
            separate_expression(parts, actor, bare, name, view, body)
            hair_cover = np.asarray(parts['Hair'])[:,:,3]==255
            cover = hair_cover | (np.asarray(parts['Beard'])[:,:,3]==255)
            parts['Outfit']=repair_collar(parts['Outfit'], actor, cover, name, view)
            if view=='Back' and name in ('Hunter','Craftsman'):
                parts['Outfit']=back_collar(parts['Outfit'], actor, hair_cover, name)
            write_part('Layers',name+'Body',view,body)
            combined=body.copy()
            for key,image in parts.items():
                write_part('Layers',name+key,view,image)
                combined.alpha_composite(image)
            if not np.array_equal(np.asarray(combined),np.asarray(actor)):
                raise ValueError(f'Layer reconstruction differs from the native sheet: {name}/{view}')
            write_part('Actors',name,view,actor)


if __name__=='__main__':
    main()

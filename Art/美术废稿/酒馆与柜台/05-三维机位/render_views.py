"""Render the hall's embedded glTF cameras and project the calibrated trade areas.

Run with Python 3, numpy and Pillow: python render_views.py
Input: ferry-hall.glb in this directory. Outputs are written next to the model.
All visibility, grids, architecture and camera poses come from the same GLB.
"""
import base64
import json
import math
import struct
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

DIRECTORY = Path(__file__).resolve().parent
COMPONENT_TYPES = {5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}
COMPONENT_COUNTS = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}


class Hall:
    def __init__(self, path):
        blob = path.read_bytes()
        magic, version, size = struct.unpack_from('<4sII', blob)
        if magic != b'glTF' or version != 2 or size != len(blob):
            raise ValueError('Expected a complete glTF 2.0 binary file')
        length, kind = struct.unpack_from('<I4s', blob, 12)
        if kind != b'JSON':
            raise ValueError('Missing glTF JSON chunk')
        self.doc = json.loads(blob[20:20 + length])
        binary_length, kind = struct.unpack_from('<I4s', blob, 20 + length)
        if kind != b'BIN\0':
            raise ValueError('Missing embedded glTF buffer')
        self.binary = memoryview(blob)[28 + length:28 + length + binary_length]
        self.scene = self.doc['scenes'][self.doc.get('scene', 0)]
        self.meshes = []
        self.cameras = {}
        for index in self.scene['nodes']:
            self._node(index, np.eye(4), False)

    def accessor(self, index):
        accessor = self.doc['accessors'][index]
        view = self.doc['bufferViews'][accessor['bufferView']]
        dtype = np.dtype(COMPONENT_TYPES[accessor['componentType']])
        count = COMPONENT_COUNTS[accessor['type']]
        return np.ndarray(
            (accessor['count'], count), dtype=dtype, buffer=self.binary,
            offset=view.get('byteOffset', 0) + accessor.get('byteOffset', 0),
            strides=(view.get('byteStride', count * dtype.itemsize), dtype.itemsize))

    def _node(self, index, parent, hidden):
        node = self.doc['nodes'][index]
        if 'matrix' in node:
            local = np.array(node['matrix']).reshape(4, 4).T
        else:
            local = np.eye(4)
            x, y, z, w = node.get('rotation', (0, 0, 0, 1))
            rotation = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
                                 [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                                 [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
            local[:3, :3] = rotation @ np.diag(node.get('scale', (1, 1, 1)))
            local[:3, 3] = node.get('translation', (0, 0, 0))
        transform = parent @ local
        hidden |= node.get('extras', {}).get('hideInOverview', False)
        if 'camera' in node:
            camera = self.doc['cameras'][node['camera']]
            self.cameras[node['name']] = (camera, transform)
        if 'mesh' in node:
            mesh = self.doc['meshes'][node['mesh']]
            for prim in mesh['primitives']:
                positions = self.accessor(prim['attributes']['POSITION'])
                world = np.einsum("ij,kj->ik",positions,transform[:3, :3]) + transform[:3, 3]
                ids = (self.accessor(prim['indices']).ravel() if 'indices' in prim
                       else np.arange(len(positions))).reshape(-1, 3)
                self.meshes.append((world, ids, prim['material'], hidden))
        for child in node.get('children', ()):
            self._node(child, transform, hidden)


class View:
    def __init__(self, camera, world, width):
        self.world = world
        self.view = np.linalg.inv(world)
        self.perspective = camera['type'] == 'perspective'
        lens = camera[camera['type']]
        aspect = lens.get('aspectRatio', 1.5) if self.perspective else lens['xmag']/lens['ymag']
        self.width, self.height = width, round(width/aspect)
        self.near = max(lens['znear'], 0.015)
        self.scale = (self.height/2/math.tan(lens['yfov']/2) if self.perspective
                      else self.height/2/lens['ymag'])

    def eye_space(self, points):
        return np.einsum("ij,kj->ik",np.asarray(points),self.view[:3, :3]) + self.view[:3, 3]

    def project(self, eye):
        depth = -eye[:, 2]
        scale = self.scale/depth if self.perspective else self.scale
        return np.column_stack((self.width/2 + eye[:, 0]*scale, self.height/2 - eye[:, 1]*scale))

    def world_at_pixels(self, x, y, depth):
        scale = depth/self.scale if self.perspective else 1/self.scale
        camera_points = np.column_stack(((x+.5-self.width/2)*scale,
                                         (self.height/2-y-.5)*scale, -depth))
        return np.einsum("ij,kj->ik",camera_points,self.world[:3, :3]) + self.world[:3, 3]


def clip_near(triangle, near):
    points = []
    for i, a in enumerate(triangle):
        b = triangle[(i+1) % 3]
        if a[2] <= -near:
            points.append(a)
        if (a[2] <= -near) != (b[2] <= -near):
            points.append(a + (b-a)*((-near-a[2])/(b[2]-a[2])))
    return [np.array([points[0], points[i], points[i+1]]) for i in range(1, len(points)-1)]


def raster_triangle(eye, normal, material, view, buffer):
    zbuffer, materials, normals = buffer
    p = view.project(eye)
    lo = np.maximum(np.floor(p.min(axis=0)).astype(int), 0)
    hi = np.minimum(np.ceil(p.max(axis=0)).astype(int),
                    [view.width-1, view.height-1])
    if np.any(lo > hi):
        return
    x0, y0 = lo
    x1, y1 = hi+1
    a, b, c = p
    det = (b[1]-c[1])*(a[0]-c[0]) + (c[0]-b[0])*(a[1]-c[1])
    if abs(det) < .05:
        return
    ys, xs = np.ogrid[y0:y1, x0:x1]
    x, y = xs+.5-c[0], ys+.5-c[1]
    u = ((b[1]-c[1])*x + (c[0]-b[0])*y)/det
    v = ((c[1]-a[1])*x + (a[0]-c[0])*y)/det
    w = 1-u-v
    depths = -eye[:, 2]
    if view.perspective:
        inv = u/depths[0] + v/depths[1] + w/depths[2]
        with np.errstate(divide='ignore', invalid='ignore'):
            candidate = 1/inv
    else:
        candidate = u*depths[0] + v*depths[1] + w*depths[2]
    region = np.s_[y0:y1, x0:x1]
    mask = (u >= -1e-8) & (v >= -1e-8) & (w >= -1e-8) & (candidate < zbuffer[region])
    if not mask.any():
        return
    zbuffer[region][mask] = candidate[mask]
    materials[region][mask] = material
    normals[region][mask] = normal


def roughness_pattern(name, p, n):
    """Fine, world-anchored surface variation; shared by both camera exposures."""
    x, y, z = p.T
    broad = np.sin(x*3.2+np.sin(z*2.3)) + np.sin(z*5.5 + y*6.1)
    grain = np.sin((x*5+y*70+z*47) + 1.7*np.sin(x*3.8+z*5))
    grain_vertical = np.sin((x*65+z*64+y*3)+1.2*np.sin(y*7))
    if any(s in name for s in ('oak','wood','timber','plank','beam','post','shelf','rail')):
        return 1 + broad*.019 + np.where(np.abs(n[:, 1])>.6, grain, grain_vertical)*.045
    if any(s in name for s in ('stone','slate','paver','plaster','mortar','floor')):
        return 1 + .022*broad + .014*np.sin(x*61+y*47+z*27)*np.sin(x*35+y*92+z*73)
    return 1 + .009*broad


def shadow_camera(hall):
    """Broad daylight through the open architectural cutaway; opaque fittings cast shadows."""
    center = np.array([-6., 1., 8.8])
    sun = np.array([-.58, .78, -.24])
    sun /= np.linalg.norm(sun)
    right = np.cross([0.,1.,0.],sun)
    right /= np.linalg.norm(right)
    up = np.cross(sun,right)
    world = np.eye(4)
    world[:3,:3] = np.column_stack((right,up,sun))
    world[:3,3] = center+sun*24
    lens = {'type':'orthographic','orthographic':{'xmag':13,'ymag':13,'znear':.01}}
    view = View(lens, world, 900)
    shape = (view.height,view.width)
    depth = np.full(shape,np.inf,np.float32)
    buffer = (depth,np.zeros(shape,np.int16),np.zeros((*shape,3),np.float32))
    for points, faces, material, hidden in hall.meshes:
        if hidden:
            continue
        eye = view.eye_space(points)
        for tri in eye[faces]:
            raster_triangle(tri, [0,0,0], material, view, buffer)
    return view,depth


def sunlight_visibility(geometry, normals, shadow):
    view,depth = shadow
    eye = view.eye_space(geometry+normals*.018)
    xy = view.project(eye)
    amount = np.zeros(len(eye))
    for dx,dy in [(0,0),(-1.5,-1.5),(1.5,-1.5),(-1.5,1.5),(1.5,1.5)]:
        sx = np.clip(np.rint(xy[:,0]+dx).astype(int),0,view.width-1)
        sy = np.clip(np.rint(xy[:,1]+dy).astype(int),0,view.height-1)
        amount += -eye[:,2] <= depth[sy,sx]+.033
    return amount/5


def shade(hall, view, buffer, shadow):
    depth, ids, normals = buffer
    y, x = np.nonzero(ids >= 0)
    geometry = view.world_at_pixels(x, y, depth[y, x])
    n, material = normals[y, x], ids[y, x]
    base = np.array([m['pbrMetallicRoughness']['baseColorFactor'][:3]
                     for m in hall.doc['materials']])
    emission = np.array([m.get('emissiveFactor', [0,0,0]) for m in hall.doc['materials']])
    daylight = np.array([-0.72, .64, -.28])
    daylight /= np.linalg.norm(daylight)
    warm = np.array([.28, .48, .83])
    sun = sunlight_visibility(geometry,n,shadow)
    incident = np.maximum(np.einsum("ij,j->i",n,daylight), 0)*(.15+.85*sun)
    bounce = np.maximum(np.einsum("ij,j->i",n,warm), 0)
    light = (.61 + .12*np.maximum(n[:,1],0))[:, None] * np.array([.96, .97, 1.02])
    light += incident[:,None]*np.array([.49,.42,.32]) + bounce[:,None]*np.array([.12,.095,.07])
    colors = base[material]*light*(.89+.11*sun[:,None])
    for index in np.unique(material):
        selected = material==index
        name = hall.doc['materials'][int(index)].get('name','').lower()
        colors[selected] *= roughness_pattern(name, geometry[selected], n[selected])[:, None]

    # A contact pass darkens only geometrically nearby overlapping surfaces.
    ambient = np.zeros(len(y), np.float32)
    for dx,dy,radius in [(-5,-3,5),(5,-3,5),(0,6,6),(-12,5,13),(12,5,13),
                         (0,-13,13),(-22,-8,24),(22,-8,24),(0,24,24)]:
        sx, sy = np.clip(x+dx,0,view.width-1), np.clip(y+dy,0,view.height-1)
        sample = depth[sy,sx]
        scale = depth[y,x]/view.scale if view.perspective else np.full(len(y),1/view.scale)
        diff = depth[y,x] - sample
        ambient += np.clip(diff/(scale*radius+.003),0,1) * np.clip(1-diff/(scale*radius*6+.04),0,1)
    colors *= (1-ambient*.030)[:,None]
    colors += emission[material]*.32
    colors = np.clip(colors,0,1)
    srgb = np.where(colors<=.0031308, 12.92*colors, 1.055*colors**(1/2.4)-.055)
    color_buffer = np.empty((view.height,view.width,3),np.uint8)
    color_buffer[:] = (48,52,51)
    color_buffer[y,x] = np.clip(srgb*255+.5,0,255).astype(np.uint8)
    return Image.fromarray(color_buffer)


def render(hall, camera_name, width, shadow):
    camera, transform = hall.cameras[camera_name]
    view = View(camera, transform, width)
    shape = (view.height, view.width)
    buffer = (np.full(shape, np.inf, dtype=np.float32),
              np.full(shape, -1, dtype=np.int16), np.zeros((*shape,3), dtype=np.float32))
    for world, faces, material, hidden in hall.meshes:
        if hidden and camera_name=='HallCamera':
            continue
        camera_points = view.eye_space(world)
        world_tris = world[faces]
        ns = np.cross(world_tris[:,1]-world_tris[:,0], world_tris[:,2]-world_tris[:,0])
        ns /= np.maximum(np.linalg.norm(ns,axis=1,keepdims=True),1e-15)
        # Both sides are visible in a dollhouse cutaway, lit toward the visible face.
        reverse = np.einsum('ij,ij->i',ns, transform[:3,3]-world_tris[:,0]) < 0
        ns[reverse] *= -1
        for tri, normal in zip(camera_points[faces], ns):
            if np.min(tri[:,2]) >= -view.near:
                continue
            pieces = [tri] if np.max(tri[:,2]) <= -view.near else clip_near(tri,view.near)
            for piece in pieces:
                raster_triangle(piece, normal, material, view, buffer)
    return shade(hall,view,buffer,shadow), view, buffer[0]


def draw_grids(clean, view, zbuffer, grids):
    canvas = clean.convert('RGBA')
    overlay = Image.new('RGBA',canvas.size)
    draw = ImageDraw.Draw(overlay)
    if isinstance(grids,dict):
        grids = [dict(value, name=key) for key,value in grids.items()]
    for grid in grids:
        cols, rows = grid['cols'], grid['rows']
        if (cols,rows) not in ((9,4),(12,3)):
            continue
        corners = np.array(grid['corners'])
        def point(col, row):
            s, t = col/cols, row/rows
            return (1-t)*((1-s)*corners[0]+s*corners[1])+t*((1-s)*corners[3]+s*corners[2])
        color = (105,237,208) if cols==9 else (255,193,95)
        def segment(start, end, outer=False):
            endpoints = view.eye_space([start,end])
            pp = view.project(endpoints)
            count = max(2, int(np.linalg.norm(pp[1]-pp[0]))+1)
            m = np.linspace(0,1,count)
            # Interpolate in world space before applying the perspective divide.
            eye = endpoints[0]+(endpoints[1]-endpoints[0])*m[:,None]
            xy = view.project(eye)
            pix = np.rint(xy).astype(int)
            valid=(pix[:,0]>=0)&(pix[:,0]<view.width)&(pix[:,1]>=0)&(pix[:,1]<view.height)
            vis=np.zeros(len(pix),bool)
            vis[valid]=(-eye[valid,2]<=zbuffer[pix[valid,1],pix[valid,0]]+.015)
            indices=np.flatnonzero(np.diff(np.r_[False,vis,False]))
            for k in range(0,len(indices),2):
                st,en=indices[k:k+2]
                if en-st<2: continue
                ends=[tuple(xy[st]),tuple(xy[en-1])]
                draw.line(ends,fill=(20,30,28,180),width=5 if outer else 3)
                draw.line(ends,fill=(*color,248 if outer else 200),width=3 if outer else 2)
        if cols == 12:
            # An upright 50 cm cuirass is three cells wide and three high. The
            # translucent example is a goods footprint, not a physical partition.
            example = np.array([point(1,0),point(4,0),point(4,3),point(1,3)])
            screen = view.project(view.eye_space(example))
            draw.polygon([tuple(v) for v in screen], fill=(255,193,95,56))
        for c in range(cols+1): segment(point(c,0),point(c,rows),c in (0,cols))
        for r in range(rows+1): segment(point(0,r),point(cols,r),r in (0,rows))
        if cols == 12:
            for start, end in zip(screen, np.roll(screen,-1,axis=0)):
                distance = np.linalg.norm(end-start)
                for offset in np.arange(0,distance,16):
                    a = start+(end-start)*offset/distance
                    b = start+(end-start)*min(distance,offset+8)/distance
                    draw.line([tuple(a),tuple(b)],fill=(255,239,192,235),width=3)
        print(grid.get('name','grid'),f'{cols}x{rows}:',np.round(view.project(view.eye_space(corners))).astype(int).tolist())
    return Image.alpha_composite(canvas,overlay).convert('RGB')


def write_viewer():
    template = (DIRECTORY/'camera-viewer.template').read_text()
    model = base64.b64encode((DIRECTORY/'ferry-hall.glb').read_bytes()).decode('ascii')
    (DIRECTORY/'camera-viewer.html').write_text(template.replace('__MODEL_BASE64__',model))


def main():
    hall = Hall(DIRECTORY/'ferry-hall.glb')
    shadow = shadow_camera(hall)
    trade, view, depth = render(hall,'TradeCamera',1440,shadow)
    trade.save(DIRECTORY/'trade-view.png', optimize=True)
    grids = hall.scene['extras']['grids']
    draw_grids(trade,view,depth,grids).save(DIRECTORY/'trade-grid.png',optimize=True)
    overview, _, _ = render(hall,'HallCamera',1280,shadow)
    overview.save(DIRECTORY/'hall-view.png',optimize=True)
    write_viewer()


if __name__ == '__main__':
    main()

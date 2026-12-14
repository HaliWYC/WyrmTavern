"""Pixel masks and joint transforms for the side-view character rig."""
import math

import numpy as np
from PIL import Image, ImageDraw


def values(x, points):
    return np.interp(x, *zip(*points))


def make_mask(points, size, scale):
    image = Image.new('L', size)
    ImageDraw.Draw(image).polygon([(round(x*scale),round(y*scale)) for x,y in points], fill=255)
    return np.array(image) > 0


def flatten(rgba):
    return np.vstack((rgba.reshape(-1,4),np.zeros((1,4),dtype=np.uint8)))


def masked(rgba, mask):
    return np.where(mask[:,:,None], rgba, 0)


def normalize(vector):
    return vector / max(np.linalg.norm(vector),.0001)


def across(vector):
    return np.array([vector[1],-vector[0]])


def rotate(vector, radians):
    c,s = math.cos(radians),math.sin(radians)
    return np.array((c*vector[0]-s*vector[1], s*vector[0]+c*vector[1]))


def attach(x,y,source,dest,axes):
    # A longitudinal ribbon with a cross-section at each joint transports
    # the inked volume; sources are always sampled once at native resolution.
    sy=[v[1] for v in source]
    u=x-np.interp(y,sy,[v[0] for v in source])
    dx=np.interp(y,sy,[v[0] for v in dest])
    dy=np.interp(y,sy,[v[1] for v in dest])
    ax=np.interp(y,sy,[v[0] for v in axes])
    ay=np.interp(y,sy,[v[1] for v in axes])
    return dx+u*ax,dy+u*ay

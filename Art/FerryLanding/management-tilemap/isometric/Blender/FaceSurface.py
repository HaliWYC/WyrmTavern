"""Ferry head in rig-local centimetres. The same surface carries the features."""
from math import sqrt

HEAD_Z=96.5
RADIUS=27
EYE_X=9.05
EYE_Z=94.25

def relief(x,z):
    # Compact supports leave the cranium, cheeks and jaw exactly spherical.
    def patch(u,v):
        return max(0,1-u*u-v*v)**2
    nose=patch(x/4.6,(z-89.3)/4.1)
    socket=patch((abs(x)-EYE_X)/9.05,(z-EYE_Z)/10.7)
    return 1.48*nose-1.39*socket

def cheek_y(x,z):
    return -sqrt(max(0,RADIUS**2-x*x-(z-HEAD_Z)**2))-relief(x,z)

"""Static ambient occlusion for the fixed desk props."""
from pathlib import Path
import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parents[2]/'Assets/Design/FirstPlayable/Atelier/Surface'


def rounded_box(x,z,a,b,radius=0,angle=0):
    c,s = np.cos(np.radians(angle)), np.sin(np.radians(angle))
    u,v = abs(x*c+z*s)-a+radius, abs(z*c-x*s)-b+radius
    return np.hypot(u.clip(0),v.clip(0)) + np.maximum(u,v).clip(max=0) - radius


def contacts():
    # Project analytic footprints into the desktop UVs. Only the
    # indirect light is occluded. The sun and moving paper cast real shadows.
    n = 2048
    v,u = (np.indices((n,n),dtype='f')+.5)/n
    x = (u-.5)*1760
    z = (v-.5)*880+185
    ao = np.ones_like(x)

    def shade(distance, reach, strength):
        ao[:] *= 1-strength*np.exp(-np.maximum(0,distance)/reach)

    for cx, cz, radius in [(-265,137,31), (-107,264,43), (116,222,25),
                           (219,147,24), (-231,23,25)]:
        d = np.hypot(x-cx,z-cz)-radius
        shade(d,3.8,.78)
        shade(d,19,.45)
    shade(np.hypot(x+246,z-24)-25,10,.37)
    for d in (rounded_box(x+4,z,184,151,17,1),
              rounded_box(x-237,z+7,46,106,12,5),
              rounded_box(x+244,z+78,38,38,1,13)):
        shade(d,2.4,.84)
        shade(d,10,.24)
    Image.fromarray((ao[::-1]*255).astype('uint8')).save(OUT/'OakOcclusion.png')


if __name__ == '__main__':
    contacts()

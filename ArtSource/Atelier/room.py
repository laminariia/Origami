"""Small, stylized HDR room for Unity's specular convolution. Linear radiance."""
from pathlib import Path
import numpy as np


def room():
    # Unity's latitude-longitude projection, looking out from the desk.
    h, w = 512, 1024
    i,j = np.indices((h,w),dtype='f')
    a = (.5-(j+.5)/w)*2*np.pi
    b = (.5-(i+.5)/h)*np.pi
    x,y,z = np.cos(a)*np.cos(b), np.sin(b), np.sin(a)*np.cos(b)
    ray = np.stack((x,y,z),axis=-1)
    dist = np.min(np.where(ray>0, (1.3,1,.95),(-.64,-.24,-1.2))/ray, axis=-1)
    u,v,d = (ray*dist[:,:,None]).transpose(2,0,1)
    wall = np.array([.34,.235,.17])
    ceiling = np.array([.60,.53,.42])
    light = np.where((v>.999)[:,:,None],ceiling,wall)
    light *= (1-.43*u+.26*v)[:,:,None]
    light[v<-.239] = (.16,.075,.038)
    # Dark mullions, pale sky and light bounced from a sunlit sill.
    side = (u<-.639)&(abs(d-.12)<.77)&(v>-.09)&(v<.87)
    glass = side & (abs(d-.12)>.022) & (abs(v-.43)>.023)
    light[side] = (.38,.22,.11)
    light[glass] = (np.array((4.8,5.6,6.6))*(1+.58*v[glass,None]))
    light[side & (v<-.04)] = (2.8,1.9,1.04)
    # Opposite shelves and warm pool from the desk lamp.
    shelves = (d>.949)&(abs(u-.2)<.66)&(v>.04)&(v<.68)
    light[shelves] = (.12,.06,.035)
    light[shelves & (v%.21<.021)] = (.54,.31,.14)
    light += np.exp(-((x+.48)**2+(y-.61)**2+(z-.63)**2)*72)[:,:,None]*(5.7,3.8,1.9)
    return light


def bake():
    path = Path(__file__).resolve().parents[2]/'Assets/Design/FirstPlayable/Atelier/Resources'
    path.mkdir(exist_ok=True)
    data = room()
    scale,exponent = np.frexp(data.max(axis=-1,keepdims=True))
    rgb = data*scale*256/data.max(axis=-1,keepdims=True)
    rgbe = np.concatenate((rgb,exponent+128),axis=-1).astype('uint8')
    with (path/'AtelierRoom.hdr').open('wb') as file:
        file.write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y 512 +X 1024\n')
        for line in rgbe:
            file.write(bytes([2,2,4,0]))
            for channel in line.T:
                for block in np.split(channel,8):
                    file.write(bytes([128])+block.tobytes())


if __name__ == '__main__':
    bake()

"""Pack Poly Haven Coated Pine for the existing URP Lit wood slots."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1]/'Assets/Design/FirstPlayable/Atelier/Surface'
N = 2048
CUTS = [0, 412, 1078, 1796, N]
OFFSET = 384


def scan(channel):
    # Keep full vertical detail across the fibres. Use a quieter part of
    # the same board at the ends instead of repeating knots on wide screens.
    with Image.open(HERE/'CoatedPine'/f'coated_pine_{channel}_2k.jpg') as source:
        tile = np.asarray(source.resize((N//2,N),Image.Resampling.LANCZOS))
        ends = np.asarray(source.crop((164,0,1460,N)).resize((N//2+192,N),Image.Resampling.LANCZOS))
    atlas = np.concatenate([tile,tile],axis=1).astype('f')
    # Stagger the boards lengthwise so adjacent knots do not line up.
    for lo,hi,shift in zip(CUTS,CUTS[1:],[592,435,592,802]):
        atlas[lo:hi] = np.roll(atlas[lo:hi],shift,axis=1)
    # Feather both joins outside the folding area, wrapping at the atlas edge.
    x = np.arange(-ends.shape[1]//2,ends.shape[1]//2)
    weight = np.clip((575-abs(x))/100,0,1).astype('f')
    if atlas.ndim == 3:
        weight = weight[:,None]
    atlas[:,x] += weight*(ends-atlas[:,x])
    return np.roll(atlas,-OFFSET,axis=0)


def strokes():
    # Long, overlapping dabs in tangent space. Never bake these into colour.
    rng = np.random.default_rng(1160)
    canvas = Image.new('RGB', (N,N), (128,128,0))
    draw = ImageDraw.Draw(canvas)
    shape = [(-.55,0),(-.32,.42),(.18,.5),(.48,.1),(.57,-.3),(-.2,-.44)]
    for _ in range(9800):
        a,b = rng.uniform((-80,-14),(N+80,N+14))
        length, height = rng.uniform((19,6),(92,33))
        tilt = rng.normal(0,.18)
        color = tuple(int(v) for v in rng.integers(10,245,2))+(0,)
        draw.polygon([(a+u*length,b+v*height+u*length*tilt) for u,v in shape],fill=color)
    brush = np.asarray(canvas.filter(ImageFilter.GaussianBlur(1.25)),dtype='f')
    return (brush[:,:,:2]-128)/128


def coated_pine():
    # Retain the original material filenames and GUIDs. Lift the dark stain
    # towards honey pine and preserve the knots, scratches and growth rings.
    color = scan('diff')
    luma = color @ np.array([.32,.6,.08], dtype='f')
    # Reinforce the board-scale figure without boosting individual pores.
    low = np.asarray(Image.fromarray(luma).resize((96,208),Image.Resampling.BICUBIC)
                     .resize((N,N),Image.Resampling.BICUBIC))
    # Joins follow the four runs of grain. Signed distances in texels,
    # including the start of the next tile, give each edge a shallow bevel.
    row = (np.arange(N)+OFFSET) % N
    distances = row[:,None]-np.array(CUTS)
    d = distances[np.arange(N),np.argmin(abs(distances),axis=1),None].astype('f')
    line = np.exp(-(d/2.1)**2)
    tone = .45*luma + .52*(low-70) - 53*line
    color = .64*color + tone[:,:,None] + np.array([117,101,71],dtype='f')
    gloss = 255-scan('rough')-52*line
    rgba = np.dstack((color,gloss)).clip(0,255).astype('uint8')
    Image.fromarray(rgba).save(OUT/'Oak.png')

    # The source already uses OpenGL (+Y) normals. Add slopes and renormalise
    # before Unity compresses the tangent-space result.
    normal = scan('nor_gl')/127.5-1
    normal[:,:,:2] += strokes()*[.112,.125]
    normal[:,:,1] += .27*d*line
    normal /= np.linalg.norm(normal,axis=2,keepdims=True)
    Image.fromarray(np.rint(127.5*(1+normal)).astype('uint8')).save(OUT/'OakNormal.png')


if __name__ == '__main__':
    coated_pine()

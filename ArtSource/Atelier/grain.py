"""Build the workshop's original material maps and directional light cookie. numpy, Pillow."""
from pathlib import Path
from wood import coated_pine
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path(__file__).resolve().parents[2]/"Assets/Design/FirstPlayable/Atelier/Surface"
out.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(576)
def noise(w,h):
    return np.asarray(Image.fromarray(rng.standard_normal((h,w)).astype('f')).resize((N,N),Image.Resampling.BICUBIC))
def save(name,m):
    Image.fromarray(np.clip(m,0,255).astype('uint8')).save(out/(name+'.png'))
def material(name,h,amount):
    save(name, np.repeat((213+h)[:,:,None],3,axis=2))
    b,a=np.gradient(h*amount)
    n=np.stack((-a,b,np.ones_like(a)),axis=2)
    save(name+'Normal',127.5*(1+n/np.linalg.norm(n,axis=2)[:,:,None]))
coated_pine()
# Retain the original random stream for the linen, paper and window
# after moving the wood to its own independently seeded atlas.
rng.standard_normal(4*6+9*17+12*65+4*51+21*101+224*1750+5*54+10*290+65*950)
N=1024
y,x=np.indices((N,N),dtype='f')
a=np.cos(x*np.pi/4+.21*noise(32,32))
b=np.cos(y*np.pi/4+.2*noise(32,32))
h=12*(a+b)+9*np.cos(x*np.pi/8)*np.cos(y*np.pi/8)+noise(N,N)*7+5*noise(5,600)+4*noise(630,6)+4*noise(32,32)
material('Linen',h,.013)
h=126+noise(250,260)*12+noise(75,61)*9+noise(900,910)*14+noise(90,512)*6
save('Fibres',h)
# A softly defocused window frame and the silhouettes of leaves beyond it.
im=Image.new("L",(N,N),255)
d=ImageDraw.Draw(im)
for xx in (125,332,721,917):
    d.line([(xx,0),(xx-60,N)],fill=84,width=24)
for yy in (237,735):
    d.line([(0,yy),(N,yy+40)],fill=110,width=26)
for x0,y0,angle in [(0,610,-.32),(800,0,1.9),(1024,840,-2.36),(70,210,.62),(395,1024,-1.89)]:
    for k in range(7):
        a=angle+rng.uniform(-.88,.88)
        reach=rng.uniform(150,410)
        for t in range(12):
            q=np.array([x0+np.cos(a)*reach*t/12,y0+np.sin(a)*reach*t/12])
            b=a+(.89 if t%2 else -.89)
            v=np.array([np.cos(b),np.sin(b)])*rng.uniform(25,77)
            p=np.array([-v[1],v[0]])*rng.uniform(.14,.34)
            d.polygon([tuple(q+v*.5+v*.5*np.cos(r)+p*np.sin(r)) for r in np.arange(0,6.28,.32)],fill=int(rng.uniform(50,150)))
im=im.filter(ImageFilter.GaussianBlur(10))
im.convert('RGB').save(out/'Window.png')

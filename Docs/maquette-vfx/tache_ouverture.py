# La tache d'encre qui ouvre un combat (CombatScreen.InkOpen.cs). python3 tache_ouverture.py -> tache_ouverture.png et prev.png ; copier dans Resources/Ui.
import numpy as np, math
from PIL import Image, ImageFilter
N=1024; rng=np.random.default_rng(2112)
y,x=np.mgrid[0:N,0:N].astype(np.float32); cx=cy=N/2
dx,dy=x-cx,y-cy; r=np.hypot(dx,dy); a=np.arctan2(dy,dx)
# rayon du trou : bord irrégulier (somme d'harmoniques), base 0,13 N
R=0.13*N
rad=np.full_like(a,R)
for k,amp in [(3,.10),(5,.07),(7,.05),(11,.035),(17,.02),(29,.012)]:
    ph=rng.uniform(0,2*math.pi); rad+=R*amp*np.sin(k*a+ph)
# coulures : quelques langues d'encre qui entrent dans le trou
for _ in range(7):
    a0=rng.uniform(-math.pi,math.pi); w=rng.uniform(.05,.12); d=rng.uniform(.15,.35)
    da=np.angle(np.exp(1j*(a-a0)))
    rad-=R*d*np.exp(-(da/w)**2)
alpha=np.clip((r-rad)/2.5+0.5,0,1)
# gouttelettes dans le trou, près du bord
for _ in range(26):
    aa=rng.uniform(-math.pi,math.pi); rr=R*rng.uniform(.55,.95); s=rng.uniform(2,7)
    px,py=cx+math.cos(aa)*rr,cy+math.sin(aa)*rr
    alpha=np.maximum(alpha,np.clip((s-np.hypot(x-px,y-py))/1.5+.5,0,1))
# grain de l'encre (un peu plus clair par endroits)
g=rng.normal(0,1,(N//8,N//8)).astype(np.float32)
g=np.array(Image.fromarray(((g*20)+128).clip(0,255).astype(np.uint8)).resize((N,N),Image.BICUBIC)).astype(np.float32)/255
shade=1-0.06*(g-0.5)*2
col=np.array([0x15,0x13,0x1a],np.float32)
rgb=np.clip(col[None,None,:]*shade[...,None]+ (1-shade[...,None])*40,0,255)
img=np.dstack([rgb,alpha*255]).astype(np.uint8)
Image.fromarray(img,'RGBA').save('tache_ouverture.png')
prev=Image.new('RGB',(N,N),(240,232,214)); prev.paste(Image.fromarray(img,'RGBA'),(0,0),Image.fromarray(img,'RGBA')); prev.resize((512,512)).save('prev.png')

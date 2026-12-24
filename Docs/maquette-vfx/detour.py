# Les petits dessins « Détourner la table » (24 décembre) : la flèche du détour sur le rond de nuit de porte_barre(.png), et la même barrée.
# Depuis la racine du dépôt : python3 Docs/maquette-vfx/detour.py (Pillow).
from PIL import Image, ImageDraw
import random
S=8
def wob(pts, amp, seed):
    r=random.Random(seed); return [(x+r.uniform(-amp,amp),y+r.uniform(-amp,amp)) for x,y in pts]
def stroke(d, pts, w, c):
    d.line([(x*S,y*S) for x,y in pts], fill=c, width=int(w*S), joint='curve')
    for x,y in pts: d.ellipse([(x-w/2)*S,(y-w/2)*S,(x+w/2)*S,(y+w/2)*S], fill=c)
def bez(a,b,c,d,n=14):
    return [tuple((1-t)**3*a[i]+3*(1-t)**2*t*b[i]+3*(1-t)*t*t*c[i]+t**3*d[i] for i in (0,1)) for t in [k/n for k in range(n+1)]]
def make(src, main, turn, slash, out):
    base=Image.open(src).convert("RGBA")
    big=base.resize((72*S,72*S), Image.LANCZOS); d=ImageDraw.Draw(big)
    night=base.getpixel((36,10))
    d.ellipse([7.2*S,7.2*S,64.8*S,64.8*S], fill=night)
    # la route prévue : tout droit, en pointillé
    for y0,y1 in ((33,28),(23,18)): stroke(d, wob([(27,y0),(27,y1)],.4,y0), 3.2, main[:3]+(255,))
    # la route prise : elle tourne
    p=wob(bez((27,55),(27,40),(30,37),(45,37)),.35,3); stroke(d,p,5,turn)
    head=[(43,27.5),(57,37),(43,46.5)]; d.polygon([(x*S,y*S) for x,y in head], fill=turn)
    stroke(d, wob([(27,55),(27,48)],.3,5),5,main)
    if slash: stroke(d, wob([(19,19),(28,28),(44,44),(53,53)],.5,8), 3.4, (200,62,46,255))
    big.resize((72,72), Image.LANCZOS).save(out)
U='Unity/Assets/_Project/Resources/Ui/'
make(U+'porte_barre.png',(240,232,214,255),(222,78,58,255),False,U+'detour_barre.png')
make(U+'porte_barre_faite.png',(150,142,130,255),(150,142,130,255),True,U+'detour_barre_fait.png')

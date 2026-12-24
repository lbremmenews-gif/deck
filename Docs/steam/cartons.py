# Cartons de la bande-annonce : texte à l'encre sur la page du Livre, lettrine rouge gothique.
import sys
from PIL import Image, ImageDraw, ImageFont
F='/home/user/src/Unity/Assets/_Project/Art/Fonts/'
INK=(21,19,26); RED=(194,65,43)
bg=Image.open('/tmp/steam/bande_carton_1920x1080.png').convert('RGB')
fin=Image.open('/tmp/steam/bande_fin_1920x1080.png').convert('RGB')
def carton(text, out, size=96):
    im=bg.copy(); d=ImageDraw.Draw(im)
    f=ImageFont.truetype(F+'DejaVuSerif-Bold.ttf', size); L=ImageFont.truetype(F+'UnifrakturCook-Bold.ttf', int(size*1.55))
    first, rest = text[0], text[1:]
    wl=d.textlength(first, font=L); wr=d.textlength(rest, font=f); x=(1920-(wl+wr+6))/2; y=540
    d.text((x+4,y+4), first, font=L, fill=INK, anchor='ls'); d.text((x,y), first, font=L, fill=RED, anchor='ls')
    d.text((x+wl+6+3,y+3), rest, font=f, fill=(194,65,43,90), anchor='ls')
    d.text((x+wl+6,y), rest, font=f, fill=INK, anchor='ls')
    # petit filet avec l'œil
    d.line([(660,600),(900,600)], fill=INK, width=4); d.line([(1020,600),(1260,600)], fill=INK, width=4)
    d.ellipse([940,588,980,612], fill=(239,228,200), outline=INK, width=4); d.ellipse([950,590,970,610], fill=RED); d.ellipse([957,591,963,609], fill=INK)
    im.save(out, quality=95)
def final(l1, l2, out):
    im=fin.copy(); d=ImageDraw.Draw(im)
    f=ImageFont.truetype(F+'DejaVuSerif-Bold.ttf', 44); g=ImageFont.truetype(F+'DejaVuSerif.ttf', 36)
    while d.textlength(l2, font=g) > 570: g=g.font_variant(size=g.size-1)  # rester dans le cadre
    d.rectangle([636,618,1284,752], fill=(239,228,200), outline=INK, width=5); d.rectangle([648,630,1272,740], outline=INK, width=2)
    for dx,dy,c in ((2,2,(239,228,200)),(0,0,INK)): d.text((960+dx,662+dy), l1, font=f, fill=c, anchor='mm')
    for dx,dy,c in ((2,2,(239,228,200)),(0,0,RED)): d.text((960+dx,710+dy), l2, font=g, fill=c, anchor='mm')
    im.save(out, quality=95)
lang=sys.argv[1]; o='/home/user/trailer/'+lang+'_'
T={'fr':["Quatre montent au Paradis.","L'un d'eux ment.","Construisez votre deck.","Démasquez le possédé.","Reposez-vous au Carole Hotel.","Affrontez Melchisédech."],
   'en':["Four climb to Heaven.","One of them is lying.","Build your deck.","Unmask the Possessed.","Rest at the Carole Hotel.","Face Melchisédech."]}[lang]
for i,t in enumerate(T): carton(t, o+'c%d.jpg'%(i+1))
final(*({'fr':("Bientôt sur Steam","Ajoutez-le à votre liste de souhaits"),'en':("Coming soon to Steam","Add it to your wishlist")}[lang]), o+'fin.jpg')

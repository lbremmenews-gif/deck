import sys,os
from PIL import Image,ImageDraw
from concurrent.futures import ThreadPoolExecutor
def feuille(files,out,col=6,w=320,q=70):
    def ld(f):
        try:
            im=Image.open(f); im.draft('RGB',(w*2,w*2)); return im.convert('RGB').resize((w,int(w*im.height/im.width)))
        except Exception as e: return Image.new('RGB',(w,w*9//16),(80,0,0))
    with ThreadPoolExecutor(4) as ex: ims=list(ex.map(ld,files))
    h=max(i.height for i in ims); rows=(len(ims)+col-1)//col
    S=Image.new('RGB',(col*w,rows*(h+13)),(20,20,20)); D=ImageDraw.Draw(S)
    for k,(f,im) in enumerate(zip(files,ims)):
        x,y=(k%col)*w,(k//col)*(h+13); S.paste(im,(x,y+13)); D.text((x+3,y+1),os.path.basename(f)[-48:],fill=(255,220,80))
    S.save(out,quality=q); print(out,S.size,len(files))
if __name__=='__main__':
    feuille(sys.argv[2:],sys.argv[1])

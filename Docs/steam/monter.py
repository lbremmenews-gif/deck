# Monte la bande-annonce : python3 monter.py fr|en  ->  /home/user/trailer/out_<lang>.mp4
import subprocess, sys, os
lang=sys.argv[1]; P='/mnt/project-files/'; C=P+'steam/captures/'; T='/home/user/trailer/'; W=T+'seg_'+lang+'/'
os.makedirs(W, exist_ok=True)
V=lambda f,ss,d,crop=None:('v',P+f,ss,d,crop)
S=lambda f,d,z='in':('s',C+f,0,d,z)
K=lambda n,d:('c',T+lang+'_c%d.jpg'%n,0,d,None)
SEG=[V('cinematiques/animation_d_intro_v3.mp4',0,4.5), K(1,2.6), V('cinematiques/animation_d_intro_v3.mp4',9.0,3.2),
 V('cinematiques/animation_d_intro_v3.mp4',13.9,3.6), K(2,2.6),
 S('01_combat_contre_les_anges.jpg',3.5), V('revele/coups-du-revele.mp4',0.6,3.5,'revele'), S('02_la_main_de_dieu.jpg',3.2,'out'),
 K(3,2.2), S('08_le_bazar_de_salem.jpg',3.0), S('05_la_grande_carte_du_chef.jpg',3.0,'out'),
 K(4,2.2), V('diable/film-pacte-pour-toute-la-table.mp4',0.5,5.0), V('cinematiques/animation_de_revelation_chien.mp4',0,4.5),
 V('cinematiques/animation_delivrance_tribunal_rat.mp4',0,6.0), S('03_le_possede_revele.jpg',3.0),
 K(5,2.2), S('06_le_carole_hotel.jpg',3.0), V('manchot/le-manchot-film.mp4',3.0,3.5), S('07_la_fete_foraine_du_diable.jpg',3.0,'out'),
 V('evenements/complots/les-complots-film.mp4',16.0,3.0),
 K(6,2.2), V('cinematiques/animation_de_fin_v3.mp4',0,7.0), S('04_duel_contre_le_revele.jpg',3.0),
 ('c',T+lang+'_fin.jpg',0,5.5,None)]
lst=[]
for i,(k,src,ss,d,x) in enumerate(SEG):
    out=W+'%02d.mp4'%i; lst.append(out)
    n=int(round(d*30)); fade='fade=t=in:st=0:d=0.25,fade=t=out:st=%.2f:d=0.25'%(d-0.25)
    if k=='v':
        pre='crop=iw*0.82:ih*0.82:iw*0.09:0,' if x=='revele' else ''
        vf=pre+'scale=1920:1080:force_original_aspect_ratio=increase,crop=1920:1080,fps=30,'+('fade=t=in:st=0:d=0.12' if i else 'fade=t=in:st=0:d=0.5')
        cmd=['ffmpeg','-v','error','-y','-ss',str(ss),'-i',src,'-t',str(d),'-vf',vf]
    else:
        if k=='s':
            z="min(1+0.0009*on,1.2)" if x=='in' else "max(1.12-0.0009*on,1)"
            vf="scale=3840:-1,zoompan=z='%s':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=%d:s=1920x1080:fps=30,fade=t=in:st=0:d=0.12"%(z,n)
        else:
            vf="scale=3840:-1,zoompan=z='1+0.0004*on':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=%d:s=1920x1080:fps=30,%s"%(n,fade)
            if i==len(SEG)-1: vf=vf.replace('fade=t=out:st=%.2f:d=0.25'%(d-0.25),'fade=t=out:st=%.2f:d=1.2'%(d-1.2))
        cmd=['ffmpeg','-v','error','-y','-loop','1','-i',src,'-frames:v',str(n),'-vf',vf]
    cmd+=['-an','-c:v','libx264','-preset','veryfast','-crf','16','-pix_fmt','yuv420p','-r','30',out]
    subprocess.run(cmd, check=True); print(i, d, os.path.basename(src))
open(W+'list.txt','w').write(''.join("file '%s'\n"%f for f in lst))
total=sum(s[3] for s in SEG); print('total', total)
mus='/tmp/mus/melchisedech.ogg'
subprocess.run(['ffmpeg','-v','error','-y','-f','concat','-safe','0','-i',W+'list.txt','-i',mus,
  '-filter_complex','[1:a]atrim=0:%.2f,afade=t=in:st=0:d=1.5,afade=t=out:st=%.2f:d=3,aresample=48000[a]'%(total,total-3),
  '-map','0:v','-map','[a]','-c:v','libx264','-preset','slow','-crf','18','-maxrate','16M','-bufsize','32M','-pix_fmt','yuv420p','-r','30',
  '-c:a','aac','-b:a','192k','-movflags','+faststart','-shortest',T+'out_%s.mp4'%lang], check=True)
print('ok')

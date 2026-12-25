"""apercu.py : l'aperçu de la page Steam, en une page web (le trailer, puis la description avec ses neuf petites vidéos à leur place, en français ou en anglais).

    python apercu.py <dossier steam> <sortie>

<dossier steam> : celui des fichiers du projet (textes/, trailer/, petites-videos/). <sortie> : index.html, i/ (affiches) et v/ (vidéos, le trailer allégé en 720p).
Il faut ffmpeg et fonttools. La page se dépose ensuite telle quelle, index.html et ses deux dossiers ; elle n'est pas la page Steam, seulement de quoi la juger.
"""
import base64, json, os, re, shutil, subprocess, sys, tempfile
STEAM, SORTIE = sys.argv[1:3]; ICI = os.path.dirname(os.path.abspath(__file__)); POLICES = os.path.join(os.environ.get('DEPOT') or os.path.join(ICI, '../../..'), 'Unity/Assets/_Project/Art/Fonts')
AFFICHES = {'1-oeil': .55, '2-combats': .12, '3-deck': .3, '4-traitre': .45, '5-tribunal': .62, '6-boss': .5, '7-paradis-derange': .5, '8-mini-jeux': .12, '9-toi': .5}   # l'instant de chaque boucle qui sert d'affiche


def ffmpeg(*a): subprocess.run(['ffmpeg', '-nostdin', '-y', '-loglevel', 'error', *a], check=True)


def videos():
    os.makedirs(SORTIE + '/v', exist_ok=True); os.makedirs(SORTIE + '/i', exist_ok=True)
    for n, q in AFFICHES.items():
        for l in ('en',) if n in ('1-oeil', '9-toi') else ('en', 'fr'):
            f = f"{STEAM}/petites-videos/{'sans-texte' if n in ('1-oeil', '9-toi') else l}/{n}.mp4"; shutil.copy(f, f'{SORTIE}/v/{n}.{l}.mp4')
            d = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', f], capture_output=True, text=True, check=True).stdout); ffmpeg('-ss', str(q * d), '-i', f, '-frames:v', '1', '-vf', 'scale=in_range=tv:out_range=pc:in_color_matrix=bt709:out_color_matrix=bt601', '-pix_fmt', 'yuvj420p', '-q:v', '3', f'{SORTIE}/i/{n}.{l}.jpg')
    for l in ('en', 'fr'):
        ffmpeg('-i', f'{STEAM}/trailer/vignette-{l.upper()}-1920x1080.jpg', '-vf', 'scale=1280:720', '-q:v', '4', f'{SORTIE}/i/titre.{l}.jpg')
        ffmpeg('-i', f'{STEAM}/trailer/melchisedec-trailer-{l.upper()}.mp4', '-vf', 'scale=1280:720:flags=lanczos', '-c:v', 'libx264', '-preset', 'medium', '-crf', '25', '-maxrate', '2600k', '-bufsize', '7800k', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '128k', '-movflags', '+faststart', f'{SORTIE}/v/trailer-{l}.mp4')


def lis(p):
    s=open(p).read(); courte=re.search(r'## (?:Description courte|Short description)[^\n]*\n(.*?)\n\n',s,re.S).group(1).strip()
    corps=s[s.index('## À propos' if '## À propos' in s else '## About This Game'):]; corps=re.split(r'\n## (?:Langues|Languages)',corps)[0]; S=[]
    for bloc in re.split(r'\*\*▶ (?:VIDÉO|VIDEO) ',corps)[1:]:
        v,reste=bloc.split('**',1); h=re.search(r'\[h2\](.*?)\[/h2\]',reste).group(1); reste=reste.split('[/h2]',1)[1].strip(); B=[]
        for part in re.split(r'(\[list\].*?\[/list\])',reste,flags=re.S):
            part=part.strip()
            if not part: continue
            if part.startswith('[list]'): B.append({'l':[x.strip() for x in part[6:-7].split('[*]') if x.strip()]})
            else: B+=[{'p':x.strip()} for x in re.split(r'\n\s*\n',part) if x.strip()]
        S.append({'v':v,'h':h,'b':B})
    return {'courte':courte,'s':S}


D={l:lis(f'{STEAM}/textes/page-steam-{l.upper()}.md') for l in ('fr','en')}
assert [x['v'] for x in D['fr']['s']]==[x['v'] for x in D['en']['s']] and len(D['fr']['s'])==9


def f(n):
    with tempfile.TemporaryDirectory() as t: subprocess.run([sys.executable,'-m','fontTools.subset',f'{POLICES}/{n}.ttf','--unicodes=U+0020-017F,U+2010-2026,U+20AC,U+2039,U+203A','--layout-features=*','--flavor=woff',f'--output-file={t}/f.woff'],check=True); return 'data:font/woff;base64,'+base64.b64encode(open(t+'/f.woff','rb').read()).decode()


html='''<!DOCTYPE html>
<html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>La page Steam de Melchisedec</title>
<meta name="claude:search" content="Aperçu de la future page Steam du jeu Melchisedec : le trailer en haut, puis la description avec ses neuf petites vidéos en boucle, à leur place entre les textes. On la lit en français ou en anglais. Fond rouge à rayons et encre noire, dans le dessin de tarot du jeu. Store page preview, trailer, loops.">
<style>
@font-face{font-family:Titre;src:url(@@TITRE@@) format("woff");font-weight:600}
@font-face{font-family:Texte;src:url(@@TEXTE@@) format("woff");font-weight:500}
@font-face{font-family:Texte;src:url(@@GRAS@@) format("woff");font-weight:700}
:root{color-scheme:dark;--rouge:#b7351d;--rouge2:#9c2a18;--papier:#efe5cb;--encre:#15111a;--or:#e0ab35}
*{box-sizing:border-box;min-width:0}
body{margin:0;background:var(--encre);color:var(--papier);font:500 18px/1.55 Texte,Georgia,serif;overflow-x:clip}
video{display:block;width:100%;background:#000}
.haut{background:repeating-conic-gradient(from 2deg at 50% -8%,var(--rouge) 0 5deg,var(--rouge2) 5deg 10deg);padding:24px 16px 0}
.haut>div{max-width:1080px;margin:auto}
.barre{display:flex;flex-wrap:wrap;gap:12px 24px;align-items:center;justify-content:space-between;margin-bottom:18px}
h1{font:600 clamp(28px,4.4vw,44px)/1.05 Titre,Georgia,serif;margin:0;color:var(--papier);text-wrap:balance}
.langue{display:flex;border:3px solid var(--encre);background:var(--encre);gap:3px}
.langue button{font:700 16px/1 Texte,Georgia,serif;min-height:44px;padding:0 16px;border:0;background:var(--rouge2);color:var(--papier);cursor:pointer}
.langue button[aria-pressed=true]{background:var(--papier);color:var(--encre)}
button:focus-visible,video:focus-visible{outline:3px solid var(--or);outline-offset:3px}
.haut video{aspect-ratio:16/9;border:4px solid var(--encre)}
.bande{background:var(--papier);color:var(--encre);border-block:5px solid var(--encre);margin:28px -16px 0;padding:22px 16px 24px}
.bande p{max-width:900px;margin:auto;font-size:clamp(18px,2.1vw,22px);line-height:1.45;text-wrap:pretty}
main{max-width:812px;margin:auto;padding:48px 16px 72px}
section{margin-top:64px}section:first-child{margin-top:0}
section video{aspect-ratio:1170/500}
h2{font:600 clamp(27px,4vw,36px)/1.1 Titre,Georgia,serif;margin:22px 0 10px;color:var(--or);text-wrap:balance}
section p{margin:0 0 14px;text-wrap:pretty}
.bande .date{margin-top:14px;font:600 clamp(24px,3.2vw,32px)/1.15 Titre,Georgia,serif;color:var(--rouge2)}
ul{margin:0;padding:0;list-style:none;display:grid;gap:10px}
li{position:relative;padding-left:26px}
li::before{content:"";position:absolute;left:3px;top:.55em;width:11px;height:11px;background:var(--rouge);transform:rotate(45deg)}
footer{background:var(--rouge2);padding:22px 16px;font-size:16px}footer p{max-width:780px;margin:auto}
</style></head><body>
<header class="haut"><div>
<div class="barre"><h1>La page Steam de Melchisedec</h1><div class="langue" role="group" aria-label="Langue de la page"><button id="fr" type="button" aria-pressed="true">En français</button><button id="en" type="button" aria-pressed="false">En anglais</button></div></div>
<video id="film" controls playsinline preload="none" poster="i/titre.fr.jpg" src="v/trailer-fr.mp4" aria-label="Le trailer de Melchisedec"></video>
<div class="bande"><p id="courte"></p><p id="date" class="date"></p></div>
</div></header>
<main id="page"></main>
<footer><p>Aperçu de la future page Steam, qui n’est pas encore en ligne. Les petites vidéos sont muettes et tournent en boucle, dans une colonne de 780 pixels comme sur Steam. Le trailer est allégé ici.</p></footer>
<script>
{
const D=@@DATA@@;
const $=i=>document.getElementById(i),calme=matchMedia('(prefers-reduced-motion: reduce)').matches;
const fait=(t,x)=>{const e=document.createElement(t);if(x!=null)e.textContent=x;return e};
const vue=new IntersectionObserver(L=>{for(const {target:v,isIntersecting:ici} of L){if(ici){if(!v.src)v.src=v.dataset.src;if(!calme)v.play().catch(()=>{v.controls=true})}else if(v.src)v.pause()}},{rootMargin:'120px 0px'});
const seule={'1-oeil':1,'9-toi':1};
const montre=l=>{
  for(const b of ['fr','en'])$(b).setAttribute('aria-pressed',b===l);
  const d=D[l],film=$('film'),src='v/trailer-'+l+'.mp4';if(film.getAttribute('src')!==src){film.pause();film.poster='i/titre.'+l+'.jpg';film.src=src}
  $('courte').textContent=d.courte;$('courte').lang=l;$('date').textContent=l==='fr'?'Disponible au 1er trimestre 2027':'Coming Q1 2027';$('date').lang=l;$('page').lang=l;vue.disconnect();
  $('page').replaceChildren(...d.s.map(s=>{const e=fait('section'),v=fait('video'),k=seule[s.v]?s.v+'.en':s.v+'.'+l;v.muted=true;v.loop=true;v.playsInline=true;v.setAttribute('playsinline','');v.preload='none';v.controls=calme;v.poster='i/'+k+'.jpg';v.dataset.src='v/'+k+'.mp4';v.setAttribute('aria-label',s.h);e.append(v,fait('h2',s.h));for(const b of s.b){if(b.p)e.append(fait('p',b.p));else{const u=fait('ul');u.append(...b.l.map(x=>fait('li',x)));e.append(u)}}vue.observe(v);return e}))
};
for(const b of ['fr','en'])$(b).addEventListener('click',()=>montre(b));
montre('fr');
}
</script></body></html>
'''
html=html.replace('@@TITRE@@',f('MelchisedecTitre-SemiBold')).replace('@@TEXTE@@',f('MelchisedecTexte-Medium')).replace('@@GRAS@@',f('MelchisedecTexte-Bold')).replace('@@DATA@@',json.dumps(D,ensure_ascii=False).replace('</','<\\/'))
os.makedirs(SORTIE,exist_ok=True); open(SORTIE+'/index.html','w').write(html); print('index.html',len(html)//1024,'Ko')
if os.environ.get('TEXTES') is None: videos()   # TEXTES=1 : seulement la page, les vidéos sont déjà là

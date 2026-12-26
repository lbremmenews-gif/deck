# La page « Réseaux de Melchisedec » : l'aperçu de chaque page, les textes à copier, ce qui reste à faire.
#   python3 apercu.py <dossier des images finales> <dossier de sortie>
# Les textes viennent de textes.json ; l'état de chaque compte (adresse, ou rien) aussi.
# Le jour où la page Steam ouvre : écrire son adresse dans « liens.steam ». Les textes « _steam » et ce lien prennent alors la place des autres.
import html, json, os, shutil, subprocess, sys
from PIL import Image

ICI = os.path.dirname(os.path.abspath(__file__))
images, sortie = sys.argv[1:3]
os.makedirs(sortie, exist_ok=True)
T = json.load(open(os.path.join(ICI, 'textes.json'), encoding='utf-8'))
E = html.escape

# ---- aucun texte plus long que ce que son réseau accepte (un émoji y compte double)
for reseau, t in T.items():
    for champ, maxi in (t.get('limites', {}) if isinstance(t, dict) else {}).items():
        for cle in (k for k in t if k.startswith(champ)):
            long = len(t[cle].encode('utf-16-le')) // 2
            if long > maxi:
                sys.exit(f'{reseau}, {cle} : {long} caractères, {maxi} au plus')
steam = T['liens']['steam']
lien, quoi = (steam, 'la page Steam du jeu') if steam else (T['liens']['discord'], 'le Discord du jeu')
def du_jour(reseau, champ):
    return T[reseau].get(f'{champ}_steam', T[reseau][champ]) if steam else T[reseau][champ]

# ---- les lettres du jeu, et des images allégées
for f in ('Bold', 'Medium'):
    shutil.copy(os.path.join(ICI, f'../../Unity/Assets/_Project/Art/Fonts/MelchisedecTexte-{f}.ttf'), os.path.join(sortie, f'texte-{f.lower()}.ttf'))
yt = Image.open(os.path.join(images, 'youtube-banniere-EN.jpg'))
yt.crop((0, 509, 2560, 932)).save(os.path.join(sortie, 'bande.jpg'), quality=90, subsampling=0)
yt.crop((353, 509, 2207, 932)).resize((1236, 282), Image.LANCZOS).save(os.path.join(sortie, 'youtube.jpg'), quality=90, subsampling=0)
# la bannière animée, réduite à la bande que montre un ordinateur
subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', os.path.join(images, 'youtube-banniere-animee.mp4'), '-an', '-vf', 'crop=2560:424:0:508,scale=1920:318:flags=lanczos',
                '-c:v', 'libx264', '-preset', 'slow', '-crf', '21', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', os.path.join(sortie, 'bande.mp4')], check=True)
Image.open(os.path.join(images, 'x-banniere.jpg')).resize((1200, 400), Image.LANCZOS).save(os.path.join(sortie, 'x.jpg'), quality=90, subsampling=0)
Image.open(os.path.join(images, 'photo-de-profil.png')).convert('RGB').resize((320, 320), Image.LANCZOS).save(os.path.join(sortie, 'photo.jpg'), quality=92, subsampling=0)

numero = 0
def texte(titre, contenu, note=''):
    """Un texte à copier : son nom, le bouton, le texte tel quel."""
    global numero
    numero += 1
    n = f'<small>{E(note)}</small>' if note else ''
    return f'<div class="t"><header><h3>{E(titre)}{n}</h3><button type="button" data-c="t{numero}">Copier</button></header><p id="t{numero}">{E(contenu)}</p></div>'

def photo(classe=''):
    return f'<img class="ph {classe}" src="photo.jpg" width="320" height="320" alt="Photo de profil : un œil rouge dans un soleil bleu et or">'

nom, pseudo, etat = T['nom'], T['pseudo'], T['etat']
def adresse(r):
    e = etat[r]
    if e.get('adresse'):
        return f'<a class="lien" href="{E(e["adresse"])}">{E(e["adresse"].replace("https://www.", "").replace("https://", ""))}</a>'
    return f'<span class="lien">Compte à ouvrir</span>'

y, x = T['youtube'], T['x']
def liens():
    """Le lien du jour ; le Discord passe en deuxième quand la page Steam est ouverte."""
    return texte('Lien', lien, quoi) + (texte('Deuxième lien', T['liens']['discord'], 'le Discord du jeu') if steam else '')
premiere = lambda s: E(s.split('\n')[0])

# nom de l'ancre, nom du réseau, aperçu, textes sous l'aperçu, textes à droite
bandes = [
    ('youtube', 'YouTube', f'''<div class="ap yt"><video src="bande.mp4" poster="youtube.jpg" width="1236" height="282" autoplay muted loop playsinline aria-label="Bannière animée : le Rat, le Crapaud, le Hibou et le Serpent se surveillent, et l'un d'eux montre des cornes quand les autres regardent ailleurs"></video><div class="id">{photo()}<div><b>{nom}</b><span>@{pseudo}</span><p>{premiere(y["description_en"])}</p></div></div></div>''',
     liens() + texte('Mots-clés', y['mots_cles']),
     texte('Description', du_jour('youtube', 'description_en'), 'anglais') + texte('Description', du_jour('youtube', 'description_fr'), 'français')),
    ('tiktok', 'TikTok', f'''<div class="ap tk"><div class="id">{photo()}<div><b>{pseudo}</b><span>{nom}</span></div></div><p>{E(du_jour("tiktok", "bio_fr"))}</p></div>''',
     '',
     texte('Nom', nom) + texte('Bio', du_jour('tiktok', 'bio_fr'), 'français') + texte('Bio', du_jour('tiktok', 'bio_en'), "anglais, si le public vient d'ailleurs")),
    ('instagram', 'Instagram', f'''<div class="ap ig"><div class="id">{photo()}<div><b>{pseudo}</b><span>{nom}</span></div></div><p>{E(du_jour("instagram", "bio_en"))}</p></div>''',
     texte('Nom', nom) + liens(),
     texte('Bio', du_jour('instagram', 'bio_en'), 'anglais') + texte('Bio', du_jour('instagram', 'bio_fr'), 'français')),
    ('x', 'X', f'''<div class="ap tw"><img src="x.jpg" width="1200" height="400" alt="Bannière X : les quatre héros et le nom du jeu"><div class="id">{photo()}</div><b>{nom}</b><span>@{pseudo}</span><p>{E(du_jour("x", "bio_en"))}</p><span>{E(x["lieu"])}</span></div>''',
     texte('Bio', du_jour('x', 'bio_fr'), 'la même en français, si tu préfères'),
     texte('Nom', nom) + texte('Bio', du_jour('x', 'bio_en'), 'anglais') + texte('Lieu', x['lieu'], "clin d'œil au jeu") + texte('Site web', lien, quoi)),
]
corps = ''.join(f'''<section id="{c}"><div class="in"><header class="h"><h2>{E(n)}</h2>{adresse(c)}<p>{E(etat[c]["a_faire"])}</p></header><div class="g"><div class="ts">{ap}{sous}</div><div class="ts">{tx}</div></div></div></section>''' for c, n, ap, sous, tx in bandes)

page = f'''<!DOCTYPE html>
<html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Réseaux de Melchisedec</title>
<meta name="claude:search" content="Aperçu des pages YouTube, TikTok, Instagram et X du jeu Melchisedec : bannières, photo de profil et textes à copier, avec ce qui reste à faire pour chacune. Quatre bandes de couleur, une par réseau, dans le style tarot du jeu. Aussi appelé kit des réseaux sociaux.">
<style>
@font-face{{font-family:Texte;src:url(texte-bold.ttf);font-weight:700}}
@font-face{{font-family:Texte;src:url(texte-medium.ttf);font-weight:500}}
:root{{color-scheme:light;--ink:#17141a;--cream:#efe4c8;--red:#a83222;--green:#3b6746;--blue:#25477f;--yellow:#dba935}}
*{{box-sizing:border-box;min-width:0}}
html{{scroll-padding-top:12px}}
body{{margin:0;background:var(--ink);color:var(--ink);font:500 18px/1.45 Texte,Grenze,Georgia,serif;overflow-x:clip}}
img,video{{display:block;max-width:100%;height:auto}}
.haut>video{{width:100%;min-height:150px;object-fit:cover}}
.haut div{{background:var(--cream);padding:clamp(22px,3.4vw,44px) max(5vw,16px)}}
.haut div>*{{max-width:1240px;margin-inline:auto}}
h1{{font:700 clamp(34px,5vw,52px)/1.05 Texte,Grenze,Georgia,serif;margin-block:0 10px}}
.haut p{{margin-block:0;font-size:20px}}
.haut code{{font:inherit;font-weight:700}}.nw{{white-space:nowrap}}
section{{color:var(--cream);padding:clamp(28px,4vw,56px) max(5vw,16px);border-top:10px solid var(--ink)}}
#youtube{{background:var(--red)}}#tiktok{{background:var(--green)}}#instagram{{background:var(--blue)}}#x{{background:var(--yellow);color:var(--ink)}}
.in{{max-width:1240px;margin:auto}}
.h{{display:grid;grid-template-columns:auto 1fr;align-items:baseline;gap:4px 18px;margin-bottom:22px}}
h2{{font:700 clamp(30px,4vw,42px)/1.05 Texte,Grenze,Georgia,serif;margin:0}}
.h p{{grid-column:1/-1;margin:4px 0 0;max-width:68ch}}
.lien{{color:inherit;font-weight:700;overflow-wrap:anywhere}}
.g{{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,420px),1fr));gap:22px;align-items:start}}
.ap{{background:#fff;color:#14131a;border:5px solid var(--ink);border-radius:14px;overflow:hidden;font:400 15px/1.45 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif;padding:20px}}
.ap b{{display:block;font-size:clamp(17px,4.7vw,22px);line-height:1.2;overflow-wrap:anywhere}}.ap span{{display:block;color:#55535e}}.ap p{{margin:10px 0;white-space:pre-line}}
.ph{{width:clamp(80px,22vw,112px);border-radius:50%;flex:none}}
.id{{display:flex;gap:18px;align-items:center}}
.yt{{padding:14px}}.yt>video{{border-radius:12px;width:100%;aspect-ratio:1236/282;object-fit:cover}}.yt .id{{padding:16px 6px 4px}}.yt p{{margin:6px 0 0;color:#55535e}}
.tw{{padding:0 20px 18px}}.tw>img{{width:calc(100% + 40px);max-width:none;margin-inline:-20px}}.tw .ph{{width:24%;min-width:84px;border:4px solid #fff;margin-top:-12%;margin-bottom:10px}}
.ts{{display:grid;gap:12px}}
.t{{background:var(--cream);color:var(--ink);border:4px solid var(--ink);border-radius:10px;padding:12px 14px 14px}}
.t header{{display:flex;justify-content:space-between;align-items:center;gap:12px}}
h3{{margin:0;font-size:19px;line-height:1.2}}h3 small{{font-size:16px;font-weight:500;margin-left:8px}}
.t p{{margin:8px 0 0;white-space:pre-line;overflow-wrap:anywhere}}
button{{font:700 17px/1 Texte,Grenze,Georgia,serif;min-height:44px;min-width:104px;padding:0 16px;color:var(--cream);background:var(--ink);border:0;border-radius:8px;cursor:pointer}}
button:hover{{background:#3a3340}}:focus-visible{{outline:4px solid var(--blue);outline-offset:3px}}
</style></head><body>
<main><div class="haut"><video src="bande.mp4" poster="bande.jpg" width="1920" height="318" autoplay muted loop playsinline aria-label="Bannière du jeu : « One of them is lying to you », quatre animaux et le nom Melchisedec"></video><div><h1>{E(T["titre_page"])}</h1><p>{T["chapeau_page"]}</p></div></div>
{corps}</main>
<script>{{
if(matchMedia('(prefers-reduced-motion:reduce)').matches)for(const v of document.querySelectorAll('video')){{v.autoplay=false;v.pause();v.controls=true}}
const dit=(b,s)=>{{b.textContent=s;clearTimeout(b.h);b.h=setTimeout(()=>b.textContent='Copier',1800)}};
document.addEventListener('click',async e=>{{const b=e.target.closest('[data-c]');if(!b)return;const p=document.getElementById(b.dataset.c);
try{{await navigator.clipboard.writeText(p.textContent);dit(b,'Copié')}}catch{{const r=document.createRange();r.selectNodeContents(p);const s=getSelection();s.removeAllRanges();s.addRange(r);dit(b,'Ctrl+C')}}}});
}}</script></body></html>'''
open(os.path.join(sortie, 'index.html'), 'w', encoding='utf-8').write(page)
print(len(page), 'caractères')

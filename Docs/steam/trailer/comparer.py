#!/usr/bin/env python3
# comparer.py <index.html de apercu.py> <sortie> <versions> [versions seulement en français] : la même page d'aperçu, avec une barre en bas de l'écran pour changer les petites vidéos sur place.
#   versions : « lent,avant » ou « lent,neuf,avant » ; la première est celle qu'on voit en ouvrant la page.
#   vidéos : v/<version>/<boucle>.<langue>.mp4 ; affiches : i/<version>/<boucle>.<langue>.jpg
import sys, json
src, out, vers = sys.argv[1], sys.argv[2], sys.argv[3].split(','); francais = [x for x in (sys.argv[4] if len(sys.argv) > 4 else '').split(',') if x]   # versions qui n'existent encore qu'en français
NOMS = {'lent': 'Ralenties', 'neuf': 'Nouvelles scènes', 'avant': 'Avant'}
s = open(src, encoding='utf-8').read()
def r(a, b):
    global s
    assert s.count(a) == 1, (s.count(a), a[:90]); s = s.replace(a, b)
r('<title>La page Steam de Melchisedec</title>', '<title>Page Steam de Melchisedec : comparer les petites vidéos</title>')
r('content="Aperçu de la future page Steam du jeu Melchisedec : le trailer en haut,', 'content="Comparaison des petites vidéos de la future page Steam du jeu Melchisedec : une barre en bas change les neuf boucles sur place (' + ', '.join(NOMS[v].lower() for v in vers) + '). Le trailer en haut,')
r('section video{aspect-ratio:1170/500}', '''section video{aspect-ratio:1170/500}
body[data-v=neuf] section video{aspect-ratio:1170/658}
.choix{position:fixed;inset:auto 0 0;z-index:2;background:var(--papier);color:var(--encre);border-top:5px solid var(--encre);padding:10px 16px calc(10px + env(safe-area-inset-bottom))}
.choix>div{max-width:780px;margin:auto;display:flex;flex-wrap:wrap;gap:8px 18px;align-items:center;justify-content:center}
.choix p{margin:0;font-weight:700}
.choix .langue button{padding:0 14px}
footer{padding-bottom:calc(110px + env(safe-area-inset-bottom))}
@media(max-width:520px){.choix p{display:none}.choix .langue{width:100%}.choix .langue button{flex:1;padding:0 6px}}''')
r('</script></body></html>', '</script></body></html>'.replace('</body>', '</body>'))
r('<footer>', '<div class="choix"><div><p id="ch">Petites vidéos</p><div class="langue" role="group" aria-labelledby="ch">' + ''.join(f'<button type="button" data-v="{v}" aria-pressed="{"true" if v == vers[0] else "false"}">{NOMS[v]}</button>' for v in vers) + '</div></div></div>\n<footer>')
r('Les petites vidéos sont muettes et tournent en boucle, dans une colonne de 780 pixels comme sur Steam.', 'Les petites vidéos sont muettes et tournent en boucle, dans une colonne de 780 pixels comme sur Steam. La barre du bas les change sur place, pour comparer.')
r("const montre=l=>{", "let ver='" + vers[0] + "',langue='fr';document.body.dataset.v=ver;\nconst francais=" + json.dumps(francais) + ";\nconst source=v=>{const k=v.dataset.n+(ver!=='neuf'&&seule[v.dataset.n]?'.en':francais.includes(ver)?'.fr':'.'+langue);v.pause();v.removeAttribute('src');v.poster='i/'+ver+'/'+k+'.jpg';v.dataset.src='v/'+ver+'/'+k+'.mp4';v.load()};\nconst montre=l=>{langue=l;")
r("k=seule[s.v]?s.v+'.en':s.v+'.'+l;", "k=0;v.dataset.n=s.v;")
r("v.poster='i/'+k+'.jpg';v.dataset.src='v/'+k+'.mp4';v.setAttribute('aria-label',s.h);", "source(v);v.setAttribute('aria-label',s.h);")
r("montre('fr');", """for(const b of document.querySelectorAll('.choix button'))b.addEventListener('click',()=>{
  if(b.dataset.v===ver)return;const S=[...document.querySelectorAll('section')],mi=innerHeight*.45,ici=S.find(e=>e.getBoundingClientRect().bottom>mi)||S[S.length-1],y0=ici?ici.getBoundingClientRect().top:0;
  ver=b.dataset.v;document.body.dataset.v=ver;for(const x of document.querySelectorAll('.choix button'))x.setAttribute('aria-pressed',x===b);vue.disconnect();
  for(const v of document.querySelectorAll('section video')){source(v);vue.observe(v)}
  if(ici)scrollBy(0,ici.getBoundingClientRect().top-y0);
});
montre('fr');""")
open(out, 'w', encoding='utf-8').write(s); print(out, len(s))

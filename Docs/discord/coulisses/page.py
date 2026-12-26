#!/usr/bin/env python3
"""page.py <dossier de sortie> : la page privée où Loïc regarde les prochains sneak-peeks, avec leurs dates, et dit ceux qu'il ne veut pas.

Elle se fabrique d'après reserve.py et etat.json. Les petits films viennent des images de filmer.sh (/tmp/peek/f_<nom>), sinon du gif publié.
Publier ensuite le dossier entier avec l'outil des artifacts (index.html, m/, e/). Son adresse est dans LISEZMOI.md : toujours la même page, republiée.
"""
import concurrent.futures as cf, glob, html, json, os, re, shutil, subprocess, sys
from datetime import date
ICI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(ICI))
import construire as C, reserve as R

AFFICHE = dict(sacre=.12, passager=.12, epouvantail=.64, garde=.1, porte=.64, chambre=.14, familiers=.64, radio=.14, foire=.38, cassette=.14, amoureux=.64, chaine=.38, gabriel=.38, pacte=.38, borgne=.2, machin=.64, ophanim=.1, etables=.14, champ=.12,
               train=.9, zone51=.5, marteau=.84, guichetier=.2, combo_rat=.57, pape=.63, bonneteau=.42, raccrocheur=.56, gueule=.4, tablee=.44, seau=.86, glaces=.27, vivant=.28, tricycle=.45, grandhuit=.28, chariot=.88, reflet=.28, pince=.7,
               main=.54, seraphin=.28, combo_serpent=.68, roue=.72, justice=.3, jackpot=.7, blanc=.28, bois=.64, pendu=.5, cube=.92, hall=.02, chevre=.1, pleine_lune=.27)
MOIS = 'janvier février mars avril mai juin juillet août septembre octobre novembre décembre'.split()
SEMAINE = 'lundi mardi mercredi jeudi vendredi samedi dimanche'.split()


def film(nom, sortie):
    mp4, jpg = os.path.join(sortie, 'm', nom + '.mp4'), os.path.join(sortie, 'm', nom + '.jpg')
    if os.path.exists(mp4) and os.path.exists(jpg): return
    images = sorted(glob.glob(f'/tmp/peek/f_{nom}/**/*.jpg', recursive=True)); gif = os.path.join(C.GIFS, 'coulisses', nom + '.gif')
    if images:
        liste = f'/tmp/peek/{nom}.liste'; open(liste, 'w').write(''.join(f"file '{i}'\nduration 0.05\n" for i in images)); source = ['-f', 'concat', '-safe', '0', '-i', liste]
    else: source = ['-i', gif]
    subprocess.run(['ffmpeg', '-v', 'error', '-y', *source, '-vf', 'fps=20,scale=720:404:flags=lanczos,format=yuv420p', '-c:v', 'libx264', '-preset', 'slow', '-crf', '29', '-movflags', '+faststart', '-an', mp4], check=True)
    duree = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', mp4], capture_output=True, text=True).stdout)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-ss', f'{duree * AFFICHE.get(nom, .3):.2f}', '-i', mp4, '-frames:v', '1', '-q:v', '4', jpg], check=True)


def morceaux(t):   # le texte de Discord, en morceaux : titre, lignes, petites lignes
    lignes = t.split('\n'); titre, reste = re.match(r'\*\*(.+?)\*\*\s*(.*)', lignes[0], re.S).groups(); lignes[0] = reste
    return dict(titre=titre.rstrip('.'), lignes=[l for l in lignes if l and not l.startswith('-# ')], notes=[l[3:].replace('||', '') for l in lignes if l.startswith('-# ')])


def main(sortie):
    for d in 'me': os.makedirs(os.path.join(sortie, d), exist_ok=True)
    e = json.load(open(C.ETAT, encoding='utf8')); c = C.Chantier(None, False); partis = c.partis()
    depart = max(partis.values()).date() if partis else date.today()
    posts = [(q.date(), next(p for p in R.RESERVE if p['nom'] == n)) for n, q in sorted(partis.items(), key=lambda x: x[1]) if any(p['nom'] == n for p in R.RESERVE)] + R.calendrier(partis, depart)
    with cf.ThreadPoolExecutor(4) as x: list(x.map(lambda p: film(p[1]['nom'], sortie), posts))
    for b in R.BETES: shutil.copy(os.path.join(C.IMAGES, 'emoji', b + '.png'), os.path.join(sortie, 'e', b + '.png'))
    donnees = []
    for jour, p in posts:
        fr, en = morceaux(p['fr']), morceaux(p['en'])
        if len(p['fr'].split('\n')) > 1 and not p.get('votes') or p['nom'] == 'mandela': fr['notes'] = [l.replace('||', '') for l in fr['lignes'][1:]]; fr['lignes'] = fr['lignes'][:1]   # en français tout part en petit, les dernières lignes comme les autres
        fr['notes'] += [l.replace('||', '') for l in fr['lignes'] if '||' in l]; fr['lignes'] = [l for l in fr['lignes'] if '||' not in l]
        donnees.append(dict(nom=p['nom'], jour=str(jour), dit=f"{SEMAINE[jour.weekday()]} {'1er' if jour.day == 1 else jour.day} {MOIS[jour.month - 1]}", mois=f"{MOIS[jour.month - 1].capitalize()} {jour.year}", pour=p.get('pour'),
                            fr=fr, en=en, votes=p.get('votes', ()), vu=p['vu'], lien=f"https://discord.com/channels/{C.SERVEUR}/{e['salons']['coulisses']}/{e['messages']['reserve_' + p['nom']]}" if p['nom'] in partis else None))
    modele = open(os.path.join(ICI, 'page.html'), encoding='utf8').read()
    with open(os.path.join(sortie, 'index.html'), 'w', encoding='utf8') as f: f.write(modele.replace('/*POSTS*/[]', json.dumps(donnees, ensure_ascii=False).replace('</', '<\\/')))
    for f in glob.glob(os.path.join(sortie, 'm', '*')):   # un post retiré de la réserve ne reste pas dans la page
        if os.path.basename(f)[:-4] not in {p['nom'] for _, p in posts}: os.remove(f)
    print(len(posts), 'posts,', round(sum(os.path.getsize(f) for f in glob.glob(os.path.join(sortie, '**', '*'), recursive=True) if os.path.isfile(f)) / 1e6, 1), 'Mo')


if __name__ == '__main__': main(sys.argv[1])

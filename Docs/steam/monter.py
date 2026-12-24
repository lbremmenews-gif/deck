# Monte la bande-annonce Steam : python3 monter.py fr en  ->  <travail>/out_<langue>.mp4
# Seuls les cartons (cartons.py) changent d'une langue à l'autre : les autres plans sont calculés une seule fois.
# Les images fixes sont de vraies captures du jeu (steam/captures et steam/bande-annonce/images-du-jeu) ; les films sont les cinématiques du jeu.
import os, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

P = '/mnt/project-files/'
CAPTURES = P + 'steam/captures/'
JEU = P + 'steam/bande-annonce/images-du-jeu/'
CINE = P + 'cinematiques/'
T = '/home/user/trailer/'
MUSIQUE = '/tmp/mus/melchisedech.ogg'   # Unity/Assets/_Project/Resources/Audio/Musique/melchisedech.ogg
IPS = 30


def film(f, debut, duree): return ('film', f, debut, duree)
def plan(f, duree, sens='avant'): return ('plan', f, sens, duree)
def carton(n, duree): return ('carton', 'c%d' % n, None, duree)
def rafale(*images): return [plan(JEU + f + '.jpg', d, 'coup') for f, d in images]   # quelques images d'un même geste, coupées net


SUITE = [
    film(CINE + 'animation_d_intro_v3.mp4', 0, 3.2), carton(1, 2.0),
    film(CINE + 'animation_d_intro_v3.mp4', 13.9, 3.4), carton(2, 2.0),
    plan(CAPTURES + '10_l_oeil_qui_frappe.jpg', 3.0), plan(CAPTURES + '04_le_gala_des_reptiliens.jpg', 2.8, 'arriere'),
    plan(CAPTURES + '03_la_grande_carte_du_chef.jpg', 2.8),
    carton(3, 2.0),
    *rafale(('alien_rayon', 0.7), ('alien_sonde', 0.7), ('alien_signal', 0.7), ('alien_tracteur', 1.6)),
    plan(JEU + 'coffre.jpg', 2.6), plan(CAPTURES + '07_la_main_de_dieu.jpg', 2.8, 'arriere'),
    carton(4, 2.0),
    film(P + 'diable/film-pacte-pour-toute-la-table.mp4', 1.0, 4.5), film(CINE + 'animation_delivrance_tribunal_rat.mp4', 0, 5.5),
    film(CINE + 'animation_de_revelation_chien.mp4', 0, 4.5),
    *rafale(('revele_hibou_regard_1_elan', 0.6), ('revele_hibou_regard_2_impact', 1.2), ('revele_hibou_regard_3_apres', 0.8)),
    *rafale(('revele_hibou_serres_1_elan', 0.5), ('revele_hibou_serres_2_impact', 1.0), ('revele_hibou_serres_3_apres', 0.7)),
    carton(5, 2.0),
    plan(CAPTURES + '08_le_carole_hotel.jpg', 3.0), plan(CAPTURES + '09_la_fete_foraine_du_diable.jpg', 2.4, 'arriere'),
    *rafale(('foire_tir', 0.7), ('foire_tir_coup', 1.1), ('foire_roue', 0.7), ('foire_roue_coup', 1.3), ('foire_train', 1.6)),
    carton(6, 2.0),
    plan(CAPTURES + '05_combat_final_melchisedech.jpg', 3.0), film(CINE + 'animation_de_fin_v3.mp4', 0, 4.5),
    ('carton', 'fin', None, 5.5),
]
TOTAL = sum(s[3] for s in SUITE)


def rendre(source, sens, genre, duree, sortie):
    n = round(duree * IPS)
    if genre == 'film':
        entree = ['-ss', str(sens), '-i', source]
        vf = 'scale=1920:1080:force_original_aspect_ratio=increase,crop=1920:1080,fps=%d' % IPS
    else:
        entree = ['-loop', '1', '-i', source]
        zoom = {'arriere': 'max(1.02-0.0002*on,1)'}.get(sens, '1+0.0002*on')  # 2 % au plus : l'écran de jeu reste entier
        vf = "scale=3840:-1,zoompan=z='%s':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=%d:s=1920x1080:fps=%d" % (zoom, n, IPS)
        if genre == 'carton':
            fondu = 1.2 if 'fin' in os.path.basename(source) else 0.2
            vf += ',fade=t=in:st=0:d=0.2,fade=t=out:st=%.2f:d=%.2f' % (duree - fondu, fondu)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', *entree, '-frames:v', str(n), '-vf', vf, '-an', '-c:v', 'libx264', '-threads', '1',
                    '-preset', 'veryfast', '-crf', '15', '-pix_fmt', 'yuv420p', '-r', str(IPS), sortie], check=True)


def monter(langues):
    travail = T + 'plans/'
    os.makedirs(travail, exist_ok=True)
    listes, taches = {l: [] for l in langues}, {}
    for i, (genre, source, sens, duree) in enumerate(SUITE):
        for l in langues:
            if genre == 'carton':
                sortie, src = travail + '%02d_%s.mp4' % (i, l), T + '%s_%s.jpg' % (l, source)
            else:
                sortie, src = travail + '%02d.mp4' % i, source
            taches[sortie] = (src, sens, genre, duree, sortie)
            listes[l].append(sortie)
    with ThreadPoolExecutor(os.cpu_count()) as ex:
        list(ex.map(lambda t: rendre(*t), taches.values()))
    for l in langues:
        with open(travail + l + '.txt', 'w') as f:
            f.writelines("file '%s'\n" % s for s in listes[l])
        son = '[1:a]atrim=0:%.2f,afade=t=in:st=0:d=1,afade=t=out:st=%.2f:d=3,aresample=48000[a]' % (TOTAL, TOTAL - 3)
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', travail + l + '.txt', '-i', MUSIQUE,
                        '-filter_complex', son, '-map', '0:v', '-map', '[a]', '-c:v', 'libx264', '-preset', 'medium', '-crf', '17',
                        '-maxrate', '20M', '-bufsize', '40M', '-pix_fmt', 'yuv420p', '-r', str(IPS),
                        '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', T + 'out_%s.mp4' % l], check=True)


if __name__ == '__main__':
    monter(sys.argv[1:] or ['fr', 'en'])
    print('durée %.1f s' % TOTAL)

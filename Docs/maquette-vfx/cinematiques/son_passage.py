# Le son du film du passage d'un étage à l'autre (10,4 s) : bruitages calés sur l'image (passage.js), puis la musique de la carte du
# nouvel étage qui entre sous la page qui se pose. Une piste par tablée (les voix des quatre héros) et par lieu d'arrivée.
#   python3 son_passage.py <tablée|toutes> [lieu 1..6|tous]   → out/passage_<clé de tablée>_<lieu>.wav
#   <tablée> : ses héros, par exemple snake,toad,rat,owl (sans rien : les quatre héros de départ, les six lieux)
import itertools, sys
import numpy as np
from son import *
from son_fusion import glisse, bourdon, nappe, MI, NOTE
from son_intro import voix

# les heures du film (node rendu.js calc x "JSON.stringify(CN.Pa.times())") et les retards des découpes de chaque lieu (CN.Pa.delays)
T = dict(open=0.75, run=1.35, gap=0.2, fold=3.2, lift=3.45, land=5.3, sky=5.3, pop=5.55, heroes=6.35, title=7.2, beat=7.9, out=10.0, end=10.4)
LEAVE = [1.95, 1.75, 1.55, 1.35]; ARRIVE = [2.95, 2.654, 2.358, 2.062]
DELAYS = {1: [0, 0.12, 0.2, 0.34, 0.44, 0.5, 0.56, 0.62, 0.68, 0.74, 0.8], 2: [0, 0.1, 0.2, 0.3, 0.37, 0.44, 0.51, 0.58, 0.65, 0.72, 0.79, 0.86, 0.93],
          3: [0, 0.06, 0.14, 0.2, 0.26, 0.3, 0.36, 0.42, 0.5, 0.6], 4: [0, 0.05, 0.14, 0.22, 0.28, 0.36, 0.44, 0.5, 0.52, 0.6], 5: [0, 0.12, 0.2, 0.34], 6: [0, 0.12, 0.2, 0.25, 0.3, 0.35, 0.4, 0.5, 0.62]}
LIEU = {1: 'echelle', 2: 'firmament', 3: 'jardin', 4: 'mer', 5: 'cite', 6: 'salem'}
DUR = T['end']
TOUS = ['snake', 'toad', 'rat', 'owl', 'fish', 'dog']; BASE = ['snake', 'toad', 'rat', 'owl']
CLASSE = dict(snake='serpent', toad='crapaud', rat='rat', owl='hibou', fish='poisson', dog='chien')
P_L, P_D = -0.45, 0.42               # la page des héros, la Porte


def cle(party): return '-'.join(CLASSE[n] for n in TOUS if n in party)


def places(party):
    """qui est à quelle place (comme intro.js I.seats) : les héros de départ gardent la leur, celle d'un absent va au Poisson puis au Chien"""
    neufs = [n for n in ('fish', 'dog') if n in party]
    return [n if n in party else neufs.pop(0) for n in BASE]


def pop(f, seed, fort=1.0):
    """une découpe qui se dresse : un petit choc de carton et son ressort"""
    a = declic(f, 0.1, seed, metal=False) * 0.8; b = papier(0.12, seed + 1) * 0.5; n = max(len(a), len(b)); x = np.zeros(n); x[:len(a)] += a; x[:len(b)] += b
    return x * fort


def build(party, lieu):
    M = Mix(DUR); H = places(party)

    # ---------------------------------------------------------- 0 – 0,75 : la double page, un souffle
    v = bande(bruit(1.4, 601), 300, 1800) * env(int(1.4 * SR), 0.3, 0.8); M.add(0.0, v / np.abs(v).max(), gain=0.03)

    # ---------------------------------------------------------- 0,75 : la Porte s'ouvre ; sa lumière
    t = T['open']
    M.add(t, declic(1500, 0.14, 602), gain=0.3, pan=P_D); M.add(t + 0.05, grincement(0.5, 180, 300, 603), gain=0.16, pan=P_D)
    M.add(t + 0.12, scintille(1.3, 604, 1500, 4200, 16, monte=True), gain=0.09, pan=P_D)
    n = int(2.6 * SR); tt = np.arange(n) / SR
    M.add(t + 0.1, nappe(2.6, [NOTE(12), NOTE(16), NOTE(19)], 4.0, 605) * np.interp(tt, [0, 0.4, 1.9, 2.6], [0, 1, 0.8, 0]), gain=0.045, pan=P_D)
    for i, n_ in enumerate(H): M.add(t + 0.3 + 0.07 * i, voix(n_, i), gain=0.1, pan=P_L + 0.12 * i)                               # ils se réjouissent

    # ---------------------------------------------------------- 1,35 – 3,0 : un par un, ils courent et sautent dans la Porte (une note chacun, ça monte)
    gamme = [0, 4, 7, 12]
    for k, i in enumerate([3, 2, 1, 0]):
        t0, t1 = LEAVE[i], ARRIVE[i]; d = t1 - 0.36 - t0
        M.add(t0, pas(max(2, int(d * 11)), d, 610 + i, 170 + 25 * k), gain=0.2, pan=np.interp(0.5, [0, 1], [P_L + 0.15 * i, P_D - 0.2]))
        M.add(t1 - 0.36, souffle(0.36, 500, 2400, 620 + i, pic=0.6), gain=0.16, pan=P_D - 0.1)                                    # le bond
        M.add(t1 - 0.05, cloche(NOTE(gamme[k]) * 2, 0.9, (1, 2.0, 3.01), (1, 0.35, 0.12)), gain=0.17, pan=P_D)                    # il passe
        M.add(t1 - 0.04, son('carte_prise'), gain=0.2, rate=0.9 + 0.1 * k, pan=P_D); M.add(t1 - 0.2, voix(H[i], 4 + i), gain=0.12, pan=P_D - 0.1)

    # ---------------------------------------------------------- 3,2 : tout se replie
    t = T['fold']
    M.add(t - 0.22, declic(900, 0.1, 630, metal=False), gain=0.2, pan=P_D)                                                         # la Porte se referme
    for i in range(5): M.add(t + 0.04 * i, papier(0.16, 631 + i), gain=0.13, pan=-0.6 + 0.3 * i)
    M.add(t + 0.2, choc(0.25, 160, 70, 637, 0.5), gain=0.2)

    # ---------------------------------------------------------- 3,45 – 5,3 : la page se lève, passe, se pose
    t = T['lift']; d = T['land'] - t
    M.add(t, grincement(1.1, 60, 96, 640), gain=0.2); M.add(t + 0.05, souffle(d, 260, 2000, 641, pic=0.55), gain=0.36, pan=0.0)
    M.add(t + 0.1, papier(0.5, 642), gain=0.22, pan=0.4); M.add(t + 0.75, papier(0.7, 643), gain=0.3, pan=0.0); M.add(t + 1.3, papier(0.5, 644), gain=0.24, pan=-0.4)
    n = int(d * SR); tt = np.arange(n) / n
    M.add(t, grondement(d, 645) * np.sin(np.pi * tt) ** 1.5, gain=0.16)
    t = T['land']
    M.add(t - 0.03, choc(0.7, 105, 40, 650, 0.8), gain=0.6, pan=-0.3); M.add(t - 0.02, papier(0.3, 651), gain=0.3, pan=-0.3); M.add(t, son('carte_defausse'), gain=0.2, rate=0.7, pan=-0.3)

    # ---------------------------------------------------------- 5,3 – 6,3 : le ciel en accordéon, les découpes une à une
    for i in range(6): M.add(T['sky'] + 0.06 * i, papier(0.2, 660 + i), gain=0.1, pan=-0.7 + 0.28 * i)
    M.add(T['sky'] + 0.02, glisse(NOTE(-5), NOTE(7), 0.5, 0.8, (1, 0.3, 0.1), 0.02, 0.2), gain=0.07)
    ds = sorted(DELAYS[lieu]); grave = lieu == 6
    for k, dl in enumerate(ds):
        f = (520 if grave else 760) * 2 ** ((k % 8) * (1 if grave else 2) / 12)
        M.add(T['pop'] + dl, pop(f, 670 + k, 0.8 + 0.2 * (k % 3 == 0)), gain=0.22, pan=0.1 + 0.6 * ((k * 5) % 7) / 7)

    # ---------------------------------------------------------- 6,35 : les quatre héros se dressent, un par un
    for i, n_ in enumerate(H):
        t = T['heroes'] + 0.16 * i
        M.add(t, pop(900 + 90 * i, 690 + i), gain=0.24, pan=P_L + 0.12 * i); M.add(t + 0.08, voix(n_, 8 + i), gain=0.14, pan=P_L + 0.12 * i)

    # ---------------------------------------------------------- 7,2 : le numéro et le nom de l'étage
    t = T['title']
    if grave:
        for m, w in [(0.5, 1.0), (1, 0.7)]: M.add(t, cloche(NOTE(1) * m, 2.4, (1, 2.0, 3.01, 4.2), (1, 0.5, 0.3, 0.12)), gain=0.2 * w)
        M.add(t, choc(1.2, 90, 34, 700, 0.3), gain=0.4)
    else:
        for k, dm in enumerate([0, 7, 12]): M.add(t + 0.07 * k, cloche(NOTE(dm), 1.6, (1, 2.0, 3.01), (1, 0.4, 0.15)), gain=0.13)
        M.add(t, son('etape'), gain=0.22)
    M.add(t - 0.02, papier(0.25, 701), gain=0.16)

    # ---------------------------------------------------------- 7,9 : le détail de l'étage
    t = T['beat']
    if lieu == 1:        # le vent dans les blés, les chaussures qui tapent du pied deux par deux
        M.add(t - 0.3, son('vent'), gain=0.22, pan=0.3, fout=0.8)
        for i in range(6): M.add(t + 0.05 + 0.09 * i + 0.15, choc(0.08, 260, 120, 710 + i, 0.8), gain=0.22, pan=0.0 + 0.12 * i)
    if lieu == 2:        # trois paupières, puis les trois regards
        for i, d in enumerate([0.0, 0.2, 0.4]): M.add(t + d, son('paupiere'), gain=0.4, rate=1.1 - 0.12 * i, pan=0.2 + 0.25 * i)
        M.add(t + 0.55, declic(NOTE(19) * 2, 0.2, 720), gain=0.12, pan=0.4); M.add(t + 0.5, scintille(1.4, 721, 1800, 3800, 10, monte=False), gain=0.04, pan=0.4)
    if lieu == 3:        # la cisaille : la fleur qui dépassait
        M.add(t + 0.2, grincement(0.3, 500, 700, 730), gain=0.08, pan=0.35)
        M.add(t + 0.6, declic(2600, 0.1, 731), gain=0.4, pan=0.35); M.add(t + 0.635, declic(3300, 0.12, 732), gain=0.34, pan=0.35)
        M.add(t + 1.12, son('toc'), gain=0.3, rate=1.4, pan=0.35); M.add(t + 0.62, son('feuilles'), gain=0.2, pan=0.35)
    if lieu == 4:        # ils saluent ; leurs reflets saluent après
        M.add(t + 0.1, son('verre'), gain=0.22, pan=0.2)
        for i, n_ in enumerate(H): M.add(t + 0.2 + 0.07 * i, voix(n_, 12 + i), gain=0.13, pan=P_L + 0.12 * i)
        for i, n_ in enumerate(H): M.add(t + 0.98 + 0.07 * i, echo(bande(voix(n_, 12 + i), 500, 2600), 0.09, 3, 0.5), gain=0.1, rate=0.84, pan=0.3 - 0.06 * i)
        M.add(t + 0.95, son('goutte'), gain=0.2, pan=0.3)
    if lieu == 5:        # le tampon ; le distributeur crache un numéro
        M.add(t + 0.3, souffle(0.14, 1800, 500, 740, pic=0.7), gain=0.2, pan=0.55)
        M.add(t + 0.42, son('marteau'), gain=0.55, pan=0.55); M.add(t + 0.42, choc(0.6, 120, 44, 741, 0.9), gain=0.6, pan=0.4)
        M.add(t + 0.9, son('bip'), gain=0.2, pan=0.1); M.add(t + 0.98, papier(0.3, 742), gain=0.14, pan=0.1)
    if lieu == 6:        # l'œil de la dernière Porte s'ouvre ; les bougies ; ils se serrent
        M.add(t + 0.05, son('murmure'), gain=0.5, pan=0.5); M.add(t + 0.12, son('paupiere'), gain=0.4, rate=0.7, pan=0.55)
        for i in range(4): M.add(t + 0.52 + 0.04 * i, papier(0.14, 750 + i), gain=0.1, pan=P_L + 0.12 * i)
        n = int(2.4 * SR); M.add(t, bourdon(2.4, MI / 8, 755) * np.interp(np.arange(n) / SR, [0, 0.5, 1.9, 2.4], [0, 1, 0.9, 0]), gain=0.16)

    # ---------------------------------------------------------- la musique de la carte du nouvel étage entre sous la page qui se pose
    mu = musique('carte_' + LIEU[lieu]); t0 = T['land'] - 0.35; n = min(len(mu), int((DUR - t0) * SR)); tt = t0 + np.arange(n) / SR
    g = np.interp(tt, [t0, T['land'] + 0.9, T['out'] - 0.1, DUR], [0, 1, 1, 0]); r = np.sqrt((mu[:n] ** 2).mean()) + 1e-9
    M.add(t0, mu[:n] * g[:, None] * (0.085 / r))
    return M


def ecrire(party, lieu):
    M = build(party, lieu)
    n = len(M.buf); tt = np.arange(n) / SR; M.buf *= np.clip((DUR - 0.02 - tt) / 0.3, 0, 1)[:, None]
    M.buf *= 1.5
    M.write('out/passage_%s_%d.wav' % (cle(party), lieu), niveau=0.8)
    b = M.buf[:int(DUR * SR)].mean(1); e = [np.sqrt((b[int(i * SR):int((i + 1) * SR)] ** 2).mean()) for i in range(int(DUR))]
    print(cle(party), lieu, 'rms', '%.3f' % np.sqrt((b ** 2).mean()), 'pic', '%.2f' % np.abs(M.buf).max(), '|', ' '.join('%.2f' % v for v in e))


if __name__ == '__main__':
    import os
    os.makedirs('out', exist_ok=True)
    qui = sys.argv[1] if len(sys.argv) > 1 else ','.join(BASE); quel = sys.argv[2] if len(sys.argv) > 2 else 'tous'
    parties = [list(p) for p in itertools.combinations(TOUS, 4)] if qui == 'toutes' else [[n for n in TOUS if n in qui.split(',')]]
    for p in parties:
        for l in (range(1, 7) if quel == 'tous' else [int(quel)]): ecrire(p, l)

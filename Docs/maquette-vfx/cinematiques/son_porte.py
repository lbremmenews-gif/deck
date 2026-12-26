# Le son du film de la Porte qui change de place (7,3 s) : bruitages calés sur l'image (porte.js, CN.Po.T). Pas de musique :
# celle de la carte reprend après le film. Une piste par tablée (les petites voix des quatre héros).
#   python3 son_porte.py <tablée|toutes> [oeil|cloche|tout]   → out/porte_<clé de tablée>.wav, out/porte_cloche_<clé de tablée>.wav
#   « cloche » : la table a sonné la Cloche (porte.js, cause: 'cloche') : trois coups de cloche, la Porte s'enfuit sur deux jambes.
#   <tablée> : ses héros, par exemple snake,toad,rat,owl (sans rien : les quatre héros de départ)
import itertools, sys
import numpy as np
from son import *
from son_fusion import corde, glisse, bourdon, MI, NOTE
from son_intro import voix

# les heures du film (node rendu.js calc x "JSON.stringify(CN.Po.T)")
T = dict(ring=[0.9, 1.35, 1.8], rumble=0.45, eye=0.7, open=1.05, th=[1.35, 1.55, 1.75], taut=2.05, rip=2.5, gone=3.6, thud=3.95, sign=4.2, stare=4.45, title=4.75, swap=5.65, wink=6.15, out=6.9, end=7.3)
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


def build_cloche(party):
    M = Mix(DUR); H = places(party)
    v = bande(bruit(1.2, 901), 300, 1800) * env(int(1.2 * SR), 0.3, 0.7); M.add(0.0, v / np.abs(v).max(), gain=0.03)

    # ---------------------------------------------------------- 0,45 : la cloche descend au bout de sa corde
    M.add(T['rumble'], souffle(0.45, 1800, 420, 902, pic=0.5), gain=0.2, pan=0.1); M.add(T['rumble'] + 0.4, grincement(0.2, 300, 380, 903), gain=0.08, pan=0.1)
    for i, n_ in enumerate(H): M.add(T['rumble'] + 0.25 + 0.06 * i, voix(n_, 20 + i), gain=0.07, pan=P_L + 0.12 * i)

    # ---------------------------------------------------------- 0,9 / 1,35 / 1,8 : trois coups ; au troisième, la Porte sursaute
    for j, tr in enumerate(T['ring']):
        M.add(tr, cloche(NOTE(7), 2.0, (1, 2.0, 2.76, 4.1, 5.4), (1, 0.6, 0.35, 0.2, 0.1)), gain=0.34 + 0.05 * j, pan=0.1)
        M.add(tr, declic(NOTE(7) * 4, 0.1, 905 + j), gain=0.14, pan=0.1)
        M.add(tr + 0.03, son('toc'), gain=0.12 + (0.2 if j == 2 else 0), rate=1.3, pan=P_D)                                           # la Porte tressaute
    M.add(T['ring'][2] + 0.06, glisse(NOTE(12), NOTE(24), 0.16, 0.8, (1, 0.3), 0.01, 0.06), gain=0.12, pan=P_D)                      # « ! »

    # ---------------------------------------------------------- 2,05 – 2,5 : elle se tortille pour se dégager de son pli
    t = T['taut']
    for i in range(4): M.add(t + 0.02 + 0.1 * i, papier(0.1, 910 + i), gain=0.12 + 0.05 * i, pan=P_D); M.add(t + 0.02 + 0.1 * i, grincement(0.09, 380 + 60 * i, 460 + 60 * i, 914 + i), gain=0.09, pan=P_D)

    # ---------------------------------------------------------- 2,5 : elle s'arrache, se trouve deux jambes, et file hors du Livre
    t = T['rip']
    M.add(t - 0.03, papier(0.45, 920), gain=0.5, pan=P_D); M.add(t, choc(0.5, 130, 60, 921, 0.9), gain=0.4, pan=0.3); M.add(t, son('carte_defausse'), gain=0.28, rate=0.8, pan=P_D)
    M.add(t + 0.04, glisse(NOTE(5), NOTE(17), 0.14, 0.8, (1, 0.3), 0.01, 0.05), gain=0.12, pan=P_D)                                  # les jambes sortent
    for i, n_ in enumerate(H): M.add(t + 0.04 + 0.03 * i, voix(n_, 4 + i), gain=0.16, rate=1.12, pan=P_L + 0.12 * i)                  # ils sursautent
    for i in range(4): M.add(t + 0.42 + 0.03 * i, choc(0.07, 240, 120, 924 + i, 0.8), gain=0.12, pan=P_L + 0.12 * i)
    d = T['gone'] - t - 0.15; n = int(d * SR); tt = np.arange(n) / n
    x = pas(int(d * 13), d, 928, 210) * np.interp(tt, [0, 0.15, 0.75, 1], [0.6, 1, 0.8, 0.15])                                       # ses petits pas, qui s'éloignent vers la droite
    M.add(t + 0.15, np.stack([x * np.interp(tt, [0, 1], [0.55, 0.05]), x * np.interp(tt, [0, 1], [0.85, 1.0])], 1), gain=0.34)
    M.add(t + 0.2, souffle(0.9, 500, 2400, 929, pic=0.55), gain=0.2, pan=0.7)
    M.add(t + 0.62, choc(0.2, 150, 70, 930, 0.6), gain=0.2, pan=0.8)                                                                  # elle saute du Livre
    for k, dt in enumerate([0.25, 0.5, 0.8, 1.15]): M.add(t + dt, papier(0.14, 932 + k), gain=0.09, pan=P_D - 0.2 + 0.12 * k)
    M.add(2.95, grincement(0.3, 300, 240, 936), gain=0.06, pan=0.1)                                                                   # la cloche remonte

    # ---------------------------------------------------------- 4,2 : le poteau se dresse
    M.add(T['sign'], pop(700, 940, 1.0), gain=0.3, pan=P_D); M.add(T['sign'] + 0.12, corde(660, 0.2), gain=0.1, pan=P_D)

    # ---------------------------------------------------------- 4,75 : « LA PORTE A CHANGÉ DE PLACE »
    t = T['title']
    for k, dm in enumerate([0, 7, 12]): M.add(t + 0.07 * k, cloche(NOTE(dm), 1.6, (1, 2.0, 3.01), (1, 0.4, 0.15)), gain=0.14)
    M.add(t, son('etape'), gain=0.24); M.add(t - 0.02, papier(0.25, 941), gain=0.16)
    for i, n_ in enumerate(H): M.add(t + 0.5 + 0.09 * i, voix(n_, 12 + i), gain=0.07, rate=0.9, pan=P_L + 0.12 * i)                   # ils haussent les épaules
    # ---------------------------------------------------------- 6,15 : la cloche du cartouche tinte
    M.add(T['wink'], cloche(NOTE(19), 1.0, (1, 2.0, 2.76, 4.1), (1, 0.5, 0.3, 0.15)), gain=0.16, pan=-0.3)
    return M


def build(party, cause='oeil'):
    if cause == 'cloche': return build_cloche(party)
    M = Mix(DUR); H = places(party)

    # ---------------------------------------------------------- 0 – 0,45 : la double page, un souffle
    v = bande(bruit(1.2, 801), 300, 1800) * env(int(1.2 * SR), 0.3, 0.7); M.add(0.0, v / np.abs(v).max(), gain=0.03)

    # ---------------------------------------------------------- 0,45 – 2,5 : un grondement qui monte jusqu'à l'arrachement
    d = T['rip'] - T['rumble'] + 0.25; n = int(d * SR); tt = np.arange(n) / SR
    M.add(T['rumble'], grondement(d, 802) * np.interp(tt, [0, 0.35, d - 0.5, d - 0.22, d], [0, 0.55, 0.8, 1, 0]), gain=0.34)
    for i, n_ in enumerate(H): M.add(T['rumble'] + 0.2 + 0.06 * i, voix(n_, 20 + i), gain=0.07, rate=0.9, pan=P_L + 0.12 * i)      # ils lèvent le nez

    # ---------------------------------------------------------- 0,7 : l'œil descend, la nuit autour de lui ; 1,05 : il s'ouvre
    t = T['eye']
    M.add(t - 0.05, souffle(0.6, 2200, 320, 803, pic=0.45), gain=0.3, pan=P_D)
    M.add(t + 0.1, son('murmure'), gain=0.42, pan=P_D, fout=0.6)
    d = T['gone'] - t + 0.2; n = int(d * SR); tt = np.arange(n) / SR
    M.add(t, bourdon(d, MI / 8, 804) * np.interp(tt, [0, 0.5, T['rip'] - t, d - 0.4, d], [0, 0.8, 1, 0.5, 0]), gain=0.2, pan=0.2)
    M.add(T['open'], son('paupiere'), gain=0.5, rate=0.8, pan=P_D)

    # ---------------------------------------------------------- 1,35 / 1,55 / 1,75 : trois fils se plantent dans la Porte
    for j, ts in enumerate(T['th']):
        M.add(ts - 0.01, souffle(0.12, 1200, 5200, 810 + j, pic=0.75), gain=0.3, pan=P_D - 0.1 + 0.1 * j)                             # le fil part de l'œil…
        M.add(ts + 0.11, corde(440 * 2 ** (j * 3 / 12), 0.34), gain=0.34, pan=P_D - 0.1 + 0.1 * j)                                    # … et claque dans le bois
        M.add(ts + 0.11, son('toc'), gain=0.3, rate=1.1 + 0.15 * j, pan=P_D)

    # ---------------------------------------------------------- 2,05 – 2,5 : les fils se tendent, la Porte résiste sur son pli
    t = T['taut']
    M.add(t, grincement(0.46, 240, 430, 820), gain=0.24, pan=P_D); M.add(t + 0.05, grincement(0.4, 330, 600, 821), gain=0.15, pan=P_D + 0.1)
    M.add(t, glisse(NOTE(-12), NOTE(-5), 0.45, 1.6, (1, 0.4, 0.2), 0.05, 0.05), gain=0.1, pan=P_D)
    for i in range(3): M.add(t + 0.1 + 0.11 * i, papier(0.1, 822 + i), gain=0.1 + 0.05 * i, pan=P_D)                                  # le pli commence à céder

    # ---------------------------------------------------------- 2,5 : elle s'arrache de la page et part au bout des fils
    t = T['rip']
    M.add(t - 0.03, papier(0.5, 830), gain=0.55, pan=P_D); M.add(t, papier(0.3, 831), gain=0.4, rate=0.7, pan=P_D - 0.15)
    M.add(t, choc(0.8, 110, 42, 832, 0.9), gain=0.6, pan=0.25); M.add(t, son('carte_defausse'), gain=0.3, rate=0.7, pan=P_D)
    M.add(t, corde(330, 0.4), gain=0.3, pan=P_D); M.add(t + 0.02, corde(392, 0.4), gain=0.22, pan=P_D + 0.1)
    for i, n_ in enumerate(H): M.add(t + 0.04 + 0.03 * i, voix(n_, 4 + i), gain=0.16, rate=1.12, pan=P_L + 0.12 * i)                  # ils sursautent
    for i in range(4): M.add(t + 0.42 + 0.03 * i, choc(0.07, 240, 120, 834 + i, 0.8), gain=0.12, pan=P_L + 0.12 * i)                  # ils retombent
    M.add(t + 0.05, souffle(1.1, 300, 2800, 838, pic=0.5), gain=0.34, pan=P_D)                                                        # elle monte
    for k, dt in enumerate([0.32, 0.76]): M.add(t + dt, grincement(0.3, 300 + 80 * k, 420 + 80 * k, 839 + k), gain=0.1, pan=P_D + (0.2 if k else -0.2))   # elle se balance
    for k, dt in enumerate([0.25, 0.5, 0.8, 1.15]): M.add(t + dt, papier(0.14, 842 + k), gain=0.09, pan=P_D - 0.2 + 0.12 * k)         # les bouts de papier retombent

    # ---------------------------------------------------------- 3,95 : un choc sourd, loin (on ne sait pas où)
    t = T['thud']
    M.add(t, echo(bande(choc(0.9, 80, 30, 850, 0.3), 0, 420), 0.13, 3, 0.4, 600), gain=0.5, pan=0.0)

    # ---------------------------------------------------------- 4,2 : le poteau se dresse ; 4,45 : ils se dévisagent
    M.add(T['sign'], pop(700, 860, 1.0), gain=0.3, pan=P_D); M.add(T['sign'] + 0.12, corde(660, 0.2), gain=0.1, pan=P_D)
    for i, n_ in enumerate(H):
        M.add(T['stare'] + 0.06 * i, papier(0.09, 864 + i), gain=0.1, pan=P_L + 0.12 * i)
        M.add(T['swap'] + 0.05 * i, papier(0.09, 868 + i), gain=0.1, pan=P_L + 0.12 * i)
    M.add(T['stare'] + 0.1, voix(H[1], 30), gain=0.08, rate=0.8, pan=P_L + 0.12); M.add(T['swap'] + 0.12, voix(H[2], 31), gain=0.08, rate=0.8, pan=P_L + 0.24)

    # ---------------------------------------------------------- 4,75 : « LA PORTE A CHANGÉ DE PLACE »
    t = T['title']
    for m, w in [(0.5, 1.0), (1, 0.6)]: M.add(t, cloche(NOTE(1) * m, 2.2, (1, 2.0, 3.01, 4.2), (1, 0.5, 0.3, 0.12)), gain=0.2 * w)
    M.add(t + 0.22, cloche(NOTE(4), 1.8, (1, 2.0, 3.01), (1, 0.4, 0.15)), gain=0.1)
    M.add(t, choc(1.0, 90, 34, 870, 0.3), gain=0.34); M.add(t - 0.02, papier(0.25, 871), gain=0.16)
    d = DUR - t; n = int(d * SR); tt = np.arange(n) / SR
    M.add(t, bourdon(d, MI / 8, 872) * np.interp(tt, [0, 0.5, d - 0.6, d], [0, 1, 0.8, 0]), gain=0.17)

    # ---------------------------------------------------------- 6,15 : l'œil du cartouche cligne
    M.add(T['wink'], son('paupiere'), gain=0.55, rate=1.25, pan=-0.3); M.add(T['wink'] + 0.14, declic(NOTE(13) * 2, 0.2, 880), gain=0.08, pan=-0.3)
    return M


def ecrire(party, cause='oeil'):
    M = build(party, cause)
    n = len(M.buf); tt = np.arange(n) / SR; M.buf *= np.clip((DUR - 0.02 - tt) / 0.3, 0, 1)[:, None]
    M.buf *= GAIN * (1.3 if cause == 'cloche' else 1.0)
    M.write('out/porte_%s%s.wav' % ('cloche_' if cause == 'cloche' else '', cle(party)), niveau=0.8)
    b = M.buf[:int(DUR * SR)].mean(1); e = [np.sqrt((b[int(i * SR):int((i + 1) * SR)] ** 2).mean()) for i in range(int(DUR) + 1)]
    print(cause, cle(party), 'rms', '%.3f' % np.sqrt((b ** 2).mean()), 'pic', '%.2f' % np.abs(M.buf).max(), '|', ' '.join('%.2f' % v for v in e))


GAIN = 1.5

if __name__ == '__main__':
    import os
    os.makedirs('out', exist_ok=True)
    qui = sys.argv[1] if len(sys.argv) > 1 else ','.join(BASE)
    parties = [list(p) for p in itertools.combinations(TOUS, 4)] if qui == 'toutes' else [[n for n in TOUS if n in qui.split(',')]]
    quoi = sys.argv[2] if len(sys.argv) > 2 else 'tout'
    for p in parties:
        for c in (['oeil', 'cloche'] if quoi == 'tout' else [quoi]): ecrire(p, c)

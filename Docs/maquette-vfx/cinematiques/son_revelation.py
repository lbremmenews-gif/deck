# Le son du film de la Révélation (8 s) : bruitages seuls, calés sur l'image (revelation.js). Le jeu joue son bandeau et son « tribunal » après.
# Une piste par possédé (sa voix, devenue démoniaque, quand il se perche sur sa carte) ; tout le reste est commun.
#   python3 son_revelation.py [rat|toad|owl|snake|fish|dog|tous]   → out/revelation_<animal>.wav
import sys
import numpy as np
from son import *
from son_fusion import glisse, bourdon, cuivre, nappe, braises, corde, gloup, MI, NOTE
from son_intro import voix

T = dict(b1=1.0, b2=1.55, burst=2.15, apex=2.78, back=2.92, land=3.42, flip=3.78, open=4.06, boom=4.25, close=5.0, eye=6.25, wink=7.15, end=8.0)
DUR = 8.0
P_POSS, P_DEM = -0.35, 0.42          # sa carte, à gauche ; sa carte démoniaque, à droite
HEROS = ['snake', 'toad', 'rat', 'owl', 'fish', 'dog']


def battement(fort=1.0, seed=0):
    """un battement de cœur : lub-dub, grave"""
    a = choc(0.42, 78, 40, 300 + seed, 0.15); b = choc(0.36, 70, 38, 301 + seed, 0.1)
    n = int(0.62 * SR); x = np.zeros(n); x[:len(a)] += a; o = int(0.15 * SR); x[o:o + len(b)] += 0.7 * b[:n - o]
    return x * fort


def build(poss):
    M = Mix(DUR)

    # ---------------------------------------------------------- 0 – 1,0 : le combat suspendu (un souffle, les anges qui chantent bas)
    n = int(2.3 * SR); tt = np.arange(n) / SR
    M.add(0.0, nappe(2.3, [NOTE(12) * 2, NOTE(19) * 2, NOTE(24) * 2], 3.0, 401) * np.interp(tt, [0, 0.4, 1.4, 2.3], [0, 1, 0.7, 0]), gain=0.06, pan=0.4)
    v = bande(bruit(2.2, 402), 260, 1500) * env(int(2.2 * SR), 0.4, 0.6); M.add(0.0, v / np.abs(v).max(), gain=0.045)

    # ---------------------------------------------------------- 1,0 – 2,15 : deux battements, la carte rougit, les cornes percent ; ça monte
    M.add(T['b1'] - 0.01, battement(0.8, 1), gain=0.7, pan=P_POSS); M.add(T['b1'], papier(0.18, 403), gain=0.08, pan=P_POSS)
    M.add(T['b2'] - 0.01, battement(1.0, 2), gain=0.75, pan=P_POSS); M.add(T['b2'], son('possession'), gain=0.34, rate=1.1, pan=P_POSS)
    for i in range(3): M.add(T['b2'] + 0.03 + 0.04 * i, papier(0.15, 404 + i), gain=0.08, pan=P_POSS + (i - 1) * 0.25)              # les voisins sursautent
    for k in (0, 1): M.add(T['b2'] + 0.06 + 0.05 * k, glisse(NOTE(3) * (1 + 0.5 * k), NOTE(15) * (1 + 0.5 * k), 0.28, 0.7), gain=0.08, pan=P_POSS - 0.1 + 0.2 * k)   # les cornes
    d = T['burst'] - T['b2'] - 0.05; n = int(d * SR); tt = np.arange(n) / n
    M.add(T['b2'] + 0.05, grondement(d, 410) * tt ** 1.8, gain=0.32)
    g = glisse(NOTE(-12), NOTE(5), d, 1.5, (1, 0.5, 0.3, 0.15), 0.3, 0.01) * tt ** 1.3; M.add(T['b2'] + 0.05, g, gain=0.14, pan=P_POSS)
    M.add(T['b2'] + 0.05, bourdon(d, MI / 8, 411) * tt, gain=0.12)
    for i in range(5): M.add(T['b2'] + 0.15 + 0.09 * i, papier(0.1, 412 + i), gain=0.05 + 0.01 * i, pan=P_POSS)                 # sa carte tremble
    M.duck(T['burst'] - 0.05, depth=0.9, a=0.02, hold=0.03, r=0.01)                                                                # un souffle coupé

    # ---------------------------------------------------------- 2,15 : il crève sa carte
    t = T['burst']
    M.add(t, son('armure_brisee'), gain=0.75, rate=0.95, pan=P_POSS); M.add(t, son('gros_coup'), gain=0.7, pan=P_POSS); M.add(t, echo(choc(1.2, 110, 36, 420, 1.0), 0.12, 3, 0.4), gain=0.85)
    b = bande(bruit(0.5, 421), 1400, 9000) * np.exp(-np.arange(int(0.5 * SR)) / SR * 9); M.add(t, b / np.abs(b).max(), gain=0.5, pan=P_POSS)
    M.add(t + 0.02, papier(0.5, 422), gain=0.36, pan=P_POSS); M.add(t + 0.18, papier(0.4, 423), gain=0.2, pan=P_POSS - 0.15)
    M.add(t + 0.62, choc(0.13, 230, 110, 424, 0.5), gain=0.18, pan=P_POSS - 0.1)                                                  # son chapeau retombe

    # ---------------------------------------------------------- 2,15 – 3,42 : le bond, une traînée de braises ; la carte face cachée se dresse
    M.add(t + 0.01, souffle(0.7, 300, 2600, 430, pic=0.35), gain=0.42, pan=-0.1)
    M.add(T['apex'] - 0.15, souffle(0.8, 2200, 500, 431, pic=0.6), gain=0.3, pan=0.25)
    if poss in ('rat', 'dog'):                                                                                                     # il tourne sur lui-même
        for i in range(4): M.add(t + 0.2 + 0.13 * i, souffle(0.12, 900, 2600, 432 + i, pic=0.5), gain=0.12, pan=-0.05 + 0.08 * i)
    M.add(t + 0.1, braises(1.3, 436) * np.interp(np.arange(int(1.3 * SR)) / SR, [0, 0.2, 1.0, 1.3], [0, 1, 0.6, 0]), gain=0.09, pan=0.1)
    M.add(T['back'], papier(0.3, 437), gain=0.3, pan=P_DEM); M.add(T['back'] + 0.04, declic(NOTE(19), 0.12, 438, metal=False), gain=0.2, pan=P_DEM)   # la carte se dresse…
    M.add(T['back'] + 0.08, glisse(NOTE(0), NOTE(12), 0.22, 0.6, (1, 0.3)), gain=0.1, pan=P_DEM)                                  # … sur son ressort
    for j in (0, 1): M.add(T['back'] - 0.08 + 0.05 * j, papier(0.22, 439 + j), gain=0.12, pan=P_DEM + (j - 0.5) * 0.6)            # les anges s'écartent
    M.add(T['back'] + 0.1, cloche(NOTE(15) * 2, 0.9, (1, 2.0, 3.01), (1, 0.4, 0.15)), gain=0.08, pan=P_DEM)

    # ---------------------------------------------------------- 3,42 – 3,78 : perché sur sa carte : sa voix, devenue démon
    t = T['land']
    M.add(t, choc(0.35, 150, 60, 450, 0.5), gain=0.4, pan=P_DEM); M.add(t, son('coup_1'), gain=0.3, rate=0.8, pan=P_DEM); M.add(t + 0.01, papier(0.2, 451), gain=0.2, pan=P_DEM)
    vx = voix(poss, 3); M.add(t + 0.08, vx, gain=0.34, rate=0.62, pan=P_DEM); M.add(t + 0.09, echo(vx, 0.09, 3, 0.4), gain=0.14, rate=0.5, pan=P_DEM)
    gr = bande(bruit(0.45, 452), 70, 420) * env(int(0.45 * SR), 0.05, 0.2) * (0.6 + 0.4 * np.sin(2 * np.pi * 23 * np.arange(int(0.45 * SR)) / SR))
    M.add(t + 0.06, gr / np.abs(gr).max(), gain=0.3, pan=P_DEM)                                                                  # un grondement de gorge
    n = int(0.9 * SR); M.add(t, cuivre(0.9, MI / 4, 0.6) * np.interp(np.arange(n) / SR, [0, 0.15, 0.6, 0.9], [0, 1, 0.8, 0]), gain=0.3, pan=P_DEM)

    # ---------------------------------------------------------- 3,78 – 4,25 : il plonge, la carte se retourne : sa forme démoniaque
    M.add(T['flip'] + 0.1, souffle(0.3, 3200, 600, 460, pic=0.75), gain=0.32, pan=P_DEM)
    M.add(T['flip'] + 0.2, gloup(220, 0.2), gain=0.26, pan=P_DEM); M.add(T['flip'] + 0.18, papier(0.25, 461), gain=0.25, pan=P_DEM)
    t = T['open']
    for m, w in [(0.5, 1.0), (1, 0.8), (2, 0.4)]: M.add(t, cloche(NOTE(1) * m, 1.4, (1, 2.0, 3.01, 4.2), (1, 0.5, 0.3, 0.12)), gain=0.22 * w, pan=P_DEM)   # un glas faux
    M.add(t - 0.02, son('presage'), gain=0.45, pan=P_DEM)
    M.duck(T['boom'] - 0.05, depth=0.92, a=0.015, hold=0.03, r=0.01)

    # ---------------------------------------------------------- 4,25 : le choc ; éclipse, le ciel rougit
    t = T['boom']
    M.add(t, son('gros_coup'), gain=0.85, pan=0.25); M.add(t, son('marteau'), gain=0.6, pan=P_DEM); M.add(t, son('coup_de_grace'), gain=0.45, pan=0.3)
    M.add(t, echo(choc(2.2, 120, 28, 470, 1.0), 0.14, 4, 0.45), gain=0.9)
    M.add(t, cuivre(2.6), gain=0.58)
    b = bande(bruit(0.9, 471), 2200, 11000) * np.exp(-np.arange(int(0.9 * SR)) / SR * 6); M.add(t, b / np.abs(b).max(), gain=0.32)
    for f, w in [(NOTE(0), 1.0), (NOTE(6), 0.7), (NOTE(12), 0.35)]: M.add(t, cloche(f, 2.2, (1, 2.01, 2.99, 4.2), (1, 0.5, 0.3, 0.15)), gain=0.15 * w, pan=P_DEM)
    M.add(t + 0.03, papier(0.55, 472), gain=0.32, pan=-0.6); M.add(t + 0.1, souffle(0.8, 2400, 400, 473, pic=0.2), gain=0.28, pan=-0.6)       # sa vieille carte s'envole
    for j in (0, 1): M.add(t + 0.02 + 0.03 * j, papier(0.2, 474 + j), gain=0.12, pan=P_DEM + (j - 0.5) * 0.7)                    # les anges sursautent
    # la nuit rouge : un bourdon bas, des braises, une nappe froide
    n = int(3.7 * SR); tt = t + np.arange(n) / SR
    M.add(t + 0.05, bourdon(3.7, MI / 8, 480) * np.interp(tt, [t, t + 0.6, t + 2.6, DUR], [0, 1, 0.85, 0.5]), gain=0.13)
    M.add(t + 0.2, braises(3.4, 481) * np.interp(t + 0.2 + np.arange(int(3.4 * SR)) / SR, [t + 0.2, t + 0.6, t + 2.8, DUR], [0, 1, 0.8, 0.3]), gain=0.08, pan=P_DEM)
    n = int(3.5 * SR); M.add(t + 0.3, nappe(3.5, [NOTE(0) * 2, NOTE(1) * 2, NOTE(7) * 2], 5.0, 482) * np.interp(np.arange(n) / SR, [0, 0.8, 2.8, 3.5], [0, 1, 0.8, 0]), gain=0.04, pan=0.3)

    # ---------------------------------------------------------- 5,0 – 6,0 : les trois autres serrent les rangs
    for i, tl in enumerate([5.08, 5.16, 5.24]):
        M.add(tl, papier(0.3, 490 + i), gain=0.1, pan=-0.7 + 0.2 * i); M.add(tl + 0.45, son('carte_prise'), gain=0.24, rate=0.85 + 0.08 * i, pan=-0.6 + 0.2 * i)
    M.add(5.95, choc(0.5, 70, 40, 495, 0.2), gain=0.3, pan=-0.4)

    # ---------------------------------------------------------- 6,25 : l'œil de Melchisédech s'ouvre au-dessus de lui ; 7,15 : il cligne
    t = T['eye']
    M.add(t - 0.12, son('murmure'), gain=0.55, pan=P_DEM); M.add(t, choc(0.9, 80, 38, 500, 0.3), gain=0.45, pan=P_DEM)
    M.add(t + 0.02, declic(NOTE(12) * 4, 0.3, 501), gain=0.12, pan=P_DEM); M.add(t + 0.05, cloche(NOTE(-12) * 2, 1.6, (1, 2.0, 3.01, 4.2), (1, 0.4, 0.2, 0.1)), gain=0.2, pan=P_DEM)
    M.add(t + 0.1, scintille(1.2, 502, 1800, 4200, 12, monte=True), gain=0.05, pan=P_DEM)
    t = T['wink']
    M.add(t, gloup(150, 0.16), gain=0.16, pan=P_DEM); M.add(t + 0.06, battement(0.9, 3), gain=0.42, pan=0.0)
    return M


def ecrire(poss):
    M = build(poss)
    n = len(M.buf); tt = np.arange(n) / SR; M.buf *= np.clip((DUR - 0.02 - tt) / 0.4, 0, 1)[:, None]
    M.write('out/revelation_%s.wav' % poss, niveau=0.8)
    b = M.buf[:int(DUR * SR)].mean(1); e = [np.sqrt((b[int(i * 0.5 * SR):int((i + 1) * 0.5 * SR)] ** 2).mean()) for i in range(int(DUR / 0.5))]
    print(poss, 'rms', '%.3f' % np.sqrt((b ** 2).mean()), 'pic', '%.2f' % np.abs(M.buf).max(), '|', ' '.join('%.2f' % v for v in e))


if __name__ == '__main__':
    import os
    os.makedirs('out', exist_ok=True)
    qui = sys.argv[1] if len(sys.argv) > 1 else 'tous'
    for p in (HEROS if qui == 'tous' else [qui]): ecrire(p)

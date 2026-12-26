# Le son du film de la défaite : la musique « fin_melchisedech » en entier (80 à la noire, un temps = 0,75 s) et les bruitages calés sur l'image.
#   python3 son_defaite.py [0|1|2|tous]   → out/defaite_w<n>.wav   (n = combien d'alliés lâchent une arme : le Crapaud, le Rat)
import sys, numpy as np
from son import *

DUR = 56.0
TC = [3.0, 3.08, 3.16]
T = dict(leap=2.25, drain=[4.5, 5.25, 6.0], cards=9.0, low=[10.5, 11.25, 12.0], flip=[13.5, 13.875, 14.25], out=15.0, take=[16.0, 16.375, 16.75], turn=17.4,
         table=18.0, go=19.5, give=22.85, hop=23.25, sit=24.0, bread=24.75, reach=25.5, tug=26.25, crane=27.0, drop=36.0, close=36.75, slam=42.75, clasp=44.25, cover=45.0, grey=48.75, blink=52.4)


def corde(f=520, dur=0.3):
    """un fil qui se tend d'un coup"""
    n = int(dur * SR); t = np.arange(n) / SR; ff = f * (0.55 + 0.45 * np.exp(-t * 30)); ph = 2 * np.pi * np.cumsum(ff) / SR
    x = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.3 * np.sin(3 * ph)) * np.exp(-t * 16); return x / np.abs(x).max()


def vide(dur=0.9, f0=620, f1=150):
    """la couleur qui s'en va : une note qui descend et s'éteint"""
    n = int(dur * SR); t = np.arange(n) / SR; ff = f0 * (f1 / f0) ** (t / dur); ph = 2 * np.pi * np.cumsum(ff) / SR
    x = (np.sin(ph) + 0.35 * np.sin(2.01 * ph)) * np.exp(-t * 3.2) * np.clip(t / 0.02, 0, 1); return x / np.abs(x).max()


def build(armes):
    M = Mix(DUR); mus = musique('fin_melchisedech')
    # ---------------------------------------------------------- la musique : toute la piste, depuis la première image
    tt = np.arange(len(mus)) / SR
    g = np.ones(len(mus)); g *= 1 - 0.4 * np.exp(-((tt - (T['slam'] + 0.12)) ** 2) / (2 * 0.16 ** 2))      # elle s'efface un instant sous le livre qui claque
    M.add(0, mus * g[:, None], gain=1.5, fin=0.01)

    # ---------------------------------------------------------- 0 – 9 : le dernier bond, les fils
    M.add(0, grondement(9.0, 11), gain=0.22, fin=0.4, fout=1.5); M.add(0.2, son('murmure'), gain=0.2, rate=0.7, pan=0.4)
    for i in range(3):
        pan = -0.15 - 0.2 * i
        M.add(T['leap'] + 0.08 * i - 0.5, souffle(0.5, 260, 2200, 20 + i, pic=0.9), gain=0.22, pan=pan)          # ils se ramassent
        M.add(T['leap'] + 0.08 * i, souffle(0.6, 500, 3000, 23 + i), gain=0.32, pan=pan + 0.15)                     # ils bondissent
    M.add(2.42, son('paupiere'), gain=0.7, pan=-0.3); M.add(2.45, son('possession'), gain=0.45, pan=-0.2)        # l'œil du soleil noir s'ouvre
    M.add(2.5, echo(choc(1.6, 70, 30, 26, 0.2), 0.18, 3, 0.4), gain=0.5)
    for i, t in enumerate(TC):
        pan = 0.05 - 0.2 * i
        M.add(t - 0.1, souffle(0.2, 1500, 6500, 30 + i, pic=0.7), gain=0.35, pan=pan); M.add(t, corde(430 + 120 * i), gain=0.6, pan=pan)
        M.add(t, declic(3000 + 300 * i, 0.1, 33 + i), gain=0.4, pan=pan); M.add(t, son('coup_1'), gain=0.3, rate=1.6, pan=pan)
        M.add(t, choc(0.35, 140, 60, 36 + i, 0.5), gain=0.4, pan=pan)
    for k in range(armes):                                                                                           # les armes tombent
        t = TC[2 - k] + 0.7; pan = -0.4 + 0.25 * k
        M.add(t, declic(1700 + 500 * k, 0.16, 40 + k), gain=0.45, pan=pan); M.add(t, son('pare'), gain=0.22, rate=1.3 + 0.2 * k, pan=pan)
        M.add(t + 0.2, declic(2100 + 500 * k, 0.08, 42 + k), gain=0.22, pan=pan)
    for i, t in enumerate(T['drain']):                                                                               # chacun perd son chapeau et sa couleur
        pan = 0.05 - 0.2 * i
        M.add(t, vide(1.0, 660 - 70 * i, 140), gain=0.3, pan=pan); M.add(t, souffle(0.8, 2600, 300, 45 + i, pic=0.08), gain=0.25, pan=pan)
        M.add(t, corde(300 + 40 * i, 0.2), gain=0.25, pan=pan); M.add(t + 0.5, choc(0.18, 180, 90, 48 + i, 0.4), gain=0.2, pan=pan)
    M.add(7.55, son('paupiere'), gain=0.4, pan=-0.3)

    # ---------------------------------------------------------- 9 – 18 : rangés
    for i in range(3):
        pan = 0.05 - 0.2 * i
        t = T['cards'] + 0.375 * i                                                                                   # leurs cartes sortent de la page
        M.add(t, papier(0.3, 50 + i), gain=0.45, pan=pan); M.add(t, son('carte_pioche'), gain=0.5, rate=0.9 + 0.1 * i, pan=pan); M.add(t + 0.26, declic(760 + 80 * i, 0.07, 53 + i, metal=False), gain=0.3, pan=pan)
        t = T['low'][i]                                                                                              # on les y descend
        M.add(t, grincement(0.6, 210 - 20 * i, 120, 56 + i), gain=0.16, pan=pan)
        M.add(t + 0.6, son('carte_jouee'), gain=0.5, rate=0.85, pan=pan); M.add(t + 0.6, choc(0.3, 150, 60, 59 + i, 0.6), gain=0.42, pan=pan)
        M.add(t + 0.72, souffle(0.35, 900, 4200, 62 + i, pic=0.85), gain=0.22, pan=pan)                             # le fil remonte
        t = T['flip'][i]                                                                                             # on les retourne
        M.add(t, son('carte_defausse'), gain=0.5, rate=1.0 + 0.08 * i, pan=pan); M.add(t + 0.3, declic(900 + 90 * i, 0.06, 65 + i, metal=False), gain=0.26, pan=pan)
        t = T['take'][i]                                                                                             # il les ramasse
        M.add(t, souffle(0.5, 500, 2800, 68 + i, pic=0.8), gain=0.25, pan=pan + 0.2); M.add(t + 0.48, son('carte_prise'), gain=0.5, rate=1.0 + 0.1 * i, pan=0.2)
    M.add(13.0, son('paupiere'), gain=0.35, pan=-0.3)
    # Melchisédech sort de sa carte : elle rentre dans la page
    M.add(T['out'], son('possession'), gain=0.4, pan=0.3); M.add(T['out'] + 0.2, grincement(0.55, 130, 70, 71), gain=0.3, pan=0.3); M.add(T['out'] + 0.2, papier(0.5, 72), gain=0.35, pan=0.3)
    M.add(T['out'] + 0.75, choc(0.4, 110, 48, 73, 0.6), gain=0.5, pan=0.3); M.add(T['out'] + 0.95, choc(0.3, 95, 50, 74, 0.3), gain=0.35, pan=0.25)
    M.add(T['turn'], souffle(0.36, 400, 1800, 75, pic=0.5), gain=0.22, pan=0.1)

    # ---------------------------------------------------------- 18 – 27 : la table
    M.add(T['table'], papier(0.5, 80), gain=0.6, pan=0.3); M.add(T['table'], souffle(0.4, 240, 1500, 81, pic=0.9), gain=0.3, pan=0.3)
    M.add(T['table'] + 0.36, choc(0.4, 130, 55, 82, 0.7), gain=0.55, pan=0.3); M.add(T['table'] + 0.36, declic(620, 0.1, 83, metal=False), gain=0.4, pan=0.3)
    for j in range(2):
        t = T['table'] + 0.375 * (j + 1); pan = 0.1 + 0.15 * j
        M.add(t, papier(0.3, 84 + j), gain=0.4, pan=pan); M.add(t + 0.34, declic(700 + 90 * j, 0.07, 87 + j, metal=False), gain=0.34, pan=pan); M.add(t + 0.34, choc(0.2, 170, 80, 90 + j, 0.5), gain=0.25, pan=pan)
    tc = T['table'] + 1.125; M.add(tc, papier(0.3, 93), gain=0.4, pan=0.6); M.add(tc + 0.34, declic(520, 0.1, 94, metal=False), gain=0.4, pan=0.6); M.add(tc + 0.34, choc(0.3, 120, 55, 95, 0.5), gain=0.35, pan=0.6)   # la chaise haute
    # le soleil noir glisse le long de la page ; les anciens ouvrent leur œil
    n = int(3.3 * SR); e = np.sin(np.pi * np.arange(n) / n) ** 0.6; M.add(19.7, grincement(3.3, 60, 96, 96) * e, gain=0.2, pan=0.0)
    for j in range(2): M.add(T['go'] + 0.25 * j + 0.2, son('paupiere'), gain=0.3, rate=1.3 + 0.12 * j, pan=0.1 + 0.15 * j)
    # les trois cartes montent dans l'œil
    for j in range(3): M.add(T['give'] + 0.14 * j, souffle(0.5, 600, 3600, 97 + j, pic=0.9), gain=0.24, pan=0.4); M.add(T['give'] + 0.14 * j, son('carte_defausse'), gain=0.3, rate=1.3, pan=0.4)
    M.add(23.55, son('paupiere'), gain=0.6, pan=0.5); M.add(23.62, choc(0.5, 80, 40, 100, 0.2), gain=0.45, pan=0.5)
    # il s'assoit
    M.add(T['hop'], souffle(0.6, 300, 1800, 101, pic=0.5), gain=0.25, pan=0.3); M.add(T['sit'], choc(0.35, 120, 55, 102, 0.5), gain=0.45, pan=0.3); M.add(T['sit'] + 0.02, grincement(0.3, 180, 130, 103), gain=0.16, pan=0.3)
    # le pain glisse devant lui
    b = bande(bruit(0.7, 104), 300, 1800); b *= np.sin(np.pi * np.arange(len(b)) / len(b)); M.add(T['bread'], b / np.abs(b).max(), gain=0.2, pan=0.4)
    M.add(T['bread'] + 0.7, declic(560, 0.08, 105, metal=False), gain=0.35, pan=0.3); M.add(T['bread'] + 0.72, son('tasse'), gain=0.2, pan=0.3)
    # les fils se tendent : il se fige
    M.add(T['tug'] - 0.12, souffle(0.2, 1500, 6500, 106, pic=0.7), gain=0.4, pan=0.3)
    for j in range(3): M.add(T['tug'] + (0 if j == 2 else 0.05 + 0.04 * j), corde(300 + 90 * j, 0.5), gain=0.6, pan=0.4 - 0.2 * (2 - j))
    M.add(T['tug'], echo(choc(1.6, 100, 32, 107, 0.8), 0.14, 3, 0.4), gain=0.9); M.add(T['tug'], son('chaine'), gain=0.3, pan=0.3); M.add(T['tug'], declic(2600, 0.14, 108), gain=0.4, pan=0.3)
    M.add(T['tug'] + 0.55, vide(1.5, 520, 110), gain=0.36, pan=0.25); M.add(T['tug'] + 0.55, souffle(1.3, 2600, 260, 109, pic=0.06), gain=0.3, pan=0.25)
    M.add(T['tug'] + 0.85, son('paupiere'), gain=0.4, pan=0.25)

    # ---------------------------------------------------------- 27 – 36 : la caméra s'élève ; l'hôtel s'éteint
    M.add(T['crane'], souffle(4.2, 140, 900, 110, pic=0.5), gain=0.3); M.add(T['crane'], grondement(9.0, 111), gain=0.16, fin=2.0, fout=2.0)
    M.add(33.0, son('paupiere'), gain=0.3, pan=0.3)
    M.add(33.75, declic(640, 0.12, 112, metal=False), gain=0.4, pan=-0.5); M.add(33.78, declic(300, 0.2, 113, metal=False), gain=0.25, pan=-0.5)

    # ---------------------------------------------------------- 36 – 45 : les fils retombent ; le livre se referme
    M.add(T['drop'], souffle(0.9, 2400, 300, 114, pic=0.08), gain=0.25, pan=0.3); M.add(T['drop'] + 0.12, son('paupiere'), gain=0.5, pan=0.3)
    n = int(6.1 * SR); tt = T['close'] + np.arange(n) / SR
    e = np.interp(tt, [36.75, 38.0, 40.6, 42.3, 42.73, 42.77], [0, 0.2, 0.28, 0.4, 0.44, 0]); M.add(T['close'], grondement(6.1, 115) * e, gain=1.0)
    M.add(T['close'], grincement(1.5, 52, 92, 116), gain=0.5, pan=0.3); M.add(36.9, souffle(4.0, 140, 800, 117, pic=0.45), gain=0.26)
    for i, t in enumerate((36.92, 36.99)): M.add(t, papier(0.24, 118 + i), gain=0.2, pan=0.2 + 0.1 * i)
    M.add(37.1, souffle(0.44, 240, 1300, 120, pic=0.92), gain=0.3, pan=0.4)
    M.add(37.54, papier(0.34, 121), gain=0.55, pan=0.45); M.add(37.54, choc(0.32, 170, 70, 122, 0.7), gain=0.42, pan=0.45); M.add(37.54, declic(900, 0.08, 123, metal=False), gain=0.26, pan=0.45)   # le soleil noir bascule
    for i, (t0, t1) in enumerate(((37.05, 37.71), (37.32, 37.82), (37.49, 37.91), (37.63, 38.01), (37.75, 38.15), (37.86, 38.27))):                                                            # le ciel se tasse
        M.add(t0, papier(0.5, 124 + i), gain=0.26, pan=0.1 + 0.1 * i); M.add(t1, declic(640 + 70 * i, 0.05, 130 + i, metal=False), gain=0.15, pan=0.1 + 0.1 * i)
    for j, t in enumerate((37.8, 37.86, 37.92, 37.98, 38.04)):                                                                                                                                 # la table et les prêtres se couchent
        M.add(t, son('carte_pioche'), gain=0.3, rate=0.9 + 0.07 * j, pan=0.2 + 0.1 * j); M.add(t + 0.12, declic(1100 + 130 * j, 0.05, 136 + j, metal=False), gain=0.16, pan=0.2 + 0.1 * j)
    M.add(38.1, choc(0.3, 150, 60, 141, 0.6), gain=0.3, pan=0.35)
    for i, t in enumerate((38.57, 38.99)): M.add(t, papier(0.36, 142 + i), gain=0.22, pan=0.3 - 0.1 * i)
    M.add(40.2, grincement(2.5, 48, 118, 144), gain=0.36, pan=0.3)
    for i, t in enumerate((40.59, 41.14, 41.54, 41.78, 41.96)): M.add(t, papier(0.5, 145 + i), gain=0.3, pan=-0.05 - 0.08 * i); M.add(t + 0.26, declic(600 + 60 * i, 0.05, 150 + i, metal=False), gain=0.12, pan=-0.05 - 0.08 * i)
    M.add(41.85, papier(0.3, 155), gain=0.22, pan=-0.2); M.add(42.01, grincement(0.5, 150, 92, 156), gain=0.2, pan=-0.35); M.add(42.05, souffle(0.5, 300, 1500, 157, pic=0.9), gain=0.24, pan=-0.35); M.add(42.45, papier(0.3, 158), gain=0.34, pan=-0.35)
    M.add(41.3, souffle(1.45, 180, 2200, 159, pic=0.93), gain=0.5)
    # le livre claque
    M.add(T['slam'], echo(choc(2.8, 125, 27, 160, 1.0), 0.16, 4, 0.42), gain=1.3)
    M.add(T['slam'], son('marteau'), gain=0.8); M.add(T['slam'], son('gros_coup'), gain=0.85, rate=0.7); M.add(T['slam'], son('rempart'), gain=0.65)
    M.add(T['slam'], souffle(1.3, 2600, 260, 161, pic=0.06), gain=0.55); M.add(T['slam'] + 0.25, souffle(2.4, 900, 280, 162, pic=0.1), gain=0.16)
    # le fermoir
    M.add(T['clasp'], declic(1450, 0.3, 163), gain=0.7, pan=0.4); M.add(T['clasp'], son('armure'), gain=0.45, pan=0.4)

    # ---------------------------------------------------------- 45 – fin : la couverture ; l'œil est resté ouvert
    M.add(T['cover'], souffle(2.6, 500, 160, 164, pic=0.3), gain=0.2)
    M.add(46.5, son('paupiere'), gain=0.4)
    M.add(T['grey'], vide(3.2, 400, 70), gain=0.3); M.add(T['grey'], souffle(3.2, 2200, 200, 165, pic=0.05), gain=0.26)
    M.add(50.05, echo(choc(2.4, 62, 30, 166, 0.2), 0.2, 3, 0.4), gain=0.7); M.add(50.15, son('murmure'), gain=0.4, rate=0.8)
    M.add(T['blink'], son('paupiere'), gain=0.5); M.add(T['blink'] + 0.5, son('paupiere'), gain=0.3, rate=1.2)
    return M


if __name__ == '__main__':
    v = sys.argv[1] if len(sys.argv) > 1 else '1'
    for n in ([0, 1, 2] if v == 'tous' else [int(v)]): build(n).write('out/defaite_w%d.wav' % n)

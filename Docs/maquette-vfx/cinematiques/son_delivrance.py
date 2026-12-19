# Le son du film de la Délivrance (10,8 s) : au tribunal (ou au Jugement), le possédé est démasqué et délivré ; puis, la nuit,
# Melchisédech entre en secret dans n'importe lequel des quatre. Bruitages calés sur l'image (delivrance.js), pas de musique du jeu.
# Une piste par tablée et par démasqué : sa voix, sa place à table (le panoramique suit la caméra), les voix des trois autres.
#   python3 son_delivrance.py                       → la table de base, le Rat démasqué
#   python3 son_delivrance.py snake,toad,rat,owl owl → cette tablée, ce démasqué
#   python3 son_delivrance.py tous                  → les 60 (15 tablées × 4)
# Sortie : out/delivrance_<tablée>_<animal>.wav  (<tablée> : « serpent-crapaud-rat-hibou », <animal> : rat, owl…)
import sys, itertools
import numpy as np
from son import *
from son_fusion import glisse, bourdon, nappe, gloup, corde, MI, NOTE
from son_intro import voix, feutre, places, cle, TOUS, SX
from son_revelation import battement

T = dict(q=0.3, bal=0.55, urn=1.35, shake=2.2, out=2.45, ans=3.3, gavel=3.62, eye=3.85, pull=4.15, free=5.5, smoke=5.75, gulp=6.4, mad=6.6,
         night=7.05, shut=7.85, take=8.0, gone=8.75, open=8.95, dawn=9.05, wink=9.85, end=10.8)
CUT = [4.6, 5.0, 5.4]                       # les trois fils, coupés par les trois bulletins qui le nomment
DUR = T['end']
URN, QM, TALLY, MID = 1440, 1530, [1250, 1440, 1630], (SX[0] + SX[3]) / 2
NOTES = [0, 4, 7]                           # un, deux, trois : chaque bulletin compté a sa note ; il la rejoue quand il coupe son fil


def io2(x):
    x = min(max(x, 0.0), 1.0); return 2 * x * x if x < 0.5 else 1 - (-2 * x + 2) ** 2 / 2


def camera(t, ax):
    """la caméra du film (camAt de delivrance.js) : centre x et zoom"""
    KF = [(0, 960, 1), (3.72, 960, 1), (4.15, ax, 1.35), (6.45, ax, 1.35), (7.2, 738, 1.3), (9.05, 738, 1.3), (9.65, 960, 1)]
    for a, b in zip(KF, KF[1:]):
        if t < b[0]: e = io2((t - a[0]) / (b[0] - a[0])); return a[1] + (b[1] - a[1]) * e, float(np.exp(np.log(a[2]) + (np.log(b[2]) - np.log(a[2])) * e))
    return KF[-1][1:]


def pince(f, dur=0.5):
    """une corde pincée, ronde (le petit motif de la question)"""
    n = int(dur * SR); t = np.arange(n) / SR; ph = 2 * np.pi * f * t
    x = (np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph)) * np.exp(-t * 7) * np.minimum(1, t * 400); return x / np.abs(x).max()


def secousse(dur, seed=0, rate=17):
    """l'urne qu'on secoue : des bulletins et du bois qui cognent"""
    r = rng(seed); n = int(dur * SR); x = np.zeros(n); t = 0.0
    while t < dur - 0.06:
        c = declic(r.uniform(500, 1100), 0.05, int(r.integers(1, 10 ** 6)), metal=False) * r.uniform(0.4, 1.0)
        i = int(t * SR); m = min(len(c), n - i); x[i:i + m] += c[:m]; t += r.uniform(0.7, 1.3) / rate
    p = bande(bruit(dur, seed + 1), 1500, 6000); x += 0.35 * p / np.abs(p).max() * (0.6 + 0.4 * np.sin(2 * np.pi * rate * np.arange(n) / SR))
    return x / np.abs(x).max()


def toupie(dur, seed=0):
    """un bulletin lancé qui tourne comme une lame : un souffle battu, de plus en plus vite, qui monte"""
    x = souffle(dur, 700, 3200, seed, pic=0.85); n = len(x); t = np.arange(n) / n
    return x * (0.35 + 0.65 * np.abs(np.sin(np.pi * 9 * dur * t ** 1.5)))


def honte():
    """la fumée qui a honte : un petit « ouh… ouhhh » qui descend, deux fois"""
    a = glisse(NOTE(-2), NOTE(-7), 0.22, 0.8, (1, 0.3, 0.1), 0.04, 0.06); b = glisse(NOTE(-4), NOTE(-12), 0.38, 1.2, (1, 0.3, 0.1), 0.04, 0.14)
    x = np.concatenate([a, np.zeros(int(0.06 * SR)), b]); t = np.arange(len(x)) / SR; x = x * (1 + 0.18 * np.sin(2 * np.pi * 6.5 * t))
    br = bande(bruit(len(x) / SR, 77), 300, 1400); x = x + 0.25 * br / np.abs(br).max() * env(len(x), 0.05, 0.2)
    return x / np.abs(x).max()


def regard(monte=True):
    """un regard en coin (les yeux qui filent d'un côté)"""
    f0, f1 = (900, 1500) if monte else (1500, 900); return glisse(f0, f1, 0.07, 1.0, (1, 0.2), 0.005, 0.03)


def build(party, poss):
    seats = places(party); X = SX[seats.index(poss)]; ax = min(max(X + 100, 711), 1209)
    P = lambda x, t: float(np.clip((x - camera(t, ax)[0]) * camera(t, ax)[1] / 960, -1, 1) * 0.85)     # panoramique d'un point du décor à l'instant t
    pa = lambda t: P(X, t)                                                                                 # le démasqué
    eyex = lambda t: X + (MID - X) * io2((t - T['mad'] - 0.1) / (T['take'] - T['mad'] - 0.1))              # l'œil : au-dessus de lui, puis au-dessus de la table
    M = Mix(DUR)

    # ---------------------------------------------------------- le fond : le papier de la page, un souffle de salle ; la nuit l'étouffe
    n = int(DUR * SR); tt = np.arange(n) / SR; v = bande(bruit(DUR, 600), 180, 1300)
    M.add(0, v / np.abs(v).max() * np.interp(tt, [0, 0.4, 7.0, 7.35, 9.05, 9.5, DUR], [0, 1, 1, 0.35, 0.35, 1, 0.8]), gain=0.035)
    k = son('tribunal')[:int(0.34 * SR)]; M.add(0.04, k * np.linspace(1, 0, len(k)) ** 0.5, gain=0.4, pan=0.15)               # un coup sourd : la séance

    # ---------------------------------------------------------- 0,3 : la question (un œil, un « ? ») ; une horloge pendant qu'on vote
    t = T['q']; pq = P(QM, t)
    M.add(t, declic(NOTE(24), 0.08, 601, metal=False), gain=0.12, pan=pq)
    M.add(t + 0.06, pince(NOTE(0)), gain=0.24, pan=pq); M.add(t + 0.22, pince(NOTE(6)), gain=0.26, pan=pq)
    for tk in (0.62, 1.74): M.add(tk, son('tictac'), gain=0.5, pan=-0.25)
    for k, nt in enumerate([-12, -9, -7, -9, -12, -5, -7, -9, -12, -13]):                                         # une basse pincée qui marche à pas de loup : on délibère
        M.add(0.62 + 0.28 * k, pince(NOTE(nt), 0.35), gain=0.16 if k % 2 == 0 else 0.11, pan=-0.15)

    # ---------------------------------------------------------- 0,55 : chacun écrit un nom dans sa bulle ; 1,35 : les bulletins volent dans l'urne
    for i, h in enumerate(seats):
        t = T['bal'] + i * 0.12; p = P(SX[i], t)
        M.add(t, papier(0.12, 610 + i), gain=0.12, pan=p); M.add(t + 0.02, declic(NOTE(19) * (1 + 0.06 * i), 0.06, 614 + i, metal=False), gain=0.1, pan=p)
        M.add(t + 0.1, feutre(0.22, 620 + i), gain=0.11, pan=p)
        t0 = T['urn'] + i * 0.14; land = t0 + 0.36
        M.add(t0 + 0.03, souffle(0.3, 700, 2400, 630 + i, pic=0.6), gain=0.12, pan=(P(SX[i], t0) + P(URN, t0)) / 2)
        M.add(land, son('vote'), gain=0.42, rate=1 + 0.05 * i, pan=P(URN, land)); M.add(land, choc(0.16, 230, 120, 634 + i, 0.6), gain=0.12, pan=P(URN, land))

    # ---------------------------------------------------------- 2,2 : l'urne tremble ; 2,45 : elle recrache trois fois le même nom, et le sien s'envole
    t = T['shake']; d = T['out'] + 0.75 - t; s = secousse(d, 640); e = np.interp(np.arange(len(s)) / SR, [0, 0.08, d - 0.2, d], [0, 1, 1, 0])
    M.add(t, s * e, gain=0.26, pan=P(URN, t)); M.add(t, grondement(d, 641) * e[:int(d * SR)], gain=0.16, pan=P(URN, t))
    for j in range(4):
        t = T['out'] + j * 0.2; pu = P(URN, t)
        M.add(t, souffle(0.14, 2500, 900, 650 + j, pic=0.15), gain=0.2, pan=pu); M.add(t + 0.01, papier(0.16, 654 + j), gain=0.18, pan=pu)
        if j < 3:
            pt = P(TALLY[j], t + 0.28); M.add(t + 0.28, pince(NOTE(NOTES[j]) * 2, 0.6), gain=0.24, pan=pt); M.add(t + 0.28, papier(0.08, 658 + j), gain=0.1, pan=pt)
        else:
            M.add(t + 0.02, glisse(NOTE(19), NOTE(-2), 0.45, 0.7, (1, 0.15), 0.01, 0.1), gain=0.07, pan=0.7)        # le sien (il en a nommé un autre) : un sifflet qui retombe
            M.add(t + 0.42, papier(0.3, 661), gain=0.15, pan=0.85)                                                     # froissé, derrière la page

    # ---------------------------------------------------------- 3,3 : le « ? » se retourne : c'est son portrait
    t = T['ans']; pq = P(QM, t)
    M.add(t, papier(0.2, 670), gain=0.2, pan=pq); M.add(t + 0.12, declic(NOTE(24), 0.08, 671, metal=False), gain=0.12, pan=pq)
    M.add(t + 0.02, son('accuse'), gain=0.42, pan=pq)

    # ---------------------------------------------------------- 3,62 : le marteau tombe ; il rougit, ses cornes percent ; les autres sursautent
    t = T['gavel']
    M.add(t - 0.55, souffle(0.42, 300, 1200, 680, pic=0.8), gain=0.14, pan=0.55)                                      # le marteau se lève…
    M.add(t - 0.15, souffle(0.17, 1200, 4800, 681, pic=0.9), gain=0.34, pan=0.45)                                     # … et s'abat
    M.duck(t - 0.03, depth=0.85, a=0.02, hold=0.01, r=0.01)
    M.add(t, son('marteau'), gain=0.9, pan=0.42); M.add(t, echo(choc(1.3, 120, 36, 682, 1.0), 0.13, 3, 0.4), gain=0.75)
    b = bande(bruit(0.4, 683), 1500, 8000) * np.exp(-np.arange(int(0.4 * SR)) / SR * 12); M.add(t, b / np.abs(b).max(), gain=0.28, pan=0.42)
    for k, dd in enumerate((0.2, 0.39)): M.add(t + dd, choc(0.12, 320, 160, 684 + k, 0.7), gain=0.13 / (k + 1), pan=0.42)   # il rebondit
    M.add(t + 0.06, declic(NOTE(24) * 2, 0.1, 686), gain=0.1, pan=P(QM, t)); M.add(t + 0.06, cloche(NOTE(19) * 2, 0.8, (1, 2.0, 3.01), (1, 0.4, 0.15)), gain=0.08, pan=P(QM, t))   # « c'était lui »
    pp = pa(t + 0.05)
    M.add(t + 0.02, son('possession'), gain=0.42, pan=pp)
    for k in (0, 1): M.add(t + 0.06 + 0.05 * k, glisse(NOTE(3) * (1 + 0.5 * k), NOTE(15) * (1 + 0.5 * k), 0.28, 0.7), gain=0.08, pan=pp - 0.1 + 0.2 * k)   # les cornes
    for i, h in enumerate(seats):
        if h != poss: M.add(t + 0.05 + 0.03 * i, papier(0.15, 690 + i), gain=0.09, pan=P(SX[i], t))
    M.add(3.68, souffle(0.6, 200, 900, 695, pic=0.85), gain=0.12, pan=pa(3.95))                                       # la caméra s'approche
    dd = CUT[2] + 0.1 - t; n = int(dd * SR); tt = np.arange(n) / SR
    M.add(t + 0.05, bourdon(dd, MI / 8, 696) * np.interp(tt, [0, 0.3, dd - 0.12, dd], [0, 1, 1, 0]), gain=0.13)

    # ---------------------------------------------------------- 3,85 : l'œil de Melchisédech s'ouvre au-dessus de lui ; trois fils le tiennent ; 4,15 : il est soulevé
    t = T['eye']; pe = pa(t)
    M.add(t - 0.05, son('murmure'), gain=0.4, pan=pe); M.add(t, son('paupiere'), gain=0.55, pan=pe); M.add(t + 0.05, son('presage'), gain=0.3, pan=pe)
    M.add(t + 0.03, cloche(NOTE(-12) * 2, 1.5, (1, 2.0, 3.01, 4.2), (1, 0.4, 0.2, 0.1)), gain=0.18, pan=pe)
    for j in range(3): M.add(t + 0.3 + j * 0.06, corde(300 + 60 * j, 0.3), gain=0.17, pan=pe)                         # les fils se tendent
    t = T['pull']; pp = pa(t + 0.1)
    M.add(t, grincement(0.45, 200, 300, 700), gain=0.15, pan=pp)
    vx = voix(poss, 3); M.add(t + 0.12, vx, gain=0.32, rate=0.62, pan=pp); M.add(t + 0.13, echo(vx, 0.09, 3, 0.4), gain=0.12, rate=0.5, pan=pp)   # sa voix, devenue démon
    gr = bande(bruit(0.45, 701), 70, 420) * env(int(0.45 * SR), 0.05, 0.2) * (0.6 + 0.4 * np.sin(2 * np.pi * 23 * np.arange(int(0.45 * SR)) / SR))
    M.add(t + 0.1, gr / np.abs(gr).max(), gain=0.26, pan=pp)
    M.add(4.42, battement(0.8, 1), gain=0.5, pan=pp)

    # ---------------------------------------------------------- 4,18 – 5,4 : les trois bulletins partent comme des lames et coupent les fils, un par un
    for j, tc in enumerate(CUT):
        t0 = tc - 0.42; pc = pa(tc)
        M.add(t0, toupie(0.44, 710 + j), gain=0.22, pan=(P(TALLY[j], t0) + pc) / 2)
        M.add(tc - 0.1, souffle(0.2, 1500, 6500, 46 + j, pic=0.7), gain=0.36, pan=pc); M.add(tc, declic(3300 + 300 * j, 0.1, 47 + j), gain=0.45, pan=pc)
        M.add(tc, corde(480 + 110 * j), gain=0.45, pan=pc); M.add(tc, son('coup_1'), gain=0.28, rate=1.7, pan=pc)
        M.add(tc + 0.02, pince(NOTE(NOTES[j]) * 4, 0.7), gain=0.16, pan=pc)                                           # la note de son bulletin, plus haut
        M.add(tc + 0.05, glisse(NOTE(12) * 2, NOTE(24) * 2, 0.2, 1.0, (1, 0.2)), gain=0.05, pan=pc)                   # le bout du fil remonte
        M.add(tc + 0.3, souffle(0.6, 2000, 6000, 715 + j, pic=0.1), gain=0.09, pan=-0.6)                               # la lame file à gauche

    # ---------------------------------------------------------- 5,4 : il retombe ; 5,5 : délivré ; les cornes sautent ; il a la tête qui tourne
    t = CUT[2]; pp = pa(t)
    M.add(t + 0.12, choc(0.5, 120, 50, 720, 0.5), gain=0.45, pan=pp); M.add(t + 0.12, papier(0.2, 721), gain=0.15, pan=pp)
    t = T['free']
    M.add(t + 0.02, son('soin'), gain=0.42, pan=pp)
    for i, k in enumerate([0, 4, 7, 12]): M.add(t + 0.04 + 0.07 * i, cloche(NOTE(k) * 2, 1.0, (1, 2.0, 3.01), (1, 0.35, 0.12)), gain=0.07, pan=pp - 0.15 + 0.1 * i)
    for k in (0, 1):
        tk = t + 0.06 * k; s_ = 1 if k else -1
        M.add(tk, gloup(700 + 120 * k, 0.07), gain=0.16, pan=pp + 0.15 * s_); M.add(tk, souffle(0.3, 800, 2600, 722 + k, pic=0.3), gain=0.1, pan=pp + 0.3 * s_)
        M.add(tk + 0.75, declic(820, 0.16, 724 + k, metal=False), gain=0.36, pan=pa(tk + 0.75) + 0.15 * s_)              # elles retombent (comme à la fin du jeu)
        M.add(tk + 0.75, choc(0.2, 150, 70, 726 + k, 0.6), gain=0.2, pan=pa(tk + 0.75) + 0.15 * s_)
    M.add(t + 0.05, son('etourdi'), gain=0.3, pan=pp)

    # ---------------------------------------------------------- 5,75 : la fumée honteuse lui sort de la bouche ; 6,4 : l'œil l'avale
    t = T['smoke']; ps = pa(t)
    M.add(t, souffle(0.65, 300, 900, 730, pic=0.3), gain=0.12, pan=ps); M.add(t + 0.05, honte(), gain=0.11, pan=ps)
    t = T['gulp']; pe = P(eyex(t), t)
    M.add(t - 0.02, gloup(150, 0.2), gain=0.3, pan=pe); M.add(t + 0.09, gloup(105, 0.25), gain=0.22, pan=pe); M.add(t, choc(0.3, 80, 40, 731, 0.2), gain=0.2, pan=pe)

    # ---------------------------------------------------------- 5,6 – 7,2 : on se réjouit (les trois autres, puis lui, debout)
    others = [(i, h) for i, h in enumerate(seats) if h != poss]
    for k, (i, h) in enumerate(others):
        for r, (tk, g) in enumerate(((T['free'] + 0.14 + 0.11 * k, 0.3), (T['free'] + 0.75 + 0.13 * k, 0.22), (T['mad'] + 0.25 + 0.15 * k, 0.12))):
            M.add(tk, voix(h, 40 + 3 * k + r), gain=g, rate=1.12 + 0.04 * r, pan=P(SX[i], tk))
    t = T['free'] + 0.8; M.add(t, voix(poss, 50), gain=0.28, rate=1.15, pan=pa(t)); M.add(t + 0.02, son('heros_releve'), gain=0.26, pan=pa(t))

    # ---------------------------------------------------------- 6,6 : mais l'œil se fâche ; il cherche
    t = T['mad']; pe = P(eyex(t), t)
    M.duck(t - 0.02, depth=0.55, a=0.03, hold=0.08, r=0.35)
    for m, w in [(0.5, 1.0), (1, 0.8), (2, 0.4)]: M.add(t, cloche(NOTE(1) * m, 1.4, (1, 2.0, 3.01, 4.2), (1, 0.5, 0.3, 0.12)), gain=0.2 * w, pan=pe)   # un glas faux
    M.add(t - 0.02, son('presage'), gain=0.4, pan=pe); M.add(t + 0.05, son('murmure'), gain=0.34, rate=0.85, pan=pe)
    for k, tk in enumerate((t + 0.12, t + 0.34)): M.add(tk, glisse(NOTE(5) * (1.2 if k else 1), NOTE(-3), 0.12, 0.8, (1, 0.3)), gain=0.06, pan=pe + (0.2 if k else -0.2))

    # ---------------------------------------------------------- 7,05 : la nuit tombe ; on voit leurs yeux ; 7,85 : tous les ferment
    t = T['night']; d = T['dawn'] + 0.45 - t; n = int(d * SR); tt = np.arange(n) / SR
    M.add(t, glisse(NOTE(-12), NOTE(-24), 0.6, 1.5, (1, 0.5, 0.25), 0.02, 0.3), gain=0.2); M.add(t, souffle(0.7, 2200, 260, 740, pic=0.1), gain=0.2)
    M.add(t + 0.05, bourdon(d, MI / 8, 741) * np.interp(tt, [0, 0.4, d - 0.5, d], [0, 1, 0.9, 0]), gain=0.13)
    M.add(t + 0.1, nappe(d, [NOTE(0), NOTE(3), NOTE(7)], 4.0, 742) * np.interp(tt, [0, 0.6, d - 0.6, d], [0, 1, 0.8, 0]), gain=0.035, pan=0.2)
    g = son('grillons'); g = np.concatenate([g, g])[:int(2.0 * SR)]; M.add(t + 0.25, g * np.interp(np.arange(len(g)) / SR, [0, 0.4, 1.55, 2.0], [0, 1, 1, 0]), gain=0.09, pan=-0.3)
    t = T['shut']
    M.add(t, son('paupiere'), gain=0.45, pan=P(MID, t))
    for i in range(4): M.add(t + 0.012 * i, declic(NOTE(12) * (1 + 0.1 * i), 0.05, 750 + i, metal=False), gain=0.05, pan=P(SX[i], t))

    # ---------------------------------------------------------- 8,0 : un fil descend sur l'un d'eux, n'importe lequel ; l'ombre change de visage ; 8,75 : c'est fait
    t = T['take']; pm = P(MID, t)
    M.add(t - 0.2, glisse(NOTE(12), NOTE(-5), 0.4, 1.2, (1, 0.25)), gain=0.06, pan=pm); M.add(t - 0.15, grincement(0.5, 260, 180, 760), gain=0.12, pan=pm)
    M.add(t - 0.05, son('possession'), gain=0.32, rate=0.85, pan=pm); M.add(t + 0.05, son('murmure'), gain=0.38, rate=0.9, pan=pm)
    for k in range(5): M.add(t + k / 6, declic([1400, 1100][k % 2], 0.04, 761 + k, metal=False), gain=0.08, pan=pm + (k % 2 - 0.5) * 0.3)
    M.add(t + 0.02, battement(0.9, 3), gain=0.5, pan=pm); M.add(t + 0.6, battement(1.0, 4), gain=0.5, pan=pm)
    t = T['gone']; M.add(t - 0.1, souffle(0.5, 1800, 300, 770, pic=0.2), gain=0.18, pan=pm); M.add(t + 0.05, choc(0.6, 70, 36, 771, 0.2), gain=0.26, pan=pm)

    # ---------------------------------------------------------- 8,95 : les yeux se rouvrent ; 9,05 : l'aube ; chacun regarde les autres de travers ; le « ? » revient
    t = T['open']; M.add(t, son('paupiere'), gain=0.32, rate=1.1, pan=P(MID, t))
    t = T['dawn']
    for k, (tk, f) in enumerate(((t + 0.15, 3300), (t + 0.42, 2900), (t + 0.9, 3500))): M.add(tk, oiseau(780 + k, f), gain=0.09, pan=0.6 - 0.4 * k)
    n = int(1.6 * SR); M.add(t, nappe(1.6, [NOTE(12), NOTE(16), NOTE(19)], 3.0, 783) * np.interp(np.arange(n) / SR, [0, 0.4, 1.0, 1.6], [0, 1, 0.6, 0]), gain=0.035)
    for i in range(4):
        for k in range(6):
            tk = t + (k * np.pi - 1.9 * i) / 4.2
            if t + 0.05 <= tk < DUR - 0.4: M.add(tk, regard(k % 2 == 0), gain=0.07, pan=P(SX[i], tk))
    t = T['dawn'] + 0.3; pq = P(QM, t)
    M.add(t, papier(0.2, 800), gain=0.16, pan=pq); M.add(t + 0.12, pince(NOTE(0)), gain=0.2, pan=pq); M.add(t + 0.28, pince(NOTE(6)), gain=0.22, pan=pq)

    # ---------------------------------------------------------- 9,85 : l'œil fait un clin d'œil et se ferme ; le noir
    t = T['wink']; pe = P(MID, t)
    M.add(t, gloup(150, 0.16), gain=0.16, pan=pe); M.add(t + 0.04, declic(NOTE(24) * 2, 0.1, 810), gain=0.08, pan=pe)
    M.add(t + 0.1, battement(0.9, 5), gain=0.45)
    M.add(t + 0.45, cloche(NOTE(-12) * 2, 1.6, (1, 2.0, 3.01, 4.2), (1, 0.4, 0.2, 0.1)), gain=0.16, pan=pe)
    return M


def ecrire(party, poss, voir=False):
    M = build(party, poss)
    n = len(M.buf); tt = np.arange(n) / SR; M.buf *= np.clip((DUR - 0.02 - tt) / 0.4, 0, 1)[:, None]
    sortie = 'out/delivrance_%s_%s.wav' % (cle(party), poss); M.write(sortie, niveau=0.8)
    if voir:
        b = M.buf[:int(DUR * SR)].mean(1); e = [np.sqrt((b[int(i * 0.5 * SR):int((i + 1) * 0.5 * SR)] ** 2).mean()) for i in range(int(DUR / 0.5))]
        print(poss, 'rms', '%.3f' % np.sqrt((b ** 2).mean()), 'pic', '%.2f' % np.abs(M.buf).max(), '|', ' '.join('%.2f' % v for v in e))
    return sortie


if __name__ == '__main__':
    import os
    os.makedirs('out', exist_ok=True)
    a = sys.argv[1:]
    if a and a[0] == 'tous':
        for p in itertools.combinations(TOUS, 4):
            for h in p: ecrire(list(p), h)
        sys.exit(0)
    party = [h for h in a[0].split(',') if h in TOUS] if a else ['snake', 'toad', 'rat', 'owl']
    if len(set(party)) != 4: sys.exit('une tablée, ce sont quatre héros différents parmi : ' + ', '.join(TOUS))
    qui = a[1] if len(a) > 1 else ('rat' if 'rat' in party else party[0])
    for h in (party if qui == 'tous' else [qui]): ecrire(party, h, voir=True)

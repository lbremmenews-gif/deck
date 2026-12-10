# Le son du film de fusion (11 s) : bruitages seuls, calés sur l'image. Le jeu lance la musique du combat final après le film.
# Tout est accordé en mi mineur, le ton de la ritournelle de la possession (jingle_possession) : elle revient deux fois,
# pour monter jusqu'à l'arrachement, puis jusqu'au choc.
#   python3 son_fusion.py   → out/fusion.wav
import numpy as np
from son import *

T = dict(eye=0.7, pick=2.36, strs=[2.52, 2.64, 2.76], rip=3.7, hang=4.75, drop=5.2, gulp=5.5, dive=5.84, arm=6.08, head=6.42, horn=6.74, crown=7.04, ecl=7.3, boom=8.65, end=11.0)
LOOK = [[1.00, 3], [1.10, 2], [1.20, 1], [1.30, 0], [1.42, 1], [1.55, 2], [1.70, 3], [1.88, 2], [2.12, 1]]
DUR = 11.0
MI = 329.63                                              # mi3 du piano (mi4 anglo-saxon)
NOTE = lambda demi: MI * 2 ** (demi / 12)                # demi-tons au-dessus de ce mi
CARTE = [NOTE(7), NOTE(12), NOTE(15), NOTE(19)]          # la note de chaque carte, de gauche à droite : si, mi, sol, si. Le possédé (2e) est la tonique.
PAN = [-0.55, -0.3, -0.05, 0.2]                          # où sont les cartes ; Melchisédech est à droite (0,45)
JCUT = 3.36                                              # la ritournelle se coupe net à 3,36 s


def corde(f=520, dur=0.3):
    """un fil qui claque"""
    n = int(dur * SR); t = np.arange(n) / SR; ff = f * (0.55 + 0.45 * np.exp(-t * 30)); ph = 2 * np.pi * np.cumsum(ff) / SR
    x = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.3 * np.sin(3 * ph)) * np.exp(-t * 16); return x / np.abs(x).max()


def glisse(f0, f1, dur, forme=1.0, harm=(1, 0.35, 0.12), a=0.01, r=0.08):
    """un son qui glisse de f0 à f1 (sifflet, pousse)"""
    n = int(dur * SR); t = np.arange(n) / n; f = f0 * (f1 / f0) ** (t ** forme); ph = 2 * np.pi * np.cumsum(f) / SR
    x = sum(w * np.sin(ph * (i + 1)) for i, w in enumerate(harm)) * env(n, a, r); return x / (np.abs(x).max() + 1e-9)


def gloup(f=150, dur=0.2):
    """une déglutition : la note plonge puis remonte d'un coup"""
    n = int(dur * SR); t = np.arange(n) / n; f = f * np.where(t < 0.38, 1 - 0.42 * (t / 0.38), 0.58 + 1.75 * (np.maximum(0, t - 0.38) / 0.62) ** 1.6); ph = 2 * np.pi * np.cumsum(f) / SR
    x = (np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph)) * np.sin(np.pi * np.minimum(1, t * 1.05)) ** 0.7; return x / np.abs(x).max()


def bourdon(dur, f=MI / 8, seed=1):
    """un bourdon grave qui bat : la tonique, son octave, sa quinte"""
    n = int(dur * SR); t = np.arange(n) / SR; x = np.zeros(n)
    for k, (m, w) in enumerate([(1, 1.0), (1.004, 0.7), (2, 0.6), (2.003, 0.4), (3, 0.28), (4.002, 0.14)]): x += w * np.sin(2 * np.pi * f * m * t + k * 1.3)
    x *= 0.82 + 0.18 * np.sin(2 * np.pi * 0.45 * t + 0.6); return x / np.abs(x).max()


def cuivre(dur, f=MI / 8, plie=1.0):
    """le grand cuivre du choc : des dents de scie graves, filtrées, qui s'ouvrent puis se referment"""
    n = int(dur * SR); t = np.arange(n) / SR; x = np.zeros(n); bend = 1 + 0.06 * plie * np.exp(-t * 9)
    for m, w, d in [(1, 1.0, 0), (1.006, 0.8, 0.4), (2, 0.7, 1.1), (1.994, 0.5, 2.0), (3, 0.3, 0.7), (4.01, 0.2, 1.7)]:
        ph = np.cumsum(f * m * bend) / SR + d; x += w * (2 * (ph % 1) - 1)
    # le filtre : deux bandes mélangées, l'aiguë seulement au début
    lo = bande(x, 28, 260, 0.4); hi = bande(x, 200, 1500, 0.4); k = np.exp(-t * 2.2)
    y = lo * (0.9 + 0.1 * k) + hi * k * 0.9; y *= np.minimum(1, t / 0.025) * np.exp(-t * 1.25); return y / np.abs(y).max()


def nappe(dur, notes, trem=5.5, seed=3):
    """une nappe aiguë et froide : quelques sinus serrés qui tremblent"""
    n = int(dur * SR); t = np.arange(n) / SR; r = rng(seed); x = np.zeros(n)
    for f in notes:
        for d in (-0.4, 0, 0.5): x += np.sin(2 * np.pi * (f + d * f * 0.003) * t + r.uniform(0, 6.28)) * (0.75 + 0.25 * np.sin(2 * np.pi * trem * r.uniform(0.8, 1.2) * t + r.uniform(0, 6.28)))
    return x / np.abs(x).max()


def braises(dur, seed=5, dens=26):
    """des braises : de tout petits craquements au hasard"""
    N = int(dur * SR); x = np.zeros(N); r = rng(seed)
    for i in range(int(dur * dens)):
        t0 = r.uniform(0, dur - 0.05); c = declic(r.uniform(2400, 6500), 0.03, int(seed * 100 + i), metal=False) * r.uniform(0.2, 1) ** 2; i0 = int(t0 * SR); x[i0:i0 + len(c)] += c[:N - i0]
    return x / (np.abs(x).max() + 1e-9)


def build():
    M = Mix(DUR); jing = musique('jingle_possession'); r = rng(7)

    # ---------------------------------------------------------- 0 – 0,7 : le Paradis, calme ; puis l'œil s'ouvre
    n = int(0.9 * SR); calm = nappe(0.9, [NOTE(12) * 2, NOTE(19) * 2], 3.0, 11) * env(n, 0.3, 0.12)
    M.add(0.0, calm, gain=0.05); v = bande(bruit(1.0, 12), 300, 1600) * env(int(1.0 * SR), 0.3, 0.3); M.add(0.0, v / np.abs(v).max(), gain=0.035)
    # la ritournelle de la possession monte dès le début et se coupe net à l'arrachement (sa queue de clochettes reste)
    M.add(T['rip'] - JCUT, jing, gain=0.62, fin=0.3)
    # le bourdon : il s'installe quand l'œil s'ouvre
    n = int(3.05 * SR); tt = 0.68 + np.arange(n) / SR
    M.add(0.68, bourdon(3.05) * np.interp(tt, [0.68, 0.72, 2.3, 3.6, 3.7, 3.73], [0, 0.5, 0.6, 1.0, 1.0, 0]), gain=0.12)
    M.add(T['eye'] - 0.14, son('murmure'), gain=0.6, pan=0.45); M.add(T['eye'], choc(0.9, 80, 38, 13, 0.3), gain=0.5, pan=0.3)
    M.add(T['eye'] + 0.02, declic(NOTE(12) * 4, 0.3, 14), gain=0.12, pan=0.45)
    for i in range(4): M.add(T['eye'] + 0.05 + 0.025 * i, papier(0.16, 15 + i), gain=0.11, pan=PAN[i])            # les cartes sursautent

    # ---------------------------------------------------------- 1,0 – 2,36 : la roulette. Une note par carte ; elle ralentit et s'arrête sur la tonique
    for i, (t, k) in enumerate(LOOK):
        g = 0.13 + 0.011 * i
        M.add(t, cloche(CARTE[k], 0.55, (1, 2.0, 3.01, 4.1), (1, 0.4, 0.18, 0.06)), gain=g, pan=PAN[k]); M.add(t, declic(2100, 0.05, 20 + i, metal=False), gain=0.22, pan=PAN[k])
        M.add(t - 0.035, souffle(0.09, 1800, 4200, 30 + i, pic=0.7), gain=0.07, pan=PAN[k])
    # il a choisi
    t = T['pick']
    for m, w in [(0.5, 1.0), (1, 0.8), (2, 0.45)]: M.add(t, cloche(CARTE[1] * m, 1.6, (1, 2.0, 3.01, 4.2), (1, 0.5, 0.3, 0.12)), gain=0.3 * w, pan=PAN[1])
    M.add(t - 0.02, son('presage'), gain=0.5, pan=PAN[1]); M.add(t, choc(0.9, 110, 41, 40, 0.7), gain=0.62, pan=-0.1); M.add(t, son('coup_ange'), gain=0.3, rate=0.8, pan=PAN[1])

    # ---------------------------------------------------------- 2,52 – 3,7 : trois fils ; la carte rougit, des cornes lui poussent, les fils se tendent
    for j, ts in enumerate(T['strs']):
        M.add(ts - 0.01, souffle(0.11, 1200, 5200, 50 + j, pic=0.75), gain=0.3, pan=0.3 - 0.3 * j)                # le fil part de l'œil…
        M.add(ts + 0.09, corde(NOTE([-5, 0, 3][j]), 0.34), gain=0.5, pan=PAN[1]); M.add(ts + 0.09, son('coup_1'), gain=0.34, rate=1.5 + 0.12 * j, pan=PAN[1])   # … et se plante
        M.add(ts + 0.09, declic(3000 + 350 * j, 0.08, 53 + j), gain=0.24, pan=PAN[1])
    n = int(0.95 * SR); tt = np.arange(n) / n; M.add(2.78, grondement(0.95, 56) * tt ** 1.6, gain=0.5)
    for k in (0, 1): M.add(2.96 + 0.05 * k, glisse(NOTE(3) * (1 + 0.5 * k), NOTE(15) * (1 + 0.5 * k), 0.26, 0.7), gain=0.085, pan=PAN[1] - 0.15 + 0.3 * k)        # les cornes poussent
    M.add(3.3, grincement(0.42, 250, 420, 57), gain=0.2, pan=-0.1); M.add(3.34, grincement(0.38, 330, 560, 58), gain=0.13, pan=0.1)              # les fils se tendent
    M.add(T['rip'] - 1.03, son('possession'), gain=0.42, pan=0.0)

    # ---------------------------------------------------------- 3,7 : l'œil jaillit de sa carte et arrache le héros de la sienne
    t = T['rip']
    M.add(t, son('armure_brisee'), gain=0.8, rate=0.9, pan=PAN[1]); M.add(t, son('gros_coup'), gain=0.8, pan=-0.15); M.add(t, echo(choc(1.3, 105, 36, 60, 1.0), 0.12, 3, 0.38), gain=0.9)
    b = bande(bruit(0.5, 61), 1400, 9000) * np.exp(-np.arange(int(0.5 * SR)) / SR * 9); M.add(t, b / np.abs(b).max(), gain=0.5, pan=PAN[1])     # le papier se déchire
    M.add(t + 0.02, papier(0.5, 62), gain=0.4, pan=PAN[1]); M.add(t + 0.2, papier(0.4, 63), gain=0.22, pan=PAN[1] - 0.15)
    M.add(t + 0.01, souffle(0.6, 300, 2600, 64, pic=0.35), gain=0.4, pan=-0.2)                                   # il file dans les airs…
    M.add(t + 0.3, souffle(0.75, 500, 1800, 65, pic=0.5), gain=0.22, pan=0.15)
    M.add(t + 0.42, pas(8, 0.5, 66, 430), gain=0.16, pan=0.0)                                                    # … et se débat
    M.add(t + 0.7, choc(0.13, 230, 110, 67, 0.5), gain=0.2, pan=PAN[1] - 0.1)                                    # son chapeau retombe au pied de sa carte
    # la nappe froide, tant que l'œil tient son pantin
    n = int(2.6 * SR); tt = 3.72 + np.arange(n) / SR
    M.add(3.72, nappe(2.6, [NOTE(24), NOTE(25), NOTE(31)], 6.0, 68) * np.interp(tt, [3.72, 4.3, 5.5, 5.84, 6.3], [0, 1, 1, 0.5, 0]), gain=0.035, pan=0.3)
    n = int(2.4 * SR); tt = 3.72 + np.arange(n) / SR; M.add(3.72, bourdon(2.4, MI / 4, 2) * np.interp(tt, [3.72, 4.2, 5.4, 6.1], [0, 0.5, 0.6, 0]), gain=0.1)

    # ---------------------------------------------------------- 4,75 – 5,84 : pendu au-dessus du col, descendu au bout des fils, avalé ; l'œil plonge à son tour
    M.add(T['hang'] - 0.02, grincement(0.5, 260, 340, 70), gain=0.15, pan=0.4); M.add(T['hang'] + 0.27, grincement(0.4, 320, 250, 71), gain=0.11, pan=0.4)
    for i in range(10):                                                                                          # le treuil : dix crans, de plus en plus graves
        k = i / 9; M.add(T['drop'] + 0.005 + 0.285 * k ** 0.9, declic(1700 * (1 - 0.55 * k), 0.05, 72 + i, metal=False), gain=0.26, pan=0.42)
    M.add(T['drop'], glisse(NOTE(19), NOTE(0), 0.3, 1.2), gain=0.1, pan=0.42)
    t = T['gulp']
    M.add(t - 0.02, gloup(190, 0.22), gain=0.32, pan=0.42); M.add(t, choc(0.5, 95, 44, 83, 0.25), gain=0.28, pan=0.4); M.add(t + 0.03, souffle(0.3, 200, 700, 84, pic=0.3), gain=0.22, pan=0.42)
    M.add(T['dive'] - 0.2, souffle(0.24, 3200, 500, 85, pic=0.8), gain=0.32, pan=0.42)
    t = T['dive']
    M.add(t - 0.02, gloup(265, 0.18), gain=0.28, pan=0.42); M.add(t, choc(0.4, 120, 55, 86, 0.3), gain=0.24, pan=0.4); M.add(t + 0.02, declic(NOTE(24), 0.2, 87), gain=0.1, pan=0.42)

    # ---------------------------------------------------------- 6,08 – 7,04 : morceau par morceau. Quatre coups qui montent : mi, sol, si, mi
    for i, (t, demi, s, g) in enumerate([(T['arm'], -12, 'coup_1', 0.6), (T['head'], -9, 'coup_3', 0.8), (T['horn'], -5, 'coup_2', 0.6), (T['crown'], 0, 'coup_3', 0.7)]):
        f = NOTE(demi) / 2; M.add(t, choc(0.55, f * 1.5, f, 90 + i, 0.5), gain=0.4 + 0.05 * i, pan=0.4); M.add(t, son(s), gain=g, rate=0.9 + 0.1 * i, pan=0.42)
        M.add(t, cloche(NOTE(demi) * 2, 0.7, (1, 2.0, 3.0), (1, 0.4, 0.15)), gain=0.14, pan=0.42)
        M.add(t - 0.03, souffle(0.12, 900, 3800, 94 + i, pic=0.8), gain=0.2, pan=0.42)
    M.add(T['arm'] + 0.01, papier(0.2, 98), gain=0.3, pan=0.42)                                                    # la chasuble se remplit
    M.add(T['head'], son('gros_coup'), gain=0.5, pan=0.42)                                                        # la tête sort et cogne la couronne
    M.add(T['head'] + 0.02, declic(NOTE(36), 0.22, 99), gain=0.3, pan=0.45); M.add(T['head'] + 0.02, cloche(NOTE(24), 0.9, (1, 2.76, 5.4), (1, 0.5, 0.25)), gain=0.16, pan=0.45)
    M.add(T['head'] + 0.08, scintille(0.95, 100, 2200, 4200, 9, monte=True), gain=0.07, pan=0.45)                 # elle tourne en l'air
    for k in (0, 1): M.add(T['horn'] + 0.035 * k, son('viser'), gain=0.34, rate=0.85 + 0.12 * k, pan=0.3 + 0.25 * k)   # les cornes
    t = T['crown']
    M.add(t, declic(NOTE(29), 0.3, 101), gain=0.42, pan=0.45); M.add(t, son('armure'), gain=0.4, rate=1.15, pan=0.45)                    # la couronne retombe…
    M.add(t + 0.2, declic(NOTE(31), 0.12, 102), gain=0.16, pan=0.45)
    M.add(t + 0.03, son('murmure'), gain=0.6, rate=0.72, pan=0.45)                                                # … et il ouvre les yeux

    # ---------------------------------------------------------- 7,3 – 8,65 : le soleil s'éclipse, la nuit gagne, il s'élève
    d = T['boom'] - T['ecl']; seg = jing[int((JCUT - d) * SR):int(JCUT * SR)].copy(); n = len(seg); k = np.arange(n) / n
    M.add(T['ecl'], seg * (np.minimum(1, k / 0.3) ** 1.5)[:, None], gain=0.85, fout=0.012)
    M.add(T['ecl'] - 0.05, souffle(d + 0.05, 140, 5200, 110, pic=0.97), gain=0.6)
    n = int(d * SR); tt = np.arange(n) / n; M.add(T['ecl'], grondement(d, 111) * tt ** 1.3, gain=0.75)
    g = glisse(NOTE(-12), NOTE(12), d, 1.6, (1, 0.5, 0.3, 0.15), 0.4, 0.01) * (0.7 + 0.3 * np.sin(2 * np.pi * np.cumsum(4 + 14 * tt) / SR)) * tt ** 1.2; M.add(T['ecl'], g, gain=0.17, pan=0.3)
    M.add(T['ecl'] + 0.5, declic(520, 0.14, 112, metal=False), gain=0.3, pan=0.45); M.add(T['ecl'] + 0.58, declic(390, 0.16, 113, metal=False), gain=0.26, pan=0.4)      # la chaise tombe
    M.add(T['ecl'] + 0.5, choc(0.2, 140, 70, 114, 0.6), gain=0.24, pan=0.42)
    for i in range(7): M.add(T['ecl'] + 0.2 + 0.15 * i, papier(0.13, 115 + i), gain=0.07 + 0.012 * i, pan=PAN[i % 4] * 0.9)                                             # les cartes tremblent
    # un souffle coupé juste avant le choc
    M.duck(T['boom'] - 0.055, depth=0.92, a=0.02, hold=0.035, r=0.01)

    # ---------------------------------------------------------- 8,65 : le choc
    t = T['boom']
    M.add(t, son('gros_coup'), gain=0.85, pan=0.2); M.add(t, son('marteau'), gain=0.65, pan=0.3); M.add(t, son('carnage'), gain=0.5, pan=0.25)
    M.add(t, son('armure_brisee'), gain=0.55, rate=0.62, pan=0.1); M.add(t, son('coup_de_grace'), gain=0.5, pan=0.2)
    M.add(t, echo(choc(2.3, 125, 27, 120, 1.0), 0.14, 4, 0.45), gain=0.9)
    M.add(t, cuivre(2.5), gain=0.62)
    b = bande(bruit(0.9, 121), 2200, 11000) * np.exp(-np.arange(int(0.9 * SR)) / SR * 6); M.add(t, b / np.abs(b).max(), gain=0.36)
    for f, w in [(NOTE(12), 1.0), (NOTE(18), 0.7), (NOTE(24), 0.35)]: M.add(t, cloche(f, 2.2, (1, 2.01, 2.99, 4.2), (1, 0.5, 0.3, 0.15)), gain=0.16 * w, pan=0.4)     # un glas faux (triton)
    M.add(t + 0.03, papier(0.55, 122), gain=0.34, pan=-0.5); M.add(t + 0.12, souffle(0.8, 2400, 400, 123, pic=0.2), gain=0.3, pan=-0.5)       # la carte déchirée s'envole
    # le bourdon reste, plus bas ; des braises
    n = int(2.3 * SR); tt = 8.7 + np.arange(n) / SR
    M.add(8.7, bourdon(2.3, MI / 8, 4) * np.interp(tt, [8.7, 9.4, 10.5, 11.0], [0, 1, 0.9, 0.6]), gain=0.12)
    M.add(8.85, braises(2.1, 124) * np.interp(8.85 + np.arange(int(2.1 * SR)) / SR, [8.85, 9.2, 10.4, 10.95], [0, 1, 0.8, 0.3]), gain=0.085, pan=0.35)
    # les trois qui restent serrent les rangs
    for i, tl in enumerate([10.25, 10.32, 10.46]):
        M.add(tl - 0.5, papier(0.3, 130 + i), gain=0.1, pan=PAN[3 - i] * 0.8); M.add(tl - 0.03, son('carte_prise'), gain=0.26, rate=0.85 + 0.08 * i, pan=PAN[3 - i] * 0.6)
    # son regard se pose sur eux
    M.add(10.15, cloche(NOTE(31), 1.0, (1, 2.0, 3.01), (1, 0.3, 0.1)), gain=0.1, pan=0.45); M.add(10.13, son('murmure'), gain=0.26, rate=1.12, pan=0.45)
    M.add(10.56, choc(0.5, 70, 40, 133, 0.2), gain=0.42); M.add(10.72, choc(0.45, 62, 38, 134, 0.15), gain=0.3)                           # deux battements de cœur, et le combat
    return M


if __name__ == '__main__':
    import os
    M = build(); os.makedirs('out', exist_ok=True)
    # fondu de fin, avec l'image
    n = len(M.buf); tt = np.arange(n) / SR; M.buf *= 0.86 * np.clip((DUR - 0.02 - tt) / 0.3, 0, 1)[:, None]
    M.write('out/fusion.wav')
    # contrôle : le niveau par tranche de 0,25 s
    b = M.buf[:int(DUR * SR)].mean(1); e = [np.sqrt((b[int(i * 0.25 * SR):int((i + 1) * 0.25 * SR)] ** 2).mean()) for i in range(int(DUR / 0.25))]
    print(' '.join('%.2f:%.2f' % (i * 0.25, v) for i, v in enumerate(e)))
    sp = np.abs(np.fft.rfft(b)) ** 2; f = np.fft.rfftfreq(len(b), 1 / SR); tot = sp.sum()
    print('bandes :', ' '.join('%s %.0f%%' % (nm, 100 * sp[(f >= lo) & (f < hi)].sum() / tot) for nm, lo, hi in [('<60', 0, 60), ('60-150', 60, 150), ('150-500', 150, 500), ('500-2k', 500, 2000), ('2k-8k', 2000, 8000), ('>8k', 8000, 30000)]))


def six():
    """le son du panneau d'aperçu (les six cartes) : six notes qui montent, un bourdon"""
    M = Mix(4.5); n = int(4.4 * SR); tt = np.arange(n) / SR
    M.add(0.05, bourdon(4.4, MI / 8, 9) * np.interp(tt, [0, 0.6, 3.6, 4.4], [0, 1, 1, 0]), gain=0.14)
    for i, demi in enumerate([0, 3, 7, 12, 15, 19]):
        t = 0.2 + 0.13 * i + 0.1; M.add(t, cloche(NOTE(demi), 1.4, (1, 2.0, 3.01, 4.2), (1, 0.4, 0.2, 0.08)), gain=0.16, pan=-0.6 + 0.24 * i); M.add(t, son('carte_prise'), gain=0.3, rate=0.9 + 0.04 * i, pan=-0.6 + 0.24 * i)
    M.write('out/fusion_six.wav', niveau=0.5)


if __name__ == '__main__': six()

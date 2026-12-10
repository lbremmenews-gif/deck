# Le son du film de fin : la musique « fin_restes » à partir de la carte qui éclate, et les bruitages calés sur l'image.
#   python3 son_victoire.py [porteur_devant|porteur_milieu]   → out/victoire_<variante>.wav
import sys, numpy as np
from son import *

T = dict(hit=1.16, rel=1.95, A=4.5, c=[8.9, 9.35, 9.8], B=10.15, crane=15.8, tilt=20.3, chase=21.45, slam=27.1, wide=27.45, s7=32.75, s8=38.4, s9=44.05, end=50.3)
DUR = 51.0
PRE = 2.7                       # le prélude (les héros sortent de leur carte) : les heures ci-dessous sont comptées depuis le premier bond
TP = [-1.62, -1.27, -0.92]      # l'instant où chaque héros crève sa carte
FLY = 0.44


class MixDecale(Mix):
    """la même table, mais l'heure 0 est à PRE secondes du début du fichier"""
    def add(self, t, x, **kw): Mix.add(self, t + PRE, x, **kw)


def ton_de(mus, t0, t1):
    """les notes les plus présentes de la musique (classes de hauteur), pour accorder les petites cloches"""
    x = mus[int(t0 * SR):int(t1 * SR)].mean(1); n = 1 << 15; ch = np.zeros(12)
    for i in range(0, len(x) - n, n // 2):
        sp = np.abs(np.fft.rfft(x[i:i + n] * np.hanning(n))); f = np.fft.rfftfreq(n, 1 / SR); m = (f > 110) & (f < 2000)
        pc = np.round(12 * np.log2(f[m] / 440.0)).astype(int) % 12; np.add.at(ch, pc, sp[m] ** 2)
    return ch / ch.sum()


def cloches_accordees(dur, notes, seed, f0=900, f1=4200, n=26, monte=True):
    """une pluie de petites cloches prises dans les notes de la musique"""
    N = int(dur * SR); x = np.zeros(N); r = rng(seed)
    cands = [440.0 * 2 ** ((pc + 12 * o) / 12) for o in range(-1, 5) for pc in notes]; cands = sorted(f for f in cands if f0 * 0.8 <= f <= f1 * 1.2)
    for i in range(n):
        k = i / max(1, n - 1); t0 = max(0, k * (dur - 0.6) + r.uniform(-0.03, 0.03)); target = f0 * (f1 / f0) ** (k if monte else r.uniform(0, 1))
        f = min(cands, key=lambda c: abs(np.log(c / target)) + 0.08 * r.uniform())
        c = cloche(f, 0.7, (1, 2.0, 3.01), (1, 0.3, 0.1)) * (0.45 + 0.55 * r.uniform()); i0 = int(t0 * SR); m = min(len(c), N - i0)
        if m > 0: x[i0:i0 + m] += c[:m]
    return x / (np.abs(x).max() + 1e-9)


def corde(f=520, dur=0.3):
    """un fil qui claque"""
    n = int(dur * SR); t = np.arange(n) / SR; ff = f * (0.55 + 0.45 * np.exp(-t * 30)); ph = 2 * np.pi * np.cumsum(ff) / SR
    x = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.3 * np.sin(3 * ph)) * np.exp(-t * 16); return x / np.abs(x).max()


def build(tp):
    M = MixDecale(DUR + PRE); mus = musique('fin_restes'); off = 11.30
    ch = ton_de(mus, 22, 56); notes = list(np.argsort(ch)[::-1][:5]); print('notes de la musique (0 = la) :', notes, np.round(np.sort(ch)[::-1][:6], 3))

    # ---------------------------------------------------------- la musique : elle entre quand la carte éclate
    seg = mus[int(off * SR):].copy(); tt = T['A'] + np.arange(len(seg)) / SR
    g = np.clip((50.55 - tt) / 1.25, 0, 1) ** 1.3                       # fondu de fin
    g *= 1 - 0.45 * np.exp(-((tt - 27.22) ** 2) / (2 * 0.16 ** 2))      # elle s'efface un instant sous le claquement du livre
    g *= 1 - 0.35 * np.clip(1 - np.abs(tt - 47.2) / 0.9, 0, 1)          # et sous l'œil qui s'ouvre
    M.add(T['A'], seg * g[:, None], gain=0.95, fin=0.008)

    # ---------------------------------------------------------- le prélude : trois cartes crevées, trois héros qui en sortent
    M.add(-PRE, grondement(4.7 + PRE, 11), gain=0.30, fin=0.5, fout=0.25)
    M.add(-PRE + 0.15, son('murmure'), gain=0.2, rate=0.7, pan=0.4)
    for i, t in enumerate(TP):
        pan = -0.1 - 0.2 * i
        M.add(t - 0.36, souffle(0.4, 260, 2600, 140 + i, pic=0.88), gain=0.3, pan=pan)                 # la carte se ramasse
        M.add(t, son('carte_jouee'), gain=0.46, rate=1.0 + 0.12 * i, pan=pan); M.add(t, papier(0.3, 143 + i), gain=0.4, pan=pan)
        M.add(t, choc(0.3, 230 + 30 * i, 80, 146 + i, 0.9), gain=0.42, pan=pan); M.add(t, declic(2300 + 350 * i, 0.1, 149 + i), gain=0.24, pan=pan)
        M.add(t + 0.02, souffle(0.42, 500, 3000, 152 + i), gain=0.26, pan=pan + 0.1)                    # il bondit
        M.add(t + FLY, choc(0.24, 150, 60, 155 + i, 0.6), gain=0.42, pan=pan + 0.2)                     # il se pose

    # ---------------------------------------------------------- 0 – 4,5 : les trois coups, la carte se fend
    for i, t in enumerate([0.56, 0.64, 0.72]): M.add(t - 0.04, souffle(0.46, 500, 3000, 20 + i), gain=0.34, pan=-0.5 + 0.25 * i)
    M.add(0.98, son('coup_1'), gain=0.75, pan=0.25); M.add(1.07, son('coup_2'), gain=0.8, pan=0.3)
    M.add(T['hit'], son('gros_coup'), gain=1.0, pan=0.2); M.add(T['hit'], son('coup_de_grace'), gain=0.6, pan=0.2)
    M.add(T['hit'], echo(choc(1.9, 115, 30, 31), 0.13, 3, 0.4), gain=1.05); M.add(T['hit'] + 0.01, son('armure_brisee'), gain=0.5, rate=0.75, pan=0.3)
    M.add(T['rel'] - 0.05, souffle(0.5, 700, 2200, 24, pic=0.3), gain=0.22, pan=-0.3)
    # la carte se fend : des craquements de plus en plus serrés, un souffle qui monte
    r = rng(40); t = 1.5
    while t < 4.42:
        k = (t - 1.5) / 2.9; M.add(t, declic(r.uniform(1800, 4800), 0.07, int(t * 100), metal=False), gain=0.16 + 0.22 * k, pan=r.uniform(0, 0.6)); t += (0.34 - 0.27 * k) * r.uniform(0.6, 1.3)
    M.add(2.0, souffle(2.5, 180, 3400, 25, pic=0.97), gain=0.5)
    # elle éclate
    M.add(T['A'], son('armure_brisee'), gain=0.95, pan=0.2); M.add(T['A'], son('mort_ange'), gain=0.6, rate=0.9, pan=0.2)
    M.add(T['A'], echo(choc(1.3, 85, 36, 32, 1.0), 0.12, 3, 0.35), gain=0.85)
    b = bande(bruit(0.7, 41), 2500, 11000) * np.exp(-np.arange(int(0.7 * SR)) / SR * 7); M.add(T['A'], b / np.abs(b).max(), gain=0.4, pan=0.2)
    M.add(T['A'] + 0.15, cloches_accordees(1.6, notes, 42, 1500, 5200, 16, monte=False), gain=0.2, pan=0.3)

    # ---------------------------------------------------------- 4,5 – 10,15 : l'œil, le pantin, les fils coupés
    M.add(5.0, son('possession'), gain=0.42, pan=0.3); M.add(6.3, son('murmure'), gain=0.4, rate=0.8, pan=0.4)
    M.add(6.4, grincement(0.6, 240, 330, 43), gain=0.13, pan=0.3); M.add(7.45, grincement(0.5, 300, 240, 44), gain=0.12, pan=0.3)
    M.add(7.7, pas(9, 1.15, 45, 190), gain=0.22, pan=-0.2)
    for i, t in enumerate(T['c']):
        M.add(t - 0.1, souffle(0.2, 1500, 6500, 46 + i, pic=0.7), gain=0.4, pan=0.2); M.add(t, declic(3300 + 300 * i, 0.1, 47 + i), gain=0.5, pan=0.3)
        M.add(t, corde(480 + 110 * i), gain=0.5, pan=0.3); M.add(t, son('coup_1'), gain=0.3, rate=1.7, pan=0.3)
    M.add(9.86, souffle(0.7, 900, 3800, 50, pic=0.35), gain=0.3, pan=0.7)
    # il tombe sur les habits vides ; le jour revient
    M.add(T['B'], son('heros_tombe'), gain=0.75, pan=0.2); M.add(T['B'], choc(0.9, 90, 42, 51, 0.5), gain=0.6)
    M.add(T['B'], souffle(1.9, 300, 2600, 52, pic=0.3), gain=0.3); M.add(T['B'] + 0.1, cloches_accordees(1.8, notes, 53, 900, 3600, 14), gain=0.2)
    for t in (10.62, 10.92): M.add(t, declic(820, 0.16, int(t * 10), metal=False), gain=0.4, pan=0.25); M.add(t, choc(0.2, 150, 70, int(t * 10), 0.6), gain=0.22, pan=0.25)
    M.add(11.95, son('bonus'), gain=0.5, pan=0.2)
    M.add(12.38, son('soin'), gain=0.5)
    for i, t in enumerate((12.7, 13.0, 13.3, 13.6)): M.add(t, cloches_accordees(0.7, notes, 60 + i, 1200, 2400, 1), gain=0.16, pan=-0.2 + 0.15 * i)

    # ---------------------------------------------------------- 14 – 27,1 : tout tremble ; le livre se referme
    n = int(13.2 * SR); tt = 14.0 + np.arange(n) / SR
    e = np.interp(tt, [14.0, 15.8, 20.3, 21.4, 26.4, 27.08, 27.12], [0, 0.2, 0.17, 0.3, 0.36, 0.42, 0]); M.add(14.0, grondement(13.2, 70) * e, gain=1.0)
    M.add(15.7, souffle(4.6, 140, 800, 71, pic=0.45), gain=0.3)
    # la porte de l'hôtel s'ouvre : le chat sort, puis la Taupe, qui tâte le sol de sa canne
    M.add(18.55, grincement(0.34, 190, 270, 160), gain=0.16, pan=-0.3); M.add(18.84, declic(820, 0.07, 161, metal=False), gain=0.2, pan=-0.3)
    for i, t in enumerate((19.45, 19.8, 20.12)): M.add(t, declic(1250, 0.05, 162 + i, metal=False), gain=0.13, pan=-0.3)
    M.add(T['tilt'], grincement(1.5, 52, 92, 72), gain=0.5, pan=0.3)
    # le livre animé se replie, page de droite : les nuages s'effacent, le soleil de carton bascule et claque, le ciel se tasse en accordéon
    # pan après pan, les cartes des anges tombent à la renverse
    for i, t in enumerate((20.46, 20.52)): M.add(t, papier(0.24, 170 + i), gain=0.2, pan=0.1 * i)
    M.add(20.62, souffle(0.44, 240, 1300, 172, pic=0.92), gain=0.3, pan=0.05)
    M.add(21.03, papier(0.34, 173), gain=0.55, pan=0.05); M.add(21.03, choc(0.32, 170, 70, 174, 0.7), gain=0.42, pan=0.05); M.add(21.03, declic(900, 0.08, 175, metal=False), gain=0.26, pan=0.05)
    for i, (t0, t1) in enumerate(((20.58, 21.18), (20.82, 21.28), (20.98, 21.37), (21.11, 21.46), (21.22, 21.59), (21.32, 21.71))):
        M.add(t0, papier(0.5, 176 + i), gain=0.27, pan=0.1 + 0.1 * i); M.add(t1, declic(640 + 70 * i, 0.05, 182 + i, metal=False), gain=0.15, pan=0.1 + 0.1 * i)
    for i, t in enumerate((21.37, 21.42, 21.49, 21.55)): M.add(t, son('carte_pioche'), gain=0.3, rate=1.1 + 0.08 * i, pan=0.35 + 0.1 * i); M.add(t, declic(1500 + 160 * i, 0.04, 188 + i, metal=False), gain=0.12, pan=0.35 + 0.1 * i)
    for i, t in enumerate((22.0, 22.4)): M.add(t, papier(0.36, 77 + i), gain=0.22, pan=0.3 - 0.1 * i)
    M.add(21.5, pas(8, 1.7, 80, 120), gain=0.3, pan=0.2)           # ils roulent le long de la page
    M.add(23.25, pas(27, 3.0, 81, 200), gain=0.2)                  # ils courent
    M.add(24.3, grincement(2.7, 48, 118, 82), gain=0.36, pan=0.3)
    M.add(tp - 0.04, son('hotel_cloche'), gain=0.5, pan=-0.2); M.add(tp - 0.1, souffle(0.3, 600, 2400, 83), gain=0.25, pan=-0.2)
    # page de gauche : le couvercle qui descend tasse le ciel pan après pan, puis couche la colline et la façade de l'hôtel
    for i, t in enumerate((24.48, 25.18, 25.67, 25.98, 26.18)): M.add(t, papier(0.5, 84 + i), gain=0.3, pan=-0.05 - 0.08 * i); M.add(t + 0.3, declic(600 + 60 * i, 0.05, 192 + i, metal=False), gain=0.12, pan=-0.05 - 0.08 * i)
    M.add(26.06, papier(0.3, 197), gain=0.22, pan=-0.2)
    M.add(26.23, grincement(0.6, 150, 92, 198), gain=0.2, pan=-0.35); M.add(26.3, souffle(0.6, 300, 1500, 199, pic=0.9), gain=0.24, pan=-0.35); M.add(26.72, papier(0.34, 200), gain=0.34, pan=-0.35)
    M.add(25.5, souffle(1.75, 180, 2200, 88, pic=0.93), gain=0.55)
    for i, t in enumerate((26.26, 26.44, 26.62, 26.80)): M.add(t - 0.03, souffle(0.5, 500, 2600, 89 + i, pic=0.35), gain=0.26, pan=-0.3)
    # le livre claque
    M.add(T['slam'], echo(choc(2.8, 125, 27, 93, 1.0), 0.16, 4, 0.42), gain=1.35)
    M.add(T['slam'], son('marteau'), gain=0.85); M.add(T['slam'], son('gros_coup'), gain=0.9, rate=0.7); M.add(T['slam'], son('rempart'), gain=0.7)
    M.add(T['slam'], souffle(1.3, 2600, 260, 94, pic=0.06), gain=0.6)

    # ---------------------------------------------------------- 27,45 – 32,75 : ils retombent ; le fermoir
    for i, t in enumerate((27.5, 27.69, 27.87, 28.05)): M.add(t, choc(0.32, 150, 62, 95 + i, 0.5), gain=0.3, pan=-0.3)
    M.add(28.05, cloches_accordees(0.9, notes, 165, 1900, 3800, 5, monte=False), gain=0.09, pan=-0.4)      # la Taupe voit des étoiles
    M.add(27.35, souffle(2.6, 900, 280, 99, pic=0.1), gain=0.16)
    M.add(29.5, declic(1450, 0.3, 100), gain=0.7, pan=0.5); M.add(29.5, son('armure'), gain=0.45, pan=0.5)

    # ---------------------------------------------------------- 32,75 – 44,05 : la couleur revient ; le soleil se lève
    M.add(32.9, souffle(3.3, 280, 5200, 101, pic=0.28), gain=0.45); M.add(32.95, cloches_accordees(3.6, notes, 102, 700, 5000, 44), gain=0.4)
    M.add(32.93, son('palier'), gain=0.45)
    r = rng(103)
    for i in range(10): M.add(33.3 + i * 0.2 + r.uniform(0, 0.1), declic(r.uniform(1500, 2600), 0.08, 104 + i, metal=False), gain=0.11, pan=r.uniform(-0.8, 0.4))
    M.add(38.3, cloches_accordees(2.6, notes, 120, 500, 2600, 12), gain=0.22)
    for i in range(7): M.add(39.3 + i * 0.62 + r.uniform(0, 0.2), oiseau(121 + i, r.uniform(2800, 4200)), gain=0.13, pan=0.8 - 0.22 * i)

    # ---------------------------------------------------------- 44,05 – fin : la couverture, l'œil
    M.add(44.0, souffle(0.9, 500, 160, 130, pic=0.2), gain=0.2)
    M.add(46.72 - 1.03, son('possession'), gain=0.6); M.add(46.72, echo(choc(2.6, 62, 30, 131, 0.2), 0.2, 3, 0.4), gain=0.75)
    M.add(46.95, son('murmure'), gain=0.45, rate=0.85)
    M.add(48.62, declic(640, 0.12, 132, metal=False), gain=0.22)
    M.add(49.7, declic(900, 0.06, 133, metal=False), gain=0.14)
    M.add(T['end'], choc(0.8, 72, 34, 134, 0.3), gain=0.6)
    return M


if __name__ == '__main__':
    v = sys.argv[1] if len(sys.argv) > 1 else 'porteur_devant'
    tp = 24.91 if v == 'porteur_devant' else 25.33
    build(tp).write('out/victoire_%s.wav' % v)

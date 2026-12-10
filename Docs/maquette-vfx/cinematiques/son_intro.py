# Le son de l'intro (90,8 s) : la musique du menu en fond (132 à la minute), et par-dessus les vrais bruits du jeu,
# calés sur l'image : pages qu'on tourne, cases, votes, boule, cartes, coups, cloche de l'hôtel, tribunal.
#   python3 son_intro.py   → out/intro.wav
import numpy as np
from son import *

BAR = 60 / 132 * 4
T = lambda b: 0.21 + BAR * b
BEAT = BAR / 4
tP = [T(46.75) + i * BEAT for i in range(4)]; JUMP = 0.38       # la fin : chaque héros saute et retombe en carte, sur quatre temps
tQ = T(48) - 0.35                                                # l'heure de référence de la fermeture du Livre
DUR = tQ + 3.645                                                 # 90,78 s
HX = dict(snake=150, toad=365, rat=585, owl=800); HEROES = ['snake', 'toad', 'rat', 'owl']
PAN = {n: (x - 960) / 960 * 0.7 for n, x in HX.items()}; DR = 0.38      # la page de droite
tEl, tCr, tSee, tBall, tC1, tSay1, tPen1, tV1, tMv1, tCd, tOut = T(12), T(13), T(14), T(15), T(16), T(16.5), T(17) + 0.05, T(18), T(19), T(19.5), T(21)
tC2, tSay2, tPen2, tOv, tLie, tLieEnd, tV2, tMv2, tF = T(21.5) + 0.2, T(22) + 0.1, T(22) + 0.2, T(22) + 1.15, T(23), T(24.25), T(24.25) + 0.15, T(25), T(25.5)
tG, tHo, tH, tI, tJ, tK = T(32), T(33.5), T(38), T(40.5), T(44.5), T(46.5); tN = tH + 1.35
tHand, tArm, tAtk, tAll, tFoe, tAll2, tWin = tF + 1.6, tF + 2.9, tF + 4.4, tF + 6.0, tF + 7.5, tF + 9.0, tF + 10.0; tHit = tFoe + 0.6; tPick = tWin + 0.9
tBell, tHeal, tSleep, tWake, tKey, tPay, tHeal2 = tHo + 1.5, tHo + 2.0, tHo + 3.0, tHo + 4.7, tHo + 4.95, tHo + 5.9, tHo + 6.4
tBal, tUrn, tVa, tVb = tI + 1.0, tI + 2.3, tI + 3.7, tI + 5.2


def glisse(f0, f1, dur, forme=1.0, harm=(1, 0.35, 0.12), a=0.01, r=0.08):
    n = int(dur * SR); t = np.arange(n) / n; f = f0 * (f1 / f0) ** (t ** forme); ph = 2 * np.pi * np.cumsum(f) / SR
    x = sum(w * np.sin(ph * (i + 1)) for i, w in enumerate(harm)) * env(n, a, r); return x / (np.abs(x).max() + 1e-9)


def voix(n, seed=0):
    """la petite voix de chaque héros quand il parle dans une bulle"""
    if n == 'owl': return np.concatenate([glisse(410, 392, 0.13, harm=(1, 0.2)), np.zeros(int(0.03 * SR)), glisse(392, 322, 0.2, harm=(1, 0.2), r=0.12)])
    if n == 'rat': return np.concatenate([glisse(1500, 2250, 0.07, harm=(1, 0.3)), glisse(2100, 1700, 0.08, harm=(1, 0.3))])
    if n == 'toad': m = int(0.24 * SR); t = np.arange(m) / SR; x = np.sign(np.sin(2 * np.pi * 96 * t)) * (0.5 + 0.5 * np.sin(2 * np.pi * 27 * t)) * env(m, 0.02, 0.1); return bande(x, 120, 1400) / 2.5
    x = bande(bruit(0.3, 60 + seed), 3600, 9000) * env(int(0.3 * SR), 0.04, 0.18); return x / np.abs(x).max()


def feutre(dur, seed=1):
    """le feutre qui trace sur la carte"""
    n = int(dur * SR); t = np.arange(n) / SR; x = bande(bruit(dur, seed), 1800, 5200) * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * t)) * env(n, 0.05, 0.1); return x / np.abs(x).max()


def trompe(dur=0.55):
    """la trompe du Clairon"""
    n = int(dur * SR); t = np.arange(n) / SR; x = np.zeros(n)
    for f, w in [(233.1, 1.0), (349.2, 0.7), (466.2, 0.4)]:
        for h in range(1, 7): x += w / h * np.sin(2 * np.pi * f * h * t * (1 + 0.004 * np.sin(2 * np.pi * 5.5 * t)))
    x *= env(n, 0.03, 0.14); return x / np.abs(x).max()


def roulement(dur, seed=3):
    """un roulement de tambour qui monte"""
    n = int(dur * SR); x = np.zeros(n); r = rng(seed); t = 0.0
    while t < dur - 0.05:
        k = int(t * SR); c = choc(0.09, 150, 110, int(r.integers(1, 99)), 0.5); m = min(len(c), n - k); x[k:k + m] += c[:m] * (0.35 + 0.65 * t / dur); t += 0.052
    return x / np.abs(x).max()


def construire(musique_seule=False, sans_musique=False, ecrire=True, MASTER=1.4):
    M = Mix(DUR); r = rng(11)
    S = lambda t, nom, g=0.4, pan=0.0, rate=1.0: M.add(t, son(nom), gain=g, pan=pan, rate=rate)
    page = lambda t: (M.add(t - 0.3, papier(0.55, int(t * 10)), gain=0.5, pan=0.3), M.add(t + 0.2, choc(0.25, 120, 70, 5, 0.3), gain=0.16, pan=-0.3))
    # ---- la musique : elle entre avec le Livre, se retire sous la nuit, s'arrête quand il se referme
    mus = musique('menu').copy(); n = len(mus); tt = np.arange(n) / SR
    mus *= np.interp(tt, [0, 0.4, 1.2, T(7) + 0.3, T(7) + 0.9, T(9) + 0.4, T(9) + 1.0, tLie, tLie + 0.4, tLieEnd - 0.4, tLieEnd, T(47.05), 86.98], [0.0, 0.5, 0.82, 0.82, 0.3, 0.3, 0.82, 0.82, 0.42, 0.42, 0.82, 0.82, 0.0])[:, None]      # le morceau finit à 87,04 s : il s'efface pendant que les deux derniers deviennent des cartes
    for t, d in [(T(8), 0.5), (tC1, 0.35), (tC2, 0.35), (tAtk + 0.1, 0.3), (tHit, 0.3), (tBell, 0.4), (tN, 0.5), (tVa, 0.22), (tVb, 0.22), (tJ + 2.15, 0.5)]: M.duck(t, depth=d, a=0.03, hold=0.25, r=0.6, piste=mus)
    if not sans_musique: M.add(0, mus)
    if musique_seule: return M
    # ---- A. Le Livre s'ouvre
    S(0.42, 'presage', 0.35, 0.1); M.add(0.4, scintille(0.7, 21), gain=0.1, pan=0.1)
    M.add(1.25, grincement(1.6, 72, 118, 8), gain=0.3, pan=0.1); M.add(1.4, papier(0.9, 2), gain=0.3, pan=0.2); M.add(3.25, choc(0.7, 90, 40, 6, 0.5), gain=0.5, pan=0.2)
    for i, nme in enumerate(HEROES): M.add(T(2) + i * BEAT, papier(0.14, 30 + i), gain=0.35, pan=-0.5 + 0.2 * i); S(T(2) + i * BEAT, 'carte_pioche', 0.3, -0.5 + 0.2 * i, 0.9 + 0.1 * i); M.add(T(2) + i * BEAT + 0.08, voix(nme, i), gain=0.16, pan=-0.5 + 0.2 * i)
    M.add(T(3) - 0.45, souffle(0.5, 400, 3200, 31), gain=0.3)
    # ---- B. La tour, ses trois Portes gardées, le chemin
    for i, t in enumerate([T(3) + 0.18, T(4), T(5)]): S(t, 'palier', 0.34, DR, 0.9 + 0.1 * i); M.add(t, choc(0.4, 110 + 20 * i, 60, 40 + i, 0.4), gain=0.3, pan=DR)
    PT0 = T(6) + 0.05; S(PT0, 'chemin', 0.4, 0.1)
    for i, h in enumerate([0.27, 0.6, 0.93]): S(PT0 + h * 1.5, ['coup_1', 'coup_3', 'gros_coup'][i], 0.42 + 0.08 * i, DR)
    S(T(6) + 1.25, 'murmure', 0.5, DR); S(T(6) + 1.4, 'malus', 0.22, -0.3)
    M.add(T(7) - 0.5, souffle(0.9, 900, 200, 33), gain=0.22)
    # ---- C. La nuit : l'un des quatre est possédé
    M.add(T(7) + 0.4, grondement(5.1, 12, 28, 90) * np.interp(np.arange(int(5.1 * SR)) / SR, [0, 0.5, 4.3, 5.1], [0, 1, 1, 0]), gain=0.3)
    S(T(7) + 0.75, 'presage', 0.4, DR, 0.7)
    tA = T(7) + 1.0; dt = (T(8) - tA) / 5
    for i, k in enumerate([0, 3, 2, 0, 3]): M.add(tA + i * dt, cloche([494, 587, 659, 784][k], 0.3, (1, 2.0, 3.01), (1, 0.4, 0.15)), gain=0.13, pan=-0.6 + 0.17 * k)
    S(T(8) - 0.02, 'possession', 0.5, -0.35); M.add(T(8), choc(0.9, 100, 40, 41, 0.6), gain=0.5, pan=-0.3)
    S(T(8) + 0.66, 'murmure', 0.3, -0.35, 1.3)
    for i, t in enumerate([T(8) + 0.92, T(8) + 1.25, T(8) + 1.56]): M.add(t, souffle(0.3, 500, 2600, 44 + i, pic=0.5), gain=0.22, pan=-0.5 + 0.3 * i)
    M.add(T(9) - 0.08, choc(0.5, 70, 36, 47, 0.3), gain=0.4, pan=-0.3)
    for i in range(4): S(T(9) + 1.0 + i * 0.12, 'onglet', 0.22, PAN[HEROES[i]], 1.0 + 0.08 * i)
    # ---- D et E. La carte, le Chef, la boule, les votes
    page(T(10)); S(T(10) + 0.3, 'etape', 0.35, DR); S(T(10) + 0.9, 'carte_pioche', 0.3, DR); S(T(10) + 1.25, 'clic', 0.5, DR)
    S(T(11), 'carte_pioche', 0.26, DR - 0.2, 1.15); S(T(11) + 0.3, 'carte_pioche', 0.26, DR + 0.2, 1.3); S(T(11) + 0.75, 'survol', 0.4, -0.3)
    S(tEl, 'bonus', 0.3, -0.3)
    for i, nme in enumerate(HEROES): S(tEl + 0.45 + i * 0.11, 'vote', 0.4, PAN[nme], 0.95 + 0.07 * i); M.add(tEl + 0.5 + i * 0.11, voix(nme, i), gain=0.14, pan=PAN[nme])
    M.add(tCr, souffle(0.4, 700, 2800, 51, pic=0.5), gain=0.2, pan=-0.2); S(tCr + 0.38, 'vote_resultat', 0.5, PAN['owl']); M.add(tCr + 0.4, scintille(0.6, 52), gain=0.14, pan=PAN['owl']); M.add(tCr + 0.5, voix('owl'), gain=0.2, pan=PAN['owl'])
    for i in range(4): S(tSee + 0.1 + i * 0.08, 'carte_pioche', 0.24, DR, 1.1 + 0.08 * i)
    S(tSee + 0.35, 'carte_refusee', 0.25, -0.4)
    M.add(tBall, scintille(0.6, 53, 900, 3600), gain=0.13, pan=-0.3); M.add(tBall + 0.42, choc(0.3, 130, 80, 54, 0.3), gain=0.22, pan=-0.3)
    for tc in [tC1, tC2]:
        S(tc - 0.03, 'clic', 0.7, -0.3)
        for m, w in [(1, 1.0), (1.5, 0.6), (2, 0.5)]: M.add(tc, cloche(659.3 * m, 1.3, (1, 2.0, 3.01, 4.2), (1, 0.45, 0.25, 0.1)), gain=0.27 * w, pan=-0.3)
        S(tc, 'presage', 0.3, -0.3, 1.2); M.add(tc + 0.02, scintille(0.7, 55), gain=0.13, pan=-0.3)
    for t, nme in [(tSay1, 'owl'), (tSay2, 'rat')]: S(t, 'onglet', 0.35, PAN[nme]); M.add(t + 0.05, voix(nme), gain=0.24, pan=PAN[nme])
    M.add(tPen1, feutre(1.35, 56), gain=0.1, pan=DR); M.add(tPen2, feutre(0.85, 57), gain=0.1, pan=DR)
    for i, nme in enumerate(HEROES): S(tV1 + 0.1 + i * 0.1, 'vote', 0.4, PAN[nme], 0.95 + 0.07 * i); S(tV2 + i * 0.08, 'vote', 0.4, PAN[nme], 0.95 + 0.07 * i)
    S(tMv1 - 0.45, 'vote_resultat', 0.4, -0.2)
    for t in [tMv1, tMv2]: S(t + 0.26, 'etape', 0.4, DR); S(t + 0.5, 'carte_pioche', 0.22, DR, 1.2)
    # le décompte : le tic-tac s'affole, le Chef ronfle ; à zéro, la couronne saute
    t = tCd; i = 0
    while t < tOut - 0.05: M.add(t, declic(1500 if i % 2 else 1250, 0.05, 60 + i, metal=False), gain=0.16 + 0.12 * (t - tCd) / (tOut - tCd), pan=-0.3); t += 0.3 - 0.2 * (t - tCd) / (tOut - tCd); i += 1
    for k in range(2): M.add(tCd + 0.5 + k * 1.05, glisse(88, 124, 0.5, harm=(1, 0.6, 0.4, 0.3), a=0.2, r=0.2), gain=0.17, pan=PAN['owl'])
    S(tOut, 'energie_vide', 0.8, -0.3); S(tOut, 'malus', 0.24, -0.3); M.add(tOut, souffle(0.45, 600, 2600, 61, pic=0.5), gain=0.2, pan=-0.15); S(tOut + 0.43, 'vote_resultat', 0.5, PAN['rat'])
    S(tOv, 'indice', 0.3, DR)
    # le Chef peut mentir
    M.add(tLie, grondement(tLieEnd - tLie, 13, 30, 100) * np.interp(np.arange(int((tLieEnd - tLie) * SR)) / SR, [0, 0.4, tLieEnd - tLie - 0.4, tLieEnd - tLie], [0, 1, 1, 0]), gain=0.26, pan=-0.3)
    S(tLie + 0.1, 'murmure', 0.4, -0.3, 0.8); S(tLie + 0.8, 'onglet', 0.35, -0.2, 0.7); M.add(tLie + 0.85, voix('toad'), gain=0.2, pan=-0.2, rate=0.7); S(tLie + 1.3, 'malus', 0.26, DR)
    S(tMv2 + 0.32, 'debut_tour', 0.45, DR); S(tMv2 + 0.34, 'gros_coup', 0.4, DR)
    # ---- F. Le combat
    page(tF)
    for i in range(2): S(tF + 0.35 + i * 0.16, 'ange_elan', 0.36, DR - 0.1 + 0.25 * i)
    for i in range(2): S(tF + 1.0 + i * 0.14, 'viser', 0.2, DR - 0.1 + 0.25 * i)
    S(tHand - 0.05, 'melange', 0.3, -0.3)
    for i in range(5): S(tHand + i * 0.05, 'carte_pioche', 0.22, -0.5 + 0.12 * i, 1.0 + 0.05 * i)
    S(tArm - 0.3, 'carte_prise', 0.4, -0.4); S(tArm, 'carte_jouee', 0.4, PAN['toad']); S(tArm + 0.14, 'armure', 0.5, PAN['toad'])
    S(tAtk - 0.6, 'carte_prise', 0.4, -0.3); S(tAtk, 'carte_jouee', 0.4, 0.0); M.add(tAtk, glisse(300, 1400, 0.1, harm=(1, 0.5, 0.3)), gain=0.2); S(tAtk + 0.1, 'coup_2', 0.55, DR - 0.1); M.add(tAtk - 0.05, voix('toad'), gain=0.22, pan=PAN['toad'])
    for i, (t, nme, f, c) in enumerate([(tAll, 'rat', 0, 'coup_1'), (tAll + 0.16, 'owl', 0, 'coup_3'), (tAll + 0.32, 'snake', 1, 'coup_2'), (tAll2, 'snake', 1, 'coup_1'), (tAll2 + 0.12, 'toad', 1, 'coup_2'), (tAll2 + 0.24, 'rat', 1, 'coup_3'), (tAll2 + 0.36, 'owl', 1, 'gros_coup')]):
        S(t, 'carte_jouee', 0.34, PAN[nme], 1.0 + 0.06 * (i % 3)); M.add(t + 0.02, voix(nme, i), gain=0.15, pan=PAN[nme]); S(t + 0.26, c, 0.46, DR - 0.1 + 0.25 * f)
    S(tAll + 0.16 + 0.26 + 0.12, 'mort_ange', 0.5, DR - 0.1); S(tAll2 + 0.36 + 0.26 + 0.12, 'mort_ange', 0.5, DR + 0.15); S(tAll2 + 0.36 + 0.3, 'coup_de_grace', 0.34, DR)
    S(tFoe, 'ange_elan', 0.4, DR + 0.15); M.add(tFoe + 0.22, trompe(0.5), gain=0.2, pan=DR + 0.15); S(tHit, 'coup_ange', 0.85, -0.3); M.add(tHit, choc(0.6, 110, 44, 66, 0.5), gain=0.5, pan=-0.3); S(tHit, 'pare', 0.6, PAN['toad']); S(tHit + 0.1, 'armure_brisee', 0.3, PAN['toad'])
    S(tWin - 0.1, 'victoire', 0.3); S(tWin + 0.12, 'butin', 0.3, DR); S(tPick, 'butin_choisi', 0.4, DR); S(tPick + 0.55, 'carte_pioche', 0.36, -0.1)
    # ---- G. La vie est rare ; le Carole Hotel
    page(tG); S(tG + 0.3, 'carte_refusee', 0.4, -0.3); S(tG + 0.55, 'hotel_cloche', 0.2, DR, 1.25)
    for i, nme in enumerate(HEROES): S(tG + 0.62 + i * 0.07, 'vote', 0.36, PAN[nme], 0.95 + 0.07 * i)
    for i in range(3): S(tG + 1.1 + i * 0.35 + 0.26, 'etape', 0.36, DR)
    page(tHo); M.add(tHo + 0.3, grincement(0.6, 80, 130, 71), gain=0.26, pan=DR); M.add(tHo + 0.75, choc(0.4, 100, 50, 72, 0.4), gain=0.3, pan=DR); M.add(tHo + 0.55, grincement(0.5, 300, 420, 73), gain=0.1, pan=DR)
    S(tBell - 0.03, 'clic', 0.6, DR); S(tBell, 'hotel_cloche', 0.6, DR)
    S(tHeal + 0.3, 'soin', 0.5, -0.3)
    for k in range(3): M.add(tSleep + 0.3 + k * 0.5, glisse(92 + 8 * k, 130, 0.42, harm=(1, 0.6, 0.4, 0.3), a=0.2, r=0.18), gain=0.12, pan=-0.5 + 0.3 * k)
    S(tKey, 'onglet', 0.35, DR); M.add(tKey + 0.05, scintille(0.35, 74, 2200, 5200, n=10), gain=0.1, pan=DR)
    S(tPay - 0.03, 'clic', 0.6, DR - 0.1); S(tPay + 0.1, 'or', 0.45, 0.1); S(tPay + 0.45, 'achat', 0.34, DR); S(tHeal2 + 0.3, 'soin', 0.5, -0.3)
    # ---- H. La Nuit
    page(tH)
    for i in range(3): S(tH + 0.3 + i * 0.32 + 0.26, 'etape', 0.36, DR)
    M.add(tN - 0.1, choc(1.4, 80, 32, 81, 0.4), gain=0.5); M.add(tN, grondement(2.3, 14, 26, 90) * np.interp(np.arange(int(2.3 * SR)) / SR, [0, 0.3, 1.9, 2.3], [0, 1, 1, 0]), gain=0.3); S(tN, 'presage', 0.4, DR, 0.75)
    S(tN + 0.5, 'ange_elan', 0.45, DR, 0.85); S(tN + 0.95, 'malus', 0.26, DR); M.add(tN + 1.5, souffle(0.4, 2400, 500, 82, pic=0.5), gain=0.24, pan=DR); S(tN + 1.85, 'gros_coup', 0.5, DR); S(tN + 1.85, 'debut_tour', 0.4, DR)
    # ---- I. Le tribunal
    page(tI); S(tI + 0.35, 'tribunal', 0.6, DR)
    for i, nme in enumerate(HEROES): S(tBal + i * 0.12, 'vote', 0.4, PAN[nme], 0.95 + 0.07 * i); M.add(tBal + i * 0.12 + 0.05, voix(nme, i), gain=0.14, pan=PAN[nme]); S(tUrn + i * 0.14 + 0.36, 'carte_defausse', 0.4, DR)
    M.add(tUrn + 1.0, roulement(tVa - tUrn - 1.0, 83), gain=0.26, pan=DR)
    S(tVa, 'accuse', 0.75, DR - 0.15); S(tVa + 0.3, 'bonus', 0.5, DR - 0.15); S(tVa + 0.02, 'vote_resultat', 0.5, DR)
    S(tVb, 'vote_resultat', 0.5, DR + 0.15, 0.8); S(tVb + 0.06, 'malus', 0.5, DR + 0.15); M.add(tVb, choc(0.5, 90, 40, 67, 0.4), gain=0.4, pan=DR + 0.15); S(tVb + 0.6, 'murmure', 0.5, -0.35, 0.8)
    # ---- J. La dernière Porte
    page(tJ)
    for i in range(2): S(tJ + 0.35 + i * 0.2, 'palier', 0.3, DR, 1.0 + 0.12 * i)
    S(tJ + 0.78, 'clic', 0.5, DR)
    M.add(tJ + 0.9, grondement(2.6, 15, 28, 95) * np.interp(np.arange(int(2.6 * SR)) / SR, [0, 0.4, 2.2, 2.6], [0, 1, 1, 0]), gain=0.3, pan=-0.3)
    S(tJ + 1.43, 'possession', 0.42, -0.3, 1.25); M.add(tJ + 1.75, souffle(0.42, 500, 3200, 84, pic=0.6), gain=0.3, pan=0.0)
    M.add(tJ + 2.15, choc(1.2, 96, 34, 85, 0.6), gain=0.6, pan=DR); S(tJ + 2.15, 'coup_ange', 0.4, DR, 0.75); S(tJ + 2.55, 'debut_tour', 0.45); S(tJ + 2.57, 'gros_coup', 0.45)
    # ---- K. Les héros se changent en cartes (un par temps), puis le Livre se referme
    M.add(tK - 0.2, souffle(0.5, 2600, 400, 86), gain=0.26)
    for i, (n, tp) in enumerate(zip(HEROES, tP)):
        pan = -0.5 + 0.3 * i
        M.add(tp - 0.16, voix(n, 70 + i), gain=0.22, pan=pan); M.add(tp, souffle(0.3, 500, 2800, 170 + i, pic=0.6), gain=0.2, pan=pan)          # il s'accroupit, il saute
        S(tp + JUMP / 2, 'carte_pioche', 0.5, pan, 1.0 + 0.13 * i); M.add(tp + JUMP / 2, declic(2500 + 400 * i, 0.09, 174 + i), gain=0.22, pan=pan)   # il devient sa carte
        M.add(tp + JUMP / 2, scintille(0.4, 178 + i, 2200, 5200, n=8), gain=0.09, pan=pan)
        M.add(tp + JUMP, choc(0.2, 170, 80, 182 + i, 0.5), gain=0.3, pan=pan); S(tp + JUMP, 'carte_jouee', 0.22, pan, 1.3)                             # la carte se pose sur la page
    M.add(tQ + 0.3, grincement(1.3, 110, 70, 87), gain=0.3, pan=0.1); M.add(tQ + 0.6, papier(0.9, 88), gain=0.3, pan=0.1)
    for i in range(4):                                                    # les cartes tombent à la renverse, celle du pli d'abord (livre animé)
        tf = tQ + 0.42 + (3 - i) * 0.14; pan = -0.5 + 0.3 * i
        M.add(tf + 0.08, papier(0.2, 194 + i), gain=0.2, pan=pan); S(tf + 0.28, 'carte_jouee', 0.3, pan, 1.5 - 0.1 * i); M.add(tf + 0.3, choc(0.12, 240, 120, 198 + i, 0.4), gain=0.24, pan=pan)
    M.add(tQ + 1.6, choc(1.5, 86, 30, 89, 0.7), gain=0.75); M.add(tQ + 1.6, papier(0.3, 90), gain=0.4)
    S(tQ + 1.95, 'presage', 0.45, 0.05, 0.7); S(tQ + 2.0, 'murmure', 0.4, 0.05, 0.7)
    for f, w in [(82.4, 1.0), (123.5, 0.5), (164.8, 0.3)]: M.add(tQ + 1.9, cloche(f, 1.7, (1, 2.0, 3.0), (1, 0.3, 0.1)), gain=0.2 * w)
    M.buf *= MASTER
    if ecrire: M.write('out/intro.wav', 0.89)
    return M


if __name__ == '__main__':
    M = construire()
    rms = lambda b, s, d=4: float(np.sqrt((b[int(s * SR):int((s + d) * SR)] ** 2).mean()))
    mu = construire(musique_seule=True).buf * 1.4; fx = construire(sans_musique=True, ecrire=False).buf
    print('tranche  musique  bruits')
    for s in range(0, int(DUR), 4): print('%3d s    %.3f    %.3f' % (s, rms(mu, s), rms(fx, s)))
    print('la fin, par demi-seconde (musique, bruits) :')
    for s in np.arange(84.0, DUR, 0.5): print('%.1f s   %.3f   %.3f' % (s, rms(mu, s, 0.5), rms(fx, s, 0.5)))

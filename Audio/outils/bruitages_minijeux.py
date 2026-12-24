#!/usr/bin/env python3
"""Les bruits des événements en mini-jeux (demande de Loïc du 24 déc.) : la planche qui grave une lettre, la bougie soufflée, la pierre qui racle,
le cri de la statue, la neige de la télévision, le rideau de fer, ce qui gratte à la porte ; la bande, le téléphone et sa voix, le noir, le projecteur,
le cactus en carton. Mêmes outils que bruitages_foire.py (numpy seul).
Usage : python3 Audio/outils/bruitages_minijeux.py Unity/Assets/_Project/Resources/Audio/Sons"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bruitages_foire import SR, t, env, decay, ton, bruit, filtre, glisse, pose, echo, cloche, orgue, ecrire, meta

S = {}
# l'entrée : une porte qui grince, puis trois coups de cloche d'hôtel dans le grave
grince = filtre(np.sign(np.sin(2 * np.pi * np.cumsum(38 + 26 * np.sin(2 * np.pi * 0.7 * t(1.1)) ** 2) / SR)) * (0.6 + 0.4 * np.sin(2 * np.pi * 3 * t(1.1))), 500, 2600)
S['mini_entree'] = pose(2.6, [(0.0, env(grince, 0.1, 0.3), 0.5), (0.9, cloche(196, 1.5, 0.6), 0.7), (1.25, cloche(185, 1.3, 0.6), 0.6)])
# quelqu'un crie : une syllabe de dessin animé (l'écran change la hauteur pour chacun)
S['mini_cri'] = pose(0.32, [(0.0, env(filtre(glisse(250, 390, 0.12, (1, 0.8, 0.6, 0.5, 0.3)), 250, 2600), 0.01, 0.04), 0.9), (0.11, env(filtre(glisse(400, 300, 0.18, (1, 0.8, 0.6, 0.5, 0.3)), 300, 2400), 0.01, 0.1), 0.9)])
# une lettre se grave : le bois brûle, une note juste
S['mini_lettre'] = pose(1.0, [(0.0, env(filtre(bruit(0.35, 101), 1800, 9000) * decay(0.35, 0.09)), 0.5), (0.04, cloche(659, 0.9, 0.3), 0.6), (0.14, cloche(988, 0.8, 0.28), 0.5)])
# la bougie : un souffle, puis un accord faux
S['mini_souffle'] = pose(1.3, [(0.0, env(filtre(bruit(0.6, 102), 200, 2400) * np.sin(np.pi * np.linspace(0, 1, int(0.6 * SR))) ** 2, 0.05, 0.2), 0.9), (0.35, orgue(110, 0.85, faux=0.01) + orgue(117, 0.85), 0.3)])
# de la pierre racle le tapis
racle = filtre(bruit(0.9, 103), 60, 900) * (0.55 + 0.45 * np.sign(np.sin(2 * np.pi * 11 * t(0.9) + 2 * np.sin(2 * np.pi * 2 * t(0.9)))))
S['mini_pierre'] = pose(1.0, [(0.0, env(racle, 0.06, 0.2), 1.0), (0.0, env(filtre(bruit(0.9, 104), 1200, 3200) * np.linspace(0.2, 0.5, int(0.9 * SR)), 0.1, 0.25), 0.25)])
# la statue est là
S['mini_cri_pierre'] = pose(1.8, [(0.0, env(filtre(glisse(620, 980, 0.35, (1, 0.9, 0.8, 0.6, 0.4)) + glisse(655, 1040, 0.35, (1, 0.8, 0.6)), 300, 7000), 0.005, 0.05), 0.5),
                                  (0.33, env(filtre(glisse(980, 420, 1.2, (1, 0.9, 0.7, 0.5)) + glisse(1040, 450, 1.2, (1, 0.8, 0.6)), 250, 6000) * decay(1.2, 0.5), 0.005, 0.3), 0.5),
                                  (0.0, env(glisse(90, 38, 1.2) * decay(1.2, 0.4)), 1.0), (0.0, env(filtre(bruit(0.2, 105), 100, 6000) * decay(0.2, 0.05)), 0.8)])
# la télévision : un souffle de neige
S['mini_neige'] = env(filtre(bruit(0.45, 106), 900, 9000) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 23 * t(0.45)))) * decay(0.45, 0.2), 0.003, 0.1)
# le rideau de fer : des lames qui défilent, un choc
S['mini_rideau'] = pose(0.8, [(k * 0.035, env(filtre(bruit(0.05, 110 + k), 500, 5000) * decay(0.05, 0.012)), 0.5 + 0.03 * k) for k in range(9)]
                             + [(0.33, env(glisse(130, 55, 0.3) * decay(0.3, 0.09)), 1.0), (0.33, env(filtre(bruit(0.2, 120), 300, 4000) * decay(0.2, 0.04)), 0.7), (0.33, ton(410, 0.4, 0.09, (1, 0.7, 0.5)), 0.2)])
# des ongles sur du bois
S['mini_gratte'] = pose(1.1, [(d + k * 0.018, env(filtre(bruit(0.09, 130 + k + int(d * 50)), 1200, 6500) * decay(0.09, 0.03), 0.004, 0.03), 0.6) for d in (0.0, 0.34, 0.62) for k in range(6)])
# la lampe : un déclic, un sifflement qui monte
S['mini_flash'] = pose(0.9, [(0.0, env(filtre(bruit(0.04, 140), 1000, 9000) * decay(0.04, 0.008)), 1.0), (0.03, env(glisse(2400, 5200, 0.8) * decay(0.8, 0.35), 0.02, 0.2), 0.16)])

# ---- lot 2 : la Cassette Maudite, l'Effet Mandela, Zone 51
# la bande démarre : la trappe avale la cassette, deux déclics, le moteur prend sa vitesse
S['mini_bande'] = pose(1.5, [(0.0, env(filtre(bruit(0.12, 201), 200, 2600) * decay(0.12, 0.03)), 0.8), (0.16, env(filtre(bruit(0.05, 202), 800, 6000) * decay(0.05, 0.01)), 0.9), (0.3, env(filtre(bruit(0.05, 203), 500, 5000) * decay(0.05, 0.012)), 1.0),
                             (0.34, env(glisse(60, 118, 1.1, (1, 0.6, 0.45, 0.3)), 0.15, 0.4), 0.35), (0.34, env(filtre(bruit(1.1, 204), 2500, 9000) * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * t(1.1))), 0.2, 0.4), 0.14)])
# une image saute à la suivante
S['mini_saut'] = pose(0.35, [(0.0, env(filtre(bruit(0.16, 205), 1200, 9500) * decay(0.16, 0.05)), 0.7), (0.0, env(glisse(880, 160, 0.14, (1, 0.5)) * decay(0.14, 0.05)), 0.35), (0.12, env(filtre(bruit(0.2, 206), 3000, 9500) * decay(0.2, 0.06)), 0.3)])
# le téléphone : un marteau entre deux timbres, une vieille sonnerie de bakélite
timbre = sum(a * ton(f, 0.95, 0.5, (1, 0.35)) for f, a in ((1180, 1.0), (1415, 0.9), (2790, 0.35), (3320, 0.3)))
S['mini_telephone'] = env(timbre * (0.35 + 0.65 * np.abs(np.sin(2 * np.pi * 11.5 * t(0.95)))) + 0.25 * filtre(bruit(0.95, 207), 2500, 8000) * (np.sin(2 * np.pi * 23 * t(0.95)) > 0.6), 0.005, 0.18)
# on décroche : le combiné, le fourreau, puis le souffle de la ligne
S['mini_decroche'] = pose(0.8, [(0.0, env(filtre(bruit(0.07, 208), 400, 4200) * decay(0.07, 0.018)), 1.0), (0.09, env(filtre(bruit(0.06, 209), 700, 6000) * decay(0.06, 0.014)), 0.8), (0.14, env(filtre(bruit(0.6, 210), 300, 3000), 0.1, 0.3), 0.16)])
# la voix au bout du fil : elle parle, mais ce ne sont pas des mots (deux formants qui changent de voyelle, un souffle, la ligne)
def voix(d, f0, graine):
    n = int(d * SR); r = np.random.default_rng(graine); k = 7; out = np.zeros(n)
    hauteur = f0 * (1 + 0.05 * np.interp(np.linspace(0, k, n), np.arange(k + 1), r.uniform(-1, 1, k + 1)) - 0.12 * np.linspace(0, 1, n)); ph = 2 * np.pi * np.cumsum(hauteur) / SR
    src = sum(np.sin(h * ph) / h for h in range(1, 22)) + 0.35 * bruit(d, graine + 1)
    for i in range(k):
        a, b = int(i * n / k), int((i + 1) * n / k); lo = 0 if i == 0 else int(0.012 * SR); seg = src[max(0, a - lo):b]; f1, f2 = [(310, 2100), (640, 1150), (430, 800), (520, 1750), (300, 900), (720, 1300)][r.integers(6)]
        v = filtre(seg, f1 * 0.8, f1 * 1.25) + 0.7 * filtre(seg, f2 * 0.88, f2 * 1.14); m = len(v); e = np.minimum(1, np.minimum(np.arange(m) / (0.03 * SR), (m - np.arange(m)) / (0.05 * SR))); out[max(0, a - lo):b] += v * e * (0.5 if r.random() < 0.2 else 1)
    return out / max(1e-6, np.abs(out).max())
S['mini_voix'] = env(echo(filtre(voix(1.5, 92, 211), 300, 3200), 0.13, 3, 0.35)[:int(1.9 * SR)], 0.03, 0.4)
# le noir : l'interrupteur, et tout ce qui ronronnait s'arrête
S['mini_noir'] = pose(1.4, [(0.0, env(filtre(bruit(0.05, 220), 500, 7000) * decay(0.05, 0.01)), 1.0), (0.02, env(glisse(180, 34, 1.2, (1, 0.6, 0.4, 0.2)) * decay(1.2, 0.5)), 0.8)])
# la lumière revient en tremblant : trois claquements de néon, un ronflement
S['mini_lumiere'] = pose(0.9, [(x, env(filtre(bruit(0.05, 221 + i), 1500, 9500) * decay(0.05, 0.012)), 0.8) for i, x in enumerate((0.0, 0.09, 0.22))] + [(0.22, env(ton(100, 0.6, 0.5, (1, 0.8, 0.6, 0.5, 0.4, 0.3)), 0.02, 0.4), 0.22), (0.22, cloche(1320, 0.5, 0.2), 0.2)])
# le projecteur : un contacteur, un transformateur, un moteur qui tourne
S['mini_projecteur'] = pose(1.7, [(0.0, env(glisse(120, 50, 0.22) * decay(0.22, 0.07)), 1.0), (0.0, env(filtre(bruit(0.14, 230), 300, 5200) * decay(0.14, 0.03)), 0.9), (0.05, env(ton(100, 1.6, 1.5, (1, 0.7, 0.8, 0.3, 0.4)), 0.02, 0.5), 0.3), (0.05, env(glisse(210, 330, 1.6, (1, 0.4)), 0.3, 0.5), 0.12)])
# pris dans la lumière : deux coups de sirène
S['mini_sirene'] = pose(1.1, [(x, env(glisse(430, 760, 0.26, (1, 0.7, 0.5, 0.35)), 0.02, 0.03), 0.55) for x in (0.0, 0.5)] + [(x + 0.26, env(glisse(760, 430, 0.22, (1, 0.7, 0.5, 0.35)), 0.01, 0.05), 0.5) for x in (0.0, 0.5)])
# le guetteur voit bouger le garde : une corde pincée, sèche, à l'oreille
S['mini_alerte'] = pose(0.6, [(0.0, env(glisse(520, 780, 0.09, (1, 0.6, 0.4))), 0.8), (0.1, env(ton(1040, 0.4, 0.12, (1, 0.5, 0.3)) + ton(1100, 0.4, 0.12, (1, 0.5)), 0.003, 0.15), 0.6)])
# le cactus en carton se plante ; un pas dans le sable
S['mini_cactus'] = pose(0.4, [(0.0, env(filtre(bruit(0.09, 240), 250, 1900) * decay(0.09, 0.03)), 1.0), (0.03, env(glisse(240, 130, 0.12, (1, 0.5)) * decay(0.12, 0.04)), 0.7), (0.1, env(ton(180, 0.25, 0.07, (1, 0.6, 0.2)) * (1 + 0.6 * np.sin(2 * np.pi * 17 * t(0.25)))), 0.35)])
S['mini_pas'] = pose(0.16, [(0.0, env(filtre(bruit(0.12, 241), 500, 3800) * decay(0.12, 0.03), 0.004, 0.03), 0.8), (0.0, env(glisse(120, 70, 0.08) * decay(0.08, 0.02)), 0.6)])

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    for k, x in S.items():
        f = os.path.join(out, k + '.wav'); x = np.asarray(x, dtype=np.float64); kk = int(0.03 * SR); x[-kk:] *= np.linspace(1, 0, kk)
        ecrire(f, x); meta(f, os.path.join(out, 'manchot_piece.wav.meta')); print(k, '%.2f s' % (len(x) / SR))

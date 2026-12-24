#!/usr/bin/env python3
"""Les bruits des événements en mini-jeux (demande de Loïc du 24 déc.) : la planche qui grave une lettre, la bougie soufflée, la pierre qui racle,
le cri de la statue, la neige de la télévision, le rideau de fer, ce qui gratte à la porte. Mêmes outils que bruitages_foire.py (numpy seul).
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

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    for k, x in S.items():
        f = os.path.join(out, k + '.wav'); x = np.asarray(x, dtype=np.float64); kk = int(0.03 * SR); x[-kk:] *= np.linspace(1, 0, kk)
        ecrire(f, x); meta(f, os.path.join(out, 'manchot_piece.wav.meta')); print(k, '%.2f s' % (len(x) / SR))

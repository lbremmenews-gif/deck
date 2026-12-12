# Le bruit du Livre du menu principal qui s'ouvre (clic sur l'œil) et qui se referme (Échap), calé sur TitleMenu.Book.cs :
# ouverture en 1,7 s (la couverture se lève à 0,18 s, se pose à gauche à 1,25 s), fermeture en 1,35 s (elle se lève à gauche à 0,2 s,
# retombe sur la page de droite à 1,1 s). Une charnière qui grince un peu, l'air que brasse la couverture (de droite à gauche, ou l'inverse),
# les pages qui frémissent, le carton qui se pose.
#   python3 son_livre_menu.py            écrit Resources/Audio/Sons/livre_ouvre.wav et livre_ferme.wav
import os, sys, uuid
import numpy as np
from son import *


def panne(x, p0, p1):
    """un son mono qui glisse de p0 à p1 (-1 gauche, 1 droite), en stéréo"""
    n = len(x); p = np.linspace(p0, p1, n); a = (p + 1) * np.pi / 4
    return np.stack([x * np.cos(a) * 1.414, x * np.sin(a) * 1.414], 1)


def livre(lift, land, total, cote, seed):
    """cote : +1, la couverture part de la droite (ouverture) ; -1, elle part de la gauche (fermeture)"""
    M = Mix(total)
    # la charnière : un petit grincement grave quand le carton se décolle
    M.add(lift - 0.06, grincement(0.5, 85, 135, seed), gain=0.16, pan=0.25 * cote)
    M.add(lift - 0.04, papier(0.22, seed + 1), gain=0.1, pan=0.3 * cote)
    # l'air brassé : un souffle qui culmine quand la couverture passe la verticale, et qui passe d'un côté à l'autre
    d = land - lift
    M.add(lift + 0.05, panne(souffle(d, 200, 1500, seed + 2, pic=0.62), 0.45 * cote, -0.45 * cote), gain=0.34)
    M.add(lift + d * 0.45, papier(0.45, seed + 3), gain=0.12, pan=0.1 * cote)
    # le carton se pose : un choc sourd, la claque du papier, et les pages qui se tassent
    M.add(land - 0.02, choc(0.55, 125, 48, seed + 4, 0.75), gain=0.62, pan=-0.35 * cote)
    M.add(land - 0.015, papier(0.26, seed + 5), gain=0.24, pan=-0.35 * cote)
    M.add(land + 0.02, son('carte_defausse'), gain=0.16, rate=0.72, pan=-0.3 * cote)
    return M


if __name__ == '__main__':
    for name, (lift, land, total, cote, seed) in {'livre_ouvre': (0.18, 1.25, 1.85, 1, 900), 'livre_ferme': (0.2, 1.1, 1.6, -1, 920)}.items():
        path = os.path.join(SONS, name + '.wav')
        livre(lift, land, total, cote, seed).write(path, niveau=0.85)
        meta = path + '.meta'
        if not os.path.exists(meta):
            model = open(os.path.join(SONS, 'onglet.wav.meta'), encoding='utf-8').read()
            open(meta, 'w', encoding='utf-8').write('\n'.join('guid: ' + uuid.uuid4().hex if l.startswith('guid: ') else l for l in model.split('\n')))

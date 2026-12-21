#!/usr/bin/env python3
"""Les bruits du Diable de la chambre 145, dans le hall du Carole Hotel (demande de Loïc du 12 déc.) : son « pssst » par l'entrebâillement,
la porte 145 qui grince quand on l'ouvre, son petit rire grave, la plume qui gratte et l'encre qui grésille quand on signe.
Tirés des mêmes sons que les films du pacte (atelier des cinématiques : Docs/maquette-vfx/cinematiques/son_pacte.py et son.py), pour que
le hall et les films se répondent. Mono, 44,1 kHz, 16 bits, comme les autres bruits du jeu ; chaque fichier finit en fondu.
Écrit le .meta d'un son nouveau (copié sur celui de manchot_piece, un guid neuf) ; un .meta déjà là est gardé.
Usage : python3 Audio/outils/bruitages_diable.py Unity/Assets/_Project/Resources/Audio/Sons"""
import os, sys, wave, uuid
import numpy as np

ICI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.normpath(os.path.join(ICI, '../../Docs/maquette-vfx/cinematiques')))
from son import SR, son, souffle, grincement, choc, declic, papier, echo, bande, bruit, env   # noqa: E402
from son_pacte import psst, rire                                                          # noqa: E402


def pose(n, parts):
    """mélange mono : parts = [(instant en s, son, gain), …] dans un tampon de n secondes"""
    b = np.zeros(int(n * SR))
    for t, x, g in parts:
        x = np.asarray(x, dtype=np.float64)
        if x.ndim == 2: x = x.mean(1)
        i0 = int(t * SR); m = min(len(x), len(b) - i0)
        if m > 0: b[i0:i0 + m] += x[:m] * g
    return b


def ecrire(path, x, niveau=0.85):
    x = np.tanh(x * 1.1) / 1.1
    pk = np.abs(x).max() or 1.0
    x = x * (niveau / pk)
    k = int(0.03 * SR); x[-k:] *= np.linspace(1, 0, k)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())


S = {}
# « Pssst… » : deux fois, la seconde plus bas, avec un petit claquement de langue
S['diable_pssst'] = pose(1.5, [(0.0, psst(902), 1.0), (0.04, declic(1400, 0.06, 903, metal=False), 0.12), (0.8, psst(905), 0.6)])
# la porte 145 qui s'ouvre : le grincement des gonds, un souffle chaud qui sort de la chambre, le battant qui touche le mur
S['diable_porte'] = pose(1.3, [(0.0, grincement(0.55, 160, 120, 910), 1.0), (0.06, souffle(0.7, 300, 1600, 911, pic=0.3), 0.55),
                               (0.62, choc(0.5, 150, 60, 912, 0.4), 0.45)])
# le rire grave du Diable : « hé, hé, hé », un peu d'écho de chambre
_r = rire(3, 112, 915, 0.15)
S['diable_rire'] = pose(1.4, [(0.0, echo(_r, 0.09, 3, 0.35), 1.0)])
# la signature : la plume qui gratte, puis l'encre qui grésille (le contrat s'embrase dans le film qui suit)
_plume = son('plume')
S['diable_plume'] = pose(1.6, [(0.0, papier(0.25, 920), 0.35), (0.12, _plume, 1.0), (0.95, souffle(0.5, 400, 4000, 941, pic=0.2), 0.55),
                               (0.95, choc(0.45, 140, 60, 940, 0.4), 0.35)])

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    modele = os.path.join(out, 'manchot_piece.wav.meta')
    for k, x in S.items():
        f = os.path.join(out, k + '.wav')
        ecrire(f, x)
        if not os.path.exists(f + '.meta') and os.path.exists(modele):
            m = open(modele, encoding='utf-8').read()
            import re
            m = re.sub(r'guid: [0-9a-f]{32}', 'guid: ' + uuid.uuid4().hex, m)
            open(f + '.meta', 'w', encoding='utf-8').write(m)
        print(k, '%.2f s' % (len(x) / SR))

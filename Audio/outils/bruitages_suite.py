#!/usr/bin/env python3
"""Les bruits de la Suite présidentielle de Napoléon, au bout du couloir du Carole Hotel (Chef de l'étage, demande de Loïc du 13 déc. au soir) :
la fanfare de mirliton qui crachote quand on passe devant la double porte dorée, la porte qui s'ouvre sur sa fanfare, et la couronne qu'on se pose
soi-même (un « ta-da » de mirliton, le coussin de velours, un tintement de fer-blanc).
Le mirliton : une dent de scie qui hésite (vibrato, fausse note), passée dans un bourdonnement de papier (le « bzz » de la membrane) et deux
formants de voix nasillarde. Mono, 44,1 kHz, 16 bits, comme les autres bruits du jeu ; chaque fichier finit en fondu.
Écrit le .meta d'un son nouveau (copié sur celui de manchot_piece, un guid neuf) ; un .meta déjà là est gardé.
Usage : python3 Audio/outils/bruitages_suite.py Unity/Assets/_Project/Resources/Audio/Sons"""
import os, re, sys, uuid
import numpy as np

ICI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ICI)
sys.path.insert(0, os.path.normpath(os.path.join(ICI, '../../Docs/maquette-vfx/cinematiques')))
from son import SR, grincement, choc, declic, papier, echo, bande, bruit, env, rng   # noqa: E402
from bruitages_diable import pose, ecrire                                          # noqa: E402


def mirliton(notes, seed=1, faux=0.0):
    """notes = [(fréquence en Hz, durée en s), …] ; faux : de combien la dernière note déraille (demi-tons)"""
    r = rng(seed); parts = []
    for i, (f, d) in enumerate(notes):
        n = int(d * SR); t = np.arange(n) / SR
        ff = f * (1 + 0.012 * np.sin(2 * np.pi * 5.6 * t) + 0.004 * r.standard_normal())
        if faux and i == len(notes) - 1: ff = ff * 2 ** (faux * np.clip(t / d - 0.4, 0, 1) / 12)
        ph = np.cumsum(ff) / SR; saw = 2 * (ph % 1) - 1
        buzz = np.sign(saw) * np.abs(saw) ** 0.35 + 0.35 * bande(r.standard_normal(n), 1800, 6000) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * ph)))
        x = 0.9 * bande(buzz, 500, 1100, 0.6) + 0.6 * bande(buzz, 1300, 2400, 0.6) + 0.15 * buzz
        x *= env(n, 0.02, min(0.08, d * 0.4), 1.2)
        parts.append(x)
        parts.append(np.zeros(int(0.035 * SR)))
    y = np.concatenate(parts)
    # ça crachote : quelques coupures du souffle
    cut = np.ones_like(y)
    for _ in range(3):
        a = r.integers(0, max(1, len(y) - 1200)); cut[a:a + r.integers(300, 900)] *= 0.25
    return y * cut / (np.abs(y).max() + 1e-9)


G4, C5, E5, G5 = 392.0, 523.3, 659.3, 784.0
S = {}
# en passant : « ta-ta-ta-taaa », la dernière qui déraille
S['suite_fanfare'] = pose(1.6, [(0.0, mirliton([(G4, 0.11), (G4, 0.11), (G4, 0.11), (C5, 0.55)], 31, faux=-0.6), 1.0)])
# la double porte : ses gonds dorés grincent, puis la fanfare complète
S['suite_porte'] = pose(2.1, [(0.0, grincement(0.45, 220, 180, 33), 0.7), (0.05, declic(2400, 0.08, 34, metal=True), 0.25),
                              (0.4, mirliton([(C5, 0.1), (E5, 0.1), (G5, 0.42), (E5, 0.12), (G5, 0.55)], 35), 0.9)])
# la couronne : le coussin de velours (un froissé), le tintement du fer-blanc doré, et le « ta-da »
S['suite_couronne'] = pose(1.8, [(0.0, papier(0.3, 37), 0.25), (0.18, declic(3100, 0.18, 38, metal=True), 0.4),
                                 (0.35, mirliton([(G4, 0.12), (G5, 0.7)], 39), 0.95), (0.35, choc(0.4, 160, 70, 40, 0.3), 0.2)])

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    modele = os.path.join(out, 'manchot_piece.wav.meta')
    for k, x in S.items():
        f = os.path.join(out, k + '.wav')
        ecrire(f, x, 0.55)   # le mirliton est dense : plus bas en crête pour sonner comme les bruits du Diable
        if not os.path.exists(f + '.meta') and os.path.exists(modele):
            m = open(modele, encoding='utf-8').read()
            m = re.sub(r'guid: [0-9a-f]{32}', 'guid: ' + uuid.uuid4().hex, m)
            open(f + '.meta', 'w', encoding='utf-8').write(m)
        print(k, '%.2f s' % (len(x) / SR))

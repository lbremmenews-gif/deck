#!/usr/bin/env python3
"""Les bruits de la scène « Morceau de carte » (26 déc.) : le morceau qui tombe en voltigeant, la claque quand il se pose, l'adhésif qu'on
arrache du dévidoir et qu'on appuie, la note qui complète l'accord du héros, la carte qui tremble, puis qui se refait. Calculés comme les autres (voir
bruitages.py), mais écrits à part : ajouter des clés à bruitages.py changerait le tirage au hasard de tous les bruits qui suivent.
Les temps sont ceux de la scène (Unity, CombatScreen.Unlock.cs : UnFall, UnTremble, UnPeel, UnSnap, UnHeal, UnWhole).
Usage : python3 Audio/outils/bruitages_morceaux.py Unity/Assets/_Project/Resources/Audio/Sons"""
import sys, os, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bruitages as B
from bruitages import SR, t_, env, sine, sweep, lp, hp, bp, mix, room, norm, soft, bell, knock, thud, N

rng = np.random.default_rng(2612)
B.rng = np.random.default_rng(2613)   # room() tire dans le hasard de bruitages.py : on lui donne un tirage à nous, pour que ces bruits ne bougent plus
def noise(d): return rng.uniform(-1, 1, int(SR * d))
def burst(d, f0, f1, k=5.0): return bp(noise(d), f0, f1) * env(d, 0.001, k)

S = {}
# il tombe comme une feuille : l'air qu'il pousse à chaque balancement (les mêmes que Flutter, à l'écran), le papier qui vibre ; puis il plane
_t = t_(1.9); _k = np.clip(_t / 1.6, 0, 1); _sway = np.abs(np.cos(_k * np.pi * 3.1 + 0.6)); _calm = (1 - _k) ** 0.55
_air = lp(noise(1.9), 500 + 2100 * _sway) * _sway ** 1.4 * _calm
_flap = bp(noise(1.9), 1400, 7500) * (0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(17 + 16 * _sway) / SR)) ** 3 * _sway ** 2 * _calm
S['morceau_chute'] = mix((_air, 0, 1.0), (_flap, 0, 0.55), (bp(noise(0.3), 500, 2600) * np.linspace(0, 1, int(SR * 0.3)) ** 2, 1.6, 0.22))

# il se plaque : l'air chassé, la claque du carton, le bois de la table dessous
S['morceau_pose'] = mix((soft(burst(0.07, 700, 7000, 6), 2.4), 0, 0.9), (thud(185, 58, 0.2), 0, 1.0), (knock(240, 0.07), 0.002, 0.45),
                        (lp(noise(0.22), 700.0) * env(0.22, 0.002, 6), 0.004, 0.6), (burst(0.12, 1800, 8000, 4), 0.05, 0.18))

# l'adhésif : on tire (un crépitement serré qui monte), les dents le coupent, le pouce l'appuie (à 0,17 s : c'est là qu'il touche la carte)
_a = t_(0.15); _crackle = (np.sin(2 * np.pi * np.cumsum(150 + 900 * _a) / SR) > 0.35).astype(float)
S['scotch'] = mix((bp(noise(0.15), 1500 + 9000 * _a, 5000 + 26000 * _a) * (0.25 + 0.75 * _crackle) * np.minimum(1, _a / 0.02), 0, 1.0),
                  (soft(burst(0.03, 2500, 11000, 6), 2.2), 0.145, 0.7), (thud(210, 95, 0.09), 0.17, 0.9), (burst(0.05, 500, 3000, 5), 0.17, 0.5))

# une note ronde (ré) ; le jeu la transpose : cinq morceaux, cinq notes
def note(f, d):
    out = np.zeros(int(SR * d))
    for m, g, k in ((1, 1.0, 4.2), (2, 0.42, 6.0), (3, 0.16, 8.0), (4.02, 0.14, 11.0), (6.7, 0.05, 20.0)): out += sine(f * m, d, ph=m) * env(d, 0.003, k) * g
    return out + 0.35 * sine(f * 0.5, d) * env(d, 0.01, 4.5)
S['morceau_note'] = mix((note(N(-7), 1.9), 0, 1.0), (note(N(-7) * 1.003, 1.9), 0.012, 0.35), (knock(1700, 0.02), 0, 0.12))

# le dernier morceau : la carte tremble de plus en plus fort ; à 0,5 s, l'adhésif saute, bout après bout ; à 1,3 s, les morceaux se rejoignent
_r = t_(1.32); _up = (_r / 1.32) ** 1.6
_shiver = bp(noise(1.32), 700, 6000) * (0.35 + 0.65 * np.abs(np.sin(np.pi * 26 * _r))) * _up
_deep = (sine(46 + 30 * _r / 1.32, 1.32) + 0.5 * sine(92.6 + 60 * _r / 1.32, 1.32)) * _up * (0.75 + 0.25 * np.sin(2 * np.pi * 13 * _r))
_rise = sine(N(-19) * 2 ** (_r / 1.32), 1.32) * _up ** 1.5 * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * _r))
_cut = np.minimum(1, (1.32 - _r) / 0.03)
_pops = [(mix((bp(noise(0.05), 1800, 9000) * np.linspace(0.2, 1, int(SR * 0.05)) ** 2, 0, 0.8), (sweep(420 + 45 * i, 1250 + 90 * i, 0.045, 0.7) * env(0.045, 0.001, 5), 0.045, 0.7)), 0.5 + 0.075 * i, 0.55) for i in range(8)]
S['carte_tremble'] = mix((_shiver * _cut, 0, 0.8), (_deep * _cut, 0, 0.55), (_rise * _cut, 0, 0.3), *_pops)

# puis elle se refait : les déchirures se referment en or, une harpe qui monte (ré, mi, la : ces notes vont avec l'accord des deux héros) ; à 0,9 s, le héros est là
_harp = [N(s) for s in (-19, -14, -12, -7, -2, 0, 5, 10, 12, 17, 22, 24, 29)]
_gold = [(note(f, 1.3) + 0.25 * bell(f * 2, 1.3, 0.7, (1, 2.0, 3.01), 7), 0.9 * (i / (len(_harp) - 1)) ** 0.9, 0.2 + 0.016 * i) for i, f in enumerate(_harp)]
_l = t_(1.1); _light = hp(noise(1.1), 5200.0) * np.sin(np.pi * np.clip(_l / 1.1, 0, 1)) ** 2 * (0.6 + 0.4 * np.sin(2 * np.pi * 11 * _l))
_o = t_(2.4); _open = sum(sine(N(s) * (1 + 0.0025 * np.sin(2 * np.pi * 4.6 * _o + s)), 2.4) * g for s, g in ((-19, 0.9), (-12, 0.7), (-7, 0.8), (0, 0.55), (5, 0.4), (12, 0.2))) * np.minimum(1, _o / 0.02) * np.exp(-2.3 * _o)
S['carte_refaite'] = mix(*_gold, (_light, 0, 0.16), (_open, 0.9, 0.42), (thud(120, 42, 0.4, 5), 0.9, 0.75),
                         *[(bell(N(s), 1.6, 0.8, (1, 2.0, 3.01, 5.4), 4), 0.9 + 0.05 * i, 0.16) for i, s in enumerate((17, 24, 29))])

def main(out):
    os.makedirs(out, exist_ok=True)
    for key, x in sorted(S.items()):
        y = norm(room(np.asarray(x, dtype=float)))
        assert np.all(np.isfinite(y)), key
        with wave.open(os.path.join(out, key + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
        print(f'{key:18s} {len(y) / SR:5.2f} s  rms {20 * np.log10(np.sqrt(np.mean(y ** 2)) + 1e-9):6.1f} dB')

if __name__ == '__main__': main(sys.argv[1] if len(sys.argv) > 1 else 'Sons')

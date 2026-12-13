#!/usr/bin/env python3
"""Les bruits des lieux d'événements (10 déc.) : chaîne de balance, vent du champ, ronflement du gardien des archives,
goutte d'huile, feu de camp, grillons, soucoupe, bip du portique ; puis (S2, calculés après) les petits singes du Christ cosmique. Calculés comme les autres (voir bruitages.py),
mais écrits à part : ajouter des clés à bruitages.py changerait le tirage au hasard de tous les bruits qui suivent.
Usage : python3 Audio/outils/bruitages_scenes.py Unity/Assets/_Project/Resources/Audio/Sons"""
import sys, os, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bruitages as B
from bruitages import SR, t_, env, sine, sweep, lp, hp, bp, mix, room, norm, soft, bell, knock, thud, paper, N

rng = np.random.default_rng(1210)
# room() tire dans le hasard de bruitages.py, qui dépend de ses clés : on lui donne un tirage à nous, pour que ces bruits ne bougent plus
B.rng = np.random.default_rng(1211)
def noise(d): return rng.uniform(-1, 1, int(SR * d))

S = {}
# les chaînes de la balance : des maillons qui se cognent, un grincement
S['chaine'] = mix(*[(bell(N(26 + rng.integers(0, 7)), 0.18, 0.9, (1, 2.6, 4.7, 7.1), 12), 0.06 * i + rng.uniform(0, 0.03), 0.6 - 0.05 * i) for i in range(8)],
                  (bp(noise(0.5), 900, 2400) * (0.5 + 0.5 * np.sin(2 * np.pi * 23 * t_(0.5))) * env(0.5, 0.12, 2.5), 0.1, 0.25))
# le vent dans les blés : une rafale qui monte et retombe, le filtre qui bouge avec
_v = t_(2.6); _a = np.sin(np.pi * _v / 2.6) ** 1.6 * (0.8 + 0.2 * np.sin(2 * np.pi * 1.7 * _v))
S['vent'] = mix((lp(noise(2.6), 500.0 + 1300.0 * _a) * _a, 0, 1.0), (bp(noise(2.6), 2500, 7000) * _a ** 2, 0, 0.12))
# le gardien qui dort : on inspire en ronflant, on souffle
_i = t_(1.1); _snore = (0.55 + 0.45 * np.sign(np.sin(2 * np.pi * (34 + 8 * _i) * _i))) * np.sin(np.pi * _i / 1.1) ** 1.5
_o = t_(0.9)
S['ronflement'] = mix((lp(noise(1.1), 700.0) * _snore, 0, 1.0), (sine(68 + 10 * _i, 1.1) * np.sin(np.pi * _i / 1.1) ** 2, 0, 0.35),
                      (bp(noise(0.9), 600, 2600) * np.sin(np.pi * _o / 0.9) ** 2, 1.25, 0.4))
# une goutte d'huile qui tombe sur la pierre
S['goutte'] = mix((sweep(700, 1700, 0.09, 0.6) * env(0.09, 0.001, 5), 0, 0.8), (lp(noise(0.05), 3000.0) * env(0.05, 0.001, 6), 0.0, 0.25), (sweep(1100, 1900, 0.06, 0.6) * env(0.06, 0.001, 6), 0.11, 0.25))
# le feu de camp : un souffle sourd et des bûches qui craquent
_f = t_(1.6)
S['feu'] = mix((lp(noise(1.6), 380.0) * (0.7 + 0.3 * np.sin(2 * np.pi * 0.9 * _f)), 0, 0.8),
               *[(hp(noise(0.012), 1800.0) * env(0.012, 0.0005, 4), rng.uniform(0, 1.55), 0.4 + 0.6 * rng.random()) for _ in range(22)])
# des grillons : trois stridulations
def chirp():
    d = 0.11; t = t_(d); return sine(4600, d) * (np.sin(2 * np.pi * 60 * t) > 0) * env(d, 0.01, 1.5)
S['grillons'] = mix(*[(chirp(), 0.3 * i + 0.14 * (j % 2), 0.7 - 0.1 * j) for i in range(4) for j in range(2)])
# la soucoupe : une note qui ondule, sans bruit de moteur
_u = t_(2.2); _f0 = 520 * (1 + 0.06 * np.sin(2 * np.pi * 5.5 * _u)) * (1 + 0.12 * np.sin(2 * np.pi * 0.45 * _u))
S['ovni'] = mix(((sine(_f0, 2.2) + 0.3 * sine(_f0 * 2.01, 2.2)) * np.minimum(1, _u / 0.4) * np.minimum(1, (2.2 - _u) / 0.5), 0, 0.6), (sine(_f0 * 0.5, 2.2) * np.minimum(1, _u / 0.6) * np.minimum(1, (2.2 - _u) / 0.5), 0, 0.3))
# le portique : un bip sec, carré
_p = t_(0.2); S['bip'] = mix((soft(sine(1250, 0.2), 4) * np.minimum(1, (0.2 - _p) / 0.02) * np.minimum(1, _p / 0.004), 0, 0.5))

# ---------- ajoutés après coup : calculés APRÈS les autres (même tirage pour ceux d'avant, leurs fichiers ne bougent pas)
S2 = {}
# les petits singes du Christ cosmique (10 déc. au soir) : trois ou quatre cris aigus qui montent et redescendent, un rire en cascade
def cri(f0, f1, d, wob=0.05):
    t = t_(d); u = t / d
    f = (f0 + (f1 - f0) * np.sin(np.pi * u) ** 0.8) * (1 + wob * np.sin(2 * np.pi * 31 * t))
    v = sine(f, d) + 0.55 * sine(2 * f, d) + 0.3 * sine(3 * f, d) + 0.12 * lp(noise(d), 3000.0)
    return bp(v, 500, 5200) * np.minimum(1, t / 0.008) * np.sin(np.pi * u) ** 0.6
_calls = []
_st = 0.0
for i in range(7):
    d = 0.07 + 0.05 * rng.random(); f0 = 1050 + 420 * rng.random()
    _calls.append((cri(f0, f0 * (1.35 + 0.35 * rng.random()), d), _st, 0.75 - 0.06 * i))
    _st += d + (0.03 if i % 3 else 0.11) + 0.03 * rng.random()
S2['singes'] = mix(*_calls)

def main(out):
    os.makedirs(out, exist_ok=True)
    for key, x in list(sorted(S.items())) + list(sorted(S2.items())):
        y = norm(room(np.asarray(x, dtype=float)))
        assert np.all(np.isfinite(y)), key
        with wave.open(os.path.join(out, key + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
        print(f'{key:12s} {len(y) / SR:5.2f} s  rms {20 * np.log10(np.sqrt(np.mean(y ** 2)) + 1e-9):6.1f} dB')

if __name__ == '__main__': main(sys.argv[1] if len(sys.argv) > 1 else 'Sons')

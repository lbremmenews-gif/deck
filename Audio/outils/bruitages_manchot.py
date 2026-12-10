#!/usr/bin/env python3
"""Les bruits du Manchot, la machine à sous du hall du Carole Hotel (10 déc.) : la pièce, le bras qu'on tire, les roues qui filent,
chaque roue qui s'arrête, la pièce avalée, la paire, le gain, la cagnotte (des cloches, une pluie de pièces, un chœur d'ange),
le lézard (un sifflement, une morsure). Calculés comme les autres (voir bruitages.py), mais écrits à part : ajouter des clés à
bruitages.py changerait le tirage au hasard de tous les bruits qui suivent.
Usage : python3 Audio/outils/bruitages_manchot.py Unity/Assets/_Project/Resources/Audio/Sons"""
import sys, os, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bruitages as B
from bruitages import SR, t_, env, sine, sweep, lp, hp, bp, mix, room, norm, soft, bell, knock, thud, chord, N

rng = np.random.default_rng(2510)
# room() tire dans le hasard de bruitages.py : on lui donne un tirage à nous, pour que ces bruits ne bougent plus
B.rng = np.random.default_rng(2511)
def noise(d): return rng.uniform(-1, 1, int(SR * d))

def clink(f=None, d=0.22, g=1.0):
    """Une pièce qui tinte : une cloche aiguë, inharmonique, très courte."""
    f = f or N(26 + rng.integers(0, 8))
    return bell(f * rng.uniform(0.985, 1.015), d, 0.9, (1, 2.41, 4.93, 7.3), 10) * g
def coins(n, d, spread, g=0.6):
    """Une pluie de pièces : n tintements sur « spread » secondes, de plus en plus serrés puis qui s'éparpillent."""
    parts = []
    for i in range(n):
        u = i / max(1, n - 1); st = spread * (u ** 0.8) + rng.uniform(0, 0.02)
        parts.append((clink(d=d * rng.uniform(0.7, 1.2)), st, g * (0.55 + 0.45 * rng.random())))
        if rng.random() < 0.35: parts.append((knock(rng.uniform(900, 1600), 0.03), st + 0.004, 0.25))
    return mix(*parts)

S = {}
# la pièce glissée dans la fente : un tintement, elle roule, elle tombe tout au fond
_r = t_(0.24)
S['manchot_piece'] = mix((clink(N(31), 0.25), 0, 0.9),
                         (bp(noise(0.24), 2500, 7000) * (0.5 + 0.5 * np.sin(2 * np.pi * 38 * _r)) * env(0.24, 0.02, 3), 0.05, 0.22),
                         (knock(700, 0.05), 0.27, 0.7), (thud(260, 90, 0.12), 0.27, 0.6), (clink(N(24), 0.18), 0.29, 0.35))
# le bras qu'on tire : un cliquet qui descend, le ressort, le coup sourd en bas
S['manchot_levier'] = mix(*[(knock(1500 - 70 * i, 0.025), 0.03 * i, 0.55) for i in range(9)],
                          (sweep(140, 90, 0.35, 0.6) * env(0.35, 0.01, 3) * 0.5, 0.05, 0.6),
                          (thud(200, 55, 0.2), 0.3, 1.0), (knock(380, 0.06), 0.3, 0.6),
                          (sweep(320, 620, 0.22, 0.8) * env(0.22, 0.01, 4), 0.42, 0.25))
# les roues qui filent : un ronron et un cliquetis rapide qui ralentit ; il s'éteint tout seul (les arrêts passent par-dessus)
_w = t_(2.1); _rate = 34 - 12 * (_w / 2.1)
_tick = (np.sin(2 * np.pi * np.cumsum(_rate) / SR) > 0.93).astype(float)
S['manchot_roues'] = mix((lp(noise(2.1), 900.0) * (0.6 + 0.4 * np.sin(2 * np.pi * 7 * _w)) * np.minimum(1, _w / 0.08) * np.minimum(1, (2.1 - _w) / 0.6), 0, 0.5),
                         (hp(_tick * noise(2.1), 1800.0) * np.minimum(1, (2.1 - _w) / 0.6), 0, 0.9),
                         (sine(95 + 20 * np.sin(2 * np.pi * 7 * _w), 2.1) * 0.3 * np.minimum(1, _w / 0.1) * np.minimum(1, (2.1 - _w) / 0.6), 0, 0.6))
# une roue s'arrête : clac
S['manchot_arret'] = mix((knock(330, 0.09), 0, 1.0), (thud(180, 70, 0.14), 0, 0.8), (knock(1250, 0.02), 0.002, 0.4), (knock(300, 0.05), 0.07, 0.3))
# rien : il avale la pièce (glouc) et fait un petit bruit content
_g = t_(0.3)
S['manchot_rien'] = mix((sweep(420, 120, 0.18, 0.7) * env(0.18, 0.005, 3), 0, 0.8),
                        (lp(noise(0.08), 900.0) * env(0.08, 0.003, 5), 0.05, 0.6),
                        (sweep(260, 620, 0.07, 0.6) * env(0.07, 0.002, 4), 0.2, 0.45),
                        ((sine(130 + 12 * np.sin(2 * np.pi * 5 * _g), 0.3) + 0.4 * sine(260, 0.3)) * np.sin(np.pi * _g / 0.3) ** 2, 0.34, 0.35))
# une paire : deux petites notes, la pièce retombe dans le bac
S['manchot_paire'] = mix((bell(N(19), 0.5, 0.8, (1, 2.0, 3.0), 5), 0, 0.6), (bell(N(24), 0.6, 0.8, (1, 2.0, 3.0), 5), 0.12, 0.6),
                         (clink(N(30), 0.25), 0.3, 0.6), (knock(900, 0.04), 0.31, 0.3))
# un gain : un arpège qui monte et des pièces qui pleuvent dans le bac
S['manchot_gain'] = mix(*[(bell(N(n), 0.7, 0.85, (1, 2.0, 3.0, 4.2), 4), 0.09 * i, 0.55) for i, n in enumerate([12, 16, 19, 24, 28])],
                        (coins(16, 0.2, 0.9, 0.5), 0.45, 1.0))
# la cagnotte : la sonnerie (deux cloches qui alternent), un chœur d'ange qui s'ouvre, une longue pluie de pièces
_ring = mix(*[(bell(N(29 if i % 2 == 0 else 26), 0.16, 0.9, (1, 2.76, 5.4), 8), 0.08 * i, 0.5) for i in range(22)])
_c = t_(2.8)
_choir = chord([N(-9, 440), N(-5, 440), N(-2, 440), N(3, 440)], 2.8, 0.8, 0.006) * np.minimum(1, _c / 0.5) * np.minimum(1, (2.8 - _c) / 0.9)
S['manchot_cagnotte'] = mix((_ring, 0, 0.8), (_choir, 0.15, 0.55), (lp(noise(2.8), 2600.0) * 0.12 * np.minimum(1, _c / 0.5) * np.minimum(1, (2.8 - _c) / 0.9), 0.15, 0.4),
                            (coins(46, 0.22, 2.3, 0.5), 0.35, 1.0), (thud(120, 50, 0.3), 0.0, 0.7))
# le lézard : il siffle, il mord, il retourne dans la machine
_h = t_(0.5)
S['manchot_lezard'] = mix((bp(noise(0.5), 3500, 9000) * np.minimum(1, _h / 0.06) * np.minimum(1, (0.5 - _h) / 0.15) ** 1.5, 0, 0.6),
                          (knock(1500, 0.03), 0.45, 0.8), (soft(bp(noise(0.09), 1400, 6500) * env(0.09, 0.001, 5), 2.2), 0.458, 1.0),
                          (thud(190, 70, 0.13), 0.458, 0.9), (knock(1300, 0.03), 0.52, 0.55),
                          (sweep(700, 300, 0.25, 0.6) * env(0.25, 0.01, 3) * 0.3, 0.62, 0.6),
                          (lp(noise(0.3), 1400.0) * env(0.3, 0.02, 4), 0.7, 0.35))

def main(out):
    os.makedirs(out, exist_ok=True)
    for key, x in sorted(S.items()):
        y = norm(room(np.asarray(x, dtype=float)))
        assert np.all(np.isfinite(y)), key
        with wave.open(os.path.join(out, key + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
        print(f'{key:18s} {len(y) / SR:5.2f} s  rms {20 * np.log10(np.sqrt(np.mean(y ** 2)) + 1e-9):6.1f} dB')

if __name__ == '__main__': main(sys.argv[1] if len(sys.argv) > 1 else 'Sons')

#!/usr/bin/env python3
"""La « musique » des Backrooms : pas de musique, le bourdonnement des néons dans des couloirs vides.
Tout est calculé, rien n'est enregistré. Chaque morceau fait un nombre entier de tours sur la durée de la boucle,
et les bruits sont filtrés en circulaire : la boucle se raccorde sans clic.
Usage : python3 Audio/outils/musique_backrooms.py <dossier>   (écrit backrooms.wav ; le dépôt garde backrooms.ogg, encodé par ffmpeg)"""
import sys, os, wave
import numpy as np

SR = 44100
D = 48.0                      # durée de la boucle, en secondes
L = int(SR * D)
t = np.arange(L) / SR
rng = np.random.default_rng(1994)

def per(f):
    """La fréquence la plus proche qui fait un nombre entier de tours sur la boucle."""
    return round(f * D) / D

def osc(f, ph=0.0): return np.sin(2 * np.pi * per(f) * t + ph)

def band(x, f0, f1, soft=0.15):
    """Filtre passe-bande par FFT (circulaire : la fin de la boucle rejoint le début)."""
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)
    lo = 1 / (1 + np.exp(np.clip(-(f - f0) / max(1.0, f0 * soft), -60, 60))) if f0 > 0 else 1.0
    hi = 1 / (1 + np.exp(np.clip((f - f1) / max(1.0, f1 * soft), -60, 60)))
    return np.fft.irfft(X * lo * hi, len(x))

def rms(x): return np.sqrt(np.mean(x ** 2))

def gate():
    """Le néon qui hoquette : quelques creux brefs, toujours aux mêmes endroits de la boucle."""
    g = np.ones(L)
    for at, dur, depth in ((6.3, 0.09, 0.85), (6.48, 0.05, 0.7), (17.9, 0.16, 0.95), (29.2, 0.07, 0.6), (29.33, 0.11, 0.9), (29.6, 0.05, 0.5), (41.7, 0.2, 0.9)):
        i0, n = int(at * SR), int(dur * SR); r = int(0.006 * SR)
        d = np.ones(n); d[:r] = np.linspace(0, 1, r); d[-r:] = np.linspace(1, 0, r)
        g[i0:i0 + n] = np.minimum(g[i0:i0 + n], 1 - depth * d)
    return g

def clicks():
    """Le starter du néon : petits claquements secs au moment des creux."""
    out = np.zeros(L)
    for at in (6.3, 6.39, 17.9, 18.06, 29.2, 29.33, 29.6, 41.7, 41.9):
        n = int(0.012 * SR); i0 = int(at * SR)
        out[i0:i0 + n] += rng.uniform(-1, 1, n) * np.exp(-np.arange(n) / (0.002 * SR))
    return band(out, 1500, 9000)

def main(out):
    g = gate()
    # le bourdonnement : 100 Hz (le secteur redressé) et ses harmoniques, un peu saturé, qui respire à peine
    hum = sum(a * osc(100 * k, k) for k, a in ((1, 1.0), (2, 0.55), (3, 0.42), (4, 0.2), (5, 0.16), (7, 0.08), (9, 0.05)))
    hum = np.tanh(hum * 1.8) * (0.9 + 0.1 * osc(1 / 6)) * (0.95 + 0.05 * osc(0.75))
    # le sifflement aigu des ballasts, très bas
    whine = osc(7800) * (0.5 + 0.5 * osc(1 / 8)) * 0.04 + band(rng.uniform(-1, 1, L), 6000, 9500) * 0.08
    # la pièce : un souffle sourd, la moquette humide, quelque chose de très loin qui gronde
    rooms = []
    for side in range(2):
        room = band(rng.uniform(-1, 1, L), 30, 260) * 1.2
        far = band(rng.uniform(-1, 1, L), 40, 120) * (0.5 + 0.5 * osc(1 / 12, side)) ** 2 * 1.5
        rooms.append(room + far)
    # deux notes graves à un demi-ton l'une de l'autre, presque inaudibles : on ne les entend pas, on les sent
    drone = (osc(55.0) + 0.8 * osc(58.27, 1.0)) * (0.5 + 0.5 * osc(1 / 16)) * 0.18
    left = (hum * 0.16 + whine) * g + clicks() * 0.25 + rooms[0] * 0.5 + drone
    right = (hum * 0.15 + whine * 0.9) * g + clicks() * 0.2 + rooms[1] * 0.5 + drone * 0.95
    st = np.stack([left, right], 1)
    st *= 10 ** (-21 / 20) / rms(st)            # un peu sous les musiques du jeu (-20 à -22 dB) : on doit l'entendre, sans plus
    st = np.clip(st, -0.98, 0.98)
    os.makedirs(out, exist_ok=True)
    with wave.open(os.path.join(out, 'backrooms.wav'), 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((st * 32767).astype('<i2').tobytes())
    print(f'backrooms {D:.0f} s  rms {20 * np.log10(rms(st)):.1f} dB  crête {20 * np.log10(np.max(np.abs(st))):.1f} dB')

if __name__ == '__main__': main(sys.argv[1] if len(sys.argv) > 1 else '.')

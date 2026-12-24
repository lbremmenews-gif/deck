#!/usr/bin/env python3
"""Les musiques propres à certains événements en mini-jeux (demande de Loïc du 24 déc.). Tout est calculé (numpy seul) : composé ici, rien d'emprunté.
Chaque boucle fait un nombre entier de mesures, et la queue de la fin retombe sur le début : elle se raccorde sans clic.
  mini_chambre : la Chambre Rouge. Un jazz de nuit très lent : contrebasse qui descend par demi-tons, doigts qui claquent, balais, vibraphone, et quelques
                 notes jouées à l'envers.
Usage : python3 Audio/outils/musique_minijeux.py Unity/Assets/_Project/Resources/Audio/Musique [mini_chambre]"""
import os, subprocess, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bruitages_foire import SR, t, env, decay, ton, bruit, filtre, glisse, meta
import wave

N = {n + str(o): 440.0 * 2 ** ((i - 9) / 12 + o - 4) for o in range(0, 8) for i, n in enumerate(('C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B'))}


class Piste:
    """Une table de mixage : on pose des sons à leur heure, à gauche ou à droite, puis on replie la queue sur le début."""
    def __init__(self, duree): self.n = int(duree * SR); self.b = np.zeros((self.n + 6 * SR, 2))
    def pose(self, t0, x, g, pan=0.0):
        i = int(round(t0 * SR)) % self.n; m = min(len(x), len(self.b) - i); a = (pan + 1) * np.pi / 4
        self.b[i:i + m, 0] += x[:m] * g * np.cos(a); self.b[i:i + m, 1] += x[:m] * g * np.sin(a)
    def boucle(self): o = self.b[:self.n].copy(); q = self.b[self.n:]; o[:len(q)] += q; return o


def salle(x, n, tau, lo, hi, graine, part):
    """La même pièce pour tout le monde : un écho de bruit, circulaire, donc sans raccord."""
    o = np.zeros_like(x)
    for c in range(2):
        r = filtre(bruit(n, graine + c), lo, hi) * decay(n, tau); r /= np.sqrt(np.sum(r ** 2)); k = np.zeros(len(x)); k[:len(r)] = r
        o[:, c] = np.fft.irfft(np.fft.rfft(x[:, c]) * np.fft.rfft(k), len(x))
    return x + part * o


def chambre():
    b = 60 / 74; bars = 16; p = Piste(bars * 4 * b); rng = np.random.default_rng(1990); swing = 0.64
    def basse(f, d, tau=0.55):   # une corde pincée : l'attaque glisse vers la note, les harmoniques meurent l'une après l'autre
        tt = t(d); h = f * (1 + 0.035 * np.exp(-tt / 0.02)); ph = 2 * np.pi * np.cumsum(h) / SR
        x = sum(a * np.sin(ph * k) * np.exp(-tt / (tau / (0.55 + 0.45 * k))) for k, a in ((1, 1.0), (2, 0.62), (3, 0.34), (4, 0.2), (5, 0.12), (6, 0.07)))
        return env(np.tanh(1.3 * x) + 0.25 * np.pad(filtre(bruit(0.03, int(f * 10)), 300, 2600) * decay(0.03, 0.007), (0, len(tt) - int(0.03 * SR))), 0.004, 0.06)
    def doigts(k):
        d = 0.16; x = sum(a * filtre(bruit(d, 40 + k + i), f * 0.86, f * 1.16) * decay(d, tau) for i, (f, a, tau) in enumerate(((1750, 1.0, 0.016), (2700, 0.8, 0.012), (980, 0.5, 0.02))))
        return env(x, 0.001, 0.05)
    def balai(k, d=0.3): return env(filtre(bruit(d, 90 + k), 2600, 9500) * np.sin(np.pi * np.linspace(0, 1, int(d * SR)) ** 0.7) ** 2, 0.02, 0.08)
    def lame(f, d, tau, v=5.0): return env((ton(f, d, tau) + 0.3 * ton(f * 4, d, tau * 0.35) + 0.08 * ton(f * 10, d, 0.05)) * (0.78 + 0.22 * np.sin(2 * np.pi * v * t(d))), 0.004, 0.2)
    def souffle(notes, d):   # un saxophone dans la pièce d'à côté : une anche douce, du souffle, la note arrive par en dessous
        tt = t(d); f = np.interp(tt, [k[0] * d for k in notes], [k[1] for k in notes]) * (1 + 0.006 * np.sin(2 * np.pi * 5.1 * tt) * np.clip(tt / 0.5, 0, 1)); ph = 2 * np.pi * np.cumsum(f) / SR
        x = sum(a * np.sin(ph * k) for k, a in ((1, 1.0), (2, 0.5), (3, 0.42), (4, 0.16), (5, 0.12), (6, 0.05))); return env(filtre(np.tanh(0.9 * x) + 0.1 * filtre(bruit(d, int(notes[0][1])), 800, 3500), 120, 2600), 0.09, 0.35)
    # huit accords de deux mesures : la basse descend d'un demi-ton à la fois, puis remonte par surprise
    suite = [('C2', 'G2', ('D#4', 'A#4', 'D5')), ('B1', 'F2', ('D4', 'G#4', 'F5')), ('A#1', 'F2', ('D4', 'G4', 'C5')), ('A1', 'D#2', ('C4', 'G4', 'D#5')),
             ('G#1', 'D#2', ('C4', 'G4', 'A#4')), ('G1', 'D2', ('B3', 'F4', 'D#5')), ('C2', 'F#2', ('D#4', 'A4', 'D5')), ('G1', 'C#2', ('F4', 'B4', 'G#5'))]
    for k, (f, q, acc) in enumerate(suite):
        t0 = k * 8 * b
        # la basse : un pas, un silence, un pas ; la deuxième mesure prépare la chute
        p.pose(t0, basse(N[f], 1.5), 0.95); p.pose(t0 + (2 + swing) * b, basse(N[q], 0.7, 0.35), 0.6); p.pose(t0 + 3 * b, basse(N[f], 0.9), 0.7)
        p.pose(t0 + 4 * b, basse(N[f] * 2, 0.8, 0.35), 0.55); p.pose(t0 + 5 * b + swing * b, basse(N[q], 0.8), 0.7); suiv = N[suite[(k + 1) % 8][0]]; p.pose(t0 + 7 * b, basse(suiv * 2 ** (1 / 12), 0.45, 0.3), 0.62); p.pose(t0 + (7 + swing) * b, basse(suiv * 2 ** (2 / 12), 0.35, 0.25), 0.4)
        for bar in range(2):
            z = t0 + bar * 4 * b
            for c, pan in ((1, -0.25), (3, 0.25)): p.pose(z + c * b + rng.uniform(-0.006, 0.008), doigts(k * 4 + bar * 2 + c), 0.75, pan)
            for c in range(4):
                p.pose(z + c * b, balai(k * 8 + bar * 4 + c, 0.34), 0.13 if c % 2 else 0.09, 0.35)
                if c % 2: p.pose(z + (c + swing) * b, balai(200 + k * 8 + bar * 4 + c, 0.18), 0.08, 0.35)
        # le vibraphone : l'accord s'égrène en retard ; une mesure sur deux, il arrive à l'envers, comme les mots
        for i, n in enumerate(acc):
            if k % 2 == 0: p.pose(t0 + (1 + swing) * b + 0.05 * i, lame(N[n], 2.6, 0.9), 0.17, -0.45 + 0.2 * i)
            else: x = lame(N[n], 1.5, 0.45)[::-1]; p.pose(t0 + 4 * b - len(x) / SR + 0.03 * i, x, 0.2, -0.45 + 0.2 * i)
        if k in (1, 4, 6): p.pose(t0 + 5 * b, lame(N[acc[2]] * 2, 2.0, 0.7), 0.09, 0.5)
    # trois phrases, de très loin
    for t0, notes, d in ((6 * b, [(0, N['F#4']), (0.12, N['G4']), (0.55, N['G4']), (0.7, N['D#4']), (1, N['D4'])], 3.0), (26 * b, [(0, N['C5'] * 0.96), (0.1, N['C5']), (0.4, N['A#4']), (0.6, N['G4']), (1, N['F#4'])], 3.4), (46 * b, [(0, N['D#4']), (0.2, N['F4']), (0.35, N['F#4']), (0.7, N['G4']), (1, N['G4'] * 0.97)], 3.6)):
        x = souffle(notes, d); p.pose(t0, x, 0.16, 0.1)
    p.pose(58 * b, souffle([(0, N['G4']), (0.5, N['D5']), (1, N['C#5'])], 2.4)[::-1], 0.15, -0.3)
    o = salle(p.boucle(), 1.6, 0.42, 180, 5200, 700, 0.3); return o


MORCEAUX = {'mini_chambre': chambre}


def ecrire(chemin, x, rms_db=-21.0):
    x = x * 10 ** (rms_db / 20) / np.sqrt(np.mean(x ** 2)); x = np.tanh(x * 1.05) / 1.05; tmp = chemin[:-4] + '_tmp.wav'
    with wave.open(tmp, 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -0.98, 0.98) * 32767).astype('<i2').tobytes())
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', tmp, '-c:a', 'libvorbis', '-q:a', '4', chemin], check=True); os.remove(tmp); return np.abs(x).max()


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    for k, f in MORCEAUX.items():
        if len(sys.argv) > 2 and k not in sys.argv[2:]: continue
        x = f(); fn = os.path.join(out, k + '.ogg'); pk = ecrire(fn, x); meta(fn, os.path.join(out, 'backrooms.ogg.meta')); print(k, '%.1f s, crête %.2f' % (len(x) / SR, pk))

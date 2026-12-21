#!/usr/bin/env python3
"""Les bruits et la musique de la Fête foraine du Diable (demande de Loïc du 19 déc.) : la carabine, les yeux crevés, la queue qui brûle,
le maillet, les diablotins, la Taupe qui couine, les spectres, le miroir qui se fend, les médailles, le Gros Lot, et une valse d'orgue
de foire un peu fausse qui tourne en boucle. Tout est fabriqué ici (numpy seul), mono, 44,1 kHz, 16 bits ; chaque fichier finit en fondu.
Écrit le .meta d'un son nouveau (copié sur un modèle du même dossier, un guid neuf) ; un .meta déjà là est gardé.
Usage : python3 Audio/outils/bruitages_foire.py Unity/Assets/_Project/Resources/Audio/Sons Unity/Assets/_Project/Resources/Audio/Musique"""
import os, re, subprocess, sys, uuid, wave
import numpy as np

SR = 44100


def t(n): return np.arange(int(n * SR)) / SR
def env(x, a=0.005, r=0.08):
    n = len(x); e = np.ones(n); ka = min(n, max(1, int(a * SR))); kr = min(n, max(1, int(r * SR)))
    e[:ka] = np.linspace(0, 1, ka); e[-kr:] *= np.linspace(1, 0, kr); return x * e
def decay(n, tau): return np.exp(-t(n) / tau)
def m_(a, b): k = min(len(a), len(b)); return a[:k] * b[:k]
def ton(f, n, tau=None, harm=(1.0,)):
    x = sum(a * np.sin(2 * np.pi * f * (k + 1) * t(n)) for k, a in enumerate(harm))
    return x * (decay(n, tau) if tau else 1.0)
def bruit(n, seed): return np.random.default_rng(seed).standard_normal(int(n * SR))
def filtre(x, lo, hi):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR); X[(f < lo) | (f > hi)] = 0; return np.fft.irfft(X, len(x))
def glisse(f0, f1, n, harm=(1.0,)):
    tt = t(n); f = f0 * (f1 / f0) ** (tt / n); ph = 2 * np.pi * np.cumsum(f) / SR
    return sum(a * np.sin(ph * (k + 1)) for k, a in enumerate(harm))
def pose(n, parts):
    b = np.zeros(int(n * SR))
    for t0, x, g in parts:
        i0 = int(t0 * SR); m = min(len(x), len(b) - i0)
        if m > 0: b[i0:i0 + m] += x[:m] * g
    return b
def echo(x, d, n, g):
    out = np.concatenate([x, np.zeros(int(d * n * SR))])
    for k in range(1, n + 1):
        i0 = int(d * k * SR); out[i0:i0 + len(x)] += x * g ** k
    return out
def cloche(f, n, tau): return ton(f, n, tau, (1, 0.5, 0.0, 0.35, 0.0, 0.2)) + 0.3 * ton(f * 2.76, n, tau * 0.5)
def orgue(f, n, vib=5.5, faux=0.0):
    tt = t(n); ph = 2 * np.pi * f * (1 + faux) * tt + 0.012 * np.sin(2 * np.pi * vib * tt) * f / vib
    return env(np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.33 * np.sin(3 * ph) + 0.12 * np.sin(4 * ph) + 0.2 * np.sin(0.5 * ph), 0.02, 0.05)


S = {}
# l'entrée : trois notes d'orgue qui descendent, un rire grave derrière
S['foire_entree'] = pose(1.8, [(0.0, orgue(392, 0.3), 0.6), (0.28, orgue(311, 0.3), 0.6), (0.56, orgue(233, 0.9, faux=0.012), 0.7)]
                              + [(0.9 + k * 0.17, env(glisse(150 - k * 8, 110, 0.12, (1, 0.6, 0.4)), 0.01, 0.05), 0.5) for k in range(4)])
S['foire_cloche'] = pose(1.2, [(0.0, cloche(880, 1.1, 0.35), 1.0), (0.0, env(filtre(bruit(0.03, 1), 2000, 9000)), 0.3)])
S['foire_tic'] = env(ton(660, 0.09, 0.03, (1, 0.4)), 0.002, 0.03)
S['foire_partez'] = pose(0.6, [(0.0, orgue(523, 0.5), 0.6), (0.0, orgue(784, 0.5), 0.5)])
# la carabine à bouchon : un claquement sec, un souffle, le ressort
S['foire_tir'] = pose(0.45, [(0.0, env(filtre(bruit(0.06, 2), 300, 7000) * decay(0.06, 0.012)), 1.0), (0.0, env(glisse(240, 70, 0.12)), 0.8),
                             (0.05, env(glisse(900, 1500, 0.2) * decay(0.2, 0.06)), 0.15)])
# l'œil crevé : mouillé
S['foire_touche'] = pose(0.5, [(0.0, env(filtre(bruit(0.16, 3), 200, 1800) * decay(0.16, 0.05)), 1.0), (0.02, env(glisse(520, 140, 0.2)), 0.5),
                               (0.12, env(filtre(bruit(0.25, 4), 900, 4000) * decay(0.25, 0.08)), 0.25)])
S['foire_paupiere'] = env(filtre(bruit(0.12, 5), 500, 2500) * decay(0.12, 0.04), 0.01, 0.05)
S['foire_or'] = pose(1.3, [(k * 0.09, cloche(f, 0.9, 0.3), 0.6) for k, f in enumerate((784, 988, 1175, 1568))])
S['foire_medaille'] = pose(0.9, [(0.0, cloche(988, 0.8, 0.25), 0.7), (0.1, cloche(1319, 0.7, 0.25), 0.6)])
S['foire_rate'] = pose(1.1, [(0.0, orgue(196, 0.35, faux=0.01), 0.6), (0.3, env(glisse(185, 92, 0.7, (1, 0.5, 0.33))), 0.6)])
# une dent qui tombe dans une soucoupe
S['foire_dent'] = pose(0.7, [(0.0, ton(2400, 0.3, 0.05, (1, 0.5)), 0.7), (0.09, ton(2900, 0.3, 0.04), 0.5), (0.16, ton(2600, 0.3, 0.03), 0.35), (0.22, ton(3100, 0.3, 0.03), 0.2)])
S['foire_gros_lot'] = pose(3.0, [(k * 0.11, cloche(f, 1.2, 0.4), 0.5) for k, f in enumerate((523, 659, 784, 1047, 784, 1047, 1319, 1568, 2093))]
                                + [(1.0, echo(orgue(262, 0.9) + orgue(330, 0.9) + orgue(392, 0.9), 0.12, 3, 0.4), 0.3)])
S['foire_anneau'] = ton(1760, 0.35, 0.12, (1, 0.3, 0.2))
# la queue brûle : grésillement, et un « aïe » du Diable
S['foire_brule'] = pose(0.7, [(0.0, env(filtre(bruit(0.4, 6), 2500, 11000) * decay(0.4, 0.12)), 0.9), (0.03, env(glisse(330, 200, 0.3, (1, 0.7, 0.5, 0.3)), 0.01, 0.12), 0.55)])
S['foire_sort'] = env(glisse(300, 700, 0.1, (1, 0.5)), 0.005, 0.04)
S['foire_taupe_sort'] = env(glisse(500, 380, 0.14, (1, 0.3)), 0.005, 0.05)
S['foire_tape'] = pose(0.4, [(0.0, env(glisse(190, 60, 0.14) * decay(0.14, 0.05)), 1.0), (0.0, env(filtre(bruit(0.05, 7), 400, 5000) * decay(0.05, 0.015)), 0.6),
                             (0.04, env(glisse(900, 500, 0.16, (1, 0.5))), 0.3)])
S['foire_taupe'] = pose(0.7, [(0.0, env(glisse(170, 60, 0.12) * decay(0.12, 0.05)), 0.8), (0.05, env(glisse(1500, 2300, 0.1)), 0.5), (0.17, env(glisse(2200, 1100, 0.4, (1, 0.4))), 0.5)])
S['foire_bois'] = pose(0.3, [(0.0, env(ton(140, 0.2, 0.05, (1, 0.6, 0.3))), 1.0), (0.0, env(filtre(bruit(0.04, 8), 300, 3000) * decay(0.04, 0.012)), 0.5)])
S['foire_juste'] = pose(0.7, [(0.0, cloche(1047, 0.6, 0.2), 0.7), (0.12, cloche(1568, 0.55, 0.2), 0.6)])
S['foire_faux'] = pose(0.6, [(0.0, env(ton(116, 0.45, None, (1, 0.9, 0.8, 0.7, 0.5)) + ton(123, 0.45, None, (1, 0.8, 0.6)), 0.01, 0.15), 1.0)])
# « bouh » : une voix creuse qui passe
S['foire_bouh'] = env(filtre(glisse(210, 150, 0.9, (1, 0.5, 0.3)) * (1 + 0.5 * np.sin(2 * np.pi * 7 * t(0.9))) + 0.4 * bruit(0.9, 9), 120, 900), 0.15, 0.4)
# le miroir se fend
S['foire_miroir'] = pose(0.9, [(0.0, env(filtre(bruit(0.05, 10), 1500, 12000) * decay(0.05, 0.01)), 1.0)]
                              + [(0.03 + k * 0.05, ton(f, 0.4, 0.07), 0.3) for k, f in enumerate((3100, 4200, 2700, 5100, 3600, 4700))])

# ---- les quinze stands du 20 décembre
S['foire_plouf'] = pose(0.8, [(0.0, env(filtre(bruit(0.35, 20), 150, 2200) * decay(0.35, 0.09)), 1.0), (0.02, env(glisse(700, 180, 0.18)), 0.4),
                              (0.15, env(filtre(bruit(0.4, 21), 1500, 6000) * decay(0.4, 0.1)), 0.25)])
S['foire_ferraille'] = pose(0.9, [(k * 0.06, env(filtre(bruit(0.25, 22 + k), 800, 9000) * decay(0.25, 0.05)), 0.8 - k * 0.12) for k in range(5)]
                                 + [(0.0, ton(1250, 0.6, 0.12, (1, 0.6, 0.4)), 0.25), (0.08, ton(1710, 0.5, 0.1), 0.2)])
S['foire_lancer'] = env(filtre(bruit(0.25, 30), 400, 3000) * np.linspace(0.2, 1, int(0.25 * SR)), 0.02, 0.06)
S['foire_gobelet'] = pose(0.4, [(0.0, env(ton(330, 0.3, 0.06, (1, 0.7, 0.5, 0.2))), 0.8), (0.0, env(filtre(bruit(0.05, 31), 500, 5000) * decay(0.05, 0.01)), 0.5)])
S['foire_roue_clic'] = env(ton(2200, 0.04, 0.008, (1, 0.5)) + filtre(bruit(0.04, 32), 1500, 8000) * decay(0.04, 0.006) * 0.6, 0.001, 0.01)
S['foire_cloche_force'] = pose(2.2, [(0.0, cloche(440, 2.0, 0.7), 1.0), (0.0, cloche(660, 1.6, 0.5), 0.5), (0.0, env(filtre(bruit(0.04, 33), 1500, 9000)), 0.4)])
S['foire_bouton'] = pose(0.7, [(0.0, cloche(1175, 0.6, 0.22), 0.8)])
S['foire_souffle'] = env(filtre(bruit(0.4, 34), 300, 2500) * np.sin(np.pi * t(0.4) / 0.4), 0.03, 0.1)
S['foire_pop'] = pose(0.4, [(0.0, env(filtre(bruit(0.03, 35), 200, 9000) * decay(0.03, 0.006)), 1.0), (0.01, env(glisse(400, 120, 0.08)), 0.5)])
S['foire_verre'] = pose(1.0, [(0.0, env(filtre(bruit(0.06, 36), 2000, 12000) * decay(0.06, 0.012)), 1.0)]
                             + [(0.02 + k * 0.04, ton(f, 0.35, 0.05), 0.3) for k, f in enumerate((3500, 4600, 2900, 5300, 3900, 6100, 3300))])
S['foire_vent'] = env(filtre(bruit(0.7, 37), 200, 1500) * np.sin(np.pi * t(0.7) / 0.7), 0.05, 0.2)
S['foire_carte'] = env(filtre(bruit(0.07, 38), 1200, 7000) * decay(0.07, 0.02), 0.002, 0.03)
S['foire_pince'] = pose(1.0, [(0.0, env(ton(110, 0.9, None, (1, 0.6, 0.5, 0.4, 0.3)) * (1 + 0.3 * np.sin(2 * np.pi * 30 * t(0.9))), 0.05, 0.1), 0.6)])
S['foire_glisse'] = env(glisse(300, 120, 0.3, (1, 0.5)), 0.01, 0.1)


def valse():
    """La musique de la foire : une valse d'orgue de Barbarie en mineur, 16 mesures, un peu fausse, qui boucle."""
    bpm = 132; b = 60 / bpm; n = 16 * 3 * b; out = np.zeros(int(n * SR) + SR)
    N = {'A2': 110.0, 'C3': 130.8, 'D3': 146.8, 'E3': 164.8, 'F3': 174.6, 'G#3': 207.7, 'A3': 220.0, 'B3': 246.9, 'C4': 261.6, 'D4': 293.7, 'D#4': 311.1, 'E4': 329.6,
         'F4': 349.2, 'G#4': 415.3, 'A4': 440.0, 'B4': 493.9, 'C5': 523.3, 'D5': 587.3, 'E5': 659.3, 'F5': 698.5, 'G#2': 103.8, 'E2': 82.4, 'D2': 73.4, 'F2': 87.3}
    acc = [('A2', ('A3', 'C4', 'E4')), ('A2', ('A3', 'C4', 'E4')), ('D2', ('A3', 'D4', 'F4')), ('D2', ('A3', 'D4', 'F4')),
           ('E2', ('G#3', 'B3', 'E4')), ('E2', ('G#3', 'B3', 'D4')), ('A2', ('A3', 'C4', 'E4')), ('E2', ('G#3', 'B3', 'E4')),
           ('F2', ('A3', 'C4', 'F4')), ('F2', ('A3', 'C4', 'F4')), ('D2', ('A3', 'D4', 'F4')), ('D2', ('A3', 'D4', 'F4')),
           ('E2', ('G#3', 'B3', 'E4')), ('E2', ('G#3', 'B3', 'D4')), ('A2', ('A3', 'C4', 'E4')), ('E2', ('G#3', 'B3', 'E4'))]
    mel = ['E5 . C5', 'A4 . .', 'F5 E5 D5', 'A4 . .', 'E5 D5 B4', 'G#4 . B4', 'C5 B4 A4', 'E4 . .',
           'F5 . C5', 'A4 . C5', 'D5 E5 F5', 'D5 . .', 'E5 D#4 E5', 'D5 B4 G#4', 'A4 . .', '. . .']
    def add(t0, x, g):
        i0 = int(t0 * SR); m = min(len(x), len(out) - i0); out[i0:i0 + m] += x[:m] * g
    for m, (bass, ch) in enumerate(acc):
        t0 = m * 3 * b
        add(t0, orgue(N[bass], b * 0.9, 4.0), 0.5)
        for k in (1, 2):
            for c in ch: add(t0 + k * b, orgue(N[c], b * 0.45, 6.0, faux=0.004), 0.13)
        notes = mel[m].split(); k = 0
        while k < 3:
            if notes[k] != '.':
                d = 1
                while k + d < 3 and notes[k + d] == '.': d += 1
                add(t0 + k * b, orgue(N[notes[k]] * 2, b * d * 0.95, 6.5, faux=0.009), 0.2)
                add(t0 + k * b, orgue(N[notes[k]], b * d * 0.95, 5.0, faux=-0.006), 0.16)
            k += 1
    loop = out[:int(n * SR)].copy(); tail = out[int(n * SR):]; loop[:len(tail)] += tail     # la queue de la fin retombe sur le début : la boucle ne claque pas
    return loop


def ecrire(path, x, niveau=0.85):
    x = np.tanh(x * 1.1) / 1.1; pk = np.abs(x).max() or 1.0; x = x * (niveau / pk)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())


def meta(f, modele):
    if os.path.exists(f + '.meta') or not os.path.exists(modele): return
    m = re.sub(r'guid: [0-9a-f]{32}', 'guid: ' + uuid.uuid4().hex, open(modele, encoding='utf-8').read())
    open(f + '.meta', 'w', encoding='utf-8').write(m)


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    for k, x in S.items():
        f = os.path.join(out, k + '.wav'); x = np.asarray(x, dtype=np.float64); kk = int(0.03 * SR); x[-kk:] *= np.linspace(1, 0, kk)
        ecrire(f, x); meta(f, os.path.join(out, 'manchot_piece.wav.meta')); print(k, '%.2f s' % (len(x) / SR))
    if len(sys.argv) > 2:
        mus = sys.argv[2]; tmp = os.path.join(mus, 'foire_tmp.wav'); ecrire(tmp, valse(), 0.27)
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', tmp, '-c:a', 'libvorbis', '-q:a', '4', os.path.join(mus, 'foire.ogg')], check=True)
        os.remove(tmp); meta(os.path.join(mus, 'foire.ogg'), os.path.join(mus, 'backrooms.ogg.meta')); print('foire.ogg')

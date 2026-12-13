#!/usr/bin/env python3
"""Fabrique les bruitages du jeu, sans aucun enregistrement : tout est calculé (papier, tampon, clochette, craie).
Usage : python3 Audio/outils/bruitages.py Unity/Assets/_Project/Resources/Audio/Sons [clés…]
(avec des clés : n'écrit que ces bruitages-là, sans toucher aux autres fichiers)
Sortie : un fichier <clé>.wav par bruitage (mono, 44,1 kHz, 16 bits). Les clés sont celles qu'appelle le jeu."""
import sys, os, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(1881)

def t_(d): return np.arange(int(SR * d)) / SR
def env(d, a=0.003, k=6.0):
    t = t_(d); e = np.exp(-k * t / d); n = max(1, int(SR * a)); e[:n] *= np.linspace(0, 1, n); return e
def sine(f, d, ph=0.0):
    t = t_(d); f = np.broadcast_to(np.asarray(f, dtype=float), t.shape); return np.sin(2 * np.pi * np.cumsum(f) / SR + ph)
def sweep(f0, f1, d, curve=1.0):
    u = t_(d) / d; return sine(f0 * (f1 / f0) ** (u ** curve), d)
def noise(d): return rng.uniform(-1, 1, int(SR * d))
def lp(x, fc):
    """Passe-bas simple (un pôle), deux passes."""
    fc = np.broadcast_to(np.asarray(fc, dtype=float), x.shape); a = 1 - np.exp(-2 * np.pi * fc / SR)
    y = np.empty_like(x); s = 0.0
    for i in range(len(x)): s += a[i] * (x[i] - s); y[i] = s
    z = np.empty_like(x); s = 0.0
    for i in range(len(x)): s += a[i] * (y[i] - s); z[i] = s
    return z
def hp(x, fc): return x - lp(x, fc)
def bp(x, f0, f1): return hp(lp(x, f1), f0)
def pad(x, d): return np.concatenate([x, np.zeros(max(0, int(SR * d) - len(x)))])
def mix(*parts):
    """parts : (signal, départ en secondes, gain)"""
    n = max(int(SR * st) + len(s) for s, st, g in parts); out = np.zeros(n)
    for s, st, g in parts: i = int(SR * st); out[i:i + len(s)] += s * g
    return out
def room(x, size=0.18, wet=0.22):
    """Une petite pièce : bruit qui s'éteint, convolué."""
    n = int(SR * size); ir = rng.normal(0, 1, n) * np.exp(-7 * np.arange(n) / n); ir = lp(ir, 5200.0); ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    w = np.convolve(x, ir); y = np.zeros(len(w)); y[:len(x)] = x; return y + wet * w
def norm(x, peak=0.89):
    x = x - np.mean(x); m = np.max(np.abs(x)) + 1e-9; x = x * (peak / m)
    n = min(len(x), int(SR * 0.004)); x[:n] *= np.linspace(0, 1, n); m2 = min(len(x), int(SR * 0.02)); x[-m2:] *= np.linspace(1, 0, m2); return x
def soft(x, drive=1.6): return np.tanh(x * drive) / np.tanh(drive)

# ---------- briques ----------
def bell(f, d=0.9, bright=1.0, inharm=(1.0, 2.76, 5.4, 8.93), k=6.0):
    out = np.zeros(int(SR * d))
    for i, m in enumerate(inharm): out += sine(f * m, d, ph=i) * env(d, 0.002, k * (1 + i * 0.9)) * (bright ** i) / (1 + i)
    return out
def pluck(f, d=0.5):
    out = np.zeros(int(SR * d))
    for i in range(1, 7): out += sine(f * i * (1 + 0.0007 * i * i), d) * env(d, 0.002, 5 + 3 * i) / i
    return out
def thud(f0=150, f1=48, d=0.22, k=7.0): return sweep(f0, f1, d, 0.5) * env(d, 0.002, k)
def paper(d, f0=900, f1=5200, k=3.0, curve=None):
    x = bp(noise(d), f0, f1); e = env(d, d * 0.25, k) if curve is None else curve; return x * e
def stamp(): return mix((thud(170, 52, 0.20), 0, 1.0), (lp(noise(0.05), 1800.0) * env(0.05, 0.001, 5), 0, 0.5), (paper(0.07, 1200, 7000), 0.004, 0.25))
def knock(f=320, d=0.09): return mix((sine(f, d) * env(d, 0.001, 9), 0, 0.8), (sine(f * 2.31, d) * env(d, 0.001, 12), 0, 0.35), (lp(noise(0.02), 2500.0) * env(0.02, 0.001, 4), 0, 0.5))
def chord(freqs, d, k=3.0, vib=0.0):
    out = np.zeros(int(SR * d)); t = t_(d)
    for i, f in enumerate(freqs):
        ff = f * (1 + vib * np.sin(2 * np.pi * 5.2 * t + i))
        out += (sine(ff, d) + 0.4 * sine(ff * 2, d) + 0.2 * sine(ff * 3, d)) * env(d, 0.03, k)
    return out / len(freqs)
def scratch(d=0.16, rate=55):
    t = t_(d); am = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * rate * t + rng.uniform(0, 6))); return bp(noise(d), 1800, 7500) * am * env(d, 0.01, 2.5)
N = lambda semis, base=440.0: base * 2 ** (semis / 12)

S = {}
# ---------- interface ----------
S['survol'] = paper(0.035, 2500, 9000, 5) * 0.6
S['clic'] = knock(520, 0.06)
S['onglet'] = mix((paper(0.09, 800, 5000), 0, 0.8), (knock(380, 0.05), 0.05, 0.5))
S['carte_pioche'] = paper(0.16, 700, 6000, 2.5) * np.linspace(0.4, 1, int(SR * 0.16))
S['carte_prise'] = mix((paper(0.07, 2000, 9000, 4), 0, 0.9), (sine(900, 0.03) * env(0.03, 0.001, 8), 0, 0.15))
S['carte_jouee'] = mix((bp(noise(0.14), 500, 4200) * np.linspace(1, 0.1, int(SR * 0.14)) ** 0.6 * env(0.14, 0.02, 1.5), 0, 0.9), (thud(140, 60, 0.12), 0.09, 0.9), (paper(0.05, 1500, 8000, 5), 0.09, 0.5))
S['carte_refusee'] = mix((knock(180, 0.08), 0, 1), (knock(150, 0.09), 0.11, 0.9))
S['carte_defausse'] = paper(0.12, 500, 3500, 3) * np.linspace(1, 0.3, int(SR * 0.12))
S['melange'] = mix(*[(paper(0.05, 900, 6500, 4), 0.045 * i + rng.uniform(0, 0.01), 0.7 + 0.3 * rng.random()) for i in range(8)])
S['energie_vide'] = mix((knock(140, 0.07), 0, 1), (sine(98, 0.12) * env(0.12, 0.002, 6), 0, 0.5))
S['fin_tour'] = mix((stamp(), 0, 1.0), (bell(N(-9), 0.7, 0.6), 0.02, 0.35))
S['debut_tour'] = mix((bell(N(3), 0.9, 0.7), 0, 0.8), (bell(N(10), 0.7, 0.6), 0.09, 0.5))
S['viser'] = sweep(500, 760, 0.07) * env(0.07, 0.005, 3) * 0.5
# ---------- combat ----------
def impact(f0, f1, d, crunch, tail=0.0):
    parts = [(thud(f0, f1, d), 0, 1.0), (soft(lp(noise(0.06), 2600.0) * env(0.06, 0.001, 5), 2.5), 0, crunch), (paper(0.05, 2000, 9000, 6), 0, 0.3)]
    if tail > 0: parts.append((lp(noise(tail), 400.0) * env(tail, 0.01, 5), 0.02, 0.6))
    return soft(mix(*parts), 1.4)
S['coup_1'] = impact(190, 60, 0.16, 0.6)
S['coup_2'] = impact(165, 52, 0.18, 0.75)
S['coup_3'] = impact(215, 66, 0.15, 0.5)
S['gros_coup'] = mix((impact(150, 36, 0.38, 1.0, 0.3), 0, 1.0), (sweep(70, 30, 0.5, 0.6) * env(0.5, 0.004, 4), 0, 0.9), (bell(N(-21), 0.8, 0.5), 0.01, 0.25))
S['coup_ange'] = mix((impact(240, 80, 0.14, 0.5), 0, 0.9), (bell(N(15), 0.35, 0.9, k=9), 0, 0.3))
S['ange_elan'] = bp(noise(0.3), 400, 3000) * np.linspace(0, 1, int(SR * 0.3)) ** 2 * 0.8
S['armure'] = mix((bell(N(19), 0.3, 0.9, (1, 2.32, 4.25, 6.63), 9), 0, 0.8), (knock(700, 0.04), 0, 0.5))
S['pare'] = mix((thud(200, 90, 0.10), 0, 0.8), (bell(N(14), 0.45, 1.0, (1, 2.32, 4.25, 6.63), 8), 0.005, 0.7), (paper(0.04, 3000, 9000, 6), 0, 0.3))
S['armure_brisee'] = mix((soft(hp(noise(0.12), 1500.0) * env(0.12, 0.001, 4), 2), 0, 0.8), *[(bell(N(12 + rng.integers(0, 16)), 0.25, 0.9, (1, 2.9, 5.1), 10), 0.01 + 0.03 * i + rng.uniform(0, 0.02), 0.45) for i in range(6)])
S['soin'] = mix(*[(bell(N(s), 0.8, 0.5, (1, 2.0, 3.0, 4.2), 5), 0.07 * i, 0.7) for i, s in enumerate((3, 7, 10, 15))])
S['bonus'] = mix((pluck(N(3), 0.35), 0, 0.8), (pluck(N(10), 0.5), 0.08, 0.8), (paper(0.03, 3000, 9000, 6), 0, 0.2))
S['malus'] = mix((sweep(N(1), N(-1), 0.3) * env(0.3, 0.01, 3), 0, 0.6), (sweep(N(-5) * 1.02, N(-7), 0.4) * env(0.4, 0.01, 3), 0.1, 0.6), (lp(noise(0.3), 500.0) * env(0.3, 0.02, 3), 0, 0.5))
S['presage'] = mix((scratch(0.14, 60), 0, 0.9), (bell(N(22), 0.3, 0.8, k=9), 0.11, 0.35))
S['presages_effaces'] = mix((scratch(0.3, 34), 0, 0.9), (paper(0.2, 400, 3000, 3), 0.1, 0.5))
S['etourdi'] = mix(*[(bell(N(17 + 2 * (i % 2)), 0.25, 0.8, k=9), 0.09 * i, 0.5) for i in range(4)])
S['grand_arcane'] = mix((sweep(60, 28, 0.9, 0.5) * env(0.9, 0.005, 3.5), 0, 1.0), (impact(160, 40, 0.4, 1.0, 0.35), 0, 0.9),
                        (chord([N(-9), N(-2), N(3), N(7), N(15)], 1.6, 2.2, 0.004), 0.05, 0.9), (bell(N(3), 1.5, 0.8), 0.05, 0.5), (bell(N(15), 1.2, 0.8), 0.22, 0.35))
S['mort_ange'] = mix((soft(bp(noise(0.32), 700, 6500) * (0.4 + 0.6 * (rng.random(int(SR * 0.32)) > 0.55)) * env(0.32, 0.005, 2.5), 2), 0, 0.9), (sweep(N(12), N(-12), 0.55, 1.6) * env(0.55, 0.01, 3), 0.03, 0.35), (thud(120, 40, 0.25), 0.25, 0.7))
S['heros_tombe'] = mix((impact(130, 38, 0.35, 0.8, 0.3), 0, 1.0), (pluck(N(-2), 0.6), 0.12, 0.6), (pluck(N(-5), 0.9), 0.36, 0.6))
S['heros_releve'] = mix(*[(pluck(N(s), 0.4), 0.08 * i, 0.7) for i, s in enumerate((-5, 0, 3, 7))])
S['dime'] = mix((thud(90, 38, 0.22, 5), 0, 1.0), (thud(80, 34, 0.26, 5), 0.2, 0.8), (lp(noise(0.5), 300.0) * env(0.5, 0.05, 3), 0, 0.5))
S['murmure'] = bp(noise(0.7), 900, 3800) * (0.5 + 0.5 * np.sin(2 * np.pi * 7 * t_(0.7)) ** 2) * env(0.7, 0.2, 2.2) * 0.8
# ---------- enchaînements et moments forts ----------
S['enchainement'] = mix((pluck(N(-9), 0.45), 0, 0.9), (bp(noise(0.02), 1500, 6000) * env(0.02, 0.001, 4), 0, 0.4), (bell(N(15), 0.3, 0.7, k=9), 0, 0.2))
S['palier'] = mix((stamp(), 0, 1.0), (chord([N(-9), N(-5), N(-2), N(3)], 0.8, 3.5), 0.02, 0.8), (bell(N(15), 0.8, 0.8), 0.03, 0.35))
S['coup_de_grace'] = mix((hp(noise(0.09), 3000.0) * np.linspace(0.2, 1, int(SR * 0.09)) ** 2, 0, 0.6), (impact(200, 50, 0.2, 0.8), 0.08, 1.0), (bell(N(10), 0.9, 0.9), 0.09, 0.5), (bell(N(22), 0.6, 0.8), 0.13, 0.25))
S['carnage'] = mix((S['coup_de_grace'], 0, 1.0), (impact(170, 44, 0.25, 0.9), 0.16, 0.9), (chord([N(-2), N(5), N(10)], 0.7, 3.5), 0.1, 0.6))
S['record'] = mix(*[(pluck(N(s), 0.5) + 0.5 * bell(N(s + 12), 0.5, 0.6, k=7), 0.11 * i, 0.7) for i, s in enumerate((-2, 3, 7, 10, 15))])
S['rempart'] = mix((bell(N(-14), 1.3, 0.9, (1, 2.32, 3.9, 5.7), 4), 0, 0.9), (thud(160, 60, 0.2), 0, 0.8), (bell(N(-2), 0.9, 0.7, (1, 2.32, 3.9), 6), 0.01, 0.3))
# ---------- carte, butin, comptoir ----------
S['chemin'] = mix((paper(0.06, 600, 3500, 4), 0, 0.8), (knock(240, 0.05), 0.0, 0.4), (paper(0.06, 600, 3500, 4), 0.16, 0.7), (knock(220, 0.05), 0.16, 0.35))
S['etape'] = mix((stamp(), 0, 0.9), (bell(N(7), 0.6, 0.6), 0.02, 0.3))
S['or'] = mix(*[(bell(N(24 + rng.integers(0, 9)), 0.22, 0.9, (1, 2.4, 4.9), 10), 0.05 * i + rng.uniform(0, 0.025), 0.5 + 0.3 * rng.random()) for i in range(7)])
S['achat'] = mix((S['or'][:int(SR * 0.25)], 0, 0.7), (stamp(), 0.2, 1.0))
S['butin'] = mix(*[(bell(N(s), 0.7, 0.6, (1, 2.0, 3.0, 4.1), 5.5), 0.06 * i, 0.6) for i, s in enumerate((3, 7, 10, 15, 19))], (paper(0.2, 2000, 9000, 2), 0, 0.2))
S['butin_choisi'] = mix((S['carte_jouee'], 0, 0.9), (bell(N(15), 0.7, 0.7), 0.1, 0.45), (bell(N(22), 0.6, 0.7), 0.18, 0.3))
S['amelioration'] = mix((scratch(0.2, 40), 0, 0.7), *[(pluck(N(s), 0.4), 0.16 + 0.07 * i, 0.6) for i, s in enumerate((3, 10, 15))])
S['hotel_cloche'] = mix((bell(N(20), 1.1, 0.9, (1, 2.76, 5.4), 4.5), 0, 0.9), (knock(900, 0.03), 0, 0.3))
S['indice'] = mix((pluck(N(-2), 0.7), 0, 0.7), (pluck(N(4), 1.0), 0.22, 0.7), (lp(noise(0.9), 600.0) * env(0.9, 0.2, 2), 0, 0.35))
# ---------- votes et tribunal ----------
S['vote'] = mix((paper(0.14, 600, 5000, 2.5) * np.linspace(0.3, 1, int(SR * 0.14)), 0, 0.9), (knock(260, 0.06), 0.13, 0.6))
S['vote_ouvert'] = mix((bell(N(-2), 1.0, 0.7), 0, 0.7), (bell(N(-2), 1.0, 0.7), 0.3, 0.6), (paper(0.2, 500, 4000, 3), 0, 0.3))
S['vote_resultat'] = mix((knock(210, 0.1), 0, 1.0), (thud(150, 60, 0.14), 0, 0.7), (knock(200, 0.1), 0.17, 0.9), (thud(145, 58, 0.14), 0.17, 0.6))
S['marteau'] = mix((knock(180, 0.14), 0, 1.0), (impact(170, 46, 0.3, 0.9, 0.3), 0, 1.0), (bell(N(-19), 0.9, 0.5), 0, 0.2))
S['tribunal'] = mix(*[(mix((knock(190, 0.12), 0, 1.0), (thud(140, 55, 0.18), 0, 0.8)), 0.42 * i, 1.0) for i in range(3)])
S['accuse'] = mix((scratch(0.18, 30), 0, 0.8), (stamp(), 0.16, 1.0))
# ---------- grands moments ----------
S['possession'] = mix((chord([N(-33), N(-33) * 1.012, N(-26) * 0.994, N(-21)], 2.2, 1.6, 0.006) * np.minimum(1, t_(2.2) / 0.9), 0, 1.0), (lp(noise(2.2), 350.0) * np.minimum(1, t_(2.2) / 1.2) * env(2.2, 0.3, 1.2), 0, 0.6), (bell(N(-14), 1.6, 0.9, (1, 2.76, 5.4, 8.93), 3), 1.0, 0.35))
S['victoire'] = mix(*[(pluck(N(s), 0.6) + 0.4 * bell(N(s + 12), 0.6, 0.6, k=6), st, 0.7) for s, st in ((-2, 0), (3, 0.13), (7, 0.26), (10, 0.39), (15, 0.6))], (chord([N(-9), N(-2), N(3), N(7)], 1.2, 2.5), 0.6, 0.6))
S['defaite'] = mix(*[(pluck(N(s), 0.9), st, 0.7) for s, st in ((3, 0), (1, 0.28), (-2, 0.56), (-9, 0.9))], (lp(noise(1.6), 300.0) * env(1.6, 0.3, 2), 0, 0.5))

# ---------- les jouets : ce qu'on clique pour le plaisir (sonnette de la réception, clés, enseigne, tableau, plante, chat, œil, porte) ----------
def meow(d=0.62, f0=(520, 760, 430)):
    """Un miaou : une voix à deux résonances qui s'ouvrent puis se referment (mi, a, ou)."""
    t = t_(d); u = t / d
    f = np.where(u < 0.3, f0[0] + (f0[1] - f0[0]) * (u / 0.3), f0[1] + (f0[2] - f0[1]) * (np.maximum(0, u - 0.3) / 0.7) ** 1.4) * (1 + 0.012 * np.sin(2 * np.pi * 6.5 * t))
    ph = 2 * np.pi * np.cumsum(f) / SR
    F1 = 500 + 700 * np.sin(np.pi * np.minimum(1, u * 1.25)) ** 1.5; F2 = 2500 - 1300 * u
    out = np.zeros(len(t))
    for h in range(1, 14):
        fh = f * h; a = np.exp(-((fh - F1) / 260.0) ** 2) + 0.55 * np.exp(-((fh - F2) / 420.0) ** 2) + 0.05 / h
        out += a * np.sin(h * ph)
    e = np.minimum(1, u / 0.12) * np.minimum(1, (1 - u) / 0.35) ** 1.3
    return out * e + 0.04 * hp(noise(d), 3000.0) * e
S['sonnette'] = mix((bell(N(27), 1.4, 0.95, (1, 2.76, 5.4), 3.6), 0.012, 0.9), (bell(N(27) * 1.007, 1.4, 0.8, (1, 2.76), 3.2), 0.012, 0.4), (knock(1100, 0.025), 0, 0.45), (knock(420, 0.04), 0.004, 0.3))
S['cles'] = mix(*[(bell(N(31 + rng.integers(0, 10)) * rng.uniform(0.98, 1.02), 0.16, 0.9, (1, 2.3, 3.9, 6.2), 11), 0.055 * i + rng.uniform(0, 0.03), (0.75 - 0.07 * i) * (0.6 + 0.4 * rng.random())) for i in range(8)])
def buzz(d, f=100.0): return soft(sine(f, d) + 0.5 * sine(f * 2, d) + 0.35 * sine(f * 3, d) + 0.25 * sine(f * 5, d), 2.2)
_n = t_(0.75); _gate = (np.sin(2 * np.pi * 13 * _n + 3 * np.sin(2 * np.pi * 3.1 * _n)) > -0.25).astype(float) * np.minimum(1, (0.75 - _n) / 0.1)
S['neon'] = mix((buzz(0.75) * _gate, 0, 0.6), (hp(noise(0.75), 4500.0) * _gate * 0.5, 0, 0.35), (knock(1800, 0.02), 0.0, 0.5), (knock(2100, 0.02), 0.31, 0.4), (knock(1700, 0.02), 0.52, 0.4))
S['cadre'] = mix((knock(210, 0.08), 0, 1.0), (knock(260, 0.07), 0.19, 0.6), (knock(240, 0.06), 0.36, 0.35), (bp(noise(0.5), 700, 1500) * (0.5 + 0.5 * np.sin(2 * np.pi * 31 * t_(0.5))) * env(0.5, 0.05, 2.5), 0.02, 0.22))
S['feuilles'] = mix(*[(paper(0.11, 1500, 8000, 3), 0.07 * i + rng.uniform(0, 0.02), 0.9 - 0.12 * i) for i in range(6)])
S['miaou'] = meow()
S['paupiere'] = mix((thud(120, 70, 0.06, 5), 0, 0.5), (paper(0.05, 600, 2600, 4), 0, 0.5), (paper(0.07, 500, 2200, 3), 0.2, 0.35))
S['toc'] = mix((knock(170, 0.09), 0, 1.0), (thud(130, 70, 0.1), 0, 0.5), (knock(165, 0.09), 0.17, 0.9), (thud(128, 70, 0.1), 0.17, 0.45), (knock(160, 0.09), 0.34, 0.8), (thud(125, 70, 0.1), 0.34, 0.4))

# la bougie de la table de la carte : un souffle, le noir, puis une allumette ; la boule de voyance qu'on touche pour rien : un verre qui tinte
_b = t_(0.34); S['souffle'] = mix((lp(noise(0.34), 900.0 + 2600.0 * np.exp(-9 * _b)) * np.minimum(1, _b / 0.03) * np.exp(-7 * _b), 0, 1.0), (scratch(0.16, 70), 1.3, 0.5), (lp(noise(0.3), 1400.0) * env(0.3, 0.02, 4), 1.42, 0.45))
S['verre'] = mix((bell(N(22), 1.5, 0.8, (1, 2.32, 4.25, 6.63), 3.0), 0, 0.8), (bell(N(22) * 1.004, 1.5, 0.6, (1, 2.32), 2.6), 0, 0.5), (knock(1500, 0.02), 0, 0.25))

# le tribunal : la pendule (quatre battements), la tasse qu'on touche sur sa soucoupe
S['tictac'] = mix(*[(mix((knock(1900 if i % 2 == 0 else 1500, 0.03), 0, 0.8), (knock(420, 0.04), 0, 0.4)), 0.3 * i, 1.0 - 0.12 * i) for i in range(4)])
S['tasse'] = mix((bell(N(34), 0.35, 0.7, (1, 2.9, 5.1), 9), 0, 0.8), (bell(N(38), 0.3, 0.6, (1, 2.7), 10), 0.07, 0.6), (knock(2600, 0.02), 0, 0.5), (knock(2300, 0.02), 0.07, 0.4))

# la plume du Lecteur qu'on remue dans son encrier
S['plume'] = mix((scratch(0.14, 48), 0, 0.8), (scratch(0.12, 60), 0.2, 0.6), (knock(900, 0.02), 0.36, 0.25))

# ---------- les fioles et les crocs (clés appelées par le jeu qui n'avaient pas encore de son) ----------
# lancer : la fiole part en tournant ; splash : elle se brise et le liquide gicle ; boire : le bouchon saute, trois gorgées
_w = t_(0.3) / 0.3
S['lancer'] = mix((lp(noise(0.3), 700.0 + 3800.0 * np.sin(np.pi * _w) ** 2) * np.sin(np.pi * _w) ** 1.5 * (0.75 + 0.25 * np.sin(2 * np.pi * 14 * t_(0.3))), 0, 1.0), (knock(520, 0.03), 0, 0.25))
def bulle(f, d=0.05): return sweep(f, f * 1.7, d, 0.7) * env(d, 0.002, 5)
S['splash'] = mix((soft(hp(noise(0.1), 2200.0) * env(0.1, 0.001, 5), 2), 0, 0.8),
                  *[(bell(N(26 + rng.integers(0, 12)), 0.22, 0.9, (1, 2.9, 5.1), 11), 0.008 + 0.025 * i + rng.uniform(0, 0.015), 0.4) for i in range(5)],
                  (lp(noise(0.35), 1500.0) * env(0.35, 0.004, 5), 0.02, 0.9),
                  *[(bulle(500 + 400 * rng.random()), 0.08 + 0.05 * i + rng.uniform(0, 0.03), 0.35) for i in range(5)])
S['boire'] = mix((knock(620, 0.04), 0, 0.6), (sweep(300, 900, 0.05) * env(0.05, 0.001, 6), 0, 0.5),
                 *[(mix((bulle(170 + 25 * i, 0.09), 0, 1.0), (thud(110, 60, 0.08, 6), 0, 0.6), (lp(noise(0.06), 800.0) * env(0.06, 0.005, 4), 0, 0.3)), 0.2 + 0.24 * i, 0.9 - 0.1 * i) for i in range(3)],
                 (lp(noise(0.25), 1200.0) * env(0.25, 0.08, 3), 0.9, 0.35))
# morsure : deux rangées de dents qui claquent, ça croque
S['morsure'] = mix((knock(1500, 0.03), 0, 0.8), (soft(bp(noise(0.09), 1400, 6500) * env(0.09, 0.001, 5), 2.2), 0.008, 1.0), (thud(190, 70, 0.13), 0.008, 0.8), (knock(1300, 0.03), 0.07, 0.55), (soft(bp(noise(0.06), 1200, 5000) * env(0.06, 0.001, 6), 2), 0.075, 0.6))

# la flûte de Pan du Christ cosmique : cinq notes soufflées, un peu tremblées, qui montent puis retombent
def flute(f, d):
    t = t_(d); ff = f * (1 + 0.006 * np.sin(2 * np.pi * 5.0 * t))
    e = np.minimum(1, t / 0.05) * np.exp(-1.6 * t / d) * np.minimum(1, (d - t) / 0.06)
    tone = sine(ff, d) + 0.18 * sine(ff * 2, d) + 0.05 * sine(ff * 3, d)
    souffle = bp(noise(d), f * 0.8, f * 2.6) * (0.25 + 0.75 * np.exp(-12 * t))
    return (tone * 0.8 + souffle * 0.5) * e
S['flute'] = mix(*[(flute(N(s), d), st, g) for s, d, st, g in ((3, 0.32, 0, 0.8), (7, 0.26, 0.24, 0.8), (10, 0.26, 0.44, 0.85), (15, 0.5, 0.64, 0.9), (10, 0.7, 1.08, 0.75))])

def main(out, only=None):
    os.makedirs(out, exist_ok=True)
    for key, x in sorted(S.items()):
        if only and key not in only: continue
        x = np.asarray(x, dtype=float)
        y = norm(room(x))
        assert np.all(np.isfinite(y)), key
        with wave.open(os.path.join(out, key + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
        print(f'{key:18s} {len(y) / SR:5.2f} s  rms {20 * np.log10(np.sqrt(np.mean(y ** 2)) + 1e-9):6.1f} dB')

if __name__ == '__main__': main(sys.argv[1] if len(sys.argv) > 1 else 'Sons', set(sys.argv[2:]) or None)

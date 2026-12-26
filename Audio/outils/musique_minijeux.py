#!/usr/bin/env python3
"""Les musiques propres à certains événements en mini-jeux (demande de Loïc du 24 déc.). Tout est calculé (numpy seul) : composé ici, rien d'emprunté.
Chaque boucle fait un nombre entier de mesures, et la queue de la fin retombe sur le début : elle se raccorde sans clic.
  mini_chambre : la Chambre Rouge. Un jazz de nuit très lent : contrebasse qui descend par demi-tons, doigts qui claquent, balais, vibraphone, et quelques
                 notes jouées à l'envers.
  mini_champ : Aux Frontières du Champ. Un arpège de cinq notes et son écho, qui se décalent sans cesse de la mesure, une nappe, des grillons, une scie
               musicale qui siffle au loin, et une cloche de vache.
  mini_etables : la Porte des Étables. Une marche de désert : des tambours, un cor grave, une corde pincée, et des sabots de cheval en guise de caisse claire.
  mini_machin : le Machin. Le cœur d'une station polaire, à sept temps ; du vent, des verres frottés, et la boîte à musique d'une guirlande, avec une dent cassée.
  mini_seau : Seau. Une valse de salle de bains : des gouttes, une horloge, des cordes pincées, et la scie du mur, jouée à l'archet.
  mini_passager : le Passager en Trop. Le haut-parleur de la cantine joue une bossa d'ascenseur ; la bande s'arrête, le vaisseau respire, et quelqu'un la fredonne.
  mini_cube : le Casse-Tête. Une machine qui respire ; ses crans ne tombent que sur les nombres premiers. Un piano de jouet joue neuf notes, rangées en trois
              rangs de trois : à chaque tour, un rang ou une colonne tourne, comme sur le jouet, et l'air ne revient à sa place qu'à la fin.
  mini_bois : Au Coin du Bois. Une ronde jouée à la flûte à bec par une classe qui n'a pas répété ; la règle bat la mesure, claque, et tout se tait : il ne
              reste que le vent, des brindilles, et une boîte à musique qui connaît l'air.
  mini_chaine : la Chaîne Fantôme. Une berceuse de boîte à musique dans un salon, avec la neige de la télé en guise de balais ; puis quelqu'un change de chaîne
              toutes les deux mesures, et l'air continue, joué par la météo, les escargots, le téléachat et l'avis de recherche ; à la fin, on la fredonne.
  mini_tricycle : Pas Très Brillant. Quatre couloirs. Sur la moquette, le tricycle roule en sourdine et un basson fredonne le début du « Dies irae » (un chant
              du treizième siècle, à tout le monde) ; sur le parquet, derrière le mur, l'orchestre de la salle de bal en a fait un fox-trot.
  mini_borgne : le Trésor du Borgne. Une chanson de marins à six temps, jouée par un petit accordéon enroué ; elle commence par les notes que l'orgue du
              Borgne monte une à une. Des os font la caisse claire, un équipage la fredonne, le perroquet la siffle de travers, et la mer respire dessous.
  mini_sacre : Midsommeil. Une danse à trois temps pour deux violons, des talons et des mains, dans la gamme des flûtes de saule, où une note est trop haute et
              une autre trop basse ; puis tout s'arrête, sauf la ronde, qui respire ensemble, et l'ours, au basson, qui connaît l'air.
  mini_manon : MAnon. L'hymne d'un meeting : un orgue de prêcheur, une fanfare de foire, des mains, et le troupeau qui répond à chaque phrase. Tout va par treize :
              la treizième mesure est à lui, tout seul, et la vingt-sixième aussi. Au milieu, on baisse la voix, et quelqu'un tape M en morse, puis W.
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


def champ():
    b = 60 / 96; bars = 24; T = bars * 4 * b; p = Piste(T); rng = np.random.default_rng(1947)
    def verre(f, d=1.3): return env(ton(f, d, 0.3) + 0.42 * ton(f * 2.01, d, 0.17) + 0.16 * ton(f * 5.4, d, 0.05) + 0.1 * ton(f * 0.5, d, 0.35), 0.003, 0.1)
    def nappe(notes, d):
        tt = t(d); x = sum(np.sin(2 * np.pi * f * k * (1 + e) * tt + i + 2.1 * k) * a / k ** 1.3 for i, f in enumerate(notes) for e in (-0.0022, 0.0021) for k, a in ((1, 1.0), (2, 0.6), (3, 0.4), (4, 0.2)))
        return env(x * (0.82 + 0.18 * np.sin(2 * np.pi * 0.21 * tt)), 2.2, 2.6)
    def scie(notes, d):   # une lame de scie sous un archet : la note cherche sa place
        tt = t(d); f = np.interp(tt, [k[0] * d for k in notes], [k[1] for k in notes]); k = np.hanning(int(0.16 * SR)); f = np.convolve(np.pad(f, len(k), mode='edge'), k / k.sum(), 'same')[len(k):-len(k)]
        ph = 2 * np.pi * np.cumsum(f * (1 + 0.011 * np.sin(2 * np.pi * 5.6 * tt) * np.clip(tt / 0.9, 0, 1))) / SR; return env(np.sin(ph) + 0.09 * np.sin(2 * ph) + 0.05 * filtre(bruit(d, int(notes[0][1])), 1500, 5000), 0.3, 0.6)
    def cloche_vache(f=540): return env(filtre(np.sign(ton(f, 0.5, 9)) * 0.5 + np.sign(ton(f * 1.483, 0.5, 9)) * 0.4, 420, 3600) * decay(0.5, 0.09), 0.001, 0.08)
    # quatre couleurs de six mesures ; l'arpège a cinq notes, la mesure huit croches : il ne retombe jamais au même endroit
    suite = [(('D2', 'A2', 'F3'), ('D4', 'A4', 'F5', 'E5', 'A4')), (('A#1', 'F2', 'D3'), ('D4', 'A#4', 'F5', 'E5', 'C5')), (('G1', 'D2', 'A#2'), ('D4', 'G4', 'D#5', 'D5', 'A#4')), (('A1', 'E2', 'C#3'), ('C#4', 'G4', 'E5', 'D5', 'A#4'))]
    for k, (pad, arp) in enumerate(suite):
        t0 = k * 24 * b; p.pose(t0, nappe([N[n] for n in pad], 24 * b + 2.4), 0.085, -0.2 if k % 2 else 0.2); p.pose(t0, nappe([N[pad[0]]], 24 * b + 2.0), 0.16)
        for i in range(48):
            if i % 16 == 15: continue
            x = verre(N[arp[i % 5]]); z = t0 + i * b / 2; v = 0.3 if i % 5 == 0 else 0.2; p.pose(z, x, v, -0.35)
            for e, g in ((1, 0.5), (2, 0.26), (3, 0.13)): p.pose(z + e * 0.75 * b, x, v * g, 0.55 if e % 2 else -0.55)   # l'écho, à la croche pointée
        for bar in range(6): p.pose(t0 + bar * 4 * b, env(glisse(58, 41, 0.5) * decay(0.5, 0.16), 0.003, 0.1), 0.5)
    for z, f in ((14, 540), (30.5, 540), (31.5, 500), (62, 540), (78.5, 500), (79, 540), (94, 540)): p.pose(z * b, cloche_vache(f), 0.13, 0.6)
    # la scie, trois fois : une question, la même question, et pas de réponse
    p.pose(24 * b, scie([(0, N['A4']), (0.18, N['A4']), (0.24, N['A#5']), (0.55, N['A5']), (0.62, N['F5']), (1, N['E5'])], 8 * b), 0.15, 0.15); p.pose(48 * b, scie([(0, N['G4']), (0.2, N['G4']), (0.26, N['G#5']), (0.6, N['G5']), (0.7, N['D#5']), (1, N['D5'])], 8 * b), 0.15, -0.15); p.pose(76 * b, scie([(0, N['C#5']), (0.3, N['E5']), (0.42, N['A#5']), (1, N['G#5'])], 9 * b), 0.13, 0.1)
    # les grillons, qui se taisent quand la scie joue
    for g, (f, pan, pas) in enumerate(((4350, -0.8, 0.83), (4720, 0.75, 1.07), (3980, 0.2, 1.71))):
        z = 0.3 * g
        while z < T - 0.4:
            if not any(a * b < z < c * b for a, c in ((23, 33), (47, 57), (75, 86))): x = np.sin(2 * np.pi * f * t(0.26)) * (np.sin(2 * np.pi * 27 * t(0.26)) > 0.1); p.pose(z, env(filtre(x, f * 0.8, f * 1.2), 0.03, 0.06), 0.035, pan)
            z += pas * rng.uniform(0.92, 1.1)
    return salle(p.boucle(), 2.2, 0.6, 160, 6000, 720, 0.36)


def etables():
    b = 60 / 104; bars = 24; T = bars * 4 * b; p = Piste(T); rng = np.random.default_rng(1928)
    def cuivre(f, d, fort=1.0, n=3):   # quelques cors ensemble : plus la note est tenue, plus elle s'ouvre
        tt = t(d); u = np.clip(tt / 0.16, 0, 1) * np.clip((d - tt) / 0.14, 0, 1); o = np.zeros(len(tt))
        for i in range(n):
            ph = 2 * np.pi * np.cumsum(f * (1 + 0.0035 * (i - 1) + 0.03 * np.exp(-tt / 0.03) * (-1) ** i * 0.4 + 0.0045 * np.sin(2 * np.pi * (4.9 + 0.3 * i) * tt + i) * np.clip(tt / 0.6, 0, 1))) / SR
            o += sum(np.sin(k * ph + i) * k ** -0.75 * np.exp(-(k - 1) / (0.9 + 4.6 * fort * u)) for k in range(1, 13))
        return env(np.tanh(0.45 * o), 0.05, 0.12)
    def grosse(f=62, d=0.8): return env(glisse(f * 1.5, f, d) * decay(d, 0.24) + 0.35 * np.pad(filtre(bruit(0.06, int(f)), 100, 1500) * decay(0.06, 0.014), (0, int(d * SR) - int(0.06 * SR))), 0.002, 0.1)
    def darbouka(k, sec): d = 0.2; return env((ton(235 if not sec else 430, d, 0.045, (1, 0.5, 0.3)) if not sec else 0.4 * ton(640, d, 0.02, (1, 0.6))) + (0.5 if sec else 0.2) * filtre(bruit(d, 60 + k % 9), 1200, 6000) * decay(d, 0.022), 0.001, 0.05)
    def sabot(k, haut): d = 0.12; f = 980 if haut else 690; return env(filtre(bruit(d, 30 + k % 7), f * 0.75, f * 1.3) * decay(d, 0.016) * 2 + ton(f, d, 0.018, (1, 0.3)), 0.001, 0.04)   # deux demi-noix de coco
    def oud(f, d=1.3):
        tt = t(d); return env(sum(np.sin(2 * np.pi * f * k * np.sqrt(1 + 0.0004 * k * k) * tt) * a * np.exp(-tt * (1.7 + 1.25 * k)) for k, a in ((1, 0.9), (2, 1.0), (3, 0.55), (4, 0.62), (5, 0.3), (6, 0.24), (7, 0.12), (8, 0.1))) + 0.35 * np.pad(filtre(bruit(0.02, int(f)), 700, 5000) * decay(0.02, 0.005), (0, len(tt) - int(0.02 * SR))), 0.002, 0.15)
    def cordes(notes, d, trem=False):
        tt = t(d); x = sum(np.sin(2 * np.pi * f * k * (1 + e) * tt + i + 1.7 * k) / k ** 1.15 for i, f in enumerate(notes) for e in (-0.003, 0.0028) for k in range(1, 7)); return env(filtre(x, 90, 3400) * ((0.55 + 0.45 * np.abs(np.sin(2 * np.pi * 6.93 * tt))) if trem else 1), 0.35, 0.5)
    # la gamme du désert : ré, mi bémol, fa dièse, sol, la, si bémol, do
    basse = ['D2', 'D2', 'D#2', 'D2', 'G2', 'G2', 'D#2', 'A2'] * 2 + ['D2'] * 4 + ['G2', 'G2', 'A2', 'A2']
    accords = {'D2': ('D3', 'F#3', 'A3'), 'D#2': ('D#3', 'G3', 'A#3'), 'G2': ('D3', 'G3', 'A#3'), 'A2': ('E3', 'A3', 'C4')}
    for m in range(bars):
        z = m * 4 * b; calme = 16 <= m < 20; f = N[basse[m]]
        # les tambours : un, deux et demi, quatre ; ils se taisent quand la corde pincée raconte
        for c, g in ((0, 1.0), (1.5, 0.7), (3, 0.55)) if not calme else ((0, 0.7),): p.pose(z + c * b, grosse(), 0.9 * g)
        for c in range(8):
            if not calme or c in (3, 6): p.pose(z + c * b / 2 + rng.uniform(-0.004, 0.004), darbouka(c + m, c in (2, 3, 6, 7)), 0.2 if c % 2 else 0.28, 0.4)
        # les sabots : clop, clop-clop, et ils s'arrêtent au bout de quatre mesures pour regarder
        if m % 8 != 7:
            for c in (0, 0.67, 1, 1.67, 2, 2.67, 3, 3.67): p.pose(z + c * b, sabot(int(c * 3) + m, c % 1 < 0.1), 0.17 if c % 1 < 0.1 else 0.11, -0.45 + 0.3 * np.sin(2 * np.pi * m / 8))
        else: p.pose(z + 3 * b, sabot(m, False), 0.2, -0.2)
        # la basse : un tuba qui marche
        for c, q, g in ((0, 1, 1.0), (1.5, 1, 0.8), (2, 1.4983, 0.8), (3, 1, 0.85), (3.5, 1.0595 if m % 2 else 0.8909, 0.7)) if not calme else ((0, 1, 0.7),): p.pose(z + c * b, cuivre(f * q, 0.42 * b * (2.2 if c == 0 else 1.1) if not calme else 3.4 * b, 0.35, 2), 0.26 * g)
        if m >= 4: p.pose(z, cordes([N[n] for n in accords[basse[m]]], 4 * b + 0.4, trem=m % 8 >= 4), 0.055 if not calme else 0.035, 0.25)
    # le cor : une question de quatre mesures, puis la même qui monte ; au retour, à deux voix
    chant = [(0, 1.5, 'D4'), (1.5, 0.5, 'F#4'), (2, 2, 'A4'), (4, 1, 'A#4'), (5, 1, 'A4'), (6, 2, 'F#4'), (8, 1.5, 'G4'), (9.5, 0.5, 'F#4'), (10, 1, 'D#4'), (11, 1, 'F#4'), (12, 3.5, 'D4'),
             (16, 1.5, 'G4'), (17.5, 0.5, 'A4'), (18, 2, 'A#4'), (20, 1, 'C5'), (21, 1, 'A#4'), (22, 2, 'G4'), (24, 1, 'A#4'), (25, 1, 'G4'), (26, 1.5, 'D#4'), (27.5, 0.5, 'F#4'), (28, 3.5, 'E4')]
    for c, d, n in chant:
        p.pose(c * b, cuivre(N[n], d * b * 0.96, 0.8), 0.3, -0.15)
        p.pose((32 + c) * b, cuivre(N[n], d * b * 0.96, 1.0), 0.32, -0.15); bas = {'D4': 'A3', 'F#4': 'D4', 'A4': 'F#4', 'A#4': 'G4', 'G4': 'D4', 'D#4': 'A#3', 'C5': 'G4', 'E4': 'C#4'}[n]; p.pose((32 + c) * b, cuivre(N[bas], d * b * 0.96, 0.7), 0.2, 0.2)
    # la corde pincée, seule dans le sable, et son écho
    for i, (c, n) in enumerate(((0, 'D4'), (0.5, 'D#4'), (1, 'F#4'), (1.5, 'G4'), (2, 'A4'), (3, 'A#4'), (3.5, 'A4'), (4, 'G4'), (4.5, 'F#4'), (5, 'G4'), (5.5, 'F#4'), (6, 'D#4'), (7, 'D4'), (8, 'A4'), (8.5, 'A#4'), (9, 'C5'), (9.5, 'A#4'), (10, 'A4'), (10.5, 'G4'), (11, 'F#4'), (12, 'G4'), (12.33, 'F#4'), (12.67, 'D#4'), (13, 'F#4'), (14, 'D4'))):
        x = oud(N[n]); p.pose((64 + c) * b, x, 0.4, 0.1)
        for e, g in ((1, 0.3), (2, 0.14)): p.pose((64 + c + 0.75 * e) * b, x, 0.4 * g, -0.5 if e % 2 else 0.5)
    # tout le monde revient : un roulement, une montée
    for i in range(32): p.pose((80 + i * 0.5) * b if i < 16 else (88 + (i - 16) * 0.5) * b, darbouka(i, True), 0.1 + 0.012 * i, -0.2)
    for c, d, n in ((80, 3.8, 'D4'), (84, 3.8, 'G4'), (88, 3.8, 'A4'), (92, 1.9, 'C#5'), (94, 1.9, 'E5')): p.pose(c * b, cuivre(N[n], d * b, 0.4 + 0.01 * (c - 80) * 4), 0.24, 0.1); p.pose(c * b, cuivre(N[n] / 2, d * b, 0.4), 0.2, -0.3)
    return salle(p.boucle(), 2.0, 0.5, 120, 6500, 740, 0.34)


def machin():
    b = 60 / 92; bars = 14; T = bars * 7 * b; p = Piste(T); rng = np.random.default_rng(1938)
    def pouls(f, d=0.95):   # le cœur de la station : une corde grave de synthétiseur, bouchée, qui retombe un peu
        tt = t(d); ph = 2 * np.pi * np.cumsum(f * (1 + 0.05 * np.exp(-tt / 0.05))) / SR; x = sum(np.sin(k * ph) * k ** -0.8 * np.exp(-tt * (1.2 + 0.9 * k)) for k in range(1, 9)); return env(np.tanh(1.2 * x), 0.012, 0.2)
    def glace(notes, d):   # des verres frottés du bout du doigt : la note met longtemps à venir
        tt = t(d); x = sum(np.sin(2 * np.pi * f * (1 + e) * tt + 1.9 * i) * (0.75 + 0.25 * np.sin(2 * np.pi * (0.37 + 0.06 * i) * tt + i)) + 0.16 * np.sin(2 * np.pi * f * 2.76 * tt) for i, f in enumerate(notes) for e in (-0.0016, 0.0019)); return env(x, 1.6, 2.2)
    def boite(f, d=1.5): return env(ton(f, d, 0.42) + 0.3 * ton(f * 4.07, d, 0.12) + 0.12 * ton(f * 9.3, d, 0.03) + 0.2 * np.pad(filtre(bruit(0.02, int(f)), 2500, 9000) * decay(0.02, 0.004), (0, int(d * SR) - int(0.02 * SR))), 0.001, 0.2)
    def cordes(notes, d):   # quelques archets tout près du chevalet, qui tremblent de froid
        tt = t(d); x = sum(np.sin(2 * np.pi * f * k * (1 + e) * tt + i + 1.3 * k) / k ** 0.9 for i, f in enumerate(notes) for e in (-0.004, 0.0035) for k in range(1, 9)); return env(filtre(x, 300, 5200) * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 7.3 * tt))) * np.linspace(0.15, 1, len(tt)), 0.5, 0.12)
    # sept temps : boum, boum-ba, et un trou où l'on écoute dehors
    graves = ['D2', 'D2', 'D2', 'D#2', 'D2', 'D2', 'C2', 'C#2', 'D2', 'D2', 'A#1', 'A1', 'D2', 'D2']
    accords = [('A3', 'D4', 'E4'), ('A3', 'C4', 'G4'), ('G3', 'C4', 'F#4'), ('A3', 'D4', 'G#4'), ('F3', 'A#3', 'E4'), ('G3', 'C#4', 'E4')]
    for m in range(bars):
        z = m * 7 * b; f = N[graves[m]]
        for c, q, g in ((0, 1, 1.0), (1, 1, 0.72), (1.5, 2 ** (1 / 12) if m % 4 == 3 else 1, 0.6), (4, 1, 0.8)): p.pose(z + c * b, pouls(f * q), 0.62 * g)
        p.pose(z, env(ton(f / 2, 7 * b + 0.3, None, (1, 0.5, 0.2)), 0.8, 0.8), 0.16)
        if m % 2 == 0 and 2 <= m < 14: p.pose(z, glace([N[n] * 2 for n in accords[(m // 2 - 1) % 6]], 14 * b + 1.6), 0.05, -0.3 if m % 4 else 0.3)
        # la glace qui travaille, dehors
        if m % 3 == 1: q = rng.uniform(2, 3.4); p.pose(z + q * b, env(filtre(glisse(1500, 260, 0.5, (1, 0.6, 0.4)) * decay(0.5, 0.06) + bruit(0.5, 60 + m) * decay(0.5, 0.012), 220, 5200), 0.001, 0.2), 0.2, rng.uniform(-0.8, 0.8))
    # la boîte à musique de la guirlande : une ritournelle de fête, trop lente, avec une dent cassée
    ritournelle = [(0, 'D5'), (1, 'F5'), (1.5, 'E5'), (2, 'D5'), (3, 'A5'), (4, 'G5'), (5, 'E5'), (7, 'F5'), (8, 'A5'), (8.5, 'G5'), (9, 'F5'), (10, 'D6'), (11, None), (12, 'C#6'), (14, 'D5'), (15, 'F5'), (15.5, 'E5'), (16, 'D5'), (17, 'A5'), (18, 'G5'), (19, 'G#5'), (21, 'F5'), (22, 'E5'), (23, 'C#5'), (24, 'D5')]
    for t0, trans, g in ((28, 1, 0.25), (63, 0.5, 0.19)):
        for i, (c, n) in enumerate(ritournelle):
            if n is None: p.pose((t0 + c) * b, env(filtre(bruit(0.03, 77), 900, 5000) * decay(0.03, 0.006)), 0.25, 0.45); continue
            if t0 == 63 and c > 19: break
            p.pose((t0 + c) * b + 0.012 * i % 0.05, boite(N[n] * trans * (1 + 0.004 * np.sin(i * 1.7))), g, 0.45); p.pose((t0 + c + 0.75) * b, boite(N[n] * trans, 0.9), g * 0.25, -0.5)
    p.pose(84 * b, cordes([N['D4'], N['D#4'], N['A4']], 14 * b), 0.028, 0.2); p.pose(49 * b, cordes([N['C4'], N['C#4'], N['G4']], 7 * b), 0.024, -0.3)
    # le vent : deux souffles qui tournent, un nombre entier de fois
    n = p.n; tt = np.arange(n) / SR; o = p.boucle()
    for lo, hi, g, k, pan in ((140, 620, 0.16, 5, -0.5), (650, 1250, 0.075, 7, 0.55), (2200, 5200, 0.03, 11, 0.0)):
        x = filtre(np.random.default_rng(int(lo)).standard_normal(n), lo, hi); x = x / np.sqrt(np.mean(x ** 2)) * (0.45 + 0.55 * np.sin(2 * np.pi * k * tt / T + lo) ** 2) * (0.8 + 0.2 * np.sin(2 * np.pi * (3 * k + 1) * tt / T)); a = (pan + 1) * np.pi / 4; o[:, 0] += x * g * np.cos(a); o[:, 1] += x * g * np.sin(a)
    return salle(o, 2.4, 0.7, 150, 6000, 760, 0.34)


def seau():
    b = 60 / 138; bars = 48; T = bars * 3 * b; p = Piste(T); rng = np.random.default_rng(2004)
    def pince(f, d=0.5, tau=0.13):   # des cordes pincées dans une pièce carrelée
        tt = t(d); return env(sum(np.sin(2 * np.pi * f * k * tt) * k ** -0.9 * np.exp(-tt / tau * (0.7 + 0.45 * k)) for k in range(1, 8)) + 0.16 * filtre(bruit(d, int(f)), 1200, 6000) * decay(d, 0.006), 0.002, 0.08)
    def basse(f, d=0.75): tt = t(d); return env(np.tanh(1.3 * sum(np.sin(2 * np.pi * f * k * tt) * k ** -1.1 * np.exp(-tt * (2.4 + 1.6 * k)) for k in range(1, 7))), 0.004, 0.2)
    def lame(notes):   # la scie du mur, sous son archet : elle glisse d'une note à l'autre, et tremble quand elle la tient
        d = sum(q for _, q in notes) * b; n = int(d * SR); cible = np.zeros(n); fort = np.zeros(n); x = 0
        for f, q in notes: k = int(q * b * SR); cible[x:x + k] = f or cible[x - 1]; fort[x:x + k] = 0.0 if not f else 1.0; x += k
        cible[x:] = cible[x - 1]; k = int(0.085 * SR); w = np.hanning(2 * k + 1); w /= w.sum(); g = np.exp(np.convolve(np.pad(np.log(cible), k, mode='edge'), w, mode='valid')); e = np.convolve(np.pad(fort, k, mode='edge'), w, mode='valid')
        tt = np.arange(n) / SR; tenue = np.convolve(np.pad((np.abs(np.gradient(g)) < 0.004) * 1.0, 4 * k, mode='edge'), np.ones(8 * k + 1) / (8 * k + 1), mode='valid'); ph = 2 * np.pi * np.cumsum(g * (1 + 0.013 * tenue * np.sin(2 * np.pi * 5.7 * tt))) / SR
        return env((np.sin(ph) + 0.1 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph) + 0.035 * filtre(bruit(n / SR, 41)[:n], 2500, 7500)) * e * (0.82 + 0.18 * np.sin(2 * np.pi * 5.7 * tt + 1)), 0.12, 0.25)
    def goutte(f): d = 0.16; return env(glisse(f * 0.8, f * 1.32, 0.05) * decay(0.05, 0.03), 0.002, 0.015) if f > 3000 else env(np.pad(glisse(f * 0.82, f * 1.2, 0.045), (0, int(d * SR) - int(0.045 * SR))) + ton(f * 1.2, d, 0.03), 0.002, 0.05)
    def canard(): return env(filtre(np.tanh(3 * glisse(820, 1180, 0.08, (1, 0.8, 0.6))), 700, 6000), 0.006, 0.03)
    # une valse de salle de bains : la mineur, un accord par mesure
    A = [('A2', ('C4', 'E4')), ('A2', ('C4', 'E4')), ('G#2', ('B3', 'E4')), ('E2', ('B3', 'D4')), ('D3', ('D4', 'F4')), ('C3', ('C4', 'E4')), ('B2', ('B3', 'D#4')), ('E2', ('B3', 'D4'))]
    B = [('F2', ('A3', 'C4')), ('F2', ('A3', 'C4')), ('C3', ('C4', 'E4')), ('C3', ('C4', 'E4')), ('D3', ('A3', 'F4')), ('A2', ('C4', 'E4')), ('B2', ('A3', 'D#4')), ('E2', ('G#3', 'D4'))]
    C = [('A2', ('C4', 'E4')), ('A#2', ('C#4', 'E4')), ('B2', ('D4', 'F4')), ('C3', ('D#4', 'F#4')), ('C#3', ('E4', 'G4')), ('D3', ('F4', 'G#4')), ('D#3', ('F#4', 'A4')), ('E2', ('G#3', 'D4'))]
    for m, (g, acc) in enumerate(A + A + B + A + C + A):
        z = m * 3 * b; p.pose(z, basse(N[g]), 0.5, -0.1)
        for c in (1, 2):
            for i, n in enumerate(acc): p.pose((m * 3 + c) * b + 0.008 * i, pince(N[n]), 0.17, 0.3 if i else 0.12)
        # l'horloge ; les gouttes tombent dans l'accord, jamais tout à fait au même endroit
        for c in range(3): p.pose((m * 3 + c) * b, env(filtre(bruit(0.03, 7 + c % 2), 2600 if c else 1700, 8000) * decay(0.03, 0.005)), 0.13 if c else 0.2, 0.5 if (m * 3 + c) % 2 else -0.5)
        for c in rng.choice([0.5, 1.5, 2.5, 1, 2], 2 if m % 2 else 1, replace=False): p.pose((m * 3 + c) * b, goutte(N[acc[rng.integers(2)]] * rng.choice([2, 4])), 0.15, rng.uniform(-0.9, 0.9))
        if m in (7, 23, 47): p.pose((m * 3 + 1) * b, canard(), 0.13, 0.6); p.pose((m * 3 + 1.5) * b, canard(), 0.1, 0.6)
        if m % 16 == 13: p.pose((m * 3 + 2) * b, env(filtre(np.tanh(3 * glisse(560, 760, 0.5)) * (0.55 + 0.45 * np.sin(2 * np.pi * 29 * t(0.5))), 500, 4200), 0.05, 0.15), 0.05, -0.7)
    f = lambda q: [(N[n] if n else 0, d) for n, d in q]
    chant = f([('E5', 2), ('D#5', 1), ('E5', 2), ('C5', 1), ('B4', 2), ('G#4', 1), ('B4', 3), ('D5', 2), ('C5', 1), ('C5', 2), ('A4', 1), ('F#5', 2), ('D#5', 1), ('E5', 2), (None, 1)])
    reponse = f([('E5', 2), ('D#5', 1), ('E5', 2), ('A5', 1), ('G#5', 2), ('F5', 1), ('E5', 3), ('F5', 1), ('E5', 1), ('D5', 1), ('C5', 2), ('A4', 1), ('B4', 1), ('C5', 1), ('D#5', 1), ('E5', 2), (None, 1)])
    pont = f([('A5', 2), ('G5', 1), ('F5', 3), ('G5', 2), ('E5', 1), ('C5', 3), ('F5', 1), ('E5', 1), ('D5', 1), ('E5', 2), ('C5', 1), ('B4', 1), ('C5', 1), ('D#5', 1), ('E5', 2), (None, 1)])
    for m, notes, g in ((8, chant, 0.2), (16, pont, 0.2), (24, reponse, 0.21), (40, chant, 0.2)): p.pose(m * 3 * b, lame(notes), g, 0.15)
    # l'heure tourne : la gamme monte d'un demi-ton par mesure, les cordes tremblent
    for m in range(32, 40):
        x = N['A4'] * 2 ** ((m - 32) / 12); d = 3 * b + 0.1; tt = t(d); q = sum(np.sin(2 * np.pi * x * k * (1 + e) * tt + k) / k for e in (-0.004, 0.004) for k in range(1, 7)); p.pose(m * 3 * b, env(filtre(q, 400, 5200) * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 7.8 * tt))), 0.06, 0.1), 0.026 + 0.004 * (m - 32), -0.35)
    return salle(p.boucle(), 1.7, 0.5, 260, 7800, 145, 0.36)


def passager():
    b = 60 / 96; bars = 32; T = bars * 4 * b; p = Piste(T); rng = np.random.default_rng(1979); n = int(T * SR); tt = np.arange(n) / SR; tour = lambda k: 2 * np.pi * k * tt / T   # k tours par boucle : tout se raccorde
    # ---- le vaisseau : deux moteurs presque d'accord, l'air qui respire toutes les deux mesures
    f1, f2 = round(36.7 * T) / T, round(55.3 * T) / T; moteur = sum(np.sin(2 * np.pi * f * k * tt + k) / k ** 1.5 * (0.75 + 0.25 * np.sin(tour(q) + k)) for f, q in ((f1, 7), (f1 + 3 / T, 5), (f2, 9)) for k in (1, 2, 3, 4))
    air = filtre(bruit(T, 1980)[:n], 260, 1300) * (0.5 - 0.5 * np.cos(tour(16))) ** 2; tole = filtre(bruit(T, 1981)[:n], 45, 160)
    for c, s in ((0, 1.0), (1, 0.94)): p.b[:n, c] += 0.024 * moteur * s + 0.02 * air + 0.022 * tole * (0.6 + 0.4 * np.sin(tour(3) + c))
    # le cœur, loin sous le plancher
    for m in range(bars):
        for d, g in ((0, 0.2), (0.42, 0.12)): p.pose(m * 4 * b + d * b, env(glisse(64, 41, 0.3) * decay(0.3, 0.09), 0.006, 0.05), g)
    # la sonde : une note, et la coque qui la renvoie d'un bord à l'autre
    for m in range(1, bars, 4):
        for k in range(6): p.pose((m * 4 + 2 + 0.75 * k) * b, env(ton(1244 if m % 8 == 1 else 1109, 0.5, 0.16, (1, 0.1)), 0.01, 0.1), 0.05 * 0.62 ** k, 0.8 * (-1) ** k)
    # ---- le haut-parleur de la cantine : une bossa d'ascenseur, à l'orgue, enregistrée sur une bande fatiguée
    h = np.zeros(int(T * SR) + 4 * SR)
    def pose_h(t0, x, g): i = int(t0 * SR); m = min(len(x), len(h) - i); h[i:i + m] += x[:m] * g
    def basse(f, d): return env(np.tanh(1.2 * ton(f, d, 0.4, (1, 0.5, 0.25, 0.1))), 0.006, 0.08)
    def orgue(f, d): q = t(d); ph = 2 * np.pi * f * q + 0.09 * np.sin(2 * np.pi * 6.1 * q); return env(np.sin(ph) + 0.45 * np.sin(2 * ph) + 0.22 * np.sin(3 * ph) + 0.12 * np.sin(4 * ph), 0.02, 0.07)
    bord = lambda k: env(filtre(bruit(0.05, 60 + k), 900, 4200) * decay(0.05, 0.007) + 0.8 * ton(870, 0.05, 0.012), 0.001, 0.01); oeufs = lambda k: env(filtre(bruit(0.07, 80 + k), 3000, 9500) * decay(0.07, 0.018), 0.012, 0.02)
    ACC = [('D2', 'A2', 'F3 C4 E4'), ('D2', 'A2', 'F3 C4 E4'), ('G2', 'D2', 'F3 B3 E4'), ('G2', 'D2', 'F3 B3 E4'), ('C2', 'G2', 'E3 B3 D4'), ('C2', 'G2', 'E3 B3 D4'), ('A2', 'E2', 'G3 C#4 A#4'), ('A2', 'E2', 'G3 C#4 A#4'),
           ('D2', 'A2', 'F3 C4 E4'), ('G2', 'D2', 'F3 B3 E4'), ('E2', 'B2', 'G3 B3 D4'), ('A2', 'E2', 'G3 C#4 A#3'), ('D2', 'A2', 'F3 A3 C4'), ('G2', 'D2', 'F3 G#3 B3'), ('C2', 'G2', 'E3 B3 D4'), ('C2', 'G2', 'E3 A3 D4')]
    CHANT = [(None, .5), ('F5', .5), ('E5', .5), ('D5', .5), ('E5', 1), ('C5', 1), ('A4', 2.5), (None, .5), ('C5', .5), ('D5', .5), ('E5', 1.5), ('D5', .5), ('B4', 1), ('A4', 1), ('E5', 3), (None, 1),
             (None, .5), ('G5', .5), ('E5', .5), ('D5', .5), ('E5', 1), ('B4', 1), ('D5', 2.5), (None, .5), ('B4', .5), ('C5', .5), ('C#5', 1.5), ('A#4', .5), ('G4', 1), ('A4', 1), ('E4', 3), (None, 1),
             (None, .5), ('F5', .5), ('E5', .5), ('D5', .5), ('F5', 1), ('A5', 1), ('G5', 2.5), (None, .5), ('F5', .5), ('E5', .5), ('D5', 1.5), ('B4', .5), ('G4', 1), ('B4', 1), ('A#4', 1.5), ('C#5', .5), ('E5', 2),
             ('D5', 1.5), ('C5', .5), ('A4', 1), ('F4', 1), ('G#4', 1.5), ('B4', .5), ('D5', 1), ('F5', 1), ('E5', 3.5), (None, 4.5)]
    for tourne in range(2):
        z0 = tourne * 16 * 4 * b
        for m, (g, q, acc) in enumerate(ACC):
            z = z0 + m * 4 * b; pose_h(z, basse(N[g], 0.8), 0.6); pose_h(z + 1.5 * b, basse(N[g], 0.35), 0.4); pose_h(z + 2 * b, basse(N[q], 0.8), 0.55); pose_h(z + 3.5 * b, basse(N[q], 0.3), 0.35)
            for c, d in ((0, 1.2), (1.5, 0.35), (2.5, 1.0)) if m % 2 == 0 else ((0.5, 0.35), (1.5, 1.4), (3.5, 0.3)):
                for k in acc.split(): pose_h(z + c * b, orgue(N[k], d * b), 0.085)
            for c in ((0, 1.5, 3) if m % 2 == 0 else (1, 2.5)): pose_h(z + c * b, bord(m), 0.5)
            for c in range(8): pose_h(z + c * b / 2, oeufs(c), 0.12 if c % 2 else 0.2)
        x = z0
        for nom, d in CHANT:
            if nom: q = orgue(N[nom], d * b * 0.93) + 0.5 * orgue(N[nom] * 2, d * b * 0.93); pose_h(x, q, 0.17)
            x += d * b
    # la bande : elle pleure un peu ; à la mesure 13 elle ralentit et s'arrête, puis elle repart de travers, comme si quelqu'un était assis dessus
    m = lambda k: k * 4 * b; pts = [(0, 1), (m(13), 1), (m(14.2), 0.5), (m(15), 0.0001), (m(23), 0.0001), (m(24), 0.7), (m(28), 0.74), (m(30.5), 1), (T, 1)]
    v = np.interp(tt, [a for a, _ in pts], [q for _, q in pts]) * (1 + 0.006 * np.sin(tour(37)) + 0.004 * np.sin(tour(171))); lu = np.cumsum(v) / SR; lu += T - lu[-1]   # la dernière note lue est la fin du morceau : la première est la suivante
    son = np.interp(lu * SR, np.arange(len(h)), h); son *= np.clip(np.interp(tt, [a for a, _ in pts], [min(1, 1.6 * q) for _, q in pts]), 0, 1); son = filtre(np.tanh(1.5 * son), 330, 3300); son += 0.012 * filtre(bruit(T, 1984)[:n], 700, 4200) * (0.35 + 0.65 * (v > 0.02))
    p.b[:n, 0] += 0.2 * son; p.b[:n, 1] += 0.31 * son
    # ---- quand la bossa se tait : des verres, une petite main qui court sur la tôle, et quelqu'un qui fredonne l'air, plus bas
    def verre(f, d): q = t(d); return env((np.sin(2 * np.pi * f * q) + 0.35 * np.sin(2 * np.pi * f * 2.003 * q) + 0.12 * np.sin(2 * np.pi * f * 3.01 * q)) * (0.75 + 0.25 * np.sin(2 * np.pi * 4.3 * q)), 0.9, 1.6)
    for k, (z, f, pan) in enumerate(((14.5, 'E5', -0.6), (15.5, 'F5', 0.5), (16.5, 'B4', -0.2), (18, 'A#5', 0.7), (19, 'E5', -0.7), (20, 'D#5', 0.3), (21.5, 'F5', -0.4), (22.5, 'G#4', 0.6))): p.pose(m(z), verre(N[f], 5.2), 0.06, pan)
    for z, sens in ((17.25, 1), (21.0, -1), (25.5, 1)):
        for k in range(18): p.pose(m(z) + 0.055 * k + rng.uniform(0, 0.012), env(filtre(bruit(0.05, 300 + k), 700, 3600) * decay(0.05, 0.008) + 0.3 * ton(560 + 37 * (k % 5), 0.05, 0.015), 0.001, 0.01), 0.1 * np.sin(np.pi * (k + 1) / 19), sens * (-0.9 + 1.8 * k / 17))
    def fredonne(f, d): q = t(d); ph = 2 * np.pi * np.cumsum(f * (1 + 0.009 * np.sin(2 * np.pi * 4.8 * q) * np.clip(q / 0.4, 0, 1))) / SR; return env(filtre(sum(np.sin(ph * k) / k ** 1.3 for k in range(1, 8)), 90, 900), 0.08, 0.15)
    x = m(17)
    for nom, d in CHANT[:16]:
        if nom: p.pose(x + rng.uniform(-0.02, 0.05), fredonne(N[nom] / 2, d * b * 0.95), 0.09, -0.15)
        x += d * b * 1.25   # il traîne
    return salle(p.boucle(), 2.4, 0.7, 180, 5200, 1986, 0.34)


def cube():
    b = 60 / 96; q = b / 4; tours = 12; p = Piste(tours * 8 * b); rng = np.random.default_rng(1997); deb = lambda k: k * 8 * b
    premiers = [k for k in range(2, 32) if all(k % d for d in range(2, k))]   # 2 3 5 7 11 13 17 19 23 29 31
    # trois tons, comme trois salles : la mineur, do mineur, fa dièse mineur, et retour
    ton_ = lambda k: (0, 0, 0, 3, 3, 3, -3, -3, -3, 0, 0, 0)[k]
    H = lambda f, d: f * 2 ** (d / 12)
    def cran(k, g=1.0): return env(filtre(bruit(0.1, 400 + k), 1000, 6500) * decay(0.1, 0.006) + g * sum(a * ton(f * (1 + 0.02 * (k % 4)), 0.1, z, (1,)) for f, z, a in ((330, 0.03, 0.8), (720, 0.018, 0.5), (1500, 0.01, 0.3))), 0.001, 0.03)
    def jouet(f, d=1.3): return env(ton(f, d, 0.34, (1, 0.12)) + 0.5 * ton(f * 2.76, d, 0.09, (1,)) + 0.22 * ton(f * 5.4, d, 0.035, (1,)) + 0.3 * np.pad(filtre(bruit(0.02, int(f)), 1200, 7000) * decay(0.02, 0.004), (0, int(d * SR) - int(0.02 * SR))), 0.001, 0.2)
    def corde(f, d, tau=0.24): z = t(d); ph = 2 * np.pi * f * z; return env(np.tanh(1.2 * sum(a * np.sin(ph * k) * np.exp(-z / (tau / (0.6 + 0.4 * k))) for k, a in ((1, 0.8), (2, 0.75), (3, 0.5), (4, 0.3), (5, 0.18)))), 0.003, 0.05)
    def cordes(f, d, g): z = t(d); return env(filtre(sum(np.sin(2 * np.pi * f * k * (1 + e) * z) / k for e in (-0.005, 0.0, 0.006) for k in range(1, 9)) * (0.6 + 0.4 * np.sin(2 * np.pi * 11.5 * z + g)), 300, 5200), d * 0.45, d * 0.3)
    def claque(k): d = 1.6; return env(filtre(bruit(d, 440 + k), 90, 1400) * decay(d, 0.1) + 0.5 * sum(a * ton(f, d, z, (1,)) for f, z, a in ((148, 0.35, 1.0), (223, 0.28, 0.7), (391, 0.16, 0.45), (617, 0.1, 0.3))), 0.002, 0.4)
    # ---- l'air : neuf notes, trois rangs de trois ; les gestes, puis les mêmes à l'envers
    air = np.array([['A4', 'C5', 'E5'], ['D5', 'B4', 'G#4'], ['A4', 'E4', 'A5']])
    def geste(m, g):
        m = m.copy(); s = -1 if g < 0 else 1; k = abs(g) - 1
        if k < 3: m[k] = np.roll(m[k], s)
        else: m[:, k - 3] = np.roll(m[:, k - 3], s)
        return m
    gestes = [0, 1, 5, -3, 4, 2, 0, -2, -4, 3, -5, -1]; temps = (0, 1, 2, 4, 5, 6, 8, 9, 10); m = air
    for k in range(tours):
        if gestes[k]: m = geste(m, gestes[k])
        z = deb(k); d = ton_(k); tard = 0.012 if k in (0, 11) else 0.026
        for i, n in enumerate(m.ravel()):
            x = z + temps[i] * b / 2 + rng.uniform(0, tard); p.pose(x, jouet(H(N[n], d)), 0.3 if i % 3 == 0 else 0.22, -0.35 + 0.35 * (i % 3))
            if k >= 9 and i % 3 == 0: p.pose(x, jouet(H(N[n] * 2, d)), 0.09, 0.4)
        # la mesure finit sur une question : deux notes à côté, une fois sur deux
        if k % 2: p.pose(z + 6 * b, jouet(H(N['G#5'], d)), 0.13, 0.6); p.pose(z + 6.5 * b, jouet(H(N['A5'] if k == 11 else N['F5'], d)), 0.11, 0.65)
        # la machine : un cran sur chaque nombre premier, un autre plus loin, et un creux grave sur les pas de la basse
        for j, n in enumerate(premiers): p.pose(z + n * q, cran(j), 0.5 if n in (3, 11, 19) else 0.34, 0.55 * (-1) ** j); p.pose(z + n * q + 0.75 * b, filtre(cran(j + 5, 0.4), 1500, 6000), 0.06, -0.8 * (-1) ** j)
        # la basse : elle marche sur 0, 7, 11, 16, 23, 27 ; elle se tait au premier tour et quand la salle roule
        if k not in (0, 3, 6):
            for n, f in ((0, 'A2'), (7, 'A2'), (11, 'C3'), (16, 'F2'), (23, 'E2'), (27, 'G#2')): p.pose(z + n * q, corde(H(N[f], d), 0.55), 0.42 if n in (0, 16) else 0.3, -0.05)
        # elle respire : un tour pour inspirer, un tour pour souffler
        n_ = int(8 * b * SR); so = filtre(bruit(8 * b, 460 + k), 260 if k % 2 else 420, 1100 if k % 2 else 1900) * np.sin(np.pi * np.linspace(0, 1, n_)) ** 2; p.pose(z, so, 0.32, 0.3 * (-1) ** k)
        # le bourdon : une quinte un peu fausse
        z_ = t(8 * b + 0.8); bo = sum(a * np.sin(2 * np.pi * H(f, d) * z_ + a) for f, a in ((110.0, 0.5), (110.7, 0.5), (164.6, 0.45), (165.5, 0.35), (220.3, 0.3), (329.0, 0.12))); p.pose(z, env(np.tanh(bo), 0.8, 0.8), 0.13)
    # quand la salle change, tout roule : des crans de plus en plus serrés, une masse qui se cale, et la porte d'une autre salle qui claque, loin
    for k in (3, 6, 9):
        z = deb(k)
        for j in range(12): p.pose(z - 1.6 * b * (1 - (j / 12) ** 0.7), cran(20 + j, 1.5), 0.16 + 0.025 * j, -0.7 + 1.4 * j / 11)
        p.pose(z, claque(k), 0.75); p.pose(z, corde(H(N['A2'], ton_(k)), 1.2, 0.5), 0.45)
    for x, k, pan in ((1.55, 11, -0.8), (4.8, 12, 0.8), (7.4, 13, -0.6), (10.3, 14, 0.7)): p.pose(deb(x), filtre(claque(k), 120, 900), 0.4, pan)
    # les cordes : elles arrivent dans la troisième salle, montent d'un demi-ton par tour, et se taisent quand l'air retrouve sa place
    for k, notes in ((6, ('F#5', 'C6')), (7, ('G5', 'C#6')), (8, ('G#5', 'D6')), (9, ('E5', 'A#5')), (10, ('E5', 'A5'))):
        for i, n in enumerate(notes): p.pose(deb(k) + 0.3 * i, cordes(N[n], 8 * b, i), 0.035, -0.5 + i)
    return salle(p.boucle(), 1.9, 0.5, 200, 5600, 1997, 0.3)


def bois():
    c = 60 / 66 / 3; mes = 6 * c; bars = 32; p = Piste(bars * mes); rng = np.random.default_rng(1999); m = lambda k: k * mes
    # l'air : une ronde à six temps, écrite pour elle. (note, nombre de croches)
    A = [('A4', 2), ('F4', 1), ('D4', 2), ('E4', 1), ('F4', 2), ('G4', 1), ('A4', 3), ('A#4', 2), ('A4', 1), ('G4', 2), ('E4', 1), ('F4', 3), ('E4', 3)]
    A2 = A[:7] + [('G4', 2), ('F4', 1), ('E4', 2), ('C#4', 1), ('D4', 6)]
    B = [('D5', 2), ('C5', 1), ('A4', 2), ('C5', 1), ('A#4', 2), ('G4', 1), ('A4', 3), ('D5', 2), ('C5', 1), ('A#4', 2), ('G4', 1), ('A4', 6)]
    def flute(f, d, faux, graine, couac=False):   # une flûte à bec d'école : du souffle, une langue qui claque, et jamais tout à fait la note
        z = t(d); j = 2 ** ((faux + 14 * np.sin(2 * np.pi * 0.9 * z + graine)) / 1200) * (1 - 0.035 * np.exp(-z / 0.03)) * (1 + 0.005 * np.sin(2 * np.pi * 5.3 * z) * np.clip((z - 0.2) / 0.3, 0, 1))
        if couac: j = j * np.where(z > d * 0.35, 2.02 + 0.05 * np.sin(2 * np.pi * 31 * z), 1)
        ph = 2 * np.pi * np.cumsum(f * j) / SR; x = np.sin(ph) + 0.16 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph) + 0.05 * np.sin(4 * ph) + 0.5 * filtre(bruit(d, 700 + graine), f * 0.9, f * 2.4) * (0.5 + 0.5 * np.exp(-z / 0.05))
        return env(x, 0.022, 0.05)
    def air(notes, t0, oct_, faux, g, pan, graine, couacs=()):
        x = t0
        for k, (n, q) in enumerate(notes):
            p.pose(x + rng.uniform(-0.012, 0.02), flute(N[n] * oct_, q * c * (0.94 if q > 1 else 0.86), faux + rng.uniform(-16, 16), graine + k, k in couacs), g, pan); x += q * c
    def boite(f, d=1.8): return env(ton(f, d, 0.5, (1, 0.1)) + 0.4 * ton(f * 3.01, d, 0.16, (1,)) + 0.16 * ton(f * 6.3, d, 0.05, (1,)) + 0.2 * np.pad(filtre(bruit(0.02, int(f)), 2500, 9000) * decay(0.02, 0.004), (0, int(d * SR) - int(0.02 * SR))), 0.001, 0.3)
    def corde(f, d, tau=0.4): z = t(d); return env(np.tanh(1.25 * sum(a * np.sin(2 * np.pi * f * k * z) * np.exp(-z / (tau / (0.55 + 0.45 * k))) for k, a in ((1, 0.75), (2, 0.85), (3, 0.6), (4, 0.4), (5, 0.25), (6, 0.12)))), 0.003, 0.08)
    def regle(k, g=1.0): return env(filtre(bruit(0.1, 760 + k), 900, 7000) * decay(0.1, 0.006) + g * sum(a * ton(f, 0.1, z, (1,)) for f, z, a in ((440 + 9 * (k % 3), 0.03, 0.9), (905, 0.018, 0.5), (1760, 0.01, 0.3))), 0.001, 0.03)
    def brindille(k): d = 0.16; o = np.zeros(int(d * SR)); r = np.random.default_rng(790 + k); return env(sum((np.pad(filtre(bruit(0.03, 800 + 7 * k + i), 1500, 8500) * decay(0.03, 0.004), (int(q * SR), len(o) - int(q * SR) - int(0.03 * SR))) for i, q in enumerate(sorted(r.uniform(0, 0.12, 4)))), o), 0.001, 0.02)
    def feuille(k): return env(filtre(bruit(0.16, 850 + k), 2600, 9500) * np.sin(np.pi * np.linspace(0, 1, int(0.16 * SR)) ** 0.6) ** 2, 0.01, 0.04)
    def chouette(f, d): return env(glisse(f, f * 0.94, d, (1, 0.14)) * (1 + 0.05 * np.sin(2 * np.pi * 7 * t(d))), 0.05, 0.12)
    # ---- 1 à 8 : un seul élève. 9 à 16 : un deuxième, en retard d'une mesure et pas d'accord. Au milieu de la note, la règle claque : silence.
    air(A, m(0), 2, -8, 0.17, -0.25, 1); air(A2, m(4), 2, -8, 0.17, -0.25, 21, couacs=(9,)); air(B, m(8), 2, -6, 0.17, -0.3, 41); air(A2, m(12), 2, -6, 0.17, -0.3, 61)
    air(B, m(9), 1, 34, 0.17, 0.5, 81, couacs=(6,)); air(A2[:11], m(13), 1, 38, 0.17, 0.5, 101, couacs=(4,))
    # ---- 17 à 24 : plus personne n'ose. Une boîte à musique, très loin, connaît l'air
    for t0, notes, o in ((16.5, A, 2), (20.5, A2, 2)):
        x = m(t0)
        for k, (n, q) in enumerate(notes): p.pose(x + 0.012 * k + rng.uniform(0, 0.02), boite(N[n] * o * 2 ** (rng.uniform(-9, 9) / 1200)), 0.17, 0.35 * np.sin(k)); x += q * c * 0.985
    # ---- 25 à 32 : tout le monde s'y remet, en canon, et tant pis
    air(A, m(24), 2, -10, 0.16, -0.35, 121); air(A2, m(28), 2, -10, 0.16, -0.35, 141); air(A, m(25), 1, 26, 0.18, 0.45, 161, couacs=(8,)); air(A2[:11], m(29), 1, 30, 0.17, 0.45, 181); air(A, m(26), 0.5, -30, 0.13, 0.05, 201); air(A2[:7], m(30), 0.5, -26, 0.13, 0.05, 221, couacs=(6,))
    # la basse : deux notes par mesure, sur la pointe des pieds
    basse = ['D2 A2', 'D2 A2', 'A#1 F2', 'A1 E2', 'D2 A2', 'D2 A2', 'G2 A2', 'D2 A2', 'D2 A2', 'G2 E2', 'A#1 G2', 'A1 E2', 'D2 A2', 'D2 A2', 'G2 A2', 'D2 A2']
    for k in range(bars):
        if 16 <= k < 24: continue
        for i, n in enumerate(basse[k % 16].split()): p.pose(m(k) + i * 3 * c + (0.01 if i else 0), corde(N[n] * (2 if N[n] < 60 else 1), 0.9, 0.3), 0.36 if i == 0 else 0.26, 0.05)
    # la règle bat la mesure sur le bureau : un, quatre ; à la fin, elle s'impatiente
    for k in range(bars):
        if 16 <= k < 24: continue
        for i in ((0, 3) if k < 24 else (0, 2, 3, 5)): p.pose(m(k) + i * c, regle(k * 7 + i), 0.3 if i == 0 else 0.17, 0.2)
        for i in (2, 5): p.pose(m(k) + i * c, feuille(k + i), 0.11, -0.45 + 0.9 * (k % 2))
    # le coup de règle qui fait taire tout le monde, et son écho entre les arbres
    x = m(16)
    for i, g in enumerate((1.0, 0.34, 0.15, 0.07)): p.pose(x + 0.31 * i, filtre(regle(300 + i, 1.6), 300, 7000 - 1500 * i), 1.5 * g, 0.5 * (-1) ** i)
    # le bois : du vent dans le haut des arbres, des brindilles, une chouette, la cloche d'une école trop loin
    n_ = p.n; vent = filtre(bruit(bars * mes, 900), 260, 1500)[:n_]; q = np.arange(n_) / n_; p.pose(0, vent * (0.35 + 0.3 * np.sin(2 * np.pi * 3 * q) + 0.3 * np.sin(2 * np.pi * (2 * q + 0.25)) ** 2 + 0.25 * np.exp(-((q - 0.625) / 0.09) ** 2)), 0.13, -0.3)
    for k in range(26): p.pose(rng.uniform(0, bars * mes), brindille(k), rng.uniform(0.12, 0.34), rng.uniform(-0.95, 0.95))
    for k, z in enumerate((17.1, 18.3, 19.0, 21.4, 22.6, 23.2, 23.5, 23.7)): p.pose(m(z), brindille(40 + k), 0.4 + 0.05 * k, -0.9 + 0.25 * k)
    for x, pan in ((7.55, 0.8), (18.6, -0.8), (22.2, 0.75)):
        for dx, d in ((0, 0.26), (0.36, 0.15), (0.58, 0.6)): p.pose(m(x) + dx, chouette(370, d), 0.15, pan)
    for i in range(7): p.pose(m(19.6) + 0.24 * i, filtre(boite(1318 if i % 2 else 1396, 1.2), 500, 2600), 0.05, -0.6)
    # un bourdon, deux quintes qui frottent, seulement quand la classe se tait
    z = t(8.6 * mes); bo = sum(a * np.sin(2 * np.pi * f * z + a) for f, a in ((146.8, 0.5), (147.6, 0.5), (220.0, 0.45), (221.3, 0.35), (311.1, 0.16), (440.6, 0.1))); p.pose(m(16), env(np.tanh(bo), 2.5, 3.0), 0.13)
    return salle(p.boucle(), 1.7, 0.42, 240, 5200, 1999, 0.3)


def chaine():
    n = 60 / 84; mes = 3 * n; bars = 32; p = Piste(bars * mes); rng = np.random.default_rng(1982); m = lambda k: k * mes
    # l'air : une berceuse à trois temps, écrite pour ce salon ; elle part contente et finit toujours une marche trop bas. (note, nombre de noires)
    A = [('B4', 2), ('D5', 1), ('A4', 3), ('G4', 1), ('A4', 1), ('B4', 1), ('E4', 3), ('C5', 2), ('E5', 1), ('D#5', 2), ('B4', 1), ('A4', 1), ('F#4', 1), ('D#4', 1), ('E4', 3)]
    A2 = A[:11] + [('A4', 1), ('C5', 1), ('F#4', 1), ('G4', 3)]
    B = [[('E5', 2), ('F#5', 1), ('G5', 3)], [('F#5', 1), ('E5', 1), ('D5', 1), ('B4', 3)], [('C5', 1), ('D5', 1), ('E5', 1), ('D#5', 2), ('F#5', 1)], [('B4', 1), ('A4', 1), ('F#4', 1), ('D#4', 3)]]
    accords = [('G2', 'B3 D4'), ('F#2', 'A3 D4'), ('E2', 'G3 B3'), ('C2', 'G3 C4'), ('A2', 'C4 E4'), ('B2', 'A3 D#4'), ('B2', 'F#3 A3'), ('E2', 'G3 B3')]; fin = [('D2', 'F#3 C4'), ('G2', 'B3 D4')]
    def boite(f, d=2.0, g=1): return env(ton(f, d, 0.55, (1, 0.1)) + 0.4 * ton(f * 3.01, d, 0.17, (1,)) + 0.16 * ton(f * 6.3, d, 0.05, (1,)) + 0.22 * np.pad(filtre(bruit(0.02, int(f) + 7), 2500, 9000) * decay(0.02, 0.004), (0, int(d * SR) - int(0.02 * SR))), 0.001, 0.3) * g
    def corde(f, d, tau=0.35): z = t(d); return env(np.tanh(1.2 * sum(a * np.sin(2 * np.pi * f * k * z) * np.exp(-z / (tau / (0.55 + 0.45 * k))) for k, a in ((1, 0.55), (2, 0.85), (3, 0.6), (4, 0.4), (5, 0.25), (6, 0.12)))), 0.004, 0.08)
    def orgue_(f, d): z = t(d); return env(sum(a * np.sin(2 * np.pi * f * k * z + 0.1 * k * np.sin(2 * np.pi * 6.1 * z)) for k, a in ((1, 1.0), (2, 0.6), (3, 0.22), (4, 0.3), (6, 0.1))), 0.012, 0.06)
    def lame(f, d, tau=0.7): return env((ton(f, d, tau) + 0.3 * ton(f * 4, d, tau * 0.35) + 0.08 * ton(f * 10, d, 0.05)) * (0.78 + 0.22 * np.sin(2 * np.pi * 5.6 * t(d))), 0.004, 0.2)
    def clairon(f, d, mou): z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 - mou * (z / d) ** 2) * (1 + 0.004 * np.sin(2 * np.pi * 5 * z))) / SR; return env(np.tanh(1.2 * sum(a * np.sin(ph * k) for k, a in ((1, 1.0), (2, 0.7), (3, 0.5), (4, 0.3), (5, 0.18)))), 0.03, 0.07)
    def eglise(f, d): z = t(d); return env(sum(a * np.sin(2 * np.pi * f * k * z * (1 + e)) for k, a, e in ((0.5, 0.3, 0), (1, 1.0, 0.0008), (2, 0.6, -0.001), (3, 0.3, 0.0005), (4, 0.25, 0))), 0.06, 0.16)
    def voix(f, d, f0=None):   # celle qui habite la télé fredonne : « hou », bouche fermée, la note arrive toujours par en dessous
        z = t(d); h = f * (1 - 0.06 * np.exp(-z / 0.07)) * (1 + 0.011 * np.sin(2 * np.pi * 5.4 * z) * np.clip(z / 0.35, 0, 1)); ph = 2 * np.pi * np.cumsum(h) / SR
        return env(np.sin(ph) + 0.2 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph) + 0.35 * filtre(bruit(d, int(f)), f * 0.8, f * 1.7), 0.07, 0.14)
    def balai(k, d=0.16): return env(filtre(bruit(d, 2000 + k), 2200, 8500) * (0.62 + 0.38 * np.sign(np.sin(2 * np.pi * 50 * t(d)))) * np.sin(np.pi * np.linspace(0, 1, int(d * SR)) ** 0.6) ** 1.5, 0.008, 0.04)
    def craque(k, f):   # le fauteuil à bascule, tout seul dans son coin
        d = 0.42; z = t(d); return env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(f * (1 + 0.5 * np.sin(np.pi * z / d))) / SR)), 420, 2100) * (0.5 + 0.5 * np.sin(2 * np.pi * 21 * z + k)) ** 2, 0.06, 0.12)
    def zap(k, d=0.34): return env(filtre(bruit(d, 2100 + k), 700, 8000) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 50 * t(d)))), 0.004, 0.05) + 0.8 * np.pad(filtre(bruit(0.04, 2110 + k), 500, 5000) * decay(0.04, 0.008), (0, int(d * SR) - int(0.04 * SR)))
    hp = lambda x: filtre(np.tanh(1.3 * x), 260, 4000)
    def air(notes, t0, son, g, pan, oct_=1, traine=1.0, flou=0.014):
        x = t0
        for k, (q, l) in enumerate(notes): p.pose(x + rng.uniform(0, flou), son(N[q] * oct_, l * n), g, pan if not callable(pan) else pan(k)); x += l * n * traine
    # ---- 1 à 8 : la boîte à musique, toute seule dans le salon. 9 à 16 : la télé l'accompagne, avec sa neige en guise de balais
    b_ = lambda f, l: boite(f, 2.2)
    air(A, m(0), b_, 0.24, lambda k: 0.25 * np.sin(k * 1.7), 2); air(A2, m(8), b_, 0.22, lambda k: 0.25 * np.sin(k * 1.7), 2)
    for k in range(16):
        b, h = (accords[:6] + fin)[k - 8] if k >= 14 else accords[k % 8]
        if k >= 2: p.pose(m(k), corde(N[b] * (2 if N[b] < 90 else 1), 1.4), 0.26 if k < 8 else 0.33, -0.05)
        if k >= 8:
            for i in (1, 2):
                for j, q in enumerate(h.split()): p.pose(m(k) + i * n + 0.008 * j, orgue_(N[q], 0.5 * n), 0.075, -0.4)
                p.pose(m(k) + i * n, balai(3 * k + i), 0.13 if i == 1 else 0.09, 0.4)
    air([(q, l) for q, l in A2 if l > 1], m(8), lambda f, l: voix(f, l * 0.95), 0.0, 0.3)   # (muette au début : elle écoute)
    # ---- 17 à 24 : quelqu'un change de chaîne toutes les deux mesures ; l'air continue, joué par chaque émission
    accB = [('C3', 'E4 G4'), ('E3', 'G4 B4'), ('B2', 'D4 F#4'), ('G2', 'B3 D4'), ('A2', 'C4 E4'), ('B2', 'A3 D#4'), ('B2', 'F#3 A3'), ('B2', 'A3 D#4')]
    for q in range(4):
        x0 = m(16 + 2 * q); p.pose(x0 - 0.17, zap(q), 0.26, 0.1); p.pose(x0 + 2 * mes - 0.45, zap(9 + q, 0.2), 0.1, -0.2); x = x0 + 0.1
        for i, (nn, l) in enumerate(B[q]):
            d = l * n - 0.02 - (0.1 if i == 0 else 0); f = N[nn]
            s = orgue_(f, d) + 0.5 * orgue_(f * 2, d) if q == 0 else clairon(f / 2, d, 0.02 + 0.03 * i) if q == 1 else lame(f, max(d, 0.9)) + 0.4 * lame(f * 2, max(d, 0.9)) if q == 2 else eglise(f / 2, d) + 0.5 * eglise(f, d)
            p.pose(x, hp(s), (0.22, 0.25, 0.32, 0.24)[q], 0.05); x += l * n - (0.1 if i == 0 else 0)
        for k in range(2):
            b, h = accB[2 * q + k]; y = x0 + k * mes
            if q == 0:   # la météo : une boîte à rythmes de grand-père
                for i in range(6): p.pose(y + i * n / 2 + 0.02, hp(env(filtre(bruit(0.05, 2200 + i), 3000, 9000) * decay(0.05, 0.012)) + (0.8 * env(glisse(820, 760, 0.05) * decay(0.05, 0.015)) if i in (2, 5) else 0)), 0.2 if i % 2 else 0.12, 0.5)
                for i in (1, 2):
                    for w in h.split(): p.pose(y + i * n, hp(orgue_(N[w], 0.4 * n)), 0.09, -0.35)
            elif q == 1:   # les escargots : une grosse caisse lointaine, une foule qui dort
                p.pose(y + 0.02, hp(env(glisse(210, 120, 0.3, (1, 0.6, 0.3)) * decay(0.3, 0.1))), 0.42, -0.2); p.pose(y + 2 * n, hp(env(filtre(bruit(0.12, 2230 + k), 900, 4000) * decay(0.12, 0.03))), 0.2, -0.2)
            elif q == 2:   # le téléachat : des maracas, une basse toute lisse
                for i in range(6): p.pose(y + i * n / 2 + (0.02 if i % 2 else 0), balai(60 + i, 0.09), 0.17 if i % 3 == 0 else 0.1, 0.45)
                for i, w in enumerate(h.split()): p.pose(y + (1 + i) * n, hp(lame(N[w], 0.8, 0.3)), 0.2, -0.4)
            else:   # l'avis de recherche : trois tuyaux et de la buée
                for w in h.split(): p.pose(y + 0.03, hp(eglise(N[w], mes * 0.94)), 0.11, -0.3)
            p.pose(y + 0.02, hp(corde(N[b] * 2, 1.1, 0.25)), 0.16, 0.0)
    # ---- 25 à 32 : on éteint. La boîte à musique n'a jamais cessé ; quelqu'un la fredonne depuis la vitre, et elle ralentit
    faux = lambda f, l: boite(f * 2 ** (rng.uniform(-14, 8) / 1200), 2.2)
    p.pose(m(24) - 0.2, zap(20, 0.5), 0.2, 0.0); air(A[:11], m(24), faux, 0.23, lambda k: 0.3 * np.sin(k * 1.7), 2, 1.0); air([('A4', 1), ('F#4', 1), ('D#4', 1.6)], m(30), faux, 0.2, 0.1, 2, 1.12)
    air(A[:8], m(24), lambda f, l: voix(f, l * 0.97), 0.2, 0.45, 1, 1.0, 0.03); air(A[8:11], m(28), lambda f, l: voix(f, l * 0.97), 0.2, 0.3, 1, 1.0, 0.03); p.pose(m(30) + 0.1, voix(N['A4'], 1.0), 0.17, 0.2); p.pose(m(30) + 1.3, voix(N['F#4'], 2.4), 0.17, 0.0)
    for k in range(24, 32):
        b, h = accords[k % 8]
        if k < 31: p.pose(m(k), corde(N[b] * (2 if N[b] < 90 else 1), 1.6), 0.24, -0.05)
    # le salon : la neige très bas, le transformateur, le fauteuil à bascule, un robinet
    q = np.arange(p.n) / p.n; ne = filtre(bruit(bars * mes, 2300), 900, 5200)[:p.n]; p.pose(0, ne * (0.4 + 0.35 * np.sin(2 * np.pi * 5 * q) ** 2 + 1.1 * np.exp(-((q - 0.985) / 0.02) ** 2) + 1.1 * np.exp(-((q + 0.015) / 0.02) ** 2)) * (1 - 0.8 * ((q > 0.5) & (q < 0.75))), 0.024, 0.15)
    z = np.arange(p.n) / SR; p.pose(0, (np.sin(2 * np.pi * 100 * z) * 0.5 + np.sin(2 * np.pi * 200 * z) + 0.6 * np.sin(2 * np.pi * 300 * z) + 0.3 * np.sin(2 * np.pi * 500 * z)) * (0.6 + 0.4 * np.sin(2 * np.pi * 4 * q)), 0.014, 0.1)
    for k in list(range(0, 16)) + list(range(24, 32)): p.pose(m(k) + 0.03, craque(k, 92), 0.05, -0.85); p.pose(m(k) + 1.5 * n, craque(k + 1, 128), 0.038, -0.7)
    return salle(p.boucle(), 1.5, 0.4, 300, 6000, 1982, 0.24)


def tricycle():
    n = 60 / 138; mes = 4 * n; bars = 32; p = Piste(bars * mes); rng = np.random.default_rng(237); m = lambda k: k * mes; swing = 0.62
    # l'air : les deux premières phrases du chant, en notes égales, puis en fox-trot (note, nombre de noires)
    chant = [('F', 2), ('E', 2), ('F', 2), ('D', 2), ('E', 2), ('C', 2), ('D', 4)]; suite = [('F', 1), ('F', 1), ('G', 1), ('F', 1), ('E', 1), ('D', 1), ('C', 1), ('E', 1), ('F', 2), ('E', 2), ('D', 4)]
    fox = [('F', 1 + swing), ('E', 1 - swing), ('F', 1), ('D', 1), ('E', 1 + swing), ('C', 1 - swing), ('D', 2), ('F', swing), ('F', 1 - swing), ('G', 1), ('F', swing), ('E', 1 - swing), ('D', 1), ('C', swing), ('E', 1 - swing), ('F', swing), ('E', 1 - swing), ('D', 2)]
    accords = [('D3', 'A3', 'F4 A4 D5'), ('C3', 'D3', 'E4 G4 A#4|F4 A4 D5'), ('A#2', 'G2', 'F4 A#4 D5|G4 A#4 D5'), ('A2', 'D3', 'G4 A4 C#5|F4 A4 D5')]
    # ---- les instruments
    def sourd(f=104): return env(glisse(f * 1.5, f, 0.2) * decay(0.2, 0.06) + 0.5 * filtre(bruit(0.2, 2600), 120, 700) * decay(0.2, 0.03), 0.004, 0.06)   # une roue sur la moquette
    def creux(k, f): return env(ton(f, 0.12, 0.024, (1, 0.6, 0.45, 0.2)) + 0.7 * np.pad(filtre(bruit(0.03, 2610 + k), 300, 3400) * decay(0.03, 0.006), (0, int(0.12 * SR) - int(0.03 * SR))), 0.001, 0.03)   # une latte
    def rayon(k): return env(filtre(bruit(0.03, 2640 + k), 2600, 8200) * decay(0.03, 0.005) + 0.4 * ton(2350 * (1 + 0.03 * (k % 3)), 0.03, 0.008), 0.001, 0.01)
    def corde(f, d, tau=0.3): z = t(d); return env(np.tanh(1.2 * sum(a * np.sin(2 * np.pi * f * k * z) * np.exp(-z / (tau / (0.55 + 0.45 * k))) for k, a in ((1, 0.55), (2, 0.85), (3, 0.6), (4, 0.4), (5, 0.25), (6, 0.12)))), 0.004, 0.08)
    def basson(f, d): z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 + 0.005 * np.sin(2 * np.pi * 5.2 * z) * np.clip(z / 0.3, 0, 1))) / SR; x = sum(np.sin(ph * k) * a for k, a in ((1, 0.5), (2, 0.9), (3, 1.0), (4, 0.55), (5, 0.35), (6, 0.22), (7, 0.14), (8, 0.08))); return env(np.tanh(0.8 * x) + 0.05 * filtre(bruit(d, int(f)), 500, 2200), 0.045, 0.09)
    def bouchee(f, d):   # une trompette, un chapeau melon devant le pavillon : wa, wa
        z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 - 0.03 * np.exp(-z / 0.03)) * (1 + 0.006 * np.sin(2 * np.pi * 5.8 * z) * np.clip(z / 0.2, 0, 1))) / SR; x = np.tanh(1.5 * sum(np.sin(ph * k) / k ** 0.6 for k in range(1, 12)))
        o = np.clip(np.sin(np.pi * np.clip(z / min(d, 0.5), 0, 1)) ** 0.7, 0, 1); return env(filtre(x, 380, 950) * (1 - 0.5 * o) + 1.5 * filtre(x, 950, 2100) * o + 0.7 * filtre(x, 2100, 3600) * o ** 2, 0.018, 0.05)
    def clarinette(f, d): z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 + 0.004 * np.sin(2 * np.pi * 5.5 * z) * np.clip(z / 0.25, 0, 1))) / SR; return env(np.sin(ph) + 0.08 * np.sin(2 * ph) + 0.42 * np.sin(3 * ph) + 0.2 * np.sin(5 * ph) + 0.1 * np.sin(7 * ph), 0.02, 0.05)
    def bastringue(f, d=0.5): z = t(d); return env(sum(a * np.sin(2 * np.pi * f * k * (1 + e) * z) * np.exp(-z / (0.2 / (0.6 + 0.4 * k))) for e in (-0.0028, 0.0031) for k, a in ((1, 0.7), (2, 0.6), (3, 0.35), (4, 0.25), (5, 0.12))), 0.002, 0.08)
    def tuba(f, d): z = t(d); return env(np.tanh(1.3 * sum(a * np.sin(2 * np.pi * f * k * z) for k, a in ((1, 0.8), (2, 0.8), (3, 0.45), (4, 0.25), (5, 0.1)))) * decay(d, d * 0.9), 0.02, 0.06)
    def balai(k, d=0.13): return env(filtre(bruit(d, 2660 + k), 2400, 8500) * np.sin(np.pi * np.linspace(0, 1, int(d * SR)) ** 0.6) ** 1.5, 0.006, 0.04)
    def tube(f, d=3.6): return env(sum(a * ton(f * r, d, q, (1,)) for r, a, q in ((0.5, 0.25, 1.4), (1.0, 0.8, 1.5), (1.506, 0.45, 0.9), (2.0, 0.7, 1.1), (2.66, 0.35, 0.5), (3.01, 0.3, 0.6), (4.17, 0.18, 0.25))), 0.002, 0.8)   # une cloche d'église, dans un tube
    def boite(f, d=1.8): return env(ton(f, d, 0.5, (1, 0.1)) + 0.4 * ton(f * 3.01, d, 0.16, (1,)) + 0.16 * ton(f * 6.3, d, 0.05, (1,)), 0.001, 0.3)
    def fredonne(f, d): z = t(d); h = f * (1 - 0.05 * np.exp(-z / 0.06)) * (1 + 0.009 * np.sin(2 * np.pi * 5.4 * z) * np.clip(z / 0.3, 0, 1)); ph = 2 * np.pi * np.cumsum(h) / SR; return env(np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.07 * np.sin(3 * ph) + 0.3 * filtre(bruit(d, int(f)), f * 0.8, f * 1.7), 0.06, 0.12)
    def fremit(f, d, k): z = t(d); x = sum(np.sin(2 * np.pi * np.cumsum(f * (1 + 0.0035 * np.sin(2 * np.pi * (5.1 + j) * z + j)) * j_) / SR) / j_ for j, j_ in enumerate((1, 2, 3, 4))); return env(x * (0.6 + 0.4 * np.sin(2 * np.pi * 11.5 * z + k)), 0.9, 1.1)   # un violon qui tremble de froid
    mur = lambda x: filtre(np.tanh(1.2 * x), 230, 3300)   # tout ce que laisse passer une cloison d'hôtel
    faux = lambda: 2 ** (rng.uniform(-9, 9) / 1200)
    def air(notes, t0, son, g, pan, o, tenue=0.94):
        x = t0
        for q, l in notes: p.pose(x + rng.uniform(0, 0.008), son(N[q + str(o)] * faux(), max(0.09, l * n * tenue)), g, pan); x += l * n
    # ---- les roues : quatre couloirs, moquette, parquet, moquette, parquet
    for k in range(bars):
        dur = (k // 8) % 2 == 1; y = m(k)
        for i in range(8):
            x = y + (i // 2 + (swing if i % 2 else 0)) * n
            if dur: p.pose(x, creux(i, (214, 262, 238, 262)[i % 4] * (1.12 if i == 6 else 1)), (0.42, 0.24, 0.34, 0.24)[i % 4], -0.35 if i % 2 else 0.35)
            elif i % 2 == 0: p.pose(x, sourd(104 if i % 4 == 0 else 118), 0.44 if i % 4 == 0 else 0.3, 0.12 if i % 4 else -0.12)
            if (k not in (16, 17)) and (dur or k >= 2): p.pose(x, rayon(i + 8 * (k % 4)), 0.1 if i % 2 == 0 else 0.065, 0.5)
    # ---- 1 à 8, la moquette : le basson fredonne le chant, une corde pincée marche dessous
    marche = [('D3', 'A2', 'D3', 'F3'), ('D3', 'A2', 'C3', 'C#3'), ('E3', 'C3', 'G2', 'C3'), ('D3', 'A2', 'D3', 'A2')]
    for k in range(8):
        for i, q in enumerate(marche[k % 4]): p.pose(m(k) + i * n, corde(N[q], 0.7), 0.26, -0.3 + 0.1 * i)
    air(chant, m(0), basson, 0.15, 0.2, 3); air(suite, m(4), basson, 0.16, 0.2, 3)
    air(suite, m(4), lambda f, d: boite(f), 0.12, -0.45, 6)
    # ---- 9 à 16 et 25 à 32, le parquet : derrière le mur, la salle de bal ne s'est jamais arrêtée de danser
    for t8 in (8, 24):
        fort = t8 == 24
        for k in range(8):
            b1, b2, h = accords[k % 4]; hs = h.split('|'); y = m(t8 + k)
            p.pose(y, mur(tuba(N[b1] / (2 if N[b1] > 140 else 1), 0.42)), 0.5, -0.15); p.pose(y + 2 * n, mur(tuba(N[b2] / (2 if N[b2] > 140 else 1), 0.42)), 0.46, -0.15)
            for i in (1, 3):
                for j, q in enumerate(hs[-1 if i == 3 else 0].split()): p.pose(y + i * n + 0.006 * j, mur(bastringue(N[q] * faux())), 0.27, -0.4)
                p.pose(y + i * n, balai(i + 4 * (k % 3)), 0.22, 0.3)
            for i in (1, 3): p.pose(y + (i + swing) * n, balai(20 + i, 0.07), 0.08, 0.3)
        ouah = lambda f, d: mur(bouchee(f, d))
        air(fox, m(t8), ouah, 0.46 if not fort else 0.48, 0.12, 4, 0.86); air(fox, m(t8 + 4), ouah, 0.46 if not fort else 0.48, 0.12, 4, 0.86)
        # la clarinette, qui a trop bu, brode par-dessus au deuxième tour
        x = m(t8 + 4)
        for j, q in enumerate('A4 D5 F5 D5 A4 D5 F5 A5 G5 E5 C5 E5 F5 D5 A4 D5 D5 F5 A#5 F5 D5 A#4 D5 G5 C#5 E5 A5 G5 F5 E5 D5 A4'.split()): p.pose(x + (j // 2 + (swing if j % 2 else 0)) * n, mur(clarinette(N[q] * faux(), (swing if j % 2 == 0 else 1 - swing) * n * 0.9)), 0.19, 0.5)
        if fort: air(chant, m(24), lambda f, d: tube(f), 0.15, -0.1, 4); air([(q, l) for q, l in chant], m(28), lambda f, d: tube(f), 0.15, -0.1, 4); air(chant, m(24), basson, 0.12, 0.25, 3); air(suite, m(28), basson, 0.13, 0.25, 3)
    # ---- 17 à 24, la moquette : tout se tait. Des violons qui grelottent, deux petites voix, une boîte à musique, une cloche d'étage, et ça glougloute
    for k, (f, k0, l) in enumerate(((N['A5'], 16, 3.4), (N['A#5'], 16.5, 3.4), (N['E6'], 18, 3), (N['D#6'], 18.6, 3), (N['A5'] * 1.03, 20, 3.8), (N['B5'], 20.6, 3.4), (N['F6'], 21.4, 2.8))): p.pose(m(k0), fremit(f, l * mes, k), 0.028, -0.6 + 0.2 * k)
    nargue = [('D', 0.5), ('B', 0.5), ('E', 0.6), ('D', 0.5), ('B', 1.6)]; x = m(18)
    for x0 in (18, 22):
        x = m(x0)
        for q, l in nargue:
            f = N[q + ('4' if q == 'B' else '5')]
            for v, (d_, pa) in enumerate(((1.0, -0.55), (1.027, 0.55))): p.pose(x + 0.02 * v, fredonne(f * d_, l * 2 * n * 0.92), 0.12, pa)
            x += l * 2 * n
    air([(q, l) for q, l in chant], m(16), lambda f, d: boite(f), 0.15, 0.4, 5); air(chant, m(20), lambda f, d: boite(f * faux()), 0.14, -0.4, 5)
    for k0 in (19.75, 23.0): p.pose(m(k0), env(ton(1174.7, 1.6, 0.5, (1, 0.4, 0.0, 0.25)) + 0.3 * ton(1174.7 * 2.76, 1.6, 0.2), 0.001, 0.3), 0.12, 0.65)
    for k in range(17, 24): p.pose(m(k), corde(N['D3'] if k % 2 else N['A2'], 1.2, 0.5), 0.24, 0.0)
    glou = lambda f: env(glisse(f * 0.8, f * 2.1, 0.13, (1, 0.35)) * np.sin(np.pi * np.linspace(0, 1, int(0.13 * SR)) ** 0.7), 0.004, 0.03)
    for k in range(26): u = k / 25; p.pose(m(20) + 4 * mes * u ** 0.75, glou(150 + 23 * (k * 7 % 9)), 0.1 + 0.16 * u, 0.6 * np.sin(k * 2.3))
    # ---- les deux dernières mesures : elle rattrape tout le monde, un demi-ton à la fois, et la moquette revient
    for j in range(16): q = N['D3'] * 2 ** (j / 12); p.pose(m(30) + j * n / 2, corde(q, 0.4, 0.2) + 0.5 * corde(2 * q, 0.4, 0.2), 0.13 + 0.013 * j, -0.5 + j / 16)
    p.pose(m(31.5), env(filtre(bruit(2 * n, 2700), 300, 5200) * np.linspace(0, 1, int(2 * n * SR)) ** 2.4, 0.05, 0.02), 0.2, 0.0); p.pose(m(0), env(ton(1174.7, 1.6, 0.5, (1, 0.4, 0.0, 0.25)) + 0.3 * ton(1174.7 * 2.76, 1.6, 0.2), 0.001, 0.3), 0.13, 0.65)
    # la salle de bal : un vieux disque, un craquement par-ci par-là, seulement quand on l'entend
    for k in range(150):
        x = rng.uniform(0, 8) + (8 if k % 2 else 24); p.pose(m(x), env(filtre(bruit(0.012, 2710 + k), 900, 7000) * decay(0.012, 0.002)), rng.uniform(0.02, 0.09), rng.uniform(-0.6, 0.6))
    return salle(p.boucle(), 1.4, 0.36, 260, 5200, 237, 0.2)


def borgne():
    """Quarante mesures à six temps. Tout tient sur ré : les accords de l'orgue (bruitages_minijeux.py) tombent n'importe quand, et ils doivent tomber juste."""
    n = 60 / 96 / 3; mes = 6 * n; bars = 40; p = Piste(bars * mes); rng = np.random.default_rng(1985); m = lambda k: k * mes
    faux = lambda c=7: 2 ** (rng.uniform(-c, c) / 1200)
    def accordeon(f, d, g=1.0):   # deux anches qui ne s'accordent pas tout à fait, et le soufflet qui pousse
        z = t(d); x = sum(a * np.sin(2 * np.pi * f * k * (1 + e) * z + 0.7 * k) for e in (-0.0032, 0.0034) for k, a in ((1, 0.8), (2, 0.6), (3, 0.52), (4, 0.36), (5, 0.3), (6, 0.2), (7, 0.16), (8, 0.1), (10, 0.06)))
        return g * env(filtre(np.tanh(0.7 * x), 210, 4600) * (0.72 + 0.28 * np.sin(np.pi * np.linspace(0, 1, len(z)) ** 0.8)), 0.022, 0.06)
    def flutiau(f, d):   # un petit flûtiau de fer-blanc : la note arrive par en dessous
        z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 - 0.06 * np.exp(-z / 0.018)) * (1 + 0.005 * np.sin(2 * np.pi * 5.6 * z) * np.clip(z / 0.25, 0, 1))) / SR
        return env(np.sin(ph) + 0.16 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph) + 0.22 * filtre(bruit(d, 3020 + int(f) % 50), f * 0.8, min(11000, f * 3.2)), 0.018, 0.06)
    def corde(f, d=0.9, tau=0.4): z = t(d); h = f * (1 + 0.018 * np.exp(-z / 0.014)); ph = 2 * np.pi * np.cumsum(h) / SR; return env(sum(a * np.sin(k * ph) * np.exp(-z / (tau / (0.55 + 0.45 * k))) for k, a in ((1, 0.62), (2, 0.72), (3, 0.46), (4, 0.34), (5, 0.22), (6, 0.13))) + 0.3 * np.pad(filtre(bruit(0.02, int(f * 7)), 900, 5200) * decay(0.02, 0.004), (0, len(z) - int(0.02 * SR))), 0.002, 0.08)
    def os_(f, k): return env(ton(f, 0.16, 0.026, (1, 0.0, 0.42, 0.0, 0.2)) + 0.7 * np.pad(filtre(bruit(0.02, 3070 + k), 1400, 7800) * decay(0.02, 0.004), (0, int(0.16 * SR) - int(0.02 * SR))), 0.0008, 0.03)
    def tambour(k, f=128): d = 0.34; return env(glisse(f, f * 0.72, d) * decay(d, 0.085) + 0.5 * filtre(bruit(d, 3090 + k), 180, 1300) * decay(d, 0.03), 0.002, 0.06)
    def equipage(f, d, k):   # l'équipage : des voix graves, bouche fermée puis « ho »
        o = np.zeros(int(d * SR)); z = t(d)
        for j in range(5):
            h = f * 2 ** ((j - 2) * 7 / 1200) * (1 + 0.007 * np.sin(2 * np.pi * (4.7 + 0.3 * j) * z + j)) * (1 - 0.05 * np.exp(-z / (0.05 + 0.01 * j))); ph = 2 * np.pi * np.cumsum(h) / SR; src = sum(np.sin(i * ph) / i ** 0.9 for i in range(1, 16))
            o += (filtre(src, 330, 640) + 0.5 * filtre(src, 690, 980) + 0.35 * filtre(src, 120, 330) + 0.05 * filtre(src, 2300, 2900)) * np.clip((z - 0.012 * j) / 0.05, 0, 1)
        return env(0.4 * o, 0.05, 0.12)
    def perroquet(f, d, k):   # il siffle entre deux noix : la hauteur vise à côté, et ça râpe
        z = t(d); h = f * (1 + 0.05 * np.sin(np.pi * z / d) - 0.09 * np.exp(-z / 0.03)); ph = 2 * np.pi * np.cumsum(h) / SR; return env((np.sin(ph) + 0.35 * np.sin(2 * ph)) * (0.7 + 0.3 * np.sign(np.sin(2 * np.pi * 46 * z + k))) + 0.2 * filtre(bruit(d, 3110 + k), f, min(11000, 3 * f)), 0.01, 0.05)
    goutte = lambda f: env(glisse(f * 0.74, f * 1.5, 0.08) * decay(0.08, 0.026), 0.002, 0.02)
    def vague(d, k): z = np.linspace(0, 1, int(d * SR)); b_ = np.sin(np.pi * z ** 0.75) ** 2; return env(0.8 * filtre(bruit(d, 3130 + 3 * k), 220, 900) * b_ + 0.7 * filtre(bruit(d, 3131 + 3 * k), 700, 3600) * b_ ** 2.4, 0.4, 0.8)
    # ---- l'air : ré mi fa sol la si bémol… les mêmes marches que l'orgue, mais en dansant
    A = [[('D4', 2), ('E4', 1), ('F4', 2), ('G4', 1)], [('A4', 3), ('A4', 2), ('A#4', 1)], [('G4', 2), ('A4', 1), ('G4', 2), ('E4', 1)], [('F4', 3), ('D4', 2), ('D4', 1)],
         [('D4', 2), ('E4', 1), ('F4', 2), ('G4', 1)], [('A4', 2), ('C5', 1), ('A4', 2), ('F4', 1)], [('G4', 2), ('F4', 1), ('E4', 2), ('C#4', 1)], [('D4', 5), (None, 1)]]
    B = [[('C5', 3), ('A4', 2), ('C5', 1)], [('A#4', 2), ('A4', 1), ('G4', 3)], [('A#4', 3), ('G4', 2), ('A#4', 1)], [('A4', 2), ('G4', 1), ('F4', 3)],
         [('C5', 3), ('A4', 2), ('C5', 1)], [('D5', 2), ('C5', 1), ('A#4', 2), ('G4', 1)], [('A4', 2), ('G4', 1), ('E4', 2), ('C#4', 1)], [('D4', 5), (None, 1)]]
    hA = ['D3 A3 D4 F4', 'D3 A3 D4 F4', 'D3 G3 C4 E4', 'D3 A3 D4 F4', 'D3 A3 D4 F4', 'D3 A3 C4 F4', 'D3 G3 A#3 E4', 'D3 A3 D4 F4']; hB = ['F3 A3 C4 F4', 'E3 G3 C4 E4', 'G3 A#3 D4 G4', 'D3 A3 D4 F4', 'F3 A3 C4 F4', 'G3 A#3 D4 F4', 'E3 G3 A3 C#4', 'D3 A3 D4 F4']
    octave = lambda q, o: 2 ** o * N[q]
    def air(theme, k0, son, g, pan, o=0, tenue=0.93, saute=0.0):
        for k, bar in enumerate(theme):
            x = m(k0 + k)
            for q, l in bar:
                if q is not None and rng.random() >= saute: p.pose(x + rng.uniform(0, 0.012), son(octave(q, o) * faux(), max(0.1, l * n * tenue)), g * (1.0 if x == m(k0 + k) else 0.88), pan)
                x += l * n
    def cordes(h, k0, g=0.2):   # la corde pincée : la basse sur un, l'accord sur trois et six
        for k, ac in enumerate(h):
            a_, b_, c_, d_ = (N[q] for q in ac.split()); y = m(k0 + k)
            for i, (f, v) in enumerate(((a_, 1.0), (c_, 0.5), (d_, 0.62), (b_, 0.85), (c_, 0.5), (d_, 0.62))): p.pose(y + i * n + rng.uniform(0, 0.007), corde(f * faux(4), 0.8, 0.42 if i % 3 == 0 else 0.26), g * v, -0.42 + 0.14 * (i % 3))
    def os_barre(k, fort=1.0):   # clac, clac-clac : deux fémurs
        for i, (f, v) in enumerate(((930, 1.0), (None, 0), (1180, 0.5), (1010, 0.75), (1180, 0.45), (1180, 0.55))):
            if f: p.pose(m(k) + i * n + rng.uniform(0, 0.005), os_(f * faux(20), 6 * k + i), 0.19 * v * fort, 0.42)
    def tambours(k, g=0.7):
        p.pose(m(k), tambour(k), g, 0.0); p.pose(m(k) + 3 * n, tambour(k + 50, 146), g * 0.6, 0.1)
        if k % 2: p.pose(m(k) + 5 * n, tambour(k + 90, 150), g * 0.4, 0.1)
    # ---- 1 à 8 : l'accordéon tout seul, une corde, les os qui se réveillent
    air(A, 0, accordeon, 0.15, 0.1); cordes(hA, 0, 0.17)
    for k in range(2, 8): os_barre(k, 0.8 if k < 4 else 1.0)
    # ---- 9 à 16 : le flûtiau prend l'air, l'accordéon tient la porte
    air(A, 8, flutiau, 0.115, 0.35, 1); cordes(hA, 8, 0.19)
    for k in range(8, 16):
        os_barre(k); tambours(k, 0.66)
        for q in hA[k - 8].split()[1:]:
            for i in (2, 5): p.pose(m(k) + i * n, accordeon(N[q] * faux(), 0.75 * n, 0.8), 0.098, -0.3)
    # ---- 17 à 24 : le refrain, tout le monde
    air(B, 16, flutiau, 0.1, 0.35, 1); air(B, 16, accordeon, 0.15, 0.08); cordes(hB, 16, 0.2)
    for k in range(16, 24):
        os_barre(k, 1.15); tambours(k, 0.76); a_ = hB[k - 16].split(); f = N[a_[0]]
        p.pose(m(k), equipage(f, 2.7 * n, k), 0.17, -0.25); p.pose(m(k) + 3 * n, equipage(N[a_[1]] if k % 2 else f, 2.5 * n, k), 0.14, -0.25)
    # ---- 25 à 32 : l'équipage fredonne l'air, une octave plus bas, à pas de loup
    air(A, 24, lambda f, d: equipage(f, d, 0), 0.21, -0.12, -1, 0.97); cordes(hA, 24, 0.15)
    for k in range(24, 32):
        os_barre(k, 0.65)
        if k % 2 == 0: tambours(k, 0.5)
    air(A[4:7], 28, accordeon, 0.07, 0.4, 1, 0.6)
    # ---- 33 à 40 : il n'y a plus que la mer, des gouttes, l'orgue au fond qui rêve, et le perroquet, qui se trompe
    for k, (h, l) in enumerate((('D3 A3 D4', 2), ('D3 A#3 F4', 2), ('D3 G3 E4', 2), ('C#3 A3 E4', 1.9))):
        for q in h.split():
            z = t(l * mes); f = N[q] * faux(4); ph = 2 * np.pi * f * z; p.pose(m(32 + 2 * k), env((np.sin(ph) + 0.34 * np.sin(2 * ph) + 0.4 * np.sin(3 * ph) + 0.14 * np.sin(5 * ph)) * (0.85 + 0.15 * np.sin(2 * np.pi * 0.4 * z)), 0.5, 0.7), 0.042, 0.55)
    x = m(33)
    for j, (q, l) in enumerate((('D5', 2), ('E5', 1), ('F5', 2), ('G5', 1), ('A5', 2.4), ('G#5', 1.6), (None, 6), ('D5', 2), ('E5', 1), ('F5', 1.6), ('F#5', 1.4), (None, 3), ('A5', 1), ('A5', 1), ('D6', 3))):
        if q: p.pose(x, perroquet(N[q] * faux(16), l * n * 0.86, j), 0.1, -0.55)
        x += l * n
    for k in range(32, 40):
        if k % 2 == 0: p.pose(m(k), os_(690, 400 + k), 0.13, 0.42); p.pose(m(k) + 5 * n, os_(820, 420 + k), 0.09, 0.42)
        p.pose(m(k), corde(N['D3'] if k % 2 == 0 else N['A3'], 1.3, 0.55), 0.16, -0.2)
    for j in range(12): p.pose(m(38) + j * n, os_((930, 1010, 1180)[j % 3], 440 + j), 0.05 + 0.011 * j, 0.42 - 0.05 * j)
    # ---- d'un bout à l'autre : la mer, et ce qui tombe du plafond
    for k in range(8): p.pose(m(5 * k) + 0.4 * (k % 3), vague(6.6, k), 0.085 if k < 6 else 0.12, 0.7 * np.sin(1.9 * k))
    for k in range(30): x = rng.uniform(0, m(bars)); p.pose(x, goutte(rng.choice((880, 990, 1175, 1320, 1480, 1760))), rng.uniform(0.03, 0.085) * (1.5 if x > m(32) else 1.0), rng.uniform(-0.8, 0.8))
    return salle(p.boucle(), 1.5, 0.4, 240, 4600, 241, 0.24)



def sacre():
    n = 60 / 138 / 2; mes = 6 * n; bars = 40; p = Piste(bars * mes); rng = np.random.default_rng(2019); m = lambda k: k * mes; faux = lambda c=6: 2 ** (rng.normal(0, c) / 1200)
    def archet(f, d, monte=0.03, souffle=0.05):   # un violon de village : la corde, sa caisse, et un peu de crin
        z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 + 0.004 * np.sin(2 * np.pi * 5.7 * z + f) * np.clip((z - 0.12) / 0.2, 0, 1) - 0.012 * np.exp(-z / 0.02))) / SR; x = sum(np.sin(k * ph) / k ** 0.9 for k in range(1, 18) if k * f < 10500)
        return env((filtre(x, 230, 860) + 0.75 * filtre(x, 980, 1900) + 0.55 * filtre(x, 2400, 3700) + 0.4 * filtre(x, 60, 230) + souffle * filtre(bruit(d, 3400 + int(f) % 60), 1500, 7500)) * (1 - 0.25 * (z / d)), monte, min(0.09, d / 3))
    def guimbarde(f, d, k):   # une lame entre les dents : la note ne bouge pas, c'est la bouche qui chante
        z = t(d); bouche = 520 + 900 * np.sin(np.pi * np.clip(z / (0.8 * d), 0, 1)) ** 1.5 * (0.7 + 0.3 * (k % 3)); return env(sum(np.exp(-((h * f - bouche) / 260) ** 2) * np.sin(2 * np.pi * h * f * z + h) for h in range(2, 20)) * np.exp(-z / 0.16) + 0.5 * np.sin(2 * np.pi * f * z) * np.exp(-z / 0.1), 0.002, 0.06)
    def mains(k, fort=1.0):   # sept paires de mains, jamais tout à fait ensemble
        o = np.zeros(int(0.2 * SR))
        for j in range(7): a = int(rng.uniform(0, 0.022) * SR); x = filtre(bruit(0.12, 3470 + 9 * (k % 9) + j), 800 + 90 * j, 3300 + 260 * j) * decay(0.12, 0.011 + 0.002 * (j % 3)); o[a:a + len(x)] += x
        return env(o * fort, 0.0008, 0.05)
    def talon(k, f=104): return env(glisse(f, f * 0.48, 0.24) * decay(0.24, 0.06) + 0.5 * filtre(bruit(0.24, 3560 + k % 12), 120, 1300) * decay(0.24, 0.018) + 0.5 * ton(f * 3.1, 0.24, 0.03, (1, 0.6, 0.4, 0.2)), 0.001, 0.05)
    def ronde(f, d, k):   # les anges, d'une seule voix : « hå »
        o = np.zeros(int(d * SR)); z = t(d)
        for j in range(8):
            ph = 2 * np.pi * np.cumsum(f * 2 ** ((j - 3.5) * 5 / 1200) * (1 + 0.005 * np.sin(2 * np.pi * (4.6 + 0.25 * j) * z + j)) * (1 + 0.04 * np.exp(-z / 0.05))) / SR; src = sum(np.sin(i * ph) / i for i in range(1, 15)); o += (filtre(src, 430, 720) + 0.6 * filtre(src, 760, 1050) + 0.15 * filtre(src, 2400, 2900)) * np.clip((z - 0.008 * j) / 0.04, 0, 1)
        return env(0.3 * o + 0.4 * filtre(bruit(d, 3580 + k), 500, 2600) * np.exp(-z / 0.07), 0.02, 0.16)
    def haleine(d, k, dedans):   # toute la ronde respire ensemble ; dedans : elle inspire
        o = np.zeros(int((d + 0.15) * SR))
        for j in range(9):
            u = np.linspace(0, 1, int(d * SR)); x = (filtre(bruit(d, 3600 + 20 * k + j), 1500, 5600) if dedans else filtre(bruit(d, 3600 + 20 * k + j), 430, 800) + 0.7 * filtre(bruit(d, 3611 + 20 * k + j), 980, 1450)) * np.sin(np.pi * (1 - u if dedans else u) ** 0.45) ** 1.5; a = int(rng.uniform(0, 0.06) * SR); o[a:a + len(x)] += x[:len(o) - a]
        return env(o, 0.02, 0.05)
    def ours(f, d):   # un basson, dans un costume trop grand
        z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 - 0.05 * np.exp(-z / 0.04) + 0.006 * np.sin(2 * np.pi * 4.6 * z))) / SR; x = np.tanh(1.6 * sum(np.sin(k * ph) * a for k, a in ((1, 0.7), (2, 1.0), (3, 0.9), (4, 0.5), (5, 0.4), (6, 0.3), (7, 0.2)))); return env(filtre(x, 60, 900) + 0.08 * filtre(bruit(d, 3780 + int(f)), 300, 1600), 0.03, 0.08)
    cloche_ = lambda f: env(sum(a * ton(f * q, 0.9, u) for q, a, u in ((1, 1.0, 0.2), (1.51, 0.7, 0.16), (2.34, 0.4, 0.08), (3.9, 0.2, 0.04))), 0.001, 0.2)   # une vache, au loin, qui n'est pas au courant
    # ---- l'air, dans la gamme des flûtes de saule : une quarte trop haute, une septième trop basse, et tout le monde sourit
    A = [[('A4', 2), ('B4', 1), ('A4', 1), ('F#4', 2)], [('G#4', 2), ('A4', 1), ('G#4', 1), ('E4', 2)], [('F#4', 2), ('G#4', 1), ('A4', 1), ('B4', 2)], [('C5', 2), ('B4', 1), ('A4', 1), ('G#4', 2)],
         [('A4', 2), ('B4', 1), ('A4', 1), ('F#4', 2)], [('G#4', 1), ('A4', 1), ('B4', 2), ('E4', 2)], [('F#4', 2), ('E4', 1), ('D4', 1), ('E4', 2)], [('D4', 4), ('E4', 1), ('F#4', 1)]]
    B = [[('D5', 2), ('E5', 1), ('D5', 1), ('B4', 2)], [('C5', 2), ('B4', 1), ('C5', 1), ('A4', 2)], [('B4', 2), ('C5', 1), ('B4', 1), ('G#4', 2)], [('A4', 3), ('B4', 1), ('C5', 1), ('B4', 1)],
         [('D5', 2), ('E5', 1), ('F#5', 1), ('E5', 2)], [('D5', 1), ('C5', 1), ('B4', 2), ('A4', 2)], [('B4', 1), ('A4', 1), ('G#4', 2), ('E4', 2)], [('D4', 4), (None, 2)]]
    tierce = {'D4': 'F#4', 'E4': 'G#4', 'F#4': 'A4', 'G#4': 'B4', 'A4': 'C5', 'B4': 'D5', 'C5': 'E5', 'D5': 'F#5', 'E5': 'G#5', 'F#5': 'A5'}
    def air(theme, k0, g, pan, note=lambda q: N[q], tenue=0.94):
        for k, bar in enumerate(theme):
            x = m(k0 + k)
            for i, (q, l) in enumerate(bar):
                if q: p.pose(x + rng.uniform(0, 0.01), archet(note(q) * faux(), max(0.12, l * n * tenue)), g * (1.0 if i == 0 else 0.86 if i == len(bar) - 1 else 0.7), pan)
                x += l * n
    def bourdon(k, g=0.1, bas=1.0):   # la vielle à clefs : ré et la, un coup d'archet sur un, un autre sur trois
        for q, pan in (('D3', -0.45), ('A3', -0.3)):
            p.pose(m(k), archet(N[q] * bas * faux(3), 4.1 * n, 0.04), g, pan); p.pose(m(k) + 4 * n, archet(N[q] * bas * faux(3), 2.1 * n, 0.03), g * 0.85, pan)
    def pas(k, fort=1.0, claque=True):   # le talon sur un, les mains sur trois
        p.pose(m(k), talon(k), 0.62 * fort); p.pose(m(k) + 4 * n, talon(k + 5, 128), 0.3 * fort)
        if claque: p.pose(m(k) + 4 * n, mains(k), 0.62 * fort, 0.3); p.pose(m(k) + 2 * n, mains(k + 4), 0.26 * fort, 0.4)
    def lame(k, g=0.12):
        for i, v in enumerate((1.0, 0, 0.55, 0.5, 0.85, 0.45)):
            if v: p.pose(m(k) + i * n + rng.uniform(0, 0.006), guimbarde(N['D3'], 0.36, k + i), g * v, 0.52)
    # ---- 1 à 8 : un violon, le bourdon, et des talons qui le rejoignent
    air(A, 0, 0.2, -0.12)
    for k in range(8): bourdon(k, 0.075); pas(k, 0.6 if k < 4 else 0.85, k >= 4)
    # ---- 9 à 16 : le deuxième violon, à la tierce ; la guimbarde
    air(A, 8, 0.19, -0.16); air(A, 8, 0.12, 0.24, lambda q: N[tierce[q]])
    for k in range(8, 16): bourdon(k, 0.085); pas(k); lame(k)
    # ---- 17 à 32 : le refrain, deux fois ; à la deuxième, toute la ronde chante
    for z in (16, 24):
        air(B, z, 0.2, -0.16); air(B, z, 0.12, 0.24, lambda q: N[tierce[q]] if z == 24 else N[q] / 2)
        for k in range(z, z + 8): bourdon(k, 0.09); pas(k, 1.1); lame(k, 0.105)
    for k, q in ((24, 'D4'), (25, 'C4'), (26, 'B3'), (27, 'A3'), (28, 'D4'), (29, 'A3'), (30, 'G#3'), (31, 'D4')): p.pose(m(k), ronde(N[q], 3.6 * n, k), 0.17, 0.05); p.pose(m(k) + 4 * n, ronde(N[q], 1.7 * n, k + 10), 0.1, 0.05)
    # ---- 33 à 40 : plus personne ne joue. Ils respirent, ensemble. L'ours connaît l'air.
    for k in range(32, 40):
        bourdon(k, 0.06, 1 - 0.012 * min(3, k - 32)); p.pose(m(k), talon(k, 78), 0.5); p.pose(m(k), haleine(0.74, k - 32, False), 0.2, -0.1); p.pose(m(k) + 3.6 * n, haleine(0.44, k - 20, True), 0.062, 0.1)
    x = m(33)
    for q, l in (('A2', 2), ('B2', 1), ('A2', 1), ('F#2', 2), ('G#2', 2), ('A2', 1), ('G#2', 1), ('E2', 2), (None, 6), ('F#2', 2), ('E2', 1), ('D2', 1), ('E2', 2), ('D2', 3), (None, 3)):
        if q: p.pose(x, ours(N[q] * faux(9), l * n * 0.8), 0.3, 0.35)
        x += l * n
    for k, q, l in ((32, 'F#5', 4), (34, 'G#5', 5), (36, 'C5', 5), (38, 'B4', 4)): p.pose(m(k) + 2 * n, archet(N[q] * faux(12), l * n, 0.05)[::-1], 0.055, -0.5)   # des notes à l'envers, au bout du pré
    for j in range(12): p.pose(m(38) + j * n, mains(j + 2, 0.12 + 0.05 * j), 0.4, 0.35 - 0.05 * j)
    for k, (z, f) in enumerate(((1.4, 622), (5.7, 587), (11.2, 622), (18.6, 587), (26.3, 622), (33.4, 587), (35.6, 622), (37.3, 587))): p.pose(m(z), cloche_(f), 0.05, 0.75 - 0.2 * (k % 3))
    return salle(p.boucle(), 1.3, 0.26, 260, 5200, 247, 0.17)


def manon():
    b = 60 / 116; mes = 4 * b; n = b / 2; bars = 26; p = Piste(bars * mes); rng = np.random.default_rng(1313); m = lambda k: k * mes; faux = lambda c=6: 2 ** (rng.normal(0, c) / 1200)
    def orgue(f, d):   # trois tirettes, et la cabine qui tourne
        z = t(d); c_ = 2 * np.pi * 6.7 * z + f; ph = 2 * np.pi * np.cumsum(f * (1 + 0.0045 * np.sin(c_))) / SR; x = 0.55 * np.sin(ph / 2) + np.sin(ph) + 0.7 * np.sin(1.5 * ph) + 0.5 * np.sin(2 * ph) + 0.3 * np.sin(3 * ph) + 0.18 * np.sin(4 * ph)
        return env(np.tanh(0.7 * x) * (1 + 0.16 * np.sin(c_ + 1)) + 0.25 * np.pad(filtre(bruit(0.015, 5000 + int(f)), 1500, 9000) * decay(0.015, 0.003), (0, max(0, len(z) - int(0.015 * SR))))[:len(z)], 0.005, min(0.05, d / 3))
    def tuba(f, d): z = t(d); return env(np.tanh(1.3 * sum(a * np.sin(2 * np.pi * f * k * z) for k, a in ((1, 0.8), (2, 0.8), (3, 0.45), (4, 0.25), (5, 0.12)))) * np.exp(-z / 0.5), 0.012, 0.06)
    def clairon(f, d, k):   # le clairon de la fanfare : il attaque par en dessous, et il pousse
        z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 - 0.03 * np.exp(-z / 0.022) + 0.005 * np.sin(2 * np.pi * 5.4 * z) * np.clip((z - 0.16) / 0.2, 0, 1))) / SR; x = sum(np.sin(j * ph) / j ** 0.75 for j in range(1, 15) if j * f < 9500); ouvre = np.clip(z / 0.045, 0, 1)
        return env(np.tanh(0.5 * (filtre(x, 200, 1500) + ouvre * 0.7 * filtre(x, 1500, 4200))), 0.008, min(0.06, d / 3))
    def bele(f, d, k, fin=0.93):   # un mouton du troupeau, à peu près juste
        z = t(d); u = z / d; h = f * faux(16) * np.interp(u, [0, 0.12, 0.7, 1], [0.88, 1.02, 1.0, fin]); ph = 2 * np.pi * np.cumsum(h) / SR; f1 = 660 * np.interp(u, [0, 0.12, 0.9, 1], [0.6, 1, 0.95, 0.7]); f2 = 1780
        x = sum(np.sin(j * ph) * (np.exp(-((j * f - f1) / 210) ** 2) + 0.75 * np.exp(-((j * f - f2) / 300) ** 2) + 0.25 * np.exp(-((j * f - 3300) / 500) ** 2)) for j in range(1, 13)); bat = 0.5 - 0.5 * np.cos(2 * np.pi * (8.2 + 0.31 * (k % 5)) * np.maximum(0, z - 0.06))
        return env((x + 0.06 * filtre(bruit(d, 5100 + k % 40), 900, 4200)) * (1 - 0.7 * bat), 0.012, min(0.09, d / 3))
    def troupeau(x0, notes, d, g, qui=9):
        for j in range(qui): p.pose(x0 + rng.uniform(0, 0.045), bele(notes[j % len(notes)] * (2 if j % 7 == 6 else 1), d * rng.uniform(0.82, 1.0), int(rng.integers(1, 9999))), g * rng.uniform(0.6, 1.0), -0.85 + 1.7 * j / max(1, qui - 1))
    def mains(k, fort=1.0):   # des sabots qui applaudissent, jamais tout à fait ensemble
        o = np.zeros(int(0.2 * SR))
        for j in range(6): a = int(rng.uniform(0, 0.02) * SR); x = filtre(bruit(0.12, 5200 + 9 * (k % 9) + j), 700 + 80 * j, 3000 + 240 * j) * decay(0.12, 0.012 + 0.002 * (j % 3)) + 0.5 * ton(520 + 60 * j, 0.12, 0.012); o[a:a + len(x)] += x
        return env(o * fort, 0.0008, 0.05)
    def grosse(k): return env(glisse(118, 50, 0.3) * decay(0.3, 0.085) + 0.35 * filtre(bruit(0.3, 5300 + k % 8), 100, 1500) * decay(0.3, 0.012), 0.001, 0.08)
    def caisse(k, g=1.0): return env(filtre(bruit(0.16, 5320 + k % 16), 900, 8200) * decay(0.16, 0.04 * g + 0.012) + 0.5 * ton(196, 0.16, 0.03, (1, 0.6)), 0.0008, 0.04)
    def cymbale(k, d=0.07): return env(filtre(bruit(d, 5340 + k % 12), 6200, 11500) * decay(d, d * 0.24), 0.0008, 0.02)
    def corde(f, d=0.5, tau=0.2): z = t(d); return env(np.tanh(1.2 * sum(a * np.sin(2 * np.pi * f * k * z) * np.exp(-z / (tau / (0.55 + 0.45 * k))) for k, a in ((1, 1.0), (2, 0.6), (3, 0.35), (4, 0.2), (5, 0.12)))), 0.003, 0.06)
    def sirene(notes, d):   # des ondes, jouées sans toucher l'instrument : la note glisse
        z = t(d); q = np.linspace(0, len(notes) - 1, len(z)); i = np.minimum(q.astype(int), len(notes) - 2); u = np.clip((q - i - 0.62) / 0.38, 0, 1); u = u * u * (3 - 2 * u); f = np.array([N[x] for x in notes]); h = f[i] * (f[i + 1] / f[i]) ** u; ph = 2 * np.pi * np.cumsum(h * (1 + 0.012 * np.sin(2 * np.pi * 5.9 * z))) / SR
        return env(np.sin(ph) + 0.16 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph), 0.12, 0.2)
    ACC = {'F': ('F3', 'A3', 'C4', 'F2', 'C2'), 'Bb': ('F3', 'A#3', 'D4', 'A#1', 'F2'), 'Dm': ('F3', 'A3', 'D4', 'D2', 'A1'), 'G7': ('F3', 'G3', 'B3', 'G1', 'D2'), 'C7': ('E3', 'G3', 'A#3', 'C2', 'G1'), 'A7': ('E3', 'G3', 'C#4', 'A1', 'E2'), 'Fm': ('F3', 'G#3', 'C4', 'F2', 'C2')}
    def fanfare(k, acc, fort=1.0, claque=True):   # le tuba sur un et trois, l'orgue à contretemps, les mains sur deux et quatre
        a = ACC[acc]; p.pose(m(k), tuba(N[a[3]], 0.42), 0.4 * fort); p.pose(m(k) + 2 * b, tuba(N[a[4]], 0.42), 0.36 * fort); p.pose(m(k), grosse(k), 0.5 * fort); p.pose(m(k) + 2 * b, grosse(k + 3), 0.42 * fort)
        for i in (1, 3):
            for j, q in enumerate(a[:3]): p.pose(m(k) + i * b, orgue(N[q], 0.2), 0.1 * fort, -0.35 + 0.12 * j)
            p.pose(m(k) + i * b, caisse(k + i), 0.2 * fort, 0.12)
            if claque: p.pose(m(k) + i * b, mains(k + i), 0.34 * fort, 0.3)
        for i in range(8): p.pose(m(k) + i * n + (0.018 if i % 2 else 0), cymbale(i), (0.075 if i % 2 else 0.05) * fort, 0.5)
    def air(theme, k0, son, g, pan, o=0, tenue=0.9):
        for k, bar in enumerate(theme):
            x = m(k0 + k)
            for i, (q, l) in enumerate(bar):
                if q: p.pose(x + rng.uniform(0, 0.008), son(N[q] * 2 ** o * faux(4), max(0.1, l * n * tenue)), g * (1.0 if i == 0 else 0.84), pan)
                x += l * n
    trompe = lambda f, d: clairon(f, d, 0); A = [[('F4', 2), ('A4', 2), ('C5', 3), ('A4', 1)], [('F4', 2), ('A4', 2), ('C5', 4)], [('D5', 2), ('D5', 2), ('C5', 2), ('A#4', 2)], [('A4', 3), ('A#4', 1), ('A4', 4)], [('D5', 3), ('C5', 1), ('A4', 2), ('F4', 2)], [('G4', 2), ('A4', 2), ('B4', 3), ('G4', 1)], [('C5', 2), ('A#4', 2), ('A4', 2), ('G4', 2)], [('C5', 6), (None, 2)]]
    hA = ('F', 'F', 'Bb', 'F', 'Dm', 'G7', 'C7', 'C7')
    B = [[('A4', 3), ('A4', 1), (None, 4)], [('G4', 3), ('G4', 1), (None, 4)], [('F4', 2), ('G4', 2), ('A4', 2), ('D5', 2)], [('C#5', 4), (None, 4)], [('D5', 3), ('D5', 1), (None, 4)], [('C5', 3), ('A4', 1), (None, 4)], [('B4', 2), ('G4', 2), ('A#4', 2), ('G4', 2)], [('F4', 4), (None, 4)]]
    hB = ('F', 'C7', 'Dm', 'A7', 'Bb', 'F', 'G7', 'F'); REP = {0: ('F4', 'A4', 'C4'), 1: ('E4', 'G4', 'C4'), 3: ('E4', 'A4', 'C#4'), 4: ('F4', 'A#4', 'D4'), 5: ('F4', 'A4', 'C4'), 7: ('F4', 'A4', 'C5')}
    # ---- 1 à 4 : l'orgue chauffe la salle, et la fanfare arrive
    for k in range(4):
        for j, q in enumerate(ACC[('F', 'Bb', 'F', 'C7')[k]][:3]): p.pose(m(k), orgue(N[q], mes * 0.97), 0.085, -0.3 + 0.15 * j); p.pose(m(k), orgue(N[q] * 2, mes * 0.97), 0.04, -0.2)
        for i in range(4): p.pose(m(k) + i * b, grosse(i), 0.3 + 0.06 * k); p.pose(m(k) + i * b, mains(k + i), 0.1 + 0.07 * k, 0.3)
    for i, q in enumerate(('C4', 'E4', 'G4', 'A#4')): p.pose(m(3) + 2 * b + i * n, trompe(N[q], n * 0.8), 0.16, 0.1)
    # ---- 5 à 12 : l'hymne
    air(A, 4, trompe, 0.21, 0.12); air(A, 4, orgue, 0.07, -0.15, 1)
    for k in range(8): fanfare(4 + k, hA[k], 0.9)
    # ---- 13 : tout le monde se tait. La treizième est au troupeau
    p.pose(m(12), grosse(1), 0.6); troupeau(m(12) + 0.02, [N[q] for q in ('F4', 'A4', 'C5', 'C4')], 1.35, 0.17, 13); p.pose(m(12) + 3 * b, caisse(4), 0.3); p.pose(m(12) + 3 * b + n, caisse(5), 0.34); p.pose(m(12) + 3 * b, trompe(N['C5'], n * 0.8), 0.17, 0.1); p.pose(m(12) + 3 * b + n, trompe(N['C5'], n * 0.8), 0.18, 0.1)
    # ---- 14 à 21 : le refrain ; à chaque phrase, le troupeau répond
    air(B, 13, trompe, 0.22, 0.1); air(B, 13, trompe, 0.11, 0.35, -1); air(B, 13, orgue, 0.06, -0.2, 1)
    for k in range(8):
        fanfare(13 + k, hB[k], 1.1)
        if k in REP: c = [N[q] for q in REP[k]]; troupeau(m(13 + k) + 4 * n, c, 0.3, 0.115); troupeau(m(13 + k) + 6 * n, c, 0.42, 0.13)
    # ---- 22 à 25 : on baisse la voix, on regarde derrière soi. Quelqu'un tape M en morse ; à la fin, c'est un W
    for k in range(4):
        for i, q in enumerate((('F2', 'G#2', 'C3', 'B2'), ('A#2', 'G#2', 'G2', 'F2'), ('F2', 'G#2', 'C3', 'D#3'), ('D3', 'C#3', 'C3', 'E2'))[k]): p.pose(m(21 + k) + i * b, corde(N[q]), 0.34, -0.2); p.pose(m(21 + k) + i * b + n, corde(N[q] * 2, 0.2, 0.07), 0.08, -0.1)
        for i in range(8): p.pose(m(21 + k) + i * n, cymbale(i, 0.05), 0.04, 0.5)
        p.pose(m(21 + k) + b, caisse(k, 0.3), 0.07, 0.15); p.pose(m(21 + k) + 3 * b, caisse(k + 2, 0.3), 0.07, 0.15)
        x = m(21 + k) + (0 if k < 3 else 0) + 2 * b
        for d_, l in (((0.0, 0.36), (0.5, 0.36)) if k < 3 else ((0.0, 0.12), (0.26, 0.36), (0.76, 0.36))): p.pose(x + d_, env(ton(1174.7, l, None, (1, 0.12)), 0.004, 0.02), 0.045, 0.62)
    p.pose(m(21) + n, sirene(('C5', 'C#5', 'C5', 'G4', 'G#4', 'B4', 'C5', 'F5', 'E5', 'C5'), 3.6 * mes), 0.1, 0.05)
    # ---- 26 : la dernière est encore à lui, et elle pose une question
    for j in range(16): p.pose(m(25) + j * b / 4, caisse(j, 0.5), 0.05 + 0.014 * j, 0.1)
    p.pose(m(25), grosse(2), 0.5); p.pose(m(25) + 0.1, bele(N['C4'], 1.25, 77, 1.42), 0.36, -0.1); p.pose(m(25) + 3 * b, trompe(N['C5'], b * 0.85), 0.16, 0.1); p.pose(m(25) + 3 * b, tuba(N['C2'], 0.42), 0.4)
    return salle(p.boucle(), 1.2, 0.22, 260, 5600, 251, 0.16)


MORCEAUX = {'mini_chambre': chambre, 'mini_champ': champ, 'mini_etables': etables, 'mini_machin': machin, 'mini_seau': seau, 'mini_passager': passager, 'mini_cube': cube, 'mini_bois': bois, 'mini_chaine': chaine, 'mini_tricycle': tricycle, 'mini_borgne': borgne, 'mini_sacre': sacre, 'mini_manon': manon}


def ecrire(chemin, x, rms_db=-21.0):
    x = x * 10 ** (rms_db / 20) / np.sqrt(np.mean(x ** 2)); x = np.tanh(x * 1.05) / 1.05; tmp = chemin[:-4] + '_tmp.wav'
    with wave.open(tmp, 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -0.98, 0.98) * 32767).astype('<i2').tobytes())
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', tmp, '-c:a', 'libvorbis', '-q:a', '4', chemin], check=True); os.remove(tmp); return np.abs(x).max()


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    for k, f in MORCEAUX.items():
        if len(sys.argv) > 2 and k not in sys.argv[2:]: continue
        x = f(); fn = os.path.join(out, k + '.ogg'); pk = ecrire(fn, x); meta(fn, os.path.join(out, 'backrooms.ogg.meta')); print(k, '%.1f s, crête %.2f' % (len(x) / SR, pk))

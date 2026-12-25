#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""La bande-son du trailer, du premier souffle au dernier choc. Tout est calculé ici, rien n'est téléchargé.

    python mixe.py            écrit trailer.wav, musique.wav, bruitages.wav (stéréo, 48 kHz, 24 bits)
    python mixe.py --mesure   écrit aussi mesures.txt (niveaux, calages, sonie)

Lit : evenements.tsv (les sons des plans dessinés, au temps près), ../carte.json (quelle image du jeu passe à quelle image du film),
les listes de sons de chaque prise, les bruitages du jeu et les deux morceaux de musique.
1 temps = 25 images = 0,41667 s (144 temps par minute). « force » est en décibels, à sonie égale entre tous les sons.
Pour déplacer ou régler un son : changer sa ligne dans evenements.tsv et relancer."""
import os
os.environ.setdefault('OMP_NUM_THREADS', '2'); os.environ.setdefault('OPENBLAS_NUM_THREADS', '2')
import sys, json, time, re
import numpy as np, soundfile as sf
from functools import lru_cache
from scipy import signal
from scipy.ndimage import minimum_filter1d, maximum_filter1d, uniform_filter1d

ICI = os.path.dirname(os.path.abspath(__file__))
DEPOT = os.environ.get('DEPOT') or os.path.abspath(os.path.join(ICI, '../../../..'))
MUSIQUE = os.path.join(os.environ.get('MUSIQUE') or os.path.expanduser('~/film/mus'), '')
SONS = [d + '/Unity/Assets/_Project/Resources/Audio/Sons/' for d in (DEPOT, os.environ.get('DEPOT2') or DEPOT)]   # le jeu ; DEPOT2 : une version qui a les six derniers mini-jeux, si celle-ci ne les a pas
PRISES = os.path.join(os.environ.get('PRISES') or os.path.expanduser('~/film/prises'), '')
CARTE = os.path.join(ICI, '..', 'carte.json')
SR = 48000
TEMPS = 60 / 144            # un temps, en secondes
N = 4_440_000               # 92,5 s, soit 5 550 images
F = np.float32

# ====================================================================================================== outils
def s_(t): return t * TEMPS                                                  # temps -> secondes
def ech(d): return int(round(d * SR))
def t_(d): return np.arange(ech(d), dtype=np.float64) / SR
def alea(graine): return np.random.default_rng(int(graine) + 7919)
def db(x): return 10 ** (x / 20)

NOTES = {'Do': 0, 'Do#': 1, 'Re': 2, 'Re#': 3, 'Mi': 4, 'Fa': 5, 'Fa#': 6, 'Sol': 7, 'Sol#': 8, 'La': 9, 'La#': 10, 'Si': 11}
def note(nom):
    """« La2 » -> 110 Hz."""
    m = re.fullmatch(r'(Do#?|Re#?|Mi|Fa#?|Sol#?|La#?|Si)(-?\d)', nom); return 440.0 * 2 ** ((NOTES[m[1]] + 12 * (int(m[2]) + 1) - 69) / 12)

@lru_cache(None)
def _sos(genre, f, ordre): return signal.butter(ordre, f, genre, fs=SR, output='sos')
def pb(x, f, o=2): return signal.sosfilt(_sos('low', f, o), x, axis=0)       # passe-bas
def ph(x, f, o=2): return signal.sosfilt(_sos('high', f, o), x, axis=0)      # passe-haut
def bande(x, f0, f1, o=2): return signal.sosfilt(_sos('band', (f0, f1), o), x, axis=0)

def sin_(f, ph0=0.0):
    """Sinus de fréquence variable (f : tableau, en Hz)."""
    return np.sin(2 * np.pi * np.cumsum(f) / SR + ph0)
def chute(d, tau, att=0.001):
    """Attaque très courte puis extinction exponentielle."""
    t = t_(d); e = np.exp(-t / tau); n = max(2, ech(att)); e[:n] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(n) / n); m = min(len(e) // 3, ech(0.03)); e[-m:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(m) / m); return e
def bords(x, a=0.002, b=0.01):
    """Adoucit les deux bouts : aucun clic au départ ni à l'arrêt."""
    x = np.array(x, copy=True); n, m = min(len(x), max(2, ech(a))), min(len(x), max(2, ech(b)))
    w = 0.5 - 0.5 * np.cos(np.pi * np.arange(n) / n); v = 0.5 + 0.5 * np.cos(np.pi * np.arange(m) / m)
    if x.ndim == 2: w, v = w[:, None], v[:, None]
    x[:n] *= w; x[-m:] *= v; return x
def sature(x, k): return np.tanh(x * k) / np.tanh(k)
def courbe(d, *pts):
    """Courbe par points (temps en secondes, valeur), lissée en cosinus."""
    t = t_(d); y = np.full(len(t), float(pts[0][1]))
    for (a, va), (b, vb) in zip(pts, pts[1:]):
        k = (t >= a) & (t <= b); u = (t[k] - a) / max(b - a, 1e-9); y[k] = va + (vb - va) * (0.5 - 0.5 * np.cos(np.pi * u))
    y[t > pts[-1][0]] = pts[-1][1]; return y
def expo(d, a, b):
    """De a à b, à vitesse d'oreille constante."""
    return a * (b / a) ** (np.arange(ech(d)) / max(1, ech(d) - 1))
def pose(n_ou_d, *couches):
    """Empile des couches (signal, départ en s, gain) dans un tableau stéréo."""
    n = ech(n_ou_d); y = np.zeros((n, 2))
    for x, dep, g in couches:
        if x.ndim == 1: x = np.repeat(x[:, None], 2, 1)
        i = ech(dep); j = min(n, i + len(x))
        if j > i: y[i:j] += x[:j - i] * g
    return y
def pan(x, p):
    """Place un son mono entre gauche (-1) et droite (+1), à puissance égale. p peut être un tableau (mouvement)."""
    a = (np.clip(p, -1, 1) + 1) * np.pi / 4; return np.stack([x * np.cos(a), x * np.sin(a)], 1) * np.sqrt(2)
def penche(y, p):
    """Déplace un son déjà stéréo sans le rendre mono."""
    p = np.clip(p, -1, 1); g, d = np.sqrt(np.clip(1 - p, 0, 1)), np.sqrt(np.clip(1 + p, 0, 1)); m = np.maximum(np.sqrt((g * g + d * d) / 2), 1e-9); return y * np.stack([g / m, d / m], -1)
def lisse_alea(n, f, rng):
    """Bruit lent (f : changements par seconde), entre -1 et 1 environ."""
    k = max(4, int(n / SR * f) + 4); return np.interp(np.linspace(0, k - 3, n), np.arange(k), rng.normal(0, 0.6, k))

def bruit(d, centre, largeur, amp, graine, corr=0.35, nf=1024):
    """Du bruit sculpté, stéréo : centre (Hz), largeur (octaves) et amp (niveau efficace) varient dans le temps.
    corr = part commune aux deux côtés (1 = au centre, 0 = très large)."""
    rng = alea(graine); n = ech(d); h = nf // 4; m = (n + nf) // h + 1; tt = np.arange(m) * h / SR
    lit = lambda v: np.interp(tt, np.linspace(0, d, len(v)), v) if np.ndim(v) else np.full(m, float(v))
    c, l, a = lit(centre), lit(largeur), lit(amp); f = np.fft.rfftfreq(nf, 1 / SR); f[0] = f[1] / 2
    lg = np.log2(f)[None] - np.log2(np.maximum(c, 20))[:, None]; mag = np.exp(-0.5 * (lg / (l[:, None] * 0.5)) ** 2) / np.sqrt(f)[None]
    mag *= (a / np.sqrt((mag ** 2).sum(1)))[:, None] * nf / (2 * np.sqrt(1.5))
    z = rng.normal(size=(3, m, len(f), 2)); z = z[..., 0] + 1j * z[..., 1]; w = np.hanning(nf + 1)[:-1]; y = np.zeros((m * h + nf, 2))
    for k in (0, 1):
        g = np.fft.irfft((z[k] * np.sqrt(1 - corr) + z[2] * np.sqrt(corr)) * mag, nf, axis=1) * w
        for q in range(4): r = g[q::4]; y[q * h:q * h + r.size, k] += r.ravel()
    return y[nf // 2:nf // 2 + n]
def modes(d, freqs, taus, amps, graine=0, att=0.0006):
    """Un objet qu'on frappe : chaque mode sonne et s'éteint à sa vitesse."""
    rng = alea(graine); t = t_(d); y = np.zeros(len(t))
    for f, tau, a in zip(freqs, taus, amps):
        if f < SR * 0.46: y += a * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28)) * np.exp(-t / tau)
    n = max(2, ech(att)); y[:n] *= np.linspace(0, 1, n); return y
def corde(f, d, eclat=0.5, t60=1.0, graine=0, ou=0.17):
    """Une corde pincée (boucle de retard filtrée) : f en Hz, eclat 0..1, t60 = durée d'extinction (s), ou = endroit du pincement."""
    tenue = 10 ** (-3 / (f * t60)); p = SR / f; s = 0.5 * (1 - eclat * 0.8); p -= s; k = int(p); fr = p - k; n = ech(d); m = min(n, k + 1); x = np.zeros(n)
    u = np.arange(m) / m; e = np.where(u < ou, 1 / ou, -1 / (1 - ou)) / 6 + 0.25 * alea(graine).uniform(-1, 1, m); x[:m] = e - e.mean(); x = pb(x, 700 + 7000 * eclat, 1)
    a = np.zeros(k + 3); a[0] = 1; a[k:k + 3] = -tenue * np.convolve([1 - s, s], [1 - fr, fr]); y = signal.lfilter([1.0], a, x); return ph(y, 25, 1)
def deforme(x, vitesse):
    """Relit x à vitesse variable (1 = normal), comme une bande."""
    p = np.cumsum(vitesse) - vitesse[0]; p = p[p < len(x) - 1]; i = p.astype(int); r = p - i
    if x.ndim == 2: r = r[:, None]
    return x[i] * (1 - r) + x[i + 1] * r

# ------------------------------------------------------------------------------------------------ sonie
_K1 = ([1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, 0.73248077421585])
_K2 = ([1.0, -2.0, 1.0], [1, -1.99004745483398, 0.99007225036621])
def pondere(y): return signal.lfilter(*_K2, signal.lfilter(*_K1, y, axis=0), axis=0)
def sonie_max(y, fen=0.1):
    """Sonie (LUFS) des 100 ms les plus fortes : ce qui met tous les sons sur la même échelle."""
    n = ech(fen); z = np.concatenate([np.zeros((n, 2)), y, np.zeros((n, 2))]); p = (pondere(z) ** 2).sum(1); c = np.cumsum(p); m = (c[n:] - c[:-n]).max() / n; return -0.691 + 10 * np.log10(m + 1e-12)
def sonie_integree(y):
    """Sonie intégrée selon la norme BS.1770-4 (blocs de 400 ms, deux seuils)."""
    p = pondere(y) ** 2; h = SR // 10; m = len(p) // h; b = p[:m * h].reshape(m, h, 2).mean(1).sum(1); q = (b[:-3] + b[1:-2] + b[2:-1] + b[3:]) / 4; L = -0.691 + 10 * np.log10(q + 1e-15)
    k = L > -70; s = -0.691 + 10 * np.log10(q[k].mean()) - 10; k &= L > s; return -0.691 + 10 * np.log10(q[k].mean())
def pic_vrai(y):
    """Crête entre les échantillons (suréchantillonnage par 4)."""
    m = 0.0
    for i in range(0, len(y), 480000): m = max(m, np.abs(signal.resample_poly(y[max(0, i - 256):i + 480256], 4, 1, axis=0)).max())
    return m
REF = -14.0                 # force 0 dB = cette sonie sur 100 ms
VOLUME_BRUITAGES = -5.6     # dB, tous les bruitages d'un coup, face à la musique

# ====================================================================================================== les bruitages du jeu
@lru_cache(None)
def _jeu(nom):
    x, sr = sf.read(next(d + nom + '.wav' for d in SONS if os.path.exists(d + nom + '.wav')), dtype='float64', always_2d=True); x = x.mean(1); return signal.resample_poly(x, 160, 147)
def du_jeu(nom, h=1.0, debut=0.0, duree=None):
    """Un son du jeu, relu à la vitesse h (hauteur), en mono."""
    x = _jeu(nom)[ech(debut):]
    if abs(h - 1) > 1e-4:
        d = signal.resample_poly(np.concatenate([x, np.zeros(64)]), 2, 1); x = np.interp(np.arange(int(len(x) / h)) * h * 2, np.arange(len(d)), d)
    court = duree and ech(duree) < len(x)
    if court: x = x[:ech(duree)]
    return bords(x, 0.0015 if debut == 0 else 0.004, min(0.12, len(x) / SR / 2) if court else 0.02)

# ====================================================================================================== la palette
SYN = {}
def son(nom, d=0.5, piece=0.0, salle=0.0):
    """Inscrit un son : durée par défaut (s), envoi vers la petite pièce et vers la grande salle."""
    def deco(f): SYN[nom] = (f, d, piece, salle); return f
    return deco
# Chaque son reçoit h (rapport de hauteur), d (durée, s), o (options), g (graine), p et q (panoramique au départ, à l'arrivée),
# et rend (signal stéréo, instant de l'attaque dans ce signal). C'est l'attaque qui tombe sur le temps écrit.

# ------------------------------------------------------------------------------------------------ les chocs
@son('tampon', 0.55, 0.20, 0.05)
def tampon(h, d, o, g, p, q):
    """Un mot frappé sur la page : claquement sec, bois, table, papier, puis le tampon qui se décolle. rouge = le mot qui compte."""
    r = alea(g); rouge, gros = o.get('rouge', 0), o.get('gros', 0)
    clic = ph(r.normal(size=ech(0.014)), 2400) * chute(0.014, 0.0018, 0.0003)
    fr = np.array([188, 402, 641, 987, 1480, 2210, 3150]) * h * (1 + 0.03 * r.normal(size=7))
    bois = modes(0.4, fr, np.array([58, 40, 27, 18, 11, 7, 5]) / 1000 * (1 + 0.6 * gros), [1, .85, .65, .5, .38, .26, .16], g)
    corps = sature(sin_((72 - 12 * gros + 128 * np.exp(-t_(0.8) / 0.024)) * h ** 0.5) * chute(0.8, 0.052 + 0.055 * rouge + 0.10 * gros, 0.0012), 2.4)
    papier = bruit(0.2, 3300 * h ** 0.5, 2.4, chute(0.2, 0.02, 0.0015), g + 1, 0.3, 256); leve = bruit(0.09, 2500, 1.8, np.hanning(40), g + 2, 0.2, 256)
    c = [(corps, 0, 0.72 + 0.2 * gros), (bois, 0, 0.95), (clic, 0, 1.0), (papier, 0.002, 0.62), (leve, 0.13 + 0.03 * r.random(), 0.05)]
    if rouge: c.append((bruit(0.25, np.array([900, 380]), 1.6, chute(0.25, 0.05, 0.004), g + 3, 0.5, 512), 0.004, 0.40 * rouge))          # l'encre rouge qui s'écrase
    return bords(pose(max(d, 0.3) + 0.3 * gros, *c), 0.0003, 0.08), 0.0

@lru_cache(None)
def abysse(ou):
    """Les deux grandes chutes graves du morceau A, réduites à leur grave : le poids des plus gros chocs."""
    i0 = int({'la': 46.672, 're': 80.0}[ou] * 44100); x, _ = sf.read(MUSIQUE + 'a.wav', start=i0, stop=i0 + int(3.6 * 44100), dtype='float64'); x = signal.resample_poly(x.mean(1), 160, 147)
    x = signal.sosfiltfilt(_sos('low', 170, 4), x); x = signal.sosfiltfilt(_sos('high', 26, 2), x); return bords(x / np.abs(x).max(), 0.004, 1.2)

@son('choc', 2.6, 0.05, 0.30)
def choc(h, d, o, g, p, q):
    """Choc de cinéma : craquement, coup de poing qui tombe dans le grave, sous-grave accordé, gravats, et l'abîme derrière."""
    r = alea(g); T, cl, gr = o.get('taille', 1.0), o.get('clair', 1.0), o.get('gravats', 0.5); base = note(o.get('note', 'La1')) * h; dd = max(d, 0.4)
    clic = ph(r.normal(size=ech(0.02)), 1800) * chute(0.02, 0.0028, 0.0003)
    crac = bruit(0.35, np.array([2600, 900, 500]), 3.2, chute(0.35, 0.035 + 0.02 * T, 0.0008), g + 1, 0.35, 256)
    peau = modes(0.5, np.array([92, 147, 213, 318, 455]) * h ** 0.5 * (1 + 0.02 * r.normal(size=5)), np.array([.11, .085, .06, .04, .025]) * (0.6 + 0.6 * T), [1, .8, .6, .45, .3], g)
    poing = sature(sin_((base + 190 * np.exp(-t_(1.2) / 0.026)) ) * chute(1.2, 0.13 + 0.13 * T, 0.0012), 2.6)
    sous = sin_(base * (1 + 0.22 * np.exp(-t_(dd) / 0.12))) * chute(dd, 0.42 * T, 0.01)
    houle = pb(r.normal(size=ech(dd)), 150) * (1 + 0.5 * lisse_alea(ech(dd), 18, r)) * chute(dd, 0.34 * T, 0.006) * 4
    c = [(clic, 0, 0.55 * cl), (crac, 0, 0.62 * cl), (peau, 0, 0.5), (poing, 0, 1.0), (sous, 0.004, 0.62), (houle, 0.004, 0.28)]
    if gr > 0:                                                            # gravats : une pluie de petits éclats qui retombe
        k = int(26 * gr * T) + 4; ec = np.zeros((ech(1.1), 2))
        for i in range(k):
            t0 = 0.03 + 0.85 * r.random() ** 1.8; x = modes(0.05, r.uniform(500, 4200, 3), [0.012, 0.008, 0.005], [1, .7, .5], g + 40 + i) * (1 - t0) ** 1.5 * r.uniform(0.3, 1); j = ech(t0); m = min(len(x), len(ec) - j); ec[j:j + m] += pan(x[:m], r.uniform(-0.8, 0.8))
        c.append((ec, 0, 0.10))
    ab = o.get('abime')
    if ab: g0 = abysse(ab); c.append((g0 * np.exp(-np.arange(len(g0)) / SR / o.get('tenue', 0.9)), 0.012, o.get('poids', 0.9)))        # tenue : au bout de combien de secondes l'abîme se referme
    return bords(pose(max(dd, 3.4 if ab else 0), *c), 0.0003, 0.3), 0.0

@son('braam', 2.2, 0.0, 0.35)
def braam(h, d, o, g, p, q):
    """L'orgue de foire devenu monstre : cuivres et anches graves, désaccordés, qui s'ouvrent puis se referment."""
    r = alea(g); f0 = note(o.get('note', 'La1')) * h; t = t_(d); y = np.zeros((len(t), 2)); viv = 1 + 0.004 * lisse_alea(len(t), 9, r)
    for m, a in ((1, 1.0), (2, 0.8), (3, 0.45), (4, 0.4), (6, 0.16)):     # tonique, octave, quinte, octave, quinte
        for c in (-0.0045, 0.0005, 0.0052):
            f = f0 * m * (1 + c) * viv; ph0 = r.uniform(0, 6.28); phi = 2 * np.pi * np.cumsum(f) / SR + ph0
            y += pan((((phi / (2 * np.pi)) % 1.0) * 2 - 1) * a, np.clip(c * 130, -0.7, 0.7) * (0.25 if m == 1 else 1))
    ouv = np.interp(t, [0, 0.05, 0.16, 0.55 * d, d], [180, 1500, 2300 * o.get('clair', 1.0), 600, 160]); y = filtre_mobile(y, ouv); am = 1 - 0.28 * (0.5 + 0.5 * np.sin(2 * np.pi * 23 * t)) * np.exp(-t / 0.7)
    e = np.interp(t, [0, 0.018, 0.09, 0.3 * d, d], [0, 0.85, 1, 0.62, 0]) ** 1.4; return bords(np.tanh(y * (am * e)[:, None] * 1.1), 0.004, 0.2), 0.012
def filtre_mobile(y, fc, pas=256):
    """Passe-bas à deux pôles dont la coupure bouge (par petits blocs qui se recouvrent, donc sans zipper)."""
    n = len(y); nf = pas * 4; w = np.hanning(nf + 1)[:-1]; z = np.concatenate([np.zeros((nf, 2)), y, np.zeros((nf, 2))]); out = np.zeros_like(z); f = np.fft.rfftfreq(nf, 1 / SR); m = (len(z) - nf) // pas + 1
    idx = np.arange(m)[:, None] * pas + np.arange(nf)[None]; ct = np.clip(np.arange(m) * pas - nf + nf // 2, 0, n - 1); H = 1 / (1 + (f[None] / fc[ct][:, None]) ** 4)
    for k in (0, 1):
        g = np.fft.irfft(np.fft.rfft(z[:, k][idx] * w, axis=1) * H, nf, axis=1) / 2
        for s in range(4): b = g[s::4]; out[s * pas:s * pas + b.size, k] += b.ravel()
    return out[nf:nf + n]

@son('fracas', 1.8, 0.05, 0.25)
def fracas(h, d, o, g, p, q):
    """Quelque chose se brise : craquement, éclats de bois et de verre qui retombent."""
    r = alea(g); y = bruit(d, np.array([2800, 1500, 900]), 3.0, chute(d, 0.07, 0.0008), g, 0.3, 256) * 1.0; n = ech(d)
    for i in range(int(o.get('eclats', 46))):
        t0 = (0.9 * d) * r.random() ** 2.1; verre = r.random() < o.get('verre', 0.45); f = r.uniform(1900, 7200) if verre else r.uniform(260, 1500)
        x = modes(0.28 if verre else 0.09, f * h * np.array([1, 1.58, 2.41, 3.2]), np.array([.07, .05, .03, .02]) * (1 if verre else 0.35), [1, .6, .4, .25], g + i) * (1 - t0 / d) ** 1.3 * r.uniform(0.15, 1); j = ech(t0); m = min(len(x), n - j); y[j:j + m] += pan(x[:m], r.uniform(-0.95, 0.95)) * 0.42
    return bords(y, 0.0003, 0.2), 0.0

@son('sourd', 0.9, 0.08, 0.22)
def sourd(h, d, o, g, p, q):
    """Un choc feutré, sans claquement : une porte lourde au loin."""
    r = alea(g); x = sature(sin_(48 * h + 70 * h * np.exp(-t_(d) / 0.035)) * chute(d, 0.2, 0.005), 1.7) + 0.35 * modes(d, np.array([118, 176, 251]) * h, [.12, .08, .05], [1, .7, .4], g)
    return bords(pose(d, (x, 0, 1), (bruit(0.2, 420, 1.8, chute(0.2, 0.04, 0.004), g, 0.6, 512), 0, 0.35)), 0.002, 0.1), 0.0

# ------------------------------------------------------------------------------------------------ l'œil : le même timbre humide et grave à chaque apparition
def bulles(d, dens, graine, bas=260, haut=1500, sens=1):
    """De petites bulles qui éclatent dans l'humide. dens : densité dans le temps (tableau 0..1)."""
    r = alea(graine); n = ech(d); y = np.zeros((n + ech(0.1), 2)); m = int(150 * d * np.mean(dens)) + 7; w = np.interp(np.linspace(0, 1, 400), np.linspace(0, 1, len(dens)), dens) + 1e-6; cdf = np.cumsum(w) / w.sum()
    for u in r.random(m):
        t0 = np.interp(u, cdf, np.linspace(0, d, 400)); tau = r.uniform(0.004, 0.017); f = np.exp(r.uniform(np.log(bas), np.log(haut))); L = ech(min(0.09, tau * 6)); t = np.arange(L) / SR; gl = r.uniform(0.15, 0.7) * sens
        x = np.sin(2 * np.pi * f * (t + gl * t * t / (2 * tau * 5))) * np.exp(-t / tau) * np.minimum(1, t / 0.0012) * r.uniform(0.25, 1) * (500 / f) ** 0.3; i = ech(t0); j = min(len(y), i + L); y[i:j] += pan(x[:j - i], r.uniform(-0.45, 0.45))
    return bords(y[:n + ech(0.03)], 0.0005, 0.03)
def gorge(d, f0, ouv, amp, graine, rauque=0.5):
    """La voix de l'œil et du démon : un grondement qui passe par une bouche. ouv 0..1 : de « ou » à « a »."""
    r = alea(graine); n = ech(d); t = t_(d); lit = lambda v: np.interp(t, np.linspace(0, d, len(v)), v) if np.ndim(v) else np.full(n, float(v)); f, o, a = lit(f0), lit(ouv), lit(amp)
    f = f * (1 + 0.018 * lisse_alea(n, 11, r) + 0.012 * np.sin(2 * np.pi * 5.1 * t)); phi = 2 * np.pi * np.cumsum(f) / SR; F1, F2, F3 = 250 + 430 * o, 640 + 520 * o, 2250 + 350 * o; y = np.zeros((n, 2)); z = np.exp(1j * phi); zk = np.ones(n, complex)
    res = lambda fk, c, b, g: g / np.sqrt(1 + ((fk - c) / b) ** 2 * 4)
    for k in range(1, 40):
        zk *= z; fk = f * k
        if fk.min() > 6500: break
        A = (res(fk, F1, 130, 1.0) + res(fk, F2, 170, 0.55) + res(fk, F3, 320, 0.16) + 0.05) / k ** 0.55; x = (zk * np.exp(1j * r.uniform(0, 6.28))).imag * A; q = (np.clip(0.22 * np.sin(k * 1.7), -1, 1) + 1) * np.pi / 4; y[:, 0] += x * np.cos(q); y[:, 1] += x * np.sin(q)
    gratte = 1 - rauque * 0.8 * np.abs(np.sin(phi * 0.25)) ** 1.5 * (0.75 + 0.25 * lisse_alea(n, 30, r))          # une raucité calée sur la voix : une période sur deux s'étouffe
    return np.tanh(y * (a * np.clip(gratte, 0, 1))[:, None] * 1.3)
def _oeil(d, sens, g, grave=55.0, force_grave=1.0, humide=1.0):
    q = max(d, 0.08); L = q + 0.65; u = np.linspace(0, 1, 60); v = np.concatenate([(1 - u) ** 1.4 if sens > 0 else u ** 1.4, 0.12 * (1 - np.linspace(0, 1, int(60 * 0.65 / q) + 1)) ** 2]); v[:2] *= 0.4
    b = bulles(L, v, g, sens=sens); succ = bruit(L, np.concatenate([np.linspace(420, 1250, 60) if sens > 0 else np.linspace(1250, 380, 60), np.full(len(v) - 60, 1000.0 if sens > 0 else 330.0)]), 1.1, v ** 0.8, g + 1, 0.55, 512)
    ov = np.concatenate([u, np.linspace(1, 0.35, len(v) - 60)]) if sens > 0 else np.concatenate([1 - u, np.zeros(len(v) - 60)]); am = np.interp(np.linspace(0, L, 80), [0, 0.05, q, q + 0.12, L], [0, 0.9, 1.0, 0.7, 0] if sens > 0 else [0, 0.6, 1.0, 0.45, 0]); vo = gorge(L, grave * np.interp(np.linspace(0, 1, 50), [0, q / L, 1], [0.8, 1.06, 0.86] if sens > 0 else [1.05, 0.86, 0.72]), ov, am, g + 2)
    sub = sin_(np.interp(t_(L), [0, q, L], [grave * 0.75, grave, grave * 0.8])) * np.interp(t_(L), [0, 0.06, q, L], [0, 0.8, 0.9, 0])
    c = [(b, 0, 0.95 * humide), (succ, 0, 0.30 * humide), (vo, 0, 0.75 * force_grave), (sub, 0, 0.35 * force_grave)]
    if sens < 0: c.append((modes(0.2, np.array([140, 233, 390, 610]), [.05, .035, .02, .012], [1, .7, .5, .3], g + 3), q - 0.006, 0.7 * humide)); c.append((bulles(0.08, np.array([1, .3]), g + 4), q - 0.004, 1.0 * humide))
    return bords(pose(L, *c), 0.004, 0.2)
@son('oeil_ouvre', 0.21, 0.10, 0.20)
def oeil_ouvre(h, d, o, g, p, q): return _oeil(d, 1, g, 55 * h, o.get('grave', 1.0), o.get('humide', 1.0)), 0.012
@son('oeil_ferme', 0.15, 0.10, 0.16)
def oeil_ferme(h, d, o, g, p, q): return _oeil(d, -1, g, 55 * h, o.get('grave', 1.0), o.get('humide', 1.0)), o.get('fin', 0) and d
@son('oeil_cligne', 0.1, 0.12, 0.08)
def oeil_cligne(h, d, o, g, p, q):
    """Fermé, rouvert : deux bruits mouillés collés."""
    a, b = _oeil(d / 2, -1, g, 55 * h, 0.45, 1.0), _oeil(d / 2, 1, g + 9, 55 * h, 0.35, 0.9); return bords(pose(d + 0.6, (a[:ech(d / 2 + 0.25)], 0, 1), (b, d / 2, 0.8)), 0.002, 0.1), d / 2 - 0.004
@son('regard', 0.09, 0.14, 0.05)
def regard(h, d, o, g, p, q):
    """L'œil roule dans son orbite : un petit frottement mouillé, pointu."""
    v = np.array([0.3, 1, 0.8, 0.35, 0.1]); L = d + 0.10; f = np.interp(t_(L), [0, d * 0.4, d, L], [620, 1050, 760, 700]) * h * (1 + 0.05 * np.sin(2 * np.pi * 47 * t_(L)))
    cri = sin_(f) * np.interp(t_(L), [0, 0.012, d * 0.7, L], [0, 1, 0.45, 0]); return bords(pose(L, (bulles(L, v, g, 420 * h, 1900 * h), 0, 1.0), (bruit(L, 1500 * h, 1.0, v, g + 1, 0.6, 256), 0, 0.22), (cri, 0, 0.20), (gorge(L, 82 * h, 0.4, np.array([0, 1, 0.4, 0]), g + 2), 0, 0.30 * o.get('grave', 1.0))), 0.003, 0.03), 0.01

# ------------------------------------------------------------------------------------------------ le fil rouge : une corde qui claque
@son('fil', 1.1, 0.14, 0.14)
def fil(h, d, o, g, p, q):
    """Le fil saute et se tend : souffle, coup de fouet, corde grave qui vrille. note = la place visée."""
    r = alea(g); f = note(o.get('note', 'La2')) * h; gros = o.get('gros', 0); av = 0.05
    fsst = bruit(av + 0.02, np.array([1300, 3200, 7000]), 1.3, np.linspace(0, 1, 30) ** 2.2, g, 0.4, 256); fouet = ph(r.normal(size=ech(0.02)), 1500) * chute(0.02, 0.0024, 0.0003)
    vit = 1 + 0.10 * np.exp(-t_(d) / 0.045) * np.cos(2 * np.pi * 17 * t_(d)) + 0.05 * np.exp(-t_(d) / 0.12)
    a = deforme(corde(f, d + 0.1, 0.8, 1.15, g), vit); b = deforme(corde(f / 2, d + 0.1, 0.55, 0.95, g + 1), vit); bois = modes(0.2, np.array([215, 377, 590, 1130]) * (f / 130) ** 0.25, [.05, .035, .022, .01], [1, .7, .5, .35], g)
    frise = sature(ph(a, 900) * 3, 3.0) * np.exp(-t_(len(a) / SR) / 0.05)[:len(a)] * 0.35; cordes = pan(a, -0.12) + pan(np.concatenate([np.zeros(ech(0.007)), a])[:len(a)] * 0.55, 0.45); c = [(fsst, 0, 0.5), (fouet, av, 0.85), (cordes, av, 1.35), (b, av, 0.95 + 0.9 * gros), (frise, av, 0.8), (bois, av, 0.45)]
    if gros: c.append((sature(sin_(f / 4 + 90 * np.exp(-t_(0.6) / 0.03)) * chute(0.6, 0.16), 2), av, 0.7 * gros))
    return bords(pose(d + av, *c), 0.003, 0.25), av
@son('tension', 1.0, 0.10, 0.18)
def tension(h, d, o, g, p, q):
    """La corde se tend et grince : frottement par saccades, de plus en plus serré, et la note qui monte."""
    r = alea(g); n = ech(d); t = t_(d); u = t / d; f = note(o.get('note', 'La2')) * h; k = o.get('monte', 1.5)
    ry = np.interp(u, [0, 1], [o.get('lent', 14), o.get('vite', 62)]) * (1 + 0.35 * lisse_alea(n, 12, r)); phi = np.cumsum(np.maximum(ry, 3)) / SR; coups = np.flatnonzero(np.diff(np.floor(phi)) > 0); x = np.zeros(n + 9); x[coups] = r.uniform(0.35, 1, len(coups)) * r.choice([-1, 1], len(coups))
    grin = sum(signal.sosfilt(signal.butter(2, (c * 0.93, c * 1.07), 'band', fs=SR, output='sos'), x)[:n] * a for c, a in ((410 * h, 1.0), (760 * h, 1.2), (1240 * h, 1.1), (2050 * h, 0.8), (3300 * h, 0.5))) * 9
    ff = f * k ** u; vib = 1 + 0.006 * np.sin(2 * np.pi * np.cumsum(np.interp(u, [0, 1], [5, 13])) / SR); fi = np.zeros((n, 2))
    for m, a in ((1, 1), (2, .7), (3, .5), (4, .35), (5, .3), (7, .2), (9, .12)): fi += pan(sin_(ff * vib * m * (1 + 0.0006 * m * m), r.uniform(0, 6)) * a, 0.35 * np.sin(m * 2.1))
    fi *= (0.65 + 0.35 * np.sin(2 * np.pi * np.cumsum(np.interp(u, [0, 1], [7, 22])) / SR))[:, None]; e = np.interp(u, [0, 0.08, 1], [0, 0.35, 1.0]) ** o.get('pente', 1.6)
    return bords((pan(grin, 0.0) * 0.9 + fi * 0.16 + bruit(d, np.array([900, 2600]), 1.5, 0.05, g + 5)) * e[:, None], 0.02, 0.006), 0.0

# ------------------------------------------------------------------------------------------------ les souffles, les montées
@son('souffle', 0.5, 0.0, 0.10)
def souffle(h, d, o, g, p, q):
    """Un passage : l'air se fend, le plus fort tombe sur le temps écrit. avant = part de la durée avant ce sommet."""
    av = o.get('avant', 0.7); c = o.get('centre', 1500) * h; k = 240; u = np.linspace(0, 1, k); s = np.where(u < av, (u / av) ** o.get('pente', 2.4), np.maximum(0, 1 - (u - av) / max(1 - av, 1e-3)) ** 1.7)
    ce = c * (0.32 + 0.68 * s) * np.where(u < av, 1, 0.55 + 0.45 * s); y = bruit(d, ce, o.get('large', 1.5), s, g, 0.25, 512); y2 = bruit(d, ce * 0.22, 1.2, s ** 1.4, g + 1, 0.7, 1024) * o.get('corps', 0.6); y3 = bruit(d, np.minimum(ce * 3.1, 13000), 1.2, s ** 1.8, g + 2, 0.1, 256) * o.get('air', 0.35); y = y + y2 + y3
    pp = np.interp(np.linspace(0, 1, len(y)), [0, av, 1], [p, (p + q) / 2, q]); return bords(penche(y, pp), 0.004, 0.012), av * d
@son('aspire', 0.5, 0.0, 0.0)
def aspire(h, d, o, g, p, q):
    """L'air est avalé juste avant un choc : le temps écrit est la FIN du son, coupée net."""
    u = np.linspace(0, 1, 200); y = bruit(d, np.interp(u, [0, 1], [260, 2400 * h]), 2.2, u ** 3.2, g, 0.2, 512) + 0.7 * bruit(d, 90, 1.2, u ** 2.2, g + 1, 0.9, 2048); y += pan(sin_(expo(d, 55, 165) * h) * np.linspace(0, 1, ech(d)) ** 3 * 0.35, 0); return bords(y, 0.01, 0.004), d
@son('montee', 1.0, 0.0, 0.12)
def montee(h, d, o, g, p, q):
    """La montée : souffle qui s'ouvre, grappe de notes qui grimpe, battement de plus en plus serré. Le temps écrit est la FIN."""
    r = alea(g); n = ech(d); u = np.linspace(0, 1, n); v = np.linspace(0, 1, 300); pe = o.get('pente', 2.2)
    y = bruit(d, 180 * (7500 * h / 180) ** v, 1.7, v ** pe, g, 0.2, 1024) * 0.9 + bruit(d, 5200 + 5000 * v, 1.0, v ** (pe * 1.9), g + 1, 0.0, 256) * 0.5; f0 = note(o.get('note', 'La2')); bat = 0.5 + 0.5 * np.cos(2 * np.pi * np.cumsum(expo(d, 3.2, o.get('bat', 21))) / SR)
    for i, m in enumerate((1, 1.4983, 2, 2.5198 if o.get('majeur') else 2.3784, 3.1748, 4)):   # tonique, quinte, octave, tierce mineure, sixte mineure : la grappe de foire inquiète
        f = f0 * m * 2 ** (u ** 1.6 * o.get('octaves', 1.0)) * (1 + 0.004 * np.sin(2 * np.pi * (4 + i) * u * d)); phi = 2 * np.pi * np.cumsum(f) / SR + r.uniform(0, 6); x = sum(np.sin(k * phi) / k * np.clip((u * 7000 + 350 - f * k) / 700, 0, 1) for k in range(1, 9)); y += pan(x, (-1) ** i * (0.2 + 0.13 * i)) * (u ** (pe * 0.8) * (1 - 0.65 * u * bat))[:, None] * 0.17 * o.get('notes', 1.0)
    return bords(y, 0.02, 0.004), d
@son('volets', 0.22, 0.12, 0.10)
def volets(h, d, o, g, p, q):
    """Un panneau de bois glisse sur son rail et finit contre le bord. Le temps écrit est la butée."""
    r = alea(g); L = d + 0.35; u = np.concatenate([np.linspace(0, 1, 120) ** 1.6, np.zeros(int(120 * 0.35 / d))]); y = bruit(L, 700 * h, 2.4, u, g, 0.3, 512) * 0.8 + bruit(L, 150, 1.4, u, g + 1, 0.8, 1024) * 0.6; n = len(y)
    t0 = 0.0
    while t0 < d: x = modes(0.05, np.array([310, 720, 1350]) * h * r.uniform(0.9, 1.1), [.012, .008, .005], [1, .7, .5], int(t0 * 1e4) + g) * (0.2 + 0.8 * (t0 / d)); i = ech(t0); m = min(len(x), n - i); y[i:i + m] += pan(x[:m], np.interp(t0 / d, [0, 1], [p, q])) * 0.35; t0 += np.interp(t0 / d, [0, 1], [0.034, 0.014])
    y = penche(y, np.interp(np.linspace(0, 1, n), [0, d / L, 1], [p, q, q])); y = pose(L, (y, 0, 1), (penche(tampon(0.8 * h, 0.4, {'gros': 0.4}, g + 5, 0, 0)[0], q), d, o.get('butee', 0.9))); return bords(y, 0.004, 0.05), d
@son('glisse', 0.4, 0.08, 0.06)
def glisse(h, d, o, g, p, q):
    """Deux paires d'yeux s'échangent (bonneteau) : l'une passe dessus, l'autre dessous. Le temps écrit est celui où elles se croisent. vif = 0..1."""
    vif = o.get('vif', 0.5); u = np.linspace(0, 1, 200); v = np.sin(np.pi * u) ** 1.5; e = np.where(u < .5, 4 * u ** 3, 1 - (2 - 2 * u) ** 3 / 2); L = d + 0.06; pa = np.interp(np.linspace(0, L / d, ech(L)), u, e)
    a = bruit(L, np.concatenate([(650 + 1900 * vif) * h * (0.45 + 0.75 * v), np.full(int(200 * 0.06 / d) + 1, 500.0)]), 1.1, np.concatenate([v, np.zeros(int(200 * 0.06 / d) + 1)]), g, 0.8, 512); b = bruit(L, np.concatenate([(420 + 1100 * vif) * h * (0.45 + 0.75 * v), np.full(int(200 * 0.06 / d) + 1, 400.0)]), 1.1, np.concatenate([v, np.zeros(int(200 * 0.06 / d) + 1)]), g + 1, 0.8, 512)
    y = penche(a, p + (q - p) * pa) + 0.75 * penche(b, q + (p - q) * pa); bol = lambda k, hh: modes(0.09, np.array([520, 1180, 2040]) * hh, [.018, .011, .006], [1, .6, .4], g + k); return bords(pose(L + 0.1, (y, 0, 1), (pan(bol(3, h), q), d * 0.93, 0.55), (pan(bol(4, h * 0.8), p), d * 0.95, 0.40)), 0.006, 0.03), d / 2

# ------------------------------------------------------------------------------------------------ le métal
def _barre(f, d, tau, g, eclat=1.0, n=9):
    r = alea(g); m = np.array([1, 1.47, 2.09, 2.56, 3.39, 4.08, 5.2, 6.3, 7.7])[:n] * (1 + 0.008 * r.normal(size=n)); k = np.arange(n); y = np.zeros((ech(d), 2))
    for i in range(n): x = modes(d, [f * m[i], f * m[i] * (1.0018 + 0.0015 * r.random())], [tau / (1 + 0.55 * i), tau / (1 + 0.5 * i)], [1, 0.6], g + i) * eclat ** i / (1 + 0.32 * i); y += pan(x, 0.6 * np.sin(i * 2.4 + g))
    return y
@son('lame', 1.1, 0.10, 0.18)
def lame(h, d, o, g, p, q):
    """La lame : l'acier frotte, claque, et chante. coupe = le poids du coup derrière."""
    co = o.get('coupe', 0.6); av = 0.03; fr = bruit(av + 0.07, np.array([3000, 6500, 8500, 5000]), 1.2, np.array([0, 0.6, 1, 0.5, 0.1]), g, 0.3, 256)
    c = [(fr, 0, 0.55), (_barre(1230 * h, d, 0.34, g, 0.92), av, 0.42), (bruit(0.12, 5200, 2.4, chute(0.12, 0.016, 0.0005), g + 1, 0.3, 256), av, 0.7)]
    if co: c += [(sature(sin_(66 + 170 * np.exp(-t_(0.3) / 0.022)) * chute(0.3, 0.06), 2.2), av, 0.9 * co), (modes(0.2, np.array([240, 520, 930]), [.04, .025, .014], [1, .7, .5], g), av, 0.5 * co)]
    return bords(pose(d + av, *c), 0.002, 0.2), av
@son('epee_sort', 0.24, 0.10, 0.20)
def epee_sort(h, d, o, g, p, q):
    """L'épée glisse hors du fourreau : un raclement qui monte, puis la lame chante."""
    L = d + 1.1; u = np.linspace(0, 1, 80); x = bruit(d, 2300 * h * (3.0 ** u), 1.3, 0.25 + 0.75 * u ** 1.3, g, 0.4, 256); n = ech(d); res = np.zeros((n, 2))
    for i, f in enumerate((1480, 2210, 3350, 4720)):                      # la lame résonne pendant qu'elle racle, de plus en plus court donc de plus en plus aigu
        c = np.cos(2 * np.pi * np.cumsum(f * h * (1 + 0.32 * np.linspace(0, 1, n))) / SR + i); res += pan(c * lisse_alea(n, 60, alea(g + i)) * np.linspace(0.2, 1, n), 0.5 * (-1) ** i) * 0.35 / (1 + 0.3 * i)
    return bords(pose(L, (x, 0, 0.85), (res, 0, 0.6), (_barre(1560 * h, 1.0, 0.42, g + 5, 0.9), d - 0.02, 0.50), (modes(0.1, [310, 690], [.02, .012], [1, .6], g), 0, 0.4)), 0.006, 0.3), 0.0
@son('couteau', 0.35, 0.12, 0.06)
def couteau(h, d, o, g, p, q):
    """Le couteau tourne en l'air (deux tours : quatre coups d'air), puis la patte le rattrape."""
    L = d + 0.5; k = int(o.get('tours', 2) * 2); y = np.zeros((ech(L), 2)); r = alea(g)
    for i in range(k):
        u = (i + 0.5) / k; haut = np.sin(np.pi * u); x = bruit(0.11, np.array([900, 2900, 1300]) * h * (1 + 0.25 * haut), 1.2, np.exp(-0.5 * (np.linspace(-1, 1, 40) / 0.30) ** 2), g + i, 0.5, 256) * (1 - 0.35 * haut); j = max(0, ech(u * d - 0.055)); m = min(len(x), len(y) - j); y[j:j + m] += penche(x[:m], 0.35 * (-1) ** i)
        v = modes(0.16, np.array([3130, 4710, 7240]) * h * (1 + 0.05 * haut), [.03, .02, .012], [1, .7, .4], g + i) * 0.13; j = ech(u * d); m = min(len(v), len(y) - j); y[j:j + m] += pan(v[:m], 0.3 * (-1) ** i)
    if o.get('rattrape', 1): y += pose(L, (bruit(0.05, 1300, 2.0, chute(0.05, 0.008, 0.0005), g + 20, 0.7, 256), d, 1.1), (_barre(2140 * h, 0.4, 0.10, g + 21, 0.8, 5), d, 0.30), (modes(0.08, [260, 540], [.018, .01], [1, .6], g), d, 0.9))
    return bords(y, 0.004, 0.1), 0.0
@son('enclume', 1.8, 0.10, 0.18)
def enclume(h, d, o, g, p, q):
    """Le marteau sur l'enclume, accordé sur Mi."""
    y = np.zeros((ech(d), 2)); r = alea(g)
    for i, (m, tau, a) in enumerate(zip((1, 1.506, 2.02, 2.66, 3.42, 4.05, 5.43, 7.1), (.55, .5, .42, .3, .22, .15, .1, .06), (1, .7, .75, .5, .45, .3, .25, .15))): y += pan(modes(d, [659.26 * h * m, 659.26 * h * m * 1.0023], [tau, tau * 0.8], [1, .5], g + i) * a, 0.5 * np.sin(i * 2.1))
    et = bruit(0.3, 7500, 1.6, chute(0.3, 0.05, 0.0005), g, 0.1, 256); return bords(pose(d, (y, 0, 0.40), (et, 0, 0.45), (ph(r.normal(size=ech(.01)), 2000) * chute(.01, .0015, .0003), 0, 0.8), (sature(sin_(70 + 190 * np.exp(-t_(0.35) / 0.02)) * chute(0.35, 0.08), 2.4), 0, 0.95)), 0.0003, 0.3), 0.0
@son('claque', 0.4, 0.22, 0.08)
def claque(h, d, o, g, p, q):
    """Une planche claque contre son cadre : le clap du western."""
    r = alea(g); return bords(pose(d, (ph(r.normal(size=ech(.012)), 1200) * chute(.012, .002, .0003), 0, 1.0), (bruit(0.15, 1700 * h, 2.4, chute(0.15, 0.022, 0.0006), g, 0.4, 256), 0, 0.9), (modes(0.3, np.array([172, 338, 610, 1010, 1720]) * h * (1 + .02 * r.normal(size=5)), [.06, .042, .028, .016, .009], [1, .9, .7, .5, .3], g), 0, 0.85), (sature(sin_(68 + 110 * np.exp(-t_(0.3) / 0.02)) * chute(0.3, 0.07), 2), 0, 0.6)), 0.0003, 0.08), 0.0
@son('twang', 1.9, 0.10, 0.16)
def twang(h, d, o, g, p, q):
    """Guitare baryton du duel : même corde que le fil rouge, avec le tremblement des vieux westerns."""
    f = note(o.get('note', 'La2')) * h; t = t_(d); vit = 1 - 0.022 * np.exp(-t / 0.05) + 0.0035 * np.sin(2 * np.pi * 5.2 * t) * np.clip(t / 0.4, 0, 1); a = deforme(corde(f, d + 0.1, 0.9, 1.9, g, 0.11), vit); b = deforme(corde(f * 1.0035, d + 0.1, 0.8, 1.7, g + 3, 0.13), vit); n = min(len(a), len(b)); tr = 1 - 0.42 * (0.5 - 0.5 * np.cos(2 * np.pi * 7.2 * t[:n])); y = pan(a[:n] * tr, -0.35) + pan(b[:n] * (1.55 - tr) * 0.9, 0.35)
    for k, (dl, g0) in enumerate(((0.037, 0.30), (0.071, 0.22), (0.108, 0.15), (0.149, 0.10))): z = np.zeros_like(y); j = ech(dl); z[j:] = y[:-j] * g0 * (-1) ** k; y = y + ph(z, 500)[:, ::-1]      # réverbération à ressort, grossière
    return bords(y, 0.0004, 0.3), 0.001

# ------------------------------------------------------------------------------------------------ les bêtes
@son('coassement', 0.34, 0.12, 0.10)
def coassement(h, d, o, g, p, q):
    """Le Crapaud : « crr-ôak ». Dessous, à peine audible, la voix du démon qu'il est (ombre) : le premier indice sonore."""
    r = alea(g); L = d + 0.12; n = ech(L); t = t_(L); fp = np.interp(t / d, [0, .3, .42, .75, 1.3], [30, 52, 40, 62, 34]) * h * (1 + 0.05 * lisse_alea(n, 40, r)); phi = np.cumsum(fp) / SR; k = np.flatnonzero(np.diff(np.floor(phi)) > 0); x = np.zeros(n); x[k] = r.uniform(0.7, 1, len(k))
    y = sum(signal.sosfilt(signal.butter(1, (c * h * (1 - w), c * h * (1 + w)), 'band', fs=SR, output='sos'), x) * a / w ** 0.5 for c, w, a in ((365, .10, 1.0), (790, .08, .95), (1420, .07, .6), (2350, .06, .32))) * 22
    e = np.interp(t / d, [0, .06, .28, .40, .50, .72, 1.0, 1.3], [0, .55, .62, .12, .95, 1.0, .45, 0]); c = [(pb(sature(y * e, 1.6), 4800, 4), 0, 1.0), (gorge(L, 82 * h, np.array([.2, .4, .3, .9, .5]), np.interp(np.linspace(0, 1, 60), [0, .1, .32, .42, .6, 1], [0, .5, .5, .1, .8, 0]), g, 0.4), 0, 0.45)]
    om = o.get('ombre', 0)
    if om: c.append((gorge(1.5, np.array([44, 38, 34]), np.array([.1, .8, .5, .1]), np.array([0, .7, 1, .8, .4, 0]), g + 4, 0.9), 0.02, om))
    return bords(pose(1.55 if om else L, *c), 0.003, 0.05), 0.012
@son('hulule', 0.55, 0.0, 0.42)
def hulule(h, d, o, g, p, q):
    """Le Hibou, au fond du noir : « hou », grave, plein de souffle."""
    f = note(o.get('note', 'Mi3')) * h; L = d + 0.12; t = t_(L); u = t / L; ff = f * np.interp(u, [0, .12, .45, 1], [0.90, 1.02, 1.0, 0.93]) * (1 + 0.007 * np.sin(2 * np.pi * 5.6 * t) * np.clip(u * 3, 0, 1)); e = np.interp(u, [0, .14, .3, .62, 1], [0, 1, .92, .75, 0]) ** 1.2; phi = 2 * np.pi * np.cumsum(ff) / SR
    x = (np.sin(phi) + 0.20 * np.sin(2 * phi + 1) + 0.085 * np.sin(3 * phi) + 0.03 * np.sin(4 * phi)) * e; b = bruit(L, f * 2.1, 1.6, np.interp(np.linspace(0, 1, 60), np.linspace(0, 1, 60), np.interp(np.linspace(0, 1, 60), [0, .08, .3, 1], [0, 1, .5, 0])), g, 0.7, 1024); return bords(pan(np.tanh(x * 1.2), 0) + 0.16 * b, 0.01, 0.06), 0.045
@son('siffle', 0.62, 0.08, 0.10)
def siffle(h, d, o, g, p, q):
    """Le Serpent : « tsss » qui se faufile d'un côté à l'autre, avec un grelot de queue."""
    n = 120; u = np.linspace(0, 1, n); r = alea(g); fl = 1 - 0.35 * (0.5 + 0.5 * np.sin(2 * np.pi * 21 * u * d)) * u; e = np.interp(u, [0, .05, .12, .7, 1], [0, 1, .75, .9, 0]) * fl; y = bruit(d, np.interp(u, [0, .1, .6, 1], [4300, 6400, 5600, 7600]) * h, 0.85, e, g, 0.75, 256) + bruit(d, 9800 * h, 0.7, e ** 1.4 * 0.35, g + 1, 0.5, 256)
    L = ech(d); gr = np.zeros(L); k = (np.cumsum(np.interp(np.linspace(0, 1, L), [0, 1], [24, 46])) / SR); i = np.flatnonzero(np.diff(np.floor(k)) > 0); gr[i] = r.uniform(.3, 1, len(i)); gr = bande(gr, 3200, 5200) * 5 * np.interp(np.linspace(0, 1, L), [0, .5, .85, 1], [0, .1, .9, 0]); return bords(penche(y + pan(gr, 0) * 0.5, np.interp(np.linspace(0, 1, len(y)), [0, 1], [p, q])), 0.003, 0.04), 0.012
@son('rugit', 1.1, 0.05, 0.32)
def rugit(h, d, o, g, p, q):
    """Le démon : la voix de l'œil et le coassement, mêlés et descendus dans la cave."""
    v = np.linspace(0, 1, 60); a = np.interp(v, [0, .07, .3, .7, 1], [0, 1, .95, .55, 0]); f = np.interp(v, [0, .12, .5, 1], [70, 98, 78, 48]) * h; ou = np.interp(v, [0, .15, .6, 1], [.1, 1, .8, .15]); y = gorge(d, f, ou, a, g, 0.95) + 0.7 * gorge(d, f * 0.747, ou * 0.8, a, g + 1, 0.7) + 0.35 * gorge(d, f * 1.51, ou, a ** 1.5, g + 2, 0.9)
    so = bruit(d, np.interp(v, [0, .15, 1], [400, 1500, 500]) * h, 2.0, a ** 1.3 * 0.30, g + 3, 0.3, 512); return bords(np.tanh((y + so) * 1.5) + 0.35 * pan(sin_(f[0] * 0 + np.interp(t_(d), [0, d], [62, 38]) * h) * np.interp(t_(d), [0, .08, d], [0, 1, 0]), 0), 0.008, 0.15), 0.03
@son('flamme', 0.45, 0.0, 0.14)
def flamme(h, d, o, g, p, q):
    """Le souffle de feu : il s'allume, enfle, ronfle et crépite."""
    r = alea(g); L = d + 0.45; k = 400; u = np.linspace(0, L / d, k); e = np.where(u < 1, 0.35 + 0.65 * u ** 1.3, np.maximum(0, 1 - (u - 1) * d / 0.45) ** 1.8) * (1 - np.exp(-u * d / 0.012)); tu = 1 + 0.45 * np.interp(np.linspace(0, 1, k), np.linspace(0, 1, max(8, int(L * 26))), r.normal(size=max(8, int(L * 26))))
    y = bruit(L, 330 * h * (1 + 1.6 * e), 2.6, e * np.clip(tu, .2, 2), g, 0.3, 512) + 0.55 * bruit(L, 2100 * h * (1 + .7 * e), 2.0, e ** 1.6 * np.clip(tu, .1, 2), g + 1, 0.1, 256) + 0.55 * bruit(L, 85, 1.3, e, g + 2, 0.9, 1024); n = len(y); cr = np.zeros((n + 2000, 2))
    for i in range(int(90 * L)): t0 = r.random() * L; j = ech(t0); a = np.interp(t0 / d, np.linspace(0, L / d, k), e); m = ech(0.004); cr[j:j + m] += pan(ph(r.normal(size=m), 2500) * np.exp(-np.arange(m) / (m * .22)), r.uniform(-.8, .8)) * a * r.random() ** 2
    return bords(pose(L, (y, 0, 1), (cr[:n], 0, 1.3), (sature(sin_(52 + 90 * np.exp(-t_(0.5) / 0.06)) * chute(0.5, 0.12, 0.012), 1.8), 0, 0.8)), 0.004, 0.08), 0.0
@son('ailes', 0.2, 0.05, 0.16)
def ailes(h, d, o, g, p, q):
    """De grandes ailes s'ouvrent : une bouffée d'air, puis les plumes qui claquent."""
    L = d + 0.30; v = np.linspace(0, 1, 160); u = v * L / d; e = np.interp(u, [0, .12, .37, .8, L / d], [0, .5, 1, .45, 0]) ** 1.3; fr = 0.5 + 0.5 * np.sin(2 * np.pi * 34 * v * L); y = bruit(L, 210 * h * (1 + 1.3 * e), 1.9, e, g, 0.35, 1024) * 1.2 + bruit(L, 1500 * h * (1 + e), 1.9, e ** 1.5 * (0.35 + 0.65 * fr), g + 1, 0.1, 256) * 0.7 + bruit(L, 75, 1.0, e, g + 2, 0.9, 2048) * 0.7; return bords(pose(L, (y, 0, 1), (bruit(0.08, 1900 * h, 2.2, chute(0.08, 0.012, 0.0008), g + 3, 0.2, 256), 0.37 * d, 0.7)), 0.004, 0.06), 0.37 * d
@son('machoire', 0.7, 0.10, 0.20)
def machoire(h, d, o, g, p, q):
    """Des mâchoires claquent : os contre os, et ce qui craque entre."""
    r = alea(g); os_ = lambda k, a: modes(0.2, np.array([265, 540, 890, 1480, 2360, 3700]) * h * (1 + .04 * alea(g + k).normal(size=6)), np.array([45, 30, 20, 13, 8, 5]) / 1000, [1, .9, .8, .6, .45, .3], g + k) * a; c = [(os_(1, 1.0), 0, 1.0), (os_(2, .7), 0.017, 0.8), (sature(sin_(58 + 150 * np.exp(-t_(.5) / .025)) * chute(.5, .11), 2.4), 0, 1.0), (ph(r.normal(size=ech(.02)), 1500) * chute(.02, .003, .0003), 0, 0.8)]
    for i in range(int(o.get('craque', 14))): c.append((modes(0.05, r.uniform(500, 3600, 3), [.008, .005, .003], [1, .7, .5], g + 30 + i), 0.02 + 0.22 * r.random() ** 1.6, 0.55 * r.random()))
    return bords(pose(d, *c), 0.0003, 0.1), 0.0
@son('dents', 0.33, 0.14, 0.12)
def dents(h, d, o, g, p, q):
    """Le sourire s'ouvre : la peau s'étire et les dents sortent une à une."""
    r = alea(g); k = int(o.get('combien', 15)); L = d + 0.2; u = np.linspace(0, 1, 80); c = [(pan(sin_(np.interp(t_(L), [0, d, L], [190, 430, 400]) * h * (1 + .04 * lisse_alea(ech(L), 45, r))) * np.interp(t_(L), [0, .03, d, L], [0, .5, 1, 0]), 0), 0, 0.16), (bruit(L, 700 * h * 2.2 ** u, 1.0, np.interp(u, [0, .5, .65, 1], [.1, 1, .5, 0]), g, 0.6, 256), 0, 0.22), (bulles(L, np.array([.3, .7, 1, .3]), g + 1), 0, 0.45)]
    for i in range(k): v = (i / (k - 1)) ** 0.8; c.append((pan(modes(0.07, np.array([1650, 2900, 4700]) * h * (1 + .5 * v) * r.uniform(.96, 1.04), [.012, .008, .005], [1, .8, .5], g + i), (-1) ** i * 0.6 * v), v * d, 0.45 + 0.5 * v))
    return bords(pose(L, *c), 0.004, 0.06), 0.0

# ------------------------------------------------------------------------------------------------ gong, chœur, petites choses
@son('gong', 5.0, 0.0, 0.25)
def gong(h, d, o, g, p, q):
    """Le grand gong : le coup de mailloche, le grave accordé sur Ré et La, puis l'éclat qui s'épanouit."""
    r = alea(g); t = t_(d); y = np.zeros((len(t), 2))
    for i, (f, tau, a) in enumerate(((73.4, 2.6, 1.0), (110.0, 2.3, .8), (146.8, 2.0, .6), (171, 1.8, .35), (220, 1.7, .5), (262, 1.4, .3), (318, 1.3, .35), (440.5, 1.1, .3), (523, 1.0, .22))):
        for dt in (0.9985, 1.0017): y += pan(np.sin(2 * np.pi * f * h * dt * t + r.uniform(0, 6)) * np.exp(-t / tau) * a * 0.6, r.uniform(-.5, .5))
    for i in range(70):
        f = np.exp(r.uniform(np.log(480), np.log(6200))); b = 0.06 + 0.34 * (np.log(f / 480) / np.log(13)); y += pan(np.sin(2 * np.pi * f * h * t + r.uniform(0, 6)) * (1 - np.exp(-t / b)) ** 1.5 * np.exp(-t / (1.7 * (900 / f) ** 0.45)) * r.uniform(.3, 1) * 0.085, r.uniform(-.95, .95))
    return bords(pose(d, (y, 0, 0.5), (sature(sin_(60 + 60 * np.exp(-t_(.5) / .03)) * chute(.5, .13, .003), 1.6), 0, 0.8), (bruit(.2, 900, 2, chute(.2, .03, .002), g, .5, 256), 0, .35)), 0.001, 1.0), 0.0
@son('choeur', 2.0, 0.0, 0.45)
def choeur(h, d, o, g, p, q):
    """Un chœur d'hommes sans paroles, bouche presque fermée, qui enfle. notes : « La2+Re3+Fa3+La3 »."""
    r = alea(g); t = t_(d); y = np.zeros((len(t), 2)); e = np.interp(t, [0, o.get('monte', 0.5) * d, 0.8 * d, d], [0, 1, .8, 0]) ** 1.5; ou = o.get('ouvert', 0.35); F1, F2, F3 = 330 + 330 * ou, 720 + 420 * ou, 2500
    for nm in str(o.get('notes', 'La2+Re3+La3')).split('+'):
        for v in range(3):
            f = note(nm) * h * 2 ** (r.normal(0, 7) / 1200) * (1 + 2 ** (18 / 1200) * 0.0075 * np.sin(2 * np.pi * r.uniform(4.7, 5.6) * t + r.uniform(0, 6)) * np.clip(t / .5, 0, 1) + 0.002 * lisse_alea(len(t), 6, r)); z = np.exp(2j * np.pi * np.cumsum(f) / SR); zk = np.full(len(t), np.exp(1j * r.uniform(0, 6))); x = np.zeros(len(t)); f0 = note(nm) * h
            for k in range(1, min(24, int(3600 / f0)) + 1): zk = zk * z; fk = f0 * k; x += zk.imag * (1 / np.sqrt(1 + ((fk - F1) / 75) ** 2) + .5 / np.sqrt(1 + ((fk - F2) / 90) ** 2) + .1 / np.sqrt(1 + ((fk - F3) / 180) ** 2) + .02) / k ** .3
            y += pan(x, r.uniform(-.85, .85))
    return bords((y + 0.6 * bruit(d, 900, 2.2, .3, g, .1, 1024)) * e[:, None], 0.02, 0.1), 0.0
@son('tic', 0.3, 0.22, 0.10)
def tic(h, d, o, g, p, q):
    """L'horloge : le battant, le bois de la caisse, le petit ressort."""
    c = [(modes(.12, np.array([1780, 2960, 4870, 7350]) * h, [.011, .007, .004, .0025], [1, .8, .6, .35], g), 0, .8), (modes(.2, np.array([228, 415, 690]) * h ** .6, [.032, .022, .014], [1, .7, .5], g + 1), 0, .85), (modes(.1, np.array([3900, 5600]) * h, [.006, .004], [1, .6], g + 2), .021, .16)]; return bords(pose(d, *c), 0.0002, 0.05), 0.0
@son('tinte', 1.5, 0.0, 0.40)
def tinte(h, d, o, g, p, q):
    """Le motif du traître : Mi et Fa de verre, trop proches, qui frottent. Toujours quand il est là."""
    t = t_(d); r = alea(g); y = np.zeros((len(t), 2)); a, b = note(o.get('a', 'Mi6')) * h, note(o.get('b', 'Fa6')) * h; tr = 1 - .3 * (.5 + .5 * np.sin(2 * np.pi * 6.1 * t)); ec = o.get('ecart', 0.11)
    for i, (f, dep, pn) in enumerate(((a, 0, -.3), (b, ec, .3))):
        for m, tau, am in ((1, .62, 1), (2.756, .22, .30), (5.404, .08, .14), (0.5, .4, .12)): x = np.sin(2 * np.pi * f * m * t * 1.0004 + r.uniform(0, 6)) * np.exp(-t / tau) * am * np.minimum(1, t / .003); j = ech(dep); z = np.zeros(len(t)); z[j:] = x[:len(t) - j]; y += pan(z * tr, pn)
    return bords(y, 0.0008, 0.3), 0.002
@son('pop', 0.6, 0.14, 0.12)
def pop(h, d, o, g, p, q):
    """Deux yeux s'allument : une bulle qui éclate sur une note de la boîte à musique."""
    f = note(o.get('note', 'La4')) * h; t = t_(.16); b = np.sin(2 * np.pi * np.cumsum(f * (.42 + .62 * np.minimum(1, t / .028) ** .7)) / SR) * np.exp(-t / .035) * np.minimum(1, t / .0015); v = modes(d, f * np.array([1, 2.004, 3.01, 5.43]), [.21, .12, .06, .03], [1, .35, .18, .16], g); return bords(pose(d, (b, 0, 1.0), (v, .012, o.get('chante', .55)), (bulles(.12, np.array([1, .4]), g, 500, 1700), 0, .5), (modes(.05, [2700, 4300], [.004, .003], [1, .6], g), 0, .22)), 0.0004, 0.15), 0.0
@son('goutte', 0.6, 0.06, 0.40)
def goutte(h, d, o, g, p, q):
    t = t_(.2); x = np.sin(2 * np.pi * np.cumsum((640 + 1250 * (t / .05) ** 1.4 * np.exp(-t / .2)) * h) / SR) * np.exp(-t / .022) * np.minimum(1, t / .0008); return bords(pose(d, (x, 0, 1), (deforme(x, np.full(len(x), 1.35)), .105, .22), (modes(.03, [3300, 5200], [.002, .0015], [1, .5], g), 0, .25)), 0.0005, 0.1), 0.0
@son('crayon', 0.29, 0.10, 0.0)
def crayon(h, d, o, g, p, q):
    """Le crayon rouge fait le tour : la mine racle le papier, plus fort dans les longs côtés."""
    n = ech(d); u = np.linspace(0, 1, n); r = alea(g); vit = (np.sin(np.pi * np.clip(u * 1.02, 0, 1)) ** .5) * (.55 + .45 * np.abs(np.cos(2 * np.pi * 1.14 * u - .6))); gr = np.abs(r.normal(size=n)); gr = pb(gr, 340, 1); gr = np.clip((gr - gr.mean()) / gr.std() * .45 + 1, .15, 2.4); k = 120; y = bruit(d, 3400 * h * (1 + .5 * np.interp(np.linspace(0, 1, k), u, vit)), 1.5, 1, g, .7, 256) + .5 * bruit(d, 7600 * h, .9, 1, g + 1, .5, 256) + .55 * bruit(d, 620, 1.4, 1, g + 2, .8, 512)
    y = y * (vit * gr)[:, None]; return bords(penche(y, np.interp(u, np.linspace(0, 1, 40), p + .28 * np.cos(-2.2 + np.linspace(0, 1, 40) * 2 * np.pi * 1.14))), 0.004, 0.012), 0.0
@son('tambour', 1.0, 0.06, 0.16)
def tambour(h, d, o, g, p, q):
    """Un grand tambour de peau."""
    r = alea(g); return bords(pose(d, (sature(sin_((66 + 95 * np.exp(-t_(d) / .03)) * h) * chute(d, .16, .0012), 1.8), 0, 1), (modes(.4, np.array([128, 201, 296, 410]) * h * (1 + .02 * r.normal(size=4)), [.1, .07, .045, .03], [1, .7, .5, .35], g), 0, .55), (bruit(.09, 1500 * h, 2.4, chute(.09, .012, .0005), g, .4, 256), 0, .55)), 0.0003, 0.15), 0.0

# ------------------------------------------------------------------------------------------------ les fonds
@son('bourdon', 4.0, 0.0, 0.10)
def bourdon(h, d, o, g, p, q):
    """Un fond grave qui respire : tonique, quinte, un peu d'air. ferme = coupure brusque à la fin."""
    r = alea(g); n = ech(d); t = t_(d); f = note(o.get('note', 'La1')) * h; y = np.zeros((n, 2))
    for m, a, pn in ((1, 1, 0), (1.0045, .7, .1), (1.5, .34, -.4), (1.4965, .28, .45), (2, .4, .3), (2.006, .34, -.35), (3, .12, .6), (o.get('frotte', 2.12), .10, -.6)): x = sin_(f * m * (1 + .0015 * lisse_alea(n, .7, r)), r.uniform(0, 6)); y += pan(np.tanh(x * 1.8) * a * (.75 + .25 * lisse_alea(n, .5, r)), pn)
    y = pb(y, 420) + o.get('air', .25) * bruit(d, 480 + 160 * np.sin(np.linspace(0, d * 1.3, 90)), 1.8, .55 + .3 * np.sin(np.linspace(0, d * 2.1, 90)), g, .1, 2048); fi, fo = o.get('entre', .8), o.get('sort', .02 if o.get('ferme') else .8); e = np.interp(t, [0, min(fi, d * .45), max(d - fo, d * .5), d], [o.get('depuis', 0), 1, 1, 0]) * np.linspace(o.get('de', 1), o.get('a', 1), n); return bords(y * e[:, None], .004, .004), 0.0
@son('vent', 3.3, 0.0, 0.12)
def vent(h, d, o, g, p, q):
    """Le vent du désert, avant le duel : il gémit dans une porte."""
    r = alea(g); k = 200; w = np.interp(np.linspace(0, 1, k), np.linspace(0, 1, int(d * 1.6) + 3), r.uniform(0, 1, int(d * 1.6) + 3)); e = np.interp(np.linspace(0, 1, k), [0, .12, .9, 1], [0, 1, 1, 0]); y = bruit(d, 330 * h * (1 + 1.1 * w), 2.0, e * (.4 + .6 * w), g, .15, 2048) + .55 * bruit(d, 720 * h * (1 + .55 * w), .16, e * w ** 1.5, g + 1, .5, 4096) + .3 * bruit(d, 1480 * h * (1 + .5 * w), .12, e * w ** 2, g + 2, .3, 4096); return bords(y, .05, o.get('sort', .02)), 0.0
@son('haleine', 2.0, 0.0, 0.30)
def haleine(h, d, o, g, p, q):
    """Une bouche immense respire dans le noir."""
    k = 200; u = np.linspace(0, 1, k); e = np.sin(np.pi * u) ** 1.3; ins = o.get('inspire', 0); y = bruit(d, (np.interp(u, [0, 1], [900, 360]) if not ins else np.interp(u, [0, 1], [420, 1150])) * h, 1.5, e, g, .3, 1024) + .5 * bruit(d, 150 * h, 1.2, e ** 1.5, g + 1, .7, 2048); return bords(pose(d, (y, 0, 1), (gorge(d, np.array([41, 38, 33]) * h, np.array([.05, .3, .05]), e * .8, g + 2, .8), 0, .5)), .02, .05), 0.0
@son('cymbale', 2.6, 0.0, 0.10)
def cymbale(h, d, o, g, p, q):
    """Un éclat de lumière : une grande cymbale."""
    r = alea(g); t = t_(d); y = bruit(d, 8200 * h, 1.7, np.exp(-np.linspace(0, d, 300) / .30), g, .1, 256) * .55
    for i in range(60): f = np.exp(r.uniform(np.log(1500), np.log(12500))) * h; y += pan(np.sin(2 * np.pi * f * t + r.uniform(0, 6)) * np.exp(-t / (.75 * (4000 / f) ** .5)) * r.uniform(.3, 1), r.uniform(-1, 1)) * .055
    return bords(y, 0.0008, 0.4), 0.0
@son('etincelle', 0.7, 0.0, 0.25)
def etincelle(h, d, o, g, p, q):
    """Un éclat dans l'œil : « ting »."""
    r = alea(g); f = note(o.get('note', 'La6')) * h; c = [(modes(d, f * np.array([1, 2.41, 3.9]), [.16, .08, .04], [1, .4, .2], g), 0, 1.0)]
    for i in range(int(o.get('poudre', 5))): c.append((pan(modes(.2, [f * r.choice([1.4983, 2, 2.2449, 2.9966])], [.05], [1]), r.uniform(-.7, .7)), .03 + .035 * i, .28 * .8 ** i))
    return bords(pose(d, *c), 0.0005, 0.1), 0.0
@son('couic', 0.16, 0.12, 0.05)
def couic(h, d, o, g, p, q):
    """Le Rat couine."""
    t = t_(d); u = t / d; f = np.interp(u, [0, .25, .5, 1], [1500, 2550, 2150, 1650]) * h * (1 + .03 * np.sin(2 * np.pi * 62 * t)); x = (sin_(f) + .35 * sin_(2 * f) + .15 * sin_(3 * f)) * np.interp(u, [0, .1, .6, 1], [0, 1, .7, 0]); return bords(pan(x, 0) + .12 * bruit(d, 4200, 1.2, .7, g, .5, 256), .003, .02), .008
@son('projo', 4.0, 0.12, 0.0)
def projo(h, d, o, g, p, q):
    """Un vieux projecteur : le souvenir qu'on repasse. Cliquetis de griffe, ronron, poussière."""
    r = alea(g); L = ech(d); y = np.zeros((L + 9000, 2)); a, b = modes(.03, [1900 * h, 3400 * h], [.004, .0025], [1, .6], g), modes(.03, [820 * h, 2300 * h], [.007, .003], [1, .5], g + 1); T = 1 / o.get('cadence', 19.2); k = int(d / T)
    for i in range(k): j = max(0, ech(i * T + r.normal(0, .0012) + .002)); y[j:j + len(a)] += pan(a * r.uniform(.6, 1), .2); j += ech(T * .46); y[j:j + len(b)] += pan(b * r.uniform(.5, .9), -.1)
    y = y[:L] + .10 * bruit(d, 5200, 2.2, 1.0, g + 2, .2, 512) + .12 * bruit(d, 120, .5, 1.0, g + 3, .8, 2048)
    for i in range(int(7 * d)): j = ech(r.random() * (d - .02)); m = ech(r.uniform(.0006, .003)); y[j:j + m] += pan(r.normal(size=m), r.uniform(-.6, .6)) * r.random() ** 3 * .8
    return bords(y, .08, o.get('sort', .08)), 0.0

@son('grillon', 1.2, 0.05, 0.25)
def grillon(h, d, o, g, p, q):
    """Un grillon, tout seul, quand plus personne ne parle."""
    r = alea(g); t = t_(d); y = np.zeros(len(t)); k = 0.0
    while k < d - .16:
        for i in range(3): j = ech(k + i * .034); m = min(ech(.024), len(y) - j); u = np.arange(m) / m; y[j:j + m] += np.sin(2 * np.pi * (4350 + 60 * i) * h * np.arange(m) / SR) * np.sin(np.pi * u) ** 1.5 * (.7 + .15 * i)
        k += .30 + r.uniform(-.01, .02)
    return bords(pan(y, 0), .002, .02), 0.0

# ------------------------------------------------------------------------------------------------ les gags : le couloir, les pilules, l'île
@son('porte', 0.7, 0.22, 0.06)
def porte(h, d, o, g, p, q):
    """Une porte d'hôtel : elle claque. ouvre=1 : la poignée saute et les gonds couinent."""
    r = alea(g)
    if o.get('ouvre'):
        L = .30; u = np.linspace(0, 1, 160); c = bruit(L, np.interp(u, [0, .5, 1], [620, 980, 760]) * h, .12, np.interp(u, [0, .15, .8, 1], [0, 1, .5, 0]) * (.55 + .45 * np.sign(np.sin(u * 150))), g, .4, 512); return bords(pose(d, (modes(.06, np.array([1250, 2400, 3900]) * h, [.012, .007, .004], [1, .7, .4], g), 0, .9), (c, .02, .9), (bruit(.16, 500 * h, 1.6, np.sin(np.pi * np.linspace(0, 1, 60)), g + 1, .4, 512), 0, .55)), .0006, .05), 0.0
    bois = modes(.4, np.array([92, 148, 231, 340, 505, 790]) * h * (1 + .03 * r.normal(size=6)), [.075, .055, .04, .028, .018, .012], [1, .8, .6, .45, .3, .2], g); return bords(pose(d, (sature(bois, 1.6), 0, 1), (bruit(.08, 900 * h, 2.6, chute(.08, .014, .0004), g + 1, .5, 256), 0, .8), (modes(.08, np.array([1900, 3300, 5100]) * h, [.012, .008, .005], [1, .6, .4], g + 2), .026, .35), (modes(.2, np.array([118, 205]) * h, [.05, .03], [1, .5], g + 3), .055, .28)), .0004, .12), 0.0
@son('pas', 1.0, 0.14, 0.02)
def pas(h, d, o, g, p, q):
    """On court dans un couloir moquetté, de p à q. cadence = pas par seconde ; poids : 1 = un rat, 4 = la chose."""
    r = alea(g); w = o.get('poids', 1.0); T = 1 / o.get('cadence', 11); n = ech(d) + 12000; y = np.zeros((n, 2)); k, t0 = 0, 0.0
    while t0 < d - .02:
        f = 210 / w ** .55 * h * (1 + .07 * r.normal()) * (1 if k % 2 else 1.12); x = pose(.22, (sature(sin_(f + f * 1.5 * np.exp(-t_(.16) / .008)) * chute(.16, .022 * w ** .4, .0008), 1.5), 0, .9), (bruit(.05, 1700 / w ** .3 * h, 2.2, chute(.05, .007 * w ** .3, .0004), g + k, .3, 256), 0, .55), (bruit(.07, 3600 * h, 1.4, chute(.07, .011, .002), g + 90 + k, .2, 256), .012, .16)); j = ech(t0); y[j:j + len(x)] += penche(x, np.interp(t0 / d, [0, 1], [p, q])) * r.uniform(.75, 1); t0 += T * (1 + .06 * r.normal()); k += 1
    return bords(y[:ech(d) + 6000], .0005, .08), 0.0
@son('langue', 0.36, 0.12, 0.04)
def langue(h, d, o, g, p, q):
    """La langue du Crapaud : elle part comme un élastique, colle (c'est le temps écrit), et revient avec un bruit de ventouse. De p à q, puis retour."""
    a = .12; u = t_(a) / a; aller = sin_(h * (260 + 1250 * u ** 1.6)) * u ** .5 * (1 - u ** 8); L = .16; v = t_(L) / L; retour = sin_(h * (1500 - 1150 * v ** .6) * (1 + .05 * np.sin(2 * np.pi * 34 * v * L))) * np.maximum(0, 1 - v) ** .8; colle = pose(.1, (modes(.07, np.array([420, 980, 1750]) * h, [.014, .009, .005], [1, .7, .4], g), 0, 1), (bulles(.08, np.array([1, .3]), g, 600, 2400), 0, .9), (bruit(.05, 2600 * h, 1.8, chute(.05, .008, .0005), g + 1, .4, 256), 0, .6)); fil_ = bruit(a, 1800 * h, 1.4, np.linspace(0, 1, 60) ** 1.5, g + 2, .3, 256)
    return bords(pose(d + .1, (penche(pan(aller, 0), np.linspace(p, q, len(aller))), 0, .55), (penche(fil_, np.linspace(p, q, len(fil_))), 0, .5), (penche(colle, q), a, 1.1), (penche(pan(retour, 0), np.linspace(q, p, len(retour))), a + .02, .33)), .001, .04), a
@son('glou', 0.3, 0.10, 0.06)
def glou(h, d, o, g, p, q):
    """Il avale tout rond."""
    L = .15; u = t_(L) / L; x = sin_(h * (420 * np.exp(-u * 2.6) + 90 + 240 * u ** 6)) * np.sin(np.pi * u) ** .6; return bords(pose(d, (sature(x, 1.8), 0, 1), (bulles(.12, np.array([.3, 1, .2]), g, 240, 900), .03, .8)), .002, .03), 0.02
@son('code', 1.1, 0.0, 0.16)
def code(h, d, o, g, p, q):
    """Tout devient du code : une averse de petits signes, et le ronron d'une machine."""
    r = alea(g); n = ech(d); y = np.zeros((n + 9600, 2)); gam = np.array([0, 3, 5, 7, 10]); k = int(d * o.get('dens', 62))
    for i in range(k):
        t0 = d * (i / k) ** .9; f = 880 * h * 2 ** ((r.choice(gam) + 12 * r.integers(0, 3) - 5 * (t0 / d)) / 12); L = r.uniform(.018, .05); t = t_(L); x = (np.sign(np.sin(2 * np.pi * f * t)) * .35 + np.sin(2 * np.pi * f * t)) * np.minimum(1, t / .001) * np.exp(-t / (L * .4)); j = ech(t0); y[j:j + len(x)] += pan(x, r.uniform(-.9, .9)) * r.uniform(.25, 1)
    y = y[:n]; t = t_(d); e = np.interp(t, [0, .12, d - .05, d], [0, 1, 1, 0]); ronron = np.sign(np.sin(2 * np.pi * 55 * t)) * .16 + np.sign(np.sin(2 * np.pi * 110.4 * t)) * .10; y += pan(pb(ronron, 900) * e, 0) + .22 * bruit(d, np.linspace(5200, 1500, 90) * h, 1.1, np.interp(np.linspace(0, 1, 90), [0, .1, 1], [.3, 1, .5]), g + 3, .1, 512); return bords(y, .002, .03), 0.0
@son('jet', 1.6, 0.0, 0.14)
def jet(h, d, o, g, p, q):
    """Un jet privé au ras des palmiers : sa turbine baisse de ton en nous doublant (c'est le temps écrit)."""
    k = 300; u = np.linspace(0, 1, k); x = (u - .5) * 5.5; dist = np.sqrt(x ** 2 + .35); a = (dist.min() / dist) ** 1.5; dop = 1 - .22 * x / dist; y = bruit(d, 900 * h * dop, 1.9, a, g, .5, 512) + .7 * bruit(d, 240 * h * dop, 1.4, a, g + 1, .7, 1024) + .3 * bruit(d, 5200 * h * dop, 1.0, a ** 1.6, g + 2, .2, 256); n = len(y); w = np.linspace(0, 1, n); ff = np.interp(w, u, dop) * 2350 * h; si = (sin_(ff) * .5 + sin_(ff * 1.507) * .25 + sin_(ff * .251) * .5) * np.interp(w, u, a ** 1.2) * .16; return bords(penche(y + pan(si, 0), np.interp(w, [0, .5, 1], [p, (p + q) / 2, q])), .05, .1), .5 * d
@son('moteur', 0.2, 0.08, 0.0)
def moteur(h, d, o, g, p, q):
    """Une caméra de surveillance tourne la tête."""
    t = t_(d); u = t / d; f = 310 * h * np.interp(u, [0, .15, .85, 1], [.6, 1, 1.04, .7]); x = pb((np.sign(sin_(f)) * .4 + sin_(f * 3.01) * .5 + sin_(f * 7.02) * .25) * np.interp(u, [0, .08, .9, 1], [0, 1, .9, 0]), 4200); return bords(pose(d + .05, (x, 0, .8), (modes(.04, np.array([1500, 2900, 4600]) * h, [.006, .004, .003], [1, .7, .5], g), d * .95, .8)), .001, .01), 0.0
@son('radio', 0.55, 0.0, 0.05)
def radio(h, d, o, g, p, q):
    """Le bip de la Lune, dans le souffle d'une radio."""
    t = t_(d); x = np.sin(2 * np.pi * 2525 * h * t) * ((t > .04) & (t < .29)); return bords(bande(pan(pb(x, 5000, 1) * .8, 0) + .30 * bruit(d, 1700, 1.3, np.interp(np.linspace(0, 1, 40), [0, .05, .8, 1], [0, 1, .8, 0]), g, .6, 512), 350, 3400), .003, .03), .04
@son('roucoule', 0.42, 0.05, 0.05)
def roucoule(h, d, o, g, p, q):
    """Un pigeon, mais avec des piles."""
    t = t_(d); u = t / d; f = np.round(430 * h * (1 + .10 * np.sin(2 * np.pi * 2 * u)) / 40) * 40; x = (sin_(f) + .3 * np.sign(sin_(f * 2))) * (.6 + .4 * np.sign(np.sin(2 * np.pi * 24 * t))) * np.interp(u, [0, .1, .45, .5, .6, .95, 1], [0, 1, .8, .1, 1, .6, 0]); return bords(pan(pb(x, 3000), 0), .004, .02), 0.0

# ====================================================================================================== la musique remontée
# [début, fin] dans le film ; début dans le morceau B (temps) ; retard propre à ce passage (ms, mesuré : le fichier sort d'un MP3 et joue
# 22 à 33 ms après sa grille) ; niveau (dB). Les raccords :
#   6    l'œil choisit : deux temps de boîte à musique sautés, sous le choc
#   18   le Rat entre : la fête repart de son premier temps (les quatre temps de la table et du jeu l'ont déjà ouverte une fois)
#   74   retour de 28 temps en arrière : la fête repasse pour les gags, et son sommet (72 à 80 du morceau) tombe juste avant la gueule noire
#   182  retour de 4 temps en arrière : l'apogée de B s'arrête 4 temps trop tôt pour le film
#   210  le titre : la boîte à musique du début revient, seule
MONTAGE = [(0, 6, 0, 32.5, 4.5), (6, 14, 8, 32.5, 4.5), (14, 18, 16, 21.5, -0.6), (18, 74, 16, 21.5, -0.6), (74, 110, 44, 21.5, -0.6), (110, 142, 80, 28.5, 2.0), (142, 150, 112, 24.0, 0.0),
           (150, 166, 144, 28.5, 2.5), (166, 182, 160, 26.0, -0.4), (182, 198, 172, 25.5, -0.2), (198, 206, 192, 28.0, 4.5), (206, 210, 200, 24.5, 0.0), (210, 222, 0, 32.5, 6.0)]
def musique():
    x, sr = sf.read(MUSIQUE + 'b.wav', dtype='float64', always_2d=True); x = signal.resample_poly(x, 160, 147, axis=0); x = np.concatenate([x, np.zeros((SR * 4, 2))])
    m = (x[:, :1] + x[:, 1:]) / 2; c = (x[:, :1] - x[:, 1:]) / 2; c = signal.sosfiltfilt(_sos('high', 95, 2), c, axis=0); x = np.concatenate([m + c, m - c], 1)      # sous 95 Hz, tout au centre
    y = np.zeros((N + SR, 2)); f = ech(0.008)
    for a, b, src, ret, g in MONTAGE:
        i, j = ech(s_(a)), ech(s_(b)); k = ech(s_(src) + ret / 1000); av = f if a else 0; seg = np.array(x[k - av:k + j - i]) * db(g)                                  # chaque passage entre 8 ms avant son temps
        w = 0.5 - 0.5 * np.cos(np.pi * np.arange(f) / f); seg[:f] *= w[:, None]; seg[-f:] *= w[::-1, None]; y[i - av:j] += seg
    return y[:N]

# ====================================================================================================== les sons du jeu, posés d'après carte.json
# Volume (dB) de chaque bruitage du jeu dans le trailer ; absent = on ne le joue pas (interface).
JEU = {'gros_coup': 3.0, 'coup_de_grace': 1.0, 'carnage': 1.0, 'mort_ange': -1.5, 'enchainement': 1.0, 'palier': -2.0, 'coup_1': -1.5, 'coup_2': -1.5, 'coup_3': -1.5, 'coup_ange': -2.0, 'carte_jouee': -8.0,
       'armure': -9.0, 'or': -5.0, 'marteau': -1.0, 'amelioration': -7.0, 'manchot_piece': -5.0, 'manchot_arret': -2.0, 'manchot_cagnotte': 5.0, 'manchot_lezard': 0.0, 'mini_projecteur': -1.0,
       'mini_cactus': -2.0, 'mini_photo': 1.0, 'mini_foule_oh': -4.0, 'mini_mue': -4.0, 'mini_pas': -5.0, 'splash': -2.0, 'possession': -6.0, 'morsure': 1.0, 'accuse': 0.0, 'vote': -4.0, 'vote_resultat': -4.0,
       'toc': -8.0, 'plume': -12.0, 'rempart': -6.0, 'ange_elan': -7.0, 'onglet': -3.0, 'clic': -9.0, 'malus': -10.0, 'carte_defausse': -14.0, 'bonus': -13.0, 'presage': -13.0, 'feuilles': -10.0,
       'mini_tricycle_pedale': -11.0, 'mini_tricycle_parquet': -8.0, 'mini_tricycle_soupe': -4.0, 'mini_tricycle_virage': -2.0, 'mini_tricycle_jumelles': 1.0, 'mini_tricycle_couverts': -2.0, 'mini_tricycle_change': -6.0}
ATTAQUE = {'coup_de_grace': 0.080, 'carnage': 0.080, 'accuse': 0.027, 'carte_jouee': 0.090}                                          # ces fichiers commencent avant leur coup (accuse : le bulletin ne se pose que 0,13 s après le clic)
CIBLES = {'rat2': (0.02, 0.32, 0.60), 'serpent2': (0.02, 0.32, 0.60), 'crapaud2': (0.05, 0.35, 0.60), 'hibou2': (0.22, 0.50), 'jardin': (0.10, 0.45), 'crimea': (-0.6, -0.2, 0.2, 0.6), 'fin2': (0.30, 0.45), 'fin3': (0.30, 0.45), 'duel2': (0.35, 0.15), 'seraphin': (0.22, 0.50), 'lune': (0.45, 0.70), 'justice': (0.20, 0.45), 'fin': (0.30, 0.45), 'duel': (0.35, 0.15)}
def sons_du_jeu():
    """(temps du film, son, volume dB, hauteur, panoramique, prise, fin du plan). La cinquième colonne des listes est un RETARD en secondes (Sfx.Play : volume, pitch, delay)."""
    carte = json.load(open(CARTE)); out = []; seg = []; avant = '@'
    for i, v in enumerate(carte):
        prise, im = (v.rsplit(':', 1) if v else (None, None)); im = float(im) if im else None
        if prise != avant or (prise and im < seg[-1][2][-1] - 0.5): seg.append((i, prise, []))
        seg[-1][2].append(im); avant = prise
    for debut, prise, ims in seg:
        f = PRISES + str(prise) + '/sons_images.tsv'
        if not prise or not os.path.exists(f): continue
        tour, vus = 0, {}
        for l in sorted((l.rstrip('\n').split('\t') for l in open(f)), key=lambda c: float(c[0]) + float(c[4]) * 60):
            nom, im = l[1], float(l[0]) + float(l[4]) * 60
            if l[5] != 'coup' or nom not in JEU or im < ims[0] - 3: continue
            k = next((j for j, n in enumerate(ims) if n >= im - 1e-6), None)
            if k is None: continue
            T = (debut + k) / 25; pn = -0.25 if nom in ('carte_jouee', 'enchainement', 'palier', 'armure') else 0.0
            if nom.startswith('coup_') or nom in ('gros_coup', 'mort_ange'): c = CIBLES.get(prise, (0.0,)); pn = c[tour % len(c)]; tour += nom.startswith('coup_') or nom == 'gros_coup'
            if T - vus.get(nom, -9) < 0.12: continue
            vus[nom] = T; h = float(l[3]); out.append((T, nom, JEU[nom] + 20 * np.log10(max(float(l[2]), 0.05) / 0.36) * 0.4, h, pn, prise, (debut + len(ims)) / 25))
    return out

# ====================================================================================================== lecture des événements
class Ev: pass
def lire():
    L = []
    for no, l in enumerate(open(os.path.join(ICI, 'evenements.tsv'), encoding='utf-8')):
        l = l.rstrip('\n')
        if not l.strip() or l.startswith('#') or l.startswith('temps\t'): continue
        c = (l.split('\t') + [''] * 8)[:8]; e = Ev(); e.no = no; e.t = float(c[0]); e.type = c[1].strip(); e.force = float(c[2] or 0); pq = (c[3] or '0').split('>'); e.p, e.q = float(pq[0]), float(pq[-1]); e.h = 2 ** (float(c[4] or 0) / 12); e.d = float(c[5] or 0) * TEMPS; e.o = {}; e.quoi = c[7]
        for kv in filter(None, (x.strip() for x in c[6].split(';'))):
            k, _, v = kv.partition('=')
            try: e.o[k] = float(v) if v else 1.0
            except ValueError: e.o[k] = v
        L.append(e)
    return sorted(L, key=lambda e: e.t)

def ri(t60, retard, graine, bas=120, premiers=()):
    """Une salle : bruit qui s'éteint, plus vite dans l'aigu ; quelques premiers rebonds ; énergie 1."""
    r = alea(graine); n = ech(max(t60) * 1.05); y = np.zeros((n, 2)); t = np.arange(n) / SR; x = r.normal(size=(n, 2)); lim = (bas, 400, 1200, 3600, 9000)
    for i, T in enumerate(t60): y += (pb(ph(x, lim[i], 2), lim[i + 1], 2) if i < 4 else ph(x, 9000, 2) * 0.3) * np.exp(-6.9 * t / T)[:, None] * (1, .9, .75, .55, .4)[i]
    y[:ech(.004)] *= np.linspace(0, 1, ech(.004))[:, None]; y /= np.sqrt((y ** 2).sum(0)); z = np.zeros((n + ech(retard), 2)); z[ech(retard):] = y
    for dt, gd, gg in premiers: z[ech(dt)] += (gg, gd)
    return z / np.sqrt((z ** 2).sum(0))

# ====================================================================================================== le moteur
# Le film est coupé en époques : dans chacune, sons et réverbération s'arrêtent net à la fin. Les trous entre deux époques sont les silences voulus.
EPOQUES = [(0, 13.80), (14, 109.86), (110, 131.66), (132.28, 141.87), (142, 165.87), (166, 198), (198, 205.95), (206, 222)]
DEJA_PLACES = ('souffle', 'volets', 'glisse', 'siffle', 'crayon', 'pas', 'langue', 'jet')            # ces sons se déplacent eux-mêmes
BAISSE = {'jeu:gros_coup': 2.5, 'porte': 0.8, 'langue': 0.8, 'jeu:mini_bois_bouh': 2.0, 'jeu:coup_de_grace': 3.0, 'jeu:carnage': 1.5, 'jeu:manchot_cagnotte': 2.0, 'jeu:marteau': 2.0, 'tampon': 2.0, 'lame': 1.5, 'claque': 2.0, 'enclume': 3.0}      # dB retirés à la musique autour du coup, sauf « baisse= »
RETARD_MOT = 14.0                                                            # ms : un mot écrit au temps t n'apparaît qu'à l'image suivante (17 ms) et touche la page une image plus tard
def joue(typ, force, p, q, h, d, o, graine):
    """Fabrique un son, à sa place et à sa sonie. Rend (signal, instant de l'attaque en s, envoi pièce, envoi salle)."""
    if typ.startswith('jeu:'):
        nom = typ[4:]; y = pan(du_jeu(nom, h, o.get('debut', 0), d or None), 0.0); att = 0.0 if o.get('debut') else ATTAQUE.get(nom, 0.0) / h; pi, sa = 0.10, 0.05
    else:
        f, d0, pi, sa = SYN[typ]; d = d or d0; y, att = f(h, d, o, graine, p, q)
        if o.get('envers'): y = y[::-1]; att = len(y) / SR
        elif o.get('fin') and typ != 'oeil_ferme': att = d
    if typ not in DEJA_PLACES and (p or q): y = penche(y, p if p == q else np.linspace(p, q, len(y)))
    if 'pb' in o: y = pb(y, o['pb'], 2)
    if 'ph' in o: y = ph(y, o['ph'], 2)
    return y * db(REF + VOLUME_BRUITAGES + force - sonie_max(y)), att, o.get('piece', pi), o.get('salle', sa)

def bruitages(journal=None):
    """Toutes les couches sauf la musique. Rend le bus stéréo et la liste des baisses de musique [(échantillon, dB)]."""
    petite = ri((.55, .50, .42, .30, .18), .005, 1, 160, ((.009, .35, .10), (.014, .12, .32), (.021, .22, .20))); grande = ri((2.9, 2.6, 2.1, 1.3, .7), .024, 2, 110, ((.031, .20, .10), (.043, .10, .22)))
    file = []; baisses = []
    for e in lire(): file.append((e.t, e.type, e.force, e.p, e.q, e.h, e.d, e.o, 'dessin'))
    for t, nom, force, h, p, prise, fin in sons_du_jeu(): file.append((t, 'jeu:' + nom, force, p, p, h, s_(fin - t + .25), {}, prise))
    y = np.zeros((N, 2), F)
    for a, b in EPOQUES:
        i0, i1 = ech(s_(a)), min(N, ech(s_(b))); suite = next((ech(s_(x)) for x, _ in EPOQUES if x > a), N); sec, ep, es = (np.zeros((i1 - i0, 2)) for _ in range(3))
        for t, typ, force, p, q, h, d, o, d_ou in file:
            at = ech(s_(t)); avant = o.get('sec')                                              # sec=1 : le son finit avec l'époque, même s'il tombe pile sur la suivante
            if not (i0 <= at < suite or (avant and at == suite)) or (avant and at == i0): continue
            x, att, pi, sa = joue(typ, force, p, q, h, d, o, int(t * 1000) + 31 * sum(map(ord, typ))); dt = o.get('dt', RETARD_MOT if typ == 'tampon' and t != a else 0.0); k = at + ech(dt / 1000 - att) - i0
            if k < 0: x = np.array(x[-k:]); m = min(len(x), 96); x[:m] *= np.linspace(0, 1, m)[:, None]; k = 0
            m = min(len(x), i1 - i0 - k)
            if m <= 0: continue
            x = x[:m]; sec[k:k + m] += x
            if pi: ep[k:k + m] += x * pi
            if sa: es[k:k + m] += x * sa
            bz = o.get('baisse', BAISSE.get(typ, 0.0))
            if bz: baisses.append((at + ech(dt / 1000), bz, t % 1 == 0))
            if journal is not None: journal.append((t, typ, force, d_ou, at + ech(dt / 1000)))
        for envoi, salle in ((ep, petite), (es, grande)): sec += signal.oaconvolve(envoi, salle, axes=0)[:len(sec)]
        m = ech(.006 if i1 < N else .35); sec[-m:] *= (0.5 + 0.5 * np.cos(np.pi * np.arange(m) / m))[:, None]; y[i0:i1] += sec
    return y, baisses

# ------------------------------------------------------------------------------------------------ la bande du film elle-même, retournée ou ralentie
VUES = [143.2, 139.5, 135.8, 130, 124.2, 116.9, 107.4, 97.4, 92.9, 87.1, 71.6, 66.6, 48.4, 39.4, 31.6, 24, 6.3]            # les images qui défilent au temps 150 (actes3.js)
def rembobine(film):
    """150 à 151,9 : on rembobine. Dix-sept bouts du vrai son du film, à l'envers et accélérés, passent avec leur image ; le moteur s'emballe, siffle, freine ; la bande claque."""
    f = np.linspace(0, 47.5, 3000); u = np.clip((f - 6) / 40, 0, 1); pos = (len(VUES) - 1) * (np.where(f < 6, .006 * f / 6, .006 + .994 * np.where(u < .5, 4 * u ** 3, 1 - (2 - 2 * u) ** 3 / 2))); sec = f / 60; v = np.maximum(np.gradient(pos, sec), 0); vit = v / v.max(); L = 47.5 / 60; y = np.zeros((ech(L + .25), 2)); r = alea(120)
    for i, b in enumerate(VUES):
        t0, t1 = (np.interp(x, pos, sec) if x > 0 else 0.0 for x in (i - .5, i + .5)); t1 = L if i == len(VUES) - 1 else t1; d = t1 - t0; w = 1.25 + 2.4 * np.interp((t0 + t1) / 2, sec, vit); n = ech(d + .008); k = ech(s_(b)); src = np.array(film[k - ech(.02):k + int(n * w) + 200])[::-1]; x = deforme(src, np.full(n + 8, w))[:n]; x = x / (np.sqrt((x ** 2).mean()) + 1e-6) * .16
        j = ech(t0); x = bords(x, .004, .008); y[j:j + len(x)] += np.tanh(x * 1.4)[:len(y) - j]; clac = pan(modes(.05, np.array([1500, 2700, 4300]) * r.uniform(.9, 1.1), [.007, .005, .003], [1, .8, .5], i), .5 * (-1) ** i) * (.35 + .3 * (1 - np.interp(t0, sec, vit))); m = min(len(clac), len(y) - j); y[j:j + m] += clac[:m]
    n = ech(L); vv = np.interp(np.arange(n) / SR, sec, vit); m1 = bruit(L, 500 + 5200 * vit[::20], 1.0, .02 + .13 * vit[::20], 121, .3, 256)[:n]; si = sin_(180 + 2300 * vv ** .8 * (1 + .02 * lisse_alea(n, 30, r))) * vv ** 1.3 * .05 + sin_(95 + 540 * vv) * (.03 + .06 * vv); y[:n] += m1[:n] + pan(si, 0)
    stop = pose(.24, (sature(sin_(75 + 160 * np.exp(-t_(.2) / .02)) * chute(.2, .05), 2), 0, .5), (modes(.2, [420, 980, 1900], [.03, .02, .01], [1, .7, .5], 9), 0, .45)); j = ech(46 / 60); m = min(len(stop), len(y) - j); y[j:j + m] += stop[:m]; return bords(y, .002, .05)
def ralenti(bus, a, b, vitesse, coupure=3200):
    """Un moment du film réentendu au ralenti : même son, plus lent donc plus grave."""
    x = np.array(bus[ech(s_(a)):ech(s_(b))], dtype=np.float64); n = int(len(x) / vitesse); return bords(pb(deforme(x, np.full(n, vitesse)), coupure, 2), .03, .12)

# ------------------------------------------------------------------------------------------------ la musique : niveaux, eau, silences
# (temps, dB) : la main sur le bouton de la musique, en plus des niveaux du montage. 93 à 94 : le Crapaud voit le code, la musique passe dans la machine. 97 à 98 : l'enveloppe, plus un bruit.
# 198 : une seconde de vide, le tic-tac n'arrive qu'à 199. 210 : la boîte à musique revient sous le titre.
NIVEAUX = [(0, 0), (13.9, 0), (13.95, 1.0), (17.9, 1.0), (18, 2.6), (26, 2.6), (34, 2.2), (36, 1.5), (46, 1.5), (50, 0), (92.86, 0), (93.15, -4), (93.94, -4), (93.95, 0), (96.93, 0), (96.96, -80), (97.955, -80), (97.96, 0), (110, 0), (118, 1), (121, 3), (131.4, 3), (131.66, -80), (133.98, -80), (133.99, 0),
           (182.1, 0), (182.5, -8), (185.0, -8), (185.87, 0), (197.99, 0), (198, -80), (198.96, -80), (198.965, 0), (204, 0), (205.4, -3), (205.95, -4), (205.96, 1.5), (209.9, 1.5), (210, 0), (220.6, 0), (222, -12)]
NIVEAUX_BRUITAGES = [(0, 0), (17.9, 0), (18.1, -1.2), (26, -1.2), (33.5, -0.8), (34, 0), (222, 0)]                                                   # les deux premiers portraits : la musique y est plus douce, les bruitages lui laissent la place
EAUX = [[(92.8, 19000), (92.88, 19000), (93.25, 520), (93.8, 620), (93.95, 6000), (94, 19000), (94.1, 19000)],                                         # passe-bas : dans la machine
        [(181.9, 19000), (182.12, 19000), (182.42, 420), (184.4, 300), (185.4, 700), (185.87, 5200), (186, 19000), (186.2, 19000)]]                     # passe-bas : sous l'eau quand l'œil s'ouvre
def musique_mixee(baisses):
    y = musique(); t = np.arange(N) / SR / TEMPS; g = np.interp(t, *zip(*NIVEAUX)); red = np.zeros(N); red_g = np.zeros(N)
    for eau in EAUX: a, b = ech(s_(eau[0][0])), ech(s_(eau[-1][0])); y[a:b] = filtre_mobile(y[a:b], np.exp(np.interp(t[a:b], [p[0] for p in eau], np.log([p[1] for p in eau]))))
    n2 = ech(.9)                                                                                                                            # un trou juste avant le coup (l'oreille l'entend mieux), puis la musique remonte
    for k, x, sur_temps in baisses:
        n0, n1 = ech(.018 + .011 * x), ech(.02 if sur_temps else .06); r0 = ech(.012); forme = np.concatenate([(0.5 - 0.5 * np.cos(np.pi * np.arange(r0) / r0)) * 1.4, np.full(n0 - r0, 1.4), np.ones(n1) * (.6 if sur_temps else 1), (.6 if sur_temps else 1) * np.exp(-np.arange(n2) / SR / .16)]); i = max(0, k - n0); j = min(N, k - n0 + len(forme)); red[i:j] = np.maximum(red[i:j], x * forme[i - (k - n0):j - (k - n0)])
        if x >= 3: f2 = np.exp(-np.maximum(0, np.arange(ech(1.4)) / SR - .10) / .28); m = min(len(f2), N - k); red_g[k:k + m] = np.maximum(red_g[k:k + m], min(11, 2.8 * x) * f2[:m])                    # les gros chocs prennent la place des graves de la musique, le temps de sonner
    red = pb(red, 180, 1); red_g = pb(red_g, 90, 1); graves = signal.sosfiltfilt(_sos('low', 125, 2), y, axis=0); y = y - graves + graves * db(-red_g)[:, None]
    y *= db(g - red)[:, None]; porte = np.zeros(N); fo = ech(.006)
    for a, b in EPOQUES:                                                                                                                    # les silences voulus, aux mêmes endroits que les bruitages
        i, j = ech(s_(a)), min(N, ech(s_(b))); i2 = max(0, i - 24); porte[i2:j] = 1; porte[i2:i] = np.linspace(0, 1, i - i2) if i > i2 else 1; porte[max(i, j - fo):j] = 0.5 + 0.5 * np.cos(np.pi * np.arange(min(fo, j - i)) / fo)
    return y * porte[:, None]

def arrondit(y, seuil=.42, plafond=.92):
    """Arrondit les crêtes des plus gros chocs (saturation douce, à deux fois la fréquence) : ils frappent aussi fort et prennent moins de place."""
    a = np.abs(y).max(1); fort = maximum_filter1d(a, 4800) > seuil; out = np.array(y); d = np.diff(np.concatenate([[0], fort.astype(np.int8), [0]]))
    for i, j in zip(np.flatnonzero(d == 1), np.flatnonzero(d == -1)):
        u = signal.resample_poly(y[i:j], 2, 1, axis=0); m = np.abs(u); u = np.where(m > seuil, np.sign(u) * (seuil + (plafond - seuil) * np.tanh((m - seuil) / (plafond - seuil))), u); v = signal.resample_poly(u, 1, 2, axis=0)[:j - i]; k = min(480, (j - i) // 2); w = np.ones(j - i); w[:k] = np.linspace(0, 1, k); w[-k:] = np.linspace(1, 0, k); out[i:j] = y[i:j] * (1 - w[:, None]) + v * w[:, None]
    return out

# ------------------------------------------------------------------------------------------------ la sortie : -14 LUFS, crêtes sous le plafond
CIBLE, PLAFOND = -14.0, -1.8                                                 # LUFS intégrés ; dBTP (marge sous -1 : l’encodage AAC fait remonter les crêtes de 0,5 à 1,7 dB selon le débit)
def limiteur(y, gain_db):
    """Gain de sortie + limiteur qui voit venir les crêtes (entre échantillons compris). Rend une courbe de gain unique : appliquée aux deux pistes, leur somme reste le mixage."""
    P = 16; m = N // P; pk = limiteur.crete if limiteur.crete is not None else np.zeros(m)
    if limiteur.crete is None:
        for i in range(0, N, 480000): a, b = max(0, i - 256), min(N, i + 480256); u = np.abs(signal.resample_poly(y[a:b], 4, 1, axis=0)).max(1); u = u[(i - a) * 4:(i - a) * 4 + min(480000, N - i) * 4].reshape(-1, P * 4).max(1); pk[i // P:i // P + len(u)] = u
        limiteur.crete = pk
    trop = np.maximum(0.0, 20 * np.log10(pk + 1e-9) + gain_db - PLAFOND + .05); trop = maximum_filter1d(trop, 15); r = np.empty(m); v = 0.0; k = np.exp(-P / SR / .075)
    for i, x in enumerate(trop.tolist()): v = x if x > v * k else v * k; r[i] = v                                                               # remontée douce, 75 ms
    r = uniform_filter1d(r, 13); return db(gain_db - np.interp(np.arange(N), np.arange(m) * P + P / 2, r)), r
limiteur.crete = None
def ecrit(nom, y):
    """24 bits, avec un souffle de dither triangulaire."""
    r = np.random.default_rng(1); q = 2.0 ** -23; z = y + (r.random(y.shape, F) - r.random(y.shape, F)) * q; sf.write(os.path.join(ICI, nom), np.clip(z, -1, 1 - q), SR, subtype='PCM_24')

def fabrique():
    T0 = time.time(); dit = lambda s: print(f'{time.time() - T0:5.1f} s  {s}', flush=True); journal = []; bru, baisses = bruitages(journal); dit(f'{len(journal)} bruitages posés'); mus = musique_mixee(baisses); dit('musique remontée')
    bru *= db(np.interp(np.arange(N) / SR / TEMPS, *zip(*NIVEAUX_BRUITAGES))).astype(F)[:, None]; film = mus + bru; w = lambda x, f: x * db(REF + VOLUME_BRUITAGES + f - sonie_max(x)); pet = ri((.5, .45, .38, .28, .18), .005, 3, 200)
    for x, t, f, sa in ((rembobine(film), 150, 4.0, .10), (ralenti(bru, 26.94, 28.0, .42), 156, -3.0, .30), (ralenti(bru, 92.82, 94.0, .42, 5000), 159.5, -5.0, .30)):
        x = w(x, f); x = np.concatenate([x, np.zeros((ech(.3), 2))]); x = x + signal.oaconvolve(x, pet, axes=0)[:len(x)] * sa; k = ech(s_(t)); m = min(len(x), ech(s_(165.87)) - k); bru[k:k + m] += x[:m].astype(F)
    bru = arrondit(ph(bru, 30, 2)); dit('bande retournée et ralentie, crêtes arrondies'); y = mus + bru; assert np.isfinite(y).all(), 'un son contient une valeur impossible'; limiteur.crete = None; g = CIBLE - sonie_integree(y)
    for _ in range(4):
        c, r = limiteur(y, g); e = CIBLE - sonie_integree(y * c[:, None]); g += e
        if abs(e) < .02: break
    z = y * c[:, None]; pv = 20 * np.log10(pic_vrai(z))
    if pv > PLAFOND + .3: c = c * db(PLAFOND - pv)
    limiteur.trace = r; dit(f'gain {g:+.1f} dB, limiteur : {r.max():.1f} dB au plus, {100 * (r > .5).mean():.0f} % du temps au-dessus de 0,5 dB'); a, b = (mus * c[:, None]).astype(F), (bru * c[:, None]).astype(F)
    for nom, x in (('musique.wav', a), ('bruitages.wav', b), ('trailer.wav', a + b)): ecrit(nom, x)
    dit(f'sonie {sonie_integree(a + b):.2f} LUFS, crête {pv:.2f} dBTP ; fichiers écrits'); return a, b, journal, r

# ------------------------------------------------------------------------------------------------ les mesures (personne n'écoute : on vérifie)
SECTIONS = [(0, 6, "le noir, l'œil"), (6, 13.8, 'le bonneteau'), (14, 16, 'la lumière'), (16, 18, 'le jeu'), (18, 26, 'le Rat'), (26, 34, 'le Crapaud'), (34, 42, 'le Hibou'), (42, 50, 'le Serpent'), (50, 58, 'les combats'), (58, 68, 'le deck'), (68, 85, 'les mini-jeux'), (85, 90, 'les Backrooms'),
            (90, 92.8, 'les pilules'), (93.1, 94, 'le code'), (94, 96.9, "l'île"), (97.2, 97.9, "l'enveloppe"), (98, 103, 'les complots'), (103, 106, 'la soucoupe'), (106, 109.8, 'la main de Dieu'), (110, 115, 'la gueule noire'), (115, 118, 'la marque'), (118, 122, 'le sabotage'), (122, 126, 'le Serpent tombe'),
            (126, 131.6, 'le duel'), (131.66, 132.28, 'silence'), (132.28, 134, '...WHAT?'), (134, 141.8, 'le tribunal'), (142, 144, 'INNOCENT'), (144, 148, 'le malaise'), (148, 150, 'ALORS QUI ?'), (150, 152.5, 'on rembobine'), (152.5, 163, 'les trois indices'), (163, 165.8, 'SURPRISE'), (166, 182, "l'apogée"),
            (182.4, 185, "l'œil de Melchisédech"), (186, 196, 'trois contre un'), (196, 198, 'le coup final'), (198, 198.9, 'silence'), (199, 202, 'le tic-tac'), (202, 205.9, 'toi'), (206, 208, 'le titre'), (208, 213, 'les héros'), (213, 215, 'la date'), (215, 222, "l'appel")]
def mesure(mus, bru):
    """Écrit mesures.txt : sonie de chaque passage, calage de la musique sur les temps, calage de chaque bruitage dans le fichier final."""
    y = mus + bru; L = [f'Sonie intégrée {sonie_integree(y):.2f} LUFS ; crête vraie {20 * np.log10(pic_vrai(y)):.2f} dBTP ; {len(y)} échantillons ; en mono, la sonie perd {sonie_integree(y) - sonie_integree(np.repeat(y.mean(1)[:, None], 2, 1)):.1f} dB', '', 'temps du film    total  musique  bruitages (LUFS)']
    cu = [np.concatenate([[0], np.cumsum((pondere(x.astype(np.float64)) ** 2).sum(1))]) for x in (y, mus, bru)]
    for a, b, nom in SECTIONS: i, j = ech(s_(a)), min(N, ech(s_(b))); L.append(f'{a:6g} - {b:<6g}' + ' '.join(f'{-0.691 + 10 * np.log10((c[j] - c[i]) / (j - i) + 1e-10):8.1f}' for c in cu) + f'   {nom}')
    e = (ph(mus.astype(np.float64), 40, 2) ** 2).sum(1); e = e[:N // 24 * 24].reshape(-1, 24).mean(1); d = 10 * np.log10(np.convolve(e, np.ones(6) / 6, 'same') + 1e-8); nov = np.zeros(len(d)); nov[4:-4] = np.clip(d[8:] - d[:-8], 0, 12); L += ['', 'écart de la musique avec la grille des temps (ms) :']
    for a, b in ((1, 6), (7, 14), (15, 18), (19, 50), (50, 74), (75, 92), (98, 110), (111, 131), (134, 142), (150, 166), (167, 182), (186, 198), (199, 205), (211, 221)): p = np.convolve(sum(nov[int(round(s_(t) * 2000)) - 80:int(round(s_(t) * 2000)) + 81] for t in range(a, b)), np.ones(3) / 3, 'same'); L.append(f'   temps {a} à {b} : {(np.argmax(p) - 80) / 2:+.1f}')
    b = ph(bru.mean(1).astype(np.float64), 300, 2); W = 960; R = []; mous = ('bourdon', 'vent', 'haleine', 'projo', 'choeur', 'souffle', 'aspire', 'montee', 'tinte', 'etincelle', 'braam', 'hulule', 'crayon', 'jet', 'code', 'moteur', 'roucoule', 'glou')          # sons sans attaque, ou notes tenues : le calcul n'y voit rien
    for t, typ, force, p, q, h, du, o, _ in [(v.t, v.type, v.force, v.p, v.q, v.h, v.d, v.o, 0) for v in lire()] + [(t, 'jeu:' + n, f, p, p, h, s_(fin - t + .25), {}, 0) for t, n, f, h, p, _, fin in sons_du_jeu()]:
        if typ in mous or o.get('fin') or o.get('envers'): continue
        x, att, _, _ = joue(typ, force, p, q, h, du, o, int(t * 1000) + 31 * sum(map(ord, typ))); at = ech(att); i0 = max(0, at - 240); z = ph(x.mean(1), 300, 2)[i0:at + 4800]; k = ech(s_(t) + (o.get('dt', RETARD_MOT if typ == 'tampon' and t not in [a for a, _ in EPOQUES] else 0)) / 1000) - (at - i0)
        if k < W or k + W + len(z) > N: continue
        v = b[k - W:k + W + len(z)]; c = signal.correlate(v, z, 'valid') / np.sqrt(np.convolve(v ** 2, np.ones(len(z)), 'valid').clip(1e-12) * (z ** 2).sum()); j = int(np.argmax(c)); R.append((t, typ, (j - W) / 48, c[j]))
    ok = [r for r in R if r[3] > .3]; loin = [r for r in ok if abs(r[2]) > 15]; L += ['', f'bruitages retrouvés dans le fichier final : {len(ok)} sur {len(R)} (les autres sont noyés dans leurs voisins) ; à moins de 2 ms du temps écrit : {sum(abs(r[2]) <= 2 for r in ok)} ; à plus de 15 ms : {len(loin)}'] + [f'   {r[0]:g} {r[1]} {r[2]:+.0f} ms' for r in loin]
    open(os.path.join(ICI, 'mesures.txt'), 'w', encoding='utf-8').write('\n'.join(L) + '\n'); print('\n'.join(L))

if __name__ == '__main__':
    a, b, journal, r = fabrique()
    if '--mesure' in sys.argv: mesure(a, b)

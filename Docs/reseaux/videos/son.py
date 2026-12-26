#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""La bande-son d'une vidéo : les sons écrits à la main dans le film, ceux que le jeu a joués pendant la prise, et la musique.

    python son.py <film> <en|fr>    écrit <SORTIE>/<film>.<langue>.wav (tout) et <film>.<langue>.bruitages.wav (sans la musique)

La palette (chocs, tampons, voix des héros…) est celle du trailer : TRAILER/son/mixe.py. « jeu:nom » : un bruitage du jeu.
Les musiques : « mus:b.wav » (MUSIQUE, ~/film/mus) ou « jeu:mini_bois » (Resources/Audio/Musique du jeu).
Niveau de sortie : -14 LUFS, crête vraie sous -1,5 dBTP, ce que TikTok, Reels et Shorts attendent."""
import os, sys, json, subprocess, tempfile
ICI = os.path.dirname(os.path.abspath(__file__)); TRAILER = os.environ['TRAILER']; UNITY = os.environ['UNITY']; os.environ.setdefault('DEPOT', os.path.abspath(UNITY + '/../../..')); sys.path.insert(0, TRAILER + '/son')
import numpy as np, soundfile as sf, mixe as M
from scipy import signal
from scipy.ndimage import minimum_filter1d, maximum_filter1d, uniform_filter1d
SR = M.SR; MUS = os.path.expanduser(os.environ.get('MUSIQUE') or '~/film/mus'); PRISES = os.path.expanduser(os.environ.get('PRISES') or '~/film/v'); SORTIE = os.environ.get('SORTIE') or os.path.join(tempfile.gettempdir(), 'videos')
s = lambda f: f / 60.0

def lit(nom):
    """Une musique, en 48 kHz stéréo."""
    genre, f = nom.split(':'); f = MUS + '/' + f if genre == 'mus' else next(UNITY + '/Resources/Audio/' + d + '/' + f + e for d in ('Musique', 'Ambiance') for e in ('.ogg', '.wav', '.mp3') if os.path.exists(UNITY + '/Resources/Audio/' + d + '/' + f + e))
    b = subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-'], capture_output=True, check=True).stdout; return np.frombuffer(b, np.float32).reshape(-1, 2).astype(np.float64)

def musique(segments, n, baisses):
    """segments : [fichier, début dans le morceau (s), image de début, image de fin, dB, fondu d'entrée (s), fondu de sortie (s)]. Chaque passage est mis à la même sonie, puis réglé."""
    y = np.zeros((n, 2)); cache = {}
    for f, src, a, b, g, e, r in segments:
        x = cache.setdefault(f, lit(f)); i, j = M.ech(s(a)), min(n, M.ech(s(b))); k = M.ech(src); z = np.array(x[k:k + j - i]); L = j - i
        if len(z) < L: z = np.concatenate([z] + [x] * (1 + (L - len(z)) // len(x)))[:L]
        z *= M.db(-17.5 + g - M.sonie_integree(z)) if L > SR // 2 else M.db(g); p, q = max(2, M.ech(max(e, 0.004))), max(2, M.ech(max(r, 0.004))); z[:p] *= (0.5 - 0.5 * np.cos(np.pi * np.arange(p) / p))[:, None]; z[-q:] *= (0.5 + 0.5 * np.cos(np.pi * np.arange(q) / q))[:, None]; y[i:j] += z
    red = np.zeros(n); suite = np.exp(-np.arange(M.ech(0.9)) / SR / 0.16)
    for k, x in baisses: a0 = M.ech(0.03); fo = np.concatenate([np.linspace(0, 1, a0), np.ones(M.ech(0.05)), suite]) * x; i = max(0, k - a0); j = min(n, k - a0 + len(fo)); red[i:j] = np.maximum(red[i:j], fo[i - (k - a0):j - (k - a0)])
    return y * M.db(-red)[:, None]

def du_jeu(passages):
    """Les bruits que le jeu a joués, à l'image près. passages : [prise, image du film, première image de la prise, dernière, vitesse, {son: dB ou None}, dB]"""
    out = []
    for prise, f0, n0, n1, v, regle, g in passages:
        p = PRISES + '/' + prise + '/sons_images.tsv'
        if not os.path.exists(p): print('! pas de sons pour', prise); continue
        vus = {}
        for l in open(p):
            c = l.rstrip('\n').split('\t'); nom = c[1]; im = float(c[0]) + float(c[4]) * 60
            if c[5] != 'coup' or im < n0 or im >= n1: continue
            d = regle.get(nom, regle.get('*', 0.0))
            if d is None: continue
            f = f0 + (im - n0) / v
            if f - vus.get(nom, -99) < 6: continue
            vus[nom] = f; force = max(-20.0, 20 * np.log10(max(float(c[2]), 0.02) / 0.5) * 0.6) + d + g; out.append([f, 'jeu:' + nom, force, 0, 12 * np.log2(max(0.25, float(c[3]))), 0, {}])
    return out

def bruitages(sons, n):
    petite = M.ri((.55, .50, .42, .30, .18), .005, 1, 160, ((.009, .35, .10), (.014, .12, .32), (.021, .22, .20))); grande = M.ri((2.9, 2.6, 2.1, 1.3, .7), .024, 2, 110, ((.031, .20, .10), (.043, .10, .22))); sec, ep, es = (np.zeros((n, 2)) for _ in range(3)); baisses = []
    for e in sons:
        f, typ, force, pano, demi, d, o = (list(e) + [0, 0, 0, {}][len(e) - 7:] if len(e) < 7 else e); p, q = pano if isinstance(pano, list) else (pano, pano); h = 2 ** (demi / 12); at = M.ech(s(f)); x, att, pi, sa = M.joue(typ, force, p, q, h, d or 0, dict(o), int(f * 10) + 31 * sum(map(ord, typ))); k = at - M.ech(att)
        if k < 0: x = np.array(x[-k:]); m = min(len(x), 96); x[:m] *= np.linspace(0, 1, m)[:, None]; k = 0
        m = min(len(x), n - k)
        if m <= 0: continue
        x = np.array(x[:m]); sec[k:k + m] += x; ep[k:k + m] += x * pi; es[k:k + m] += x * sa; b = o.get('baisse', M.BAISSE.get(typ, 0.0))
        if b: baisses.append((at, b))
    for envoi, salle in ((ep, petite), (es, grande)): sec += signal.oaconvolve(envoi, salle, axes=0)[:n]
    return M.ph(sec, 30, 2), baisses

def courbe_limite(y, plafond=-1.6):
    """Un limiteur qui voit venir les crêtes, entre échantillons compris."""
    P = 16; m = len(y) // P; pk = np.zeros(m)
    for i in range(0, m, 40000): a = max(0, i * P - 64); z = np.abs(signal.resample_poly(y[a:(i + 40000) * P + 64], 4, 1, axis=0)).max(1); z = z[(i * P - a) * 4:]; r = min(40000, m - i); z = z[:r * P * 4]; pk[i:i + r] = z.reshape(-1, P * 4).max(1) if len(z) == r * P * 4 else np.pad(z, (0, r * P * 4 - len(z))).reshape(-1, P * 4).max(1)
    g = np.minimum(1, M.db(plafond) / np.maximum(pk, 1e-9)); w = int(0.004 * SR / P); g = minimum_filter1d(g, 2 * w + 1); r = np.empty(m); z = 1.0; a = np.exp(-P / SR / 0.09)
    for i in range(m): z = min(g[i], 1 - (1 - z) * a); r[i] = z
    r = uniform_filter1d(r, w); return np.interp(np.arange(len(y)), np.arange(m) * P + P / 2, r)

def maitre(couches, cible=-14.0):
    y = sum(couches); g = cible - M.sonie_integree(y)
    for _ in range(4): c = courbe_limite(y * M.db(g)); g += cible - M.sonie_integree(y * (M.db(g) * c)[:, None])
    c = courbe_limite(y * M.db(g)) * M.db(g); return [x * c[:, None] for x in couches], g

def main(film, langue):
    env = dict(os.environ, LANGUE=langue); q = json.loads(subprocess.run(['node', ICI + '/atelier.js', 'sons', film], capture_output=True, text=True, check=True, env=env).stdout); n = M.ech(s(q['images'])); bru, baisses = bruitages(q['sons'] + du_jeu(q['jeu']), n); mus = musique(q['musique'], n, baisses); os.makedirs(SORTIE, exist_ok=True)
    fin = M.ech(0.02); bord = np.ones(n); bord[-fin:] = np.linspace(1, 0, fin); bru *= bord[:, None]; mus *= bord[:, None]
    for nom, couches in ((film + '.' + langue + '.wav', [mus, bru]), (film + '.' + langue + '.bruitages.wav', [bru])):
        z, g = maitre(couches, -14.0 if len(couches) == 2 else -17.0); y = sum(z); sf.write(os.path.join(SORTIE, nom), y, SR, subtype='PCM_24'); print(f'{nom} : {len(y) / SR:.2f} s, {M.sonie_integree(y):.1f} LUFS, crête {20 * np.log10(M.pic_vrai(y)):.1f} dBTP, gain {g:+.1f} dB')
if __name__ == '__main__': main(sys.argv[1], sys.argv[2])

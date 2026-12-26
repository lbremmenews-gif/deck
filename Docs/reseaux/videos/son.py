#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""La bande-son d'une vidéo : les sons écrits à la main dans le film, ceux que le jeu a joués pendant la prise, la musique, et les voix des shorts racontés.

    python son.py <film> <en|fr>    écrit <SORTIE>/<film>.<langue>.wav (tout) et <film>.<langue>.bruitages.wav (sans la musique)

La palette (chocs, tampons, voix des héros…) est celle du trailer : TRAILER/son/mixe.py. « jeu:nom » : un bruitage du jeu.
Les musiques : « mus:b.wav » (MUSIQUE, ~/film/mus) ou « jeu:mini_bois » (Resources/Audio/Musique du jeu).
Niveaux, depuis l'avis de Loïc du 26 décembre (« le son est trop fort non ? ») : -16 LUFS en tout au lieu de -14, crête vraie sous -2 dBTP ; toutes les répliques à la même hauteur (voix.py), la musique 9 dB dessous, et rien qui saute aux oreilles (niveleur)."""
import os, sys, json, subprocess, tempfile
ICI = os.path.dirname(os.path.abspath(__file__)); TRAILER = os.environ['TRAILER']; UNITY = os.environ['UNITY']; os.environ.setdefault('DEPOT', os.path.abspath(UNITY + '/../../..')); sys.path.insert(0, TRAILER + '/son')
import numpy as np, soundfile as sf, mixe as M
from scipy import signal
from scipy.ndimage import minimum_filter1d, maximum_filter1d, uniform_filter1d
SR = M.SR; MUS = os.path.expanduser(os.environ.get('MUSIQUE') or '~/film/mus'); PRISES = os.path.expanduser(os.environ.get('PRISES') or '~/film/v'); VOIX = os.path.expanduser(os.environ.get('VOIX') or '~/film/voix'); SORTIE = os.environ.get('SORTIE') or os.path.join(tempfile.gettempdir(), 'videos')
s = lambda f: f / 60.0
SONIE, SONIE_BRUITS, PLAFOND = -16.0, -18.0, -2.0      # tout ensemble ; les bruitages seuls, quand on posera un son de TikTok dessus ; la crête, en dBTP

def lit(nom):
    """Une musique, en 48 kHz stéréo."""
    genre, f = nom.split(':'); f = MUS + '/' + f if genre == 'mus' else next(UNITY + '/Resources/Audio/' + d + '/' + f + e for d in ('Musique', 'Ambiance') for e in ('.ogg', '.wav', '.mp3') if os.path.exists(UNITY + '/Resources/Audio/' + d + '/' + f + e))
    b = subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-'], capture_output=True, check=True).stdout; return np.frombuffer(b, np.float32).reshape(-1, 2).astype(np.float64)

def couleur(z, genre):
    """Un passage de musique entendu autrement. « telephone » : par le haut-parleur d'un téléphone ; « sourd » : derrière un mur."""
    if genre == 'telephone': m = signal.sosfilt(signal.butter(3, (420, 3300), 'band', fs=SR, output='sos'), z.mean(1)); m = np.tanh(m * 5 / max(1e-6, np.abs(m).max())) ; return np.stack([m, m], 1)
    return signal.sosfilt(signal.butter(3, 240, 'low', fs=SR, output='sos'), z, axis=0)

def musique(segments, n, baisses, voix=None):
    """segments : [fichier, début dans le morceau (s), image de début, image de fin, dB, fondu d'entrée (s), fondu de sortie (s), options]. Chaque passage est mis à la même sonie, puis réglé.
    options : couleur (« telephone », « sourd »), arret (la bande ralentit et s'arrête en tant d'images, à la fin du passage), vite (1,25 : la bande tourne un quart plus vite, donc plus aigu). voix : la musique s'efface dessous."""
    y = np.zeros((n, 2)); cache = {}
    for f, src, a, b, g, e, r, *o in segments:
        o = o[0] if o else {}; x = cache.setdefault(f, lit(f)); i, j = M.ech(s(a)), min(n, M.ech(s(b))); k = M.ech(src); L = j - i; v = o.get('vite', 1.0); z = np.array(x[k:k + L]) if v == 1 else M.deforme(x[k:k + int(L * v) + 8], np.full(L, v))
        if len(z) < L: z = np.concatenate([z] + [x] * (1 + (L - len(z)) // len(x)))[:L]
        if o.get('couleur'): z = couleur(z, o['couleur'])
        z *= M.db(-18.5 + g - M.sonie_integree(z)) if L > SR // 2 else M.db(g)
        if o.get('arret'): q = min(L, M.ech(s(o['arret']))); p0 = L - q; u = np.arange(q) / q; v = np.array(z[p0:]); w = M.deforme(np.concatenate([v, np.zeros((8, 2))]), np.maximum(0.02, (1 - u) ** 1.3)); z[p0:] = 0; m = min(q, len(w)); z[p0:p0 + m] = w[:m] * (1 - u[:m] ** 3)[:, None]
        p, q = max(2, M.ech(max(e, 0.004))), max(2, M.ech(max(r, 0.004))); z[:p] *= (0.5 - 0.5 * np.cos(np.pi * np.arange(p) / p))[:, None]; z[-q:] *= (0.5 + 0.5 * np.cos(np.pi * np.arange(q) / q))[:, None]; y[i:j] += z
    red = np.zeros(n); suite = np.exp(-np.arange(M.ech(0.9)) / SR / 0.16)
    for k, x in baisses: a0 = M.ech(0.03); fo = np.concatenate([np.linspace(0, 1, a0), np.ones(M.ech(0.05)), suite]) * x; i = max(0, k - a0); j = min(n, k - a0 + len(fo)); red[i:j] = np.maximum(red[i:j], fo[i - (k - a0):j - (k - a0)])
    if voix is not None: red = np.maximum(red, 9.0 * dessous(voix))
    return y * M.db(-red)[:, None]

def dessous(v):
    """0..1 : quelqu'un parle. Monte en 60 ms avant le mot, redescend en 200 ms."""
    P = 48; m = len(v) // P; e = np.sqrt((v[:m * P, 0].reshape(m, P) ** 2).mean(1)); a = maximum_filter1d((e > M.db(-34)).astype(float), 161); r = np.empty(m); z = 0.0; k = np.exp(-P / SR / 0.07)
    for i in range(m): z = max(a[i], z * k) if a[i] >= z else z * k; r[i] = z
    return np.interp(np.arange(len(v)), np.arange(m) * P + P / 2, uniform_filter1d(r, 50))

def voix(repliques, n, langue):
    """repliques : [short, réplique, image, dB]. Les fichiers viennent de voix.py. Au milieu, avec un rien de pièce autour."""
    y = np.zeros(n)
    for short, nom, f, g in repliques: x, _ = sf.read(f'{VOIX}/{short}.{langue}/{nom}.wav', dtype='float64'); k = M.ech(s(f)); m = min(len(x), n - k); y[k:k + m] += x[:m] * M.db(g)
    z = np.stack([y, y], 1); petite = M.ri((.30, .26, .20, .14, .08), .004, 1, 200, ((.007, .30, .12), (.012, .10, .28))); return z + 0.10 * signal.oaconvolve(z, petite, axes=0)[:n]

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

def niveleur(x, seuil, rapport, relache=0.22):
    """Retient ce qui dépasse : au-dessus de « seuil » (sonie sur 100 ms, en LUFS), un son ne monte plus que d'un « rapport »-ième. Il voit venir les coups 20 ms à l'avance et relâche doucement."""
    P = 240; p = (M.pondere(x) ** 2).sum(1); m = len(p) // P; L = -0.691 + 10 * np.log10(uniform_filter1d(p[:m * P].reshape(m, P).mean(1), 20) + 1e-12); e = maximum_filter1d(np.maximum(0, L - seuil) * (1 - 1 / rapport), 9); r = np.empty(m); z = 0.0; k = np.exp(-P / SR / relache)
    for i in range(m): z = max(e[i], z * k); r[i] = z
    return x * M.db(-np.interp(np.arange(len(x)), np.arange(m) * P + P / 2, uniform_filter1d(r, 5)))[:, None]

def degage(couches, dit, marge=9.0, au_plus=12.0):
    """Fait de la place aux mots : là où quelqu'un parle, le milieu du spectre (250 à 5000 Hz) de la musique et des bruits passe à « marge » dB au moins sous la voix. Le grave d'un choc et le brillant d'un tintement ne bougent pas."""
    P = 480; bp = signal.butter(3, (300, 4000), 'band', fs=SR, output='sos'); m = len(dit) // P; e = lambda x, f: uniform_filter1d((signal.sosfilt(bp, x.mean(1))[:m * P].reshape(m, P) ** 2).mean(1), f)
    v = 10 * np.log10(maximum_filter1d(e(dit, 12), 25) + 1e-9); b = 10 * np.log10(maximum_filter1d(e(sum(couches), 5), 5) + 1e-9); parle = maximum_filter1d((10 * np.log10(e(dit, 3) + 1e-9) > -46).astype(float), 13)
    r = uniform_filter1d(maximum_filter1d(np.clip(marge - (v - b), 0, au_plus) * parle, 9), 9); g = M.db(-np.interp(np.arange(len(dit)), np.arange(m) * P + P / 2, r))[:, None]; lo, hi = signal.butter(2, 250, 'low', fs=SR, output='sos'), signal.butter(2, 5000, 'high', fs=SR, output='sos'); out = []
    for x in couches: a, z = signal.sosfiltfilt(lo, x, axis=0), signal.sosfiltfilt(hi, x, axis=0); out.append(a + z + (x - a - z) * g)
    return out

def courbe_limite(y, plafond=PLAFOND):
    """Un limiteur qui voit venir les crêtes, entre échantillons compris."""
    P = 16; m = len(y) // P; pk = np.zeros(m)
    for i in range(0, m, 40000): a = max(0, i * P - 64); z = np.abs(signal.resample_poly(y[a:(i + 40000) * P + 64], 4, 1, axis=0)).max(1); z = z[(i * P - a) * 4:]; r = min(40000, m - i); z = z[:r * P * 4]; pk[i:i + r] = z.reshape(-1, P * 4).max(1) if len(z) == r * P * 4 else np.pad(z, (0, r * P * 4 - len(z))).reshape(-1, P * 4).max(1)
    g = np.minimum(1, M.db(plafond) / np.maximum(pk, 1e-9)); w = int(0.004 * SR / P); g = minimum_filter1d(g, 2 * w + 1); r = np.empty(m); z = 1.0; a = np.exp(-P / SR / 0.09)
    for i in range(m): z = min(g[i], 1 - (1 - z) * a); r[i] = z
    r = uniform_filter1d(r, w); return np.interp(np.arange(len(y)), np.arange(m) * P + P / 2, r)

def maitre(couches, cible=SONIE):
    y = sum(couches); g = cible - M.sonie_integree(y)
    for _ in range(4): c = courbe_limite(y * M.db(g)); g += cible - M.sonie_integree(y * (M.db(g) * c)[:, None])
    c = courbe_limite(y * M.db(g)) * M.db(g); return [x * c[:, None] for x in couches], g

def moments(x, fen=0.4, pas=0.05):
    """La sonie sur 400 ms, toutes les 50 ms."""
    c = np.concatenate([[0], np.cumsum((M.pondere(x) ** 2).sum(1))]); w = int(fen * SR); i = np.arange(0, max(1, len(x) - w), int(pas * SR)); return -0.691 + 10 * np.log10((c[i + w] - c[i]) / w + 1e-12)

def bilan(mus, bru, dit):
    """Ce que l'oreille reçoit : le moment le plus fort, et la musique et les bruits sous les voix."""
    t = moments(mus + bru + (0 if dit is None else dit)); a = f'le plus fort {t.max():.1f} LUFS à {0.05 * t.argmax():.1f} s, 95 % du temps sous {np.percentile(t, 95):.1f}'
    if dit is None: return a
    v = moments(dit); on = v > v.max() - 9; moy = lambda x: 10 * np.log10((10 ** (moments(x)[on] / 10)).mean() + 1e-9); return a + f' ; voix {moy(dit):.1f}, au plus {v.max():.1f} ; dessous : musique {moy(mus):.1f}, bruits {moy(bru):.1f} ; sans voix {np.percentile(t[v < -45], 90) if (v < -45).any() else 0:.1f}'

def main(film, langue):
    env = dict(os.environ, LANGUE=langue); q = json.loads(subprocess.run(['node', ICI + '/atelier.js', 'sons', film], capture_output=True, text=True, check=True, env=env).stdout); n = M.ech(s(q['images'])); bru, baisses = bruitages(q['sons'] + du_jeu(q['jeu']), n); dit = voix(q['voix'], n, langue) if q.get('voix') else None; mus = musique(q['musique'], n, baisses, dit); os.makedirs(SORTIE, exist_ok=True)
    fin = M.ech(0.02); bord = np.ones(n); bord[-fin:] = np.linspace(1, 0, fin); bru *= bord[:, None]; mus *= bord[:, None]; raconte = dit is not None and q.get('raconte', True)
    if raconte: bru = niveleur(bru * M.db(-3.0), -17.0, 3)      # un film raconté : les voix mènent, les bruits restent un cran plus bas tout du long
    else:                                                      # du jeu ou de l'animation sans récit : la musique et les bruits font la hauteur, sans que les coups dépassent
        for _ in range(2): g = M.db(SONIE - M.sonie_integree(mus + bru)); mus, bru = niveleur(mus * g, -14.0, 3), niveleur(bru * g, -14.5, 4)
    if dit is not None: d = dessous(dit); bru = bru * M.db(-(2.5 if raconte else 6.0) * d)[:, None]; mus = mus if raconte else mus * M.db(-3.0 * d)[:, None]; dit = niveleur(dit, -14.5, 3); mus, bru = degage([mus, bru], dit)      # sous une voix, tout se pousse un peu, et le milieu du spectre se dégage
    dits = [dit] if dit is not None else []
    if dit is not None:      # ce qu'on comprend : la voix contre le reste, entre 300 et 4000 Hz, réplique par réplique. Sous 6 dB, on commence à tendre l'oreille
        bp = signal.butter(3, (300, 4000), 'band', fs=SR, output='sos'); a, r = signal.sosfilt(bp, dit.mean(1)), signal.sosfilt(bp, (mus + bru).mean(1)); eff = lambda x: 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9); R = []
        for short, nom, f, g in q['voix']: k = M.ech(s(f)); m = min(n, k + sf.info(f'{VOIX}/{short}.{langue}/{nom}.wav').frames); R.append((eff(a[k:m]) - eff(r[k:m]), nom))
        print('clarté : ' + '  '.join(f'{nom} {d:.0f}' for d, nom in sorted(R)[:int(os.environ.get("CLARTE") or 9)]) + f'  (médiane {np.median([d for d, _ in R]):.0f} dB)')
    for nom, couches in ((film + '.' + langue + '.wav', [mus, bru] + dits), (film + '.' + langue + '.bruitages.wav', [bru] + dits)):
        z, g = maitre(couches, SONIE if len(couches) > 1 else SONIE_BRUITS); y = sum(z); sf.write(os.path.join(SORTIE, nom), y, SR, subtype='PCM_24'); print(f'{nom} : {len(y) / SR:.2f} s, {M.sonie_integree(y):.1f} LUFS, crête {20 * np.log10(M.pic_vrai(y)):.1f} dBTP, gain {g:+.1f} dB' + (' ; ' + bilan(z[0], z[1], z[2] if len(z) > 2 else None) if couches[0] is mus else ''))
if __name__ == '__main__': main(sys.argv[1], sys.argv[2])

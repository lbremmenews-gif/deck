#!/usr/bin/env python3
"""Les bruits d'ambiance qui jouent SOUS la musique, hors combat (demande de Loïc du 11 décembre : « il faut des sons et musiques d'ambiance »).
Quatre fonds en boucle de 60 s, tout calculé, rien d'enregistré :
  livre  : on lit le livre à la bougie (accueil, événements, tribunal, Conseil) : la pièce, la flamme qui respire et crépite, le bois qui craque ;
  carte  : la carte posée sur la table, le vent dehors contre la fenêtre, la bougie plus loin ;
  hotel  : le Carole Hotel : néon derrière le mur, ventilation, tuyaux qui cognent, l'horloge du couloir ;
  secret : les zones secrètes sous la terre : grondement, gouttes dans une grotte.
Chaque son périodique fait un nombre entier de tours sur la boucle ; les bruits sont filtrés et réverbérés en circulaire, et un événement
posé près de la fin repart au début : la boucle se raccorde sans clic.
Usage : python3 Audio/outils/ambiances.py <dossier> [clé ...]   (écrit <clé>.wav ; le dépôt garde <clé>.ogg, encodé par ffmpeg -q:a 4)"""
import sys, os, wave
import numpy as np

SR = 44100
D = 60.0                       # durée de chaque boucle, en secondes
L = int(SR * D)
t = np.arange(L) / SR
F = np.fft.rfftfreq(L, 1 / SR)


def per(f):
    """La fréquence la plus proche qui fait un nombre entier de tours sur la boucle."""
    return max(1, round(f * D)) / D


def osc(f, ph=0.0): return np.sin(2 * np.pi * per(f) * t + ph)


def band(x, f0, f1, soft=0.15):
    """Filtre passe-bande par FFT (circulaire : la fin de la boucle rejoint le début). f0 = 0 : passe-bas."""
    X = np.fft.rfft(x)
    lo = 1 / (1 + np.exp(np.clip(-(F - f0) / max(0.02, f0 * soft), -60, 60))) if f0 > 0 else 1.0
    hi = 1 / (1 + np.exp(np.clip((F - f1) / max(0.02, f1 * soft), -60, 60)))
    return np.fft.irfft(X * lo * hi, L)


def tilt(x, slope):
    """Penche le spectre : -1 = bruit rose (doux), -2 = bruit brun (sourd)."""
    X = np.fft.rfft(x); g = np.ones_like(F); g[1:] = (F[1:] / 1000.0) ** (slope / 2); g[0] = 0
    return np.fft.irfft(X * g, L)


def norm(x):
    m = np.max(np.abs(x)); return x / m if m > 0 else x


def rms(x): return float(np.sqrt(np.mean(x ** 2)))


def _aweight():
    f2 = F ** 2
    ra = (12194 ** 2 * f2 ** 2) / ((f2 + 20.6 ** 2) * np.sqrt((f2 + 107.7 ** 2) * (f2 + 737.9 ** 2)) * (f2 + 12194 ** 2))
    return ra / ra[np.argmin(np.abs(F - 1000))]


AW = _aweight()


def alevel(x):
    """Niveau pondéré A (ce que l'oreille entend vraiment : les graves comptent peu), en dB."""
    if x.ndim == 2: return 10 * np.log10(np.mean([10 ** (alevel(x[:, i]) / 10) for i in range(x.shape[1])]))
    return 20 * np.log10(rms(np.fft.irfft(np.fft.rfft(x) * AW, L)) + 1e-12)


def slow(rng, fmax, lo=0.0, hi=1.0):
    """Une courbe lente et douce (bruit passe-bas circulaire), ramenée entre lo et hi."""
    c = band(rng.standard_normal(L), 0, fmax, 0.3)
    c = (c - c.min()) / (c.max() - c.min())
    return lo + (hi - lo) * c


def place(out, x, at):
    """Pose le son x à l'instant at (secondes) ; ce qui dépasse la fin repart au début."""
    i0 = int(at * SR) % L
    n = len(x)
    if i0 + n <= L: out[i0:i0 + n] += x
    else:
        k = L - i0; out[i0:] += x[:k]; out[:n - k] += x[k:]


def reverb(x, seconds, rng, damp=4000.0, wet=0.35):
    """Réverbération par convolution circulaire avec une queue de bruit qui décroît (la boucle reste raccordée)."""
    n = int(seconds * SR)
    ir = np.zeros(L)
    tail = rng.standard_normal(n) * np.exp(-np.arange(n) / (seconds * SR / 6.9))
    ir[:n] = tail
    ir = band(ir, 80, damp, 0.4)
    ir /= np.sqrt(np.sum(ir ** 2)) + 1e-12
    y = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ir), L)
    return x * (1 - wet) + y * wet * 1.6


def pan(x, p):
    """p de -1 (gauche) à 1 (droite), loi à puissance constante."""
    a = (p + 1) * np.pi / 4
    return x * np.cos(a), x * np.sin(a)


def burst(rng, ms, decay_ms):
    n = max(8, int(ms * SR / 1000))
    return rng.uniform(-1, 1, n) * np.exp(-np.arange(n) / (decay_ms * SR / 1000))


def ring(freqs, decays, amps, ms, rng, attack_noise=0.3):
    """Un choc qui résonne : quelques partiels qui s'éteignent, attaqués par un petit bruit."""
    n = int(ms * SR / 1000); tt = np.arange(n) / SR
    y = sum(a * np.sin(2 * np.pi * f * tt + rng.uniform(0, 6.28)) * np.exp(-tt / d) for f, d, a in zip(freqs, decays, amps))
    y[:int(0.004 * SR)] += rng.uniform(-1, 1, int(0.004 * SR)) * attack_noise
    return y


def finish(left, right):
    st = np.stack([left, right], 1)
    st -= st.mean(0)
    peak = np.max(np.abs(st))
    if peak > 0.5: st *= 0.5 / peak            # jamais fort : c'est un fond
    return st


# ---------------------------------------------------------------- les morceaux

def room(rng, level=1.0, lo=90, hi=420):
    """La pièce : un souffle sourd, à peine différent à gauche et à droite."""
    return [band(tilt(rng.standard_normal(L), -1), lo, hi, 0.3) * level for _ in range(2)]


def flame(rng, level=1.0):
    """La flamme qui respire : un souffle doux dont la force suit un vacillement lent, quelques à-coups."""
    flick = slow(rng, 3.0, 0.15, 1.0) ** 2 * slow(rng, 0.25, 0.6, 1.0)
    roar = band(rng.standard_normal(L), 140, 900, 0.3) * flick
    return roar * level


def crackles(rng, rate, level=1.0, spread=0.6):
    """La cire et la mèche qui crépitent : de petits claquements secs, surtout minuscules, parfois en grappe."""
    l = np.zeros(L); r = np.zeros(L)
    at = 0.0
    while at < D:
        at += rng.exponential(1 / rate)
        if at >= D: break
        n = 1 if rng.random() < 0.8 else int(rng.integers(3, 7))
        p = rng.uniform(-spread, spread)
        for k in range(n):
            a = level * np.exp(rng.normal(-1.6, 0.7))
            c = burst(rng, rng.uniform(1.5, 5), rng.uniform(0.3, 1.2)) * min(a, 1.0)
            cl, cr = pan(c, p)
            dt = k * rng.uniform(0.008, 0.04)
            place(l, cl, at + dt); place(r, cr, at + dt)
    return band(l, 1200, 9000, 0.3), band(r, 1200, 9000, 0.3)


def creak(rng, length, f0, f1):
    """Le bois qui craque : une suite de petits accrocs (frottement collé-glissé) dont la cadence glisse de f0 à f1."""
    n = int(length * SR); y = np.zeros(n)
    pos = 0.0
    while True:
        u = pos / n
        f = f0 + (f1 - f0) * u
        pos += SR / f * rng.uniform(0.85, 1.15)
        if pos >= n - 400: break
        i = int(pos)
        env = np.sin(np.pi * u) ** 0.6
        imp = ring((620, 1180, 2300), (0.006, 0.004, 0.002), (1.0, 0.6, 0.3), 20, rng, 0.2) * env * rng.uniform(0.6, 1.0)
        y[i:i + len(imp)] += imp[:n - i]
    return y


def wind(rng, level=1.0, gust=0.6):
    """Le vent dehors : quatre bandes de souffle qui montent et descendent chacune à son rythme, et un sifflement fin dans le châssis."""
    out = []
    for side in range(2):
        w = np.zeros(L)
        for (lo, hi, a, sp) in ((120, 260, 1.0, 0.05), (240, 520, 0.8, 0.07), (480, 1000, 0.45, 0.09), (900, 1900, 0.2, 0.12)):
            env = slow(rng, sp, 1 - gust, 1.0) ** 2
            w += band(rng.standard_normal(L), lo, hi, 0.25) * env * a
        out.append(w * level)
    whistle = band(rng.standard_normal(L), 780, 830, 0.01) * slow(rng, 0.06, 0.0, 1.0) ** 3 * 0.9
    whistle += band(rng.standard_normal(L), 1150, 1190, 0.01) * slow(rng, 0.05, 0.0, 1.0) ** 3 * 0.5
    return out[0] + whistle * level * 0.8, out[1] + whistle * level * 0.6


def clock(rng, level=1.0):
    """L'horloge du couloir : tic, tac, une fois par seconde (60 coups pile sur la boucle), sourde, dans le bois."""
    y = np.zeros(L)
    tick = ring((2150, 3400, 5100), (0.004, 0.003, 0.0015), (1.0, 0.5, 0.25), 25, rng, 0.5)
    tock = ring((1720, 2950, 4300), (0.005, 0.003, 0.0015), (1.0, 0.45, 0.2), 25, rng, 0.5)
    for k in range(int(D)):
        place(y, (tick if k % 2 == 0 else tock) * rng.uniform(0.85, 1.0), k + rng.uniform(-0.004, 0.004))
    body = ring((410,), (0.03,), (1.0,), 80, rng, 0.0)
    y = y + np.convolve(y, body * 0.02, mode='same')
    return band(y, 300, 6000, 0.3) * level


def pipes(rng, times, level=1.0):
    """Les tuyaux qui cognent derrière le mur : deux à quatre coups métalliques, étouffés."""
    y = np.zeros(L)
    for at in times:
        n = int(rng.integers(2, 5)); base = rng.uniform(0.85, 1.15)
        for k in range(n):
            hit = ring(tuple(f * base for f in (310, 847, 1520, 2390)), (0.18, 0.09, 0.05, 0.03), (1.0, 0.55, 0.3, 0.15), 500, rng, 0.6)
            place(y, hit * rng.uniform(0.5, 1.0), at + k * rng.uniform(0.11, 0.28))
    return band(y, 120, 2600, 0.3) * level


def gurgle(rng, at, length, level=1.0):
    """L'eau dans les tuyaux : un glouglou sourd qui tremble."""
    n = int(length * SR); tt = np.arange(n) / SR
    env = np.sin(np.pi * tt / length) ** 2
    trem = 0.5 + 0.5 * np.sin(2 * np.pi * rng.uniform(6, 9) * tt + 3 * np.sin(2 * np.pi * 1.3 * tt))
    y = np.zeros(L); place(y, rng.standard_normal(n) * env * trem, at)
    return band(y, 150, 520, 0.3) * level


def neon(level=1.0):
    """Le néon derrière le mur : 100 Hz et ses harmoniques, très étouffés."""
    hum = sum(a * osc(100 * k, k) for k, a in ((1, 1.0), (2, 0.5), (3, 0.35), (4, 0.15), (5, 0.1)))
    hum = np.tanh(hum * 1.5) * (0.85 + 0.15 * osc(1 / 7.5))
    return band(hum, 60, 700, 0.3) * level


def drips(rng, rate, level=1.0):
    """Les gouttes dans la grotte : un « plic » qui monte un peu, à des places au hasard, plus ou moins loin."""
    l = np.zeros(L); r = np.zeros(L)
    at = rng.uniform(0, 2)
    while at < D:
        f0 = rng.uniform(900, 2200); n = int(0.06 * SR); tt = np.arange(n) / SR
        ph = 2 * np.pi * np.cumsum(f0 * (1 + 0.9 * (1 - np.exp(-tt / 0.012)))) / SR
        d = np.sin(ph) * np.exp(-tt / 0.018) * level * np.exp(rng.normal(-0.5, 0.5))
        dl, dr = pan(d, rng.uniform(-0.8, 0.8))
        place(l, dl, at); place(r, dr, at)
        at += rng.exponential(1 / rate) + 0.4
    return l, r


def rumble(rng, level=1.0):
    """La terre qui gronde très loin, par vagues."""
    return [band(tilt(rng.standard_normal(L), -2), 18, 110, 0.3) * slow(rng, 0.05, 0.4, 1.0) * level for _ in range(2)]


# ---------------------------------------------------------------- les quatre fonds
# Niveaux absolus, réglés à l'oreille pondérée A : la musique du jeu est vers -23 dB(A) dans le fichier ; un fond continu vers -34 dB(A)
# reste sous elle sans disparaître. Les bruits brefs (crépitements, craquements, coups) sont réglés par leur crête.

def lvl(x, db):
    """Un son continu, ramené à db en niveau pondéré A."""
    return x * 10 ** ((db - alevel(x)) / 20)


def pk(x, db):
    """Des bruits brefs, ramenés pour que le plus fort atteigne db (crête)."""
    m = np.max(np.abs(x)); return x * (10 ** (db / 20) / m) if m > 0 else x


def mix(parts):
    """parts : liste de (gauche, droite)."""
    return sum(p[0] for p in parts), sum(p[1] for p in parts)


def bed_livre(rng):
    rl, rr = [lvl(x, -50) for x in room(rng, 1.0, 90, 400)]
    fl = lvl(flame(rng), -36)
    cl, cr = crackles(rng, 1.1); g = 10 ** (-21 / 20) / max(np.max(np.abs(cl)), np.max(np.abs(cr))); cl, cr = cl * g, cr * g
    wl, wr = wind(rng, 1.0, 0.8); g = 10 ** ((-45 - alevel(wl)) / 20); wl, wr = wl * g, wr * g
    cre = np.zeros(L)
    for at, ln, f0, f1 in ((13.4, 0.7, 70, 120), (38.9, 0.55, 95, 60), (51.2, 0.35, 110, 140)):
        place(cre, creak(rng, ln, f0, f1), at)
    cre = pk(band(cre, 250, 3500, 0.3), -27)
    left, right = mix([(rl, rr), pan(fl, -0.25), (cl, cr), (wl, wr), pan(cre, 0.4)])
    return finish(reverb(left, 0.45, rng, 5000, 0.25), reverb(right, 0.45, rng, 5000, 0.25))


def bed_carte(rng):
    rl, rr = [lvl(x, -50) for x in room(rng, 1.0, 90, 400)]
    wl, wr = wind(rng, 1.0, 0.75); g = 10 ** ((-35 - alevel(wl)) / 20); wl, wr = wl * g, wr * g
    fl = lvl(flame(rng), -45)
    cl, cr = crackles(rng, 0.7, 1.0, 0.3); g = 10 ** (-27 / 20) / max(np.max(np.abs(cl)), np.max(np.abs(cr))); cl, cr = cl * g, cr * g
    left, right = mix([(rl, rr), (wl, wr), pan(fl, 0.3), (cl, cr)])
    return finish(reverb(left, 0.6, rng, 4000, 0.25), reverb(right, 0.6, rng, 4000, 0.25))


def bed_hotel(rng):
    rl, rr = [lvl(x, -50) for x in room(rng, 1.0, 80, 300)]
    vl, vr = [lvl(band(rng.standard_normal(L), 110, 480, 0.3) * (0.85 + 0.15 * slow(rng, 0.2)), -42) for _ in range(2)]
    hum = lvl(neon(), -44)
    tk = pk(clock(rng), -31)
    pp = pk(pipes(rng, (9.7, 33.1, 47.6)), -23)
    gg = pk(gurgle(rng, 21.0, 2.2), -31)
    left, right = mix([(rl, rr), (vl, vr), (hum, hum * 0.9), pan(tk, -0.55), pan(pp, 0.5), pan(gg, 0.3)])
    return finish(reverb(left, 1.3, rng, 3500, 0.35), reverb(right, 1.3, rng, 3500, 0.35))


def bed_secret(rng):
    # le grondement est réglé sur son niveau brut (-34 dB) : pondéré A il paraît faible, mais au casque il emplirait tout
    ul, ur = [x * 10 ** (-34 / 20) / rms(x) for x in (band(tilt(rng.standard_normal(L), -1), 40, 200, 0.3) * slow(rng, 0.05, 0.4, 1.0) for _ in range(2))]
    al, ar = [lvl(band(rng.standard_normal(L), 200, 900, 0.3) * slow(rng, 0.08, 0.3, 1.0), -46) for _ in range(2)]
    dl, dr = drips(rng, 0.45); g = 10 ** (-20 / 20) / max(np.max(np.abs(dl)), np.max(np.abs(dr))); dl, dr = dl * g, dr * g
    # la grotte résonne longtemps sur les gouttes et le souffle ; le grondement reste sec
    left = ul + reverb(al + dl, 2.6, rng, 3000, 0.55); right = ur + reverb(ar + dr, 2.6, rng, 3000, 0.55)
    return finish(left, right)


BEDS = {'livre': (bed_livre, 1201), 'carte': (bed_carte, 1202), 'hotel': (bed_hotel, 1203), 'secret': (bed_secret, 1204)}


def main(out, keys):
    os.makedirs(out, exist_ok=True)
    for k in keys or BEDS:
        fn, seed = BEDS[k]
        st = fn(np.random.default_rng(seed))
        # le raccord : l'écart entre le dernier et le premier échantillon doit rester de l'ordre d'un pas ordinaire
        jump = np.max(np.abs(st[0] - st[-1])); step = np.percentile(np.abs(np.diff(st, axis=0)), 99.9)
        with wave.open(os.path.join(out, k + '.wav'), 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((st * 32767).astype('<i2').tobytes())
        print(f'{k:7s} {D:.0f} s  {alevel(st):.1f} dB(A)  rms {20 * np.log10(rms(st)):.1f} dB  crête {20 * np.log10(np.max(np.abs(st))):.1f} dB  raccord {jump:.4f} (pas 99,9 % {step:.4f})')


if __name__ == '__main__': main(sys.argv[1] if len(sys.argv) > 1 else '.', sys.argv[2:])

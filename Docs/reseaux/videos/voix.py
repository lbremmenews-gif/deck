#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Les voix d'un short : coupe chaque réplique dans l'enregistrement, la règle (vitesse, timbre de micro, niveau) et note où tombent les mots.

    python3 voix.py <short> <en|fr>    lit voix/<short>.<langue>.txt et $VOIX/<langue>/<fichier>.mp3
                                       écrit $VOIX/<short>.<langue>/<id>.wav et voix/<short>.<langue>.json

Le JSON sert au film : pour chaque réplique, qui parle, sa durée en images (60 par seconde), ses sous-titres [image, texte] et l'ouverture de la bouche, image par image."""
import os, sys, json, subprocess, numpy as np, soundfile as sf
from scipy import signal
ICI = os.path.dirname(os.path.abspath(__file__)); VOIX = os.path.expanduser(os.environ.get('VOIX') or '~/film/voix'); SR = 48000
NIVEAU = -17.0      # sonie de chaque réplique dans le mixage, en LUFS, silences ôtés : toutes les voix à la même hauteur pour l'oreille, un cri comme un mot tranquille
ECART = {'lecteur': 0.5}      # ce qu'un personnage a de plus ou de moins
CHUCHOTE = -2.5               # un chuchotement reste en dessous : tout son souffle est dans les aigus, il paraît vite trop fort
B1, A1, B2, A2 = [1.53512485958697, -2.69169619940638, 1.19839281085285], [1, -1.69065929318241, 0.73248077421585], [1, -2, 1], [1, -1.99004745483398, 0.99007225036621]
def sonie(x):
    """La sonie d'une réplique posée au milieu (norme BS.1770, pondération K), sur les seuls passages parlés."""
    y = signal.lfilter(B2, A2, signal.lfilter(B1, A1, x)) ** 2; h = SR // 20; n = max(1, len(y) // h); e = y[:n * h].reshape(n, -1).mean(1); return -0.691 + 10 * np.log10(2 * e[e > e.max() * 0.05].mean() + 1e-12)
def souffle(x):
    """Vrai pour un chuchotement : presque rien sous 420 Hz, là où vibre une voix, et un son qui ne se répète pas. Rend aussi les deux mesures."""
    b = lambda f0, f1: (signal.sosfilt(signal.butter(3, (f0, f1), 'band', fs=SR, output='sos'), x) ** 2).mean(); bas = 10 * np.log10(b(85, 420) / b(1500, 7000) + 1e-9)
    z = signal.sosfilt(signal.butter(3, (80, 1600), 'band', fs=SR, output='sos'), x)[::6]; F = SR // 6; h = F // 25; n = len(z) // h; f = z[:n * h].reshape(n, h); e = (f ** 2).sum(1); w = np.hanning(h); f = f[e > e.max() * 0.08] * w
    r = np.fft.irfft(np.abs(np.fft.rfft(f, 2 * h)) ** 2)[:, :h]; w = np.fft.irfft(np.abs(np.fft.rfft(w, 2 * h)) ** 2)[:h]; r = r / (r[:, :1] + 1e-12) / (w / w[0] + 1e-3); vibre = float(np.median(r[:, F // 800:F // 80].max(1))); return (bas < -10 and vibre < 0.68) or (bas < -7 and vibre < 0.5), f'{bas:.0f}/{vibre:.2f}'
def ff(f, a, d, chaine): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-ss', f'{a:.4f}', '-t', f'{d:.4f}', '-i', f, '-af', chaine, '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], capture_output=True, check=True).stdout, np.float32).astype(np.float64)
BAS = []
def main(short, langue):
    out = f'{VOIX}/{short}.{langue}'; os.makedirs(out, exist_ok=True); T = {}
    for l in open(f'{ICI}/voix/{short}.{langue}.txt', encoding='utf-8'):
        l = l.rstrip('\n')
        if not l or l[0] == '#': continue
        i, src, a, b, qui, v, g, effet, *mots = l.split('|'); a, b, v, g = float(a), float(b), float(v), float(g)
        haut = {'crapaud': 0.955, 'demon': 0.80}.get('demon' if effet == 'demon' else qui, 1.0)
        base = f'rubberband=tempo={v}:pitch={haut}:transients=smooth:formant={"shifted" if haut < 1 else "preserved"}'
        x = ff(f'{VOIX}/{langue}/{src}.mp3', a, b - a, f'highpass=f=80,{base},equalizer=f=260:t=q:w=1:g=-2,equalizer=f=3300:t=q:w=1.1:g=1.5,deesser=i=0.3:m=0.4:f=0.5,acompressor=threshold=-24dB:ratio=3:attack=4:release=90:makeup=1')
        if effet == 'demon':      # la voix du possédé : la même, doublée une quinte plus bas, dans une grande salle
            y = ff(f'{VOIX}/{langue}/{src}.mp3', a, b - a, f'highpass=f=50,rubberband=tempo={v}:pitch=0.60:formant=shifted'); n = max(len(x), len(y)); x = np.pad(x, (0, n - len(x))) + 0.85 * np.pad(y, (0, n - len(y)))
        if effet == 'robot':      # le pigeon : la voix hachée par une sonnerie grave, dans un tuyau de métal
            t = np.arange(len(x)) / SR; x = 0.45 * x + 0.75 * x * np.sign(np.sin(2 * np.pi * 62 * t)) * (0.6 + 0.4 * np.sin(2 * np.pi * 31 * t))
            for d in (int(0.0061 * SR), int(0.0089 * SR)): y = np.array(x); y[d:] += 0.62 * x[:-d]; y[2 * d:] += 0.36 * x[:-2 * d]; x = y
            x = signal.sosfilt(signal.butter(2, (260, 5200), 'band', fs=SR, output='sos'), x)
        h = SR // 60; n = len(x) // h; r = np.sqrt((x[:n * h].reshape(n, h) ** 2).mean(1) + 1e-12); bas, mesures = souffle(x); x *= 10 ** ((NIVEAU + ECART.get(qui, 0) + min(g, 1.5) + (CHUCHOTE if bas else 0) - sonie(x)) / 20); BAS.append((i, mesures, bas))
        cr = np.abs(x).max(); x = np.tanh(x / 0.9) * 0.9 if cr > 0.8 else x; p, q = int(0.006 * SR), int(0.018 * SR); x[:p] *= np.linspace(0, 1, p); x[-q:] *= np.linspace(1, 0, q); sf.write(f'{out}/{i}.wav', x, SR, subtype='PCM_24')
        e = np.clip((20 * np.log10(r / r.max()) + 30) / 26, 0, 1); e = np.convolve(np.pad(e, 1, mode='edge'), [0.25, 0.5, 0.25], 'valid')
        T[i] = {'qui': qui, 'd': int(np.ceil(len(x) / h)), 'mots': [[round((float(m.split(' ', 1)[0]) - a) / v * 60), m.split(' ', 1)[1]] for m in mots if m], 'bouche': [round(float(z), 2) for z in e]}
    json.dump(T, open(f'{ICI}/voix/{short}.{langue}.json', 'w'), ensure_ascii=False, separators=(',', ':')); print(f'{short} {langue} : {len(T)} répliques, {sum(t["d"] for t in T.values()) / 60:.1f} s de voix'); print('  '.join(f'{k} {t["d"]}' for k, t in T.items())); print('chuchoté : ' + ' '.join(i for i, _, o in BAS if o)); os.environ.get('SOUFFLE') and print(' '.join(f'{i}:{b}' for i, b, _ in BAS))
if __name__ == '__main__': main(sys.argv[1], sys.argv[2])

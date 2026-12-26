#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Les voix d'un short : coupe chaque réplique dans l'enregistrement, la règle (vitesse, timbre de micro, niveau) et note où tombent les mots.

    python3 voix.py <short> <en|fr>    lit voix/<short>.<langue>.txt et $VOIX/<langue>/<fichier>.mp3
                                       écrit $VOIX/<short>.<langue>/<id>.wav et voix/<short>.<langue>.json

Le JSON sert au film : pour chaque réplique, qui parle, sa durée en images (60 par seconde), ses sous-titres [image, texte] et l'ouverture de la bouche, image par image."""
import os, sys, json, subprocess, numpy as np, soundfile as sf
from scipy import signal
ICI = os.path.dirname(os.path.abspath(__file__)); VOIX = os.path.expanduser(os.environ.get('VOIX') or '~/film/voix'); SR = 48000
NIVEAU = {'hibou': -17.0, 'crapaud': -16.5, 'rat': -16.5, 'serpent': -17.0, 'lecteur': -15.5, 'pigeon': -16.5}      # niveau moyen des passages parlés, en dB
def ff(f, a, d, chaine): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-ss', f'{a:.4f}', '-t', f'{d:.4f}', '-i', f, '-af', chaine, '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], capture_output=True, check=True).stdout, np.float32).astype(np.float64)
def main(short, langue):
    out = f'{VOIX}/{short}.{langue}'; os.makedirs(out, exist_ok=True); T = {}
    for l in open(f'{ICI}/voix/{short}.{langue}.txt', encoding='utf-8'):
        l = l.rstrip('\n')
        if not l or l[0] == '#': continue
        i, src, a, b, qui, v, g, effet, *mots = l.split('|'); a, b, v, g = float(a), float(b), float(v), float(g)
        haut = {'crapaud': 0.955, 'demon': 0.80}.get('demon' if effet == 'demon' else qui, 1.0)
        base = f'rubberband=tempo={v}:pitch={haut}:transients=smooth:formant={"shifted" if haut < 1 else "preserved"}'
        x = ff(f'{VOIX}/{langue}/{src}.mp3', a, b - a, f'highpass=f=80,{base},equalizer=f=260:t=q:w=1:g=-2,equalizer=f=3300:t=q:w=1.1:g=3,acompressor=threshold=-24dB:ratio=3:attack=4:release=90:makeup=1')
        if effet == 'demon':      # la voix du possédé : la même, doublée une quinte plus bas, dans une grande salle
            y = ff(f'{VOIX}/{langue}/{src}.mp3', a, b - a, f'highpass=f=50,rubberband=tempo={v}:pitch=0.60:formant=shifted'); n = max(len(x), len(y)); x = np.pad(x, (0, n - len(x))) + 0.85 * np.pad(y, (0, n - len(y)))
        if effet == 'robot':      # le pigeon : la voix hachée par une sonnerie grave, dans un tuyau de métal
            t = np.arange(len(x)) / SR; x = 0.45 * x + 0.75 * x * np.sign(np.sin(2 * np.pi * 62 * t)) * (0.6 + 0.4 * np.sin(2 * np.pi * 31 * t))
            for d in (int(0.0061 * SR), int(0.0089 * SR)): y = np.array(x); y[d:] += 0.62 * x[:-d]; y[2 * d:] += 0.36 * x[:-2 * d]; x = y
            x = signal.sosfilt(signal.butter(2, (260, 5200), 'band', fs=SR, output='sos'), x)
        h = SR // 60; n = len(x) // h; r = np.sqrt((x[:n * h].reshape(n, h) ** 2).mean(1) + 1e-12); fort = r[r > r.max() * 0.18]; x *= 10 ** ((NIVEAU[qui] + g - 20 * np.log10(np.sqrt((fort ** 2).mean()))) / 20)
        cr = np.abs(x).max(); x = np.tanh(x / 0.9) * 0.9 if cr > 0.8 else x; p, q = int(0.006 * SR), int(0.018 * SR); x[:p] *= np.linspace(0, 1, p); x[-q:] *= np.linspace(1, 0, q); sf.write(f'{out}/{i}.wav', x, SR, subtype='PCM_24')
        e = np.clip((20 * np.log10(r / r.max()) + 30) / 26, 0, 1); e = np.convolve(np.pad(e, 1, mode='edge'), [0.25, 0.5, 0.25], 'valid')
        T[i] = {'qui': qui, 'd': int(np.ceil(len(x) / h)), 'mots': [[round((float(m.split(' ', 1)[0]) - a) / v * 60), m.split(' ', 1)[1]] for m in mots if m], 'bouche': [round(float(z), 2) for z in e]}
    json.dump(T, open(f'{ICI}/voix/{short}.{langue}.json', 'w'), ensure_ascii=False, separators=(',', ':')); print(f'{short} {langue} : {len(T)} répliques, {sum(t["d"] for t in T.values()) / 60:.1f} s de voix'); print('  '.join(f'{k} {t["d"]}' for k, t in T.items()))
if __name__ == '__main__': main(sys.argv[1], sys.argv[2])

#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Fabrique les feuilles de découpe voix/<numéro>-<film>.<langue>.txt à partir des textes et d'un enregistrement où plusieurs scènes se suivent.

    python3 aligne.py <textes> <en|fr> <fichier de voix> <film=numéro> [<film=numéro>…]
    ex. : python3 aligne.py voix/textes/12-13.txt en s9 paradis=12 mamie=13

Il lit $VOIX/<langue>/<fichier>.mp3 et, à côté, <fichier>.json : les mots entendus par faster-whisper, [[début, fin, mot], …].
Les lettres du texte sont alignées sur les lettres entendues (une erreur de reconnaissance ne gêne donc pas), puis chaque réplique est calée sur les vrais silences de l'enregistrement."""
import os, sys, json, re, subprocess, unicodedata, numpy as np
ICI = os.path.dirname(os.path.abspath(__file__)); VOIX = os.path.expanduser(os.environ.get('VOIX') or '~/film/voix')
def lettres(s): return re.sub('[^a-z0-9]', '', unicodedata.normalize('NFD', s.lower()).encode('ascii', 'ignore').decode())
def passages(f):
    x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-f', 'f32le', '-ac', '1', '-ar', '48000', '-'], capture_output=True, check=True).stdout, np.float32); h = 480; n = len(x) // h
    r = 20 * np.log10(np.sqrt((x[:n * h].reshape(n, h) ** 2).mean(1)) + 1e-7); s = r > -48; out = []; i = 0
    while i < n:
        if s[i]:
            j = i
            while j < n and s[j:j + 12].any(): j += 1
            if j - i > 4: out.append((i / 100, j / 100, float(r[i:j].max())))
            i = j
        else: i += 1
    return out
def aligne(a, b):
    """Needleman et Wunsch : pour chaque lettre de a, la lettre de b en face (ou -1)."""
    n, m = len(a), len(b); S = np.zeros((n + 1, m + 1), np.int32); S[:, 0] = -np.arange(n + 1); S[0] = -np.arange(m + 1); B = np.frombuffer(b.encode(), np.uint8); k = np.arange(m + 1)
    for i in range(1, n + 1):
        d = S[i - 1, :-1] + np.where(B == ord(a[i - 1]), 3, -2); h = S[i - 1, 1:] - 1; v = np.concatenate([[S[i, 0]], np.maximum(d, h)]); S[i] = np.maximum.accumulate(v + k) - k
    out = [-1] * n; i, j = n, m
    while i > 0 and j > 0:
        if S[i, j] == S[i - 1, j - 1] + (3 if a[i - 1] == b[j - 1] else -2): out[i - 1] = j - 1 if a[i - 1] == b[j - 1] else -1; i -= 1; j -= 1
        elif S[i, j] == S[i - 1, j] - 1: i -= 1
        else: j -= 1
    return out
def main(textes, langue, src, *films):
    films = dict(q.split('=') for q in films); L = []
    for l in open(textes, encoding='utf-8'):
        l = l.rstrip('\n')
        if not l or l[0] == '#': continue
        film, i, qui, v, g, effet, en, fr = l.split('|')
        if film in films: L.append(dict(film=film, id=i, qui=qui, v=v, g=g, effet=effet, morceaux=(en if langue == 'en' else fr).split('/')))
    f = f'{VOIX}/{langue}/{src}'; W = json.load(open(f + '.json')); b, tb = '', []
    for d, e, m in W:
        q = lettres(m)
        for k in range(len(q)): b += q[k]; tb.append((d + (e - d) * k / len(q), d + (e - d) * (k + 1) / len(q)))
    a = ''; deb = []                    # deb : pour chaque réplique, la position de la première lettre de chaque morceau
    for r in L:
        r['p'] = []
        for m in r['morceaux']: r['p'].append(len(a)); a += lettres(m)
        r['fin'] = len(a)
    al = aligne(a, b); t = np.full(len(a) + 1, np.nan)
    for i, j in enumerate(al):
        if j >= 0: t[i] = tb[j][0]
    ok = ~np.isnan(t); t = np.interp(np.arange(len(a) + 1), np.arange(len(a) + 1)[ok], t[ok]); t[-1] = tb[-1][1]
    P = passages(f + '.mp3'); n, m = len(L), len(P); INF = 1e9
    # chaque réplique reçoit une suite de passages parlés : le moins d'écart avec les mots entendus, et une durée qui va avec la longueur du texte
    duree = sum(q[1] - q[0] for q in P) / len(a); C = np.full((n + 1, m + 1), INF); R = {}; C[0, :] = [0.3 * k for k in range(m + 1)]
    for i in range(1, n + 1):
        r = L[i - 1]; t0, t1, N = t[r['p'][0]], t[r['fin']], r['fin'] - r['p'][0]
        for e in range(1, m + 1):
            best = (C[i, e - 1] + 0.3 + (P[e - 1][1] - P[e - 1][0]) * 2, None)      # un passage laissé de côté (un souffle)
            for d in range(max(1, e - 7), e + 1):
                w = P[e - 1][1] - P[d - 1][0]; c = C[i - 1, d - 1] + abs(P[d - 1][0] - t0) + 0.6 * abs(P[e - 1][1] - t1) + 0.5 * abs(w - duree * N)
                if c < best[0]: best = (c, d)
            C[i, e] = best[0]; R[i, e] = best[1]
    i, e = n, m
    while i > 0:
        d = R[i, e]
        if d is None: e -= 1; continue
        L[i - 1]['passages'] = P[d - 1:e]; e = d - 1; i -= 1
    for film, num in films.items():
        out = open(f'{ICI}/voix/{num}-{film}.{langue}.txt', 'w', encoding='utf-8'); print(f'== {num}-{film} {langue}')
        for r in L:
            if r['film'] != film: continue
            q = r['passages']; d, e = q[0][0] - 0.03, q[-1][1] + 0.05; T = [float(t[p]) for p in r['p']]; T[0] = d
            for p in q[1:]:              # un morceau qui commence juste après un silence est calé dessus
                k = min(range(1, len(T)), key=lambda k: abs(T[k] - p[0]), default=None)
                if k is not None and abs(T[k] - p[0]) < 0.38: T[k] = p[0]
            for k in range(1, len(T)): T[k] = min(max(T[k], T[k - 1] + 0.12), e - 0.1)
            out.write('|'.join([r['id'], src, f'{max(0, d):.2f}', f'{e:.2f}', r['qui'], r['v'], r['g'], r['effet']] + [f'{x:.2f} {m}' for x, m in zip(T, r['morceaux'])]) + '\n')
            print(f"{r['id']:>10} {d:6.2f}-{e:6.2f} {e - d:5.2f} s  {(r['fin'] - r['p'][0]) / (e - d):4.0f} l/s  " + ' | '.join(f'{x - d:.2f} {m}' for x, m in zip(T, r['morceaux'])))
if __name__ == '__main__': main(*sys.argv[1:])

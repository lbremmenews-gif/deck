#!/usr/bin/env python3
# pieces.py <en|es|…> : les cartes de pieces/ avec leur nom dans la langue du film, prises dans les mots peints du jeu (Resources/Peints).
import os, sys
from PIL import Image
L = sys.argv[1]; ici = os.path.dirname(os.path.abspath(__file__)); J = (os.environ.get('DEPOT') or os.path.join(ici, '../../..')) + '/Unity/Assets/_Project/Resources/Peints/'; out = f'{ici}/pieces_{L}'; os.makedirs(out, exist_ok=True)
lignes = {l.split('\t')[0].split('/')[-1]: l.rstrip('\n').split('\t') for l in open(J + L + '.txt', encoding='utf-8') if l[0] != '#'}
for f in sorted(os.listdir(ici + '/pieces')):
    c = lignes.get(f[:-4])
    if not c or not f.endswith('.png'): continue
    im = Image.open(f'{ici}/pieces/{f}').convert('RGBA'); planche = Image.open(J + f'{L}_{c[1]}.png').convert('RGBA'); assert f'{im.width} {im.height}' == c[2], (f, im.size, c[2])
    for m in c[3:]:
        v = list(map(int, m.split())); sx, sy, w, h, dx, dy = v[:6]; nx, ny, px, py = v[6:] or (1, 1, 0, 0); p = planche.crop((sx, sy, sx + w, sy + h))
        for j in range(ny):
            for i in range(nx): im.paste(p, (dx + i * px, dy + j * py))
    im.save(f'{out}/{f}'); print(f, im.size, len(c) - 3, 'morceau(x)')

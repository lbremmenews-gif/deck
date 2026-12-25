#!/usr/bin/env python3
# defige.py <prise> <langue> <image voulue>:<nombre>… : refait la prise au ralenti sans ses images figées (défaut du mini-jeu dans cette version : une image sur sept ne bouge pas)
#   lit $LENT (~/film/lent)/<prise>/<langue>, écrit <prise>_net/<langue> à côté ; chaque fenêtre repart de l'image voulue, avec des images toutes différentes
import os, sys, shutil, collections
import numpy as np
from PIL import Image
R = os.path.join(os.environ.get('LENT') or os.path.expanduser('~/film/lent'), ''); p, l = sys.argv[1:3]; d = f'{R}{p}/{l}'; o = f'{R}{p}_net/{l}'; os.makedirs(o, exist_ok=True); F = sorted(int(f[:5]) for f in os.listdir(d) if f.endswith('.jpg')); prev = None; q = {}
for n in F:
    im = Image.open(f'{d}/{n:05d}.jpg'); im.draft('L', (240, 135)); x = np.asarray(im.convert('L').resize((160, 90))).astype(np.int16)
    if prev is not None: q[n] = float(np.abs(x - prev).mean())
    prev = x
fige = [n for n in F if n in q and q[n] < 0.35 and q[n] < 0.2 * min(q.get(n - 1, 9), q.get(n + 1, 9)) and min(q.get(n - 1, 9), q.get(n + 1, 9)) > 0.8]
r = collections.Counter(n % 7 for n in fige); reste = r.most_common(1)[0][0]; print(len(fige), 'figées, reste modulo 7 :', dict(r)); garde = [n for n in F if n % 7 != reste]
for a in sys.argv[3:]:
    n0, k = map(int, a.split(':')); u = [n for n in garde if n >= n0][:k]; print('fenêtre', n0, k, 'images,', len(u), 'trouvées, jusqu\'à', u[-1])
    for i, n in enumerate(u): shutil.copyfile(f'{d}/{n:05d}.jpg', f'{o}/{n0 + i:05d}.jpg')

# Le parchemin des pages du livre (demande de Loïc du 12 décembre : « rends le jeu plus beau, les menus hors combat »).
# Les pages des écrans hors combat étaient d'un papier gris, taché de gris. Cet outil reteinte le PAPIER seul de chaque image de page :
# un parchemin chaud, plus clair au milieu, à peine bruni vers les bords, les taches adoucies. L'encre, le rouge, l'ocre, le bleu, le blanc
# pur et la transparence ne bougent pas. Aucune image n'est redessinée : mêmes fichiers, mêmes .meta.
#   python3 parchemin.py                 reteinte les pages du jeu, à partir de leurs originaux (git, commit SOURCE)
#   python3 parchemin.py essai a.jpg b.jpg   reteinte une capture, pour juger
# Relancer donne exactement le même résultat : la source est toujours l'original du commit SOURCE, jamais l'image déjà reteintée.
import io, os, subprocess, sys
import numpy as np
from PIL import Image

SOURCE = '4a87efe4'   # le dernier commit d'avant le parchemin
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
PAGES = ['Unity/Assets/_Project/Art/Decors/fond_vote.png'] + [
    'Unity/Assets/_Project/Resources/Decors/%s.png' % n for n in (
        'livre_carte', 'livre_lecteur', 'page_vote', 'salle_conseil', 'salle_tribunal', 'bagagerie', 'mur_reliques',
        'chambre_depositions', 'chambre_epreuve', 'chambre_veillee', 'table_carte')]
MILIEU, BORD = np.array([243., 231., 201.]), np.array([229., 211., 172.])

def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

def grain(h, w, seed):
    # de grandes nuances douces (plus ou moins 2,5 %) : le parchemin n'est pas uni
    r = np.random.RandomState(seed)
    small = Image.fromarray((r.rand(9, 16) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return 1 + (np.asarray(small, dtype=np.float32) / 255 - 0.5) * 0.05

def reteinte(im, seed=7):
    rgba = im.convert('RGBA'); a = np.asarray(rgba, dtype=np.float32); p = a[..., :3]
    h, w = p.shape[:2]
    R, G, B = p[..., 0], p[..., 1], p[..., 2]; lum = (R + G + B) / 3
    # ce qui est du papier : presque neutre, un peu chaud ; ni l'encre, ni les couleurs, ni le blanc pur
    k = step(-6, 6, R - B) * (1 - step(48, 78, R - B)) * (1 - step(244, 252, lum)) * step(40, 110, lum)
    paper = k > 0.6
    if paper.sum() < 2000: return im
    ref = np.array([np.median(c[paper]) for c in (R, G, B)])
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xx - w * 0.5) / (w * 0.62)) ** 2 + ((yy - h * 0.46) / (h * 0.66)) ** 2)
    t = step(0.35, 1.25, d)[..., None]
    cible = (MILIEU * (1 - t) + BORD * t) * grain(h, w, seed)[..., None]
    neuf = cible * np.power(np.clip(p / ref, 0.02, 4), 0.62)
    out = p + (np.clip(neuf, 0, 255) - p) * k[..., None]
    res = np.dstack([out, a[..., 3:]]).round().astype(np.uint8)
    return Image.fromarray(res, 'RGBA').convert(im.mode if im.mode in ('RGB', 'RGBA') else 'RGBA')

if __name__ == '__main__':
    if len(sys.argv) > 3 and sys.argv[1] == 'essai':
        reteinte(Image.open(sys.argv[2])).convert('RGB').save(sys.argv[3], quality=90); sys.exit(0)
    for i, rel in enumerate(PAGES):
        raw = subprocess.run(['git', '-C', ROOT, 'show', SOURCE + ':' + rel], capture_output=True)
        if raw.returncode: print('absent', rel); continue
        src = Image.open(io.BytesIO(raw.stdout)); out = reteinte(src, 7 + i)
        # fond_vote est passé de Art/Decors à Resources/Decors le 13 décembre (« jeu trop lourd ») ; l'original reste lu à son ancien chemin
        out.save(os.path.join(ROOT, rel.replace('/Art/Decors/', '/Resources/Decors/')), optimize=True); print(rel, src.size, src.mode)

"""Détoure le fond crème des illustrations de cartes (24 décembre) : le jeu glisse dessous une couleur selon la sorte de carte
(CombatScreen.CardTint.cs), et le ventre du Hibou, les anges ou les dents restent clairs.
    python3 fonddecarte.py <sortie> <images…>      sortie : un dossier, ou - pour réécrire sur place
À relancer sur toute illustration neuve sortie des outils de dessin. Une image déjà détourée, ou sans ce fond, n'est pas touchée.
Le fond est la seule couleur (241, 231, 207) ; le crème des personnages est (239, 228, 200) : ne pas les confondre."""
import os, sys
import numpy as np
from PIL import Image
FOND = np.array([241, 231, 207], np.float32)

def detoure(f):
    a = np.array(Image.open(f).convert('RGBA')); rgb = a[..., :3].astype(np.float32)
    fond = (np.abs(rgb - FOND).max(-1) <= 1) & (a[..., 3] > 250)
    if fond.mean() < 0.06: return None
    h, w = fond.shape; R = 2
    P = np.pad(rgb, ((R, R), (R, R), (0, 0)), 'edge'); F = np.pad(fond, R); O = np.pad(a[..., 3] > 250, R)
    pres = np.zeros_like(fond); loin = np.zeros((h, w), np.float32); encre = rgb.copy()
    for dy in range(-R, R + 1):
        for dx in range(-R, R + 1):
            s = (slice(R + dy, R + dy + h), slice(R + dx, R + dx + w)); q = P[s]; pres |= F[s]
            d = ((q - FOND) ** 2).sum(-1) * (O[s] & ~F[s]); m = d > loin; loin[m] = d[m]; encre[m] = q[m]
    bord = pres & ~fond & (a[..., 3] > 250) & (loin > 900)
    v = encre - FOND; t = np.clip(((rgb - FOND) * v).sum(-1) / np.maximum(1, (v * v).sum(-1)), 0, 1)
    # un vrai mélange du fond et du trait seulement : une troisième couleur posée au bord garde la sienne
    reste = np.abs(FOND + v * t[..., None] - rgb).max(-1); k = bord & (reste < 14) & (t < 0.97)
    a[k, :3] = np.round(encre[k]).astype(np.uint8); a[k, 3] = np.round(t[k] * 255).astype(np.uint8)
    a[fond, 3] = 0
    return Image.fromarray(a)

if __name__ == '__main__':
    out, n = sys.argv[1], 0
    for f in sys.argv[2:]:
        i = detoure(f)
        if i is None: continue
        i.save(f if out == '-' else os.path.join(out, os.path.basename(f))); n += 1
    print(n, 'images détourées sur', len(sys.argv) - 2)

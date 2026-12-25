# Passe les images de reseaux.js (PNG) aux fichiers à téléverser : JPEG sans perte de couleur visible, à la taille de chaque réseau.
#   python3 exporter.py <dossier des PNG> <dossier de sortie>
import os, sys
from PIL import Image
entree, sortie = sys.argv[1:3]
os.makedirs(sortie, exist_ok=True)
# source, nom final, taille finale, poids maximum en Mo (YouTube : 6 ; X : 5 ; Bluesky : 1)
FICHIERS = [
    ('youtube-banniere-EN-2560x1440.png', 'youtube-banniere-EN.jpg', (2560, 1440), 6),
    ('youtube-banniere-FR-2560x1440.png', 'youtube-banniere-FR.jpg', (2560, 1440), 6),
    ('x-banniere-3000x1000.png', 'x-banniere.jpg', (1500, 500), 5),
    ('x-banniere-3000x1000.png', 'bluesky-banniere.jpg', (3000, 1000), 1),
]
for source, nom, taille, mo in FICHIERS:
    im = Image.open(os.path.join(entree, source)).convert('RGB')
    if im.size != taille:
        im = im.resize(taille, Image.LANCZOS)
    f = os.path.join(sortie, nom)
    for q in (95, 92, 88, 84, 78, 70):
        im.save(f, quality=q, subsampling=0)
        if os.path.getsize(f) < mo * 1e6:
            break
    print(f'{nom:34} {taille[0]} x {taille[1]}  qualité {q}  {os.path.getsize(f) / 1024:.0f} Ko')

#!/usr/bin/env python3
"""planche.py <sortie.jpg> <images…> : toutes les images d'un essai sur une feuille, avec leur numéro (celui des fenêtres de prises.txt)."""
import os, sys
from PIL import Image, ImageDraw
sortie, images = sys.argv[1], sys.argv[2:]; w, colonnes = 330, 5; a = Image.open(images[0]); h = w * a.height // a.width
feuille = Image.new('RGB', (colonnes * (w + 4), -(-len(images) // colonnes) * (h + 14)), (20, 20, 20)); d = ImageDraw.Draw(feuille)
for i, f in enumerate(images):
    x, y = i % colonnes * (w + 4), i // colonnes * (h + 14); feuille.paste(Image.open(f).convert('RGB').resize((w, h), Image.LANCZOS), (x, y + 13)); d.text((x + 3, y + 1), os.path.basename(f)[:5], fill=(255, 255, 120))
feuille.save(sortie, quality=84); print('  ', sortie, feuille.size)

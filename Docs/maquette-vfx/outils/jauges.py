# Les jauges de vie, moins plates (20 décembre, « que le jeu sorte de son aspect beta, amateur ») : sur le rouge d'origine de
# barre_plein / barre_fine_plein, un reflet en haut, une ombre en bas et des hachures fines en biais, comme une encre posée à la plume.
# La forme et la taille ne changent pas (le contour barre_*_contour tombe toujours juste).
#   python3 jauges.py <original.png> <sortie.png>     (toujours depuis l'original : git show 30d2b61:Unity/Assets/_Project/Art/UI/barre_plein.png)
import sys
from PIL import Image
src, out = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGBA'); W, H = im.size; px = im.load()
cols = [y for y in range(H) if any(px[x, y][3] > 40 for x in range(W))]
top, bot = min(cols), max(cols)
for y in range(H):
    t = (y - top) / max(1, bot - top)
    for x in range(W):
        r, g, b, a = px[x, y]
        if a == 0: continue
        k = 1.0
        if t < 0.28: k += 0.20 * (1 - t / 0.28)          # reflet
        if t > 0.72: k -= 0.16 * ((t - 0.72) / 0.28)     # ombre
        if (x + y * 1.0) % max(5, H // 4) < 1.2: k -= 0.10  # hachure
        r, g, b = (min(255, int(c * k)) for c in (r, g, b))
        px[x, y] = (r, g, b, a)
im.save(out)

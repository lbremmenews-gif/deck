# La barre du haut (20 déc., polir ; « trop austère ») : avant, un aplat bleu-noir. Maintenant une reliure de toile : grain fin,
# une lumière en haut, une ombre en bas, et une couture crème en tirets au-dessus du bord tremblé (comme le dos cousu du Livre).
# Part toujours de l'original (git show 90897fc:Unity/Assets/_Project/Art/UI/barre_haut_sombre.png) : relancer ne cumule rien.
#   python3 barre.py <original.png> <sortie.png>
import sys, random
import numpy as np
from PIL import Image, ImageDraw
src, out = sys.argv[1], sys.argv[2]
im = np.asarray(Image.open(src).convert('RGBA')).astype(np.float32)
H, W = im.shape[:2]
a = im[..., 3:4] / 255.0
rng = np.random.default_rng(9701)
# grain de toile : trame horizontale et verticale très fine + bruit
y, x = np.mgrid[0:H, 0:W]
weave = (np.sin(x * 1.9) * 0.5 + np.sin(y * 2.3) * 0.5) * 3.0
noise = rng.normal(0, 4.0, (H, W))
light = np.clip(1.0 - y / 30.0, 0, 1) * 14.0          # lumière en haut
shade = np.clip((y - 44) / 20.0, 0, 1) * -10.0       # ombre en bas
d = (weave + noise + light + shade)[..., None]
rgb = np.clip(im[..., :3] + d * np.array([1.0, 0.97, 1.05]), 0, 255)
res = Image.fromarray(np.concatenate([rgb, im[..., 3:4]], -1).astype(np.uint8), 'RGBA')
# la couture : tirets crème, un peu tremblés, à y ≈ 57 (au-dessus du bord tremblé qui commence vers 60)
ov = Image.new('RGBA', res.size, (0, 0, 0, 0)); dr = ImageDraw.Draw(ov)  # dessiné à part puis posé dessus (sinon les tirets percent la barre)
random.seed(9702)
xx = 6
# pas de couture sous les poches des fioles (x 1284 à 1688), ni sous les pastilles du carnet et du paquet (revue PC 23)
SKIP = [(1278, 1700), (1840, 1905)]
while xx < W - 6:
    ln = 9 + random.random() * 3
    yy = 56.5 + random.random() * 1.2
    if any(a0 - ln <= xx <= a1 for a0, a1 in SKIP): xx += ln + 7; continue
    dr.line([(xx, yy), (xx + ln, yy + random.random() * 0.8 - 0.4)], fill=(232, 218, 188, 95), width=2)
    xx += ln + 7
# un filet ocre très fin sous la lumière
dr.line([(0, 2), (W, 2)], fill=(224, 172, 53, 40), width=1)
res.alpha_composite(ov)
res.save(out)
print('barre_haut_sombre')

# Relief des cases de la grande carte (Loïc, 19 décembre : « que ça fasse moins amateur »).
# Les cases (Resources/Ui/case_tuile.png, dessinée par livrekit.js) sont un aplat blanc teinté par le jeu : vertes face cachée,
# crème une fois vues. Cet outil garde le trait d'encre tel quel et donne au blanc du dedans un peu de matière, qui passe sous la
# teinte : un grain de papier, un bord haut un peu plus clair, un bas un peu plus sombre (la case semble posée, pas peinte à plat).
# Toujours partir de la case d'origine de livrekit.js (jamais de sa propre sortie) :
#   python3 -I outils/tuile.py <case_tuile d'origine.png> <sortie.png>
import sys, random
from PIL import Image, ImageFilter
src, out = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGBA'); W, H = im.size; px = im.load()
rnd = random.Random(3110)
# le grain : un bruit doux (flouté), de -1 à 1
g = Image.new('L', (W, H)); gp = g.load()
for y in range(H):
    for x in range(W): gp[x, y] = rnd.randint(0, 255)
g = g.filter(ImageFilter.GaussianBlur(0.8)); gp = g.load()
# ce qui est « dedans » : le blanc pur de l'aplat ; sa distance au trait donne le biseau
inside = [[px[x, y][3] > 0 and min(px[x, y][:3]) > 120 for x in range(W)] for y in range(H)]   # le blanc et le bord adouci du trait
for y in range(H):
    for x in range(W):
        if not inside[y][x]: continue
        # où est le trait le plus proche, en haut et en bas (le biseau ne regarde que la verticale, comme une lumière d'en haut)
        up = next((d for d in range(1, 14) if y - d < 0 or not inside[y - d][x]), 14)
        dn = next((d for d in range(1, 14) if y + d >= H or not inside[y + d][x]), 14)
        k = 1.0
        if up < 9: k += 0.0 * (9 - up)                     # le haut reste blanc (le plus clair possible sous la teinte)
        if dn < 12: k -= 0.012 * (12 - dn) ** 1.15        # le bas s'assombrit sur 12 px (au plus -18 %)
        k -= 0.035 * (y / H)                                # et toute la case, très légèrement, vers le bas
        k += (gp[x, y] - 128) / 128 * 0.028                 # le grain : +/- 2,8 %
        r0, g0, b0, a0 = px[x, y]                          # on multiplie : le bord adouci du trait suit, sans liseré clair
        px[x, y] = (max(0, min(255, round(r0 * k))), max(0, min(255, round(g0 * k))), max(0, min(255, round(b0 * k) - 2)), a0)
im.save(out)
print('case faite', W, 'x', H)

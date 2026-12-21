# Le voile de papier sous la colonne des autres joueurs, en combat (20 déc., revue PC 20 : les nuages et l'œil rouge du décor
# passaient sous les chiffres d'armure et d'énergie). Un morceau du papier du Livre (papier.png), sans bord à l'encre,
# qui s'efface doucement sur 60 px : on lit les chiffres, le décor reste deviné autour. Neuf tranches, bord 64 (dans le .meta).
#   python3 voile.py <Resources/Ui>
import sys, os, uuid
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); out = sys.argv[1]; S = 192; F = 60
paper = Image.open(os.path.join(HERE, 'papier.png')).convert('RGB').crop((300, 200, 300 + S, 200 + S))
cream = Image.new('RGB', (S, S), (241, 233, 212)); paper = Image.blend(paper, cream, 0.55)
m = Image.new('L', (S, S), 0); ImageDraw.Draw(m).rounded_rectangle((F // 2, F // 2, S - F // 2, S - F // 2), radius=28, fill=236)
m = m.filter(ImageFilter.GaussianBlur(F / 3.2))
im = paper.convert('RGBA'); im.putalpha(m); f = os.path.join(out, 'voile_papier.png'); im.save(f, optimize=True)
meta = f + '.meta'
if not os.path.exists(meta):
    model = open(os.path.join(out, 'jouet_salem.png.meta')).read()
    import re
    model = re.sub(r'^guid: .*$', 'guid: ' + uuid.uuid4().hex, model, flags=re.M)
    model = model.replace('spriteBorder: {x: 0, y: 0, z: 0, w: 0}', 'spriteBorder: {x: 64, y: 64, z: 64, w: 64}')
    open(meta, 'w').write(model)
print('voile_papier')

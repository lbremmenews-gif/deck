# Le fond de l'écran de démarrage, peint (demande de Loïc du 12 décembre : « il faut aussi améliorer le menu principal »).
# La peinture vient de fonds.js (dossier de contrôle, titre_peint.png). Les traits d'encre de l'ancien fond (l'œil, l'échelle,
# l'enseigne de l'hôtel, l'étiquette, la ligne du sol) sont repris tels quels : même place au pixel près, le jeu pose toujours la
# pupille et les cartes des héros aux mêmes endroits.
#   node fonds.js <Resources/Decors> /tmp/fonds/ctl ch1_a   puis   python3 outils/titre.py /tmp/fonds/ctl/titre_peint.png
# (24 décembre : remplacé par titrepeint.js, qui redessine tout le fond ; ne plus lancer ce script)
import io, os, subprocess, sys
from PIL import Image

SOURCE = '4a87efe4'
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
REL = 'Unity/Assets/_Project/Art/Decors/fond_titre.png'
old = Image.open(io.BytesIO(subprocess.run(['git', '-C', ROOT, 'show', SOURCE + ':' + REL], capture_output=True, check=True).stdout)).convert('RGBA')
new = Image.open(sys.argv[1]).convert('RGBA')
# l'ancien fond n'était que des traits sur du vide (le papier du jeu passait dessous) : on les repose sur la peinture
res = Image.alpha_composite(new, old)
# le fond est passé de Art/Decors (chemin de l'original dans git) à Resources/Decors le 13 décembre (« jeu trop lourd »)
res.save(os.path.join(ROOT, REL.replace('/Art/Decors/', '/Resources/Decors/')), optimize=True)
print('fond_titre', res.size)

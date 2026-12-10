#!/bin/bash
# copie l'atelier de travail vers le dépôt (chemins rendus relatifs)
S=/home/user/cine; R=/home/user/deck/Docs/maquette-vfx/cinematiques
for f in acteurs.js cartes.js decor.js essai.js fusion.js fusionfilm.js gestes.js livre.js moteur.js victoire.js victoire2.js intro.js intro2.js introkit.js apercus.js film.sh planches.sh son_victoire.py son_fusion.py son_intro.py flip.js; do [ -f $S/$f ] && cp $S/$f $R/$f; done
sed "s#^const VFX = '/home/user/deck/Docs/maquette-vfx', HERE = __dirname;#const HERE = __dirname, VFX = require('path').resolve(__dirname, '..');#" $S/rendu.js > $R/rendu.js
python3 - <<'PY'
s=open('/home/user/cine/son.py').read()
s=s.replace("SONS = '/home/user/deck/Unity/Assets/_Project/Resources/Audio/Sons'","SONS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Unity/Assets/_Project/Resources/Audio/Sons')")
s=s.replace("MUSIQUE = '/home/user/deck/Unity/Assets/_Project/Resources/Audio/Musique'","MUSIQUE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Unity/Assets/_Project/Resources/Audio/Musique')")
open('/home/user/deck/Docs/maquette-vfx/cinematiques/son.py','w').write(s)
PY
grep -n "VFX =" $R/rendu.js | head -2; grep -n "^SONS\|^MUSIQUE" $R/son.py

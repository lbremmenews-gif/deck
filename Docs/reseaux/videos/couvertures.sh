#!/bin/bash
# ./couvertures.sh <en|fr> [dossier]    les couvertures (films/90-couvertures.js), une par vidéo, au nom de la vidéo : 1080 x 1920, JPEG
# Sort aussi la grille telle qu'un téléphone la montre (coupée en 3:4, trois de front) : <dossier>/../grille.<langue>.jpg
set -e; ICI=$(cd "$(dirname "$0")" && pwd); . "$ICI/env.sh"; export LANGUE=$1; D=${2:-/tmp/videos/couvertures/$1}; T=$(mktemp -d); mkdir -p "$D"
if node "$ICI/atelier.js" manque couvertures | grep MANQUE; then exit 1; fi
node "$ICI/atelier.js" rendre couvertures "$T" 0 1 > /dev/null; node "$ICI/atelier.js" calc V.COUV > "$T/noms.json"
python3 - "$T" "$D" "$1" <<'FIN'
import sys, json, glob, os
from PIL import Image
t, d, l = sys.argv[1:4]; noms = json.load(open(t + '/noms.json')); F = sorted(glob.glob(t + '/*.jpg')); assert len(F) == len(noms), (len(F), len(noms))
w, h = 360, 480; g = Image.new('RGB', (3 * w + 8, ((len(F) + 2) // 3) * (h + 4)), '#111')
for i, (f, n) in enumerate(zip(F, noms)):
    im = Image.open(f).convert('RGB'); im.save('%s/%s.%s.jpg' % (d, n, l), quality=93, subsampling=0); g.paste(im.crop((0, 240, 1080, 1680)).resize((w, h), Image.LANCZOS), ((i % 3) * (w + 4), (i // 3) * (h + 4)))
g.save(os.path.join(os.path.dirname(d.rstrip('/')), 'grille.%s.jpg' % l), quality=90); print(len(F), 'couvertures dans', d)
FIN
rm -rf "$T"

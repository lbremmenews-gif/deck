#!/bin/bash
# essais.sh <fichier> : une ligne par essai « nom|plan options » ; quatre à la fois, chacun donne sa planche /tmp/pl_<nom>.jpg (petites images)
N=/home/user/nuage/bin/Release/net8.0/nuage.dll
un() { nom="${1%%|*}"; reste="${1#*|}"; d=/tmp/film/$nom; rm -rf "$d"; mkdir -p "$d"; eval "timeout 100 dotnet $N $reste --sortie $d --pas ${PAS:-12} --tranche 0 --tranches 1 --taille ${T:-960x540}" > /tmp/$nom.log 2>&1; echo "== $nom : $(grep -hE '!!|^! |TOTAL' /tmp/$nom.log | head -4 | tr '\n' ' ')"; python3 - "$nom" "${COL:-6}" "${W:-1896}" <<'PY'
import sys,glob;sys.path.insert(0,'/tmp')
from pl import feuille
import io,contextlib
nom,col,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); f=sorted(glob.glob('/tmp/film/%s/*.jpg'%nom))
with contextlib.redirect_stdout(io.StringIO()): feuille(f[:48],'/tmp/pl_%s.jpg'%nom,col,w//col,78)
PY
}
export -f un; export N; grep -v '^#' "$1" | grep . | xargs -d '\n' -P 4 -I{} bash -c 'un "{}"'

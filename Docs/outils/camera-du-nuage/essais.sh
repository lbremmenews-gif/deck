#!/bin/bash
# essais.sh <fichier> : une ligne par essai « nom|plan options » ; quatre à la fois, chacun donne sa planche /tmp/pl_<nom>.jpg (petites images)
export ICI=$(cd "$(dirname "$0")" && pwd)
un() { nom="${1%%|*}"; reste="${1#*|}"; d=/tmp/film/$nom; rm -rf "$d"; mkdir -p "$d"; eval "timeout 100 dotnet $ICI/bin/Release/net8.0/nuage.dll $reste --sortie $d --pas ${PAS:-12} --tranche 0 --tranches 1 --taille ${T:-960x540}" > /tmp/$nom.log 2>&1; echo "== $nom : $(grep -hE '!!|^! |TOTAL' /tmp/$nom.log | head -4 | tr '\n' ' ')"; python3 "$ICI/feuille.py" /tmp/pl_$nom.jpg $(ls "$d"/*.jpg | head -48) > /dev/null; }
export -f un; grep -v '^#' "$1" | grep . | xargs -d '\n' -P 4 -I{} bash -c 'un "{}"'

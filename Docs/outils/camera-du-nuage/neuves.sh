#!/bin/bash
# neuves.sh <langue> [noms…] : filme les scènes de neuves.txt (petites vidéos de la page Steam, scènes absentes du trailer) à leur taille finale, 1170 x 658, 60 images par seconde,
# dans $NEUVES (~/film/neuves)/<nom>/<langue>/<image>.jpg. Compiler avec SORTIE=1 ./compile.sh (menu sans « CODES DE TRICHE »). Montage : Docs/steam/trailer/monte_neuves.py.
ICI=$(cd "$(dirname "$0")" && pwd); l=$1; shift; N=$ICI/bin/Release/net8.0/nuage.dll; mkdir -p /tmp/tourne
grep -v '^#' "$ICI/neuves.txt" | while IFS='|' read -r nom cad fen reste; do [ $# -gt 0 ] && [[ " $* " != *" $nom "* ]] && continue
 O=${NEUVES:-$HOME/film/neuves}/$nom/$l; mkdir -p "$O"; rm -f "$O"/*.jpg; s=$(date +%s)
 for i in 0 1 2 3; do ( eval "dotnet $N $reste --sortie $O --langue $l --cadres $cad --fenetres $fen --entrelace 4 --tranche $i --taille ${TAILLE:-1170x658}" < /dev/null > /tmp/tourne/neuve.$nom.$l.$i.log 2>&1 ) & done; wait
 echo "$nom $l : $(ls "$O" | grep -c jpg) images, $(( $(date +%s)-s )) s $(grep -hE '^!!' /tmp/tourne/neuve.$nom.$l.*.log | sort -u | head -2 | tr '\n' ' ')"
done; echo "FINI $l"

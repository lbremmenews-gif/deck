#!/bin/bash
# Filme le vrai jeu avec la caméra du nuage (Docs/outils/camera-du-nuage, déjà compilée), au format des vidéos.
#   ./filme.sh <langue> <prise> [prise…]    en grand : $PRISES/<prise>/<langue>/<image>.jpg (numéros du plan) et $PRISES/<prise>/sons_images.tsv
#   AJOUT=112-118 ./filme.sh <langue> <prise>  seulement ces images-là, ajoutées à ce qui est déjà filmé (une langue où la réplique dure plus longtemps : « node atelier.js manque <film> » dit lesquelles)
#   ESSAI=30 ./filme.sh <langue> <prise>…   petit essai : une image sur 30, planche dans /tmp/essai/<prise>.jpg
# prises.txt : nom|taille|cadres (image:x/y/zoom)|fenêtres (images gardées)|plan et options
ICI=$(cd "$(dirname "$0")" && pwd); . "$ICI/env.sh"; N=${CAMERA:-$TRAILER/../../outils/camera-du-nuage}/bin/Release/net8.0/nuage.dll; export JEU=${JEU:-$UNITY/}; l=$1; shift; mkdir -p /tmp/essai
for nom in "$@"; do
 ligne=$(grep "^$nom|" "$ICI/prises.txt" | head -1); [ -z "$ligne" ] && { echo "$nom : pas dans prises.txt"; continue; }; IFS='|' read -r _ taille cad fen reste <<< "$ligne"; s=$(date +%s); P=(); [ -n "$cad" ] && C="--cadres $cad" || C=""; fen=${AJOUT:-$fen}; [ -n "$fen" ] && F="--fenetres $fen" || F=""
 if [ -n "$ESSAI" ]; then O=/tmp/essai/$nom; rm -rf "$O"; mkdir -p "$O"; W=${taille%x*}; H=${taille#*x}; K=${LARGEUR:-300}; SUP="--pas $ESSAI --taille ${K}x$((H*K/W))"; T="--tranche"; else O=$PRISES/$nom/$l; [ -z "$AJOUT" ] && rm -rf "$O"; mkdir -p "$O"; SUP="--entrelace 4 --taille $taille"; T="--tranche"; fi
 for i in 0 1 2 3; do ( eval "dotnet $N $reste --sortie $O --langue $l $C $F $SUP $T $i" < /dev/null > /tmp/essai/$nom.$l.$i.log 2>&1 ) & P+=($!); done; for p in "${P[@]}"; do wait $p; done
 echo "$nom $l : $(ls "$O" | grep -c jpg) images, $(( $(date +%s)-s )) s $(grep -hE '^!!|Unhandled|rror' /tmp/essai/$nom.$l.*.log | sort -u | head -2 | tr '\n' ' ')"
 if [ -n "$ESSAI" ]; then python3 "$TRAILER/../../outils/camera-du-nuage/feuille.py" /tmp/essai/$nom.jpg $(ls $O/*.jpg | head -${MAX:-90}); elif [ ! -f "$PRISES/$nom/sons_images.tsv" ]; then d=/tmp/essai/$nom.son; mkdir -p $d; eval "dotnet $N $reste --sortie $d --langue en --compte" > $d.log 2>&1; awk -F'\t' 'BEGIN{OFS="\t"} $1>=0 {print $1,$3,$4,$5,$6,$7,$8}' $d/sons.tsv > "$PRISES/$nom/sons_images.tsv"; fi
done

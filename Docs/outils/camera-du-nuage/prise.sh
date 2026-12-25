#!/bin/bash
# prise.sh <prise> <de> <a> <plan> [options] : tourne en plein format les images de à a-1 d'un plan, en anglais et en français (LANGUES="en fr"),
# dans $PRISES (~/film/prises)/<prise>/<langue>/00000.jpg… À côté : sons_images.tsv, les bruits que le jeu a joués (image de la prise, son, volume, hauteur, retard, genre, fichier).
ICI=$(cd "$(dirname "$0")" && pwd); prise=$1; de=$2; fin=$3; plan=$4; shift 4; N=$ICI/bin/Release/net8.0/nuage.dll; P=${PRISES:-$HOME/film/prises}/$prise; s=$(date +%s); n=$((fin-de))
for l in ${LANGUES:-en fr}; do d=/tmp/tourne/$prise.$l; rm -rf "$d"; mkdir -p "$d" "$P/$l"; for i in 0 1 2 3; do dotnet $N $plan --sortie $d --langue $l --de $((de+n*i/4)) --a $((de+n*(i+1)/4)) "$@" > $d.$i.log 2>&1 & done; wait
  rm -f "$P/$l"/*.jpg; k=0; for f in $(ls $d/*.jpg | sort); do mv "$f" "$P/$l/$(printf %05d $k).jpg"; k=$((k+1)); done; echo "$prise $l : $k images sur $n"; done
d=/tmp/tourne/$prise.son; mkdir -p $d; dotnet $N $plan --sortie $d --langue en --compte "$@" > $d.log 2>&1; awk -F'\t' -v de=$de 'BEGIN{OFS="\t"} $1>=0 {print $1-de,$3,$4,$5,$6,$7,$8}' $d/sons.tsv > "$P/sons_images.tsv"
echo "$prise : $(( $(date +%s) - s )) s"

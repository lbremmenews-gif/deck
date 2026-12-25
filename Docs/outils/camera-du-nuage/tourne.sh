#!/bin/bash
# tourne.sh <plan> <nom> [options] : filme un plan avec quatre caméras à la fois (chacune son quart), puis colle le tout.
# Résultat dans $FILM (~/film) : <nom>.mp4 (presque sans perte), .sons.tsv, .reperes.tsv, et une planche /tmp/pl_<nom>.jpg
ICI=$(cd "$(dirname "$0")" && pwd); plan=$1; nom=$2; shift 2; N=$ICI/bin/Release/net8.0/nuage.dll; F=${FILM:-$HOME/film}; d=/tmp/film/$nom; rm -rf "$d"; mkdir -p "$d" "$F"
n=$(dotnet $N $plan --sortie $d --compte "$@" | tee /tmp/$nom.log | grep TOTAL | cut -d' ' -f2); grep -E "!!|! " /tmp/$nom.log | head -5; [ -z "$n" ] || [ "$n" = 0 ] && { cat /tmp/$nom.log; exit 1; }
cp $d/sons.tsv "$F/$nom.sons.tsv"; cp $d/reperes.tsv "$F/$nom.reperes.tsv"; s=$(date +%s)
for i in 0 1 2 3; do dotnet $N $plan --sortie $d --de $((n*i/4)) --a $((n*(i+1)/4)) "$@" > /tmp/$nom.$i.log 2>&1 & done; wait
ffmpeg -v error -y -framerate 60 -i $d/%05d.jpg -c:v libx264 -preset veryfast -crf 9 -pix_fmt yuv420p -color_primaries bt709 -color_trc bt709 -colorspace bt709 -vf scale=out_color_matrix=bt709:out_range=tv "$F/$nom.mp4"
echo "$nom : $n images, $(ls $d/*.jpg | wc -l) peintes, $(( $(date +%s) - s )) s"; python3 "$ICI/feuille.py" /tmp/pl_$nom.jpg $(ls $d/*.jpg | awk -v p=${PAS:-10} 'NR%p==1' | head -48)

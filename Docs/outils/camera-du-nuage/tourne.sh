#!/bin/bash
# tourne.sh <plan> <nom> [options] : filme un plan avec quatre caméras à la fois (chacune son quart), puis colle le tout.
# Résultat : /home/user/film/<nom>.mp4 (presque sans perte), .tsv (sons), .reperes, et une planche /tmp/pl_<nom>.jpg
plan=$1; nom=$2; shift 2; N=/home/user/nuage/bin/Release/net8.0/nuage.dll; d=/tmp/film/$nom; rm -rf "$d"; mkdir -p "$d" /home/user/film
n=$(dotnet $N $plan --sortie $d --compte "$@" | tee /tmp/$nom.log | grep TOTAL | cut -d' ' -f2); grep -E "!!|! " /tmp/$nom.log | head -5; [ -z "$n" ] || [ "$n" = 0 ] && { cat /tmp/$nom.log; exit 1; }
cp $d/sons.tsv /home/user/film/$nom.sons.tsv; cp $d/reperes.tsv /home/user/film/$nom.reperes.tsv; s=$(date +%s)
for i in 0 1 2 3; do dotnet $N $plan --sortie $d --de $((n*i/4)) --a $((n*(i+1)/4)) "$@" > /tmp/$nom.$i.log 2>&1 & done; wait
ffmpeg -v error -y -framerate 60 -i $d/%05d.jpg -c:v libx264 -preset veryfast -crf 9 -pix_fmt yuv420p -color_primaries bt709 -color_trc bt709 -colorspace bt709 -vf scale=out_color_matrix=bt709:out_range=tv /home/user/film/$nom.mp4
echo "$nom : $n images, $(ls $d/*.jpg | wc -l) peintes, $(( $(date +%s) - s )) s"
python3 - "$nom" "${PAS:-10}" <<'PY'
import sys,glob;sys.path.insert(0,'/tmp')
from pl import feuille
nom,pas=sys.argv[1],int(sys.argv[2]); f=sorted(glob.glob('/tmp/film/%s/*.jpg'%nom)); feuille(f[::pas][:48],'/tmp/pl_%s.jpg'%nom,6,316,76)
PY

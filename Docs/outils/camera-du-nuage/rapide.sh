#!/bin/bash
# rapide.sh <plan> <nom> [options] : essai léger d'un plan (petit format, une image sur PAS), pour juger avant de tourner en grand
plan=$1; nom=$2; shift 2; N=/home/user/nuage/bin/Release/net8.0/nuage.dll; d=/tmp/film/$nom; rm -rf "$d"; mkdir -p "$d"
for i in 0 1 2 3; do dotnet $N $plan --sortie $d --pas ${PAS:-8} --tranche $i "$@" > /tmp/$nom.$i.log 2>&1 & done; wait; grep -hE "!!|^! |TOTAL" /tmp/$nom.0.log | head -8
python3 - "$nom" "${COL:-6}" <<'PY'
import sys,glob;sys.path.insert(0,'/tmp')
from pl import feuille
nom,col=sys.argv[1],int(sys.argv[2]); f=sorted(glob.glob('/tmp/film/%s/*.jpg'%nom)); feuille(f[:60],'/tmp/pl_%s.jpg'%nom,col,1896//col,78)
PY

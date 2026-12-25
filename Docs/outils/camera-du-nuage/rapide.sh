#!/bin/bash
# rapide.sh <plan> <nom> [options] : essai léger d'un plan (petit format, une image sur PAS), pour juger avant de tourner en grand
ICI=$(cd "$(dirname "$0")" && pwd); plan=$1; nom=$2; shift 2; d=/tmp/film/$nom; rm -rf "$d"; mkdir -p "$d"
for i in 0 1 2 3; do dotnet $ICI/bin/Release/net8.0/nuage.dll $plan --sortie $d --pas ${PAS:-8} --tranche $i "$@" > /tmp/$nom.$i.log 2>&1 & done; wait; grep -hE "!!|^! |TOTAL" /tmp/$nom.0.log | head -8
python3 "$ICI/feuille.py" /tmp/pl_$nom.jpg $(ls $d/*.jpg | head -60)

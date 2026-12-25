#!/bin/bash
# image.sh <plan> <nom> "<n1 n2 n3 n4>" [options] : quelques images seulement, en plein format, dans /tmp/film/<nom>
plan=$1; nom=$2; quoi=$3; shift 3; N=$(cd "$(dirname "$0")" && pwd)/bin/Release/net8.0/nuage.dll; d=/tmp/film/$nom; mkdir -p "$d"
for i in $quoi; do dotnet $N $plan --sortie $d --de $i --a $((i+1)) "$@" > /tmp/$nom.i$i.log 2>&1 & done; wait; ls $d/*.jpg | wc -l

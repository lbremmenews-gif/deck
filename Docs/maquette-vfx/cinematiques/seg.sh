#!/bin/bash
# Rend un morceau de film en images (4 processus) : ./seg.sh <film> <dossier> <t0> <t1> '<options json>'   (SANS_GRAIN=1 devant pour sortir sans le grain)
cd "$(dirname "$0")"
FILM=$1; DIR=$2; T0=$3; T1=$4; OPT=${5:-{\}}
rm -rf "$DIR"; mkdir -p "$DIR"
for p in 0 1 2 3; do node rendu.js video "$FILM" "$DIR" "$T0" "$T1" $p 4 "$OPT" > "$DIR/log$p.txt" 2>&1 & done; wait
cat "$DIR"/log*.txt | grep -v "^images" || true
echo "$DIR : $(ls "$DIR" | grep -c jpg) images"

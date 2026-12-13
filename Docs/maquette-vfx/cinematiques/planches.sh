#!/bin/bash
# ./planches.sh <film> <nom> '<options json>' t0 t1 n [cols] [largeur] : une planche de n images entre t0 et t1 → out/<nom>.jpg
cd "$(dirname "$0")"
FILM=$1; PRE=$2; OPT=${3:-{\}}; T0=$4; T1=$5; N=$6; COLS=${7:-2}; W=${8:-960}
OUT="$PRE.jpg" node rendu.js planche "$FILM" "$T0" "$T1" "$N" "$COLS" "$W" "$OPT" 2>&1 | grep -v "^/" ; echo "out/$PRE.jpg"

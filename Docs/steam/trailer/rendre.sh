#!/bin/bash
# rendre.sh <en|fr> [f0 f1] : dessine les images f0 à f1-1 du film (5550 en tout) dans $RENDU/<langue>, sur 4 processus.
# encoder.sh les assemble ensuite avec le son. Refaire quelques images ne coûte que ces images.
l=$1; a=${2:-0}; b=${3:-5550}; cd "$(dirname "$0")"; R=${RENDU:-$HOME/rendu}; mkdir -p "$R/$l"
for i in 0 1 2 3; do LANGUE=$l node atelier.js video "$R/$l" $a $b $i 4 > "$R/$l.$i.log" 2>&1 & done; wait; cat "$R/$l".?.log; echo "$l : $(ls "$R/$l"/*.jpg | wc -l) images"

#!/bin/bash
# refaire.sh "en fr" "b0-b1 b0-b1 …" : redessine des morceaux du film donnés en temps (1 temps = 25 images), langue par langue, 4 à la fois.
cd "$(dirname "$0")"; export R=${RENDU:-$HOME/rendu}; t=(); for l in $1; do for r in $2; do f0=$(python3 -c "print(round(${r%-*}*25))"); f1=$(python3 -c "print(round(${r#*-}*25))"); n=$(( (f1-f0)/60+1 )); [ $n -gt 4 ] && n=4; for ((i=0;i<n;i++)); do t+=("$l $f0 $f1 $i $n"); done; done; done
printf '%s\n' "${t[@]}" | xargs -P 4 -L 1 bash -c 'LANGUE=$0 node atelier.js video "$R/$0" $1 $2 $3 $4' | grep -v "images en"; echo "${#t[@]} morceaux refaits"

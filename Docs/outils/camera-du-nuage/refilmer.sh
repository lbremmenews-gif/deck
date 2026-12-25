#!/bin/bash
# refilmer.sh <prise> <langue> <a-b> [a-b…] : retourne seulement ces images d'une prise de prises.txt (numérotées comme dans la prise, bornes comprises)
# et les met à la place des anciennes. Pour un mot changé dans le jeu : le reste de l'image et les sons ne bougent pas.
ICI=$(cd "$(dirname "$0")" && pwd); prise=$1; l=$2; shift 2; IFS='|' read -r nom de fin reste < <(grep "^$prise|" "$ICI/prises.txt"); [ -n "$reste" ] || { echo "prise inconnue : $prise"; exit 1; }
N=$ICI/bin/Release/net8.0/nuage.dll; O=${PRISES:-$HOME/film/prises}/$prise/$l; mkdir -p "$O"; s=$(date +%s)
for r in "$@"; do a=${r%-*}; b=${r#*-}; n=$((b-a+1)); T=$(mktemp -d)
  for i in 0 1 2 3; do x=$((a+n*i/4)); y=$((a+n*(i+1)/4)); [ $x -lt $y ] || continue
    ( mkdir "$T/$i"; eval "dotnet $N $reste --sortie $T/$i --langue $l --de $((de+x)) --a $((de+y))" > "$T/$i.log" 2>&1; k=$x; for f in $(ls "$T/$i"/*.jpg | sort); do mv "$f" "$O/$(printf %05d $k).jpg"; k=$((k+1)); done; [ $k -eq $y ] || echo "MANQUE $prise $l : arrêt à $k au lieu de $y" ) & done; wait; rm -r "$T"; done
echo "$prise $l : $* en $(( $(date +%s)-s )) s"

#!/bin/bash
# lent.sh <langue> [prises…] : les morceaux de prises.txt nommés dans lent.txt, une fois et demie plus lents et en vraies images (le jeu avance de 1/90 s par image),
# dans $LENT (~/film/lent)/<prise>/<langue>/<numéro de l'image d'origine x 1,5>.jpg. Pour les petites vidéos ralenties de la page Steam.
# DERNIERS=/chemin/de/nuage.dll : une caméra compilée avec une version du jeu qui a les derniers mini-jeux et événements, si celle-ci ne les a pas.
ICI=$(cd "$(dirname "$0")" && pwd); l=$1; shift; D=${LENT:-$HOME/film/lent}
grep -v '^#' "${LISTE:-$ICI/lent.txt}" | while IFS='|' read -r p a b; do [ $# -gt 0 ] && [[ " $* " != *" $p "* ]] && continue
 IFS='|' read -r nom de fin reste < <(grep "^$p|" "$ICI/prises.txt"); N=$ICI/bin/Release/net8.0/nuage.dll; case $p in tricycle|cube|bois|passager|seau|evt_*) N=${DERNIERS:-$N};; esac; O=$D/$p/$l; mkdir -p "$O"; s=$(date +%s); n=$(((b-a)*3/2)); k0=$((a*3/2))
 # ces mini-jeux tirent leur hasard à chaque image : on y va à vitesse normale jusqu'au morceau voulu, puis au ralenti
 case $p in tricycle|bois|seau) d=$((de+a)); x="--bascule $d";; *) d=$((de*3/2+k0)); x="";; esac
 for i in 0 1 2 3; do ( u=$((n*i/4)); w=$((n*(i+1)/4)); T=/tmp/tourne/lent.$p.$l.$a.$i; rm -rf "$T"; mkdir -p "$T"; eval "dotnet $N $reste --sortie $T --langue $l --ips 90 $x --taille ${TAILLE:-1440x810} --de $((d+u)) --a $((d+w))" < /dev/null > "$T/log" 2>&1; k=$((k0+u)); for f in $(ls $T/*.jpg | sort); do mv "$f" "$O/$(printf %05d $k).jpg"; k=$((k+1)); done; [ $k -eq $((k0+w)) ] || echo "MANQUE $p $l $a : arrêt à $k" ) & done; wait
 echo "$p $l $a : $n images, $(( $(date +%s)-s )) s"
done; echo "FINI $l"

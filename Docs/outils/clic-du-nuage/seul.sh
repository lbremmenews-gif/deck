#!/bin/bash
# seul.sh <nom> [options du jeu...] : une partie entière, seul avec trois robots (UI/SoloTest.cs), sans Unity et sans le PC.
#   ./seul.sh partie                           la grande carte, le Rat
#   ./seul.sh partie_en -deck-class crapaud -deck-en -deck-seed 7
# Journal : $CLIC/<nom>.log ; photos : $CLIC/<nom>/photos. Rend 0 si la partie va au bout, sans erreur, et si rien ne traîne d'un combat à l'autre.
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd); export DEPOT=$(cd "${DEPOT:-$RACINE}" && pwd) CLIC=${CLIC:-/tmp/clic-du-nuage}
nom=$1; shift
[[ $nom =~ ^[A-Za-z0-9_-]+$ && $nom != atelier ]] || { echo "seul.sh <nom> [options] : un nom simple, en lettres et chiffres"; exit 2; }
bash "$ICI/compile.sh" "$nom" || exit 2
sortie=$CLIC/$nom; mkdir -p "$sortie/photos"
JEU=$DEPOT/Unity/Assets/_Project/ REGLAGES=$sortie/reglages dotnet "$sortie/outil/nuage.dll" Clic --parle --max "${MAX:-3000}" --sortie "$sortie" \
  -deck-solo-test "$sortie/photos" -deck-solo-grand "$@" > "$CLIC/$nom.log" 2>&1
grep -E "\[SOLO\] (à l'écran|arrivé|DÉFAUT|BLOQUÉ|ERREUR)|essai coupé|^!!" "$CLIC/$nom.log" | cut -c1-400; echo "photos : $sortie/photos"
grep -q "\[SOLO\] arrivé à la fin : True.* erreurs : 0 " "$CLIC/$nom.log" && ! grep -qE "DÉFAUT|BLOQUÉ|^!!" "$CLIC/$nom.log"

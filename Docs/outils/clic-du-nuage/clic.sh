#!/bin/bash
# clic.sh <nom> [lots] [options du jeu...] : le vrai essai au clic du jeu (UI/ClickTest.cs), sans Unity et sans le PC.
#   ./clic.sh mj MJ                            les vingt et un mini-jeux
#   ./clic.sh deux MJ -deck-mj sacre,borgne    ces deux-là
#   ./clic.sh tout                             l'essai complet, comme « -deck-click-test » sur le PC
#   ./clic.sh tout_de -deck-de                 le même en allemand ; textes restés en français : $CLIC/<nom>/reglages/langue_manquants.txt
#   ./clic.sh tout_de -deck-de --croise 1      … en cherchant les textes qui se touchent (Croise.cs)
# Journal : $CLIC/<nom>.log ; photos : $CLIC/<nom>/photos (CLIC=/tmp/clic-du-nuage si rien n'est dit). Autre version du jeu : DEPOT=/autre/depot.
# Rend 0 si tout est bon. Plusieurs essais à la fois : sous des noms différents ; mémoire : LISEZMOI.md, « Vitesse ».
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd); export DEPOT=$(cd "${DEPOT:-$RACINE}" && pwd) CLIC=${CLIC:-/tmp/clic-du-nuage}
nom=$1; shift
[[ $nom =~ ^[A-Za-z0-9_-]+$ && $nom != atelier ]] || { echo "clic.sh <nom> [lots] [options] : un nom simple, en lettres et chiffres"; exit 2; }
lots=(); [[ $# -gt 0 && $1 != -* ]] && { lots=(-deck-click-lots "$1"); shift; }

bash "$ICI/compile.sh" "$nom" || exit 2
sortie=$CLIC/$nom; mkdir -p "$sortie/photos"

JEU=$DEPOT/Unity/Assets/_Project/ REGLAGES=$sortie/reglages dotnet "$sortie/outil/nuage.dll" Clic --parle --max "${MAX:-14000}" --sortie "$sortie" \
  -deck-click-test "$sortie/photos/essai" "${lots[@]}" "$@" > "$CLIC/$nom.log" 2>&1

# ce que cet outil ne sait pas faire (voir LISEZMOI.md) : ces échecs-là ne disent rien du jeu
CONNUS="effets d'image (legers|pleins) \(0 images|lancer avec « -deck-films »"
grep -E "\[CLIC\] fin|essai coupé" "$CLIC/$nom.log" | cut -c1-200; grep -E "ÉCHEC|^!!" "$CLIC/$nom.log" | grep -vE "$CONNUS" | cut -c1-300
grep -E "\[CROISE\]" "$CLIC/$nom.log" | cut -c1-400
echo "dont $(grep -E "ÉCHEC" "$CLIC/$nom.log" | grep -cE "$CONNUS") échec(s) dû(s) à l'outil ; photos : $sortie/photos"
grep -q "\[CLIC\] fin" "$CLIC/$nom.log" && ! grep -E "ÉCHEC|^!!" "$CLIC/$nom.log" | grep -qvE "$CONNUS"

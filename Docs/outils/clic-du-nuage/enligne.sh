#!/bin/bash
# enligne.sh <nom> [mini-jeux] [options...] : une vraie partie en ligne à deux, sans Unity, sans le PC et sans Internet.
#   ./enligne.sh deux ouija,garde --rejoue 1     ces mini-jeux en temps réel chez les deux, puis REJOUER dans le même salon, et encore un
#   ./enligne.sh tous tous                       les vingt et un mini-jeux
#   ./enligne.sh loin cube --retard 8 --accroc 7  comme par une mauvaise connexion : 130 ms de retard, une demi-seconde de silence toutes les 7 s
#   ./enligne.sh partie "" -deck-clickguest /tmp/clics   une partie courte entière : l'hôte est un robot, l'invité clique à la souris (UI/NetClickGuest.cs)
#   ./enligne.sh longue "" -deck-full 1          une longue partie entière, deux robots (« -deck-autotest », Net/OnlineGame.cs)
#   ./enligne.sh chats "" --chats 1 -deck-full 1  la Boîte de Schrödinger sort dans la partie : chacun voit sa main devenir des chats
#   ./enligne.sh retour bois --coupure 1         l'invité perd Internet en plein mini-jeu, puis revient avec le même code
#   JOUEURS=4 ./enligne.sh quatre sacre,cube     quatre joueurs, chacun sur sa machine
#   LANGUES=fr,en ./enligne.sh mixte bois        l'hôte en français, l'invité en anglais
# Un programme par joueur, tous au même pas (Reseau.cs). Journaux : $CLIC/<nom>.hote.log, .invite.log… ; photos : $CLIC/<nom>/{hote,invite}/.
# Rend 0 si tout est bon. Un mini-jeu prend 1 Go de mémoire par programme.
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd); export DEPOT=$(cd "${DEPOT:-$RACINE}" && pwd) CLIC=${CLIC:-/tmp/clic-du-nuage}
nom=$1; jeux=$2; shift 2 2>/dev/null || shift $#
[[ $nom =~ ^[A-Za-z0-9_-]+$ && $nom != atelier ]] || { echo "enligne.sh <nom> [mini-jeux] [options] : un nom simple, en lettres et chiffres"; exit 2; }
bash "$ICI/compile.sh" "$nom" || exit 2
sortie=$CLIC/$nom; port=$((20000 + RANDOM % 20000)); rejoue=0; prec=""; mj=(); [ -n "$jeux" ] && mj=(--mj "$jeux")
for o in "$@"; do [ "$prec" = --rejoue ] && rejoue=$o; prec=$o; done
joue() {  # rôle, rôle dans l'essai du jeu, héros, langue
  local parle=(); [ "${4:-fr}" = fr ] || parle=("-deck-$4")
  JEU=$DEPOT/Unity/Assets/_Project/ REGLAGES=$sortie/reglages-$1 dotnet "$sortie/outil/nuage.dll" EnLigne --parle --role "$1" --port $port --sortie "$sortie/$1" "${mj[@]}" "${reste[@]}" \
    --invites $((JOUEURS - 1)) -deck-autotest "$2" -deck-codefile "$sortie/code.txt" -deck-players $JOUEURS -deck-carte -deck-class "$3" -deck-rejouer "$rejoue" "${parle[@]}" "${jeu[@]}" > "$CLIC/$nom.$1.log" 2>&1
}
reste=(); jeu=(); for o in "$@"; do if [[ ${#jeu[@]} -gt 0 || $o == -deck* ]]; then jeu+=("$o"); else reste+=("$o"); fi; done
JOUEURS=${JOUEURS:-2}; IFS=, read -ra langue <<< "$LANGUES"; qui=(hote); joue hote host rat "${langue[0]}" & heros=(x x hibou crapaud serpent)
for ((k = 2; k <= JOUEURS; k++)); do r=invite$( ((k > 2)) && echo $((k - 1))); qui+=("$r"); joue "$r" join "${heros[k]}" "${langue[k - 1]}" & done; wait
for r in "${qui[@]}"; do echo "== $r"; grep -E "ÉCHEC|^!!|FUITE|\[LIGNE\] fin|\[AUTOTEST\] FIN" "$CLIC/$nom.$r.log" | sort | uniq -c | cut -c1-260 | head -30; done
echo "photos : $sortie/{$(IFS=,; echo "${qui[*]}")}"
fini='\[LIGNE\] fin'; [ -n "$jeux" ] || fini='\[AUTOTEST\] FIN'   # sans mini-jeux : la partie est allée jusqu'à sa dernière page
for r in "${qui[@]}"; do grep -q "$fini" "$CLIC/$nom.$r.log" && ! grep -qE "ÉCHEC|^!!|FUITE" "$CLIC/$nom.$r.log" || exit 1; done

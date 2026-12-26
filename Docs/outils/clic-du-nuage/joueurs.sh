#!/bin/bash
# joueurs.sh <nom> [options] : la partie de joueur.sh, en ligne : un programme par joueur, comme sur autant de machines, sans aucun argument d'essai (Plans.JoueurEnLigne.cs).
#   ./joueurs.sh table                                                   deux joueurs et deux robots, jusqu'au bout
#   JOUEURS=4 ./joueurs.sh quatre --max 400 --croise 1                   quatre joueurs, chacun à son rythme
#   HEROS=chien,serpent LANGUES=fr,de ./joueurs.sh mixte --graine 12     l'hôte est le Chien, en français ; l'invité est le Serpent, en allemand
#   ./joueurs.sh loin --retard 8 --accroc 7                              comme par une mauvaise connexion (enligne.sh)
#   RYTHMES=1,3 ./joueurs.sh lent                                        l'invité lit et joue trois fois plus lentement (sinon 1, 1.7, 1.3 et 2 : chacun attend un peu les autres)
# Toutes les options de joueur.sh valent ici ; celles qui forcent la partie (--evenements, --tribunal, --prison, --revelation, --fort) passent par l'hôte.
# Journaux : $CLIC/<nom>.hote.log, .invite.log… ; photos : $CLIC/<nom>/{hote,invite}. Rend 0 si la partie va au bout chez chacun, sans échec ni erreur.
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd); export DEPOT=$(cd "${DEPOT:-$RACINE}" && pwd) CLIC=${CLIC:-/tmp/clic-du-nuage}
nom=$1; shift
[[ $nom =~ ^[A-Za-z0-9_-]+$ && $nom != atelier ]] || { echo "joueurs.sh <nom> [options] : un nom simple, en lettres et chiffres"; exit 2; }
bash "$ICI/compile.sh" "$nom" || exit 2
sortie=$CLIC/$nom; port=$((20000 + RANDOM % 20000)); JOUEURS=${JOUEURS:-2}; qui=()
IFS=, read -ra langue <<< "$LANGUES"; IFS=, read -ra heros <<< "${HEROS:-rat,hibou,crapaud,serpent}"; IFS=, read -ra rythme <<< "${RYTHMES:-1,1.7,1.3,2}"
noms=("Zoé" "Maximilien XIV" "Bo" "Wilhelmina WWW")   # 14 lettres au plus : le plus long tient partout, ou l'essai le dit
for ((k = 0; k < JOUEURS; k++)); do
  r=hote; ((k > 0)) && r=invite$( ((k > 1)) && echo "$k"); qui+=("$r"); mkdir -p "$sortie/reglages-$r"
  JEU=$DEPOT/Unity/Assets/_Project/ REGLAGES=$sortie/reglages-$r dotnet "$sortie/outil/nuage.dll" JoueurEnLigne --parle --role "$( ((k > 0)) && echo invite || echo hote)" --port $port --invites $((JOUEURS - 1)) \
    --code "$sortie/code.txt" --nom "${noms[k]}" --heros "${heros[k]}" --langue "${langue[k]:-fr}" --rythme "${rythme[k]:-1}" --sortie "$sortie/$r" "$@" > "$CLIC/$nom.$r.log" 2>&1 &
done; wait
bon=0
for r in "${qui[@]}"; do
  echo "== $r"; grep -E "ÉCHEC|\[CROISE\]|\[JOUEUR\].* (temps|fin|en combat, du|message)|^!!" "$CLIC/$nom.$r.log" | cut -c1-400
  grep -q "\[JOUEUR\].* fin : partie finie, 0 échecs, 0 erreurs" "$CLIC/$nom.$r.log" && ! grep -qE "^!!|ÉCHEC" "$CLIC/$nom.$r.log" || bon=1
done
echo "photos : $sortie/{$(IFS=,; echo "${qui[*]}")}"; exit $bon

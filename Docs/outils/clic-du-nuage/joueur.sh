#!/bin/bash
# joueur.sh <nom> [options] : une partie entière comme chez un joueur, sans aucun argument d'essai (Plans.Joueur.cs) : l'aide de Salem, l'entracte, le vrai rythme.
#   ./joueur.sh vraie                                               le Rat, la grande carte, jusqu'au bout
#   ./joueur.sh vraie_de --heros serpent --graine 12 --langue de --croise 1      en allemand, en cherchant les textes qui se touchent (Croise.cs)
#   --max 120 : s'arrête là (secondes de jeu) ; --photos 1.2 : le pas des photos ; --finales 3 et --pages 4 : la fin des combats et les pages à lire, cinq images par seconde
#   --coups 10 : les coups des héros et des anges image par image, pendant les dix premières secondes de coups
#   --souvenir 1, --prison 1, --revelation 1 (gagnée par la table) ou 2, --evenements fez,cene,longue_vue,sacre : ce qu'on veut voir arrive tôt dans la partie
#   --fort 1 : la table ne meurt pas et les anges arrivent blessés, pour voir les étages du haut, le combat final gagné et la fin ; 2 : la table joue seule le combat final
#   --tribunal 1 : au premier tribunal (vers 300 s) la table désigne le possédé ; 2 : elle me désigne, ou un innocent si c'est moi le possédé
# Journal : $CLIC/<nom>.log ; photos : $CLIC/<nom>. Rend 0 si la partie va au bout, sans échec ni erreur.
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd); export DEPOT=$(cd "${DEPOT:-$RACINE}" && pwd) CLIC=${CLIC:-/tmp/clic-du-nuage}
nom=$1; shift
[[ $nom =~ ^[A-Za-z0-9_-]+$ && $nom != atelier ]] || { echo "joueur.sh <nom> [options] : un nom simple, en lettres et chiffres"; exit 2; }
bash "$ICI/compile.sh" "$nom" || exit 2
rm -rf "$CLIC/$nom/reglages"; mkdir -p "$CLIC/$nom/reglages"   # une sauvegarde neuve à chaque partie
JEU=$DEPOT/Unity/Assets/_Project/ REGLAGES=$CLIC/$nom/reglages dotnet "$CLIC/$nom/outil/nuage.dll" Joueur --parle --sortie "$CLIC/$nom" "$@" > "$CLIC/$nom.log" 2>&1
grep -E "ÉCHEC|\[CROISE\]|\[JOUEUR\].* (temps|fin|en combat, du)|^!!" "$CLIC/$nom.log" | cut -c1-400; echo "photos : $CLIC/$nom"
grep -q "\[JOUEUR\].* fin : partie finie, 0 échecs, 0 erreurs" "$CLIC/$nom.log" && ! grep -q "^!!" "$CLIC/$nom.log"

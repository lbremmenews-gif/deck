#!/bin/bash
# menu.sh <nom> [langue] : les menus du jeu, sans Unity et sans le PC. Deux programmes à la fois.
#   ./menu.sh menus          1. l'essai des menus qui est dans le jeu (« -deck-title-shots ») : accueil, réglages, Collection, héros, notes, codes de triche ;
#                            2. un vrai lancement à la souris, du message du vocal jusqu'au salon, avec le bouton du Discord à chaque arrêt.
#   ./menu.sh menus_de de    les mêmes en allemand (en, es, it, de, ru, zh)
#   ./menu.sh menus_de de --croise 1      … en cherchant les textes qui se touchent (Croise.cs)
# Journaux : $CLIC/<nom>.jeu.log et .souris.log ; photos : $CLIC/<nom>/{jeu,souris}. Rend 0 si tout est bon.
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd); export DEPOT=$(cd "${DEPOT:-$RACINE}" && pwd) CLIC=${CLIC:-/tmp/clic-du-nuage}
nom=$1; langue=${2:-fr}; shift 2 2> /dev/null || shift $#; options=("$@")
[[ $nom =~ ^[A-Za-z0-9_-]+$ && $nom != atelier ]] || { echo "menu.sh <nom> [langue] : un nom simple, en lettres et chiffres"; exit 2; }
bash "$ICI/compile.sh" "$nom" || exit 2
sortie=$CLIC/$nom; parle=(); [ "$langue" = fr ] || parle=("-deck-$langue")
joue() {  # rôle, options
  local r=$1; shift
  JEU=$DEPOT/Unity/Assets/_Project/ REGLAGES=$sortie/reglages-$r dotnet "$sortie/outil/nuage.dll" Menu --parle --sortie "$sortie/$r" "$@" "${options[@]}" > "$CLIC/$nom.$r.log" 2>&1
}
joue jeu -deck-title-shots "$sortie/jeu" "${parle[@]}" & joue souris --langue "$langue" & wait
code=0
for r in jeu souris; do
  echo "== $r : $(grep -E "^\[(TITRE|MENU)\]" "$CLIC/$nom.$r.log" | grep -vc "\] fin") contrôles"; grep -E "ÉCHEC|^!!|\[MENU\] fin|\[CROISE\]" "$CLIC/$nom.$r.log" | cut -c1-300
  grep -q "\[MENU\] fin.* 0 échecs, 0 erreurs" "$CLIC/$nom.$r.log" && ! grep -qE "ÉCHEC|^!!" "$CLIC/$nom.$r.log" || code=1
done
echo "photos : $sortie/{jeu,souris}"; exit $code

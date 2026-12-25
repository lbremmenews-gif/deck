#!/bin/bash
# ecrans.sh : tous les écrans du jeu, dans chaque langue, sans Unity ni le PC. Mode d'emploi : LISEZMOI.md.
#   ./ecrans.sh compile                        le jeu de ce dépôt et la caméra du nuage (une à deux minutes ; à refaire quand le code change)
#   ./ecrans.sh lots es [S FO MJ...]           l'essai au clic en espagnol ; ce que montre chaque écran s'écrit dans $RELEVES/es
#   ./ecrans.sh voir es FO 4152,4776 [52,53]   peint ces moments (« FO/suivi/… n4152 » dans compare.py), et ces photos de l'essai (« n52 »)
# RELEVES=/tmp/ecrans-langue, P=3 lots à la fois (2 à 4 Go de mémoire chacun), DEPOT=une autre version du jeu.
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../../.." && pwd); export DEPOT=$(cd "${DEPOT:-$RACINE}" && pwd) RELEVES=${RELEVES:-/tmp/ecrans-langue}
export JEU=$DEPOT/Unity/Assets/_Project/
CAMERA=9fa929599c95fac01a21bea2888248e89b98fa7e   # la version de la caméra du nuage (branche claude/project-thread-wz5vjs) que releve.patch connaît
TOUS="O I BEAU V Y X R9 RV CH N PG FR MJ M F B D P W C S T U H E J FO DI L R K Q PRI Z ENL TR AN DEBUT CU FD VX CUIR FI YX CF TC PO MP"

jouer() { # jouer <langue> <lot> <dossier> [options de la caméra]
  local l=$1 lot=$2 d=$3; shift 3
  REGLAGES=$d/reglages timeout "${TEMPS:-900}" dotnet "$RELEVES/outil/nuage.dll" Clics --parle --releve --suivre 12 --ips 30 --max 14000 --langue "$l" --sortie "$d" "$@" \
    -deck-click-test "$d/clic" -deck-click-lots "$lot" $([ "$l" != fr ] && echo "-deck-$l") > "$d/journal.log" 2>&1
}
un() { local d=$RELEVES/$1/$2 t=$SECONDS; rm -rf "$d"; mkdir -p "$d"; jouer "$1" "$2" "$d"; echo "$1 $2 : $((SECONDS - t)) s ; $(grep -E '\[CLIC\] fin' "$d/journal.log" | cut -c1-120)"; }
export -f jouer un

case $1 in
  compile)
    a=$RELEVES/atelier; rm -rf "$a" "$RELEVES/outil"; mkdir -p "$a"
    git -C "$RACINE" cat-file -e "$CAMERA^{commit}" 2> /dev/null || { echo "La caméra du nuage n'est pas là. La chercher : git fetch --depth 1 origin $CAMERA"; exit 2; }
    git -C "$RACINE" archive "$CAMERA" Docs/outils/camera-du-nuage | tar -x --strip-components=3 -C "$a" && patch -s -p4 -d "$a" < "$ICI/releve.patch" && bash "$a/compile.sh" 30 && cp -r "$a/bin/Release/net8.0" "$RELEVES/outil";;
  lots) l=$2; shift 2; printf '%s\n' ${@:-$TOUS} | xargs -P "${P:-3}" -I{} bash -c "un $l {}";;
  voir) d=$RELEVES/vu/$2/$3; mkdir -p "$d"; jouer "$2" "$3" "$d" $([ "${4:--}" != - ] && echo "--peindre $4") $([ -n "$5" ] && echo "--photos $5"); ls "$d"/peint/*.jpg "$d"/n*.jpg 2> /dev/null;;
  *) sed -n '2,7p' "$0"; exit 2;;
esac

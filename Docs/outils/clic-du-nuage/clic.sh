#!/bin/bash
# clic.sh <nom> [lots] [options du jeu...] : le vrai essai au clic du jeu (UI/ClickTest.cs), sans Unity et sans le PC.
#   ./clic.sh mj MJ                            les vingt mini-jeux
#   ./clic.sh deux MJ -deck-mj sacre,borgne    ces deux-là
#   ./clic.sh tout                             l'essai complet, comme « -deck-click-test » sur le PC
# Journal : $CLIC/<nom>.log ; photos : $CLIC/<nom>/photos (CLIC=/tmp/clic-du-nuage si rien n'est dit). Autre version du jeu : DEPOT=/autre/depot.
# Rend 0 si tout est bon. Plusieurs essais à la fois : sous des noms différents, deux ou trois au plus (2 à 4 Go de mémoire chacun).
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd); DEPOT=$(cd "${DEPOT:-$RACINE}" && pwd) || exit 2
CLIC=${CLIC:-/tmp/clic-du-nuage}; BRANCHE=${BRANCHE:-origin/claude/project-thread-wz5vjs}   # là où est la caméra du nuage tant qu'elle n'est pas dans ce dépôt
nom=$1; shift
[[ $nom =~ ^[A-Za-z0-9_-]+$ && $nom != atelier ]] || { echo "clic.sh <nom> [lots] [options] : un nom simple, en lettres et chiffres"; exit 2; }
lots=(); [[ $# -gt 0 && $1 != -* ]] && { lots=(-deck-click-lots "$1"); shift; }

# une copie de la caméra du nuage, adaptée à l'essai et compilée avec ce jeu ; chaque essai emporte la sienne, on peut en lancer un autre tout de suite
atelier=$CLIC/atelier; camera=$RACINE/Docs/outils/camera-du-nuage; mkdir -p "$atelier"; exec 9> "$CLIC/verrou"; flock 9; rm -f "$atelier"/*.cs
if [ -d "$camera" ]; then cp "$camera"/*.cs "$camera"/nuage.csproj "$camera"/compile.sh "$camera"/durees.txt "$atelier"/
elif git -C "$RACINE" rev-parse -q --verify "$BRANCHE" > /dev/null; then git -C "$RACINE" archive "$BRANCHE" Docs/outils/camera-du-nuage | tar -x --strip-components=3 -C "$atelier"
else echo "La caméra du nuage n'est pas là. La chercher : git fetch --depth 1 origin ${BRANCHE#origin/}:refs/remotes/$BRANCHE"; exit 2; fi
python3 -I "$ICI/adapte.py" "$atelier" && cp "$ICI/Plans.Clic.cs" "$atelier"/ && DEPOT=$DEPOT bash "$atelier/compile.sh" 30 || exit 2
sortie=$CLIC/$nom; rm -rf "$sortie"; mkdir -p "$sortie/photos"; cp -r "$atelier/bin/Release/net8.0" "$sortie/outil"; flock -u 9

JEU=$DEPOT/Unity/Assets/_Project/ REGLAGES=$sortie/reglages dotnet "$sortie/outil/nuage.dll" Clic --parle --max "${MAX:-14000}" --sortie "$sortie" \
  -deck-click-test "$sortie/photos/essai" "${lots[@]}" "$@" > "$CLIC/$nom.log" 2>&1

# ce que cet outil ne sait pas faire (voir LISEZMOI.md) : ces échecs-là ne disent rien du jeu
CONNUS="effets d'image (legers|pleins) \(0 images|lancer avec « -deck-films »"
grep -E "\[CLIC\] fin|essai coupé" "$CLIC/$nom.log" | cut -c1-200; grep -E "ÉCHEC|^!!" "$CLIC/$nom.log" | grep -vE "$CONNUS" | cut -c1-300
echo "dont $(grep -E "ÉCHEC" "$CLIC/$nom.log" | grep -cE "$CONNUS") échec(s) dû(s) à l'outil ; photos : $sortie/photos"
grep -q "\[CLIC\] fin" "$CLIC/$nom.log" && ! grep -E "ÉCHEC|^!!" "$CLIC/$nom.log" | grep -qvE "$CONNUS"

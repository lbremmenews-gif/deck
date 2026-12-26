#!/bin/bash
# compile.sh <nom> : l'outil des essais, compilé avec le jeu de $DEPOT dans $CLIC/<nom>/outil. Appelé par clic.sh, menu.sh et enligne.sh.
# C'est une copie de la « caméra du nuage » (Docs/outils/camera-du-nuage), adaptée aux essais par adapte.py. Chaque essai emporte la sienne :
# on peut en lancer un autre tout de suite.
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd)
# La caméra du nuage, tant qu'elle n'est pas dans ce dépôt : cette version de la branche claude/project-thread-wz5vjs, celle que adapte.py connaît.
# Une plus récente : CAMERA=origin/claude/project-thread-wz5vjs ./clic.sh … ; si tout passe, l'écrire ici.
CAMERA=${CAMERA:-9fa929599c95fac01a21bea2888248e89b98fa7e}
atelier=$CLIC/atelier; camera=$RACINE/Docs/outils/camera-du-nuage; mkdir -p "$atelier"; exec 9> "$CLIC/verrou"; flock 9; rm -f "$atelier"/*.cs
if [ -d "$camera" ]; then cp "$camera"/*.cs "$camera"/*.py "$camera"/nuage.csproj "$camera"/compile.sh "$camera"/durees.txt "$atelier"/
elif git -C "$RACINE" cat-file -e "$CAMERA^{commit}" 2> /dev/null; then git -C "$RACINE" archive "$CAMERA" Docs/outils/camera-du-nuage | tar -x --strip-components=3 -C "$atelier"
else echo "La caméra du nuage n'est pas là. La chercher : git fetch --depth 1 origin ${CAMERA#origin/}"; exit 2; fi
python3 -I "$ICI/adapte.py" "$atelier" "$DEPOT" && cp "$ICI"/*.cs "$atelier"/ && bash "$atelier/compile.sh" 30 9>&- || exit 2   # sans le verrou : le serveur de compilation reste en vie et le garderait
rm -rf "$CLIC/$1"; mkdir -p "$CLIC/$1"; cp -r "$atelier/bin/Release/net8.0" "$CLIC/$1/outil"

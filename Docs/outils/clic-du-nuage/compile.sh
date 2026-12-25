#!/bin/bash
# compile.sh <nom> : l'outil des essais, compilé avec le jeu de $DEPOT dans $CLIC/<nom>/outil. Appelé par clic.sh et enligne.sh.
# C'est une copie de la « caméra du nuage » (Docs/outils/camera-du-nuage), adaptée aux essais par adapte.py. Chaque essai emporte la sienne :
# on peut en lancer un autre tout de suite.
ICI=$(cd "$(dirname "$0")" && pwd); RACINE=$(cd "$ICI/../../.." && pwd)
BRANCHE=${BRANCHE:-origin/claude/project-thread-wz5vjs}   # là où est la caméra du nuage tant qu'elle n'est pas dans ce dépôt
atelier=$CLIC/atelier; camera=$RACINE/Docs/outils/camera-du-nuage; mkdir -p "$atelier"; exec 9> "$CLIC/verrou"; flock 9; rm -f "$atelier"/*.cs
if [ -d "$camera" ]; then cp "$camera"/*.cs "$camera"/nuage.csproj "$camera"/compile.sh "$camera"/durees.txt "$atelier"/
elif git -C "$RACINE" rev-parse -q --verify "$BRANCHE" > /dev/null; then git -C "$RACINE" archive "$BRANCHE" Docs/outils/camera-du-nuage | tar -x --strip-components=3 -C "$atelier"
else echo "La caméra du nuage n'est pas là. La chercher : git fetch --depth 1 origin ${BRANCHE#origin/}:refs/remotes/$BRANCHE"; exit 2; fi
python3 -I "$ICI/adapte.py" "$atelier" "$DEPOT" && cp "$ICI"/*.cs "$atelier"/ && bash "$atelier/compile.sh" 30 9>&- || exit 2   # sans le verrou : le serveur de compilation reste en vie et le garderait
rm -rf "$CLIC/$1"; mkdir -p "$CLIC/$1"; cp -r "$atelier/bin/Release/net8.0" "$CLIC/$1/outil"

#!/bin/bash
# Vérifie que les scripts du jeu Unity compilent, sans Unity ni le PC : bash Docs/outils/verif-unity/verif.sh
# (dotnet 8 : apt-get install -y dotnet-sdk-8.0). Les bibliothèques d'Unity viennent de NuGet (Unity 2021.3 : une fonction plus récente
# peut manquer) ; TextMeshPro, l'Input System et, pour Scripts/Net, Netcode et les services en ligne sont remplacés par de faux types (Faux*.cs). Une erreur dans ces fichiers-là, ou
# « ne contient pas de définition » sur un de ces types, veut dire que le faux est à compléter. CanvasRenderer.GetMesh n'existe
# que dans Unity 6 : sa ligne est ignorée, comme celle de Resolution.refreshRateRatio. Unity garde le dernier mot.
set -e
ICI="$(cd "$(dirname "$0")" && pwd)"; DEPOT="$(cd "$ICI/../../.." && pwd)"; LIBS="${LIBS:-/tmp/verif-unity}"
mkdir -p "$LIBS/m" "$LIBS/u" "$LIBS/p"
[ -d "$LIBS/m/lib" ] || { curl -sfLo "$LIBS/m.zip" https://api.nuget.org/v3-flatcontainer/unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg; unzip -qo "$LIBS/m.zip" -d "$LIBS/m"; }
[ -d "$LIBS/u/lib" ] || { curl -sfLo "$LIBS/u.zip" https://api.nuget.org/v3-flatcontainer/unity3d.unityengine.ui/2020.3.21/unity3d.unityengine.ui.2020.3.21.nupkg; unzip -qo "$LIBS/u.zip" -d "$LIBS/u"; }
cp "$ICI/verif.csproj" "$LIBS/p/"; cd "$LIBS/p"
dotnet build -v q --nologo -p:Depot="$DEPOT" -p:Libs="$LIBS" -p:Ici="$ICI" > "$LIBS/sortie.txt" 2>&1 || true
grep -E "error [A-Z]+[0-9]+" "$LIBS/sortie.txt" | grep -v "'CanvasRenderer' does not contain a definition for 'GetMesh'" | grep -v "'Resolution' does not contain a definition for 'refreshRateRatio'" | sed 's/ \[[^[]*$//; s#^.*/##' | sort -u > "$LIBS/erreurs.txt" || true
if [ -s "$LIBS/erreurs.txt" ]; then cat "$LIBS/erreurs.txt"; exit 1; fi
if grep -qE "GetMesh|verif\.dll|Build succeeded" "$LIBS/sortie.txt"; then echo "Tout compile."; else cat "$LIBS/sortie.txt"; exit 1; fi

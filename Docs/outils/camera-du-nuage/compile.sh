#!/bin/bash
# compile.sh : compile la caméra du nuage avec le code du jeu de ce dépôt (autre dépôt : DEPOT=/chemin/du/depot). Les erreurs triées sont dans /tmp/err.txt.
cd "$(dirname "$0")" || exit 1
# les mots peints dans les images (UI/LocArt.cs) se copient avec la carte graphique : ici, une version pour Skia, refaite à chaque fois
j=${DEPOT:-$PWD/../../..}; rm -f LocArt.cs; [ -f "$j/Unity/Assets/_Project/Scripts/UI/LocArt.cs" ] && python3 locart.py "$j" LocArt.cs
# SORTIE=1 : le menu de la version de sortie, sans « CODES DE TRICHE » (petites vidéos de la page Steam)
if [ "$SORTIE" = 1 ]; then mkdir -p obj/sortie; sed 's/CheatMenu => true/CheatMenu => false/' "$j/Unity/Assets/_Project/Scripts/UI/TitleMenu.Cheats.cs" > obj/sortie/TitleMenu.Cheats.cs; fi
dotnet build -c Release -v q --nologo ${DEPOT:+-p:Depot="$DEPOT"} > /tmp/b1.txt 2>&1; grep -oE "[A-Za-z.0-9_]+\.cs\([0-9]+,[0-9]+\): error CS[0-9]+: .*" /tmp/b1.txt | sed 's/ \[\/.*//' | sort -u > /tmp/err.txt; n=$(wc -l < /tmp/err.txt); echo "$n erreurs"; head -${1:-25} /tmp/err.txt | cut -c1-330
[ "$n" = 0 ]

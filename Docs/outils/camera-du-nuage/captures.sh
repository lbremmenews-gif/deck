#!/bin/bash
# captures.sh <dossier> [langues] [noms…] : les captures d'écran de la page Steam (captures.txt), en 1920 x 1080, dans <dossier>/<nom>_<langue de Steam>.jpg. Quatre programmes à la fois, 90 secondes pour tout en deux langues.
# Le jeu filmé est celui avec lequel la caméra a été compilée : même dépôt dans JEU=/le/depot/Unity/Assets/_Project/ (ce dépôt par défaut).
export ICI=$(cd "$(dirname "$0")" && pwd) D=${1:?dossier}; L=${2:-en fr}; shift 2; mkdir -p "$D" /tmp/captures; export TRAITS=/tmp/captures/jardin.traits; python3 "$ICI/traits.py" jardin > "$TRAITS"
un() { IFS='|' read -r nom n reste <<< "$1"; case $2 in en) s=english;; fr) s=french;; de) s=german;; es) s=spanish;; it) s=italian;; ru) s=russian;; zh) s=schinese;; *) s=$2;; esac
  d=/tmp/captures/$nom.$2; rm -rf "$d"; mkdir -p "$d"; eval "dotnet $ICI/bin/Release/net8.0/nuage.dll $reste --langue $2 --sortie $d --fenetres $n-$((n+1)) --taille 1920x1080" > "$d.log" 2>&1
  mv "$d/$(printf %05d "$n").jpg" "$D/${nom}_$s.jpg" && echo "${nom}_$s : $(grep -oE '[0-9]+ erreurs du jeu' "$d.log")"; }
export -f un; grep -v '^#' "$ICI/captures.txt" | grep . | while read -r x; do [ $# = 0 ] || [[ " $* " == *" ${x%%|*} "* ]] || continue; for l in $L; do printf '%s\0%s\0' "$x" "$l"; done; done | xargs -0 -n 2 -P 4 bash -c 'un "$0" "$1"'

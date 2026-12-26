#!/bin/bash
# filmer.sh <nom...> : filme les prises de prises.txt avec le vrai jeu, en anglais, et en fait des gifs pour #sneak-peeks (dans $GIFS, ~/peek/gifs)
#   PLANCHE=1 : seulement une planche de vignettes, rapide, pour choisir les fenêtres (/tmp/peek/<nom>.jpg)
# Plusieurs lignes du même nom se suivent dans le même gif. Il faut l'atelier : ./installer.sh, une fois par machine.
ICI=$(cd "$(dirname "$0")" && pwd); A=${ATELIER:-$HOME/peek}; N=$A/camera/bin/Release/net8.0/nuage.dll; export JEU=${JEU:-$A/jeu/Unity/Assets/_Project/}; G=${GIFS:-$A/gifs}; mkdir -p "$G" /tmp/peek
[ -f "$N" ] || { echo "pas de caméra : lance d'abord ./installer.sh"; exit 1; }
if [ -n "$PLANCHE" ]; then taille=480x270; pas=${PAS:-45}; else taille=1600x900; pas=3; fi
for nom in "$@"; do
  grep -q "^$nom|" "$ICI/prises.txt" || { echo "$nom : pas dans prises.txt"; continue; }
  d=/tmp/peek/f_$nom; rm -rf "$d"; k=0; s=$(date +%s)
  while IFS='|' read -r _ cadres fenetres langue reste <&3; do
    k=$((k + 1)); t=$(printf '%s/%02d' "$d" $k); mkdir -p "$t"; p=()
    opts=(); [ -n "$cadres" ] && opts+=(--cadres "$cadres"); [ -n "$fenetres" ] && [ -z "$PLANCHE" ] && opts+=(--fenetres "$fenetres")
    for i in 0 1 2 3; do eval "dotnet $N $reste --sortie $t --langue ${langue:-en} --taille $taille --pas $pas --tranche $i ${opts[*]@Q}" < /dev/null > /tmp/peek/$nom.$i.log 2>&1 & p+=($!); done; wait "${p[@]}"
    grep -hE '^!!|plan inconnu|non atteint|! rien|! pas en main' /tmp/peek/$nom.*.log | sort -u | head -3
  done 3< <(grep "^$nom|" "$ICI/prises.txt")
  echo "$nom : $(find "$d" -name '*.jpg' | wc -l) images, $(( $(date +%s) - s )) s"
  if [ -n "$PLANCHE" ]; then python3 -B "$ICI/planche.py" /tmp/peek/$nom.jpg "$d"/*/*.jpg; continue; fi
  while [ "$(jobs -rp | wc -l)" -ge 3 ]; do sleep 1; done   # trois gifs à la fois au plus, pendant que la caméra tourne
  python3 -B "$ICI/gif.py" "$d" "$G/$nom.gif" &
done; wait

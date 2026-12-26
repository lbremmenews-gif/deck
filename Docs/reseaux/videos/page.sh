#!/bin/bash
# ./page.sh [dossier] [numéros…]    la page où Loïc regarde les vidéos : copies légères (720 x 1280), vignettes des couvertures, polices
# Sans numéro : toutes. Avec : celles-là seulement (./page.sh ~/page-suite 12 13 14).
# Ne refait que ce qui manque ou a changé. Une vidéo neuve : l'ajouter d'abord à la liste V de page/index.html.
set -e; ICI=$(cd "$(dirname "$0")" && pwd); . "$ICI/env.sh"
export LIVREES=${LIVREES:-/mnt/project-files/reseaux/videos} P=${1:-$HOME/page-videos}; shift || true
# une page en ligne pèse 256 Mio au plus, tout compris. Trop lourd : monter « crf » d'un cran (environ 7 % de moins) et refaire les plus lourdes en effaçant leurs copies (v/<n>-<langue>.mp4)
# Une copie plus récente que la vidéo livrée est gardée, quel que soit le réglage avec lequel elle a été faite
export REGLAGE=${REGLAGE:-"-preset medium -tune animation -crf 32 -maxrate 2800k -bufsize 5600k -profile:v high -level 4.0 -g 240"}
TOUS=$(grep -oE "^  \['[0-9]{2}'" "$ICI/page/index.html" | grep -oE '[0-9]{2}'); N=${*:-$TOUS}
mkdir -p "$P"/{c,f,v,.images}; cp "$ICI/page/OFL.txt" "$P/f/"
sed "s/^const MONTRE = \[\]/const MONTRE = [$([ $# = 0 ] || printf "'%s'," "$@")]/" "$ICI/page/index.html" > "$P/index.html"
cp "$UNITY/Art/Fonts/MelchisedecTitre-SemiBold.ttf" "$P/f/titre.ttf"; cp "$UNITY/Art/Fonts/MelchisedecTexte-Bold.ttf" "$P/f/texte.ttf"
nom() { local b; b=$(basename "$1"); b=${b%.*}; echo "${b%%-*}-${b##*.}"; }   # 04-l-epee-trop-forte.fr.mp4 : 04-fr
image() { ffmpeg -v error -i "$1" -map 0:v -c copy -f md5 - </dev/null; }                      # l'empreinte des images seules
video() {   # $1 : la vidéo livrée. Si seul le son a changé, on garde les images de la copie et on ne refait que le son
  local n o m; n=$(nom "$1"); o="$P/v/$n.mp4"; [ -s "$o" ] && [ ! "$1" -nt "$o" ] && return 0; m="$(image "$1") $REGLAGE"
  if [ -s "$o" ] && [ "${m%% *}" = "$(cut -d' ' -f1 "$P/.images/$n" 2>/dev/null)" ]; then ffmpeg -v error -y -i "$o" -i "$1" -map 0:v -map 1:a -c:v copy -c:a aac -b:a 128k -ar 48000 -movflags +faststart "$o.part.mp4" </dev/null && mv "$o.part.mp4" "$o"; return; fi
  ffmpeg -v error -y -threads 1 -i "$1" -vf "scale=720:1280:flags=lanczos,format=yuv420p" -c:v libx264 -threads 2 $REGLAGE \
    -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv -c:a aac -b:a 128k -ar 48000 -movflags +faststart "$o.part.mp4" </dev/null && mv "$o.part.mp4" "$o" && echo "$m" > "$P/.images/$n"
}
vignette() { local o="$P/c/$(nom "$1").jpg"; [ -s "$o" ] && [ ! "$1" -nt "$o" ] || ffmpeg -v error -y -i "$1" -vf scale=540:960:flags=lanczos -q:v 3 "$o" </dev/null; }
export -f nom image video vignette
for n in $N; do ls "$LIVREES"/couvertures/{en,fr}/"$n"-*.jpg; done | xargs -P 3 -I{} bash -c 'vignette "$1"' _ {}
for n in $N; do ls "$LIVREES"/{en,fr}/"$n"-*.mp4; done | xargs -P 3 -I{} bash -c 'video "$1"' _ {}
# ce que la page nomme doit exister dans les deux langues
for n in $N; do for l in en fr; do for f in "c/$n-$l.jpg" "v/$n-$l.mp4"; do [ -s "$P/$f" ] || { echo "MANQUE $f"; exit 1; }; done; done; done
T=$(cat "$P"/index.html "$P"/{c,f,v}/* | wc -c); echo "$P : $(ls "$P/v" | wc -l) vidéos, $((T / 1048576)) Mio"; [ "$T" -lt 268435456 ] || { echo "TROP LOURD pour une seule page : 256 Mio au plus"; exit 1; }

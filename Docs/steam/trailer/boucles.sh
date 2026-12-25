#!/bin/bash
# boucles.sh [nom…] : les petites vidéos de la page Steam (boucles.js), sans texte ajouté, 1170 x 500 à 60 images par seconde.
# Pour chacune : MP4 et WebM (Steam accepte les deux ; moins de 5 Mo chacune, moins de 15 Mo par page), et un GIF de 540 px de large (Discord, réseaux).
# Les deux boucles sans aucun mot (1-oeil et 9-toi) ne sont faites qu'une fois. LANGUES="fr" : une seule langue. SORTIE : le dossier d'arrivée. GARDE=1 : ne redessine pas les images déjà là.
cd "$(dirname "$0")"; R=${RENDU:-$HOME/rendu}/boucles; S=${SORTIE:-$HOME/rendu/petites-videos}; noms=${*:-$(node atelier.js boucles | cut -d' ' -f1)}
for n in $noms; do for l in ${LANGUES:-en fr}; do
  s=$l; g=$n-$l; case $n in 1-oeil|9-toi) [ $l = fr ] && continue; s=sans-texte; g=$n;; esac; d=$R/$n.$l; mkdir -p "$S/$s" "$S/gif"
  if [ -z "$GARDE" ] || [ ! -d "$d" ]; then rm -rf "$d"; for i in 0 1 2 3; do MUET=1 LANGUE=$l node atelier.js boucle $n "$d" $i 4 > /dev/null & done; wait; fi
  e="-framerate 60 -i $d/%05d.jpg -an"; c="scale=in_range=pc:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p"; t="-colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv"
  ffmpeg -y -loglevel error $e -vf "$c" -c:v libx264 -preset slow -crf ${CRF:-25} -profile:v high $t -movflags +faststart "$S/$s/$n.mp4" &
  ffmpeg -y -loglevel error $e -vf "$c" -c:v libvpx-vp9 -crf ${CRF_WEBM:-44} -b:v 0 -row-mt 1 -cpu-used 4 $t "$S/$s/$n.webm" &
  ffmpeg -y -loglevel error $e -vf "fps=${IPS_GIF:-15},scale=540:-2:flags=lanczos,split[a][b];[a]palettegen=max_colors=${COULEURS_GIF:-96}:stats_mode=diff[p];[b][p]paletteuse=dither=none:diff_mode=rectangle" -loop 0 "$S/gif/$g.gif" &
  wait; echo "$n $s : $(ls "$d" | wc -l) images, mp4 $(du -k "$S/$s/$n.mp4" | cut -f1) Ko, webm $(du -k "$S/$s/$n.webm" | cut -f1) Ko, gif $(du -k "$S/gif/$g.gif" | cut -f1) Ko"
  [ $(ls "$d" | wc -l) -lt 720 ] || echo "ATTENTION : $n dure 12 s ou plus, trop long pour la description Steam"
done; done

#!/bin/bash
# ./raccord.sh <film> <en|fr> [image]    ne refait que la fin d'une vidéo déjà encodée (/tmp/videos/<film>.<langue>.mp4) : les images à partir de celle que la fin change, puis tout le son.
# Le début est recopié tel quel jusqu'à la dernière image clé d'avant : rien n'est encodé deux fois. [image] : la première image changée (par défaut : film.appel.des).
set -e; ICI=$(cd "$(dirname "$0")" && pwd); . "$ICI/env.sh"; F=$1; export LANGUE=$2 SORTIE=${SORTIE:-/tmp/videos}; V=$SORTIE/$F.$LANGUE.mp4; T=$SORTIE/raccord/$F.$LANGUE; rm -rf "$T"; mkdir -p "$T/i"
read -r D N <<< "$(node "$ICI/atelier.js" calc "V.films['$F'].appel.des + ' ' + V.films['$F'].images" | tr -d '"')"; D=${3:-$D}
AVANT=$(ffprobe -v error -select_streams v -count_packets -show_entries stream=nb_read_packets -of csv=p=0 "$V")
K=$(ffprobe -v error -select_streams v -skip_frame nokey -show_entries frame=pts_time -of csv=p=0 "$V" | tr -d ',' | awk -v d=$D '{k = int($1 * 60 + 0.5); if (k <= d - 4) m = k} END {print m}'); [ "$K" -lt "$AVANT" ] || { echo "image clé introuvable"; exit 1; }
P=(); for k in 0 1 2 3; do node "$ICI/atelier.js" rendre "$F" "$T/i" $k 4 $K $N > "$T/$k.log" 2>&1 & P+=($!); done; for p in "${P[@]}"; do wait $p || { cat "$T"/*.log; exit 1; }; done; if grep -hq 'image absente\|ERR' "$T"/*.log; then grep -h 'image absente\|ERR' "$T"/*.log | sort -u | head; exit 1; fi
MAXI=$((62000000 * 8 * 60 / N / 1000 - 320))
ffmpeg -v error -y -framerate 60 -start_number $K -i "$T/i/%05d.jpg" -vf "scale=in_range=full:out_range=tv:out_color_matrix=bt709:flags=accurate_rnd,format=yuv420p" -c:v libx264 -preset medium -crf 17 -maxrate ${MAXI}k -bufsize $((MAXI * 2))k -pix_fmt yuv420p -profile:v high -g 120 -bf 2 -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv "$T/fin.mp4"
ffmpeg -v error -y -i "$V" -map 0:v -c copy -frames:v $K "$T/debut.mp4"
e() { ffprobe -v error -select_streams v -show_entries stream=extradata_hash,level,profile -show_data_hash md5 -of csv=p=0 "$1"; }; [ "$(e "$T/debut.mp4")" = "$(e "$T/fin.mp4")" ] || echo "! réglages d'encodage différents : $(e "$T/debut.mp4") / $(e "$T/fin.mp4")"
printf "file '%s'\nfile '%s'\n" "$T/debut.mp4" "$T/fin.mp4" > "$T/liste.txt"; ffmpeg -v error -y -f concat -safe 0 -i "$T/liste.txt" -map 0:v -c copy "$T/images.mp4"
python3 "$ICI/son.py" "$F" "$LANGUE"
mkdir -p "$SORTIE/avant-steam"; [ -f "$SORTIE/avant-steam/$F.$LANGUE.mp4" ] || cp "$V" "$SORTIE/avant-steam/$F.$LANGUE.mp4"
ffmpeg -v error -y -i "$T/images.mp4" -i "$SORTIE/$F.$LANGUE.wav" -map 0:v -map 1:a -c:v copy -c:a aac -b:a 320k -ar 48000 -movflags +faststart "$T/tout.mp4"
ffmpeg -v error -y -i "$T/images.mp4" -i "$SORTIE/$F.$LANGUE.bruitages.wav" -map 0:v -map 1:a -c:v copy -c:a aac -b:a 320k -ar 48000 -movflags +faststart "$T/bruitages.mp4"
# chaque image à sa place : autant d'images que prévu, un soixantième de seconde entre chacune
ffprobe -v error -select_streams v -show_entries packet=pts_time -of csv=p=0 "$T/tout.mp4" | tr -d ',' | sort -g | awk -v n=$N 'NR > 1 {d = $1 - a; if (d < 0.0160 || d > 0.0173) f++} {a = $1} END {if (NR != n || f) {print "! " NR " images pour " n ", " f + 0 " écarts"; exit 1}}'
mv "$T/tout.mp4" "$V"; mv "$T/bruitages.mp4" "$SORTIE/$F.$LANGUE.bruitages.mp4"; rm -rf "$T"; echo "$F $LANGUE : début recopié jusqu'à $K, fin refaite de $K à $N ($(stat -c %s "$V") octets)"

#!/bin/bash
# recoller.sh <en|fr> <ancien.mp4> <image> <sortie.mp4> [crf] : quand seule la fin du film a changé, garde l'ancien fichier jusqu'à <image> (une image clé : une coupe franche)
# et n'encode que la suite, avec les mêmes réglages que encoder.sh ; tout le son est remis. Quelques secondes au lieu de dix minutes.
l=$1; vieux=$2; k=$3; out=$4; q=${5:-15}; cd "$(dirname "$0")"; T=$(mktemp -d); s=$(python3 -c "print($k/60)")
ffprobe -v error -select_streams v -skip_frame nokey -show_entries frame=pts_time -of csv=p=0 "$vieux" | awk -v s=$s '{d=$1-s; if (d<0) d=-d; if (d<0.002) ok=1} END {exit !ok}' || { echo "l'image $k n'est pas une image clé de $vieux"; exit 1; }
ffmpeg -nostdin -y -loglevel error -i "$vieux" -map 0:v -c copy -frames:v $k "$T/a.mp4"
ffmpeg -nostdin -y -loglevel error -framerate 60 -start_number $k -i "${RENDU:-$HOME/rendu}/$l/%05d.jpg" -vf "${TAILLE:+scale=$TAILLE:flags=lanczos,}scale=in_range=pc:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p" -c:v libx264 -preset ${PRESET:-slow} -crf $q -profile:v high ${NIVEAU:--level 4.2 -g 120 -bf 3 -maxrate 40M -bufsize 60M} -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv "$T/b.mp4"
printf "file '%s'\nfile '%s'\n" "$T/a.mp4" "$T/b.mp4" > "$T/liste.txt"
ffmpeg -nostdin -y -loglevel error -f concat -safe 0 -i "$T/liste.txt" -i son/trailer.wav -map 0:v -map 1:a -c:v copy -c:a aac -b:a ${DEBIT_SON:-320k} -ar 48000 -movflags +faststart -shortest "$out"; rm -r "$T"
ffprobe -v error -show_entries format=duration,size,bit_rate:stream=codec_name,width,height,nb_frames -of compact "$out"
ffprobe -v error -select_streams v -show_entries packet=pts_time -of csv=p=0 "$out" | sort -n | awk 'NR>1 {d=$1-p; if (d<0.0160 || d>0.0174) n++} {p=$1} END {print NR " images, " n+0 " écarts irréguliers"}'

#!/bin/bash
# Rend un film en images (4 processus), puis l'encode avec son son.
#   ./film.sh <film> <nom de sortie> '<options json>' <son.wav> [crf]
set -e
cd "$(dirname "$0")"
FILM=$1; NOM=$2; OPT=${3:-{\}}; WAV=$4; CRF=${5:-20}
DIR=frames/$NOM; rm -rf "$DIR"; mkdir -p "$DIR" out
for p in 0 1 2 3; do node rendu.js video "$FILM" "$DIR" "" "" $p 4 "$OPT" > "$DIR/log$p.txt" 2>&1 & done; wait
cat "$DIR"/log*.txt | grep -v "^images" || true
N=$(ls "$DIR" | grep -c jpg)
if [ -n "$WAV" ] && [ -f "$WAV" ]; then
  ffmpeg -v error -y -framerate 24 -i "$DIR/%05d.jpg" -i "$WAV" -c:v libx264 -preset slow -tune animation -crf $CRF -pix_fmt yuv420p -profile:v high -level 4.1 -g 48 -c:a aac -b:a 192k -shortest -movflags +faststart "out/$NOM.mp4"
else
  ffmpeg -v error -y -framerate 24 -i "$DIR/%05d.jpg" -c:v libx264 -preset slow -tune animation -crf $CRF -pix_fmt yuv420p -profile:v high -level 4.1 -g 48 -movflags +faststart "out/$NOM.mp4"
fi
rm -rf "$DIR"
echo "$NOM : $N images, $(du -h out/$NOM.mp4 | cut -f1)"

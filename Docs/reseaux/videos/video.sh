#!/bin/bash
# ./video.sh <film> <en|fr>    rend les images (4 programmes), mixe le son, encode les deux MP4 : <film>.<langue>.mp4 (tout) et <film>.<langue>.bruitages.mp4 (sans la musique, pour poser un son de TikTok dessus)
# Sortie : $SORTIE (par défaut /tmp/videos). SAUTE_IMAGES=1 : garde les images déjà rendues. SON=1 : garde aussi la vidéo déjà encodée et ne refait que le son (15 s). DEBIT_SON=256k : quand controle.py lit une crête au-dessus de -1 dB (l'encodage AAC dépasse parfois un peu). DE=100 A=200 : ne refait que ces images-là.
set -e; [ -n "$SON" ] && SAUTE_IMAGES=1; ICI=$(cd "$(dirname "$0")" && pwd); . "$ICI/env.sh"; F=$1; export LANGUE=$2 SORTIE=${SORTIE:-/tmp/videos}; I=$SORTIE/images/$F.$LANGUE; mkdir -p "$SORTIE"
# une image de jeu qui manque donnerait un écran violet dans la vidéo : on s'arrête avant
if [ -z "$SAUTE_IMAGES$BROUILLON" ]; then M=$(node "$ICI/atelier.js" manque "$F"); if grep -q MANQUE <<< "$M"; then grep MANQUE <<< "$M"; exit 1; fi; fi
if [ -z "$SAUTE_IMAGES" ]; then [ -z "$DE" ] && rm -rf "$I"; mkdir -p "$I"; P=(); for k in 0 1 2 3; do node "$ICI/atelier.js" rendre "$F" "$I" $k 4 $DE $A > "$I.$k.log" 2>&1 & P+=($!); done; for p in "${P[@]}"; do wait $p || { cat "$I".*.log; exit 1; }; done; grep -h ERR "$I".*.log | sort -u | head || true; if [ -z "$BROUILLON" ] && grep -hq 'image absente' "$I".*.log; then grep -h 'image absente' "$I".*.log | sort -u | head; exit 1; fi; fi
python3 "$ICI/son.py" "$F" "$LANGUE"
# TikTok sur Android refuse au-delà de 72 Mo : le débit est plafonné pour que le fichier ne dépasse jamais 62 Mo
N=$(ls "$I" 2>/dev/null | wc -l); [ "$N" -gt 0 ] || N=2700; MAXI=$((62000000 * 8 * 60 / N / 1000 - 320))
SUR="-c:v libx264 -preset medium -crf 17 -maxrate ${MAXI}k -bufsize $((MAXI * 2))k -pix_fmt yuv420p -profile:v high -g 120 -bf 2 -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv"
if [ -n "$SON" ]; then mv "$SORTIE/$F.$LANGUE.mp4" "$SORTIE/$F.$LANGUE.avant.mp4"; ffmpeg -v error -y -i "$SORTIE/$F.$LANGUE.avant.mp4" -i "$SORTIE/$F.$LANGUE.wav" -map 0:v -map 1:a -c:v copy -c:a aac -b:a ${DEBIT_SON:-320k} -ar 48000 -movflags +faststart -shortest "$SORTIE/$F.$LANGUE.mp4"; rm "$SORTIE/$F.$LANGUE.avant.mp4"
else ffmpeg -v error -y -framerate 60 -i "$I/%05d.jpg" -i "$SORTIE/$F.$LANGUE.wav" -map 0:v -map 1:a -vf "scale=in_range=full:out_range=tv:out_color_matrix=bt709:flags=accurate_rnd,format=yuv420p" $SUR -c:a aac -b:a ${DEBIT_SON:-320k} -ar 48000 -movflags +faststart -shortest "$SORTIE/$F.$LANGUE.mp4"; fi
ffmpeg -v error -y -i "$SORTIE/$F.$LANGUE.mp4" -i "$SORTIE/$F.$LANGUE.bruitages.wav" -map 0:v -map 1:a -c:v copy -c:a aac -b:a ${DEBIT_SON:-320k} -ar 48000 -movflags +faststart -shortest "$SORTIE/$F.$LANGUE.bruitages.mp4"
ls -la "$SORTIE/$F.$LANGUE".*mp4 | awk '{print $5, $9}'

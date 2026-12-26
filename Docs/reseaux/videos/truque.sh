#!/bin/bash
# Fabrique les deux copies trafiquées du jeu qui servent au short « Someone is sabotaging my game » : seules des images changent, le vrai jeu n'est jamais touché.
#   ./truque.sh          $HOME/film/jeux/chats/ (toutes les illustrations de cartes sont des chats) et $HOME/film/jeux/hibou/ (la tête du Hibou collée partout)
# Ensuite, pour filmer : JEU=$HOME/film/jeux/chats/ ./filme.sh en <prise>
set -e; ICI=$(cd "$(dirname "$0")" && pwd); . "$ICI/env.sh"; U=${UNITY%/}; D=$HOME/film/jeux; TMP=$(mktemp -d)
for q in chats hibou; do rm -rf "$D/$q"; mkdir -p "$D/$q/Resources/CardArt" "$D/$q/Resources/CardFlips"; for f in "$U"/*; do [ "$(basename "$f")" = Resources ] || ln -s "$f" "$D/$q/"; done; for f in "$U"/Resources/*; do case $(basename "$f") in CardArt|CardFlips) ;; *) ln -s "$f" "$D/$q/Resources/";; esac; done; done
node "$ICI/atelier.js" chats "$TMP"; i=0; for f in "$U"/Resources/CardArt/*.png; do cp "$TMP/$((i*7%16)).png" "$D/chats/Resources/CardArt/$(basename "$f")"; i=$((i+1)); done
for f in "$U"/Resources/CardFlips/*.png; do ln -s "$f" "$D/chats/Resources/CardFlips/"; done
node "$ICI/atelier.js" tetes "$D/hibou/Resources"; for f in "$U"/Resources/CardFlips/*.png; do n=$(basename "$f"); [ -e "$D/hibou/Resources/CardFlips/$n" ] || ln -s "$f" "$D/hibou/Resources/CardFlips/$n"; done
rm -rf "$TMP"; for q in chats hibou; do echo "$D/$q/ : $(ls "$D/$q/Resources/CardArt" | wc -l) illustrations"; done

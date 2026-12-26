#!/bin/bash
# installer.sh : prépare l'atelier de tournage dans $ATELIER (~/peek) : le jeu, la caméra du nuage et nos plans, puis compile (deux minutes environ). Une fois par machine.
#   JEU=claude/beta-16 ./installer.sh   filmer cette version-là ; sans rien, la plus récente des branches claude/beta-*
# Relancé, il reprend les dernières versions. L'atelier reste hors du dépôt. Enlever le jeu : git worktree remove --force ~/peek/jeu
set -e
ICI=$(cd "$(dirname "$0")" && pwd); D=$(git -C "$ICI" rev-parse --show-toplevel); A=${ATELIER:-$HOME/peek}; mkdir -p "$A"
CAMERA=${CAMERA:-claude/project-thread-wz5vjs}; PLANS=${PLANS:-claude/project-thread-m3l79y}   # la caméra (Docs/outils/camera-du-nuage) et les plans des vidéos verticales
JEU=${JEU:-$(git -C "$D" ls-remote --heads origin 'claude/beta-*' | sed 's|.*refs/heads/||' | sort -V | tail -1)}
manque=(); for o in dotnet:dotnet-sdk-8.0 gifsicle:gifsicle ffmpeg:ffmpeg; do command -v ${o%%:*} > /dev/null || manque+=(${o#*:}); done
[ ${#manque[@]} = 0 ] || { apt-get update -qq; apt-get install -y -qq "${manque[@]}" > /dev/null; }
prend() { git -C "$D" fetch -q origin "$1"; git -C "$D" rev-parse FETCH_HEAD; }

c=$(prend "$JEU"); echo "le jeu : $JEU, $(git -C "$D" log -1 --format='%h, %ad' --date=short "$c")"
if [ ! -e "$A/jeu/.git" ]; then   # sans les films ni les sons, que la caméra ne lit pas
  git -C "$D" worktree prune; git -C "$D" worktree add -q --no-checkout --detach "$A/jeu" "$c"
  git -C "$A/jeu" sparse-checkout set --no-cone '/Unity/Assets/_Project/' '!*.mp4' '!*.webm' '!*.wav' '!*.ogg' '!*.mp3'
fi
git -C "$A/jeu" checkout -q --detach "$c"

c=$(prend "$CAMERA"); rm -rf "$A/camera" "$A/tri"; mkdir -p "$A/tri"; git -C "$D" archive "$c" Docs/outils/camera-du-nuage | tar -x -C "$A/tri"; mv "$A/tri/Docs/outils/camera-du-nuage" "$A/camera"; rm -rf "$A/tri"
c=$(prend "$PLANS"); git -C "$D" show "$c:Docs/reseaux/videos/camera/Plans.Reseaux.cs" > "$A/camera/Plans.Reseaux.cs"; cp "$ICI"/Plans.*.cs "$A/camera/"
# --muets 1 : dans un mini-jeu, les robots se taisent (dans le salon de Mandela, ils criaient la réponse)
grep -q '"muets"' "$A/camera/Plans.Lieux.cs" || sed -i 's/^\( *\)yield return Film.N("debut", 0f); Cadrage(); Film.Tourne = true; float fin = .*JoueLive(id)/\1if (Film.O("muets") != null) R.C.botsForOtherSeats = false;\n&/' "$A/camera/Plans.Lieux.cs"
grep -q '"muets"' "$A/camera/Plans.Lieux.cs" || { echo "Plans.Lieux.cs a changé : remettre --muets à la main dans Live()"; exit 1; }
cd "$A/camera" && SORTIE=1 DEPOT=$A/jeu ./compile.sh && echo "prêt : ./filmer.sh <nom>"

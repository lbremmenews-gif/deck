#!/bin/bash
# tournage.sh [prise…] : tourne les prises du trailer (prises.txt), toutes ou celles nommées, en anglais et en français. Environ 8 minutes par prise sur quatre cœurs.
cd "$(dirname "$0")"; grep -v '^#' prises.txt | grep . | while IFS='|' read -r nom de fin reste; do [ $# -gt 0 ] && ! [[ " $* " == *" $nom "* ]] && continue; eval "./prise.sh $nom $de $fin $reste" < /dev/null; done

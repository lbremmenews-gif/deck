# source env.sh : où l'atelier trouve les dessins du trailer, les pièces du jeu et les prises. À adapter.
[ -f "$HOME/film/mots.txt" ] && export MOTS=${MOTS:-$HOME/film/mots.txt}   # la liste des noms de cartes traduits, si la branche des langues n’est pas encore réunie au jeu
export TRAILER=${TRAILER:-/home/user/atelier/steam/Docs/steam/trailer} VFX=${VFX:-/home/user/atelier/jeu/Docs/maquette-vfx} UNITY=${UNITY:-/home/user/atelier/jeu/Unity/Assets/_Project} PRISES=${PRISES:-$HOME/film/v}

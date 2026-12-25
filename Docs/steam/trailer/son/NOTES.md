# Bande-son du trailer (version 2, 218 temps, 90,833 s)

`python mixe.py` refait les trois WAV, à l'identique (avec `--mesure` : réécrit aussi `mesures.txt`, environ 45 s).
`evenements.tsv` : les sons écrits à la main, un par ligne, à retoucher librement. Les autres viennent du vrai jeu : `mixe.py` les lit dans `carte.json` et dans les listes des prises.
Si une prise bouge : refaire `carte.json` (commande dans le LISEZMOI de l'atelier), relancer, ses sons suivent. Ceux d'`evenements.tsv` ne bougent pas seuls.
`trailer.wav` = `musique.wav` + `bruitages.wav`, exactement : l'équilibre peut se changer au montage, sans le script.

## Choix

- **Musique** : un seul morceau (b.wav), remonté sur les temps (table `MONTAGE` : début et fin dans le film, début dans le morceau). a.wav est dans une autre tonalité : seules ses chutes de grave servent, sous les plus gros chocs. La boîte à musique du début revient sous le titre.
- **Motifs** : quatre places, quatre notes (La, Do, Mi, Fa) et quatre côtés, du début au titre. Le fil rouge est une corde pincée, la même que la guitare du duel. L'œil a toujours la même voix grave et mouillée. Deux notes de verre désignent le traître : à peine audibles au bonneteau, claires quand on rembobine, et sur le Hibou à la toute fin. Le tic-tac annonce chaque jugement.
- **Rembobinage** (150) : le vrai mixage du film, joué à l'envers. Les indices 2 et 3 : les sons du film, ralentis.
- **Silences** voulus : de 131,66 à 132,28 (avant « …WHAT? »), de 198 à 198,96 (coupé au noir), et un souffle juste avant 14, 110, 142 et 166.
- La musique mène ; elle s'efface un instant avant chaque gros coup et lui laisse les graves.

## Mesures

Voir `mesures.txt` : -14 LUFS, crête vraie sous -1,8 dBTP, musique sur la grille à 1,5 ms près, attaques des bruitages retrouvées à moins de 2 ms de leur temps quand elles ne sont pas noyées dans leurs voisines. L'encodage AAC fait remonter la crête : encoder à 320 kb/s.

## Ce qui reste douteux

Tout est réglé sur des mesures, personne n'a écouté pendant la fabrication. À vérifier à l'oreille, dans cet ordre :
1. les voix fabriquées (rire du Crapaud, coassement, hululement, rugissement, ricanement du Rat) : elles peuvent sonner artificiel ;
2. l'œil : organique, ou ridicule ?
3. l'équilibre musique / bruitages (`VOLUME_BRUITAGES` dans `mixe.py`), surtout sur le Rat, où ils sont presque à égalité ;
4. les notes de verre du traître : trop discrètes, ou agaçantes ?
5. les graves sous 60 Hz, que ni un téléphone ni un portable ne rendent.

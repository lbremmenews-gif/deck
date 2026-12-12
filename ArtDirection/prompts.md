# Direction artistique retenue (7 décembre) : le tarot minimaliste dessiné en code

Loïc a choisi la DA des cartes dessinées en code : c'est elle, et elle seule, qui fait foi.

- Source : `Docs/maquette-vfx/cards.js` (héros : `buildCardAtlas`, Paradis : `buildMonsterAtlas`). Pour refaire les PNG : `node Docs/maquette-vfx/outils/cardshot.js <dossier>`.
- Cartes prêtes : `ArtDirection/cartes/` (planche : `planche.jpg`) et `Unity/Assets/_Project/Art/Placeholders/`.
- Règles du trait : gros contour noir tremblé, aplats sans dégradé, palette crème `#efe4c8`, encre `#15131a`, rouge `#c2412b`, bleu `#2b4f8f`, ocre `#e0ac35`, vert `#4f7d55`, chair `#eac39a` ; formes simples et naïves, quelques hachures, beaucoup de papier vide ; cadre double, chiffre romain en haut, nom en capitales espacées en bas.
- Cartes du Paradis : Gabriel (XX), La Roue (X), Le Séraphin (XIV), Le Chérubin (XXI), Melchisédech (un œil à la place du numéro), Le Possédé (XV). Les yeux sont en amande et fixent le joueur ; l'œil rouge à pupille fendue est la marque de Melchisédech.

Si on passe par un générateur d'images, joindre deux cartes comme modèle de style et décrire : « thick uneven wobbly black ink outlines, flat solid colour fills, limited palette (cream paper, vermilion red, cobalt blue, ochre yellow, sage green, near-black), naive frontal composition, simple geometric shapes, a few short hatching strokes, lots of empty cream background, no gradients, no shading, no texture, no 3D ».

---

# Archives : premiers essais en gravure ancienne détaillée (non retenus)

## Prompts d'illustration (Higgsfield)

Règles : ne jamais citer un artiste, une chaîne, un jeu ou une marque. On décrit les qualités visuelles.
Modèles utilisés : modèle image par défaut (qualité haute, 2k, format 2:3), plus une variante avec un second modèle pour comparer.

## Style commun des héros (arcanes de tarot ancien)

> Antique European woodcut tarot card, full card visible with a hand-cut double black border, a small cartouche at the top holding the numeral and a banner at the bottom holding the card name in rough hand-carved capital letters. Frontal, naive, slightly stiff medieval composition. Thick uneven black ink outlines, visible woodblock misregistration, flat fills in a strictly limited palette: vermilion red, cobalt blue, ochre yellow, pale flesh, dull green, on aged cream paper with fibers, stains and worn corners. Shading only with black ink hatching and smudged charcoal. Mood: surreal, absurd, unsettling yet funny. No photorealism, no 3D, no gradients, no modern cartoon look.

| Héros | Cartouche, bannière | Sujet |
| --- | --- | --- |
| Rat (bouffon) | 0, LE RAT | Rat debout en bouffon errant, bonnet à grelots rouge et bleu, baluchon, au bord d'une falaise, trop de dents, petit chien d'ombre qui lui mord la queue. Variante : il jongle avec ses propres dents, dague cachée dans la queue, ombre à cornes. |
| Crapaud (guerrier) | VII, LE CRAPAUD | Roi crapaud en armure rouillée, couronne de travers, char tiré par deux escargots, **épée trop grande tenue devant lui**, un petit œil sur le ventre. Variante : chevalier assis, épée plantée devant lui, un doigt humain qui dépasse de la bouche. |
| Hibou (prêtre) | V, LE HIBOU | Hibou pape, triple tiare, manteau rouge, entre deux colonnes bleues, deux souris moines, un trou de serrure dans la poitrine. Variante : prêtre hibou tête à l'envers, plumes en lignes de prières. |
| Serpent (mage) | I, LE SERPENT | Serpent bateleur derrière sa table (gobelets, pièces, dés, couteau), chapeau en forme de huit, baguette tenue par la queue, langue nouée. Variante : gobelet sur le nez, un œil humain sous un autre gobelet. |

## Style commun des anges et de Melchisédech (plus sombre)

> Black ink and smudged charcoal drawing on aged cream paper, hand-drawn with nervous scratchy lines, dense cross-hatching, heavy black shadows, smears of charcoal, a few flat accents of dull gold leaf and vermilion red only. Composed like an antique woodcut tarot card with a hand-cut double black border, a cartouche at the top holding the roman numeral and a banner at the bottom holding the name. Mood: surreal religious horror, solemn, silent, deeply unsettling, uncanny stillness, wrong proportions. No photorealism, no 3D, no gradients, no gore.

| Carte | Cartouche, bannière | Sujet |
| --- | --- | --- |
| Gabriel | XX, GABRIEL | Ange messager immense à la trompette, corps, six ailes et auréole couverts de centaines d'yeux, pas de visage. Variante : très grand et maigre, tête réduite à un œil unique. |
| La Roue | X, LA ROUE | Roues dans des roues bordées d'yeux, plumes et flammes, un œil central injecté de sang, ombre en forme d'homme agenouillé. |
| Le Séraphin | XIV, LE SERAPHIN | Six ailes en feu, deux cachent le visage, deux les pieds, une bouche énorme à dents humaines, charbon ardent dans une pince. |
| Le Chérubin | VIII, LE CHERUBIN | Quatre visages (homme, lion, bœuf, aigle) au même sourire humain, quatre ailes, sabots de veau, debout sur une roue. |
| Melchisédech | XV, MELCHISEDECH | Roi-prêtre sur son trône, pain et calice, visage sans yeux ni âge, couronne en serpent qui se mord la queue, arbre généalogique vide, fils tirant quatre marionnettes (rat, crapaud, hibou, serpent). Variante : colosse derrière un autel, barbe en lignes d'écriture, trou de serrure à la place du visage. |

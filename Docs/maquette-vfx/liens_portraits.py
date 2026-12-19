#!/usr/bin/env python3
"""Médaillons « le héros qu'un ange a choisi » : un portrait de héros dans un cœur (le préféré de l'Amoureux)
ou dans un rond doré (le modèle d'un Reflet, le héros que le Delta regarde, l'auteur du coup que l'Écho renvoie).

Demande de Loïc du 11 décembre : « un symbole avec un cœur ou un portrait cœur de celui qu'il choisit ».

Entrées (déjà dans le projet Unity) :
  Resources/Ui/lien_coeur_fond.png, lien_coeur_trait.png, lien_rond_fond.png, lien_rond_trait.png  (node liens.js <dossier>)
  Art/UI/vignette_<héros>.png ou Resources/Ui/vignette_<héros>.png                                 (portraits du choix des héros)
Sorties : Resources/Ui/lien_coeur_<héros>.png et lien_rond_<héros>.png (160 x 160), un par héros.

    python3 liens_portraits.py <racine du dépôt>

Le portrait est découpé par la silhouette « fond » puis le trait à l'encre est posé dessus : aucun masque à faire dans le jeu.
Un nouveau héros : ajouter son nom à HEROS et relancer (les .meta des nouvelles images sont à créer, voir etat_proie.png.meta).
"""
import os
import sys
from PIL import Image

HEROS = ["rat", "crapaud", "hibou", "serpent", "poisson", "chien"]
# largeur du portrait (en part du médaillon) et décalage vers le bas : le visage tient dans la forme, le cadre du portrait reste dehors
FORMES = {"coeur": (1.0, 0.10), "rond": (0.92, 0.07)}
S = 160


def ouvre(racine, nom):
    for dossier in ("Unity/Assets/_Project/Resources/Ui", "Unity/Assets/_Project/Art/UI"):
        chemin = os.path.join(racine, dossier, nom + ".png")
        if os.path.exists(chemin):
            return Image.open(chemin).convert("RGBA")
    raise FileNotFoundError(nom)


def medaillon(racine, forme, heros):
    k, dy = FORMES[forme]
    fond = ouvre(racine, "lien_%s_fond" % forme).resize((S, S), Image.LANCZOS)
    trait = ouvre(racine, "lien_%s_trait" % forme).resize((S, S), Image.LANCZOS)
    portrait = ouvre(racine, "vignette_" + heros)
    pw = int(round(S * k))
    ph = int(round(pw * portrait.height / portrait.width))
    portrait = portrait.resize((pw, ph), Image.LANCZOS)
    pose = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    pose.alpha_composite(portrait, ((S - pw) // 2, int(round((S - ph) / 2 + dy * S))))
    # le portrait ne garde que ce qui tombe dans la silhouette
    r, g, b, a = pose.split()
    a = Image.composite(a, Image.new("L", (S, S), 0), fond.split()[3])
    pose = Image.merge("RGBA", (r, g, b, a))
    sortie = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sortie.alpha_composite(fond)
    sortie.alpha_composite(pose)
    sortie.alpha_composite(trait)
    return sortie


def main():
    racine = sys.argv[1] if len(sys.argv) > 1 else "."
    dest = os.path.join(racine, "Unity/Assets/_Project/Resources/Ui")
    for forme in FORMES:
        for heros in HEROS:
            nom = "lien_%s_%s.png" % (forme, heros)
            medaillon(racine, forme, heros).save(os.path.join(dest, nom))
            print(nom)


if __name__ == "__main__":
    main()

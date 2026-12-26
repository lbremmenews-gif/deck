#!/usr/bin/env python3
"""
Les succès Steam dans les sept langues, en deux fichiers à téléverser dans Steamworks
(« Stats & Achievements », onglet « Bulk Import/Export ») :

    python3 succes_steam.py <dossier> [numéro du jeu]

    <numéro>-achievements-definitions.csv    une ligne par succès
    <numéro>-achievements-localization.csv   deux lignes par succès (name, description), une colonne par langue

La liste est lue dans UI/SteamService.cs, les traductions dans Resources/Loc : rien n'est recopié ici.
Colonnes d'après la documentation Steamworks « Step by Step: Achievements », lue en décembre 2026.
"""
import csv, os, re, sys

RACINE = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Unity", "Assets", "_Project"))
# colonne Steam -> table du jeu ; Steam compte à part l'espagnol d'Espagne et celui d'Amérique latine
LANGUES = {"english": "en", "french": None, "italian": "it", "german": "de", "spanish": "es", "latam": "es", "russian": "ru", "schinese": "zh"}
# leur description reste cachée tant qu'ils ne sont pas gagnés : ils disent quels héros se débloquent
CACHES = {"POISSON", "CHIEN"}


def table(langue):
    chemin = os.path.join(RACINE, "Resources", "Loc", langue + ".txt")
    with open(chemin, encoding="utf-8") as f:
        return dict(l.rstrip("\n").split("\t", 1) for l in f if "\t" in l and not l.startswith("#"))


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    dossier, numero = sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else "NUMERO"
    with open(os.path.join(RACINE, "Scripts", "UI", "SteamService.cs"), encoding="utf-8") as f:
        succes = re.findall(r'new Def\("(\w+)", "([^"]+)", "([^"]+)"\)', f.read())
    if not succes:
        sys.exit("Aucun succès trouvé dans SteamService.cs.")
    tables = {c: table(t) if t else None for c, t in LANGUES.items()}
    manque = ["%s : %s" % (c, texte) for c, t in tables.items() if t is not None for _, nom, desc in succes for texte in (nom, desc) if texte not in t]
    if manque:
        sys.exit("Traductions absentes des tables :\n  " + "\n  ".join(manque))

    os.makedirs(dossier, exist_ok=True)
    with open(os.path.join(dossier, numero + "-achievements-definitions.csv"), "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(["api_name", "setid", "permission", "spoiler", "archived", "progress_stat_name", "progress_stat_min", "progress_stat_max"])
        for api, _, _ in succes:
            w.writerow([api, "", "Client", "true" if api in CACHES else "false", "false", "", "", ""])
    with open(os.path.join(dossier, numero + "-achievements-localization.csv"), "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(["api_name", "field"] + list(LANGUES))
        for api, nom, desc in succes:
            for champ, texte in (("name", nom), ("description", desc)):
                w.writerow([api, champ] + [t[texte] if t is not None else texte for t in tables.values()])
    print(len(succes), "succès,", len(LANGUES), "colonnes de langue, dans", dossier)


if __name__ == "__main__":
    main()

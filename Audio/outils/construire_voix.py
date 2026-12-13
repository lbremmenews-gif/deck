#!/usr/bin/env python3
"""Construit Audio/voix_off.json et Docs/VOIX_OFF.md à partir de Audio/voix_off.src.txt.

Usage : python3 Audio/outils/construire_voix.py
Vérifie aussi les règles d'écriture du lore (mots interdits, pas de point d'exclamation).
"""
import json
import re
import sys
from pathlib import Path

RACINE = Path(__file__).resolve().parents[2]
SOURCE = RACINE / "Audio" / "voix_off.src.txt"
SORTIE_JSON = RACINE / "Audio" / "voix_off.json"
SORTIE_MD = RACINE / "Docs" / "VOIX_OFF.md"
ENTETE_MD = RACINE / "Audio" / "outils" / "voix_off_entete.md"

INTERDITS = ["humain", "homme", "femme", "gens", "traître", "traitre", "dieu"]


def lire():
    sections, courant, section = [], None, None
    for brut in SOURCE.read_text(encoding="utf-8").splitlines():
        ligne = brut.strip()
        if not ligne or (ligne.startswith("#") and not ligne.startswith("##")):
            continue
        if ligne.startswith("##"):
            section = {"titre": ligne[2:].strip(), "declencheurs": []}
            sections.append(section)
            continue
        if ligne.startswith("@"):
            ident, prio, chance, quand = [p.strip() for p in ligne[1:].split("|", 3)]
            courant = {"id": ident, "priorite": int(prio), "chance": int(chance), "quand": quand, "repliques": []}
            section["declencheurs"].append(courant)
            continue
        malaise = quatre = False
        while ligne[:1] in "◆④":
            malaise = malaise or ligne[0] == "◆"
            quatre = quatre or ligne[0] == "④"
            ligne = ligne[1:].strip()
        texte, _, diction = [p.strip() for p in ligne.partition("||")]
        numero = len(courant["repliques"]) + 1
        courant["repliques"].append({
            "id": f"{courant['id']}_{numero}",
            "texte": texte,
            "diction": diction or texte,
            "malaise": malaise,
            "table_de_quatre": quatre,
        })
    return sections


def verifier(sections):
    erreurs = []
    for s in sections:
        for d in s["declencheurs"]:
            for r in d["repliques"]:
                bas = r["texte"].lower()
                for mot in INTERDITS:
                    if re.search(rf"\b{mot}s?\b", bas):
                        erreurs.append(f"{r['id']} : mot interdit « {mot} »")
                if "!" in r["texte"]:
                    erreurs.append(f"{r['id']} : point d'exclamation")
    return erreurs


def ecrire_json(sections):
    declencheurs = [d for s in sections for d in s["declencheurs"]]
    total = sum(len(d["repliques"]) for d in declencheurs)
    doc = {
        "narrateur": "le Lecteur",
        "voix": {"service": "Higgsfield", "modele": "elevenlabs_v4", "preset": "Gideon",
                 "voice_id": "1ad38ba4-9cc4-4f2f-9fde-b0fefdf67ae5"},
        "fichier": "Unity/Assets/_Project/Resources/Audio/VoixOff/{id}.ogg",
        "total_repliques": total,
        "declencheurs": declencheurs,
    }
    SORTIE_JSON.write_text(json.dumps(doc, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    return total, len(declencheurs)


def ecrire_md(sections, total, nb):
    lignes = [ENTETE_MD.read_text(encoding="utf-8").rstrip(), ""]
    lignes.append(f"## 5. Les répliques ({total} répliques, {nb} déclencheurs)")
    lignes.append("")
    lignes.append("Chaque déclencheur est une clé du jeu ; chaque réplique a son fichier `<clé>_<numéro>.ogg`. "
                  "Priorité : 3 passe toujours et coupe la file, 2 passe si le Lecteur ne parle pas déjà, 1 respecte en plus le temps de repos. "
                  "Chance : probabilité que la réplique parte quand le déclencheur arrive. "
                  "◆ : malaise marqué, à garder rare. ④ : la réplique suppose une table de quatre joueurs, à écarter à deux ou trois.")
    for s in sections:
        lignes += ["", f"### {s['titre']}"]
        for d in s["declencheurs"]:
            lignes += ["", f"**`{d['id']}`** · priorité {d['priorite']} · chance {d['chance']} %  ", f"*{d['quand']}*", ""]
            for r in d["repliques"]:
                marque = ("◆ " if r["malaise"] else "") + ("④ " if r["table_de_quatre"] else "")
                lignes.append(f"- `{r['id']}` {marque}{r['texte']}")
    SORTIE_MD.parent.mkdir(parents=True, exist_ok=True)
    SORTIE_MD.write_text("\n".join(lignes) + "\n", encoding="utf-8")


def main():
    sections = lire()
    erreurs = verifier(sections)
    if erreurs:
        print("\n".join(erreurs))
        sys.exit(1)
    total, nb = ecrire_json(sections)
    ecrire_md(sections, total, nb)
    print(f"{total} répliques, {nb} déclencheurs")


if __name__ == "__main__":
    main()

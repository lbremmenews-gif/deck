"""Polices du russe et du chinois (24 décembre 2026) : Resources/Loc/Polices.
Usage, depuis la racine du dépôt : python3 Tools/polices/make_loc_fonts.py <dossier des sources>
Sources (toutes SIL OFL 1.1) : LXGWWenKai-Bold.ttf (https://github.com/lxgw/LxgwWenKai), alegreya-cyrillic-500-normal.woff2,
alegreya-cyrillic-700-normal.woff2 et ruslan-display-cyrillic-400-normal.woff2 (paquets npm @fontsource/alegreya et @fontsource/ruslan-display).
Le chinois ne garde que les 3 755 caractères courants (GB2312, premier niveau) et ceux de Loc/zh.txt : 1,5 Mo au lieu de 18.
La liste gardée est écrite dans Tools/polices/chinois.txt ; l'essai LanguesTests vérifie que zh.txt n'en sort pas : sinon, relancer ce script.
Il faut : pip install fonttools brotli
"""
import os, sys
from fontTools import subset
from fontTools.ttLib import TTFont

ICI = os.path.dirname(os.path.abspath(__file__))
LOC = os.path.join(ICI, "..", "..", "Unity", "Assets", "_Project", "Resources", "Loc")


def chars():
    kept = set("，。：；、！？（）《》「」『』【】“”‘’…—·～％＋－×÷")
    for row in range(16, 56):
        for col in range(1, 95):
            try:
                kept.add(bytes([row + 160, col + 160]).decode("gb2312"))
            except UnicodeDecodeError:
                pass
    with open(os.path.join(LOC, "zh.txt"), encoding="utf-8") as f:
        for line in f:
            if "\t" in line:
                kept |= {c for c in line.split("\t", 1)[1] if ord(c) >= 0x2010 and c != "✓"}
    return kept


def save(font, name, family):
    """Nouveau nom : les licences réservent les noms d'origine aux polices non modifiées. Le copyright reste."""
    names = font["name"]
    names.names = [r for r in names.names if r.nameID in (0, 7, 8, 9, 13, 14)]
    for i, v in {1: family, 2: "Regular", 3: family + " 1.0", 4: family, 5: "Version 1.0", 6: family.replace(" ", "") + "-Regular"}.items():
        names.setName(v, i, 3, 1, 0x409)
    font["OS/2"].usWeightClass = 400
    font["OS/2"].fsSelection = 0x40
    font["head"].macStyle = 0
    font.flavor = None
    path = os.path.join(LOC, "Polices", name + ".ttf")
    font.save(path)
    print(name, os.path.getsize(path) // 1024, "Ko")


def main(src):
    kept = chars()
    font = TTFont(os.path.join(src, "LXGWWenKai-Bold.ttf"))
    options = subset.Options()
    options.hinting = False
    options.layout_features = []
    options.name_IDs = ["*"]
    s = subset.Subsetter(options)
    s.populate(text="".join(kept))
    s.subset(font)
    have = {c for c in kept if ord(c) in font.getBestCmap()}
    if kept - have:
        print("absents de la police :", "".join(sorted(kept - have)))
    with open(os.path.join(ICI, "chinois.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("".join(sorted(have)) + "\n")
    save(font, "chinois", "Melchisedec Chinois")
    save(TTFont(os.path.join(src, "alegreya-cyrillic-500-normal.woff2")), "cyrillique", "Melchisedec Cyrillique")
    save(TTFont(os.path.join(src, "alegreya-cyrillic-700-normal.woff2")), "cyrillique_gras", "Melchisedec Cyrillique Gras")
    save(TTFont(os.path.join(src, "ruslan-display-cyrillic-400-normal.woff2")), "cyrillique_lettrine", "Melchisedec Cyrillique Lettrine")


main(sys.argv[1])

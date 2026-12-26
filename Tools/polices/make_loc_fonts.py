"""Polices du russe et du chinois (24 décembre 2026) : Resources/Loc/Polices.
Usage, depuis la racine du dépôt : python3 Tools/polices/make_loc_fonts.py <dossier des sources>
Sources (toutes SIL OFL 1.1) : LXGWWenKai-Bold.ttf (https://github.com/lxgw/LxgwWenKai) ou lxgw-wenkai-latin-700-normal.woff2 (paquet npm
@fontsource/lxgw-wenkai : la police entière, mêmes dessins), alegreya-cyrillic-500-normal.woff2,
alegreya-cyrillic-700-normal.woff2 et ruslan-display-cyrillic-400-normal.woff2 (paquets npm @fontsource/alegreya et @fontsource/ruslan-display).
Une source absente du dossier : sa police reste comme elle est. Pour un nouveau caractère chinois, la première suffit.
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


def chinese(path):
    kept = chars()
    font = TTFont(path)
    options = subset.Options()
    options.hinting = False
    options.layout_features = []
    options.name_IDs = ["*"]
    options.drop_tables += ["BASE", "GDEF", "GPOS", "bsln", "morx", "prop"]   # rien que des dessins : le jeu ne s'en sert pas
    s = subset.Subsetter(options)
    s.populate(text="".join(kept))
    s.subset(font)
    have = {c for c in kept if ord(c) in font.getBestCmap()}
    if kept - have:
        print("absents de la police :", "".join(sorted(kept - have)))
    with open(os.path.join(ICI, "chinois.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("".join(sorted(have)) + "\n")
    save(font, "chinois", "Melchisedec Chinois")


def main(src):
    here = lambda n: os.path.join(src, n)
    wenkai = [here(n) for n in ("LXGWWenKai-Bold.ttf", "lxgw-wenkai-latin-700-normal.woff2") if os.path.exists(here(n))]
    if wenkai:
        chinese(wenkai[0])
    for n, name, family in (("alegreya-cyrillic-500-normal", "cyrillique", "Melchisedec Cyrillique"), ("alegreya-cyrillic-700-normal", "cyrillique_gras", "Melchisedec Cyrillique Gras"),
                            ("ruslan-display-cyrillic-400-normal", "cyrillique_lettrine", "Melchisedec Cyrillique Lettrine")):
        if os.path.exists(here(n + ".woff2")):
            save(TTFont(here(n + ".woff2")), name, family)


main(sys.argv[1])

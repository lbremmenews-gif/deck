# Fabrique les polices du jeu à partir de Grenze et Grenze Gotisch (SIL OFL 1.1, sans nom réservé) :
# seuls changent les chiffres par défaut (chiffres alignés « .lf » au lieu des chiffres elzéviriens, plus lisibles sur une carte) et le nom de la famille.
import sys
from fontTools.ttLib import TTFont
JOBS = [
    ('static/Grenze-Medium.ttf', 'mel/MelchisedecTexte-Medium.ttf', 'Melchisedec Texte', 'Medium'),
    ('static/Grenze-Bold.ttf', 'mel/MelchisedecTexte-Bold.ttf', 'Melchisedec Texte', 'Bold'),
    ('static/Grenze-MediumItalic.ttf', 'mel/MelchisedecTexte-MediumItalic.ttf', 'Melchisedec Texte', 'Medium Italic'),
    ('static/GrenzeGotisch-SemiBold.ttf', 'mel/MelchisedecTitre-SemiBold.ttf', 'Melchisedec Titre', 'SemiBold'),
]
DIG = ['zero', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine']
for src, out, fam, sty in JOBS:
    t = TTFont(src); go = set(t.getGlyphOrder()); n = 0
    for sub in t['cmap'].tables:
        if not sub.isUnicode(): continue
        for i, d in enumerate(DIG):
            if d + '.lf' in go and (0x30 + i) in sub.cmap: sub.cmap[0x30 + i] = d + '.lf'; n += 1
    ps = (fam + '-' + sty).replace(' ', '')
    for rec in t['name'].names:
        if rec.nameID == 1: rec.string = fam + ('' if sty in ('Regular', 'Bold', 'Italic', 'Bold Italic') else ' ' + sty)
        elif rec.nameID == 2: rec.string = sty if sty in ('Regular', 'Bold', 'Italic', 'Bold Italic') else 'Regular'
        elif rec.nameID == 3: rec.string = ps + ';derive de ' + src.split('/')[-1]
        elif rec.nameID == 4: rec.string = fam + ' ' + sty
        elif rec.nameID == 6: rec.string = ps
        elif rec.nameID == 16: rec.string = fam
        elif rec.nameID == 17: rec.string = sty
    t.save(out); print(out, 'chiffres remplacés :', n)

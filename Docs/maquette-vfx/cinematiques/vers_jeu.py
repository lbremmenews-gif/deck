# Copie les films finis du lot (lot/*.mp4) dans le jeu : Unity/Assets/StreamingAssets/Cinematiques, avec un .meta par film.
#   python3 vers_jeu.py            → copie ce qui manque ou a changé, écrit la liste des fichiers copiés dans lot/copies.txt
#   python3 vers_jeu.py --voir     → dit seulement ce qui serait copié
# Le jeu choisit le film par son nom (FilmNames) : intro_<tablée>, fusion_/fin_/revelation_<tablée>_<héros>, passage_<tablée>_<étage>_<lieu>,
# pacte_<tablée> (le Pacte vu par toute la table), pacte_signe_<héros> (vu par celui qui signe), porte_<tablée> et porte_cloche_<tablée> (la Porte qui change de place : par le possédé, ou par la Cloche).
import filecmp, os, re, shutil, sys, uuid

ICI = os.path.dirname(os.path.abspath(__file__))
LOT = os.path.join(ICI, 'lot')
JEU = os.path.normpath(os.path.join(ICI, '../../../Unity/Assets/StreamingAssets/Cinematiques')) if os.path.isdir(os.path.join(ICI, '../../../Unity')) else '/home/user/deck/Unity/Assets/StreamingAssets/Cinematiques'
META = 'fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
NOM = re.compile(r'^(intro_[a-z-]+|(fusion|fin|revelation|delivrance|defaite)_[a-z-]+_[a-z]+|passage_[a-z-]+_[0-9]_[0-9]|pacte_[a-z-]+|pacte_signe_[a-z]+|porte_(cloche_)?[a-z-]+)\.mp4$')

voir = '--voir' in sys.argv
faits = []
for f in sorted(os.listdir(LOT)):
    if not NOM.match(f): continue
    src, dst = os.path.join(LOT, f), os.path.join(JEU, f)
    if os.path.exists(dst) and filecmp.cmp(src, dst, shallow=False): continue
    faits.append(f)
    if voir: continue
    shutil.copyfile(src, dst)
    if not os.path.exists(dst + '.meta'):
        with open(dst + '.meta', 'w') as m: m.write(META % uuid.uuid4().hex)
print('%d film(s) %s' % (len(faits), 'à copier' if voir else 'copiés'), ' '.join(faits[:6]) + (' …' if len(faits) > 6 else ''))
if not voir:
    with open(os.path.join(LOT, 'copies.txt'), 'w') as o: o.write('\n'.join(faits) + '\n')

#!/usr/bin/env python3
"""Les mots peints dans les images du jeu (pancartes, livres, stands, noms des cartes), dans les six langues. Mode d'emploi : LISEZMOI.md.

  python3 Docs/outils/langue/peints/refaire.py                       tout refaire (une dizaine de minutes)
  … --groupes foire,mini    ne redessiner que ces outils (les autres dessins sont repris du dernier passage)
  … --sans-dessin           ne rien redessiner : seulement comparer et ranger
  … --planches DOSSIER      en plus, une planche par langue de toutes les zones repeintes, pour les regarder

1. chaque outil de Docs/maquette-vfx redessine ses images en français puis dans chaque langue (traduire.js change les mots en route) ;
2. le dessin français doit être le fichier du jeu, au point près : sinon l'image a changé sans son outil, elle est signalée et laissée en français ;
3. ce qui diffère d'une langue à l'autre est découpé en petits morceaux, rangés dans Resources/Peints : <langue>_a.png (décors et planches animées),
   <langue>_b.png (objets détourés et cartes fixes) et <langue>.txt (où poser chaque morceau). Le jeu les pose en chargeant l'image (UI/LocArt.cs) ;
4. sources.txt garde l'empreinte des images françaises : un essai prévient si l'une change sans que cet outil soit repassé.
"""
import argparse, concurrent.futures, hashlib, io, json, os, shutil, subprocess, sys, time
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ICI = Path(__file__).resolve().parent
DEPOT = ICI.parents[3]
VFX = DEPOT / 'Docs/maquette-vfx'
JEU = DEPOT / 'Unity/Assets/_Project'
RES = JEU / 'Resources'
LANGUES = ['en', 'es', 'it', 'de', 'ru', 'zh']
SCENES = ('agartha agents archives balance bug2000 casiers cene chapeau_alu dahu dome fez finlande fouille gamelle guichet ile illuminati karaoke laverie '
          'lieu_peage lieu_peage_info loch lune marteau mur_glace nibiru offrande page_blanche pari photomaton pigeons pilule pole secret_cite secret_echelle '
          'secret_firmament secret_jardin secret_mer secret_salem templiers terre_plate trainees triangle').split()
BOUGE = 'guichetier,piquet,tamponneur,guetteur'          # les cartes animées qui portent un mot dans le dessin, en plus de leur nom
ZONES = {512: (48, 692, 416, 60), 384: (36, 520, 312, 44), 320: (32, 436, 256, 32), 256: (24, 348, 208, 28)}      # comme cartes.js
TETES = ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien']
SEUIL = 2                                                # un écart de deux niveaux sur 255 ne se voit pas
P4 = 4                                                   # les cartes graphiques rangent les images par carrés de 4 points : tout est aligné dessus


def commandes(t):
    """groupe : (dossier de travail, commande). « cartes » passe avant les autres : la table du premier écran et des mini-jeux posent des cartes fixes ;
    « titre » passe après « menus », qui dessine encore l'ancien fond_titre.png."""
    D, U, A = str(t / 'Decors'), str(t / 'Ui'), str(t / 'ArtUI')
    return {
        'cartes': (VFX, [str(ICI / 'cartes.js'), str(t / 'Noms')]),
        'scenes': (VFX, ['scenes.js', str(t), '-', *SCENES]),
        'mini': (VFX, ['minijeuxkit.js', D, U]),
        'foire': (VFX, ['foirekit.js', D, U]),
        'manchot': (VFX, ['manchotkit.js', D, U]),
        'backrooms': (VFX, ['backrooms.js', U, D]),
        'lieux': (VFX, ['lieuxkit.js', D, U]),
        'ombre': (VFX, ['ombre.js', U]),
        'hotel': (VFX, ['hotelkit.js', A, D]),
        'menus': (VFX, ['menukit.js', A, D]),
        'titre': (VFX, ['titrepeint.js', D]),
        'table': (VFX, ['menutable.js', D]),
        'suite': (VFX / 'cinematiques', ['rendu.js', 'pieces', 'suite', D, U]),
        'enveloppe': (VFX / 'cinematiques', ['rendu.js', 'pieces', 'enveloppe', D, U]),
        'planches': (VFX, ['flipbooks.js', str(t / 'Flips'), 'only=' + BOUGE]),
        'evenements': (VFX, ['evtsheet.js', str(t / 'evt.jpg'), str(t / 'Evt')]),
    }


def lire(f):
    return np.asarray(Image.open(f).convert('RGBA'))


def a_plusieurs(f, liste):
    with concurrent.futures.ThreadPoolExecutor(os.cpu_count() or 2) as ex:
        return list(ex.map(f, liste))


def du_jeu(rel):
    """un fichier du dépôt, même absent du disque (copie partielle)."""
    f = DEPOT / rel
    return f.read_bytes() if f.exists() else subprocess.run(['git', '-C', str(DEPOT), 'show', 'HEAD:' + rel], capture_output=True, check=True).stdout


# ---------------------------------------------------------------- 1. dessiner

def preparer(t):
    for d in ('Decors', 'Ui', 'ArtUI', 'Audio', 'Scenes', 'Flips', 'Evt', 'Noms', 'Cartes'):
        (t / d).mkdir(parents=True, exist_ok=True)
    base = 'Unity/Assets/_Project/Resources/'                # les outils copient ces fiches-là
    for r in ('Ui.meta', 'Ui/porte_neon.png.meta', 'Ui/jouet_salem.png.meta', 'Decors/backrooms_piece.jpg.meta', 'Audio/voix_off.json.meta'):
        (t / r).write_bytes(du_jeu(base + r))
    papier = VFX / 'out/paper_0.png'                          # hotelkit.js le cherche là
    if not papier.exists():
        papier.parent.mkdir(exist_ok=True)
        shutil.copy(VFX / 'outils/papier.png', papier)


def dessiner(t, langue, groupe, modules):
    ou, cmd = commandes(t)[groupe]
    env = dict(os.environ, LANGUE=langue, NODE_PATH=modules, VUS=str(t / f'vus_{groupe}.json'), CARTES=str(t / 'Cartes'))
    a = time.time()
    r = subprocess.run(['node', '-r', str(ICI / 'traduire.js'), *cmd], cwd=ou, env=env, capture_output=True, text=True)
    dit = r.stdout + r.stderr
    if r.returncode or 'ERR ' in dit:
        sys.exit(f'{groupe} en {langue} : échec\n{dit[-3000:]}')
    (t / f'fait_{groupe}').touch()
    print(f'  {groupe} {langue} {time.time() - a:.0f} s', flush=True)


def cartes_fixes(t):
    """les cartes fixes des héros avec leur nom traduit : des outils les posent dans leurs dessins (table du premier écran, mini-jeux)."""
    for n in TETES:
        im = Image.open(JEU / f'Art/Placeholders/carte_{n}.png').convert('RGBA')
        im.paste(Image.open(t / f'Noms/{n}_512.png').convert('RGBA'), ZONES[512][:2])
        im.save(t / f'Cartes/carte_{n}.png')


def tout_dessiner(T, langues, groupes, combien):
    modules = os.environ.get('NODE_PATH') or subprocess.run(['npm', 'root', '-g'], capture_output=True, text=True).stdout.strip()
    ts = [(l, T / l) for l in ['fr'] + langues]
    for l, t in ts:
        preparer(t)
    with concurrent.futures.ThreadPoolExecutor(combien) as ex:
        def lancer(gs):
            for f in [ex.submit(dessiner, t, l, g, modules) for g in gs for l, t in ts]:
                f.result()
        if 'cartes' in groupes:
            lancer(['cartes'])
        for l, t in ts[1:]:                                   # en français, les outils lisent les cartes du jeu
            cartes_fixes(t)
        lancer([g for g in groupes if g not in ('cartes', 'titre')])
        if 'titre' in groupes or 'menus' in groupes:
            lancer(['titre'])


def mots_inconnus(T):
    connus = {l.split('\t')[0] for l in (ICI / 'mots.txt').read_text(encoding='utf-8').splitlines() if l and l[0] != '#'}
    vus = {}
    for f in sorted(q for q in (T / 'fr').glob('vus_*.json') if q.stem != 'vus_backrooms'):      # backrooms.js dessine aussi une maquette de l'écran, pleine de textes
        vus.update(json.loads(f.read_text(encoding='utf-8')))
    return sorted(m for m in vus if m not in connus and m.split('|', 1)[1] not in connus)


# ---------------------------------------------------------------- 2. comparer

def boites(d, large=2):
    """les zones où d est vrai, en rectangles alignés sur 4 points ; deux zones voisines n'en font qu'une."""
    H, W = d.shape
    h, w = (H + P4 - 1) // P4, (W + P4 - 1) // P4
    g = np.zeros((h * P4, w * P4), bool)
    g[:H, :W] = d
    g = g.reshape(h, P4, w, P4).any((1, 3))
    m = g.copy()
    for _ in range(large):
        n = m.copy()
        n[1:] |= m[:-1]; n[:-1] |= m[1:]; n[:, 1:] |= m[:, :-1]; n[:, :-1] |= m[:, 1:]
        m = n
    vu = np.zeros_like(m); out = []
    for y, x in zip(*np.nonzero(m)):
        if vu[y, x]:
            continue
        pile = [(y, x)]; vu[y, x] = True; ici = []
        while pile:
            a, b = pile.pop(); ici.append((a, b))
            for a2, b2 in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
                if 0 <= a2 < h and 0 <= b2 < w and m[a2, b2] and not vu[a2, b2]:
                    vu[a2, b2] = True; pile.append((a2, b2))
        c = [(a, b) for a, b in ici if g[a, b]]
        if c:
            ys, xs = [a for a, _ in c], [b for _, b in c]
            out.append([min(xs), min(ys), max(xs) + 1, max(ys) + 1])
    aire = lambda q: (q[2] - q[0]) * (q[3] - q[1])
    encore = True
    while encore:                                            # fondre deux rectangles quand leur réunion ne coûte presque rien
        encore = False
        for i in range(len(out)):
            for j in range(i + 1, len(out)):
                a, b = out[i], out[j]
                u = [min(a[0], b[0]), min(a[1], b[1]), max(a[2], b[2]), max(a[3], b[3])]
                if aire(u) <= 1.1 * (aire(a) + aire(b)) + 6:
                    out[i] = u; del out[j]; encore = True
                    break
            if encore:
                break
    return [(x0 * P4, y0 * P4, min(W, x1 * P4) - x0 * P4, min(H, y1 * P4) - y0 * P4) for x0, y0, x1, y1 in out]


def differe(a, b, seuil=SEUIL):
    """les points qui changent d'une image à l'autre ; la couleur d'un point invisible ne compte pas."""
    d = a.view(np.uint32)[..., 0] != b.view(np.uint32)[..., 0]
    if d.any():                                              # l'écart exact ne se calcule que là où il y en a un
        ys, xs = np.nonzero(d.any(1))[0], np.nonzero(d.any(0))[0]; q = np.s_[ys[0]:ys[-1] + 1, xs[0]:xs[-1] + 1]
        e = np.abs(a[q].astype(np.int16) - b[q].astype(np.int16)) > seuil
        d[q] = (e[..., 0] | e[..., 1] | e[..., 2] | e[..., 3]) & ((a[q][..., 3] > 0) | (b[q][..., 3] > 0))
    return d


def etaler(im):
    """sous les points invisibles, la couleur du plus proche point visible : sinon le bord d'un objet détouré tire vers le noir."""
    a = im[..., 3] > 0
    if a.all() or not a.any():
        return im
    rgb, su = im[..., :3].astype(np.int32), a.copy()
    out = rgb * a[..., None]
    for _ in range(8):
        s, n = np.zeros_like(out), np.zeros(su.shape, np.int32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            q = np.roll(su, (dy, dx), (0, 1)); r = np.roll(out, (dy, dx), (0, 1))
            if dy == 1: q[0] = False
            if dy == -1: q[-1] = False
            if dx == 1: q[:, 0] = False
            if dx == -1: q[:, -1] = False
            s += r * q[..., None]; n += q
        neuf = ~su & (n > 0)
        out[neuf] = s[neuf] // n[neuf][:, None]; su |= neuf
    res = im.copy(); res[..., :3] = out.astype(np.uint8)
    return res


class Image2:
    """une image du jeu : sa clé (comme le code l'appelle), son fichier, son dessin français, sa planche (a ou b)."""
    def __init__(self, cle, rel, outil, planche):
        self.cle, self.rel, self.outil, self.planche = cle, rel, outil, planche


def inventaire(T):
    """toutes les images que les outils savent redessiner et qui sont dans le jeu, sauf les cartes."""
    out = []
    for dos, rel, cle, pl in (('Decors', 'Unity/Assets/_Project/Resources/Decors', 'Decors/', 'a'), ('Ui', 'Unity/Assets/_Project/Resources/Ui', 'Ui/', 'b'), ('ArtUI', 'Unity/Assets/_Project/Art/UI', 'Ui/', 'b')):
        for f in sorted((T / 'fr' / dos).iterdir()):
            if f.suffix in ('.png', '.jpg') and (DEPOT / rel / f.name).exists():
                out.append(Image2(cle + f.stem, f'{rel}/{f.name}', f'{dos}/{f.name}', pl))
    return out


def cartes_du_jeu():
    """les planches animées et les cartes fixes, avec le nom écrit dessus et la taille de leur étiquette."""
    base = 'Unity/Assets/_Project/'
    ls = subprocess.run(['git', '-C', str(DEPOT), 'ls-files', base + 'Resources/CardFlips', base + 'Resources/RobotFlips', base + 'Resources/Heroes', base + 'Art/Placeholders'], capture_output=True, text=True, check=True).stdout.split()
    out = []
    for r in sorted(f for f in ls if f.endswith('.png')):
        dos, n = r.split('/')[-2], Path(r).stem
        if dos in ('CardFlips', 'RobotFlips') and n.startswith('evt_'):
            out.append((f'{dos}/{n}', r, n, 320, 6, 6))
        elif dos in ('CardFlips', 'RobotFlips') and n.startswith('flip_'):
            out.append((f'{dos}/{n}', r, n[5:], 384, 9, 6))
        elif n.startswith('carte_') and not n.startswith('carte_dos'):
            out.append((('Heroes/' if dos == 'Heroes' else 'Cartes/') + n, r, n[6:], 512, 1, 1))
    for h in TETES:
        out.append((f'Ui/visage_{h}', base + f'Resources/Ui/visage_{h}.png', 'melchisedech', 256, 1, 1))
    return out


class Rangement:
    """les morceaux d'une langue : chaque morceau différent n'est rangé qu'une fois."""
    def __init__(self):
        self.pieces, self.poses = {}, {}                      # (planche, empreinte) → image ; clé d'image → (planche, taille, poses)

    def poser(self, cle, planche, taille, im, dx, dy, nx=1, ny=1, px=0, py=0):
        if im.shape[0] % P4 or im.shape[1] % P4:              # le bord d'une image dont la taille n'est pas un multiple de 4
            g = np.zeros(((im.shape[0] + 3) // 4 * 4, (im.shape[1] + 3) // 4 * 4, 4), np.uint8); g[:im.shape[0], :im.shape[1]] = im
        else:
            g = im
        k = (planche, hashlib.md5(g.tobytes() + bytes(str(g.shape), 'ascii')).hexdigest())
        self.pieces.setdefault(k, g)
        self.poses.setdefault(cle, (planche, taille, []))[2].append((k, im.shape[1], im.shape[0], dx, dy, nx, ny, px, py))

    def ranger(self, planche, large):
        """en étagères, du plus haut au plus bas."""
        ks = sorted((k for k in self.pieces if k[0] == planche), key=lambda k: (-self.pieces[k].shape[0], -self.pieces[k].shape[1], k[1]))
        ou, x, y, haut = {}, 0, 0, 0
        for k in ks:
            h, w = self.pieces[k].shape[:2]
            if x + w > large:
                x, y, haut = 0, y + haut, 0
            ou[k] = (x, y); x += w; haut = max(haut, h)
        H = y + haut
        if H > 4096:
            sys.exit(f'planche {planche} trop haute : {H}')
        im = np.zeros((H, large, 4), np.uint8)
        for k in ks:
            p = self.pieces[k]; im[ou[k][1]:ou[k][1] + p.shape[0], ou[k][0]:ou[k][0] + p.shape[1]] = p
        return im, ou


def palette(im):
    if im.mode != 'P':
        return None
    return np.asarray(im.getpalette('RGB'), np.int32).reshape(-1, 3)[[c for _, c in im.getcolors(256)]]


def vers_palette(im, pal):
    """les couleurs exactes d'une planche à 256 couleurs : sans cela, le bord du morceau se devinerait."""
    if pal is None:
        return im
    u, inv = np.unique(im[..., :3].reshape(-1, 3), axis=0, return_inverse=True)
    q = pal[np.abs(u[:, None].astype(np.int32) - pal[None]).sum(2).argmin(1)].astype(np.uint8)
    out = im.copy(); out[..., :3] = q[inv.reshape(-1)].reshape(im.shape[0], im.shape[1], 3)
    return out


def comparer(T, langues):
    rang = {l: Rangement() for l in langues}; sources, pas_a_jour = {}, []

    def objet(i):
        """les morceaux d'un décor ou d'un objet, dans chaque langue."""
        octets = (T / 'fr' / i.outil).read_bytes(); fr, autres = None, {}
        for l in langues:
            f = T / l / i.outil
            if f.exists() and f.read_bytes() != octets:
                fr = lire(T / 'fr' / i.outil) if fr is None else fr
                a = lire(f); d = differe(fr, a)
                if d.any():
                    a = etaler(a) if i.planche == 'b' else a
                    autres[l] = [(a[y:y + h, x:x + w], x, y) for x, y, w, h in boites(d)]
        if not autres:
            return i, None, None
        jeu = lire(DEPOT / i.rel)
        if jeu.shape != fr.shape or differe(jeu, fr, 0).any():
            return i, None, i.rel
        return i, autres, (jeu.shape[1], jeu.shape[0])

    for i, autres, taille in a_plusieurs(objet, inventaire(T)):
        if autres:
            sources[i.cle] = i.rel
            for l, morceaux in autres.items():
                for m, x, y in morceaux:
                    rang[l].poser(i.cle, i.planche, taille, m, x, y)
        elif taille:
            pas_a_jour.append(taille)

    # ---- les cartes : une étiquette par nom, posée sur chaque image de chaque planche
    noms = {f.stem.rsplit('_', 1)[0] for f in (T / 'fr/Noms').glob('*_512.png')}

    def carte(c):
        cle, rel, n, large, nx, ny = c; base = n
        while base not in noms and '_' in base:
            base = base.rsplit('_', 1)[0]
        if base not in noms:
            return cle, rel, None, rel + ' (nom inconnu)'
        im = Image.open(io.BytesIO(du_jeu(rel))); pal = palette(im); jeu = np.asarray(im.convert('RGBA'))
        x, y, w, h = ZONES[large]; px, py = jeu.shape[1] // nx, jeu.shape[0] // ny; fr = lire(T / f'fr/Noms/{base}_{large}.png')
        zones = [jeu[j * py + y:j * py + y + h, k * px + x:k * px + x + w] for j in range(ny) for k in range(nx)]; fond = zones[0][0, 0]
        plat = all(np.abs(z[[0, -1]].astype(int) - fond).max() == 0 and np.abs(z[:, [0, -1]].astype(int) - fond).max() == 0 for z in zones)
        change = max(int(np.abs(z.astype(int) - zones[0]).max()) for z in zones); dessin = int(np.abs(zones[0].astype(int) - fr).max())
        if not plat or change > 16 or (dessin > 40 and cle != 'Cartes/carte_colporteur'):      # cette carte fixe-là dit encore « LE COLPORTEUR » ; il s'appelle Salem
            return cle, rel, None, f'{rel} (étiquette : bord plat {plat}, change de {change}, dessin à {dessin})'
        dedans = 'Flips/flip_' + n + '.png' if large == 384 else 'Evt/' + n + '.png' if large == 320 else ''; f = lire(T / 'fr' / dedans) if dedans and (T / 'fr' / dedans).exists() else None
        autres = {}
        for l in langues:
            q = autres[l] = []; e = lire(T / l / f'Noms/{base}_{large}.png')
            if differe(e, fr).any() or dessin > 40:
                q.append((e if np.abs(fond[:3].astype(int) - e[0, 0, :3]).max() <= 1 else vers_palette(e, pal), x, y, nx, ny, px, py))
            if f is None:
                continue
            a = lire(T / l / dedans)                          # un mot dans le dessin lui-même : image par image
            for j in range(ny):
                for k in range(nx):
                    A, F = (v[j * py:(j + 1) * py, k * px:(k + 1) * px] for v in (a, f)); d = differe(A, F); d[y:y + h, x:x + w] = False
                    q += [(vers_palette(A[b:b + g, a0:a0 + v], pal), k * px + a0, j * py + b) for a0, b, v, g in boites(d)]
        return cle, rel, autres, ('a' if large in (384, 320) else 'b', (jeu.shape[1], jeu.shape[0]))

    for cle, rel, autres, quoi in a_plusieurs(carte, cartes_du_jeu()):
        if autres is None:
            pas_a_jour.append(quoi); continue
        for l, morceaux in autres.items():
            for m, x, y, *rep in morceaux:
                rang[l].poser(cle, *quoi, m, x, y, *rep)
        if any(autres.values()):
            sources[cle] = rel

    # ---- la cinématique du possédé : ses deux phrases, et la planche des quatre héros (quatre cartes fixes côte à côte)
    dos = 'Unity/Assets/_Project/Art/Cinematics/'
    for n in ('texte_sort', 'texte_loyal'):
        jeu, fr = lire(io.BytesIO(du_jeu(dos + n + '.png'))), lire(T / f'fr/Noms/{n}.png')
        if jeu.shape != fr.shape or differe(jeu, fr, 0).any():
            pas_a_jour.append(dos + n + '.png'); continue
        sources['Cinema/' + n] = dos + n + '.png'
        for l in langues:
            a = lire(T / l / f'Noms/{n}.png')
            for x, y, w, h in boites(differe(fr, a)):
                rang[l].poser('Cinema/' + n, 'b', (a.shape[1], a.shape[0]), etaler(a)[y:y + h, x:x + w], x, y)
    jeu = lire(io.BytesIO(du_jeu(dos + 'atlas_heros.png'))); x, y, w, h = ZONES[512]
    if any(differe(jeu[y:y + h, i * 512 + x:i * 512 + x + w], lire(T / f'fr/Noms/{n}_512.png'), 16).any() for i, n in enumerate(TETES[:4])):
        pas_a_jour.append(dos + 'atlas_heros.png')
    else:
        sources['Cinema/atlas_heros'] = dos + 'atlas_heros.png'
        for l in langues:
            for i, n in enumerate(TETES[:4]):
                rang[l].poser('Cinema/atlas_heros', 'b', (jeu.shape[1], jeu.shape[0]), lire(T / l / f'Noms/{n}_512.png'), i * 512 + x, y)
    return rang, sources, pas_a_jour


# ---------------------------------------------------------------- 3. ranger

def meta(f, modele, change=()):
    if f.with_name(f.name + '.meta').exists():
        return
    s = modele.replace('\r\n', '\n').split('\n')
    s = ['guid: ' + hashlib.md5(('peints/' + f.name).encode()).hexdigest() if l.startswith('guid: ') else l for l in s]
    s = '\n'.join(s)
    for a, b in change:
        assert a in s, a
        s = s.replace(a, b, 1)
    f.with_name(f.name + '.meta').write_text(s, encoding='utf-8')


def ecrire(rang, sources):
    out = RES / 'Peints'; out.mkdir(exist_ok=True)
    meta(out, (RES / 'Loc.meta').read_text())
    image = (RES / 'CardFlips/flip_rat.png.meta').read_text(); texte = (RES / 'Loc/en.txt.meta').read_text()

    def une_langue(lr):
        (l, r), ou, dit = lr, {}, []
        for p, large in (('a', 2048), ('b', 2048)):
            im, o = r.ranger(p, large); ou.update(o); f = out / f'{l}_{p}.png'
            Image.fromarray(im if p == 'b' else im[..., :3]).save(f, optimize=True)
            meta(f, image, () if p == 'a' else (('textureCompression: 2', 'textureCompression: 0'),))
            dit.append(f'  {f.name} {im.shape[1]} x {im.shape[0]}, {f.stat().st_size / 1e6:.2f} Mo')
        o = ['# Où poser les mots peints (écrit par Docs/outils/langue/peints/refaire.py, ne pas toucher). Une ligne par image : clé, planche, taille, puis les',
             '# morceaux « x y dans la planche, largeur hauteur, x y dans l\'image » et, s\'il se répète, « colonnes lignes pas-x pas-y ». Origine en haut à gauche.']
        for cle in sorted(r.poses):
            p, (w, h), poses = r.poses[cle]; q = []
            for k, bw, bh, dx, dy, nx, ny, px, py in poses:
                q.append(' '.join(map(str, (*ou[k], bw, bh, dx, dy) + ((nx, ny, px, py) if nx * ny > 1 else ()))))
            o.append('\t'.join([cle, p, f'{w} {h}', *q]))
        f = out / f'{l}.txt'; f.write_text('\n'.join(o) + '\n', encoding='utf-8'); meta(f, texte)
        return dit

    for dit in a_plusieurs(une_langue, rang.items()):
        print('\n'.join(dit))
    noms = {}                                                # LocArt retrouve une image affichée par son seul nom : deux images du jeu ne doivent pas le partager
    for f in subprocess.run(['git', '-C', str(DEPOT), 'ls-files', 'Unity/Assets/_Project'], capture_output=True, text=True, check=True).stdout.splitlines():
        if f.endswith(('.png', '.jpg')):
            noms.setdefault(Path(f).stem, []).append(f)
    for rel in sources.values():
        if len({du_jeu(f) for f in noms[Path(rel).stem]}) > 1:
            print(f'ATTENTION, deux images différentes du même nom : {noms[Path(rel).stem]}')
    s = [f'{hashlib.md5(du_jeu(rel)).hexdigest()}\t{cle}\t{rel}' for cle, rel in sorted(sources.items())]
    (ICI / 'sources.txt').write_text('# Empreinte des images françaises dont les mots sont repeints dans Resources/Peints (écrit par refaire.py). Si l\'une change : repasser refaire.py.\n' + '\n'.join(s) + '\n', encoding='utf-8')


# ---------------------------------------------------------------- 4. relire

def composer(l, cle, jeu, index, planches):
    """ce que fait UI/LocArt.cs : l'image française, plus ses morceaux."""
    a = jeu.copy()
    if cle in index:
        p, _, poses = index[cle]
        for q in poses:
            sx, sy, w, h, dx, dy = q[:6]; nx, ny, px, py = q[6:] or (1, 1, 0, 0)
            for j in range(ny):
                for i in range(nx):
                    a[dy + j * py:dy + j * py + h, dx + i * px:dx + i * px + w] = planches[p][sy:sy + h, sx:sx + w]
    return a


def relire_index(l):
    out = {}
    for s in (RES / f'Peints/{l}.txt').read_text(encoding='utf-8').splitlines():
        if s and s[0] != '#':
            c = s.split('\t'); out[c[0]] = (c[1], tuple(map(int, c[2].split())), [tuple(map(int, q.split())) for q in c[3:]])
    return out


def relire(T, langues, sources):
    """français + morceaux = le dessin de la langue, pour toutes les images redessinées en entier."""
    outils = {i.cle: i for i in inventaire(T)}

    def une_langue(l):
        pire, faux = 0, []
        index = relire_index(l); pl = {p: lire(RES / f'Peints/{l}_{p}.png') for p in 'ab'}
        for cle in index:
            if cle not in outils:
                continue
            a = composer(l, cle, lire(DEPOT / outils[cle].rel), index, pl); b = lire(T / l / outils[cle].outil)
            v = (a[..., 3] > 0) | (b[..., 3] > 0); e = int(np.abs(a.astype(int) - b.astype(int)).max(2)[v].max()); pire = max(pire, e)
            if e > SEUIL:
                faux.append(f'{l} {cle} {e}')
        return pire, faux

    q = a_plusieurs(une_langue, langues)
    return max(p for p, _ in q), [f for _, g in q for f in g]


def planches_a_voir(T, langues, dossier):
    """une planche par langue, toutes les zones repeintes : pour les regarder."""
    dossier.mkdir(parents=True, exist_ok=True); police = ImageFont.load_default(); L, HAUT = 1900, 1500
    rel = {c.split('\t')[1]: c.split('\t')[2] for c in (ICI / 'sources.txt').read_text(encoding='utf-8').splitlines() if c[0] != '#'}
    for l in langues:
        index = relire_index(l); pl = {p: lire(RES / f'Peints/{l}_{p}.png') for p in 'ab'}; cases = []
        for cle in sorted(index):
            if cle.startswith(('CardFlips/', 'RobotFlips/', 'Cartes/', 'Heroes/', 'Cinema/')):
                continue
            a = Image.fromarray(composer(l, cle, lire(DEPOT / rel[cle]), index, pl)); fond = Image.new('RGBA', a.size, (120, 120, 130, 255)); fond.alpha_composite(a)
            qs = [[q[4], q[5], q[4] + q[2], q[5] + q[3]] for q in index[cle][2]]
            i = 0
            while i < len(qs):                               # les morceaux proches se regardent ensemble
                for j in range(i + 1, len(qs)):
                    a1, b1 = qs[i], qs[j]
                    if a1[0] - 60 < b1[2] and b1[0] - 60 < a1[2] and a1[1] - 60 < b1[3] and b1[1] - 60 < a1[3]:
                        qs[i] = [min(a1[0], b1[0]), min(a1[1], b1[1]), max(a1[2], b1[2]), max(a1[3], b1[3])]; del qs[j]; i = -1; break
                i += 1
            for x0, y0, x1, y1 in qs:
                cases.append((cle, fond.crop((max(0, x0 - 24), max(0, y0 - 24), min(a.width, x1 + 24), min(a.height, y1 + 24))).convert('RGB')))
        cases.sort(key=lambda c: -c[1].height); S = Image.new('RGB', (L, HAUT), (40, 40, 46)); D = ImageDraw.Draw(S); x = y = haut = 0; n = 0
        for nom, c in cases:
            k = min(1, 620 / c.width, 330 / c.height); c = c.resize((max(1, int(c.width * k)), max(1, int(c.height * k))), Image.LANCZOS)
            if x + c.width > L:
                x, y, haut = 0, y + haut + 14, 0
            if y + c.height + 14 > HAUT:
                S.save(dossier / f'{l}_{n}.jpg', quality=88); n += 1; S = Image.new('RGB', (L, HAUT), (40, 40, 46)); D = ImageDraw.Draw(S); x = y = haut = 0
            S.paste(c, (x, y)); D.text((x + 1, y + c.height + 1), nom, fill=(255, 255, 0), font=police); x += c.width + 6; haut = max(haut, c.height)
        S.crop((0, 0, L, y + haut + 14)).save(dossier / f'{l}_{n}.jpg', quality=88); print(f'  {l} : {len(cases)} zones, {n + 1} planches')


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('--travail', default='/tmp/mots-peints'); p.add_argument('--groupes'); p.add_argument('--sans-dessin', action='store_true')
    p.add_argument('--planches'); p.add_argument('--combien', type=int, default=os.cpu_count() or 2)
    a = p.parse_args(); T = Path(a.travail); debut = time.time()
    if not a.sans_dessin:
        g = [q for q in commandes(T) if not a.groupes or q in a.groupes.split(',') or not all((T / l / f'fait_{q}').exists() for l in ['fr'] + LANGUES)]
        print('1. dessiner'); tout_dessiner(T, LANGUES, g, a.combien)
    inconnus = mots_inconnus(T)
    if inconnus:
        print(f'\n{len(inconnus)} mots peints sans ligne dans mots.txt (ils restent en français) :\n  ' + '\n  '.join(inconnus))
    print('2. comparer'); rang, sources, vieux = comparer(T, LANGUES)
    if vieux:
        print(f'\n{len(vieux)} images que leur outil ne redessine plus à l\'identique (laissées en français) :\n  ' + '\n  '.join(vieux))
    print('3. ranger'); ecrire(rang, sources)
    print('4. relire'); pire, faux = relire(T, LANGUES, sources)
    print(f'{len(sources)} images, écart le plus grand {pire} sur 255' + (', FAUX : ' + ', '.join(faux) if faux else ''))
    if a.planches:
        planches_a_voir(T, LANGUES, Path(a.planches))
    print(f'{time.time() - debut:.0f} s'); return 1 if faux else 0


if __name__ == '__main__':
    sys.exit(main())

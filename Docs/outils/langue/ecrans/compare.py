#!/usr/bin/env python3
"""compare.py <langue> [lots...] : les défauts d'affichage d'une langue que le français n'a pas.

Lit les relevés faits par lots.sh (/tmp/ecrans-langue/<langue>/<lot>). Les mêmes mesures sont prises dans les deux langues, texte par
texte (le même texte français, au même endroit de l'écran) ; seul ce qui est nettement pire qu'en français sort.
  signes        des lettres que la police n'a pas
  majuscules    tout en capitales, alors que le français ne l'est pas
  coupé, hors écran, déborde      le texte sort de son cadre, de l'écran, ou de l'image qui le portait en français
  se touchent, touche image       deux textes l'un sur l'autre, ou un texte sous une icône
  petit, serré  moins de 12 points à l'écran, ou réduit par LocFit sous 80 %
Devant chaque ligne : la force du défaut, en points d'écran (en français entre parenthèses), puis où le voir (voir.sh).
MAX=60 lignes par sorte, P=2 calculs à la fois, RELEVES=/tmp/ecrans-langue."""
import collections, glob, multiprocessing, os, re, sys

B = os.environ.get('RELEVES', '/tmp/ecrans-langue')
MAX = int(os.environ.get('MAX', '60'))
S = 3.0                                                            # en dessous de trois points, cela ne se voit pas
SORTES = ['signes', 'majuscules', 'coupé', 'hors écran', 'déborde', 'se touchent', 'touche image', 'petit', 'serré']

VOLANT = re.compile('/(?:Effets|Ressenti)/')                        # les dégâts, les « GROS COUP » : ils volent par-dessus tout, en français aussi


def rect(s): return tuple(float(x) for x in s.split(','))
def inter(a, b): return (min(a[2], b[2]) - max(a[0], b[0]), min(a[3], b[3]) - max(a[1], b[1]))
def dedans(a, b, m=0): return a[0] >= b[0] - m and a[1] >= b[1] - m and a[2] <= b[2] + m and a[3] <= b[3] + m
def aire(r): return max(0, r[2] - r[0]) * max(0, r[3] - r[1])
def hors(r, w): return max(w[0] - r[0], w[1] - r[1], r[2] - w[2], r[3] - w[3])
def net(s): return re.sub(r'<[^>]+>', '', s.replace('\\n', ' / '))
def place(p): return re.sub(r'#\d+', '', p)
def feuille(p): return p.split('/')[-1]


def carte(p):
    """le morceau du chemin qui nomme une carte posée (main, paquet, rayon)"""
    m = re.search(r'/((?:Carte |Bagage |Main |Face|Souvenir |Oubli )[^/]*)(?:/|$)', p)
    return m.group(1) if m else ''


def lire(f):
    """un relevé (Releve.cs) : les textes et les images, du fond vers le dessus"""
    e = dict(n=0, T=[], I=[])
    for l in open(f, encoding='utf-8', errors='replace').read().split('\n'):
        c = l.split('\t')
        if c[0] == 'T' and len(c) > 11:
            encre = [rect(r) for r in c[5].split(';') if r]
            e['T'].append(dict(o=int(c[1]), p=c[2], fr=c[3], vu=c[4], encre=encre, z=float(c[7]), k=float(c[8]), a=float(c[9]), clip=rect(c[10]), abs=c[11],
                               r=(min(r[0] for r in encre), min(r[1] for r in encre), max(r[2] for r in encre), max(r[3] for r in encre))))
        elif c[0] == 'I' and len(c) > 5: e['I'].append(dict(o=int(c[1]), p=c[2], nom=c[3], r=rect(c[4]), a=float(c[5])))
        elif c[0] == 'N': e['n'] = int(c[1])
    return e


def etats(l, lot):
    d = f'{B}/{l}/{lot}'
    for f in sorted(glob.glob(d + '/**/*.png', recursive=True)) + sorted(glob.glob(d + '/suivi/*.txt')):
        with open(f, 'rb') as h:
            if h.read(4) == b'\x89PNG': continue                   # une vraie image : pas un relevé
        e = lire(f); e['f'] = f[len(d) + 1:].rsplit('.', 1)[0]; yield e


def mesure(arg):
    """tous les défauts d'un lot, comparables ou non : { sorte + texte français + place : (force, où) }"""
    l, lot = arg; D = {}; vus = set(); posés = set(); larg = {}; ecrans = textes = 0

    def dire(sorte, k, force, t, e, plus=''):
        if (sorte,) + k not in D or force > D[(sorte,) + k][0]: D[(sorte,) + k] = (force, t['vu'], t['fr'], t['p'], e['f'], e['n'], plus)

    for e in etats(l, lot):
        ecrans += 1
        T = [t for t in e['T'] if not feuille(t['p']).startswith("Trait d'encre") and t['a'] >= 0.25]
        petites = [i for i in e['I'] if i['a'] >= 0.3 and i['r'][2] - i['r'][0] <= 260 and i['r'][3] - i['r'][1] <= 260 and not feuille(i['p']).startswith('Trait')]
        portes = [i for i in e['I'] if i['a'] > 0.15 and aire(i['r']) < 1500000]
        for t in T:
            k = (place(t['p']), t['fr']); r = t['r']; u = (t['p'], t['fr'], t['encre'][0], len(t['encre'])); posés.add(k)
            if u in vus: continue
            vus.add(u); textes += 1; s = net(t['vu']); long = len(s) > 1
            main_ = '/Carte ' in t['p'] and r[3] > 1080 or VOLANT.search(t['p'])   # les cartes en main dépassent du bas de l'écran, exprès
            if t['abs']: dire('signes', k, 99, t, e, t['abs'])
            if sum(c.isalpha() for c in s) > 3 and s == s.upper() and s != s.lower() and net(t['fr']) != net(t['fr']).upper(): dire('majuscules', k, 50, t, e)
            if not main_ and hors(r, t['clip']) > S: dire('coupé', k, hors(r, t['clip']), t, e)
            if not main_ and hors(r, (0, 0, 1920, 1080)) > S: dire('hors écran', k, hors(r, (0, 0, 1920, 1080)), t, e)
            if long and t['k'] < 0.8: dire('serré', k, 1 / t['k'], t, e, 'à %.0f %%, %.0f points' % (100 * t['k'], t['z']))
            if long and t['z'] < 12: dire('petit', k, 20 - t['z'], t, e, '%.1f points' % t['z'])
            for i in petites:
                if min(inter(r, i['r'])) <= 4 or dedans(r, i['r'], 2): continue
                meme = carte(t['p']) and carte(t['p']) == carte(i['p'])
                if i['o'] < t['o'] and (min(i['r'][2] - i['r'][0], i['r'][3] - i['r'][1]) > 64 or meme): continue   # un fond, dessous
                if i['o'] < t['o'] and any(i['o'] < j['o'] < t['o'] and j['a'] > 0.85 and dedans(r, j['r'], 4) for j in e['I']): continue   # une bulle ou une carte entre les deux
                x = max(min(inter(q, i['r'])) for q in t['encre'])
                if x > 4: dire('touche image', k + (place(i['p']), i['nom']), x, t, e, i['nom'] + ' ' + feuille(i['p']))
            for i in portes:                                       # de combien le texte sort de chaque image de sa branche
                if i['o'] > t['o'] or i['p'].rsplit('/', 1)[0] not in t['p']: continue
                x = hors(r, i['r']); q = k + (place(i['p']),)
                if q not in larg or x > larg[q][0]: larg[q] = (x, t['vu'], t['fr'], t['p'], e['f'], e['n'], i['nom'] + ' ' + feuille(i['p']))
        fixes = [t for t in T if not VOLANT.search(t['p'])]
        for a, ta in enumerate(fixes):
            for tb in fixes[a + 1:]:
                if min(inter(ta['r'], tb['r'])) <= 3 or carte(ta['p']) and carte(tb['p']) and carte(ta['p']) != carte(tb['p']): continue
                x = max(min(inter(q, h)) for q in ta['encre'] for h in tb['encre'])
                if x <= S + 0.5 or any(tb['o'] > i['o'] > ta['o'] and i['a'] > 0.85 and dedans(ta['r'], i['r'], 4) for i in e['I']): continue   # caché dessous
                dire('se touchent', (place(ta['p']), ta['fr'], place(tb['p']), tb['fr']), x, ta, e, '« ' + net(tb['vu'])[:60] + ' » ' + feuille(tb['p']))
    return ecrans, textes, D, posés, larg


def main(langue, lots):
    W = [(l, lot) for lot in lots for l in ('fr', langue)]
    with multiprocessing.Pool(int(os.environ.get('P', '2'))) as p: R = dict(zip(W, p.map(mesure, W, 1)))
    rap = collections.defaultdict(list); ecrans = textes = 0

    def garder(sorte, x, lot, fr, connu, autre=''): rap[(sorte, feuille(place(x[3])), net(x[1])[:70], autre[:40])].append((x[0], lot, x, fr, connu))

    for lot in lots:
        n, t, D, _, larg = R[(langue, lot)]; _, _, DF, posés, lf = R[('fr', lot)]; ecrans += n; textes += t
        for q, x in D.items():
            f = DF.get(q); sorte = q[0]
            if sorte == 'petit' and f and x[0] < f[0] + 1.2 or sorte not in ('petit', 'signes', 'majuscules', 'serré') and f and x[0] <= f[0] + S: continue
            garder(sorte, x, lot, f[0] if f else None, q[1:3] in posés, x[6] if sorte in ('se touchent', 'touche image') else '')
        for q, x in larg.items():
            if q in lf and lf[q][0] <= 1 and x[0] > S: garder('déborde', x, lot, lf[q][0], True, x[6])
    print(f'{langue} : {ecrans} écrans, {textes} textes posés')
    for g in SORTES:
        xs = sorted(((max(v, key=lambda y: y[0]), len(v)) for k, v in rap.items() if k[0] == g), key=lambda y: -y[0][0]); print(f'\n== {g} : {len(xs)}')
        for (force, lot, x, fr, connu), fois in xs[:MAX]:
            print('%5.1f (fr %s) %s/%s n%s ×%d | %s | « %s » <- « %s » | %s' % (force, '%.0f' % fr if fr is not None else '0' if connu else 'pas vu', lot, x[4], x[5], fois, '/'.join(x[3].split('/')[-3:]), net(x[1])[:80], net(x[2])[:60], x[6]))


if __name__ == '__main__':
    if len(sys.argv) < 2: sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2:] or sorted(d for d in os.listdir(f'{B}/{sys.argv[1]}') if os.path.isdir(f'{B}/fr/{d}')))

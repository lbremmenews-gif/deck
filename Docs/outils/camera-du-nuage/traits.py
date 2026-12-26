# traits.py <dessin> : des traits de feutre tracés comme à la main, pour l'option --traits du plan Boussole (« siège:x/y;x/y…|… », en centièmes de case, y vers le bas).
# Dessin « jardin » : la carte de la capture 06 (graine 8, 16 pas ; la table est en 1,2, la Porte en 1,1, le Trésor en 3,5, la Fête foraine en 5,5).
import math, random, sys

def lisse(p, n=36):
    """Une courbe qui passe par les points (Catmull-Rom), en n points réguliers."""
    q = [p[0]] + p + [p[-1]]
    out = []
    for i in range(n):
        t = i * (len(p) - 1) / (n - 1)
        k = min(int(t), len(p) - 2)
        u = t - k
        a, b, c, d = q[k:k + 4]
        out.append(tuple(0.5 * (2 * b[j] + (c[j] - a[j]) * u + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * u * u + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * u ** 3) for j in (0, 1)))
    return out

def tremble(p, f=1.2):
    return [(x + random.uniform(-f, f), y + random.uniform(-f, f)) for x, y in p]

def rond(x, y, rx, ry, depart=-2.0, tours=1.12):
    """Un rond pas tout à fait fermé : la main dépasse son point de départ."""
    a = [depart + tours * 2 * math.pi * i / 35 for i in range(36)]
    return tremble([(x + (rx + 5 * i / 35) * math.cos(t), y + (ry + 4 * i / 35) * math.sin(t)) for i, t in enumerate(a)])

def fleche(*p, tete=34):
    c = tremble(lisse(list(p)))
    (x0, y0), (x1, y1) = c[-6], c[-1]
    a = math.atan2(y1 - y0, x1 - x0)
    pointe = [(x1 + tete * math.cos(a + s * 2.55), y1 + tete * math.sin(a + s * 2.55)) for s in (1, -1)]
    return [c, tremble([pointe[0], (x1 + 2, y1 + 1), pointe[1]], 0.8)]

def croix(x, y, r):
    return [tremble(lisse([(x - r, y - r * 0.9), (x, y + 2), (x + r, y + r)], 12)), tremble(lisse([(x + r * 0.95, y - r), (x + 1, y - 1), (x - r, y + r * 0.95)], 12))]

def question(x, y, r):
    return [tremble(lisse([(x - r * .55, y - r * .55), (x - r * .1, y - r), (x + r * .5, y - r * .6), (x + r * .3, y - r * .1), (x, y + r * .2), (x, y + r * .5)], 24), 0.6), [(x, y + r * .88), (x + 2, y + r * .92)]]

def jardin():
    random.seed(3)
    L = [(0, rond(150, 152, 62, 60))]                                                            # le Rat : la Porte est là
    L += [(2, t) for t in fleche((196, 292), (238, 372), (330, 432), (430, 500), (498, 548))]    # le Hibou : à la fête foraine !
    L += [(1, rond(350, 545, 61, 47, 2.2))]                                                      # le Crapaud : le trésor
    L += [(3, t) for t in croix(48, 250, 40)]                                                    # le Serpent : surtout pas là
    L += [(3, t) for t in question(350, 150, 36)]                                                # … et une question
    return L

if __name__ == '__main__':
    print('|'.join(f"{s}:" + ';'.join(f"{round(x)}/{round(y)}" for x, y in t) for s, t in {'jardin': jardin}[sys.argv[1]]()))

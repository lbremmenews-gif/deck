# Maquette du compte rendu d'un vote en images (CombatScreen.Report.cs), aux mêmes mesures que le code, avec les vrais dessins du jeu.
# python3 outils/compterendu.py <sortie.png> [jugement|innocent] [capture de fond, vue à 5 % sous le voile]
import sys, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
U = os.path.join(os.path.dirname(__file__), '../../../Unity/Assets/_Project')
FONT = U + '/Art/Fonts/'
def font(name, size): return ImageFont.truetype(FONT + name, int(size))
def hexc(h, a=255): return ((h >> 16) & 255, (h >> 8) & 255, h & 255, a)
CREAM, INK, MUTED, GOLD, PAPER, NIGHT = hexc(0xefe4c8), hexc(0x15131a), hexc(0xb9ac8f), hexc(0xe0ac35), hexc(0xf4efe0), hexc(0x1d1a23)
RED, GREEN = hexc(0xc2412b), hexc(0x3f6b4a)
W, H = 1920, 1080

def paste(base, im, cx, cy, angle=0, alpha=1.0):
    if angle: im = im.rotate(angle, resample=Image.BICUBIC, expand=True)
    if alpha < 1: a = im.getchannel('A').point(lambda v: int(v * alpha)); im.putalpha(a)
    base.alpha_composite(im, (int(cx - im.width / 2), int(cy - im.height / 2)))

def text_img(s, f, fill, spacing=0):
    d = ImageDraw.Draw(Image.new('RGBA', (1, 1)))
    if spacing:
        ws = [d.textlength(ch, font=f) for ch in s]; w = int(sum(ws) + spacing * (len(s) - 1)) + 4
    else: w = int(d.textlength(s, font=f)) + 4
    asc, desc = f.getmetrics(); im = Image.new('RGBA', (w, asc + desc + 4), (0, 0, 0, 0)); dd = ImageDraw.Draw(im)
    if spacing:
        x = 2
        for ch, cw in zip(s, ws): dd.text((x, 2), ch, font=f, fill=fill); x += cw + spacing
    else: dd.text((2, 2), s, font=f, fill=fill)
    return im

def text(base, s, cx, cy, f, fill, maxw=None, spacing=0, angle=0):
    im = text_img(s, f, fill, spacing)
    if maxw and im.width > maxw: im = im.resize((int(maxw), int(im.height * maxw / im.width)), Image.LANCZOS)
    paste(base, im, cx, cy, angle)

def wrap(s, f, maxw):
    d = ImageDraw.Draw(Image.new('RGBA', (1, 1))); lines, cur = [], ''
    for w in s.split():
        t = (cur + ' ' + w).strip()
        if d.textlength(t, font=f) <= maxw: cur = t
        else: lines.append(cur); cur = w
    if cur: lines.append(cur)
    return lines

def tint(im, col):
    r, g, b, a = im.split(); c = Image.new('RGBA', im.size, col[:3] + (255,)); c.putalpha(a)
    return Image.composite(Image.blend(im.convert('RGBA'), c, 0.0), c, Image.new('L', im.size, 0)) if False else Image.merge('RGBA', [Image.eval(ch, lambda v, k=k: v * k // 255) for ch, k in zip((r, g, b), col[:3])] + [a])

def sprite(name): return Image.open(U + '/Art/UI/' + name + '.png').convert('RGBA')

def card(cls, w, h):
    sh = Image.open(U + '/Art/Cards/flip_' + cls + '.png').convert('RGBA'); cw, ch = sh.width // 9, sh.height // 6
    return sh.crop((0, 0, cw, ch)).resize((int(w), int(h)), Image.LANCZOS)

def rect(w, h, fill, edge=None, ew=0):
    im = Image.new('RGBA', (int(w + 2 * ew), int(h + 2 * ew)), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    if edge: d.rectangle([0, 0, im.width - 1, im.height - 1], fill=edge)
    d.rectangle([ew, ew, ew + w - 1, ew + h - 1], fill=fill); return im

SEATS = [(0, 'rat', 'Le Rat'), (1, 'crapaud', 'Le Crapaud'), (2, 'hibou', 'Le Hibou'), (3, 'serpent', 'Le Serpent')]
CASES = {
    'jugement': dict(title='Le Jugement', votes=[3, 2, 3, 3], focus=3, stamp='DÉLIVRÉ', verdict="C'était lui.",
        gifts=[(0, 'auriculaire', "L'Auriculaire Béni", 'Au premier tour de chaque combat : pioche 2 cartes de plus.'),
               (1, 'plume_tombee', 'La Plume Tombée', 'Au premier tour de chaque combat : +1 énergie.'),
               (2, 'eteignoir', "L'Éteignoir", 'Au début de chaque combat : le héros le plus blessé gagne 8 Armure.')],
        rest=['Il revient avec son jeu du premier jour.', 'Mais Melchisédech est entré dans l\'un de vous quatre. Personne ne sait qui.']),
    'innocent': dict(title='Le Jugement', votes=[1, 3, 1, 1], focus=1, stamp='INNOCENT', verdict="Ce n'était pas lui.",
        gifts=[(1, 'carte:opprobre', 'Opprobre', 'Une Malédiction dans son deck.')],
        rest=['La Dîme monte de 1. Quelque part, quelqu\'un se retient de rire.']),
}

def main():
    out = sys.argv[1]; case = CASES[sys.argv[2] if len(sys.argv) > 2 else 'jugement']; me = 0
    base = Image.new('RGBA', (W, H), NIGHT)
    if len(sys.argv) > 3:
        # le voile du jeu (opaque) se mélange en espace linéaire, comme dans Unity
        import numpy as np
        bg = np.asarray(Image.open(sys.argv[3]).convert('RGB').resize((W, H)), dtype=np.float32) / 255
        lin = lambda c: np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
        srgb = lambda c: np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)
        v = lin(np.array([29, 26, 35], dtype=np.float32) / 255)
        mix = srgb(lin(bg) * 0.0 + v * 1.0)
        base = Image.fromarray((mix * 255 + 0.5).astype('uint8')).convert('RGBA')
    # le ruban du titre
    paste(base, tint(sprite('ruban_titre').resize((780, 84)), hexc(0xe8573f)), 960, 92)
    text(base, case['title'].upper(), 960, 90, font('MelchisedecTexte-Bold.ttf', 32), CREAM, 640, 7)
    # les cartes, les voix, le désigné
    step, K, CW, CH, CY = 300, 1.14, 180, 281, 384
    bottom = CY + CH * 0.5 * K
    for i, (p, cls, name) in enumerate(SEATS):
        focus = p == case['focus']; cx = 960 + (i - 1.5) * step; k = K if focus else 1; cy = CY - (12 if focus else 0)
        tilt = -2.5 if focus else (-0.6 if i % 2 == 0 else 0.7)
        if focus:
            g = Image.new('RGBA', (342, 421), (0, 0, 0, 0)); ImageDraw.Draw(g).ellipse([0, 0, 341, 420], fill=(255, 217, 140, 41)); g = g.filter(ImageFilter.GaussianBlur(30)); paste(base, g, cx, cy)
        c = card(cls, CW * k, CH * k)
        shade = Image.new('RGBA', c.size, (29, 26, 35, 56)); paste(base, shade, cx + 10, cy + 12, -tilt, 0.42 if (case['focus'] >= 0 and not focus) else 1)
        paste(base, c, cx, cy, -tilt, 0.42 if (case['focus'] >= 0 and not focus) else 1)
        nm = 'toi' if p == me else name
        f = font('MelchisedecTexte-Bold.ttf' if focus else 'MelchisedecTexte-Medium.ttf', 22)
        text(base, nm, cx, bottom + 20, f, CREAM if focus else MUTED)
        voters = [q for q, v in enumerate(case['votes']) if v == p]
        for j, q in enumerate(voters):
            paste(base, sprite('signe_' + SEATS[q][1]).resize((42, 42), Image.LANCZOS), cx + (j - (len(voters) - 1) * 0.5) * 46, cy - CH * k * 0.5 - 30)
        if focus and case['stamp']:
            word = case['stamp']; sw = max(170, len(word) * 26 + 40); col = GREEN if word == 'DÉLIVRÉ' else RED
            st = rect(sw, 64, (245, 237, 219, 219)); d = ImageDraw.Draw(st); d.rectangle([0, 0, sw - 1, 63], outline=col, width=5)
            t = text_img(word, font('MelchisedecTexte-Bold.ttf', 34), col, 5)
            if t.width > sw - 20: t = t.resize((sw - 20, int(t.height * (sw - 20) / t.width)), Image.LANCZOS)
            st.alpha_composite(t, ((sw - t.width) // 2, (64 - t.height) // 2)); paste(base, st, cx, cy + 34, 12)
    y = bottom + 40
    # la phrase courte
    cy = y + 48
    paste(base, rect(1180, 84, (0, 0, 0, 89)), 966, cy + 8)
    band = rect(1180, 84, CREAM, INK, 4)
    paper = Image.open(U + '/Art/UI/papier_panneau.png').convert('RGBA').resize((1180, 84)) if os.path.exists(U + '/Art/UI/papier_panneau.png') else None
    if paper: band.alpha_composite(paper, (4, 4))
    paste(base, band, 960, cy)
    text(base, case['verdict'], 960, cy - 2, font('MelchisedecTexte-Bold.ttf', 34), INK, 1120)
    y += 110
    # les cadeaux
    gifts = case['gifts']; n = len(gifts); gw = max(280, min(420, 1500 / n - 24)); gh = 140; cy = y + 84
    for i, (p, gid, gname, gtext) in enumerate(gifts):
        cx = 960 + (i - (n - 1) * 0.5) * (gw + 24); tilt = -0.8 if i % 2 == 0 else 0.9
        h = Image.new('RGBA', (int(gw) + 40, gh + 40), (0, 0, 0, 0)); ox, oy = 20, 20
        h.alpha_composite(rect(gw, gh, (0, 0, 0, 77)), (ox + 7, oy + 8))
        h.alpha_composite(rect(gw - 6, gh - 6, hexc(0xe9dcc8) if gid.startswith('carte:') else PAPER, INK, 3), (ox, oy))
        ix = ox + 64
        if gid.startswith('carte:'):
            art = Image.open(U + '/Resources/CardArt/' + gid[6:] + '.png').convert('RGBA').resize((104, 72), Image.LANCZOS)
            h.alpha_composite(rect(110, 78, INK), (int(ix - 55), oy + gh // 2 - 39)); h.alpha_composite(art, (int(ix - 52), oy + gh // 2 - 36))
        else:
            rel = Image.open(U + '/Resources/Relics/' + gid + '.png').convert('RGBA').resize((96, 96), Image.LANCZOS); h.alpha_composite(rel, (int(ix - 48), oy + gh // 2 - 48))
        d = ImageDraw.Draw(h); tx0 = ox + gw / 2 + 50 - (gw - 150) / 2
        d.text((tx0, oy + 14), gname, font=font('MelchisedecTexte-Bold.ttf', 23), fill=INK)
        ft = font('MelchisedecTexte-Medium.ttf', 18)
        for j, l in enumerate(wrap(gtext, ft, gw - 150)[:3]): d.text((tx0, oy + 52 + j * 23), l, font=ft, fill=INK)
        sg = sprite('signe_' + SEATS[p][1]).resize((46, 46), Image.LANCZOS); h.alpha_composite(sg, (ox - 19, oy - 19))
        paste(base, h, cx, cy, -tilt)
    y += 186
    for l in case['rest'][:3]:
        if y + 30 > 992: break
        f = font('MelchisedecTexte-Medium.ttf', 25)
        im = text_img(l, f, CREAM); im = im.transform(im.size, Image.AFFINE, (1, 0.2, -0.2 * im.height / 2, 0, 1, 0), Image.BICUBIC)
        if im.width > 1320: im = im.resize((1320, int(im.height * 1320 / im.width)), Image.LANCZOS)
        paste(base, im, 960, y + 30); y += 56
    # la languette « suite »
    paste(base, sprite('languette_suite'), 1835, 950)
    text(base, 'suite', 1846, 1028, font('MelchisedecTexte-Medium.ttf', 19), CREAM)
    base.convert('RGB').save(out)

main()

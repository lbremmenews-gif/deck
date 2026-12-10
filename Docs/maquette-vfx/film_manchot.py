#!/usr/bin/env python3
"""Un petit film du Manchot (la machine à sous du Carole Hotel), avec ses bruits, pour le montrer sans lancer le jeu.
  node manchotshot.js <maquettes>                              (écrit hall_vide.png : le hall sans la machine)
  python3 film_manchot.py <Unity/Assets/_Project> <maquettes> <film.mp4>
Les pièces sont celles du jeu (Resources/Ui/manchot_*, Resources/Decors/manchot_coin, Art/UI/bouton_jaune…), posées et animées comme
CombatScreen.Slot.cs : mêmes places, mêmes horloges (bras, roues, arrêts, cagnotte, lézard), mêmes bruits (Resources/Audio/Sons/manchot_*),
la musique de l'hôtel dessous. Les textes sont écrits avec la police du jeu (DejaVu Serif) ; l'italique de TextMesh Pro est imité en penchant.
Le déroulé : le hall (un autre joueur tire le bras, les ampoules courent), un clic sur la machine, puis quatre tirages :
trois terres plates, rien, la cagnotte (trois yeux, avec le suspense des deux premières roues pareilles), trois lézards."""
import sys, os, math, wave, subprocess, tempfile
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SR, FPS = 44100, 24
SYMBOLS = ['oeil', 'fez', 'terre', 'fiole', 'pain', 'lezard']
STRIP = [[0, 1, 2, 3, 4, 5], [0, 3, 1, 5, 2, 4], [0, 4, 2, 5, 1, 3]]
WIN_X, WIN_Y, WIN_W, WIN_H, CELL = [687, 855, 1023], 562, 150, 204, 150
LEVER, SPIN_FROM, FIRST_STOP, GAP, SUSPENSE, SETTLE, SPEED = 0.12, 0.42, 1.05, 0.45, 0.7, 0.3, 13.0
MOUTH, SLOT, BUTTON = (930.0, 911.0), (1148.0, 818.0), (1635.0, 690.0)
CREAM, INK, RED, OCHRE, GREEN, MUTED = (0xef, 0xe4, 0xc8), (0x15, 0x13, 0x1a), (0xc2, 0x41, 0x2b), (0xe0, 0xac, 0x35), (0x4f, 0x7d, 0x55), (0x6f, 0x65, 0x59)

# ---------------------------------------------------------------- le déroulé
HALL_END = 2.6           # le clic sur la machine du hall
OTHER_PULL = 0.9         # un autre joueur tire le bras, dans le hall
START_GOLD, START_POT = 200, 85
PULLS = [  # instant du clic, roues, issue, pièces rendues, PV, phrase de la feuille, gain écrit, couleur
    (4.0, [2, 2, 2], 'terre', 30, 0, "Trois terres plates. Rien ne roule, tout glisse vers toi : +30 pièces.", "+30 pièces", GREEN),
    (8.1, [1, 4, 0], 'rien', 0, 0, "Rien. Le Manchot avale ta pièce et fait un petit bruit content.", "", GREEN),
    (11.2, [0, 0, 0], 'cagnotte', None, 0, None, None, GREEN),
    (17.6, [5, 5, 5], 'lezard', 0, -5, "Trois lézards. Il te mord la patte : -5 PV. Ils sont partout.", "−5 PV", RED),
]
END = 22.6


def stops_of(T, reels):
    t0 = T + FIRST_STOP
    near = reels[0] == reels[1]
    st = [t0 + GAP * i + (SUSPENSE if i == 2 and near else 0.0) for i in range(3)]
    return st, st[2] + 0.18


def plan():
    """Ce que montre l'écran après chaque tirage : pièces, cagnotte, tirages restants, phrases."""
    gold, pot, left, out = START_GOLD, START_POT, 5, []
    for (T, reels, outcome, back, hp, text, gain, color) in PULLS:
        before_gold, before_pot = gold, pot
        gold -= 10; left -= 1
        if outcome == 'cagnotte':
            back = pot; pot = 50
            text = "TROIS YEUX. Le Manchot te regarde de tous ses yeux, puis il vomit la cagnotte : +%d pièces." % back
            gain = "+%d pièces" % back
        elif outcome in ('rien', 'fiole', 'pain', 'lezard', 'piege'):
            pot += 5
        gold += back
        st, reveal = stops_of(T, reels)
        out.append(dict(T=T, reels=reels, outcome=outcome, gold=gold, gold_before=before_gold - 10, pot=pot, pot_before=before_pot,
                        left=left, text=text, gain=gain, color=color, stops=st, reveal=reveal))
    return out


# ---------------------------------------------------------------- outils d'image
class Kit:
    def __init__(self, root):
        self.root = root; self.cache = {}; self.fonts = {}

    def img(self, rel):
        if rel not in self.cache:
            self.cache[rel] = Image.open(os.path.join(self.root, rel)).convert('RGBA')
        return self.cache[rel]

    def ui(self, name): return self.img('Resources/Ui/' + name + '.png')

    def font(self, size, bold):
        k = (round(size), bold)
        if k not in self.fonts:
            self.fonts[k] = ImageFont.truetype(os.path.join(self.root, 'Art/Fonts', 'DejaVuSerif-Bold.ttf' if bold else 'DejaVuSerif.ttf'), round(size))
        return self.fonts[k]


def faded(im, a):
    if a >= 0.999: return im
    im = im.copy(); al = im.getchannel('A').point(lambda v: int(v * a)); im.putalpha(al); return im


def put(base, im, x, y, alpha=1.0):
    """Pose une image (coin haut gauche x, y), même en partie hors de l'écran."""
    if im is None or alpha <= 0.003: return
    x, y = int(round(x)), int(round(y))
    W, H = base.size; w, h = im.size
    x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    if x0 >= x1 or y0 >= y1: return
    piece = im.crop((x0 - x, y0 - y, x1 - x, y1 - y))
    base.alpha_composite(faded(piece, alpha), (x0, y0))


def put_box(base, im, cx, cy, w, h, alpha=1.0, tint=None):
    """Comme Place() : l'image étirée dans un rectangle centré."""
    im = im.resize((max(1, int(round(w))), max(1, int(round(h)))), Image.LANCZOS)
    if tint is not None:
        r, g, b, a = im.split()
        r = r.point(lambda v: int(v * tint[0])); g = g.point(lambda v: int(v * tint[1])); b = b.point(lambda v: int(v * tint[2]))
        im = Image.merge('RGBA', (r, g, b, a))
    put(base, im, cx - w / 2, cy - h / 2, alpha)


def text(base, kit, s, cx, cy, size, color, bold=False, w=None, h=None, spacing=0.0, wrap=False, minsize=None, italic=False, alpha=1.0, scale=1.0):
    """Un texte centré dans le rectangle (cx, cy, w, h), comme Txt() : retour à la ligne et taille automatique si demandés."""
    if not s or alpha <= 0.003: return
    size *= scale

    def lines_for(sz):
        f = kit.font(sz, bold)
        if not wrap or w is None: return f, [s]
        out, cur = [], ''
        for word in s.split(' '):
            t = (cur + ' ' + word).strip()
            if cur and line_w(f, t, sz) > w * scale: out.append(cur); cur = word
            else: cur = t
        out.append(cur)
        return f, out

    def line_w(f, t, sz): return f.getlength(t) + spacing * sz / 100.0 * max(0, len(t) - 1)

    sz = size
    f, lines = lines_for(sz)
    if minsize is not None and h is not None:
        while sz > minsize * scale and (len(lines) * sz * 1.17 > h * scale or max(line_w(f, l, sz) for l in lines) > (w or 9999) * scale):
            sz -= 1; f, lines = lines_for(sz)
    lh = sz * 1.17
    total = lh * len(lines)
    pad = int(sz)
    layer = Image.new('RGBA', (int(max(line_w(f, l, sz) for l in lines)) + 2 * pad, int(total) + 2 * pad), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    asc, desc = f.getmetrics()
    for i, l in enumerate(lines):
        lw = line_w(f, l, sz)
        x = pad + (layer.size[0] - 2 * pad - lw) / 2
        y = pad + i * lh + (lh - (asc + desc)) / 2
        if spacing == 0: d.text((x, y), l, font=f, fill=color + (255,))
        else:
            for ch in l:
                d.text((x, y), ch, font=f, fill=color + (255,)); x += f.getlength(ch) + spacing * sz / 100.0
    if italic:
        k = 0.21
        layer = layer.transform(layer.size, Image.AFFINE, (1, k, -k * layer.size[1] / 2, 0, 1, 0), resample=Image.BICUBIC)
    put(base, layer, cx - layer.size[0] / 2, cy - layer.size[1] / 2, alpha)


# ---------------------------------------------------------------- les horloges du jeu (CombatScreen.Slot.cs)
def slot_arm(t):
    if t < 0 or t > 1.05: return 1.0
    if t < 0.25: u = t / 0.25; return 1 + (-0.85 - 1) * u * u
    if t < 0.42: return -0.85
    v = (t - 0.42) / 0.63
    return -0.85 + (1 + 0.85) * (1 - (1 - v) ** 3) + 0.08 * math.sin(v * math.pi * 3) * (1 - v)


def slot_bounce(u):
    if u >= 1 or u < 0: return 0.0
    if u < 0.4: a = u / 0.4; return -80 + (16 + 80) * a * a
    b = (u - 0.4) / 0.6
    return 16 * (1 - b) * math.cos(b * math.pi * 2)


def slot_fade(t, life):
    if t < 0 or t > life: return 0.0
    return min(1.0, t / 0.15) * max(0.0, min(1.0, (life - t) / 0.5))


def lights(t, fast, every):
    if every: on = (t * 8) % 2 < 1; return (1.0, 1.0) if on else (0.2, 0.2)
    first = (t * (6 if fast else 0.8)) % 2 < 1
    return (1.0 if fast else 0.85, 0.1) if first else (0.1, 1.0 if fast else 0.85)


def arm_piece(base, im, sy, px, py, pivot_x, pivot_y, ox=0.0, oy=0.0):
    """Le bras qui tourne autour de l'épaule : localScale y = sy (négatif : il se retourne vers nous)."""
    w, h = im.size
    if abs(sy) < 0.01: return
    hh = max(1, int(round(h * abs(sy))))
    a = im.resize((w, hh), Image.LANCZOS)
    if sy < 0: a = a.transpose(Image.FLIP_TOP_BOTTOM); top = pivot_y - (h - py) * abs(sy)
    else: top = pivot_y - py * sy
    put(base, a, pivot_x - px + ox, top + oy)


# ---------------------------------------------------------------- les deux écrans
HALL_K = 0.9   # comme Unity (CombatScreen.Slot.cs, SlotHall) : les pièces à 90 %, debout contre le mur à droite de Salem, base à y 648


def hall_piece(kit, name, w, h):
    key = ('hall', name)
    if key not in kit.cache: kit.cache[key] = kit.ui(name).resize((round(w * HALL_K), round(h * HALL_K)), Image.LANCZOS)
    return kit.cache[key]


def draw_hall(kit, hall, t):
    base = hall.copy()
    k = HALL_K
    x0, y0 = 1915 - 234 * k, 648 - 256 * k
    lift = -4 if 2.1 <= t < HALL_END else 0      # la souris passe sur la machine : elle monte un peu (HoverLift)
    table = 0 <= t - OTHER_PULL < 2.6
    la, lb = lights(t, table, False)
    put(base, hall_piece(kit, 'manchot_petit', 234, 262), x0, y0 + lift)
    put(base, hall_piece(kit, 'manchot_petit_feux_a', 234, 262), x0, y0 + lift, la)
    put(base, hall_piece(kit, 'manchot_petit_feux_b', 234, 262), x0, y0 + lift, lb)
    arm_piece(base, hall_piece(kit, 'manchot_petit_bras', 44, 110), slot_arm(t - OTHER_PULL), 24 * k, 100 * k, x0 + 218 * k, y0 + 159.4 * k + lift)
    put(base, hall_piece(kit, 'manchot_petit_rotule', 234, 262), x0, y0 + lift)
    return base


def reel_cells(t, k, P, before):
    """Les cases de la roue k : (symbole, flou, décalage y) pour les trois cases, comme SlotReels."""
    strip = STRIP[k]
    if P is None:
        m = strip.index(before[k])
        return [(strip[(m + 1 - j) % 6], False, (j - 1) * CELL) for j in range(3)]
    spin0 = P['T'] + SPIN_FROM
    moving = t >= spin0 and t < P['stops'][k]
    show = before[k] if t < P['stops'][k] else P['reels'][k]
    if moving:
        p = strip.index(before[k]) + (t - spin0) * SPEED
        n = math.floor(p); off = (p - n) * CELL
        return [(strip[(n + 1 - j) % 6], True, off + (j - 1) * CELL) for j in range(3)]
    m = strip.index(show)
    y = slot_bounce((t - P['stops'][k]) / SETTLE) if t >= P['stops'][k] else 0.0
    return [(strip[(m + 1 - j) % 6], False, y + (j - 1) * CELL) for j in range(3)]


def draw_machine(kit, static, t, plans):
    base = static.copy()
    P = None; before = [1, 0, 5]
    for i, p in enumerate(plans):
        if p['T'] <= t: P = p; before = plans[i - 1]['reels'] if i > 0 else [1, 0, 5]
    rolling = P is not None and t < P['reveal']
    since = t - P['reveal'] if P else -99
    shown = P is not None and t >= P['reveal']
    oc = P['outcome'] if P else ''
    jackpot = shown and oc == 'cagnotte' and since < 4.5
    gain = shown and oc in ('fez', 'terre', 'fiole', 'pain') and since < 2.5
    bite = oc in ('lezard', 'piege')
    # la machine tremble
    amp = 1.2 if rolling and t - P['T'] > SPIN_FROM else 0.0
    if shown and bite and since < 0.5: amp = 7 * (1 - since / 0.5)
    if jackpot and since < 1.5: amp = 4 * (1 - since / 1.5)
    if shown and oc == 'rien' and since < 0.35: amp = 2
    ox, oy = (amp * math.sin(t * 61), -amp * 0.6 * math.sin(t * 47)) if amp > 0 else (0.0, 0.0)
    put(base, kit.ui('manchot_corps'), 480 + ox, 180 + oy)
    for k in range(3):
        win = Image.new('RGBA', (WIN_W, WIN_H), (0, 0, 0, 0))
        for (sym, blur, y) in reel_cells(t, k, P, before):
            top = WIN_H / 2 + y - CELL / 2
            put(win, kit.ui('manchot_' + SYMBOLS[sym] + ('_flou' if blur else '')), 0, top)
        put(base, win, WIN_X[k] + ox, WIN_Y + oy)
    put(base, kit.ui('manchot_vitre'), 680 + ox, 556 + oy)
    la, lb = lights(t, rolling or gain, jackpot)
    put(base, kit.ui('manchot_feux_a'), 600 + ox, 240 + oy, la)
    put(base, kit.ui('manchot_feux_b'), 600 + ox, 240 + oy, lb)
    put(base, kit.ui('manchot_oeil_ouvert'), 480 + ox, 180 + oy, slot_fade(since, 4.5) if jackpot else 0)
    put(base, kit.ui('manchot_oeil_reptile'), 480 + ox, 180 + oy, slot_fade(since, 2.6) if shown and bite and since < 2.6 else 0)
    bob = 4 * math.sin(t * 1.7) + (8 * abs(math.sin(since * 9)) if jackpot else 0)
    put(base, kit.ui('manchot_aureole'), 796 + ox, 186 - bob + oy)
    # ce qui sort de la bouche
    n = {'cagnotte': 16, 'fez': 7, 'terre': 5, 'paire': 1}.get(oc, 0) if P else 0
    coin = kit.ui('jouet_piece')
    for k in range(n):
        tk = since - 0.06 * k
        if not shown or tk < 0 or tk > 4: continue
        u = max(0.0, min(1.0, tk / 0.45)); side = ((k * 7) % 11 - 5) / 5
        lx, ly = MOUTH[0] + side * 110, 950 + ((k * 5) % 3) * 6
        px = MOUTH[0] + (lx - MOUTH[0]) * u; py = MOUTH[1] + (ly - MOUTH[1]) * u - 70 * math.sin(u * math.pi)
        c = coin.resize((38, 38), Image.LANCZOS).rotate((1 - u) * 360 * (1 if k % 2 == 0 else -1), resample=Image.BICUBIC)
        put(base, c, px - 19 + ox, py - 19 + oy, 1.0 if tk < 3.4 else 1 - (tk - 3.4) / 0.6)
    if P is not None and shown and bite:
        kk = since
        sc = 0.0 if kk < 0 or kk > 1.8 else (0.25 + (1.25 - 0.25) * kk / 0.14 if kk < 0.14 else 1.25 + (1 - 1.25) * (kk - 0.14) / 0.16 if kk < 0.3 else 1.0 if kk < 1.3 else 1 + (0.25 - 1) * (kk - 1.3) / 0.5)
        if sc > 0.01:
            b = kit.ui('manchot_bete'); bw, bh = int(310 * sc), int(200 * sc)
            put(base, b.resize((max(1, bw), max(1, bh)), Image.LANCZOS), MOUTH[0] - 300 * sc + ox, MOUTH[1] - 110 * sc + oy, 1.0 if kk < 1.3 else 1 - (kk - 1.3) / 0.5)
    if P is not None:
        tc = t - P['T']
        if 0 <= tc < 0.32:
            u = tc / 0.32
            px = BUTTON[0] + (SLOT[0] - BUTTON[0]) * u; py = BUTTON[1] + (SLOT[1] - BUTTON[1]) * u - 120 * math.sin(u * math.pi)
            s = 34 * (1.1 + (0.55 - 1.1) * u)
            put_box(base, coin, px + ox, py + oy, s, s)
    arm_piece(base, kit.ui('manchot_bras'), slot_arm(t - P['T'] - LEVER) if P else 1.0, 80, 345, 1262, 736, ox, oy)
    put(base, kit.ui('manchot_rotule'), 1232 + ox, 706 + oy)
    pot = P['pot_before'] if rolling else (P['pot'] if P else START_POT)
    text(base, kit, str(pot), 992 + ox, 516 + oy, 38, OCHRE, bold=True, spacing=4)
    text(base, kit, '10', 1148 + ox, 847 + oy, 17, INK, bold=True)
    # la feuille du tirage
    if P is None:
        body, g, gc, gold, left = "Glisse une pièce et serre-lui la main. Trois yeux, et il te donne la cagnotte.", "", GREEN, START_GOLD, 5
    else:
        body, g, gc, gold, left = P['text'], P['gain'], P['color'], (P['gold_before'] if rolling else P['gold']), P['left']
    if rolling:
        text(base, kit, "Les roues tournent…", 1635, 430, 26, INK, italic=True)
    else:
        text(base, kit, body, 1635, 404, 24, INK, w=410, h=120, wrap=True, minsize=16)
        pop = 1 + 0.35 * (1 - since / 0.5) if P is not None and 0 <= since < 0.5 else 1.0
        text(base, kit, g, 1635, 498, 40, gc, bold=True, scale=pop)
    text(base, kit, "Tirages : %d sur 5" % left, 1535, 566, 21, INK)
    text(base, kit, "Tu as %d pièces" % gold, 1747, 566, 21, INK)
    put_box(base, kit.img('Art/UI/bouton_jaune.png'), 1635, 690, 420, 86, tint=(0.72, 0.70, 0.66) if rolling else None)
    text(base, kit, "TIRER LE BRAS  ·  10", 1635 - 3, 690 - 5, 28, INK, bold=True, spacing=28 * 0.12)
    return base


def machine_static(kit):
    """Ce qui ne bouge pas devant la machine : le coin du hall, le tableau des gains, le ruban, la languette, le titre de la feuille."""
    base = kit.img('Resources/Decors/manchot_coin.png').copy().resize((1920, 1080))
    rows = [("oeil", "oeil", "oeil", "LA CAGNOTTE"), ("fez", "fez", "fez", "50 pièces"), ("terre", "terre", "terre", "30 pièces"),
            ("fiole", "fiole", "fiole", "une fiole"), ("pain", "pain", "pain", "+5 PV"), ("lezard", "lezard", "lezard", "il mord : −5 PV"),
            ("fez", "fez", None, "deux pareils : ta pièce revient")]
    for i, r in enumerate(rows):
        cy = 388 + 58 * (i + 0.5)
        for j in range(3):
            if r[j]: put_box(base, kit.ui('manchot_' + r[j] + '_seul'), 110 + 50 * j, cy, 52, 52)
        c = RED if i == 5 else GREEN if i == 4 else INK
        text(base, kit, r[3], 322 if i == 6 else 352, cy, 19 if i == 6 else 23, c, bold=True, w=250 if i == 6 else 230, h=54, wrap=True, minsize=14)
    text(base, kit, "Sinon, il garde ta pièce. La moitié va dans la cagnotte.", 264, 824, 17, INK, w=390, h=48, wrap=True, italic=True)
    put_box(base, kit.img('Art/UI/ruban_titre.png'), 960, 132, 520, 84)
    text(base, kit, "LE MANCHOT", 960, 134, 32, INK, bold=True, spacing=8)
    put_box(base, kit.img('Art/UI/languette_retour.png'), 85, 950, 190, 120)
    text(base, kit, "TON TIRAGE", 1635, 306, 24, INK, bold=True, spacing=5)
    return base


# ---------------------------------------------------------------- le son
def wav(path):
    with wave.open(path) as w:
        x = np.frombuffer(w.readframes(w.getnframes()), dtype='<i2').astype(float) / 32767
        if w.getnchannels() == 2: x = x.reshape(-1, 2).mean(axis=1)
        return x


def add(out, x, t, vol, pitch=1.0):
    if pitch != 1.0:
        idx = np.arange(0, len(x) - 1, pitch); x = np.interp(idx, np.arange(len(x)), x)
    j = int(t * SR)
    if j >= len(out): return
    n = min(len(x), len(out) - j); out[j:j + n] += x[:n] * vol


def soundtrack(root, plans, tmp):
    out = np.zeros(int(SR * END))
    sons = lambda k: wav(os.path.join(root, 'Resources/Audio/Sons', k + '.wav'))
    add(out, sons('manchot_roues'), OTHER_PULL, 0.22)
    add(out, sons('clic'), HALL_END, 0.6)
    result = {'cagnotte': 'manchot_cagnotte', 'fez': 'manchot_gain', 'terre': 'manchot_gain', 'fiole': 'manchot_gain', 'pain': 'manchot_gain',
              'paire': 'manchot_paire', 'lezard': 'manchot_lezard', 'piege': 'manchot_lezard'}
    for P in plans:
        add(out, sons('manchot_piece'), P['T'], 0.8)
        add(out, sons('manchot_levier'), P['T'] + LEVER, 0.9)
        add(out, sons('manchot_roues'), P['T'] + SPIN_FROM, 0.55)
        for i, s in enumerate(P['stops']): add(out, sons('manchot_arret'), s, 0.8, 1 + 0.05 * i)
        add(out, sons(result.get(P['outcome'], 'manchot_rien')), P['reveal'], 0.6 if P['outcome'] == 'rien' else 0.85)
    sfx = out * 0.8   # Sfx.Volume
    # la musique de l'hôtel, dessous
    mw = os.path.join(tmp, 'hotel.wav')
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', os.path.join(root, 'Resources/Audio/Musique/hotel.ogg'), '-ac', '1', '-ar', str(SR), mw], check=True)
    mus = wav(mw)[:len(out)]
    mix = sfx.copy(); mix[:len(mus)] += mus * 0.22
    n = int(SR * 0.6); mix[-n:] *= np.linspace(1, 0, n)
    peak = np.max(np.abs(mix)); mix = mix / max(1.0, peak / 0.95)
    p = os.path.join(tmp, 'son.wav')
    with wave.open(p, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype('<i2').tobytes())
    return p


def main(root, mocks, film):
    kit = Kit(root)
    plans = plan()
    tmp = tempfile.mkdtemp()
    hall = Image.open(os.path.join(mocks, 'hall_vide.png')).convert('RGBA').resize((1920, 1080))
    static = machine_static(kit)
    frames = os.path.join(tmp, 'img'); os.makedirs(frames)
    for i in range(int(END * FPS)):
        t = i / FPS
        im = draw_hall(kit, hall, t) if t < HALL_END else draw_machine(kit, static, t, plans)
        im.convert('RGB').resize((1280, 720), Image.LANCZOS).save(os.path.join(frames, '%04d.jpg' % i), quality=92)
    son = soundtrack(root, plans, tmp)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(FPS), '-i', os.path.join(frames, '%04d.jpg'), '-i', son,
                    '-vf', 'fade=t=in:st=0:d=0.3,fade=t=out:st=%.2f:d=0.5' % (END - 0.5), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20',
                    '-c:a', 'aac', '-b:a', '160k', '-shortest', film], check=True)
    for t, name in [(1.4, 'hall'), (5.0, 'roues'), (7.0, 'terres'), (14.7, 'cagnotte'), (20.8, 'lezard')]:
        i = int(t * FPS); Image.open(os.path.join(frames, '%04d.jpg' % i)).save(os.path.splitext(film)[0] + '_' + name + '.jpg', quality=92)
    print('film :', film, '%.1f s' % END)


if __name__ == '__main__': main(sys.argv[1], sys.argv[2], sys.argv[3])

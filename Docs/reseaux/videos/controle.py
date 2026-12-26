#!/usr/bin/env python3
"""python3 controle.py <video.mp4>…   dernier contrôle avant de livrer : format, durée, niveau sonore, images manquantes (écran violet « prise 85 »), noirs, arrêts sur image, nombre de plans, clignotements (plus de trois éclairs par seconde sur un quart de l'image : gênant, et dangereux pour certains)."""
import json, re, subprocess, sys
import numpy as np
L, H = 54, 96
def hauteur(f):
    """Le son tout au long de la vidéo (LUFS) : la première seconde, le coup le plus fort (400 ms), et les passages de 3 s le plus faible et le plus fort. Règle de Loïc : bon niveau tout de suite, ni trop faible ni trop fort.
    À revoir si le départ sort de -20 à -13, si un coup dépasse -11, ou si 3 s descendent sous -23 (sauf silence voulu)."""
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-af', 'ebur128=metadata=1,ametadata=mode=print:key=lavfi.r128.M:file=-', '-vn', '-f', 'null', '-'], capture_output=True, text=True).stdout
    t = np.array([float(q) for q in re.findall(r'pts_time:([\d.]+)', r)]); m = np.array([max(-70.0, float(q)) if q not in ('nan', '-inf') else -70.0 for q in re.findall(r'lavfi\.r128\.M=(\S+)', r)]); p = 10 ** (m / 10); lu = lambda x: 10 * np.log10(x + 1e-7)
    if len(m) < 40: return 'son : trop court pour être mesuré'
    g = np.convolve(p, np.ones(30) / 30, 'valid'); dep, haut, bas, fort = lu(p[(t >= 0.4) & (t <= 1.4)].mean()), m.max(), int(g[4:].argmin()) + 4, int(g.argmax()); revoir = [q for q, x in (('départ', not -20 <= dep <= -13), ('coup trop fort', haut > -11), ('passage faible', lu(g[bas]) < -23)) if x]
    return f"son : départ {dep:.1f}, coup le plus fort {haut:.1f} à {t[m.argmax()]:.1f} s, passages de 3 s de {lu(g[bas]):.1f} (à {t[bas]:.1f} s) à {lu(g[fort]):.1f} (à {t[fort]:.1f} s) ; {'À REVOIR : ' + ', '.join(revoir) if revoir else 'bon niveau'}"
if __name__ != '__main__': sys.argv = sys.argv[:1]
if len(sys.argv) > 1 and sys.argv[1] == 'son':      # python3 controle.py son <fichiers>… : seulement le niveau, une seconde par fichier
    for f in sys.argv[2:]: print(f.split('/')[-1], ':', hauteur(f))
    sys.exit()
for f in sys.argv[1:]:
    i = json.loads(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=codec_name,width,height,r_frame_rate,nb_frames,duration:format=size', '-of', 'json', f], capture_output=True, text=True).stdout)
    v = next(s for s in i['streams'] if s.get('width')); a = next((s for s in i['streams'] if not s.get('width')), None); ips = eval(v['r_frame_rate']); l, h = (L, H) if v['height'] > v['width'] else (H, L)
    x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-vf', f'scale={l}:{h}:flags=area', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], capture_output=True).stdout, np.uint8).reshape(-1, h, l, 3)
    e = subprocess.run(['ffmpeg', '-nostats', '-i', f, '-af', 'ebur128=peak=true', '-vn', '-f', 'null', '-'], capture_output=True, text=True).stderr; bilan = e[e.rfind('Summary'):]; niveau = re.search(r'I:\s+(-?[\d.]+) LUFS', bilan); crete = re.search(r'Peak:\s+(-?[\d.]+) dBFS', bilan)
    def suites(m, mini):  # les passages d'au moins « mini » images où m est vrai
        r, d = [], None
        for k, t in enumerate(list(m) + [False]):
            if t and d is None: d = k
            if not t and d is not None:
                if k - d >= mini: r.append(f'{d / ips:.2f}-{k / ips:.2f}')
                d = None
        return r
    violet = np.abs(x.astype(np.int16) - np.array([68, 0, 34], np.int16)).sum(3) < 24; manque = suites(violet.mean((1, 2)) > 0.5, 1); noir = suites(x.max(3).mean((1, 2)) < 14, 6)
    d = np.abs(np.diff(x.astype(np.int16), axis=0)).mean((1, 2, 3)); fige = suites(d < 0.02, int(ips * 0.5)); plans = int((d > 22).sum()) + 1
    # éclairs (norme WCAG 2.3.1) : un quart de l'image qui s'éclaire d'un coup d'au moins 10 % puis s'assombrit, ou l'inverse, plus de trois fois dans la même seconde
    y = ((x / 255.0) ** 2.2 @ np.array([.2126, .7152, .0722])).astype(np.float32).reshape(len(x), -1); ext = y[0].copy(); sens = np.zeros(y.shape[1], np.int8); monte, baisse = np.zeros(len(y)), np.zeros(len(y))
    for k in range(1, len(y)):
        dy = y[k] - ext; clair = np.minimum(ext, y[k]) < .8; haut, bas = (dy >= .1) & clair, (dy <= -.1) & clair; monte[k] = (haut & (sens != 1)).mean(); baisse[k] = (bas & (sens != -1)).mean(); neuf = haut | bas | ((sens == 1) & (dy > 0)) | ((sens == -1) & (dy < 0)); sens[haut] = 1; sens[bas] = -1; ext[neuf] = y[k][neuf]
    trois = lambda v: v + np.r_[0, v[:-1]] + np.r_[0, 0, v[:-2]]; net, der, ev = trois(monte) - trois(baisse), 0, []  # un décor qui tourne éclaire ici et assombrit là : ce n'est pas un éclair
    for k in range(len(y)):
        if net[k] >= .25 and der != 1: ev.append(k); der = 1
        elif net[k] <= -.25 and der != -1: ev.append(k); der = -1
    ev = np.array(ev); par = np.array([((ev >= k) & (ev < k + ips)).sum() for k in range(len(y))]) if len(ev) else np.zeros(len(y)); pire = int(par.argmax()); alerte = suites(par > 6, 1)
    print(f"{f.split('/')[-1]} : {v['width']}x{v['height']}, {ips:g} i/s, {len(x)} images, {float(v['duration']):.2f} s, {int(i['format']['size']) / 1e6:.0f} Mo, son {a and a['codec_name']} {niveau and niveau[1]} LUFS crête {crete and crete[1]} dB, environ {plans} plans\n   IMAGES MANQUANTES : {', '.join(manque) or 'aucune'} | noirs : {', '.join(noir) or 'aucun'} | arrêts sur image : {', '.join(fige) or 'aucun'}\n   éclairs : au pire {par.max() / 2:.1f} en une seconde, à {pire / ips:.1f} s" + (f" — TROP, secondes {', '.join(alerte)}" if alerte else ''))
    print('   ' + hauteur(f))

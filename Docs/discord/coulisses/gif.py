#!/usr/bin/env python3
"""gif.py <dossier d'images> <sortie.gif> : un gif de 800 x 450 à 20 images par seconde, assez léger pour un téléphone (POIDS, 8 Mo au plus ; Discord en accepte 10)."""
import glob, os, subprocess, sys
LIMITE = int(os.environ.get('POIDS', 8_000_000))

def encode(liste, sortie, rythme, large, perte):
    brut = sortie + '.tmp'
    filtre = f'fps={rythme},scale={large}:-2:flags=lanczos,split[a][b];[a]palettegen=max_colors=255:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle'
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', liste, '-vf', filtre, '-loop', '0', '-f', 'gif', brut], check=True)
    subprocess.run(['gifsicle', '-O2', '-j2', f'--lossy={perte}', brut, '-o', sortie], stderr=subprocess.DEVNULL); os.remove(brut); return os.path.getsize(sortie)

def fait(dossier, sortie):
    images = sorted(glob.glob(os.path.join(dossier, '**', '*.jpg'), recursive=True))
    if not images: raise SystemExit('aucune image dans ' + dossier)
    liste = os.path.join(dossier, 'liste.txt'); open(liste, 'w').write(''.join(f"file '{os.path.abspath(i)}'\nduration 0.05\n" for i in images))
    rythme, large, perte = 20, 800, 60; poids = encode(liste, sortie, rythme, large, perte)
    for _ in range(4):   # trop lourd : on réduit d'après ce qu'on a mesuré, la largeur d'abord, puis le rythme
        if poids <= LIMITE: break
        trop = LIMITE / poids; perte = 90
        if large > 660: large = max(640, int(large * max(0.8, trop ** 0.6) / 2) * 2)
        elif rythme == 20: rythme = '50/3'
        else: rythme, perte = '25/2', 110
        poids = encode(liste, sortie, rythme, large, perte)
    print(f'   {os.path.basename(sortie)} : {len(images) / 20:.1f} s, {rythme} i/s, {large} px, perte {perte}, {poids / 1e6:.1f} Mo')

if __name__ == '__main__': fait(*sys.argv[1:3])

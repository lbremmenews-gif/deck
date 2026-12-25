#!/usr/bin/env python3
# monte_neuves.py <langue> <sortie> [noms…] : les scènes filmées par neuves.sh, en boucles sans saut (la fin fond dans le début), en MP4, WebM et GIF
#   sortie : <sortie>/<langue>/<n-nom>.mp4 et .webm, <sortie>/gif/<n-nom>-<langue>.gif, <sortie>/affiches/<n-nom>.<langue>.jpg ; FORMATS="mp4" pour n'en faire qu'un
import os, sys, subprocess
from PIL import Image
L, S, noms = sys.argv[1], sys.argv[2], sys.argv[3:]; F = os.environ.get('NEUVES') or os.path.expanduser('~/film/neuves'); FORMATS = os.environ.get('FORMATS', 'mp4 webm gif').split()
#        nom de fichier      fondu  affiche (part de la boucle)  images ôtées à la fin (Steam : 12 s au plus par vidéo de la description)
SCENES = {'menu': ('1-livre', 14, .45), 'chariot': ('2-chariot', 26, .74), 'bazar': ('3-bazar', 26, .5), 'page': ('4-page-secrete', 26, .4), 'proces': ('5-tribunal', 26, .8, 35), 'trone': ('6-boss', 26, .5), 'foire': ('7-foire', 26, .55), 'statue': ('8-statue', 12, .8), 'role': ('9-role', 26, .5)}
CRF = os.environ.get('CRF', '25'); CRFW = os.environ.get('CRF_WEBM', '42')
for d in (L, 'gif', 'affiches'): os.makedirs(f'{S}/{d}', exist_ok=True)
for nom in noms or SCENES:
    n, X, q, *fin = SCENES[nom]; d = f'{F}/{nom}/{L}'; I = sorted(f for f in os.listdir(d) if f.endswith('.jpg')); I = I[:len(I) - sum(fin)]; N = len(I) - X; assert N <= 714, (nom, N, 'images : plus de 11,9 s'); t = f'{F}/montage/{n}.{L}'; os.makedirs(t, exist_ok=True)
    for f in os.listdir(t): os.unlink(f'{t}/{f}')
    for k, i in enumerate(range(X, N)): os.link(f'{d}/{I[i]}', f'{t}/{k:05d}.jpg')
    # subsampling=0 : comme les images filmées, sinon ffmpeg repart de zéro au milieu et le GIF perd son début
    for i in range(X): u = (i + 1) / (X + 1); u = u * u * (3 - 2 * u); Image.blend(Image.open(f'{d}/{I[N + i]}').convert('RGB'), Image.open(f'{d}/{I[i]}').convert('RGB'), u).save(f'{t}/{N - X + i:05d}.jpg', quality=96, subsampling=0)
    e = ['-framerate', '60', '-i', f'{t}/%05d.jpg', '-an']; c = 'scale=in_range=pc:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p'; m = ['-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-color_range', 'tv']; ff = ['ffmpeg', '-nostdin', '-y', '-loglevel', 'error']
    sorties = {'mp4': (f'{S}/{L}/{n}.mp4', ['-vf', c, '-c:v', 'libx264', '-preset', 'slow', '-crf', CRF, '-profile:v', 'high'] + m + ['-movflags', '+faststart']),
               'webm': (f'{S}/{L}/{n}.webm', ['-vf', c, '-c:v', 'libvpx-vp9', '-crf', CRFW, '-b:v', '0', '-row-mt', '1', '-cpu-used', '4'] + m),
               'gif': (f'{S}/gif/{n}-{L}.gif', ['-vf', 'fps=15,scale=540:-2:flags=lanczos,split[a][b];[a]palettegen=max_colors=96:stats_mode=diff[p];[b][p]paletteuse=dither=none:diff_mode=rectangle', '-loop', '0'])}
    P = [subprocess.Popen(ff + e + sorties[x][1] + [sorties[x][0]]) for x in FORMATS]; assert all([p.wait() == 0 for p in P]); Image.open(f'{t}/{int(q * N):05d}.jpg').convert('RGB').save(f'{S}/affiches/{n}.{L}.jpg', quality=86)
    print(f'{n} {L} : {N} images, {N / 60:.1f} s, ' + ', '.join(f'{x} {os.path.getsize(sorties[x][0]) // 1000} Ko' for x in FORMATS), flush=True)

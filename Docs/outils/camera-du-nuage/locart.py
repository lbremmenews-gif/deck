#!/usr/bin/env python3
# locart.py <jeu> <sortie.cs> : LocArt (les mots peints, traduits) copie ses morceaux avec la carte graphique ; ici, pas de carte graphique.
# Écrit une copie du fichier du jeu dont la seule fin (Paint, Lay, Glance, Tiny) est remplacée par Skia. À relancer quand le jeu change ce fichier.
import sys
src, out = sys.argv[1] + '/Unity/Assets/_Project/Scripts/UI/LocArt.cs', sys.argv[2]
s = open(src, encoding='utf-8-sig').read(); cut = s.index('        // ------------------------------------------------------------------ les poser')
s = s[:cut] + '''        // ------------------------------------------------------------------ les poser (caméra du nuage : Skia à la place de la carte graphique)
        private static Texture2D Paint(Texture2D french, Words w)
        {
            Texture2D sheet = Sheet(w.b); if (french == null || sheet == null) return null;
            float kx = (float)french.width / w.w, ky = (float)french.height / w.h; var info = new SkiaSharp.SKImageInfo(french.width, french.height, SkiaSharp.SKColorType.Rgba8888, SkiaSharp.SKAlphaType.Premul, SkiaSharp.SKColorSpace.CreateSrgb());
            using var to = SkiaSharp.SKSurface.Create(info); using var p = new SkiaSharp.SKPaint { BlendMode = SkiaSharp.SKBlendMode.Src }; var fin = new SkiaSharp.SKSamplingOptions(SkiaSharp.SKFilterMode.Linear); var net = new SkiaSharp.SKSamplingOptions(SkiaSharp.SKFilterMode.Nearest);
            to.Canvas.DrawImage(french.Picture, 0, 0, net, p);
            foreach (Patch q in w.patches) for (int j = 0; j < q.ny; j++) for (int i = 0; i < q.nx; i++)
                to.Canvas.DrawImage(sheet.Picture, new SkiaSharp.SKRect(q.sx, q.sy, q.sx + q.w, q.sy + q.h), new SkiaSharp.SKRect((q.dx + i * q.px) * kx, (q.dy + j * q.py) * ky, (q.dx + i * q.px + q.w) * kx, (q.dy + j * q.py + q.h) * ky), kx == 1f && ky == 1f ? net : fin, p);
            Texture2D t = Texture2D.FromImage(to.Snapshot(), french.name); t.filterMode = french.filterMode; t.wrapMode = french.wrapMode; return t;
        }
    }
}
'''
open(out, 'w', encoding='utf-8').write(s); print(out, len(s.splitlines()), 'lignes')

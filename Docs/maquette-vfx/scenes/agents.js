// Les Agents en Noir : la nuit, deux silhouettes en costume noir et lunettes noires. L'une lève le petit stylo argenté : un éclair blanc,
// de temps en temps, et l'on n'a rien vu. Les réponses : le stylo (regarder le flash) et l'étui de lunettes noires (passer pour un collègue).
window.SCENES = window.SCENES || {};
window.SCENES.agents = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 760, '#1d1a23', '#2c2a33');
    K.shape(x, r, [[-10, 760], [1930, 760], [1930, 1090], [-10, 1090]], '#26232c', 6);
    // un réverbère
    K.line(x, r, [[820, 300], [820, 900]], 8, C.INK, 0.2); K.line(x, r, [[820, 300], [760, 300]], 6, C.INK, 0.2); S.glow(x, 760, 320, 220, 0.25, '255,230,150');
    // les deux agents
    [[260, 1], [500, 0]].forEach(a => {
      const cx = a[0];
      K.shape(x, r, [[cx - 80, 900], [cx - 70, 520], [cx + 70, 520], [cx + 80, 900]], '#0c0a10', 6);
      K.shape(x, r, [[cx - 14, 520], [cx, 600], [cx + 14, 520]], '#f4f1ea', 2); K.line(x, r, [[cx, 524], [cx, 590]], 4, '#0c0a10', 0.2);
      K.blob(x, r, cx, 470, 46, 52, '#c9b48e', 5);
      S.box(x, r, cx - 40, 456, cx - 4, 478, '#0c0a10', 2); S.box(x, r, cx + 4, 456, cx + 40, 478, '#0c0a10', 2); K.line(x, r, [[cx - 4, 466], [cx + 4, 466]], 3, '#0c0a10', 0.2);
      K.line(x, r, [[cx - 14, 500], [cx + 14, 500]], 2, C.INK, 0.3);
    });
    S.support(x, r, 'fiche');
  });
  // l'éclair du stylo : tout l'écran blanchit un instant (par-dessus tout, devant)
  const flash = S.piece('flash', 0, 0, 870, 1000, (x, r) => { x.fillStyle = 'rgba(255,255,255,0.85)'; x.fillRect(0, 0, 870, 1000); S.glow(x, 330, 380, 300, 0.9, '255,255,255'); });
  S.calque({ frames: ['', flash, ''], durees: [5.2, 0.12, 0.3], sons: ['', 'souffle', ''], volume: 0.3, devant: true });
  // le stylo argenté : regarder le flash
  const pen = S.piece('stylo', 120, 600, 260, 260, (x, r) => { x.save(); x.translate(250, 740); x.rotate(-0.7); S.box(x, r, -14, -90, 14, 90, '#c9ccd0', 4); K.blob(x, r, 0, -92, 14, 10, '#ffffff', 3); x.restore(); });
  S.objet({ option: 0, piece: pen, tag: [230, 930, 330, 118], son: 'clic' });
  // l'étui et ses lunettes noires
  const glasses = S.piece('lunettes', 470, 680, 300, 180, (x, r) => { S.box(x, r, 500, 790, 740, 840, '#3a3340', 4); S.box(x, r, 520, 724, 604, 776, '#0c0a10', 4); S.box(x, r, 636, 724, 720, 776, '#0c0a10', 4); K.line(x, r, [[604, 740], [636, 740]], 4, '#0c0a10', 0.2); K.line(x, r, [[540, 740], [560, 732]], 3, '#ffffff', 0.4); });
  S.objet({ option: 1, piece: glasses, tag: [620, 930, 330, 118], son: 'clic' });
  S.bruit('grillons', 8, 0.15, 0);
};

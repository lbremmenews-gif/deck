using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using KW = Deck.Rules.Flow.KeywordV;
using Glossary = Deck.Rules.Flow.FlowGlossary;

namespace Deck.UI
{
    /// <summary>
    /// Barre du haut : fine et sombre, de petites icônes et des nombres, jamais de phrases ; la même sur tous les écrans de la partie.
    /// Repères au pixel : Docs/maquette-vfx/README.md, section « Interface v2 ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Color TopRed = UiKit.Hex(0xe8573f), TopGold = UiKit.Hex(0xe0ac35), TopMuted = UiKit.Hex(0xb9ac8f), TopTrack = UiKit.Hex(0x45424d);
        private Image _signImg, _stepPicto;
        private TextMeshProUGUI _hpTopT, _stepT, _deckCountT;
        private RectTransform _mapIcon, _deckIcon, _others, _corrTrack;
        private string _othersSig = "";

        private void BuildBanner()
        {
            Image band = Img(_banner, "barre_haut_sombre", "Barre du haut");
            PlaceTL(band.rectTransform, 0, 0, StageW, 76);
            if (band.sprite == null) band.color = UiKit.Ink;

            _signImg = Img(_banner, "signe_rat", "Ma classe");
            Place(_signImg.rectTransform, 44, 32, 52, 52);
            Image heart = Img(_banner, "picto_coeur", "Coeur");
            Place(heart.rectTransform, 104, 32, 34, 34);
            _hpTopT = Txt(_banner, "", 25, TopRed, true, TextAlignmentOptions.MidlineLeft, 1);
            PlaceTL(_hpTopT.rectTransform, 128, 8, 106, 48); // s'arrête 13 px avant la pièce (son bord gauche est à x 247) : « 1411/1429 » la touchait (24 décembre)
            // « 1315/1315 » (Melchisédech, le héros révélé depuis le 19 décembre) : l'écriture rétrécit plutôt que de passer sur la pièce d'à côté
            _hpTopT.enableAutoSizing = true; _hpTopT.fontSizeMin = 14f; _hpTopT.fontSizeMax = 25f; _hpTopT.textWrappingMode = TextWrappingModes.NoWrap;
            Image coin = Img(_banner, "pastille_compte", "Pièce");
            coin.color = TopGold;
            Place(coin.rectTransform, 262, 32, 30, 30);
            _goldT = Txt(_banner, "", 25, TopGold, true, TextAlignmentOptions.MidlineLeft, 1);
            PlaceTL(_goldT.rectTransform, 286, 8, 70, 48);

            // La Dîme : un œil, une petite jauge et le nombre.
            Image dime = Img(_banner, "dime_fond", "Fond de la Dîme");
            Place(dime.rectTransform, 501, 32, 290, 52);
            // Avec les trois yeux de Melchisédech (refonte du possédé, 13 décembre), il n'y a plus de Dîme : le même cadre montre les trois yeux.
            TipOn(dime.rectTransform, () =>
            {
                if (Flow != null && Flow.eyesOn) return new List<KW> { new KW { id = "", name = "Les yeux de Melchisédech", text = EyesTopText + " Il peut aussi déplacer la Porte et détourner la table, une fois par étage." } };
                KW k = Glossary.Get("dime"); return k != null ? new List<KW> { k } : new List<KW>();
            }, false);
            Image eye = Img(_banner, "picto_oeil", "Œil de la Dîme");
            Place(eye.rectTransform, 392, 32, 34, 34);
            _dimeEye = eye;
            _eyesTop = UiKit.Rect("Yeux de Melchisédech", _banner);
            UiKit.Stretch(_eyesTop);
            _corrTrack = UiKit.Rect("Jauge de la Dîme", _banner);
            PlaceTL(_corrTrack, 424, 23, 150, 18);
            Image track = Img(_corrTrack, "__aucun", "Fond"); track.sprite = null; track.color = TopTrack; UiKit.Stretch(track.rectTransform);
            _corrFill = Img(_corrTrack, "__aucun", "Plein"); _corrFill.sprite = null; _corrFill.color = UiKit.Red;
            SetDime(0f);
            _corrT = Txt(_banner, "", 22, UiKit.Cream, true);
            Place(_corrT.rectTransform, 608, 33, 60, 40);

            // L'étape : son picto, son numéro, puis le chapitre en petites capitales.
            _stepPicto = Img(_banner, "picto_epee", "Genre d'étape");
            Place(_stepPicto.rectTransform, 700, 32, 34, 34);
            _stepT = Txt(_banner, "", 25, UiKit.Cream, true);
            Place(_stepT.rectTransform, 736, 33, 44, 40);
            _chapterT = Txt(_banner, "", 19, TopMuted, true, TextAlignmentOptions.MidlineLeft, 9);
            PlaceTL(_chapterT.rectTransform, 790, 10, 820, 44);
            _chapterT.overflowMode = TextOverflowModes.Ellipsis;
            _roundT = Txt(_banner, "", 1, UiKit.Cream);
            _roundT.gameObject.SetActive(false);

            // À droite : la carte (C) et le deck (D). Pas de bouton de menu : Échap.
            Image map = Img(_banner, "icone_carte", "Carte (C)");
            Place(map.rectTransform, 1784, 32, 60, 52);
            MakeClickable(map, ShowMapPopup);
            _mapIcon = map.rectTransform;
            Image deck = Img(_banner, "icone_deck", "Deck (D)");
            Place(deck.rectTransform, 1856, 30, 54, 56);
            MakeClickable(deck, ShowDeckPopup);
            _deckIcon = deck.rectTransform;
            Image dc = Img(deck.transform, "pastille_compte", "Nombre de cartes");
            dc.color = TopGold;
            Local(dc.rectTransform, 18, 18, 30, 30);
            _deckCountT = Txt(dc.transform, "", 15, UiKit.Ink, true); _deckCountT.margin = Vector4.zero; _deckCountT.characterSpacing = -4f;
            UiKit.Stretch(_deckCountT.rectTransform);

            _others = UiKit.Rect("Autres joueurs", _banner);
            UiKit.Stretch(_others);

            BuildTopTips();
        }

        // Confort (21 décembre) : chaque repère de la barre du haut s'explique au survol, comme le soleil et les piles du bas.
        // Des zones invisibles couvrent l'icône et son nombre (la bulle s'ouvre dessous, comme celle de la Dîme).
        private void BuildTopTips()
        {
            RectTransform Zone(string name, float x, float w)
            {
                RectTransform z = UiKit.Rect("Survol " + name, _banner);
                Place(z, x + w * 0.5f, 32f, w, 56f);
                return z;
            }
            List<KW> One(string title, string text) => new List<KW> { new KW { id = "", name = title, text = text, classId = "" } };
            TipOn(Zone("vie", 84f, 166f), () => One("Ta vie" + (_hpTopT != null && _hpTopT.text.Length > 0 ? " : " + _hpTopT.text : ""),
                "Tes PV pour toute la partie. Ils remontent rarement : peu de cartes soignent, et un combat gagné ne rend rien. À 0, tu tombes."), false);
            TipOn(Zone("pièces", 244f, 112f), () => One("Pièces" + (_goldT != null && _goldT.text.Length > 0 ? " : " + _goldT.text : ""),
                "Gagnées en combat. Elles se dépensent au Carole Hotel, au bazar de Salem."), false);
            TipOn(Zone("étape", 680f, 100f), () => One("L'étape", "Le genre de l'étape en cours : combat, Carole Hotel, événement…"), false);
            TipOn(_mapIcon, () => One("La carte (C)", "Revoir la carte de l'étage : où vous êtes, ce qui est déjà tracé. Clic ou touche C."), false);
            TipOn(_deckIcon, () => One("Ton deck (D)" + (_deckCountT != null && _deckCountT.text.Length > 0 ? " : " + _deckCountT.text + " cartes" : ""),
                "Toutes tes cartes, pour toute la partie. Clic ou touche D pour les voir."), false);
        }

        private TextMeshProUGUI _exhaustT;
        private RectTransform _exhaustRt;
        private Texture2D _veilTex;

        /// <summary>
        /// Combat : un léger voile de fusain qui s'épaissit vers le bas (0 % à y 720, 36 % à y 1080), à la place de la table sombre ;
        /// et le nombre de cartes muées, dans une petite case sombre au-dessus de la défausse.
        /// </summary>
        private void BuildExhaustAndVeil()
        {
            _veilTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Voile de fusain" };
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f; // 0 en bas (y 1080), 1 en haut (y 720)
                _veilTex.SetPixel(0, y, new Color(0.114f, 0.102f, 0.137f, 0.36f * (1f - t) * (1f - t * 0.25f)));
            }
            _veilTex.Apply();
            RectTransform vr = UiKit.Rect("Voile de fusain", _back);
            vr.SetAsFirstSibling();
            PlaceTL(vr, -200, 720, StageW + 400, 560);
            var raw = vr.gameObject.AddComponent<RawImage>();
            raw.texture = _veilTex;
            raw.raycastTarget = false;

            Image box = Img(_hud, "case_sombre", "Cartes muées");
            if (box.sprite == null) box.color = UiKit.Ink;
            Place(box.rectTransform, 1859, 842, 42, 50);
            _exhaustRt = box.rectTransform;
            MakeClickable(box, () => ShowPile(2));
            _exhaustT = Txt(box.transform, "", 22, UiKit.Cream, true);
            UiKit.Stretch(_exhaustT.rectTransform);
            _exhaustRt.gameObject.SetActive(false);
        }

        private void UpdateExhaust()
        {
            if (_exhaustRt == null) return;
            F.FlowView f = Flow;
            int n = 0;
            if (f != null && f.combat != null)
                foreach (F.HeroV h in f.combat.heroes) if (h.id == f.combat.myHero) n = h.exhaustCount;
            _exhaustRt.gameObject.SetActive(n > 0);
            _exhaustT.text = n.ToString();
        }

        private void SetDime(float ratio)
        {
            if (_corrFill == null) return;
            RectTransform rt = _corrFill.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static string Roman(int n)
        {
            string[] r = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
            return n >= 1 && n <= r.Length ? r[n - 1] : n.ToString();
        }

        private void SetSign(string classId)
        {
            Sprite s = _art != null ? _art.Ui("signe_" + (classId ?? "")) : null;
            _signImg.enabled = s != null;
            if (s != null) _signImg.sprite = s;
        }

        /// <summary>Pour le test : l'Éveil écrit dans la barre du haut (« ÉVEIL +45 % »), vide hors de la grande carte.</summary>
        public string DebugTopAwake = "";

        /// <summary>Pour le test : la vie écrite dans la barre du haut au dernier dessin.</summary>
        public int DebugTopHp = -1;

        /// <summary>La carte de Melchisédech que je tiens au combat final (-1 sinon) : la vie du haut la suit.</summary>
        private int _topBossUnit = -1;

        private void UpdateFlowBanner(PlayerView v)
        {
            F.FlowView f = v.flow;
            _topBossUnit = -1;
            SetSign(f.classId);
            // En combat, la vie du haut est celle de MON héros dans ce combat, comme sur sa carte et dans la colonne des autres joueurs
            // (retour de Loïc du 18 décembre, capture en ligne : 66/66 en haut, 60/66 sur la carte). f.hp est la vie rangée entre deux
            // combats : elle ne bouge qu'à la fin du combat.
            int topHp = f.hp, topMax = f.maxHp;
            if (v.phase == "Combat" && f.combat != null && f.combat.heroes != null)
                foreach (F.HeroV h in f.combat.heroes)
                    if (h.id == f.combat.myHero) { topHp = ShownHpOf(h.id, h.hp); topMax = h.maxHp; break; }
            // Au combat final, le possédé tient Melchisédech : sa vie du haut est celle de la carte qu'il joue, pas celle de son héros resté
            // hors du combat (retour de Loïc du 19 décembre : le haut et « son personnage » ne disaient pas la même vie).
            if (v.phase == "Combat" && f.combat != null && f.combat.iAmBoss && f.combat.foes != null)
                foreach (F.FoeV q in f.combat.foes)
                    if (q.playedBySomeone) { topHp = ShownHpOf(q.id, q.hp); topMax = q.maxHp; _topBossUnit = q.id; break; }
            DebugTopHp = topHp;
            _hpTopT.text = topHp + "/" + topMax;
            _goldT.text = f.gold.ToString();
            int thr = Mathf.Max(1, f.dimeMax);
            SetDime(f.dime / (float)thr);
            _corrT.text = f.dime.ToString();
            bool eyes = f.eyesOn;
            _corrTrack.gameObject.SetActive(!eyes); _corrT.gameObject.SetActive(!eyes);
            if (_dimeEye != null) _dimeEye.gameObject.SetActive(!eyes);
            DrawTopEyes(f);
            F.NodeV here = null;
            foreach (F.NodeV n in f.map.nodes) if (n.state == 2) here = n;
            _stepPicto.enabled = here != null;
            if (here != null) _stepPicto.sprite = _art != null ? _art.Ui(NodePicto(here.kind)) : null;
            _stepT.text = here != null ? here.column.ToString() : "";
            // l'Éveil des anges (Loïc, 20 décembre) : aussi en haut, pour le voir en combat ; juste après le pas, pour qu'il ne soit jamais coupé
            DebugTopAwake = f.grid != null && f.grid.on ? "ÉVEIL +" + f.grid.awake + " %" : "";
            _chapterT.text = f.grid != null && f.grid.on ? "PAS " + f.grid.steps + "  ·  <color=#E8735A>" + DebugTopAwake + "</color>  ·  " + Caps(f.chapterName) : Roman(f.chapterOrder + 1) + "  ·  " + Caps(f.chapterName);
            _deckCountT.text = f.deck.Count.ToString();
            float relicsLeft = DrawMyRelics(v);
            // la boîte du titre garde son bord gauche (790) et s'arrête avant les reliques : avec beaucoup de reliques, « PAS 0 · SALEM » passait dessous
            PlaceTL(_chapterT.rectTransform, 790f, 10f, Mathf.Clamp(relicsLeft - 790f - 16f, 120f, 820f), 44f);
            // pas la place pour le nom de l'étage : on ne l'écrit pas, plutôt que « LA … » (24 décembre) ; il se lit au-dessus de la carte
            if (DebugTopAwake.Length > 0 && _chapterT.Measure(_chapterT.text, 4000f, 44f).x > _chapterT.rectTransform.sizeDelta.x)
            {
                _chapterT.text = "PAS " + f.grid.steps + "  ·  <color=#E8735A>" + DebugTopAwake + "</color>";
                // encore trop long (sept reliques et plus) : le pourcentage seul, entier ; le pas se lit au-dessus de la carte
                if (_chapterT.Measure(_chapterT.text, 4000f, 44f).x > _chapterT.rectTransform.sizeDelta.x)
                    _chapterT.text = "<color=#E8735A>" + DebugTopAwake + "</color>";
            }
            DrawOthers(v);
        }

        private Image _dimeEye;
        private RectTransform _eyesTop;
        private string _eyesTopSig = "";

        private const string EyesTopText = "Melchisédech a trois yeux. Chacun s'ouvre une fois par étage : l'Œil qui frappe et l'Œil qui réveille en combat, "
            + "l'Œil qui piège sur la carte. La table voit l'effet, jamais qui. Démasquer le possédé lui en fait perdre un pour le combat final.";

        /// <summary>Pour le test : les yeux dessinés dans la barre du haut (« ouvert », « ferme », « perdu », dans l'ordre), vide sans les yeux.</summary>
        public string DebugTopEyes = "";

        /// <summary>
        /// Barre du haut, avec les trois yeux : à la place de la jauge de la Dîme, un petit rond par œil. Œil ouvert : il peut encore servir à cet étage ;
        /// paupière fermée : déjà ouvert, il revient à l'étage suivant ; paupière cousue : au combat final seulement, il lui manque. Au survol, son nom et ce qu'il fait.
        /// </summary>
        private void DrawTopEyes(F.FlowView f)
        {
            if (_eyesTop == null) return;
            var sb = new StringBuilder();
            if (f.eyesOn) { foreach (F.EyeV e in f.eyes) sb.Append(e.id).Append(e.used ? 'u' : '-').Append(e.lost ? 'l' : e.noFinal ? 'n' : '-'); sb.Append(f.doorMoveLeft ? 'P' : 'p').Append(f.detourLeft ? 'D' : 'd'); }
            string sig = sb.ToString();
            if (sig == _eyesTopSig) return;
            _eyesTopSig = sig;
            UiKit.Clear(_eyesTop);
            var drawn = new List<string>();
            if (f.eyesOn)
                for (int i = 0; i < f.eyes.Count && i < 3; i++)
                {
                    F.EyeV e = f.eyes[i];
                    string st = e.lost ? "perdu" : e.used ? "ferme" : "ouvert";
                    drawn.Add(st);
                    Image im = Img(_eyesTop, "oeil_barre_" + st, e.name);
                    Place(im.rectTransform, 388f + i * 52f, 32f, 46f, 46f);   // trois yeux, la Porte, le détour, dans le cadre de 356 à 646
                    string state = e.lost ? "Cet œil est perdu, car le possédé a été démasqué."
                        : e.used ? "Déjà ouvert à cet étage. Il se rouvre à l'étage suivant."
                        : "Pas encore ouvert à cet étage.";
                    if (e.noFinal && !e.lost) state += " Melchisédech ne l'aura pas au combat final.";
                    TipOnText(im.rectTransform, e.name, state + " " + e.text);
                }
            DebugTopEyes = string.Join(",", drawn);
            // à droite des yeux, les deux pouvoirs de la carte (une fois par étage chacun) : la petite porte, entrouverte puis barrée, et la flèche du détour
            DebugTopDoor = ""; DebugTopDetour = "";
            if (!f.eyesOn) return;
            if (TopPower(f.doorMoveLeft ? "porte_barre" : "porte_barre_faite", F.ArcanaGame.DoorMoveName, DoorLeftTip(f), 554f)) DebugTopDoor = f.doorMoveLeft ? "encore" : "fait";
            if (TopPower(f.detourLeft ? "detour_barre" : "detour_barre_fait", F.ArcanaGame.DetourName, DetourLeftTip(f), 606f)) DebugTopDetour = f.detourLeft ? "encore" : "fait";
        }

        private bool TopPower(string sprite, string name, string tip, float x)
        {
            Image im = Img(_eyesTop, sprite, name);
            if (im.sprite == null) { im.gameObject.SetActive(false); return false; }
            Place(im.rectTransform, x, 32f, 42f, 42f);
            TipOnText(im.rectTransform, name, tip);
            return true;
        }

        /// <summary>Pour le test : la petite porte et la flèche du détour de la barre du haut (« encore », « fait » ; vide sans elles).</summary>
        public string DebugTopDoor = "", DebugTopDetour = "";

        /// <summary>Les icônes de la barre du haut grossissent de 10 % au survol ; C et D les ouvrent.</summary>
        private void TickTopIcons()
        {
            TickEyeGlow();
            if (_goldT != null) { float gb = GoldBump; _goldT.rectTransform.localScale = new Vector3(gb, gb, 1f); }
            if (_mapIcon == null) return;
            Vector2 m = MouseMock();
            foreach (RectTransform rt in new[] { _mapIcon, _deckIcon })
            {
                Vector2 c = new Vector2(rt.anchoredPosition.x, -rt.anchoredPosition.y);
                bool over = Mathf.Abs(m.x - c.x) < rt.sizeDelta.x * 0.5f && Mathf.Abs(m.y - c.y) < rt.sizeDelta.y * 0.5f;
                float s = (over ? 1.1f : 1f) * (rt == _deckIcon ? DeckBump : 1f);
                rt.localScale = new Vector3(s, s, 1f);
            }
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && MapOverlayOpen && kb.cKey.wasPressedThisFrame) { ClosePopup(); return; }
            if (kb == null || InputBlocked || _popupOpen || _v == null) return;
            if (kb.cKey.wasPressedThisFrame) ShowMapPopup();
            else if (kb.dKey.wasPressedThisFrame) ShowDeckPopup();
        }

        /// <summary>Pour le test : le cadre réel de l'équipe en haut à gauche (union des dessins), ou un cadre vide.</summary>
        public Rect DebugOthersRect()
        {
            Rect u = Rect.zero; bool any = false;
            if (_others == null) return u;
            foreach (UnityEngine.UI.Graphic gr in _others.GetComponentsInChildren<UnityEngine.UI.Graphic>())
            {
                if (!gr.enabled || gr.color.a < 0.05f) continue;
                Rect r = StageRectOf(gr.rectTransform);
                if (!any) { u = r; any = true; } else u = Rect.MinMaxRect(Mathf.Min(u.xMin, r.xMin), Mathf.Min(u.yMin, r.yMin), Mathf.Max(u.xMax, r.xMax), Mathf.Max(u.yMax, r.yMax));
            }
            return u;
        }

        /// <summary>
        /// 20 décembre (revue PC 20) : un voile de papier sans bord sous la colonne des autres joueurs. Les nuages et l'œil rouge
        /// du décor passaient sous les chiffres d'armure et d'énergie de la troisième ligne ; le voile s'efface sur ses bords,
        /// le décor reste deviné autour (Resources/Ui/voile_papier, neuf tranches, Docs/maquette-vfx/outils/voile.py).
        /// </summary>
        private void OthersVeil(List<(int hand, int en, F.SeatV seat)> rows)
        {
            if (rows.Count == 0 || _art == null || _art.Ui("voile_papier") == null) return;
            // La Cène et les lieux où l'on désigne un héros ont déjà leur feuille claire peinte dans le décor, sous cette colonne :
            // le voile par-dessus débordait sur le ciel (24 décembre)
            if (Flow != null && (F.FlowPhase)Flow.phase == F.FlowPhase.Event && Flow.evt != null && SceneOf(Flow.evt.id)?.layout == "heros") return;
            // le duel de la Révélation : le Livre a sa feuille peinte, et le voile effaçait la bulle du premier héros vu en face (revue 46)
            if (Flow != null && (F.FlowPhase)Flow.phase == F.FlowPhase.Combat && Flow.combat != null && Flow.combat.duel) return;
            bool pockets = rows.Any(q => q.seat.fioleSlots > 0 || q.seat.fioles.Count > 0);
            float step = pockets ? 66f : 50f, right = 244f; // le papier plein passe sous toute la vie (« 100/100 » finit à x 245) : sur un lieu sombre, sa fin ne se lisait pas (24 décembre)
            foreach (var r in rows)
            {
                int n = r.seat.relics.Count;
                float end = r.en >= 0 ? Mathf.Max(380f, 400f + n * 30f)
                          : r.hand >= 0 ? Mathf.Max(300f, 350f + n * 30f)
                          : 244f; // hors combat : la feuille du procès-verbal commence à x 280
                right = Mathf.Max(right, end);
            }
            float bottom = 100f + (rows.Count - 1) * step + (pockets ? 44f : 22f);
            Image veil = Img(_others, "voile_papier", "Voile sous les joueurs");
            veil.type = Image.Type.Sliced; veil.raycastTarget = false;
            veil.color = new Color(1f, 1f, 1f, 0.94f);
            PlaceTL(veil.rectTransform, -36f, 52f, right + 70f, bottom - 52f + 40f);
        }
        public bool DebugOthersVeil => _others != null && _others.Find("Voile sous les joueurs") != null;

        /// <summary>
        /// Sous la barre, à gauche : une ligne par autre joueur (écusson, vie, cartes en main, coche quand il a fini).
        /// Rien de secret : ce que tout le monde voit à la table.
        /// </summary>
        private void DrawOthers(PlayerView v)
        {
            if (_others == null) return;
            F.FlowView f = Flow;
            // Sur la grande carte, la rangée des joueurs est déjà à droite : la colonne de gauche recouvrirait le plateau.
            // Dans un mini-jeu, la bande du bas montre déjà toute la table.
            // À la Fête foraine, l'ardoise montre déjà toute la table ; la colonne passait sur l'enseigne du Tir aux Yeux (PC, 19 décembre).
            if (f != null && ((f.grid != null && f.grid.on && GridPhaseOf((F.FlowPhase)f.phase)) || (F.FlowPhase)f.phase == F.FlowPhase.Fair || (F.FlowPhase)f.phase == F.FlowPhase.Live || _pageShow > 0 || (F.FlowPhase)f.phase == F.FlowPhase.Reward || OverScreen || TreasureUp(f) || (F.FlowPhase)f.phase == F.FlowPhase.Tribunal || (F.FlowPhase)f.phase == F.FlowPhase.Bag
                // le hall du Carole Hotel : les héros sont là, en grand, leur vie dessous ; la colonne la redisait par-dessus le mur (24 décembre) ;
                // au bazar et à l'atelier, elle posait un carré clair sur le décor
                || (F.FlowPhase)f.phase == F.FlowPhase.Hotel))
            {
                if (_othersSig != "grille") { UiKit.Clear(_others); _otherLife.Clear(); _otherRows.Clear(); _othersSig = "grille"; }
                return;
            }
            var rows = new List<(string cls, int hp, int max, int hand, bool done, string name, bool alive, int en, F.SeatV seat)>();
            if (f != null && !(f.combat != null && f.combat.final))
            {
                bool combat = v.phase == "Combat" && f.combat != null && f.combat.heroes.Count > 0;
                foreach (F.SeatV s in f.seats)
                {
                    if (s.player == v.playerId) continue;
                    int hand = -1, en = -1; bool done = s.ready, alive = s.hp > 0; int hp = s.hp, max = s.maxHp;
                    bool found = false;
                    if (combat)
                        foreach (F.HeroV h in f.combat.heroes)
                            if (h.player == s.player) { found = true; hand = h.handCount; en = h.energy; done = h.ended; hp = ShownHpOf(h.id, h.hp); max = h.maxHp; alive = h.alive || hp > 0; }
                    // Le duel de la Révélation : l'autre camp n'est pas parmi mes héros, il est en face (le révélé pour la table, une ombre
                    // de chaque héros pour le révélé). Sa ligne lit la vie de cette carte-là, pas la vie rangée avant le combat
                    // (retour de Loïc du 19 décembre : la colonne de gauche et les cartes ne disaient pas la même vie).
                    if (combat && !found && f.combat.duel && f.combat.foes != null)
                        foreach (F.FoeV q in f.combat.foes)
                            if (q.heroPlayer == s.player) { hp = ShownHpOf(q.id, q.hp); max = q.maxHp; alive = q.alive || hp > 0; done = false; }
                    rows.Add((s.classId, hp, max, hand, done, s.name, alive, en, s));
                }
            }
            var sb = new StringBuilder();
            foreach (var r in rows)
            {
                sb.Append(r.cls).Append(r.hp).Append('/').Append(r.max).Append(r.hand).Append('e').Append(r.en).Append(r.done).Append(r.alive).Append(r.seat.prison ? "prison" : "");
                foreach (F.RelicV rl in r.seat.relics) sb.Append(rl.id).Append(',');
                foreach (F.FioleV fv in r.seat.fioles) sb.Append(fv.id).Append(';');
                sb.Append(r.seat.fioleSlots);
                sb.Append('p').Append(r.seat.pinnedBy).Append(f != null ? string.Join(",", f.seats.Where(q => q.pin == r.seat.player).Select(q => q.player)) : "");
                sb.Append('|');
            }
            sb.Append("fez").Append(f != null ? f.fez : -1);
            sb.Append("bic").Append(f != null ? f.bicorne : -1);
            string sig = sb.ToString();
            if (sig == _othersSig) return;
            _othersSig = sig;
            UiKit.Clear(_others);
            _otherLife.Clear();
            _otherRows.Clear();
            DebugCellBadges = 0;
            OthersVeil(rows.Select(q => (q.hand, q.en, q.seat)).ToList());
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                float y = 100f + i * (rows.Any(q => q.seat.fioleSlots > 0 || q.seat.fioles.Count > 0) ? 66f : 50f);
                _otherRows.Add((r.seat.player, new Rect(8f, y - 24f, 372f, 48f))); // une fiole peut se tendre à sa ligne (CombatScreen.FioleArrow.cs)
                Image sign = Img(_others, "signe_" + r.cls, Caps(r.name));
                Place(sign.rectTransform, 36, y, 40, 40);
                if (!r.alive) sign.color = new Color(0.6f, 0.58f, 0.56f, 1f);
                // en prison : des barreaux sur l'écusson, sans le chapeau gagné (il l'attend dehors, comme sur sa carte)
                if (r.seat.prison) { CellBadge(_others, 36, y, 46, false); DebugCellBadges++; }
                else HatBadge(_others, r.cls, 36, y, 40, false);
                // épingles de soupçon sur le portrait ; clic droit : j'épingle (ou retire) le mien
                PinsOn(_others, f, r.seat.player, 52f, y - 14f, 18f);
                if (f != null && f.clues) { int pl = r.seat.player; RightClick(sign, () => TogglePin(pl)); }
                RectTransform bar = UiKit.Rect("Vie de " + r.name, _others);
                PlaceTL(bar, 64, y - 9, 110, 18);
                Image bg = Img(bar, "barre_fine_fond"); UiKit.Stretch(bg.rectTransform);
                if (bg.sprite == null) bg.color = UiKit.Cream;
                Image fill = Img(bar, "barre_fine_plein"); UiKit.Stretch(fill.rectTransform);
                if (fill.sprite == null) fill.color = UiKit.Red;
                fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(r.hp / (float)Mathf.Max(1, r.max)), 1f);
                Image ct = Img(bar, "barre_fine_contour"); UiKit.Stretch(ct.rectTransform);
                if (ct.sprite == null) ct.enabled = false;
                TextMeshProUGUI t = Txt(_others, r.hp + "/" + r.max, 16, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                PlaceTL(t.rectTransform, 180, y - 13, r.hand >= 0 ? 66 : 90, 26);
                t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = 16; t.textWrappingMode = TextWrappingModes.NoWrap; // « 100/100 » touchait la petite carte
                _otherLife[r.seat.player] = new OtherLife { label = t, fill = fill, hp = r.hp, max = r.max };
                if (r.hand >= 0)
                {
                    Image card = Img(_others, "carte_dos", "Cartes en main");
                    Place(card.rectTransform, 262, y, 16, 22);
                    TextMeshProUGUI n = Txt(_others, r.hand.ToString(), 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                    PlaceTL(n.rectTransform, 276, y - 14, 40, 28);
                }
                if (r.en >= 0)
                {
                    Image orb = Img(_others, "orbe_energie", "Energie");
                    Place(orb.rectTransform, 318, y, 24, 24);
                    TextMeshProUGUI e = Txt(_others, r.en.ToString(), 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                    PlaceTL(e.rectTransform, 333, y - 14, 30, 28);
                }
                if (r.done && r.alive)
                {
                    Image ok = Img(_others, "pastille_pret", "A fini");
                    Place(ok.rectTransform, r.en >= 0 ? 366 : (r.hand >= 0 ? 316 : 262), y, 22, 22);
                }
                // en combat : au bout de la ligne. Hors combat : sur la deuxième ligne, après les fioles, pour que la colonne reste
                // à gauche de x 280 (la feuille du procès-verbal commence là : les reliques du troisième joueur passaient dessus)
                if (r.en >= 0 || r.hand >= 0) OtherRelics(r.seat, r.en >= 0 ? 400f : 350f, y);
                else OtherRelics(r.seat, 86f, y + 31f);
                OtherFioles(r.seat, 36f, y + 31f);
            }
        }
    }
}

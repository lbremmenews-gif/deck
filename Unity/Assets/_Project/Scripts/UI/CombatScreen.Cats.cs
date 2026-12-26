using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// « La Boîte de Schrödinger » (Loïc, 26 décembre 2026 : « un événement qui fait que toutes les cartes du jeu, comme dans la vidéo TikTok, soient
    /// remplacées par des chats ») : jusqu'à la fin de l'étage, chaque carte montre la même scène jouée par un chat. Nom, coût, texte et couleur ne
    /// changent pas : on joue comme avant. Notice : Docs/CHATS.md.
    ///  - la règle (ArcanaGame.Cats.cs) : FlowView.cats, FlowView.catLife (la vie de chat), FlowView.catCard (la carte de mon jeu qui garde son chat après) ;
    ///  - les images : Resources/CardChats/(id), mêmes noms et mêmes tailles que CardArt ; leurs yeux vivants : CatEyes.cs ;
    ///  - la première main : les cartes arrivent comme d'habitude, puis chacune se retourne en miaulant. Quand les chats s'en vont, l'inverse.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // Partagés par tous les écrans, comme CardArt : une carte dessinée dans la Collection ou chez Salem est un chat elle aussi.
        private static bool _catsOn;
        private static string _catKept = "";
        private static readonly Dictionary<string, Texture2D> CatFiles = new Dictionary<string, Texture2D>();
        private static readonly HashSet<Texture> CatTextures = new HashSet<Texture>();

        private int _catsTurn;   // la prochaine main : 1, ses cartes deviennent des chats ; -1, elles redeviennent des cartes
        private Vector2 _catMouse;
        private float _catMouseAt, _catSaidAt = -10f;

        /// <summary>Pour l'essai : cartes retournées à l'écran (en chats, puis dans l'autre sens), miaulements, héros retombés sur leurs pattes.</summary>
        public int DebugCatTurns, DebugCatBacks, DebugCatSays, DebugCatLandings;
        public static bool DebugCatsOn => _catsOn;
        public static string DebugCatKept => _catKept;
        /// <summary>Pour l'essai : combien de cartes de ma main montrent un chat, et combien une image ordinaire.</summary>
        public (int cats, int plain) DebugCatHand
        {
            get
            {
                int cats = 0, plain = 0;
                foreach (CardW c in _handOrder) { RawImage a = HandArt(c); if (a == null) continue; if (IsCat(a.texture)) cats++; else plain++; }
                return (cats, plain);
            }
        }

        // ------------------------------------------------------------------ quelle image

        /// <summary>L'image en chat de cette carte, si elle en est un en ce moment ; null sinon (CardArt prend alors son dessin ordinaire).</summary>
        private static Texture2D CatArt(string id)
        {
            if (!_catsOn && (_catKept.Length == 0 || CatBase(id) != _catKept)) return null;
            return CatFile(id);
        }

        private static Texture2D CatFile(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (CatFiles.TryGetValue(id, out Texture2D t)) return t;
            t = Resources.Load<Texture2D>("CardChats/" + id);
            if (t == null) { string b = BaseArtId(id); if (b.Length > 0 && b != id) t = Resources.Load<Texture2D>("CardChats/" + b); }
            if (t != null) CatTextures.Add(t);
            return CatFiles[id] = t;
        }

        /// <summary>La carte elle-même, sans son amélioration, son Ombre ni sa Forge : « confession_ombre » et « confession+ » sont « confession ».</summary>
        private static string CatBase(string id)
        {
            string b = BaseArtId(id ?? "");
            if (b.EndsWith("_ombre", System.StringComparison.Ordinal)) b = b.Substring(0, b.Length - 6);
            return b.StartsWith("epee_forge", System.StringComparison.Ordinal) ? "epee" : b;
        }

        private static bool IsCat(Texture t) => t != null && CatTextures.Contains(t);

        /// <summary>Pose (ou retire) les yeux vivants d'un dessin de carte. À rappeler chaque fois que son image change.</summary>
        private static void CatFace(RawImage art, bool face)
        {
            if (art == null || CatTextures.Count == 0) return;
            CatEyes.On(art, IsCat(art.texture) ? art.texture.name : null, face);
        }

        // ------------------------------------------------------------------ l'état de la table

        /// <summary>Avant de dessiner quoi que ce soit : les cartes sont-elles des chats ? (Render)</summary>
        private void CatsSync(PlayerView v, IReadOnlyList<EventLine> lines, bool animate)
        {
            F.FlowView f = v != null && v.hasFlow ? v.flow : null;
            _catsOn = f != null && f.cats;
            _catKept = f != null ? CatBase(f.catCard) : "";
            if (lines != null) foreach (EventLine l in lines) if (l.kind == "chats") _catsTurn = 1; else if (l.kind == "chats_partent") _catsTurn = -1;
            if (_catsTurn != 0 && (_catsTurn > 0) != _catsOn) _catsTurn = 0;
            if (!animate && v != null && v.phase == "Combat") _catsTurn = 0;   // la main se pose d'un coup : rien à retourner
        }

        /// <summary>La Collection ouverte depuis l'accueil : aucune partie, donc aucun chat.</summary>
        private static void NoCats() { _catsOn = false; _catKept = ""; }

        /// <summary>Où est la souris, pour les yeux des chats (chaque image).</summary>
        private void TickCats()
        {
            if (CatTextures.Count == 0) return;
            Vector2 m = MouseMock();
            if ((m - _catMouse).sqrMagnitude > 9f) { _catMouse = m; _catMouseAt = Time.unscaledTime; }
            CatEyes.HasPointer = m.x > -900f;
            CatEyes.PointerStill = Time.unscaledTime - _catMouseAt;
            CatEyes.Pointer = _stage.TransformPoint(new Vector3(m.x - StageW * 0.5f, StageH * 0.5f - m.y, 0f));
            bool still = _hover != null && _hover.state == 0 && _aimCard == null && _drag == null && !_popupOpen && !_colOpen && _v != null && _v.phase == "Combat" && !_v.over;
            CatEyes.Held = still ? HandArt(_hover) : null;
        }

        // ------------------------------------------------------------------ les oreilles

        /// <summary>Les oreilles d'une carte de ma main. Elles se dressent à l'heure « up », rentrent à l'heure « down ».</summary>
        private void HandEars(CardW c, float up, float down = float.MaxValue)
        {
            CatEars ears = CatEars.On(c.root, FaceW, FaceH, _art != null ? _art.Ui("chat_oreille") : null, up, down);
            if (ears != null) ears.Ceiling = UnderButtons;
        }

        private static readonly Vector3[] EarCorners = new Vector3[4];

        /// <summary>Le bas du bouton (POUVOIRS, FIN DU TOUR) sous lequel cette oreille se trouve : les cartes de droite passent juste dessous.</summary>
        private float UnderButtons(Vector3 foot, float half)
        {
            float top = float.MaxValue;
            void Under(RectTransform button)
            {
                if (button == null || !button.gameObject.activeInHierarchy) return;
                button.GetWorldCorners(EarCorners);
                // le bouton dessiné est un peu plus petit que sa place
                float low = EarCorners[0].y + (EarCorners[1].y - EarCorners[0].y) * 0.14f, edge = (EarCorners[2].x - EarCorners[0].x) * 0.025f;
                if (foot.y < low && foot.x + half > EarCorners[0].x + edge && foot.x - half < EarCorners[2].x - edge) top = Mathf.Min(top, low);
            }
            Under(_powersRt); Under(_endRt);
            return top;
        }

        /// <summary>Tant que les cartes sont des chats, celles de la table (héros et anges) ont aussi leurs oreilles.</summary>
        private void TableEars(UnitW uw, float up, float down = float.MaxValue)
        {
            if (uw.card != null) CatEars.On(uw.body, uw.w, uw.h, _art != null ? _art.Ui("chat_oreille") : null, up, down);
        }

        // ------------------------------------------------------------------ les cartes se retournent

        private const float CatTurnLife = 0.3f, CatTurnGap = 0.17f;
        private static readonly float[] CatPitch = { 1f, 1.2f, 0.84f, 1.34f, 0.72f, 1.1f, 0.94f, 1.26f, 0.78f, 1.15f };

        /// <summary>La première main d'après la boîte (ou d'après leur départ) : une fois les cartes posées, elles se retournent de gauche à droite.</summary>
        private void CatsTurn(List<CardW> hand)
        {
            int way = _catsTurn; _catsTurn = 0;
            if (way == 0) return;
            float at = hand.Where(c => c.state == 1).Select(c => c.t0).DefaultIfEmpty(Now).Max() + 0.42f + 0.2f;
            RawImage stays = null;
            int n = 0;
            foreach (CardW c in hand)
            {
                RawImage art = HandArt(c);
                if (art == null) continue;
                string id = ShadowArtId(ForgeArtId(c.data.cardId), FlowCard(c.data.instanceId));
                Texture2D before = way > 0 ? PlainArt(id) : CatFile(id);
                if (before == null || before == art.texture) { if (IsCat(art.texture)) { stays = art; HandEars(c, Now); } continue; }
                float turn = at + CatTurnGap * n;
                TurnArt(art, before, turn, way > 0 ? CatPitch[n % CatPitch.Length] : 0f);
                if (way > 0) HandEars(c, turn + CatTurnLife * 0.6f); else HandEars(c, Now, turn);
                n++;
            }
            // celles de la table suivent, des héros aux anges
            float ears = at + CatTurnGap * n;
            foreach (UnitW uw in _unitsById.Values.OrderBy(u => u.center.x)) { if (way > 0) TableEars(uw, ears); else TableEars(uw, Now, ears); ears += 0.07f; }
            if (way < 0)
            {
                At(at, () => TableNews(_catKept.Length > 0 ? "Les chats sont partis. Un seul est resté, sur une de tes cartes." : "Les chats sont partis."));
                if (stays != null) Sfx.Play("mini_passager_miaou", 0.7f, 1f, at + CatTurnGap * n + 0.5f - Now);   // celui qui reste le fait savoir
            }
        }

        /// <summary>Un dessin se retourne comme une petite carte : l'ancien se ferme, le nouveau s'ouvre. pitch : la hauteur de son miaulement (0 : aucun).</summary>
        private void TurnArt(RawImage art, Texture before, float at, float pitch)
        {
            Texture after = art.texture;
            art.texture = before; CatFace(art, true);
            bool turned = false;
            _fezAnim.Add(now =>
            {
                if (art == null) return false;
                float k = (now - at) / CatTurnLife;
                if (k < 0f) return true;
                if (!turned && k >= 0.5f)
                {
                    turned = true;
                    if (art.texture == before) art.texture = after;
                    CatFace(art, true);
                    if (pitch > 0f) { DebugCatTurns++; Sfx.Play("miaou", 0.5f, pitch); } else { DebugCatBacks++; Sfx.Varied("carte_pioche", 0.6f, 0.15f); }
                }
                art.rectTransform.localScale = new Vector3(k >= 1f ? 1f : Mathf.Max(0.03f, Mathf.Abs(Mathf.Cos(Mathf.PI * k))), 1f, 1f);
                return k < 1f;
            });
        }

        /// <summary>Une carte-chat que je joue miaule de temps en temps : pas à chaque fois, l'étage est long.</summary>
        private void CatSays(CardW c)
        {
            RawImage art = HandArt(c);
            if (art == null || !IsCat(art.texture) || Time.unscaledTime - _catSaidAt < 5f || Random.value > 0.4f) return;
            _catSaidAt = Time.unscaledTime; DebugCatSays++;
            Sfx.Play(Random.value < 0.5f ? "miaou" : "mini_passager_miaou", 0.4f, Random.Range(0.85f, 1.25f), 0.06f);
        }

        // ------------------------------------------------------------------ la vie de chat

        private const float CatSpinLife = 0.78f;

        /// <summary>Le coup allait l'abattre : sa carte saute, fait un tour complet en l'air et retombe sur ses pattes.</summary>
        private void CatLands(int unit)
        {
            if (!_unitsById.TryGetValue(unit, out UnitW uw) || uw.root == null) return;
            uw.catAt = Now; DebugCatLandings++;
            Sfx.Play("miaou", 0.9f, 1.3f);
            At(Now + CatSpinLife, () =>
            {
                uw.squashStart = Now; uw.squashX = 0.1f; uw.squashY = -0.14f; uw.squashLife = 0.3f;
                Juice.Shake(5f, 0.2f);
                Juice.Word("SUR SES PATTES", new Vector2(uw.center.x, uw.center.y - uw.h * 0.4f), UiKit.Green, 44f);   // au-dessus du « +9 »
            });
        }

        /// <summary>Après la pose normale de la carte (TickUnit).</summary>
        private static void TickCatLanding(UnitW uw, float now)
        {
            float k = (now - uw.catAt) / CatSpinLife;
            if (k < 0f || k >= 1f) return;
            uw.body.localEulerAngles = new Vector3(0f, 0f, -360f * k * k * (3f - 2f * k));
            uw.body.anchoredPosition += new Vector2(0f, 4f * k * (1f - k) * 120f);
        }
    }
}

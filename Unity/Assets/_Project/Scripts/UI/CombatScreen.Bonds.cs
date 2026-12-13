using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le héros qu'un ange a choisi. Demande de Loïc du 11 décembre : « pour la carte L'Amoureux il faudrait un symbole avec un cœur
    /// ou un portrait cœur de celui qu'il choisit, fais ça pour tous les boss à effet comme lui pour qu'on comprenne ».
    /// Les règles disent qui (FoeV.linkHero) et avec quel dessin (FoeV.link) :
    ///   coeur  : le préféré de l'Amoureux                                 → un cœur avec le portrait du héros ;
    ///   miroir : le modèle d'un Reflet                                    → un rond doré avec son portrait, et un petit miroir ;
    ///   regard : le premier à avoir joué, que le Delta frappe plus fort   → le rond, et un petit œil ;
    ///   echo   : l'auteur du plus gros coup du tour, que l'Écho renvoie   → le rond, et de petites ondes.
    /// Sur l'ange : le médaillon, dans le coin haut gauche de sa carte. Sur le héros : un jeton rond avec le même signe, sur le bord
    /// gauche de sa carte, sous les étiquettes du haut. Les deux battent doucement, et s'expliquent au survol (phrase des règles).
    /// Tout tient dans la colonne de la carte : rien ne passe sur la carte voisine.
    /// Images : Resources/Ui/lien_coeur_<héros>.png, lien_rond_<héros>.png (Docs/maquette-vfx/liens_portraits.py),
    /// lien_rond_fond.png, lien_rond_trait.png, picto_miroir.png, picto_echo.png (Docs/maquette-vfx/liens.js).
    /// La Main de Dieu a ses propres repères (CombatScreen.Hand.cs) : rien ici pour elle.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : médaillons posés sur des anges et jetons posés sur des héros au dernier affichage, ce qu'ils disent
        /// (« coeur:L'Amoureux→Le Crapaud »), et le rectangle à l'écran du dernier médaillon et du dernier jeton.</summary>
        public int DebugBondMedals, DebugBondTokens;
        public string DebugBondLine = "";
        public Rect DebugBondMedalRect, DebugBondTokenRect;
        /// <summary>Pour le test : médaillons ou jetons qui passent sur la carte d'un autre (battement compris). Doit rester à 0.</summary>
        public int DebugBondOverlaps;
        /// <summary>Pour le test : force ce dessin (coeur, miroir, regard, echo) sur tous les anges debout, avec ce héros (-1 : le premier debout).</summary>
        public string DebugBondKind = "";
        public int DebugBondHero = -1;

        private readonly List<RectTransform> _bondRts = new List<RectTransform>();
        private readonly List<(int owner, Rect r)> _bondRects = new List<(int owner, Rect r)>();

        private static string BondSign(string kind)
        {
            switch (kind)
            {
                case "coeur": return "picto_coeur";
                case "miroir": return "picto_miroir";
                case "regard": return "picto_oeil";
                case "echo": return "picto_echo";
                default: return "";
            }
        }

        /// <summary>Après FlowFoes et FlowHeroes : pose, met à jour ou retire les médaillons et les jetons.</summary>
        private void FlowBonds(F.FlowView f)
        {
            DebugBondMedals = 0; DebugBondTokens = 0; DebugBondLine = ""; DebugBondOverlaps = 0;
            _bondRts.Clear(); _bondRects.Clear();
            foreach (UnitW uw in _unitsById.Values) if (uw.body != null) DestroyChildren(uw.body, "Lien");
            foreach (UnitW uw in _dying) if (uw != null && uw.body != null) DestroyChildren(uw.body, "Lien"); // l'ange qui tombe n'a plus de préféré
            if (f == null || f.combat == null) return;
            var perHero = new Dictionary<int, int>();
            foreach (F.FoeV foe in f.combat.foes)
            {
                if (!foe.alive || IsHand(foe.foeId)) continue;
                string kind = foe.link ?? ""; int hero = foe.linkHero;
                string title = foe.linkTitle ?? "", text = foe.linkText ?? "";
                if (DebugBondKind.Length > 0)
                {
                    kind = DebugBondKind;
                    F.HeroV forced = DebugBondHero >= 0 ? f.combat.heroes.FirstOrDefault(x => x.id == DebugBondHero) : null;
                    if (forced == null || !forced.alive) forced = f.combat.heroes.FirstOrDefault(x => x.alive);
                    hero = forced != null ? forced.id : -1;
                    title = ""; text = "";
                }
                if (hero < 0 || BondSign(kind).Length == 0) continue;
                F.HeroV h = f.combat.heroes.FirstOrDefault(x => x.id == hero);
                if (h == null || !h.alive) continue;
                if (!_unitsById.TryGetValue(foe.id, out UnitW fu) || fu.body == null || !fu.monster) continue;
                // un hôte d'une version plus ancienne n'envoie pas la phrase : la règle de l'ange la remplace
                if (title.Length == 0) title = string.IsNullOrEmpty(foe.ruleName) ? foe.name : foe.ruleName + " : " + h.name;
                if (text.Length == 0) text = string.IsNullOrEmpty(foe.rule) ? foe.name + " a choisi " + h.name + "." : foe.rule;
                BondMedal(fu, h, kind, title, text);
                DebugBondLine += (DebugBondLine.Length > 0 ? " ; " : "") + kind + ":" + foe.name + "→" + h.name;
                if (_unitsById.TryGetValue(h.id, out UnitW hu) && hu.body != null && hu.hero)
                {
                    perHero.TryGetValue(h.id, out int n);
                    BondToken(hu, kind, n, title, text);
                    perHero[h.id] = n + 1;
                }
            }
            // contrôle : aucun médaillon, aucun jeton ne passe sur la carte d'un autre, même au plus fort du battement
            foreach ((int owner, Rect r) in _bondRects)
            {
                Rect g = new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f);
                foreach (UnitW o in _unitsById.Values)
                {
                    if (o.id == owner || o.creature) continue;
                    if (g.Overlaps(new Rect(o.center.x - o.w * 0.5f, o.center.y - o.h * 0.5f, o.w, o.h))) DebugBondOverlaps++;
                }
            }
        }

        /// <summary>Sur l'ange : le portrait du héros choisi, dans un cœur (son préféré) ou dans un rond doré avec le petit signe de la règle.</summary>
        private void BondMedal(UnitW uw, F.HeroV h, string kind, string title, string text)
        {
            bool heart = kind == "coeur";
            string cls = (h.classId ?? "").ToLowerInvariant();
            float s = Mathf.Round(uw.w * 0.38f); // 81 sur une carte de 212, 71 à quatre anges : le chiffre romain du haut reste dégagé
            RectTransform box = UiKit.Rect("Lien", uw.body);
            // dans le coin haut gauche de la carte ; il dépasse de 8 à gauche (il reste 12 de jour avec la carte voisine), jamais en haut
            // (la bulle d'intention est juste au-dessus)
            Local(box, -uw.w * 0.5f - 8f + s * 0.5f, -uw.h * 0.5f + 4f + s * 0.5f, s, s);
            string own = (heart ? "lien_coeur_" : "lien_rond_") + cls;
            if (_art != null && _art.Ui(own) != null)
            {
                Image m = Img(box, own, "Portrait");
                Local(m.rectTransform, 0, 0, s, s);
            }
            else
            {
                // un héros sans médaillon dessiné : la forme vide, avec l'écusson de sa classe
                Image bg = Img(box, heart ? "lien_coeur_fond" : "lien_rond_fond", "Fond");
                Local(bg.rectTransform, 0, 0, s, s);
                Image sign = Img(box, "signe_" + cls, "Écusson");
                Local(sign.rectTransform, 0, heart ? -s * 0.04f : 0f, s * 0.46f, s * 0.46f);
                if (sign.sprite == null) sign.enabled = false;
                Image line = Img(box, heart ? "lien_coeur_trait" : "lien_rond_trait", "Trait");
                Local(line.rectTransform, 0, 0, s, s);
            }
            if (!heart)
            {
                // le petit signe de la règle, posé sur le bas droit du rond (il reste dans la carte)
                float k = Mathf.Round(s * 0.44f);
                Image sign = Img(box, BondSign(kind), "Signe");
                Local(sign.rectTransform, s * 0.5f - k * 0.36f, s * 0.5f - k * 0.36f, k, k);
            }
            TipOnText(box, title, text, cls);
            _bondRts.Add(box);
            DebugBondMedals++;
            DebugBondMedalRect = new Rect(uw.center.x - uw.w * 0.5f - 8f, uw.center.y - uw.h * 0.5f + 4f, s + (heart ? 0f : s * 0.06f), s + (heart ? 0f : s * 0.06f));
            _bondRects.Add((uw.id, DebugBondMedalRect));
        }

        /// <summary>Sur le héros choisi : un jeton rond avec le signe de la règle, sur le bord gauche de sa carte, sous les étiquettes
        /// du haut (nom du joueur, « voir sa main », « couvert »). Plusieurs anges l'ont choisi : les jetons s'empilent vers le bas.</summary>
        private void BondToken(UnitW uw, string kind, int index, string title, string text)
        {
            float s = uw.mine ? 50f : 42f;
            float x = -uw.w * 0.5f + 5f + s * 0.5f;
            float y = -uw.h * 0.5f + 58f + s * 0.5f + index * (s + 4f);
            if (y + s * 0.5f > uw.h * 0.5f - 44f) return; // plus de place au-dessus du nom écrit en bas de la carte : on n'empile pas sur lui
            RectTransform box = UiKit.Rect("Lien", uw.body);
            Local(box, x, y, s, s);
            Image bg = Img(box, "lien_rond_fond", "Fond");
            Local(bg.rectTransform, 0, 0, s, s);
            Image sign = Img(box, BondSign(kind), "Signe");
            Local(sign.rectTransform, 0, kind == "coeur" ? s * 0.02f : 0f, s * 0.56f, s * 0.56f);
            Image line = Img(box, "lien_rond_trait", "Trait");
            Local(line.rectTransform, 0, 0, s, s);
            TipOnText(box, title, text);
            _bondRts.Add(box);
            DebugBondTokens++;
            DebugBondTokenRect = new Rect(uw.center.x + x - s * 0.5f, uw.center.y + y - s * 0.5f, s, s);
            _bondRects.Add((uw.id, DebugBondTokenRect));
        }

        /// <summary>À chaque image : médaillons et jetons battent doucement (5 %, un battement toutes les 1,4 s), comme un cœur au repos.</summary>
        private void TickBonds(float now)
        {
            if (_bondRts.Count == 0) return;
            float t = now % 1.4f;
            // deux petits coups rapprochés puis le repos
            float beat = Mathf.Max(Bump(t, 0.08f), 0.6f * Bump(t, 0.3f));
            float k = 1f + 0.05f * beat;
            for (int i = _bondRts.Count - 1; i >= 0; i--)
            {
                RectTransform rt = _bondRts[i];
                if (rt == null) { _bondRts.RemoveAt(i); continue; }
                rt.localScale = new Vector3(k, k, 1f);
            }
        }

        private static float Bump(float t, float at)
        {
            float d = (t - at) / 0.09f;
            return Mathf.Exp(-d * d);
        }
    }
}

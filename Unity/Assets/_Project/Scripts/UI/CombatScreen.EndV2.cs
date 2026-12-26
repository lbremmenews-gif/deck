using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Fin d'un combat et fin de partie, interface v2 : la scène reste, assombrie ; un ruban, une phrase, la languette « suite » ;
    /// puis les souvenirs (récapitulatif du combat, trois cartes) ou les distinctions de fin de partie. La barre du haut reste.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>QUITTER à la fin d'une partie en ligne : l'hôte du réseau ramène à l'écran de démarrage.</summary>
        public event Action QuitToTitleRequested;

        private bool _rewardIntroDone;
        private bool _rewardMine;   // j'ai eu une carte à choisir (au Sacre, seul le couronné choisit : les autres attendent)
        private float _rewardShownAt = -1f;

        private void TitleRibbon(string title, float cy, float w, float h, Color tint, Color text, float size)
        {
            Image rib = Img(_phase, "ruban_titre", "Ruban " + title);
            Place(rib.rectTransform, 960, cy, w, h);
            rib.color = tint;
            if (rib.sprite == null) rib.color = tint;
            TextMeshProUGUI t = Txt(rib.rectTransform, title, size, text, true, TextAlignmentOptions.Center, 10);
            Local(t.rectTransform, 0, -2, w - 160, h - 12);
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = size;
        }

        /// <summary>Le ruban d'un combat gagné hors enquête : titre, phrase en italique, languette « suite ».</summary>
        private void EndIntro(string title, Color tint, string line, Action next)
        {
            RewardStage();
            TitleRibbon(title, 300, 680, 80, tint, UiKit.Ink, 44);
            TextMeshProUGUI t = Txt(_phase, line, 28, UiKit.Cream, false, TextAlignmentOptions.Top);
            PlaceTL(t.rectTransform, 360, 372, 1200, 200);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.fontStyle = FontStyles.Italic;
            SuiteTab(_phase, "suite", next);
        }

        // ------------------------------------------------------------------ souvenirs

        private void DrawRewardV2(PlayerView v, F.FlowView f)
        {
            F.RewardV r = f.reward;
            if (!_rewardSeen) { _rewardSeen = true; _rewardMine = false; Sfx.Play("butin"); _rewardShownAt = -1f; _arrived.Clear(); TriReset(); Confetti(); }
            if (!r.done) _rewardMine = true;
            // la carte d'un lieu ou d'une Révélation : aucun combat à raconter, on choisit tout de suite (sinon revenait la feuille du combat d'avant)
            if (!r.fight) _rewardIntroDone = true;
            if (!_rewardIntroDone && !r.done)
            {
                // en mode enquête : le procès-verbal du combat et la piste glissée, à la place du simple ruban
                if (DrawVictoryReport(f, r, () => { _rewardIntroDone = true; Redraw(); })) return;
                string line = r.goldGained > 0 ? "Les anges retombent en papier.   +" + r.goldGained + " pièces." : "Les anges retombent en papier.";
                string bledLine = BledLine(f, r, v.playerId);
                if (bledLine.Length > 0) line += "\n" + bledLine;
                EndIntro("VICTOIRE", UiKit.Ochre, line, () => { _rewardIntroDone = true; Redraw(); });
                return;
            }
            // « Le Tri » : le paquet choisi demande de désigner les cartes qui sortent ; son écran prend toute la place
            if (r.done) TriReset();
            else if (DrawTri(v, f, r)) return;
            RewardStage(); // la scène sauge du compte rendu, qui reste ouverte (CombatScreen.RewardStage.cs)
            // pendant le choix, le ruban dit quoi faire (RewardRibbon) et le bilan des dégâts, déjà lu sur le procès-verbal, laisse la place aux
            // cartes ; il revient quand on attend les autres
            if (r.done && r.fight) TitleRibbon("VICTOIRE", 134, 640, 76, UiKit.Ochre, UiKit.Ink, 46);
            else if (r.done) SouvenirRibbon();
            RewardCoins(r.goldGained);
            if (_rewardShownAt < 0f) { _rewardShownAt = Now; if (r.goldGained > 0) FlyCoins(RsCoinX, RsCoinY, r.goldGained); }   // les pièces gagnées filent au compteur

            DebugPacks = 0;
            if (r.done) { DrawRewardDone(f, r); return; }
            DrawFiolesFound(f, 246f);
            bool packs = r.packSize > 1 && r.packs.Count > 0;
            if (packs) DrawPacks(r);
            else
            {
                // un souvenir seul par offre (partie complète, événements) : la carte choisie s'ajoute au deck
                RewardRibbon(r, false);
                DebugSouvenirLinks = 0; DebugSouvenirLinkLine = "";
                int n = r.offers.Count;
                var arrivals = new List<(RectTransform, float, string, string)>();
                const float cardW = 340f, cy = 550f; // de y 284 à 816 ; dessous, les vignettes « va avec » (jusqu'à y 926)
                float scale = cardW / FaceW, step = Mathf.Min(420f, 1640f / Mathf.Max(1, n));
                for (int i = 0; i < n; i++)
                {
                    F.CardV o = r.offers[i];
                    RectTransform face = BuildFace(_phase, "Souvenir " + o.name, o.classId, FlowType(o.kind), o.glyph, o.name, o.text, o.cost, out Image frame, out Image glow, out _, o.id, o);
                    float x = 960f + (i - (n - 1) * 0.5f) * step;
                    Place(face, x, cy, FaceW, FaceH);
                    face.localScale = new Vector3(scale, scale, 1f);
                    int idx = i;
                    MakeClickable(frame, () => { FlyToDeck(face); PlayFlow(FK.TakeReward, idx); });
                    DebugTarget("reward:" + idx, frame);
                    arrivals.Add((face, scale, o.rarity, o.id + "#" + i));
                    _hoverables.Add((face, scale, glow));
                    SouvenirGoesWith(o, x, cy + FaceH * scale * 0.5f);
                }
                ArriveCards("souvenirs|" + string.Join(",", r.offers.Select(c => c.id)), arrivals);
            }
            KitButton(_phase, "bouton_creme", "PASSER", 1620, 978, 240, 70, 26, UiKit.Ink, () => PlayFlow(FK.SkipReward));
            string hint = r.hidden ? "Personne ne voit ton choix."
                : packs ? "La table voit quel paquet tu prends, pas ses cartes."
                : "Personne ne voit ta carte.";
            TextMeshProUGUI note = Txt(_phase, hint, 22, UiKit.Cream, false);
            Place(note.rectTransform, 960, 998, 1000, 32);
            _bottomNotes.Add(note);
        }

        /// <summary>Tests : combien de souvenirs seuls portent une ligne « Va avec », et la première.</summary>
        public int DebugSouvenirLinks;
        public string DebugSouvenirLinkLine = "";

        /// <summary>
        /// Souvenir seul (partie complète, événements) : sous la carte (son bord bas : « bottom »), les dessins de mes cartes qui vont avec elle,
        /// trois au plus (CombatScreen.Links.cs) ; sans dessin, « Va avec : A, B. » sur une ligne.
        /// </summary>
        private void SouvenirGoesWith(F.CardV o, float x, float bottom)
        {
            List<string> names = GoesWithNames(o.goesWith);
            if (names.Count == 0) return;
            string line = "Va avec : " + string.Join(", ", names.Take(3)) + (names.Count > 3 ? "…" : ".");
            if (DebugSouvenirLinks++ == 0) DebugSouvenirLinkLine = line;
            if (LinkThumbs(_phase, false, names.Take(3).ToList(), "VA AVEC", WsGold, x, bottom + 77f, bottom + 25f, 96f, 14f)) return;
            TextMeshProUGUI gl = Txt(_phase, line, 21, WsGold, true, TextAlignmentOptions.Center);
            gl.enableAutoSizing = true; gl.fontSizeMin = 14; gl.fontSizeMax = 21;
            gl.raycastTarget = false;
            Place(gl.rectTransform, x, bottom + 26f, 390, 28);
        }

        // ------------------------------------------------------------------ fin de partie

        /// <summary>La feuille de fin de partie (ou son film, son bandeau) est là : la scène du combat ne règle plus rien en haut.</summary>
        private bool OverScreen => _v != null && _v.hasFlow && _v.flow != null && (_v.over || _v.flow.phase == (int)F.FlowPhase.Over) && Now >= _finaleUntil;

        private void DrawOverV2(PlayerView v, F.FlowView f)
        {
            F.OverV o = f.over;
            bool restes = o.winner == "restes";
            string head = restes ? "LES RESTES L'EMPORTENT" : "MELCHISEDEC L'EMPORTE";
            Juice.ClearStamps(); Juice.StampsOn = false; // ni mot ni tampon du dernier combat (« TRIPLÉ ») sur le bandeau, ni sur la feuille de fin
            if (_hpTopT != null) _hpTopT.text = f.hp + "/" + f.maxHp; // mes PV de la fin, pas ceux de la carte restée en scène
            UnlockCheck(o); // le héros que cette fin ouvre est écrit dans le fichier du joueur, dès maintenant
            SteamOverCheck(f); // les succès Steam de cette fin (SteamService.cs), une fois
            PageCheck(o);   // la Page du Livre que ce joueur vient de gagner aussi (CombatScreen.Pages.cs)
            if (restes && FinFilm(f, o)) return; // le film de fin d'abord (CombatScreen.Films.cs) ; l'écran de fin se dessine à sa fin
            if (!restes && DefaiteFilm(f, o)) return; // Melchisédech l'emporte : le film de la défaite d'abord, de la même façon
            if (DrawUnlock(o)) return; // « Nouveau héros » : entre le film et la feuille (CombatScreen.Unlock.cs)
            if (DrawPageWon(o)) return; // « Une page du Livre s'ouvre » : après le nouveau héros, avant la feuille (CombatScreen.Pages.cs)
            DrawEndStage(f, o, head, restes); // la feuille de fin, sur la scène (CombatScreen.EndStage.cs)
        }

        /// <summary>Captures : passe le ruban d'un combat gagné.</summary>
        public void DebugSkipEndIntro() { _rewardIntroDone = true; _finaleUntil = -10f; if (_v != null) DrawOthers(_v); Redraw(); } // saute aussi l'attente du dernier coup (CombatScreen.Finale.cs)

        /// <summary>Essai en ligne : le bouton QUITTER de la feuille de fin.</summary>
        public void DebugQuitAtEnd() => QuitToTitle();

        private void QuitToTitle()
        {
            if (!_seats.LocalSeats && QuitToTitleRequested != null) { QuitToTitleRequested(); return; }
            GameLaunch.Requested = false;
            SceneManager.LoadScene(0);
        }

        private static string AwardPicto(string key)
        {
            switch (key)
            {
                case "main_lourde": return "picto_epee";
                case "coup_du_siecle": return "picto_eclair";
                case "moulin": return "picto_etoile";
                case "dernier_mot": return "picto_crane";
                case "paillasson": return "picto_coeur";
                case "diable": return "picto_oeil";   // la chambre 145 : la place achetée au Diable
                default: return "picto_couronne";
            }
        }
    }
}

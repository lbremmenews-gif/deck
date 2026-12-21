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

        private bool _rewardIntroDone, _overIntroDone;
        private float _rewardShownAt = -1f;

        private void SceneVeil(float alpha)
        {
            Image veil = Img(_phase, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, alpha);
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true;
        }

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

        /// <summary>Le ruban de fin (combat gagné, partie finie) : titre, phrase en italique, languette « suite ».</summary>
        private void EndIntro(string title, Color tint, string line, Action next, bool light = false)
        {
            if (light) PaperVeil(_phase); else SceneVeil(0.9f);
            TitleRibbon(title, 300, 680, 80, tint, UiKit.Ink, 44);
            TextMeshProUGUI t = Txt(_phase, line, 26, light ? UiKit.Ink : UiKit.Cream, false, TextAlignmentOptions.Top);
            PlaceTL(t.rectTransform, 360, 372, 1200, 200);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.fontStyle = FontStyles.Italic;
            SuiteTab(_phase, "suite", next);
        }

        // ------------------------------------------------------------------ souvenirs

        private void DrawRewardV2(PlayerView v, F.FlowView f)
        {
            F.RewardV r = f.reward;
            if (!_rewardSeen) { _rewardSeen = true; Sfx.Play("butin"); _rewardShownAt = -1f; _arrived.Clear(); TriReset(); Confetti(); }
            if (!_rewardIntroDone && !r.done)
            {
                // en mode enquête : le procès-verbal du combat et la piste glissée, à la place du simple ruban
                if (DrawVictoryReport(f, r, () => { _rewardIntroDone = true; Redraw(); })) return;
                string line = r.goldGained > 0 ? "Les anges retombent en papier.   +" + r.goldGained + " pièces." : "Les anges retombent en papier.";
                string bledLine = BledLine(f, r, v.playerId);
                if (bledLine.Length > 0) line += "\n" + bledLine;
                EndIntro("VICTOIRE", UiKit.Ochre, line, () => { _rewardIntroDone = true; Redraw(); }, true);
                return;
            }
            // « Le Tri » : le paquet choisi demande de désigner les cartes qui sortent ; son écran prend toute la place
            if (r.done) TriReset();
            else if (DrawTri(v, f, r)) return;
            PaperVeil(_phase);
            BookMargins(_phase); // les récompenses aussi sont une page du livre
            TitleRibbon("VICTOIRE", 134, 640, 76, UiKit.Ochre, UiKit.Ink, 46);
            if (r.goldGained > 0)
            {
                Image coin = Img(_phase, "pastille_compte", "Pièce");
                Place(coin.rectTransform, 1349, 133, 30, 30);
                coin.color = UiKit.Ochre;
                TextMeshProUGUI g = Txt(_phase, "+" + r.goldGained + " PIÈCES", 25, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
                PlaceTL(g.rectTransform, 1376, 116, 300, 34);
            }
            if (_rewardShownAt < 0f) { _rewardShownAt = Now; if (r.goldGained > 0) FlyCoins(1349f, 133f, r.goldGained); }   // les pièces gagnées filent au compteur
            DrawRecap(f);
            DrawFiolesFound(f);
            float dy = FiolesFoundRow; // la rangée des fioles trouvées pousse le reste vers le bas

            DebugPacks = 0; DebugSwapShown = false;
            if (r.done)
            {
                TextMeshProUGUI w = Txt(_phase, "Choix fait. En attente des autres…", 26, UiKit.Ink, true);
                Place(w.rectTransform, 960, 640 + dy, 1200, 60);
                WaitDots.On(w, _art != null ? _art.Ui("sablier") : null);
                DrawRewardTaken(r, dy);
                return;
            }
            bool packs = r.packSize > 1 && r.packs.Count > 0;
            if (packs) DrawPacks(r, dy);
            else
            {
                // un souvenir seul par offre (partie complète, événements) : comme avant, avec le Troc dessous s'il reste une carte de base
                RewardRibbon(r, dy, false);
                DebugSouvenirLinks = 0; DebugSouvenirLinkLine = "";
                int n = r.offers.Count;
                bool swap = r.swapIndex >= 0 && !string.IsNullOrEmpty(r.swapName);
                var arrivals = new List<(RectTransform, float, string, string)>();
                float cardW = swap ? 240f : 264f, cy = (swap ? 700f : 712f) + dy * 0.75f;
                float scale = cardW / FaceW;
                for (int i = 0; i < n; i++)
                {
                    F.CardV o = r.offers[i];
                    RectTransform face = BuildFace(_phase, "Souvenir " + o.name, o.classId, FlowType(o.kind), o.glyph, o.name, o.text, o.cost, out Image frame, out Image glow, out _, o.id, o);
                    float x = 960f + (i - (n - 1) * 0.5f) * 360f;
                    Place(face, x, cy, FaceW, FaceH);
                    face.localScale = new Vector3(scale, scale, 1f);
                    int idx = i;
                    MakeClickable(frame, () => { FlyToDeck(face); PlayFlow(FK.TakeReward, idx); });
                    DebugTarget("reward:" + idx, frame);
                    arrivals.Add((face, scale, o.rarity, o.id + "#" + i));
                    _hoverables.Add((face, scale, glow));
                    if (swap) SwapButton(r, idx, x, cy + FaceH * scale * 0.5f + 28f);
                    else SouvenirGoesWith(o, x, cy + FaceH * scale * 0.5f + 12f);
                }
                ArriveCards("souvenirs|" + string.Join(",", r.offers.Select(c => c.id)), arrivals);
            }
            KitButton(_phase, "bouton_creme", "PASSER", 1620, 995, 240, 70, 26, UiKit.Ink, () => PlayFlow(FK.SkipReward));
            string hint = r.hidden ? "Personne ne voit ton choix."
                : packs ? "Les autres choisissent en même temps. La table voit quel paquet tu prends, pas ses cartes."
                : "Les autres choisissent en même temps. Personne ne voit ta carte.";
            TextMeshProUGUI note = Txt(_phase, hint, 20, UiKit.Ink, false);
            Place(note.rectTransform, 960, 998, 1000, 32);
            _bottomNotes.Add(note);
        }

        /// <summary>Tests : combien de souvenirs seuls portent une ligne « Va avec », et la première.</summary>
        public int DebugSouvenirLinks;
        public string DebugSouvenirLinkLine = "";

        /// <summary>
        /// Souvenir seul (partie complète, événements) : sous la carte, « Va avec : A, B. » comme sous les paquets (trois noms au plus,
        /// une ligne de 18 px entre le bas de la carte et la phrase du bas, même avec la rangée des fioles). Rien sous le Troc.
        /// </summary>
        private void SouvenirGoesWith(F.CardV o, float x, float y)
        {
            string g = o.goesWith ?? "";
            int k = g.IndexOf(':');
            if (k < 0) return;
            var names = g.Substring(k + 1).TrimEnd('.', ' ').Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).Distinct().ToList();
            if (names.Count == 0) return;
            string line = "Va avec : " + string.Join(", ", names.Take(3)) + (names.Count > 3 ? "…" : ".");
            TextMeshProUGUI gl = Txt(_phase, line, 15, UiKit.Green, true, TextAlignmentOptions.Center);
            gl.fontStyle = FontStyles.Italic | FontStyles.Bold;
            gl.enableAutoSizing = true; gl.fontSizeMin = 10; gl.fontSizeMax = 15;
            gl.raycastTarget = false;
            Place(gl.rectTransform, x, y, 340, 18);
            if (DebugSouvenirLinks++ == 0) DebugSouvenirLinkLine = line;
        }

        /// <summary>Le récapitulatif du combat (le même pour tous) : une entrée par héros, dégâts qui comptent jusqu'à leur valeur.</summary>
        private void DrawRecap(F.FlowView f)
        {
            var heroes = f.reward.recap.Where(a => a.key == "recap").ToList();
            if (heroes.Count == 0) return;
            int best = Mathf.Max(1, heroes.Max(a => a.amount));
            float start = _rewardShownAt;
            for (int i = 0; i < heroes.Count && i < 4; i++)
            {
                F.AwardV a = heroes[i];
                float x = 290f + i * 350f;
                string cls = ClassOf(f, a.player);
                Texture2D tex = _art != null ? _art.HeroCard(cls, out _) : null;
                RectTransform card = UiKit.Rect("Carte " + cls, _phase);
                PlaceTL(card, x, 200, 70, 109);
                var ri = card.gameObject.AddComponent<RawImage>();
                ri.texture = tex; ri.raycastTarget = false;
                if (tex == null) ri.color = UiKit.Muted;
                UiKit.InkOutline(card.gameObject, 2f);
                TextMeshProUGUI name = Txt(_phase, Caps(HeroName(cls)), 19, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
                PlaceTL(name.rectTransform, x + 84, 206, 260, 28);
                TextMeshProUGUI num = Txt(_phase, "0", 38, UiKit.Ochre, true, TextAlignmentOptions.MidlineLeft);
                PlaceTL(num.rectTransform, x + 84, 236, 100, 46);
                TextMeshProUGUI unit = Txt(_phase, "dégâts", 20, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                PlaceTL(unit.rectTransform, x + 84 + 20 + 24f * Mathf.Max(1, a.amount.ToString().Length), 246, 120, 30);
                RectTransform track = UiKit.Rect("Barre", _phase);
                PlaceTL(track, x + 84, 290, 216, 14);
                Image bg = Img(track, "__aucun", "Fond"); bg.sprite = null; bg.color = UiKit.Hex(0xc9bfa8); UiKit.Stretch(bg.rectTransform);
                Image fill = Img(track, "__aucun", "Plein"); fill.sprite = null; fill.color = UiKit.Red; UiKit.Stretch(fill.rectTransform);
                float ratio = a.amount / (float)best;
                int amount = a.amount;
                _mapAnim.Add((now, st) =>
                {
                    if (num == null || fill == null) return;
                    float k = Mathf.Clamp01((now - start) / 1.4f);
                    k = 1f - (1f - k) * (1f - k);
                    num.text = Mathf.RoundToInt(amount * k).ToString();
                    fill.rectTransform.anchorMax = new Vector2(ratio * k, 1f);
                });
                foreach (F.AwardV tag in f.reward.recap.Where(t => t.player == a.player && (t.key == "recap_gros_coup" || t.key == "recap_enchainement")))
                {
                    bool hit = tag.key == "recap_gros_coup";
                    string label = hit ? "PLUS GROS COUP  " + tag.amount : "ENCHAÎNEMENT  ×" + tag.amount;
                    Image plate = Img(_phase, "__aucun", "Étiquette");
                    plate.sprite = null;
                    plate.color = UiKit.Cream;
                    Place(plate.rectTransform, x + 190, 340, 222, 34);
                    plate.rectTransform.localEulerAngles = new Vector3(0, 0, hit ? 2f : -1.5f);
                    UiKit.InkOutline(plate.gameObject, 2f);
                    TextMeshProUGUI tt = Txt(plate.rectTransform, label, 17, hit ? UiKit.Red : UiKit.Blue, true, TextAlignmentOptions.Center, 3);
                    UiKit.Stretch(tt.rectTransform);
                    tt.enableAutoSizing = true; tt.fontSizeMin = 11; tt.fontSizeMax = 17;
                }
            }
        }

        // ------------------------------------------------------------------ fin de partie

        /// <summary>La feuille de fin de partie (ou son film, son bandeau) est là : la scène du combat ne règle plus rien en haut.</summary>
        private bool OverScreen => _v != null && _v.hasFlow && _v.flow != null && (_v.over || _v.flow.phase == (int)F.FlowPhase.Over) && Now >= _finaleUntil;

        private void DrawOverV2(PlayerView v, F.FlowView f)
        {
            F.OverV o = f.over;
            bool restes = o.winner == "restes";
            string head = restes ? "LES RESTES L'EMPORTENT" : "MELCHISÉDECH L'EMPORTE";
            Juice.ClearStamps(); Juice.StampsOn = false; // ni mot ni tampon du dernier combat (« TRIPLÉ ») sur le bandeau, ni sur la feuille de fin
            if (_hpTopT != null) _hpTopT.text = f.hp + "/" + f.maxHp; // mes PV de la fin, pas ceux de la carte restée en scène
            UnlockCheck(o); // le héros que cette fin ouvre est écrit dans le fichier du joueur, dès maintenant
            SteamOverCheck(f); // les succès Steam de cette fin (SteamService.cs), une fois
            PageCheck(o);   // la Page du Livre que ce joueur vient de gagner aussi (CombatScreen.Pages.cs)
            if (restes && FinFilm(f, o)) return; // le film de fin d'abord (CombatScreen.Films.cs) ; l'écran de fin se dessine à sa fin
            if (!restes && DefaiteFilm(f, o)) return; // Melchisédech l'emporte : le film de la défaite d'abord, de la même façon
            if (!_overIntroDone)
            {
                EndIntro(head, restes ? UiKit.Cream : UiKit.Hex(0xe8573f), o.text, () => { _overIntroDone = true; Redraw(); });
                return;
            }
            if (DrawUnlock(o)) return; // « Nouveau héros » : entre le bandeau de fin et la feuille (CombatScreen.Unlock.cs)
            if (DrawPageWon(o)) return; // « Une page du Livre s'ouvre » : après le nouveau héros, avant la feuille (CombatScreen.Pages.cs)
            PaperBack(_phase);
            TextMeshProUGUI w = Txt(_phase, head, 26, restes ? UiKit.Green : UiKit.Red, true, TextAlignmentOptions.Center, 7);
            Place(w.rectTransform, 960, 120, 1200, 36);
            TextMeshProUGUI t = Txt(_phase, Caps(o.title), 60, UiKit.Ink, true, TextAlignmentOptions.Center, 8);
            Place(t.rectTransform, 960, 178, 1500, 80);
            t.enableAutoSizing = true; t.fontSizeMin = 32; t.fontSizeMax = 60;
            Gothic(t, o.title);
            TextMeshProUGUI body = Txt(_phase, o.text, 24, UiKit.Ink, false, TextAlignmentOptions.Center);
            Place(body.rectTransform, 960, 244, 1500, 40);
            body.enableAutoSizing = true; body.fontSizeMin = 15; body.fontSizeMax = 24;

            F.AwardV pretre = o.awards.FirstOrDefault(a => a.key == "pretre");
            if (o.possessedPlayer >= 0)
            {
                string cls = ClassOf(f, o.possessedPlayer);
                BigCard(_phase, FlipNamed(cls), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, 275, 576, 330, 516, 2f);
                Image stamp = Img(_phase, "tampon_ordonne", "L'ordonné");
                Place(stamp.rectTransform, 275, 596, 380, 110);
                stamp.rectTransform.localEulerAngles = new Vector3(0, 0, 11f);
                if (stamp.sprite == null) stamp.color = UiKit.Red;
                if (pretre != null)
                {
                    int cut = pretre.text.IndexOf(" : ", StringComparison.Ordinal);
                    string line = cut > 0 ? pretre.text.Substring(cut + 3) : pretre.text;
                    TextMeshProUGUI pl = Txt(_phase, line.Length > 0 ? char.ToUpperInvariant(line[0]) + line.Substring(1) : line, 21, UiKit.Red, false);
                    Place(pl.rectTransform, 275, 878, 420, 30);
                    pl.enableAutoSizing = true; pl.fontSizeMin = 13; pl.fontSizeMax = 21;
                }
            }

            var list = o.awards.Where(a => a.key != "pretre" && a.key != "meilleur_tour").Take(5).ToList();
            for (int i = 0; i < list.Count; i++)
            {
                F.AwardV a = list[i];
                float x = 640f + i * 250f;
                Image coc = Img(_phase, "cocarde", "Cocarde " + a.title);
                Place(coc.rectTransform, x, 380, 130, 170);
                Image pic = Img(coc.rectTransform, AwardPicto(a.key), "Picto");
                Local(pic.rectTransform, 0, -24, 50, 50);
                TextMeshProUGUI at = Txt(_phase, a.title, 17, UiKit.Ink, true, TextAlignmentOptions.Center);
                Place(at.rectTransform, x, 476, 240, 28);
                at.enableAutoSizing = true; at.fontSizeMin = 11; at.fontSizeMax = 17;
                if (a.player >= 0)
                {
                    string cls = ClassOf(f, a.player);
                    BigCard(_phase, FlipNamed(cls), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, x, 609, 132, 206, 0f);
                }
                string legend = a.text;
                int cut = legend.IndexOf(" : ", StringComparison.Ordinal);
                if (cut > 0) legend = legend.Substring(cut + 3);
                string num = a.key == "moulin" ? "×" + a.amount : a.amount.ToString();
                string amountStr = a.amount.ToString();
                if (legend.StartsWith("×" + amountStr)) legend = legend.Substring(amountStr.Length + 1);
                else if (legend.StartsWith(amountStr)) legend = legend.Substring(amountStr.Length);
                legend = legend.Trim().TrimEnd('.');
                TextMeshProUGUI nt = Txt(_phase, num, 44, UiKit.Red, true);
                Place(nt.rectTransform, x, 748, 240, 56);
                TextMeshProUGUI lt = Txt(_phase, legend, 17, UiKit.Ink, false);
                Place(lt.rectTransform, x, 794, 240, 28);
                lt.enableAutoSizing = true; lt.fontSizeMin = 11; lt.fontSizeMax = 17;
            }

            F.AwardV bestT = o.awards.FirstOrDefault(a => a.key == "meilleur_tour");
            if (bestT != null)
            {
                Image rib = Img(_phase, "ruban_titre", "Meilleur tour");
                Place(rib.rectTransform, 1140, 916, 1040, 64);
                if (rib.sprite == null) rib.color = UiKit.Cream;
                Image crown = Img(_phase, "picto_couronne", "Couronne");
                Place(crown.rectTransform, 690, 914, 38, 32);
                TextMeshProUGUI bt = Txt(_phase, "LE MEILLEUR TOUR", 21, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 5);
                PlaceTL(bt.rectTransform, 738, 898, 340, 34);
                string txt = bestT.text;
                if (txt.Length > 0) txt = char.ToLowerInvariant(txt[0]) + txt.Substring(1);
                TextMeshProUGUI bx = Txt(_phase, txt.TrimEnd('.'), 21, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                PlaceTL(bx.rectTransform, 1114, 898, 500, 34);
                bx.enableAutoSizing = true; bx.fontSizeMin = 13; bx.fontSizeMax = 21;
            }

            TextMeshProUGUI stats = Txt(_phase, "Chapitres franchis : " + o.chaptersCleared + "    ·    Délivrances : " + o.exorcisms + "    ·    Erreurs du tribunal : " + o.wrongVerdicts,
                19, CountGrey, false, TextAlignmentOptions.MidlineLeft);
            PlaceTL(stats.rectTransform, 432, 998, 900, 32);
            _bottomNotes.Add(stats);
            if (_seats.LocalSeats)
                KitButton(_phase, "bouton_jaune", "REJOUER", 1785, 915, 220, 60, 24, UiKit.Ink, () => NewGameRequested?.Invoke());
            else if (_seats.Replay != null)
            {
                // en ligne : tout le monde a le bouton, et chacun revient à la même table, avec le même code (Loïc, 22 décembre)
                Action again = _seats.Replay;
                KitButton(_phase, "bouton_jaune", "REJOUER", 1785, 915, 220, 60, 24, UiKit.Ink, () => again());
                if (!string.IsNullOrEmpty(_seats.ReplayNote))
                {
                    TextMeshProUGUI rn = Txt(_phase, _seats.ReplayNote, 18, UiKit.Green, true);
                    Place(rn.rectTransform, 1785, 852, 230, 52);
                    rn.textWrappingMode = TextWrappingModes.Normal;
                    rn.enableAutoSizing = true; rn.fontSizeMin = 12; rn.fontSizeMax = 18;
                }
            }
            // l'un sous l'autre, à droite du ruban du meilleur tour : en bas (y 1015) ils mordaient sur la ligne du Lecteur (capture du 12 décembre)
            KitButton(_phase, "bouton_creme", "QUITTER", 1785, 982, 180, 52, 20, UiKit.Ink, QuitToTitle);
        }

        /// <summary>Captures : passe le ruban de fin (combat gagné ou partie finie).</summary>
        public void DebugSkipEndIntro() { _rewardIntroDone = true; _overIntroDone = true; _finaleUntil = -10f; Redraw(); } // saute aussi l'attente du dernier coup (CombatScreen.Finale.cs)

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

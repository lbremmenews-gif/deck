using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using UnityEngine;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    public sealed partial class ClickTest
    {
        /// <summary>
        /// Lot CHATS, « La Boîte de Schrödinger » (Loïc, 26 décembre ; règle : Rules/Flow/ArcanaGame.Cats.cs, écran : CombatScreen.Cats.cs et CatEyes.cs) :
        /// chaque carte du jeu a son chat ; le vote dans le laboratoire, d'un vrai clic sur la boîte ; la page « Des chats partout » ; la première main qui
        /// se retourne en chats ; leurs yeux qui suivent la souris, et le ronron ; la vie de chat ; puis l'étage d'après, où un seul chat reste.
        /// Captures : ArtDirection/chats/. Sur demande seulement (-deck-click-lots CHATS).
        /// </summary>
        private IEnumerator LotChats(int me)
        {
            const string dir = "../chats/";
            const int PlacePh = (int)F.FlowPhase.Place, InfoPh = (int)F.FlowPhase.MapInfo, MovePh = (int)F.FlowPhase.GrandMap;
            var away = new Vector2(1400f, 1060f);
            var air = new Vector2(960f, 640f);   // en combat : le haut de la page, loin de la main
            bool grand0 = ArcanaAuthority.GrandMapMode, bots0 = _c.botsForOtherSeats, timer0 = ArcanaAuthority.BallTimer, sab0 = F.ArcanaGame.BotsSabotage;
            int odds0 = F.ArcanaGame.CatsOdds, toll0 = F.ArcanaGame.TollOdds;
            System.Action restore = () =>
            {
                ArcanaAuthority.GrandMapMode = grand0; _c.botsForOtherSeats = bots0; ArcanaAuthority.BallTimer = timer0; F.ArcanaGame.BotsSabotage = sab0; F.ArcanaGame.CatsOdds = odds0; F.ArcanaGame.TollOdds = toll0;
                _c.SelectSeat(me);
            };
            ArcanaAuthority.GrandMapMode = true; ArcanaAuthority.BallTimer = false; F.ArcanaGame.BotsSabotage = false; F.ArcanaGame.CatsOdds = 1; _c.botsForOtherSeats = false;
            F.ArcanaGame.TollOdds = 1000000;   // les cases où l'on entre ici sont des combats, pas des Péages

            // 1. les images
            F.CodexV codex = F.ArcanaGame.CodexOf();
            List<string> ids = codex.classes.SelectMany(c => c.cards).Concat(codex.neutral).Concat(codex.boss).Select(c => c.id).Distinct().ToList();
            List<string> missing = ids.Where(id => Resources.Load<Texture2D>("CardArt/" + id) != null && Resources.Load<Texture2D>("CardChats/" + id) == null).ToList();
            Check(missing.Count == 0 && ids.Count > 200, "lot CHATS : chaque carte du jeu a son chat (" + ids.Count + " cartes)" + (missing.Count > 0 ? ", manquent : " + string.Join(", ", missing.Take(8)) : ""));
            Check(CatEyes.DebugCount > 300, "lot CHATS : leurs yeux sont connus (" + CatEyes.DebugCount + " cartes)");

            // 2. le vote
            bool at = false;
            for (int seed = 31; seed < 71 && !at; seed++)
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                at = _c.AdvanceUntil(me, v => v.over || (v.hasFlow && v.flow.phase == PlacePh && v.flow.grid.placeId == F.ArcanaGame.CatsPlace), 6000) && !View(me).over && View(me).flow.chapterOrder == 0;   // au premier étage : il en faut un après
            }
            Check(at, "lot CHATS : un mystère ouvre « " + F.ArcanaGame.CatsName + " »");
            if (!at) { restore(); yield break; }
            var game = _c.Authority.Game;
            _c.SelectSeat(me); yield return BeauCalm(1.2f);
            Check(Screen.DebugMapSceneId == "lieu_boite" && Screen.DebugTargetStage("event:0").x > 0f && Screen.DebugTargetStage("event:1").x > 0f,
                "lot CHATS : le vote se fait dans son lieu, la boîte et le ruban se cliquent (« " + Screen.DebugMapSceneId + " »)");
            yield return Move(away); yield return Shot(dir + "unity_chats_boite.png");
            // une fiole gagnée juste avant montre d'abord sa fiche, par-dessus la scène : comme un joueur, on reclique quand elle est partie
            for (int k = 0; k < 6 && View(me).flow.phase == PlacePh && View(me).flow.grid.votes[me] < 0; k++) { yield return Click(Screen.DebugTargetStage("event:0")); yield return new WaitForSecondsRealtime(0.7f); }
            Check(View(me).flow.grid.votes[me] == 0, "lot CHATS : un clic sur la boîte vote (" + View(me).flow.grid.votes[me] + ")");
            foreach (int p in _c.Authority.Players) if (p != me) _c.SubmitAs(PlayerIntent.Flow(p, F.IntentKind.PlaceVote, 0));
            _c.SelectSeat(me); yield return BeauCalm(1.6f);
            Check(View(me).flow.phase == InfoPh && View(me).flow.cats && View(me).flow.catLife && Screen.DebugMapSceneId == "lieu_chats" && CombatScreen.DebugCatsOn,
                "lot CHATS : les chats sortent, dans leur lieu (« " + Screen.DebugMapSceneId + " »)");
            yield return Move(away); yield return Shot(dir + "unity_chats_partout.png");

            // 3. le combat suivant : la main arrive, puis se retourne
            bool walk = _c.AdvanceUntil(me, v => v.over || (v.hasFlow && v.flow.phase == MovePh), 1500) && !View(me).over;
            _c.SelectSeat(me); yield return BeauCalm(1.2f); yield return Move(air);
            int turns = Screen.DebugCatTurns;
            Check(walk && IntoFight(game), "lot CHATS : la table entre dans un combat");
            for (float w = 0f; Screen.DebugCatTurns == turns && w < 25f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
            yield return Shot(dir + "unity_chats_main_se_retourne.png", false);
            yield return new WaitForSecondsRealtime(2.2f);
            var hand = Screen.DebugCatHand;
            Check(Screen.DebugCatTurns - turns == View(me).hand.Count && hand.plain == 0 && hand.cats > 0,
                "lot CHATS : la première main se retourne en chats (" + (Screen.DebugCatTurns - turns) + " cartes retournées, " + hand.cats + " chats, " + hand.plain + " images ordinaires)");
            yield return Move(air); yield return new WaitForSecondsRealtime(0.4f); yield return Shot(dir + "unity_chats_main.png");

            // 4. les yeux : la souris passe d'un bord à l'autre, puis s'arrête sur une carte
            yield return Move(new Vector2(120f, 500f)); yield return new WaitForSecondsRealtime(0.5f);
            float left = CatEyes.DebugLook.x; yield return Shot(dir + "unity_chats_yeux_a_gauche.png");
            yield return Move(new Vector2(1800f, 500f)); yield return new WaitForSecondsRealtime(0.5f);
            float right = CatEyes.DebugLook.x; yield return Shot(dir + "unity_chats_yeux_a_droite.png");
            Check(left < -0.5f && right > 0.5f, "lot CHATS : les yeux suivent la souris (" + left.ToString("0.00") + " puis " + right.ToString("0.00") + ")");
            int purrs = CatEyes.DebugPurrs, pets = CatEyes.DebugPets, last = View(me).hand.Count - 1;
            yield return Move(Screen.DebugHandPos((last + 1) / 2)); yield return new WaitForSecondsRealtime(2.2f);
            Check(CatEyes.DebugPurrs > purrs, "lot CHATS : un chat qu'on regarde longtemps ronronne");
            yield return Shot(dir + "unity_chats_ronron.png", false);
            // aux deux bouts de la main, la souris est plus bas que la carte levée : le chat doit fermer les yeux quand même
            foreach (int end in new[] { 0, last }) { yield return Move(air); yield return new WaitForSecondsRealtime(0.3f); yield return Move(Screen.DebugHandPos(end)); yield return new WaitForSecondsRealtime(1.9f); }
            Check(CatEyes.DebugPets == pets + 3, "lot CHATS : au milieu comme aux deux bouts de la main, le chat ferme les yeux de contentement (" + (CatEyes.DebugPets - pets) + " sur 3)");
            yield return Move(air); yield return new WaitForSecondsRealtime(4f);
            Check(CatEyes.DebugBlinks > 0, "lot CHATS : ils clignent (" + CatEyes.DebugBlinks + ")");

            // 5. la vie de chat : je n'ai plus qu'un PV, tout le monde finit son tour
            var combat = game.Combat;
            int unit = View(me).myUnitId;
            for (int turn = 0; turn < 4 && game.Run.Cats.Life && !combat.Over; turn++)
            {
                foreach (var h in combat.Heroes) { h.Armor = 0; h.Hp = h.Id == unit ? 1 : h.MaxHp; }
                foreach (int p in _c.Authority.Players) if (View(p).phase == "Combat" && !View(p).endedTurn) _c.SubmitAs(PlayerIntent.Of(p, IntentKind.EndTurn));
                for (float w = 0f; Screen.DebugCatLandings == 0 && w < 9f; w += 0.03f) yield return new WaitForSecondsRealtime(0.03f);
            }
            Check(Screen.DebugCatLandings == 1 && !game.Run.Cats.Life, "lot CHATS : le coup qui m'abattait me fait retomber sur mes pattes (" + Screen.DebugCatLandings + ")");
            yield return new WaitForSecondsRealtime(0.3f); yield return Shot(dir + "unity_chats_en_l_air.png", false);
            yield return new WaitForSecondsRealtime(0.75f); yield return Shot(dir + "unity_chats_sur_ses_pattes.png", false);
            var mine = combat.Heroes.First(h => h.Id == unit);
            Check(mine.Hp == Deck.Rules.Arcana.ArcanaCombat.CatLifeHp && !View(me).flow.catLife, "lot CHATS : il se relève avec 9 PV, et la vie ne sert qu'une fois (" + mine.Hp + " PV)");

            // 6. les autres écrans : la Collection
            Screen.OpenCollection(1); yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot(dir + "unity_chats_collection.png", false);
            Screen.CloseCollection(); yield return new WaitForSecondsRealtime(0.5f);

            // 7. l'étage suivant : ils s'en vont, il en reste un
            bool gone = _c.AdvanceUntil(me, v => { RvKeepUp(true); return v.over || (v.hasFlow && !game.Run.Cats.On && v.flow.phase == MovePh); }, 20000) && !View(me).over;
            string kept = View(me).flow.catCard;
            Check(gone && !string.IsNullOrEmpty(kept), "lot CHATS : à l'étage suivant ils sont partis, et une de mes cartes garde le sien (« " + kept + " »)");
            if (gone)
            {
                // un petit jeu, pour que cette carte soit dans la première main
                var deck = game.Run.Party[me].Deck;
                foreach (var c in deck.Where(c => c.Def.Id != kept).Skip(4).ToList()) deck.Remove(c);
                _c.SelectSeat(me); yield return BeauCalm(1.2f);
                int backs = Screen.DebugCatBacks;
                IntoFight(game);
                for (float w = 0f; Screen.DebugCatBacks == backs && w < 25f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                yield return Shot(dir + "unity_chats_s_en_vont.png", false);
                yield return new WaitForSecondsRealtime(2.4f);
                hand = Screen.DebugCatHand;
                Check(hand.cats >= 1 && hand.plain >= 1 && Screen.DebugNews.StartsWith("Les chats sont partis"), "lot CHATS : la main redevient des cartes, sauf une (" + hand.cats + " chat, " + hand.plain + " cartes ; « " + Screen.DebugNews + " »)");
                yield return Shot(dir + "unity_chats_un_seul_reste.png");
            }
            restore();
        }

        /// <summary>Une case voisine devient un combat, et toute la table y entre.</summary>
        private bool IntoFight(F.ArcanaGame game)
        {
            F.MapCase pos = game.Grid.Pos;
            for (int d = 0; d < 4; d++)
            {
                F.MapCase next = game.Grid.At(pos.X + F.GrandMap.Dx[d], pos.Y + F.GrandMap.Dy[d]);
                if (next == null || next == game.Grid.Door) continue;
                next.Kind = next.Mask = F.CaseKind.Combat; next.Done = false; next.Rigged = false;
                foreach (int p in _c.Authority.Players) _c.SubmitAs(PlayerIntent.Flow(p, F.IntentKind.MapMove, d));
                return View(Seat).phase == "Combat";
            }
            return false;
        }
    }
}

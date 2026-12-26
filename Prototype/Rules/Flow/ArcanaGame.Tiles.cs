using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// <summary>
    /// Les vignettes d'un compte rendu (Loïc, 21 décembre, devant le résultat de la fête foraine : « tous les textes c'est tout collé, tout
    /// serré… rends ça beau… et plus concis aussi »). Un avis donne, à côté de ses lignes, une vignette par nouvelle : un dessin, un titre
    /// de quelques mots, une phrase courte. L'écran montre les vignettes (CombatScreen.Tiles.cs) ; les lignes restent pour le journal.
    /// </summary>
    public sealed partial class ArcanaGame
    {
        public const int TileBigMax = 34, TileTextMax = 64;
        private readonly List<TileV> _noticeTiles = new List<TileV>();
        /// Les vignettes gagnées pendant un événement (coffre, insigne), avec la ligne que chacune remplace.
        private readonly List<KeyValuePair<string, TileV>> _evTiles = new List<KeyValuePair<string, TileV>>();

        private void Tiles(params TileV[] tiles) { _noticeTiles.Clear(); _noticeTiles.AddRange(tiles.Where(t => t != null)); }

        // ---------------------------------------------------------------- un avis qui en suit un autre de trop près

        // Le possédé déplace la Porte, la Nuit tombe, le Gardien parle, un Atout attend derrière la Porte : cet avis-là arrivait dans le même instant que
        // le compte rendu d'avant et prenait sa place. Personne ne lisait ce que l'événement ou le coffre lui avait donné (vu le 26 décembre, une partie
        // sur cinq pour la Porte, presque toutes pour le coffre). L'avis d'avant reste dans la vue de ceux qui n'ont fait aucun geste depuis : une page
        // couvre tout l'écran, un geste dit donc qu'elle est refermée. L'écran les ouvre l'un après l'autre (CombatScreen.Flow.cs, NoticeNext).
        public const int NoticesKept = 3;
        private readonly List<NoticeV> _noticesBefore = new List<NoticeV>();
        private int[] _noticeRead = new int[0];   // par siège : le dernier avis qui était là quand il a fait un geste

        /// L'avis du moment, prêt à partir dans une vue.
        private NoticeV NoticeNow()
        {
            var n = new NoticeV { id = _noticeId, title = _noticeTitle, lines = new List<string>(_noticeLines), tiles = _noticeTiles.Select(t => t.Copy()).ToList(), sub = _noticeSub };
            NoticeV c = _noticeCard;
            if (c == null) return n;
            n.votes = new List<int>(c.votes); n.choices = new List<string>(c.choices); n.tally = new List<int>(c.tally);
            n.focus = c.focus; n.winner = c.winner; n.stamp = c.stamp; n.verdict = c.verdict; n.rest = new List<string>(c.rest);
            if (c.sub.Length > 0) n.sub = c.sub;
            n.gifts = c.gifts.Select(g => new GiftV { player = g.player, kind = g.kind, id = g.id, name = g.name, text = g.text }).ToList();
            return n;
        }

        private void KeepUnread()
        {
            if (_noticeId == 0) return;
            _noticesBefore.Add(NoticeNow());
            if (_noticesBefore.Count > NoticesKept) _noticesBefore.RemoveAt(0);
        }

        private void FillUnread(FlowView v, int seat)
        {
            if (seat >= 0 && seat < _noticeRead.Length) v.earlier.AddRange(_noticesBefore.Where(n => n.id > _noticeRead[seat]));
        }

        private TileV HeroTile(int player, string tag, string text, string badge = "") => new TileV { kind = "heros", player = player, tag = tag, big = NameOf(player), text = text, badge = badge };
        private static TileV PictureTile(string sprite, string tag, string big, string text) => new TileV { kind = "image", id = sprite, tag = tag, big = big, text = text };
        private static TileV RelicTile(Relic r, string tag, int player = -1) => new TileV { kind = "relique", id = r.Id, player = player, tag = tag, big = r.Name, text = r.Text };

        /// Une piste lue à toute la table : le combat en titre, le fait dessous. Sa phrase peut être longue, comme celle d'une relique : on l'a gagnée, il faut la lire en entier.
        private static TileV PisteTile(Fiche f, string tag, string sprite) => new TileV { kind = "piste", id = sprite, tag = tag, big = "Combat n° " + f.Answer, text = PisteFact(f.A, f.B) };

        private void EventTile(string line, TileV tile) { _evLines.Add(line); _evTiles.Add(new KeyValuePair<string, TileV>(line, tile)); }

        /// Dans le compte rendu d'un vote, ce que chacun a pris au coffre se montre en cadeaux, et ses lignes s'en vont.
        private void TilesToGifts(NoticeV card)
        {
            foreach (KeyValuePair<string, TileV> kv in _evTiles)
            {
                card.rest.Remove(kv.Key);
                card.gifts.Add(new GiftV { player = kv.Value.player, kind = kv.Value.kind == "relique" ? "relique" : "or", id = kv.Value.id, name = kv.Value.big, text = kv.Value.text });
            }
            // le désigné est déjà soulevé et nommé sur sa carte
            if (card.focus >= 0) card.rest.Remove(NameOf(card.focus) + " est désigné.");
        }

        private void FairTiles(int table)
        {
            var t = new List<TileV>();
            if (_fairChampion >= 0)
            {
                t.Add(HeroTile(_fairChampion, "Champion du festival", FairTotal(_fairChampion) + " points.", "foire_medaille_3"));
                t.Add(_fairChoice == 1
                    ? PictureTile("foire_anneau_diable", "Son prix", "L'anneau du Diable", "Pendant " + Fair.RingMoves + " déplacements, il choisira seul la route.")
                    : PictureTile("enveloppe_pieces_100", "Son prix", Fair.ChampionGold + " pièces", "Il laisse l'anneau au Diable."));
            }
            TileV lot = PictureTile("foire_lot_1", "Le Gros Lot", _fairJackpot ? "Gagné !" : "Resté accroché", _fairJackpot ? "Chacun reçoit une carte Légendaire." : "");
            lot.have = table; lot.goal = FairJackpotAt;
            t.Add(lot);
            Tiles(t.ToArray());
        }

        private void RevelationTiles(int was, int burst, Relic trophy, bool burnt)
        {
            Tiles(
                HeroTile(was, "Délivré", "Il revient avec son jeu du premier jour."),
                trophy == null ? null : RelicTile(trophy, "Pour chaque vainqueur"),
                EyesOn && burst >= 0 ? PictureTile("oeil_perdu", "Melchisedec", "Un œil en moins", "Il n'aura pas " + ArcanaRun.EyeNames[burst] + " au combat final.") : null,
                PictureTile("oeil_pret", "Mais…", "Il est encore là", "Melchisedec est entré dans l'un de vous."),
                burnt ? PictureTile("fiche_mention", "La Taupe", "Pistes brûlées", "Elles parlaient de l'ancien possédé.") : null);
        }

        private static readonly string[] BackroomSprites = { "porte_neon", "porte_entrouverte", "porte_sortie" };

        /// Une vignette par porte prise : qui était derrière, et ce qui l'attendait.
        private void BackroomTiles(EventOutcome o)
        {
            if (o?.Doors == null || _ev == null) return;
            for (int d = 0; d < _ev.Options.Count; d++)
            {
                List<int> who = Enumerable.Range(0, N).Where(i => i < o.Doors.Length && o.Doors[i] == d).ToList();
                if (who.Count == 0) continue;
                string names = who.Count == N ? "Tout le monde" : who.Count == 1 ? NameOf(who[0]) : string.Join(", ", who.Take(who.Count - 1).Select(NameOf)) + " et " + NameOf(who[who.Count - 1]);
                string text = who.Count == 1 ? "Perdu tout seul : « Déjà-vu » pendant " + Cat.Balance.BackroomsDejaVuFights + " combats."
                    : d == o.DryDoor ? "Ils se retrouvent. Les bouteilles sont vides."
                    : "Ils se retrouvent et boivent : " + Cat.Balance.BackroomsWaterPerHero * who.Count + " PV chacun.";
                TileV t = PictureTile(d < BackroomSprites.Length ? BackroomSprites[d] : "", _ev.Options[d].Label, names, text);
                _evTiles.Add(new KeyValuePair<string, TileV>("", t));
            }
        }

        /// Le Conclave, comme un vote : les voix au-dessus des cartes, l'élu soulevé et tamponné.
        private NoticeV ConclaveCard(int old, int chief)
        {
            var c = new NoticeV { focus = chief, stamp = "CHEF", verdict = chief != old ? "Fumée blanche : " + MidName(NameOf(chief)) + " remplace " + MidName(NameOf(old)) + "." : "Fumée blanche : " + MidName(NameOf(chief)) + " reste Chef." };
            for (int i = 0; i < N; i++) c.votes.Add(_gVotes[i]);
            return c;
        }
    }
}

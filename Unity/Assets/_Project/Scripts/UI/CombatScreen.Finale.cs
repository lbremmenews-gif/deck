using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Le dernier coup. Quand un combat finit, ses dernières lignes (la carte jouée, le coup, l'ange abattu) arrivent avec l'écran
    /// suivant (feuille de Victoire, fin de partie). L'écran posait aussitôt la feuille : ni le dernier coup ni la fin du dernier
    /// ange ne se voyaient, et un combat contre un seul ange (gardien, Porte, Melchisédech) ne montrait jamais de mort
    /// (demande de Loïc du 9 décembre : « il faut aussi une animation quand une carte meurt »).
    /// Désormais la scène du combat reste à l'écran le temps du dernier coup : le héros frappe, le chiffre éclate, l'ange finit en
    /// cendre (ou le dernier héros tombe), puis la feuille arrive ; le tas de cendre finit de s'effacer sous son voile.
    /// Secours : CombatScreen.FinalBlow = false (la feuille revient tout de suite, comme avant).
    ///
    /// 26 décembre, parties jouées comme un joueur : quand je tue le dernier ange pendant les coups des autres, ces coups tombaient en même
    /// temps que le dernier, sur des cartes déjà parties. Ce qui reste à montrer passe maintenant d'abord, en accéléré ; le dernier coup vient
    /// après, seul. Et rien ne s'ouvre par-dessus (WaitsForFinale) : « Un souvenir te revient » arrivait sous « GROS COUP ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        public static bool FinalBlow = true;
        /// <summary>Temps laissé à la fin d'un ange (la carte a fini de brûler), à la chute d'un héros, et plafond de l'attente.</summary>
        private const float FinaleShow = 1.25f, FinaleFall = 1.1f, FinaleImpact = 0.35f, FinaleMax = 4f;
        /// <summary>Au-delà de ce retard (secondes de coups encore à montrer), les coups d'avant passent d'abord, FinaleHurry fois plus vite.</summary>
        private const float FinaleLate = 0.6f, FinaleHurry = 4f;
        private float _finaleUntil = -10f, _finaleCalmUntil = -10f, _finaleHurryTo = -10f;
        private bool _lastWasCombat, _inFinale;

        /// <summary>Pour le test : derniers coups montrés, anges finis et héros tombés pendant ces derniers coups, durée de la dernière attente.</summary>
        public int DebugFinales, DebugFinaleDeaths, DebugFinaleFalls;
        public float DebugFinaleHold;
        public int DebugFinaleLines, DebugFinaleHurries;
        private const int FinaleCards = 1;
        public bool DebugFinaleHolding => Now < _finaleUntil;
        /// <summary>Pour le test : la phase de la vue affichée par cet écran (« Combat », « Reward »…, « Over »).</summary>
        public string DebugShownPhase => _v == null ? "" : _v.over ? "Over" : _v.phase;

        private static bool IsCombatLine(EventLine l) => l.kind == "CardPlayed" || l.kind == "Damaged" || l.kind == "FoeDied" || l.kind == "Downed";

        /// <summary>Ce rendu est-il la fin d'un combat qu'on regardait ? (la scène est encore celle du combat, et le lot porte ses derniers coups)</summary>
        private bool FinaleStarts(bool combat, bool scene, bool animate, IReadOnlyList<EventLine> newLines)
            => FinalBlow && Application.isPlaying && !combat && scene && animate && _lastWasCombat && newLines != null && newLines.Any(IsCombatLine);

        /// <summary>Joue les dernières lignes du combat sur la scène restée en place, et retient la feuille jusqu'à la fin du coup.</summary>
        private void PlayFinale(PlayerView v, IReadOnlyList<EventLine> lines)
        {
            _inFinale = true;
            try
            {
                float now = Now, busy = Mathf.Max(_animEnd, Mathf.Max(_lastHitAt, _strikesUntil));
                if (busy - now <= FinaleLate || busy - now > CatchUp) { ShowFinale(v, lines); return; }
                List<EventLine> kept = lines.ToList();
                _finaleHurryTo = busy; _finaleUntil = busy + FinaleMax; DebugFinaleHurries++;
                At(busy, () =>
                {
                    if (Now >= _finaleUntil) return; // la table est déjà passée à la suite
                    _inFinale = true;
                    try { ShowFinale(v, kept); } finally { _inFinale = false; }
                });
            }
            finally { _inFinale = false; }
        }

        /// <summary>À chaque image : l'horloge pressée tant que les coups d'avant passent, et ce qui attendait la fin du dernier coup.</summary>
        private void TickFinale()
        {
            float now = Now;
            if (now < _finaleHurryTo && now < _finaleUntil) Juice.Hurry(FinaleHurry);
            if (_afterFinale.Count > 0 && now >= _finaleUntil) OpenAfterFinale();
            if (_sheetWaits) SheetMayOpen();
        }

        private void OpenAfterFinale()
        {
            List<KeyValuePair<string, System.Action>> open = _afterFinale.ToList();
            _afterFinale.Clear();
            foreach (KeyValuePair<string, System.Action> a in open) a.Value();
        }

        private readonly List<KeyValuePair<string, System.Action>> _afterFinale = new List<KeyValuePair<string, System.Action>>();
        /// <summary>Une page qui s'ouvrirait sur le dernier coup (souvenir interdit, trophée, compte rendu) : vrai si elle doit attendre ; elle s'ouvrira alors toute seule.</summary>
        private bool WaitsForFinale(string page, System.Action open)
        {
            if (Now >= _finaleUntil) return false;
            _afterFinale.RemoveAll(a => a.Key == page);
            _afterFinale.Add(new KeyValuePair<string, System.Action>(page, open));
            return true;
        }

        private void ShowFinale(PlayerView v, IReadOnlyList<EventLine> lines)
        {
            float now = Now;
            // Défaite : le dernier héros tombe. La vue n'a plus de combat pour le dire ; la ligne « Downed » suffit.
            var down = new List<UnitW>();
            foreach (EventLine l in lines)
                if (l.kind == "Downed" && _unitsById.TryGetValue(l.targetId, out UnitW h) && h.hero && !h.fallen)
                { h.fallen = true; h.fallStart = now; DebugHeroFalls++; DebugLastFallAt = now; down.Add(h); }
            int falls = down.Count;
            // Les coups d'abord, tant que les anges sont encore là pour les recevoir (planche du coup, chiffre, recul).
            // Seulement le bout du lot : la dernière carte jouée et ce qui suit. Un lot long (robots rapides, retour sur un siège)
            // retenait sinon la feuille jusqu'au plafond (mesuré : 4 s à chaque fois) ; la file d'avant repart de maintenant.
            if (Mathf.Max(_animEnd, Mathf.Max(_lastHitAt, _strikesUntil)) - now > 1f) { _animEnd = now; _lastHitAt = now; _strikesUntil = now; }
            int from = 0, cards = 0;
            for (int i = lines.Count - 1; i >= 0; i--)
                if (lines[i].kind == "CardPlayed" && ++cards == FinaleCards) { from = i; break; }
            var tail = new List<EventLine>();
            for (int i = from; i < lines.Count; i++) tail.Add(lines[i]);
            DebugFinaleLines = tail.Count;
            Animate(tail);
            foreach (UnitW h in down) EmptyAtLastHit(h); // le dernier héros restait couché avec « 3 / 70 » sous sa carte
            // Puis les anges abattus par ces lignes ; en Victoire, tous ceux qui restent.
            bool won = v != null && !v.over;
            var dead = new HashSet<int>();
            foreach (EventLine l in lines) if (l.kind == "FoeDied") { dead.Add(l.targetId); dead.Add(l.sourceId); }
            var fallen = new List<UnitW>();
            foreach (UnitW uw in _unitsById.Values.ToList())
            {
                if (!uw.monster || !(won || dead.Contains(uw.id))) continue;
                _unitsById.Remove(uw.id);
                EmptyAtLastHit(uw); // sa vie se vide au dernier coup
                uw.dyingStart = Mathf.Max(now, _lastHitAt) + DeathDelay;
                uw.dyingPending = true;
                _dying.Add(uw);
                fallen.Add(uw);
            }
            FinalizeDying();
            float lastHit = Mathf.Max(now, _lastHitAt);
            float end = lastHit + FinaleImpact;
            foreach (UnitW uw in fallen) end = Mathf.Max(end, uw.dyingStart + FinaleShow);
            if (falls > 0) end = Mathf.Max(end, lastHit + FinaleFall);
            _finaleUntil = Mathf.Min(end, now + FinaleMax);
            DebugFinales++; DebugFinaleDeaths += fallen.Count; DebugFinaleFalls += falls; DebugFinaleHold = _finaleUntil - now;
            float until = _finaleUntil;
            At(until + 0.02f, () => { if (Mathf.Abs(until - _finaleUntil) < 0.001f) FinaleDone(); });
        }

        /// <summary>Le dernier coup est joué : la feuille de Victoire (ou de fin de partie) se pose.</summary>
        private void FinaleDone()
        {
            _finaleUntil = -10f;
            _finaleCalmUntil = Now + 6f; // un effet du combat encore en route ne secoue pas la feuille
            Juice.ClearStamps(); // ni mot ni tampon du combat sur la feuille de Victoire
            Juice.StampsOn = false; // ni un tampon parti plus tard (« CARNAGE » sur « VICTOIRE », revue 46) ; le prochain combat les rouvre
            if (_v != null) Redraw();
        }

        /// <summary>Tant que le dernier coup se joue, la feuille de Victoire ou de fin n'est pas posée (FinaleDone la redessine).</summary>
        private bool FinaleHolds(PlayerView v)
        {
            if (Now >= _finaleUntil) return SheetWaits(v);
            bool endScreen = v != null && v.hasFlow && v.flow != null && (v.over || v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Reward);
            if (!endScreen) { _finaleUntil = -10f; return false; }
            return true;
        }

        /// <summary>Ce qu'on vient de gagner se lit d'abord, sur la table redevenue calme : un souvenir (refermé par CloseMemory), puis une fiole neuve
        /// (quand elle file dans sa poche). Après une Révélation : le trophée, sa page à lire, la cinématique du nouvel hôte. La feuille de Victoire
        /// s'ouvre ensuite : tout s'ouvrait ensemble, et ses comptes comme la piste de la Taupe se jouaient derrière, cachés. Une feuille déjà
        /// ouverte ne se referme jamais.</summary>
        private bool SheetWaits(PlayerView v)
        {
            bool closed = v != null && !v.over && v.hasFlow && v.flow != null && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Reward && !_rewardSeen;
            _sheetWaits = closed && (_memoryPending.ContainsKey(v.playerId) || FioleToShow || TrophyOpen || PageOpen || HostWaits);
            return _sheetWaits;
        }

        /// <summary>Ce qui passait avant la feuille de Victoire est rangé : elle s'ouvre, si rien d'autre n'attend.</summary>
        private void SheetMayOpen() { if (_sheetWaits && _v != null && !SheetWaits(_v)) Redraw(); }

        /// <summary>Tests : la feuille tout de suite, sans attendre la fin du dernier coup.</summary>
        public void DebugSkipFinale() { if (Now < _finaleUntil) FinaleDone(); }
    }
}

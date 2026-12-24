using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// « L'enveloppe » du Carole Hotel (idée proposée à Loïc le 13 décembre 2026 au soir ; sa réponse : « aller met ça »).
    ///
    ///   À chaque passage à l'hôtel, chaque joueur peut glisser UNE enveloppe sous la porte d'un autre : 25, 50 ou 100 pièces (EnvelopeAmounts).
    ///   Les pièces arrivent tout de suite ; celui qui la reçoit l'apprend à l'oreille, sans nom. Loïc, 19 décembre : « je veux que l'argent
    ///   qu'on puisse se donner au Carole Hotel soit donné immédiatement » : c'était déjà la règle, les textes le disent maintenant en clair
    ///   (plus de « cette nuit »), et l'écran de celui qui reçoit le montre aussitôt.
    ///   En revenant sur la carte, toute la table lit qui a reçu combien, jamais qui l'a glissée (l'avis « Les enveloppes »).
    ///   Pourquoi ? Aider un ami à payer Napoléon ou le Diable, acheter une voix au Conclave… ou, pour le possédé, couvrir d'or un innocent pour
    ///   qu'on le croie payé par Melchisédech.
    ///   Seulement sur la grande carte, à trois joueurs au moins (à deux, on saurait qui l'a glissée). Pas avant le combat final.
    ///
    /// Robots : ils n'en glissent jamais (une affaire de bluff, à jouer entre humains).
    public sealed partial class ArcanaGame
    {
        /// Les sommes qu'on peut glisser (IntentKind.Envelope, b = l'index).
        public static readonly int[] EnvelopeAmounts = { 25, 50, 100 };

        /// Pour le Sim et les tests : enveloppes glissées, et pièces passées de main en main.
        public int Envelopes, EnvelopeGold;

        private bool[] _envSent = new bool[0];
        private int[] _envTo = new int[0], _envAmount = new int[0], _envGot = new int[0];
        private bool _gEnvNews;

        /// L'enveloppe est-elle ouverte à ce passage ?
        public bool EnvelopeHere => GridOn && Grid != null && Grid.K.Envelope && Phase == FlowPhase.Hotel && N >= 3 && !_gInFinal;

        /// À chaque arrivée au Carole Hotel : une enveloppe pour chacun.
        private void EnvelopeVisit()
        {
            _envSent = new bool[N];
            _envTo = Enumerable.Repeat(-1, N).ToArray();
            _envAmount = new int[N];
            _envGot = new int[N];
            _gEnvNews = false;
        }

        private bool EnvelopeIntent(FlowIntent it)
        {
            int p = it.player, to = it.a, k = it.b;
            if (it.Kind != IntentKind.Envelope || !EnvelopeHere || _envSent.Length != N) return false;
            if (to < 0 || to >= N || to == p || k < 0 || k >= EnvelopeAmounts.Length || _envSent[p] || _hotelReady[p]) return false;
            int amount = EnvelopeAmounts[k];
            HeroLoadout me = Run.Party[p];
            if (me.Gold < amount) return false;
            me.Gold -= amount;
            Run.Party[to].Gold += amount;
            _envSent[p] = true; _envTo[p] = to; _envAmount[p] = amount; _envGot[to] += amount;
            _gEnvNews = true;
            Envelopes++; EnvelopeGold += amount;
            Say("enveloppe", "Ton enveloppe glisse sous la porte " + (141 + to) + ", chez " + NameOf(to) + " : " + amount + " pièces, déjà dans sa bourse. Personne ne saura de qui.", 1, p, "enveloppe_glissee");
            Say("enveloppe", "Une enveloppe vient de glisser sous ta porte : +" + amount + " pièces dans ta bourse, sans nom.", 1, to, "enveloppe_recue");
            return true;
        }

        /// En revenant sur la carte (GridResume) : qui a reçu combien, jamais qui l'a glissée. Vrai si l'avis est ouvert.
        private bool EnvelopeNews()
        {
            if (!_gEnvNews) return false;
            _gEnvNews = false;
            var lines = new List<string> { "Au Carole Hotel, des enveloppes ont glissé sous les portes. Les pièces sont arrivées aussitôt." };
            for (int i = 0; i < _envGot.Length && i < N; i++)
                if (_envGot[i] > 0) lines.Add(NameOf(i) + " a reçu " + _envGot[i] + " pièces.");
            lines.Add("Personne ne sait qui les a glissées. Un cadeau, un pot-de-vin, ou un piège : à vous de voir.");
            Info("Les enveloppes", lines, "enveloppes");
            return true;
        }

        private void FillEnvelope(FlowView v, int seat)
        {
            EnvelopeV e = v.hotel.envelope;
            e.open = EnvelopeHere && _envSent.Length == N;
            if (!e.open) return;
            e.amounts = EnvelopeAmounts.ToList();
            e.sent = _envSent[seat];
            e.sentTo = _envTo[seat];
            e.sentAmount = _envAmount[seat];
            e.received = _envGot[seat];
            e.canSend = !e.sent && !_hotelReady[seat] && Run.Party[seat].Gold >= EnvelopeAmounts[0];
        }
    }

    /// L'enveloppe vue d'un joueur (dans HotelV).
    [Serializable]
    public sealed class EnvelopeV
    {
        public bool open;                          // on peut glisser des enveloppes à ce passage
        public List<int> amounts = new List<int>(); // les sommes possibles (IntentKind.Envelope, b = l'index)
        public bool canSend;                       // j'ai encore mon enveloppe et de quoi la remplir (au moins la plus petite somme)
        public bool sent;                          // j'ai glissé la mienne à ce passage
        public int sentTo = -1, sentAmount;        // à qui, combien (moi seul le vois)
        public int received;                       // ce que j'ai reçu à ce passage, sans savoir de qui
    }
}

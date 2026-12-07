using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La table à plusieurs, sur l'écran du choix des héros : en haut à gauche le code de la table et les joueurs,
    /// les vignettes prises par un autre sont grisées, la languette « prêt » dit qu'on est prêt.
    /// La partie part quand tout le monde est prêt ; les sièges vides sont tenus par des robots.
    /// </summary>
    public sealed partial class TitleMenu
    {
        public sealed class TableSeatInfo
        {
            public string label = "";
            public string cls = "";
            public bool ready;
            public bool me;
        }

        public event Action<string> TablePick;
        public event Action<bool> TableReady;
        public event Action TableLeave;

        private List<TableSeatInfo> _tableSeats;
        private string _tableCode = "", _tableStatus = "", _tableSig = "";

        public bool TableMode => _tableSeats != null;
        private bool MeReady => _tableSeats != null && _tableSeats.Any(s => s.me && s.ready);
        private TableSeatInfo TakenBy(string cls) => _tableSeats?.FirstOrDefault(s => !s.me && s.cls == cls);

        /// <summary>Affiche (ou met à jour) la table : appelé à chaque changement du salon.</summary>
        public void ShowTable(string code, List<TableSeatInfo> seats, string status)
        {
            var sb = new System.Text.StringBuilder(code).Append('|').Append(status).Append('|');
            foreach (TableSeatInfo s in seats) sb.Append(s.label).Append(s.cls).Append(s.ready).Append(s.me).Append(';');
            string sig = sb.ToString();
            bool first = _tableSeats == null || _current != Page.Hero;
            _tableSeats = seats;
            _tableCode = code ?? "";
            _tableStatus = status ?? "";
            TableSeatInfo me = seats.FirstOrDefault(s => s.me);
            if (me != null && !string.IsNullOrEmpty(me.cls)) { _cls = me.cls; _picked = true; }
            else if (first) { _picked = false; _cls = Classes.FirstOrDefault(c => TakenBy(c) == null) ?? _cls; }
            if (first) _shownCls = _cls;
            if (!first && sig == _tableSig) return;
            _tableSig = sig;
            SetVisible(true);
            Show(Page.Hero);
        }

        /// <summary>Quitte le mode table (retour au menu ordinaire).</summary>
        public void EndTable()
        {
            _tableSeats = null;
            _tableSig = "";
            _picked = false;
            if (_page != null) Show(Page.Title);
        }

        private void DrawTableInfo()
        {
            Image paper = Img(_page, "panneau_chemin", "Table");
            PlaceTL(paper.rectTransform, 30, 24, 420, 92 + 44 * Mathf.Max(1, _tableSeats.Count) + 16);
            if (paper.sprite == null) paper.color = UiKit.Cream;
            TextMeshProUGUI k = Txt(_page, "TABLE", 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(k.rectTransform, 58, 40, 120, 30);
            TextMeshProUGUI code = Txt(_page, string.IsNullOrEmpty(_tableCode) ? "…" : _tableCode, 40, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 8);
            PlaceTL(code.rectTransform, 150, 30, 290, 56);
            for (int i = 0; i < _tableSeats.Count; i++)
            {
                TableSeatInfo s = _tableSeats[i];
                float y = 112f + i * 44f;
                Image sign = Img(_page, string.IsNullOrEmpty(s.cls) ? "pastille_attente" : "signe_" + s.cls, "Écusson");
                Place(sign.rectTransform, 76, y, 36, 36);
                string who = s.label + (s.me ? " (toi)" : "");
                TextMeshProUGUI n = Txt(_page, who, 21, UiKit.Ink, s.me, TextAlignmentOptions.MidlineLeft);
                PlaceTL(n.rectTransform, 104, y - 15, 210, 30);
                TextMeshProUGUI st = Txt(_page, s.ready ? "prêt" : string.IsNullOrEmpty(s.cls) ? "choisit…" : "réfléchit", 18, s.ready ? UiKit.Green : UiKit.Muted, s.ready, TextAlignmentOptions.MidlineRight);
                PlaceTL(st.rectTransform, 310, y - 14, 120, 28);
            }
            if (!string.IsNullOrEmpty(_tableStatus))
            {
                TextMeshProUGUI m = Txt(_page, _tableStatus, 19, UiKit.Red, false, TextAlignmentOptions.TopLeft);
                PlaceTL(m.rectTransform, 40, 112f + _tableSeats.Count * 44f + 24f, 520, 60);
                m.textWrappingMode = TextWrappingModes.Normal;
            }
        }
    }
}

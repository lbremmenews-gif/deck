using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
            public bool away;   // la table a rouvert après une partie : lui est encore à l'écran de fin
        }

        public event Action<string> TablePick;
        public event Action<bool> TableReady;
        public event Action TableLeave;
        /// <summary>Le joueur a écrit son nom (14 caractères au plus) : à envoyer à la table.</summary>
        public event Action<string> TableName;
        /// <summary>
        /// Steam (21 décembre) : la rangée « INVITER » / « PUBLIQUE » sous le nom, à la table. Null : pas de Steam, pas de rangée.
        /// Sinon : "invite" (un invité : seulement INVITER), "amis" (l'hôte, table entre amis), "public" (l'hôte, table publique).
        /// </summary>
        public static Func<string> SteamRow;
        public event Action TableInvite, TablePublicToggle;
        private TMP_InputField _nameField;
        public TMP_InputField DebugNameField => _nameField;
        /// <summary>
        /// La case du nom vit HORS de la page. La page du choix des héros se redessine au moindre survol d'une vignette et à chaque
        /// nouvelle du salon : refaite avec elle, la case perdait son curseur, se retrouvait toute sélectionnée, et la lettre suivante
        /// effaçait le nom (Loïc, 11 décembre : « son comportement est bizarre »). Ici elle garde texte, curseur et sélection.
        /// </summary>
        private RectTransform _nameHolder;
        private string _nameSent;
        private float _nameBusyAt = -9f;
        /// <summary>Vrai tant qu'on écrit son nom (et un court instant après) : les raccourcis du choix du héros (flèches, Entrée, Échap) se taisent.</summary>
        public bool NameTyping => _nameField != null && (_nameField.isFocused || Time.unscaledTime - _nameBusyAt < 0.2f);

        private List<TableSeatInfo> _tableSeats;
        private string _tableCode = "", _tableStatus = "", _tableSig = "";

        public bool TableMode => _tableSeats != null;
        private bool MeReady => _tableSeats != null && _tableSeats.Any(s => s.me && s.ready);
        private TableSeatInfo TakenBy(string cls) => _tableSeats?.FirstOrDefault(s => !s.me && s.cls == cls);

        /// <summary>Affiche (ou met à jour) la table : appelé à chaque changement du salon.</summary>
        public void ShowTable(string code, List<TableSeatInfo> seats, string status)
        {
            var sb = new System.Text.StringBuilder(code).Append('|').Append(status).Append('|').Append(SteamRow != null ? SteamRow() : "").Append('|');
            foreach (TableSeatInfo s in seats) sb.Append(s.label).Append(s.cls).Append(s.ready).Append(s.me).Append(s.away).Append(';');
            string sig = sb.ToString();
            bool first = _tableSeats == null || _current != Page.Hero;
            _tableSeats = seats;
            _tableCode = code ?? "";
            _tableStatus = status ?? "";
            TableSeatInfo me = seats.FirstOrDefault(s => s.me);
            if (me != null && !string.IsNullOrEmpty(me.cls)) { _cls = me.cls; _picked = true; }
            else if (first) { _picked = false; if (TakenBy(_cls) != null || !Profile.Open(_cls)) _cls = Classes.FirstOrDefault(c => TakenBy(c) == null && Profile.Open(c)) ?? _cls; }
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
            if (_nameField != null) _nameField.onEndEdit.RemoveAllListeners(); // la table n'est plus là : rien à lui envoyer
            if (_nameHolder != null) Destroy(_nameHolder.gameObject);
            _nameHolder = null; _nameField = null; _nameSent = null;
            if (_page != null) Show(Page.Title);
        }

        /// <summary>« Ton nom » : un champ sur la feuille de la table, rempli avec le nom gardé sur cette machine. Fait une fois, puis seulement replacé.</summary>
        private void NameField(TextMeshProUGUI like, float y)
        {
            TextMeshProUGUI lab = Txt(_page, "Ton nom", 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 2);
            PlaceTL(lab.rectTransform, 58, y + 4f, 100, 30);
            if (_nameField == null) BuildNameField(like);
            PlaceTL((RectTransform)_nameField.transform, 160, y, 260, 40);
        }

        private void BuildNameField(TextMeshProUGUI like)
        {
            string draft = PlayerPrefs.GetString("nom_joueur", "");
            if (string.IsNullOrEmpty(draft)) draft = SteamService.PersonaName; // le nom Steam, tant que le joueur ne s'en est pas donné un
            if (draft.Length > 14) draft = draft.Substring(0, 14);
            _nameHolder = UiKit.Rect("Case du nom", _stage); Stretch(_nameHolder); // après la page : dessinée par-dessus sa feuille
            GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.name = "Ton nom";
            go.transform.SetParent(_nameHolder, false);
            Image bg = go.GetComponent<Image>(); bg.sprite = null;
            // 20 décembre (polir) : une ligne d'écriture sur la feuille plutôt qu'une boîte blanche cernée : papier à peine plus clair,
            // un trait d'encre dessous (le champ garde son fond pour recevoir les clics)
            bg.color = new Color(1f, 0.98f, 0.92f, 0.35f);
            Image rule = new GameObject("Ligne d'écriture", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            rule.transform.SetParent(go.transform, false); rule.raycastTarget = false; rule.color = UiKit.Ink;
            RectTransform rr = rule.rectTransform; rr.anchorMin = new Vector2(0f, 0f); rr.anchorMax = new Vector2(1f, 0f); rr.pivot = new Vector2(0.5f, 0f);
            rr.offsetMin = new Vector2(0f, 0f); rr.offsetMax = new Vector2(0f, 2.5f);
            TMP_InputField f = go.GetComponent<TMP_InputField>();
            _nameField = f;
            f.characterLimit = 14;
            f.lineType = TMP_InputField.LineType.SingleLine;
            f.richText = false;                 // « <b> » tapé reste du texte
            f.onFocusSelectAll = false;         // un clic pose le curseur là où l'on clique, comme partout
            f.restoreOriginalTextOnEscape = true;
            f.navigation = new Navigation { mode = Navigation.Mode.None }; // les flèches restent dans le texte
            f.caretWidth = 2; f.customCaretColor = true; f.caretColor = UiKit.Ink;
            f.selectionColor = new Color(0.86f, 0.66f, 0.2f, 0.5f);
            // la zone du texte prend presque toute la hauteur de la case : une ligne de 22 ne tient pas dans les 27 px d'origine (le texte sautait)
            if (f.textViewport != null) { f.textViewport.offsetMin = new Vector2(10f, 2f); f.textViewport.offsetMax = new Vector2(-10f, -2f); }
            TMP_FontAsset font = like.font;
            f.textComponent.font = font;
            f.textComponent.fontSize = 22;
            f.textComponent.color = UiKit.Ink;
            f.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            f.textComponent.textWrappingMode = TextWrappingModes.NoWrap;
            if (f.placeholder is TextMeshProUGUI ph) { ph.text = Deck.Rules.Loc.T("écris ton nom"); ph.font = font; ph.fontSize = 20; ph.fontStyle = FontStyles.Italic; ph.color = UiKit.Muted; ph.alignment = TextAlignmentOptions.MidlineLeft; ph.textWrappingMode = TextWrappingModes.NoWrap; }
            // on n'écrit que ce que la police sait dessiner (sinon un carré vide), et pas de balise
            f.onValidateInput = (text, index, ch) => ch == '<' || ch == '>' || char.IsControl(ch) || (font != null && !font.HasCharacter(ch, true, true)) ? '\0' : ch;
            f.SetTextWithoutNotify(draft);
            _nameSent = draft.Trim();
            f.onSelect.AddListener(_ => _nameBusyAt = Time.unscaledTime);
            f.onDeselect.AddListener(_ => _nameBusyAt = Time.unscaledTime);
            f.onValueChanged.AddListener(_ => _nameBusyAt = Time.unscaledTime);
            f.onSubmit.AddListener(_ => _nameBusyAt = Time.unscaledTime);
            f.onEndEdit.AddListener(t => { _nameBusyAt = Time.unscaledTime; SendName(t); });
            // TextMeshPro fabrique le curseur quand le champ s'allume (OnEnable), s'il connaît déjà son texte. Fait ici, en cours de partie,
            // le champ s'est allumé avant (CreateInputField) : pas de curseur du tout. On l'éteint et on le rallume, une fois prêt.
            f.enabled = false; f.enabled = true;
            if (f.textViewport != null) { f.textViewport.offsetMin = new Vector2(10f, 2f); f.textViewport.offsetMax = new Vector2(-10f, -2f); } // le rallumage les remet à zéro
        }

        /// <summary>Envoie le nom à la table, une seule fois par nom (Entrée, clic ailleurs, ou « prêt »).</summary>
        private void SendName(string t)
        {
            string n = (t ?? "").Trim();
            if (n == _nameSent) return;
            _nameSent = n;
            TableName?.Invoke(n);
        }

        /// <summary>Le nom en cours d'écriture part avant « prêt » : la partie ne démarre pas avec l'ancien.</summary>
        private void FlushName() { if (_nameField != null) SendName(_nameField.text); }

        /// <summary>La page vient d'être redessinée : la case du nom ne se montre qu'à la table, sur le choix des héros.</summary>
        private void SyncNameHolder(Page p)
        {
            if (_nameHolder == null) return;
            bool want = p == Page.Hero && _tableSeats != null;
            if (_nameHolder.gameObject.activeSelf != want) _nameHolder.gameObject.SetActive(want);
        }

        /// <summary>Pour le test : écrire un nom dans le champ, comme au clavier puis Entrée.</summary>
        public void DebugTypeName(string n) { if (_nameField != null) { _nameField.text = n; _nameField.onEndEdit.Invoke(n); } }
        /// <summary>Pour la capture : le nom en cours d'écriture (case active, curseur au bout), sans le valider. Rend le nom d'avant.</summary>
        public string DebugTypingName(string n)
        {
            if (_nameField == null) return null;
            string before = _nameField.text;
            _nameField.ActivateInputField();
            _nameField.SetTextWithoutNotify(n);
            _nameField.caretPosition = n.Length;
            _nameField.caretBlinkRate = 0f;   // le curseur reste allumé pour la capture (revue25 : pris dans sa phase éteinte)
            return before;
        }
        public void DebugStopTyping(string restore) { if (_nameField == null) return; _nameField.caretBlinkRate = 0.85f; _nameField.SetTextWithoutNotify(restore ?? ""); _nameField.DeactivateInputField(); }

        private void DrawTableInfo()
        {
            // 20 décembre (polir) : le billet de papier dessiné (neuf tranches) plutôt que l'ancien panneau
            bool billet = _art != null && _art.Ui("billet_papier") != null;
            Image paper = Img(_page, billet ? "billet_papier" : "panneau_chemin", "Table");
            string steamRow = SteamRow != null ? SteamRow() : null;
            float ph = 92 + 44 * Mathf.Max(1, _tableSeats.Count) + 16 + 78 + (steamRow != null ? 50 : 0);
            if (billet) { paper.type = Image.Type.Sliced; PlaceTL(paper.rectTransform, 22, 16, 436, ph + 18); }
            else PlaceTL(paper.rectTransform, 30, 24, 420, ph);
            if (paper.sprite == null) paper.color = UiKit.Cream;
            TextMeshProUGUI k = Txt(_page, "TABLE", 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(k.rectTransform, 58, 40, 120, 30);
            TextMeshProUGUI code = Txt(_page, string.IsNullOrEmpty(_tableCode) ? "…" : _tableCode, 40, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 6);
            PlaceTL(code.rectTransform, 146, 30, 174, 56); // finit à x 320 : 18 px d'air avant COPIER (le T le touchait, revue PC 20)
            code.enableAutoSizing = true; code.fontSizeMin = 22; code.fontSizeMax = 38;
            // Le code se copie d'un clic, pour le coller dans un message aux amis (retour des bêta-testeurs du 9 déc.).
            if (!string.IsNullOrEmpty(_tableCode))
            {
                Image copy = Img(_page, "bouton_creme", "Copier le code");
                PlaceTL(copy.rectTransform, 338, 38, 88, 40); // dans le cadre (son bord droit, trait compris, est à x 436)
                if (copy.sprite == null) copy.color = UiKit.Cream;
                TextMeshProUGUI ct = Txt(copy.transform, "COPIER", 15, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
                Stretch(ct.rectTransform); ct.margin = new Vector4(4, 0, 4, 4);
                string toCopy = _tableCode;
                Clickable(copy, () => { GUIUtility.systemCopyBuffer = toCopy; Sfx.Play("clic"); if (ct != null) ct.text = "COPIÉ"; });
            }
            for (int i = 0; i < _tableSeats.Count; i++)
            {
                TableSeatInfo s = _tableSeats[i];
                float y = 112f + i * 44f;
                Image sign = Img(_page, string.IsNullOrEmpty(s.cls) ? "pastille_attente" : "signe_" + s.cls, "Écusson");
                Place(sign.rectTransform, 76, y, 36, 36);
                string who = s.label + (s.me ? " (toi)" : "");
                TextMeshProUGUI n = Txt(_page, who, 21, UiKit.Ink, s.me, TextAlignmentOptions.MidlineLeft);
                PlaceTL(n.rectTransform, 104, y - 15, 196, 30);
                TextMeshProUGUI st = Txt(_page, s.away ? "lit la fin…" : s.ready ? "prêt" : string.IsNullOrEmpty(s.cls) ? "choisit…" : "réfléchit", 18, s.ready ? UiKit.Green : UiKit.Muted, s.ready, TextAlignmentOptions.MidlineRight);
                PlaceTL(st.rectTransform, 296, y - 14, 118, 28);
                n.enableAutoSizing = true; n.fontSizeMin = 13; n.fontSizeMax = 21;
            }
            NameField(k, 112f + _tableSeats.Count * 44f + 6f);
            float statusY = 112f + _tableSeats.Count * 44f + 102f;
            if (steamRow != null)
            {
                // Steam : inviter un ami (fenêtre de Steam, ou la liste du jeu) ; l'hôte ouvre sa table au public ou la garde aux amis
                float ry = 112f + _tableSeats.Count * 44f + 56f;
                bool host = steamRow != "invite";
                Image inv = Img(_page, "bouton_creme", "Inviter (Steam)");
                PlaceTL(inv.rectTransform, 58, ry, host ? 176 : 368, 40);
                if (inv.sprite == null) inv.color = UiKit.Cream;
                TextMeshProUGUI it = Txt(inv.transform, "INVITER UN AMI", 15, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
                Stretch(it.rectTransform); it.margin = new Vector4(4, 0, 4, 4);
                Clickable(inv, () => { Sfx.Play("clic"); TableInvite?.Invoke(); });
                if (host)
                {
                    bool pub = steamRow == "public";
                    Image tog = Img(_page, pub ? "bouton_jaune" : "bouton_creme", "Table publique (Steam)");
                    PlaceTL(tog.rectTransform, 246, ry, 180, 40);
                    if (tog.sprite == null) tog.color = UiKit.Cream;
                    TextMeshProUGUI tt = Txt(tog.transform, pub ? "TABLE PUBLIQUE" : "ENTRE AMIS", 15, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
                    Stretch(tt.rectTransform); tt.margin = new Vector4(4, 0, 4, 4);
                    Clickable(tog, () => { Sfx.Play("clic"); TablePublicToggle?.Invoke(); });
                }
                statusY += 50f;
            }
            if (!string.IsNullOrEmpty(_tableStatus))
            {
                TextMeshProUGUI m = Txt(_page, _tableStatus, 19, UiKit.Red, false, TextAlignmentOptions.TopLeft);
                PlaceTL(m.rectTransform, 40, statusY, 410, 90); // à gauche de la fiche (x 466)
                m.textWrappingMode = TextWrappingModes.Normal;
            }
        }
    

        // ------------------------------------------------------------------ essai de la case du nom (« -deck-nom-test dossier »)
        // Sans réseau : la table est montrée à la main. Les touches sont données à la case comme Windows les lui donne
        // (le clavier virtuel de l'Input System ne l'atteint pas) ; celles du menu passent par l'Input System, comme en jeu.

        public static string NameTestDirFromArgs()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-nom-test") return a[i + 1];
            return null;
        }

        private int _nameOk, _nameKo;
        private void NameCheck(bool ok, string what) { if (ok) _nameOk++; else _nameKo++; Debug.Log("[NOM] " + (ok ? "OK    " : "ÉCHEC ") + what); }

        private static Event KeyEv(KeyCode k, char c = '\0', EventModifiers m = EventModifiers.None) => new Event { type = EventType.KeyDown, keyCode = k, character = c, modifiers = m };

        private IEnumerator NameKey(KeyCode k, char c = '\0', EventModifiers m = EventModifiers.None)
        {
            if (_nameField != null) { _nameField.ProcessEvent(KeyEv(k, c, m)); _nameField.ForceLabelUpdate(); }
            yield return null;
        }

        private IEnumerator NameWrite(string s) { foreach (char c in s) yield return NameKey(KeyCode.None, c); }

        /// <summary>Ctrl+V avec ce texte ; le presse-papiers de la machine est remis comme il était aussitôt.</summary>
        private void NamePaste(string s)
        {
            string keep = GUIUtility.systemCopyBuffer;
            try { GUIUtility.systemCopyBuffer = s; _nameField.ProcessEvent(KeyEv(KeyCode.V, '\0', EventModifiers.Control)); _nameField.ForceLabelUpdate(); }
            finally { GUIUtility.systemCopyBuffer = keep ?? ""; }
        }

        private static IEnumerator MenuKey(UnityEngine.InputSystem.Key key)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
            yield return null; yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            yield return null; yield return null;
        }

        private IEnumerator NameFocus()
        {
            if (_nameField != null && !_nameField.isFocused) _nameField.ActivateInputField();
            yield return null; yield return null; yield return null;
        }

        public IEnumerator NameFieldTest(string dir)
        {
            Directory.CreateDirectory(dir);
            yield return new WaitForSecondsRealtime(1.2f);
            var log = new List<string>();
            Action<string> onName = n => log.Add("nom:" + n);
            Action<bool> onReady = r => log.Add("pret");
            Action<string> onPick = c => log.Add("heros:" + c);
            Action onLeave = () => log.Add("quitte");
            TableName += onName; TableReady += onReady; TablePick += onPick; TableLeave += onLeave;
            _simPointer = new Vector2(-999, -999);
            var seats = new List<TableSeatInfo> { new TableSeatInfo { label = "Joueur 1 (hôte)", me = true }, new TableSeatInfo { label = "Joueur 2" } };
            ShowTable("TEST42", seats, "");
            yield return new WaitForSecondsRealtime(0.5f);
            TMP_InputField f = _nameField;
            NameCheck(f != null && f.transform.parent != _page && f.gameObject.activeInHierarchy, "la case du nom est là, hors de la page qui se redessine");
            if (f == null) { Debug.Log("[NOM] bilan : arrêt, pas de case"); Application.Quit(1); yield break; }
            var frt = (RectTransform)f.transform;
            _nameSent = "(essai)"; // le nom gardé sur cette machine n'est ni lu ni changé par l'essai
            f.SetTextWithoutNotify("");
            yield return null;
            yield return Shot(Path.Combine(dir, "nom_1_vide.png"));

            // --- écrire, puis la page se redessine sous la case
            yield return NameFocus();
            NameCheck(f.isFocused && NameTyping, "la case devient active");
            yield return NameWrite("Loic");
            NameCheck(f.text == "Loic" && f.stringPosition == 4, "« Loic » tapé lettre à lettre (texte « " + f.text + " », curseur " + f.stringPosition + ")");
            string before = _shownCls;
            var th = _thumbs.FirstOrDefault(t => t.cls != _shownCls && Profile.Open(t.cls));
            if (th.rt != null) _simPointer = new Vector2(th.rt.anchoredPosition.x, -th.rt.anchoredPosition.y);
            yield return null; yield return null; yield return null;
            NameCheck(_shownCls != before, "la page s'est redessinée (survol d'une vignette : " + before + " puis " + _shownCls + ")");
            NameCheck(_nameField == f && f != null && f.isFocused && f.text == "Loic" && f.stringPosition == 4 && f.selectionAnchorPosition == f.selectionFocusPosition,
                "après le redessin : même case, toujours active, texte et curseur gardés, rien de sélectionné (texte « " + f.text + " », curseur " + f.stringPosition + ")");
            yield return NameWrite("k");
            NameCheck(f.text == "Loick", "la lettre suivante s'ajoute au lieu d'effacer le nom (« " + f.text + " »)");
            _simPointer = new Vector2(-999, -999);
            yield return null; yield return null;

            // --- un joueur arrive : la feuille s'allonge, la case descend
            float y0 = frt.anchoredPosition.y;
            seats = new List<TableSeatInfo>(seats) { new TableSeatInfo { label = "Joueur 3" } };
            ShowTable("TEST42", seats, "");
            yield return null; yield return null;
            NameCheck(_nameField == f && f.isFocused && f.text == "Loick" && Mathf.Abs(y0 - frt.anchoredPosition.y - 44f) < 0.5f, "un joueur arrive : la case descend d'une ligne et garde tout (texte « " + f.text + " »)");

            // --- curseur, effacement, accents, balises
            yield return NameKey(KeyCode.LeftArrow); yield return NameKey(KeyCode.LeftArrow);
            yield return NameWrite("x");
            NameCheck(f.text == "Loixck", "flèche gauche deux fois puis « x » : la lettre entre au milieu (« " + f.text + " »)");
            yield return NameKey(KeyCode.Backspace);
            NameCheck(f.text == "Loick", "Retour arrière efface la lettre avant le curseur (« " + f.text + " »)");
            yield return NameKey(KeyCode.Home); yield return NameKey(KeyCode.Delete);
            NameCheck(f.text == "oick", "Début puis Suppr efface la première lettre (« " + f.text + " »)");
            yield return NameKey(KeyCode.End);
            string accents = "";
            foreach (char c in "éèàçùêïôÉ-' 7")
            {
                string t = f.text;
                yield return NameKey(KeyCode.None, c);
                if (f.text != t) { accents += c; yield return NameKey(KeyCode.Backspace); }
            }
            Debug.Log("[NOM] signes acceptés parmi « éèàçùêïôÉ-' 7 » : « " + accents + " »");
            NameCheck(accents.Contains("é") && accents.Contains("7") && accents.Contains(" "), "les lettres accentuées, les chiffres et l'espace s'écrivent");
            string t0 = f.text;
            yield return NameWrite("<");
            NameCheck(f.text == t0, "« < » est refusé (« " + f.text + " »)");

            // --- tout sélectionner, coller, 14 signes au plus
            yield return NameKey(KeyCode.A, '\0', EventModifiers.Control);
            yield return NameWrite("Z");
            NameCheck(f.text == "Z", "Ctrl+A puis une lettre remplace tout (« " + f.text + " »)");
            NamePaste("oe 12<b>");
            yield return null;
            NameCheck(f.text == "Zoe 12b", "Ctrl+V colle le texte copié, sans ses chevrons (« " + f.text + " »)");
            yield return NameKey(KeyCode.A, '\0', EventModifiers.Control);
            NamePaste("ABCDEFGHIJKLMNOPQRS");
            yield return null;
            NameCheck(f.text == "ABCDEFGHIJKLMN", "14 signes au plus (« " + f.text + " »)");
            NameCheck(f.textViewport != null && f.textComponent.preferredHeight <= f.textViewport.rect.height + 0.5f,
                "la ligne tient dans la case (texte " + f.textComponent.preferredHeight.ToString("0.0") + " px de haut, zone " + (f.textViewport != null ? f.textViewport.rect.height.ToString("0.0") : "?") + " px)");

            // --- pendant qu'on écrit, les raccourcis du menu se taisent
            string cls0 = _cls; bool picked0 = _picked; int n0 = log.Count;
            yield return MenuKey(UnityEngine.InputSystem.Key.RightArrow);
            yield return MenuKey(UnityEngine.InputSystem.Key.Enter);
            NameCheck(_nameField == f && f != null && _cls == cls0 && _picked == picked0 && log.Skip(n0).All(x => x.StartsWith("nom:")), "pendant qu'on écrit, la flèche ne change pas de héros, Entrée valide le nom sans mettre « prêt » (héros " + _cls + ", journal : " + string.Join(", ", log.Skip(n0)) + ")");
            yield return NameFocus();
            n0 = log.Count;
            yield return MenuKey(UnityEngine.InputSystem.Key.Escape);
            NameCheck(_tableSeats != null && _nameField != null && !log.Skip(n0).Contains("quitte"), "pendant qu'on écrit, Échap ne fait pas quitter la table");
            if (_nameField == null) { Debug.Log("[NOM] bilan : arrêt, la table a été quittée, " + _nameOk + " OK, " + (_nameKo + 1) + " échec(s)"); Application.Quit(1); yield break; }

            // --- le nom part une fois, à la fin de la saisie
            yield return NameFocus();
            f.text = "Loic";
            n0 = log.Count;
            f.DeactivateInputField(); // ce que font Entrée et un clic ailleurs
            yield return null; yield return null;
            NameCheck(log.Skip(n0).SequenceEqual(new[] { "nom:Loic" }), "à la fin de la saisie le nom part une fois (journal : " + string.Join(", ", log.Skip(n0)) + ")");
            yield return NameFocus();
            f.DeactivateInputField();
            yield return null; yield return null;
            NameCheck(log.Count == n0 + 1, "sans changement, il ne repart pas");

            // --- hors de la case, le menu reprend la main
            yield return new WaitForSecondsRealtime(0.5f);
            NameCheck(!NameTyping, "une demi-seconde après, la case ne retient plus le clavier");
            n0 = log.Count; cls0 = _cls;
            yield return MenuKey(UnityEngine.InputSystem.Key.RightArrow);
            NameCheck(_cls != cls0 && log.Skip(n0).Any(x => x.StartsWith("heros:")), "hors de la case, la flèche change de héros (" + cls0 + " puis " + _cls + ")");

            // --- « prêt » envoie d'abord le nom en cours
            f.text = "Autre";
            if (!_picked) Pick(_cls);
            n0 = log.Count;
            Validate();
            NameCheck(log.Skip(n0).SequenceEqual(new[] { "nom:Autre", "pret" }), "« prêt » envoie d'abord le nom en cours, puis prêt (journal : " + string.Join(", ", log.Skip(n0)) + ")");

            // --- à l'image : la case active, un nom dedans
            yield return NameFocus();
            f.MoveTextEnd(false);
            float blink = f.caretBlinkRate; f.caretBlinkRate = 0f; // le curseur clignote : sur la capture, on le veut allumé
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[NOM] case : x " + Mathf.RoundToInt(frt.anchoredPosition.x - frt.sizeDelta.x * 0.5f) + " à " + Mathf.RoundToInt(frt.anchoredPosition.x + frt.sizeDelta.x * 0.5f)
                + ", y " + Mathf.RoundToInt(-frt.anchoredPosition.y - frt.sizeDelta.y * 0.5f) + " à " + Mathf.RoundToInt(-frt.anchoredPosition.y + frt.sizeDelta.y * 0.5f) + " ; l'étiquette « Ton nom » finit à x 158");
            { var caret = f.GetComponentInChildren<TMP_SelectionCaret>(true); NameCheck(caret != null && caret.isActiveAndEnabled && f.isFocused, "le curseur existe et se montre dans la case active (case active " + f.isFocused + ", position " + f.caretPosition + ", objet " + (caret != null ? caret.name + " actif " + caret.isActiveAndEnabled + " couleur " + caret.color + " taille " + caret.rectTransform.rect.size + " sommets " + (caret.canvasRenderer != null ? caret.canvasRenderer.GetMesh() != null ? "maillage" : "sans maillage" : "?") : "aucun") + ")"); }
            yield return Shot(Path.Combine(dir, "nom_2_ecrit.png"));
            f.caretBlinkRate = blink;

            // --- chaque fiche à la table (plus étroite, à droite du cadre TABLE), la souris sur sa vignette, la case du nom lâchée
            f.DeactivateInputField(); yield return null;
            foreach (var t in _thumbs.ToList())
            {
                if (!Profile.Open(t.cls)) continue;
                var cur = _thumbs.FirstOrDefault(x => x.cls == t.cls);
                if (cur.rt == null) continue;
                _simPointer = new Vector2(cur.rt.anchoredPosition.x, -cur.rt.anchoredPosition.y);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot(Path.Combine(dir, "nom_fiche_" + t.cls + ".png"));
            }
            _simPointer = new Vector2(-999, -999);

            TableName -= onName; TableReady -= onReady; TablePick -= onPick; TableLeave -= onLeave;
            EndTable();
            yield return null; yield return null;
            NameCheck(_nameField == null && _nameHolder == null && (_current == Page.Title || _current == Page.Cover), "en quittant la table, la case s'en va");
            Debug.Log("[NOM] bilan : " + _nameOk + " OK, " + _nameKo + " échec(s)");
            Application.Quit(_nameKo == 0 ? 0 : 1);
        }
    }
}

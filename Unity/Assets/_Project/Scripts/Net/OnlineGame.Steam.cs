using System.Collections.Generic;
using System.Linq;
using Deck.UI;
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace Deck.Net
{
    /// <summary>
    /// Steam dans l'écran en ligne (demande de Loïc du 21 décembre) : voir Net/SteamLobby.cs pour le principe (le salon Steam porte le
    /// code de la table). Ici : ouvrir le salon quand la table est créée, rejoindre le code qu'un salon donne, la liste des parties
    /// publiques, la liste d'amis à inviter quand l'overlay de Steam n'est pas là. Le code de partie reste le secours, toujours affiché.
    /// </summary>
    public sealed partial class OnlineGame
    {
        private Canvas _steamCanvas;
        private RectTransform _steamPanel;
        private enum SteamPanel { None, Public, Friends }
        private SteamPanel _steamShown = SteamPanel.None;
        private List<SteamLobby.Entry> _publicList;
        private bool _publicBusy;
        /// <summary>La prochaine table créée s'ouvre au public sur Steam (bouton « CRÉER UNE PARTIE PUBLIQUE »).</summary>
        private bool _nextPublic;
        private string _steamNote = "";

        private void SteamHookup()
        {
            if (_autoRole != null || !SteamService.Ready) return;
            SteamLobby.Boot();
            SteamLobby.JoinCode += OnSteamCode;
            SteamLobby.Message += OnSteamMessage;
            TitleMenu.SteamRow = () => _screen == Screen.Lobby && SteamLobby.Available
                ? (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer ? (SteamLobby.IsPublic ? "public" : "amis") : "invite")
                : null;
            _title.TableInvite += SteamInvite;
            _title.TablePublicToggle += () => { SteamLobby.SetPublic(!SteamLobby.IsPublic); _dirty = true; };
            string pending = SteamLobby.TakePending();
            if (!string.IsNullOrEmpty(pending)) OnSteamCode(pending);
        }

        private void SteamUnhook()
        {
            SteamLobby.JoinCode -= OnSteamCode;
            SteamLobby.Message -= OnSteamMessage;
            TitleMenu.SteamRow = null;
        }

        /// <summary>Un salon Steam vient de donner le code de sa table (invitation acceptée, ami rejoint, partie publique choisie).</summary>
        private void OnSteamCode(string code)
        {
            if (_session != null || _screen == Screen.Busy || _screen == Screen.Game)
            {
                // déjà à une table : on ne la quitte pas pour une invitation
                if (_code == code) return;
                OnSteamMessage("Tu es déjà à une table. Quitte-la d'abord pour rejoindre ton ami.");
                return;
            }
            CloseSteamPanel();
            if (_title != null && _title.Visible) _title.SetVisible(false);
            _ = JoinGame(code);
        }

        private void OnSteamMessage(string text)
        {
            _steamNote = text;
            if (_screen == Screen.Game && _ui != null) _ui.SetStatus(text, true);
            else { _message = text; _messageIsError = true; }
            _dirty = true;
            if (_steamShown != SteamPanel.None) DrawSteamPanel();
        }

        /// <summary>Juste après la création de la table : son salon Steam (entre amis, ou public si demandé).</summary>
        private void SteamAfterCreate()
        {
            if (_autoRole != null || !SteamLobby.Available) return;
            SteamLobby.Host(_code, _nextPublic, BuildStamp.Value, NetTable.LocalName);
            _nextPublic = false;
        }

        /// <summary>Chaque image : le nombre de joueurs et « partie lancée » vont au salon Steam (liste publique, statut des amis).</summary>
        private void SteamTick()
        {
            if (!SteamLobby.Available || _table == null) return;
            SteamLobby.UpdateState(Mathf.Max(1, _table.Lobby.seats.Count), _table.GameStarted);
        }

        // ================================================================ inviter

        private void SteamInvite()
        {
            if (!SteamLobby.Available) return;
            if (SteamLobby.Current == 0) { OnSteamMessage("Le salon Steam s'ouvre encore… réessaie dans un instant. Le code marche déjà."); return; }
            if (SteamLobby.InviteOverlay()) return;
            ShowSteamPanel(SteamPanel.Friends);   // pas d'overlay Steam : la liste d'amis du jeu
        }

        // ================================================================ parties publiques

        private void ShowPublicGames()
        {
            ShowSteamPanel(SteamPanel.Public);
            RefreshPublic();
        }

        private void RefreshPublic()
        {
            if (_publicBusy) return;
            _publicBusy = true;
            _publicList = null;
            DrawSteamPanel();
            SteamLobby.RequestPublic(list => { _publicBusy = false; _publicList = list; if (_steamShown == SteamPanel.Public) DrawSteamPanel(); });
        }

        // ================================================================ le panneau (au-dessus de tout, même de la table du menu)

        private void ShowSteamPanel(SteamPanel p)
        {
            _steamNote = "";
            _steamShown = p;
            if (_steamCanvas == null)
            {
                var go = new GameObject("Steam (listes)", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                _steamCanvas = go.AddComponent<Canvas>();
                _steamCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _steamCanvas.sortingOrder = 60;
                var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                _steamPanel = UiKit.Rect("Écran", go.transform);
                UiKit.Stretch(_steamPanel);
            }
            _steamCanvas.enabled = true;
            DrawSteamPanel();
        }

        private void CloseSteamPanel()
        {
            _steamShown = SteamPanel.None;
            if (_steamCanvas != null) _steamCanvas.enabled = false;
        }

        private void DrawSteamPanel()
        {
            if (_steamPanel == null || _steamShown == SteamPanel.None) return;
            UiKit.Clear(_steamPanel);
            // un voile sombre : un clic à côté referme
            RectTransform veil = UiKit.Rect("Voile", _steamPanel); UiKit.Stretch(veil);
            var vi = veil.gameObject.AddComponent<UnityEngine.UI.Image>(); vi.color = new Color(0f, 0f, 0f, 0.55f);
            veil.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(CloseSteamPanel);

            Sprite sheet = art != null ? art.Ui("feuille_haute") : null;
            RectTransform box = UiKit.Panel("Cadre", _steamPanel, UiKit.PanelColor);
            UiKit.Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -430), new Vector2(460, 430));
            if (sheet != null)
            {
                var bi = box.GetComponent<UnityEngine.UI.Image>(); bi.sprite = sheet; bi.color = Color.white;
                foreach (UnityEngine.UI.Outline o in box.GetComponents<UnityEngine.UI.Outline>()) o.enabled = false;
                UiKit.Column(box, 10, 84);
            }
            else UiKit.Column(box, 12, 36);

            if (_steamShown == SteamPanel.Public) DrawPublic(box);
            else DrawFriends(box);
            if (_steamNote.Length > 0) { TextMeshProUGUI n = UiKit.Text(box, _steamNote, 20, UiKit.Red); n.alignment = TextAlignmentOptions.Center; }
            UiKit.Button(box, "FERMER", CloseSteamPanel, true, false, 56, 22);
            BookButtons(box);
        }

        private void DrawPublic(RectTransform box)
        {
            Centered(box, "<b>PARTIES PUBLIQUES</b>", 34);
            Centered(box, "<color=#6f6559><i>Des tables ouvertes à tous sur Steam, même version du jeu.</i></color>", 20);
            if (_publicBusy || _publicList == null) { Centered(box, "<color=#2b4f8f>Steam cherche des tables…</color>", 24); return; }
            if (_publicList.Count == 0)
            {
                Centered(box, "Aucune table publique pour l'instant.\nCrée la tienne : d'autres joueurs la verront ici.", 22);
            }
            foreach (SteamLobby.Entry e in _publicList.Take(7))
            {
                ulong id = e.id;
                string host = string.IsNullOrEmpty(e.host) ? "Une table" : NetTable.CleanName(e.host);
                UiKit.Button(box, "TABLE DE " + host.ToUpperInvariant() + "   ·   " + e.players + " / " + e.max, () => { _steamNote = "Connexion…"; DrawSteamPanel(); SteamLobby.Join(id); }, true, false, 56, 21);
            }
            UiKit.Button(box, "ACTUALISER", RefreshPublic, true, false, 52, 20);
            UiKit.Button(box, "CRÉER UNE PARTIE PUBLIQUE", () => { CloseSteamPanel(); _nextPublic = true; if (_title != null) _title.SetVisible(false); _ = CreateGame(); }, true, true, 60, 22);
        }

        private void DrawFriends(RectTransform box)
        {
            Centered(box, "<b>INVITER UN AMI</b>", 34);
            Centered(box, "<color=#6f6559><i>Il reçoit l'invitation dans son chat Steam. Le jeu doit être ouvert chez lui.</i></color>", 20);
            List<SteamLobby.Friend> friends = SteamLobby.OnlineFriends();
            if (friends.Count == 0) { Centered(box, "Aucun ami Steam en ligne.\nDonne-lui le code de la table.", 22); return; }
            foreach (SteamLobby.Friend f in friends.Take(8))
            {
                ulong id = f.id;
                string label = NetTable.CleanName(f.name) + (f.playing ? "   ·   joue à Melchisedec" : "");
                UiKit.Button(box, label, () => { _steamNote = SteamLobby.InviteFriend(id) ? "Invitation envoyée à " + NetTable.CleanName(f.name) + "." : "Steam n'a pas envoyé l'invitation."; DrawSteamPanel(); }, true, f.playing, 52, 21);
            }
        }
    }
}

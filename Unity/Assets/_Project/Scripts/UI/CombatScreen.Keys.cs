using UnityEngine;
using UnityEngine.InputSystem;

namespace Deck.UI
{
    /// <summary>
    /// Le clavier en combat (Loïc, 20 décembre : « il faut polir le jeu, de la qualité de vie »). Comme dans les jeux de cartes du genre :
    ///   1 à 9, puis 0 pour la dixième : prend la carte de la main à cette place (de gauche à droite) ; une carte sans cible part tout de
    ///   suite, une carte qui vise attend qu'on clique sa cible (clic droit ou Échap pour annuler, une autre touche change de carte) ;
    ///   E : FIN DU TOUR, seulement si le bouton est allumé.
    /// La souris marche toujours comme avant. Rien ne se passe pendant une fenêtre, une visée de fiole, un choix de carte ou une
    /// saisie (InputBlocked), ni pendant un essai qui simule la souris.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Faux : le clavier ne joue plus de carte (réglage du joueur, PlayerPrefs « clavier_combat »).</summary>
        public static bool KeysOn
        {
            get => PlayerPrefs.GetInt("clavier_combat", 1) == 1;
            set { PlayerPrefs.SetInt("clavier_combat", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Pour les essais : la dernière touche lue (« 3 », « E »…) et ce qu'elle a fait.</summary>
        public string DebugLastKey = "";
        /// <summary>Pour les essais : un appui de souris attendait encore son relâché quand la dernière touche de carte est arrivée.</summary>
        public bool DebugPressBefore;
        private int _keyFrame = -1;
        public bool DebugPressing => _press != null;

        /// <summary>Lit une touche de jeu. Vrai si elle a servi (le reste de HandleInput attend l'image suivante).</summary>
        private bool HandleKeys(bool sim)
        {
            if (sim || !KeysOn) return false;
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            if (_fioleAim >= 0 || _popupOpen || _pickCard != null || _drag != null) return false;
            // revue15 : une touche ne sert qu'une fois par image. Jouer une carte rafraîchit la main tout de suite (partie seule) et
            // relit les touches dans la même image : la touche 3 jouait Vigile, puis levait pour viser la carte venue à sa place.
            if (_keyFrame == Time.frameCount) return false;

            if (kb.eKey.wasPressedThisFrame)
            {
                _keyFrame = Time.frameCount;
                // E finit le tour, jamais l'inverse : le tour se reprend au clic, sur le bouton
                if (_endBtn != null && _endBtn.interactable && _endBtn.gameObject.activeInHierarchy && !CanTakeBack(_v))
                {
                    // une carte encore en visée (prise au clavier ou à la souris) est reposée : E finit toujours le tour, comme dans le genre
                    if (_aimCard != null || _aimPower >= 0) CancelAim();
                    DebugLastKey = "E : fin du tour";
                    Sfx.Play("clic");
                    OnEndTurn();
                    return true;
                }
                DebugLastKey = "E : bouton éteint";
                return false;
            }

            int slot = -1;
            Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };
            Key[] pad = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9, Key.Numpad0 };
            for (int i = 0; i < keys.Length; i++)
                if (kb[keys[i]].wasPressedThisFrame || kb[pad[i]].wasPressedThisFrame) { slot = i; break; }
            if (slot < 0) return false;
            _keyFrame = Time.frameCount;
            // revue13 : après une carte jouée au clavier, une autre se remettait en visée. Un appui de souris resté sans relâché (_press)
            // relançait la visée au premier « relâché » ou au premier glissé : le clavier l'oublie.
            DebugPressBefore = _press != null;
            _press = null;

            // la main de gauche à droite, sans les cartes qui volent encore
            int n = 0; CardW pick = null;
            foreach (CardW c in _handOrder)
            {
                if (c == null || c.state != 0) continue;
                if (n == slot) { pick = c; break; }
                n++;
            }
            if (pick == null) { DebugLastKey = (slot + 1) % 10 + " : pas de carte"; return true; }
            if (_aimCard == pick) { CancelAim(); DebugLastKey = (slot + 1) % 10 + " : visée annulée"; return true; }   // la même touche deux fois : on la repose
            if (_aimCard != null || _aimPower >= 0) CancelAim();
            _hover = pick;   // elle se lève, comme sous la souris
            if (!pick.data.playable) { pick.t0 = Now; Refused(pick); DebugLastKey = (slot + 1) % 10 + " : refusée"; return true; }
            if (NeedsTarget(pick.data)) { _aimCard = pick; _aimByClick = true; Sfx.Play("viser", 0.7f); DebugAimWho = "touche " + Time.frameCount; DebugLastKey = (slot + 1) % 10 + " : vise"; }
            else { Sfx.Play("carte_prise", 0.7f); PlayCard(pick, -1); DebugLastKey = (slot + 1) % 10 + " : jouée"; }
            return true;
        }
    }
}

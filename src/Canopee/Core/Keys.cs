using System.Collections.Generic;
using UnityEngine;

namespace Canopee.Core
{
    /// <summary>Touches : noms lisibles, raccourcis, capture d'une nouvelle touche.</summary>
    internal static class Keys
    {
        public static KeyCode Menu = KeyCode.Insert;
        public static KeyCode Wheel = KeyCode.X;
        public static KeyCode Panic = KeyCode.End;

        public static bool Ctrl { get { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); } }
        public static bool Shift { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } }
        public static bool Alt { get { return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt); } }

        // --- capture -------------------------------------------------------------------------
        public static System.Action<KeyCode, bool, bool, bool> Capture;
        public static bool CaptureMods;     // autoriser Ctrl / Maj / Alt

        private static KeyCode[] _all;

        private static KeyCode[] All
        {
            get
            {
                if (_all == null)
                {
                    var l = new List<KeyCode>();
                    foreach (KeyCode k in System.Enum.GetValues(typeof(KeyCode)))
                    {
                        if (k == KeyCode.None || k >= KeyCode.JoystickButton0) continue;
                        if (k == KeyCode.Mouse0 || k == KeyCode.Mouse1) continue;
                        if (!l.Contains(k)) l.Add(k);
                    }
                    _all = l.ToArray();
                }
                return _all;
            }
        }

        public static bool IsModifier(KeyCode k)
        {
            return k == KeyCode.LeftControl || k == KeyCode.RightControl || k == KeyCode.LeftShift || k == KeyCode.RightShift
                || k == KeyCode.LeftAlt || k == KeyCode.RightAlt || k == KeyCode.AltGr || k == KeyCode.LeftWindows || k == KeyCode.RightWindows;
        }

        /// <summary>Pendant une capture : attend une touche. Renvoie vrai tant que la capture est active.</summary>
        public static bool PollCapture()
        {
            if (Capture == null) return false;
            for (int i = 0; i < All.Length; i++)
            {
                var k = All[i];
                if (!Input.GetKeyDown(k)) continue;
                if (IsModifier(k) && CaptureMods) continue;
                var cb = Capture;
                Capture = null;
                if (k == KeyCode.Escape) return true;                       // annuler
                if (k == KeyCode.Backspace || k == KeyCode.Delete) { cb(KeyCode.None, false, false, false); return true; }
                cb(k, CaptureMods && Ctrl, CaptureMods && Shift, CaptureMods && Alt);
                return true;
            }
            return true;
        }

        // --- raccourcis des mods -------------------------------------------------------------
        public static void RunHotkeys()
        {
            if (!Input.anyKeyDown) return;
            var list = Mods.All;
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                if (m.Key == KeyCode.None || !Input.GetKeyDown(m.Key)) continue;
                if (m.KCtrl != Ctrl || m.KShift != Shift || m.KAlt != Alt) continue;
                if (!m.Run()) continue;
                if (m.Kind == Kind.Toggle)
                    UI.Toast.Show(m.Name, m.On ? L.S("Activé", "On") : L.S("Désactivé", "Off"), m.On ? UI.ToastKind.On : UI.ToastKind.Off, m.Icon);
                else if (m.Kind == Kind.Choice)
                    UI.Toast.Show(m.Name, m.Options[m.Index], UI.ToastKind.On, m.Icon);
            }
        }

        // --- noms ----------------------------------------------------------------------------
        public static string Label(KeyCode k, bool ctrl, bool shift, bool alt)
        {
            string s = "";
            if (ctrl) s += "Ctrl + ";
            if (shift) s += L.S("Maj", "Shift") + " + ";
            if (alt) s += "Alt + ";
            return s + Name(k);
        }

        public static string Name(KeyCode k)
        {
            if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return ((int)k - (int)KeyCode.Alpha0).ToString();
            if (k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9) return L.S("Pavé ", "Num ") + ((int)k - (int)KeyCode.Keypad0);
            switch (k)
            {
                case KeyCode.None: return L.S("Aucune", "None");
                case KeyCode.Insert: return L.S("Inser", "Insert");
                case KeyCode.Delete: return L.S("Suppr", "Delete");
                case KeyCode.Home: return L.S("Début", "Home");
                case KeyCode.End: return L.S("Fin", "End");
                case KeyCode.PageUp: return L.S("Page préc.", "Page Up");
                case KeyCode.PageDown: return L.S("Page suiv.", "Page Down");
                case KeyCode.Space: return L.S("Espace", "Space");
                case KeyCode.Return: return L.S("Entrée", "Enter");
                case KeyCode.KeypadEnter: return L.S("Pavé Entrée", "Num Enter");
                case KeyCode.Backspace: return L.S("Retour", "Backspace");
                case KeyCode.Escape: return L.S("Échap", "Esc");
                case KeyCode.UpArrow: return L.S("Haut", "Up");
                case KeyCode.DownArrow: return L.S("Bas", "Down");
                case KeyCode.LeftArrow: return L.S("Gauche", "Left");
                case KeyCode.RightArrow: return L.S("Droite", "Right");
                case KeyCode.LeftControl: return L.S("Ctrl gauche", "Left Ctrl");
                case KeyCode.RightControl: return L.S("Ctrl droit", "Right Ctrl");
                case KeyCode.LeftShift: return L.S("Maj gauche", "Left Shift");
                case KeyCode.RightShift: return L.S("Maj droite", "Right Shift");
                case KeyCode.LeftAlt: return L.S("Alt gauche", "Left Alt");
                case KeyCode.RightAlt: return L.S("Alt droit", "Right Alt");
                case KeyCode.CapsLock: return L.S("Verr. Maj", "Caps Lock");
                case KeyCode.Numlock: return L.S("Verr. Num", "Num Lock");
                case KeyCode.ScrollLock: return L.S("Arrêt défil", "Scroll Lock");
                case KeyCode.Print: return L.S("Impr. écran", "Print Screen");
                case KeyCode.Mouse2: return L.S("Clic molette", "Middle click");
                case KeyCode.Mouse3: return L.S("Souris 4", "Mouse 4");
                case KeyCode.Mouse4: return L.S("Souris 5", "Mouse 5");
                case KeyCode.KeypadPlus: return L.S("Pavé +", "Num +");
                case KeyCode.KeypadMinus: return L.S("Pavé -", "Num -");
                case KeyCode.KeypadMultiply: return L.S("Pavé *", "Num *");
                case KeyCode.KeypadDivide: return L.S("Pavé /", "Num /");
                case KeyCode.KeypadPeriod: return L.S("Pavé .", "Num .");
                case KeyCode.BackQuote: return "`";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.Slash: return "/";
                case KeyCode.Backslash: return "\\";
            }
            return k.ToString();
        }
    }
}

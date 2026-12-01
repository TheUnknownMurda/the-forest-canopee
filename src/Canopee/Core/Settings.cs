using Canopee.UI;
using UnityEngine;

namespace Canopee.Core
{
    /// <summary>Réglages de l'interface : touches, couleur, échelle, langue.</summary>
    internal static class Settings
    {
        public static void Load()
        {
            Keys.Menu = Key("key.menu", KeyCode.Insert);
            Keys.Wheel = Key("key.wheel", KeyCode.X);
            Keys.Panic = Key("key.panic", KeyCode.End);
            Theme.Pick(Store.Get("theme", 0));
            Shell.UserScale = Mathf.Clamp(Store.Get("scale", 1f), 0.6f, 1.6f);
            var lang = Mods.Get("lang");
            if (lang != null) L.Fr = lang.Index == 0;
            Travel.LoadMarks();
        }

        private static KeyCode Key(string id, KeyCode def)
        {
            int k = Store.Get(id, (int)def);
            return k == 0 ? def : (KeyCode)k;
        }

        public static void SetMenuKey(KeyCode k) { Keys.Menu = k; Store.Put("key.menu", (int)k); }

        public static void SetWheelKey(KeyCode k) { Keys.Wheel = k; Store.Put("key.wheel", (int)k); }

        public static void SetPanicKey(KeyCode k) { Keys.Panic = k; Store.Put("key.panic", (int)k); }

        public static void SetTheme(int i)
        {
            Theme.Pick(i);
            Store.Put("theme", i);
        }

        public static void SetScale(float v)
        {
            Shell.UserScale = Mathf.Clamp(v, 0.6f, 1.6f);
            Store.Put("scale", Shell.UserScale);
        }

        public static void SetLanguage(bool fr)
        {
            L.Fr = fr;
            Rows.Invalidate();
            Fonts.ForgetMeasures();
        }
    }
}

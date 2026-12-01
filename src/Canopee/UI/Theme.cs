using Canopee.Core;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Couleurs. Fond forêt de nuit, encre os, une couleur vive choisie par le joueur.</summary>
    internal static class Theme
    {
        public static readonly Tx[] Names =
        {
            new Tx("Lichen", "Lichen"), new Tx("Braise", "Ember"), new Tx("Givre", "Frost"),
            new Tx("Bruyère", "Heather"), new Tx("Aube", "Dawn"), new Tx("Os", "Bone")
        };

        public static readonly Color[] Accents =
        {
            Hex(0xCBE563), Hex(0xFF8F52), Hex(0x7FDCE8), Hex(0xDDA6F2), Hex(0xFFD15C), Hex(0xEDE9DA)
        };

        public static Color Ink = Hex(0x080D0A);
        public static Color Sheet = new Color(0.047f, 0.075f, 0.059f, 0.93f);
        public static Color Sheet2 = new Color(0.075f, 0.114f, 0.090f, 0.94f);
        public static Color Raise = new Color(0.105f, 0.152f, 0.122f, 1f);
        public static Color Line = new Color(0.78f, 0.90f, 0.78f, 0.085f);
        public static Color Line2 = new Color(0.78f, 0.90f, 0.78f, 0.17f);
        public static Color Bone = Hex(0xF0EDE0);
        public static Color Sub = Hex(0xB3BFB0);
        public static Color Mute = Hex(0x8A998C);
        public static Color Faint = Hex(0x5F6E63);

        public static Color Accent = Accents[0];
        public static Color OnAccent = Hex(0x10160C);

        public static Color Danger = Hex(0xFF6B57);
        public static Color Warn = Hex(0xFFC15C);
        public static Color Water = Hex(0x6CCBE0);
        public static Color Bark = Hex(0xC99A6C);
        public static Color Leaf = Hex(0x86C06A);
        public static Color Violet = Hex(0xB79BEA);

        public static int Index;

        public static void Pick(int i)
        {
            Index = Mathf.Clamp(i, 0, Accents.Length - 1);
            Accent = Accents[Index];
        }

        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        public static Color A(Color c, float a)
        {
            c.a *= a;
            return c;
        }

        public static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, t); }
    }
}

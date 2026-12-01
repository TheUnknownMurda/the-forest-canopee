using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Polices système dynamiques : création, préchauffage, mesure, césure.</summary>
    internal static class Fonts
    {
        public const int FaceCount = 3;

        private static readonly string[][] Wanted =
        {
            new[] { "Segoe UI", "Segoe UI Variable Text", "Tahoma", "Arial" },
            new[] { "Segoe UI Semibold", "Segoe UI Variable Text Semibold", "Segoe UI", "Tahoma", "Arial" },
            new[] { "Bahnschrift SemiCondensed", "Bahnschrift", "Segoe UI Semibold", "Segoe UI", "Arial" }
        };

        private static readonly Font[] _fonts = new Font[FaceCount];
        private static readonly Material[] _mats = new Material[FaceCount];
        private static readonly float[] _center = { 0.36f, 0.36f, 0.35f };
        private static readonly FontStyle[] _style = new FontStyle[FaceCount];

        // ASCII imprimable, lettres accentuées, ponctuation typographique, quelques symboles
        private static readonly string Warm = BuildWarm();

        // (taille, police) -> caractères déjà demandés
        private static readonly Dictionary<int, HashSet<char>> _asked = new Dictionary<int, HashSet<char>>();
        private static readonly Dictionary<K, Run>[] _runs = NewRuns();
        private static readonly Dictionary<K, List<string>> _wrap = new Dictionary<K, List<string>>(KeyCompare.I);
        private static readonly Dictionary<K, string> _ell = new Dictionary<K, string>(KeyCompare.I);

        private struct K
        {
            public readonly string S;
            public readonly int A, B;

            public K(string s, Face face, int px, int extra) { S = s; A = px * 8 + (int)face; B = extra; }
        }

        private sealed class KeyCompare : IEqualityComparer<K>
        {
            public static readonly KeyCompare I = new KeyCompare();

            public bool Equals(K a, K b) { return a.A == b.A && a.B == b.B && string.Equals(a.S, b.S); }

            public int GetHashCode(K k) { return (k.S.GetHashCode() * 397) ^ (k.A * 7919) ^ k.B; }
        }

        /// <summary>Une ligne de texte mise en place une fois pour toutes (relative à la plume et à la ligne de base).</summary>
        internal sealed class Run
        {
            public int Count;
            public float Width, MinX, MaxX, MinY, MaxY;
            public float[] X0, X1, Y0, Y1;
            public Vector2[] Uv;
        }

        private static Dictionary<K, Run>[] NewRuns()
        {
            var r = new Dictionary<K, Run>[FaceCount];
            for (int i = 0; i < FaceCount; i++) r[i] = new Dictionary<K, Run>(KeyCompare.I);
            return r;
        }

        /// <summary>Passe à vrai quand l'atlas d'une police a bougé pendant l'image en cours.</summary>
        public static bool Rebuilt;

        private static string BuildWarm()
        {
            var sb = new System.Text.StringBuilder();
            for (char c = ' '; c < (char)127; c++) sb.Append(c);
            sb.Append("àâäæçéèêëîïôöœùûüÿÀÂÄÆÇÉÈÊËÎÏÔÖŒÙÛÜ«»°²³·×÷±–—’“”…•€←↑→↓");
            return sb.ToString();
        }

        public static void Init()
        {
            if (_fonts[0] != null) return;
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
            for (int i = 0; i < FaceCount; i++)
            {
                string pick = "Arial";
                foreach (var name in Wanted[i])
                    if (installed.Contains(name)) { pick = name; break; }
                // pas de vraie police demi-grasse visible par Unity : on prend le gras de la police de base
                _style[i] = i == (int)Face.Semi && pick.IndexOf("Semibold", StringComparison.OrdinalIgnoreCase) < 0 ? FontStyle.Bold : FontStyle.Normal;
                _fonts[i] = Font.CreateDynamicFontFromOSFont(pick, 16);
                _fonts[i].hideFlags = HideFlags.HideAndDontSave;
                Core.Log.Info("police " + (Face)i + " : " + pick + (_style[i] == FontStyle.Bold ? " (gras)" : ""));
            }
            Font.textureRebuilt += OnRebuilt;
        }

        private static void OnRebuilt(Font f)
        {
            for (int i = 0; i < FaceCount; i++)
                if (_fonts[i] == f)
                {
                    Rebuilt = true;
                    _runs[i].Clear();
                    // les caractères rares peuvent avoir été chassés de l'atlas
                    ForgetAsked(i);
                }
        }

        private static void ForgetAsked(int face)
        {
            var keys = new List<int>(_asked.Keys);
            foreach (int k in keys)
                if (k % 8 == face) _asked.Remove(k);
        }

        public static Font Of(Face f) { return _fonts[(int)f]; }

        public static float CenterOf(Face f) { return _center[(int)f]; }

        public static Material MaterialOf(int f)
        {
            var font = _fonts[f];
            if (font == null) return null;
            if (_mats[f] == null)
            {
                _mats[f] = new Material(font.material);
                _mats[f].hideFlags = HideFlags.HideAndDontSave;
                _mats[f].SetColor("_Color", Color.white);
            }
            _mats[f].mainTexture = font.material.mainTexture;
            return _mats[f];
        }

        /// <summary>Taille en pixels (entière) pour une taille en unités.</summary>
        public static int Px(float size) { return Mathf.Max(8, Mathf.RoundToInt(size * Canvas.S)); }

        /// <summary>Garantit que tous les caractères de s sont dans l'atlas.</summary>
        private static void Ensure(string s, Face face, int px)
        {
            int key = px * 8 + (int)face;
            HashSet<char> set;
            if (!_asked.TryGetValue(key, out set))
            {
                set = new HashSet<char>();
                _asked[key] = set;
                for (int i = 0; i < Warm.Length; i++) set.Add(Warm[i]);
                _fonts[(int)face].RequestCharactersInTexture(Warm, px, _style[(int)face]);
                _asked[key] = set;
            }
            bool miss = false;
            for (int i = 0; i < s.Length; i++)
                if (set.Add(s[i])) miss = true;
            if (miss) _fonts[(int)face].RequestCharactersInTexture(s, px, _style[(int)face]);
        }

        /// <summary>Met une ligne en place (positions, coordonnées dans l'atlas, largeur), avec mémoire.</summary>
        public static Run RunOf(string s, Face face, int px, int gapPx)
        {
            var k = new K(s, face, px, gapPx);
            var cache = _runs[(int)face];
            Run r;
            if (cache.TryGetValue(k, out r)) return r;
            Ensure(s, face, px);
            var font = _fonts[(int)face];
            var style = _style[(int)face];
            int n = s.Length;
            r = new Run { X0 = new float[n], X1 = new float[n], Y0 = new float[n], Y1 = new float[n], Uv = new Vector2[n * 4] };
            r.MinX = r.MinY = float.MaxValue;
            r.MaxX = r.MaxY = float.MinValue;
            float pen = 0f;
            for (int i = 0; i < n; i++)
            {
                CharacterInfo ci;
                if (!font.GetCharacterInfo(s[i], out ci, px, style)) { pen += px * 0.3f + gapPx; continue; }
                float x0 = pen + ci.minX, x1 = pen + ci.maxX, y0 = -ci.maxY, y1 = -ci.minY;
                pen += ci.advance + gapPx;
                if (x1 <= x0 || y1 <= y0) continue;
                int j = r.Count++;
                r.X0[j] = x0; r.X1[j] = x1; r.Y0[j] = y0; r.Y1[j] = y1;
                r.Uv[j * 4] = ci.uvTopLeft;
                r.Uv[j * 4 + 1] = ci.uvTopRight;
                r.Uv[j * 4 + 2] = ci.uvBottomRight;
                r.Uv[j * 4 + 3] = ci.uvBottomLeft;
                if (x0 < r.MinX) r.MinX = x0;
                if (x1 > r.MaxX) r.MaxX = x1;
                if (y0 < r.MinY) r.MinY = y0;
                if (y1 > r.MaxY) r.MaxY = y1;
            }
            r.Width = pen;
            // la demande ci-dessus a pu reconstruire l'atlas : le cache vient alors d'être vidé, et l'image sera reprise
            if (cache.Count > 5000) cache.Clear();
            cache[k] = r;
            return r;
        }

        public static float WidthPx(string s, Face face, int px) { return RunOf(s, face, px, 0).Width; }

        public static string Ellipsis(string s, Face face, int px, float maxPx)
        {
            if (WidthPx(s, face, px) <= maxPx) return s;
            var k = new K(s, face, px, (int)maxPx);
            string r;
            if (_ell.TryGetValue(k, out r)) return r;
            int lo = 0, hi = s.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (WidthPx(s.Substring(0, mid).TrimEnd() + "…", face, px) <= maxPx) lo = mid; else hi = mid - 1;
            }
            r = lo <= 0 ? "…" : s.Substring(0, lo).TrimEnd() + "…";
            if (_ell.Count > 2000) _ell.Clear();
            _ell[k] = r;
            return r;
        }

        public static List<string> Wrap(string s, Face face, int px, float maxPx)
        {
            var k = new K(s, face, px, (int)maxPx);
            List<string> lines;
            if (_wrap.TryGetValue(k, out lines)) return lines;
            lines = new List<string>();
            foreach (var para in s.Split('\n'))
            {
                string cur = "";
                foreach (var word in para.Split(' '))
                {
                    string test = cur.Length == 0 ? word : cur + " " + word;
                    if (cur.Length > 0 && WidthPx(test, face, px) > maxPx)
                    {
                        lines.Add(cur);
                        cur = word;
                    }
                    else cur = test;
                }
                lines.Add(cur);
            }
            if (_wrap.Count > 1200) _wrap.Clear();
            _wrap[k] = lines;
            return lines;
        }

        public static void ForgetMeasures()
        {
            for (int i = 0; i < FaceCount; i++) _runs[i].Clear();
            _wrap.Clear();
            _ell.Clear();
        }
    }
}

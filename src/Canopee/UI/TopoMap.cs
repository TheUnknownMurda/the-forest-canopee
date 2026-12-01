using System;
using System.Collections;
using System.IO;
using Canopee.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Canopee.UI
{
    /// <summary>
    /// Carte topographique de la péninsule, dessinée à partir du relief du jeu lui-même :
    /// altitude, ombrage, courbes de niveau et un point par arbre. Gardée en cache sur le disque.
    /// </summary>
    internal static class TopoMap
    {
        private const int N = 1536;
        private const string FileName = "carte-v3.png";

        public static Texture2D Tex;
        public static bool Busy;
        public static float Progress;
        public static Vector3 Origin, Size;
        private static bool _failed;

        public static bool Ready { get { return Tex != null; } }

        public static void Want()
        {
            if (Busy || _failed) return;
            var t = Terrain.activeTerrain;
            if (t == null) return;
            Origin = t.transform.position;
            Size = t.terrainData.size;
            if (Tex != null) return;
            string p = Path.Combine(Store.CacheDir, FileName);
            if (File.Exists(p))
            {
                // couleurs déjà prêtes pour l'écran : pas de conversion
                var tex = new Texture2D(2, 2, TextureFormat.RGB24, false, true);
                if (tex.LoadImage(File.ReadAllBytes(p)) && tex.width == N)
                {
                    Finish(tex);
                    return;
                }
                Object.Destroy(tex);
            }
            Busy = true;
            Progress = 0f;
            Host.I.StartCoroutine(Build(t));
        }

        private static void Finish(Texture2D t)
        {
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.hideFlags = HideFlags.HideAndDontSave;
            Tex = t;
        }

        /// <summary>Refait la carte (arbres coupés, par exemple).</summary>
        public static void Redo()
        {
            if (Busy) return;
            try { File.Delete(Path.Combine(Store.CacheDir, FileName)); }
            catch (Exception) { }
            if (Tex != null) Object.Destroy(Tex);
            Tex = null;
            _failed = false;
        }

        private static Color Ramp(float above, float slope)
        {
            // altitude au-dessus de la mer, en mètres
            if (above < 0f)
            {
                float d = Mathf.Clamp01(-above / 55f);
                return Color.Lerp(Theme.Hex(0x24505A), Theme.Hex(0x0A1E26), Mathf.Sqrt(d));
            }
            Color c;
            if (above < 4f) c = Color.Lerp(Theme.Hex(0x9B8E68), Theme.Hex(0x5F6B45), above / 4f);
            else if (above < 70f) c = Color.Lerp(Theme.Hex(0x3C5A3A), Theme.Hex(0x4E6B41), (above - 4f) / 66f);
            else if (above < 170f) c = Color.Lerp(Theme.Hex(0x4E6B41), Theme.Hex(0x77774F), (above - 70f) / 100f);
            else if (above < 290f) c = Color.Lerp(Theme.Hex(0x77774F), Theme.Hex(0x97907F), (above - 170f) / 120f);
            else c = Color.Lerp(Theme.Hex(0x97907F), Theme.Hex(0xE4E9E6), Mathf.Clamp01((above - 290f) / 90f));
            return Color.Lerp(c, Theme.Hex(0x6E675C), Mathf.Clamp01((slope - 0.75f) * 0.9f));
        }

        private static IEnumerator Build(Terrain t)
        {
            var td = t.terrainData;
            int res = td.heightmapResolution;
            var h = new float[N, N];
            float sy = td.size.y;
            // relief, ligne par ligne pour ne pas figer le jeu
            for (int j = 0; j < N; j++)
            {
                int row = Mathf.Clamp(Mathf.RoundToInt((float)j / (N - 1) * (res - 1)), 0, res - 1);
                float[,] line = null;
                try { line = td.GetHeights(0, row, res, 1); }
                catch (Exception e)
                {
                    Log.Error("carte", e);
                    _failed = true;
                    Busy = false;
                }
                if (line == null) yield break;
                for (int i = 0; i < N; i++)
                {
                    float f = (float)i / (N - 1) * (res - 1);
                    int a = Mathf.Min((int)f, res - 2);
                    // dans ce jeu le nord est vers les z négatifs : la carte est tournée d'un demi-tour
                    h[N - 1 - j, N - 1 - i] = Mathf.Lerp(line[0, a], line[0, a + 1], f - a) * sy;
                }
                if (j % 48 == 47)
                {
                    Progress = 0.45f * j / N;
                    yield return null;
                }
            }
            float sea = Travel.SeaLevel - t.transform.position.y;
            float cell = td.size.x / N;
            var px = new Color[N * N];
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    float c = h[j, i];
                    float dx = (h[j, Mathf.Min(i + 1, N - 1)] - h[j, Mathf.Max(i - 1, 0)]) / (2f * cell);
                    float dy = (h[Mathf.Min(j + 1, N - 1), i] - h[Mathf.Max(j - 1, 0), i]) / (2f * cell);
                    float slope = Mathf.Sqrt(dx * dx + dy * dy);
                    float above = c - sea;
                    Color col = Ramp(above, slope);
                    if (above >= 0f)
                    {
                        // lumière du nord-ouest
                        float inv = 1f / Mathf.Sqrt(dx * dx + dy * dy + 0.35f);
                        float sh = (dx * 0.62f - dy * 0.62f) * inv * 0.75f;
                        col *= Mathf.Clamp(1f + sh, 0.5f, 1.45f);
                        // courbes de niveau
                        float w = Mathf.Max(0.02f, slope * cell);
                        float m = Mathf.Abs(Mathf.Repeat(above + 12.5f, 25f) - 12.5f) / w;
                        float mj = Mathf.Abs(Mathf.Repeat(above + 62.5f, 125f) - 62.5f) / w;
                        float k = Mathf.Max(Mathf.Clamp01(0.75f - m) * 0.30f, Mathf.Clamp01(1.1f - mj) * 0.55f);
                        if (above > 3f) col = Color.Lerp(col, Theme.Hex(0x10170F), k);
                    }
                    else
                    {
                        float m = Mathf.Abs(Mathf.Repeat(-above + 6f, 12f) - 6f) / Mathf.Max(0.02f, slope * cell);
                        col = Color.Lerp(col, Theme.Hex(0x4E8A93), Mathf.Clamp01(0.6f - m) * 0.22f);
                    }
                    // trait de côte
                    float coast = Mathf.Abs(above) / Mathf.Max(0.05f, slope * cell);
                    col = Color.Lerp(col, Theme.Hex(0xE9E3C6), Mathf.Clamp01(1f - coast) * 0.55f);
                    col.a = 1f;
                    px[j * N + i] = col;
                }
                if (j % 40 == 39)
                {
                    Progress = 0.45f + 0.4f * j / N;
                    yield return null;
                }
            }
            // la canopée : un point par arbre
            var trees = Object.FindObjectsOfType<LOD_Trees>();
            int step = 0;
            for (int k = 0; k < trees.Length; k++)
            {
                if (trees[k] == null || !trees[k].enabled) continue;
                Vector3 p = trees[k].transform.position - t.transform.position;
                int x = Mathf.RoundToInt(p.x / td.size.x * (N - 1)), y = Mathf.RoundToInt(p.z / td.size.z * (N - 1));
                Dot(px, N - 1 - x, N - 1 - y);
                if (++step % 2500 == 0)
                {
                    Progress = 0.87f + 0.1f * k / trees.Length;
                    yield return null;
                }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGB24, false, true);
            tex.SetPixels(px);
            tex.Apply(false);
            yield return null;
            Finish(tex);
            Busy = false;
            Progress = 1f;
            Log.Info("carte dessinée (" + trees.Length + " arbres, relief " + res + ")");
            try { File.WriteAllBytes(Path.Combine(Store.CacheDir, FileName), tex.EncodeToPNG()); }
            catch (Exception e) { Log.Warn("carte non mise en cache : " + e.Message); }
        }

        private static void Dot(Color[] px, int x, int y)
        {
            for (int b = -1; b <= 1; b++)
                for (int a = -1; a <= 1; a++)
                {
                    int i = x + a, j = y + b;
                    if (i < 0 || j < 0 || i >= N || j >= N) continue;
                    float k = a == 0 && b == 0 ? 0.62f : a != 0 && b != 0 ? 0.16f : 0.38f;
                    int id = j * N + i;
                    px[id] = Color.Lerp(px[id], Theme.Hex(0x14261A), k);
                }
        }

        // --- conversions ---------------------------------------------------------------------
        public static Vector2 ToMap(Vector3 w)
        {
            return new Vector2(1f - (w.x - Origin.x) / Mathf.Max(1f, Size.x), 1f - (w.z - Origin.z) / Mathf.Max(1f, Size.z));
        }

        public static Vector2 ToWorld(Vector2 uv) { return new Vector2(Origin.x + (1f - uv.x) * Size.x, Origin.z + (1f - uv.y) * Size.z); }
    }
}

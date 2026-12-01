using System.Collections.Generic;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Motif de fond : des courbes de niveau, calculées une fois puis dessinées d'un bloc.</summary>
    internal static class Topo
    {
        private static Mesh _mesh;

        private static float Field(float x, float y)
        {
            float v = Mathf.PerlinNoise(x * 0.9f + 11.3f, y * 0.9f + 4.7f);
            v += 0.5f * Mathf.PerlinNoise(x * 2.1f + 41.1f, y * 2.1f + 17.9f);
            v += 0.16f * Mathf.PerlinNoise(x * 5.2f + 3.3f, y * 5.2f + 71.4f);
            return v / 1.66f;
        }

        private static void Build()
        {
            const int gx = 150, gy = 90;
            var f = new float[gx + 1, gy + 1];
            for (int i = 0; i <= gx; i++)
                for (int j = 0; j <= gy; j++)
                    f[i, j] = Field(i * 5.2f / gx, j * 3.1f / gy);
            var v = new List<Vector3>();
            var c = new List<Color32>();
            var t = new List<int>();
            const int levels = 15;
            for (int l = 0; l < levels; l++)
            {
                float iso = 0.20f + 0.6f * l / (levels - 1);
                bool major = l % 5 == 0;
                var col = new Color32(255, 255, 255, (byte)(major ? 255 : 130));
                float th = major ? 0.00085f : 0.0006f;
                for (int i = 0; i < gx; i++)
                    for (int j = 0; j < gy; j++)
                    {
                        float a = f[i, j], b = f[i + 1, j], d = f[i + 1, j + 1], e = f[i, j + 1];
                        int code = (a > iso ? 1 : 0) | (b > iso ? 2 : 0) | (d > iso ? 4 : 0) | (e > iso ? 8 : 0);
                        if (code == 0 || code == 15) continue;
                        Vector2 pt = new Vector2(i + Inv(a, b, iso), j), pr = new Vector2(i + 1, j + Inv(b, d, iso));
                        Vector2 pb = new Vector2(i + Inv(e, d, iso), j + 1), pl = new Vector2(i, j + Inv(a, e, iso));
                        switch (code)
                        {
                            case 1: case 14: Seg(v, c, t, pl, pt, gx, gy, th, col); break;
                            case 2: case 13: Seg(v, c, t, pt, pr, gx, gy, th, col); break;
                            case 3: case 12: Seg(v, c, t, pl, pr, gx, gy, th, col); break;
                            case 4: case 11: Seg(v, c, t, pr, pb, gx, gy, th, col); break;
                            case 6: case 9: Seg(v, c, t, pt, pb, gx, gy, th, col); break;
                            case 7: case 8: Seg(v, c, t, pl, pb, gx, gy, th, col); break;
                            case 5: Seg(v, c, t, pl, pt, gx, gy, th, col); Seg(v, c, t, pr, pb, gx, gy, th, col); break;
                            case 10: Seg(v, c, t, pt, pr, gx, gy, th, col); Seg(v, c, t, pl, pb, gx, gy, th, col); break;
                        }
                        if (v.Count > 64000) { l = levels; i = gx; break; }
                    }
            }
            _mesh = new Mesh();
            _mesh.hideFlags = HideFlags.HideAndDontSave;
            _mesh.SetVertices(v);
            _mesh.SetColors(c);
            _mesh.SetTriangles(t, 0);
        }

        private static float Inv(float a, float b, float iso)
        {
            return Mathf.Approximately(a, b) ? 0.5f : Mathf.Clamp01((iso - a) / (b - a));
        }

        private static void Seg(List<Vector3> v, List<Color32> c, List<int> t, Vector2 p, Vector2 q, int gx, int gy, float th, Color32 col)
        {
            // repère 1 x 0,6 (hauteur proportionnelle)
            Vector2 a = new Vector2(p.x / gx, p.y / gy * 0.6f), b = new Vector2(q.x / gx, q.y / gy * 0.6f);
            Vector2 d = b - a;
            float m = d.magnitude;
            if (m < 1e-6f) return;
            d /= m;
            Vector2 n = new Vector2(-d.y, d.x) * th;
            var e = col;
            e.a = 0;
            int k = v.Count;
            v.Add(a - n); v.Add(a); v.Add(a + n);
            v.Add(b - n); v.Add(b); v.Add(b + n);
            c.Add(e); c.Add(col); c.Add(e); c.Add(e); c.Add(col); c.Add(e);
            t.Add(k); t.Add(k + 1); t.Add(k + 4); t.Add(k); t.Add(k + 4); t.Add(k + 3);
            t.Add(k + 1); t.Add(k + 2); t.Add(k + 5); t.Add(k + 1); t.Add(k + 5); t.Add(k + 4);
        }

        public static void Draw(float alpha)
        {
            if (_mesh == null) Build();
            float w = Mathf.Max(Screen.width, Screen.height / 0.6f) * 1.06f;
            float dx = (Screen.width - w) * 0.5f + Mathf.Sin(Io.Time * 0.05f) * Screen.width * 0.012f;
            float dy = (Screen.height - w * 0.6f) * 0.5f + Mathf.Cos(Io.Time * 0.041f) * Screen.height * 0.012f;
            Canvas.DrawStatic(_mesh, Matrix4x4.TRS(new Vector3(dx, dy, 0f), Quaternion.identity, new Vector3(w, w, 1f)),
                new Color(Theme.Accent.r, Theme.Accent.g, Theme.Accent.b, 0.085f * alpha));
        }
    }
}

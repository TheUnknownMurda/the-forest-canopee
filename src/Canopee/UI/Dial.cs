using System.Collections.Generic;
using Canopee.Core;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>
    /// Navigation : une coupe de tronc posée contre le bord gauche. Chaque page est un quartier,
    /// et chaque mod allumé y éclaire un cerne : on voit d'un coup d'oeil ce qui est en marche.
    /// </summary>
    internal static class Dial
    {
        private static float _cx, _cy, _r;
        private static readonly List<Vector2> Pts = new List<Vector2>(96);

        /// <summary>Bord droit réservé au cadran, en unités.</summary>
        public static float Width { get { return 424f; } }

        // petits écarts entre familles de pages
        private static float GapAfter(int i)
        {
            return i == (int)Page.Camp || i == (int)Page.Chantier || i == (int)Page.Carte || i == (int)Page.Fantaisie ? 0.42f : 0f;
        }

        private static float Wobble(float a, float k)
        {
            return 1f + 0.013f * Mathf.Sin(3f * a + k * 0.8f + 1.1f) + 0.007f * Mathf.Sin(7f * a - k * 1.1f) + 0.0035f * Mathf.Sin(17f * a + k * 2.3f);
        }

        private static float EdgeX(float dy) { return _cx + Mathf.Sqrt(Mathf.Max(0f, _r * _r - dy * dy)); }

        private static void Wood()
        {
            // bois
            Canvas.Circle(_cx, _cy, _r + 9f, new Color(0.028f, 0.043f, 0.034f, 0.97f));
            Canvas.Sector(_cx, _cy, _r * 0.30f, _r, -1.35f, 1.35f, new Color(0.075f, 0.118f, 0.090f, 0.55f), new Color(0.052f, 0.082f, 0.062f, 0.4f));

            // cernes
            const int rings = 17;
            for (int i = 0; i < rings; i++)
            {
                float t = (float)i / (rings - 1);
                float rr = _r * Mathf.Lerp(0.50f, 0.965f, Mathf.Pow(t, 0.86f));
                float vis = -_cx / rr;
                if (vis >= 0.998f) continue;
                float half = Mathf.Acos(Mathf.Clamp(vis, -1f, 1f)) + 0.02f;
                int seg = Mathf.Clamp((int)(half * 34f), 14, 64);
                Pts.Clear();
                for (int s = 0; s <= seg; s++)
                {
                    float a = Mathf.Lerp(-half, half, (float)s / seg);
                    float q = rr * Wobble(a, i * 0.5f);
                    Pts.Add(new Vector2(_cx + Mathf.Cos(a) * q, _cy + Mathf.Sin(a) * q));
                }
                Canvas.Poly(Pts, i % 4 == 3 ? 1.5f : 1f, new Color(0.80f, 0.92f, 0.78f, (i % 4 == 3 ? 0.115f : 0.062f)), false);
            }

            // écorce
            Canvas.Arc(_cx, _cy, _r + 4f, -1.4f, 1.4f, 7f, new Color(0.115f, 0.145f, 0.112f, 1f));
            Canvas.Arc(_cx, _cy, _r + 8.5f, -1.4f, 1.4f, 1.2f, new Color(0.80f, 0.92f, 0.78f, 0.15f));
        }

        public static Page Draw(Page current, float open)
        {
            int n = Pages.Count;
            float total = n;
            for (int i = 0; i < n; i++) total += GapAfter(i);
            float step = Mathf.Min(55f, (Canvas.H - 130f) / total);
            _cy = Canvas.H * 0.5f;
            _r = Mathf.Max(380f, step * total * 0.5f + 92f);
            _cx = 226f - _r - (1f - open) * 120f;

            Canvas.Baked(1, (_cx.GetHashCode() * 31 ^ _cy.GetHashCode()) * 31 ^ _r.GetHashCode(), Wood);

            float y = _cy - step * total * 0.5f;
            Page pick = current;
            for (int i = 0; i < n; i++)
            {
                var p = (Page)i;
                float mid = y + step * 0.5f, y0 = y + 1.5f, y1 = y + step - 1.5f;
                y += step + step * GapAfter(i);
                float dy = mid - _cy;
                float a0 = Mathf.Asin(Mathf.Clamp((y0 - _cy) / _r, -1f, 1f)), a1 = Mathf.Asin(Mathf.Clamp((y1 - _cy) / _r, -1f, 1f));
                float ex = EdgeX(dy);
                var hit = new Rect(0f, y0, ex + 178f, y1 - y0);
                bool sel = p == current;
                bool over = Ui.Over(hit);
                int id = 9000 + i * 10;
                float s1 = Io.Anim(id, sel ? 1f : 0f, 13f), h = Io.Anim(id + 1, over ? 1f : 0f, 18f);
                if (Ui.Click(hit)) pick = p;

                float glow = Mathf.Max(s1, h * 0.35f);
                if (glow > 0.01f)
                    Canvas.Sector(_cx, _cy, _r * 0.52f, _r, a0, a1, Theme.A(Theme.Accent, 0f), Theme.A(Theme.Accent, 0.24f * glow));

                // cernes éclairés : un par mod allumé
                int on = Mods.ActiveOn(p);
                float lit = Io.Anim(id + 2, Mathf.Min(on, 9), 9f);
                for (int k = 0; k < Mathf.CeilToInt(lit); k++)
                {
                    float f = Mathf.Clamp01(lit - k);
                    float rr = _r - 11f - k * 9.5f;
                    Canvas.Arc(_cx, _cy, rr, a0 + 0.006f, a1 - 0.006f, 3.2f, Theme.A(Theme.Accent, f * (0.95f - k * 0.07f)));
                }

                // écorce marquée
                if (s1 > 0.01f) Canvas.Arc(_cx, _cy, _r + 4f, a0, a1, 7f, Theme.A(Theme.Accent, s1));

                // étiquette
                float lx = ex + 24f + s1 * 12f + h * 3f;
                if (s1 > 0.01f)
                {
                    float x0 = ex + 12f, x1 = lx - 5f;
                    if (x1 > x0 + 2f) Canvas.Line(x0, mid, Mathf.Lerp(x0, x1, s1), mid, 2f, Theme.A(Theme.Accent, s1));
                }
                Color c = Theme.Mix(Theme.Mix(Theme.A(Theme.Sub, 0.92f), Theme.Bone, h), Theme.Accent, s1);
                Icons.Draw(Pages.IconOf(p), lx + 11f, mid, 21f + s1 * 2f, c);
                float size = 15.5f + (s1 > 0.5f ? 2.5f : 0f);
                float w = Canvas.Text(Pages.NameOf(p), lx + 32f, mid, size, c, sel ? Face.Semi : Face.Regular);
                if (on > 0)
                {
                    string cnt = on.ToString();
                    Canvas.Text(cnt, lx + 32f + w + 9f, mid - 5f, 11.5f, Theme.Accent, Face.Semi);
                }
            }
            return pick;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Canopee.Lanceur
{
    /// <summary>Couleurs du menu, reprises ici.</summary>
    internal static class C
    {
        public static readonly Color Accent = Rgb(0xCBE563), OnAccent = Rgb(0x10160C), Bone = Rgb(0xF0EDE0), Sub = Rgb(0xB3BFB0), Mute = Rgb(0x8A998C),
            Faint = Rgb(0x5F6E63), Danger = Rgb(0xFF6B57), Ink = Rgb(0x080D0A), Sheet = Rgb(0x0C130F), Raise = Rgb(0x1B2720), Warn = Rgb(0xFFC15C);

        public static Color Rgb(int v) { return Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v); }

        public static Color A(Color c, double a) { return Color.FromArgb((byte)Math.Round(255 * Math.Max(0, Math.Min(1, a))), c.R, c.G, c.B); }

        public static SolidColorBrush B(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static SolidColorBrush B(Color c, double a) { return B(A(c, a)); }

        public static Pen P(Color c, double a, double w)
        {
            var p = new Pen(B(c, a), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            p.Freeze();
            return p;
        }
    }

    /// <summary>Icônes vectorielles, même langage que dans le menu du jeu (grille de 24).</summary>
    internal sealed class Icone : FrameworkElement
    {
        private static readonly Dictionary<string, string> Src = new Dictionary<string, string>
        {
            { "jouer", "p 7 4 20 12 7 20" }, { "fermer", "l 6 6 18 18;l 18 6 6 18" }, { "moins", "l 5 12 19 12" }, { "coche", "l 4.5 12.5 10 18 20 6.5" },
            { "info", "c 12 12 9;l 12 11 12 17;d 12 7.6 1.1" }, { "alerte", "p 12 3.5 22 20.5 2 20.5;l 12 10 12 15;d 12 17.6 1.1" },
            { "corbeille", "l 4 7 20 7;l 9 7 9 4 15 4 15 7;l 6 7 7 21 17 21 18 7;l 10 11 10 17;l 14 11 14 17" },
            { "dossier", "l 3 19 3 5 9 5 11.5 8 21 8 21 19 3 19" }, { "livre", "l 12 6 12 20;b 12 6 9 4 6 3.5 3 4;l 3 4 3 18;b 3 18 6 17.5 9 18 12 20;b 12 6 15 4 18 3.5 21 4;l 21 4 21 18;b 21 18 18 17.5 15 18 12 20" },
            { "caisse", "p 12 3 21 7.5 21 16.5 12 21 3 16.5 3 7.5;l 3 7.5 12 12 21 7.5;l 12 12 12 21" },
            { "courant", "l 12 3 12 12;a 12 13 8.2 -55 235" }, { "clavier", "r 2 6 20 13 2.5;l 6 10 6.6 10;l 10 10 10.6 10;l 14 10 14.6 10;l 18 10 18.4 10;l 7 15 17 15" },
            { "feuille", "b 4 20 3 9 10 3 21 3;b 21 3 21 14 15 21 4 20;l 4 20 14 10;l 9 15 9 10.5;l 12 12 16 12" },
            { "retour", "l 8 4 3 9 8 14;b 3 9 10 9 21 7 20 19" },
            { "attente", "c 12 12 8" }, { "encours", "c 12 12 8;d 12 12 3.4" },
            { "poser", "l 12 3.5 12 15;l 7 10.5 12 15.5 17 10.5;l 4 16.5 4 20.5 20 20.5 20 16.5" },
            { "disque", "r 4 4 16 16 2.5;l 8 4 8 9 16 9 16 4;r 8 13 8 7 1" }
        };

        private readonly string _name;
        private Brush _brush;
        private readonly double _w;

        public Icone(string name, double size, Brush brush, double weight)
        {
            _name = name;
            _brush = brush;
            _w = weight;
            Width = Height = size;
            IsHitTestVisible = false;
        }

        public Brush Couleur { get { return _brush; } set { _brush = value; InvalidateVisual(); } }

        protected override void OnRender(DrawingContext dc)
        {
            string src;
            if (!Src.TryGetValue(_name, out src)) return;
            double k = Width / 24.0;
            var pen = new Pen(_brush, _w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            foreach (string cmd in src.Split(';'))
            {
                var tok = cmd.Trim().Split(' ');
                var n = new double[tok.Length - 1];
                for (int i = 1; i < tok.Length; i++) n[i - 1] = double.Parse(tok[i], CultureInfo.InvariantCulture) * k;
                char op = tok[0][0];
                if (op == 'c') dc.DrawEllipse(null, pen, new Point(n[0], n[1]), n[2], n[2]);
                else if (op == 'd') dc.DrawEllipse(_brush, null, new Point(n[0], n[1]), n[2], n[2]);
                else if (op == 'r') dc.DrawRoundedRectangle(null, pen, new Rect(n[0], n[1], n[2], n[3]), n[4], n[4]);
                else
                {
                    var g = new StreamGeometry();
                    using (var c = g.Open())
                    {
                        if (op == 'b')
                        {
                            c.BeginFigure(new Point(n[0], n[1]), false, false);
                            c.BezierTo(new Point(n[2], n[3]), new Point(n[4], n[5]), new Point(n[6], n[7]), true, true);
                        }
                        else if (op == 'a')
                        {
                            double a0 = n[3] / k * Math.PI / 180, a1 = n[4] / k * Math.PI / 180;
                            for (int i = 0; i <= 40; i++)
                            {
                                double a = a0 + (a1 - a0) * i / 40;
                                var p = new Point(n[0] + Math.Cos(a) * n[2], n[1] + Math.Sin(a) * n[2]);
                                if (i == 0) c.BeginFigure(p, false, false); else c.LineTo(p, true, true);
                            }
                        }
                        else
                        {
                            c.BeginFigure(new Point(n[0], n[1]), op == 'f', op != 'l');
                            for (int i = 2; i + 1 < n.Length; i += 2) c.LineTo(new Point(n[i], n[i + 1]), true, true);
                        }
                    }
                    dc.DrawGeometry(op == 'f' ? _brush : null, pen, g);
                }
            }
        }
    }

    /// <summary>Courbes de niveau qui dérivent lentement au fond de la fenêtre.</summary>
    internal sealed class Courbes : FrameworkElement
    {
        private readonly Geometry _minor, _major;
        private readonly Pen _p1 = C.P(C.Accent, 0.055, 1), _p2 = C.P(C.Accent, 0.12, 1.2);

        public Courbes()
        {
            IsHitTestVisible = false;
            Build(out _minor, out _major);
        }

        private static double Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0;
            }
        }

        private static double Noise(double x, double y)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            double fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            double a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
        }

        private static void Build(out Geometry minor, out Geometry major)
        {
            const int gx = 150, gy = 96;
            const double cell = 8.2;
            var f = new double[gx + 1, gy + 1];
            for (int i = 0; i <= gx; i++)
                for (int j = 0; j <= gy; j++)
                    f[i, j] = (Noise(i * 0.034 + 3, j * 0.034 + 7) + 0.5 * Noise(i * 0.083 + 31, j * 0.083 + 5) + 0.14 * Noise(i * 0.22, j * 0.22)) / 1.64;
            var a = new StreamGeometry();
            var b = new StreamGeometry();
            using (var ca = a.Open())
            using (var cb = b.Open())
                for (int l = 0; l < 14; l++)
                {
                    double iso = 0.2 + 0.6 * l / 13;
                    var ctx = l % 5 == 0 ? cb : ca;
                    for (int i = 0; i < gx; i++)
                        for (int j = 0; j < gy; j++)
                        {
                            double p = f[i, j], q = f[i + 1, j], r = f[i + 1, j + 1], s = f[i, j + 1];
                            int code = (p > iso ? 1 : 0) | (q > iso ? 2 : 0) | (r > iso ? 4 : 0) | (s > iso ? 8 : 0);
                            if (code == 0 || code == 15) continue;
                            var pts = new List<Point>(4);
                            if ((p > iso) != (q > iso)) pts.Add(new Point((i + (iso - p) / (q - p)) * cell, j * cell));
                            if ((q > iso) != (r > iso)) pts.Add(new Point((i + 1) * cell, (j + (iso - q) / (r - q)) * cell));
                            if ((s > iso) != (r > iso)) pts.Add(new Point((i + (iso - s) / (r - s)) * cell, (j + 1) * cell));
                            if ((p > iso) != (s > iso)) pts.Add(new Point(i * cell, (j + (iso - p) / (s - p)) * cell));
                            for (int k = 0; k + 1 < pts.Count; k += 2)
                            {
                                ctx.BeginFigure(pts[k], false, false);
                                ctx.LineTo(pts[k + 1], true, false);
                            }
                        }
                }
            a.Freeze();
            b.Freeze();
            minor = a;
            major = b;
        }

        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawGeometry(null, _p1, _minor);
            dc.DrawGeometry(null, _p2, _major);
        }
    }

    /// <summary>La coupe de tronc : chaque cerne s'éclaire à mesure que Canopée s'éveille.</summary>
    internal sealed class Tronc : FrameworkElement
    {
        public static readonly DependencyProperty EveilProperty = DependencyProperty.Register("Eveil", typeof(double), typeof(Tronc),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SouffleProperty = DependencyProperty.Register("Souffle", typeof(double), typeof(Tronc),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double Eveil { get { return (double)GetValue(EveilProperty); } set { SetValue(EveilProperty, value); } }
        public double Souffle { get { return (double)GetValue(SouffleProperty); } set { SetValue(SouffleProperty, value); } }

        private const int Rings = 22;
        private readonly Geometry[] _ring = new Geometry[Rings];
        private readonly double _r;

        public Tronc(double radius)
        {
            _r = radius;
            Width = Height = radius * 2 + 30;
            IsHitTestVisible = false;
            for (int i = 0; i < Rings; i++) _ring[i] = Ring(RadiusOf(i), i);
        }

        private double RadiusOf(int i) { return _r * (0.055 + 0.91 * Math.Pow((double)i / (Rings - 1), 0.88)); }

        private static Geometry Ring(double r, double k)
        {
            var g = new StreamGeometry();
            const int n = 160;
            using (var c = g.Open())
                for (int i = 0; i <= n; i++)
                {
                    double a = Math.PI * 2 * i / n;
                    double q = r * (1 + 0.020 * Math.Sin(3 * a + k * 0.35 + 1.1) + 0.011 * Math.Sin(5 * a - k * 0.5) + 0.004 * Math.Sin(13 * a + k));
                    var p = new Point(Math.Cos(a) * q, Math.Sin(a) * q);
                    if (i == 0) c.BeginFigure(p, true, true); else c.LineTo(p, true, true);
                }
            g.Freeze();
            return g;
        }

        public void Animate(double to, double seconds)
        {
            BeginAnimation(EveilProperty, new DoubleAnimation(to, TimeSpan.FromSeconds(seconds)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }

        protected override void OnRender(DrawingContext dc)
        {
            double cx = Width / 2, cy = Height / 2, e = Eveil;
            dc.PushTransform(new TranslateTransform(cx, cy));
            // halo
            if (e > 0.01)
            {
                var halo = new RadialGradientBrush(C.A(C.Accent, 0.24 * e), C.A(C.Accent, 0));
                dc.DrawEllipse(halo, null, new Point(), _r * 1.06, _r * 1.06);
            }
            // bois
            var wood = new RadialGradientBrush();
            wood.GradientStops.Add(new GradientStop(C.Rgb(0x16241B), 0));
            wood.GradientStops.Add(new GradientStop(C.Rgb(0x0F1913), 0.6));
            wood.GradientStops.Add(new GradientStop(C.Rgb(0x0A110D), 1));
            dc.DrawGeometry(wood, null, Ring(_r * 0.99, Rings - 1));
            if (e > 0.01)
            {
                var glow = new RadialGradientBrush(C.A(C.Accent, (0.20 + 0.05 * Souffle) * e), C.A(C.Accent, 0));
                dc.DrawEllipse(glow, null, new Point(), _r * 0.96, _r * 0.96);
            }
            for (int i = 0; i < Rings; i++)
            {
                // éveil du coeur vers l'écorce
                double t = Math.Max(0, Math.Min(1, e * (Rings + 5) - i)), wave = 0.5 + 0.5 * Math.Sin(Souffle * Math.PI * 2 - i * 0.42);
                double lit = t * (0.34 + 0.40 * wave * wave), baseA = i % 4 == 3 ? 0.17 : 0.085;
                dc.DrawGeometry(null, C.P(C.Rgb(0xCDEBC7), baseA * (1 - t), i % 4 == 3 ? 1.6 : 1), _ring[i]);
                if (lit > 0.01) dc.DrawGeometry(null, C.P(C.Accent, lit, i % 4 == 3 ? 2.1 : 1.4), _ring[i]);
            }
            // fentes
            var crack = C.P(C.Ink, 0.75, 2.2);
            foreach (double a in new[] { 0.55, 2.35, 4.4 })
                dc.DrawLine(crack, new Point(Math.Cos(a) * _r * 0.55, Math.Sin(a) * _r * 0.55), new Point(Math.Cos(a + 0.05) * _r * 0.97, Math.Sin(a + 0.05) * _r * 0.97));
            // écorce
            dc.DrawGeometry(null, C.P(C.Rgb(0x223026), 1, 9), Ring(_r * 1.0, Rings - 1));
            dc.DrawGeometry(null, C.P(C.Rgb(0xCDEBC7), 0.16, 1.2), Ring(_r * 1.018, Rings - 1));
            if (e > 0.01) dc.DrawGeometry(null, C.P(C.Accent, 0.85 * Math.Max(0, e * 1.4 - 0.4), 2.4), Ring(_r * 1.018, Rings - 1));
            dc.Pop();
        }
    }
}

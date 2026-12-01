using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Canopee.Lanceur
{
    /// <summary>Le cadre commun au lanceur et à l'installateur : décor, boutons, interrupteurs.</summary>
    internal abstract class Cadre : Window
    {
        protected const double W = 980, H = 596, Marge = 26;
        protected static readonly FontFamily Titre = new FontFamily("Bahnschrift, Segoe UI"), Texte = new FontFamily("Segoe UI");

        protected readonly Tronc _tronc = new Tronc(330);
        protected readonly Grid _page = new Grid(), _voile = new Grid { Visibility = Visibility.Collapsed };
        private readonly TranslateTransform _drift;
        private bool _vivant;

        protected Cadre()
        {
            Title = "Canopée";
            Width = W + Marge * 2;
            Height = H + Marge * 2;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = Texte;
            Foreground = C.B(C.Bone);
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            try
            {
                using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("canopee.ico"))
                    if (s != null) Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            }
            catch (Exception) { }

            var bg = new LinearGradientBrush(C.Rgb(0x101A14), C.Rgb(0x070C09), 60);
            var frame = new Border { Margin = new Thickness(Marge), CornerRadius = new CornerRadius(18), Background = bg };
            frame.Effect = new DropShadowEffect { BlurRadius = 34, ShadowDepth = 5, Opacity = 0.6, Color = Colors.Black };
            var shell = new Grid { Margin = new Thickness(Marge), Clip = new RectangleGeometry(new Rect(0, 0, W, H), 18, 18) };

            var topo = new Courbes { RenderTransform = new TranslateTransform(-90, -70) };
            topo.CacheMode = new BitmapCache(1.0);
            _drift = (TranslateTransform)topo.RenderTransform;
            shell.Children.Add(new Canvas { Children = { topo } });
            var holder = new Canvas();
            Canvas.SetLeft(_tronc, -_tronc.Width / 2 - 62);
            Canvas.SetTop(_tronc, H / 2 - _tronc.Height / 2 + 12);
            holder.Children.Add(_tronc);
            shell.Children.Add(holder);

            shell.Children.Add(_page);
            shell.Children.Add(new Border { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), BorderBrush = C.B(C.Rgb(0xCDEBC7), 0.14), IsHitTestVisible = false });
            shell.Children.Add(_voile);

            var root = new Grid();
            root.Children.Add(frame);
            root.Children.Add(shell);
            Content = root;

            MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) try { DragMove(); } catch (InvalidOperationException) { } };
            StateChanged += (s, e) => Vivre();
        }

        // --- décor ---------------------------------------------------------------------------
        /// <summary>Le décor doit-il bouger ? Pas pendant la partie ni fenêtre réduite : le jeu garde toute la machine.</summary>
        protected virtual bool Anime { get { return WindowState != WindowState.Minimized; } }

        protected void Vivre()
        {
            bool on = Anime;
            if (_vivant == on) return;
            _vivant = on;
            if (!on)
            {
                _tronc.BeginAnimation(Tronc.SouffleProperty, null);
                _drift.BeginAnimation(TranslateTransform.XProperty, null);
                _drift.BeginAnimation(TranslateTransform.YProperty, null);
                return;
            }
            _tronc.BeginAnimation(Tronc.SouffleProperty, Lent(0, 1, 7, false));
            _drift.BeginAnimation(TranslateTransform.XProperty, Lent(-110, -70, 46, true));
            _drift.BeginAnimation(TranslateTransform.YProperty, Lent(-80, -50, 37, true));
        }

        private static DoubleAnimation Lent(double from, double to, double seconds, bool back)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds)) { AutoReverse = back, RepeatBehavior = RepeatBehavior.Forever };
            if (back) a.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
            Timeline.SetDesiredFrameRate(a, 24);
            return a;
        }

        /// <summary>Remplace cette fenêtre par une autre, au même endroit.</summary>
        protected void Passer(Window next)
        {
            Application.Current.MainWindow = next;
            next.WindowStartupLocation = WindowStartupLocation.Manual;
            next.Left = Left;
            next.Top = Top;
            next.Show();
            Close();
        }

        // --- petites pièces ------------------------------------------------------------------
        protected static TextBlock Txt(string s, double size, Color c, FontFamily f, FontWeight w)
        {
            return new TextBlock { Text = s, FontSize = size, Foreground = C.B(c), FontFamily = f, FontWeight = w, TextWrapping = TextWrapping.Wrap };
        }

        protected static TextBlock Txt(string s, double size, Color c) { return Txt(s, size, c, Texte, FontWeights.Normal); }

        protected enum Look { Plein, Doux, Nu, Rouge }

        protected FrameworkElement Bouton(string text, string icon, Look look, double height, bool enabled, Action click)
        {
            Color fill = look == Look.Plein ? C.Accent : look == Look.Rouge ? C.A(C.Danger, 0.16) : look == Look.Doux ? C.A(C.Bone, 0.065) : C.A(C.Bone, 0.0);
            Color over = look == Look.Plein ? C.Rgb(0xDDF285) : look == Look.Rouge ? C.A(C.Danger, 0.30) : C.A(C.Bone, 0.12);
            Color ink = look == Look.Plein ? C.OnAccent : look == Look.Rouge ? C.Rgb(0xFF9C8D) : look == Look.Nu ? C.Sub : C.Bone;
            var brush = new SolidColorBrush(fill);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            if (icon != null) row.Children.Add(new Icone(icon, height > 44 ? 21 : 16, C.B(ink), height > 44 ? 2.1 : 1.5) { Margin = new Thickness(0, 0, text == null ? 0 : (height > 44 ? 12 : 8), 0) });
            if (text != null)
                row.Children.Add(new TextBlock { Text = text, FontSize = height > 44 ? 17 : 13, FontWeight = FontWeights.SemiBold, Foreground = C.B(ink), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 1) });
            var b = new Border
            {
                Height = height, CornerRadius = new CornerRadius(height > 44 ? 13 : 9), Background = brush, Child = row, Padding = new Thickness(text == null ? 0 : (height > 44 ? 26 : 13), 0, text == null ? 0 : (height > 44 ? 28 : 13), 0),
                Cursor = enabled ? Cursors.Hand : Cursors.Arrow, Opacity = enabled ? 1 : 0.4, MinWidth = text == null ? height : 0, Focusable = enabled
            };
            if (look == Look.Doux) { b.BorderBrush = C.B(C.Rgb(0xCDEBC7), 0.13); b.BorderThickness = new Thickness(1); }
            if (look == Look.Rouge) { b.BorderBrush = C.B(C.Danger, 0.45); b.BorderThickness = new Thickness(1); }
            if (!enabled) return b;
            var scale = new ScaleTransform(1, 1);
            b.RenderTransformOrigin = new Point(0.5, 0.5);
            b.RenderTransform = scale;
            b.MouseEnter += (s, e) => brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(over, TimeSpan.FromSeconds(0.12)));
            b.MouseLeave += (s, e) =>
            {
                brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(fill, TimeSpan.FromSeconds(0.2)));
                scale.ScaleX = scale.ScaleY = 1;
            };
            b.MouseLeftButtonDown += (s, e) => { scale.ScaleX = scale.ScaleY = 0.975; e.Handled = true; };
            b.MouseLeftButtonUp += (s, e) =>
            {
                if (scale.ScaleX >= 1) return;
                scale.ScaleX = scale.ScaleY = 1;
                e.Handled = true;
                click();
            };
            b.KeyDown += (s, e) => { if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; click(); } };
            return b;
        }

        protected FrameworkElement Interrupteur(string title, string sub, bool on, bool enabled, Action<bool> change)
        {
            var track = new SolidColorBrush(on ? C.Accent : C.Rgb(0x1B2720));
            var knob = new TranslateTransform(on ? 20 : 0, 0);
            var sw = new Grid { Width = 46, Height = 26, VerticalAlignment = VerticalAlignment.Center };
            sw.Children.Add(new Border { CornerRadius = new CornerRadius(13), Background = track, BorderBrush = C.B(C.Rgb(0xCDEBC7), on ? 0 : 0.2), BorderThickness = new Thickness(1) });
            sw.Children.Add(new Ellipse { Width = 16, Height = 16, Fill = C.B(on ? C.OnAccent : C.Sub), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(5, 0, 0, 0), RenderTransform = knob });
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(Txt(title, 14.5, C.Bone, Texte, FontWeights.SemiBold));
            if (sub != null) texts.Children.Add(Txt(sub, 12.5, C.Mute));
            var g = new Grid { Background = Brushes.Transparent, Cursor = enabled ? Cursors.Hand : Cursors.Arrow, Opacity = enabled ? 1 : 0.45, Focusable = enabled };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(texts);
            Grid.SetColumn(sw, 1);
            g.Children.Add(sw);
            if (!enabled) return g;
            bool done = false;
            Action flip = () =>
            {
                if (done) return;
                done = true;
                knob.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(on ? 0 : 20, TimeSpan.FromSeconds(0.16)));
                track.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(on ? C.Rgb(0x1B2720) : C.Accent, TimeSpan.FromSeconds(0.16)));
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(170) };
                t.Tick += (s2, e2) => { t.Stop(); change(!on); };
                t.Start();
            };
            g.MouseLeftButtonDown += (s, e) => { e.Handled = true; flip(); };
            g.KeyDown += (s, e) => { if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; flip(); } };
            return g;
        }

        protected static Border Carte(UIElement child, Thickness pad)
        {
            return new Border
            {
                CornerRadius = new CornerRadius(13), Padding = pad, Child = child, Background = C.B(C.Sheet, 0.86), BorderThickness = new Thickness(1), BorderBrush = C.B(C.Rgb(0xCDEBC7), 0.10)
            };
        }

        protected static Border Trait(double above, double below)
        {
            return new Border { Height = 1, Background = C.B(C.Rgb(0xCDEBC7), 0.09), Margin = new Thickness(0, above, 0, below) };
        }

        protected static FrameworkElement Touche(string key, string what)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 22, 0) };
            p.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(5), Background = C.B(C.Rgb(0x26352B)), Padding = new Thickness(8, 1, 8, 2), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = key, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = C.B(C.Bone) }
            });
            p.Children.Add(new TextBlock { Text = what, FontSize = 12.5, Foreground = C.B(C.Mute), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            return p;
        }

        /// <summary>Un mot à la personne : ce qui a marché, ou ce qui coince.</summary>
        protected static Border Avis(string text, bool bad)
        {
            var n = new StackPanel { Orientation = Orientation.Horizontal };
            n.Children.Add(new Icone(bad ? "alerte" : "coche", 17, C.B(bad ? C.Warn : C.Accent), 1.6) { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 10, 0) });
            n.Children.Add(new TextBlock { Text = text, FontSize = 13, Foreground = C.B(C.Bone), TextWrapping = TextWrapping.Wrap, MaxWidth = 460 });
            var b = Carte(n, new Thickness(16, 11, 16, 12));
            b.Margin = new Thickness(0, 0, 0, 12);
            b.BorderBrush = C.B(bad ? C.Warn : C.Accent, 0.35);
            return b;
        }

        protected static FrameworkElement Pad(FrameworkElement e)
        {
            e.Margin = new Thickness(0, 0, 10, 8);
            return e;
        }

        // --- morceaux de page ----------------------------------------------------------------
        /// <summary>Langue, réduire, fermer.</summary>
        protected void Barre(Action rebuild)
        {
            var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 14, 14, 0) };
            if (rebuild != null) bar.Children.Add(Bouton(T.Fr ? "English" : "Français", null, Look.Nu, 32, true, () => { T.Fr = !T.Fr; rebuild(); }));
            bar.Children.Add(Bouton(null, "moins", Look.Nu, 32, true, () => WindowState = WindowState.Minimized));
            bar.Children.Add(Bouton(null, "fermer", Look.Nu, 32, true, Close));
            _page.Children.Add(bar);
        }

        protected StackPanel Colonne(string title, double size, string sub)
        {
            var col = new StackPanel { Margin = new Thickness(388, 34, 46, 52), VerticalAlignment = VerticalAlignment.Center };
            col.Children.Add(Txt(title, size, C.Bone, Titre, FontWeights.Normal));
            col.Children.Add(new TextBlock { Text = sub, FontSize = 15, Foreground = C.B(C.Sub), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 2, 0, 22) });
            _page.Children.Add(col);
            return col;
        }

        protected StackPanel Pied()
        {
            var f = new Grid { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(382, 0, 34, 20) };
            var left = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, MinHeight = 32 };
            f.Children.Add(left);
            f.Children.Add(new TextBlock { Text = Moteur.Version, FontSize = 12, Foreground = C.B(C.Faint), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            _page.Children.Add(f);
            return left;
        }

        protected static string Accroche
        {
            get { return T.S("Le trainer de The Forest : 241 mods, carte en direct, inventaire, bestiaire, chantier.", "The trainer for The Forest: 241 mods, live map, inventory, bestiary, building."); }
        }

        /// <summary>Demande le dossier du jeu. Faux si la personne renonce ; message rempli si ce n'est pas le bon.</summary>
        protected static bool ChoisirJeu(out string dir, out string wrong)
        {
            dir = wrong = null;
            using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = T.S("Dossier de The Forest", "The Forest folder"), ShowNewFolderButton = false })
            {
                if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return false;
                // le dossier du dessus (ou celui des données) a été choisi : on comprend quand même
                foreach (string c in new[] { d.SelectedPath, System.IO.Path.Combine(d.SelectedPath, "The Forest"), System.IO.Path.GetDirectoryName(d.SelectedPath) })
                    if (Steam.IsGame(c)) { dir = c; return true; }
                wrong = T.S("TheForest.exe n'est pas dans ce dossier.", "TheForest.exe is not in that folder.");
                return true;
            }
        }

        protected static string Explique(Exception e)
        {
            if (e is Refus) return e.Message;
            if (e is UnauthorizedAccessException)
                return T.S("Windows refuse d'écrire dans le dossier du jeu. Lance Canopée en administrateur, ou déplace le jeu hors de Program Files.", "Windows will not let Canopée write to the game folder. Run it as administrator, or move the game out of Program Files.");
            if (e is IOException && Moteur.Running) return T.S("Ferme d'abord The Forest.", "Close The Forest first.");
            return e.Message;
        }
    }
}

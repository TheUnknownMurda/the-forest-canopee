using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Canopee.Lanceur
{
    /// <summary>La fenêtre qui pose Canopée sur le PC, la met à jour ou la retire.</summary>
    internal sealed class Installateur : Cadre
    {
        internal enum Etape { Accueil, Pose, Fini, Retrait, Retire }

        private Etape _etape;
        private Etape _drawn = (Etape)(-1);
        private string _was = Installation.Presente;
        private bool _always = true, _desktop = true, _linkOk = true, _keep = true, _busy;
        private int _step;
        private string _note;
        private bool _noteBad;

        public Installateur(Etape start)
        {
            Title = T.S("Canopée · installation", "Canopée · setup");
            _etape = start;
            // une installation arrêtée en route n'a rien choisi : on repart des choix de départ
            if (_was != null && Moteur.Connu)
            {
                _always = Moteur.Etat == Etat.Permanent;
                _desktop = Installation.SurBureau;
            }
            Closing += (s, e) => { if (_busy) e.Cancel = true; };
            Build();
        }

        private void Build()
        {
            _page.Children.Clear();
            Vivre();
            bool fresh = _drawn != _etape;
            _drawn = _etape;
            Barre(_busy ? (Action)null : Build);
            StackPanel col;
            if (_etape == Etape.Accueil) col = Accueil();
            else if (_etape == Etape.Pose) col = Pose();
            else if (_etape == Etape.Fini) col = Fini();
            else if (_etape == Etape.Retrait) col = Retrait();
            else col = Retire();
            if (fresh) Entrer(col);
            _tronc.Animate(_etape == Etape.Fini ? 1 : _etape == Etape.Pose ? 0.14 + 0.29 * _step : _etape == Etape.Retire ? 0 : _was != null ? 0.5 : 0.14, _etape == Etape.Pose ? 0.5 : 1.1);
        }

        private static void Entrer(StackPanel col)
        {
            var shift = new TranslateTransform(0, 12);
            col.RenderTransform = shift;
            col.Opacity = 0;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            col.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.3)) { EasingFunction = ease });
            shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(12, 0, TimeSpan.FromSeconds(0.35)) { EasingFunction = ease });
        }

        // --- pages ---------------------------------------------------------------------------
        private StackPanel Accueil()
        {
            bool update = _was != null, game = Moteur.HasGame;
            var col = Colonne("Canopée", 60, update ? T.S("Canopée " + _was + " est déjà sur ce PC.", "Canopée " + _was + " is already on this PC.") : Accroche);

            var line = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.ColumnDefinitions.Add(new ColumnDefinition());
            line.Children.Add(Bouton(!update ? T.S("Installer", "Install") : _was == Moteur.Version ? T.S("Réparer", "Repair") : T.S("Passer à la " + Moteur.Version, "Update to " + Moteur.Version), "poser", Look.Plein, 58, true, Start));
            if (update)
            {
                var open = Bouton(T.S("Ouvrir Canopée", "Open Canopée"), null, Look.Doux, 58, true, () => Open(null));
                open.Margin = new Thickness(12, 0, 0, 0);
                open.HorizontalAlignment = HorizontalAlignment.Left;
                Grid.SetColumn(open, 1);
                line.Children.Add(open);
            }
            else
            {
                var side = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0) };
                side.Children.Add(Txt(T.S("Une seconde, sans droits d'administrateur", "One second, no administrator rights"), 13.5, C.Sub, Texte, FontWeights.SemiBold));
                side.Children.Add(Txt(T.S("Se retire en un clic, le jeu redevient comme avant.", "One click to remove, the game goes back as it was."), 12.5, C.Mute));
                Grid.SetColumn(side, 1);
                line.Children.Add(side);
            }
            col.Children.Add(line);
            if (_note != null) col.Children.Add(Avis(_note, _noteBad));

            var box = new StackPanel();
            box.Children.Add(Jeu(game));
            box.Children.Add(Trait(13, 12));
            box.Children.Add(Interrupteur(T.S("Toujours actif, même depuis Steam", "Always on, even from Steam"),
                T.S("Sinon, seulement en jouant d'ici. À couper avant un serveur protégé par VAC.", "Otherwise, only when playing from here. Turn it off before a VAC server."), _always && game, game, on => { _always = on; Build(); }));
            box.Children.Add(Trait(13, 12));
            box.Children.Add(Interrupteur(T.S("Raccourci sur le bureau", "Desktop shortcut"), null, _desktop, true, on => { _desktop = on; Build(); }));
            col.Children.Add(Carte(box, new Thickness(20, 15, 18, 15)));

            var foot = Pied();
            if (update) foot.Children.Add(Bouton(T.S("Désinstaller", "Uninstall"), "corbeille", Look.Nu, 32, true, () => Go(Etape.Retrait)));
            else foot.Children.Add(Bouton(T.S("Utiliser sans installer", "Use without installing"), null, Look.Nu, 32, true, () => { Programme.PrendreLanceur(); Passer(new Fenetre()); }));
            foot.Children.Add(Bouton("GitHub", "livre", Look.Nu, 32, true, () => Moteur.Open(Installation.Site)));
            return col;
        }

        private FrameworkElement Jeu(bool game)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(new Icone(game ? "coche" : "alerte", 19, C.B(game ? C.Accent : C.Warn), 1.8) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) });
            var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            t.Children.Add(Txt(game ? "The Forest" : T.S("The Forest est introuvable", "The Forest was not found"), 14.5, C.Bone, Texte, FontWeights.SemiBold));
            var sub = Txt(game ? Moteur.Game : T.S("Montre son dossier, ou installe quand même et fais-le plus tard.", "Show its folder, or install anyway and do it later."), 12.5, C.Mute);
            if (game)
            {
                sub.TextWrapping = TextWrapping.NoWrap;
                sub.TextTrimming = TextTrimming.CharacterEllipsis;
                sub.ToolTip = Moteur.Game;
            }
            t.Children.Add(sub);
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            var pick = Bouton(game ? T.S("Changer", "Change") : T.S("Choisir", "Choose"), "dossier", Look.Doux, 34, true, Pick);
            pick.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(pick, 2);
            g.Children.Add(pick);
            return g;
        }

        private StackPanel Pose()
        {
            var col = Colonne(_was != null ? T.S("Mise à jour", "Updating") : T.S("Installation", "Installing"), 52, T.S("Canopée prend racine…", "Canopée is taking root…"));
            var box = new StackPanel();
            string[] what = { T.S("Le lanceur et le mod", "The launcher and the mod"), T.S("Les raccourcis et l'entrée dans Windows", "Shortcuts and the Windows entry"), T.S("Le dossier du jeu", "The game folder") };
            for (int i = 0; i < what.Length; i++)
            {
                bool done = i < _step, now = i == _step;
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, i == 0 ? 0 : 12, 0, 0), Opacity = done || now ? 1 : 0.4 };
                row.Children.Add(new Icone(done ? "coche" : now ? "encours" : "attente", 18, C.B(done || now ? C.Accent : C.Sub), done ? 2 : 1.6) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 13, 0) });
                row.Children.Add(Txt(what[i], 15, done || now ? C.Bone : C.Mute, Texte, done || now ? FontWeights.SemiBold : FontWeights.Normal));
                box.Children.Add(row);
            }
            col.Children.Add(Carte(box, new Thickness(22, 20, 22, 22)));
            Pied();
            return col;
        }

        private StackPanel Fini()
        {
            bool game = Moteur.HasGame, on = Moteur.Etat == Etat.Permanent;
            var col = Colonne(T.S("C'est prêt", "All set"), 60,
                !game ? T.S("Ouvre Canopée et montre-lui le dossier de The Forest pour commencer.", "Open Canopée and show it The Forest's folder to start.")
                : on ? T.S("Lance The Forest comme d'habitude, depuis Steam ou d'ici : Canopée se charge avec lui.", "Start The Forest as usual, from Steam or from here: Canopée loads with it.")
                : T.S("Joue d'ici : Canopée se charge, puis tout redevient comme avant.", "Play from here: Canopée loads, then everything goes back as it was."));
            if (!_linkOk) col.Children.Add(Avis(T.S("Windows a refusé un raccourci. Tu retrouveras Canopée dans les applications de Windows.", "Windows refused a shortcut. You can find Canopée in the Windows apps list."), true));
            var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 18) };
            if (game) row.Children.Add(Pad(Bouton(T.S("Jouer maintenant", "Play now"), "jouer", Look.Plein, 58, true, () => Open("--jouer"))));
            row.Children.Add(Pad(Bouton(T.S("Ouvrir Canopée", "Open Canopée"), null, game ? Look.Doux : Look.Plein, 58, true, () => Open(null))));
            col.Children.Add(row);
            var box = new StackPanel();
            box.Children.Add(Ligne(T.S("Inser", "Insert"), T.S("ouvre et ferme le menu", "opens and closes the menu"), false));
            box.Children.Add(Ligne("X", T.S("maintenu : la roue rapide de tes favoris", "held: the quick wheel of your favourites"), true));
            box.Children.Add(Ligne(T.S("Fin", "End"), T.S("coupe tout d'un coup", "turns everything off at once"), true));
            col.Children.Add(Carte(box, new Thickness(20, 16, 18, 17)));
            Pied().Children.Add(Bouton(T.S("Fermer", "Close"), null, Look.Nu, 32, true, Close));
            return col;
        }

        private static FrameworkElement Ligne(string key, string what, bool gap)
        {
            var g = new Grid { Margin = new Thickness(0, gap ? 11 : 0, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(6), Background = C.B(C.Rgb(0x26352B)), Padding = new Thickness(10, 2, 10, 3), HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = key, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = C.B(C.Bone) }
            });
            var t = Txt(what, 14, C.Sub);
            t.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            return g;
        }

        private StackPanel Retrait()
        {
            var col = Colonne(T.S("Retirer Canopée ?", "Remove Canopée?"), 46,
                T.S("Le dossier du jeu redevient comme avant. Tes parties ne sont pas touchées. Tu peux garder tes réglages, profils et repères pour plus tard.",
                    "The game folder goes back as it was. Your saves are not touched. You can keep your settings, profiles and marks for later."));
            if (_note != null) col.Children.Add(Avis(_note, _noteBad));
            var row = new WrapPanel();
            row.Children.Add(Pad(Bouton(T.S("Garder mes réglages", "Keep my settings"), "disque", Look.Plein, 44, !_busy, () => Remove(true))));
            row.Children.Add(Pad(Bouton(T.S("Tout retirer", "Remove everything"), "corbeille", Look.Rouge, 44, !_busy, () => Remove(false))));
            row.Children.Add(Pad(Bouton(T.S("Annuler", "Cancel"), null, Look.Doux, 44, !_busy, () => { if (Programme.Retrait) Close(); else Go(Etape.Accueil); })));
            col.Children.Add(row);
            Pied();
            return col;
        }

        private StackPanel Retire()
        {
            var col = Colonne(T.S("C'est retiré", "Removed"), 54,
                _keep ? T.S("Le dossier du jeu est comme avant. Tes réglages t'attendent si tu reviens.", "The game folder is as it was. Your settings will be there if you come back.")
                : T.S("Le dossier du jeu est comme avant, et il ne reste rien de Canopée.", "The game folder is as it was, and nothing is left of Canopée."));
            col.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { Bouton(T.S("Fermer", "Close"), null, Look.Plein, 46, true, Close) } });
            Pied();
            return col;
        }

        // --- actions -------------------------------------------------------------------------
        private void Go(Etape e)
        {
            _note = null;
            _etape = e;
            Build();
        }

        private void Note(string s)
        {
            _note = s;
            _noteBad = true;
        }

        private void Pick()
        {
            string dir, wrong;
            if (!ChoisirJeu(out dir, out wrong)) return;
            _note = null;
            if (wrong != null) Note(wrong);
            else Moteur.Game = dir;
            Build();
        }

        /// <summary>Le travail se fait à côté, pour que la fenêtre reste vivante.</summary>
        private void Work(Action job, Action<Exception> then)
        {
            _busy = true;
            var t = new Thread(() =>
            {
                Exception err = null;
                try { job(); }
                catch (Exception e) { err = e; }
                Dispatcher.BeginInvoke((Action)(() => { _busy = false; then(err); }));
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
        }

        public void Start()
        {
            if (_busy) return;
            _note = null;
            _step = 0;
            _etape = Etape.Pose;
            Build();
            string game = Moteur.Game;
            bool always = _always, desktop = _desktop;
            Work(() =>
            {
                _linkOk = Installation.Poser(game, always, desktop, n =>
                {
                    // laisse à l'œil le temps de suivre
                    if (n > 0) Dispatcher.BeginInvoke((Action)(() => { _step = n; Build(); }));
                    Thread.Sleep(n == 3 ? 550 : 420);
                });
            }, err =>
            {
                if (err != null)
                {
                    Note(Explique(err));
                    _was = Installation.Presente;
                    _etape = Etape.Accueil;
                }
                else _etape = Etape.Fini;
                Build();
            });
        }

        private void Remove(bool keep)
        {
            if (_busy) return;
            _note = null;
            _keep = keep;
            Work(() => Installation.Enlever(keep), err =>
            {
                if (err != null) Note(Explique(err));
                else _etape = Etape.Retire;
                Build();
            });
            Build();
        }

        private void Open(string args)
        {
            try
            {
                Programme.RendreLanceur();
                Process.Start(new ProcessStartInfo(Installation.Exe, ((args ?? "") + Installation.Suite).Trim()) { UseShellExecute = false });
                Close();
            }
            catch (System.ComponentModel.Win32Exception e)
            {
                Note(e.Message);
                _etape = Etape.Accueil;
                Build();
            }
        }

        // --- captures (essais) ---------------------------------------------------------------
        public void Montre(string state)
        {
            if (state == "pose") { _etape = Etape.Pose; _step = 1; }
            else if (state == "fini") { _etape = Etape.Fini; }
            else if (state == "maj") { _was = "0.9.0"; _always = true; }
            else if (state == "deja") { _was = Moteur.Version; _always = true; }
            else if (state == "erreur") Note(T.S("Ferme d'abord The Forest.", "Close The Forest first."));
            else if (state == "retirer") _etape = Etape.Retrait;
            else if (state == "retire") _etape = Etape.Retire;
            else if (state == "installer") { Start(); return; }
            Build();
        }
    }
}

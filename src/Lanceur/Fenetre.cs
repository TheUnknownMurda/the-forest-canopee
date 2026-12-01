using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Canopee.Lanceur
{
    /// <summary>La fenêtre du lanceur.</summary>
    internal sealed class Fenetre : Cadre
    {
        private enum Phase { Pret, Lancement, EnJeu }

        private Phase _phase = Phase.Pret;
        private string _note;
        private bool _noteBad, _closing;
        private DateTime _launchAt;
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

        public Fenetre()
        {
            _timer.Tick += (s, e) => Watch();
            _timer.Start();
            Closing += (s, e) =>
            {
                if (_phase == Phase.Pret || _closing) return;
                // une partie est en cours : on attend sa fin en silence pour tout remettre en place
                e.Cancel = true;
                _closing = true;
                Hide();
            };
            Closed += (s, e) => _timer.Stop();
            Build(true);
        }

        protected override bool Anime { get { return _phase != Phase.EnJeu && base.Anime; } }

        /// <summary>On a rouvert Canopée alors qu'il tournait déjà : on montre cette fenêtre.</summary>
        public void Revenir()
        {
            _closing = false;
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        // --- page ----------------------------------------------------------------------------
        private void Build(bool first)
        {
            _page.Children.Clear();
            Vivre();
            bool game = Moteur.HasGame, always = Moteur.Etat == Etat.Permanent;
            _tronc.Animate(_phase == Phase.EnJeu ? 1 : always ? 0.8 : game ? 0.36 : 0.08, first ? 1.6 : 0.9);
            Barre(() => { Moteur.Save(); Build(false); });
            var col = Colonne("Canopée", 60, Accroche);

            if (!game)
            {
                if (_note != null) col.Children.Add(Avis(_note, _noteBad));
                var box = new StackPanel();
                box.Children.Add(Txt(T.S("The Forest est introuvable", "The Forest was not found"), 17, C.Bone, Texte, FontWeights.SemiBold));
                box.Children.Add(new TextBlock { Text = T.S("Montre le dossier où il est installé (celui qui contient TheForest.exe).", "Show the folder it is installed in (the one with TheForest.exe)."), FontSize = 13, Foreground = C.B(C.Mute), Margin = new Thickness(0, 4, 0, 16), TextWrapping = TextWrapping.Wrap });
                box.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { Bouton(T.S("Choisir le dossier", "Choose the folder"), "dossier", Look.Plein, 46, true, PickGame) } });
                col.Children.Add(Carte(box, new Thickness(22, 20, 22, 22)));
                Footer();
                return;
            }

            // bouton principal
            var line = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.ColumnDefinitions.Add(new ColumnDefinition());
            var play = Bouton(_phase == Phase.EnJeu ? T.S("The Forest est ouvert", "The Forest is running") : _phase == Phase.Lancement ? T.S("Steam démarre le jeu…", "Steam is starting the game…") : T.S("Jouer avec Canopée", "Play with Canopée"),
                _phase == Phase.EnJeu ? "coche" : _phase == Phase.Lancement ? null : "jouer", Look.Plein, 58, _phase == Phase.Pret, Play);
            if (_phase != Phase.Pret) play.Opacity = 0.75;
            line.Children.Add(play);
            var state = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0) };
            string st = _phase == Phase.EnJeu ? T.S("Inser ouvre le menu", "Insert opens the menu") : _phase == Phase.Lancement ? T.S("Choisis « Play » si une boîte s'ouvre", "Click \"Play\" if a box shows up")
                : always ? T.S("Actif à chaque lancement", "Active on every launch") : T.S("Actif pour cette partie seulement", "Active for this session only");
            state.Children.Add(Txt(st, 13.5, C.Sub, Texte, FontWeights.SemiBold));
            state.Children.Add(Txt(_phase == Phase.Pret && !always ? T.S("Tout est remis comme avant en quittant.", "Everything goes back as it was on exit.") : _phase == Phase.Pret ? T.S("Tu peux aussi lancer depuis Steam.", "You can also launch from Steam.") : T.S("Cette fenêtre peut rester ouverte.", "This window can stay open."), 12.5, C.Mute));
            Grid.SetColumn(state, 1);
            line.Children.Add(state);
            col.Children.Add(line);

            if (_note != null) col.Children.Add(Avis(_note, _noteBad));

            var options = new StackPanel();
            options.Children.Add(Interrupteur(T.S("Toujours actif, même depuis Steam", "Always on, even from Steam"),
                T.S("À couper avant de rejoindre un serveur protégé par VAC.", "Turn it off before joining a VAC-protected server."), always, _phase == Phase.Pret, SetAlways));
            var others = Moteur.OtherNames();
            if (others.Count > 0)
            {
                options.Children.Add(Trait(13, 12));
                options.Children.Add(Txt(T.S("Charger aussi tes autres mods", "Load your other mods too"), 14.5, C.Bone, Texte, FontWeights.SemiBold));
                var wrap = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
                foreach (string o in others) wrap.Children.Add(Pastille(o));
                options.Children.Add(wrap);
            }
            col.Children.Add(Carte(options, new Thickness(20, 15, 18, 16)));

            var keys = new WrapPanel { Margin = new Thickness(3, 16, 0, 0) };
            keys.Children.Add(Touche(T.S("Inser", "Insert"), T.S("menu", "menu")));
            keys.Children.Add(Touche("X", T.S("maintenir : roue rapide", "hold: quick wheel")));
            keys.Children.Add(Touche(T.S("Fin", "End"), T.S("tout couper", "all off")));
            col.Children.Add(keys);
            Footer();
        }

        private FrameworkElement Pastille(string name)
        {
            bool on = Moteur.OtherOn(name);
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new Icone(on ? "coche" : "caisse", 14, C.B(on ? C.OnAccent : C.Sub), on ? 2 : 1.4) { Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new TextBlock { Text = Path.GetFileNameWithoutExtension(name), FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = C.B(on ? C.OnAccent : C.Sub) });
            var b = new Border
            {
                CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 4, 13, 5), Margin = new Thickness(0, 0, 8, 0), Cursor = _phase == Phase.Pret ? Cursors.Hand : Cursors.Arrow, Child = row,
                Background = on ? C.B(C.Accent) : C.B(C.Bone, 0.05), BorderThickness = new Thickness(1), BorderBrush = C.B(C.Rgb(0xCDEBC7), on ? 0 : 0.16)
            };
            b.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (_phase != Phase.Pret) return;
                Moteur.SetOther(name, !on);
                Build(false);
            };
            return b;
        }

        private void Footer()
        {
            var left = Pied();
            if (Moteur.HasGame) left.Children.Add(Bouton(T.S("Dossier du jeu", "Game folder"), "dossier", Look.Nu, 32, true, () => Moteur.Open(Moteur.Game)));
            if (File.Exists(Moteur.LogFile)) left.Children.Add(Bouton(T.S("Journal", "Log"), "livre", Look.Nu, 32, true, () => Moteur.Open(Moteur.LogFile)));
            if (Installation.Ici || Moteur.HasGame) left.Children.Add(Bouton(T.S("Désinstaller", "Uninstall"), "corbeille", Look.Nu, 32, _phase == Phase.Pret, AskUninstall));
            if (Installation.Presente == null)
                left.Children.Add(Bouton(T.S("Installer sur ce PC", "Install on this PC"), "poser", Look.Nu, 32, _phase == Phase.Pret, () => Passer(new Installateur(Installateur.Etape.Accueil))));
        }

        // --- actions -------------------------------------------------------------------------
        private void Note(string s, bool bad)
        {
            _note = s;
            _noteBad = bad;
            Build(false);
        }

        private void Try(Action a)
        {
            try { a(); }
            catch (Exception e) { Note(Explique(e), true); }
        }

        public void Play()
        {
            Try(() =>
            {
                if (_phase != Phase.Pret || !Moteur.HasGame) return;
                if (Moteur.Running) { Note(T.S("The Forest est déjà ouvert : ferme-le, puis relance-le d'ici.", "The Forest is already running: close it, then start it from here."), true); return; }
                _note = null;
                Moteur.Activate(Moteur.Etat == Etat.Permanent);
                Moteur.Launch();
                _phase = Phase.Lancement;
                _launchAt = DateTime.UtcNow;
                Build(false);
            });
        }

        private void SetAlways(bool on)
        {
            Try(() =>
            {
                if (on) { Moteur.Activate(true); Note(T.S("C'est fait. Lance The Forest comme d'habitude.", "Done. Start The Forest as usual."), false); }
                else { Moteur.Deactivate(); Note(T.S("Coupé. Le dossier du jeu est comme avant.", "Off. The game folder is as it was."), false); }
            });
            Build(false);
        }

        private void Watch()
        {
            if (_phase == Phase.Lancement)
            {
                if (Moteur.Running) { _phase = Phase.EnJeu; Build(false); }
                else if ((DateTime.UtcNow - _launchAt).TotalSeconds > 180)
                {
                    _phase = Phase.Pret;
                    if (Moteur.Etat == Etat.Temporaire) Moteur.TryDeactivate();
                    if (_closing) { Application.Current.Shutdown(); return; }
                    Note(T.S("Le jeu ne s'est pas ouvert. Vérifie que Steam est connecté, puis réessaie.", "The game did not open. Check that Steam is signed in, then try again."), true);
                }
            }
            else if (_phase == Phase.EnJeu && !Moteur.Running)
            {
                _phase = Phase.Pret;
                bool ok = Moteur.Etat != Etat.Temporaire || Moteur.TryDeactivate();
                if (_closing) { Application.Current.Shutdown(); return; }
                Note(!ok ? T.S("Un fichier du jeu est encore occupé : rouvre Canopée dans un instant pour tout remettre en place.", "A game file is still busy: open Canopée again in a moment to put everything back.")
                    : Moteur.Etat == Etat.Permanent ? T.S("À bientôt dans la forêt.", "See you in the forest.") : T.S("À bientôt. Le dossier du jeu est comme avant.", "See you soon. The game folder is as it was."), !ok);
            }
        }

        private void PickGame()
        {
            string dir, wrong;
            if (!ChoisirJeu(out dir, out wrong)) return;
            if (wrong != null) { Note(wrong, true); return; }
            Moteur.Game = dir;
            Moteur.Save();
            _note = null;
            Build(false);
        }

        // --- désinstallation -----------------------------------------------------------------
        private void AskUninstall()
        {
            _voile.Children.Clear();
            _voile.Children.Add(new Border { Background = C.B(C.Ink, 0.78), CornerRadius = new CornerRadius(18) });
            var box = new StackPanel { Width = 430 };
            box.Children.Add(Txt(T.S("Retirer Canopée ?", "Remove Canopée?"), 21, C.Bone, Titre, FontWeights.Normal));
            box.Children.Add(new TextBlock
            {
                Text = T.S("Le dossier du jeu redevient comme avant. Tes parties ne sont pas touchées. Tu peux garder tes réglages, profils et repères pour plus tard.",
                    "The game folder goes back as it was. Your saves are not touched. You can keep your settings, profiles and marks for later."),
                FontSize = 13.5, Foreground = C.B(C.Sub), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 20)
            });
            var row = new WrapPanel();
            row.Children.Add(Pad(Bouton(T.S("Garder mes réglages", "Keep my settings"), "disque", Look.Plein, 40, true, () => Uninstall(true))));
            row.Children.Add(Pad(Bouton(T.S("Tout retirer", "Remove everything"), "corbeille", Look.Rouge, 40, true, () => Uninstall(false))));
            row.Children.Add(Pad(Bouton(T.S("Annuler", "Cancel"), null, Look.Doux, 40, true, () => _voile.Visibility = Visibility.Collapsed)));
            box.Children.Add(row);
            var card = Carte(box, new Thickness(28, 24, 28, 22));
            card.HorizontalAlignment = HorizontalAlignment.Center;
            card.VerticalAlignment = VerticalAlignment.Center;
            card.Background = C.B(C.Rgb(0x0D1510));
            _voile.Children.Add(card);
            _voile.Visibility = Visibility.Visible;
        }

        private void Uninstall(bool keep)
        {
            _voile.Visibility = Visibility.Collapsed;
            Try(() =>
            {
                if (Installation.Presente == null)
                {
                    Moteur.Uninstall(keep);
                    Note(T.S("Canopée est retiré. Tu peux supprimer ce programme.", "Canopée is removed. You can delete this program."), false);
                    return;
                }
                Installation.Enlever(keep);
                Passer(new Installateur(Installateur.Etape.Retire));
            });
        }

        // --- captures (essais) ---------------------------------------------------------------
        public void Montre(string state)
        {
            if (state == "jeu") _phase = Phase.EnJeu;
            else if (state == "lancement") _phase = Phase.Lancement;
            else if (state == "note") { _note = T.S("À bientôt. Le dossier du jeu est comme avant.", "See you soon. The game folder is as it was."); }
            else if (state == "retirer") AskUninstall();
            Build(true);
        }
    }
}

using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: AssemblyTitle("Canopée")]
[assembly: AssemblyDescription("Canopée, trainer pour The Forest")]
[assembly: AssemblyProduct("Canopée")]
[assembly: AssemblyCompany("TheUnknownMurda")]
[assembly: AssemblyVersion(Canopee.Lanceur.Moteur.Version + ".0")]
[assembly: AssemblyFileVersion(Canopee.Lanceur.Moteur.Version + ".0")]
// échelle juste sur chaque écran
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]

namespace Canopee.Lanceur
{
    /// <summary>
    /// Un seul programme : le lanceur, qui devient l'installateur quand son nom contient « Setup » ou « Install ».
    ///   --installer, --desinstaller [--garder]     avec --silencieux (ou /S) : sans fenêtre
    ///   --jeu X, --sans-raccourci, --sans-activer  choix de l'installation sans fenêtre
    ///   --jouer                                    démarre tout de suite la partie
    ///   --activer, --desactiver, --retirer         sans fenêtre, sans installer
    /// Codes de retour : 0 fait, 1 erreur, 2 jeu ouvert, 3 Canopée ouvert, 4 fichier retiré par l'antivirus.
    /// </summary>
    internal static class Programme
    {
        private static string[] _args;
        private static Mutex _launcher;
        private static EventWaitHandle _show;

        public static bool EstLanceur { get; private set; }
        public static bool Retrait { get; private set; }

        /// <summary>Un lanceur par dossier de travail.</summary>
        public static string NomLanceur
        {
            get { return "Canopee.Lanceur" + (Moteur.HomeDefaut ? "" : Moteur.Home.ToLowerInvariant().GetHashCode().ToString()); }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            _args = args;
            string home = Arg("--dossier"), game = Arg("--jeu"), shot = Arg("--capture"), lang = Arg("--langue");
            bool silent = Has("--silencieux") || Has("/s") || Has("/silent") || Has("/verysilent");
            try
            {
                // --essai X : tout dans un dossier à part ; --dossier X : autre dossier de travail (essais et dépannage)
                if (Arg("--essai") != null) Installation.Essai(Arg("--essai"));
                else if (home != null) Moteur.Home = Path.GetFullPath(home);
                Moteur.Load();
                if (game != null) Moteur.Game = Path.GetFullPath(game);
                if (lang != null) T.Fr = lang == "fr";
                Retrait = Has("--desinstaller");
                bool setup = Has("--installer") || Retrait || (NomInstallateur && !Installation.Ici);

                // commandes sans fenêtre
                if (Has("--activer")) { Moteur.Activate(true); return 0; }
                if (Has("--desactiver")) { Moteur.Deactivate(); return 0; }
                if (Has("--retirer")) { Moteur.Uninstall(Has("--garder")); return 0; }
                if (Arg("--autre") != null) { Moteur.SetOther(Arg("--autre"), !Has("--sans")); return 0; }
                if (setup && silent)
                {
                    if (Retrait) Installation.Enlever(Has("--garder"));
                    else if (!Installation.Poser(Moteur.Game, !Has("--sans-activer"), !Has("--sans-raccourci"), n => { })) return 1;
                    return 0;
                }
                return Ouvrir(setup, shot);
            }
            catch (Exception e)
            {
                var r = e as Refus;
                if (silent || (args.Length > 0 && shot == null && !Retrait)) Console.Error.WriteLine(r != null ? r.Message : e.ToString());
                else MessageBox.Show(e.Message, "Canopée");
                return r != null ? r.Code : 1;
            }
        }

        private static int Ouvrir(bool setup, string shot)
        {
            // une seule fenêtre de chaque sorte ; rouvrir le lanceur ramène celle qui existe
            bool alone = true;
            Mutex mine = null;
            if (shot == null)
            {
                if (setup) mine = new Mutex(true, NomLanceur.Replace("Lanceur", "Installateur"), out alone);
                else alone = PrendreLanceur();
            }
            if (!alone)
            {
                EventWaitHandle ev;
                if (!setup && EventWaitHandle.TryOpenExisting(NomLanceur + ".Montrer", out ev)) using (ev) ev.Set();
                return 0;
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show(e.Exception.Message, "Canopée");
                e.Handled = true;
            };
            Window w;
            if (setup) w = new Installateur(Retrait ? Installateur.Etape.Retrait : Installateur.Etape.Accueil);
            else
            {
                Installation.Menage();
                w = new Fenetre();
            }
            if (shot != null) Capturer(app, w, shot);
            // --jouer : démarre tout de suite (pour un raccourci)
            else if (!setup && Has("--jouer")) w.Loaded += (s, e) => ((Fenetre)w).Play();
            int code = app.Run(w);
            if (mine != null) mine.Dispose();
            return code;
        }

        /// <summary>Cette fenêtre devient le lanceur. Faux s'il est déjà ouvert ailleurs.</summary>
        public static bool PrendreLanceur()
        {
            if (EstLanceur) return true;
            bool alone;
            var m = new Mutex(true, NomLanceur, out alone);
            if (!alone) { m.Dispose(); return false; }
            _launcher = m;
            EstLanceur = true;
            _show = new EventWaitHandle(false, EventResetMode.AutoReset, NomLanceur + ".Montrer");
            ThreadPool.RegisterWaitForSingleObject(_show, (s, timeout) =>
            {
                var app = Application.Current;
                if (app == null) return;
                app.Dispatcher.BeginInvoke((Action)(() =>
                {
                    var f = app.MainWindow as Fenetre;
                    if (f != null) f.Revenir();
                }));
            }, null, -1, false);
            return true;
        }

        /// <summary>Laisse la place au lanceur installé qu'on va ouvrir.</summary>
        public static void RendreLanceur()
        {
            if (!EstLanceur) return;
            EstLanceur = false;
            _show.Dispose();
            _launcher.Dispose();
        }

        // --- captures (essais) ---------------------------------------------------------------
        private static void Capturer(Application app, Window w, string path)
        {
            string state = Arg("--etat");
            var i = w as Installateur;
            if (i != null) i.Montre(state);
            else ((Fenetre)w).Montre(state);
            w.ShowInTaskbar = false;
            w.ShowActivated = false;
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            w.Left = -5000;
            w.Top = 100;
            w.Loaded += (s, e) =>
            {
                string secs = Arg("--apres");
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(secs == null ? 2.2 : double.Parse(secs, System.Globalization.CultureInfo.InvariantCulture)) };
                t.Tick += (s2, e2) =>
                {
                    t.Stop();
                    Image(app.MainWindow, path);
                    app.Shutdown();
                };
                t.Start();
            };
        }

        private static void Image(Window w, string path)
        {
            const double k = 1.5;
            var root = (FrameworkElement)w.Content;
            var bmp = new RenderTargetBitmap((int)(root.ActualWidth * k), (int)(root.ActualHeight * k), 96 * k, 96 * k, PixelFormats.Pbgra32);
            bmp.Render(root);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var f = File.Create(path)) enc.Save(f);
        }

        // --- ligne de commande ---------------------------------------------------------------
        private static bool NomInstallateur
        {
            get
            {
                string n = Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location).ToLowerInvariant();
                return n.Contains("setup") || n.Contains("install");
            }
        }

        private static bool Has(string name)
        {
            foreach (string a in _args) if (a.Equals(name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string Arg(string name)
        {
            for (int i = 0; i + 1 < _args.Length; i++) if (_args[i].Equals(name, StringComparison.OrdinalIgnoreCase)) return _args[i + 1];
            return null;
        }
    }
}

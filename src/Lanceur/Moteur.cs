using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Canopee.Lanceur
{
    /// <summary>Textes en deux langues.</summary>
    internal static class T
    {
        public static bool Fr = true;

        public static string S(string fr, string en) { return Fr ? fr : en; }
    }

    /// <summary>Retrouve Steam et le jeu.</summary>
    internal static class Steam
    {
        public const string AppId = "242760";

        public static string Root()
        {
            string p = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (string.IsNullOrEmpty(p)) p = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string;
            if (string.IsNullOrEmpty(p)) return null;
            p = p.Replace('/', '\\');
            return Directory.Exists(p) ? p : null;
        }

        public static string Exe()
        {
            string r = Root();
            if (r == null) return null;
            string e = Path.Combine(r, "steam.exe");
            return File.Exists(e) ? e : null;
        }

        private static IEnumerable<string> Libraries()
        {
            string r = Root();
            if (r == null) yield break;
            yield return r;
            string vdf = Path.Combine(r, @"steamapps\libraryfolders.vdf");
            if (!File.Exists(vdf)) yield break;
            string text = "";
            try { text = File.ReadAllText(vdf); }
            catch (IOException) { }
            foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
            {
                string p = m.Groups[1].Value.Replace("\\\\", "\\");
                if (Directory.Exists(p)) yield return p;
            }
        }

        public static string FindGame()
        {
            foreach (string lib in Libraries())
            {
                string apps = Path.Combine(lib, "steamapps");
                string dir = "The Forest";
                string acf = Path.Combine(apps, "appmanifest_" + AppId + ".acf");
                if (File.Exists(acf))
                {
                    try
                    {
                        var m = Regex.Match(File.ReadAllText(acf), "\"installdir\"\\s+\"([^\"]+)\"");
                        if (m.Success) dir = m.Groups[1].Value;
                    }
                    catch (IOException) { }
                }
                string g = Path.Combine(Path.Combine(apps, "common"), dir);
                if (IsGame(g)) return g;
            }
            return null;
        }

        public static bool IsGame(string g)
        {
            return !string.IsNullOrEmpty(g) && File.Exists(Path.Combine(g, "TheForest.exe")) && Directory.Exists(Path.Combine(g, @"TheForest_Data\Managed"));
        }

        /// <summary>Le jeu est-il dans une bibliothèque Steam ?</summary>
        public static bool Owns(string game)
        {
            return game != null && File.Exists(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(game)), "appmanifest_" + AppId + ".acf"));
        }
    }

    internal enum Etat { Inactif, Temporaire, Permanent }

    /// <summary>
    /// Pose et retire Canopée. Tout vit dans un dossier à part (AppData\Local\Canopee) ; le dossier du jeu
    /// ne reçoit que deux petits fichiers, winhttp.dll et doorstop_config.ini. Ce qui s'y trouvait avant est
    /// mis de côté, puis remis en place.
    /// </summary>
    internal static class Moteur
    {
        public const string Version = "1.0.0";
        private const string Marque = "# Canopee";

        private static readonly string Defaut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Canopee");
        public static string Home = Defaut;
        public static bool HomeDefaut { get { return Home == Defaut; } }
        public static string Game;
        public static Etat Etat;
        private static bool _hadDll, _hadIni;
        private static readonly List<string> _others = new List<string>();

        private static string Dll { get { return Path.Combine(Home, "winhttp.dll"); } }
        private static string Core { get { return Path.Combine(Home, @"BepInEx\core"); } }
        private static string Preloader { get { return Path.Combine(Core, "BepInEx.Preloader.dll"); } }
        private static string Plugins { get { return Path.Combine(Home, @"BepInEx\plugins"); } }
        private static string Backup { get { return Path.Combine(Home, "sauvegarde"); } }
        private static string StateFile { get { return Path.Combine(Home, "etat.txt"); } }
        public static string LogFile { get { return Path.Combine(Home, @"BepInEx\LogOutput.log"); } }
        private static string GameDll { get { return Path.Combine(Game, "winhttp.dll"); } }
        private static string GameIni { get { return Path.Combine(Game, "doorstop_config.ini"); } }

        public static bool HasGame { get { return Steam.IsGame(Game); } }

        /// <summary>Des choix ont déjà été enregistrés ici.</summary>
        public static bool Connu { get { return File.Exists(StateFile); } }

        // --- démarrage -----------------------------------------------------------------------
        public static void Load()
        {
            T.Fr = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
            if (File.Exists(StateFile))
                foreach (string l in File.ReadAllLines(StateFile, Encoding.UTF8))
                {
                    int p = l.IndexOf('=');
                    if (p <= 0) continue;
                    string k = l.Substring(0, p), v = l.Substring(p + 1);
                    if (k == "jeu") Game = v;
                    else if (k == "etat") Etat = v == "permanent" ? Etat.Permanent : v == "temporaire" ? Etat.Temporaire : Etat.Inactif;
                    else if (k == "avaitDll") _hadDll = v == "1";
                    else if (k == "avaitIni") _hadIni = v == "1";
                    else if (k == "langue") T.Fr = v == "fr";
                    else if (k == "autres") { _others.Clear(); foreach (string s in v.Split('|')) if (s.Length > 0) _others.Add(s); }
                }
            if (!HasGame) Game = Steam.FindGame();
            // le lanceur ou le PC s'est arrêté pendant une partie : on remet en place
            if (Etat == Etat.Temporaire && !Running) TryDeactivate();
            // quelqu'un d'autre a repris la place (Steam, un autre outil) : on ne prétend plus être actif
            if (Etat == Etat.Permanent && HasGame && !OurIni()) { Etat = Etat.Inactif; Save(); }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Home);
                File.WriteAllLines(StateFile, new[]
                {
                    "jeu=" + Game,
                    "etat=" + (Etat == Etat.Permanent ? "permanent" : Etat == Etat.Temporaire ? "temporaire" : "inactif"),
                    "avaitDll=" + (_hadDll ? "1" : "0"),
                    "avaitIni=" + (_hadIni ? "1" : "0"),
                    "langue=" + (T.Fr ? "fr" : "en"),
                    "autres=" + string.Join("|", _others.ToArray())
                }, new UTF8Encoding(false));
            }
            catch (IOException) { }
        }

        // --- fichiers de Canopée -------------------------------------------------------------
        /// <summary>Déballe ce que contient le lanceur, si c'est nouveau.</summary>
        public static void Extract()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("charge.zip"))
            {
                if (s == null) throw new InvalidOperationException("charge.zip");
                using (var zip = new ZipArchive(s, ZipArchiveMode.Read))
                    foreach (var e in zip.Entries)
                    {
                        if (e.Name.Length == 0) continue;
                        string dst = Path.Combine(Home, e.FullName.Replace('/', '\\'));
                        byte[] data;
                        using (var ms = new MemoryStream())
                        using (var es = e.Open())
                        {
                            es.CopyTo(ms);
                            data = ms.ToArray();
                        }
                        if (File.Exists(dst) && Same(File.ReadAllBytes(dst), data)) continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        File.WriteAllBytes(dst, data);
                    }
            }
        }

        /// <summary>Premier fichier qui manque après le déballage (un antivirus peut en retirer un), ou rien.</summary>
        public static string Manque()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("charge.zip"))
            using (var zip = new ZipArchive(s, ZipArchiveMode.Read))
                foreach (var e in zip.Entries)
                    if (e.Name.Length > 0 && !File.Exists(Path.Combine(Home, e.FullName.Replace('/', '\\')))) return e.Name;
            return null;
        }

        public static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static bool SameFile(string a, string b)
        {
            return File.Exists(a) && File.Exists(b) && new FileInfo(a).Length == new FileInfo(b).Length && Same(File.ReadAllBytes(a), File.ReadAllBytes(b));
        }

        private static bool OurIni()
        {
            try { return File.Exists(GameIni) && File.ReadAllText(GameIni).StartsWith(Marque, StringComparison.Ordinal); }
            catch (IOException) { return false; }
        }

        public static bool Installed { get { return HasGame && OurIni() && File.Exists(GameDll); } }

        // --- pose et retrait -----------------------------------------------------------------
        public static void Activate(bool always)
        {
            Extract();
            if (!OurIni())
            {
                // ce qui était là avant est mis de côté
                Directory.CreateDirectory(Backup);
                _hadDll = File.Exists(GameDll);
                if (_hadDll) File.Copy(GameDll, Path.Combine(Backup, "winhttp.dll"), true);
                _hadIni = File.Exists(GameIni);
                if (_hadIni) File.Copy(GameIni, Path.Combine(Backup, "doorstop_config.ini"), true);
            }
            if (!SameFile(GameDll, Dll)) File.Copy(Dll, GameDll, true);
            string text = string.Join("\r\n", new[]
            {
                Marque + " : ce fichier est retire quand on coupe Canopee ; l'ancien est garde de cote.",
                "[General]", "enabled = true", "target_assembly = " + Preloader, "redirect_output_log = false", "boot_config_override =", "ignore_disable_switch = false",
                "[UnityMono]", "dll_search_path_override =", "debug_enabled = false", "debug_address = 127.0.0.1:10000", "debug_suspend = false", ""
            });
            // un nom d'utilisateur accentué : le chargeur ne relit bien que de l'Unicode
            bool ascii = true;
            foreach (char c in Preloader) if (c > 126) ascii = false;
            File.WriteAllText(GameIni, text, ascii ? (Encoding)new UTF8Encoding(false) : Encoding.Unicode);
            Etat = always ? Etat.Permanent : Etat.Temporaire;
            Save();
            LinkOthers();
        }

        public static void Deactivate()
        {
            if (HasGame && OurIni())
            {
                if (File.Exists(GameDll) && SameFile(GameDll, Dll))
                {
                    string old = Path.Combine(Backup, "winhttp.dll");
                    if (!_hadDll) File.Delete(GameDll);
                    else if (File.Exists(old) && !SameFile(old, GameDll)) File.Copy(old, GameDll, true);
                }
                string ini = Path.Combine(Backup, "doorstop_config.ini");
                if (_hadIni && File.Exists(ini)) File.Copy(ini, GameIni, true);
                else File.Delete(GameIni);
            }
            Etat = Etat.Inactif;
            Save();
        }

        public static bool TryDeactivate()
        {
            for (int i = 0; i < 12; i++)
            {
                try { Deactivate(); return true; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                System.Threading.Thread.Sleep(250);
            }
            return false;
        }

        /// <summary>Retire tout. keep : garder les réglages, profils et la carte.</summary>
        public static void Uninstall(bool keep)
        {
            Deactivate();
            // d'abord les liens vers d'autres mods, pour ne jamais effacer ce qu'ils montrent
            if (Directory.Exists(Plugins))
                foreach (string l in Directory.GetDirectories(Plugins, "autre-*")) Unlink(Path.GetFileName(l).Substring(6));
            foreach (string d in new[] { @"BepInEx\core", @"BepInEx\plugins", @"BepInEx\cache", @"BepInEx\patchers", "sauvegarde" })
            {
                string p = Path.Combine(Home, d);
                if (Directory.Exists(p)) Directory.Delete(p, true);
            }
            foreach (string f in new[] { "winhttp.dll", "etat.txt", "LICENCES.txt", "LGPL-2.1.txt", @"BepInEx\LogOutput.log" })
            {
                string p = Path.Combine(Home, f);
                if (File.Exists(p)) File.Delete(p);
            }
            if (!keep && Directory.Exists(Home)) Directory.Delete(Home, true);
        }

        // --- autres mods déjà présents dans le jeu --------------------------------------------
        private static string GamePlugins { get { return Path.Combine(Game ?? "", @"BepInEx\plugins"); } }

        public static List<string> OtherNames()
        {
            var l = new List<string>();
            if (!HasGame || !Directory.Exists(GamePlugins)) return l;
            foreach (string d in Directory.GetDirectories(GamePlugins))
            {
                string n = Path.GetFileName(d);
                if (n.Equals("Canopee", StringComparison.OrdinalIgnoreCase)) continue;
                if (Directory.GetFiles(d, "*.dll", SearchOption.AllDirectories).Length > 0) l.Add(n);
            }
            foreach (string f in Directory.GetFiles(GamePlugins, "*.dll")) l.Add(Path.GetFileName(f));
            l.Sort(StringComparer.CurrentCultureIgnoreCase);
            return l;
        }

        public static bool OtherOn(string name) { return _others.Contains(name); }

        public static void SetOther(string name, bool on)
        {
            _others.Remove(name);
            if (on) _others.Add(name);
            Save();
            LinkOthers();
        }

        private static string LinkOf(string name) { return Path.Combine(Plugins, "autre-" + name); }

        /// <summary>Relie les mods choisis au dossier de Canopée (lien de dossier, ou copie d'une DLL seule).</summary>
        private static void LinkOthers()
        {
            foreach (string n in OtherNames())
            {
                try
                {
                    string src = Path.Combine(GamePlugins, n), dst = LinkOf(n);
                    if (!OtherOn(n)) { Unlink(n); continue; }
                    Directory.CreateDirectory(Plugins);
                    if (File.Exists(src)) { Directory.CreateDirectory(dst); File.Copy(src, Path.Combine(dst, n), true); }
                    else if (!Directory.Exists(dst)) Run("cmd.exe", "/c mklink /J \"" + dst + "\" \"" + src + "\"");
                    // leurs réglages suivent, la première fois
                    string cfg = Path.Combine(Game, @"BepInEx\config"), mine = Path.Combine(Home, @"BepInEx\config");
                    if (!Directory.Exists(cfg)) continue;
                    Directory.CreateDirectory(mine);
                    foreach (string f in Directory.GetFiles(cfg, "*.cfg"))
                    {
                        string t = Path.Combine(mine, Path.GetFileName(f));
                        if (!File.Exists(t) && !Path.GetFileName(f).Equals("BepInEx.cfg", StringComparison.OrdinalIgnoreCase)) File.Copy(f, t);
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static void Unlink(string name)
        {
            string dst = LinkOf(name);
            if (!Directory.Exists(dst)) return;
            bool link = (File.GetAttributes(dst) & FileAttributes.ReparsePoint) != 0;
            // un lien s'enlève sans toucher à ce qu'il montre
            Directory.Delete(dst, !link);
        }

        private static void Run(string exe, string args)
        {
            using (var p = Process.Start(new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false }))
                p.WaitForExit(5000);
        }

        // --- jeu -----------------------------------------------------------------------------
        public static bool Running
        {
            get
            {
                foreach (string n in new[] { "TheForest", "TheForest32", "TheForestVR" })
                {
                    var l = Process.GetProcessesByName(n);
                    foreach (var p in l) p.Dispose();
                    if (l.Length > 0) return true;
                }
                return false;
            }
        }

        public static void Launch()
        {
            string steam = Steam.Exe();
            if (steam != null && Steam.Owns(Game)) Process.Start(new ProcessStartInfo(steam, "-applaunch " + Steam.AppId) { UseShellExecute = false });
            else Process.Start(new ProcessStartInfo(Path.Combine(Game, "TheForest.exe")) { WorkingDirectory = Game, UseShellExecute = false });
        }

        public static void Open(string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { }
        }
    }
}

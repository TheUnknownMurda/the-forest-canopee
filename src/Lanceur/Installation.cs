using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace Canopee.Lanceur
{
    /// <summary>Un empêchement à dire tel quel à la personne.</summary>
    internal sealed class Refus : Exception
    {
        public readonly int Code;

        public Refus(int code, string message) : base(message) { Code = code; }
    }

    /// <summary>
    /// Pose Canopée sur le PC comme n'importe quel programme, pour la personne connectée et sans droits d'administrateur :
    /// le lanceur dans AppData\Local\Programs\Canopee, deux raccourcis, et une entrée dans les applications de Windows.
    /// </summary>
    internal static class Installation
    {
        public const string Site = "https://github.com/TheUnknownMurda/the-forest-canopee";
        private const string Nom = "Canopée", Fichier = "Canopee.exe";

        private static string _dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Canopee");
        private static string _desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        private static string _menu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        private static string _key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Canopee";
        private static string _suffix = "";

        /// <summary>Essais : tout se passe dans un dossier à part, rien ne touche au reste du PC.</summary>
        public static void Essai(string root)
        {
            root = Path.GetFullPath(root);
            _dir = Path.Combine(root, @"programmes\Canopee");
            _desk = Path.Combine(root, "bureau");
            _menu = Path.Combine(root, "menu");
            _key = @"Software\Canopee-essai";
            _suffix = " --essai \"" + root + "\"";
            Moteur.Home = Path.Combine(root, "donnees");
        }

        public static string Suite { get { return _suffix; } }
        public static string Exe { get { return Path.Combine(_dir, Fichier); } }
        private static string Self { get { return Assembly.GetExecutingAssembly().Location; } }
        private static string Bureau { get { return Path.Combine(_desk, Nom + ".lnk"); } }
        private static string Demarrer { get { return Path.Combine(_menu, Nom + ".lnk"); } }

        /// <summary>Ce programme est-il celui qui est installé ?</summary>
        public static bool Ici { get { return string.Equals(Path.GetFullPath(Self), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); } }

        /// <summary>Version installée, ou rien.</summary>
        public static string Presente
        {
            get
            {
                try
                {
                    if (!File.Exists(Exe)) return null;
                    var v = FileVersionInfo.GetVersionInfo(Exe);
                    return v.FileMajorPart + "." + v.FileMinorPart + "." + v.FileBuildPart;
                }
                catch (IOException) { return null; }
            }
        }

        public static bool SurBureau { get { return File.Exists(Bureau); } }

        /// <summary>Le jeu et le lanceur doivent être fermés : ils tiennent les fichiers à remplacer.</summary>
        private static void Verifier()
        {
            if (Moteur.Running) throw new Refus(2, T.S("Ferme d'abord The Forest.", "Close The Forest first."));
            Mutex m;
            if (Programme.EstLanceur || !Mutex.TryOpenExisting(Programme.NomLanceur, out m)) return;
            m.Dispose();
            throw new Refus(3, T.S("Ferme d'abord la fenêtre de Canopée.", "Close the Canopée window first."));
        }

        // --- installer -------------------------------------------------------------------------
        /// <summary>Installe ou met à jour. Vrai si le raccourci demandé est bien là.</summary>
        public static bool Poser(string game, bool always, bool desktop, Action<int> step)
        {
            Verifier();
            step(0);
            Directory.CreateDirectory(_dir);
            Menage();
            if (!Ici) Copier(File.ReadAllBytes(Self), Exe);
            Moteur.Extract();
            Complet();

            step(1);
            bool ok = Raccourci(Demarrer);
            if (desktop) ok &= Raccourci(Bureau);
            else if (EstNotre(Bureau)) Retirer(Bureau);
            Inscrire();

            step(2);
            if (game != null) Moteur.Game = game;
            if (always && Moteur.HasGame) Moteur.Activate(true);
            else if (Moteur.Etat != Etat.Inactif) Moteur.Deactivate();
            else Moteur.Save();
            step(3);
            Complet();
            return ok;
        }

        private static void Complet()
        {
            string gone = File.Exists(Exe) ? Moteur.Manque() : Fichier;
            if (gone == null) return;
            throw new Refus(4, T.S("Un fichier vient d'être retiré (" + gone + "), sans doute par ton antivirus. S'il te le propose, autorise Canopée, puis réessaie.",
                "A file was just removed (" + gone + "), most likely by your antivirus. If it offers to, allow Canopée, then try again."));
        }

        /// <summary>Écrit d'abord à côté, puis remplace : jamais de fichier à moitié écrit.</summary>
        private static void Copier(byte[] data, string dst)
        {
            if (File.Exists(dst) && Moteur.Same(File.ReadAllBytes(dst), data)) return;
            string tmp = dst + ".neuf";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(dst))
            {
                try { File.Delete(dst); }
                catch (UnauthorizedAccessException) { File.Move(dst, dst + ".ancien-" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture)); }
            }
            File.Move(tmp, dst);
        }

        /// <summary>Enlève ce qu'une mise à jour précédente n'a pas pu effacer.</summary>
        public static void Menage()
        {
            if (!Directory.Exists(_dir)) return;
            foreach (string f in Directory.GetFiles(_dir))
                if (Path.GetFileName(f).StartsWith(Fichier + ".", StringComparison.OrdinalIgnoreCase)) Retirer(f);
        }

        private static void Retirer(string file)
        {
            try { File.Delete(file); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void Inscrire()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(_key))
            {
                k.SetValue("DisplayName", Nom);
                k.SetValue("DisplayVersion", Moteur.Version);
                k.SetValue("DisplayIcon", Exe + ",0");
                k.SetValue("Publisher", "TheUnknownMurda");
                k.SetValue("Comments", T.S("Trainer pour The Forest", "Trainer for The Forest"));
                k.SetValue("InstallLocation", _dir);
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                k.SetValue("UninstallString", "\"" + Exe + "\" --desinstaller" + _suffix);
                k.SetValue("QuietUninstallString", "\"" + Exe + "\" --desinstaller --silencieux --garder" + _suffix);
                k.SetValue("URLInfoAbout", Site);
                k.SetValue("HelpLink", Site + "/issues");
                k.SetValue("EstimatedSize", (int)(Poids() / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        private static long Poids()
        {
            long n = 0;
            foreach (string d in new[] { _dir, Moteur.Home })
                try
                {
                    if (Directory.Exists(d))
                        foreach (string f in Directory.GetFiles(d, "*", SearchOption.TopDirectoryOnly)) n += new FileInfo(f).Length;
                    string b = Path.Combine(d, @"BepInEx\core");
                    if (Directory.Exists(b))
                        foreach (string f in Directory.GetFiles(b)) n += new FileInfo(f).Length;
                }
                catch (IOException) { }
            return n;
        }

        // --- désinstaller ----------------------------------------------------------------------
        /// <summary>Retire Canopée du jeu et du PC. keep : garder réglages, profils et repères.</summary>
        public static void Enlever(bool keep)
        {
            Verifier();
            Moteur.Uninstall(keep);
            foreach (string l in new[] { Bureau, Demarrer }) if (EstNotre(l)) Retirer(l);
            Registry.CurrentUser.DeleteSubKeyTree(_key, false);
            Menage();
            if (File.Exists(Exe))
            {
                if (!Ici) Retirer(Exe);
                else
                {
                    // un programme ouvert ne s'efface pas, mais il se déplace : Windows videra le dossier temporaire
                    try { File.Move(Exe, Path.Combine(Path.GetTempPath(), "Canopee-retire-" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture) + ".tmp")); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            try { if (Directory.Exists(_dir) && Directory.GetFileSystemEntries(_dir).Length == 0) Directory.Delete(_dir); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // --- raccourcis ------------------------------------------------------------------------
        private static bool Raccourci(string lnk)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(lnk));
                var l = (IShellLinkW)new ShellLink();
                try
                {
                    l.SetPath(Exe);
                    l.SetWorkingDirectory(_dir);
                    l.SetDescription(T.S("Trainer pour The Forest", "Trainer for The Forest"));
                    l.SetIconLocation(Exe, 0);
                    if (_suffix.Length > 0) l.SetArguments(_suffix.Trim());
                    ((IPersistFile)l).Save(lnk, true);
                }
                finally { Marshal.FinalReleaseComObject(l); }
                return File.Exists(lnk);
            }
            catch (COMException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// <summary>Un raccourci du même nom fait par la personne vers autre chose reste en place.</summary>
        private static bool EstNotre(string lnk)
        {
            if (!File.Exists(lnk)) return false;
            try
            {
                var l = (IShellLinkW)new ShellLink();
                try
                {
                    ((IPersistFile)l).Load(lnk, 0);
                    var sb = new StringBuilder(1024);
                    l.GetPath(sb, sb.Capacity, IntPtr.Zero, 4);
                    return string.Equals(sb.ToString(), Exe, StringComparison.OrdinalIgnoreCase);
                }
                finally { Marshal.FinalReleaseComObject(l); }
            }
            catch (COMException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int max, IntPtr data, uint flags);
            void GetIDList(out IntPtr list);
            void SetIDList(IntPtr list);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int max);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int max);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int max);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short key);
            void SetHotkey(short key);
            void GetShowCmd(out int cmd);
            void SetShowCmd(int cmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int max, out int icon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int icon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
            void Resolve(IntPtr window, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
        }
    }
}

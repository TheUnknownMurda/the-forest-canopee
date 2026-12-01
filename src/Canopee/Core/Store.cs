using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Canopee.Core
{
    /// <summary>Réglages et profils, dans BepInEx/config/Canopee (texte clé=valeur).</summary>
    internal static class Store
    {
        private static string _dir;
        private static readonly Dictionary<string, string> Data = new Dictionary<string, string>();
        private static float _saveAt = -1f;
        private static bool _loading;

        public static string Dir { get { return _dir; } }
        public static string CacheDir { get { return Path.Combine(_dir, "cache"); } }
        public static string ProfileDir { get { return Path.Combine(_dir, "profils"); } }

        private static string FilePath { get { return Path.Combine(_dir, "reglages.txt"); } }

        public static void Init()
        {
            _dir = Path.Combine(BepInEx.Paths.ConfigPath, "Canopee");
            Directory.CreateDirectory(_dir);
            Directory.CreateDirectory(CacheDir);
            Directory.CreateDirectory(ProfileDir);
            Read(FilePath, Data);
        }

        private static void Read(string path, Dictionary<string, string> into)
        {
            into.Clear();
            try
            {
                if (!File.Exists(path)) return;
                foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    into[line.Substring(0, eq)] = line.Substring(eq + 1);
                }
            }
            catch (Exception e) { Log.Error("lecture de " + path, e); }
        }

        private static void Write(string path, Dictionary<string, string> from, string header)
        {
            try
            {
                var keys = new List<string>(from.Keys);
                keys.Sort(StringComparer.Ordinal);
                var sb = new StringBuilder();
                sb.AppendLine("# " + header);
                foreach (var k in keys) sb.Append(k).Append('=').AppendLine(from[k]);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e) { Log.Error("écriture de " + path, e); }
        }

        // --- valeurs simples -----------------------------------------------------------------
        public static string Get(string key, string def)
        {
            string v;
            return Data.TryGetValue(key, out v) ? v : def;
        }

        public static float Get(string key, float def)
        {
            string v;
            float f;
            return Data.TryGetValue(key, out v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : def;
        }

        public static int Get(string key, int def)
        {
            string v;
            int i;
            return Data.TryGetValue(key, out v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out i) ? i : def;
        }

        public static bool Get(string key, bool def)
        {
            string v;
            return Data.TryGetValue(key, out v) ? v == "1" : def;
        }

        public static void Put(string key, string v) { Data[key] = v; Dirty(); }
        public static void Put(string key, float v) { Put(key, v.ToString("R", CultureInfo.InvariantCulture)); }
        public static void Put(string key, int v) { Put(key, v.ToString(CultureInfo.InvariantCulture)); }
        public static void Put(string key, bool v) { Put(key, v ? "1" : "0"); }
        public static void Drop(string key) { if (Data.Remove(key)) Dirty(); }

        public static List<string> KeysWith(string prefix)
        {
            var l = new List<string>();
            foreach (var k in Data.Keys)
                if (k.StartsWith(prefix, StringComparison.Ordinal)) l.Add(k);
            return l;
        }

        // --- mods ----------------------------------------------------------------------------
        public static bool KeepOn = false;      // rallumer les mods au lancement suivant

        public static void LoadMods()
        {
            _loading = true;
            KeepOn = Get("keepOn", false);
            foreach (var m in Mods.All) Apply(m, Data, (KeepOn && !m.Volatile) || m.Page == Page.Reglages || m.IsSetting, true);
            _loading = false;
        }

        private static void Apply(Mod m, Dictionary<string, string> d, bool toggles, bool keys)
        {
            string v;
            float f;
            int i;
            if (m.HasVal && d.TryGetValue("v." + m.Id, out v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f))
                m.Val = Mathf.Clamp(f, m.Min, m.Max);
            if (m.Options != null && d.TryGetValue("i." + m.Id, out v) && int.TryParse(v, out i))
                m.Index = Mathf.Clamp(i, 0, m.Options.Length - 1);
            if (toggles && m.Kind == Kind.Toggle && d.TryGetValue("on." + m.Id, out v)) m.Set(v == "1");
            if (!keys) return;
            if (d.TryGetValue("fav." + m.Id, out v)) m.Fav = v == "1";
            if (d.TryGetValue("key." + m.Id, out v)) ParseKey(v, out m.Key, out m.KCtrl, out m.KShift, out m.KAlt);
        }

        private static void Collect(Mod m, Dictionary<string, string> d, bool keys)
        {
            if (m.IsSetting)
            {
                if (m.On != m.DefOn) d["on." + m.Id] = m.On ? "1" : "0"; else d.Remove("on." + m.Id);
            }
            else if (m.Kind == Kind.Toggle && !m.Volatile)
            {
                if (m.On) d["on." + m.Id] = "1"; else d.Remove("on." + m.Id);
            }
            if (m.HasVal && m.Live == null)
            {
                if (!Mathf.Approximately(m.Val, m.Def)) d["v." + m.Id] = m.Val.ToString("R", CultureInfo.InvariantCulture);
                else d.Remove("v." + m.Id);
            }
            if (m.Options != null)
            {
                if (m.Index != m.DefIndex) d["i." + m.Id] = m.Index.ToString(); else d.Remove("i." + m.Id);
            }
            if (!keys) return;
            if (m.Fav != m.DefFav) d["fav." + m.Id] = m.Fav ? "1" : "0"; else d.Remove("fav." + m.Id);
            if (m.Key != m.DefKey || m.KCtrl || m.KShift || m.KAlt) d["key." + m.Id] = KeyString(m.Key, m.KCtrl, m.KShift, m.KAlt);
            else d.Remove("key." + m.Id);
        }

        private static string KeyString(KeyCode k, bool c, bool s, bool a)
        {
            return (c ? "C" : "") + (s ? "S" : "") + (a ? "A" : "") + ":" + (int)k;
        }

        private static void ParseKey(string v, out KeyCode k, out bool c, out bool s, out bool a)
        {
            k = KeyCode.None;
            c = s = a = false;
            int p = v.IndexOf(':');
            int code;
            if (p < 0 || !int.TryParse(v.Substring(p + 1), out code)) return;
            string m = v.Substring(0, p);
            k = (KeyCode)code;
            c = m.IndexOf('C') >= 0; s = m.IndexOf('S') >= 0; a = m.IndexOf('A') >= 0;
        }

        // --- enregistrement différé ----------------------------------------------------------
        public static void Dirty()
        {
            if (_loading) return;
            _saveAt = Time.realtimeSinceStartup + 1.2f;
        }

        public static void Pump(bool force)
        {
            if (_saveAt < 0f || (!force && Time.realtimeSinceStartup < _saveAt)) return;
            _saveAt = -1f;
            foreach (var m in Mods.All) Collect(m, Data, true);
            Data["keepOn"] = KeepOn ? "1" : "0";
            Write(FilePath, Data, "Canopee : réglages. Supprime ce fichier pour tout remettre à zéro.");
        }

        // --- profils -------------------------------------------------------------------------
        public static List<string> Profiles()
        {
            var l = new List<string>();
            try
            {
                foreach (var f in Directory.GetFiles(ProfileDir, "*.txt")) l.Add(Path.GetFileNameWithoutExtension(f));
            }
            catch (Exception) { }
            l.Sort(StringComparer.CurrentCultureIgnoreCase);
            return l;
        }

        private static string ProfilePath(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '-');
            return Path.Combine(ProfileDir, name.Trim() + ".txt");
        }

        public static void SaveProfile(string name)
        {
            var d = new Dictionary<string, string>();
            foreach (var m in Mods.All) if (m.Page != Page.Reglages && !m.IsSetting) Collect(m, d, false);
            Write(ProfilePath(name), d, "Canopee : profil");
        }

        public static void LoadProfile(string name)
        {
            var d = new Dictionary<string, string>();
            Read(ProfilePath(name), d);
            foreach (var m in Mods.All)
                if (m.On && m.Counts && !d.ContainsKey("on." + m.Id)) m.Set(false);
            foreach (var m in Mods.All) if (m.Page != Page.Reglages && !m.IsSetting) Apply(m, d, true, false);
            Dirty();
        }

        public static void DeleteProfile(string name)
        {
            try { File.Delete(ProfilePath(name)); }
            catch (Exception e) { Log.Error("profil", e); }
        }
    }
}

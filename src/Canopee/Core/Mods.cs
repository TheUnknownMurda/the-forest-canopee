using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canopee.Core
{
    /// <summary>Registre de tous les mods, dans l'ordre d'affichage.</summary>
    internal static class Mods
    {
        public static readonly List<Mod> All = new List<Mod>(400);
        private static readonly Dictionary<string, Mod> ById = new Dictionary<string, Mod>();
        private static readonly Dictionary<Page, List<Mod>> ByPage = new Dictionary<Page, List<Mod>>();

        private static Page _page;
        private static Tx _group;

        /// <summary>Augmente à chaque changement : sert à rafraîchir les compteurs.</summary>
        public static int Version;

        private static int _countVersion = -1;
        private static int _activeCount;
        private static readonly int[] PageCount = new int[32];

        // --- description ---------------------------------------------------------------------
        public static void On(Page page, string fr, string en)
        {
            _page = page;
            _group = new Tx(fr, en);
        }

        private static Mod Add(string id, Kind kind, string icon, string fr, string en, string dfr, string den)
        {
            var m = new Mod
            {
                Id = id, Kind = kind, Page = _page, Group = _group, Icon = icon,
                Name = new Tx(fr, en), Desc = new Tx(dfr, den)
            };
            if (ById.ContainsKey(id)) Log.Error("identifiant en double : " + id);
            ById[id] = m;
            All.Add(m);
            List<Mod> l;
            if (!ByPage.TryGetValue(_page, out l)) { l = new List<Mod>(); ByPage[_page] = l; }
            l.Add(m);
            return m;
        }

        public static Mod Toggle(string id, string icon, string fr, string en, string dfr, string den)
        {
            return Add(id, Kind.Toggle, icon, fr, en, dfr, den);
        }

        public static Mod Act(string id, string icon, string fr, string en, string dfr, string den, Action run)
        {
            var m = Add(id, Kind.Action, icon, fr, en, dfr, den);
            m.OnRun = run;
            return m;
        }

        public static Mod Value(string id, string icon, string fr, string en, string dfr, string den, float min, float max, float def, float step, string fmt, Action<float> set)
        {
            var m = Add(id, Kind.Value, icon, fr, en, dfr, den);
            m.Slide(min, max, def, step, fmt);
            m.OnVal = set;
            return m;
        }

        public static Mod Choice(string id, string icon, string fr, string en, string dfr, string den, Tx[] options, int def, Action<int> pick)
        {
            var m = Add(id, Kind.Choice, icon, fr, en, dfr, den);
            m.Options = options;
            m.Index = m.DefIndex = def;
            m.OnPick = pick;
            return m;
        }

        // --- accès ---------------------------------------------------------------------------
        public static Mod Get(string id)
        {
            Mod m;
            return ById.TryGetValue(id, out m) ? m : null;
        }

        private static readonly List<Mod> Empty = new List<Mod>();

        public static List<Mod> Of(Page p)
        {
            List<Mod> l;
            return ByPage.TryGetValue(p, out l) ? l : Empty;
        }

        public static void Changed() { Version++; }

        private static void Recount()
        {
            if (_countVersion == Version) return;
            _countVersion = Version;
            _activeCount = 0;
            for (int i = 0; i < PageCount.Length; i++) PageCount[i] = 0;
            for (int i = 0; i < All.Count; i++)
            {
                var m = All[i];
                if (!m.On || !m.Counts) continue;
                _activeCount++;
                PageCount[(int)m.Page]++;
            }
        }

        public static int ActiveCount { get { Recount(); return _activeCount; } }

        public static int ActiveOn(Page p) { Recount(); return PageCount[(int)p]; }

        /// <summary>Coupe tout (hors réglages de l'interface).</summary>
        public static int PanicOff()
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++)
            {
                var m = All[i];
                if (m.On && m.Counts) { m.Set(false); n++; }
            }
            return n;
        }

        // --- boucles -------------------------------------------------------------------------
        private static Mod[] _ticks, _lates, _fixeds;

        public static void Seal()
        {
            var a = new List<Mod>();
            var b = new List<Mod>();
            var c = new List<Mod>();
            foreach (var m in All)
            {
                if (m.Kind != Kind.Toggle) continue;
                if (m.OnTick != null || m.OnEnter != null || m.OnExit != null) a.Add(m);
                if (m.OnLate != null) b.Add(m);
                if (m.OnFixed != null) c.Add(m);
            }
            _ticks = a.ToArray();
            _lates = b.ToArray();
            _fixeds = c.ToArray();
            Game.Entered += () => { foreach (var m in All) m.WorldEntered(); };
            Game.Left += () => { foreach (var m in All) m.WorldLeft(); };
        }

        public static void Tick()
        {
            for (int i = 0; i < _ticks.Length; i++)
            {
                var m = _ticks[i];
                if (!m.On) continue;
                if (m.OnTick != null) m.DoTick(); else m.Ready();
            }
        }

        public static void Late() { for (int i = 0; i < _lates.Length; i++) _lates[i].DoLate(); }

        public static void Fixed() { for (int i = 0; i < _fixeds.Length; i++) _fixeds[i].DoFixed(); }
    }
}

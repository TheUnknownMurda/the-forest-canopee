using System;
using System.Collections.Generic;
using Canopee.Core;
using TheForest.Items;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Recherche universelle : mods, objets et lieux dans une seule liste.</summary>
    internal static class SearchPage
    {
        private static string _last;
        private static int _lastWorld;
        private static bool _lastFr;
        private static readonly List<Mod> MHits = new List<Mod>();
        private static readonly List<Catalog.Entry> IHits = new List<Catalog.Entry>();
        private static readonly List<MapPage.Place> PHits = new List<MapPage.Place>();
        private static readonly List<int> Scores = new List<int>();

        private static void Find(string raw)
        {
            if (raw == _last && _lastWorld == Game.WorldCount && _lastFr == L.Fr) return;
            _last = raw;
            _lastWorld = Game.WorldCount;
            _lastFr = L.Fr;
            MHits.Clear();
            IHits.Clear();
            PHits.Clear();
            Scores.Clear();
            string q = Text.Fold(raw.Trim());
            if (q.Length == 0) return;
            var words = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var m in Mods.All)
            {
                int s = Score(m, words);
                if (s <= 0) continue;
                int k = 0;
                while (k < Scores.Count && Scores[k] >= s) k++;
                Scores.Insert(k, s);
                MHits.Insert(k, m);
            }
            if (!Game.InWorld) return;
            foreach (var e in Catalog.Items)
                if (e.Holdable && All(e.Fold, words) && IHits.Count < 24) IHits.Add(e);
            foreach (var p in MapPage.AllPlaces)
                if (All(p.Fold, words) && PHits.Count < 16) PHits.Add(p);
        }

        private static bool All(string s, string[] words)
        {
            for (int i = 0; i < words.Length; i++)
                if (s.IndexOf(words[i], StringComparison.Ordinal) < 0) return false;
            return true;
        }

        private static int Score(Mod m, string[] words)
        {
            string t = m.SearchText, name = Text.Fold(m.Name);
            int s = 0;
            for (int i = 0; i < words.Length; i++)
            {
                int p = t.IndexOf(words[i], StringComparison.Ordinal);
                if (p < 0) return 0;
                int n = name.IndexOf(words[i], StringComparison.Ordinal);
                if (n == 0) s += 60;
                else if (n > 0 && name[n - 1] == ' ') s += 45;
                else if (n > 0) s += 30;
                else s += 8;
            }
            return s + (m.Fav ? 3 : 0);
        }

        public static void RunFirst(string raw)
        {
            Find(raw);
            if (MHits.Count > 0)
            {
                var m = MHits[0];
                if (m.Kind == Kind.Value) Shell.Go(m.Page);
                else Shell.RunMod(m);
            }
            else if (IHits.Count > 0) Give(IHits[0]);
            else if (PHits.Count > 0 && !Game.Blocked) MapPage.Go(PHits[0]);
        }

        private static void Give(Catalog.Entry e)
        {
            if (Game.Blocked) return;
            bool ok = Definitions.Give(e.Item, 1);
            Toast.Show(e.Name, ok ? "+1" : L.S("Pas de place", "No room"), ok ? ToastKind.On : ToastKind.Warn, "sac");
        }

        public static void Draw(Rect area, string raw)
        {
            Find(raw);
            if (MHits.Count + IHits.Count + PHits.Count == 0)
            {
                ItemsPage.Empty(area, "loupe", L.S("Rien ne correspond à « ", "Nothing matches “") + raw.Trim() + L.S(" ».", "”."));
                return;
            }
            float sideW = IHits.Count + PHits.Count > 0 ? Mathf.Min(360f, area.width * 0.38f) : 0f;
            var left = new Rect(area.x, area.y, area.width - (sideW > 0f ? sideW + 30f : 14f), area.height);
            int shown = Mathf.Min(MHits.Count, 80);
            float h = shown * Rows.RowH + 16f;
            float oy = Ui.BeginScroll(50410, left, Mathf.Max(h, 10f));
            if (shown > 0)
            {
                Ui.Card(new Rect(left.x, oy, left.width, h), null, null);
                for (int i = 0; i < shown; i++)
                {
                    float y = oy + 8f + i * Rows.RowH;
                    if (i == 0) Canvas.Round(left.x + 6f, y + 3f, left.width - 12f, Rows.RowH - 6f, 8f, Theme.A(Theme.Accent, 0.07f));
                    if (i > 0) Canvas.Hair(left.x + 54f, y, left.width - 70f, false, Theme.A(Theme.Line, 0.7f));
                    Rows.Draw(MHits[i], left.x, y, left.width, true);
                }
            }
            else Canvas.Text(L.S("Aucun mod, mais regarde à droite.", "No mod, but look to the right."), left.x + 10f, oy + 24f, 14f, Theme.Mute, Face.Regular);
            Ui.EndScroll();
            if (sideW <= 0f) return;

            var side = new Rect(area.xMax - sideW, area.y, sideW - 14f, area.height);
            const float rh = 46f;
            float content = (IHits.Count > 0 ? 44f + IHits.Count * rh : 0f) + (PHits.Count > 0 ? 44f + PHits.Count * rh : 0f) + 20f;
            float py = Ui.BeginScroll(50420, side, content);
            if (IHits.Count > 0)
            {
                Canvas.Spaced(L.S("OBJETS", "ITEMS"), side.x + 4f, py + 20f, 12.5f, 1.1f, Theme.Sub, Face.Display);
                py += 40f;
                for (int i = 0; i < IHits.Count; i++)
                {
                    var e = IHits[i];
                    var r = new Rect(side.x, py, side.width, rh - 4f);
                    py += rh;
                    if (!r.Overlaps(Canvas.Clip)) continue;
                    bool over = Ui.Over(r);
                    Canvas.Round(r, 8f, over ? Theme.Raise : Theme.Sheet);
                    if (e.Icon != null) Canvas.Image(e.Icon, r.x + 8f, r.y + 3f, 36f, 36f, Color.white);
                    else Icons.Draw(Catalog.CatIcons[e.Cat], r.x + 26f, r.center.y, 20f, Theme.Sub);
                    Canvas.Text(e.Name, r.x + 54f, r.center.y, 14f, Theme.Bone, Face.Regular, Align.Left, r.width - 110f);
                    Canvas.Text("+1", r.xMax - 16f, r.center.y, 14f, over ? Theme.Accent : Theme.Mute, Face.Display, Align.Right);
                    if (Ui.Click(r)) Give(e);
                }
            }
            if (PHits.Count > 0)
            {
                Canvas.Spaced(L.S("LIEUX", "PLACES"), side.x + 4f, py + 22f, 12.5f, 1.1f, Theme.Sub, Face.Display);
                py += 42f;
                for (int i = 0; i < PHits.Count; i++)
                {
                    var p = PHits[i];
                    var r = new Rect(side.x, py, side.width, rh - 4f);
                    py += rh;
                    if (!r.Overlaps(Canvas.Clip)) continue;
                    bool over = Ui.Over(r);
                    Canvas.Round(r, 8f, over ? Theme.Raise : Theme.Sheet);
                    Icons.Draw(p.Icon, r.x + 26f, r.center.y, 20f, p.Color);
                    float nw = Canvas.Text(p.Name, r.x + 54f, r.center.y, 14f, Theme.Bone, Face.Regular, Align.Left, r.width - 130f);
                    if (p.Note != null && nw < r.width - 200f) Canvas.Text(p.Note, r.x + 64f + nw, r.center.y, 12.5f, Theme.Mute, Face.Regular, Align.Left, r.width - 140f - nw);
                    Canvas.Text(Mathf.RoundToInt(Vector3.Distance(p.Pos, Game.Pos)) + " m", r.xMax - 16f, r.center.y, 13f, over ? Theme.Accent : Theme.Mute, Face.Display, Align.Right);
                    if (Ui.Click(r) && !Game.Blocked) MapPage.Go(p);
                }
            }
            Ui.EndScroll();
        }
    }
}

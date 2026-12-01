using System.Collections.Generic;
using Canopee.Core;
using TheForest.Items;
using TheForest.Items.Utils;
using TheForest.Utils;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Inventaire complet du jeu : grille d'icônes, filtres, recherche et barre d'actions.</summary>
    internal static class ItemsPage
    {
        private static int _cat;
        private static string _find = "";
        private static int _sel = -1;
        private static float _amount = 1f;
        private static float _lastClick;
        private static bool _ownedOnly;
        private static readonly List<Catalog.Entry> View = new List<Catalog.Entry>();

        private const int ScrollId = 50010;
        private const int FindId = 50020;

        public static void Draw(Rect area)
        {
            if (!Game.InWorld)
            {
                Empty(area, "sac", L.S("Lance une partie pour ouvrir l'inventaire.", "Start a game to open the inventory."));
                return;
            }
            // filtres
            float x = area.x, y = area.y;
            for (int i = 0; i < Catalog.Cats.Length; i++)
            {
                bool clicked;
                float w = Ui.Chip(x, y, Catalog.Cats[i], Catalog.CatIcons[i], _cat == i, out clicked);
                if (clicked) { _cat = i; Ui.ResetScroll(ScrollId); }
                x += w + 7f;
            }
            bool own;
            float ow = Ui.Chip(x, y, L.S("Possédés", "Owned"), "coche", _ownedOnly, out own);
            if (own) { _ownedOnly = !_ownedOnly; Ui.ResetScroll(ScrollId); }
            x += ow + 10f;
            float fy = y;
            float fw = Mathf.Min(230f, area.xMax - x);
            if (fw < 150f) { fw = 230f; x = area.xMax - fw; fy = y - 40f; }
            bool submit;
            if (Ui.Field(FindId, new Rect(x, fy - 2f, fw, 32f), ref _find, L.S("Filtrer les objets…", "Filter items…"), "loupe", out submit)) Ui.ResetScroll(ScrollId);

            Filter();

            const float barH = 108f;
            var grid = new Rect(area.x, y + 42f, area.width - 14f, area.height - 42f - barH - 14f);
            const float cw = 104f, ch = 112f, gap = 8f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((grid.width + gap) / (cw + gap)));
            float realW = (grid.width - gap * (cols - 1)) / cols;
            int rows = Mathf.CeilToInt((float)View.Count / cols);
            float oy = Ui.BeginScroll(ScrollId, grid, rows * (ch + gap) + 6f);
            int first = Mathf.Max(0, Mathf.FloorToInt((grid.y - oy) / (ch + gap))) * cols;
            int last = Mathf.Min(View.Count, first + (Mathf.CeilToInt(grid.height / (ch + gap)) + 2) * cols);
            for (int i = first; i < last; i++)
            {
                var r = new Rect(grid.x + (i % cols) * (realW + gap), oy + (i / cols) * (ch + gap), realW, ch);
                Cell(View[i], r);
            }
            Ui.EndScroll();
            if (View.Count == 0) Canvas.Text(L.S("Aucun objet ne correspond.", "No item matches."), grid.center.x, grid.y + 80f, 15f, Theme.Mute, Face.Regular, Align.Center);

            Bar(new Rect(area.x, area.yMax - barH, area.width, barH));
        }

        public static void Empty(Rect area, string icon, string text)
        {
            Icons.Draw(icon, area.center.x, area.y + 150f, 64f, Theme.A(Theme.Mute, 0.5f));
            Canvas.Text(text, area.center.x, area.y + 214f, 15.5f, Theme.Mute, Face.Regular, Align.Center, area.width - 40f);
        }

        private static void Filter()
        {
            View.Clear();
            string q = Text.Fold(_find.Trim());
            var all = Catalog.Items;
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (!e.Holdable && e.Item._pickupPrefab == null) continue;
                if (_cat > 0 && e.Cat != _cat) continue;
                if (q.Length > 0 && e.Fold.IndexOf(q, System.StringComparison.Ordinal) < 0) continue;
                if (_ownedOnly && Owned(e) <= 0) continue;
                View.Add(e);
            }
        }

        private static int Owned(Catalog.Entry e)
        {
            if (LocalPlayer.Inventory == null) return 0;
            var inv = LocalPlayer.Inventory;
            if (inv.Logs != null && e.Item._id == inv.Logs._logItemId) return inv.Logs.Amount;
            int n = inv.AmountOfNF(e.Item._id, false);
            return n;
        }

        private static void Cell(Catalog.Entry e, Rect r)
        {
            if (!r.Overlaps(Canvas.Clip)) return;
            int id = Io.Id("cell", e.Item._id);
            bool over = Ui.Over(r), sel = _sel == e.Item._id;
            float h = Io.Anim(id, over ? 1f : 0f, 18f), s = Io.Anim(id + 1, sel ? 1f : 0f, 16f);
            int n = Owned(e);
            Canvas.Round(r, 9f, Theme.Mix(Theme.Mix(Theme.Sheet, Theme.Raise, h * 0.8f), Theme.Mix(Theme.Raise, Theme.Accent, 0.22f), s));
            Canvas.RoundStroke(r, 9f, 1f + s * 0.6f, Theme.Mix(Theme.Mix(Theme.Line, Theme.Line2, h), Theme.Accent, s));
            float a = n > 0 || !e.Holdable ? 1f : 0.62f + 0.38f * h;
            float isz = 58f + h * 3f;
            if (e.Icon != null) Canvas.Image(e.Icon, r.center.x - isz * 0.5f, r.y + 40f - isz * 0.5f, isz, isz, new Color(1f, 1f, 1f, a));
            else Icons.Draw(Catalog.CatIcons[e.Cat], r.center.x, r.y + 40f, 34f, Theme.A(Theme.Mute, a));
            var lines = Fonts.Wrap(e.Name, Face.Regular, Fonts.Px(12f), (r.width - 12f) * Canvas.S);
            if (lines.Count == 1) Canvas.Text(lines[0], r.center.x, r.y + 89f, 12f, Theme.Mix(Theme.Sub, Theme.Bone, h), Face.Regular, Align.Center, r.width - 10f);
            else
            {
                Canvas.Text(lines[0], r.center.x, r.y + 82f, 12f, Theme.Mix(Theme.Sub, Theme.Bone, h), Face.Regular, Align.Center, r.width - 10f);
                Canvas.Text(lines.Count > 2 ? lines[1] + "…" : lines[1], r.center.x, r.y + 97f, 12f, Theme.Mix(Theme.Sub, Theme.Bone, h), Face.Regular, Align.Center, r.width - 10f);
            }
            if (n > 0)
            {
                string t = n > 9999 ? "∞" : n.ToString();
                float w = Mathf.Max(22f, Canvas.TextWidth(t, 12f, Face.Semi) + 12f);
                Canvas.Round(r.xMax - w - 6f, r.y + 6f, w, 19f, 9.5f, Theme.A(Theme.Accent, 0.92f));
                Canvas.Text(t, r.xMax - w * 0.5f - 6f, r.y + 15.5f, 12f, Theme.OnAccent, Face.Semi, Align.Center);
            }
            if (over) Ui.Tip(id, e.Name, (string.IsNullOrEmpty(e.Desc) ? L.S("Double clic : en prendre un.", "Double-click: take one.") : e.Desc), L.S("Double clic : +1", "Double-click: +1"));
            if (Ui.Click(r))
            {
                if (sel && Io.Time - _lastClick < 0.35f && e.Holdable) Take(e, 1);
                if (_sel != e.Item._id) _amount = 1f;
                _sel = e.Item._id;
                _lastClick = Io.Time;
            }
        }

        private static void Take(Catalog.Entry e, int n)
        {
            if (Game.Blocked) return;
            if (!Definitions.Give(e.Item, n)) Toast.Show(e.Name, L.S("Pas de place, ou objet impossible à ranger", "No room, or it cannot be stored"), ToastKind.Warn, "sac");
        }

        private static void Bar(Rect r)
        {
            Canvas.Round(r, 11f, Theme.Sheet2);
            Canvas.RoundStroke(r, 11f, 1f, Theme.Line);
            var e = _sel >= 0 ? Catalog.Of(_sel) : null;
            if (e == null)
            {
                Icons.Draw("sac", r.x + 46f, r.center.y, 34f, Theme.Faint);
                Canvas.Text(L.S("Choisis un objet : il apparaîtra ici.", "Pick an item: it will show up here."), r.x + 86f, r.center.y, 14.5f, Theme.Mute, Face.Regular);
                return;
            }
            if (e.Icon != null) Canvas.Image(e.Icon, r.x + 14f, r.y + 16f, 76f, 76f, Color.white);
            else Icons.Draw(Catalog.CatIcons[e.Cat], r.x + 52f, r.center.y, 44f, Theme.Sub);
            int owned = Owned(e);
            int max = e.Item._maxAmount == 0 ? 999 : Mathf.Max(1, LocalPlayer.Inventory.GetMaxAmountOf(e.Item._id));
            float actW = 430f;
            float tw = r.width - 108f - actW - 24f;
            Canvas.Text(e.Name, r.x + 106f, r.y + 27f, 18f, Theme.Bone, Face.Semi, Align.Left, tw);
            string sub = L.S("Dans le sac : ", "In the bag: ") + owned + (e.Item._maxAmount > 0 ? " / " + max : "") + "   ·   n° " + e.Item._id;
            if (!e.Holdable) sub = L.S("Ne se range pas dans le sac.", "Cannot be stored in the bag.");
            Canvas.Text(sub, r.x + 106f, r.y + 50f, 13f, Theme.Accent, Face.Regular, Align.Left, tw);
            if (!string.IsNullOrEmpty(e.Desc)) Canvas.Wrapped(e.Desc, r.x + 106f, r.y + 62f, tw, 12.5f, 17f, Theme.Mute, Face.Regular, 2);

            float ax = r.xMax - actW - 14f, ay = r.y + 16f;
            float top = e.Item._maxAmount == 0 ? 500f : Mathf.Max(2, max);
            Canvas.Text(L.S("Quantité", "Amount"), ax, ay + 15f, 13f, Theme.Sub, Face.Regular);
            int id = Io.Id("amount", 1);
            float v = Mathf.Min(_amount, top);
            if (Ui.Slider(id, new Rect(ax + 72f, ay, 208f, 30f), ref v, 1f, top, 1f, 1f, Theme.Accent, true)) _amount = v;
            Canvas.Text(Mathf.RoundToInt(v).ToString(), ax + 318f, ay + 15f, 16f, Theme.Bone, Face.Display, Align.Center);
            if (Ui.Button(new Rect(ax + 346f, ay, 38f, 30f), "−", null, Ui.Look.Soft)) _amount = Mathf.Max(1f, v - 1f);
            if (Ui.Button(new Rect(ax + 390f, ay, 38f, 30f), "+", null, Ui.Look.Soft)) _amount = Mathf.Min(top, v + 1f);

            float by = ay + 42f;
            bool ok = !Game.Blocked;
            if (Ui.Button(new Rect(ax, by, 104f, 34f), L.S("Prendre", "Take"), "plus", Ui.Look.Solid, ok && e.Holdable)) Take(e, Mathf.RoundToInt(v));
            if (Ui.Button(new Rect(ax + 110f, by, 96f, 34f), "Max", "sac", Ui.Look.Soft, ok && e.Holdable)) Take(e, 100000);
            if (Ui.Button(new Rect(ax + 212f, by, 102f, 34f), L.S("Poser", "Drop"), "chute", Ui.Look.Soft, ok && (e.Item._pickupPrefab != null || e.Item._pickupPrefabMP != null)))
            {
                int n = Mathf.Min(Mathf.RoundToInt(v), 40);
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2.4f;
                    Vector3 p = LocalPlayer.Transform.position + LocalPlayer.Transform.forward * (2f + i * 0.04f) + new Vector3(Mathf.Cos(a), 0.4f, Mathf.Sin(a)) * Mathf.Min(1.6f, 0.2f * Mathf.Sqrt(i));
                    ItemUtils.SpawnItem(e.Item._id, p, Quaternion.identity);
                }
            }
            if (Ui.Button(new Rect(ax + 320f, by, 108f, 34f), L.S("Retirer", "Remove"), "corbeille", Ui.Look.Danger, ok && owned > 0))
                LocalPlayer.Inventory.RemoveItemNF(e.Item._id, Mathf.Min(owned, Mathf.RoundToInt(v)), true);
        }
    }
}

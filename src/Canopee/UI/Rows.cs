using System;
using System.Collections.Generic;
using System.Globalization;
using Canopee.Core;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Une ligne de mod, et la mise en page en colonnes des groupes de mods.</summary>
    internal static class Rows
    {
        public const float RowH = 54f;
        private const float HeadH = 42f;

        // édition directe d'une valeur
        private static Mod _edit;
        private static string _editText = "";

        public static bool Editing { get { return _edit != null; } }

        public static void StopEditing() { _edit = null; }

        // --- ligne ---------------------------------------------------------------------------
        public static void Draw(Mod m, float x, float y, float w, bool showPage)
        {
            var r = new Rect(x, y, w, RowH);
            if (!r.Overlaps(Canvas.Clip)) return;
            int id = Io.Id(m.Id, showPage ? 2 : 1);
            string why = m.Why;
            bool usable = why == null;
            bool over = Ui.Over(r);
            float h = Io.Anim(id, over ? 1f : 0f, 18f);
            float on = Io.Anim(id + 1, m.Kind == Kind.Toggle && m.On ? 1f : 0f, 14f);
            float cy = y + RowH * 0.5f;

            if (h > 0.01f || on > 0.01f)
                Canvas.RectH(x + 1f, y, w - 2f, RowH,
                    Theme.Mix(Theme.A(Theme.Bone, 0.035f * h), Theme.A(Theme.Accent, 0.13f + 0.04f * h), on),
                    Theme.Mix(Theme.A(Theme.Bone, 0.035f * h), Theme.A(Theme.Accent, 0.015f), on));
            // balise de peinture : le mod est allumé
            if (on > 0.01f)
            {
                float bh = (RowH - 24f) * on;
                Canvas.Round(x + 5f, cy - bh * 0.5f, 4f, bh, 1.5f, Theme.A(usable ? Theme.Accent : Theme.Mute, on));
            }

            float old = Canvas.Alpha;
            if (!usable) Canvas.Alpha *= Game.InWorld ? 0.46f : 0.8f;

            Icons.Draw(m.Icon, x + 30f, cy, 21f, Theme.Mix(Theme.Mix(Theme.Mute, Theme.Sub, h), Theme.Accent, on));
            float right = x + w - 16f;
            right = DrawControl(m, id, right, cy, usable, over, h);

            // étoile et touche
            float tx = x + 54f, tw = Mathf.Max(40f, right - tx - 12f);
            string name = m.Name;
            float nameW = Mathf.Min(tw, Canvas.TextWidth(name, 14.5f, Face.Semi));
            float ny = cy - 9.5f;
            float extra = 0f;
            string key = m.KeyText;
            if (key != null) extra += Ui.KeyCapWidth(key) + 8f;
            if (m.Fav || over) extra += 22f;
            if (nameW + extra > tw) nameW = Mathf.Max(30f, tw - extra);
            Canvas.Text(name, tx, ny, 14.5f, Theme.Mix(Theme.Bone, Color.white, h * 0.4f), Face.Semi, Align.Left, nameW + 1f);
            float ex = tx + nameW + 8f;
            if (m.Fav || over)
            {
                var star = new Rect(ex - 2f, ny - 10f, 20f, 20f);
                bool so = Ui.Over(star);
                Icons.Draw(m.Fav ? "etoile2" : "etoile", ex + 8f, ny, 14f, m.Fav ? Theme.Accent : so ? Theme.Bone : Theme.Faint);
                if (Ui.Click(star)) { m.Fav = !m.Fav; Store.Dirty(); Mods.Changed(); }
                if (so) Ui.Tip(id + 40, null, m.Fav ? L.S("Retirer des favoris", "Remove from favourites") : L.S("Ajouter aux favoris et à la roue rapide", "Add to favourites and to the quick wheel"), null);
                ex += 22f;
            }
            if (key != null) Ui.KeyCap(ex, ny, key);

            string sub;
            if (!usable && Game.InWorld) sub = why;
            else if (m.Status != null && usable) { sub = SafeStatus(m); if (string.IsNullOrEmpty(sub)) sub = m.Desc; }
            else sub = m.Desc;
            if (showPage) sub = Pages.NameOf(m.Page) + "  ·  " + sub;
            Canvas.Text(sub, tx, cy + 10.5f, 12.5f, Theme.Mute, Face.Regular, Align.Left, tw);
            Canvas.Alpha = old;

            if (over && Canvas.TextWidth(m.Desc, 12.5f, Face.Regular) > tw - (showPage ? 80f : 0f))
                Ui.Tip(id, name, m.Desc, key != null ? L.S("Touche : ", "Key: ") + key : null);

            // clic n'importe où sur la ligne
            if (Ui.RightClick(r)) { Shell.OpenMenu(m); return; }
            if ((m.Kind == Kind.Toggle || m.Kind == Kind.Action) && Ui.Click(r)) Shell.RunMod(m);
        }

        private static string SafeStatus(Mod m)
        {
            try { return m.Status(); }
            catch (Exception) { return null; }
        }

        private static float DrawControl(Mod m, int id, float right, float cy, bool usable, bool over, float h)
        {
            if (m.Kind == Kind.Toggle)
            {
                Ui.SwitchVisual(right - 40f, cy, m.On, h, id + 2);
                right -= 40f;
                if (m.HasVal) right = ValueBox(m, id, right - 14f, cy, usable, 96f);
                return right;
            }
            if (m.Kind == Kind.Value) return ValueBox(m, id, right, cy, usable, 138f);
            if (m.Kind == Kind.Action)
            {
                string label = m.IsAccount ? L.S("Compte", "Account") : L.S("Lancer", "Run");
                float bw = 74f;
                var b = new Rect(right - bw, cy - 14f, bw, 28f);
                if (Ui.Button(b, label, null, m.IsAccount || !m.ConfirmText.Empty ? Ui.Look.Danger : Ui.Look.Soft, usable)) Shell.RunMod(m);
                return right - bw;
            }
            // choix : ‹ valeur ›
            float cw = 168f;
            var box = new Rect(right - cw, cy - 15f, cw, 30f);
            Canvas.Round(box, 7f, Theme.Raise);
            Canvas.RoundStroke(box, 7f, 1f, Theme.Line);
            var lr = new Rect(box.x, box.y, 30f, box.height);
            var rr = new Rect(box.xMax - 30f, box.y, 30f, box.height);
            Icons.Draw("gauche", lr.center.x, cy, 13f, Ui.Over(lr) ? Theme.Accent : Theme.Mute);
            Icons.Draw("droite", rr.center.x, cy, 13f, Ui.Over(rr) ? Theme.Accent : Theme.Mute);
            Canvas.Text(m.Options[m.Index], box.center.x, cy, 13f, Theme.Bone, Face.Semi, Align.Center, cw - 62f);
            if (usable)
            {
                int n = m.Options.Length;
                if (Ui.Click(lr)) m.SetIndex((m.Index + n - 1) % n);
                else if (Ui.Click(rr) || Ui.Click(box)) m.SetIndex((m.Index + 1) % n);
            }
            return right - cw;
        }

        private static float ValueBox(Mod m, int id, float right, float cy, bool usable, float sliderW)
        {
            float v = m.Val;
            if (m.Live != null && usable && Ui.ActiveId != id + 20)
            {
                try { v = Mathf.Clamp(m.Live(), m.Min, m.Max); m.Val = v; }
                catch (Exception) { }
            }
            // valeur : clic pour taper un nombre
            const float vw = 58f;
            var vr = new Rect(right - vw, cy - 13f, vw, 26f);
            if (_edit == m)
            {
                bool submit;
                int fid = id + 21;
                Ui.Field(fid, vr, ref _editText, "", null, out submit);
                if (submit || Ui.FocusId != fid)
                {
                    float nv;
                    string t = _editText.Replace(',', '.').Replace("%", "").Replace("×", "").Trim();
                    if (float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out nv))
                    {
                        if (m.Percent) nv /= 100f;
                        m.SetVal(nv);
                        if (m.Kind == Kind.Toggle && !m.On && usable) m.Set(true);
                    }
                    _edit = null;
                    Ui.FocusId = 0;
                }
            }
            else
            {
                bool vo = usable && Ui.Over(vr);
                if (vo) Canvas.Round(vr, 6f, Theme.A(Theme.Bone, 0.07f));
                Canvas.Text(m.ValText(v), right - 6f, cy, 14f, vo ? Theme.Accent : Theme.Bone, Face.Display, Align.Right);
                if (vo) Ui.Tip(id + 41, null, L.S("Clic : taper une valeur. Clic droit sur le curseur : valeur d'origine.", "Click: type a value. Right-click the slider: default value."), null);
                if (usable && Ui.Click(vr))
                {
                    _edit = m;
                    _editText = m.Percent ? Mathf.RoundToInt(v * 100f).ToString() : v.ToString("0.##", CultureInfo.InvariantCulture);
                    Ui.FocusId = id + 21;
                }
            }
            var sr = new Rect(right - vw - 10f - sliderW, cy - 14f, sliderW, 28f);
            float nv2 = v;
            if (Ui.Slider(id + 20, sr, ref nv2, m.Min, m.Max, m.Def, m.Step, m.Kind == Kind.Toggle && !m.On ? Theme.Mute : Theme.Accent, usable))
            {
                m.SetVal(nv2);
                // bouger le curseur allume le mod
                if (m.Kind == Kind.Toggle && !m.On && usable) m.Set(true);
            }
            // sous le curseur, le clic ne doit pas basculer la ligne
            if (Ui.Over(new Rect(sr.x - 8f, sr.y, sr.width + 12f, sr.height)) && Io.Down && !Io.Muted) Io.Down = false;
            return sr.x - 4f;
        }

        // --- colonnes ------------------------------------------------------------------------
        internal sealed class Block
        {
            public string Title, Icon, Key;
            public List<Mod> Mods;
            public Func<float, float> Height;       // carte sur mesure : hauteur selon la largeur
            public Action<Rect> Body;
            public bool Full;                       // prend toute la largeur
            public float H;
        }

        private static readonly Dictionary<Page, List<Block>> Cache = new Dictionary<Page, List<Block>>();

        /// <summary>À appeler quand la langue change.</summary>
        public static void Invalidate() { Cache.Clear(); }

        public static List<Block> Build(Page page)
        {
            List<Block> blocks;
            if (Cache.TryGetValue(page, out blocks)) return blocks;
            blocks = new List<Block>();
            Pages.AddCards(page, blocks, true);
            var list = Mods.Of(page);
            Block cur = null;
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                // un groupe peut être déclaré en plusieurs fois : on le retrouve par son nom
                if (cur == null || cur.Key != m.Group.Fr)
                {
                    cur = null;
                    foreach (var b in blocks)
                        if (b.Mods != null && b.Key == m.Group.Fr) cur = b;
                    if (cur == null)
                    {
                        cur = new Block { Title = m.Group, Key = m.Group.Fr, Mods = new List<Mod>() };
                        blocks.Add(cur);
                    }
                }
                cur.Mods.Add(m);
            }
            Pages.AddCards(page, blocks, false);
            Cache[page] = blocks;
            return blocks;
        }

        private static float HeightOf(Block b, float w)
        {
            if (b.Mods != null) return HeadH + b.Mods.Count * RowH + 8f;
            return (string.IsNullOrEmpty(b.Title) ? 16f : HeadH) + b.Height(w - 36f) + 18f;
        }

        /// <summary>Dispose les blocs en colonnes équilibrées dans une zone défilante.</summary>
        public static void Flow(int scrollId, Rect area, List<Block> blocks)
        {
            const float gap = 16f;
            int cols = area.width > 1480f ? 3 : area.width > 820f ? 2 : 1;
            float cw = (area.width - gap * (cols - 1)) / cols;
            var ys = new float[cols];
            var rects = new Rect[blocks.Count];
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (b.Full)
                {
                    float top = 0f;
                    for (int c = 0; c < cols; c++) top = Mathf.Max(top, ys[c]);
                    b.H = HeightOf(b, area.width);
                    rects[i] = new Rect(0f, top, area.width, b.H);
                    for (int c = 0; c < cols; c++) ys[c] = top + b.H + gap;
                    continue;
                }
                int best = 0;
                for (int c = 1; c < cols; c++) if (ys[c] < ys[best] - 1f) best = c;
                b.H = HeightOf(b, cw);
                rects[i] = new Rect(best * (cw + gap), ys[best], cw, b.H);
                ys[best] += b.H + gap;
            }
            float content = 0f;
            for (int c = 0; c < cols; c++) content = Mathf.Max(content, ys[c]);
            content += 20f;
            float oy = Ui.BeginScroll(scrollId, area, content);
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                var r = new Rect(area.x + rects[i].x, oy + rects[i].y, rects[i].width, rects[i].height);
                if (!r.Overlaps(Canvas.Clip)) continue;
                Ui.Card(r, b.Title, b.Icon);
                if (b.Mods != null)
                {
                    float y = r.y + HeadH;
                    for (int k = 0; k < b.Mods.Count; k++)
                    {
                        if (k > 0) Canvas.Hair(r.x + 54f, y, r.width - 70f, false, Theme.A(Theme.Line, 0.7f));
                        Draw(b.Mods[k], r.x, y, r.width, false);
                        y += RowH;
                    }
                }
                else
                {
                    float head = string.IsNullOrEmpty(b.Title) ? 16f : HeadH;
                    b.Body(new Rect(r.x + 18f, r.y + head, r.width - 36f, r.height - head - 18f));
                }
            }
            Ui.EndScroll();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using Canopee.Core;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Éléments d'interface : boutons, interrupteurs, curseurs, champs, listes défilantes.</summary>
    internal static class Ui
    {
        public static int ActiveId;         // élément tenu à la souris
        public static int FocusId;          // champ de texte actif
        public static bool Blocked;         // une fenêtre est ouverte par-dessus : le fond ne réagit plus

        private static string _tip, _tipTitle, _tipKey;
        private static int _tipId, _tipPrev;
        private static float _tipSince;
        private static readonly Dictionary<int, float> ScrollPos = new Dictionary<int, float>();

        // --- souris --------------------------------------------------------------------------
        public static bool Over(Rect r)
        {
            if (Blocked) return false;
            return r.Contains(Io.Mouse) && Canvas.Clip.Contains(Io.Mouse) && (ActiveId == 0);
        }

        public static bool Over(float x, float y, float w, float h) { return Over(new Rect(x, y, w, h)); }

        public static bool Click(Rect r)
        {
            if (Io.Muted || !Io.Down || !Over(r)) return false;
            Io.Down = false;
            FocusId = 0;
            return true;
        }

        public static bool RightClick(Rect r)
        {
            if (Io.Muted || !Io.RightDown || !Over(r)) return false;
            Io.RightDown = false;
            return true;
        }

        // --- infobulle -----------------------------------------------------------------------
        public static void Tip(int id, string title, string body, string key)
        {
            _tipId = id;
            _tipTitle = title;
            _tip = body;
            _tipKey = key;
        }

        public static void DrawTip()
        {
            if (_tipId != _tipPrev) { _tipPrev = _tipId; _tipSince = Io.Time; }
            if (_tipId != 0 && Io.Time - _tipSince > 0.45f && !string.IsNullOrEmpty(_tip) && ActiveId == 0)
            {
                int layer = Canvas.CurrentLayer;
                Canvas.SetLayer(3);
                Canvas.PushNoClip();
                float a = Mathf.Clamp01((Io.Time - _tipSince - 0.45f) / 0.12f);
                float old = Canvas.Alpha;
                Canvas.Alpha = old * a;
                const float w = 300f;
                float th = string.IsNullOrEmpty(_tipTitle) ? 0f : 22f;
                float bh = Canvas.WrappedHeight(_tip, w - 28f, 13f, 18f, Face.Regular);
                float kh = string.IsNullOrEmpty(_tipKey) ? 0f : 22f;
                float h = 22f + th + bh + kh;
                float x = Mathf.Min(Io.Mouse.x + 18f, Canvas.W - w - 12f), y = Io.Mouse.y + 22f;
                if (y + h > Canvas.H - 12f) y = Io.Mouse.y - h - 12f;
                Canvas.Shadow(x, y, w, h, 8f, 16f, new Color(0f, 0f, 0f, 0.45f));
                Canvas.Round(x, y, w, h, 8f, new Color(0.035f, 0.055f, 0.043f, 0.98f));
                Canvas.RoundStroke(x, y, w, h, 8f, 1f, Theme.Line2);
                float ty = y + 11f;
                if (th > 0f) { Canvas.Text(_tipTitle, x + 14f, ty + 9f, 14f, Theme.Bone, Face.Semi, Align.Left, w - 28f); ty += th; }
                Canvas.Wrapped(_tip, x + 14f, ty, w - 28f, 13f, 18f, Theme.Sub, Face.Regular, 0);
                ty += bh;
                if (kh > 0f) Canvas.Text(_tipKey, x + 14f, ty + 13f, 12.5f, Theme.Accent, Face.Semi);
                Canvas.Alpha = old;
                Canvas.PopClip();
                Canvas.SetLayer(layer);
            }
            _tipId = 0;
        }

        // --- boutons -------------------------------------------------------------------------
        public enum Look { Soft, Solid, Ghost, Danger }

        public static bool Button(Rect r, string label, string icon, Look look) { return Button(r, label, icon, look, true); }

        public static bool Button(Rect r, string label, string icon, Look look, bool enabled)
        {
            bool over = enabled && Over(r);
            int id = Io.Id("btn" + label + icon, (int)(r.x * 7f) + (int)(r.y * 13f));
            float h = Io.Anim(id, over ? 1f : 0f, 18f);
            Color bg, fg, line;
            switch (look)
            {
                case Look.Solid:
                    bg = Theme.Mix(Theme.A(Theme.Accent, 0.92f), Color.Lerp(Theme.Accent, Color.white, 0.25f), h); fg = Theme.OnAccent; line = new Color(0, 0, 0, 0);
                    break;
                case Look.Danger:
                    bg = Theme.A(Theme.Danger, 0.13f + 0.17f * h); fg = Color.Lerp(Theme.Danger, Color.white, 0.25f + 0.3f * h); line = Theme.A(Theme.Danger, 0.35f + 0.4f * h);
                    break;
                case Look.Ghost:
                    bg = Theme.A(Theme.Bone, 0.07f * h); fg = Theme.Mix(Theme.Sub, Theme.Bone, h); line = new Color(0, 0, 0, 0);
                    break;
                default:
                    bg = Theme.Mix(Theme.Raise, Theme.Mix(Theme.Raise, Theme.Accent, 0.22f), h); fg = Theme.Mix(Theme.Sub, Theme.Bone, 0.4f + 0.6f * h); line = Theme.Mix(Theme.Line, Theme.A(Theme.Accent, 0.55f), h);
                    break;
            }
            float old = Canvas.Alpha;
            if (!enabled) Canvas.Alpha *= 0.38f;
            Canvas.Round(r, 7f, bg);
            if (line.a > 0f) Canvas.RoundStroke(r, 7f, 1f, line);
            float cy = r.y + r.height * 0.5f;
            float fs = r.height < 28f ? 12.5f : 13.5f;
            bool hasIcon = Icons.Has(icon);
            if (string.IsNullOrEmpty(label))
            {
                if (hasIcon) Icons.Draw(icon, r.x + r.width * 0.5f, cy, Mathf.Min(18f, r.height * 0.58f), fg);
            }
            else
            {
                float tw = Mathf.Min(Canvas.TextWidth(label, fs, Face.Semi), r.width - (hasIcon ? 34f : 14f));
                float tot = tw + (hasIcon ? 23f : 0f), x = r.x + (r.width - tot) * 0.5f;
                if (hasIcon) { Icons.Draw(icon, x + 8f, cy, 16f, fg); x += 23f; }
                Canvas.Text(label, x, cy, fs, fg, Face.Semi, Align.Left, r.width - (hasIcon ? 34f : 12f));
            }
            Canvas.Alpha = old;
            return enabled && Click(r);
        }

        public static bool IconButton(Rect r, string icon, Color c, string tip)
        {
            bool over = Over(r);
            int id = Io.Id("ib" + icon, (int)(r.x * 7f) + (int)(r.y * 13f));
            float h = Io.Anim(id, over ? 1f : 0f, 18f);
            if (h > 0.01f) Canvas.Round(r, 6f, Theme.A(Theme.Bone, 0.09f * h));
            Icons.Draw(icon, r.x + r.width * 0.5f, r.y + r.height * 0.5f, Mathf.Min(r.width, r.height) * 0.6f, Theme.Mix(c, Theme.Bone, h * 0.6f));
            if (over && tip != null) Tip(id, null, tip, null);
            return Click(r);
        }

        /// <summary>Étiquette cliquable (filtres). Renvoie sa largeur ; clicked dit si on a cliqué.</summary>
        public static float Chip(float x, float y, string label, string icon, bool on, out bool clicked)
        {
            float tw = Canvas.TextWidth(label, 13f, Face.Semi);
            float w = tw + 24f + (icon != null ? 20f : 0f);
            var r = new Rect(x, y, w, 28f);
            int id = Io.Id("chip" + label, (int)y);
            float h = Io.Anim(id, Over(r) ? 1f : 0f, 18f), o = Io.Anim(id + 1, on ? 1f : 0f, 16f);
            Canvas.Round(r, 14f, Theme.Mix(Theme.A(Theme.Raise, 0.65f + 0.35f * h), Theme.Accent, o));
            if (o < 0.5f) Canvas.RoundStroke(r, 14f, 1f, Theme.Line2);
            Color fg = Theme.Mix(Theme.Mix(Theme.Sub, Theme.Bone, h), Theme.OnAccent, o);
            float tx = x + 12f;
            if (icon != null) { Icons.Draw(icon, tx + 7f, y + 14f, 15f, fg); tx += 20f; }
            Canvas.Text(label, tx, y + 14f, 13f, fg, Face.Semi);
            clicked = Click(r);
            return w;
        }

        /// <summary>Onglets en pastille. Renvoie l'onglet choisi.</summary>
        public static int Tabs(float x, float y, Tx[] names, int cur)
        {
            float tot = 6f;
            for (int i = 0; i < names.Length; i++) tot += Canvas.TextWidth(names[i], 13.5f, Face.Semi) + 28f;
            Canvas.Round(x, y, tot, 34f, 9f, Theme.Sheet2);
            Canvas.RoundStroke(x, y, tot, 34f, 9f, 1f, Theme.Line);
            float px = x + 3f;
            for (int i = 0; i < names.Length; i++)
            {
                float w = Canvas.TextWidth(names[i], 13.5f, Face.Semi) + 28f;
                var r = new Rect(px, y + 3f, w, 28f);
                int id = Io.Id("tab" + names[i].Fr, i);
                float o = Io.Anim(id, i == cur ? 1f : 0f, 18f), h = Io.Anim(id + 9, Over(r) ? 1f : 0f, 18f);
                if (o > 0.01f) Canvas.Round(r, 7f, Theme.A(Theme.Accent, o));
                Canvas.Text(names[i], px + w * 0.5f, y + 17f, 13.5f, Theme.Mix(Theme.Mix(Theme.Mute, Theme.Bone, h), Theme.OnAccent, o), Face.Semi, Align.Center);
                if (Click(r)) cur = i;
                px += w;
            }
            return cur;
        }

        public static float TabsWidth(Tx[] names)
        {
            float tot = 6f;
            for (int i = 0; i < names.Length; i++) tot += Canvas.TextWidth(names[i], 13.5f, Face.Semi) + 28f;
            return tot;
        }

        // --- interrupteur --------------------------------------------------------------------
        public static void SwitchVisual(float x, float cy, bool on, float hover, int id)
        {
            const float w = 40f, h = 22f;
            float t = Io.Anim(id, on ? 1f : 0f, 17f);
            float y = cy - h * 0.5f;
            Canvas.Round(x, y, w, h, 11f, Theme.Mix(Theme.Mix(new Color(0.13f, 0.18f, 0.15f, 1f), new Color(0.19f, 0.26f, 0.21f, 1f), hover), Theme.Accent, t));
            if (t < 0.6f) Canvas.RoundStroke(x, y, w, h, 11f, 1f, Theme.A(Theme.Line2, 1f - t));
            float kx = Mathf.Lerp(x + 11f, x + w - 11f, t);
            Canvas.Circle(kx, cy, 7.2f + hover * 0.6f, Theme.Mix(Theme.Sub, Theme.OnAccent, t));
        }

        // --- curseur -------------------------------------------------------------------------
        /// <summary>Curseur gradué comme l'échelle d'une carte. Renvoie vrai si la valeur change.</summary>
        public static bool Slider(int id, Rect r, ref float v, float min, float max, float def, float step, Color col, bool enabled)
        {
            bool over = enabled && Over(new Rect(r.x - 6f, r.y, r.width + 12f, r.height));
            bool held = ActiveId == id;
            float h = Io.Anim(id + 11, over || held ? 1f : 0f, 18f);
            float cy = r.y + r.height * 0.5f;
            float t = max > min ? Mathf.Clamp01((v - min) / (max - min)) : 0f;
            float ta = Io.Anim(id + 12, t, held ? 40f : 20f);
            const int seg = 8;
            float sw = r.width / seg, th = 5f + h;
            for (int i = 0; i < seg; i++)
            {
                float x0 = r.x + i * sw, fill = Mathf.Clamp01((ta * r.width - i * sw) / sw);
                Color back = i % 2 == 0 ? new Color(0.20f, 0.27f, 0.22f, 1f) : new Color(0.145f, 0.2f, 0.165f, 1f);
                Canvas.Rect(x0, cy - th * 0.5f, sw, th, back);
                if (fill > 0f) Canvas.Rect(x0, cy - th * 0.5f, sw * fill, th, i % 2 == 0 ? col : Theme.Mix(col, Color.black, 0.17f));
            }
            // repère de la valeur d'origine
            float td = max > min ? Mathf.Clamp01((def - min) / (max - min)) : 0f;
            if (td > 0.001f && td < 0.999f) Canvas.Rect(r.x + td * r.width - 0.75f, cy - 6.5f, 1.5f, 13f, Theme.A(Theme.Bone, 0.30f));
            float kx = r.x + ta * r.width;
            if (h > 0.01f) Canvas.Circle(kx, cy, 11f, Theme.A(col, 0.16f * h));
            Canvas.Round(kx - 4f, cy - 8f - h, 8f, 16f + 2f * h, 2.5f, Theme.Mix(Theme.Bone, Color.white, h));

            bool changed = false;
            if (!Io.Muted && enabled)
            {
                if (Io.Down && over)
                {
                    ActiveId = id;
                    FocusId = 0;
                    held = true;
                    Io.Down = false;
                }
                if (held)
                {
                    float nv = Mathf.Lerp(min, max, Mathf.Clamp01((Io.Mouse.x - r.x) / r.width));
                    if (step > 0f) nv = Mathf.Round(nv / step) * step;
                    nv = Mathf.Clamp(nv, min, max);
                    if (!Mathf.Approximately(nv, v)) { v = nv; changed = true; }
                    if (!Io.Held) ActiveId = 0;
                }
                else if (over && Io.RightDown)
                {
                    Io.RightDown = false;
                    v = def;
                    changed = true;
                }
                else if (over && Keys.Ctrl && Mathf.Abs(Io.Wheel) > 0.01f)
                {
                    v = Mathf.Clamp(v + Mathf.Sign(Io.Wheel) * Mathf.Max(step, (max - min) / 100f), min, max);
                    Io.Wheel = 0f;
                    changed = true;
                }
            }
            return changed;
        }

        // --- champ de texte ------------------------------------------------------------------
        private static readonly Dictionary<int, int> Caret = new Dictionary<int, int>();
        private static float _blink;

        /// <summary>Champ de saisie d'une ligne. submit passe à vrai sur Entrée.</summary>
        public static bool Field(int id, Rect r, ref string text, string hint, string icon, out bool submit)
        {
            submit = false;
            bool over = Over(r), focus = FocusId == id;
            float f = Io.Anim(id + 3, focus ? 1f : 0f, 16f), h = Io.Anim(id + 4, over ? 1f : 0f, 16f);
            Canvas.Round(r, 8f, new Color(0.035f, 0.055f, 0.043f, 0.85f));
            Canvas.RoundStroke(r, 8f, 1f, Theme.Mix(Theme.Mix(Theme.Line2, Theme.A(Theme.Bone, 0.3f), h), Theme.Accent, f));
            float x = r.x + 12f, cy = r.y + r.height * 0.5f;
            if (icon != null) { Icons.Draw(icon, x + 8f, cy, 17f, Theme.Mix(Theme.Mute, Theme.Accent, f)); x += 26f; }
            bool changed = false;
            if (text == null) text = "";
            int c;
            if (!Caret.TryGetValue(id, out c) || c > text.Length) c = text.Length;
            float inner = r.xMax - x - 12f;
            if (!Io.Muted && Io.Down)
            {
                if (over)
                {
                    FocusId = id;
                    focus = true;
                    Io.Down = false;
                    _blink = Io.Time;
                    c = text.Length;
                    for (int i = 0; i <= text.Length; i++)
                        if (x + Canvas.TextWidth(text.Substring(0, i), 14f, Face.Regular) >= Io.Mouse.x - 3f) { c = i; break; }
                }
                else if (focus) FocusId = 0;
            }
            if (focus && !Io.Muted)
            {
                if (Io.Typed.Length > 0 && !Keys.Ctrl)
                {
                    text = text.Insert(c, Io.Typed);
                    c += Io.Typed.Length;
                    Io.Typed = "";
                    changed = true;
                }
                if (Keys.Ctrl && Input.GetKeyDown(KeyCode.V))
                {
                    string clip = (GUIUtility.systemCopyBuffer ?? "").Replace("\r", "").Replace("\n", " ");
                    if (clip.Length > 80) clip = clip.Substring(0, 80);
                    text = text.Insert(c, clip);
                    c += clip.Length;
                    changed = true;
                }
                if (Keys.Ctrl && Input.GetKeyDown(KeyCode.A)) { text = ""; c = 0; changed = true; }
                if (Io.Back && c > 0) { text = text.Remove(c - 1, 1); c--; changed = true; }
                if (Io.Delete && c < text.Length) { text = text.Remove(c, 1); changed = true; }
                if (Io.Left && c > 0) c--;
                if (Io.Right && c < text.Length) c++;
                if (Io.Home) c = 0;
                if (Io.End) c = text.Length;
                if (Io.Enter) { submit = true; Io.Enter = false; }
                if (changed || Io.Left || Io.Right) _blink = Io.Time;
                Io.Back = Io.Delete = Io.Left = Io.Right = Io.Home = Io.End = false;
            }
            Caret[id] = c;
            Canvas.PushClip(x, r.y, inner, r.height);
            float cw = Canvas.TextWidth(text.Substring(0, c), 14f, Face.Regular);
            float shift = Mathf.Max(0f, cw - inner + 4f);
            if (text.Length == 0) Canvas.Text(hint, x, cy, 14f, Theme.Mute, Face.Regular, Align.Left, inner);
            else Canvas.Text(text, x - shift, cy, 14f, Theme.Bone, Face.Regular);
            if (focus && Mathf.Repeat(Io.Time - _blink, 1.06f) < 0.58f)
                Canvas.Rect(x - shift + cw, cy - 9f, 1.5f, 18f, Theme.Accent);
            Canvas.PopClip();
            return changed;
        }

        // --- zones défilantes ----------------------------------------------------------------
        private struct ScrollState { public int Id; public Rect R; public float Pos, Content; }

        private static readonly Stack<ScrollState> Scrolls = new Stack<ScrollState>();

        /// <summary>Ouvre une zone défilante ; renvoie l'ordonnée du haut du contenu.</summary>
        public static float BeginScroll(int id, Rect r, float content)
        {
            float target;
            if (!ScrollPos.TryGetValue(id, out target)) target = 0f;
            float max = Mathf.Max(0f, content - r.height);
            if (!Io.Muted && Mathf.Abs(Io.Wheel) > 0.01f && Over(r) && !Keys.Ctrl)
            {
                target -= Io.Wheel * 92f;
                Io.Wheel = 0f;
            }
            target = Mathf.Clamp(target, 0f, max);
            ScrollPos[id] = target;
            float pos = Io.Anim(id + 77, target, 20f);
            pos = Mathf.Clamp(pos, 0f, max);
            Scrolls.Push(new ScrollState { Id = id, R = r, Pos = pos, Content = content });
            Canvas.PushClip(r);
            return r.y - pos;
        }

        public static void EndScroll()
        {
            var s = Scrolls.Pop();
            Canvas.PopClip();
            float max = s.Content - s.R.height;
            if (max <= 1f) return;
            float bh = Mathf.Max(36f, s.R.height * s.R.height / s.Content);
            float by = s.R.y + (s.R.height - bh) * (s.Pos / max), bx = s.R.xMax + 7f;
            var hit = new Rect(bx - 6f, s.R.y, 16f, s.R.height);
            bool over = Over(hit), held = ActiveId == s.Id + 5;
            float h = Io.Anim(s.Id + 78, over || held ? 1f : 0f, 16f);
            Canvas.Round(bx, s.R.y, 4f, s.R.height, 2f, Theme.A(Theme.Bone, 0.04f));
            Canvas.Round(bx - h, by, 4f + h * 2f, bh, 3f, Theme.Mix(Theme.A(Theme.Bone, 0.20f), Theme.A(Theme.Accent, 0.8f), h));
            if (Io.Muted) return;
            if (Io.Down && over) { ActiveId = s.Id + 5; held = true; Io.Down = false; }
            if (held)
            {
                float np = Mathf.Clamp01((Io.Mouse.y - s.R.y - bh * 0.5f) / Mathf.Max(1f, s.R.height - bh)) * max;
                ScrollPos[s.Id] = np;
                Io.SetAnim(s.Id + 77, np);
                if (!Io.Held) ActiveId = 0;
            }
        }

        public static void ResetScroll(int id)
        {
            ScrollPos[id] = 0f;
            Io.SetAnim(id + 77, 0f);
        }

        // --- cartes --------------------------------------------------------------------------
        public static void Card(Rect r, string title, string icon)
        {
            Canvas.Round(r, 11f, Theme.Sheet);
            Canvas.RoundStroke(r, 11f, 1f, Theme.Line);
            if (string.IsNullOrEmpty(title)) return;
            float x = r.x + 18f;
            if (icon != null) { Icons.Draw(icon, x + 8f, r.y + 23f, 16f, Theme.Accent); x += 25f; }
            Canvas.Spaced(title.ToUpper(CultureInfo.CurrentCulture), x, r.y + 23f, 12.5f, 1.1f, Theme.Sub, Face.Display);
        }

        public static string Num(float v, string fmt) { return v.ToString(fmt, CultureInfo.InvariantCulture); }

        /// <summary>Petite touche de clavier dessinée. Renvoie sa largeur.</summary>
        public static float KeyCap(float x, float cy, string label)
        {
            float w = Mathf.Max(24f, Canvas.TextWidth(label, 12f, Face.Semi) + 14f);
            Canvas.Round(x, cy - 10f, w, 20f, 4.5f, new Color(0.16f, 0.21f, 0.18f, 0.95f));
            Canvas.RoundStroke(x, cy - 10f, w, 20f, 4.5f, 1f, Theme.Line2);
            Canvas.Text(label, x + w * 0.5f, cy, 12f, Theme.Bone, Face.Semi, Align.Center);
            return w;
        }

        public static float KeyCapWidth(string label) { return Mathf.Max(24f, Canvas.TextWidth(label, 12f, Face.Semi) + 14f); }
    }
}

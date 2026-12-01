using System.Collections.Generic;
using Canopee.Core;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Roue rapide : maintiens la touche, pousse la souris vers un favori, relâche.</summary>
    internal static class QuickWheel
    {
        private const int Max = 12;

        private static bool _open;
        private static float _t, _since;
        private static Vector2 _dir;
        private static int _sel = -1;
        private static readonly List<Mod> List = new List<Mod>();

        public static bool Visible { get { return _t > 0.01f || _open; } }

        private static void Collect()
        {
            List.Clear();
            var all = Mods.All;
            for (int i = 0; i < all.Count && List.Count < Max; i++)
                if (all[i].Fav && all[i].Kind != Kind.Value) List.Add(all[i]);
        }

        public static void Poll()
        {
            if (Shell.Open) { Close(false); return; }
            if (Input.GetKeyDown(Keys.Wheel) && Game.InWorld)
            {
                _since = Time.unscaledTime;
                _dir = Vector2.zero;
                _sel = -1;
                Collect();
            }
            if (Input.GetKey(Keys.Wheel) && _since > 0f && !_open && Time.unscaledTime - _since > 0.14f)
            {
                _open = true;
                GameInput.WheelOpen = true;
            }
            if (_open)
            {
                _dir += new Vector2(Input.GetAxisRaw("Mouse X"), -Input.GetAxisRaw("Mouse Y")) * 14f;
                if (_dir.magnitude > 100f) _dir = _dir.normalized * 100f;
                if (_dir.magnitude > 26f && List.Count > 0)
                {
                    float a = Mathf.Repeat(Mathf.Atan2(_dir.x, -_dir.y), Mathf.PI * 2f);
                    _sel = Mathf.FloorToInt(Mathf.Repeat(a / (Mathf.PI * 2f) * List.Count + 0.5f, List.Count));
                }
#if DEV
                else if (Application.isFocused) _sel = -1;
#else
                else _sel = -1;
#endif
                if (Input.GetKeyDown(KeyCode.Escape)) Close(false);
            }
            if (Input.GetKeyUp(Keys.Wheel)) Close(true);
        }

        private static void Close(bool run)
        {
            if (_open && run && _sel >= 0 && _sel < List.Count)
            {
                var m = List[_sel];
                if (!m.ConfirmText.Empty)
                {
                    Shell.SetOpen(true);
                    Shell.RunMod(m);
                }
                else if (m.Run() && m.Kind == Kind.Toggle)
                    Toast.Show(m.Name, m.On ? L.S("Activé", "On") : L.S("Désactivé", "Off"), m.On ? ToastKind.On : ToastKind.Off, m.Icon);
            }
            _open = false;
            _since = -1f;
            GameInput.WheelOpen = false;
        }

        public static void Draw()
        {
            if (!Io.Muted) _t = Mathf.MoveTowards(_t, _open ? 1f : 0f, Io.Dt / 0.11f);
            if (_t <= 0.01f) return;
            float e = 1f - (1f - _t) * (1f - _t);
            float old = Canvas.Alpha;
            Canvas.SetLayer(1);
            Canvas.Alpha = e;
            float cx = Canvas.W * 0.5f, cy = Canvas.H * 0.5f;
            float grow = Mathf.Max(0, List.Count - 8) * 9f;
            float r0 = 96f * (0.9f + 0.1f * e), r1 = (236f + grow) * (0.9f + 0.1f * e);
            Canvas.Glow(cx, cy, 420f, new Color(0f, 0f, 0f, 0.55f));
            Canvas.Circle(cx, cy, r1 + 5f, new Color(0.022f, 0.034f, 0.027f, 0.9f));
            int n = Mathf.Max(1, List.Count);
            float step = Mathf.PI * 2f / n;
            for (int i = 0; i < List.Count; i++)
            {
                var m = List[i];
                float mid = i * step - Mathf.PI * 0.5f;
                float a0 = mid - step * 0.5f + 0.012f, a1 = mid + step * 0.5f - 0.012f;
                bool sel = i == _sel;
                float s = Io.Anim(61000 + i, sel ? 1f : 0f, 20f), o = Io.Anim(61100 + i, m.Kind == Kind.Toggle && m.On ? 1f : 0f, 16f);
                float rr = r1 + 10f * s;
                Canvas.Sector(cx, cy, r0, rr, a0, a1, new Color(0.030f, 0.046f, 0.036f, 0.95f), new Color(0.062f, 0.094f, 0.072f, 0.95f));
                // cernes
                for (int k = 1; k < 6; k++)
                    Canvas.Arc(cx, cy, Mathf.Lerp(r0, rr, k / 6f), a0, a1, 1f, new Color(0.8f, 0.92f, 0.78f, 0.055f));
                if (o > 0.01f) Canvas.Sector(cx, cy, r0, rr, a0, a1, Theme.A(Theme.Accent, 0.03f * o), Theme.A(Theme.Accent, 0.20f * o));
                if (s > 0.01f) Canvas.Sector(cx, cy, r0, rr, a0, a1, Theme.A(Theme.Accent, 0.04f * s), Theme.A(Theme.Accent, 0.34f * s));
                Canvas.Arc(cx, cy, rr + 3f, a0, a1, 4f, Theme.Mix(Theme.Mix(new Color(0.14f, 0.18f, 0.14f, 1f), Theme.Accent, o), Theme.Accent, s));
                float q = Mathf.Lerp(r0, rr, 0.56f), x = cx + Mathf.Cos(mid) * q, y = cy + Mathf.Sin(mid) * q;
                Color c = !m.Usable ? Theme.Faint : sel || o > 0.5f ? Theme.Accent : Theme.Sub;
                Icons.Draw(m.Icon, x, y - 9f, 27f, c);
                string name = m.Name;
                Canvas.Text(name, x, y + 18f, 12.5f, !m.Usable ? Theme.Faint : sel ? Theme.Bone : Theme.Sub, Face.Semi, Align.Center, 128f);
            }
            Canvas.Circle(cx, cy, r0 - 8f, new Color(0.024f, 0.037f, 0.029f, 0.97f));
            Canvas.CircleStroke(cx, cy, r0 - 8f, 1.2f, Theme.Line2);
            if (_sel >= 0 && _sel < List.Count)
            {
                var m = List[_sel];
                Canvas.Text(m.Name, cx, cy - 11f, 15.5f, Theme.Bone, Face.Semi, Align.Center, 158f);
                string st = !m.Usable ? m.Why : m.Kind == Kind.Toggle ? (m.On ? L.S("Couper", "Turn off") : L.S("Allumer", "Turn on")) : m.Kind == Kind.Choice ? m.Options[m.Index].ToString() : L.S("Lancer", "Run");
                Canvas.Text(st, cx, cy + 13f, 13f, m.Usable ? Theme.Accent : Theme.Warn, Face.Regular, Align.Center, 150f);
            }
            else if (List.Count == 0)
            {
                Canvas.Text(L.S("Aucun favori", "No favourite"), cx, cy - 9f, 15f, Theme.Bone, Face.Semi, Align.Center);
                Canvas.Text(L.S("Étoile un mod dans le menu", "Star a mod in the menu"), cx, cy + 13f, 12f, Theme.Mute, Face.Regular, Align.Center, 160f);
            }
            else Canvas.Text(L.S("Pousse la souris", "Move the mouse"), cx, cy, 13.5f, Theme.Mute, Face.Regular, Align.Center);
            float dm = _dir.magnitude;
            if (dm > 4f) Canvas.Circle(cx + _dir.x / 100f * (r0 - 20f), cy + _dir.y / 100f * (r0 - 20f), 4f, Theme.Accent);
            Canvas.Alpha = old;
            Canvas.SetLayer(0);
        }
    }
}

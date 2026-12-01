using System.Collections.Generic;
using Canopee.Core;
using UnityEngine;

namespace Canopee.UI
{
    internal enum ToastKind { On, Off, Info, Warn, Danger }

    /// <summary>Petits messages en haut de l'écran.</summary>
    internal static class Toast
    {
        private sealed class Item
        {
            public string Title, Body, Icon;
            public ToastKind Kind;
            public float Born, Life, Y, Width;
            public bool Placed;
        }

        private static readonly List<Item> Items = new List<Item>();

        public static bool Enabled = true;

        public static void Show(string title, string body, ToastKind kind, string icon) { Show(title, body, kind, icon, 0f); }

        public static void Show(string title, string body, ToastKind kind, string icon, float life)
        {
            if (!Enabled && kind != ToastKind.Danger && kind != ToastKind.Warn) return;
            for (int i = Items.Count - 1; i >= 0; i--)
                if (Items[i].Title == title) Items.RemoveAt(i);
            Items.Add(new Item
            {
                Title = title, Body = body, Kind = kind, Icon = icon,
                Born = Time.unscaledTime, Life = life > 0f ? life : kind == ToastKind.Warn || kind == ToastKind.Danger ? 3.6f : 2.2f
            });
            while (Items.Count > 4) Items.RemoveAt(0);
        }

        public static void Info(string title, string body, string icon) { Show(title, body, ToastKind.Info, icon); }

        public static bool Any { get { return Items.Count > 0; } }

        public static void Draw()
        {
            float now = Time.unscaledTime;
            for (int i = Items.Count - 1; i >= 0; i--)
                if (now - Items[i].Born > Items[i].Life) Items.RemoveAt(i);
            if (Items.Count == 0) return;
            int layer = Canvas.CurrentLayer;
            Canvas.SetLayer(3);
            Canvas.PushNoClip();
            for (int i = 0; i < Items.Count; i++)
            {
                var t = Items[i];
                float age = now - t.Born;
                float a = Mathf.Clamp01(age / 0.16f) * Mathf.Clamp01((t.Life - age) / 0.3f);
                float target = 26f + (Items.Count - 1 - i) * 56f;
                if (!t.Placed) { t.Y = target - 14f; t.Placed = true; }
                t.Y = Mathf.Lerp(t.Y, target, 1f - Mathf.Exp(-14f * Io.Dt));
                float tw = Canvas.TextWidth(t.Title, 15f, Face.Semi), bw = Canvas.TextWidth(t.Body, 13.5f, Face.Regular);
                float w = 54f + tw + (bw > 0f ? 14f + bw : 0f) + 20f, h = 44f, x = (Canvas.W - w) * 0.5f;
                Color col = t.Kind == ToastKind.On || t.Kind == ToastKind.Info ? Theme.Accent
                    : t.Kind == ToastKind.Off ? Theme.Mute : t.Kind == ToastKind.Warn ? Theme.Warn : Theme.Danger;
                float old = Canvas.Alpha;
                Canvas.Alpha = a;
                Canvas.Shadow(x, t.Y, w, h, 10f, 18f, new Color(0f, 0f, 0f, 0.4f));
                Canvas.Round(x, t.Y, w, h, 10f, new Color(0.04f, 0.062f, 0.05f, 0.95f));
                Canvas.RoundStroke(x, t.Y, w, h, 10f, 1f, Theme.Line2);
                // balise de peinture, comme sur un sentier
                Canvas.Round(x + 10f, t.Y + 10f, 4f, h - 20f, 1.5f, col);
                Icons.Draw(Icons.Has(t.Icon) ? t.Icon : "info", x + 33f, t.Y + h * 0.5f, 20f, col);
                Canvas.Text(t.Title, x + 54f, t.Y + h * 0.5f, 15f, Theme.Bone, Face.Semi);
                if (bw > 0f) Canvas.Text(t.Body, x + 54f + tw + 14f, t.Y + h * 0.5f, 13.5f, t.Kind == ToastKind.Off ? Theme.Mute : Theme.Sub, Face.Regular);
                Canvas.Alpha = old;
            }
            Canvas.PopClip();
            Canvas.SetLayer(layer);
        }
    }
}

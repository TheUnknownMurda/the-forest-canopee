using System;
using System.Collections.Generic;
using Canopee.Core;
using TheForest.Utils;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>
    /// Colonne de droite : les constantes du joueur, en jauges qu'on tire à la souris et qu'on verrouille,
    /// puis la liste des mods allumés.
    /// </summary>
    internal static class Rail
    {
        internal sealed class Gauge
        {
            public string Id, Icon;
            public Tx Name;
            public Color Color;
            public float Max = 100f;
            public bool Invert;
            public Func<float> Get;
            public Action<float> Set;
            public bool Locked;
            public float LockValue;
            public string Unit = "";
            public bool Percent = true;
        }

        public static readonly List<Gauge> Gauges = new List<Gauge>();

        private static PlayerStats St { get { return LocalPlayer.Stats; } }

        public static void Init()
        {
            Add("sante", "coeur", "Santé", "Health", Theme.Danger, 100f, () => St.Health, v => { St.Health = v; St.HealthTarget = v; });
            Add("energie", "eclair", "Énergie", "Energy", Theme.Warn, 100f, () => St.Energy, v => St.Energy = v);
            Add("endurance", "pas", "Endurance", "Stamina", Theme.Leaf, 100f, () => St.Stamina, v => St.Stamina = v);
            Add("satiete", "viande", "Satiété", "Fullness", Theme.Bark, 1f, () => St.Fullness, v => St.Fullness = v);
            Add("eau", "goutte", "Hydratation", "Hydration", Theme.Water, 1f, () => 1f - St.Thirst, v => St.Thirst = 1f - v);
            Add("chaleur", "flamme", "Chaleur", "Warmth", Theme.Hex(0xFF9D5C), 1f,
                () => 1f - Mathf.Clamp01(St.FrostScript == null ? 0f : St.FrostScript.coverage / 0.5f),
                v => { if (St.FrostScript != null) St.FrostScript.coverage = (1f - v) * 0.49f; });
            Add("souffle", "poumon", "Souffle", "Breath", Theme.Hex(0x9AD7F5), 1f,
                () => Mathf.Clamp01(St.AirBreathing.CurrentLungAir / Mathf.Max(1f, St.AirBreathing.MaxLungAirCapacityFinal)),
                v => { St.AirBreathing.CurrentLungAirTimer.Reset(); St.AirBreathing.CurrentLungAir = v * St.AirBreathing.MaxLungAirCapacityFinal; });
            Add("batterie", "batterie", "Lampe", "Flashlight", Theme.Hex(0xF2E58A), 100f, () => St.BatteryCharge, v => St.BatteryCharge = v);
            Add("raison", "cerveau", "Santé mentale", "Sanity", Theme.Violet, 100f, () => St.Sanity.CurrentSanity, v => St.Sanity.CurrentSanity = v);
        }

        private static void Add(string id, string icon, string fr, string en, Color c, float max, Func<float> get, Action<float> set)
        {
            Gauges.Add(new Gauge { Id = id, Icon = icon, Name = new Tx(fr, en), Color = c, Max = max, Get = get, Set = set });
        }

        /// <summary>Les jauges verrouillées gardent leur valeur.</summary>
        public static void Tick()
        {
            if (!Game.InWorld || Game.Blocked || !Game.Alive) return;
            for (int i = 0; i < Gauges.Count; i++)
            {
                var g = Gauges[i];
                if (!g.Locked) continue;
                try { g.Set(g.LockValue); }
                catch (Exception) { g.Locked = false; }
            }
        }

        public static void UnlockAll() { for (int i = 0; i < Gauges.Count; i++) Gauges[i].Locked = false; }

        public static void Draw(Rect area)
        {
            float h = 46f + Gauges.Count * 37f + 14f;
            var card = new Rect(area.x, area.y, area.width, h);
            Ui.Card(card, L.S("Constantes", "Vitals"), "coeur");
            var all = new Rect(card.xMax - 112f, card.y + 10f, 96f, 26f);
            if (Ui.Button(all, L.S("Tout remplir", "Fill all"), null, Ui.Look.Soft, !Game.Blocked))
                for (int i = 0; i < Gauges.Count; i++)
                {
                    Gauges[i].Set(Gauges[i].Max);
                    if (Gauges[i].Locked) Gauges[i].LockValue = Gauges[i].Max;
                }
            float y = card.y + 46f;
            for (int i = 0; i < Gauges.Count; i++)
            {
                DrawGauge(Gauges[i], card.x + 16f, y, card.width - 32f);
                y += 37f;
            }
            DrawActive(new Rect(area.x, card.yMax + 16f, area.width, area.yMax - card.yMax - 16f));
        }

        private static void DrawGauge(Gauge g, float x, float y, float w)
        {
            int id = Io.Id(g.Id, 88);
            float v;
            try { v = g.Get(); }
            catch (Exception) { v = 0f; }
            float t = Mathf.Clamp01(v / g.Max);
            var bar = new Rect(x + 28f, y + 18f, w - 28f - 34f, 8f);
            var hit = new Rect(bar.x - 4f, y, bar.width + 8f, 34f);
            bool enabled = !Game.Blocked;
            bool over = enabled && Ui.Over(hit), held = Ui.ActiveId == id;
            float h = Io.Anim(id + 1, over || held ? 1f : 0f, 18f);
            float ta = Io.Anim(id + 2, t, held ? 40f : 10f);
            Icons.Draw(g.Icon, x + 10f, y + 16f, 18f, Theme.Mix(g.Color, Color.white, h * 0.2f));
            Canvas.Text(g.Name, bar.x, y + 8f, 13f, Theme.Mix(Theme.Sub, Theme.Bone, h), Face.Regular);
            Canvas.Text(Mathf.RoundToInt(t * 100f) + " %", bar.xMax, y + 8f, 13f, Theme.Bone, Face.Display, Align.Right);
            Canvas.Round(bar.x, bar.y - h, bar.width, bar.height + 2f * h, 4f, new Color(0.14f, 0.19f, 0.16f, 1f));
            if (ta > 0.005f)
                Canvas.RoundGrad(bar.x, bar.y - h, Mathf.Max(8f, bar.width * ta), bar.height + 2f * h, 4f, Theme.A(g.Color, 0.75f), g.Color, true);
            if (h > 0.01f) Canvas.Circle(bar.x + bar.width * ta, bar.center.y, 6.5f * h, Theme.Bone);

            if (!Io.Muted && enabled)
            {
                if (Io.Down && over) { Ui.ActiveId = id; held = true; Io.Down = false; }
                if (held)
                {
                    float nv = Mathf.Clamp01((Io.Mouse.x - bar.x) / bar.width) * g.Max;
                    g.Set(nv);
                    if (g.Locked) g.LockValue = nv;
                    if (!Io.Held) Ui.ActiveId = 0;
                }
            }
            var lk = new Rect(x + w - 28f, y + 4f, 28f, 28f);
            bool lo = Ui.Over(lk);
            if (g.Locked) Canvas.Round(lk, 7f, Theme.A(Theme.Accent, 0.16f));
            Icons.Draw(g.Locked ? "cadenas" : "cadenas2", lk.center.x, lk.center.y, 16f, g.Locked ? Theme.Accent : lo ? Theme.Bone : Theme.Faint);
            if (lo) Ui.Tip(id + 5, null, g.Locked ? L.S("Laisser varier", "Let it change") : L.S("Figer à cette valeur", "Freeze at this value"), null);
            if (enabled && Ui.Click(lk))
            {
                g.Locked = !g.Locked;
                g.LockValue = v;
            }
        }

        private static void DrawActive(Rect area)
        {
            if (area.height < 90f) return;
            int n = Mods.ActiveCount;
            float rowH = 31f;
            int shown = Mathf.Min(n, Mathf.FloorToInt((area.height - 58f) / rowH));
            float h = n == 0 ? 92f : 50f + shown * rowH + (shown < n ? 24f : 8f);
            var card = new Rect(area.x, area.y, area.width, h);
            Ui.Card(card, L.S("Allumés", "Running"), "eclair");
            if (n == 0)
            {
                Canvas.Text(L.S("Aucun mod allumé pour l'instant.", "No mod is running yet."), card.x + 18f, card.y + 62f, 13f, Theme.Mute, Face.Regular);
                return;
            }
            Canvas.Text(n.ToString(), card.xMax - 18f, card.y + 23f, 15f, Theme.Accent, Face.Display, Align.Right);
            float y = card.y + 46f;
            int k = 0;
            var list = Mods.All;
            for (int i = 0; i < list.Count && k < shown; i++)
            {
                var m = list[i];
                if (!m.On || !m.Counts) continue;
                var r = new Rect(card.x + 8f, y, card.width - 16f, rowH - 2f);
                bool over = Ui.Over(r);
                if (over) Canvas.Round(r, 7f, Theme.A(Theme.Danger, 0.13f));
                Icons.Draw(over ? "fermer" : m.Icon, r.x + 18f, r.center.y, 15f, over ? Theme.Danger : m.Usable ? Theme.Accent : Theme.Mute);
                Canvas.Text(m.Name, r.x + 36f, r.center.y, 13.5f, m.Usable ? Theme.Bone : Theme.Mute, Face.Regular, Align.Left, r.width - (m.HasVal ? 96f : 48f));
                if (m.HasVal) Canvas.Text(m.ValText(m.Val), r.xMax - 10f, r.center.y, 13f, Theme.Sub, Face.Display, Align.Right);
                if (Ui.Click(r)) { m.Set(false); break; }
                y += rowH;
                k++;
            }
            if (shown < n) Canvas.Text("+ " + (n - shown), card.x + 26f, y + 10f, 13f, Theme.Mute, Face.Regular);
        }
    }
}

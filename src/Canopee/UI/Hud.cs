using System;
using System.Collections.Generic;
using Canopee.Core;
using TheForest.Items;
using TheForest.Items.World;
using TheForest.Utils;
using UnityEngine;
using D = Canopee.Definitions;
using Object = UnityEngine.Object;
using Scene = TheForest.Utils.Scene;

namespace Canopee.UI
{
    /// <summary>Affichage en jeu : repères, radar, boussole, carnet de bord, réticule.</summary>
    internal static class Hud
    {
        private struct Spot
        {
            public Vector3 Pos;
            public string Name;
            public Color Color;
            public string Icon;
        }

        private static readonly List<Spot> Items = new List<Spot>();
        private static readonly List<Spot> Cases = new List<Spot>();
        private static readonly List<Spot> Homes = new List<Spot>();
        private static float _nextItems, _nextCases, _nextHomes;
        private static float _fps = 60f;

        public static bool Wanted
        {
            get
            {
                if (D.Fps == null) return false;
                if (D.Fps.On || D.Cross.Index > 0) return true;
                if (!Game.InWorld) return false;
                return D.EspEnemy.On || D.EspAnimal.On || D.EspMate.On || D.EspItem.On || D.EspCase.On || D.EspCave.On || D.EspHome.On || D.EspMark.On
                    || D.Radar.On || D.Alert.On || D.Info.On || D.Compass.On;
            }
        }

        public static void Tick()
        {
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0005f, Time.unscaledDeltaTime), 0.06f);
            if (!Game.InWorld) { Entities.Clear(); Items.Clear(); Cases.Clear(); Homes.Clear(); return; }
            Entities.Refresh();
            float t = Time.unscaledTime;
            if (D.EspItem.Active && t > _nextItems) { _nextItems = t + 1.1f; ScanItems(); }
            if (D.EspCase.Active && t > _nextCases) { _nextCases = t + 3f; ScanCases(); }
            if (D.EspHome.Active && t > _nextHomes) { _nextHomes = t + 4f; ScanHomes(); }
        }

        private static void ScanItems()
        {
            Items.Clear();
            foreach (var c in Physics.OverlapSphere(Game.Pos, 60f, LayerMask.GetMask("PickUp"), QueryTriggerInteraction.Collide))
            {
                var p = c.GetComponent<PickUp>();
                if (p == null || !p.enabled && !c.enabled || p.Used) continue;
                var e = Catalog.Of(p._itemId);
                if (e == null) continue;
                Items.Add(new Spot { Pos = c.bounds.center, Name = e.Name, Color = e.Cat == 7 ? Theme.Violet : e.Cat == 1 ? Theme.Danger : e.Cat == 3 ? Theme.Leaf : Theme.Sub });
                if (Items.Count >= 140) break;
            }
        }

        private static void ScanCases()
        {
            Cases.Clear();
            foreach (var go in GameObject.FindGameObjectsWithTag("suitCase"))
                if (go.activeInHierarchy) Cases.Add(new Spot { Pos = go.transform.position, Name = L.S("Valise", "Suitcase"), Color = Theme.Warn, Icon = "caisse" });
        }

        private static void ScanHomes()
        {
            Homes.Clear();
            foreach (var s in Registry.Shelters)
                if (s.gameObject.activeInHierarchy) Homes.Add(new Spot { Pos = s.transform.position, Name = L.S("Abri", "Shelter"), Color = Theme.Leaf, Icon = "maison" });
            foreach (var f in Registry.Fires)
                if (f.gameObject.activeInHierarchy) Homes.Add(new Spot { Pos = f.transform.position, Name = f.CurrentLit ? L.S("Feu allumé", "Lit fire") : L.S("Feu", "Fire"), Color = f.CurrentLit ? Theme.Hex(0xFF9D5C) : Theme.Mute, Icon = "feu" });
        }

        public static Color ColorOf(Beast b)
        {
            switch (b)
            {
                case Beast.Armsy: case Beast.Virginia: case Beast.Cowman: case Beast.Girl: case Beast.Baby: case Beast.Worm: return Theme.Violet;
                case Beast.Pale: case Beast.Skinned: return Theme.Hex(0xE7D9F2);
                case Beast.Leader: case Beast.Painted: case Beast.Fireman: return Theme.Hex(0xFF9D5C);
                case Beast.Cannibal: case Beast.Skinny: return Theme.Danger;
                case Beast.Shark: case Beast.Crocodile: return Theme.Warn;
            }
            return Theme.Leaf;
        }

        // --- projection ----------------------------------------------------------------------
        private static Camera _cam;

        private static bool Project(Vector3 w, out Vector2 p)
        {
            Vector3 s = _cam.WorldToScreenPoint(w);
            p = new Vector2(s.x / Canvas.S, (Screen.height - s.y) / Canvas.S);
            return s.z > 0.3f;
        }

        public static void Draw()
        {
            if (!Wanted) return;
            Canvas.SetLayer(0);
            if (Game.InWorld && LocalPlayer.MainCam != null)
            {
                _cam = LocalPlayer.MainCam;
                // menu ouvert : les repères ne restent que sur la page Vision, pour les régler
                bool view = Shell.Open ? Shell.Current == Page.Vision && Shell.Search.Length == 0 : LocalPlayer.CurrentView == TheForest.Items.Inventory.PlayerInventory.PlayerViews.World;
                if (view)
                {
                    D.CamRig.Push();
                    try { Markers(); }
                    finally { D.CamRig.Pop(); }
                    if (!Shell.Open)
                    {
                        if (D.Alert.Active) Alerts();
                        if (D.Radar.Active) RadarDisc(Canvas.W - 128f, 136f, 98f);
                        if (D.Compass.Active) Ribbon();
                    }
                }
                if (D.Info.Active && !Shell.Open) Logbook();
            }
            if (Shell.Open) return;
            if (D.Cross.Index > 0 && (!Game.InWorld || Game.Playing)) Crosshair();
            if (D.Fps.On)
            {
                string s = Mathf.RoundToInt(_fps) + L.S(" ips", " fps");
                Canvas.Text(s, Canvas.W - 22f, Canvas.H - 24f, 14f, new Color(0f, 0f, 0f, 0.7f), Face.Display, Align.Right);
                Canvas.Text(s, Canvas.W - 23f, Canvas.H - 25f, 14f, _fps > 50f ? Theme.Accent : _fps > 28f ? Theme.Warn : Theme.Danger, Face.Display, Align.Right);
            }
        }

        // --- repères -------------------------------------------------------------------------
        private static void Markers()
        {
            float max = D.EspDist.Val;
            if (D.EspItem.Active) for (int i = 0; i < Items.Count; i++) Tag(Items[i].Pos, Items[i].Name, Items[i].Color, null, 60f, 12f);
            if (D.EspCase.Active) for (int i = 0; i < Cases.Count; i++) Tag(Cases[i].Pos, Cases[i].Name, Cases[i].Color, Cases[i].Icon, max, 12.5f);
            if (D.EspHome.Active) for (int i = 0; i < Homes.Count; i++) Tag(Homes[i].Pos + Vector3.up, Homes[i].Name, Homes[i].Color, Homes[i].Icon, Homes[i].Icon == "feu" ? 250f : 5000f, 12.5f);
            if (D.EspMark.Active)
                for (int i = 0; i < Travel.Marks.Count; i++) Tag(Travel.Marks[i].Pos + Vector3.up, Travel.Marks[i].Name, Theme.Accent, "drapeau", 9000f, 13f);
            if (D.EspCave.Active)
                for (int i = 0; i < Atlas.All.Count; i++)
                {
                    var a = Atlas.All[i];
                    if (a.Group == 1) Tag(a.Pos + Vector3.up * 2f, Atlas.CaveName(a.CaveNum), Theme.Water, "grotte", 1000f, 12.5f);
                }
            if (D.EspAnimal.Active)
                for (int i = 0; i < Entities.Animals.Count; i++)
                {
                    var a = Entities.Animals[i];
                    if (a.Go != null && a.Go.activeInHierarchy) Body(a.Tr.position, 1.4f, Entities.NameOf(a.Kind), ColorOf(a.Kind), -1f, max);
                }
            if (D.EspEnemy.Active)
                for (int i = 0; i < Entities.Enemies.Count; i++)
                {
                    var e = Entities.Enemies[i];
                    if (!e.Alive) continue;
                    float hp = e.Health != null && e.MaxSeen > 0 ? Mathf.Clamp01((float)e.Health.Health / e.MaxSeen) : -1f;
                    Body(e.Pos, e.Height, Entities.NameOf(e.Kind), ColorOf(e.Kind), hp, max);
                }
            if (D.EspMate.Active)
                for (int i = 0; i < Entities.Mates.Count; i++)
                {
                    var m = Entities.Mates[i];
                    if (m.Go != null) Body(m.Tr.position, 4.6f, m.Name, Theme.Water, -1f, 9000f);
                }
        }

        private static void Shade(string s, float x, float y, float size, Color c, Face f)
        {
            Canvas.Text(s, x + 1f, y + 1f, size, new Color(0f, 0f, 0f, 0.75f * c.a), f, Align.Center);
            Canvas.Text(s, x, y, size, c, f, Align.Center);
        }

        private static void Tag(Vector3 w, string name, Color c, string icon, float max, float size)
        {
            float d = Vector3.Distance(w, _cam.transform.position);
            if (d > max) return;
            Vector2 p;
            if (!Project(w, out p) || p.x < -40f || p.x > Canvas.W + 40f || p.y < -20f || p.y > Canvas.H + 20f) return;
            float a = Mathf.Clamp(1.1f - d / max * 0.55f, 0.35f, 1f);
            c.a = a;
            if (icon != null)
            {
                Canvas.Circle(p.x, p.y - 13f, 11f, new Color(0.02f, 0.035f, 0.026f, 0.72f * a));
                Canvas.CircleStroke(p.x, p.y - 13f, 11f, 1.2f, c);
                Icons.Draw(icon, p.x, p.y - 13f, 13f, c);
            }
            else Canvas.Circle(p.x, p.y, 2.4f, c);
            Shade(name + "  " + Mathf.RoundToInt(d) + " m", p.x, p.y + 9f, size, c, Face.Semi);
        }

        private static void Body(Vector3 feet, float height, string name, Color c, float hp, float max)
        {
            float d = Vector3.Distance(feet, _cam.transform.position);
            if (d > max) return;
            Vector2 a, b;
            if (!Project(feet, out a) || !Project(feet + Vector3.up * height, out b)) return;
            float h = Mathf.Abs(a.y - b.y), w = h * 0.46f;
            float x = (a.x + b.x) * 0.5f, top = Mathf.Min(a.y, b.y), bottom = Mathf.Max(a.y, b.y);
            if (x < -w || x > Canvas.W + w || bottom < 0f || top > Canvas.H) return;
            c.a = Mathf.Clamp(1.1f - d / max * 0.5f, 0.4f, 1f);
            if (D.EspLine.On) Canvas.Line(Canvas.W * 0.5f, Canvas.H, x, bottom, 1f, Theme.A(c, 0.45f));
            if (D.EspBox.On && h > 8f)
            {
                float k = Mathf.Min(w, h) * 0.28f;
                Corner(x - w * 0.5f, top, k, k, c);
                Corner(x + w * 0.5f, top, -k, k, c);
                Corner(x - w * 0.5f, bottom, k, -k, c);
                Corner(x + w * 0.5f, bottom, -k, -k, c);
            }
            float ty = top - 10f;
            if (D.EspHealth.On && hp >= 0f)
            {
                float bw = Mathf.Clamp(w, 34f, 90f);
                Canvas.Round(x - bw * 0.5f - 1f, top - 7f, bw + 2f, 5f, 2f, new Color(0f, 0f, 0f, 0.65f));
                Canvas.Round(x - bw * 0.5f, top - 6f, bw * hp, 3f, 1.5f, Color.Lerp(Theme.Danger, Theme.Leaf, hp));
                ty -= 9f;
            }
            Shade(name + "  " + Mathf.RoundToInt(d) + " m", x, ty, 13f, c, Face.Semi);
            if (!D.EspBox.On && h < 12f) Canvas.Circle(x, bottom, 2.2f, c);
        }

        private static void Corner(float x, float y, float dx, float dy, Color c)
        {
            Canvas.Line(x, y, x + dx, y, 1.6f, c);
            Canvas.Line(x, y, x, y + dy, 1.6f, c);
        }

        // --- alerte --------------------------------------------------------------------------
        private static void Alerts()
        {
            float r = D.Alert.Val;
            Vector3 f = LocalPlayer.MainCamTr.forward;
            float yaw = Mathf.Atan2(f.x, f.z);
            float cx = Canvas.W * 0.5f, cy = Canvas.H * 0.5f;
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7f);
            for (int i = 0; i < Entities.Enemies.Count; i++)
            {
                var e = Entities.Enemies[i];
                if (!e.Alive) continue;
                Vector3 d = e.Pos - Game.Pos;
                float m = d.magnitude;
                if (m > r) continue;
                float ang = Mathf.Atan2(d.x, d.z) - yaw;
                float t = 1f - m / r;
                float px = cx + Mathf.Sin(ang) * 178f, py = cy - Mathf.Cos(ang) * 178f;
                Color c = Theme.A(Theme.Danger, (0.35f + 0.65f * t) * pulse);
                Vector2 dir = new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang)), n = new Vector2(-dir.y, dir.x);
                float s = 9f + 8f * t;
                Canvas.Triangle(px + dir.x * s, py + dir.y * s, px + n.x * s * 0.75f, py + n.y * s * 0.75f, px - n.x * s * 0.75f, py - n.y * s * 0.75f, c);
                if (Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, 0f)) > 55f)
                {
                    bool left = Mathf.Sin(ang) < 0f;
                    Color e0 = Theme.A(Theme.Danger, 0.26f * t * pulse), e1 = Theme.A(Theme.Danger, 0f);
                    if (left) Canvas.RectH(0f, 0f, 150f, Canvas.H, e0, e1);
                    else Canvas.RectH(Canvas.W - 150f, 0f, 150f, Canvas.H, e1, e0);
                }
            }
        }

        // --- radar ---------------------------------------------------------------------------
        private static void RadarDisc(float cx, float cy, float r)
        {
            float range = D.Radar.Val;
            Vector3 f = LocalPlayer.MainCamTr.forward;
            float yaw = Mathf.Atan2(f.x, f.z);
            Canvas.Circle(cx, cy, r + 3f, new Color(0.02f, 0.035f, 0.026f, 0.72f));
            for (int i = 1; i <= 3; i++) Canvas.CircleStroke(cx, cy, r * i / 3f, 1f, new Color(0.8f, 0.92f, 0.78f, 0.12f));
            Canvas.CircleStroke(cx, cy, r + 2f, 2f, Theme.A(Theme.Accent, 0.55f));
            Canvas.Sector(cx, cy, 0f, r, -Mathf.PI * 0.5f - 0.6f, -Mathf.PI * 0.5f + 0.6f, Theme.A(Theme.Accent, 0.13f), Theme.A(Theme.Accent, 0f));
            float na = Mathf.PI - yaw;
            Canvas.Text(L.S("N", "N"), cx + Mathf.Sin(na) * (r - 11f), cy - Mathf.Cos(na) * (r - 11f), 12f, Theme.Accent, Face.Display, Align.Center);
            for (int i = 0; i < Entities.Animals.Count; i++)
                if (Entities.Animals[i].Go != null) Blip(Entities.Animals[i].Tr.position, cx, cy, r, range, yaw, Theme.A(Theme.Leaf, 0.85f), 2.2f);
            if (D.EspHome.Active) for (int i = 0; i < Homes.Count; i++) Blip(Homes[i].Pos, cx, cy, r, range, yaw, Theme.Warn, 2.6f);
            for (int i = 0; i < Entities.Mates.Count; i++)
                if (Entities.Mates[i].Go != null) Blip(Entities.Mates[i].Tr.position, cx, cy, r, range, yaw, Theme.Water, 3.6f);
            for (int i = 0; i < Entities.Enemies.Count; i++)
                if (Entities.Enemies[i].Alive) Blip(Entities.Enemies[i].Pos, cx, cy, r, range, yaw, ColorOf(Entities.Enemies[i].Kind), 3.4f);
            Canvas.Triangle(cx, cy - 6f, cx - 4.5f, cy + 5f, cx + 4.5f, cy + 5f, Theme.Bone);
            Shade(Mathf.RoundToInt(range) + " m", cx, cy + r + 16f, 12.5f, Theme.Bone, Face.Display);
        }

        private static void Blip(Vector3 w, float cx, float cy, float r, float range, float yaw, Color c, float s)
        {
            Vector3 d = w - Game.Pos;
            float m = new Vector2(d.x, d.z).magnitude;
            if (m > range) return;
            float a = Mathf.Atan2(d.x, d.z) - yaw, q = m / range * r;
            float x = cx + Mathf.Sin(a) * q, y = cy - Mathf.Cos(a) * q;
            Canvas.Circle(x, y, s + 1.2f, new Color(0f, 0f, 0f, 0.5f));
            Canvas.Circle(x, y, s, c);
            if (d.y > 6f) Canvas.Triangle(x, y - s - 5f, x - 3f, y - s - 1f, x + 3f, y - s - 1f, c);
            else if (d.y < -6f) Canvas.Triangle(x, y + s + 5f, x - 3f, y + s + 1f, x + 3f, y + s + 1f, c);
        }

        // --- boussole ------------------------------------------------------------------------
        private static readonly string[] CardFr = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" }, CardEn = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        private static void Ribbon()
        {
            Vector3 f = LocalPlayer.MainCamTr.forward;
            // le nord du jeu est vers les z négatifs (comme sur sa boussole)
            float yaw = Mathf.Repeat(Mathf.Atan2(-f.x, -f.z) * Mathf.Rad2Deg, 360f);
            const float w = 520f, span = 130f;
            float cx = Canvas.W * 0.5f, y = 34f;
            Canvas.RectH(cx - w * 0.5f, y - 18f, w * 0.5f, 36f, new Color(0.02f, 0.035f, 0.026f, 0f), new Color(0.02f, 0.035f, 0.026f, 0.6f));
            Canvas.RectH(cx, y - 18f, w * 0.5f, 36f, new Color(0.02f, 0.035f, 0.026f, 0.6f), new Color(0.02f, 0.035f, 0.026f, 0f));
            for (int deg = 0; deg < 360; deg += 15)
            {
                float d = Mathf.DeltaAngle(yaw, deg);
                if (Mathf.Abs(d) > span * 0.5f) continue;
                float x = cx + d / (span * 0.5f) * w * 0.5f, a = 1f - Mathf.Abs(d) / (span * 0.5f);
                if (deg % 45 == 0) Canvas.Text((L.Fr ? CardFr : CardEn)[deg / 45], x, y - 2f, deg % 90 == 0 ? 17f : 13f, Theme.A(deg == 0 ? Theme.Accent : Theme.Bone, a), Face.Display, Align.Center);
                else Canvas.Rect(x - 0.6f, y - 5f, 1.2f, 8f, Theme.A(Theme.Sub, a * 0.7f));
            }
            for (int i = 0; i < Travel.Marks.Count; i++) Pin(Travel.Marks[i].Pos, yaw, cx, y, w, span, Theme.Accent);
            for (int i = 0; i < Entities.Mates.Count; i++) if (Entities.Mates[i].Go != null) Pin(Entities.Mates[i].Tr.position, yaw, cx, y, w, span, Theme.Water);
            Canvas.Triangle(cx, y + 11f, cx - 5f, y + 17f, cx + 5f, y + 17f, Theme.Accent);
            Shade(Mathf.RoundToInt(yaw) + "°", cx, y + 28f, 12.5f, Theme.Bone, Face.Display);
        }

        private static void Pin(Vector3 w, float yaw, float cx, float y, float width, float span, Color c)
        {
            Vector3 d = w - Game.Pos;
            float a = Mathf.DeltaAngle(yaw, Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg);
            if (Mathf.Abs(a) > span * 0.5f) return;
            Canvas.Circle(cx + a / (span * 0.5f) * width * 0.5f, y - 15f, 3.2f, c);
        }

        // --- carnet de bord ------------------------------------------------------------------
        private static void Logbook()
        {
            float x = 22f, y = 22f, w = 208f, h = 122f;
            Canvas.Round(x, y, w, h, 10f, new Color(0.02f, 0.035f, 0.026f, 0.7f));
            Canvas.Round(x, y + 14f, 3f, h - 28f, 1.5f, Theme.Accent);
            Canvas.Text(L.S("Jour ", "Day ") + Clock.Day, x + 18f, y + 24f, 17f, Theme.Bone, Face.Display);
            Canvas.Text(Game.HourText, x + w - 16f, y + 24f, 17f, Theme.Accent, Face.Display, Align.Right);
            Vector3 p = Game.Pos;
            Canvas.Text(Mathf.RoundToInt(p.x) + " , " + Mathf.RoundToInt(p.z), x + 18f, y + 50f, 13.5f, Theme.Sub, Face.Display);
            Canvas.Text(L.S("alt. ", "alt. ") + Mathf.RoundToInt(p.y) + " m", x + w - 16f, y + 50f, 13.5f, Theme.Sub, Face.Display, Align.Right);
            int near = Entities.EnemiesWithin(60f);
            Canvas.Text(LocalPlayer.IsInCaves ? L.S("Dans une grotte", "In a cave") : Scene.WeatherSystem.Raining ? L.S("Il pleut", "Raining") : L.S("À découvert", "Outdoors"), x + 18f, y + 75f, 13f, Theme.Mute, Face.Regular);
            var v = LocalPlayer.Rigidbody.velocity;
            v.y = 0f;
            Canvas.Text(v.magnitude.ToString("0.0") + " m/s", x + w - 16f, y + 75f, 13f, Theme.Mute, Face.Display, Align.Right);
            Canvas.Text(near == 0 ? L.S("Aucune menace proche", "No threat nearby") : near + L.S(" ennemis à moins de 60 m", " enemies within 60 m"), x + 18f, y + 99f, 13f, near == 0 ? Theme.Leaf : Theme.Danger, Face.Semi);
        }

        // --- réticule ------------------------------------------------------------------------
        private static void Crosshair()
        {
            float cx = Canvas.W * 0.5f, cy = Canvas.H * 0.5f;
            Color k = new Color(0f, 0f, 0f, 0.55f), c = Theme.Accent;
            switch (D.Cross.Index)
            {
                case 1:
                    Canvas.Circle(cx, cy, 3.4f, k);
                    Canvas.Circle(cx, cy, 2.2f, c);
                    break;
                case 2:
                    for (int i = 0; i < 2; i++)
                    {
                        float th = i == 0 ? 3.6f : 1.8f;
                        Color q = i == 0 ? k : c;
                        Canvas.Line(cx - 11f, cy, cx - 4f, cy, th, q);
                        Canvas.Line(cx + 4f, cy, cx + 11f, cy, th, q);
                        Canvas.Line(cx, cy - 11f, cx, cy - 4f, th, q);
                        Canvas.Line(cx, cy + 4f, cx, cy + 11f, th, q);
                    }
                    break;
                case 3:
                    Canvas.CircleStroke(cx, cy, 9f, 3.4f, k);
                    Canvas.CircleStroke(cx, cy, 9f, 1.6f, c);
                    Canvas.Circle(cx, cy, 1.4f, c);
                    break;
            }
        }
    }
}

using System.Collections.Generic;
using Canopee.Core;
using TheForest.Utils;
using UnityEngine;
using Object = UnityEngine.Object;
using Scene = TheForest.Utils.Scene;

namespace Canopee.UI
{
    /// <summary>La carte : déplacement, zoom, calques, lieux, repères et téléportation.</summary>
    internal static class MapPage
    {
        internal sealed class Place
        {
            public string Name, Fold, Icon;
            public Vector3 Pos;
            public Color Color;
            public int Group;       // 0 lieux, 1 grottes, 2 objets rares, 3 histoire, 4 repères
            public string Note;
            public Atlas.Place Src;
            public bool Owned;
            public Travel.Mark Mark;
        }

        private static Vector2 _center = new Vector2(0.5f, 0.5f);
        private static float _zoom = 1f;
        private static bool _dragging, _moved, _first = true;
        private static Vector2 _dragStart;
        private static Vector2? _target;
        private static float _lastClick;
        private static string _find = "", _markName = "";
        private static int _world = -1;
        private static bool _fr;

        private static bool _lEnemies = true, _lAnimals, _lMates = true, _lPlaces = true, _lCaves = true, _lLoot, _lStory, _lHomes = true;

        private static readonly List<Place> Places = new List<Place>();
        private static readonly List<Vector3> Homes = new List<Vector3>();
        private static float _nextHomes, _nextPlaces;

        private const int DragId = 50301;

        public static List<Place> AllPlaces { get { Collect(); return Places; } }

        private static void Collect()
        {
            if (!Game.InWorld) { Places.Clear(); return; }
            if (_world == Game.WorldCount && _fr == L.Fr && Time.unscaledTime < _nextPlaces) return;
            _world = Game.WorldCount;
            _fr = L.Fr;
            _nextPlaces = Time.unscaledTime + 5f;
            Places.Clear();
            if (Scene.SceneTracker != null && Scene.SceneTracker.planeCrash != null) Add(0, "avion", L.S("Épave de l'avion", "Plane wreck"), Scene.SceneTracker.planeCrash.transform.position, Theme.Warn);
            if (Scene.Yacht != null) Add(0, "bateau", L.S("Yacht", "Yacht"), Scene.Yacht.transform.position, Theme.Water);
            if (Scene.SinkHoleCenter != null) Add(0, "grotte", Sinkhole, Scene.SinkHoleCenter.position, Theme.Violet);
            foreach (var a in Atlas.All)
            {
                Color c = a.Group == 1 ? Theme.Water : a.Group == 2 ? Theme.Warn : a.Group == 3 ? Theme.Violet : Theme.Bone;
                var p = Add(a.Group, a.Icon, a.Name, a.Pos, c);
                p.Src = a;
                p.Note = a.Group != 1 && a.CaveNum >= 0 ? Atlas.CaveName(a.CaveNum) : null;
                p.Owned = a.ItemId > 0 && Owns(a.ItemId);
            }
            // les objets par nom, les grottes dans l'ordre de leur numéro
            Places.Sort((a, b) => a.Group != b.Group ? a.Group.CompareTo(b.Group)
                : a.Group == 1 ? a.Src.CaveNum.CompareTo(b.Src.CaveNum)
                : string.Compare(a.Name, b.Name, System.StringComparison.CurrentCultureIgnoreCase));
            foreach (var m in Travel.Marks)
            {
                var p = Add(4, "drapeau", m.Name, m.Pos, Theme.Accent);
                p.Mark = m;
            }
        }

        private static bool Owns(int id)
        {
            try { return LocalPlayer.Inventory != null && LocalPlayer.Inventory.Owns(id, false); }
            catch (System.Exception) { return false; }
        }

        private static string Sinkhole { get { return L.S("Bord du gouffre", "Sinkhole edge"); } }

        public static void Dirty() { _nextPlaces = 0f; }

        private static Place Add(int group, string icon, string name, Vector3 p, Color c)
        {
            var q = new Place { Group = group, Icon = icon, Name = name, Fold = Text.Fold(name), Pos = p, Color = c };
            Places.Add(q);
            return q;
        }

        public static void Go(Place p)
        {
            if (p.Mark != null) { Travel.To(p.Pos + Vector3.up * 0.3f, p.Name); return; }
            if (p.Src == null)
            {
                if (p.Name == Sinkhole) Travel.ToGround(p.Pos.x + 250f, p.Pos.z, p.Name);
                else if (p.Icon == "bateau") Travel.To(p.Pos + new Vector3(0f, 8f, 0f), p.Name, false, true);
                else Travel.ToGround(p.Pos.x + 7f, p.Pos.z + 7f, p.Name);
                return;
            }
            if (p.Src.Mode == Atlas.Mode.Cave) Travel.To(p.Pos + Vector3.up * 1.6f, p.Name, true, true, p.Src.CaveNum);
            else if (p.Src.Mode == Atlas.Mode.Exact) Travel.To(p.Pos + Vector3.up * (p.Group == 1 ? Travel.Feet + 0.3f : 2.2f), p.Name, false, true);
            else Travel.ToGround(p.Pos.x + 4f, p.Pos.z + 4f, p.Name);
        }

        /// <summary>Entre directement dans la grotte.</summary>
        public static void GoInside(Place p)
        {
            Travel.To(p.Src.Inside + Vector3.up * (Travel.Feet + 0.3f), p.Name, true, true, p.Src.CaveNum);
        }

        // --- page ----------------------------------------------------------------------------
        public static void Draw(Rect area)
        {
            if (!Game.InWorld)
            {
                ItemsPage.Empty(area, "carte", L.S("Lance une partie : la carte se dessine à partir du relief.", "Start a game: the map is drawn from the terrain itself."));
                return;
            }
            TopoMap.Want();
            Collect();
            Entities.Refresh();
            if (Time.unscaledTime > _nextHomes)
            {
                _nextHomes = Time.unscaledTime + 5f;
                Homes.Clear();
                foreach (var s in Registry.Shelters) if (s.gameObject.activeInHierarchy) Homes.Add(s.transform.position);
            }
            const float sideW = 326f;
            var map = new Rect(area.x, area.y, area.width - sideW - 16f, area.height);
            Side(new Rect(area.xMax - sideW, area.y, sideW, area.height));
            Canvas.Shadow(map.x, map.y, map.width, map.height, 12f, 20f, new Color(0f, 0f, 0f, 0.35f));
            Canvas.Round(map, 12f, Theme.Hex(0x0A1E26));
            if (!TopoMap.Ready)
            {
                float p = TopoMap.Progress;
                Canvas.Text(L.S("Relevé du terrain…", "Surveying the terrain…"), map.center.x, map.center.y - 24f, 17f, Theme.Bone, Face.Semi, Align.Center);
                Canvas.Round(map.center.x - 150f, map.center.y + 4f, 300f, 6f, 3f, new Color(0.14f, 0.19f, 0.16f, 1f));
                Canvas.Round(map.center.x - 150f, map.center.y + 4f, Mathf.Max(6f, 300f * p), 6f, 3f, Theme.Accent);
                Canvas.Text(L.S("Une seule fois : elle sera gardée.", "Only once: it will be kept."), map.center.x, map.center.y + 30f, 13f, Theme.Mute, Face.Regular, Align.Center);
                return;
            }
            View(map);
        }

        private static float Span { get { return 1f / _zoom; } }

        private static void View(Rect r)
        {
            if (_first)
            {
                _first = false;
                _center = TopoMap.ToMap(Game.Pos);
                _zoom = 2.2f;
            }
            // à l'échelle 1, la carte remplit la plus petite dimension
            float unit = Mathf.Min(r.width, r.height) * _zoom;
            bool over = Ui.Over(r);

            if (!Io.Muted)
            {
                if (over && Mathf.Abs(Io.Wheel) > 0.01f)
                {
                    Vector2 before = Uv(r, Io.Mouse, unit);
                    _zoom = Mathf.Clamp(_zoom * Mathf.Pow(1.22f, Io.Wheel), 0.9f, 22f);
                    unit = Mathf.Min(r.width, r.height) * _zoom;
                    Vector2 after = Uv(r, Io.Mouse, unit);
                    _center += before - after;
                    Io.Wheel = 0f;
                }
                if (over && Io.Down)
                {
                    _dragging = true;
                    _moved = false;
                    _dragStart = Io.Mouse;
                    Ui.ActiveId = DragId;
                    Ui.FocusId = 0;
                    Io.Down = false;
                }
                if (_dragging)
                {
                    if ((Io.Mouse - _dragStart).magnitude > 4f) _moved = true;
                    if (_moved) _center -= new Vector2(Io.Delta.x, -Io.Delta.y) / unit;
                    if (!Io.Held)
                    {
                        _dragging = false;
                        Ui.ActiveId = 0;
                        if (!_moved)
                        {
                            Vector2 w = TopoMap.ToWorld(Uv(r, Io.Mouse, unit));
                            if (_target.HasValue && Io.Time - _lastClick < 0.4f) Travel.ToGround(w.x, w.y, L.S("Point visé", "Target"));
                            _target = w;
                            _lastClick = Io.Time;
                        }
                    }
                }
                if (over && Io.RightDown)
                {
                    Io.RightDown = false;
                    Vector2 w = TopoMap.ToWorld(Uv(r, Io.Mouse, unit));
                    var pos = new Vector3(w.x, 0f, w.y);
                    pos.y = Mathf.Max(Game.GroundY(pos), Travel.SeaLevel) + Travel.Feet;
                    var m = Travel.AddMark(pos, null);
                    Dirty();
                    Toast.Info(m.Name, L.S("Repère posé", "Mark dropped"), "drapeau");
                }
                _center.x = Mathf.Clamp(_center.x, 0f, 1f);
                _center.y = Mathf.Clamp(_center.y, 0f, 1f);
            }

            Canvas.PushClip(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f);
            Vector2 tl = Pt(r, new Vector2(0f, 1f), unit), br = Pt(r, new Vector2(1f, 0f), unit);
            Canvas.Image(TopoMap.Tex, tl.x, tl.y, br.x - tl.x, br.y - tl.y, new Color(0.92f, 0.95f, 0.92f, 1f));

            Canvas.SetLayer(1);
            Place hover = null;
            if (_lHomes) for (int i = 0; i < Homes.Count; i++) Dot(r, Homes[i], unit, Theme.Leaf, "maison", 10f);
            for (int i = 0; i < Places.Count; i++)
            {
                var p = Places[i];
                if (p.Group == 0 && !_lPlaces || p.Group == 1 && !_lCaves || p.Group == 2 && !_lLoot || p.Group == 3 && !_lStory) continue;
                Vector2 q = Pt(r, TopoMap.ToMap(p.Pos), unit);
                if (!r.Contains(q)) continue;
                bool ho = over && !_dragging && (Io.Mouse - q).magnitude < 13f;
                if (ho) hover = p;
                Dot(r, p.Pos, unit, p.Owned ? Theme.Faint : p.Color, p.Icon, p.Group == 2 || p.Group == 3 ? 9f : 11.5f);
            }
            if (_lAnimals)
                for (int i = 0; i < Entities.Animals.Count; i++)
                    if (Entities.Animals[i].Go != null) Dot(r, Entities.Animals[i].Tr.position, unit, Theme.Leaf, null, 3f);
            if (_lEnemies)
                for (int i = 0; i < Entities.Enemies.Count; i++)
                    if (Entities.Enemies[i].Alive) Dot(r, Entities.Enemies[i].Pos, unit, Hud.ColorOf(Entities.Enemies[i].Kind), null, 4.2f);
            if (_lMates)
                for (int i = 0; i < Entities.Mates.Count; i++)
                {
                    var m = Entities.Mates[i];
                    if (m.Go == null) continue;
                    Dot(r, m.Tr.position, unit, Theme.Water, null, 5.5f);
                    Vector2 q = Pt(r, TopoMap.ToMap(m.Tr.position), unit);
                    Label(m.Name, q.x, q.y - 16f, Theme.Water);
                }
            // toi
            Vector2 me = Pt(r, TopoMap.ToMap(Game.Pos), unit);
            Vector3 f = LocalPlayer.MainCamTr.forward;
            float yaw = Mathf.Atan2(-f.x, -f.z);
            Canvas.Sector(me.x, me.y, 4f, 46f, yaw - Mathf.PI * 0.5f - 0.5f, yaw - Mathf.PI * 0.5f + 0.5f, Theme.A(Theme.Accent, 0.4f), Theme.A(Theme.Accent, 0f));
            Canvas.Circle(me.x, me.y, 8.5f, new Color(0f, 0f, 0f, 0.6f));
            Canvas.Circle(me.x, me.y, 6.5f, Theme.Accent);
            Canvas.Circle(me.x, me.y, 2.6f, Theme.OnAccent);

            if (_target.HasValue)
            {
                var w = new Vector3(_target.Value.x, 0f, _target.Value.y);
                Vector2 q = Pt(r, TopoMap.ToMap(w), unit);
                float pulse = 1f + 0.12f * Mathf.Sin(Io.Time * 5f);
                Canvas.CircleStroke(q.x, q.y, 13f * pulse, 2f, Theme.Bone);
                Canvas.Line(q.x - 20f, q.y, q.x - 7f, q.y, 1.6f, Theme.Bone);
                Canvas.Line(q.x + 7f, q.y, q.x + 20f, q.y, 1.6f, Theme.Bone);
                Canvas.Line(q.x, q.y - 20f, q.x, q.y - 7f, 1.6f, Theme.Bone);
                Canvas.Line(q.x, q.y + 7f, q.x, q.y + 20f, 1.6f, Theme.Bone);
            }
            if (hover != null)
            {
                Vector2 q = Pt(r, TopoMap.ToMap(hover.Pos), unit);
                Label(hover.Name + "  ·  " + Mathf.RoundToInt(Vector3.Distance(hover.Pos, Game.Pos)) + " m", q.x, q.y - 24f, Theme.Bone);
            }
            Scale(r, unit);
            Cardinal(r);
            Layers(r);
            Coord(r, unit, over);
            Canvas.SetLayer(0);
            Canvas.PopClip();
            Canvas.SetLayer(1);
            Canvas.RoundStroke(r, 12f, 1.5f, Theme.Line2);
            Canvas.SetLayer(0);
        }

        private static Vector2 Pt(Rect r, Vector2 uv, float unit)
        {
            return new Vector2(r.center.x + (uv.x - _center.x) * unit, r.center.y - (uv.y - _center.y) * unit);
        }

        private static Vector2 Uv(Rect r, Vector2 p, float unit)
        {
            return new Vector2(_center.x + (p.x - r.center.x) / unit, _center.y - (p.y - r.center.y) / unit);
        }

        private static void Dot(Rect r, Vector3 w, float unit, Color c, string icon, float size)
        {
            Vector2 q = Pt(r, TopoMap.ToMap(w), unit);
            if (q.x < r.x - 12f || q.x > r.xMax + 12f || q.y < r.y - 12f || q.y > r.yMax + 12f) return;
            if (icon == null)
            {
                Canvas.Circle(q.x, q.y, size + 1.5f, new Color(0f, 0f, 0f, 0.55f));
                Canvas.Circle(q.x, q.y, size, c);
                return;
            }
            Canvas.Circle(q.x, q.y, size, new Color(0.025f, 0.04f, 0.03f, 0.88f));
            Canvas.CircleStroke(q.x, q.y, size, 1.4f, c);
            Icons.Draw(icon, q.x, q.y, size * 1.18f, c);
        }

        private static void Label(string s, float x, float y, Color c)
        {
            float w = Canvas.TextWidth(s, 13f, Face.Semi) + 18f;
            Canvas.Round(x - w * 0.5f, y - 11f, w, 22f, 6f, new Color(0.025f, 0.04f, 0.03f, 0.92f));
            Canvas.Text(s, x, y, 13f, c, Face.Semi, Align.Center);
        }

        private static void Scale(Rect r, float unit)
        {
            float mpu = TopoMap.Size.x / unit;
            float[] steps = { 10f, 20f, 50f, 100f, 200f, 500f, 1000f };
            float m = 10f;
            for (int i = 0; i < steps.Length; i++) if (steps[i] / mpu < 170f) m = steps[i];
            float w = m / mpu, x = r.x + 22f, y = r.yMax - 24f;
            Canvas.Round(x - 10f, y - 24f, w + 20f, 38f, 7f, new Color(0.025f, 0.04f, 0.03f, 0.8f));
            for (int i = 0; i < 4; i++) Canvas.Rect(x + w * i / 4f, y, w / 4f, 5f, i % 2 == 0 ? Theme.Bone : Theme.A(Theme.Bone, 0.28f));
            Canvas.Text("0", x, y - 11f, 11.5f, Theme.Sub, Face.Display);
            Canvas.Text(m >= 1000f ? "1 km" : m + " m", x + w, y - 11f, 11.5f, Theme.Sub, Face.Display, Align.Right);
        }

        private static void Cardinal(Rect r)
        {
            float x = r.xMax - 42f, y = r.y + 44f;
            Canvas.Circle(x, y, 25f, new Color(0.025f, 0.04f, 0.03f, 0.8f));
            Canvas.CircleStroke(x, y, 25f, 1f, Theme.Line2);
            Canvas.Triangle(x, y - 17f, x - 6f, y + 3f, x + 6f, y + 3f, Theme.Accent);
            Canvas.Triangle(x, y + 17f, x - 6f, y - 1f, x + 6f, y - 1f, Theme.A(Theme.Bone, 0.35f));
            Canvas.Text("N", x, y - 33f, 13f, Theme.Accent, Face.Display, Align.Center);
        }

        private static void Coord(Rect r, float unit, bool over)
        {
            string s = L.S("Glisser : déplacer   ·   Molette : zoom   ·   Double clic : y aller   ·   Clic droit : repère", "Drag: move   ·   Wheel: zoom   ·   Double-click: go   ·   Right click: mark");
            if (over)
            {
                Vector2 w = TopoMap.ToWorld(Uv(r, Io.Mouse, unit));
                float y = Game.GroundY(new Vector3(w.x, 0f, w.y));
                s = Mathf.RoundToInt(w.x) + " , " + Mathf.RoundToInt(w.y) + "    " + L.S("alt. ", "alt. ") + Mathf.RoundToInt(y) + " m";
            }
            float tw = Canvas.TextWidth(s, 12.5f, Face.Display) + 24f;
            Canvas.Round(r.center.x - tw * 0.5f, r.yMax - 40f, tw, 26f, 7f, new Color(0.025f, 0.04f, 0.03f, 0.8f));
            Canvas.Text(s, r.center.x, r.yMax - 27f, 12.5f, Theme.Sub, Face.Display, Align.Center);
        }

        private static void Layers(Rect r)
        {
            float x = r.x + 14f, y = r.y + 14f;
            x = Toggle(x, y, L.S("Lieux", "Places"), "epingle", ref _lPlaces);
            x = Toggle(x, y, L.S("Grottes", "Caves"), "grotte", ref _lCaves);
            x = Toggle(x, y, L.S("Objets", "Items"), "etoile", ref _lLoot);
            x = Toggle(x, y, L.S("Histoire", "Story"), "livre", ref _lStory);
            x = Toggle(x, y, L.S("Abris", "Shelters"), "maison", ref _lHomes);
            x = Toggle(x, y, L.S("Ennemis", "Enemies"), "crane", ref _lEnemies);
            x = Toggle(x, y, L.S("Animaux", "Animals"), "cerf", ref _lAnimals);
            if (Ui.IconButton(new Rect(x + 4f, y - 1f, 30f, 30f), "viseur", Theme.Accent, L.S("Me recentrer", "Centre on me")))
            {
                _center = TopoMap.ToMap(Game.Pos);
                _zoom = Mathf.Max(_zoom, 3f);
            }
        }

        private static float Toggle(float x, float y, string label, string icon, ref bool v)
        {
            bool clicked;
            float w = Ui.Chip(x, y, label, icon, v, out clicked);
            if (clicked) v = !v;
            return x + w + 6f;
        }

        // --- colonne de droite ---------------------------------------------------------------
        private static readonly Tx[] Heads = { new Tx("Lieux", "Places"), new Tx("Grottes", "Caves"), new Tx("Objets rares", "Rare items"), new Tx("Histoire", "Story"), new Tx("Mes repères", "My marks") };
        private static readonly int[] Order = { 4, 0, 1, 2, 3 };
        private static readonly bool[] Fold = { false, true, true, true, false };

        private static void Side(Rect r)
        {
            // visée
            float y = r.y;
            var card = new Rect(r.x, y, r.width, 128f);
            Ui.Card(card, L.S("Point visé", "Target"), "viseur");
            if (_target.HasValue)
            {
                Vector2 t = _target.Value;
                Canvas.Text(Mathf.RoundToInt(t.x) + " , " + Mathf.RoundToInt(t.y), card.x + 18f, card.y + 60f, 20f, Theme.Bone, Face.Display);
                float d = Vector2.Distance(t, new Vector2(Game.Pos.x, Game.Pos.z));
                Canvas.Text(Mathf.RoundToInt(d) + " m", card.xMax - 18f, card.y + 60f, 16f, Theme.Sub, Face.Display, Align.Right);
                if (Ui.Button(new Rect(card.x + 18f, card.y + 82f, 158f, 34f), L.S("Y aller", "Go there"), "epingle", Ui.Look.Solid, !Game.Blocked)) Travel.ToGround(t.x, t.y, L.S("Point visé", "Target"));
                if (Ui.Button(new Rect(card.x + 184f, card.y + 82f, r.width - 202f, 34f), L.S("Repère", "Mark"), "drapeau", Ui.Look.Soft))
                {
                    var pos = new Vector3(t.x, 0f, t.y);
                    pos.y = Mathf.Max(Game.GroundY(pos), Travel.SeaLevel) + Travel.Feet;
                    Travel.AddMark(pos, null);
                    Dirty();
                }
            }
            else
            {
                Canvas.Wrapped(L.S("Clique sur la carte pour viser un endroit.", "Click the map to aim at a spot."), card.x + 18f, card.y + 48f, r.width - 36f, 13.5f, 19f, Theme.Mute, Face.Regular, 2);
                if (Ui.Button(new Rect(card.x + 18f, card.y + 82f, 138f, 34f), L.S("Retour", "Back"), "retour", Ui.Look.Soft, Travel.CanGoBack)) Travel.GoBack();
                if (Ui.Button(new Rect(card.x + 164f, card.y + 82f, r.width - 182f, 34f), L.S("Surface", "Surface"), "haut", Ui.Look.Soft, !Game.Blocked)) Travel.ToGround(Game.Pos.x, Game.Pos.z, L.S("Surface", "Surface"));
            }
            y = card.yMax + 12f;

            var mk = new Rect(r.x, y, r.width, 46f);
            Canvas.Round(r.x - 8f, mk.y - 8f, r.width + 16f, r.yMax - mk.y + 8f, 12f, Theme.A(Theme.Sheet, 0.9f));
            bool submit;
            Ui.Field(50330, new Rect(mk.x, mk.y, r.width - 118f, 36f), ref _markName, L.S("Nom du repère ici…", "Name this spot…"), "drapeau", out submit);
            if (Ui.Button(new Rect(mk.xMax - 110f, mk.y, 110f, 36f), L.S("Poser ici", "Drop here"), null, Ui.Look.Soft) || submit)
            {
                Travel.AddMark(Game.Pos, _markName.Trim());
                _markName = "";
                Dirty();
            }
            y = mk.yMax + 2f;
            Ui.Field(50331, new Rect(r.x, y, r.width, 34f), ref _find, L.S("Chercher un lieu…", "Find a place…"), "loupe", out submit);
            y += 44f;

            var list = new Rect(r.x, y, r.width - 14f, r.yMax - y);
            string q = Text.Fold(_find.Trim());
            const float rh = 38f, hh = 34f;
            float content = 0f;
            for (int g = 0; g < 5; g++)
            {
                int n = CountOf(g, q);
                if (n == 0 && (g != 4 || q.Length > 0)) continue;
                content += hh + (Fold[g] && q.Length == 0 ? 0f : n * rh) + (g == 4 && n == 0 ? 30f : 0f);
            }
            float oy = Ui.BeginScroll(50340, list, content + 10f);
            float py = oy;
            for (int gi = 0; gi < 5; gi++)
            {
                int g = Order[gi], n = CountOf(g, q);
                if (n == 0 && (g != 4 || q.Length > 0)) continue;
                var hr = new Rect(list.x, py, list.width, hh);
                bool ho = Ui.Over(hr);
                bool folded = Fold[g] && q.Length == 0;
                Icons.Draw(folded ? "droite" : "bas", hr.x + 10f, hr.center.y, 12f, ho ? Theme.Accent : Theme.Mute);
                Canvas.Spaced(Heads[g].ToString().ToUpper(), hr.x + 26f, hr.center.y, 12.5f, 1.1f, ho ? Theme.Bone : Theme.Sub, Face.Display);
                Canvas.Text(n.ToString(), hr.xMax - 8f, hr.center.y, 13f, Theme.Mute, Face.Display, Align.Right);
                if (Ui.Click(hr)) Fold[g] = !Fold[g];
                py += hh;
                if (g == 4 && n == 0)
                {
                    Canvas.Text(L.S("Clic droit sur la carte pour en poser.", "Right-click the map to drop one."), list.x + 26f, py + 12f, 12.5f, Theme.Mute, Face.Regular);
                    py += 30f;
                }
                if (folded) continue;
                for (int i = 0; i < Places.Count; i++)
                {
                    var p = Places[i];
                    if (p.Group != g || q.Length > 0 && p.Fold.IndexOf(q, System.StringComparison.Ordinal) < 0) continue;
                    var rr = new Rect(list.x, py, list.width, rh - 2f);
                    py += rh;
                    if (!rr.Overlaps(Canvas.Clip)) continue;
                    bool over = Ui.Over(rr);
                    if (over) Canvas.Round(rr, 7f, Theme.A(Theme.Accent, 0.12f));
                    Icons.Draw(p.Icon, rr.x + 18f, rr.center.y, 17f, p.Color);
                    float right = rr.xMax - 8f;
                    if (p.Mark != null && over)
                    {
                        if (Ui.IconButton(new Rect(right - 26f, rr.center.y - 13f, 26f, 26f), "corbeille", Theme.Danger, L.S("Supprimer", "Delete")))
                        {
                            Travel.Marks.Remove(p.Mark);
                            Travel.SaveMarks();
                            Dirty();
                            break;
                        }
                        right -= 32f;
                    }
                    if (p.Src != null && p.Src.HasInside && over)
                    {
                        if (Ui.Button(new Rect(right - 66f, rr.center.y - 13f, 66f, 26f), L.S("Entrer", "Enter"), null, Ui.Look.Solid, !Game.Blocked))
                        {
                            GoInside(p);
                            break;
                        }
                        right -= 74f;
                    }
                    if (p.Owned)
                    {
                        Icons.Draw("coche", right - 8f, rr.center.y, 14f, Theme.Leaf);
                        right -= 22f;
                    }
                    Canvas.Text(Mathf.RoundToInt(Vector3.Distance(p.Pos, Game.Pos)) + " m", right, rr.center.y, 12.5f, over ? Theme.Accent : Theme.Mute, Face.Display, Align.Right);
                    Canvas.Text(p.Name, rr.x + 36f, rr.center.y, 13.5f, over ? Theme.Bone : p.Owned ? Theme.Mute : Theme.Sub, Face.Regular, Align.Left, right - rr.x - 92f);
                    if (Ui.RightClick(rr)) { _center = TopoMap.ToMap(p.Pos); _zoom = Mathf.Max(_zoom, 5f); }
                    if (Ui.Click(rr) && !Game.Blocked)
                    {
                        _center = TopoMap.ToMap(p.Pos);
                        Go(p);
                    }
                    if (over) Ui.Tip(Io.Id("place" + p.Name, i), p.Name, L.S("Clic : y aller. Clic droit : montrer sur la carte.", "Click: go there. Right click: show on the map."), p.Note ?? (p.Owned ? L.S("Déjà dans ton sac", "Already in your bag") : null));
                }
            }
            Ui.EndScroll();
        }

        private static int CountOf(int g, string q)
        {
            int n = 0;
            for (int i = 0; i < Places.Count; i++)
                if (Places[i].Group == g && (q.Length == 0 || Places[i].Fold.IndexOf(q, System.StringComparison.Ordinal) >= 0)) n++;
            return n;
        }
    }
}

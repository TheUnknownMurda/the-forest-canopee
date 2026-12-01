using System;
using System.Collections.Generic;
using Canopee.Core;
using TheForest.Utils;
using UnityEngine;
using Scene = TheForest.Utils.Scene;

namespace Canopee.UI
{
    // =========================================================================================
    //  Camp : préréglages et favoris
    // =========================================================================================
    internal static class CampCards
    {
        private sealed class Preset
        {
            public string Icon;
            public Tx Name, Blurb;
            public string[] Ids;
        }

        private static readonly Preset[] Presets =
        {
            new Preset { Icon = "bouclier", Name = new Tx("Immortel", "Immortal"), Blurb = new Tx("Rien ne peut t'arriver.", "Nothing can happen to you."),
                Ids = new[] { "god", "stamina", "energy", "nohunger", "nothirst", "nocold", "breath", "nofall", "nopoison" } },
            new Preset { Icon = "pas", Name = new Tx("Randonneur", "Hiker"), Blurb = new Tx("Une balade sans faim, sans froid, sans ennemis.", "A walk with no hunger, cold or enemies."),
                Ids = new[] { "stamina", "nohunger", "nothirst", "nocold", "hidden", "harmless", "norain", "battery" } },
            new Preset { Icon = "marteau", Name = new Tx("Bâtisseur", "Builder"), Blurb = new Tx("Construire librement et sans limites.", "Build freely and without limits."),
                Ids = new[] { "creative", "instabuild", "anywhere", "strong", "stamina", "nohunger", "nothirst", "fly", "hidden" } },
            new Preset { Icon = "epee", Name = new Tx("Chasseur", "Hunter"), Blurb = new Tx("Plus fort, plus vif, mais mortel.", "Stronger, faster, but mortal."),
                Ids = new[] { "dmg", "swing", "ammo", "draw", "noswingcost", "espenemy", "radar" } },
            new Preset { Icon = "oeil", Name = new Tx("Éclaireur", "Scout"), Blurb = new Tx("Tout voir, jusque dans les grottes.", "See everything, even in caves."),
                Ids = new[] { "espenemy", "espcave", "espcase", "glow", "radar", "bright", "nofog", "info", "compass" } }
        };

        public static void Add(List<Rows.Block> blocks)
        {
            blocks.Add(new Rows.Block { Full = true, Height = w => 92f, Body = Hero });
            blocks.Add(new Rows.Block
            {
                Title = L.S("Préréglages", "Presets"), Icon = "balise", Full = true,
                Height = w => Mathf.Ceil((float)Presets.Length / PresetCols(w)) * 98f - 10f, Body = DrawPresets
            });
            blocks.Add(new Rows.Block { Title = L.S("Favoris", "Favourites"), Icon = "etoile", Full = true, Height = FavHeight, Body = DrawFavs });
            blocks.Add(new Rows.Block { Title = L.S("Voyages", "Travel"), Icon = "epingle", Full = true, Height = TripHeight, Body = DrawTrips });
        }

        // --- voyages : tes repères et les grands lieux -----------------------------------------
        private static readonly List<MapPage.Place> Trips = new List<MapPage.Place>();

        private static void CollectTrips()
        {
            Trips.Clear();
            if (!Game.InWorld) return;
            var all = MapPage.AllPlaces;
            int marks = 0;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Group == 4 && marks++ < 8) Trips.Add(all[i]);
            for (int i = 0; i < all.Count; i++)
                if (all[i].Group == 0) Trips.Add(all[i]);
        }

        private static float TripHeight(float w)
        {
            CollectTrips();
            if (Trips.Count == 0) return 26f;
            float x = 0f;
            int lines = 1;
            for (int i = 0; i < Trips.Count; i++)
            {
                float cw = Canvas.TextWidth(Trips[i].Name, 13f, Face.Semi) + 44f;
                if (x + cw > w && x > 0f) { x = 0f; lines++; }
                x += cw + 8f;
            }
            return lines * 36f - 6f;
        }

        private static void DrawTrips(Rect r)
        {
            if (Trips.Count == 0)
            {
                Canvas.Text(L.S("En partie, tu retrouveras ici tes repères et les grands lieux.", "In a game, your marks and the main places show up here."), r.x, r.y + 12f, 13.5f, Theme.Mute, Face.Regular, Align.Left, r.width);
                return;
            }
            float x = r.x, y = r.y;
            for (int i = 0; i < Trips.Count; i++)
            {
                var p = Trips[i];
                float cw = Canvas.TextWidth(p.Name, 13f, Face.Semi) + 44f;
                if (x + cw > r.xMax + 1f && x > r.x) { x = r.x; y += 36f; }
                bool clicked;
                Ui.Chip(x, y, p.Name, p.Icon, false, out clicked);
                if (clicked && !Game.Blocked) MapPage.Go(p);
                x += cw + 8f;
            }
        }

        private static int PresetCols(float w) { return w > 1000f ? 5 : w > 620f ? 3 : 2; }

        private static void Hero(Rect r)
        {
            float cx = r.x + 46f, cy = r.center.y;
            // petite coupe de tronc
            for (int i = 0; i < 7; i++)
                Canvas.CircleStroke(cx, cy, 10f + i * 5.6f, i == 6 ? 3f : 1f, i == 6 ? Theme.Accent : Theme.A(Theme.Accent, 0.22f + i * 0.05f));
            int n = Mods.ActiveCount;
            Canvas.Text(n.ToString(), cx, cy, 26f, Theme.Bone, Face.Display, Align.Center);
            float x = r.x + 110f;
            string t, s;
            if (!Game.InWorld)
            {
                t = L.S("Bienvenue au camp", "Welcome to camp");
                s = L.S("Lance ou charge une partie : les mods s'activeront aussitôt. Tu peux déjà les préparer.", "Start or load a game: mods will come alive at once. You can already set them up.");
            }
            else if (Game.Blocked)
            {
                t = L.S("Cet hôte n'autorise pas les triches", "This host does not allow cheats");
                s = L.S("Canopée respecte son choix et reste au repos dans cette partie.", "Canopée respects that and stays idle in this game.");
            }
            else
            {
                t = n == 0 ? L.S("Aucun mod allumé", "No mod running") : n == 1 ? L.S("1 mod allumé", "1 mod running") : n + L.S(" mods allumés", " mods running");
                int near = Entities.EnemiesWithin(80f);
                s = L.S("Jour ", "Day ") + Clock.Day + ", " + Game.HourText + ".  " + (near == 0 ? L.S("Rien ne rôde à moins de 80 m.", "Nothing lurks within 80 m.") : near + L.S(" ennemis à moins de 80 m.", " enemies within 80 m."));
            }
            Canvas.Text(t, x, cy - 13f, 22f, Theme.Bone, Face.Display);
            Canvas.Text(s, x, cy + 15f, 14f, Theme.Sub, Face.Regular, Align.Left, r.xMax - x - 290f);
            float bx = r.xMax;
            if (Game.InWorld)
            {
                if (Ui.Button(new Rect(bx - 132f, cy - 18f, 132f, 36f), L.S("Tout guérir", "Heal all"), "croix", Ui.Look.Solid, !Game.Blocked)) Definitions.HealAll();
                if (Ui.Button(new Rect(bx - 274f, cy - 18f, 132f, 36f), L.S("La carte", "The map"), "carte", Ui.Look.Soft)) Shell.Go(Page.Carte);
            }
        }

        private static bool IsOn(Preset p)
        {
            for (int i = 0; i < p.Ids.Length; i++)
            {
                var m = Mods.Get(p.Ids[i]);
                if (m != null && m.Kind == Kind.Toggle && !m.On) return false;
            }
            return true;
        }

        private static void DrawPresets(Rect r)
        {
            int cols = PresetCols(r.width);
            const float gap = 10f;
            float w = (r.width - gap * (cols - 1)) / cols;
            for (int i = 0; i < Presets.Length; i++)
            {
                var p = Presets[i];
                var q = new Rect(r.x + (i % cols) * (w + gap), r.y + (i / cols) * 98f, w, 88f);
                bool on = IsOn(p), over = Ui.Over(q);
                int id = 33000 + i * 5;
                float h = Io.Anim(id, over ? 1f : 0f, 18f), o = Io.Anim(id + 1, on ? 1f : 0f, 14f);
                Canvas.RoundGrad(q.x, q.y, q.width, q.height, 10f, Theme.Mix(Theme.A(Theme.Raise, 0.55f + 0.45f * h), Theme.Mix(Theme.Raise, Theme.Accent, 0.30f), o),
                    Theme.Mix(Theme.A(Theme.Raise, 0.35f + 0.45f * h), Theme.Mix(Theme.Raise, Theme.Accent, 0.10f), o), false);
                Canvas.RoundStroke(q, 10f, 1f + o * 0.6f, Theme.Mix(Theme.Mix(Theme.Line, Theme.Line2, h), Theme.Accent, o));
                Icons.Draw(p.Icon, q.x + 27f, q.y + 27f, 24f, Theme.Mix(Theme.Sub, Theme.Accent, Mathf.Max(o, h * 0.6f)));
                Canvas.Text(p.Name, q.x + 48f, q.y + 27f, 16f, Theme.Bone, Face.Semi, Align.Left, q.width - 58f);
                Canvas.Wrapped(p.Blurb, q.x + 16f, q.y + 48f, q.width - 30f, 12.5f, 16.5f, Theme.Mute, Face.Regular, 2);
                if (over)
                {
                    string names = "";
                    foreach (var mid in p.Ids) { var m = Mods.Get(mid); if (m != null) names += (names.Length > 0 ? ", " : "") + m.Name; }
                    Ui.Tip(id, p.Name, names + ".", on ? L.S("Clic : tout couper", "Click: turn off") : L.S("Clic : tout allumer", "Click: turn on"));
                }
                if (Ui.Click(q))
                {
                    foreach (var mid in p.Ids)
                    {
                        var m = Mods.Get(mid);
                        if (m != null && m.Kind == Kind.Toggle) m.Set(!on);
                    }
                    Toast.Show(p.Name, on ? L.S("Préréglage coupé", "Preset off") : L.S("Préréglage allumé", "Preset on"), on ? ToastKind.Off : ToastKind.On, p.Icon);
                }
            }
        }

        private static int FavCols(float w) { return Mathf.Max(2, Mathf.FloorToInt((w + 10f) / 220f)); }

        private static int FavCount()
        {
            int n = 0;
            var l = Mods.All;
            for (int i = 0; i < l.Count; i++) if (l[i].Fav) n++;
            return n;
        }

        private static float FavHeight(float w)
        {
            int n = FavCount();
            if (n == 0) return 40f;
            return Mathf.Ceil((float)n / FavCols(w)) * 72f - 10f;
        }

        private static void DrawFavs(Rect r)
        {
            int cols = FavCols(r.width), k = 0;
            const float gap = 10f;
            float w = (r.width - gap * (cols - 1)) / cols;
            var l = Mods.All;
            for (int i = 0; i < l.Count; i++)
            {
                var m = l[i];
                if (!m.Fav) continue;
                var q = new Rect(r.x + (k % cols) * (w + gap), r.y + (k / cols) * 72f, w, 62f);
                k++;
                Tile(m, q);
            }
            if (k == 0) Canvas.Text(L.S("Survole un mod et clique sur son étoile : il viendra ici et dans la roue rapide.", "Hover a mod and click its star: it will show up here and in the quick wheel."), r.x, r.y + 14f, 13.5f, Theme.Mute, Face.Regular, Align.Left, r.width);
        }

        private static void Tile(Mod m, Rect q)
        {
            if (!q.Overlaps(Canvas.Clip)) return;
            int id = Io.Id("tile" + m.Id, 3);
            bool over = Ui.Over(q), on = m.Kind == Kind.Toggle && m.On;
            float h = Io.Anim(id, over ? 1f : 0f, 18f), o = Io.Anim(id + 1, on ? 1f : 0f, 14f);
            float old = Canvas.Alpha;
            if (!m.Usable) Canvas.Alpha *= Game.InWorld ? 0.55f : 0.85f;
            Canvas.RoundGrad(q.x, q.y, q.width, q.height, 9f, Theme.Mix(Theme.A(Theme.Raise, 0.45f + 0.5f * h), Theme.Mix(Theme.Raise, Theme.Accent, 0.26f), o),
                Theme.Mix(Theme.A(Theme.Raise, 0.3f + 0.5f * h), Theme.Mix(Theme.Raise, Theme.Accent, 0.09f), o), false);
            Canvas.RoundStroke(q, 9f, 1f + 0.5f * o, Theme.Mix(Theme.Mix(Theme.Line, Theme.Line2, h), Theme.Accent, o));
            if (o > 0.01f) Canvas.Round(q.x + 6f, q.y + 16f, 4f, (q.height - 32f) * o, 1.5f, Theme.Accent);
            Icons.Draw(m.Icon, q.x + 33f, q.center.y, 24f, Theme.Mix(Theme.Mix(Theme.Mute, Theme.Sub, h), Theme.Accent, o));
            Canvas.Text(m.Name, q.x + 56f, q.center.y - 9f, 14.5f, Theme.Bone, Face.Semi, Align.Left, q.width - 66f);
            string s = !m.Usable && Game.InWorld ? m.Why : m.Kind == Kind.Toggle ? (m.On ? L.S("Allumé", "On") : L.S("Éteint", "Off")) + (m.HasVal ? "   " + m.ValText(m.Val) : "")
                : m.Kind == Kind.Choice ? m.Options[m.Index].ToString() : m.Kind == Kind.Value ? m.ValText(m.Val) : L.S("Lancer", "Run");
            if (m.KeyText != null) s += "   " + m.KeyText;
            Canvas.Text(s, q.x + 56f, q.center.y + 11f, 12.5f, Theme.Mix(Theme.Mute, Theme.Accent, o * 0.8f), Face.Regular, Align.Left, q.width - 64f);
            Canvas.Alpha = old;
            if (over) Ui.Tip(id, m.Name, m.Desc, L.S("Clic droit : options", "Right click: options"));
            if (Ui.RightClick(q)) Shell.OpenMenu(m);
            else if (Ui.Click(q))
            {
                if (m.Kind == Kind.Value) Shell.Go(m.Page);
                else Shell.RunMod(m);
            }
        }
    }

    // =========================================================================================
    //  Nature : course du soleil et météo
    // =========================================================================================
    internal static class NatureCards
    {
        private static readonly string[] SkyIcons = { "soleil", "nuage", "goutte", "pluie", "pluie", "orage" };
        private static readonly Tx[] SkyNames =
        {
            new Tx("Beau", "Clear"), new Tx("Nuages", "Cloudy"), new Tx("Bruine", "Drizzle"), new Tx("Pluie", "Rain"), new Tx("Averse", "Downpour"), new Tx("Orage", "Storm")
        };

        private static float _drag = -1f;
        private static readonly List<Vector2> Pts = new List<Vector2>(80);

        public static void Add(List<Rows.Block> blocks)
        {
            blocks.Add(new Rows.Block { Title = L.S("Course du soleil", "The sun's path"), Icon = "soleil", Full = true, Height = w => 226f, Body = Sun });
        }

        private static Vector2 At(Rect r, float hour)
        {
            float t = hour / 24f;
            return new Vector2(r.x + t * r.width, r.center.y + Mathf.Cos(t * Mathf.PI * 2f) * r.height * 0.42f);
        }

        private static void Sun(Rect r)
        {
            bool can = Game.InWorld && !Game.Blocked && !Game.IsClient;
            float hour = _drag >= 0f ? _drag : Game.InWorld ? Game.Hour : 12f;
            var g = new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 138f);
            // sol et nuit
            Canvas.RectV(g.x, g.center.y, g.width, g.height * 0.5f, new Color(0.02f, 0.035f, 0.05f, 0.55f), new Color(0.02f, 0.03f, 0.06f, 0.15f));
            Canvas.Hair(g.x, g.center.y, g.width, false, Theme.Line2);
            for (int h = 0; h <= 24; h += 3)
            {
                float x = g.x + g.width * h / 24f;
                Canvas.Rect(x - 0.5f, g.center.y - 4f, 1f, 8f, Theme.Line2);
                Canvas.Text(h + " h", x, g.yMax + 12f, 12f, Theme.Mute, Face.Display, Align.Center);
            }
            Pts.Clear();
            for (int i = 0; i <= 72; i++) Pts.Add(At(g, i / 3f));
            Canvas.Poly(Pts, 1.4f, Theme.A(Theme.Bone, 0.28f), false);
            Pts.Clear();
            int steps = Mathf.Max(1, Mathf.CeilToInt(hour * 3f));
            for (int i = 0; i <= steps; i++) Pts.Add(At(g, Mathf.Min(hour, i / 3f)));
            Canvas.Poly(Pts, 2.6f, Theme.A(Theme.Accent, 0.9f), false);

            Vector2 p = At(g, hour);
            bool night = hour < 5.9f || hour > 18f;
            Color c = night ? Theme.Hex(0xB9C6E8) : Theme.Hex(0xFFD45E);
            var hit = new Rect(g.x - 10f, g.y - 6f, g.width + 20f, g.height + 12f);
            int id = 33501;
            bool over = can && Ui.Over(hit), held = Ui.ActiveId == id;
            float ho = Io.Anim(id + 1, over || held ? 1f : 0f, 16f);
            Canvas.Glow(p.x, p.y, 46f + 10f * ho, Theme.A(c, 0.34f));
            Canvas.Circle(p.x, p.y, 15f + 2f * ho, c);
            Icons.Draw(night ? "lune" : "soleil", p.x, p.y, 18f, Theme.Hex(0x1A1608));
            string ht = Mathf.FloorToInt(hour).ToString("00") + ":" + Mathf.FloorToInt(Mathf.Repeat(hour, 1f) * 60f).ToString("00");
            Canvas.Text(ht, p.x, p.y + (p.y > g.center.y ? -32f : 34f), 18f, Theme.Bone, Face.Display, Align.Center);

            if (!Io.Muted && can)
            {
                if (over && Io.Down) { Ui.ActiveId = id; held = true; Io.Down = false; }
                if (held)
                {
                    _drag = Mathf.Clamp(Mathf.Clamp01((Io.Mouse.x - g.x) / g.width) * 24f, 0f, 23.98f);
                    Game.SetHour(_drag);
                    if (!Io.Held) { Ui.ActiveId = 0; _drag = -1f; }
                }
            }

            // raccourcis et météo
            float y = r.y + 180f, x0 = r.x;
            float[] hs = { 6.5f, 12f, 18f, 23f };
            string[] hn = { L.S("Aube", "Dawn"), L.S("Midi", "Noon"), L.S("Crépuscule", "Dusk"), L.S("Minuit", "Midnight") };
            for (int i = 0; i < 4; i++)
            {
                float w = 92f;
                if (Ui.Button(new Rect(x0, y, w, 34f), hn[i], null, Ui.Look.Soft, can)) Game.SetHour(hs[i]);
                x0 += w + 6f;
            }
            if (Ui.Button(new Rect(x0, y, 118f, 34f), L.S("Jour suivant", "Next day"), "droite", Ui.Look.Soft, can)) { Clock.Day++; Game.SetHour(7f); }
            float sw = 88f, total = SkyIcons.Length * (sw + 6f) - 6f, sx = r.xMax - total;
            if (sx < x0 + 140f) { sw = Mathf.Max(40f, (r.xMax - x0 - 150f) / SkyIcons.Length - 6f); sx = r.xMax - SkyIcons.Length * (sw + 6f) + 6f; }
            for (int i = 0; i < SkyIcons.Length; i++)
            {
                bool wide = sw > 76f;
                if (Ui.Button(new Rect(sx, y, sw, 34f), wide ? SkyNames[i].ToString() : null, SkyIcons[i], Ui.Look.Soft, can)) Definitions.Weather(i);
                if (!wide && Ui.Over(new Rect(sx, y, sw, 34f))) Ui.Tip(33600 + i, null, SkyNames[i], null);
                sx += sw + 6f;
            }
        }
    }

    // =========================================================================================
    //  Groupe : les joueurs présents
    // =========================================================================================
    internal static class GroupCards
    {
        public static void Add(List<Rows.Block> blocks)
        {
            blocks.Add(new Rows.Block { Title = L.S("Joueurs", "Players"), Icon = "groupe", Full = true, Height = w => Mathf.Max(1, Entities.Mates.Count) * 62f + 6f, Body = Draw });
        }

        private static void Draw(Rect r)
        {
            if (Game.InWorld) Entities.Refresh();
            if (Entities.Mates.Count == 0)
            {
                string t = !Game.InWorld ? L.S("Lance une partie en coop pour voir tes compagnons.", "Start a co-op game to see your companions.")
                    : Game.IsCoop ? L.S("Personne d'autre pour l'instant.", "Nobody else for now.") : L.S("Tu joues en solo.", "You are playing solo.");
                Canvas.Text(t, r.x, r.y + 26f, 14f, Theme.Mute, Face.Regular);
                return;
            }
            float y = r.y;
            for (int i = 0; i < Entities.Mates.Count; i++)
            {
                var m = Entities.Mates[i];
                if (m.Tr == null) continue;
                var q = new Rect(r.x, y, r.width, 54f);
                Canvas.Round(q, 9f, Theme.A(Theme.Raise, 0.5f));
                Icons.Draw("silhouette", q.x + 30f, q.center.y, 24f, Theme.Water);
                Canvas.Text(m.Name, q.x + 56f, q.center.y - 9f, 15.5f, Theme.Bone, Face.Semi, Align.Left, q.width - 420f);
                Canvas.Text(Mathf.RoundToInt(Vector3.Distance(m.Tr.position, Game.Pos)) + " m", q.x + 56f, q.center.y + 11f, 12.5f, Theme.Mute, Face.Display);
                float x = q.xMax - 12f - 110f;
                if (Ui.Button(new Rect(x, q.center.y - 16f, 110f, 32f), L.S("Rejoindre", "Join"), "epingle", Ui.Look.Soft, !Game.Blocked)) Definitions.Join(m);
                x -= 112f;
                if (Ui.Button(new Rect(x, q.center.y - 16f, 106f, 32f), L.S("Relever", "Revive"), "croix", Ui.Look.Soft, !Game.Blocked))
                {
                    bool ok = Definitions.Revive(m);
                    Toast.Show(m.Name, ok ? L.S("Relevé", "Revived") : L.S("Pas à terre", "Not down"), ok ? ToastKind.On : ToastKind.Off, "croix");
                }
                y += 62f;
            }
        }
    }

    // =========================================================================================
    //  Histoire : chiffres de la partie
    // =========================================================================================
    internal static class StoryCards
    {
        private static float _next, _nextBuilt;
        private static int _passengers, _passengersAll, _rare, _rareAll, _story, _storyAll, _built, _enemies;

        public static void Add(List<Rows.Block> blocks)
        {
            blocks.Add(new Rows.Block { Title = L.S("Cette partie", "This game"), Icon = "livre", Full = true, Height = w => 70f, Body = Draw });
        }

        private static void Count()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 2.5f;
            try
            {
                var pm = LocalPlayer.PassengerManifest;
                _passengers = pm != null ? (int)HarmonyLib.AccessTools.Field(typeof(TheForest.Player.PassengerManifest), "_foundPassengersIdsCount").GetValue(pm) : 0;
                _passengersAll = pm != null && pm._foundGOs != null ? pm._foundGOs.Length : 0;
            }
            catch (Exception) { }
            _rare = _rareAll = _story = _storyAll = 0;
            var seen = new HashSet<int>();
            foreach (var p in Atlas.All)
            {
                if (p.ItemId <= 0 || !seen.Add(p.ItemId)) continue;
                bool own = false;
                try { own = LocalPlayer.Inventory.Owns(p.ItemId, false); }
                catch (Exception) { }
                if (p.Group == 2) { _rareAll++; if (own) _rare++; }
                else { _storyAll++; if (own) _story++; }
            }
            if (Time.unscaledTime > _nextBuilt)
            {
                _nextBuilt = Time.unscaledTime + 25f;
                _built = UnityEngine.Object.FindObjectsOfType<TheForest.Buildings.World.BuildingHealth>().Length;
            }
            Entities.Refresh();
            _enemies = 0;
            for (int i = 0; i < Entities.Enemies.Count; i++) if (Entities.Enemies[i].Alive) _enemies++;
        }

        private static void Draw(Rect r)
        {
            if (!Game.InWorld)
            {
                Canvas.Text(L.S("Lance une partie pour voir ses chiffres.", "Start a game to see its numbers."), r.x, r.y + 24f, 14f, Theme.Mute, Face.Regular);
                return;
            }
            Count();
            float w = r.width / 6f;
            Cell(r.x, r.y, w, Mathf.Max(0f, LocalPlayer.Stats.DaySurvived).ToString("0.0"), null, L.S("Jours vécus", "Days survived"));
            Cell(r.x + w, r.y, w, _passengers.ToString(), _passengersAll, L.S("Passagers retrouvés", "Passengers found"));
            Cell(r.x + w * 2f, r.y, w, _rare.ToString(), _rareAll, L.S("Objets rares", "Rare items"));
            Cell(r.x + w * 3f, r.y, w, _story.ToString(), _storyAll, L.S("Indices d'histoire", "Story clues"));
            Cell(r.x + w * 4f, r.y, w, _built.ToString(), null, L.S("Structures debout", "Standing structures"));
            Cell(r.x + w * 5f, r.y, w, _enemies.ToString(), null, L.S("Ennemis actifs", "Active enemies"));
        }

        private static void Cell(float x, float y, float w, string v, int? total, string label)
        {
            float vw = Canvas.Text(v, x + 2f, y + 22f, 25f, Theme.Bone, Face.Display, Align.Left, w - 6f);
            if (total.HasValue && total.Value > 0) Canvas.Text("/ " + total.Value, x + vw + 9f, y + 26f, 15f, Theme.Mute, Face.Display);
            Canvas.Text(label, x + 2f, y + 49f, 12.5f, Theme.Mute, Face.Regular, Align.Left, w - 8f);
        }
    }

    // =========================================================================================
    //  Réglages : apparence, touches, profils, à propos
    // =========================================================================================
    internal static class SettingsCards
    {
        private static string _profile = "";

        public static void Add(List<Rows.Block> blocks, bool top)
        {
            if (top)
            {
                blocks.Add(new Rows.Block { Title = L.S("Apparence", "Appearance"), Icon = "palette", Height = w => 150f, Body = Look });
                blocks.Add(new Rows.Block { Title = L.S("Touches principales", "Main keys"), Icon = "clavier", Height = w => 144f, Body = MainKeys });
                return;
            }
            blocks.Add(new Rows.Block { Title = L.S("Touches des mods", "Mod keys"), Icon = "clavier", Height = KeysHeight, Body = ModKeys });
            blocks.Add(new Rows.Block { Title = L.S("Profils", "Profiles"), Icon = "disque", Height = w => 58f + Mathf.Max(1, Store.Profiles().Count) * 42f, Body = Profiles });
            blocks.Add(new Rows.Block { Title = L.S("À propos", "About"), Icon = "info", Height = w => 150f, Body = About });
        }

        private static void Look(Rect r)
        {
            Canvas.Text(L.S("Couleur", "Colour"), r.x, r.y + 16f, 14f, Theme.Sub, Face.Regular);
            float x = r.x + 92f;
            for (int i = 0; i < Theme.Accents.Length; i++)
            {
                var q = new Rect(x, r.y, 34f, 34f);
                bool sel = Theme.Index == i, over = Ui.Over(q);
                float h = Io.Anim(34000 + i, sel || over ? 1f : 0f, 18f);
                Canvas.Circle(q.center.x, q.center.y, 12f + h, Theme.Accents[i]);
                if (sel) Canvas.CircleStroke(q.center.x, q.center.y, 16.5f, 1.8f, Theme.Accents[i]);
                if (over) Ui.Tip(34000 + i, null, Theme.Names[i], null);
                if (Ui.Click(q)) Settings.SetTheme(i);
                x += 42f;
            }
            Canvas.Text(L.S("Taille", "Size"), r.x, r.y + 66f, 14f, Theme.Sub, Face.Regular);
            float v = _scaleDrag > 0f ? _scaleDrag : Shell.UserScale;
            if (Ui.Slider(34100, new Rect(r.x + 92f, r.y + 50f, Mathf.Min(220f, r.width - 190f), 32f), ref v, 0.7f, 1.4f, 1f, 0.05f, Theme.Accent, true)) _scaleDrag = v;
            // on n'applique qu'au relâchement : sinon le curseur fuit sous la souris
            if (_scaleDrag > 0f && Ui.ActiveId != 34100) { Settings.SetScale(_scaleDrag); _scaleDrag = -1f; }
            Canvas.Text(Mathf.RoundToInt(v * 100f) + " %", r.xMax - 4f, r.y + 66f, 15f, Theme.Bone, Face.Display, Align.Right);
            Canvas.Wrapped(L.S("La carte et les textes suivent la taille de l'écran. Clic droit sur le curseur : taille d'origine.", "The map and text follow the screen size. Right-click the slider: default size."), r.x, r.y + 96f, r.width, 12.5f, 18f, Theme.Mute, Face.Regular, 3);
        }

        private static float _scaleDrag = -1f;

        private static void KeyLine(Rect r, float y, string label, KeyCode k, Action<KeyCode> set)
        {
            Canvas.Text(label, r.x, y + 18f, 14f, Theme.Sub, Face.Regular, Align.Left, r.width - 160f);
            if (Ui.Button(new Rect(r.xMax - 148f, y + 2f, 148f, 32f), Keys.Name(k), null, Ui.Look.Soft)) Shell.CaptureKey(label, set);
        }

        private static void MainKeys(Rect r)
        {
            KeyLine(r, r.y, L.S("Ouvrir et fermer le menu", "Open and close the menu"), Keys.Menu, Settings.SetMenuKey);
            KeyLine(r, r.y + 48f, L.S("Roue rapide (maintenir)", "Quick wheel (hold)"), Keys.Wheel, Settings.SetWheelKey);
            KeyLine(r, r.y + 96f, L.S("Tout couper", "Turn everything off"), Keys.Panic, Settings.SetPanicKey);
        }

        private static List<Mod> Bound()
        {
            var l = new List<Mod>();
            foreach (var m in Mods.All) if (m.Key != KeyCode.None) l.Add(m);
            return l;
        }

        private static float KeysHeight(float w) { return Mathf.Max(1, Bound().Count) * 40f + 8f; }

        private static void ModKeys(Rect r)
        {
            var l = Bound();
            if (l.Count == 0)
            {
                Canvas.Text(L.S("Clic droit sur un mod pour lui donner une touche.", "Right-click a mod to give it a key."), r.x, r.y + 16f, 13.5f, Theme.Mute, Face.Regular, Align.Left, r.width);
                return;
            }
            float y = r.y;
            for (int i = 0; i < l.Count; i++)
            {
                var m = l[i];
                Icons.Draw(m.Icon, r.x + 10f, y + 17f, 17f, Theme.Sub);
                Canvas.Text(m.Name, r.x + 30f, y + 17f, 14f, Theme.Bone, Face.Regular, Align.Left, r.width - 230f);
                if (Ui.Button(new Rect(r.xMax - 180f, y + 2f, 142f, 30f), m.KeyText, null, Ui.Look.Soft)) Shell.CaptureKey(m);
                if (Ui.IconButton(new Rect(r.xMax - 32f, y + 2f, 30f, 30f), "fermer", Theme.Mute, L.S("Enlever", "Remove")))
                {
                    m.Key = KeyCode.None;
                    m.KCtrl = m.KShift = m.KAlt = false;
                    Store.Dirty();
                }
                y += 40f;
            }
        }

        private static void Profiles(Rect r)
        {
            bool submit;
            Ui.Field(34300, new Rect(r.x, r.y, r.width - 132f, 36f), ref _profile, L.S("Nom du profil…", "Profile name…"), "disque", out submit);
            bool ok = _profile.Trim().Length > 0;
            if (Ui.Button(new Rect(r.xMax - 122f, r.y, 122f, 36f), L.S("Enregistrer", "Save"), null, Ui.Look.Solid, ok) || submit && ok)
            {
                Store.SaveProfile(_profile);
                Toast.Info(_profile.Trim(), L.S("Profil enregistré", "Profile saved"), "disque");
                _profile = "";
            }
            var l = Store.Profiles();
            float y = r.y + 52f;
            if (l.Count == 0)
            {
                Canvas.Text(L.S("Un profil retient les mods allumés et leurs réglages.", "A profile remembers running mods and their settings."), r.x, y + 14f, 13f, Theme.Mute, Face.Regular, Align.Left, r.width);
                return;
            }
            for (int i = 0; i < l.Count; i++)
            {
                string name = l[i];
                Icons.Draw("balise", r.x + 11f, y + 17f, 17f, Theme.Accent);
                Canvas.Text(name, r.x + 32f, y + 17f, 14.5f, Theme.Bone, Face.Semi, Align.Left, r.width - 190f);
                if (Ui.Button(new Rect(r.xMax - 138f, y + 2f, 100f, 30f), L.S("Charger", "Load"), null, Ui.Look.Soft))
                {
                    Store.LoadProfile(name);
                    Toast.Info(name, L.S("Profil chargé", "Profile loaded"), "disque");
                }
                if (Ui.IconButton(new Rect(r.xMax - 32f, y + 2f, 30f, 30f), "corbeille", Theme.Danger, L.S("Supprimer", "Delete")))
                    Shell.Ask(name, L.S("Supprimer ce profil ?", "Delete this profile?"), L.S("Supprimer", "Delete"), () => Store.DeleteProfile(name));
                y += 42f;
            }
        }

        private static void About(Rect r)
        {
            Canvas.Text("Canopée " + Plugin.Version, r.x, r.y + 12f, 18f, Theme.Bone, Face.Display);
            Canvas.Wrapped(L.S("Un trainer pour The Forest. Toutes les icônes et la carte sont dessinées par Canopée ; les icônes d'objets viennent du jeu. En coop, l'hôte garde la main : s'il interdit les triches, Canopée reste au repos.",
                "A trainer for The Forest. All icons and the map are drawn by Canopée; item icons come from the game. In co-op the host stays in charge: if cheats are not allowed, Canopée stays idle."), r.x, r.y + 32f, r.width, 13f, 18.5f, Theme.Mute, Face.Regular, 5);
            if (Ui.Button(new Rect(r.x, r.y + 116f, 220f, 32f), L.S("Tout remettre à zéro", "Reset everything"), "corbeille", Ui.Look.Danger))
                Shell.Ask(L.S("Tout remettre à zéro", "Reset everything"), L.S("Mods, valeurs, favoris et touches reviennent à leur état d'origine. Tes profils et tes repères sont gardés.", "Mods, values, favourites and keys go back to default. Your profiles and marks are kept."), L.S("Remettre à zéro", "Reset"), Reset);
        }

        private static void Reset()
        {
            Mods.PanicOff();
            Rail.UnlockAll();
            foreach (var m in Mods.All)
            {
                if (m.Page == Page.Reglages) continue;
                if (m.HasVal && m.Live == null) m.SetVal(m.Def);
                if (m.Options != null && !m.Volatile) m.SetIndex(m.DefIndex);
                m.Fav = m.DefFav;
                m.Key = m.DefKey;
                m.KCtrl = m.KShift = m.KAlt = false;
            }
            Mods.Changed();
            Store.Dirty();
            Toast.Info(L.S("Réglages d'origine", "Default settings"), "", "retour");
        }
    }
}

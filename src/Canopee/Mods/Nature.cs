using System.Collections.Generic;
using System.Reflection;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using TheForest.Items.Inventory;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;
using Object = UnityEngine.Object;
using Scene = TheForest.Utils.Scene;

namespace Canopee
{
    internal static partial class Definitions
    {
        private static Mod _freezeTime, _dayLen, _noRain, _wind, _slowmo, _grassR, _treePct;

        private static void Nature()
        {
            Mods.On(Page.Nature, "Temps", "Time");
            _freezeTime = Mods.Toggle("freezetime", "pause", "Figer l'heure", "Freeze the hour",
                "Le soleil ne bouge plus.", "The sun stops moving.").Host().Star()
                .Tick(GameTime).Exit(() => TheForestAtmosphere.GameTimeScale = 1f);
            _dayLen = Mods.Toggle("daylen", "horloge", "Vitesse des journées", "Day speed",
                "0,1 : journées interminables. 20 : tout défile.", "0.1: endless days. 20: everything flies by.")
                .Host().Slide(0.1f, 60f, 4f, 0.1f, "×{0:0.0}").Tick(GameTime).Exit(() => TheForestAtmosphere.GameTimeScale = 1f);
            Mods.Toggle("alwaysday", "soleil", "Jamais la nuit", "Never night",
                "Le matin revient dès que le soir tombe.", "Morning returns as soon as evening falls.").Host()
                .Tick(() => { float h = Game.Hour; if (h > 18.2f || h < 6f) Game.SetHour(7.5f); });
            Mods.Toggle("alwaysnight", "lune", "Nuit sans fin", "Endless night",
                "Le soleil ne se lève plus.", "The sun no longer rises.").Host()
                .Tick(() => { float h = Game.Hour; if (h > 5f && h < 19.5f) Game.SetHour(20f); });
            Mods.Value("day", "horloge", "Jour de survie", "Survival day",
                "Change la difficulté et les ennemis présents.", "Changes the difficulty and which enemies appear.", 0f, 120f, 0f, 1f, "{0:0}",
                v => Clock.Day = Mathf.RoundToInt(v)).Read(() => Clock.Day).Host();
            _slowmo = Mods.Toggle("slowmo", "sablier", "Vitesse du monde", "World speed",
                "Ralenti ou accéléré, toi compris.", "Slow motion or fast forward, you included.")
                .Host().Slide(0.05f, 5f, 0.4f, 0.05f, "×{0:0.00}").Once()
                .Tick(() => { if (Game.Playing && Time.timeScale > 0f && !Shell.Open) Time.timeScale = _slowmo.Val; })
                .Exit(() => { if (Time.timeScale > 0f) Time.timeScale = 1f; });

            Mods.On(Page.Nature, "Ciel", "Sky");
            _noRain = Mods.Toggle("norain", "soleil", "Jamais de pluie", "Never rain",
                "Chasse la pluie dès qu'elle arrive.", "Drives off rain as soon as it comes.").Host()
                .Tick(Every("norain", 1f, () => { if (Scene.WeatherSystem.Raining) ClearSky(); }));
            _wind = Mods.Toggle("wind", "vent", "Force du vent", "Wind strength",
                "De la brise à la tempête.", "From a breeze to a gale.")
                .Slide(0f, 4f, 1f, 0.05f, "{0:0.00}")
                .Tick(() => { Scene.Atmosphere.debugWind = true; Scene.Atmosphere.debugWindIntensity = _wind.Val; })
                .Exit(() => Scene.Atmosphere.debugWind = false);
            Mods.Act("flash", "orage", "Éclair", "Lightning",
                "Un éclair et son tonnerre.", "A bolt and its thunder.", () => Call(Scene.WeatherSystem, "Lightning")).Host();
            Mods.Act("rainbow", "nuage", "Arc-en-ciel", "Rainbow",
                "De jour seulement.", "Daytime only.", () =>
                {
                    Scene.Clock.TurnRainBowOff = false;
                    Scene.Clock.RainbowA.SetActive(true);
                });

            Mods.On(Page.Nature, "Arbres", "Trees");
            _treePct = Mods.Value("treepct", "arbre", "Part de la forêt", "Share of the forest",
                "Pour les deux boutons juste en dessous.", "For the two buttons just below.", 1f, 100f, 10f, 1f, "{0:0} %", null).Host();
            Mods.Act("regrow", "pousse", "Repousser la forêt", "Regrow the forest",
                "Fait revenir cette part des arbres coupés.", "Brings back this share of the cut trees.", () => Trees(false)).Host();
            Mods.Act("clear", "hache", "Éclaircir la forêt", "Thin the forest",
                "Coupe cette part des arbres, sans bûches.", "Cuts this share of the trees, without logs.", () => Trees(true))
                .Host().Confirm("Les arbres de toute la carte seront coupés dans cette proportion. La repousse peut les ramener.", "Trees across the whole map will be cut in this proportion. Regrowth can bring them back.");
            Mods.Toggle("regrowth", "arbre", "Repousse naturelle", "Natural regrowth",
                "Les arbres coupés repoussent pendant ton sommeil.", "Cut trees grow back while you sleep.").Host()
                .Enter(() => SetRegrowth(true)).Exit(() => SetRegrowth(false));

            Mods.On(Page.Nature, "Herbe et sous-bois", "Grass and undergrowth");
            _grassR = Mods.Value("grassr", "herbe", "Rayon", "Radius",
                "Pour les deux boutons juste en dessous.", "For the two buttons just below.", 2f, 60f, 15f, 1f, "{0:0} m", null);
            Mods.Act("mow", "herbe", "Tondre l'herbe", "Mow the grass",
                "Dégage le sol autour de toi.", "Clears the ground around you.", () => NeoGrassCutter.Cut(Game.Pos, _grassR.Val, true));
            Mods.Act("growgrass", "pousse", "Faire pousser l'herbe", "Grow grass",
                "Reverdit le sol autour de toi.", "Greens the ground around you.", () => NeoGrassCutter.Grow(Game.Pos, _grassR.Val, 0, 8, true));
            Mods.Toggle("mowtrail", "pas", "Sentier derrière toi", "Trail behind you",
                "L'herbe se couche sur ton passage.", "Grass is cut where you walk.")
                .Tick(Every("mowtrail", 0.4f, () => { if (Game.Playing) NeoGrassCutter.Cut(Game.Pos, 2f, true); }));
            Mods.Toggle("nograss", "herbe", "Sans herbe", "No grass",
                "Masque l'herbe : plus net et plus fluide.", "Hides grass: clearer and smoother.")
                .Tick(Every("nograss", 1f, () => { if (Terrain.activeTerrain != null) Terrain.activeTerrain.detailObjectDistance = 0f; }))
                .Exit(() => { if (Terrain.activeTerrain != null) Terrain.activeTerrain.detailObjectDistance = TheForestQualitySettings.UserSettings.GrassDistance; });
        }

        /// <summary>Appelle une méthode privée d'un objet du jeu.</summary>
        private static object Call(object o, string method, params object[] args)
        {
            return AccessTools.Method(o.GetType(), method).Invoke(o, args);
        }

        private static void GameTime()
        {
            TheForestAtmosphere.GameTimeScale = _freezeTime.Active && !Scene.Atmosphere.Sleeping ? 0f : _dayLen.Active ? _dayLen.Val : 1f;
        }

        // --- météo ---------------------------------------------------------------------------
        private static readonly FieldInfo WsState = AccessTools.Field(typeof(WeatherSystem), "State");
        private static readonly FieldInfo WsDice = AccessTools.Field(typeof(WeatherSystem), "RainDice");
        private static readonly FieldInfo WsStop = AccessTools.Field(typeof(WeatherSystem), "RainDiceStop");

        public static void ClearSky()
        {
            var ws = Scene.WeatherSystem;
            ws.AllOff();
            ws.CancelInvoke("RainChance");
            ws.InvokeRepeating("RainChance", 150f, 60f);
            WsState.SetValue(ws, WeatherSystem.States.ReducingClouds);
            WsDice.SetValue(ws, 7);
            WsStop.SetValue(ws, 1);
            ws.CloudOvercastTarget = 0.1f;
            ws.CloudOpacityScaleTarget = 0.9f;
            ws.CloudAlphaSaturationTarget = 2.2f;
            ws.CloudSkyColorMultiplyerTarget = 0f;
            ws.VCloudCoverageTargetValue = -0.2f;
        }

        /// <summary>0 soleil, 1 nuages, 2 pluie fine, 3 pluie, 4 averse, 5 orage.</summary>
        public static void Weather(int k)
        {
            var ws = Scene.WeatherSystem;
            if (Game.IsClient) return;
            ClearSky();
            if (k == 0) return;
            WsState.SetValue(ws, WeatherSystem.States.Idle);
            if (k == 1)
            {
                ws.ForceRain(5);
                return;
            }
            int dice = Mathf.Min(k, 4);
            ws.ForceRain(dice);
            // sans attendre que les nuages aient fini de grossir
            WsDice.SetValue(ws, dice);
            Call(ws, "DoRain", k == 5);
            if (k == 5) ws.Invoke("Lightning", 3f);
        }

        // --- arbres --------------------------------------------------------------------------
        private static readonly MethodInfo SetRegrow = AccessTools.PropertySetter(typeof(PlayerPreferences), "TreeRegrowthLocal");
        private static bool? _regrowOrig;

        private static void SetRegrowth(bool on)
        {
            if (on)
            {
                if (!_regrowOrig.HasValue) _regrowOrig = PlayerPreferences.TreeRegrowthLocal;
                SetRegrow.Invoke(null, new object[] { true });
            }
            else if (_regrowOrig.HasValue)
            {
                SetRegrow.Invoke(null, new object[] { _regrowOrig.Value });
                _regrowOrig = null;
            }
        }

        private static void Trees(bool cut)
        {
            var grid = Object.FindObjectOfType<TreeLodGrid>();
            var pool = new List<CoopTreeId>();
            var all = Object.FindObjectsOfType<CoopTreeId>();
            foreach (var t in all)
            {
                if (t.lod == null) continue;
                bool standing = t.lod.enabled;
                if (cut == standing && (cut || t.lod.CurrentView == null)) pool.Add(t);
            }
            int want = Mathf.Min(pool.Count, Mathf.CeilToInt((cut ? all.Length : pool.Count) * _treePct.Val / 100f));
            if (want <= 0)
            {
                Toast.Info(L.S("Rien à faire", "Nothing to do"), cut ? L.S("aucun arbre debout", "no standing tree") : L.S("aucun arbre coupé", "no cut tree"), "arbre");
                return;
            }
            float step = (float)pool.Count / want;
            int n = 0;
            for (float f = 0f; f < pool.Count && n < want; f += step)
            {
                var t = pool[(int)f];
                if (t == null) continue;
                if (cut)
                {
                    if (BoltNetwork.isRunning)
                    {
                        t.SendMessage("OnDestroyCallback", SendMessageOptions.DontRequireReceiver);
                        t.lod.DontSpawn = true;
                        t.entity.Freeze(false);
                    }
                    Stumps(t);
                    t.lod.DespawnCurrent();
                    t.lod.enabled = false;
                    t.lod.CurrentView = null;
                    t.lod.SpawnStumpLod();
                    if (grid != null) grid.RegisterCutDownTree(t.transform.position);
                }
                else
                {
                    if (BoltNetwork.isRunning)
                    {
                        t.RegrowTree();
                        t.lod.DontSpawn = false;
                    }
                    t.lod.enabled = true;
                    t.lod.RefreshLODs();
                    if (grid != null) grid.RegisterTreeRegrowth(t.transform.position);
                    Stumps(t);
                }
                n++;
            }
            if (BoltNetwork.isRunning) CoopTreeGrid.SweepGrid();
            Toast.Info(cut ? L.S("Forêt éclaircie", "Forest thinned") : L.S("Forêt repoussée", "Forest regrown"), n + L.S(" arbres", " trees"), "arbre");
        }

        private static void Stumps(CoopTreeId t)
        {
            foreach (Transform c in t.transform)
            {
                var s = c.GetComponent<LOD_Stump>();
                if (s != null)
                {
                    s.DespawnCurrent();
                    s.CurrentView = null;
                }
                Object.Destroy(c.gameObject);
            }
        }
    }
}

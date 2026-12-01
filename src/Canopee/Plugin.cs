using System;
using System.Reflection;
using BepInEx;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using UnityEngine;
using Canvas = Canopee.UI.Canvas;

namespace Canopee
{
    [BepInPlugin("canopee.theforest", "Canopée", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Version = "1.0.0";

        internal static Harmony Harmony;

        private void Awake()
        {
            Log.Source = Logger;
            try
            {
                Store.Init();
                Definitions.Register();
                Mods.Seal();
                Store.LoadMods();
                Settings.Load();
                PatchAll();
                var go = new GameObject("Canopee");
                DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.AddComponent<Host>();
                Log.Info("Canopée " + Version + " : " + Mods.All.Count + " mods, menu sur " + Keys.Name(Keys.Menu));
            }
            catch (Exception e) { Log.Error("démarrage", e); }
        }

        /// <summary>Chaque correctif est posé séparément : si l'un échoue, les autres tiennent.</summary>
        private static void PatchAll()
        {
            Harmony = new Harmony("canopee.theforest");
            int ok = 0, bad = 0;
            foreach (var t in Assembly.GetExecutingAssembly().GetTypes())
            {
                if (t.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                try
                {
                    Harmony.CreateClassProcessor(t).Patch();
                    ok++;
                }
                catch (Exception e)
                {
                    bad++;
                    Log.Error("correctif " + t.FullName, e);
                }
            }
            Log.Info("correctifs : " + ok + " posés, " + bad + " en échec");
        }
    }

    /// <summary>Boucle du mod : état de la partie, touches, mods, dessin.</summary>
    internal sealed class Host : MonoBehaviour
    {
        public static Host I;
        private static bool _hello;
        private bool _canvasReady;
        private float _scale;

        private void Awake()
        {
            I = this;
            useGUILayout = false;
            Rail.Init();
#if DEV
            gameObject.AddComponent<Dev.Bench>();
#endif
        }

#if DEV
        public static double GuiMs, TickMs;
        public static int GuiCount, TickCount;
        private static readonly System.Diagnostics.Stopwatch Watch = new System.Diagnostics.Stopwatch();
#endif

        private void Update()
        {
#if DEV
            Watch.Reset();
            Watch.Start();
            Step();
            TickMs += Watch.Elapsed.TotalMilliseconds;
            TickCount++;
#else
            Step();
#endif
        }

        private static void Step()
        {
            Game.Refresh();
            if (!_hello && Game.IsTitle && Time.unscaledTime > 2f)
            {
                _hello = true;
                Toast.Show("Canopée", Keys.Name(Keys.Menu) + L.S(" : ouvrir le menu", ": open the menu"), ToastKind.Info, "arbre", 7f);
            }
            bool capturing = Keys.PollCapture();
            if (Shell.Open && !capturing) Io.Gather();
            if (!capturing && !Shell.Typing)
            {
                if (Input.GetKeyDown(Keys.Menu)) Shell.Toggle();
                else if (Input.GetKeyDown(Keys.Panic)) Shell.Panic();
                else if (!GameInput.Chatting)
                {
                    QuickWheel.Poll();
                    Keys.RunHotkeys();
                }
            }
            else if (!capturing && Shell.Open && Input.GetKeyDown(Keys.Menu)) Shell.SetOpen(false);
            Mods.Tick();
            Rail.Tick();
            Hud.Tick();
            Store.Pump(false);
        }

        private void LateUpdate()
        {
            Mods.Late();
            GameInput.LateTick();
        }

        private void FixedUpdate()
        {
            Mods.Fixed();
            Travel.FixedTick();
        }

        private void OnApplicationQuit() { Store.Pump(true); }

        private void OnGUI()
        {
            var e = Event.current;
            if (e.type != EventType.Repaint)
            {
                // menu ouvert : les autres interfaces ne reçoivent plus rien
                if (Shell.Open && (e.isKey || e.isMouse || e.type == EventType.ScrollWheel)) e.Use();
                return;
            }
            if (!_canvasReady)
            {
                if (!Canvas.Init()) return;
                Fonts.Init();
                _canvasReady = true;
            }
            if (!Shell.Visible && !Shell.Open && !Hud.Wanted && !Toast.Any && !QuickWheel.Visible) return;
            GUI.depth = -2000;
            float s = Shell.Scale;
            if (!Mathf.Approximately(s, _scale))
            {
                _scale = s;
                Fonts.ForgetMeasures();
            }
            // en partie, la dernière caméra reste « courante » et déformerait nos maillages
            var cam = Camera.current;
            Camera.SetupCurrent(null);
#if DEV
            Watch.Reset();
            Watch.Start();
            Dev.Bench.MarkStart();
#endif
            Canvas.Begin(s);
            Io.NewFrame();
            Fonts.Rebuilt = false;
            Frame();
            // l'atlas d'une police a bougé en cours de route : on redessine, sans réagir deux fois
            for (int k = 0; k < 2 && Fonts.Rebuilt; k++)
            {
                Fonts.Rebuilt = false;
                Io.Muted = true;
                Io.Clear();
                Canvas.Begin(s);
                Frame();
            }
#if DEV
            Dev.Bench.Mark("reste");
#endif
            Canvas.Flush();
#if DEV
            Dev.Bench.Mark("envoi");
#endif
            Camera.SetupCurrent(cam);
#if DEV
            GuiMs += Watch.Elapsed.TotalMilliseconds;
            GuiCount++;
#endif
        }

        private static void Frame()
        {
            try { Hud.Draw(); }
            catch (Exception ex) { Once("affichage tête haute", ex); }
            try { Shell.Draw(); }
            catch (Exception ex)
            {
                Ui.Blocked = false;
                Once("menu", ex);
            }
            try { QuickWheel.Draw(); }
            catch (Exception ex) { Once("roue rapide", ex); }
            Canvas.Alpha = 1f;
            Toast.Draw();
        }

        private static string _last;
        private static int _lastCount;

        private static void Once(string where, Exception e)
        {
            string k = where + e.Message;
            if (k == _last && ++_lastCount > 3) return;
            if (k != _last) _lastCount = 0;
            _last = k;
            Log.Error(where, e);
        }
    }
}

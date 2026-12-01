using System;
using System.Collections.Generic;
using TheForest.Items.Inventory;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;
using Scene = TheForest.Utils.Scene;

namespace Canopee.Core
{
    /// <summary>État de la partie, relu à chaque image.</summary>
    internal static class Game
    {
        /// <summary>Un joueur existe et la partie est chargée.</summary>
        public static bool InWorld;
        public static bool IsCoop, IsClient;
        /// <summary>Invité dans une partie dont l'hôte interdit les triches.</summary>
        public static bool Blocked;
        public static int WorldCount;

        private static Transform _player;
        private static float _readySince;

        public static event Action Entered, Left;

        public static void Refresh()
        {
            IsCoop = BoltNetwork.isRunning;
            IsClient = IsCoop && BoltNetwork.isClient;
            Blocked = IsClient && !Cheats.Allowed;
            bool ready = false;
            try
            {
                ready = LocalPlayer.Transform != null && LocalPlayer.Inventory != null && LocalPlayer.Stats != null
                    && LocalPlayer.FpCharacter != null && LocalPlayer.MainCam != null && Scene.SceneTracker != null
                    && Scene.Atmosphere != null && LocalPlayer.Inventory.enabled | InWorld
                    && LocalPlayer.CurrentView >= PlayerInventory.PlayerViews.World;
            }
            catch (Exception) { ready = false; }

            if (InWorld && (LocalPlayer.Transform == null || LocalPlayer.Transform != _player))
            {
                InWorld = false;
                Raise(Left);
            }
            if (!InWorld && ready)
            {
                _player = LocalPlayer.Transform;
                InWorld = true;
                WorldCount++;
                Base.Capture();
                Log.Info("partie prête (coop " + IsCoop + ", invité " + IsClient + ", triches permises " + Cheats.Allowed + ")");
                Raise(Entered);
            }
        }

        private static void Raise(Action a)
        {
            if (a == null) return;
            foreach (Action d in a.GetInvocationList())
            {
                try { d(); }
                catch (Exception e) { Log.Error("évènement de partie", e); }
            }
        }

        public static bool Alive { get { return InWorld && LocalPlayer.Stats != null && !LocalPlayer.Stats.Dead; } }

        /// <summary>Le joueur est dans le monde, sans écran par-dessus.</summary>
        public static bool Playing { get { return InWorld && LocalPlayer.CurrentView == PlayerInventory.PlayerViews.World; } }

        public static Vector3 Pos { get { return InWorld ? LocalPlayer.Transform.position : Vector3.zero; } }

        public static Transform Cam { get { return LocalPlayer.MainCamTr; } }

        public static string SceneName { get { return SceneManager.GetActiveScene().name; } }

        public static bool IsTitle { get { return SceneName.StartsWith("Title", StringComparison.OrdinalIgnoreCase); } }

        /// <summary>Heure de jeu, 0 à 24.</summary>
        public static float Hour
        {
            get { return Scene.Atmosphere == null ? 12f : ((Scene.Atmosphere.TimeOfDay + 180f) % 360f) / 15f; }
        }

        public static void SetHour(float h)
        {
            if (Scene.Atmosphere == null) return;
            h = Mathf.Repeat(h, 24f);
            Scene.Atmosphere.TimeOfDay = Mathf.Repeat(h * 15f - 180f, 360f);
            Scene.Atmosphere.ForceSunRotationUpdate = true;
        }

        public static string HourText
        {
            get
            {
                float h = Hour;
                int hh = Mathf.FloorToInt(h), mm = Mathf.FloorToInt((h - hh) * 60f);
                return hh.ToString("00") + ":" + mm.ToString("00");
            }
        }

        /// <summary>Point visé par le joueur.</summary>
        public static bool Aim(out RaycastHit hit, float dist)
        {
            hit = new RaycastHit();
            if (!InWorld) return false;
            Vector3 o = Cam.position, d = Cam.forward;
            float best = float.MaxValue;
            bool found = false;
            var hits = Physics.RaycastAll(o, d, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var t = hits[i].transform;
                if (t == LocalPlayer.Transform || t.IsChildOf(LocalPlayer.Transform)) continue;
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    hit = hits[i];
                    found = true;
                }
            }
            return found;
        }

        public static float GroundY(Vector3 p)
        {
            return Terrain.activeTerrain != null ? Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y : p.y;
        }
    }

    /// <summary>Valeurs d'origine du joueur, relevées à chaque nouvelle partie pour pouvoir tout restaurer.</summary>
    internal static class Base
    {
        public static float Walk = 4.3f, Run = 8f, Strafe = 4f, Crouch = 2f, Swim = 3f, Jump = 2f, Gravity = 10f, MaxVel = 25f, Slope = 65f;
        public static float StaminaCost = 4f, MaxVelChange = 10f, Fov = 75f;
        public static Vector3 Scale = Vector3.one;
        public static int Layer = 18;

        public static void Capture()
        {
            var f = LocalPlayer.FpCharacter;
            Walk = f.walkSpeed; Run = f.runSpeed; Strafe = f.strafeSpeed; Crouch = f.crouchSpeed; Swim = f.swimmingSpeed;
            Jump = f.jumpHeight; Gravity = f.gravity; MaxVel = f.maximumVelocity; Slope = f.extremeAngleGroundedLimit;
            StaminaCost = f.staminaCostPerSec; MaxVelChange = f.maxVelocityChange;
            Scale = LocalPlayer.Transform.localScale;
            Layer = LocalPlayer.GameObject.layer;
            Fov = PlayerPreferences.Fov;
        }
    }
}

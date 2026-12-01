using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TheForest.UI;
using UnityEngine;
using TfInput = TheForest.Utils.Input;

namespace Canopee.Core
{
    /// <summary>Menu ouvert : le jeu ne reçoit plus ni clavier ni souris, et le curseur est libre.</summary>
    internal static class GameInput
    {
        private static bool _wasLocked;
        private static int _graceUntil;
        private static float _oldScale = 1f;
        private static bool _paused;

        public static bool PauseOnOpen;

        /// <summary>La roue rapide est ouverte : on bloque seulement la vue et les clics.</summary>
        public static bool WheelOpen;

        /// <summary>Le joueur écrit dans le chat du jeu.</summary>
        public static bool Chatting { get { return TheForest.UI.Multiplayer.ChatBox.IsChatOpen; } }

        public static bool Block { get { return UI.Shell.Open || Time.frameCount <= _graceUntil; } }

        public static void MenuChanged(bool open)
        {
            try
            {
                if (open)
                {
                    _wasLocked = TfInput.IsMouseLocked;
                    TfInput.UnLockMouse();
                    Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                    if (PauseOnOpen && Game.InWorld && !Game.IsCoop && Time.timeScale > 0f)
                    {
                        _oldScale = Time.timeScale;
                        Time.timeScale = 0f;
                        _paused = true;
                    }
                }
                else
                {
                    _graceUntil = Time.frameCount + 3;
                    if (_wasLocked) TfInput.LockMouse();
                    if (VirtualCursor.Instance != null) Cursor.SetCursor(VirtualCursor.Instance._mouseIcon, new Vector2(45f, 24f), CursorMode.Auto);
                    if (_paused)
                    {
                        _paused = false;
                        if (Time.timeScale == 0f) Time.timeScale = _oldScale;
                    }
                }
            }
            catch (Exception e) { Log.Error("bascule du menu", e); }
        }

        public static void LateTick()
        {
            if (!UI.Shell.Open) return;
            if (TfInput.IsMouseLocked)
            {
                _wasLocked = true;
                TfInput.UnLockMouse();
            }
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        private static bool Blocked(string name)
        {
            if (Block) return true;
            if (Definitions.CamRig.Free && (name == "Horizontal" || name == "Vertical" || name == "Mouse X" || name == "Mouse Y" || name == "Jump"
                || name == "Crouch" || name == "Fire1" || name == "AltFire" || name == "Run")) return true;
            return WheelOpen && (name == "Mouse X" || name == "Mouse Y" || name == "Fire1" || name == "AltFire" || name == "Take");
        }

        // --- filtres -------------------------------------------------------------------------
        [HarmonyPatch(typeof(TfInput), "GetButtonDown")]
        private static class P1
        {
            private static bool Prefix(string button, ref bool __result) { if (!Blocked(button)) return true; __result = false; return false; }
        }

        [HarmonyPatch(typeof(TfInput), "GetButtonUp")]
        private static class P2
        {
            private static bool Prefix(ref bool __result) { if (!Block) return true; __result = false; return false; }
        }

        [HarmonyPatch(typeof(TfInput), "GetButton")]
        private static class P3
        {
            private static bool Prefix(string button, ref bool __result) { if (!Blocked(button)) return true; __result = false; return false; }
        }

        [HarmonyPatch(typeof(TfInput), "GetButtonAfterDelay")]
        private static class P4
        {
            private static bool Prefix(string button, ref bool __result) { if (!Blocked(button)) return true; __result = false; return false; }
        }

        [HarmonyPatch(typeof(TfInput), "GetAxis")]
        private static class P5
        {
            private static bool Prefix(string axis, ref float __result) { if (!Blocked(axis)) return true; __result = 0f; return false; }
        }

        [HarmonyPatch(typeof(TfInput), "GetAxisDown")]
        private static class P6
        {
            private static bool Prefix(ref float __result) { if (!Block) return true; __result = 0f; return false; }
        }

        [HarmonyPatch(typeof(TfInput), "GetButtonPress")]
        private static class P7
        {
            private static bool Prefix(ref bool __result) { if (!Block) return true; __result = false; return false; }
        }

        [HarmonyPatch(typeof(VirtualCursor), "LateUpdate")]
        private static class P8
        {
            private static bool Prefix()
            {
                if (!UI.Shell.Open) return true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(UICamera), "ProcessMouse")]
        private static class P9 { private static bool Prefix() { return !Block; } }

        [HarmonyPatch(typeof(UICamera), "ProcessTouches")]
        private static class P10 { private static bool Prefix() { return !Block; } }

        [HarmonyPatch(typeof(UICamera), "ProcessOthers")]
        private static class P11 { private static bool Prefix() { return !Block; } }

        // écrire dans le menu ne doit pas taper les mots de passe du jeu (permadeath, végétarien…)
        [HarmonyPatch(typeof(Cheats), "Update")]
        private static class P12 { private static bool Prefix() { return !Block; } }

        // quelques automates du jeu lisent la souris sans passer par ses propres commandes
        [HarmonyPatch]
        private static class P13
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                foreach (var n in new[] { "GetButtonDown", "GetButtonUp", "GetMouseButtonDown", "GetMouseButtonUp", "GetMouseButton", "AxisEvent" })
                {
                    var m = AccessTools.Method("HutongGames.PlayMaker.Actions." + n + ":OnUpdate");
                    if (m != null) yield return m;
                }
            }

            private static bool Prefix() { return !Block; }
        }

        [HarmonyPatch(typeof(mapRaiseController), "Update")]
        private static class P14 { private static bool Prefix() { return !Block; } }
    }
}

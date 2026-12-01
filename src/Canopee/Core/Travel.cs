using System.Collections.Generic;
using System.Globalization;
using Canopee.UI;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;
using Scene = TheForest.Utils.Scene;

namespace Canopee.Core
{
    /// <summary>Téléportations : surface, grottes et gouffre, avec retour en arrière et repères personnels.</summary>
    internal static class Travel
    {
        /// <summary>Hauteur du pivot du joueur au-dessus du sol.</summary>
        public const float Feet = 2.5f;

        private static readonly List<Vector3> Back = new List<Vector3>();

        public static bool CanGoBack { get { return Back.Count > 0; } }

        public static bool InSinkhole(Vector3 p, float radius)
        {
            if (Scene.SinkHoleCenter == null) return false;
            Vector3 c = Scene.SinkHoleCenter.position;
            float dx = c.x - p.x, dz = c.z - p.z;
            return dx * dx + dz * dz < radius * radius;
        }

        /// <summary>Ce point est-il dans une grotte ?</summary>
        public static bool IsCave(Vector3 p)
        {
            if (Terrain.activeTerrain == null) return false;
            return Game.GroundY(p) - p.y > 5f && !InSinkhole(p, 234f);
        }

        public static void To(Vector3 p, string name) { To(p, name, IsCave(p), true); }

        public static void To(Vector3 p, string name, bool cave, bool remember) { To(p, name, cave, remember, -1); }

        /// <summary>caveNum : numéro de grotte (CaveNames) si on le connaît, pour ne charger que celle-là.</summary>
        public static void To(Vector3 p, string name, bool cave, bool remember, int caveNum)
        {
            if (!Game.InWorld || Game.Blocked) return;
            if (remember)
            {
                Back.Add(LocalPlayer.Transform.position);
                if (Back.Count > 20) Back.RemoveAt(0);
            }
            LeaveEndgame(p);
            SetCave(cave, p);
            if (cave && LocalPlayer.ActiveAreaInfo != null)
            {
                if (caveNum >= 0) LocalPlayer.ActiveAreaInfo.SetCurrentCave((CaveNames)caveNum);
                Hold(p, caveNum);
            }
            else _holdUntil = 0f;
            Place(p);
            try { CaveTriggers.CheckPlayersInCave(); }
            catch (System.Exception) { }
            if (!string.IsNullOrEmpty(name)) Toast.Info(name, L.S("Te voilà arrivé", "You have arrived"), "epingle");
        }

        /// <summary>Va sur le sol à cet endroit (carte).</summary>
        public static void ToGround(float x, float z, string name)
        {
            var p = new Vector3(x, 0f, z);
            p.y = Game.GroundY(p);
            RaycastHit hit;
            // toits, rochers : on se pose dessus plutôt que dedans
            if (Physics.SphereCast(new Vector3(x, p.y + 60f, z), 1.2f, Vector3.down, out hit, 75f, GroundMask, QueryTriggerInteraction.Ignore) && hit.point.y > p.y)
                p.y = hit.point.y;
            p.y = Mathf.Max(p.y, SeaLevel);
            To(p + Vector3.up * (Feet + 0.3f), name, false, true);
        }

        public static float SeaLevel
        {
            get { return Scene.OceanFlat != null ? Scene.OceanFlat.transform.position.y : 41.5f; }
        }

        // --- attente du décor d'une grotte ---------------------------------------------------
        private static float _holdUntil;
        private static Vector3 _hold;
        private static string _holdScene;

        private static readonly string[] CaveScenes =
        {
            "Cave_01_Props_Streaming", "Cave_02_Props_Streaming", "Cave_03_Props_Streaming", "Cave_04_Props_Streaming", "Cave_05_Props_Streaming",
            "Cave_06_Props_Streaming", "Cave_07_Props_Streaming", "Cave_08_Props_Streaming", "Cave_09_Props_Streaming", "Cave_10_Props_Streaming",
            "Cave_HC_Props_Streaming", "Cave_Snow_Props_Streaming", "Cave_Junk_Props_Streaming", "Cave_IE_Props_Streaming", "Cave_IW_Props_Streaming"
        };

        private static void Hold(Vector3 p, int caveNum)
        {
            _hold = p;
            _holdScene = caveNum >= 0 && caveNum < CaveScenes.Length ? CaveScenes[caveNum] : "CaveProps_Streaming";
            _holdUntil = Time.realtimeSinceStartup + 7f;
        }

        /// <summary>Retient le joueur sur place tant que la grotte n'est pas chargée : il ne tombe pas à travers.</summary>
        public static void FixedTick()
        {
            if (_holdUntil <= 0f) return;
            if (!Game.InWorld || Time.realtimeSinceStartup > _holdUntil || UnityEngine.SceneManagement.SceneManager.GetSceneByName(_holdScene).isLoaded)
            {
                _holdUntil = 0f;
                return;
            }
            LocalPlayer.Rigidbody.velocity = Vector3.zero;
            LocalPlayer.Transform.position = _hold;
        }

        /// <summary>En quittant le laboratoire, la fin du jeu doit être refermée comme le fait le jeu.</summary>
        private static void LeaveEndgame(Vector3 p)
        {
            if (!LocalPlayer.IsInEndgame) return;
            var loader = GameObject.FindWithTag("EndgameLoader");
            if (loader == null) return;
            Vector3 rel = p - loader.transform.position;
            if (Vector3.Dot(loader.transform.forward, rel) > 0f && rel.magnitude < 400f) return;
            var trig = loader.GetComponent<SceneLoadTrigger>();
            if (trig != null) trig.ForceUnload();
            TheForest.Tools.EventRegistry.Player.Publish(TheForest.Tools.TfEvent.ExitOverlookArea, null);
            TheForest.Tools.EventRegistry.Player.Publish(TheForest.Tools.TfEvent.ExitEndgame, null);
        }

        private static int _mask;

        public static int GroundMask
        {
            get
            {
                if (_mask == 0) _mask = LayerMask.GetMask("Terrain", "Prop", "ReflectBig", "Cave", "Default", "Blocker", "structure", "PickUp");
                return _mask;
            }
        }

        private static void Place(Vector3 p)
        {
            LocalPlayer.Rigidbody.velocity = Vector3.zero;
            LocalPlayer.FpCharacter.allowFallDamage = false;
            LocalPlayer.FpCharacter.jumpingTimer = 0f;
            LocalPlayer.Transform.position = p;
            LocalPlayer.Rigidbody.position = p;
            var loader = GameObject.FindWithTag("EndgameLoader");
            if (loader != null)
            {
                var trig = loader.GetComponent<SceneLoadTrigger>();
                if (trig != null)
                {
                    Vector3 rel = p - trig.transform.position;
                    if (Vector3.Dot(trig.transform.forward, rel) > 0f && rel.magnitude < 150f) trig._onCrossingForwards.Invoke();
                }
            }
        }

        public static void SetCave(bool cave, Vector3 p)
        {
            if (cave && !LocalPlayer.IsInCaves) LocalPlayer.GameObject.SendMessage("InACave");
            else if (!cave && LocalPlayer.IsInCaves) LocalPlayer.GameObject.SendMessage("NotInACave");
            if (!cave) LocalPlayer.Stats.IgnoreCollisionWithTerrain(InSinkhole(p, 250f) && Game.GroundY(p) - p.y > 2f);
        }

        /// <summary>Après un passage à travers les murs : remet le bon état (grotte ou surface).</summary>
        public static void FixCave()
        {
            Vector3 p = LocalPlayer.Transform.position;
            SetCave(IsCave(p), p);
        }

        public static bool GoBack()
        {
            if (Back.Count == 0) return false;
            Vector3 p = Back[Back.Count - 1];
            Back.RemoveAt(Back.Count - 1);
            To(p, L.S("Retour en arrière", "Back"), IsCave(p), false);
            return true;
        }

        // --- repères personnels --------------------------------------------------------------
        internal sealed class Mark
        {
            public string Name;
            public Vector3 Pos;
        }

        public static readonly List<Mark> Marks = new List<Mark>();

        public static void LoadMarks()
        {
            Marks.Clear();
            foreach (var k in Store.KeysWith("mark."))
            {
                var p = Store.Get(k, "").Split('|');
                float x, y, z;
                if (p.Length != 4 || !P(p[0], out x) || !P(p[1], out y) || !P(p[2], out z)) continue;
                Marks.Add(new Mark { Name = p[3], Pos = new Vector3(x, y, z) });
            }
        }

        private static bool P(string s, out float f) { return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f); }

        public static void SaveMarks()
        {
            foreach (var k in Store.KeysWith("mark.")) Store.Drop(k);
            for (int i = 0; i < Marks.Count; i++)
            {
                var m = Marks[i];
                Store.Put("mark." + i.ToString("00"), m.Pos.x.ToString("R", CultureInfo.InvariantCulture) + "|" + m.Pos.y.ToString("R", CultureInfo.InvariantCulture)
                    + "|" + m.Pos.z.ToString("R", CultureInfo.InvariantCulture) + "|" + m.Name.Replace('|', '/'));
            }
        }

        public static Mark AddMark(Vector3 p, string name)
        {
            if (string.IsNullOrEmpty(name)) name = L.S("Repère ", "Mark ") + (Marks.Count + 1);
            var m = new Mark { Name = name, Pos = p };
            Marks.Add(m);
            SaveMarks();
            return m;
        }
    }
}

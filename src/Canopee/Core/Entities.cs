using System;
using System.Collections.Generic;
using Bolt;
using TheForest.Utils;
using UnityEngine;
using Scene = TheForest.Utils.Scene;

namespace Canopee.Core
{
    internal enum Beast
    {
        Cannibal, Skinny, Pale, Leader, Painted, Skinned, Fireman, Armsy, Virginia, Cowman, Baby, Girl, Worm,
        Deer, Rabbit, Boar, Raccoon, Squirrel, Turtle, Tortoise, Lizard, Crocodile, Goose, Bird, Fish, Shark, Animal
    }

    /// <summary>Ennemis, animaux et joueurs présents, relus plusieurs fois par seconde.</summary>
    internal static class Entities
    {
        internal sealed class Enemy
        {
            public GameObject Go;
            public Transform Tr;
            public EnemyHealth Health;
            public mutantAI Ai;
            public Animator Anim;
            public Beast Kind;
            public int MaxSeen;
            public float Height = 4.4f;
            public Renderer[] Renderers;

            public bool Alive { get { return Go != null && Go.activeInHierarchy && (Health == null || Health.Health > 0); } }

            public Vector3 Pos { get { return Tr.position; } }
        }

        internal sealed class Animal
        {
            public GameObject Go;
            public Transform Tr;
            public Beast Kind;
            public Animator Anim;
            public Renderer[] Renderers;
        }

        internal sealed class Mate
        {
            public GameObject Go;
            public Transform Tr;
            public string Name;
            public BoltEntity Entity;
        }

        public static readonly List<Enemy> Enemies = new List<Enemy>();
        public static readonly List<Animal> Animals = new List<Animal>();
        public static readonly List<Mate> Mates = new List<Mate>();

        private static readonly Dictionary<int, Enemy> Known = new Dictionary<int, Enemy>();
        private static readonly Dictionary<int, Animal> KnownAnimals = new Dictionary<int, Animal>();
        private static readonly HashSet<int> Seen = new HashSet<int>();
        private static float _nextEnemies, _nextAnimals, _nextMates;

        public static void Clear()
        {
            Enemies.Clear();
            Animals.Clear();
            Mates.Clear();
            Known.Clear();
            KnownAnimals.Clear();
        }

        public static void Refresh()
        {
            if (!Game.InWorld) return;
            float t = Time.unscaledTime;
            if (t >= _nextEnemies) { _nextEnemies = t + 0.25f; ReadEnemies(); }
            if (t >= _nextAnimals) { _nextAnimals = t + 0.6f; ReadAnimals(); }
            if (t >= _nextMates) { _nextMates = t + 0.8f; ReadMates(); }
        }

        public static void Force() { _nextEnemies = _nextAnimals = _nextMates = 0f; Refresh(); }

        // --- ennemis -------------------------------------------------------------------------
        private static void ReadEnemies()
        {
            Enemies.Clear();
            Seen.Clear();
            var mc = Scene.MutantControler;
            if (mc != null)
            {
                Take(mc.activeCannibals);
                Take(mc.activeInstantSpawnedCannibals);
                Take(mc.activeBabies);
                Take(mc.activeCaveCannibals);
                Take(mc.activeWorldCannibals);
                if (BoltNetwork.isClient) Take(mc.activeNetCannibals);
                Take(mc.activeWorms);
            }
            if (Scene.SceneTracker != null && Scene.SceneTracker.EndgameBoss != null) One(Scene.SceneTracker.EndgameBoss);
            if (Known.Count > 400) Known.Clear();
        }

        private static void Take(List<GameObject> l)
        {
            if (l == null) return;
            for (int i = 0; i < l.Count; i++) One(l[i]);
        }

        private static void One(GameObject go)
        {
            if (go == null || !go.activeInHierarchy) return;
            int id = go.GetInstanceID();
            if (!Seen.Add(id)) return;
            Enemy e;
            if (!Known.TryGetValue(id, out e) || e.Go == null)
            {
                e = new Enemy { Go = go, Tr = go.transform };
                e.Health = go.GetComponentInChildren<EnemyHealth>();
                e.Ai = go.GetComponentInChildren<mutantAI>();
                e.Anim = e.Health != null ? e.Health.GetComponent<Animator>() : go.GetComponentInChildren<Animator>();
                Known[id] = e;
            }
            e.Kind = Classify(e);
            e.Height = e.Kind == Beast.Armsy || e.Kind == Beast.Virginia || e.Kind == Beast.Cowman ? 6.2f : e.Kind == Beast.Baby ? 1.6f : e.Kind == Beast.Worm ? 1.2f : 4.6f;
            if (e.Health != null && e.Health.Health > e.MaxSeen) e.MaxSeen = e.Health.Health;
            if (e.Alive) Enemies.Add(e);
        }

        private static Beast Classify(Enemy e)
        {
            var a = e.Ai;
            if (a == null) return e.Go.name.IndexOf("worm", StringComparison.OrdinalIgnoreCase) >= 0 ? Beast.Worm : Beast.Cannibal;
            if (a.creepy_boss) return Beast.Girl;
            if (a.creepy_baby) return Beast.Baby;
            if (a.creepy_fat) return Beast.Cowman;
            if (a.creepy_male) return Beast.Armsy;
            if (a.creepy) return Beast.Virginia;
            if (a.fireman) return Beast.Fireman;
            if (a.skinned) return Beast.Skinned;
            if (a.painted) return Beast.Painted;
            if (a.leader) return Beast.Leader;
            if (a.pale) return Beast.Pale;
            if (a.maleSkinny || a.femaleSkinny) return Beast.Skinny;
            return Beast.Cannibal;
        }

        /// <summary>Compteur d'ennemis vivants dans un rayon.</summary>
        public static int EnemiesWithin(float r)
        {
            int n = 0;
            for (int i = 0; i < Enemies.Count; i++)
                if (Enemies[i].Alive && (Enemies[i].Pos - Game.Pos).sqrMagnitude < r * r) n++;
            return n;
        }

        public static Enemy Nearest()
        {
            Enemy best = null;
            float d = float.MaxValue;
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (!Enemies[i].Alive) continue;
                float q = (Enemies[i].Pos - Game.Pos).sqrMagnitude;
                if (q < d) { d = q; best = Enemies[i]; }
            }
            return best;
        }

        // --- animaux -------------------------------------------------------------------------
        private static void ReadAnimals()
        {
            Animals.Clear();
            Seen.Clear();
            var st = Scene.SceneTracker;
            if (st == null) return;
            Fauna(st.allDeer, Beast.Deer);
            Fauna(st.allRabbits, Beast.Rabbit);
            Fauna(st.allBoar, Beast.Boar);
            Fauna(st.allRaccoons, Beast.Raccoon);
            Fauna(st.allSquirrel, Beast.Squirrel);
            for (int i = 0; i < st.allAnimals.Count; i++)
            {
                var go = st.allAnimals[i];
                if (go != null) AddAnimal(go, Guess(go.name));
            }
        }

        private static void Fauna(List<GameObject> l, Beast k)
        {
            for (int i = 0; i < l.Count; i++) AddAnimal(l[i], k);
        }

        private static void AddAnimal(GameObject go, Beast k)
        {
            if (go == null || !go.activeInHierarchy) return;
            int id = go.GetInstanceID();
            if (!Seen.Add(id)) return;
            Animal a;
            if (!KnownAnimals.TryGetValue(id, out a) || a.Go == null)
            {
                if (KnownAnimals.Count > 500) KnownAnimals.Clear();
                a = new Animal { Go = go, Tr = go.transform, Kind = k, Anim = go.GetComponentInChildren<Animator>() };
                KnownAnimals[id] = a;
            }
            Animals.Add(a);
        }

        public static Beast Guess(string n)
        {
            n = n.ToLowerInvariant();
            if (n.Contains("deer")) return Beast.Deer;
            if (n.Contains("rabbit")) return Beast.Rabbit;
            if (n.Contains("boar")) return Beast.Boar;
            if (n.Contains("raccoon")) return Beast.Raccoon;
            if (n.Contains("squirrel")) return Beast.Squirrel;
            if (n.Contains("tortoise")) return Beast.Tortoise;
            if (n.Contains("turtle")) return Beast.Turtle;
            if (n.Contains("lizard")) return Beast.Lizard;
            if (n.Contains("croc")) return Beast.Crocodile;
            if (n.Contains("goose")) return Beast.Goose;
            if (n.Contains("shark")) return Beast.Shark;
            return Beast.Animal;
        }

        // --- compagnons ----------------------------------------------------------------------
        private static void ReadMates()
        {
            Mates.Clear();
            if (!BoltNetwork.isRunning || Scene.SceneTracker == null) return;
            var l = Scene.SceneTracker.allPlayers;
            for (int i = 0; i < l.Count; i++)
            {
                var go = l[i];
                if (go == null || go == LocalPlayer.GameObject) continue;
                var be = go.GetComponentInParent<BoltEntity>() ?? go.GetComponent<BoltEntity>();
                string name = null;
                try
                {
                    if (be != null && be.IsAttached()) name = be.GetState<IPlayerState>().name;
                }
                catch (Exception) { }
                if (string.IsNullOrEmpty(name)) name = L.S("Joueur ", "Player ") + (Mates.Count + 2);
                Mates.Add(new Mate { Go = go, Tr = go.transform, Name = name, Entity = be });
            }
        }

        // --- noms ----------------------------------------------------------------------------
        public static string NameOf(Beast b)
        {
            switch (b)
            {
                case Beast.Cannibal: return L.S("Cannibale", "Cannibal");
                case Beast.Skinny: return L.S("Décharné", "Starving");
                case Beast.Pale: return L.S("Pâle", "Pale");
                case Beast.Leader: return L.S("Chef", "Leader");
                case Beast.Painted: return L.S("Peint", "Painted");
                case Beast.Skinned: return L.S("Écorché", "Skin mask");
                case Beast.Fireman: return L.S("Pyromane", "Fire thrower");
                case Beast.Armsy: return "Armsy";
                case Beast.Virginia: return "Virginia";
                case Beast.Cowman: return "Cowman";
                case Beast.Baby: return L.S("Bébé mutant", "Mutant baby");
                case Beast.Girl: return L.S("La fille", "The girl");
                case Beast.Worm: return L.S("Ver", "Worm");
                case Beast.Deer: return L.S("Cerf", "Deer");
                case Beast.Rabbit: return L.S("Lapin", "Rabbit");
                case Beast.Boar: return L.S("Sanglier", "Boar");
                case Beast.Raccoon: return L.S("Raton laveur", "Raccoon");
                case Beast.Squirrel: return L.S("Écureuil", "Squirrel");
                case Beast.Turtle: return L.S("Tortue de mer", "Sea turtle");
                case Beast.Tortoise: return L.S("Tortue", "Tortoise");
                case Beast.Lizard: return L.S("Lézard", "Lizard");
                case Beast.Crocodile: return L.S("Crocodile", "Crocodile");
                case Beast.Goose: return L.S("Oie", "Goose");
                case Beast.Bird: return L.S("Oiseau", "Bird");
                case Beast.Fish: return L.S("Poisson", "Fish");
                case Beast.Shark: return L.S("Requin", "Shark");
            }
            return L.S("Animal", "Animal");
        }
    }
}

using System;
using System.Collections.Generic;
using Canopee.Core;
using UnityEngine;

namespace Canopee
{
    /// <summary>Déclare tous les mods, page par page.</summary>
    internal static partial class Definitions
    {
        public static void Register()
        {
            Step("survie", Survie);
            Step("mouvement", Mouvement);
            Step("combat", Combat);
            Step("objets", Objets);
            Step("chantier", Chantier);
            Step("nature", Nature);
            Step("ennemis", Ennemis);
            Step("faune", Faune);
            Step("vision", Vision);
            Step("groupe", Groupe);
            Step("histoire", Histoire);
            Step("fantaisie", Fantaisie);
            Step("reglages", Reglages);
        }

        private static void Step(string name, Action a)
        {
            try { a(); }
            catch (Exception e) { Log.Error("définition de " + name, e); }
        }

        // --- petits outils partagés ----------------------------------------------------------
        private static readonly Dictionary<string, float> NextRun = new Dictionary<string, float>();

        /// <summary>N'exécute l'action qu'une fois par intervalle (temps réel).</summary>
        private static Action Every(string key, float seconds, Action a)
        {
            return () =>
            {
                float t;
                NextRun.TryGetValue(key, out t);
                if (Time.unscaledTime < t) return;
                NextRun[key] = Time.unscaledTime + seconds;
                a();
            };
        }

        public static float Dist(Vector3 a) { return Vector3.Distance(a, Game.Pos); }
    }
}

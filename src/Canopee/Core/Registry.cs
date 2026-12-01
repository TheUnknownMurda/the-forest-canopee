using System.Collections.Generic;
using HarmonyLib;

namespace Canopee.Core
{
    /// <summary>
    /// Feux, abris et poissons, notés à leur création : chercher dans toute la scène à chaque fois
    /// figerait l'image un instant.
    /// </summary>
    internal static class Registry
    {
        private static readonly List<Fire2> _fires = new List<Fire2>();
        private static readonly List<ShelterTrigger> _shelters = new List<ShelterTrigger>();
        private static readonly List<Fish> _fish = new List<Fish>();

        public static List<Fire2> Fires { get { _fires.RemoveAll(f => f == null); return _fires; } }

        public static List<ShelterTrigger> Shelters { get { _shelters.RemoveAll(s => s == null); return _shelters; } }

        public static List<Fish> Fishes { get { _fish.RemoveAll(f => f == null); return _fish; } }

        [HarmonyPatch(typeof(Fire2), "Awake")]
        private static class FirePatch { private static void Postfix(Fire2 __instance) { _fires.Add(__instance); } }

        [HarmonyPatch(typeof(ShelterTrigger), "Awake")]
        private static class ShelterPatch { private static void Postfix(ShelterTrigger __instance) { _shelters.Add(__instance); } }

        [HarmonyPatch(typeof(Fish), "Start")]
        private static class FishPatch { private static void Postfix(Fish __instance) { if (!_fish.Contains(__instance)) _fish.Add(__instance); } }
    }
}

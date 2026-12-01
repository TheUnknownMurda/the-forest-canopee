using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using TheForest.Buildings.Creation;
using TheForest.Buildings.World;
using TheForest.Items.Craft;
using TheForest.Utils;
using UnityEngine;
using Object = UnityEngine.Object;
using Scene = TheForest.Utils.Scene;

namespace Canopee
{
    internal static partial class Definitions
    {
        private static Mod _creative, _instant, _anywhere, _strong, _placeDist;

        private static readonly FieldInfo Present = AccessTools.Field(typeof(Craft_Structure), "_presentIngredients");
        private static readonly MethodInfo CheckNeeded = AccessTools.Method(typeof(Craft_Structure), "CheckNeeded");
        private static readonly FieldInfo StartLocal = AccessTools.Field(typeof(KeepAboveTerrain), "startLocalPosition");

        private static void Chantier()
        {
            Mods.On(Page.Chantier, "Construire", "Build");
            _creative = Mods.Toggle("creative", "infini", "Matériaux gratuits", "Free materials",
                "Maintiens Construire : les plans se remplissent sans rien coûter.", "Hold Build: blueprints fill up at no cost.")
                .Star().Tick(() => Cheats.Creative = true).Exit(() => Cheats.Creative = GameSetup.IsCreativeGame);
            _instant = Mods.Toggle("instabuild", "eclair", "Construction instantanée", "Instant building",
                "Un plan posé est aussitôt bâti.", "A placed blueprint is built at once.").Host();
            _anywhere = Mods.Toggle("anywhere", "drapeau", "Poser n'importe où", "Place anywhere",
                "Ignore les obstacles, les pentes et les zones interdites.", "Ignores obstacles, slopes and forbidden zones.");
            _placeDist = Mods.Toggle("placedist", "viseur", "Portée de placement", "Placement reach",
                "Pose les plans plus loin devant toi.", "Place blueprints further ahead.")
                .Slide(0.5f, 6f, 2f, 0.1f, "×{0:0.0}").Tick(PlaceDistance).Exit(PlaceRestore);

            Mods.On(Page.Chantier, "Plans", "Blueprints");
            Mods.Act("finishall", "coche", "Terminer tous les plans", "Finish every blueprint",
                "Bâtit d'un coup tout ce qui est en attente.", "Builds everything that is pending.", () =>
                {
                    var all = Object.FindObjectsOfType<Craft_Structure>();
                    int n = 0;
                    foreach (var c in all) if (c != null && c.IsInitialized && Fill(c)) n++;
                    Toast.Info(L.S("Chantier", "Building"), n + L.S(" plans bâtis", " blueprints built"), "maison");
                }).Host();
            Mods.Act("cancelall", "corbeille", "Annuler tous les plans", "Cancel every blueprint",
                "Retire les plans non bâtis et rend leurs matériaux.", "Removes unbuilt blueprints and returns their materials.", () =>
                {
                    int n = 0;
                    foreach (var c in Object.FindObjectsOfType<Craft_Structure>()) { c.CancelBlueprint(); n++; }
                    Toast.Info(L.S("Plans annulés", "Blueprints cancelled"), n.ToString(), "corbeille");
                }).Host().Confirm("Tous les plans posés mais non bâtis seront annulés.", "Every placed but unbuilt blueprint will be cancelled.");

            Mods.On(Page.Chantier, "Structures", "Structures");
            _strong = Mods.Toggle("strong", "bouclier", "Structures indestructibles", "Unbreakable structures",
                "Ennemis, bombes et haches n'abîment plus rien.", "Enemies, bombs and axes damage nothing.")
                .Host().Tick(() => SetNoDestruction(true)).Exit(() => SetNoDestruction(false));
            Mods.Act("repairall", "marteau", "Tout réparer", "Repair everything",
                "Remet à neuf chaque structure abîmée.", "Restores every damaged structure.", () =>
                {
                    int n = 0;
                    foreach (var b in Object.FindObjectsOfType<BuildingHealth>())
                        if (b.Hp < b._maxHP) { b.Repair(); n++; }
                    Toast.Info(L.S("Réparations", "Repairs"), n + L.S(" structures", " structures"), "marteau");
                }).Host();
            Mods.Act("collapse", "bombe", "Écrouler ce que je vise", "Collapse what I aim at",
                "La structure s'effondre et laisse ses matériaux.", "The structure falls apart and leaves its materials.", () =>
                {
                    RaycastHit hit;
                    var b = Aimed(out hit);
                    if (b == null) { NoTarget(); return; }
                    b.Collapse(hit.point);
                }).Host();
            Mods.Act("erase", "corbeille", "Effacer ce que je vise", "Erase what I aim at",
                "La structure disparaît sans rien laisser.", "The structure vanishes without a trace.", () =>
                {
                    RaycastHit hit;
                    var b = Aimed(out hit);
                    if (b == null) { NoTarget(); return; }
                    var go = b._destroyTarget != null ? b._destroyTarget : b.gameObject;
                    if (BoltNetwork.isRunning && go.GetComponent<BoltEntity>() != null) BoltNetwork.Destroy(go);
                    else Object.Destroy(go);
                }).Host();

            Mods.On(Page.Chantier, "Feux, jardins et réserves", "Fires, gardens and storage");
            Mods.Toggle("fires", "feu", "Feux éternels", "Endless fires",
                "Les feux allumés ne s'éteignent plus, même sous la pluie.", "Lit fires never go out, even in rain.")
                .Host().Tick(Every("fires", 2f, () => Fires(true))).Exit(() => Fires(false));
            Mods.Act("lightall", "flamme", "Allumer tous les feux", "Light every fire",
                "Feux de camp, foyers, braseros et bûchers.", "Campfires, hearths, braziers and bonfires.", () =>
                {
                    int n = 0;
                    foreach (var f in Registry.Fires) { if (f.gameObject.activeInHierarchy && !f.CurrentLit) { f.Action_LightFire(); n++; } }
                    Toast.Info(L.S("Feux allumés", "Fires lit"), n.ToString(), "flamme");
                }).Host();
            Mods.Act("growall", "pousse", "Jardins mûrs", "Ripe gardens",
                "Fait pousser d'un coup tout ce qui est planté.", "Grows everything planted at once.", () =>
                {
                    int n = 0;
                    var planted = AccessTools.Field(typeof(GardenDirtPile), "_plantedTime");
                    foreach (var g in Object.FindObjectsOfType<GardenDirtPile>())
                    {
                        planted.SetValue(g, Scene.Clock.ElapsedGameTime - g._growthDuration * 4f);
                        g.Growth();
                        n++;
                    }
                    Toast.Info(L.S("Jardins", "Gardens"), n + L.S(" plants mûrs", " ripe plants"), "pousse");
                }).Host();
            Mods.Act("plantall", "feuille", "Planter partout", "Plant everything",
                "Remplit chaque emplacement libre des jardins.", "Fills every free garden slot.", () =>
                {
                    int n = 0;
                    foreach (var g in Object.FindObjectsOfType<Garden>())
                    {
                        g.Test = true;
                        for (int j = 0; j < g.GrowSpots.Length; j++) g.PlantSeed();
                        g.Test = false;
                        n++;
                    }
                    Toast.Info(L.S("Jardins plantés", "Gardens planted"), n.ToString(), "feuille");
                }).Host();
            Mods.Act("water", "goutte", "Remplir les collecteurs", "Fill water collectors",
                "Collecteurs d'eau de pluie pleins.", "Rain collectors filled.", () =>
                {
                    int n = 0;
                    foreach (var r in Object.FindObjectsOfType<RainCollector>()) { r._source.AddWater(100f); n++; }
                    Toast.Info(L.S("Collecteurs remplis", "Collectors filled"), n.ToString(), "goutte");
                }).Host();
            Mods.Act("holders", "caisse", "Remplir les réserves", "Fill the storage",
                "Râteliers à bâtons, pierres, os, flèches et collations.", "Stick, rock, bone, arrow and snack holders.", () =>
                {
                    int n = 0;
                    foreach (var h in Object.FindObjectsOfType<ItemHolder>())
                    {
                        if (h.ItemsRender == null || h.Items >= h.ItemsRender.Length) continue;
                        h.Items = h.ItemsRender.Length;
                        for (int i = 0; i < h.ItemsRender.Length; i++) if (h.ItemsRender[i] != null) h.ItemsRender[i].SetActive(true);
                        n++;
                    }
                    Toast.Info(L.S("Réserves pleines", "Storage filled"), n.ToString(), "caisse");
                }).Host();
        }

        // --- construction --------------------------------------------------------------------
        public static bool Fill(Craft_Structure c)
        {
            var present = Present.GetValue(c) as ReceipeIngredient[];
            if (present == null) return false;
            for (int i = 0; i < c._requiredIngredients.Count && i < present.Length; i++)
            {
                present[i]._amount = c._requiredIngredients[i]._amount;
                c._requiredIngredients[i].SetBuilt(present[i]._amount);
            }
            if (BoltNetwork.isServer) c.UpdateNetworkIngredients();
            CheckNeeded.Invoke(c, null);
            return true;
        }

        [HarmonyPatch(typeof(Craft_Structure), "Initialize")]
        private static class CraftPatch
        {
            private static void Postfix(Craft_Structure __instance)
            {
                if (_instant == null || !_instant.Active || __instance.WasLoaded || LevelSerializer.IsDeserializing) return;
                Host.I.StartCoroutine(FillSoon(__instance));
            }

            private static IEnumerator FillSoon(Craft_Structure c)
            {
                yield return null;
                yield return null;
                if (c != null && c.IsInitialized && _instant.Active) Fill(c);
            }
        }

        [HarmonyPatch(typeof(KeepAboveTerrain), "Clear", MethodType.Getter)]
        private static class ClearPatch
        {
            private static void Postfix(ref bool __result) { if (_anywhere != null && _anywhere.Active) __result = true; }
        }

        private static readonly Dictionary<KeepAboveTerrain, Vector3> PlaceOrig = new Dictionary<KeepAboveTerrain, Vector3>();

        private static void PlaceDistance()
        {
            var list = LocalPlayer.Create.BuildingPlacerCloseMedFar;
            if (list == null) return;
            foreach (var k in list)
            {
                if (k == null) continue;
                Vector3 o;
                if (!PlaceOrig.TryGetValue(k, out o))
                {
                    o = (Vector3)StartLocal.GetValue(k);
                    if (o == Vector3.zero) continue;
                    PlaceOrig[k] = o;
                }
                StartLocal.SetValue(k, new Vector3(o.x, o.y, o.z * _placeDist.Val));
            }
        }

        private static void PlaceRestore()
        {
            foreach (var kv in PlaceOrig) if (kv.Key != null) StartLocal.SetValue(kv.Key, kv.Value);
            PlaceOrig.Clear();
        }

        // --- structures ----------------------------------------------------------------------
        private static readonly MethodInfo SetNoDestr = AccessTools.PropertySetter(typeof(PlayerPreferences), "NoDestructionLocal");
        private static bool? _noDestrOrig;

        private static void SetNoDestruction(bool on)
        {
            if (on)
            {
                if (!_noDestrOrig.HasValue) _noDestrOrig = PlayerPreferences.NoDestructionLocal;
                if (!PlayerPreferences.NoDestructionLocal) SetNoDestr.Invoke(null, new object[] { true });
            }
            else if (_noDestrOrig.HasValue)
            {
                SetNoDestr.Invoke(null, new object[] { _noDestrOrig.Value });
                _noDestrOrig = null;
            }
        }

        [HarmonyPatch(typeof(BuildingHealth), "DamageOnly")]
        private static class DamagePatch
        {
            private static bool Prefix() { return _strong == null || !_strong.Active; }
        }

        [HarmonyPatch(typeof(FoundationHealth), "LocalizedTierHit")]
        private static class TierPatch
        {
            private static bool Prefix() { return _strong == null || !_strong.Active; }
        }

        private static BuildingHealth Aimed(out RaycastHit hit)
        {
            if (!Game.Aim(out hit, 120f)) return null;
            return hit.collider.GetComponentInParent<BuildingHealth>();
        }

        private static void NoTarget()
        {
            Toast.Show(L.S("Aucune structure visée", "No structure aimed at"), "", ToastKind.Warn, "viseur");
        }

        // --- feux ----------------------------------------------------------------------------
        private static readonly Dictionary<Fire2, Vector2> Drains = new Dictionary<Fire2, Vector2>();

        private static void Fires(bool on)
        {
            if (on)
            {
                foreach (var f in Registry.Fires)
                {
                    if (!Drains.ContainsKey(f)) Drains[f] = new Vector2(f.DrainRate, f.DrainRateRaining);
                    f.DrainRate = 0f;
                    f.DrainRateRaining = 0f;
                }
                return;
            }
            foreach (var kv in Drains)
                if (kv.Key != null) { kv.Key.DrainRate = kv.Value.x; kv.Key.DrainRateRaining = kv.Value.y; }
            Drains.Clear();
        }
    }
}

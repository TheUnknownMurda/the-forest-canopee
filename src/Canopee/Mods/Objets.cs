using System;
using System.Collections.Generic;
using System.Reflection;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using TheForest.Items;
using TheForest.Items.Inventory;
using TheForest.Items.World;
using TheForest.Player.Clothing;
using TheForest.Utils;
using TheForest.Utils.Settings;
using TheForest.Buildings.World;
using UnityEngine;

namespace Canopee
{
    internal static partial class Definitions
    {
        private static Mod _bag, _magnet, _lootR, _grab;

        private static void Objets()
        {
            Mods.On(Page.Objets, "Sac", "Bag");
            Mods.Toggle("itemhack", "infini", "Tout posséder", "Own everything",
                "Le jeu te croit propriétaire de chaque objet, en quantité illimitée.", "The game believes you own every item, in unlimited amounts.")
                .Enter(() => LocalPlayer.Inventory.ItemFilter = new InventoryItemFilter_Unlimited())
                .Tick(() => { if (LocalPlayer.Inventory.ItemFilter == null) LocalPlayer.Inventory.ItemFilter = new InventoryItemFilter_Unlimited(); })
                .Exit(() => LocalPlayer.Inventory.ItemFilter = null);
            _bag = Mods.Toggle("bag", "sac", "Grand sac", "Big bag",
                "Place en plus pour chaque objet.", "Extra room for every item.")
                .Slide(10f, 5000f, 200f, 10f, "+{0:0}").Tick(Every("bag", 1.5f, () => BagBonus(true))).Exit(() => BagBonus(false));
            Mods.Toggle("logs", "buche", "Bûches infinies", "Infinite logs",
                "Porte deux bûches sans jamais les épuiser.", "Carry two logs that never run out.")
                .Enter(() =>
                {
                    LocalPlayer.Inventory.Logs._infiniteLogHack = true;
                    int id = LocalPlayer.Inventory.Logs._logItemId;
                    if (!LocalPlayer.Inventory.Logs.HasLogs) { LocalPlayer.Inventory.AddItem(id); LocalPlayer.Inventory.AddItem(id); }
                })
                .Tick(() => LocalPlayer.Inventory.Logs._infiniteLogHack = true)
                .Exit(() =>
                {
                    LocalPlayer.Inventory.Logs._infiniteLogHack = false;
                    while (LocalPlayer.Inventory.Logs.HasLogs) LocalPlayer.Inventory.Logs.RemoveLog(true);
                });
            Mods.Toggle("nodecay", "viande", "La viande ne pourrit pas", "Meat never spoils",
                "Viande et poisson restent frais dans le sac.", "Meat and fish stay fresh in the bag.")
                .Tick(() => GameSettings.Survival.MeatDecayDurationRatio = 10000f).Exit(() => GameSettings.Survival.Refresh());
            Mods.Toggle("upgrades", "pinceau", "Améliorations sans limite", "Unlimited upgrades",
                "Ajoute autant de plumes, dents ou cailloux que tu veux à une arme.", "Add as many feathers, teeth or stones to a weapon as you like.")
                .Enter(() => Upgrades(true)).Exit(() => Upgrades(false));

            Mods.On(Page.Objets, "Ramassage", "Pick up");
            _grab = Mods.Toggle("grab", "poing", "Bras long", "Long arm",
                "Ramasse et utilise les choses de plus loin.", "Pick up and use things from further away.")
                .Slide(1f, 8f, 3f, 0.5f, "×{0:0.#}").Tick(Every("grab", 0.5f, () => SetGrab(_grab.Val))).Exit(() => SetGrab(1f));
            _magnet = Mods.Toggle("magnet", "aimant", "Aimant", "Magnet",
                "Ramasse tout seul les objets proches. Rayon en mètres.", "Picks up nearby items on its own. Radius in metres.")
                .Slide(2f, 30f, 6f, 1f, "{0:0} m").Tick(Every("magnet", 0.4f, () => { if (Game.Playing) Collect(_magnet.Val, 12, false); }));
            _lootR = Mods.Value("lootr", "radar", "Rayon de fouille", "Loot radius",
                "Pour les boutons juste en dessous.", "For the buttons just below.", 5f, 80f, 25f, 5f, "{0:0} m", null);
            Mods.Act("lootall", "aimant", "Tout ramasser", "Pick up everything",
                "Prend les objets au sol dans le rayon.", "Takes the items lying within the radius.", () =>
                {
                    int n = Collect(_lootR.Val, 400, true);
                    Toast.Info(L.S("Ramassage", "Pick up"), n + L.S(" objets", " items"), "aimant");
                });
            Mods.Act("suitcases", "caisse", "Ouvrir valises et caisses", "Open suitcases and crates",
                "Force tout ce qui est fermé dans le rayon.", "Forces open everything shut within the radius.", () =>
                {
                    int n = 0;
                    foreach (var c in Physics.OverlapSphere(Game.Pos, _lootR.Val, ~0, QueryTriggerInteraction.Collide))
                    {
                        if (c == null) continue;
                        if (c.CompareTag("suitCase") || c.CompareTag("metalProp")) { c.SendMessage("Hit", 500f, SendMessageOptions.DontRequireReceiver); n++; }
                        else if (c.CompareTag("BreakableWood") || c.GetComponent<BreakCrate>() != null) { c.SendMessage("Hit", 500, SendMessageOptions.DontRequireReceiver); n++; }
                    }
                    Toast.Info(L.S("Ouverture", "Opening"), n + L.S(" contenants", " containers"), "caisse");
                });

            Mods.On(Page.Objets, "Trousses", "Kits");
            Kit("kitstart", "camp", "Trousse du naufragé", "Castaway kit", "De quoi tenir les premiers jours.", "Enough for the first days.",
                new[] { "Axe Plane:1", "Lighter:1", "Stick:10", "Rock:5", "Leaf:60", "Cloth:12", "Rope:4", "Meds:5", "Soda:5", "ChocolateBar:8", "Compass:1", "Battery:4", "PlasticTorch:1", "Waterskin:1", "Pot:1", "Booze:4" });
            Kit("kitexplore", "boussole", "Trousse de l'explorateur", "Explorer kit", "Grottes, plongée et grands froids.", "Caves, diving and deep cold.",
                new[] { "Rebreather:1", "AirCanister:4", "PlasticTorch:1", "Battery:10", "Flare:10", "FlareGun:1", "FlareGunAmmo:12", "MapFull:1", "CaveMap:1", "Compass:1", "Rope:4", "Meds:5", "Warmsuit:1", "Axe Climbing:1", "WalkyTalky:1", "SnowShoes:1", "Pedometer:1" });
            Kit("kitwar", "epee", "Trousse du guerrier", "Warrior kit", "Les meilleures armes et de quoi les nourrir.", "The best weapons and what feeds them.",
                new[] { "Katana:1", "AxeModern:1", "Chainsaw:1", "Fuel:5", "Machete:1", "RecurveBow:1", "BowCross:1", "CrossbowAmmo:10", "FlintLock:1", "flintlockAmmo:40", "Quiver :1", "Arrows:30", "SpearBag:1", "SpearUpgraded:1", "dynamite:5", "BombTimed:5", "HeadBomb:1", "Molotov:9", "Hairspray:1", "BoneArmor:10", "CreepySkin:10", "Meds:5" });
            Kit("kitbuild", "marteau", "Trousse du bâtisseur", "Builder kit", "Matériaux à profusion.", "Plenty of materials.",
                new[] { "RockBag:1", "StickBag:1", "SmallRockBag:1", "Stick:10", "Rock:5", "Rope:4", "Cloth:50", "Leaf:2000", "bone:15", "Skull:4", "TreeSap:200", "TurtleShell:1", "RabbitSkin:10", "DeerSkin:10", "BoarSkin:10", "Feather:100", "Tooth:100", "Booze:7", "CBoard:5", "RepairTool:1", "MetalTinTray:1", "TapeSticky:10", "Coins:50", "Watch:4", "OrangePaint:3", "BluePaint:3" });
            Kit("kitfood", "viande", "Trousse du gourmet", "Gourmet kit", "À manger et à boire.", "Food and drink.",
                new[] { "Meds:5", "MedicineCrafted:5", "MedicineCraftedPlus:5", "Soda:10", "ChocolateBar:15", "SmallGenericMeat:3", "GenericMeat:4", "Lizard:3", "Cod:3", "Oyster:10", "BlueBerry:30", "BlackBerry:30", "Aloe:10", "Marigold:10", "ConeFlower:10", "Chicory:10", "EnergyMix:5", "EnergyMixPlus:5" });
            Mods.Act("giveall", "caisse", "Tous les objets", "Every item",
                "Remplit le sac de tout, sauf les objets d'histoire.", "Fills the bag with everything but story items.", () => GiveAll(false))
                .Confirm("Remplir ton sac de tous les objets du jeu, au maximum ?", "Fill your bag with every item in the game, to the maximum?");
            Mods.Act("givestory", "livre", "Objets d'histoire", "Story items",
                "Cassettes, cartes d'accès, dessins, artefacts…", "Tapes, keycards, drawings, artifacts…", () => GiveAll(true))
                .Confirm("Les objets d'histoire changent ta progression dans cette partie. Continuer ?", "Story items change your progress in this game. Continue?");
            Mods.Act("emptybag", "corbeille", "Vider le sac", "Empty the bag",
                "Retire tous les objets, sauf ceux d'histoire.", "Removes every item except story ones.", () =>
                {
                    int n = 0;
                    var inv = LocalPlayer.Inventory;
                    foreach (var it in ItemDatabase.Items)
                    {
                        if (it._maxAmount < 0 || it.MatchType(Item.Types.Story) || !inv.InventoryItemViewsCache.ContainsKey(it._id)) continue;
                        int c = inv.AmountOfNF(it._id, false);
                        if (c <= 0) continue;
                        inv.RemoveItem(it._id, c, true);
                        n++;
                    }
                    Toast.Info(L.S("Sac vidé", "Bag emptied"), n + L.S(" sortes d'objets", " kinds of items"), "corbeille");
                }).Confirm("Tout ce que tu portes sera perdu, sauf les objets d'histoire.", "Everything you carry will be lost, except story items.");

            Mods.On(Page.Objets, "Tenue", "Outfit");
            Mods.Act("outfit", "chemise", "Tenue au hasard", "Random outfit",
                "Pioche parmi tous les vêtements du jeu.", "Picks from every piece of clothing in the game.", () =>
                {
                    if (LocalPlayer.Clothing.AddClothingOutfit(ClothingItemDatabase.GetRandomOutfit(LocalPlayer.Stats.PlayerVariation == 0)))
                    {
                        LocalPlayer.Clothing.RefreshVisibleClothing();
                        LocalPlayer.Clothing.ToggleClothingInventoryViews();
                        LocalPlayer.Stats.CheckArmsStart();
                    }
                });
            Mods.Choice("face", "silhouette", "Visage", "Face",
                "Ton apparence, visible des autres en coop.", "Your looks, visible to others in co-op.",
                new[] { L.T("Visage 1", "Face 1"), L.T("Visage 2", "Face 2"), L.T("Visage 3", "Face 3"), L.T("Visage 4", "Face 4") }, 0, i =>
                {
                    LocalPlayer.Stats.PlayerVariation = i;
                    LocalPlayer.Clothing.RefreshVisibleClothing();
                    if (BoltNetwork.isRunning)
                    {
                        LocalPlayer.Entity.GetState<IPlayerState>().PlayerVariation = i;
                        LocalPlayer.Clothing.MpSync();
                    }
                }).Once();
        }

        private static void Kit(string id, string icon, string fr, string en, string dfr, string den, string[] content)
        {
            Mods.Act(id, icon, fr, en, dfr, den, () =>
            {
                int n = 0;
                foreach (var c in content)
                {
                    var p = c.Split(':');
                    var it = ItemDatabase.ItemByName(p[0]);
                    if (it == null || it._maxAmount < 0 || !LocalPlayer.Inventory.InventoryItemViewsCache.ContainsKey(it._id)) continue;
                    Give(it, int.Parse(p[1]));
                    n++;
                }
                Toast.Info(L.S("Trousse reçue", "Kit received"), n + L.S(" sortes d'objets", " kinds of items"), icon);
            });
        }

        // --- inventaire ----------------------------------------------------------------------
        public static bool Give(Item it, int amount)
        {
            try
            {
                LocalPlayer.Inventory.SkipNextAddItemWoosh = true;
                return LocalPlayer.Inventory.AddItemNF(it._id, amount, true);
            }
            catch (Exception e)
            {
                Log.Warn("objet " + it._name + " : " + e.Message);
                return false;
            }
        }

        private static void GiveAll(bool story)
        {
            int n = 0;
            foreach (var it in ItemDatabase.Items)
            {
                if (it._maxAmount < 0 || it.MatchType(Item.Types.Story) != story) continue;
                if (!LocalPlayer.Inventory.InventoryItemViewsCache.ContainsKey(it._id)) continue;
                if (Give(it, 100000)) n++;
            }
            Toast.Info(L.S("Objets reçus", "Items received"), n.ToString(), "caisse");
        }

        private static readonly FieldInfo PossessedField = AccessTools.Field(typeof(PlayerInventory), "_possessedItems");
        private static readonly Dictionary<int, int> BagOrig = new Dictionary<int, int>();

        private static void BagBonus(bool on)
        {
            var list = PossessedField.GetValue(LocalPlayer.Inventory) as List<InventoryItem>;
            if (list == null) return;
            int bonus = Mathf.RoundToInt(_bag.Val);
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                int o;
                if (on)
                {
                    if (it._maxAmount > 1000000) continue;
                    if (!BagOrig.TryGetValue(it._itemId, out o)) { o = it._maxAmountBonus; BagOrig[it._itemId] = o; }
                    it._maxAmountBonus = o + bonus;
                }
                else if (BagOrig.TryGetValue(it._itemId, out o)) it._maxAmountBonus = o;
            }
            if (!on) BagOrig.Clear();
        }

        [HarmonyPatch(typeof(PlayerInventory), "GetMaxAmountOf")]
        private static class MaxAmountPatch
        {
            private static void Postfix(PlayerInventory __instance, int itemId, ref int __result)
            {
                if (_bag == null || !_bag.Active || __result > 1000000) return;
                if (!BagOrig.ContainsKey(itemId)) __result += Mathf.RoundToInt(_bag.Val);
            }
        }

        // un objet qu'on reçoit pour la première fois doit profiter tout de suite du grand sac
        [HarmonyPatch(typeof(PlayerInventory), "AddItemNF")]
        private static class AddItemPatch
        {
            private static void Prefix(PlayerInventory __instance, int itemId)
            {
                if (_bag == null || !_bag.Active || BagOrig.ContainsKey(itemId)) return;
                var it = ItemDatabase.ItemById(itemId);
                if (it == null || it._maxAmount <= 0 || (__instance.Logs != null && itemId == __instance.Logs._logItemId)) return;
                __instance.AddMaxAmountBonus(itemId, 0);
                BagBonus(true);
            }
        }

        private static Dictionary<int, int> _upOrig;

        private static void Upgrades(bool on)
        {
            if (on)
            {
                if (_upOrig != null) return;
                _upOrig = new Dictionary<int, int>();
                foreach (var it in ItemDatabase.Items) { _upOrig[it._id] = it._maxUpgradesAmount; it._maxUpgradesAmount = 500; }
            }
            else if (_upOrig != null)
            {
                foreach (var it in ItemDatabase.Items) { int o; if (_upOrig.TryGetValue(it._id, out o)) it._maxUpgradesAmount = o; }
                _upOrig = null;
            }
        }

        // --- ramassage -----------------------------------------------------------------------
        private static Vector3 _grabScale;
        private static Transform _grabTr;

        private static void SetGrab(float v)
        {
            if (LocalPlayer.Grabber == null) return;
            var t = LocalPlayer.Grabber.transform;
            if (_grabTr != t) { _grabTr = t; _grabScale = t.localScale; }
            t.localScale = new Vector3(_grabScale.x * (1f + (v - 1f) * 0.35f), _grabScale.y * (1f + (v - 1f) * 0.35f), _grabScale.z * v);
        }

        private static readonly MethodInfo CollectMethod = AccessTools.Method(typeof(PickUp), "Collect");
        private static readonly Dictionary<int, float> Tried = new Dictionary<int, float>();

        private static int Collect(float radius, int max, bool all)
        {
            int n = 0;
            int mask = LayerMask.GetMask("PickUp");
            foreach (var c in Physics.OverlapSphere(Game.Pos, radius, mask, QueryTriggerInteraction.Collide))
            {
                if (n >= max) break;
                if (c == null || !c.enabled) continue;
                var p = c.GetComponent<PickUp>();
                if (p == null || p._useSkinAnimalRoutine || p._infinite || p.Used) continue;
                if (!ItemDatabase.IsItemidValid(p._itemId)) continue;
                var it = ItemDatabase.ItemById(p._itemId);
                if (it == null || it._maxAmount < 0 || it.MatchType(Item.Types.Story)) continue;
                // ce que tu as rangé chez toi reste chez toi
                if (p.GetComponentInParent<BuildingHealth>() != null) continue;
                int id = p.GetInstanceID();
                float t;
                if (!all && Tried.TryGetValue(id, out t) && Time.time < t) continue;
                if (!LocalPlayer.Inventory.HasRoomFor(p._itemId)) { Tried[id] = Time.time + 6f; continue; }
                Tried[id] = Time.time + 3f;
                CollectMethod.Invoke(p, null);
                n++;
            }
            if (Tried.Count > 500) Tried.Clear();
            return n;
        }
    }
}

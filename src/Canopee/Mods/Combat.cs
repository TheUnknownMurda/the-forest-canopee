using System;
using System.Reflection;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using TheForest.Items;
using TheForest.Items.Inventory;
using TheForest.Utils;
using UnityEngine;
using Object = UnityEngine.Object;
using Scene = TheForest.Utils.Scene;
using TfInput = TheForest.Utils.Input;

namespace Canopee
{
    internal static partial class Definitions
    {
        private static Mod _dmg, _oneHit, _reach, _swing, _thorns, _aura, _burnHit, _ammo, _noReload, _draw, _shotSpeed, _straight, _boomArrow, _fireArrow;
        private static Mod _boomSize, _oneChop, _throwBack, _chopR;

        private static readonly FieldInfo CurrentAttacker = AccessTools.Field(typeof(PlayerStats), "currentAttacker");
        private static readonly FieldInfo ChargeStart = AccessTools.Field(typeof(PlayerInventory), "_weaponChargeStartTime");

        private static void Combat()
        {
            Mods.On(Page.Combat, "Puissance", "Power");
            _oneHit = Mods.Toggle("onehit", "epee", "Un coup suffit", "One hit kills",
                "Chaque coup porté abat sa cible.", "Every hit kills its target.").Host().Star();
            _dmg = Mods.Toggle("dmg", "poing", "Dégâts infligés", "Damage dealt",
                "Multiplie les dégâts faits aux ennemis et aux animaux.", "Scales damage done to enemies and animals.")
                .Host().Slide(0f, 50f, 3f, 0.5f, "×{0:0.#}");
            _burnHit = Mods.Toggle("burnhit", "flamme", "Coups enflammés", "Burning blows",
                "Tes armes de mêlée mettent le feu aux ennemis.", "Your melee weapons set enemies on fire.").Host();
            _thorns = Mods.Toggle("thorns", "griffe", "Épines", "Thorns",
                "Qui te frappe encaisse ces dégâts.", "Whoever hits you takes this much damage.")
                .Host().Slide(5f, 500f, 60f, 5f, "{0:0}");
            _aura = Mods.Toggle("aura", "radar", "Aura tranchante", "Cutting aura",
                "Blesse sans arrêt les ennemis proches. Rayon en mètres.", "Keeps hurting nearby enemies. Radius in metres.")
                .Host().Slide(3f, 40f, 8f, 1f, "{0:0} m").Tick(Every("aura", 0.45f, () =>
                {
                    float r = _aura.Val;
                    for (int i = 0; i < Entities.Enemies.Count; i++)
                    {
                        var e = Entities.Enemies[i];
                        if (!e.Alive || e.Health == null || (e.Pos - Game.Pos).sqrMagnitude > r * r) continue;
                        e.Health.HitReal(45);
                    }
                }));

            Mods.On(Page.Combat, "Mêlée", "Melee");
            _swing = Mods.Toggle("swing", "vitesse", "Gestes rapides", "Fast hands",
                "Vitesse de tes animations : frapper, recharger, grimper, dépecer.", "Speed of your animations: hit, reload, climb, skin.")
                .Slide(0.5f, 5f, 1.8f, 0.1f, "×{0:0.0}")
                .Tick(() => LocalPlayer.Animator.speed = _swing.Val).Exit(() => LocalPlayer.Animator.speed = 1f);
            _reach = Mods.Toggle("reach", "geant", "Longue portée", "Long reach",
                "Touche de plus loin avec les armes de mêlée.", "Hit from further away with melee weapons.")
                .Slide(1f, 8f, 3f, 0.25f, "×{0:0.##}").Tick(() => SetReach(true)).Exit(() => SetReach(false));
            Mods.Toggle("noswingcost", "eclair", "Frapper sans fatigue", "Tireless blows",
                "Attaquer et bloquer ne coûtent plus d'endurance.", "Attacking and blocking cost no stamina.")
                .Tick(() =>
                {
                    var v = LocalPlayer.ScriptSetup.pmControl.FsmVariables;
                    v.GetFsmFloat("staminaDrain").Value = 0f;
                    v.GetFsmFloat("blockStaminaDrain").Value = 0f;
                });
            Mods.Toggle("block", "bouclier", "Blocage parfait", "Perfect block",
                "Bloquer arrête tous les dégâts.", "Blocking stops all damage.")
                .Tick(() => St.blockDamagePercent = 0f);
            Mods.Toggle("sharp", "epee", "Arme toujours propre", "Clean weapon",
                "Le sang ne colle pas à la lame.", "Blood does not stick to the blade.")
                .Tick(Every("sharp", 2f, () => LocalPlayer.Inventory.CleanWeapon()));

            Mods.On(Page.Combat, "Tir", "Shooting");
            _ammo = Mods.Toggle("ammo", "infini", "Munitions infinies", "Infinite ammo",
                "Flèches, balles, carreaux et fusées ne s'épuisent plus.", "Arrows, bullets, bolts and flares never run out.");
            _throwBack = Mods.Toggle("throwback", "retour", "Lancers infinis", "Infinite throws",
                "Lances, molotovs et dynamites lancés reviennent dans ta main.", "Thrown spears, molotovs and dynamite return to your hand.");
            _noReload = Mods.Toggle("noreload", "sablier", "Sans rechargement", "No reload",
                "Aucune attente entre deux tirs.", "No delay between shots.");
            _draw = Mods.Toggle("draw", "arc", "Arc toujours bandé", "Always drawn",
                "Chaque flèche part à pleine puissance.", "Every arrow leaves at full power.");
            _shotSpeed = Mods.Toggle("shotspeed", "vitesse", "Vitesse des tirs", "Shot speed",
                "Force des flèches, lances et projectiles.", "Force of arrows, spears and projectiles.")
                .Slide(0.5f, 6f, 2f, 0.1f, "×{0:0.0}");
            _straight = Mods.Toggle("straight", "cible", "Tir droit", "Straight shots",
                "Les flèches et lances ne retombent pas.", "Arrows and spears do not drop.");
            _boomArrow = Mods.Toggle("boomarrow", "bombe", "Flèches explosives", "Explosive arrows",
                "Tout projectile qui touche explose.", "Any projectile that lands explodes.").Host();
            _fireArrow = Mods.Toggle("firearrow", "flamme", "Flèches de feu", "Fire arrows",
                "Les ennemis touchés s'embrasent.", "Enemies that are hit catch fire.").Host();
            Mods.Toggle("aim", "viseur", "Visée assistée", "Aim assist",
                "Clic droit maintenu : le regard glisse vers l'ennemi le plus proche du centre.", "Hold right click: your view slides to the enemy nearest the centre.")
                .Slide(2f, 40f, 14f, 1f, "{0:0}°").Tick(AimAssist);

            Mods.On(Page.Combat, "Feu et explosifs", "Fire and explosives");
            _boomSize = Mods.Toggle("boomsize", "bombe", "Grosses explosions", "Bigger blasts",
                "Rayon et force de toutes les explosions.", "Radius and force of every explosion.")
                .Host().Slide(1f, 6f, 2f, 0.1f, "×{0:0.0}");
            Mods.Act("boomaim", "bombe", "Explosion où je vise", "Blast where I aim",
                "Jusqu'à 300 m. À mettre sur une touche.", "Up to 300 m. Best on a key.", () =>
                {
                    RaycastHit hit;
                    if (Game.Aim(out hit, 300f)) Blast(hit.point);
                }).Host();
            Mods.Act("fireaim", "feu", "Brasier où je vise", "Fire where I aim",
                "Un molotov éclate au point visé.", "A molotov bursts at the aimed point.", () =>
                {
                    RaycastHit hit;
                    if (Game.Aim(out hit, 200f)) FireAt(hit.point);
                }).Host();
            Mods.Toggle("hairspray", "flamme", "Lance-flammes infini", "Infinite flamethrower",
                "La laque ne se vide plus.", "The hairspray never runs out.")
                .Tick(() => St.hairSprayFuel.CurrentFuel = St.hairSprayFuel.MaxFuelCapacity);
            Mods.Toggle("chainsaw", "scie", "Tronçonneuse infinie", "Infinite chainsaw",
                "Le réservoir reste plein.", "The tank stays full.")
                .Tick(() => St.Fuel.CurrentFuel = St.Fuel.MaxFuelCapacity);

            Mods.On(Page.Combat, "Bûcheron", "Lumberjack");
            _oneChop = Mods.Toggle("onechop", "hache", "Arbre en un coup", "One-chop trees",
                "Le moindre coup de hache abat l'arbre.", "A single axe blow fells the tree.");
            _chopR = Mods.Value("chopr", "arbre", "Rayon d'abattage", "Felling radius",
                "Pour le bouton juste en dessous.", "For the button just below.", 5f, 120f, 25f, 5f, "{0:0} m", null);
            Mods.Act("chop", "arbre", "Abattre autour de moi", "Fell around me",
                "Les arbres tombent et laissent leurs bûches.", "Trees fall and leave their logs.", () =>
                {
                    int n = 0;
                    foreach (var go in Scene.SceneTracker.closeTrees.ToArray())
                    {
                        if (go == null || Dist(go.transform.position) > _chopR.Val) continue;
                        go.SendMessage("Explosion", 5f, SendMessageOptions.DontRequireReceiver);
                        n++;
                    }
                    Toast.Info(L.S("Abattage", "Felling"), n + L.S(" arbres", " trees"), "arbre");
                }).Host();
        }

        // --- mêlée ---------------------------------------------------------------------------
        private static weaponInfo _mainTrigger;

        private static void SetReach(bool on)
        {
            if (_mainTrigger == null && LocalPlayer.MainCam != null)
                foreach (var w in LocalPlayer.MainCam.GetComponentsInChildren<weaponInfo>(true))
                    if (w.mainTrigger) _mainTrigger = w;
            if (_mainTrigger == null || _mainTrigger.hitTriggerRange == null) return;
            float z = 1f;
            var cur = _mainTrigger.currentWeaponScript;
            if (cur != null && cur.weaponRange > 0f) z = cur.weaponRange;
            float side = on ? 1f + (_reach.Val - 1f) * 0.25f : 1f;
            _mainTrigger.hitTriggerRange.transform.localScale = new Vector3(side, side, on ? z * _reach.Val : z);
        }

        // --- visée assistée ------------------------------------------------------------------
        private static void AimAssist()
        {
            if (!Game.Playing || !UnityEngine.Input.GetMouseButton(1) || Shell.Open) return;
            float cone = Mods.Get("aim").Val, best = cone;
            Transform cam = LocalPlayer.MainCamTr;
            Vector3 dir = Vector3.zero;
            for (int i = 0; i < Entities.Enemies.Count; i++)
            {
                var e = Entities.Enemies[i];
                if (!e.Alive || (e.Pos - cam.position).sqrMagnitude > 90f * 90f) continue;
                Vector3 d = e.Pos + Vector3.up * e.Height * 0.62f - cam.position;
                float a = Vector3.Angle(cam.forward, d);
                if (a < best) { best = a; dir = d; }
            }
            if (dir == Vector3.zero) return;
            Vector3 local = cam.InverseTransformDirection(dir.normalized);
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, pitch = Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg;
            float k = 1f - Mathf.Exp(-9f * Time.deltaTime);
            LocalPlayer.MainRotator.targetAngles.y += yaw * k;
            LocalPlayer.CamRotator.targetAngles.x += pitch * k;
        }

        // --- explosions et feu ---------------------------------------------------------------
        private static GameObject _blast;

        public static void Blast(Vector3 p)
        {
            if (_blast == null)
                foreach (var b in Resources.FindObjectsOfTypeAll<Bomb>())
                    if (b.Explosion != null && b.Explosion.GetComponent<Explode>() != null && !b.Explosion.activeInHierarchy) { _blast = b.Explosion; break; }
            if (_blast == null)
            {
                Toast.Show(L.S("Explosion introuvable", "Blast not found"), "", ToastKind.Warn, "bombe");
                return;
            }
            var go = Object.Instantiate(_blast, p, Quaternion.identity);
            go.transform.parent = null;
            go.SetActive(true);
        }

        private static Molotov _molotov;

        public static void FireAt(Vector3 p)
        {
            if (_molotov == null)
                foreach (var m in Resources.FindObjectsOfTypeAll<Molotov>())
                    if (m.BottleBroken != null && !m.gameObject.activeInHierarchy && m.gameObject.name.IndexOf("held", StringComparison.OrdinalIgnoreCase) < 0) { _molotov = m; break; }
            if (_molotov == null) return;
            var go = Object.Instantiate(_molotov.gameObject, p + Vector3.up * 0.6f, Quaternion.identity);
            go.SetActive(true);
            var mol = go.GetComponent<Molotov>();
            mol.isLit = true;
            mol.IncendiaryBreak();
        }

        // --- correctifs ----------------------------------------------------------------------
        [HarmonyPatch(typeof(EnemyHealth), "HitReal")]
        private static class EnemyHitPatch
        {
            private static void Prefix(EnemyHealth __instance, ref int damage)
            {
                if (damage <= 0) return;
                if (_oneHit.Active)
                {
                    damage = 100000;
                    // endormi, il ne perdrait que cent points
                    if (__instance.Health > 1 && __instance.Health < 5000) __instance.Health = 1;
                }
                else if (_dmg.Active) damage = Mathf.Max(0, Mathf.RoundToInt(damage * _dmg.Val));
            }
        }

        [HarmonyPatch(typeof(animalHealth), "Hit")]
        private static class AnimalHitPatch
        {
            private static void Prefix(ref int damage)
            {
                if (damage <= 0) return;
                if (_oneHit.Active) damage = 100000;
                else if (_dmg.Active) damage = Mathf.Max(0, Mathf.RoundToInt(damage * _dmg.Val));
            }
        }

        [HarmonyPatch(typeof(wormHealth), "Hit")]
        private static class WormHitPatch
        {
            private static void Prefix(ref int damage)
            {
                if (_oneHit.Active) damage = 100000;
                else if (_dmg.Active) damage = Mathf.Max(0, Mathf.RoundToInt(damage * _dmg.Val));
            }
        }

        [HarmonyPatch(typeof(mutantHitReceiver), "hitRelay")]
        private static class RelayPatch
        {
            private static void Postfix(mutantHitReceiver __instance) { if (_burnHit.Active) __instance.Burn(); }
        }

        [HarmonyPatch(typeof(PlayerStats), "hitFromEnemy")]
        private static class ThornsPatch
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(PlayerStats __instance)
            {
                if (!_thorns.Active) return;
                var atk = CurrentAttacker.GetValue(__instance) as enemyWeaponMelee;
                if (atk == null) return;
                var h = atk.GetComponentInParent<EnemyHealth>();
                if (h == null) h = atk.transform.root.GetComponentInChildren<EnemyHealth>();
                if (h != null) h.HitReal(Mathf.RoundToInt(_thorns.Val));
            }
        }

        [HarmonyPatch(typeof(PlayerInventory), "RemoveItem")]
        private static class AmmoPatch
        {
            private static bool Prefix(int itemId, ref bool __result)
            {
                if (!_ammo.Active) return true;
                var it = ItemDatabase.ItemById(itemId);
                if (it == null || !it.MatchType(Item.Types.Ammo)) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(PlayerInventory), "SetReloadDelay")]
        private static class ReloadPatch
        {
            private static void Prefix(ref float delay) { if (_noReload.Active) delay = Mathf.Min(delay, 0.05f); }
        }

        [HarmonyPatch(typeof(PlayerInventory), "FireRangedWeapon")]
        private static class FirePatch
        {
            private static void Prefix(PlayerInventory __instance, ref int[] __state)
            {
                if (_draw.Active) ChargeStart.SetValue(__instance, Time.time - 30f);
                __state = Boost(__instance);
            }

            private static void Postfix(PlayerInventory __instance, int[] __state) { Unboost(__instance, __state); }
        }

        [HarmonyPatch(typeof(PlayerInventory), "ThrowProjectile")]
        private static class ThrowPatch
        {
            private static void Prefix(PlayerInventory __instance, ref int[] __state)
            {
                __state = Boost(__instance);
                _thrown = -1;
                if (_throwBack.Active && !__instance.IsRightHandEmpty())
                {
                    var it = __instance.RightHand.ItemCache;
                    if (it._maxAmount >= 0) _thrown = it._id;
                }
            }

            private static int _thrown;

            private static void Postfix(PlayerInventory __instance, int[] __state)
            {
                Unboost(__instance, __state);
                if (_thrown < 0) return;
                __instance.SkipNextAddItemWoosh = true;
                __instance.AddItemNF(_thrown, 1, true);
                _thrown = -1;
            }
        }

        private static int[] Boost(PlayerInventory inv)
        {
            if (!_shotSpeed.Active || inv.IsRightHandEmpty()) return null;
            var it = inv.RightHand.ItemCache;
            var r = it._projectileThrowForceRange;
            if (r == null) return null;
            var old = new[] { it._id, r._min, r._max };
            r._min = Mathf.RoundToInt(r._min * _shotSpeed.Val);
            r._max = Mathf.RoundToInt(r._max * _shotSpeed.Val);
            return old;
        }

        private static void Unboost(PlayerInventory inv, int[] old)
        {
            if (old == null) return;
            var r = ItemDatabase.ItemById(old[0])._projectileThrowForceRange;
            r._min = old[1];
            r._max = old[2];
        }

        [HarmonyPatch(typeof(arrowTrajectory), "Update")]
        private static class StraightPatch
        {
            private static void Prefix(arrowTrajectory __instance)
            {
                if (!_straight.Active) return;
                var rb = __instance.GetComponent<Rigidbody>();
                if (rb != null && !rb.isKinematic && rb.useGravity && rb.velocity.sqrMagnitude > 60f) rb.useGravity = false;
            }
        }

        [HarmonyPatch(typeof(ArrowDamage), "CheckHit")]
        private static class ArrowHitPatch
        {
            private static void Prefix(ArrowDamage __instance, ref bool __state) { __state = __instance.Live; }

            private static void Postfix(ArrowDamage __instance, Transform target, bool __state)
            {
                if (!__state || __instance.Live) return;
                if (_boomArrow.Active) Blast(__instance.transform.position);
                if (_fireArrow.Active && target != null)
                {
                    var h = target.root.GetComponentInChildren<EnemyHealth>();
                    if (h != null) h.Burn();
                }
            }
        }

        [HarmonyPatch(typeof(Explode), "RunExplode")]
        private static class ExplodePatch
        {
            private static void Prefix(Explode __instance)
            {
                if (!_boomSize.Active) return;
                __instance.radius *= _boomSize.Val;
                __instance.damage *= _boomSize.Val;
                if (_boomSize.Val > 1.2f) __instance.transform.localScale *= Mathf.Min(_boomSize.Val, 4f);
            }
        }

        [HarmonyPatch(typeof(TreeHealth), "Hit")]
        private static class TreePatch
        {
            private static bool Prefix(TreeHealth __instance)
            {
                if (!_oneChop.Active || Game.IsClient) return true;
                __instance.SendMessage("Explosion", 5f, SendMessageOptions.DontRequireReceiver);
                return false;
            }
        }

        [HarmonyPatch(typeof(TreeCutChunk), "Hit")]
        private static class ChunkPatch
        {
            private static void Prefix(TreeCutChunk __instance, ref float amount)
            {
                if (!_oneChop.Active) return;
                amount = 20f;
                if (__instance.MyTree == null) return;
                var t = __instance.MyTree.GetComponent<TreeHealth>();
                if (t != null && t.Health > 1) t.Health = 1;
            }
        }
    }
}

using System;
using System.Reflection;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using TheForest.Items;
using TheForest.Items.Special;
using TheForest.Items.Utils;
using TheForest.Utils;
using UnityEngine;
using Scene = TheForest.Utils.Scene;

namespace Canopee
{
    internal static partial class Definitions
    {
        public static Mod God, Steady, HurtMul, NoFall, NoBurn, NoBlast, Breath, NoPoison, NoCold, NoShark;
        public static Mod ArmorHard, Lighter, SleepAnytime, NoAchievements;

        private static PlayerStats St { get { return LocalPlayer.Stats; } }

        /// <summary>Appelle une méthode (même privée) d'un composant du joueur.</summary>
        private static void Send(string method)
        {
            LocalPlayer.GameObject.SendMessage(method, SendMessageOptions.DontRequireReceiver);
        }

        private static void Survie()
        {
            Mods.On(Page.Survie, "Dégâts", "Damage");
            God = Mods.Toggle("god", "bouclier", "Invincible", "God mode",
                "Aucun dégât, aucune mort, aucune bousculade.", "No damage, no death, no knock-back.")
                .Star().Tick(() =>
                {
                    if (St.Dead) return;
                    if (St.Health < 100f) { St.Health = 100f; St.HealthTarget = 100f; }
                    else if (St.HealthTarget < 100f) St.HealthTarget = 100f;
                });
            HurtMul = Mods.Toggle("hurt", "coeur", "Dégâts reçus", "Damage taken",
                "Multiplie ce que te coûtent les coups. 0 : rien, 2 : deux fois plus dur.", "Scales what hits cost you. 0: nothing, 2: twice as hard.")
                .Slide(0f, 5f, 0.5f, 0.05f, "×{0:0.00}");
            Steady = Mods.Toggle("steady", "ancre", "Inébranlable", "Unshakable",
                "Les coups ne t'arrêtent plus et ne te font plus reculer.", "Hits no longer stop you or push you back.");
            NoFall = Mods.Toggle("nofall", "chute", "Sans dégâts de chute", "No fall damage",
                "Tombe d'aussi haut que tu veux, sans atterrissage lourd.", "Fall from any height, without the heavy landing.");
            NoBurn = Mods.Toggle("noburn", "flamme", "Ignifugé", "Fireproof",
                "Le feu ne prend plus sur toi.", "You can no longer catch fire.")
                .Enter(() => Send("StopBurning"));
            NoBlast = Mods.Toggle("noblast", "bombe", "Résistant aux explosions", "Blast-proof",
                "Tes propres bombes ne te blessent plus.", "Your own bombs no longer hurt you.");
            NoShark = Mods.Toggle("noshark", "poisson", "Peau de requin", "Shark skin",
                "Les requins ne te blessent plus.", "Sharks no longer hurt you.");
            NoPoison = Mods.Toggle("nopoison", "croix", "Immunisé", "Immune",
                "Ni poison, ni infection, ni intoxication alimentaire.", "No poison, infection or food poisoning.")
                .Enter(CureAll).Tick(() =>
                {
                    if (St.BloodInfection.Infected) St.BloodInfection.Cure();
                    if (St.FoodPoisoning.Infected) St.FoodPoisoning.Cure();
                });

            Mods.On(Page.Survie, "Besoins", "Needs");
            Mods.Toggle("stamina", "pas", "Endurance infinie", "Infinite stamina",
                "Cours, nage et frappe sans jamais t'essouffler.", "Run, swim and swing without getting winded.")
                .Star().Tick(() =>
                {
                    // l'endurance est plafonnée par l'énergie : sous un tiers, on s'essouffle malgré tout
                    if (St.Energy < 35f) St.Energy = 35f;
                    if (St.Stamina < St.Energy) St.Stamina = St.Energy;
                    if (Fp.CantRun && St.Stamina > 10f) Fp.CantRun = false;
                });
            Mods.Toggle("energy", "eclair", "Énergie infinie", "Infinite energy",
                "La barre d'énergie reste pleine.", "The energy bar stays full.")
                .Tick(() => St.Energy = 100f);
            Mods.Toggle("nohunger", "viande", "Jamais faim", "Never hungry",
                "La satiété reste au maximum.", "Fullness stays at maximum.")
                .Tick(() => { St.Fullness = 1f; St.Starvation = 0f; });
            Mods.Toggle("nothirst", "goutte", "Jamais soif", "Never thirsty",
                "L'hydratation reste au maximum.", "Hydration stays at maximum.")
                .Tick(() => St.Thirst = 0f);
            NoCold = Mods.Toggle("nocold", "flocon", "Jamais froid", "Never cold",
                "Ni frissons, ni givre, même dans les neiges du nord.", "No shivers, no frost, even in the northern snow.")
                .Tick(() =>
                {
                    if (St.IsCold) SetCold(false);
                    if (St.FrostScript != null && St.FrostScript.coverage > 0f) St.FrostScript.coverage = 0f;
                    St.BodyTemp = 37f;
                    St.coldSwitch = false;
                });
            Breath = Mods.Toggle("breath", "poumon", "Souffle infini", "Infinite breath",
                "Reste sous l'eau aussi longtemps que tu veux.", "Stay underwater as long as you like.")
                .Tick(() =>
                {
                    var a = St.AirBreathing;
                    if (a.CurrentLungAirTimer.Elapsed.TotalSeconds > 0.5) a.CurrentLungAirTimer.Reset();
                    a.CurrentLungAir = a.MaxLungAirCapacityFinal;
                    a.DamageCounter = 0f;
                });
            SleepAnytime = Mods.Toggle("sleepany", "lit", "Sommeil à volonté", "Sleep any time",
                "Plus d'attente entre deux nuits dans un abri.", "No waiting between two nights in a shelter.")
                .Host().Tick(() =>
                {
                    if (Scene.Clock != null && !Scene.Atmosphere.Sleeping && Scene.Clock.NextSleepTime > Scene.Clock.ElapsedGameTime)
                        Scene.Clock.NextSleepTime = Scene.Clock.ElapsedGameTime - 0.01f;
                });
            Mods.Toggle("regen", "coeur", "Régénération", "Regeneration",
                "Points de santé rendus chaque seconde.", "Health points restored every second.")
                .Slide(0.5f, 30f, 4f, 0.5f, "{0:0.#}/s").Tick(() =>
                {
                    if (St.Dead || St.Health >= 100f) return;
                    St.Health = Mathf.Min(100f, St.Health + Mods.Get("regen").Val * Time.deltaTime);
                    if (St.HealthTarget < St.Health) St.HealthTarget = St.Health;
                });
            Mods.Toggle("clean", "goutte", "Toujours propre", "Always clean",
                "Le sang et la boue ne restent pas sur toi.", "Blood and mud do not stick to you.")
                .Tick(Every("clean", 1f, () => { if (St.IsBloody || St.IsMuddy) Send("GotCleanReal"); }));

            Mods.On(Page.Survie, "Soins", "Care");
            Mods.Act("heal", "croix", "Tout guérir", "Heal everything",
                "Santé, faim, soif, froid, poison, infection et brûlures.", "Health, hunger, thirst, cold, poison, infection and burns.", HealAll).Star();
            Mods.Act("revive", "coeur", "Me relever", "Revive me",
                "Te remet debout quand tu es à terre.", "Gets you back up when you are down.", () =>
                {
                    if (!St.Dead) { Toast.Info(L.S("Tu es déjà debout", "You are already up"), "", "coeur"); return; }
                    ItemUtils.ApplyEffectsToStats(ItemDatabase.ItemByName("meds")._usedStatEffect, true);
                    St.HealedMp();
                    HealAll();
                });
            Mods.Act("wash", "goutte", "Me laver", "Wash",
                "Enlève le sang, la boue et la peinture.", "Removes blood, mud and paint.", () => Send("GotCleanReal"));
            Mods.Act("mud", "patte", "Me couvrir de boue", "Cover in mud",
                "Camouflage : les ennemis te voient de moins loin.", "Camouflage: enemies see you from closer only.", () => Send("GotMud"));
            Mods.Act("redpaint", "pinceau", "Peinture rouge", "Red paint",
                "Les cannibales te prennent pour l'un des leurs.", "Cannibals take you for one of their own.", () => Send("GotRedPaint"));
            Mods.Act("nap", "lune", "Dormir maintenant", "Sleep now",
                "Passe la nuit (ou quelques heures) sur place.", "Sleep the night (or a few hours) on the spot.", () =>
                {
                    Scene.Clock.NextSleepTime = Scene.Clock.ElapsedGameTime - 0.01f;
                    Shell.SetOpen(false);
                    St.GoToSleep();
                }).Host();
            Mods.Act("save", "disque", "Sauvegarder ici", "Save here",
                "Ouvre l'écran de sauvegarde, n'importe où.", "Opens the save screen, anywhere.", () =>
                {
                    Shell.SetOpen(false);
                    St.JustSave();
                });

            Mods.On(Page.Survie, "Armure", "Armor");
            ArmorHard = Mods.Toggle("armorhard", "bouclier", "Armure incassable", "Unbreakable armor",
                "L'armure portée encaisse tout sans jamais s'user.", "Worn armor takes everything and never wears out.");
            var armor = Mods.Choice("armortype", "chemise", "Type d'armure", "Armor type",
                "Pour le bouton juste en dessous.", "For the button just below.",
                new[] { L.T("Os", "Bone"), L.T("Peau de lézard", "Lizard skin"), L.T("Peau de cerf", "Deer skin"), L.T("Feuilles", "Leaves"), L.T("Rampant", "Creepy"), L.T("Combinaison chaude", "Warm suit") }, 4, null);
            Mods.Act("armorwear", "chemise", "Enfiler l'armure complète", "Wear a full set",
                "Dix pièces du type choisi.", "Ten pieces of the chosen type.", () =>
                {
                    var types = new[] { PlayerStats.ArmorTypes.Bone, PlayerStats.ArmorTypes.LizardSkin, PlayerStats.ArmorTypes.DeerSkin, PlayerStats.ArmorTypes.Leaves, PlayerStats.ArmorTypes.Creepy, PlayerStats.ArmorTypes.Warmsuit };
                    var t = types[armor.Index];
                    int n = t == PlayerStats.ArmorTypes.Warmsuit ? 1 : 10;
                    for (int i = 0; i < n; i++) St.AddArmorVisible(t);
                });
            Mods.Toggle("coldarmor", "flocon", "Isolation totale", "Full insulation",
                "Toute tenue te protège du froid.", "Any outfit protects you from the cold.")
                .Tick(() => St.ColdArmor = Mathf.Max(St.ColdArmor, 1f))
                .Exit(() => St.ColdArmor = Mathf.Clamp01(St.ColdArmor - 1f));

            Mods.On(Page.Survie, "Corps", "Body");
            Mods.Value("strength", "poing", "Force", "Strength",
                "Plus tu es fort, plus tu frappes dur.", "The stronger you are, the harder you hit.", 10f, 99f, 20f, 1f, "{0:0}",
                v => { St.PhysicalStrength.CurrentStrength = v; St.PhysicalStrength.DailyStartStrength = v; })
                .Read(() => St.PhysicalStrength.CurrentStrength);
            Mods.Value("weight", "poids", "Poids", "Weight",
                "En livres. Au-delà de 210, tu t'essouffles plus vite.", "In pounds. Above 210 you tire faster.", 155f, 305f, 205f, 1f, "{0:0} lb",
                v => { St.PhysicalStrength.CurrentWeight = v; St.PhysicalStrength.DailyStartWeight = v; })
                .Read(() => St.PhysicalStrength.CurrentWeight);
            Mods.Value("athletic", "pas", "Athlétisme", "Athleticism",
                "Vitesse, endurance et souffle s'améliorent avec ce niveau.", "Speed, stamina and breath improve with this level.", 0f, 10f, 0f, 1f, "{0:0}",
                v =>
                {
                    St.Skills.TotalLungBreathingDuration = 0f;
                    St.Skills.TotalRunDuration = St.Skills.RunSkillLevelDuration * v + 1f;
                    St.Skills.CalcSkills();
                })
                .Read(() => Mathf.Min(10, St.Skills.AthleticismSkillLevel));
            Mods.Toggle("heat", "flamme", "Température du corps", "Body temperature",
                "Garde ton corps à cette température, en degrés.", "Keeps your body at this temperature, in degrees.")
                .Slide(14f, 42f, 37f, 0.5f, "{0:0.#} °C").Tick(() => St.BodyTemp = Mods.Get("heat").Val);

            Mods.On(Page.Survie, "Équipement", "Gear");
            Mods.Toggle("battery", "batterie", "Piles infinies", "Infinite batteries",
                "La lampe de poche ne faiblit plus.", "The flashlight never dims.")
                .Tick(() => St.BatteryCharge = 100f);
            Lighter = Mods.Toggle("lighter", "flamme", "Briquet inextinguible", "Endless lighter",
                "Le briquet reste allumé tant que tu le tiens.", "The lighter stays lit as long as you hold it.");
            Mods.Toggle("rebreather", "poumon", "Recycleur infini", "Infinite rebreather",
                "La bouteille d'air ne se vide plus.", "The air tank never empties.")
                .Tick(() => St.AirBreathing.CurrentRebreatherAir = St.AirBreathing.MaxRebreatherAirCapacity);
            Mods.Toggle("warmsuit", "chemise", "Nage sans froid", "Warm water",
                "L'eau ne te refroidit plus.", "Water no longer chills you.")
                .Tick(() =>
                {
                    ShouldDoWetColdRoll.SetValue(St, false);
                });
        }

        private static readonly FieldInfo ShouldDoWetColdRoll = AccessTools.Field(typeof(PlayerStats), "ShouldDoWetColdRoll");
        private static readonly MethodInfo SetColdMethod = AccessTools.Method(typeof(PlayerStats), "SetCold");

        private static void SetCold(bool on)
        {
            _allowCold = true;
            try { SetColdMethod.Invoke(St, new object[] { on }); }
            finally { _allowCold = false; }
        }

        private static bool _allowCold;

        private static void CureAll()
        {
            St.BloodInfection.Cure();
            St.FoodPoisoning.Cure();
            Send("disablePoison");
        }

        public static void HealAll()
        {
            if (!St.Dead)
            {
                St.Health = 100f;
                St.HealthTarget = 100f;
            }
            St.Energy = 100f;
            St.Stamina = 100f;
            St.Fullness = 1f;
            St.Thirst = 0f;
            St.Starvation = 0f;
            St.BodyTemp = 37f;
            CureAll();
            Send("StopBurning");
            if (St.IsCold) SetCold(false);
            if (St.FrostScript != null) St.ResetFrost();
            BleedBehavior.BloodAmount = 0f;
            St.resetSkinDamage();
            Toast.Info(L.S("Remis à neuf", "Good as new"), "", "croix");
        }

        // --- correctifs ----------------------------------------------------------------------
        [HarmonyPatch(typeof(PlayerStats), "Hit")]
        private static class HitPatch
        {
            private static bool Prefix(ref int damage, PlayerStats.DamageType type, ref bool __state)
            {
                __state = false;
                if (God.Active) return false;
                if (type == PlayerStats.DamageType.Fire && NoBurn.Active) return false;
                if (type == PlayerStats.DamageType.Drowning && Breath.Active) return false;
                if (type == PlayerStats.DamageType.Frost && NoCold.Active) return false;
                if (HurtMul.Active)
                {
                    damage = Mathf.RoundToInt(damage * HurtMul.Val);
                    if (damage <= 0) return false;
                }
                if (Steady.Active && LocalPlayer.FpCharacter != null && !LocalPlayer.FpCharacter.jumpCoolDown)
                {
                    // le jeu saute la bousculade pendant ce délai : on s'en sert le temps du coup
                    LocalPlayer.FpCharacter.jumpCoolDown = true;
                    __state = true;
                }
                return true;
            }

            private static void Postfix(bool __state)
            {
                if (__state && LocalPlayer.FpCharacter != null) LocalPlayer.FpCharacter.jumpCoolDown = false;
            }
        }

        [HarmonyPatch(typeof(PlayerStats), "hitFromEnemy")]
        private static class HitEnemyPatch
        {
            private static bool Prefix(PlayerStats __instance)
            {
                if (!God.Active) return true;
                __instance.setCurrentAttacker(null);
                return false;
            }
        }

        [HarmonyPatch(typeof(PlayerStats), "HealthChange")]
        private static class HealthChangePatch
        {
            private static bool Prefix(float amount) { return !(amount < 0f && God.Active); }
        }

        [HarmonyPatch(typeof(PlayerStats), "Explosion", new[] { typeof(float), typeof(bool) })]
        private static class ExplosionPatch
        {
            private static bool Prefix() { return !God.Active && !NoBlast.Active; }
        }

        [HarmonyPatch(typeof(PlayerStats), "HitShark")]
        private static class SharkPatch
        {
            private static bool Prefix() { return !God.Active && !NoShark.Active; }
        }

        [HarmonyPatch(typeof(PlayerStats), "Fell")]
        private static class FellPatch
        {
            private static bool Prefix() { return !God.Active; }
        }

        [HarmonyPatch(typeof(PlayerStats), "CheckDeath")]
        private static class DeathPatch
        {
            private static bool Prefix() { return !God.Active; }
        }

        [HarmonyPatch(typeof(PlayerStats), "Burn")]
        private static class BurnPatch
        {
            private static bool Prefix() { return !God.Active && !NoBurn.Active; }
        }

        [HarmonyPatch(typeof(PlayerStats), "Poison")]
        private static class PoisonPatch
        {
            private static bool Prefix() { return !God.Active && !NoPoison.Active; }
        }

        [HarmonyPatch(typeof(PlayerStats), "SetCold")]
        private static class ColdPatch
        {
            private static bool Prefix(bool cold) { return _allowCold || !cold || !NoCold.Active; }
        }

        [HarmonyPatch(typeof(PlayerStats), "HitArmor")]
        private static class ArmorPatch
        {
            private static bool Prefix(PlayerStats __instance, ref int __result)
            {
                if (!ArmorHard.Active) return true;
                var t = __instance.CurrentArmorTypes;
                for (int i = 0; i < t.Length; i++)
                    if (t[i] != PlayerStats.ArmorTypes.None)
                    {
                        __result = 0;
                        return false;
                    }
                return true;
            }
        }

        [HarmonyPatch(typeof(FirstPersonCharacter), "HandleLanded")]
        private static class LandPatch
        {
            private static void Prefix(FirstPersonCharacter __instance)
            {
                if (NoFall.Active || God.Active) __instance.allowFallDamage = false;
            }
        }

        [HarmonyPatch(typeof(LighterControler), "SparkLighter")]
        private static class SparkPatch
        {
            private static void Postfix(LighterControler __instance)
            {
                if (Lighter.Active) __instance.CancelInvoke("TurnLighterOff");
            }
        }

        [HarmonyPatch(typeof(LighterControler), "TurnLighterOff")]
        private static class LighterOffPatch
        {
            private static bool Prefix(LighterControler __instance)
            {
                return !(Lighter.Active && __instance.IsReallyActive && !LighterControler.IsBusy);
            }
        }
    }
}

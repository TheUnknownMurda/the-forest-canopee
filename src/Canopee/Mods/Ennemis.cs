using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using PathologicalGames;
using TheForest.Utils;
using TheForest.Utils.Settings;
using UnityEngine;
using Object = UnityEngine.Object;
using Scene = TheForest.Utils.Scene;

namespace Canopee
{
    internal static partial class Definitions
    {
        public static Mod Hidden, FreezeEnemies;
        private static Mod _harmless, _enemySpeed, _enemySize, _enemyHp, _enemyDmg, _crowd, _noEnemies, _bigHeads;

        private static void Ennemis()
        {
            Mods.On(Page.Ennemis, "Les calmer", "Calm them");
            Hidden = Mods.Toggle("hidden", "fantome", "Invisible pour eux", "Invisible to them",
                "Ils ne te voient pas, ne t'entendent pas et ne te cherchent plus.", "They do not see, hear or hunt you.")
                .Star().Tick(() =>
                {
                    LocalPlayer.GameObject.layer = 31;
                    if (LocalPlayer.Vis != null) { LocalPlayer.Vis.modVisRange = 0f; LocalPlayer.Vis.unscaledVisRange = 0f; }
                    St.SoundRangeDampFactor = 0f;
                })
                .Exit(() => { LocalPlayer.GameObject.layer = Base.Layer; St.SoundRangeDampFactor = 1f; });
            _harmless = Mods.Toggle("harmless", "plume", "Inoffensifs", "Harmless",
                "Ils attaquent dans le vide : leurs coups ne portent plus.", "They swing at air: their blows no longer land.");
            FreezeEnemies = Mods.Toggle("freeze", "pause", "Figés", "Frozen",
                "Tous les ennemis restent immobiles.", "Every enemy stands still.")
                .Host().Late(() => Each(e => { if (e.Anim != null) e.Anim.speed = 0f; }))
                .Exit(() => Each(e => { if (e.Anim != null) e.Anim.speed = 1f; }));
            _noEnemies = Mods.Toggle("noenemies", "courant", "Aucun ennemi", "No enemies",
                "Les retire tous et empêche leur retour.", "Removes them all and prevents their return.")
                .Host().Enter(() =>
                {
                    Scene.MutantControler.StartCoroutine("removeAllEnemies");
                    Cheats.NoEnemiesInternal = true;
                })
                .Tick(Every("noenemies", 3f, () =>
                {
                    Cheats.NoEnemiesInternal = true;
                    if (Scene.MutantControler.enabled) Scene.MutantControler.enabled = false;
                    if (Entities.Enemies.Count > 0) Scene.MutantControler.StartCoroutine("removeAllEnemies");
                }))
                .Exit(() =>
                {
                    Cheats.NoEnemiesInternal = false;
                    Scene.MutantControler.enabled = true;
                    Scene.MutantControler.startSetupFamilies();
                });
            Mods.Toggle("nightonly", "soleil", "Pas d'ennemis le jour", "No enemies by day",
                "Le mode « végétarien » du jeu : ils ne sortent que la nuit.", "The game's vegetarian mode: they only come out at night.")
                .Host().Tick(() => Cheats.NoEnemiesDuringDay = true).Exit(() => Cheats.NoEnemiesDuringDay = false);

            Mods.On(Page.Ennemis, "Les chasser", "Drive them out");
            Mods.Act("killall", "crane", "Tuer tous les ennemis", "Kill every enemy",
                "Tous ceux qui sont actifs autour de toi.", "All those active around you.", () =>
                {
                    Entities.Force();
                    int n = 0;
                    Each(e => { Kill(e); n++; });
                    foreach (var w in Object.FindObjectsOfType<wormHiveController>()) Object.Destroy(w.gameObject);
                    Toast.Info(L.S("Ennemis abattus", "Enemies killed"), n.ToString(), "crane");
                }).Host();
            Mods.Act("killnear", "cible", "Tuer le plus proche", "Kill the nearest",
                "", "", () => { var e = Entities.Nearest(); if (e != null) Kill(e); }).Host().Desc2("Un seul, le plus près de toi.", "Just one, the closest to you.");
            Mods.Act("knock", "chute", "Tous à terre", "Knock them down",
                "Assomme les ennemis actifs.", "Knocks out active enemies.", () => Each(e => e.Go.SendMessage("knockDownThisEnemy", SendMessageOptions.DontRequireReceiver))).Host();
            Mods.Act("burnall", "flamme", "Tous en feu", "Set them on fire",
                "Enflamme les ennemis actifs.", "Sets active enemies on fire.", () => Each(e => { if (e.Health != null) e.Health.Burn(); })).Host();
            Mods.Act("poisonall", "goutte", "Tous empoisonnés", "Poison them",
                "Empoisonne les ennemis actifs.", "Poisons active enemies.", () => Each(e => { if (e.Health != null) e.Health.Poison(); })).Host();
            Mods.Act("pushaway", "vent", "Les renvoyer au loin", "Send them away",
                "Les déplace à 150 m de toi.", "Moves them 150 m away from you.", () => Each(e =>
                {
                    Vector3 d = e.Pos - Game.Pos;
                    d.y = 0f;
                    d = d.sqrMagnitude < 0.1f ? Vector3.forward : d.normalized;
                    Vector3 p = Game.Pos + d * 150f;
                    if (!LocalPlayer.IsInCaves) p.y = Game.GroundY(p) + 0.5f;
                    e.Tr.position = p;
                })).Host();
            Mods.Act("bringall", "aimant", "Les amener ici", "Bring them here",
                "Les place en cercle autour de toi.", "Places them in a circle around you.", () =>
                {
                    int i = 0, n = Mathf.Max(1, Entities.Enemies.Count);
                    Each(e =>
                    {
                        float a = 6.2832f * i++ / n;
                        Vector3 p = Game.Pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 12f;
                        p.y = LocalPlayer.IsInCaves ? Game.Pos.y - 2f : Game.GroundY(p) + 0.3f;
                        e.Tr.position = p;
                    });
                }).Host();

            Mods.On(Page.Ennemis, "Les régler", "Tune them");
            _enemySpeed = Mods.Toggle("enemyspeed", "vitesse", "Leur vitesse", "Their speed",
                "Ralentis-les ou affole-les.", "Slow them down or wind them up.")
                .Host().Slide(0.1f, 4f, 0.5f, 0.05f, "×{0:0.00}")
                .Late(() => { if (!FreezeEnemies.Active) Each(e => { if (e.Anim != null) e.Anim.speed = _enemySpeed.Val; }); })
                .Exit(() => Each(e => { if (e.Anim != null) e.Anim.speed = 1f; }));
            _enemySize = Mods.Toggle("enemysize", "geant", "Leur taille", "Their size",
                "Minuscules ou géants.", "Tiny or giant.")
                .Host().Slide(0.2f, 4f, 2f, 0.1f, "×{0:0.0}")
                .Late(() => Each(e => e.Tr.localScale = Vector3.one * _enemySize.Val))
                .Exit(() => Each(e => e.Tr.localScale = Vector3.one));
            _enemyHp = Mods.Toggle("enemyhp", "coeur", "Leur résistance", "Their toughness",
                "Points de vie des ennemis qui apparaissent.", "Health of enemies that appear.")
                .Host().Slide(0.1f, 10f, 2f, 0.1f, "×{0:0.0}").Tick(Every("enemyhp", 1f, AiSettings)).Exit(RestoreAi);
            _enemyDmg = Mods.Toggle("enemydmg", "griffe", "Leur force", "Their strength",
                "Dégâts qu'ils infligent.", "Damage they deal.")
                .Host().Slide(0f, 10f, 2f, 0.1f, "×{0:0.0}").Tick(Every("enemydmg", 1f, AiSettings)).Exit(RestoreAi);
            _crowd = Mods.Toggle("crowd", "horde", "Population", "Population",
                "Nombre d'ennemis présents en même temps.", "How many enemies are around at once.")
                .Host().Slide(0.2f, 5f, 2f, 0.1f, "×{0:0.0}").Tick(Every("crowd", 2f, () =>
                {
                    AiSettings();
                    var mc = Scene.MutantControler;
                    mc.currentMaxActiveMutants = Mathf.RoundToInt(Mathf.Max(6, mc.maxActiveMutants) * _crowd.Val);
                })).Exit(RestoreAi);

            Mods.On(Page.Ennemis, "Les appeler", "Call them");
            Mods.Act("respawn", "retour", "Relancer les apparitions", "Reset spawns",
                "Repeuple la carte selon le jour actuel.", "Repopulates the map for the current day.", () =>
                {
                    var sm = Scene.MutantControler.spawnManager;
                    sm.offsetCreepy = sm.offsetPainted = sm.offsetPale = sm.offsetRegular = sm.offsetSkinned = sm.offsetSkinny = sm.offsetSkinnyPale = 0;
                    Scene.SceneTracker.updateMutantSpawners();
                }).Host();
            Mods.Act("wave", "horde", "Envoyer une vague", "Send a wave",
                "Une attaque immédiate, de plus en plus forte.", "An immediate attack, stronger each time.", () => Host.I.StartCoroutine(Wave())).Host();
            Mods.Act("family", "groupe", "Famille de cannibales", "Cannibal family",
                "Quatre hommes et une femme.", "Four men and one woman.", () => Family(0)).Host();
            Mods.Act("familypaint", "pinceau", "Famille peinte", "Painted family",
                "Plus forts et plus agressifs.", "Stronger and more aggressive.", () => Family(1)).Host();
            Mods.Act("familyskin", "masque", "Famille écorchée", "Skin-mask family",
                "Les pâles au masque de peau.", "The pale ones in skin masks.", () => Family(2)).Host();
            Mods.Act("familyskinny", "crane", "Famille décharnée", "Starving family",
                "Rapides et nombreux.", "Fast and many.", () => Family(3)).Host();
            Mods.Act("familypale", "lune", "Famille pâle", "Pale family",
                "Ceux des grottes.", "Those from the caves.", () => Family(4)).Host();
        }

        private static Mod Desc2(this Mod m, string fr, string en)
        {
            m.Desc = new Tx(fr, en);
            return m;
        }

        public static void Each(Action<Entities.Enemy> a)
        {
            var l = Entities.Enemies;
            for (int i = 0; i < l.Count; i++)
                if (l[i].Alive && l[i].Tr != null) a(l[i]);
        }

        private static readonly FieldInfo HitBlock = AccessTools.Field(typeof(EnemyHealth), "hitBlock");

        public static void Kill(Entities.Enemy e)
        {
            // un ennemi endormi ne perd que cent points par coup, et un coup récent bloque le suivant
            if (e.Health != null)
            {
                HitBlock.SetValue(e.Health, false);
                if (e.Health.Health > 1) e.Health.Health = 1;
            }
            e.Go.SendMessage("killThisEnemy", SendMessageOptions.DontRequireReceiver);
            if (e.Health != null && e.Health.Health > 0)
            {
                HitBlock.SetValue(e.Health, false);
                e.Health.HitReal(5000);
            }
            var w = e.Go.GetComponentInChildren<wormHealth>();
            if (w != null) w.Die();
        }

        // --- réglages de l'IA ----------------------------------------------------------------
        private static void AiSettings()
        {
            var a = GameSettings.Ai;
            a.Refresh();
            if (_enemyDmg.Active)
            {
                float k = _enemyDmg.Val;
                a.skinnyDamageRatio *= k; a.paleSkinnyDamageRatio *= k; a.regularMaleDamageRatio *= k; a.regularFemaleDamageRatio *= k;
                a.largePaleDamageRatio *= k; a.creepyDamageRatio *= k; a.creepyBabyDamageRatio *= k;
            }
            if (_enemyHp.Active)
            {
                float k = _enemyHp.Val;
                a.skinnyHealthRatio *= k; a.paleSkinnyHealthRatio *= k; a.regularHealthRatio *= k; a.leaderHealthRatio *= k;
                a.largePaleHealthRatio *= k; a.creepyHealthRatio *= k; a.creepyBabyHealthRatio *= k; a.paintedHealthAmount *= k; a.skinMaskHealthAmount *= k;
            }
            if (_crowd.Active)
            {
                float k = _crowd.Val;
                a.skinnySpawnAmountRatio *= k; a.regularSpawnAmountRatio *= k; a.largePaleSpawnAmountRatio *= k; a.creepySpawnAmountRatio *= k;
            }
        }

        private static void RestoreAi() { AiSettings(); }

        // --- apparitions ---------------------------------------------------------------------
        private static Vector3 Front(float d)
        {
            Vector3 f = LocalPlayer.Transform.forward;
            Vector3 p = Game.Pos + f * d;
            p.y = LocalPlayer.IsInCaves ? Game.Pos.y - 1f : Game.GroundY(p) + 1f;
            return p;
        }

        private static spawnMutants Spawner(Vector3 p)
        {
            var go = Object.Instantiate(Resources.Load<GameObject>("instantMutantSpawner"), p, Quaternion.identity) as GameObject;
            var s = go.GetComponent<spawnMutants>();
            s.amount_male = s.amount_female = s.amount_male_skinny = s.amount_female_skinny = s.amount_skinny_pale = s.amount_fireman = 0;
            s.amount_pale = s.amount_armsy = s.amount_vags = s.amount_baby = s.amount_fat = s.amount_girl = 0;
            s.pale = false;
            s.leader = false;
            return s;
        }

        /// <summary>Fait apparaître des ennemis d'un type (nom interne du jeu).</summary>
        public static void SpawnEnemy(string type, int count)
        {
            if (Game.IsClient) return;
            bool none = Cheats.NoEnemiesInternal;
            Cheats.NoEnemiesInternal = false;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = Front(7f + i * 0.7f) + LocalPlayer.Transform.right * ((i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 2.4f);
                if (type == "worm")
                {
                    Object.Instantiate(Resources.Load<GameObject>("worm_SPAWNER"), p, Quaternion.identity);
                    continue;
                }
                var prefab = Resources.Load<spawnMutants>("instantMutantSpawnerDC");
                var s = prefab != null ? Object.Instantiate(prefab, p, Quaternion.identity) as spawnMutants : Spawner(p);
                s.transform.position = p;
                string t = type;
                if (t == "dynamiteman") { t = "fireman"; s.useDynamiteMan = true; }
                if (t == "painted") { t = "male"; s.paintedTribe = true; }
                if (t == "skinmask") { t = "pale"; s.skinnedTribe = true; }
                if (t == "leader") { t = "male"; s.leader = true; }
                s.pale = t == "pale" || t == "skinny_pale";
                var f = typeof(spawnMutants).GetField("amount_" + t, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) f.SetValue(s, 1);
            }
            if (none) Host.I.StartCoroutine(RestoreNone());
        }

        private static IEnumerator RestoreNone()
        {
            yield return new WaitForSeconds(6f);
            if (_noEnemies.Active) Cheats.NoEnemiesInternal = true;
        }

        private static void Family(int k)
        {
            var s = Spawner(Front(10f));
            s.leader = true;
            switch (k)
            {
                case 0: s.amount_male = 4; s.amount_female = 1; break;
                case 1: s.amount_male = 4; s.amount_female = 1; s.paintedTribe = true; break;
                case 2: s.amount_pale = 2; s.amount_skinny_pale = 3; s.pale = true; s.skinnedTribe = true; break;
                case 3: s.amount_male_skinny = 4; s.amount_female_skinny = 2; break;
                case 4: s.amount_pale = 3; s.amount_skinny_pale = 2; s.pale = true; break;
            }
            Toast.Info(L.S("Ils arrivent", "They are coming"), "", "horde");
        }

        private static int _wave;

        private static IEnumerator Wave()
        {
            _wave++;
            Toast.Show(L.S("Vague ", "Wave ") + _wave, L.S("Prépare-toi", "Get ready"), ToastKind.Warn, "horde");
            int n = 2 + _wave;
            string[] easy = { "male_skinny", "female_skinny", "male", "female" };
            string[] hard = { "male", "pale", "painted", "fireman", "leader", "skinmask" };
            for (int i = 0; i < n; i++)
            {
                if (!Game.InWorld) yield break;
                string t = _wave < 3 ? easy[UnityEngine.Random.Range(0, easy.Length)] : hard[UnityEngine.Random.Range(0, hard.Length)];
                if (_wave >= 5 && i == n - 1) t = new[] { "armsy", "vags", "fat" }[UnityEngine.Random.Range(0, 3)];
                float a = UnityEngine.Random.value * 6.2832f;
                Vector3 p = Game.Pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 32f;
                p.y = LocalPlayer.IsInCaves ? Game.Pos.y : Game.GroundY(p) + 1f;
                var s = Spawner(p);
                if (t == "painted") { s.paintedTribe = true; t = "male"; }
                if (t == "leader") { s.leader = true; t = "male"; }
                if (t == "skinmask") { s.skinnedTribe = true; s.pale = true; t = "pale"; }
                if (t == "pale") s.pale = true;
                var f = typeof(spawnMutants).GetField("amount_" + t, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) f.SetValue(s, 1);
                yield return new WaitForSeconds(0.6f);
            }
        }

        // --- correctifs ----------------------------------------------------------------------
        [HarmonyPatch(typeof(enemyWeaponMelee), "OnTriggerEnter")]
        private static class HarmlessPatch
        {
            private static bool Prefix(Collider other)
            {
                if (!_harmless.Active || other == null) return true;
                return !(other.CompareTag("playerHitDetect") || other.CompareTag("Player"));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using Bolt;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using TheForest.Items;
using TheForest.Items.Utils;
using TheForest.Items.World;
using TheForest.Player;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;
using Scene = TheForest.Utils.Scene;

namespace Canopee
{
    internal static partial class Definitions
    {
        private static Mod _headSize, _playerSize, _pitch, _torchColor, _lookFire, _lookKill, _tele, _drunk, _flip;

        // =====================================================================================
        //  Groupe
        // =====================================================================================
        private static void Groupe()
        {
            Mods.On(Page.Groupe, "Entraide", "Teamwork");
            Mods.Act("reviveall", "croix", "Relever tout le monde", "Revive everyone",
                "Remet debout chaque compagnon à terre.", "Gets every downed companion back up.", () =>
                {
                    int n = 0;
                    Entities.Force();
                    foreach (var m in Entities.Mates) if (Revive(m)) n++;
                    Toast.Info(L.S("Compagnons relevés", "Companions revived"), n.ToString(), "croix");
                });
            Mods.Toggle("guardian", "bouclier", "Ange gardien", "Guardian angel",
                "Relève aussitôt quiconque tombe.", "Instantly revives anyone who falls.")
                .Tick(Every("guardian", 2f, () => { foreach (var m in Entities.Mates) Revive(m); }));
            Mods.Act("gomate", "epingle", "Rejoindre le plus proche", "Join the nearest",
                "Téléportation auprès d'un compagnon.", "Teleports you next to a companion.", () =>
                {
                    Entities.Mate best = null;
                    float d = float.MaxValue;
                    foreach (var m in Entities.Mates)
                        if (m.Tr != null && Dist(m.Tr.position) < d) { d = Dist(m.Tr.position); best = m; }
                    if (best == null) { Toast.Show(L.S("Tu es seul ici", "You are alone here"), "", ToastKind.Warn, "groupe"); return; }
                    Join(best);
                });
            Mods.Act("gift", "caisse", "Colis pour tous", "Care package",
                "Pose soins et vivres aux pieds de chaque joueur.", "Drops meds and food at every player's feet.", () =>
                {
                    Package(Game.Pos);
                    foreach (var m in Entities.Mates) if (m.Tr != null) Package(m.Tr.position);
                    Toast.Info(L.S("Colis posés", "Packages dropped"), "", "caisse");
                });
        }

        public static bool Revive(Entities.Mate m)
        {
            try
            {
                if (m.Entity == null || !m.Entity.IsAttached()) return false;
                if (m.Entity.GetState<IPlayerState>().CurrentView != 7) return false;
                var meds = ItemDatabase.ItemByName("meds");
                var e = PlayerHealed.Create(GlobalTargets.Others);
                e.HealingItemId = meds != null ? meds._id : 0;
                e.HealTarget = m.Entity;
                e.Send();
                return true;
            }
            catch (Exception) { return false; }
        }

        public static void Join(Entities.Mate m)
        {
            if (m.Tr == null) return;
            Vector3 p = m.Tr.position - m.Tr.forward * 1.6f + Vector3.up * 0.4f;
            Travel.To(p, m.Name, Travel.IsCave(m.Tr.position), true);
        }

        private static void Package(Vector3 p)
        {
            string[] names = { "Meds", "Meds", "Soda", "Soda", "ChocolateBar" };
            for (int i = 0; i < names.Length; i++)
            {
                int id = ItemDatabase.ItemIdByName(names[i]);
                if (id <= 0) continue;
                ItemUtils.SpawnItem(id, p + new Vector3(Mathf.Cos(i * 1.3f), 0.6f, Mathf.Sin(i * 1.3f)) * 1.1f, Quaternion.identity);
            }
        }

        // =====================================================================================
        //  Histoire
        // =====================================================================================
        private static void Histoire()
        {
            Mods.On(Page.Histoire, "Partie", "Game");
            Mods.Choice("difficulty", "crane", "Difficulté", "Difficulty",
                "Change tout de suite, sans recommencer.", "Changes at once, without restarting.",
                new[] { L.T("Pacifique", "Peaceful"), L.T("Normale", "Normal"), L.T("Difficile", "Hard"), L.T("Survie difficile", "Hard survival") }, 1, i =>
                {
                    var d = new[] { TheForest.Commons.Enums.DifficultyModes.Peaceful, TheForest.Commons.Enums.DifficultyModes.Normal, TheForest.Commons.Enums.DifficultyModes.Hard, TheForest.Commons.Enums.DifficultyModes.HardSurvival };
                    GameSetup.SetDifficulty(d[i]);
                }).Host().Once();
            Mods.Choice("gametype", "maison", "Type de partie", "Game type",
                "Le mode créatif retire la survie et les ennemis.", "Creative mode removes survival and enemies.",
                new[] { L.T("Standard", "Standard"), L.T("Créatif", "Creative") }, 0, i =>
                {
                    GameSetup.SetGameType(i == 0 ? TheForest.Commons.Enums.GameTypes.Standard : TheForest.Commons.Enums.GameTypes.Creative);
                    Cheats.Creative = i == 1 || _creative.Active;
                    Cheats.NoSurvival = i == 1;
                }).Host().Once();
            Mods.Toggle("nosurvival", "coeur", "Sans survie", "No survival",
                "Le réglage du jeu : ni faim, ni soif, ni froid, ni noyade.", "The game's own setting: no hunger, thirst, cold or drowning.")
                .Tick(() => Cheats.NoSurvival = true).Exit(() => Cheats.NoSurvival = GameSetup.IsCreativeGame);

            Mods.On(Page.Histoire, "Progression", "Progress");
            Mods.Act("cavemap", "carte", "Révéler la carte", "Reveal the map",
                "Carte des grottes et de la surface complètes.", "Cave and surface maps completed.", RevealMap);
            Mods.Act("passengers", "avion", "Tous les passagers", "Every passenger",
                "Complète le manifeste de l'avion.", "Completes the plane manifest.", () =>
                {
                    var man = LocalPlayer.PassengerManifest;
                    if (man == null) return;
                    var found = AccessTools.Field(typeof(PassengerManifest), "_foundPassengersIds").GetValue(man) as List<int>;
                    int n = 0;
                    foreach (var p in PassengerDatabase.Instance._passengers)
                    {
                        if (found != null && found.Contains(p._id)) continue;
                        int num = PassengerDatabase.Instance.GetPassengerNum(p._id);
                        if (num < 0 || num >= man._foundGOs.Length) continue;
                        if (found != null) found.Add(p._id);
                        man._foundGOs[num].SetActive(true);
                        n++;
                    }
                    if (found != null)
                    {
                        AccessTools.Field(typeof(PassengerManifest), "_foundPassengersIdsCount").SetValue(man, found.Count);
                        man._countText.text = found.Count + "/" + man._foundGOs.Length;
                    }
                    Toast.Info(L.S("Manifeste complété", "Manifest completed"), "+" + n, "avion");
                }).Confirm("Les passagers seront marqués comme retrouvés dans cette partie.", "Passengers will be marked as found in this game.");
            Mods.Act("doors", "porte", "Ouvrir les portes scellées", "Open sealed doors",
                "Sas et portes à carte du laboratoire, si la zone est chargée.", "Airlocks and keycard doors of the lab, if the area is loaded.", () =>
                {
                    int n = 0;
                    foreach (var d in Object.FindObjectsOfType<AutomatedDoorSystem>()) { d.Unlock(); d.StartOpening(); n++; }
                    Toast.Info(L.S("Portes ouvertes", "Doors opened"), n.ToString(), "porte");
                }).Host();
            Mods.Act("effigies", "flamme", "Débloquer les effigies", "Unlock effigies",
                "Comme si ta santé mentale avait déjà chuté.", "As if your sanity had already dropped.", () =>
                {
                    LocalPlayer.SavedData.ReachedLowSanityThreshold.SetValue(true);
                    LocalPlayer.Tuts.ShowNewBuildingsAvailableTut();
                });
            Mods.Act("endbuilds", "couronne", "Constructions d'après-fin", "Post-ending buildings",
                "Celles qu'on gagne après le laboratoire.", "Those earned after the lab.", () =>
                {
                    LocalPlayer.SavedData.ExitedEndgame.SetValue(true);
                    Toast.Info(L.S("Constructions débloquées", "Buildings unlocked"), "", "couronne");
                });

            Mods.On(Page.Histoire, "Succès Steam", "Steam achievements");
            NoAchievements = Mods.Toggle("achprotect", "cadenas", "Protéger mes succès", "Protect my achievements",
                "Rien de ce que fait Canopée ne débloque de succès tant que c'est allumé.", "Nothing Canopée does unlocks achievements while this is on.").Anywhere().Setting(false);
            Mods.Act("achall", "trophee", "Débloquer tous les succès", "Unlock every achievement",
                "Modifie ton compte Steam, pour de bon.", "Changes your Steam account, for good.", () =>
                {
                    var f = AccessTools.Field(typeof(Achievements), "Data").GetValue(null) as AchievementData[];
                    int n = 0;
                    if (f != null)
                        foreach (var a in f)
                            if (a != null && !AccountInfo.IsAchievementUnlocked(a) && AccountInfo.UnlockAchievement(a)) n++;
                    Toast.Info(L.S("Succès débloqués", "Achievements unlocked"), n.ToString(), "trophee");
                }).Account().Confirm("Tous les succès de The Forest seront débloqués sur ton compte Steam. Canopée ne peut pas revenir en arrière.", "Every The Forest achievement will be unlocked on your Steam account. Canopée cannot undo this.");
        }

        private static void RevealMap()
        {
            var d = LocalPlayer.MapDrawer;
            if (d == null) d = Object.FindObjectOfType<CaveMapDrawer>();
            if (d == null) return;
            Fill(d._visitedAreas);
            Fill(d._worldVisitedAreas);
            if (d._colors != null)
            {
                for (int i = 0; i < d._colors.Length; i++) d._colors[i].a = 1f;
                try { Call(d, "Reload"); }
                catch (Exception) { }
            }
            Toast.Info(L.S("Carte révélée", "Map revealed"), "", "carte");
        }

        private static void Fill(bool[,] a)
        {
            if (a == null) return;
            for (int i = 0; i < a.GetLength(0); i++)
                for (int j = 0; j < a.GetLength(1); j++) a[i, j] = true;
        }

        [HarmonyPatch(typeof(AccountInfo), "UnlockAchievement")]
        private static class AchPatch
        {
            private static bool Prefix(ref bool __result)
            {
                if (NoAchievements == null || !NoAchievements.On) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(AccountInfo), "SetIntStat")]
        private static class AchStatPatch
        {
            private static bool Prefix(ref bool __result)
            {
                if (NoAchievements == null || !NoAchievements.On) return true;
                __result = false;
                return false;
            }
        }

        // =====================================================================================
        //  Fantaisie
        // =====================================================================================
        private static void Fantaisie()
        {
            Mods.On(Page.Fantaisie, "Corps", "Bodies");
            _headSize = Mods.Toggle("bigheads", "silhouette", "Grosses têtes", "Big heads",
                "Taille de la tête des ennemis.", "Size of enemies' heads.")
                .Slide(0.2f, 5f, 2.5f, 0.1f, "×{0:0.0}").Late(() => Each(e =>
                {
                    if (e.Ai != null && e.Ai.headJoint != null) e.Ai.headJoint.transform.localScale = Vector3.one * _headSize.Val;
                })).Exit(() => Each(e => { if (e.Ai != null && e.Ai.headJoint != null) e.Ai.headJoint.transform.localScale = Vector3.one; }));
            _playerSize = Mods.Toggle("mysize", "geant", "Ma taille", "My size",
                "Vois la forêt de très haut, ou au ras de l'herbe.", "See the forest from up high, or from the grass.")
                .Slide(0.3f, 5f, 2f, 0.1f, "×{0:0.0}")
                .Tick(() => LocalPlayer.Transform.localScale = Base.Scale * _playerSize.Val)
                .Exit(() => LocalPlayer.Transform.localScale = Base.Scale).Once();
            _drunk = Mods.Toggle("drunk", "ballon", "Roulis", "Sway",
                "La caméra tangue doucement.", "The camera sways gently.")
                .Slide(1f, 25f, 7f, 1f, "{0:0}°").Enter(Tilt.Hook).Exit(Tilt.Check);
            _flip = Mods.Toggle("flip", "retour", "Monde à l'envers", "Upside down",
                "Tout se retourne.", "Everything flips.").Enter(Tilt.Hook).Exit(Tilt.Check).Once();

            Mods.On(Page.Fantaisie, "Pouvoirs", "Powers");
            _lookFire = Mods.Toggle("lookfire", "flamme", "Regard de feu", "Fire gaze",
                "Ce que tu fixes s'embrase.", "What you stare at catches fire.").Host()
                .Tick(Every("lookfire", 0.25f, () => Gaze(70f, e => { if (e.Health != null) e.Health.Burn(); }, true)));
            _lookKill = Mods.Toggle("lookkill", "oeil", "Regard mortel", "Deadly gaze",
                "Les ennemis que tu fixes tombent.", "Enemies you stare at drop dead.").Host()
                .Tick(Every("lookkill", 0.2f, () => Gaze(80f, Kill, false)));
            _tele = Mods.Toggle("tele", "poing", "Télékinésie", "Telekinesis",
                "Clic molette maintenu : soulève bûches, valises et corps. Distance en mètres.", "Hold middle click: lift logs, suitcases and bodies. Distance in metres.")
                .Host().Slide(3f, 25f, 7f, 0.5f, "{0:0.#} m").Fixed(Telekinesis.Tick).Exit(Telekinesis.Drop);
            Mods.Act("push", "vent", "Onde de choc", "Shockwave",
                "Projette tout ce qui n'est pas fixé, sans te blesser.", "Throws everything loose, without hurting you.", () =>
                {
                    int n = 0;
                    foreach (var c in Physics.OverlapSphere(Game.Pos, 25f))
                    {
                        var rb = c.attachedRigidbody;
                        if (rb == null || rb.isKinematic || rb == LocalPlayer.Rigidbody || c.CompareTag("Player") || c.CompareTag("PlayerNet")) continue;
                        rb.AddExplosionForce(900f, Game.Pos + Vector3.down, 28f, 2.5f, ForceMode.Acceleration);
                        n++;
                    }
                    Toast.Info(L.S("Onde de choc", "Shockwave"), n + L.S(" objets", " objects"), "vent");
                }).Host();

            Mods.On(Page.Fantaisie, "Spectacle", "Show");
            Mods.Toggle("fireworks", "etoile", "Feux d'artifice", "Fireworks",
                "Des explosions haut dans le ciel.", "Explosions high in the sky.").Host().Once()
                .Tick(Every("fireworks", 0.7f, () =>
                {
                    if (LocalPlayer.IsInCaves) return;
                    Vector3 p = Game.Pos + LocalPlayer.Transform.forward * Random.Range(30f, 70f) + LocalPlayer.Transform.right * Random.Range(-40f, 40f);
                    p.y = Mathf.Max(Game.GroundY(p), Game.Pos.y) + Random.Range(38f, 60f);
                    Blast(p);
                }));
            Mods.Toggle("itemrain", "caisse", "Pluie d'objets", "Item rain",
                "Des trouvailles tombent du ciel. Objets par minute.", "Finds fall from the sky. Items per minute.")
                .Host().Once().Slide(10f, 240f, 60f, 10f, "{0:0}").Tick(ItemRain);
            Mods.Toggle("snow", "flocon", "Neige partout", "Snow everywhere",
                "Il neige même sur la plage.", "It snows even on the beach.")
                .Tick(Every("snow", 0.5f, () =>
                {
                    Scene.RainFollowGO.SetActive(true);
                    Scene.RainTypes.SnowHeavy.SetActive(true);
                }))
                .Exit(() => Scene.RainTypes.SnowHeavy.SetActive(false));
            Mods.Toggle("disco", "palette", "Boîte de nuit", "Disco",
                "Lampe et halo changent de couleur.", "Flashlight and glow change colour.")
                .Tick(() =>
                {
                    Color c = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.35f, 1f), 0.75f, 1f);
                    foreach (var t in Torches()) if (t._mainLight != null) t.SetColor(c);
                })
                .Exit(() => { foreach (var t in Torches()) if (t._mainLight != null) t.SetColor(t._torchBaseColor); });
            _torchColor = Mods.Choice("torchcolor", "ampoule", "Couleur de la lampe", "Flashlight colour",
                "Pour l'ambiance.", "For the mood.",
                new[] { L.T("D'origine", "Original"), L.T("Rouge", "Red"), L.T("Vert", "Green"), L.T("Bleu", "Blue"), L.T("Violet", "Purple"), L.T("Or", "Gold") }, 0, i =>
                {
                    var cs = new[] { Color.white, new Color(1f, 0.15f, 0.12f), new Color(0.25f, 1f, 0.3f), new Color(0.3f, 0.5f, 1f), new Color(0.75f, 0.3f, 1f), new Color(1f, 0.75f, 0.25f) };
                    foreach (var t in Torches()) if (t._mainLight != null) t.SetColor(i == 0 ? t._torchBaseColor : cs[i]);
                });
            _pitch = Mods.Toggle("pitch", "note", "Voix d'hélium", "Helium voices",
                "Hauteur de tous les sons.", "Pitch of every sound.")
                .Slide(0.4f, 2.2f, 1.45f, 0.05f, "×{0:0.00}").Tick(Every("pitch", 0.3f, () => SetPitch(_pitch.Val))).Exit(() => SetPitch(1f));
        }

        private static BatteryBasedLight[] Torches() { return LocalPlayer.GameObject.GetComponentsInChildren<BatteryBasedLight>(true); }

        private static void SetPitch(float v)
        {
            if (FMOD_StudioSystem.instance == null || FMOD_StudioSystem.instance.LowLevelSystem == null) return;
            FMOD.ChannelGroup g;
            if (FMOD_StudioSystem.instance.LowLevelSystem.getMasterChannelGroup(out g) == FMOD.RESULT.OK && g != null) g.setPitch(v);
        }

        private static void Gaze(float dist, Action<Entities.Enemy> a, bool trees)
        {
            if (!Game.Playing || Shell.Open) return;
            Transform cam = LocalPlayer.MainCamTr;
            Each(e =>
            {
                Vector3 d = e.Pos + Vector3.up * e.Height * 0.55f - cam.position;
                if (d.magnitude < dist && Vector3.Angle(cam.forward, d) < Mathf.Max(2.2f, 160f / Mathf.Max(8f, d.magnitude) * 0.35f)) a(e);
            });
            if (!trees) return;
            RaycastHit hit;
            if (Game.Aim(out hit, dist)) hit.collider.SendMessage("Burn", SendMessageOptions.DontRequireReceiver);
        }

        private static float _nextRain;
        private static List<Item> _rainPool;

        private static void ItemRain()
        {
            if (Time.time < _nextRain || !Game.Playing) return;
            _nextRain = Time.time + 60f / Mods.Get("itemrain").Val;
            if (_rainPool == null)
            {
                _rainPool = new List<Item>();
                foreach (var it in ItemDatabase.Items)
                    if (it._pickupPrefab != null && it._maxAmount >= 0 && !it.MatchType(Item.Types.Story)) _rainPool.Add(it);
            }
            if (_rainPool.Count == 0) return;
            Vector2 c = Random.insideUnitCircle * 9f;
            Vector3 p = Game.Pos + new Vector3(c.x, 9f, c.y);
            ItemUtils.SpawnItem(_rainPool[Random.Range(0, _rainPool.Count)]._id, p, Random.rotation);
        }

        private static class Telekinesis
        {
            private static Rigidbody _rb;
            private static bool _gravity;

            public static void Tick()
            {
                bool held = UnityEngine.Input.GetMouseButton(2) && Game.Playing && !Shell.Open;
                if (!held) { Drop(); return; }
                Transform cam = LocalPlayer.MainCamTr;
                if (_rb == null)
                {
                    foreach (var h in Physics.SphereCastAll(cam.position, 0.5f, cam.forward, 45f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        var rb = h.rigidbody;
                        if (rb == null || rb == LocalPlayer.Rigidbody || rb.transform.root == LocalPlayer.Transform.root || rb.CompareTag("PlayerNet")) continue;
                        if (rb.isKinematic) continue;
                        _rb = rb;
                        _gravity = rb.useGravity;
                        rb.useGravity = false;
                        break;
                    }
                }
                if (_rb == null) return;
                Vector3 target = cam.position + cam.forward * _tele.Val;
                _rb.velocity = Vector3.ClampMagnitude((target - _rb.worldCenterOfMass) * 9f, 45f);
                _rb.angularVelocity *= 0.9f;
            }

            public static void Drop()
            {
                if (_rb != null) _rb.useGravity = _gravity;
                _rb = null;
            }
        }

        /// <summary>Penche l'image juste le temps du rendu.</summary>
        private static class Tilt
        {
            private static bool _hooked, _done;
            private static Quaternion _saved;

            public static void Hook()
            {
                if (_hooked) return;
                _hooked = true;
                Camera.onPreCull += Pre;
                Camera.onPostRender += Post;
            }

            public static void Check()
            {
                if (!_hooked || _drunk.On || _flip.On) return;
                _hooked = false;
                Camera.onPreCull -= Pre;
                Camera.onPostRender -= Post;
            }

            private static void Pre(Camera c)
            {
                if (!Game.InWorld || c != LocalPlayer.MainCam) return;
                float roll = 0f, pitch = 0f;
                if (_drunk.Active)
                {
                    roll += Mathf.Sin(Time.time * 0.9f) * _drunk.Val;
                    pitch += Mathf.Sin(Time.time * 0.63f + 1f) * _drunk.Val * 0.3f;
                }
                if (_flip.Active) roll += 180f;
                if (roll == 0f && pitch == 0f) return;
                _saved = c.transform.rotation;
                c.transform.rotation = _saved * Quaternion.Euler(pitch, 0f, roll);
                _done = true;
            }

            private static void Post(Camera c)
            {
                if (!_done || c != LocalPlayer.MainCam) return;
                _done = false;
                c.transform.rotation = _saved;
            }
        }

        // =====================================================================================
        //  Réglages
        // =====================================================================================
        private static void Reglages()
        {
            Mods.On(Page.Reglages, "Comportement", "Behaviour");
            Mods.Toggle("keepon", "disque", "Garder mes mods allumés", "Keep my mods on",
                "Retrouve tes mods tels quels au prochain lancement.", "Find your mods as you left them next time.").Anywhere()
                .Enter(() => Store.KeepOn = true).Exit(() => Store.KeepOn = false);
            Mods.Toggle("pauseopen", "pause", "Pause quand le menu est ouvert", "Pause while the menu is open",
                "En solo, le monde attend que tu refermes.", "In single player, the world waits until you close it.").Anywhere()
                .Enter(() => GameInput.PauseOnOpen = true).Exit(() => GameInput.PauseOnOpen = false);
            Mods.Toggle("quiet", "fermer", "Masquer les messages", "Hide messages",
                "Plus d'annonces en haut de l'écran, sauf problème.", "No more notices at the top, except problems.").Anywhere()
                .Enter(() => Toast.Enabled = false).Exit(() => Toast.Enabled = true);
            Mods.Choice("lang", "livre", "Langue", "Language",
                "De l'interface de Canopée.", "Of the Canopée interface.",
                new[] { L.T("Français", "Français"), L.T("English", "English") }, 0, i => Settings.SetLanguage(i == 0)).Anywhere();
        }
    }
}

using System.Reflection;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using TheForest.Utils;
using TheForest.Utils.Settings;
using UnityEngine;
using Scene = TheForest.Utils.Scene;
using TfInput = TheForest.Utils.Input;

namespace Canopee
{
    internal static partial class Definitions
    {
        public static Mod Fly, NoClip, FreeCam;
        private static Mod _run, _walk, _crouch, _swim, _jump, _gravity, _waterWalk, _raft;

        private static readonly FieldInfo StoreMaxVelocity = AccessTools.Field(typeof(FirstPersonCharacter), "storeMaxVelocity");
        private static readonly FieldInfo GetSlopeLimit = AccessTools.Field(typeof(FirstPersonCharacter), "getSlopeLimit");

        private static FirstPersonCharacter Fp { get { return LocalPlayer.FpCharacter; } }

        private static void Mouvement()
        {
            Mods.On(Page.Mouvement, "Vitesse", "Speed");
            _run = Mods.Toggle("run", "vitesse", "Vitesse de course", "Run speed",
                "Multiplie ta vitesse quand tu cours.", "Scales your speed while running.")
                .Star().Slide(0.5f, 12f, 2f, 0.1f, "×{0:0.0}").Tick(() => { Fp.runSpeed = Base.Run * _run.Val; LiftCap(); }).Exit(() => { Fp.runSpeed = Base.Run; LiftCap(); });
            _walk = Mods.Toggle("walk", "pas", "Vitesse de marche", "Walk speed",
                "Multiplie ta vitesse de marche.", "Scales your walking speed.")
                .Slide(0.5f, 12f, 1.5f, 0.1f, "×{0:0.0}").Tick(() => { Fp.walkSpeed = Base.Walk * _walk.Val; Fp.strafeSpeed = Base.Strafe * _walk.Val; LiftCap(); })
                .Exit(() => { Fp.walkSpeed = Base.Walk; Fp.strafeSpeed = Base.Strafe; LiftCap(); });
            _crouch = Mods.Toggle("crouch", "silhouette", "Vitesse accroupi", "Crouch speed",
                "Avance vite sans te faire voir.", "Move fast without being seen.")
                .Slide(0.5f, 12f, 2f, 0.1f, "×{0:0.0}").Tick(() => Fp.crouchSpeed = Base.Crouch * _crouch.Val).Exit(() => Fp.crouchSpeed = Base.Crouch);
            _swim = Mods.Toggle("swim", "nage", "Vitesse de nage", "Swim speed",
                "En surface et en plongée.", "On the surface and diving.")
                .Slide(0.5f, 12f, 2.5f, 0.1f, "×{0:0.0}").Tick(() =>
                {
                    Fp.swimmingSpeed = Base.Swim * _swim.Val;
                    Fp.maxSwimVelocity = 3f * _swim.Val;
                    if (Fp.swimming || Fp.Diving) Fp.maxDiveVelocity = 7f * _swim.Val;
                    LiftCap();
                }).Exit(() => { Fp.swimmingSpeed = Base.Swim; Fp.maxSwimVelocity = 3f; Fp.maxDiveVelocity = 7f; LiftCap(); });
            Mods.Toggle("slopes", "mur", "Pentes sans effort", "Any slope",
                "Monte les pentes les plus raides sans glisser.", "Climb the steepest slopes without sliding.")
                .Tick(() => { GetSlopeLimit.SetValue(Fp, 89f); Fp.extremeAngleGroundedLimit = 89f; Fp.onSlipperySlope = false; })
                .Exit(() => { GetSlopeLimit.SetValue(Fp, Base.Slope); Fp.extremeAngleGroundedLimit = Base.Slope; });
            Mods.Toggle("sand", "flocon", "Ni sable ni neige", "No sand, no snow",
                "Le sable et la neige ne te ralentissent plus.", "Sand and snow no longer slow you down.")
                .Tick(() => { GameSettings.Survival.SandWalkSpeedRatio = 1f; GameSettings.Survival.SnowWalkSpeedRatio = 1f; })
                .Exit(() => GameSettings.Survival.Refresh());
            Mods.Toggle("unslow", "griffe", "Jamais ralenti", "Never slowed",
                "Les ennemis collés à toi ne te freinent plus.", "Enemies close to you no longer slow you down.")
                .Tick(() =>
                {
                    Fp.hitByEnemy = false;
                    Fp.setNearEnemyVelocity = false;
                    if (Fp.doingClampInput && !Fp.jumping) { Fp.doingClampInput = false; Fp.clampInputVal = 1f; }
                });

            Mods.On(Page.Mouvement, "Saut et gravité", "Jump and gravity");
            _jump = Mods.Toggle("jump", "saut", "Super saut", "Super jump",
                "Multiplie la hauteur de tes sauts.", "Scales how high you jump.")
                .Slide(1f, 40f, 4f, 0.5f, "×{0:0.#}").Tick(() => { Fp.jumpHeight = Base.Jump * _jump.Val; LiftCap(); }).Exit(() => { Fp.jumpHeight = Base.Jump; LiftCap(); });
            Mods.Toggle("airjump", "plume", "Sauts en l'air", "Air jumps",
                "Saute autant de fois que tu veux avant de toucher le sol.", "Jump as many times as you want before landing.")
                .Tick(() =>
                {
                    if (!Game.Playing || Fp.Grounded || Fp.swimming || Fp.Diving || Fly.Active || !TfInput.GetButtonDown("Jump")) return;
                    var v = Fp.rb.velocity;
                    v.y = Mathf.Sqrt(2f * Fp.jumpHeight * Mathf.Max(0.5f, Fp.gravity));
                    Fp.rb.velocity = v;
                    Fp.jumpingTimer = 0f;
                    LocalPlayer.Sfx.PlayJumpSound();
                });
            Mods.Toggle("bunny", "saut", "Saut continu", "Bunny hop",
                "Garde Saut enfoncé pour enchaîner.", "Hold Jump to chain jumps.")
                .Tick(() =>
                {
                    if (!Game.Playing || !Fp.Grounded || Fp.swimming || Fly.Active || !TfInput.GetButton("Jump") || Fp.crouching) return;
                    var v = Fp.rb.velocity;
                    if (v.y > 1f) return;
                    v.y = Mathf.Sqrt(2f * Fp.jumpHeight * Mathf.Max(0.5f, Fp.gravity));
                    Fp.rb.velocity = v;
                });
            _gravity = Mods.Toggle("gravity", "lune", "Gravité", "Gravity",
                "0,16 : la Lune. 2 : une planète lourde.", "0.16: the Moon. 2: a heavy planet.")
                .Slide(0.02f, 3f, 0.3f, 0.02f, "×{0:0.00}").Tick(() => Fp.gravity = Base.Gravity * _gravity.Val).Exit(() => Fp.gravity = Base.Gravity);
            Mods.Toggle("feather", "plume", "Chute de plume", "Feather fall",
                "Vitesse de chute maximale, en m/s.", "Maximum fall speed, in m/s.")
                .Slide(1f, 20f, 4f, 0.5f, "{0:0.#}").Fixed(() =>
                {
                    var v = Fp.rb.velocity;
                    float max = Mods.Get("feather").Val;
                    if (v.y < -max && !Fp.Diving) { v.y = -max; Fp.rb.velocity = v; Fp.jumpingTimer = 0f; }
                });

            Mods.On(Page.Mouvement, "Vol", "Flight");
            Fly = Mods.Toggle("fly", "vol", "Vol libre", "Free flight",
                "Regarde où tu veux aller. Saut : monter. Accroupi : descendre. Course : plus vite.", "Look where you want to go. Jump: up. Crouch: down. Run: faster.")
                .Star().Slide(3f, 150f, 20f, 1f, "{0:0} m/s").Once()
                .Enter(() => { Fp.allowFallDamage = false; })
                .Exit(() =>
                {
                    Fp.rb.velocity = Vector3.zero;
                    Fp.rb.detectCollisions = true;
                    Fp.allowFallDamage = false;
                    Fp.jumpingTimer = 0f;
                    if (NoClip.On) NoClip.Set(false);
                });
            NoClip = Mods.Toggle("noclip", "fantome", "Traverser les murs", "Walk through walls",
                "Vole à travers tout : rochers, murs, sol. Te replace proprement à l'arrêt.", "Fly through everything: rocks, walls, ground. Puts you back cleanly when off.")
                .Once()
                .Enter(() => { if (!Fly.On) Fly.Set(true); })
                .Tick(() => { if (Fp.rb.detectCollisions) Fp.rb.detectCollisions = false; })
                .Exit(() => { Fp.rb.detectCollisions = true; Travel.FixCave(); if (Fly.On) Fly.Set(false); });

            Mods.On(Page.Mouvement, "Téléportation", "Teleport");
            Mods.Act("tpaim", "viseur", "Aller où je vise", "Go where I aim",
                "Jusqu'à 1500 m. À mettre sur une touche.", "Up to 1500 m. Best on a key.", () =>
                {
                    RaycastHit hit;
                    if (!Game.Aim(out hit, 1500f))
                    {
                        Toast.Show(L.S("Rien à viser", "Nothing to aim at"), "", ToastKind.Warn, "viseur");
                        return;
                    }
                    Vector3 p = hit.point + hit.normal * 1.2f;
                    p.y = hit.point.y + (hit.normal.y > 0.4f ? Travel.Feet + 0.2f : Mathf.Max(0.6f, hit.normal.y * 2f));
                    Travel.To(p, null, LocalPlayer.IsInCaves || Travel.IsCave(p), true);
                }).Star();
            Mods.Act("tpback", "retour", "Revenir en arrière", "Go back",
                "Annule la dernière téléportation.", "Undoes the last teleport.", () =>
                {
                    if (!Travel.GoBack()) Toast.Show(L.S("Aucun retour possible", "Nowhere to go back to"), "", ToastKind.Warn, "retour");
                });
            Mods.Act("tpmark", "drapeau", "Poser un repère ici", "Drop a mark here",
                "Tu le retrouveras sur la carte.", "You will find it on the map.", () =>
                {
                    var m = Travel.AddMark(Game.Pos, null);
                    Toast.Info(m.Name, L.S("Repère posé", "Mark dropped"), "drapeau");
                });
            Mods.Act("tplast", "epingle", "Aller au dernier repère", "Go to the last mark",
                "Le dernier posé.", "The most recent one.", () =>
                {
                    if (Travel.Marks.Count == 0) { Toast.Show(L.S("Aucun repère", "No mark yet"), "", ToastKind.Warn, "epingle"); return; }
                    var m = Travel.Marks[Travel.Marks.Count - 1];
                    Travel.To(m.Pos + Vector3.up * 0.3f, m.Name);
                });
            Mods.Act("tpup", "haut", "Remonter à la surface", "Up to the surface",
                "Sors d'une grotte ou d'un trou, juste au-dessus.", "Leave a cave or a hole, straight up.", () =>
                {
                    Vector3 p = Game.Pos;
                    Travel.ToGround(p.x, p.z, L.S("Surface", "Surface"));
                });
            Mods.Act("dash", "vitesse", "Ruée", "Dash",
                "Te propulse dans la direction du regard. À mettre sur une touche.", "Launches you where you look. Best on a key.", () =>
                {
                    StoreMaxVelocity.SetValue(Fp, 60f);
                    Fp.allowFallDamage = false;
                    Fp.jumpingTimer = 0f;
                    Fp.rb.velocity = Game.Cam.forward * 34f + Vector3.up * 6f;
                });
            Mods.Act("unstuck", "ancre", "Me débloquer", "Unstick me",
                "Rend les commandes si ton personnage ne répond plus.", "Gives control back if your character is stuck.", () =>
                {
                    Fp.enabled = true;
                    Fp.Locked = false;
                    Fp.MovementLocked = false;
                    Fp.CanJump = true;
                    Fp.Sitting = false;
                    Fp.jumpCoolDown = false;
                    Fp.rb.isKinematic = false;
                    Fp.rb.detectCollisions = true;
                    Fp.capsule.enabled = true;
                    LocalPlayer.MainRotator.enabled = true;
                    LocalPlayer.CamRotator.enabled = true;
                    LocalPlayer.MainRotator.lockRotation = false;
                    LocalPlayer.CamRotator.lockRotation = false;
                    LocalPlayer.AnimControl.lockGravity = false;
                    LocalPlayer.AnimControl.useRootMotion = false;
                    LocalPlayer.Inventory.enabled = true;
                    LocalPlayer.HitReactions.disableControllerFreeze();
                    TfInput.SetState(TheForest.Utils.InputState.Locked, false);
                    LocalPlayer.Transform.position += Vector3.up * 1.5f;
                    Travel.FixCave();
                });

            Mods.On(Page.Mouvement, "Eau et véhicules", "Water and vehicles");
            _waterWalk = Mods.Toggle("waterwalk", "nage", "Marcher sur l'eau", "Walk on water",
                "Lacs, rivières et océan te portent.", "Lakes, rivers and the ocean carry you.")
                .Fixed(WaterWalk.Tick).Exit(WaterWalk.Stop);
            _raft = Mods.Toggle("raft", "bateau", "Radeau rapide", "Fast raft",
                "Vitesse des radeaux et bateaux que tu diriges.", "Speed of rafts and boats you steer.")
                .Slide(1f, 15f, 4f, 0.5f, "×{0:0.#}");
            Mods.Toggle("sledfree", "buche", "Traîneau léger", "Light sled",
                "Tu cours à pleine vitesse en poussant un traîneau.", "Run at full speed while pushing a sled.")
                .Tick(() => { if (Fp.PushingSled) { Fp.walkSpeed = Base.Run; Fp.enforceHighDrag = false; } })
                .Exit(() => Fp.walkSpeed = Base.Walk);
        }

        /// <summary>Le jeu plafonne la vitesse : on relève ce plafond selon les mods allumés.</summary>
        private static void LiftCap()
        {
            float top = Base.MaxVel;
            if (_run.Active) top = Mathf.Max(top, Base.Run * _run.Val * 1.4f);
            if (_walk.Active) top = Mathf.Max(top, Base.Walk * _walk.Val * 1.4f);
            if (_swim.Active) top = Mathf.Max(top, Base.Swim * _swim.Val * 2.5f);
            if (_jump.Active) top = Mathf.Max(top, Mathf.Sqrt(2f * Fp.jumpHeight * Base.Gravity) * 1.2f);
            StoreMaxVelocity.SetValue(Fp, top);
            Fp.maxVelocityChange = Mathf.Max(Base.MaxVelChange, top * 0.6f);
        }

        // --- vol -----------------------------------------------------------------------------
        [HarmonyPatch(typeof(FirstPersonCharacter), "FixedUpdate")]
        private static class FlyPatch
        {
            private static bool Prefix(FirstPersonCharacter __instance)
            {
                if (Fly == null || !Fly.Active) return true;
                if (!Game.Playing || __instance.Locked || __instance.SailingRaft || LocalPlayer.AnimControl.onRope) return true;
                Transform cam = LocalPlayer.MainCamTr;
                Vector3 d = cam.forward * TfInput.GetAxis("Vertical") + cam.right * TfInput.GetAxis("Horizontal");
                if (TfInput.GetButton("Jump")) d += Vector3.up;
                if (TfInput.GetButton("Crouch")) d += Vector3.down;
                d = Vector3.ClampMagnitude(d, 1f);
                float speed = Fly.Val * (TfInput.GetButton("Run") ? 2.5f : 1f);
                var rb = __instance.rb;
                rb.velocity = Vector3.Lerp(rb.velocity, d * speed, 1f - Mathf.Exp(-12f * Time.fixedDeltaTime));
                __instance.allowFallDamage = false;
                __instance.jumping = false;
                __instance.jumpingTimer = 0f;
                __instance.prevGrounded = true;
                return false;
            }
        }

        // accroupi sert à descendre : on évite la pose accroupie pendant le vol
        [HarmonyPatch(typeof(FirstPersonCharacter), "GetCrouchInput")]
        private static class FlyCrouchPatch
        {
            private static bool Prefix(ref bool __result)
            {
                if (Fly == null || !Fly.Active) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(FirstPersonCharacter), "GetJumpInput")]
        private static class FlyJumpPatch
        {
            private static bool Prefix(ref bool __result)
            {
                if (Fly == null || !Fly.Active) return true;
                __result = false;
                return false;
            }
        }

        // --- radeaux -------------------------------------------------------------------------
        [HarmonyPatch(typeof(RaftPush), "Update")]
        private static class RaftPatch
        {
            private static readonly System.Collections.Generic.Dictionary<int, float> Orig = new System.Collections.Generic.Dictionary<int, float>();

            private static void Prefix(RaftPush __instance)
            {
                int id = __instance.GetInstanceID();
                float o;
                if (!Orig.TryGetValue(id, out o))
                {
                    if (!_raft.On) return;
                    o = __instance._speed;
                    Orig[id] = o;
                }
                __instance._speed = _raft.Active ? o * _raft.Val : o;
            }
        }

        // --- marcher sur l'eau ---------------------------------------------------------------
        private static class WaterWalk
        {
            private static GameObject _go;
            private static float _level = float.MinValue, _seen;

            public static void Tick()
            {
                var b = LocalPlayer.Buoyancy;
                Vector3 p = LocalPlayer.Transform.position;
                if (Fp.Diving || NoClip.Active || Fly.Active || LocalPlayer.AnimControl.onRaft) { Hide(); return; }
                if (b != null && b.InWater && b.WaterLevel > -9000f)
                {
                    _level = b.WaterLevel;
                    _seen = Time.time;
                    if (p.y - Travel.Feet < _level - 0.4f)
                    {
                        // remonter en douceur à la surface
                        var v = Fp.rb.velocity;
                        v.y = Mathf.Max(v.y, 7f);
                        Fp.rb.velocity = v;
                    }
                }
                if (_level < -9000f || p.y - _level > 25f || p.y < _level - 12f) { Hide(); return; }
                if (Time.time - _seen > 0.6f)
                {
                    RaycastHit hit;
                    int water = LayerMask.GetMask("Water");
                    if (Physics.Raycast(new Vector3(p.x, p.y + 1f, p.z), Vector3.down, out hit, 30f, water, QueryTriggerInteraction.Collide)) { _seen = Time.time; }
                    else if (Time.time - _seen > 2.5f) { _level = float.MinValue; Hide(); return; }
                }
                if (_go == null)
                {
                    _go = new GameObject("CanopeeEau");
                    Object.DontDestroyOnLoad(_go);
                    var box = _go.AddComponent<BoxCollider>();
                    box.size = new Vector3(24f, 1f, 24f);
                }
                if (!_go.activeSelf) _go.SetActive(true);
                _go.transform.position = new Vector3(p.x, _level + 0.12f - 0.5f, p.z);
            }

            private static void Hide() { if (_go != null && _go.activeSelf) _go.SetActive(false); }

            public static void Stop()
            {
                _level = float.MinValue;
                Hide();
            }
        }
    }
}

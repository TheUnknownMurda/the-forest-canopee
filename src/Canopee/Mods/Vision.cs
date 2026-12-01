using System;
using System.Collections.Generic;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using TheForest.Items.World;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.PostProcessing;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Scene = TheForest.Utils.Scene;

namespace Canopee
{
    internal static partial class Definitions
    {
        public static Mod EspEnemy, EspAnimal, EspMate, EspItem, EspCase, EspCave, EspHome, EspMark, EspDist, EspBox, EspLine, EspHealth;
        public static Mod Radar, RadarRange, Glow, Alert, Cross, Info, Fps, Compass;
        private static Mod _bright, _halo, _torch, _fov, _zoom, _third, _freeSpeed;

        private static void Vision()
        {
            Mods.On(Page.Vision, "Repères", "Markers");
            EspEnemy = Mods.Toggle("espenemy", "crane", "Ennemis", "Enemies",
                "Nom, distance et santé, à travers tout.", "Name, distance and health, through everything.").Star();
            EspAnimal = Mods.Toggle("espanimal", "cerf", "Animaux", "Animals",
                "Le gibier et les prédateurs alentour.", "Game and predators around you.");
            EspMate = Mods.Toggle("espmate", "groupe", "Compagnons", "Companions",
                "Les autres joueurs de la coop.", "The other co-op players.");
            EspItem = Mods.Toggle("espitem", "caisse", "Objets au sol", "Items on the ground",
                "Ce qui peut être ramassé à 60 m.", "What can be picked up within 60 m.");
            EspCase = Mods.Toggle("espcase", "sac", "Valises", "Suitcases",
                "Celles qui restent à ouvrir.", "Those still to be opened.");
            EspCave = Mods.Toggle("espcave", "grotte", "Entrées de grottes", "Cave entrances",
                "Leur numéro, jusqu'à un kilomètre.", "Their number, up to one kilometre away.");
            EspHome = Mods.Toggle("esphome", "maison", "Abris et feux", "Shelters and fires",
                "Retrouve toujours ton camp.", "Always find your camp.");
            EspMark = Mods.Toggle("espmark", "drapeau", "Mes repères", "My marks",
                "Ceux que tu as posés sur la carte.", "Those you dropped on the map.");
            EspDist = Mods.Value("espdist", "viseur", "Distance maximale", "Maximum distance",
                "Pour les ennemis, les animaux et les valises.", "For enemies, animals and suitcases.", 20f, 600f, 180f, 10f, "{0:0} m", null).Anywhere();

            Mods.On(Page.Vision, "Style des repères", "Marker style");
            EspBox = Mods.Toggle("espbox", "cadre", "Cadres", "Frames",
                "Un cadre autour des ennemis et des animaux.", "A frame around enemies and animals.").Anywhere().Setting(false);
            EspHealth = Mods.Toggle("esphealth", "coeur", "Barres de santé", "Health bars",
                "La santé des ennemis repérés.", "The health of marked enemies.").Anywhere().Setting(true);
            EspLine = Mods.Toggle("espline", "viseur", "Lignes", "Lines",
                "Un trait depuis le bas de l'écran.", "A line from the bottom of the screen.").Anywhere().Setting(false);
            Glow = Mods.Toggle("glow", "silhouette", "Silhouettes", "Silhouettes",
                "Les corps se voient à travers les murs.", "Bodies show through walls.")
                .Tick(Every("glow", 0.2f, Silhouettes.Update)).Exit(Silhouettes.Clear);
            Radar = Mods.Toggle("radar", "radar", "Radar", "Radar",
                "Ennemis, animaux et compagnons autour de toi. Portée en mètres.", "Enemies, animals and companions around you. Range in metres.")
                .Slide(25f, 250f, 80f, 5f, "{0:0} m");
            Alert = Mods.Toggle("alert", "alerte", "Alerte d'approche", "Proximity alert",
                "Le bord de l'écran rougit du côté de la menace.", "The screen edge reddens on the side of the threat.")
                .Slide(10f, 80f, 30f, 5f, "{0:0} m");

            Mods.On(Page.Vision, "Lumière", "Light");
            _bright = Mods.Toggle("bright", "ampoule", "Pleine lumière", "Full bright",
                "Éclaire la nuit et les grottes comme en plein jour.", "Lights up nights and caves like daytime.")
                .Star().Slide(0.1f, 3f, 0.8f, 0.05f, "{0:0.00}").Tick(() => Lights.Sun(_bright.Val)).Exit(() => Lights.Sun(0f));
            _halo = Mods.Toggle("halo", "soleil", "Halo personnel", "Personal glow",
                "Une lumière douce te suit. Portée en mètres.", "A soft light follows you. Range in metres.")
                .Slide(5f, 120f, 30f, 5f, "{0:0} m").Tick(() => Lights.Halo(_halo.Val)).Exit(() => Lights.Halo(0f));
            _torch = Mods.Toggle("torch", "eclair", "Lampe puissante", "Strong flashlight",
                "Intensité, portée et largeur du faisceau.", "Intensity, range and width of the beam.")
                .Slide(1f, 8f, 3f, 0.25f, "×{0:0.##}").Tick(Every("torch", 0.25f, () => Lights.Torch(_torch.Val))).Exit(() => Lights.Torch(1f));
            Mods.Toggle("nofog", "brume", "Sans brume", "No fog",
                "L'horizon se dégage.", "Clears the horizon.")
                .Tick(() => { Scene.Atmosphere.FogCurrent = 60000f; Scene.Atmosphere.FogStartDistance = 5000f; })
                .Exit(() => { Scene.Atmosphere.FogCurrent = 1500f; Scene.Atmosphere.FogStartDistance = 0f; });

            Mods.On(Page.Vision, "Écran", "Screen");
            Mods.Toggle("clearview", "oeil", "Vue nette", "Clear view",
                "Sans sang, givre, gris, flou, grain ni vignette.", "No blood, frost, grey, blur, grain or vignette.")
                .Tick(ClearView).Exit(RestoreView);
            Mods.Toggle("noshake", "ancre", "Sans tremblements", "No camera shake",
                "La caméra reste stable quoi qu'il arrive.", "The camera stays steady whatever happens.")
                .Tick(Every("noshake", 0.1f, () => LocalPlayer.CamFollowHead.stopAllCameraShake()));
            Cross = Mods.Choice("cross", "viseur", "Réticule", "Crosshair",
                "Toujours au centre de l'écran.", "Always in the centre of the screen.",
                new[] { L.T("Aucun", "None"), L.T("Point", "Dot"), L.T("Croix", "Cross"), L.T("Cercle", "Circle") }, 0, null).Anywhere();
            Info = Mods.Toggle("info", "info", "Carnet de bord", "Logbook",
                "Jour, heure, position, altitude et menaces.", "Day, time, position, altitude and threats.");
            Compass = Mods.Toggle("compass", "boussole", "Boussole", "Compass",
                "Un ruban d'azimut en haut de l'écran.", "A bearing ribbon at the top of the screen.");
            Fps = Mods.Toggle("fps", "vitesse", "Images par seconde", "Frames per second",
                "Dans le coin de l'écran.", "In the corner of the screen.").Anywhere();
            Mods.Toggle("nohud", "ecran", "Masquer l'interface du jeu", "Hide the game HUD",
                "Pour de belles captures.", "For nice screenshots.")
                .Tick(() => { if (Scene.HudGui.GuiCamC != null && Scene.HudGui.GuiCamC.enabled) Scene.HudGui.GuiCamC.enabled = false; })
                .Exit(() => { if (Scene.HudGui.GuiCamC != null) Scene.HudGui.GuiCamC.enabled = true; }).Once();

            Mods.On(Page.Vision, "Caméra", "Camera");
            _fov = Mods.Toggle("fov", "photo", "Champ de vision", "Field of view",
                "En degrés.", "In degrees.").Slide(30f, 140f, 95f, 1f, "{0:0}°")
                .Late(() => { if (PlayerPreferences.CanUpdateFov) LocalPlayer.MainCam.fieldOfView = _fov.Val; })
                .Exit(() => LocalPlayer.MainCam.fieldOfView = PlayerPreferences.Fov);
            _zoom = Mods.Toggle("zoom", "loupe", "Longue-vue", "Spyglass",
                "Maintiens le clic molette. Champ de vision en degrés.", "Hold middle click. Field of view in degrees.")
                .Slide(3f, 40f, 15f, 1f, "{0:0}°").Late(() =>
                {
                    if (UnityEngine.Input.GetMouseButton(2) && Game.Playing && !Shell.Open) LocalPlayer.MainCam.fieldOfView = _zoom.Val;
                    else if (UnityEngine.Input.GetMouseButtonUp(2) && !_fov.Active) LocalPlayer.MainCam.fieldOfView = PlayerPreferences.Fov;
                });
            _third = Mods.Toggle("third", "camera", "Troisième personne", "Third person",
                "Recul de la caméra, en mètres.", "Camera distance, in metres.")
                .Slide(1f, 15f, 4f, 0.25f, "{0:0.0} m").Enter(CamRig.Hook).Exit(CamRig.Check);
            FreeCam = Mods.Toggle("freecam", "camera", "Caméra libre", "Free camera",
                "Ton corps reste là, ton regard s'envole. ZQSD, Espace, Ctrl, Maj.", "Your body stays, your eyes fly. WASD, Space, Ctrl, Shift.")
                .Slide(2f, 120f, 18f, 1f, "{0:0} m/s").Once().Enter(() => { CamRig.Hook(); CamRig.StartFree(); }).Tick(CamRig.FreeTick).Exit(CamRig.Check);
        }

        // --- vue nette -----------------------------------------------------------------------
        private static PostProcessingProfile _ppOwn;
        private static bool[] _ppOrig;

        private static void ClearView()
        {
            BleedBehavior.BloodAmount = 0f;
            if (St.FrostScript != null && St.FrostScript.enabled) St.FrostScript.enabled = false;
            var gray = LocalPlayer.MainCam.GetComponent<UnityStandardAssets.ImageEffects.Grayscale>();
            if (gray != null && gray.enabled) gray.enabled = false;
            var b = LocalPlayer.MainCam.GetComponent<PostProcessingBehaviour>();
            if (b == null || b.profile == null) return;
            var p = b.profile;
            if (_ppOwn != p)
            {
                _ppOwn = p;
                _ppOrig = new[] { p.motionBlur.enabled, p.depthOfField.enabled, p.grain.enabled, p.vignette.enabled, p.chromaticAberration.enabled };
            }
            p.motionBlur.enabled = false;
            p.depthOfField.enabled = false;
            p.grain.enabled = false;
            p.vignette.enabled = false;
            p.chromaticAberration.enabled = false;
        }

        private static void RestoreView()
        {
            if (_ppOwn != null && _ppOrig != null)
            {
                _ppOwn.motionBlur.enabled = _ppOrig[0];
                _ppOwn.depthOfField.enabled = _ppOrig[1];
                _ppOwn.grain.enabled = _ppOrig[2];
                _ppOwn.vignette.enabled = _ppOrig[3];
                _ppOwn.chromaticAberration.enabled = _ppOrig[4];
            }
            _ppOwn = null;
        }

        // --- lumières ------------------------------------------------------------------------
        private static class Lights
        {
            private static Light _sun, _halo;
            private static readonly Dictionary<BatteryBasedLight, float[]> Torches = new Dictionary<BatteryBasedLight, float[]>();

            public static void Sun(float v)
            {
                if (v <= 0f) { if (_sun != null) _sun.enabled = false; return; }
                if (_sun == null)
                {
                    _sun = new GameObject("CanopeeJour").AddComponent<Light>();
                    Object.DontDestroyOnLoad(_sun.gameObject);
                    _sun.type = LightType.Directional;
                    _sun.shadows = LightShadows.None;
                    _sun.renderMode = LightRenderMode.ForcePixel;
                    _sun.color = new Color(1f, 0.98f, 0.94f);
                }
                _sun.enabled = true;
                _sun.intensity = v;
                _sun.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(Vector3.down, LocalPlayer.MainCamTr.forward, 0.55f));
            }

            public static void Halo(float range)
            {
                if (range <= 0f) { if (_halo != null) _halo.enabled = false; return; }
                if (_halo == null)
                {
                    _halo = new GameObject("CanopeeHalo").AddComponent<Light>();
                    Object.DontDestroyOnLoad(_halo.gameObject);
                    _halo.type = LightType.Point;
                    _halo.shadows = LightShadows.None;
                    _halo.color = new Color(1f, 0.93f, 0.82f);
                }
                _halo.enabled = true;
                _halo.range = range;
                _halo.intensity = 1.3f;
                _halo.transform.position = Game.Pos + Vector3.up * 1.5f;
            }

            public static void Torch(float k)
            {
                foreach (var t in LocalPlayer.GameObject.GetComponentsInChildren<BatteryBasedLight>(true))
                {
                    if (t._mainLight == null) continue;
                    float[] o;
                    if (!Torches.TryGetValue(t, out o))
                    {
                        o = new[] { t._highBatteryIntensity, t._mainLight.range, t._mainLight.spotAngle };
                        Torches[t] = o;
                    }
                    t._highBatteryIntensity = o[0] * k;
                    t._mainLight.range = o[1] * Mathf.Lerp(1f, k, 0.8f);
                    t._mainLight.spotAngle = Mathf.Min(o[2] * Mathf.Lerp(1f, k, 0.22f), 130f);
                }
                if (k <= 1f) Torches.Clear();
            }
        }

        // --- silhouettes ---------------------------------------------------------------------
        private static class Silhouettes
        {
            private static CommandBuffer _cb;
            private static Camera _cam;
            private static readonly Dictionary<int, Material> Mats = new Dictionary<int, Material>();

            private static Material Mat(Color c)
            {
                int k = ((Color32)c).GetHashCode();
                k = Mathf.RoundToInt(c.r * 255f) << 16 | Mathf.RoundToInt(c.g * 255f) << 8 | Mathf.RoundToInt(c.b * 255f);
                Material m;
                if (Mats.TryGetValue(k, out m) && m != null) return m;
                m = new Material(Shader.Find("Hidden/Internal-Colored"));
                m.hideFlags = HideFlags.HideAndDontSave;
                m.SetInt("_SrcBlend", 5);
                m.SetInt("_DstBlend", 10);
                m.SetInt("_Cull", 2);
                m.SetInt("_ZWrite", 0);
                m.SetInt("_ZTest", 8);
                m.SetColor("_Color", new Color(c.r, c.g, c.b, 0.34f));
                Mats[k] = m;
                return m;
            }

            public static void Update()
            {
                var cam = LocalPlayer.MainCam;
                if (cam == null) return;
                if (_cb == null) _cb = new CommandBuffer { name = "Canopee silhouettes" };
                if (_cam != cam)
                {
                    Clear();
                    _cam = cam;
                    _cb = new CommandBuffer { name = "Canopee silhouettes" };
                    cam.AddCommandBuffer(CameraEvent.AfterImageEffects, _cb);
                }
                _cb.Clear();
                float max = EspDist.Val;
                Each(e =>
                {
                    if (Dist(e.Pos) > max) return;
                    if (e.Renderers == null) e.Renderers = Skins(e.Go);
                    Draw(e.Renderers, Mat(Hud.ColorOf(e.Kind)));
                });
                if (EspAnimal.On)
                    EachAnimal(a =>
                    {
                        if (Dist(a.Tr.position) > max) return;
                        if (a.Renderers == null) a.Renderers = Skins(a.Go);
                        Draw(a.Renderers, Mat(Hud.ColorOf(a.Kind)));
                    });
                for (int i = 0; i < Entities.Mates.Count; i++)
                    if (Entities.Mates[i].Go != null) Draw(Skins(Entities.Mates[i].Go), Mat(Theme.Water));
            }

            private static Renderer[] Skins(GameObject go)
            {
                var l = new List<Renderer>();
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(false)) l.Add(r);
                return l.ToArray();
            }

            private static void Draw(Renderer[] rs, Material m)
            {
                for (int i = 0; i < rs.Length; i++)
                {
                    var r = rs[i];
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var smr = r as SkinnedMeshRenderer;
                    int subs = smr != null && smr.sharedMesh != null ? smr.sharedMesh.subMeshCount : 1;
                    for (int s = 0; s < subs; s++) _cb.DrawRenderer(r, m, s);
                }
            }

            public static void Clear()
            {
                if (_cam != null && _cb != null) _cam.RemoveCommandBuffer(CameraEvent.AfterImageEffects, _cb);
                _cam = null;
                _cb = null;
            }
        }

        // --- caméra détachée -----------------------------------------------------------------
        public static class CamRig
        {
            private static bool _hooked;
            private static Vector3 _pos, _savedPos;
            private static Quaternion _savedRot;
            private static float _yaw, _pitch;
            private static bool _moved;

            public static bool Free { get { return FreeCam != null && FreeCam.Active; } }

            public static void Hook()
            {
                if (_hooked) return;
                _hooked = true;
                Camera.onPreCull += Pre;
                Camera.onPostRender += Post;
            }

            public static void Check()
            {
                if (_hooked && !FreeCam.On && !_third.On)
                {
                    _hooked = false;
                    Camera.onPreCull -= Pre;
                    Camera.onPostRender -= Post;
                }
            }

            public static void StartFree()
            {
                var t = LocalPlayer.MainCamTr;
                _pos = t.position;
                _yaw = t.eulerAngles.y;
                _pitch = t.eulerAngles.x;
                if (_pitch > 180f) _pitch -= 360f;
            }

            public static void FreeTick()
            {
                if (Shell.Open || !Game.Playing) return;
                float sens = 2.2f;
                _yaw += UnityEngine.Input.GetAxisRaw("Mouse X") * sens;
                _pitch = Mathf.Clamp(_pitch - UnityEngine.Input.GetAxisRaw("Mouse Y") * sens, -89f, 89f);
                var rot = Quaternion.Euler(_pitch, _yaw, 0f);
                Vector3 d = Vector3.zero;
                if (Held(KeyCode.W) || Held(KeyCode.Z) || Held(KeyCode.UpArrow)) d += rot * Vector3.forward;
                if (Held(KeyCode.S) || Held(KeyCode.DownArrow)) d -= rot * Vector3.forward;
                if (Held(KeyCode.D) || Held(KeyCode.RightArrow)) d += rot * Vector3.right;
                if (Held(KeyCode.A) || Held(KeyCode.Q) || Held(KeyCode.LeftArrow)) d -= rot * Vector3.right;
                if (Held(KeyCode.Space)) d += Vector3.up;
                if (Held(KeyCode.LeftControl)) d -= Vector3.up;
                float k = FreeCam.Val * (Keys.Shift ? 3f : 1f) * (Keys.Alt ? 0.25f : 1f);
                _pos += Vector3.ClampMagnitude(d, 1f) * k * Time.unscaledDeltaTime;
            }

            private static bool Held(KeyCode k) { return UnityEngine.Input.GetKey(k); }

            /// <summary>Place la caméra comme au rendu, le temps de projeter des points à l'écran.</summary>
            public static void Push() { if (_hooked) Pre(LocalPlayer.MainCam); }

            public static void Pop() { if (_hooked) Post(LocalPlayer.MainCam); }

            private static void Pre(Camera c)
            {
                if (!Game.InWorld || c != LocalPlayer.MainCam || _moved) return;
                var t = c.transform;
                if (Free)
                {
                    _savedPos = t.position;
                    _savedRot = t.rotation;
                    t.position = _pos;
                    t.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
                    _moved = true;
                }
                else if (_third.Active && LocalPlayer.CurrentView == TheForest.Items.Inventory.PlayerInventory.PlayerViews.World)
                {
                    _savedPos = t.position;
                    _savedRot = t.rotation;
                    Vector3 back = -t.forward * _third.Val + t.up * 0.35f;
                    RaycastHit hit;
                    float d = back.magnitude;
                    if (Physics.SphereCast(t.position, 0.25f, back / d, out hit, d, Travel.GroundMask, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0.4f, hit.distance);
                    t.position += back.normalized * d;
                    _moved = true;
                }
            }

            private static void Post(Camera c)
            {
                if (!_moved || c != LocalPlayer.MainCam) return;
                _moved = false;
                c.transform.position = _savedPos;
                c.transform.rotation = _savedRot;
            }
        }
    }
}

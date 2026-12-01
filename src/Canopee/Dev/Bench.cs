using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Canopee.Core;
using Canopee.UI;
using TheForest.Utils;
using UnityEngine;
using Input = UnityEngine.Input;

namespace Canopee.Dev
{
    /// <summary>Pendant les essais : aucun succès, aucune statistique, aucune sauvegarde n'est écrit.</summary>
    internal static class Safety
    {
        [HarmonyLib.HarmonyPatch]
        private static class A
        {
            private static MethodBase TargetMethod() { return HarmonyLib.AccessTools.Method("TheForest.Player.SteamAccountInfo:UnlockAchievement"); }

            private static bool Prefix(ref bool __result) { __result = false; return false; }
        }

        [HarmonyLib.HarmonyPatch]
        private static class B
        {
            private static MethodBase TargetMethod() { return HarmonyLib.AccessTools.Method("TheForest.Player.SteamAccountInfo:SetIntStat"); }

            private static bool Prefix(ref bool __result) { __result = false; return false; }
        }

        [HarmonyLib.HarmonyPatch]
        private static class C
        {
            private static MethodBase TargetMethod() { return HarmonyLib.AccessTools.Method("TheForest.Player.SteamAccountInfo:SetStoryCompleted"); }

            private static bool Prefix(ref bool __result) { __result = false; return false; }
        }

        [HarmonyLib.HarmonyPatch]
        private static class D
        {
            private static MethodBase TargetMethod() { return HarmonyLib.AccessTools.Method("TheForest.Player.SteamAccountInfo:ResetAchievement"); }

            private static bool Prefix(ref bool __result) { __result = false; return false; }
        }

        [HarmonyLib.HarmonyPatch]
        private static class E
        {
            private static MethodBase TargetMethod() { return HarmonyLib.AccessTools.Method("TheForest.Player.SteamAccountInfo:ResetAllAchievements"); }

            private static bool Prefix(ref bool __result) { __result = false; return false; }
        }

        [HarmonyLib.HarmonyPatch(typeof(PlayerStats), "JustSave")]
        private static class F { private static bool Prefix() { Core.Log.Info("sauvegarde bloquee (essais)"); return false; } }

        [HarmonyLib.HarmonyPatch(typeof(PlayerStats), "OnSaveSlotSelected")]
        private static class G { private static bool Prefix() { return false; } }

        // aucun fichier de sauvegarde n'est écrit, déplacé ou effacé pendant les essais
        [HarmonyLib.HarmonyPatch(typeof(PlayerPrefsFile), "SetString")]
        private static class H { private static bool Prefix() { return false; } }

        [HarmonyLib.HarmonyPatch(typeof(PlayerPrefsFile), "SetBytes")]
        private static class I { private static bool Prefix() { return false; } }

        [HarmonyLib.HarmonyPatch(typeof(PlayerPrefsFile), "DeleteKey")]
        private static class J { private static bool Prefix() { return false; } }

        [HarmonyLib.HarmonyPatch(typeof(PlayerPrefsFile), "ConvertToSlotSystem")]
        private static class K { private static bool Prefix() { return false; } }

        [HarmonyLib.HarmonyPatch(typeof(SaveSlotUtils), "DeleteSlot")]
        private static class L2 { private static bool Prefix() { return false; } }

        [HarmonyLib.HarmonyPatch(typeof(SaveSlotUtils), "CreateThumbnail")]
        private static class M { private static bool Prefix() { return false; } }

        [HarmonyLib.HarmonyPatch(typeof(CoopSteamCloud), "CloudSave")]
        private static class N { private static bool Prefix(ref bool __result) { __result = true; return false; } }

        [HarmonyLib.HarmonyPatch(typeof(CoopSteamCloud), "CloudDelete")]
        private static class O { private static bool Prefix(ref bool __result) { __result = true; return false; } }
    }

    /// <summary>Commandes simulées : la fenêtre d'essai n'a pas le focus, le jeu ne lirait rien.</summary>
    internal static class Fake
    {
        public static readonly Dictionary<string, float> Axis = new Dictionary<string, float>();
        public static readonly HashSet<string> Held = new HashSet<string>();
        public static readonly Dictionary<string, int> Down = new Dictionary<string, int>();

        private static bool IsDown(string n)
        {
            int f;
            return Down.TryGetValue(n, out f) && f == Time.frameCount;
        }

        [HarmonyLib.HarmonyPatch(typeof(TheForest.Utils.Input), "GetAxis", new[] { typeof(string) })]
        private static class A { private static void Postfix(string __0, ref float __result) { float v; if (Axis.TryGetValue(__0, out v) && !Shell.Open) __result = v; } }

        [HarmonyLib.HarmonyPatch(typeof(TheForest.Utils.Input), "GetButton", new[] { typeof(string) })]
        private static class B { private static void Postfix(string __0, ref bool __result) { if ((Held.Contains(__0) || IsDown(__0)) && !Shell.Open) __result = true; } }

        [HarmonyLib.HarmonyPatch(typeof(TheForest.Utils.Input), "GetButtonDown", new[] { typeof(string) })]
        private static class C { private static void Postfix(string __0, ref bool __result) { if (IsDown(__0) && !Shell.Open) __result = true; } }
    }

    /// <summary>
    /// Banc d'essai (compilation Dev seulement) : exécute les commandes écrites dans dev/in.txt
    /// et répond dans dev/out.txt, pour piloter le jeu sans toucher à la souris.
    /// </summary>
    internal sealed class Bench : MonoBehaviour
    {
        private static string _dir;
        private static string In { get { return Path.Combine(_dir, "in.txt"); } }
        private static string Out { get { return Path.Combine(_dir, "out.txt"); } }

        private static Vector2? _mouse;
        private static bool _down, _rdown;
        private static int _heldFrames;
        private static string _typed;
        private static float _wheel;
        private static int _errors;
        private static readonly List<string> Recent = new List<string>();

        private void Awake()
        {
            _dir = Path.Combine(Store.Dir, "dev");
            Directory.CreateDirectory(_dir);
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            AudioListener.volume = 0f;
            File.WriteAllText(Out, "pret\n");
            StartCoroutine(Loop());
        }

        private void Update()
        {
            // la fenêtre est derrière les autres : les clics faits ailleurs ne doivent rien lancer dans le jeu
            for (int i = 0; i < UICamera.list.size; i++)
            {
                var c = UICamera.list[i];
                if (c == null) continue;
                c.useMouse = c.useKeyboard = c.useController = c.useTouch = Application.isFocused;
            }
        }

        private static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            _errors++;
            string s = type + ": " + msg + "\n    " + (stack ?? "").Replace("\n", "\n    ");
            Recent.Add(s.Length > 900 ? s.Substring(0, 900) : s);
            if (Recent.Count > 60) Recent.RemoveAt(0);
        }

        /// <summary>Remplace la souris et le clavier quand une commande est en cours.</summary>
        public static void InjectIo()
        {
            if (_mouse.HasValue) Io.Mouse = _mouse.Value;
            if (_down) { Io.Down = true; _down = false; _heldFrames = 2; }
            if (_rdown) { Io.RightDown = true; _rdown = false; }
            if (_heldFrames > 0) { Io.Held = true; _heldFrames--; }
            if (_typed != null) { Io.Typed = _typed; _typed = null; }
            if (_wheel != 0f) { Io.Wheel = _wheel; _wheel = 0f; }
        }

        private static void Say(string s)
        {
            File.AppendAllText(Out, s + "\n", new UTF8Encoding(false));
        }

        private IEnumerator Loop()
        {
            while (true)
            {
                string[] lines = null;
                if (File.Exists(In))
                {
                    try
                    {
                        lines = File.ReadAllLines(In, Encoding.UTF8);
                        File.Delete(In);
                    }
                    catch (IOException) { lines = null; }
                }
                if (lines == null) { yield return new WaitForSecondsRealtime(0.15f); continue; }
                foreach (var raw in lines)
                {
                    var line = raw.Trim().TrimStart('﻿');
                    if (line.Length == 0 || line[0] == '#') continue;
                    IEnumerator it = null;
                    string err = null;
                    try { it = Run(line); }
                    catch (Exception e) { err = e.ToString(); }
                    if (err != null) { Say("! " + line + " -> " + err); continue; }
                    while (it != null)
                    {
                        bool more = false;
                        try { more = it.MoveNext(); }
                        catch (Exception e) { Say("! " + line + " -> " + e); break; }
                        if (!more) break;
                        yield return it.Current;
                    }
                }
                Say("== fini");
            }
        }

        // --- mesures -------------------------------------------------------------------------
        private static readonly System.Diagnostics.Stopwatch Sw = new System.Diagnostics.Stopwatch();
        public static readonly Dictionary<string, double> Sections = new Dictionary<string, double>();

        private static string SectionText()
        {
            var sb = new StringBuilder();
            foreach (var kv in Sections) sb.Append(kv.Key).Append(' ').Append((kv.Value / Mathf.Max(1, Host.GuiCount)).ToString("0.00")).Append("  ");
            return sb.ToString().Trim();
        }

        public static void MarkStart() { Sw.Reset(); Sw.Start(); }

        public static void Mark(string name)
        {
            double v;
            Sections.TryGetValue(name, out v);
            Sections[name] = v + Sw.Elapsed.TotalMilliseconds;
            Sw.Reset();
            Sw.Start();
        }

        private static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        private IEnumerator Run(string line)
        {
            var a = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string rest = a.Length > 1 ? line.Substring(a[0].Length).Trim() : "";
            switch (a[0])
            {
                case "wait": yield return new WaitForSecondsRealtime(F(a[1])); break;
                case "say": Say(rest); break;
                case "state":
                    Say("scene=" + Game.SceneName + " monde=" + Game.InWorld + " vue=" + (LocalPlayer.Inventory ? LocalPlayer.CurrentView.ToString() : "-")
                        + " ecran=" + Screen.width + "x" + Screen.height + " erreurs=" + _errors + " ips=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0"));
                    break;
                case "errors":
                    for (int i = 0; i < Recent.Count; i++) Say(Recent[i]);
                    Recent.Clear();
                    _errors = 0;
                    break;
                case "title":
                    while (!Game.IsTitle) yield return new WaitForSecondsRealtime(0.3f);
                    yield return new WaitForSecondsRealtime(2f);
                    break;
                case "newgame":
                    {
                        TriggerCutScene.FastStart = true;
                        var ts = FindObjectOfType<TitleScreen>();
                        if (ts == null) { Say("! pas d'ecran titre"); break; }
                        ts.OnSinglePlayer();
                        yield return new WaitForSecondsRealtime(0.8f);
                        string mode = a.Length > 1 ? a[1] : "normal";
                        if (mode == "peaceful") ts.OnNewPeacefulGame();
                        else if (mode == "creative") ts.OnNewCreativeGame();
                        else if (mode == "hard") ts.OnNewHardGame();
                        else ts.OnNewNormalGame();
                        break;
                    }
                case "world":
                    {
                        float limit = Time.realtimeSinceStartup + (a.Length > 1 ? F(a[1]) : 240f);
                        while (!Game.InWorld && Time.realtimeSinceStartup < limit) yield return new WaitForSecondsRealtime(0.3f);
                        // le démarrage rapide saute l'animation qui lève ce drapeau
                        if (Game.InWorld) { LocalPlayer.AnimControl.introCutScene = false; LocalPlayer.AnimControl.animEvents.introCutScene = false; }
                        Say(Game.InWorld ? "monde pret" : "! monde pas pret, scene " + Game.SceneName);
                        break;
                    }
                case "open": Shell.SetOpen(true); yield return new WaitForSecondsRealtime(0.4f); break;
                case "close": Shell.SetOpen(false); yield return new WaitForSecondsRealtime(0.4f); break;
                case "page": Shell.Go((Page)Enum.Parse(typeof(Page), a[1], true)); yield return new WaitForSecondsRealtime(0.45f); break;
                case "tab": Shell.SetTab(Shell.Current, int.Parse(a[1])); yield return new WaitForSecondsRealtime(0.35f); break;
                case "search": Shell.Search = rest; yield return new WaitForSecondsRealtime(0.3f); break;
                case "move": _mouse = new Vector2(F(a[1]), F(a[2])); yield return null; yield return null; break;
                case "click":
                    _mouse = new Vector2(F(a[1]), F(a[2]));
                    yield return null; yield return null;
                    _down = true;
                    yield return null; yield return null; yield return null;
                    break;
                case "rclick":
                    _mouse = new Vector2(F(a[1]), F(a[2]));
                    yield return null; yield return null;
                    _rdown = true;
                    yield return null; yield return null; yield return null;
                    break;
                case "wheel": _wheel = F(a[1]); yield return null; yield return null; break;
                case "type": _typed = rest; yield return null; yield return null; break;
                case "mouse": _mouse = null; break;
                case "shot":
                    {
                        string p = Path.Combine(_dir, a[1] + ".png");
                        if (File.Exists(p)) File.Delete(p);
                        Application.CaptureScreenshot(p);
                        float limit = Time.realtimeSinceStartup + 6f;
                        while (!File.Exists(p) && Time.realtimeSinceStartup < limit) yield return new WaitForSecondsRealtime(0.1f);
                        yield return new WaitForSecondsRealtime(0.15f);
                        Say(File.Exists(p) ? "image " + a[1] : "! pas d'image " + a[1]);
                        break;
                    }
                case "mod":
                    {
                        var m = Mods.Get(a[1]);
                        if (m == null) { Say("! mod inconnu " + a[1]); break; }
                        if (a.Length > 3 && a[2] == "val") m.SetVal(F(a[3]));
                        else if (a.Length > 3 && a[2] == "pick") m.SetIndex(int.Parse(a[3]));
                        else if (a.Length > 2 && a[2] == "on") m.Set(true);
                        else if (a.Length > 2 && a[2] == "off") m.Set(false);
                        else m.Run();
                        Say("mod " + a[1] + " on=" + m.On + " actif=" + m.Active + " val=" + m.Val + (m.Why != null ? " (" + m.Why + ")" : ""));
                        break;
                    }
                case "testall":
                    {
                        float hold = a.Length > 1 ? F(a[1]) : 0.35f;
                        string only = a.Length > 2 ? a[2] : null;
                        int n = 0, bad = 0;
                        var skip = new HashSet<string>(rest.Split(' '));
                        foreach (var m in new List<Mod>(Mods.All))
                        {
                            if (only != null && only != "*" && m.Page.ToString() != only) continue;
                            if (m.Kind == Kind.Action && (m.IsAccount || !m.ConfirmText.Empty || skip.Contains("-actions"))) continue;
                            if (skip.Contains("-" + m.Id)) continue;
                            if (m.Page == Page.Reglages) continue;
                            if (!m.Usable) { Say("~ " + m.Id + " : " + m.Why); continue; }
                            int e0 = _errors, f0 = m.FailScore;
                            n++;
                            if (m.Kind == Kind.Toggle)
                            {
                                m.Set(true);
                                yield return new WaitForSecondsRealtime(hold);
                                if (m.HasVal) { m.SetVal(m.Max); yield return new WaitForSecondsRealtime(0.1f); m.SetVal(m.Def); }
                                m.Set(false);
                            }
                            else if (m.Kind == Kind.Action) m.Run();
                            else if (m.Kind == Kind.Value) { float v = m.Val; m.SetVal(m.Max); yield return new WaitForSecondsRealtime(0.1f); m.SetVal(m.Live != null ? v : m.Def); }
                            else { int ix = m.Index; m.SetIndex((ix + 1) % m.Options.Length); yield return new WaitForSecondsRealtime(0.1f); m.SetIndex(ix); }
                            yield return new WaitForSecondsRealtime(0.12f);
                            if (m.FailScore > f0 || _errors > e0)
                            {
                                bad++;
                                Say("x " + m.Id + " echecs=" + m.FailScore + " erreurs=" + (_errors - e0) + (Recent.Count > 0 ? " :: " + Recent[Recent.Count - 1].Split('\n')[0] : ""));
                            }
                        }
                        Say("testes " + n + ", avec erreurs " + bad);
                        break;
                    }
                case "get": Say(rest + " = " + Show(Eval(rest))); break;
                case "set":
                    {
                        int eq = rest.IndexOf('=');
                        SetPath(rest.Substring(0, eq).Trim(), rest.Substring(eq + 1).Trim());
                        Say("ok");
                        break;
                    }
                case "pos": Say(Game.Pos.ToString()); break;
                case "keys": DumpKeys(); break;
                case "items": DumpItems(); break;
                case "find":
                    {
                        int c = 0;
                        foreach (var t in Resources.FindObjectsOfTypeAll<GameObject>())
                            if (t.name.IndexOf(rest, StringComparison.OrdinalIgnoreCase) >= 0 && c++ < 40)
                                Say(t.name + " actif=" + t.activeInHierarchy + " pos=" + t.transform.position + " parent=" + (t.transform.parent ? t.transform.parent.name : "-"));
                        Say(c + " trouves");
                        break;
                    }
                case "pickups":
                    {
                        var sb = new StringBuilder();
                        int c = 0;
                        foreach (var pk in Resources.FindObjectsOfTypeAll<TheForest.Items.World.PickUp>())
                        {
                            if (!pk.gameObject.scene.IsValid()) continue;
                            c++;
                            var it = TheForest.Items.ItemDatabase.ItemById(pk._itemId);
                            sb.Append(pk._itemId).Append('\t').Append(it != null ? it._name : "?").Append('\t').Append(pk.gameObject.activeInHierarchy).Append('\t')
                                .Append(pk.transform.position.x.ToString("0.0", CultureInfo.InvariantCulture)).Append('\t')
                                .Append(pk.transform.position.y.ToString("0.0", CultureInfo.InvariantCulture)).Append('\t')
                                .Append(pk.transform.position.z.ToString("0.0", CultureInfo.InvariantCulture)).Append('\t')
                                .Append(Game.GroundY(pk.transform.position).ToString("0.0", CultureInfo.InvariantCulture)).Append('\t')
                                .Append(PathOf(pk.transform)).Append('\t').Append(pk.gameObject.scene.name).Append('\n');
                        }
                        File.WriteAllText(Path.Combine(_dir, "pickups.tsv"), sb.ToString());
                        Say("pickups " + c);
                        break;
                    }
                case "comps":
                    {
                        var t = FindType(a[1]);
                        if (t == null) { Say("! type inconnu"); break; }
                        var sb = new StringBuilder();
                        int c = 0;
                        foreach (var o in Resources.FindObjectsOfTypeAll(t))
                        {
                            var comp = o as Component;
                            if (comp == null || !comp.gameObject.scene.IsValid()) continue;
                            c++;
                            sb.Append(comp.name).Append('\t').Append(comp.gameObject.activeInHierarchy).Append('\t').Append(comp.transform.position).Append('\t').Append(PathOf(comp.transform)).Append('\t').Append(comp.gameObject.scene.name).Append('\n');
                        }
                        File.WriteAllText(Path.Combine(_dir, a[1] + ".tsv"), sb.ToString());
                        Say(a[1] + " : " + c);
                        break;
                    }
                case "scenes":
                    {
                        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                        {
                            var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                            Say(sc.name + " charge=" + sc.isLoaded + " racines=" + sc.rootCount);
                        }
                        break;
                    }
                case "tp":
                    Travel.To(new Vector3(F(a[1]), F(a[2]), F(a[3])), null);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Say(Game.Pos + " grotte=" + LocalPlayer.IsInCaves);
                    break;
                case "tpg":
                    Travel.ToGround(F(a[1]), F(a[2]), null);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Say(Game.Pos + " grotte=" + LocalPlayer.IsInCaves);
                    break;
                case "perf":
                    {
                        float sec = a.Length > 1 ? F(a[1]) : 2f;
                        Sections.Clear();
                        Host.GuiMs = 0.0; Host.TickMs = 0.0; Host.GuiCount = 0; Host.TickCount = 0;
                        int f0 = Time.frameCount;
                        float t0 = Time.realtimeSinceStartup;
                        yield return new WaitForSecondsRealtime(sec);
                        float dt = Time.realtimeSinceStartup - t0;
                        int fr = Time.frameCount - f0;
                        Say("ips=" + (fr / dt).ToString("0.0") + " interface=" + (Host.GuiMs / Mathf.Max(1, Host.GuiCount)).ToString("0.00") + " ms (" + Host.GuiCount + ") mods=" + (Host.TickMs / Mathf.Max(1, Host.TickCount)).ToString("0.00") + " ms"
                            + " [" + SectionText() + "]"
                            + " sommets=" + UI.Canvas.LastVerts + " mem=" + (GC.GetTotalMemory(false) / 1048576) + " Mo");
                        break;
                    }
                case "tree":
                    {
                        int depth = a.Length > 2 ? int.Parse(a[2]) : 2;
                        int c = 0;
                        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                            if (go.name == a[1] && go.scene.IsValid() && c++ < 3) Tree(go.transform, 0, depth);
                        Say(c + " trouves");
                        break;
                    }
                case "types":
                    {
                        // types de composants présents dans une scène
                        var count = new Dictionary<string, int>();
                        foreach (var comp in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
                        {
                            if (comp == null || comp.gameObject.scene.name != a[1]) continue;
                            string tn = comp.GetType().FullName;
                            int v;
                            count.TryGetValue(tn, out v);
                            count[tn] = v + 1;
                        }
                        var sb = new StringBuilder();
                        foreach (var kv in count) sb.Append(kv.Key).Append('=').Append(kv.Value).Append("  ");
                        Say(sb.ToString());
                        break;
                    }
                case "call":
                    {
                        // call Chemin.Methode arg1 arg2…
                        int dot = a[1].LastIndexOf('.');
                        string head = a[1].Substring(0, dot), name = a[1].Substring(dot + 1);
                        object o = null;
                        Type t = FindType(head);
                        if (t == null) { o = Eval(head); t = o.GetType(); }
                        MethodInfo hit = null;
                        for (var b = t; b != null && hit == null; b = b.BaseType)
                            foreach (var m in b.GetMethods(BF))
                                if (m.Name == name && m.GetParameters().Length == a.Length - 2) { hit = m; break; }
                        if (hit == null) { Say("! methode introuvable"); break; }
                        var ps = hit.GetParameters();
                        var args = new object[ps.Length];
                        for (int i = 0; i < ps.Length; i++) args[i] = a[i + 2] == "null" ? null : Conv(a[i + 2], ps[i].ParameterType);
                        Say("retour " + Show(hit.Invoke(o, args)));
                        break;
                    }
                case "greebles":
                    {
                        var sb = new StringBuilder();
                        int c = 0;
                        foreach (var gz in Resources.FindObjectsOfTypeAll<GreebleZone>())
                        {
                            if (!gz.gameObject.scene.IsValid()) continue;
                            c++;
                            sb.Append(gz.name).Append('\t').Append(gz.transform.position).Append('\t').Append(Game.GroundY(gz.transform.position).ToString("0")).Append('\t').Append(gz.Radius).Append('\t').Append(gz.ToggleDistance)
                                .Append('\t').Append(gz.MinInstances).Append('-').Append(gz.MaxInstances).Append('\t').Append(gz.gameObject.scene.name).Append('\t').Append(PathOf(gz.transform)).Append('\t');
                            if (gz.GreebleDefinitions != null)
                                foreach (var d in gz.GreebleDefinitions)
                                {
                                    if (d == null || d.Prefab == null) continue;
                                    sb.Append(d.Prefab.name).Append(':').Append(d.Chance);
                                    foreach (var pk in d.Prefab.GetComponentsInChildren<TheForest.Items.World.PickUp>(true)) sb.Append('#').Append(pk._itemId);
                                    sb.Append(' ');
                                }
                            sb.Append('\n');
                        }
                        File.WriteAllText(Path.Combine(_dir, "greebles.tsv"), sb.ToString());
                        Say("greebles " + c);
                        break;
                    }
                case "caves":
                    {
                        var sb = new StringBuilder();
                        foreach (var co in Resources.FindObjectsOfTypeAll<CaveOptimizer>())
                            if (co.gameObject.scene.IsValid())
                                for (int i = 0; i < co.Caves.Length; i++) sb.Append("cave ").Append(i).Append(' ').Append((CaveNames)i).Append(" = ").Append(co.Caves[i].SceneName).Append('\n');
                        foreach (var t in Resources.FindObjectsOfTypeAll<CaveTriggers>())
                            if (t.gameObject.scene.IsValid())
                                sb.Append("trig\t").Append(PathOf(t.transform)).Append('\t').Append(t.ForwardCaveNum).Append('\t').Append(t.BackwardCaveNum).Append('\t').Append(t.climbEntrance).Append('\t').Append(t.transform.position)
                                    .Append("\tz-8 ").Append(t.transform.TransformPoint(new Vector3(0f, 0f, -8f))).Append("\tz+6 ").Append(t.transform.TransformPoint(new Vector3(0f, 0f, 6f))).Append('\n');
                        foreach (var t in Resources.FindObjectsOfTypeAll<activateCave>())
                            if (t.gameObject.scene.IsValid())
                                sb.Append("act\t").Append(PathOf(t.transform)).Append('\t').Append(t.CaveNum).Append("\tentree=").Append(t.entry).Append("\tnage=").Append(t.swimCave).Append('\t').Append(t.transform.position)
                                    .Append("\tin ").Append(t.enterPos ? t.enterPos.transform.position.ToString() : "-").Append("\tout ").Append(t.exitPos ? t.exitPos.transform.position.ToString() : "-").Append('\n');
                        File.WriteAllText(Path.Combine(_dir, "caves.tsv"), sb.ToString(), new UTF8Encoding(false));
                        Say("caves.tsv");
                        break;
                    }
                case "catalog":
                    {
                        var sb = new StringBuilder();
                        foreach (var e in Catalog.Items)
                            sb.Append(e.Item._id).Append('\t').Append(e.Item._name).Append('\t').Append(e.Name).Append('\t').Append(e.Icon != null).Append('\t').Append(Catalog.Cats[e.Cat]).Append('\t').Append(e.Holdable).Append('\t').Append(e.Desc).Append('\n');
                        File.WriteAllText(Path.Combine(_dir, "catalog.tsv"), sb.ToString(), new UTF8Encoding(false));
                        Say("catalog.tsv");
                        break;
                    }
                case "axis": Fake.Axis[a[1]] = F(a[2]); if (F(a[2]) == 0f) Fake.Axis.Remove(a[1]); break;
                case "btn": if (a[2] == "1") Fake.Held.Add(a[1]); else Fake.Held.Remove(a[1]); break;
                case "tap":
                    Fake.Down[a[1]] = Time.frameCount + 1;
                    yield return null; yield return null; yield return null;
                    break;
                case "measure":
                    {
                        // déplacement pendant n secondes : distance, vitesse, hauteur maximale
                        Vector3 p0 = Game.Pos;
                        float t0 = Time.time, top = p0.y, low = p0.y, vmax = 0f, vymin = 0f;
                        while (Time.time - t0 < F(a[1]))
                        {
                            top = Mathf.Max(top, Game.Pos.y);
                            low = Mathf.Min(low, Game.Pos.y);
                            var v = LocalPlayer.Rigidbody.velocity;
                            vymin = Mathf.Min(vymin, v.y);
                            vmax = Mathf.Max(vmax, new Vector2(v.x, v.z).magnitude);
                            yield return null;
                        }
                        Vector3 d = Game.Pos - p0;
                        Say("mesure dist=" + new Vector2(d.x, d.z).magnitude.ToString("0.0") + " vmax=" + vmax.ToString("0.0") + " dy=" + d.y.ToString("0.0") + " haut=+" + (top - p0.y).ToString("0.0") + " bas=" + (low - p0.y).ToString("0.0") + " chute=" + vymin.ToString("0.0") + " pos=" + Game.Pos);
                        break;
                    }
                case "look":
                    LocalPlayer.MainRotator.enabled = false;
                    LocalPlayer.CamRotator.enabled = false;
                    LocalPlayer.Transform.rotation = Quaternion.Euler(0f, F(a[1]), 0f);
                    LocalPlayer.CamRotator.transform.localEulerAngles = new Vector3(a.Length > 2 ? F(a[2]) : 0f, 0f, 0f);
                    yield return null; yield return null;
                    break;
                case "give":
                    {
                        int id = TheForest.Items.ItemDatabase.ItemByName(rest)._id;
                        Say("id " + id + " avant " + LocalPlayer.Inventory.AmountOf(id, false));
                        break;
                    }
                case "amount":
                    {
                        var it = TheForest.Items.ItemDatabase.ItemByName(rest);
                        Say(it == null ? "! objet inconnu" : rest + " x" + LocalPlayer.Inventory.AmountOf(it._id, false) + " / " + it._maxAmount);
                        break;
                    }
                case "enemies":
                    {
                        Entities.Force();
                        int alive = 0, near = 0;
                        var sb = new StringBuilder();
                        foreach (var e in Entities.Enemies)
                        {
                            if (!e.Alive) continue;
                            alive++;
                            float d = Vector3.Distance(e.Pos, Game.Pos);
                            if (d < 60f) { near++; sb.Append(e.Kind).Append(' ').Append(d.ToString("0")).Append("m pv=").Append(e.Health != null ? e.Health.Health : -1).Append("; "); }
                        }
                        Say("ennemis vivants " + alive + ", a moins de 60 m " + near + " : " + sb);
                        break;
                    }
                case "qwheel":
                    HarmonyLib.AccessTools.Method(typeof(QuickWheel), "Collect").Invoke(null, null);
                    HarmonyLib.AccessTools.Field(typeof(QuickWheel), "_open").SetValue(null, a[1] == "1");
                    HarmonyLib.AccessTools.Field(typeof(QuickWheel), "_dir").SetValue(null, a.Length > 2 ? new Vector2(Mathf.Sin(F(a[2]) * Mathf.Deg2Rad), -Mathf.Cos(F(a[2]) * Mathf.Deg2Rad)) * 80f : Vector2.zero);
                    yield return new WaitForSecondsRealtime(0.05f);
                    break;
                case "goplace":
                    {
                        // va à un lieu de la carte, par son nom (in : entrer)
                        string want = Text.Fold(rest.StartsWith("in ") ? rest.Substring(3) : rest);
                        MapPage.Place hit = null;
                        foreach (var p in MapPage.AllPlaces) if (p.Fold == want || hit == null && p.Fold.StartsWith(want)) { hit = p; if (p.Fold == want) break; }
                        if (hit == null) { Say("! lieu introuvable"); break; }
                        if (rest.StartsWith("in ")) MapPage.GoInside(hit); else MapPage.Go(hit);
                        yield return new WaitForSecondsRealtime(1f);
                        Vector3 p1 = Game.Pos;
                        yield return new WaitForSecondsRealtime(7f);
                        Say(hit.Name + " : arrivee " + p1 + ", 7 s apres " + Game.Pos + " grotte=" + LocalPlayer.IsInCaves + " num=" + LocalPlayer.ActiveAreaInfo.CurrentCave + " sol=" + Game.GroundY(Game.Pos).ToString("0.0") + " fin=" + LocalPlayer.IsInEndgame + " nage=" + LocalPlayer.FpCharacter.swimming);
                        break;
                    }
                case "quit": Application.Quit(); break;
                default: Say("! commande inconnue " + a[0]); break;
            }
        }

        private static void Tree(Transform t, int level, int depth)
        {
            var sb = new StringBuilder(new string(' ', level * 2));
            sb.Append(t.name).Append(t.gameObject.activeSelf ? "" : " (inactif)").Append(" [");
            foreach (var comp in t.GetComponents<Component>())
                if (comp != null && !(comp is Transform)) sb.Append(comp.GetType().Name).Append(' ');
            sb.Append("] ").Append(t.position).Append(" x").Append(t.childCount);
            Say(sb.ToString());
            if (level >= depth) return;
            for (int i = 0; i < t.childCount && i < 40; i++) Tree(t.GetChild(i), level + 1, depth);
        }

        private static string PathOf(Transform t)
        {
            string s = t.name;
            for (int i = 0; i < 4 && t.parent != null; i++)
            {
                t = t.parent;
                s = t.name + "/" + s;
            }
            return s;
        }

        // --- petit évaluateur par réflexion --------------------------------------------------
        private const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static Type FindType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(name, false);
                if (t != null) return t;
            }
            return null;
        }

        private static object Eval(string path)
        {
            var parts = path.Split('.');
            Type t = null;
            int k = 0;
            for (int i = parts.Length; i > 0 && t == null; i--)
            {
                t = FindType(string.Join(".", parts, 0, i));
                k = i;
            }
            if (t == null) throw new Exception("type introuvable : " + path);
            object o = null;
            for (int i = k; i < parts.Length; i++)
            {
                o = Member(t, o, parts[i]);
                if (o == null) return null;
                t = o.GetType();
            }
            return k == parts.Length ? t : o;
        }

        private static object Member(Type t, object o, string name)
        {
            for (var b = t; b != null; b = b.BaseType)
            {
                var f = b.GetField(name, BF);
                if (f != null) return f.GetValue(o);
                var p = b.GetProperty(name, BF);
                if (p != null) return p.GetValue(o, null);
                var m = b.GetMethod(name, BF, null, Type.EmptyTypes, null);
                if (m != null) return m.Invoke(o, null) ?? "(void)";
            }
            throw new Exception("membre introuvable : " + t + "." + name);
        }

        private static void SetPath(string path, string val)
        {
            int dot = path.LastIndexOf('.');
            string head = path.Substring(0, dot), name = path.Substring(dot + 1);
            object o = null;
            Type t = FindType(head);
            if (t == null) { o = Eval(head); t = o.GetType(); }
            for (var b = t; b != null; b = b.BaseType)
            {
                var f = b.GetField(name, BF);
                if (f != null) { f.SetValue(o, Conv(val, f.FieldType)); return; }
                var p = b.GetProperty(name, BF);
                if (p != null) { p.SetValue(o, Conv(val, p.PropertyType), null); return; }
            }
            throw new Exception("membre introuvable : " + path);
        }

        private static object Conv(string v, Type t)
        {
            if (t == typeof(Vector3))
            {
                var p = v.Split(',');
                return new Vector3(F(p[0]), F(p[1]), F(p[2]));
            }
            if (t.IsEnum) return Enum.Parse(t, v, true);
            return Convert.ChangeType(v, t, CultureInfo.InvariantCulture);
        }

        private static string Show(object o)
        {
            if (o == null) return "null";
            var col = o as ICollection;
            if (col != null)
            {
                var sb = new StringBuilder("[" + col.Count + "] ");
                int i = 0;
                foreach (var e in col) { if (i++ > 30) break; sb.Append(e).Append(" | "); }
                return sb.ToString();
            }
            return Convert.ToString(o, CultureInfo.InvariantCulture);
        }

        private static void DumpKeys()
        {
            var sb = new StringBuilder();
            foreach (var map in Rewired.ReInput.players.GetPlayer(0).controllers.maps.GetAllMaps(Rewired.ControllerType.Keyboard))
                foreach (var e in map.ButtonMaps)
                {
                    var act = Rewired.ReInput.mapping.GetAction(e.actionId);
                    sb.Append(e.keyCode).Append("=").Append(act != null ? act.name : "?").Append(" (").Append(map.categoryId).Append(")  ");
                }
            Say(sb.ToString());
        }

        private static void DumpItems()
        {
            var sb = new StringBuilder();
            foreach (var i in TheForest.Items.ItemDatabase.Items)
                sb.Append(i._id).Append('\t').Append(i._name).Append('\t').Append((int)i._type).Append('\t').Append(i._maxAmount)
                    .Append('\t').Append(LocalPlayer.Inventory != null && LocalPlayer.Inventory.InventoryItemViewsCache.ContainsKey(i._id)).Append('\t').Append(i._type).Append('\n');
            File.WriteAllText(Path.Combine(_dir, "items.tsv"), sb.ToString());
            Say("items.tsv");
        }
    }
}

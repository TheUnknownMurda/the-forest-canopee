using System;
using System.Collections.Generic;
using Canopee.Core;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Le menu : fond, cadran, en-tête, contenu, colonne des constantes, fenêtres.</summary>
    internal static class Shell
    {
        public static bool Open;
        public static Page Current = Page.Camp;
        public static string Search = "";
        public static float UserScale = 1f;

        private static float _t;                    // ouverture 0..1
        private static float _pageT = 1f;           // arrivée de la page
        private static readonly int[] Tab = new int[32];

        // fenêtres
        private static Mod _menuMod;
        private static Vector2 _menuPos;
        private static float _menuT;
        private static Mod _confirmMod;
        private static string _askTitle, _askBody, _askYes;
        private static Action _askRun;
        private static Mod _keyMod;
        private static string _keyTitle;
        private static float _modalT;

        private const int SearchId = 424201;

        public static bool Visible { get { return _t > 0.002f; } }

        public static bool ModalOpen { get { return _menuMod != null || _askRun != null || Keys.Capture != null; } }

        /// <summary>Le clavier écrit dans un champ : les raccourcis doivent se taire.</summary>
        public static bool Typing { get { return Open && (Ui.FocusId != 0 || Search.Length > 0 || Keys.Capture != null); } }

        public static float Scale
        {
            get
            {
                float s = Mathf.Min(Screen.height / 1080f, Screen.width / 1560f) * UserScale;
                return Mathf.Clamp(s, 0.4f, 5f);
            }
        }

        // --- ouverture -----------------------------------------------------------------------
        public static void Toggle() { SetOpen(!Open); }

        public static void SetOpen(bool open)
        {
            if (Open == open) return;
            Open = open;
            Search = "";
            Ui.FocusId = 0;
            Ui.ActiveId = 0;
            CloseModals();
            Rows.StopEditing();
            Io.Flush();
            GameInput.MenuChanged(open);
            if (!open) Store.Pump(true);
        }

        public static void Go(Page p)
        {
            Search = "";
            if (p == Current) return;
            Current = p;
            _pageT = 0f;
            Rows.StopEditing();
            Ui.FocusId = 0;
            Ui.ResetScroll(ScrollId(p));
        }

        public static int ScrollId(Page p) { return 70000 + (int)p * 100 + Tab[(int)p]; }

        public static int TabOf(Page p) { return Tab[(int)p]; }

        public static void SetTab(Page p, int t)
        {
            if (Tab[(int)p] == t) return;
            Tab[(int)p] = t;
            _pageT = 0.4f;
        }

        private static void CloseModals()
        {
            _menuMod = null;
            _confirmMod = null;
            _askRun = null;
            _keyMod = null;
            Keys.Capture = null;
        }

        // --- actions -------------------------------------------------------------------------
        public static void RunMod(Mod m)
        {
            if (!m.ConfirmText.Empty && m.Kind == Kind.Action && m.Usable)
            {
                _confirmMod = m;
                Ask(m.Name, m.ConfirmText, L.S("Confirmer", "Confirm"), () => m.Run());
                return;
            }
            m.Run();
        }

        public static void Ask(string title, string body, string yes, Action run)
        {
            _askTitle = title;
            _askBody = body;
            _askYes = yes;
            _askRun = run;
            _modalT = 0f;
            Ui.ActiveId = 0;
        }

        public static void OpenMenu(Mod m)
        {
            _menuMod = m;
            _menuPos = Io.Mouse;
            _menuT = 0f;
        }

        public static void CaptureKey(Mod m)
        {
            _keyMod = m;
            _keyTitle = m.Name;
            _modalT = 0f;
            Keys.CaptureMods = true;
            Keys.Capture = (k, c, s, a) =>
            {
                m.Key = k; m.KCtrl = c; m.KShift = s; m.KAlt = a;
                Store.Dirty();
            };
        }

        public static void CaptureKey(string title, Action<KeyCode> set)
        {
            _keyMod = null;
            _keyTitle = title;
            _modalT = 0f;
            Keys.CaptureMods = false;
            Keys.Capture = (k, c, s, a) => { if (k != KeyCode.None) set(k); };
        }

        // --- dessin --------------------------------------------------------------------------
        public static void Draw()
        {
            _t = Io.Muted ? _t : Mathf.MoveTowards(_t, Open ? 1f : 0f, Io.Dt / 0.17f);
            if (_t <= 0.002f) return;
            float e = 1f - (1f - _t) * (1f - _t) * (1f - _t);

            // clavier : écrire lance la recherche
            if (Open && !Io.Muted && !ModalOpen && Ui.FocusId == 0 && Io.Typed.Trim().Length > 0 && !Keys.Ctrl)
            {
                Ui.FocusId = SearchId;
            }
            if (Open && !Io.Muted && Io.Escape && Keys.Capture == null)
            {
                Io.Escape = false;
                if (_askRun != null) { _askRun = null; _confirmMod = null; }
                else if (_menuMod != null) _menuMod = null;
                else if (Search.Length > 0) { Search = ""; Ui.FocusId = 0; }
                else if (Ui.FocusId != 0) Ui.FocusId = 0;
                else SetOpen(false);
            }
            if (Open && !Io.Muted && Io.Tab && !ModalOpen && Ui.FocusId == 0)
            {
                int n = Pages.Count;
                Go((Page)(((int)Current + (Keys.Shift ? n - 1 : 1)) % n));
            }

            Canvas.SetLayer(0);
            Canvas.Alpha = 1f;
            Ui.Blocked = ModalOpen || !Open;

            // voile sur le jeu, puis courbes de niveau (une seule fois, même si l'image est reprise)
            if (!Io.Muted)
            {
                Canvas.RectH(0f, 0f, Canvas.W * 0.45f, Canvas.H, new Color(0.012f, 0.022f, 0.016f, 0.97f * e), new Color(0.016f, 0.028f, 0.020f, 0.89f * e));
                Canvas.RectH(Canvas.W * 0.45f, 0f, Canvas.W * 0.55f + 1f, Canvas.H, new Color(0.016f, 0.028f, 0.020f, 0.89f * e), new Color(0.016f, 0.028f, 0.020f, 0.83f * e));
                Canvas.Flush();
                Canvas.Discard();
                Topo.Draw(e);
            }

#if DEV
            Dev.Bench.Mark("fond");
#endif
            Canvas.Alpha = e;
            var pick = Dial.Draw(Search.Length > 0 ? (Page)(-1) : Current, e);
            if ((int)pick >= 0 && (pick != Current || Search.Length > 0) && Open)
            {
                Search = "";
                Go(pick);
            }

            _pageT = Io.Muted ? _pageT : Mathf.MoveTowards(_pageT, 1f, Io.Dt / 0.16f);
            float pe = 1f - (1f - _pageT) * (1f - _pageT);
            float x = Dial.Width, right = Canvas.W - 40f;
            bool rail = Canvas.W > 1500f && Game.InWorld && Current != Page.Carte;
            float railW = 286f;
            float cRight = rail ? right - railW - 20f : right;

#if DEV
            Dev.Bench.Mark("cadran");
#endif
            Header(x, right);
#if DEV
            Dev.Bench.Mark("entete");
#endif

            var area = new Rect(x, 128f, cRight - x, Canvas.H - 128f - 62f);
            Canvas.Alpha = e * pe;
            area.y += (1f - pe) * 14f;
            if (Search.Length > 0) SearchPage.Draw(area, Search);
            else Pages.Draw(Current, area);
#if DEV
            Dev.Bench.Mark("page");
#endif
            Canvas.Alpha = e;
            if (rail) Rail.Draw(new Rect(right - railW, 128f, railW, Canvas.H - 128f - 62f));
            Footer(x, right);
#if DEV
            Dev.Bench.Mark("rail");
#endif

            Ui.Blocked = !Open;
            DrawMenu();
            DrawAsk();
            DrawCapture();
            if (!ModalOpen) Ui.DrawTip();
            Canvas.Alpha = 1f;
            Ui.Blocked = false;
        }

        private static void Header(float x, float right)
        {
            string title = Search.Length > 0 ? L.S("Recherche", "Search") : Pages.NameOf(Current).ToString();
            string blurb = Search.Length > 0 ? L.S("Mods, objets et lieux. Entrée lance le premier résultat.", "Mods, items and places. Enter runs the first result.") : Pages.BlurbOf(Current).ToString();
            Canvas.Text(title, x, 62f, 38f, Theme.Bone, Face.Display);
            Canvas.Text(blurb, x + 1f, 97f, 14f, Theme.Mute, Face.Regular, Align.Left, right - x - 560f);

            // recherche
            const float sw = 318f;
            var sr = new Rect(right - sw - 48f, 44f, sw, 38f);
            bool submit;
            Ui.Field(SearchId, sr, ref Search, L.S("Écris pour chercher…", "Type to search…"), "loupe", out submit);
            if (submit) SearchPage.RunFirst(Search);
            if (Search.Length > 0 && Ui.IconButton(new Rect(sr.xMax - 33f, sr.y + 5f, 28f, 28f), "fermer", Theme.Mute, null)) { Search = ""; Ui.FocusId = 0; }
            if (Ui.IconButton(new Rect(right - 36f, 45f, 36f, 36f), "fermer", Theme.Sub, L.S("Fermer", "Close") + "  (" + Keys.Name(Keys.Menu) + ")")) SetOpen(false);

            // état de la partie, à gauche de la recherche
            float cx = sr.x - 16f;
            cx = StatusChip(cx, "courant", Mods.ActiveCount > 0 ? L.S("Tout couper", "All off") + " (" + Mods.ActiveCount + ")" : null, Theme.Danger, Panic);
            if (Game.InWorld)
            {
                cx = StatusChip(cx, Clock.Dark ? "lune" : "soleil", L.S("Jour ", "Day ") + Clock.Day + "  ·  " + Game.HourText, Theme.Sub, null);
                string role = !Game.IsCoop ? "Solo" : Game.Blocked ? L.S("Invité, triches interdites", "Guest, cheats off") : Game.IsClient ? L.S("Invité", "Guest") : L.S("Hôte", "Host");
                cx = StatusChip(cx, "groupe", role, Game.Blocked ? Theme.Danger : Theme.Sub, null);
            }
            else cx = StatusChip(cx, "info", L.S("Menu du jeu : arme tes mods d'avance", "Game menu: arm your mods ahead"), Theme.Sub, null);

            // onglets de la page
            var tabs = Pages.TabsOf(Current);
            if (tabs != null && Search.Length == 0)
            {
                float tw = Ui.TabsWidth(tabs);
                float titleW = Canvas.TextWidth(title, 38f, Face.Display);
                float tx = x + titleW + 28f;
                if (tx + tw < cx - 10f) SetTab(Current, Ui.Tabs(tx, 47f, tabs, Tab[(int)Current]));
                else SetTab(Current, Ui.Tabs(right - tw, 88f, tabs, Tab[(int)Current]));
            }
        }

        public static void Panic()
        {
            int n = Mods.PanicOff();
            Toast.Show(L.S("Tout est coupé", "Everything is off"), n + L.S(" mods éteints", " mods switched off"), ToastKind.Off, "courant");
        }

        private static float StatusChip(float right, string icon, string text, Color c, Action click)
        {
            if (string.IsNullOrEmpty(text)) return right;
            float w = Canvas.TextWidth(text, 13f, Face.Semi) + 44f;
            var r = new Rect(right - w, 46f, w, 34f);
            bool over = click != null && Ui.Over(r);
            Canvas.Round(r, 9f, over ? Theme.A(c, 0.22f) : Theme.Sheet2);
            Canvas.RoundStroke(r, 9f, 1f, over ? Theme.A(c, 0.6f) : Theme.Line);
            Icons.Draw(icon, r.x + 19f, r.y + 17f, 16f, c);
            Canvas.Text(text, r.x + 33f, r.y + 17f, 13f, click != null ? Theme.Mix(c, Theme.Bone, 0.4f) : Theme.Bone, Face.Semi);
            if (click != null && Ui.Click(r)) click();
            return r.x - 8f;
        }

        private static void Footer(float x, float right)
        {
            float y = Canvas.H - 30f;
            float px = x;
            px = Hint(px, y, Keys.Name(Keys.Menu), L.S("fermer", "close"));
            px = Hint(px, y, L.S("Clic droit", "Right click"), L.S("touche, favori", "key, favourite"));
            px = Hint(px, y, Keys.Name(Keys.Wheel), L.S("maintenir : roue rapide", "hold: quick wheel"));
            px = Hint(px, y, Keys.Name(Keys.Panic), L.S("tout couper", "all off"));
            px = Hint(px, y, "Tab", L.S("page suivante", "next page"));
            string v = "Canopée " + Plugin.Version;
            Canvas.Text(v, right, y, 12.5f, Theme.Faint, Face.Regular, Align.Right);
        }

        private static float Hint(float x, float y, string key, string what)
        {
            float w = Ui.KeyCap(x, y, key);
            float tw = Canvas.Text(what, x + w + 8f, y, 12.5f, Theme.Mute, Face.Regular);
            return x + w + tw + 30f;
        }

        // --- menu contextuel d'un mod --------------------------------------------------------
        private static void DrawMenu()
        {
            if (_menuMod == null) return;
            var m = _menuMod;
            _menuT = Io.Muted ? _menuT : Mathf.MoveTowards(_menuT, 1f, Io.Dt / 0.1f);
            Canvas.SetLayer(2);
            Canvas.PushNoClip();
            var items = new List<string>();
            var icons = new List<string>();
            var acts = new List<Action>();
            items.Add(m.Fav ? L.S("Retirer des favoris", "Remove from favourites") : L.S("Ajouter aux favoris", "Add to favourites"));
            icons.Add(m.Fav ? "etoile2" : "etoile");
            acts.Add(() => { m.Fav = !m.Fav; Store.Dirty(); Mods.Changed(); });
            if (m.Kind != Kind.Value)
            {
                items.Add(m.Key == KeyCode.None ? L.S("Donner une touche…", "Assign a key…") : L.S("Changer la touche…", "Change key…"));
                icons.Add("clavier");
                acts.Add(() => CaptureKey(m));
                if (m.Key != KeyCode.None)
                {
                    items.Add(L.S("Enlever la touche", "Remove the key"));
                    icons.Add("moins");
                    acts.Add(() => { m.Key = KeyCode.None; m.KCtrl = m.KShift = m.KAlt = false; Store.Dirty(); });
                }
            }
            if (m.HasVal)
            {
                items.Add(L.S("Valeur d'origine", "Default value") + " (" + m.ValText(m.Def) + ")");
                icons.Add("retour");
                acts.Add(() => m.SetVal(m.Def));
            }
            const float w = 268f;
            float h = 52f + items.Count * 36f + 8f;
            float x = Mathf.Min(_menuPos.x, Canvas.W - w - 10f), y = Mathf.Min(_menuPos.y, Canvas.H - h - 10f);
            float old = Canvas.Alpha;
            Canvas.Alpha = old * _menuT;
            var r = new Rect(x, y, w, h);
            Canvas.Shadow(x, y, w, h, 10f, 22f, new Color(0f, 0f, 0f, 0.5f));
            Canvas.Round(r, 10f, new Color(0.043f, 0.066f, 0.052f, 0.99f));
            Canvas.RoundStroke(r, 10f, 1f, Theme.Line2);
            Icons.Draw(m.Icon, x + 25f, y + 26f, 19f, Theme.Accent);
            Canvas.Text(m.Name, x + 44f, y + 26f, 14.5f, Theme.Bone, Face.Semi, Align.Left, w - 58f);
            Canvas.Hair(x + 12f, y + 50f, w - 24f, false, Theme.Line2);
            for (int i = 0; i < items.Count; i++)
            {
                var ir = new Rect(x + 6f, y + 54f + i * 36f, w - 12f, 34f);
                bool over = Ui.Over(ir);
                if (over) Canvas.Round(ir, 6f, Theme.A(Theme.Accent, 0.16f));
                Icons.Draw(icons[i], ir.x + 18f, ir.y + 17f, 16f, over ? Theme.Accent : Theme.Mute);
                Canvas.Text(items[i], ir.x + 38f, ir.y + 17f, 13.5f, over ? Theme.Bone : Theme.Sub, Face.Regular, Align.Left, w - 60f);
                if (Ui.Click(ir))
                {
                    _menuMod = null;
                    acts[i]();
                    break;
                }
            }
            if (!Io.Muted && (Io.Down || Io.RightDown) && !r.Contains(Io.Mouse) && _menuT > 0.5f) { _menuMod = null; Io.Down = Io.RightDown = false; }
            Canvas.Alpha = old;
            Canvas.PopClip();
            Canvas.SetLayer(0);
        }

        private static Rect ModalFrame(float w, float h)
        {
            _modalT = Io.Muted ? _modalT : Mathf.MoveTowards(_modalT, 1f, Io.Dt / 0.14f);
            float e = 1f - (1f - _modalT) * (1f - _modalT);
            Canvas.SetLayer(2);
            Canvas.PushNoClip();
            Canvas.Rect(0f, 0f, Canvas.W, Canvas.H, new Color(0.01f, 0.018f, 0.013f, 0.62f * e));
            Canvas.Alpha *= e;
            var r = new Rect((Canvas.W - w) * 0.5f, (Canvas.H - h) * 0.5f - 20f + (1f - e) * 12f, w, h);
            Canvas.Shadow(r.x, r.y, r.width, r.height, 14f, 34f, new Color(0f, 0f, 0f, 0.55f));
            Canvas.Round(r, 14f, new Color(0.043f, 0.066f, 0.052f, 1f));
            Canvas.RoundStroke(r, 14f, 1f, Theme.Line2);
            return r;
        }

        private static void ModalEnd(float alpha)
        {
            Canvas.Alpha = alpha;
            Canvas.PopClip();
            Canvas.SetLayer(0);
        }

        private static void DrawAsk()
        {
            if (_askRun == null) return;
            float a = Canvas.Alpha;
            float bh = Canvas.WrappedHeight(_askBody, 412f, 14f, 21f, Face.Regular);
            var r = ModalFrame(480f, 138f + bh);
            Icons.Draw("alerte", r.x + 44f, r.y + 44f, 26f, Theme.Warn);
            Canvas.Text(_askTitle, r.x + 68f, r.y + 44f, 19f, Theme.Bone, Face.Semi, Align.Left, 380f);
            Canvas.Wrapped(_askBody, r.x + 34f, r.y + 74f, 412f, 14f, 21f, Theme.Sub, Face.Regular, 0);
            float by = r.yMax - 54f;
            if (Ui.Button(new Rect(r.xMax - 34f - 140f, by, 140f, 34f), _askYes, "coche", Ui.Look.Solid) || (Io.Enter && !Io.Muted))
            {
                Io.Enter = false;
                var run = _askRun;
                _askRun = null;
                _confirmMod = null;
                run();
            }
            else if (Ui.Button(new Rect(r.xMax - 34f - 140f - 120f, by, 110f, 34f), L.S("Annuler", "Cancel"), null, Ui.Look.Soft)) { _askRun = null; _confirmMod = null; }
            ModalEnd(a);
        }

        private static void DrawCapture()
        {
            if (Keys.Capture == null) return;
            float a = Canvas.Alpha;
            var r = ModalFrame(460f, 190f);
            Icons.Draw("clavier", r.center.x, r.y + 46f, 34f, Theme.Accent);
            Canvas.Text(_keyTitle, r.center.x, r.y + 88f, 17f, Theme.Bone, Face.Semi, Align.Center, 400f);
            Canvas.Text(L.S("Appuie sur une touche…", "Press a key…"), r.center.x, r.y + 116f, 15f, Theme.Accent, Face.Semi, Align.Center);
            string sub = Keys.CaptureMods ? L.S("Ctrl, Maj et Alt se combinent. Retour arrière : aucune. Échap : annuler.", "Ctrl, Shift and Alt combine. Backspace: none. Esc: cancel.")
                : L.S("Échap : annuler.", "Esc: cancel.");
            Canvas.Text(sub, r.center.x, r.y + 154f, 12.5f, Theme.Mute, Face.Regular, Align.Center);
            ModalEnd(a);
        }
    }
}

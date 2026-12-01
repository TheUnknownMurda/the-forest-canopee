using System;
using UnityEngine;

namespace Canopee.Core
{
    internal enum Kind { Toggle, Action, Value, Choice }

    /// <summary>Quand le mod est utilisable.</summary>
    internal enum Need
    {
        Anywhere,   // même au menu principal
        World,      // en partie
        Host        // en partie, en solo ou en hébergeant
    }

    internal enum Page
    {
        Camp, Survie, Mouvement, Combat, Objets, Chantier, Nature, Ennemis, Faune, Vision, Carte,
        Groupe, Histoire, Fantaisie, Reglages
    }

    /// <summary>Un mod : interrupteur, action, valeur ou choix. Décrit par des appels chaînés dans Mods/.</summary>
    internal sealed class Mod
    {
        public string Id;
        public Kind Kind;
        public Page Page;
        public Tx Group, Name, Desc;
        public string Icon;
        public Need Need = Need.World;
        public Tx ConfirmText;
        public bool Volatile;       // jamais rallumé tout seul au lancement suivant
        public bool IsAccount;      // touche au compte Steam

        // interrupteur
        public bool On;
        public bool DefOn;
        public bool IsSetting;      // réglage : gardé d'une fois à l'autre, jamais compté ni coupé avec les mods

        /// <summary>Compte parmi les mods allumés.</summary>
        public bool Counts { get { return Kind == Kind.Toggle && !IsSetting && Page != Page.Reglages; } }

        // valeur (seule, ou réglage d'un interrupteur)
        public bool HasVal;
        public float Val, Def, Min, Max, Step;
        public string Fmt = "{0:0.##}";
        public bool Percent;

        // choix
        public Tx[] Options;
        public int Index, DefIndex;

        public Action OnEnter, OnExit, OnTick, OnLate, OnFixed, OnRun;
        public Action<float> OnVal;
        public Action<int> OnPick;
        public Func<float> Live;        // lit la vraie valeur du jeu
        public Func<string> Status;     // petit texte dynamique
        public Func<bool> Visible;

        public KeyCode Key, DefKey;
        public bool KCtrl, KShift, KAlt;
        public bool Fav, DefFav;

        private int _fails;
        private bool _entered;
        private string _search;

        /// <summary>Allumé et réellement utilisable en ce moment.</summary>
        public bool Active { get { return On && Usable; } }

        public bool Usable { get { return Why == null; } }

        /// <summary>Raison pour laquelle le mod est indisponible, ou null.</summary>
        public string Why
        {
            get
            {
                if (Need == Need.Anywhere) return null;
                if (!Game.InWorld) return L.S("Lance une partie", "Start a game");
                if (Game.Blocked) return L.S("L'hôte n'autorise pas les triches", "The host does not allow cheats");
                if (Need == Need.Host && Game.IsClient) return L.S("Réservé à l'hôte", "Host only");
                return null;
            }
        }

        // --- description chaînée -------------------------------------------------------------
        public Mod Tick(Action a) { OnTick = a; return this; }
        public Mod Late(Action a) { OnLate = a; return this; }
        public Mod Fixed(Action a) { OnFixed = a; return this; }
        public Mod Enter(Action a) { OnEnter = a; return this; }
        public Mod Exit(Action a) { OnExit = a; return this; }
        public Mod Change(Action<float> a) { OnVal = a; return this; }
        public Mod Host() { Need = Need.Host; return this; }
        public Mod Anywhere() { Need = Need.Anywhere; return this; }
        public Mod Once() { Volatile = true; return this; }
        public Mod Account() { IsAccount = true; return this; }
        public Mod Setting(bool on) { IsSetting = true; On = DefOn = on; return this; }
        public Mod Confirm(string fr, string en) { ConfirmText = new Tx(fr, en); return this; }
        public Mod Info(Func<string> f) { Status = f; return this; }
        public Mod When(Func<bool> f) { Visible = f; return this; }
        public Mod Read(Func<float> f) { Live = f; return this; }
        public Mod Pct() { Percent = true; return this; }
        public Mod Bind(KeyCode k) { Key = k; DefKey = k; return this; }
        public Mod Star() { Fav = true; DefFav = true; return this; }

        public Mod Slide(float min, float max, float def, float step, string fmt)
        {
            HasVal = true;
            Min = min; Max = max; Def = def; Val = def; Step = step; Fmt = fmt;
            return this;
        }

        // --- exécution -----------------------------------------------------------------------
        public void Set(bool on)
        {
            if (Kind != Kind.Toggle || On == on) return;
            On = on;
            _fails = 0;
            if (on) EnterNow(); else ExitNow();
            Store.Dirty();
            Mods.Changed();
        }

        public void Toggle() { Set(!On); }

        public void SetVal(float v)
        {
            if (!HasVal) return;
            if (Step > 0f) v = Mathf.Round(v / Step) * Step;
            v = Mathf.Clamp(v, Min, Max);
            Val = v;
            Store.Dirty();
            if (OnVal != null && (Kind == Kind.Value ? Usable : _entered))
            {
                try { OnVal(v); }
                catch (Exception e) { Failed("OnVal", e); }
            }
        }

        public void SetIndex(int i)
        {
            if (Options == null) return;
            Index = Mathf.Clamp(i, 0, Options.Length - 1);
            Store.Dirty();
            if (OnPick != null && Usable)
            {
                try { OnPick(Index); }
                catch (Exception e) { Failed("OnPick", e); }
            }
        }

        /// <summary>Déclenche l'action (ou bascule l'interrupteur). Renvoie faux si indisponible.</summary>
        public bool Run()
        {
            string why = Why;
            // hors partie, un interrupteur peut être armé d'avance
            if (why != null && !(Kind == Kind.Toggle && (On || !Game.InWorld)))
            {
                UI.Toast.Show(Name, why, UI.ToastKind.Warn, Icon);
                return false;
            }
            if (Kind == Kind.Toggle) { Toggle(); return true; }
            if (Kind == Kind.Choice) { SetIndex((Index + 1) % Options.Length); return true; }
            if (OnRun != null) Guard(OnRun, "OnRun");
            return true;
        }

        /// <summary>Le monde vient d'apparaître : on (ré)applique ce qui est allumé.</summary>
        public void WorldEntered()
        {
            _fails = 0;
            if (Need != Need.Anywhere) _entered = false;
            if (Kind == Kind.Toggle && On) EnterNow();
            else if (Kind == Kind.Value && Live == null && OnVal != null && !Mathf.Approximately(Val, Def)) SetVal(Val);
        }

        public void WorldLeft()
        {
            // les objets du monde n'existent plus : rien à restaurer
            if (Need != Need.Anywhere) _entered = false;
        }

        private void EnterNow()
        {
            if (_entered || !Usable) return;
            _entered = true;
            if (OnEnter != null) Guard(OnEnter, "OnEnter");
            if (HasVal && OnVal != null) SetVal(Val);
        }

        private void ExitNow()
        {
            if (!_entered) return;
            _entered = false;
            if (OnExit != null) Guard(OnExit, "OnExit");
        }

        public void DoTick() { if (On && Ready()) Guard(OnTick, "OnTick"); }

        public void DoLate() { if (On && Ready()) Guard(OnLate, "OnLate"); }

        public void DoFixed() { if (On && Ready()) Guard(OnFixed, "OnFixed"); }

        /// <summary>Coupe proprement un mod devenu inutilisable en cours de partie.</summary>
        public bool Ready()
        {
            if (!Usable)
            {
                if (_entered && Game.InWorld) ExitNow();
                return false;
            }
            if (!_entered) EnterNow();
            return true;
        }

        private void Guard(Action a, string where)
        {
            if (a == null) return;
            try
            {
                a();
                if (_fails > 0) _fails--;
            }
            catch (Exception e) { Failed(where, e); }
        }

        private void Failed(string where, Exception e)
        {
            _fails += 4;
            if (_fails <= 12) Log.Error("mod " + Id + " (" + where + ")", e);
            if (_fails > 80 && Kind == Kind.Toggle && On)
            {
                On = false;
                _entered = false;
                UI.Toast.Show(Name, L.S("Coupé : il ne fonctionne pas dans cette situation", "Switched off: it does not work here"), UI.ToastKind.Danger, Icon);
                Mods.Changed();
            }
        }

        public int FailScore { get { return _fails; } }

        // --- affichage -----------------------------------------------------------------------
        public string ValText(float v)
        {
            if (Percent) return Mathf.RoundToInt(v * 100f) + " %";
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, Fmt, v);
        }

        public string KeyText { get { return Key == KeyCode.None ? null : Keys.Label(Key, KCtrl, KShift, KAlt); } }

        /// <summary>Index de recherche : les deux langues, sans accents.</summary>
        public string SearchText
        {
            get
            {
                if (_search == null)
                    _search = Text.Fold(Name.Fr + " " + Name.En + " | " + Group.Fr + " " + Group.En + " | " + Desc.Fr + " " + Desc.En);
                return _search;
            }
        }
    }
}

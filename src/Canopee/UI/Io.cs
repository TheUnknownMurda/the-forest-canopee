using System.Collections.Generic;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Entrées souris / clavier de l'image en cours, et animations.</summary>
    internal static class Io
    {
        public static Vector2 Mouse, Delta;
        public static bool Down, Up, Held, RightDown, MiddleDown, RightHeld;
        public static float Wheel;
        public static string Typed = "";
        public static bool Back, Enter, Escape, Tab, Left, Right, UpKey, DownKey, Home, End, Delete;
        public static float Dt, Time;
        public static bool Muted;       // deuxième passe de dessin : ne plus réagir

        private static Vector2 _prev;

        // valeurs accumulées entre deux dessins (Update peut tourner plus vite que Repaint)
        private static bool _down, _up, _rdown, _mdown, _back, _enter, _esc, _tab, _left, _right, _upk, _downk, _home, _end, _del;
        private static float _wheel;
        private static string _typed = "";
        private static float _repeatAt;

        public static void Gather()
        {
            _down |= Input.GetMouseButtonDown(0);
            _up |= Input.GetMouseButtonUp(0);
            _rdown |= Input.GetMouseButtonDown(1);
            _mdown |= Input.GetMouseButtonDown(2);
            _wheel += Input.mouseScrollDelta.y;
            _enter |= Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            _esc |= Input.GetKeyDown(KeyCode.Escape);
            _tab |= Input.GetKeyDown(KeyCode.Tab);
            _home |= Input.GetKeyDown(KeyCode.Home);
            _end |= Input.GetKeyDown(KeyCode.End);
            _back |= Repeat(KeyCode.Backspace);
            _del |= Repeat(KeyCode.Delete);
            _left |= Repeat(KeyCode.LeftArrow);
            _right |= Repeat(KeyCode.RightArrow);
            _upk |= Repeat(KeyCode.UpArrow);
            _downk |= Repeat(KeyCode.DownArrow);
            string s = Input.inputString;
            for (int i = 0; i < s.Length; i++)
                if (s[i] >= ' ' && s[i] != 127) _typed += s[i];
        }

        private static bool Repeat(KeyCode k)
        {
            if (Input.GetKeyDown(k)) { _repeatAt = UnityEngine.Time.realtimeSinceStartup + 0.38f; return true; }
            if (Input.GetKey(k) && UnityEngine.Time.realtimeSinceStartup > _repeatAt)
            {
                _repeatAt = UnityEngine.Time.realtimeSinceStartup + 0.04f;
                return true;
            }
            return false;
        }

        public static void NewFrame()
        {
            Dt = Mathf.Clamp(UnityEngine.Time.unscaledDeltaTime, 0.0005f, 0.1f);
            Time = UnityEngine.Time.unscaledTime;
            var m = Input.mousePosition;
            Mouse = new Vector2(m.x / Canvas.S, (Screen.height - m.y) / Canvas.S);
            Delta = Mouse - _prev;
            _prev = Mouse;
            Held = Input.GetMouseButton(0);
            RightHeld = Input.GetMouseButton(1);
            Down = _down; Up = _up; RightDown = _rdown; MiddleDown = _mdown; Wheel = _wheel;
            Typed = _typed; Back = _back; Enter = _enter; Escape = _esc; Tab = _tab;
            Left = _left; Right = _right; UpKey = _upk; DownKey = _downk; Home = _home; End = _end; Delete = _del;
            _down = _up = _rdown = _mdown = _back = _enter = _esc = _tab = _left = _right = _upk = _downk = _home = _end = _del = false;
            _wheel = 0f;
            _typed = "";
            Muted = false;
#if DEV
            Dev.Bench.InjectIo();
#endif
        }

        /// <summary>Oublie tout ce qui a été accumulé (ouverture et fermeture du menu).</summary>
        public static void Flush()
        {
            _down = _up = _rdown = _mdown = _back = _enter = _esc = _tab = _left = _right = _upk = _downk = _home = _end = _del = false;
            _wheel = 0f;
            _typed = "";
            Clear();
        }

        public static void Clear()
        {
            Down = Up = RightDown = MiddleDown = false;
            Wheel = 0f;
            Typed = "";
            Back = Enter = Escape = Tab = Left = Right = UpKey = DownKey = Home = End = Delete = false;
        }

        // --- animations ----------------------------------------------------------------------
        private static readonly Dictionary<int, float> Vals = new Dictionary<int, float>();

        /// <summary>Glisse vers la cible. speed ~ 8 (doux) à 25 (vif).</summary>
        public static float Anim(int id, float target, float speed)
        {
            float v;
            if (!Vals.TryGetValue(id, out v)) { Vals[id] = target; return target; }
            if (Muted) return v;
            v = Mathf.Lerp(v, target, 1f - Mathf.Exp(-speed * Dt));
            if (Mathf.Abs(v - target) < 0.0015f) v = target;
            Vals[id] = v;
            return v;
        }

        public static void SetAnim(int id, float v) { Vals[id] = v; }

        public static int Id(string s, int salt) { return s.GetHashCode() * 486187739 + salt * 16777619; }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>
    /// Moteur de dessin 2D en mode immédiat : tout est converti en maillages anticrénelés,
    /// regroupés par calque (formes, puis images, puis textes). Coordonnées en « unités » :
    /// 1080 unités = la hauteur de l'écran (à l'échelle choisie près), y vers le bas.
    /// Le vieux moteur C# du jeu est lent : tableaux plats, tables d'angles, et mise en cache
    /// de ce qui ne bouge pas (icônes, textes, décor).
    /// </summary>
    internal static class Canvas
    {
        private const int LayerCount = 4;

        // indices sur 16 bits : au-delà, une forme de trop est simplement sautée
        private const int MaxVerts = 64000;

        private sealed class ImageCmd
        {
            public Texture Tex;
            public Rect Dst;
            public Rect Uv;
            public Color Tint;
        }

        private sealed class Batch
        {
            public readonly List<Vector3> V;
            public readonly List<Color32> C;
            public readonly List<Vector2> U;
            public readonly List<int> T;
            public Mesh Mesh;
            public readonly bool HasUv;

            public Batch(bool uv, int size)
            {
                HasUv = uv;
                V = new List<Vector3>(size);
                C = new List<Color32>(size);
                U = new List<Vector2>(uv ? size : 0);
                T = new List<int>(size * 2);
            }

            public void Clear() { V.Clear(); C.Clear(); U.Clear(); T.Clear(); }

            public void Upload()
            {
                if (Mesh == null)
                {
                    Mesh = new Mesh();
                    Mesh.hideFlags = HideFlags.HideAndDontSave;
                    Mesh.MarkDynamic();
                }
                Mesh.Clear();
                Mesh.SetVertices(V);
                Mesh.SetColors(C);
                if (HasUv) Mesh.SetUVs(0, U);
                Mesh.SetTriangles(T, 0, false);
                Mesh.bounds = BigBounds;
            }
        }

        private sealed class Layer
        {
            public readonly Batch Shapes = new Batch(false, 8192);
            public readonly List<ImageCmd> Images = new List<ImageCmd>();
            public readonly Batch[] Text = new Batch[Fonts.FaceCount];

            public Layer()
            {
                for (int i = 0; i < Text.Length; i++) Text[i] = new Batch(true, 1024);
            }
        }

        private static readonly Bounds BigBounds = new Bounds(Vector3.zero, new Vector3(1e6f, 1e6f, 1e6f));
        private static readonly Layer[] Layers = new Layer[LayerCount];
        private static readonly Stack<ImageCmd> ImagePool = new Stack<ImageCmd>();
        private static Layer _cur, _scratch;
        private static int _curIndex;
        private static Material _shapeMat;

        /// <summary>Pixels par unité.</summary>
        public static float S = 1f;
        /// <summary>Taille de l'écran en unités.</summary>
        public static float W = 1920f, H = 1080f;
        /// <summary>Opacité globale appliquée à tout ce qui est dessiné.</summary>
        public static float Alpha = 1f;

        // --- découpe -------------------------------------------------------------------------
        private static readonly List<Rect> ClipStack = new List<Rect>();
        private static Rect _clip;
        private static float _cx0, _cy0, _cx1, _cy1;        // la même, en pixels

        public static Rect Clip { get { return _clip; } }

        private static void SetClip(Rect r)
        {
            _clip = r;
            _cx0 = r.xMin * S;
            _cy0 = r.yMin * S;
            _cx1 = r.xMax * S;
            _cy1 = r.yMax * S;
        }

        public static void PushClip(float x, float y, float w, float h)
        {
            ClipStack.Add(_clip);
            float x0 = Mathf.Max(x, _clip.xMin), y0 = Mathf.Max(y, _clip.yMin);
            float x1 = Mathf.Min(x + w, _clip.xMax), y1 = Mathf.Min(y + h, _clip.yMax);
            SetClip(new Rect(x0, y0, Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0)));
        }

        public static void PushClip(Rect r) { PushClip(r.x, r.y, r.width, r.height); }

        /// <summary>Ignore la découpe en cours (infobulles, fenêtres).</summary>
        public static void PushNoClip()
        {
            ClipStack.Add(_clip);
            SetClip(new Rect(-10f, -10f, W + 20f, H + 20f));
        }

        public static void PopClip()
        {
            if (ClipStack.Count == 0) return;
            SetClip(ClipStack[ClipStack.Count - 1]);
            ClipStack.RemoveAt(ClipStack.Count - 1);
        }

        // --- cycle de vie --------------------------------------------------------------------
        public static bool Init()
        {
            if (_shapeMat != null) return true;
            var shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return false;
            _shapeMat = new Material(shader);
            _shapeMat.hideFlags = HideFlags.HideAndDontSave;
            _shapeMat.SetInt("_SrcBlend", 5);
            _shapeMat.SetInt("_DstBlend", 10);
            _shapeMat.SetInt("_Cull", 0);
            _shapeMat.SetInt("_ZWrite", 0);
            _shapeMat.SetInt("_ZTest", 8);
            _shapeMat.SetColor("_Color", Color.white);
            for (int i = 0; i < LayerCount; i++) Layers[i] = new Layer();
            _scratch = new Layer();
            return true;
        }

        public static void Begin(float scale)
        {
            S = Mathf.Max(0.35f, scale);
            W = Screen.width / S;
            H = Screen.height / S;
            Alpha = 1f;
            ClipStack.Clear();
            SetClip(new Rect(-10f, -10f, W + 20f, H + 20f));
            Discard();
            SetLayer(0);
        }

        /// <summary>Vide les calques sans toucher au reste.</summary>
        public static void Discard()
        {
            for (int i = 0; i < LayerCount; i++)
            {
                var l = Layers[i];
                l.Shapes.Clear();
                for (int j = 0; j < l.Images.Count; j++) { l.Images[j].Tex = null; ImagePool.Push(l.Images[j]); }
                l.Images.Clear();
                for (int f = 0; f < l.Text.Length; f++) l.Text[f].Clear();
            }
        }

        public static int CurrentLayer { get { return _curIndex; } }

        public static void SetLayer(int i)
        {
            _curIndex = Mathf.Clamp(i, 0, LayerCount - 1);
            _cur = Layers[_curIndex];
        }

#if DEV
        public static int LastVerts;
#endif

        /// <summary>Envoie tout à l'écran. À appeler pendant l'événement Repaint d'OnGUI.</summary>
        public static void Flush()
        {
#if DEV
            LastVerts = 0;
            for (int i = 0; i < LayerCount; i++)
            {
                LastVerts += Layers[i].Shapes.V.Count;
                for (int f = 0; f < Layers[i].Text.Length; f++) LastVerts += Layers[i].Text[f].V.Count;
            }
#endif
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, Screen.width, Screen.height, 0f);
            bool srgb = GL.sRGBWrite;
            GL.sRGBWrite = false;
            for (int i = 0; i < LayerCount; i++)
            {
                var l = Layers[i];
                if (l.Shapes.T.Count > 0)
                {
                    l.Shapes.Upload();
                    _shapeMat.SetPass(0);
                    Graphics.DrawMeshNow(l.Shapes.Mesh, Matrix4x4.identity);
                }
                for (int j = 0; j < l.Images.Count; j++)
                {
                    var c = l.Images[j];
                    if (c.Tex != null)
                        Graphics.DrawTexture(c.Dst, c.Tex, c.Uv, 0, 0, 0, 0, c.Tint);
                }
                for (int f = 0; f < l.Text.Length; f++)
                {
                    var t = l.Text[f];
                    if (t.T.Count == 0) continue;
                    var mat = Fonts.MaterialOf(f);
                    if (mat == null) continue;
                    t.Upload();
                    mat.SetPass(0);
                    Graphics.DrawMeshNow(t.Mesh, Matrix4x4.identity);
                }
            }
            GL.sRGBWrite = srgb;
            GL.PopMatrix();
        }

        /// <summary>Dessine tout de suite un maillage préparé (motif de fond), sous les calques.</summary>
        public static void DrawStatic(Mesh mesh, Matrix4x4 matrix, Color tint)
        {
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, Screen.width, Screen.height, 0f);
            bool srgb = GL.sRGBWrite;
            GL.sRGBWrite = false;
            _shapeMat.SetColor("_Color", tint);
            _shapeMat.SetPass(0);
            Graphics.DrawMeshNow(mesh, matrix);
            _shapeMat.SetColor("_Color", Color.white);
            GL.sRGBWrite = srgb;
            GL.PopMatrix();
        }

        // --- émission ------------------------------------------------------------------------
        private static int _t0;
        private static bool _cut;

        private static Color32 Fade(Color c)
        {
            c.a *= Alpha;
            return c;
        }

        /// <summary>Commence une forme qui tient dans ce cadre (pixels). Faux : rien à dessiner.</summary>
        private static bool Open(float x0, float y0, float x1, float y1)
        {
            if (x1 <= _cx0 || y1 <= _cy0 || x0 >= _cx1 || y0 >= _cy1) return false;
            var b = _cur.Shapes;
            if (b.V.Count > MaxVerts) return false;
            _cut = x0 < _cx0 || y0 < _cy0 || x1 > _cx1 || y1 > _cy1;
            _t0 = b.T.Count;
            return true;
        }

        private static void Close()
        {
            if (_cut) CutTriangles();
        }

        private static readonly List<Vector2> _pa = new List<Vector2>(12), _pb = new List<Vector2>(12);
        private static readonly List<Color> _ca = new List<Color>(12), _cb = new List<Color>(12);
        private static readonly List<int> _triCopy = new List<int>(256);

        /// <summary>Découpe les triangles de la forme en cours contre le rectangle actif.</summary>
        private static void CutTriangles()
        {
            var b = _cur.Shapes;
            _triCopy.Clear();
            for (int i = _t0; i < b.T.Count; i++) _triCopy.Add(b.T[i]);
            b.T.RemoveRange(_t0, b.T.Count - _t0);
            for (int i = 0; i < _triCopy.Count; i += 3)
            {
                int ia = _triCopy[i], ib = _triCopy[i + 1], ic = _triCopy[i + 2];
                Vector3 a = b.V[ia], d = b.V[ib], e = b.V[ic];
                bool aIn = a.x >= _cx0 && a.x <= _cx1 && a.y >= _cy0 && a.y <= _cy1;
                bool dIn = d.x >= _cx0 && d.x <= _cx1 && d.y >= _cy0 && d.y <= _cy1;
                bool eIn = e.x >= _cx0 && e.x <= _cx1 && e.y >= _cy0 && e.y <= _cy1;
                if (aIn && dIn && eIn) { b.T.Add(ia); b.T.Add(ib); b.T.Add(ic); continue; }
                if ((a.x < _cx0 && d.x < _cx0 && e.x < _cx0) || (a.x > _cx1 && d.x > _cx1 && e.x > _cx1)
                    || (a.y < _cy0 && d.y < _cy0 && e.y < _cy0) || (a.y > _cy1 && d.y > _cy1 && e.y > _cy1)) continue;
                _pa.Clear(); _ca.Clear();
                _pa.Add(a); _pa.Add(d); _pa.Add(e);
                _ca.Add(b.C[ia]); _ca.Add(b.C[ib]); _ca.Add(b.C[ic]);
                ClipEdge(0, _cx0, true); ClipEdge(0, _cx1, false);
                ClipEdge(1, _cy0, true); ClipEdge(1, _cy1, false);
                if (_pa.Count < 3) continue;
                int first = b.V.Count;
                for (int k = 0; k < _pa.Count; k++) { b.V.Add(_pa[k]); b.C.Add(_ca[k]); }
                for (int k = 2; k < _pa.Count; k++) { b.T.Add(first); b.T.Add(first + k - 1); b.T.Add(first + k); }
            }
        }

        private static void ClipEdge(int axis, float limit, bool keepGreater)
        {
            _pb.Clear(); _cb.Clear();
            int n = _pa.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = _pa[i], q = _pa[(i + 1) % n];
                float dp = keepGreater ? p[axis] - limit : limit - p[axis];
                float dq = keepGreater ? q[axis] - limit : limit - q[axis];
                if (dp >= 0f) { _pb.Add(p); _cb.Add(_ca[i]); }
                if ((dp >= 0f) != (dq >= 0f))
                {
                    float t = dp / (dp - dq);
                    _pb.Add(Vector2.Lerp(p, q, t));
                    _cb.Add(Color.Lerp(_ca[i], _ca[(i + 1) % n], t));
                }
            }
            _pa.Clear(); _ca.Clear();
            for (int i = 0; i < _pb.Count; i++) { _pa.Add(_pb[i]); _ca.Add(_cb[i]); }
        }

        // --- décor mis en cache --------------------------------------------------------------
        private sealed class Bake
        {
            public int Hash, Seen;
            public Vector3[] V;
            public Color32[] C;
            public int[] T;
        }

        private static readonly Dictionary<int, Bake> Bakes = new Dictionary<int, Bake>();

        /// <summary>Dessine des formes qui ne changent pas tant que « hash » reste le même : elles ne sont calculées qu'une fois.</summary>
        public static void Baked(int id, int hash, Action draw)
        {
            hash = hash * 397 ^ S.GetHashCode() ^ (Alpha.GetHashCode() * 31) ^ (Screen.width * 7919) ^ Screen.height;
            var b = _cur.Shapes;
            Bake k;
            if (!Bakes.TryGetValue(id, out k)) { k = new Bake(); Bakes[id] = k; }
            int first = b.V.Count;
            if (k.Hash == hash && k.V != null)
            {
                if (first + k.V.Length > MaxVerts) return;
                b.V.AddRange(k.V);
                b.C.AddRange(k.C);
                var src = k.T;
                var dst = b.T;
                for (int i = 0; i < src.Length; i++) dst.Add(first + src[i]);
                return;
            }
            int t0 = b.T.Count;
            draw();
            // on ne garde que ce qui est resté identique deux images de suite
            if (k.Hash != hash) { k.Hash = hash; k.V = null; return; }
            k.V = b.V.GetRange(first, b.V.Count - first).ToArray();
            k.C = b.C.GetRange(first, b.C.Count - first).ToArray();
            k.T = b.T.GetRange(t0, b.T.Count - t0).ToArray();
            for (int i = 0; i < k.T.Length; i++) k.T[i] -= first;
        }

        /// <summary>Petite forme monochrome (icône) calculée une fois, puis recopiée où l'on veut.</summary>
        internal sealed class Glyph
        {
            public float[] X, Y;
            public byte[] A;
            public int[] T;
            public float X0, Y0, X1, Y1;
        }

        /// <summary>Enregistre ce que « draw » dessine autour de l'origine.</summary>
        public static Glyph MakeGlyph(Action draw)
        {
            var cur = _cur;
            var clip = _clip;
            float alpha = Alpha;
            _cur = _scratch;
            _scratch.Shapes.Clear();
            SetClip(new Rect(-50000f, -50000f, 100000f, 100000f));
            Alpha = 1f;
            try { draw(); }
            finally
            {
                _cur = cur;
                Alpha = alpha;
                SetClip(clip);
            }
            var b = _scratch.Shapes;
            int n = b.V.Count;
            var g = new Glyph { X = new float[n], Y = new float[n], A = new byte[n], T = b.T.ToArray() };
            g.X0 = g.Y0 = float.MaxValue;
            g.X1 = g.Y1 = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = b.V[i];
                g.X[i] = p.x;
                g.Y[i] = p.y;
                g.A[i] = b.C[i].a;
                if (p.x < g.X0) g.X0 = p.x;
                if (p.y < g.Y0) g.Y0 = p.y;
                if (p.x > g.X1) g.X1 = p.x;
                if (p.y > g.Y1) g.Y1 = p.y;
            }
            b.Clear();
            return g;
        }

        public static void DrawGlyph(Glyph g, float x, float y, Color c)
        {
            if (g.T.Length == 0 || c.a <= 0f) return;
            float px = x * S, py = y * S;
            if (!Open(px + g.X0, py + g.Y0, px + g.X1, py + g.Y1)) return;
            var b = _cur.Shapes;
            Color32 ci = Fade(c), co = ci;
            co.a = 0;
            int first = b.V.Count, n = g.X.Length;
            var gx = g.X;
            var gy = g.Y;
            var ga = g.A;
            for (int i = 0; i < n; i++)
            {
                b.V.Add(new Vector3(px + gx[i], py + gy[i], 0f));
                byte a = ga[i];
                if (a == 255) b.C.Add(ci);
                else if (a == 0) b.C.Add(co);
                else
                {
                    var m = ci;
                    m.a = (byte)(ci.a * a / 255);
                    b.C.Add(m);
                }
            }
            var t = g.T;
            for (int i = 0; i < t.Length; i++) b.T.Add(first + t[i]);
            Close();
        }

        // --- rectangles ----------------------------------------------------------------------
        public static void Rect(float x, float y, float w, float h, Color c)
        {
            if (w <= 0f || h <= 0f || c.a <= 0f) return;
            Plain(x * S, y * S, (x + w) * S, (y + h) * S, Fade(c));
        }

        /// <summary>Rectangle uni, en pixels : découpé d'office.</summary>
        private static void Plain(float x0, float y0, float x1, float y1, Color32 c)
        {
            if (x0 < _cx0) x0 = _cx0;
            if (y0 < _cy0) y0 = _cy0;
            if (x1 > _cx1) x1 = _cx1;
            if (y1 > _cy1) y1 = _cy1;
            if (x1 <= x0 || y1 <= y0) return;
            var b = _cur.Shapes;
            int k = b.V.Count;
            if (k > MaxVerts) return;
            b.V.Add(new Vector3(x0, y0, 0f)); b.V.Add(new Vector3(x1, y0, 0f)); b.V.Add(new Vector3(x1, y1, 0f)); b.V.Add(new Vector3(x0, y1, 0f));
            b.C.Add(c); b.C.Add(c); b.C.Add(c); b.C.Add(c);
            b.T.Add(k); b.T.Add(k + 1); b.T.Add(k + 2); b.T.Add(k); b.T.Add(k + 2); b.T.Add(k + 3);
        }

        public static void RectV(float x, float y, float w, float h, Color top, Color bottom)
        {
            RectGrad(x, y, w, h, top, top, bottom, bottom);
        }

        public static void RectH(float x, float y, float w, float h, Color left, Color right)
        {
            RectGrad(x, y, w, h, left, right, right, left);
        }

        public static void RectGrad(float x, float y, float w, float h, Color tl, Color tr, Color br, Color bl)
        {
            if (w <= 0f || h <= 0f) return;
            float x0 = x * S, y0 = y * S, x1 = (x + w) * S, y1 = (y + h) * S;
            if (!Open(x0, y0, x1, y1)) return;
            var b = _cur.Shapes;
            int k = b.V.Count;
            b.V.Add(new Vector3(x0, y0, 0f)); b.V.Add(new Vector3(x1, y0, 0f)); b.V.Add(new Vector3(x1, y1, 0f)); b.V.Add(new Vector3(x0, y1, 0f));
            b.C.Add(Fade(tl)); b.C.Add(Fade(tr)); b.C.Add(Fade(br)); b.C.Add(Fade(bl));
            b.T.Add(k); b.T.Add(k + 1); b.T.Add(k + 2); b.T.Add(k); b.T.Add(k + 2); b.T.Add(k + 3);
            Close();
        }

        /// <summary>Ligne horizontale ou verticale d'un pixel net.</summary>
        public static void Hair(float x, float y, float len, bool vertical, Color c)
        {
            if (c.a <= 0f) return;
            float px = Mathf.Max(1f, Mathf.Round(S * 0.75f));
            float x0 = Mathf.Round(x * S), y0 = Mathf.Round(y * S);
            Plain(x0, y0, vertical ? x0 + px : x0 + len * S, vertical ? y0 + len * S : y0 + px, Fade(c));
        }

        // --- tracé en cours ------------------------------------------------------------------
        private static float[] _qx = new float[512], _qy = new float[512], _nx = new float[512], _ny = new float[512];
        private static int _n;

        private static void P(float x, float y)
        {
            if (_n == _qx.Length)
            {
                Array.Resize(ref _qx, _n * 2);
                Array.Resize(ref _qy, _n * 2);
                Array.Resize(ref _nx, _n * 2);
                Array.Resize(ref _ny, _n * 2);
            }
            _qx[_n] = x;
            _qy[_n] = y;
            _n++;
        }

        // quart de cercle : cosinus et sinus déjà calculés, par nombre de segments
        private static readonly float[][] _qcos = new float[17][], _qsin = new float[17][];

        private static void Quarter(int seg)
        {
            if (_qcos[seg] != null) return;
            var c = new float[seg + 1];
            var s = new float[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                double a = Math.PI * 0.5 * i / seg;
                c[i] = (float)Math.Cos(a);
                s[i] = (float)Math.Sin(a);
            }
            _qcos[seg] = c;
            _qsin[seg] = s;
        }

        private static void RoundPath(float x, float y, float w, float h, float r, int fixedSeg)
        {
            float x0 = x * S, y0 = y * S, x1 = (x + w) * S, y1 = (y + h) * S;
            float rr = r * S, lim = Mathf.Min(x1 - x0, y1 - y0) * 0.5f;
            if (rr > lim) rr = lim;
            _n = 0;
            if (rr < 0.5f && fixedSeg == 0)
            {
                P(x0, y0); P(x1, y0); P(x1, y1); P(x0, y1);
                return;
            }
            if (rr < 0.01f) rr = 0.01f;
            int seg = fixedSeg > 0 ? fixedSeg : Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(rr) * 1.6f), 3, 14);
            Quarter(seg);
            var c = _qcos[seg];
            var s = _qsin[seg];
            float l = x0 + rr, t = y0 + rr, ri = x1 - rr, bo = y1 - rr;
            for (int i = 0; i <= seg; i++) P(l - c[i] * rr, t - s[i] * rr);
            for (int i = 0; i <= seg; i++) P(ri + s[i] * rr, t - c[i] * rr);
            for (int i = 0; i <= seg; i++) P(ri + c[i] * rr, bo + s[i] * rr);
            for (int i = 0; i <= seg; i++) P(l - s[i] * rr, bo + c[i] * rr);
        }

        /// <summary>Ce rectangle (unités) est-il entièrement hors de la découpe ?</summary>
        private static bool Out(float x, float y, float w, float h)
        {
            return (x + w) * S <= _cx0 || (y + h) * S <= _cy0 || x * S >= _cx1 || y * S >= _cy1;
        }

        public static void Round(float x, float y, float w, float h, float r, Color c)
        {
            if (w <= 0f || h <= 0f || c.a <= 0f || Out(x, y, w, h)) return;
            var g = RoundGlyph(w, h, r, 0f);
            if (g != null) { DrawGlyph(g, x, y, c); return; }
            RoundPath(x, y, w, h, r, 0);
            FillPath(c, c, 0f, 0f, false);
        }

        // rectangles arrondis déjà calculés : la même taille revient des dizaines de fois par image
        private static readonly Dictionary<ulong, Glyph> _rounds = new Dictionary<ulong, Glyph>();
        private static bool _recording;

        private static Glyph RoundGlyph(float w, float h, float r, float th)
        {
            if (_recording) return null;
            ulong key = ((ulong)(uint)Mathf.RoundToInt(w * S * 8f) << 40) ^ ((ulong)(uint)Mathf.RoundToInt(h * S * 8f) << 20)
                ^ ((ulong)(uint)Mathf.RoundToInt(r * S * 8f) << 6) ^ (uint)Mathf.RoundToInt(th * S * 8f);
            Glyph g;
            if (_rounds.TryGetValue(key, out g))
            {
                if (g != null) return g;
                // vu une deuxième fois : on garde
                _recording = true;
                g = MakeGlyph(() =>
                {
                    if (th <= 0f) { RoundPath(0f, 0f, w, h, r, 0); FillPath(Color.white, Color.white, 0f, 0f, false); }
                    else { RoundPath(th * 0.5f, th * 0.5f, w - th, h - th, Mathf.Max(0f, r - th * 0.5f), 0); StrokePath(th * S, Color.white, true); }
                });
                _recording = false;
                _rounds[key] = g;
                return g;
            }
            if (_rounds.Count > 900) _rounds.Clear();
            _rounds[key] = null;
            return null;
        }

        public static void Round(Rect q, float r, Color c) { Round(q.x, q.y, q.width, q.height, r, c); }

        /// <summary>Rectangle arrondi en dégradé (vertical, ou horizontal).</summary>
        public static void RoundGrad(float x, float y, float w, float h, float r, Color a, Color b, bool horizontal)
        {
            if (w <= 0f || h <= 0f || Out(x, y, w, h)) return;
            RoundPath(x, y, w, h, r, 0);
            if (horizontal) FillPath(a, b, x * S, (x + w) * S, true);
            else FillPath(a, b, y * S, (y + h) * S, false);
        }

        public static void RoundStroke(float x, float y, float w, float h, float r, float th, Color c)
        {
            if (w <= 0f || h <= 0f || c.a <= 0f || Out(x, y, w, h)) return;
            var g = RoundGlyph(w, h, r, th);
            if (g != null) { DrawGlyph(g, x, y, c); return; }
            float o = th * 0.5f;
            RoundPath(x + o, y + o, w - th, h - th, Mathf.Max(0f, r - o), 0);
            StrokePath(th * S, c, true);
        }

        public static void RoundStroke(Rect q, float r, float th, Color c) { RoundStroke(q.x, q.y, q.width, q.height, r, th, c); }

        /// <summary>Ombre douce autour d'un rectangle arrondi.</summary>
        public static void Shadow(float x, float y, float w, float h, float r, float size, Color c)
        {
            if (Out(x - size, y - size, w + size * 2f, h + size * 2f)) return;
            const int rings = 5, seg = 6;
            if (!Open((x - size) * S, (y - size) * S, (x + w + size) * S, (y + h + size) * S)) return;
            var b = _cur.Shapes;
            int prev = -1;
            for (int k = 0; k <= rings; k++)
            {
                float t = (float)k / rings, e = size * t;
                RoundPath(x - e, y - e, w + 2f * e, h + 2f * e, r + e, seg);
                Color cc = c;
                cc.a = c.a * (1f - t) * (1f - t);
                var f = Fade(cc);
                int first = b.V.Count;
                for (int i = 0; i < _n; i++) { b.V.Add(new Vector3(_qx[i], _qy[i], 0f)); b.C.Add(f); }
                if (prev >= 0)
                    for (int i = 0; i < _n; i++)
                    {
                        int j = i + 1 == _n ? 0 : i + 1;
                        b.T.Add(prev + i); b.T.Add(first + i); b.T.Add(first + j);
                        b.T.Add(prev + i); b.T.Add(first + j); b.T.Add(prev + j);
                    }
                prev = first;
            }
            Close();
        }

        // --- cercles, arcs, secteurs ---------------------------------------------------------
        private static int SegFor(float rpx, float sweep)
        {
            return Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(1f, rpx)) * 5.5f * (sweep / 6.2831853f)), 3, 220);
        }

        private static void ArcPath(float cx, float cy, float rp, float a0, float a1, int n, bool last)
        {
            _n = 0;
            // rotation de proche en proche : deux appels trigonométriques au lieu de 2 n
            double step = (a1 - a0) / n, cs = Math.Cos(step), sn = Math.Sin(step);
            double x = Math.Cos(a0) * rp, y = Math.Sin(a0) * rp;
            int m = last ? n + 1 : n;
            for (int i = 0; i < m; i++)
            {
                P(cx + (float)x, cy + (float)y);
                double nx = x * cs - y * sn;
                y = x * sn + y * cs;
                x = nx;
            }
        }

        public static void Circle(float cx, float cy, float r, Color c)
        {
            if (r <= 0f || c.a <= 0f || Out(cx - r, cy - r, r * 2f, r * 2f)) return;
            float rp = r * S;
            ArcPath(cx * S, cy * S, rp, 0f, 6.2831853f, Mathf.Max(10, SegFor(rp, 6.2831853f)), false);
            FillPath(c, c, 0f, 0f, false);
        }

        /// <summary>Halo radial : opaque au centre, transparent au bord.</summary>
        public static void Glow(float cx, float cy, float r, Color c)
        {
            if (r <= 0f || c.a <= 0f) return;
            float px = cx * S, py = cy * S, rp = r * S;
            if (!Open(px - rp, py - rp, px + rp, py + rp)) return;
            Color e = c; e.a = 0f;
            Color m = c; m.a = c.a * 0.38f;
            var fc = Fade(c); var fm = Fade(m); var fe = Fade(e);
            var b = _cur.Shapes;
            int center = b.V.Count;
            b.V.Add(new Vector3(px, py, 0f));
            b.C.Add(fc);
            const int n = 40;
            ArcPath(0f, 0f, rp, 0f, 6.2831853f, n, false);
            int first = center + 1;
            for (int i = 0; i < n; i++)
            {
                b.V.Add(new Vector3(px + _qx[i] * 0.45f, py + _qy[i] * 0.45f, 0f)); b.C.Add(fm);
                b.V.Add(new Vector3(px + _qx[i], py + _qy[i], 0f)); b.C.Add(fe);
            }
            for (int i = 0; i < n; i++)
            {
                int p = first + i * 2, q = first + (i + 1 == n ? 0 : i + 1) * 2;
                b.T.Add(center); b.T.Add(p); b.T.Add(q);
                b.T.Add(p); b.T.Add(p + 1); b.T.Add(q + 1);
                b.T.Add(p); b.T.Add(q + 1); b.T.Add(q);
            }
            Close();
        }

        public static void CircleStroke(float cx, float cy, float r, float th, Color c)
        {
            if (r <= 0f || c.a <= 0f || Out(cx - r - th, cy - r - th, (r + th) * 2f, (r + th) * 2f)) return;
            float rp = r * S;
            ArcPath(cx * S, cy * S, rp, 0f, 6.2831853f, Mathf.Max(12, SegFor(rp, 6.2831853f)), false);
            StrokePath(th * S, c, true);
        }

        /// <summary>Arc ouvert. Angles en radians, 0 = droite, sens horaire.</summary>
        public static void Arc(float cx, float cy, float r, float a0, float a1, float th, Color c)
        {
            if (r <= 0f || c.a <= 0f || Mathf.Approximately(a0, a1)) return;
            float rp = r * S;
            ArcPath(cx * S, cy * S, rp, a0, a1, SegFor(rp, Mathf.Abs(a1 - a0)), true);
            StrokePath(th * S, c, false);
        }

        /// <summary>Secteur de couronne, avec une couleur intérieure et une couleur extérieure.</summary>
        public static void Sector(float cx, float cy, float r0, float r1, float a0, float a1, Color inner, Color outer)
        {
            if (r1 <= r0) return;
            float px = cx * S, py = cy * S, rp = r1 * S, k0 = r0 / r1;
            int n = SegFor(rp, Mathf.Abs(a1 - a0));
            ArcPath(0f, 0f, rp, a0, a1, n, true);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i <= n; i++)
            {
                float ax = _qx[i], ay = _qy[i], bx = ax * k0, by = ay * k0;
                if (ax < x0) x0 = ax; if (ax > x1) x1 = ax; if (ay < y0) y0 = ay; if (ay > y1) y1 = ay;
                if (bx < x0) x0 = bx; if (bx > x1) x1 = bx; if (by < y0) y0 = by; if (by > y1) y1 = by;
            }
            if (!Open(px + x0, py + y0, px + x1, py + y1)) return;
            var ci = Fade(inner);
            var co = Fade(outer);
            var b = _cur.Shapes;
            int first = b.V.Count;
            for (int i = 0; i <= n; i++)
            {
                b.V.Add(new Vector3(px + _qx[i] * k0, py + _qy[i] * k0, 0f)); b.C.Add(ci);
                b.V.Add(new Vector3(px + _qx[i], py + _qy[i], 0f)); b.C.Add(co);
            }
            for (int i = 0; i < n; i++)
            {
                int p = first + i * 2;
                b.T.Add(p); b.T.Add(p + 1); b.T.Add(p + 3); b.T.Add(p); b.T.Add(p + 3); b.T.Add(p + 2);
            }
            Close();
        }

        // --- lignes et polygones -------------------------------------------------------------
        public static void Line(float x0, float y0, float x1, float y1, float th, Color c)
        {
            if (c.a <= 0f) return;
            _n = 0;
            P(x0 * S, y0 * S);
            P(x1 * S, y1 * S);
            StrokePath(th * S, c, false);
        }

        /// <summary>Ligne brisée, points en unités.</summary>
        public static void Poly(List<Vector2> pts, float th, Color c, bool closed)
        {
            if (pts.Count < 2 || c.a <= 0f) return;
            _n = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 p = pts[i];
                P(p.x * S, p.y * S);
            }
            StrokePath(th * S, c, closed);
        }

        /// <summary>Ligne brisée dont les points sont donnés dans un repère local (icônes).</summary>
        public static void PolyAt(Vector2[] pts, float ox, float oy, float k, float th, Color c, bool closed)
        {
            if (pts.Length < 2 || c.a <= 0f) return;
            _n = 0;
            for (int i = 0; i < pts.Length; i++) P((ox + pts[i].x * k) * S, (oy + pts[i].y * k) * S);
            StrokePath(th * S, c, closed);
        }

        public static void FillAt(Vector2[] pts, float ox, float oy, float k, Color c)
        {
            if (pts.Length < 3 || c.a <= 0f) return;
            _n = 0;
            for (int i = 0; i < pts.Length; i++) P((ox + pts[i].x * k) * S, (oy + pts[i].y * k) * S);
            FillPath(c, c, 0f, 0f, false);
        }

        /// <summary>Polygone convexe plein, points en unités.</summary>
        public static void Convex(List<Vector2> pts, Color c)
        {
            if (pts.Count < 3 || c.a <= 0f) return;
            _n = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 p = pts[i];
                P(p.x * S, p.y * S);
            }
            FillPath(c, c, 0f, 0f, false);
        }

        public static void Triangle(float x0, float y0, float x1, float y1, float x2, float y2, Color c)
        {
            if (c.a <= 0f) return;
            _n = 0;
            P(x0 * S, y0 * S); P(x1 * S, y1 * S); P(x2 * S, y2 * S);
            FillPath(c, c, 0f, 0f, false);
        }

        private static void FillPath(Color a, Color b, float g0, float g1, bool gradX)
        {
            int n = _n;
            if (n < 3) return;
            var qx = _qx; var qy = _qy; var nx = _nx; var ny = _ny;
            // sens de parcours (la frange part toujours vers l'extérieur), cadre et normales
            float area = 0f, x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                int k = i + 1 == n ? 0 : i + 1;
                float x = qx[i], y = qy[i], dx = qx[k] - x, dy = qy[k] - y;
                area += x * qy[k] - qx[k] * y;
                if (x < x0) x0 = x;
                if (x > x1) x1 = x;
                if (y < y0) y0 = y;
                if (y > y1) y1 = y;
                float m = (float)Math.Sqrt(dx * dx + dy * dy);
                if (m > 1e-5f) { nx[i] = dy / m; ny[i] = -dx / m; }
                else nx[i] = ny[i] = 0f;
            }
            if (!Open(x0 - 1f, y0 - 1f, x1 + 1f, y1 + 1f)) return;
            float sign = area >= 0f ? 0.5f : -0.5f;
            bool grad = g1 != g0;
            Color32 ci = Fade(a), co = ci;
            co.a = 0;
            var bt = _cur.Shapes;
            var V = bt.V; var C = bt.C; var T = bt.T;
            int first = V.Count;
            for (int i = 0; i < n; i++)
            {
                int p = i == 0 ? n - 1 : i - 1;
                float vx = nx[i] + nx[p], vy = ny[i] + ny[p], l2 = vx * vx + vy * vy;
                if (l2 > 1e-4f)
                {
                    float q = 2f / l2;
                    if (q > 2f) q = 2f;
                    vx *= q; vy *= q;
                }
                else { vx = nx[i]; vy = ny[i]; }
                vx *= sign; vy *= sign;
                float x = qx[i], y = qy[i];
                if (grad)
                {
                    ci = Fade(Color.Lerp(a, b, ((gradX ? x : y) - g0) / (g1 - g0)));
                    co = ci;
                    co.a = 0;
                }
                V.Add(new Vector3(x - vx, y - vy, 0f)); C.Add(ci);
                V.Add(new Vector3(x + vx, y + vy, 0f)); C.Add(co);
            }
            for (int i = 2; i < n; i++) { T.Add(first); T.Add(first + (i - 1) * 2); T.Add(first + i * 2); }
            for (int i = 0; i < n; i++)
            {
                int p = first + i * 2, q = first + (i + 1 == n ? 0 : i + 1) * 2;
                T.Add(p); T.Add(p + 1); T.Add(q + 1); T.Add(p); T.Add(q + 1); T.Add(q);
            }
            Close();
        }

        private static void StrokePath(float th, Color c, bool closed)
        {
            int n = _n;
            if (n < 2) return;
            if (th < 1f) { c.a *= Mathf.Max(0.25f, th); th = 1f; }
            float half = th * 0.5f;
            const float f = 0.5f;
            var qx = _qx; var qy = _qy; var nx = _nx; var ny = _ny;
            int segs = closed ? n : n - 1;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                float x = qx[i], y = qy[i];
                if (x < x0) x0 = x;
                if (x > x1) x1 = x;
                if (y < y0) y0 = y;
                if (y > y1) y1 = y;
                if (i >= segs) continue;
                int k = i + 1 == n ? 0 : i + 1;
                float dx = qx[k] - x, dy = qy[k] - y, m = (float)Math.Sqrt(dx * dx + dy * dy);
                if (m > 1e-5f) { nx[i] = dy / m; ny[i] = -dx / m; }
                else if (i > 0) { nx[i] = nx[i - 1]; ny[i] = ny[i - 1]; }
                else { nx[i] = 0f; ny[i] = -1f; }
            }
            float grow = half * 2.2f + 2f;
            if (!Open(x0 - grow, y0 - grow, x1 + grow, y1 + grow)) return;
            if (!closed) { nx[n - 1] = nx[segs - 1]; ny[n - 1] = ny[segs - 1]; }
            Color32 ci = Fade(c), co = ci;
            co.a = 0;
            var bt = _cur.Shapes;
            var V = bt.V; var C = bt.C; var T = bt.T;
            int first = V.Count;
            float outer = half + f, inner = Mathf.Max(0.01f, half - f), ext = Mathf.Min(half * 0.6f, 1.2f);
            for (int i = 0; i < n; i++)
            {
                float vx, vy, x = qx[i], y = qy[i];
                bool cap = !closed && (i == 0 || i == n - 1);
                if (cap)
                {
                    vx = nx[i];
                    vy = ny[i];
                    // bout légèrement rallongé, pour des extrémités propres (normale = direction tournée)
                    float s = i == 0 ? -ext : ext;
                    x -= vy * s;
                    y += vx * s;
                }
                else
                {
                    int p = i == 0 ? n - 1 : i - 1;
                    vx = nx[i] + nx[p];
                    vy = ny[i] + ny[p];
                    float l2 = vx * vx + vy * vy;
                    if (l2 > 1e-3f)
                    {
                        float q = 2f / l2;
                        if (q > 2.2f) q = 2.2f;
                        vx *= q; vy *= q;
                    }
                    else { vx = nx[i]; vy = ny[i]; }
                }
                V.Add(new Vector3(x + vx * outer, y + vy * outer, 0f)); C.Add(co);
                V.Add(new Vector3(x + vx * inner, y + vy * inner, 0f)); C.Add(ci);
                V.Add(new Vector3(x - vx * inner, y - vy * inner, 0f)); C.Add(ci);
                V.Add(new Vector3(x - vx * outer, y - vy * outer, 0f)); C.Add(co);
            }
            for (int i = 0; i < segs; i++)
            {
                int k = first + i * 4, m = first + (i + 1 == n ? 0 : i + 1) * 4;
                T.Add(k); T.Add(k + 1); T.Add(m + 1); T.Add(k); T.Add(m + 1); T.Add(m);
                T.Add(k + 1); T.Add(k + 2); T.Add(m + 2); T.Add(k + 1); T.Add(m + 2); T.Add(m + 1);
                T.Add(k + 2); T.Add(k + 3); T.Add(m + 3); T.Add(k + 2); T.Add(m + 3); T.Add(m + 2);
            }
            Close();
        }

        // --- images --------------------------------------------------------------------------
        public static void Image(Texture tex, float x, float y, float w, float h, Color tint)
        {
            Image(tex, x, y, w, h, new Rect(0f, 0f, 1f, 1f), tint);
        }

        public static void Image(Texture tex, float x, float y, float w, float h, Rect uv, Color tint)
        {
            if (tex == null || w <= 0f || h <= 0f) return;
            float x0 = Mathf.Max(x, _clip.xMin), y0 = Mathf.Max(y, _clip.yMin);
            float x1 = Mathf.Min(x + w, _clip.xMax), y1 = Mathf.Min(y + h, _clip.yMax);
            if (x1 <= x0 || y1 <= y0) return;
            float u0 = uv.x + uv.width * (x0 - x) / w, u1 = uv.x + uv.width * (x1 - x) / w;
            float v1 = uv.y + uv.height * (1f - (y0 - y) / h), v0 = uv.y + uv.height * (1f - (y1 - y) / h);
            var c = ImagePool.Count > 0 ? ImagePool.Pop() : new ImageCmd();
            c.Tex = tex;
            c.Dst = new Rect(x0 * S, y0 * S, (x1 - x0) * S, (y1 - y0) * S);
            c.Uv = new Rect(u0, v0, u1 - u0, v1 - v0);
            // Graphics.DrawTexture : 0.5 = couleur d'origine
            c.Tint = new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, tint.a * 0.5f * Alpha);
            _cur.Images.Add(c);
        }

        // --- textes --------------------------------------------------------------------------
        /// <summary>Écrit une ligne. y = centre vertical de la ligne. Renvoie la largeur en unités.</summary>
        public static float Text(string s, float x, float y, float size, Color c, Face face, Align align)
        {
            return Text(s, x, y, size, c, face, align, 0f);
        }

        public static float Text(string s, float x, float y, float size, Color c, Face face)
        {
            return Text(s, x, y, size, c, face, Align.Left, 0f);
        }

        public static float Text(string s, float x, float y, float size, Color c)
        {
            return Text(s, x, y, size, c, Face.Regular, Align.Left, 0f);
        }

        public static float Text(string s, float x, float y, float size, Color c, Face face, Align align, float maxWidth)
        {
            if (string.IsNullOrEmpty(s) || c.a <= 0f) return 0f;
            int px = Fonts.Px(size);
            float baseline = Mathf.Round(y * S + px * Fonts.CenterOf(face));
            // hors de la découpe en hauteur : inutile de mesurer, sauf si l'appelant a besoin de la largeur
            var run = Fonts.RunOf(s, face, px, 0);
            if (maxWidth > 0f && run.Width > maxWidth * S) run = Fonts.RunOf(Fonts.Ellipsis(s, face, px, maxWidth * S), face, px, 0);
            if (baseline - px * 1.4f > _cy1 || baseline + px * 0.5f < _cy0) return run.Width / S;
            float pen = x * S;
            if (align == Align.Center) pen -= run.Width * 0.5f;
            else if (align == Align.Right) pen -= run.Width;
            DrawRun(run, Mathf.Round(pen), baseline, Fade(c), face);
            return run.Width / S;
        }

        private static void DrawRun(Fonts.Run run, float pen, float baseline, Color32 col, Face face)
        {
            var b = _cur.Text[(int)face];
            int n = run.Count;
            if (n == 0 || b.V.Count > MaxVerts) return;
            var V = b.V; var C = b.C; var U = b.U; var T = b.T;
            bool inside = pen + run.MinX >= _cx0 && pen + run.MaxX <= _cx1 && baseline + run.MinY >= _cy0 && baseline + run.MaxY <= _cy1;
            for (int i = 0; i < n; i++)
            {
                float x0 = pen + run.X0[i], x1 = pen + run.X1[i], y0 = baseline + run.Y0[i], y1 = baseline + run.Y1[i];
                Vector2 uTL = run.Uv[i * 4], uTR = run.Uv[i * 4 + 1], uBR = run.Uv[i * 4 + 2], uBL = run.Uv[i * 4 + 3];
                if (!inside)
                {
                    if (x1 <= _cx0 || x0 >= _cx1 || y1 <= _cy0 || y0 >= _cy1) continue;
                    if (x0 < _cx0 || x1 > _cx1 || y0 < _cy0 || y1 > _cy1)
                    {
                        float nx0 = Mathf.Max(x0, _cx0), nx1 = Mathf.Min(x1, _cx1), ny0 = Mathf.Max(y0, _cy0), ny1 = Mathf.Min(y1, _cy1);
                        float fx0 = (nx0 - x0) / (x1 - x0), fx1 = (nx1 - x0) / (x1 - x0);
                        float fy0 = (ny0 - y0) / (y1 - y0), fy1 = (ny1 - y0) / (y1 - y0);
                        Vector2 a = Bil(uTL, uTR, uBR, uBL, fx0, fy0), d = Bil(uTL, uTR, uBR, uBL, fx1, fy0);
                        Vector2 e = Bil(uTL, uTR, uBR, uBL, fx1, fy1), g = Bil(uTL, uTR, uBR, uBL, fx0, fy1);
                        uTL = a; uTR = d; uBR = e; uBL = g;
                        x0 = nx0; x1 = nx1; y0 = ny0; y1 = ny1;
                    }
                }
                int k = V.Count;
                V.Add(new Vector3(x0, y0, 0f)); V.Add(new Vector3(x1, y0, 0f)); V.Add(new Vector3(x1, y1, 0f)); V.Add(new Vector3(x0, y1, 0f));
                C.Add(col); C.Add(col); C.Add(col); C.Add(col);
                U.Add(uTL); U.Add(uTR); U.Add(uBR); U.Add(uBL);
                T.Add(k); T.Add(k + 1); T.Add(k + 2); T.Add(k); T.Add(k + 2); T.Add(k + 3);
            }
        }

        private static Vector2 Bil(Vector2 tl, Vector2 tr, Vector2 br, Vector2 bl, float fx, float fy)
        {
            return Vector2.Lerp(Vector2.Lerp(tl, tr, fx), Vector2.Lerp(bl, br, fx), fy);
        }

        public static float TextWidth(string s, float size, Face face)
        {
            if (string.IsNullOrEmpty(s)) return 0f;
            return Fonts.WidthPx(s, face, Fonts.Px(size)) / S;
        }

        /// <summary>Texte avec lettres espacées (petits titres).</summary>
        public static float Spaced(string s, float x, float y, float size, float gap, Color c, Face face)
        {
            if (string.IsNullOrEmpty(s)) return 0f;
            int px = Fonts.Px(size), gapPx = Mathf.Max(1, Mathf.RoundToInt(gap * S));
            float baseline = Mathf.Round(y * S + px * Fonts.CenterOf(face));
            var run = Fonts.RunOf(s, face, px, gapPx);
            if (c.a > 0f && baseline - px * 1.4f <= _cy1 && baseline + px * 0.5f >= _cy0)
                DrawRun(run, Mathf.Round(x * S), baseline, Fade(c), face);
            return run.Width / S;
        }

        /// <summary>Paragraphe avec retour à la ligne. y = haut. Renvoie la hauteur.</summary>
        public static float Wrapped(string s, float x, float y, float width, float size, float lineHeight, Color c, Face face, int maxLines)
        {
            var lines = Fonts.Wrap(s, face, Fonts.Px(size), width * S);
            int n = maxLines > 0 ? Mathf.Min(maxLines, lines.Count) : lines.Count;
            for (int i = 0; i < n; i++)
            {
                string line = lines[i];
                if (i == n - 1 && n < lines.Count) line = line + "…";
                Text(line, x, y + lineHeight * (i + 0.5f), size, c, face, Align.Left, width);
            }
            return n * lineHeight;
        }

        public static float WrappedHeight(string s, float width, float size, float lineHeight, Face face)
        {
            return Fonts.Wrap(s, face, Fonts.Px(size), width * S).Count * lineHeight;
        }
    }

    internal enum Align { Left, Center, Right }

    internal enum Face { Regular, Semi, Display }
}

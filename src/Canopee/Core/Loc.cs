namespace Canopee.Core
{
    /// <summary>Texte bilingue, résolu à l'affichage.</summary>
    internal struct Tx
    {
        public readonly string Fr, En;

        public Tx(string fr, string en) { Fr = fr; En = en; }

        public bool Empty { get { return string.IsNullOrEmpty(Fr); } }

        public override string ToString() { return L.Fr ? Fr : En; }

        public static implicit operator string(Tx t) { return L.Fr ? t.Fr : t.En; }
    }

    internal static class L
    {
        public static bool Fr = true;

        public static Tx T(string fr, string en) { return new Tx(fr, en); }

        public static string S(string fr, string en) { return Fr ? fr : en; }
    }
}

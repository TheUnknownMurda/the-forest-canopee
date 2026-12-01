using System.Text;

namespace Canopee.Core
{
    internal static class Text
    {
        private const string From = "àâäáçéèêëîïíôöóùûüúÿñ";
        private const string To = "aaaaceeeeiiiooouuuuyn";

        /// <summary>Minuscules sans accents, pour chercher.</summary>
        public static string Fold(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = char.ToLowerInvariant(s[i]);
                if (c == 'œ') { sb.Append("oe"); continue; }
                if (c == 'æ') { sb.Append("ae"); continue; }
                if (c == (char)0x2019) c = (char)0x27;
                int k = c > 127 ? From.IndexOf(c) : -1;
                sb.Append(k >= 0 ? To[k] : c);
            }
            return sb.ToString();
        }

        /// <summary>« walky_talky / GreatAxe » vers « Walky talky », « Great axe ».</summary>
        public static string Pretty(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '_' || c == '-') { sb.Append(' '); continue; }
                if (i > 0 && char.IsUpper(c) && char.IsLower(s[i - 1]))
                {
                    sb.Append(' ');
                    sb.Append(char.ToLowerInvariant(c));
                    continue;
                }
                sb.Append(i == 0 ? char.ToUpperInvariant(c) : c);
            }
            return sb.ToString().Trim();
        }

        /// <summary>« BOIS DE CERF » vers « Bois de cerf ».</summary>
        public static string Sentence(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string low = s.Trim().ToLowerInvariant();
            if (low.Length == 0) return "";
            return char.ToUpperInvariant(low[0]) + low.Substring(1);
        }
    }
}

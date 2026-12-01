using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TheForest.Items;
using TheForest.Utils;
using UnityEngine;
using Scene = TheForest.Utils.Scene;

namespace Canopee.Core
{
    /// <summary>Noms et icônes des objets, dans la langue de Canopée (traductions du jeu lui-même).</summary>
    internal static class Catalog
    {
        internal sealed class Entry
        {
            public Item Item;
            public string Name, Desc, Fold;
            public Texture Icon;
            public int Cat;
            public bool Holdable;       // a une place dans l'inventaire
        }

        private static Dictionary<string, string> _tr;
        private static bool _trFr;
        private static List<Entry> _items;
        private static int _itemsWorld = -1;
        private static bool _itemsFr;
        private static readonly Dictionary<int, Entry> ById = new Dictionary<int, Entry>();

        public static readonly Tx[] Cats =
        {
            new Tx("Tout", "All"), new Tx("Armes", "Weapons"), new Tx("Munitions", "Ammo"), new Tx("Vivres", "Food"), new Tx("Matériaux", "Materials"),
            new Tx("Outils", "Tools"), new Tx("Armures", "Armor"), new Tx("Histoire", "Story"), new Tx("Autres", "Other")
        };

        public static readonly string[] CatIcons = { "caisse", "epee", "cible", "viande", "buche", "cle", "chemise", "livre", "etoile" };

        // --- traductions du jeu --------------------------------------------------------------
        private static void LoadTr()
        {
            if (_tr != null && _trFr == L.Fr) return;
            _trFr = L.Fr;
            _tr = new Dictionary<string, string>();
            try
            {
                string p = Path.Combine(Path.Combine(Path.Combine(Application.dataPath, ".."), "lang"), L.Fr ? "Français.json" : "English.json");
                if (File.Exists(p)) Parse(File.ReadAllText(p, Encoding.UTF8), _tr);
            }
            catch (Exception e) { Log.Warn("traductions du jeu : " + e.Message); }
        }

        /// <summary>Lecture d'un objet JSON plat (clé et valeur texte).</summary>
        private static void Parse(string s, Dictionary<string, string> into)
        {
            int i = 0;
            string key = null;
            while (i < s.Length)
            {
                if (s[i] != '"') { i++; continue; }
                var sb = new StringBuilder();
                i++;
                while (i < s.Length && s[i] != '"')
                {
                    if (s[i] == '\\' && i + 1 < s.Length)
                    {
                        char c = s[++i];
                        if (c == 'n') sb.Append(' ');
                        else if (c == 'u' && i + 4 < s.Length) { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                        else if (c == 'r' || c == 't') sb.Append(' ');
                        else sb.Append(c);
                    }
                    else sb.Append(s[i]);
                    i++;
                }
                i++;
                if (key == null) key = sb.ToString();
                else { into[key] = sb.ToString(); key = null; }
            }
        }

        /// <summary>Retire les balises de couleur du jeu ([ff0404]…[-]).</summary>
        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('[') < 0) return s ?? "";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '[')
                {
                    int j = s.IndexOf(']', i);
                    if (j > 0 && (j - i == 2 || j - i == 7 || j - i == 9)) { i = j; continue; }
                }
                sb.Append(s[i]);
            }
            return sb.ToString().Trim();
        }

        // noms que le jeu n'a pas, ou pas bien
        private static readonly Dictionary<int, Tx> Names = new Dictionary<int, Tx>
        {
            { 51, new Tx("Lampe torche", "Flashlight") }, { 77, new Tx("Lapin vivant", "Live rabbit") }, { 81, new Tx("Balle de tennis", "Tennis ball") },
            { 100, new Tx("Mélange énergétique", "Energy mix") }, { 108, new Tx("Verre", "Glass") }, { 110, new Tx("Repas d'avion", "Plane meal") },
            { 133, new Tx("Jouet cassé (tête)", "Broken toy (head)") }, { 134, new Tx("Jouet cassé (bras)", "Broken toy (arm)") },
            { 135, new Tx("Jouet cassé (jambe)", "Broken toy (leg)") }, { 136, new Tx("Jouet cassé (torse)", "Broken toy (torso)") },
            { 139, new Tx("Carte de la grotte 2", "Cave 2 map") }, { 140, new Tx("Croix", "Cross") }, { 147, new Tx("Magazine de spéléologie", "Caver magazine") },
            { 148, new Tx("Magazine du yacht", "Yacht magazine") }, { 149, new Tx("Magazine de géologie", "Limestone magazine") },
            { 152, new Tx("Polaroid du yacht", "Yacht polaroid") }, { 153, new Tx("Polaroid de Virginia", "Polaroid of Virginia") },
            { 154, new Tx("Croquis du gouffre", "Sinkhole sketch") }, { 155, new Tx("Croquis de Virginia", "Sketch of Virginia") },
            { 169, new Tx("Carte complète", "Full map") }, { 176, new Tx("Brique de lait", "Milk carton") }, { 182, new Tx("Polaroid de l'ours en peluche", "Teddy bear polaroid") },
            { 183, new Tx("Coupure de journal", "Newspaper clipping") }, { 185, new Tx("Trophée de lapin", "Rabbit trophy") }, { 186, new Tx("Trophée de sanglier", "Boar trophy") },
            { 187, new Tx("Trophée de cerf", "Deer trophy") }, { 188, new Tx("Trophée de crocodile", "Crocodile trophy") }, { 189, new Tx("Trophée de raton laveur", "Raccoon trophy") },
            { 190, new Tx("Trophée de lézard", "Lizard trophy") }, { 191, new Tx("Trophée de mouette", "Seagull trophy") }, { 192, new Tx("Trophée d'écureuil", "Squirrel trophy") },
            { 193, new Tx("Trophée de tortue", "Tortoise trophy") }, { 194, new Tx("Trophée d'oie", "Goose trophy") }, { 195, new Tx("Trophée de requin", "Shark trophy") },
            { 202, new Tx("Prédiction", "Fortune note") }, { 203, new Tx("Livre de la grotte", "Cave book") }, { 208, new Tx("Dessin de Timmy", "Timmy's drawing") },
            { 209, new Tx("Magazine télé", "Reality TV magazine") }, { 217, new Tx("Croquis de l'artefact", "Artifact sketch") }, { 218, new Tx("Magazine scientifique", "Science magazine") },
            { 219, new Tx("Polaroid de Megan", "Polaroid of Megan") }, { 229, new Tx("Manifeste de cargaison", "Shipping manifest") },
            { 235, new Tx("Pièce d'ancien pistolet 4 sur 8", "Old pistol part 4 of 8") }, { 240, new Tx("Pinceau", "Paint brush") },
            { 243, new Tx("Ordonnance restrictive", "Restraining order") }, { 244, new Tx("Lettre de licenciement", "Termination letter") }, { 245, new Tx("Rapport de la morgue", "Morgue report") },
            { 246, new Tx("Page de Bible 1", "Bible page 1") }, { 247, new Tx("Page de Bible 2", "Bible page 2") }, { 303, new Tx("Page de Bible 3", "Bible page 3") },
            { 248, new Tx("Crayons de Megan", "Megan's crayons") }, { 249, new Tx("Photo de l'artefact", "Artifact photo") }, { 250, new Tx("Croquis de l'artefact 4", "Artifact sketch 4") },
            { 251, new Tx("Dessin de Megan : fleur", "Megan's drawing: flower") }, { 252, new Tx("Dessin de Megan : papa", "Megan's drawing: daddy") },
            { 253, new Tx("Dessin de Megan : licorne", "Megan's drawing: unicorn") }, { 254, new Tx("Dessin de Megan : dinosaure", "Megan's drawing: dinosaur") },
            { 255, new Tx("Courriel : l'avion", "E-mail: the plane") }, { 256, new Tx("Courriel : la photo", "E-mail: the photo") },
            { 258, new Tx("Polaroid de la carte d'accès 1", "Keycard polaroid 1") }, { 259, new Tx("Polaroid de la carte d'accès 2", "Keycard polaroid 2") },
            { 260, new Tx("Polaroid de la carte d'accès 3", "Keycard polaroid 3") }, { 263, new Tx("Publicité de tronçonneuse", "Chainsaw ad") },
            { 283, new Tx("Lampe pour arc", "Bow flashlight") }, { 287, new Tx("Lampe pour arc moderne", "Modern bow flashlight") },
            { 288, new Tx("Lampe pour tronçonneuse", "Chainsaw flashlight") }, { 289, new Tx("Lampe pour pistolet à silex", "Flintlock flashlight") },
            { 295, new Tx("Trophée d'Armsy", "Armsy trophy") }, { 296, new Tx("Trophée de bébé mutant", "Mutant baby trophy") },
            { 297, new Tx("Trophée de Cowman", "Cowman trophy") }, { 298, new Tx("Trophée de Virginia", "Virginia trophy") },
            { 305, new Tx("Clé de l'artefact", "Artifact key") }, { 308, new Tx("Plan de l'église", "Church blueprint") }, { 309, new Tx("Plan du deltaplane", "Hang glider blueprint") },
            { 310, new Tx("Plan des montagnes russes", "Roller coaster blueprint") }, { 311, new Tx("Plan de la tour", "Tower blueprint") }
        };

        private static readonly Dictionary<int, int> CatFix = BuildCats(
            "1:29,43,44,56,71,79,80,81,86,87,88,95,96,101,105,106,138,175,177,180,184,230,261,265,279,281,291,306",
            "2:82,83,107,231,307,144,262,36",
            "3:35,49,68,76,77,89,97,98,99,67,100,109,110,112,113,114,115,116,123,127,181,207,211,212,213,275,276,277,278,47,90",
            "4:31,33,34,37,38,41,42,46,53,54,57,60,78,91,94,103,104,108,126,129,131,132,178,205,206,280,292,293,232,233,234,235,236,237,238,241",
            "5:48,51,61,63,74,75,122,130,141,142,143,145,169,173,196,198,199,200,201,214,215,257,267,282,283,287,288,289,290,294",
            "6:92,137,204,299,301",
            "7:69,117,118,119,120,139,156,157,159,165,179,197,210,242,302,305,240",
            "8:185,186,187,188,189,190,191,192,193,194,195,295,296,297,298");

        private static Dictionary<int, int> BuildCats(params string[] src)
        {
            var d = new Dictionary<int, int>();
            foreach (var l in src)
            {
                int c = l[0] - '0';
                foreach (var id in l.Substring(2).Split(',')) d[int.Parse(id)] = c;
            }
            return d;
        }

        private static readonly string[] Proper = { "timmy", "Timmy", "megan", "Megan", "armsy", "Armsy", "virginia", "Virginia", "stronghold", "Stronghold" };

        private static string Capitals(string s)
        {
            for (int i = 0; i < Proper.Length; i += 2) s = s.Replace(Proper[i], Proper[i + 1]);
            return s;
        }

        public static string Tr(string key, string def)
        {
            LoadTr();
            string v;
            if (!string.IsNullOrEmpty(key) && _tr.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v.Replace("  ", " ").Trim();
            return def;
        }

        // --- objets --------------------------------------------------------------------------
        public static List<Entry> Items
        {
            get
            {
                if (_items != null && _itemsWorld == Game.WorldCount && _itemsFr == L.Fr) return _items;
                _items = new List<Entry>();
                ById.Clear();
                _itemsWorld = Game.WorldCount;
                _itemsFr = L.Fr;
                Item[] all;
                try { all = ItemDatabase.Items; }
                catch (Exception) { return _items; }
                var info = Scene.HudGui != null ? Scene.HudGui.InventoryItemsInfoCache : null;
                foreach (var it in all)
                {
                    var e = new Entry { Item = it, Cat = Category(it) };
                    HudGui.InventoryItemInfo ii = null;
                    if (info != null) info.TryGetValue(it._id, out ii);
                    string baseName = Text.Pretty(it._name);
                    if (ii != null)
                    {
                        e.Icon = ii._icon;
                        e.Name = Tr(ii._titleTextTranslationKey, string.IsNullOrEmpty(ii._titleText) ? baseName : Text.Sentence(ii._titleText));
                        e.Desc = Clean(Tr(ii._descriptionTextTranslationKey, ""));
                    }
                    if (string.IsNullOrEmpty(e.Name)) e.Name = baseName;
                    Tx fix;
                    e.Name = Names.TryGetValue(it._id, out fix) ? fix.ToString() : Capitals(Text.Sentence(e.Name));
                    if (e.Desc == null || e.Desc.EndsWith("%") || e.Desc.StartsWith("??")) e.Desc = "";
                    e.Desc = Capitals(e.Desc);
                    e.Holdable = LocalPlayer.Inventory != null && LocalPlayer.Inventory.InventoryItemViewsCache.ContainsKey(it._id);
                    e.Fold = Text.Fold(e.Name + " " + it._name + " " + it._id);
                    _items.Add(e);
                    ById[it._id] = e;
                }
                _items.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
                return _items;
            }
        }

        public static Entry Of(int id)
        {
            var l = Items;
            Entry e;
            return ById.TryGetValue(id, out e) ? e : null;
        }

        public static string ItemName(int id)
        {
            var e = Of(id);
            return e != null ? e.Name : "#" + id;
        }

        private static int Category(Item i)
        {
            int fix;
            if (CatFix.TryGetValue(i._id, out fix)) return fix;
            if (i.MatchType(Item.Types.Story)) return 7;
            if (i.MatchType(Item.Types.Armor)) return 6;
            if (i.MatchType(Item.Types.Ammo)) return 2;
            if (i.MatchType(Item.Types.Weapon) || i.MatchType(Item.Types.RangedWeapon) || i.MatchType(Item.Types.Projectile)) return 1;
            if (i.MatchType(Item.Types.Edible)) return 3;
            if (i.MatchType(Item.Types.CraftingMaterial) || i.MatchType(Item.Types.Plant)) return 4;
            if (i.MatchType(Item.Types.Special) || i.MatchType(Item.Types.CraftingTool) || i.MatchType(Item.Types.Equipment)) return 5;
            return 8;
        }
    }
}

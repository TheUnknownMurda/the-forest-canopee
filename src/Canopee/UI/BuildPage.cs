using System.Collections.Generic;
using Canopee.Core;
using TheForest.Buildings.Creation;
using TheForest.Utils;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Canopee.UI
{
    /// <summary>Catalogue des constructions : pose le plan, ou fais apparaître l'ouvrage fini.</summary>
    internal static class BuildPage
    {
        private sealed class Plan
        {
            public BuildingBlueprint Bp;
            public string Name, Fold;
            public int Cat;
            public bool Solid;
        }

        private static readonly Tx[] Cats =
        {
            new Tx("Tout", "All"), new Tx("Abris", "Shelters"), new Tx("Murs et sols", "Walls and floors"), new Tx("Feux", "Fires"), new Tx("Pièges et défense", "Traps and defence"),
            new Tx("Rangement", "Storage"), new Tx("Nourriture", "Food"), new Tx("Meubles et déco", "Furniture"), new Tx("Transport", "Transport"), new Tx("Effigies", "Effigies")
        };

        private static readonly string[] CatIcons = { "plan", "maison", "mur", "feu", "piege", "caisse", "pousse", "lit", "bateau", "crane" };

        // nom interne -> français | anglais | catégorie
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "TempShelter", "Abri temporaire|Temporary shelter|1" }, { "LeafShelter", "Abri de feuilles|Leaf shelter|1" }, { "Shelter", "Abri du chasseur|Hunting shelter|1" },
            { "LogCabin", "Cabane en rondins|Log cabin|1" }, { "LogCabinMed", "Grande cabane|Large log cabin|1" }, { "TreeHouse", "Cabane dans l'arbre|Tree house|1" },
            { "TreeHouseChatel", "Chalet dans l'arbre|Alpine tree house|1" }, { "Gazeebo", "Belvédère|Gazebo|1" }, { "Church", "Chapelle|Church|1" }, { "Tower", "Tour|Tower|1" },
            { "Wall", "Mur de rondins|Log wall|2" }, { "WallEx", "Mur libre|Custom wall|2" }, { "WallExH", "Mur libre horizontal|Custom horizontal wall|2" }, { "WallSmall", "Muret|Small wall|2" },
            { "WallDoorway", "Mur à porte|Doorway wall|2" }, { "WallWindow", "Mur à fenêtre|Window wall|2" }, { "StickFence", "Clôture de bâtons|Stick fence|2" }, { "RockFence", "Muret de pierres|Rock wall|2" },
            { "BoneFence", "Clôture d'os|Bone fence|2" }, { "Floor", "Plancher libre|Custom floor|2" }, { "FloorHole", "Trémie|Floor hole cutter|2" }, { "Foundation", "Fondation libre|Custom foundation|2" },
            { "Roof", "Toit libre|Custom roof|2" }, { "Stairs", "Escalier libre|Custom stairs|2" }, { "Staircase", "Escalier|Stairs|2" }, { "Platform", "Plateforme|Platform|2" },
            { "RockSidePlatform", "Plateforme de falaise|Cliff platform|2" }, { "PlatformBridge", "Pont|Bridge|2" }, { "TreePlatform", "Plateforme d'arbre|Tree platform|2" }, { "Walkway", "Passerelle|Walkway|2" },
            { "RockPathEx", "Sentier de pierres|Rock path|2" }, { "Dock", "Ponton|Dock|2" }, { "ClimbingRope", "Corde d'escalade|Climbing rope|2" }, { "Crane", "Grue|Crane|2" },
            { "Fire", "Feu de camp|Basic fire|3" }, { "FireRockPit", "Foyer de pierres|Fire pit|3" }, { "FireStand", "Brasero|Standing fire|3" }, { "FireParallel", "Feu parallèle|Parallel fire|3" },
            { "FireReflector", "Feu à réflecteur|Reflector fire|3" }, { "BonFire", "Bûcher|Bonfire|3" }, { "FirePlace", "Cheminée|Fireplace|3" }, { "SkullLight", "Lampe crâne|Skull lamp|3" },
            { "CeilingSkullLight", "Suspension crâne|Ceiling skull lamp|3" }, { "Decoration_BoneChandelier", "Lustre d'os|Bone chandelier|3" }, { "Signal", "Signal SOS|SOS signal|3" },
            { "WallDefensive", "Rempart|Defensive wall|4" }, { "WallDefensiveReinforcement", "Renfort de rempart|Wall reinforcement|4" }, { "WallDefensiveGate", "Porte de rempart|Defensive gate|4" }, { "DefensiveSpikes", "Pieux défensifs|Defensive spikes|4" },
            { "TrapDeadfall", "Piège à rondins|Deadfall trap|4" }, { "TrapPole", "Mâchoire de pieux|Pole trap|4" }, { "TrapRope", "Piège à corde|Noose trap|4" }, { "TrapSimple", "Piège à lames|Happy birthday trap|4" },
            { "TrapSpikedWall", "Mur de pieux piégé|Spiked wall trap|4" }, { "TrapSwingingRock", "Rocher balancier|Swinging rock trap|4" }, { "TrapTripWireExplosive", "Fil explosif|Explosive tripwire|4" },
            { "TrapTripWireMolotov", "Fil à molotov|Molotov tripwire|4" }, { "TrapLeafPile", "Fosse cachée|Leaf pile trap|4" }, { "RockThrower", "Catapulte|Rock thrower|4" }, { "Cage", "Cage|Cage|4" },
            { "LogHolder", "Porte-bûches|Log holder|5" }, { "LogHolderLarge", "Grand porte-bûches|Large log holder|5" }, { "LogSled", "Traîneau à bûches|Log sled|8" }, { "RockHolder", "Réserve de pierres|Rock holder|5" },
            { "RockHolderLarge", "Grande réserve de pierres|Large rock holder|5" }, { "StickHolder", "Réserve de bâtons|Stick holder|5" }, { "StickHolderLarge", "Grande réserve de bâtons|Large stick holder|5" },
            { "ItemStash", "Cache à objets|Item stash|5" }, { "WeaponRack", "Râtelier d'armes|Weapon rack|5" }, { "ArmorMannequin", "Mannequin d'armure|Armor mannequin|5" }, { "ExplosiveHolder", "Réserve d'explosifs|Explosives holder|5" },
            { "ArrowBasket", "Panier à flèches|Arrow basket|5" }, { "BoneBasket", "Panier à os|Bone basket|5" }, { "SnackHolder", "Réserve de collations|Snack holder|5" }, { "SkinRack", "Séchoir à peaux|Skin rack|5" },
            { "MedicineCabinet", "Armoire à pharmacie|Medicine cabinet|5" }, { "WallItemCache", "Cache murale|Wall cache|5" }, { "FloorItemCache", "Cache au sol|Floor cache|5" }, { "Wardrobe", "Penderie|Wardrobe|5" },
            { "Decoration_WallWeaponHolder", "Support d'arme mural|Wall weapon holder|5" }, { "Decoration_GroundWeaponHolder", "Support d'arme au sol|Ground weapon holder|5" },
            { "Garden", "Jardin|Garden|6" }, { "GardenEx", "Jardin libre|Custom garden|6" }, { "UndergroundGardenEx", "Jardin souterrain|Underground garden|6" }, { "RabbitTrap", "Piège à lapins|Rabbit trap|6" },
            { "FishTrap", "Nasse|Fish trap|6" }, { "DryingRack", "Séchoir|Drying rack|6" }, { "DryingRackLite", "Petit séchoir|Small drying rack|6" }, { "WaterCollector", "Collecteur d'eau|Water collector|6" },
            { "TreeSapCollector", "Collecteur de sève|Sap collector|6" }, { "Birdhouse", "Nichoir|Birdhouse|6" }, { "Decoration_WallPlantPot", "Pot mural|Wall planter|6" },
            { "WorkBench", "Banc|Bench|7" }, { "Bed", "Lit|Bed|7" }, { "Table", "Table|Table|7" }, { "TableSmall", "Petite table|Small table|7" }, { "Chair", "Chaise|Chair|7" }, { "BoneChair", "Trône d'os|Bone chair|7" },
            { "Couch", "Canapé|Couch|7" }, { "SideTable", "Guéridon|Side table|7" }, { "Coaster", "Dessous de verre|Coaster|7" }, { "Target", "Cible|Target|7" }, { "StickMarker", "Balise|Stick marker|7" },
            { "Decoration_deerSkin", "Tapis de cerf|Deer skin rug|7" }, { "Decoration_rabbitSkin", "Peau de lapin|Rabbit skin|7" }, { "Decoration_skull", "Crâne décoratif|Skull|7" }, { "Decoration_Trophy", "Trophée|Trophy|7" },
            { "Decoration_BoneFrame", "Cadre d'os|Bone frame|7" }, { "Decoration_StickFrame", "Cadre de bois|Stick frame|7" }, { "Decoration_RabbitWallRug", "Tapis mural|Wall rug|7" }, { "Coffin", "Cercueil|Coffin|7" }, { "Cross", "Croix|Cross|7" },
            { "Raft", "Radeau|Raft|8" }, { "RaftEx", "Radeau libre|Custom raft|8" }, { "RaftOarEx", "Rame de radeau|Raft oar|8" }, { "HouseBoat", "Maison flottante|House boat|8" }, { "Zipline", "Tyrolienne|Zipline|8" },
            { "ZiplineTree", "Tyrolienne d'arbre|Tree zipline|8" }, { "HangGlider", "Deltaplane|Hang glider|8" },
            { "EffigyHead", "Effigie à tête|Head effigy|9" }, { "EffigyLarge", "Grande effigie|Large effigy|9" }, { "EffigyRain", "Effigie de pluie|Rain effigy|9" }, { "EffigySmall", "Petite effigie|Small effigy|9" },
            { "EffigyEx", "Effigie libre|Custom effigy|9" }, { "TimmyEffigy", "Effigie de Timmy|Timmy effigy|9" }, { "TimmyEffigySitting", "Timmy assis|Sitting Timmy|9" }, { "MomEffigy", "Effigie de la mère|Mother effigy|9" },
            { "MomEffigySitting", "Mère assise|Sitting mother|9" }, { "TVeffigy", "Effigie télévision|TV effigy|9" }, { "Dogeffigy", "Effigie du chien|Dog effigy|9" }, { "CarEffigy", "Effigie voiture|Car effigy|9" }
        };

        private static List<Plan> _plans;
        private static int _world = -1;
        private static bool _fr;
        private static int _cat;
        private static string _find = "";

        private const int ScrollId = 50110;

        private static void Load()
        {
            if (_plans != null && _world == Game.WorldCount && _fr == L.Fr) return;
            _plans = new List<Plan>();
            _world = Game.WorldCount;
            _fr = L.Fr;
            if (Prefabs.Instance == null || Prefabs.Instance.Constructions == null) return;
            var seen = new HashSet<string>();
            foreach (var bp in Prefabs.Instance.Constructions._blueprints)
            {
                if (bp == null || bp._ghostPrefab == null) continue;
                string key = bp._type.ToString();
                if (key.StartsWith("Swap_") || key.EndsWith("OLD") || key.EndsWith("Anchor") || !seen.Add(key)) continue;
                var p = new Plan { Bp = bp };
                string raw;
                if (Names.TryGetValue(key, out raw))
                {
                    var s = raw.Split('|');
                    p.Name = L.Fr ? s[0] : s[1];
                    p.Cat = int.Parse(s[2]);
                }
                else { p.Name = Text.Pretty(key.Replace("Decoration_", "")); p.Cat = 7; }
                p.Fold = Text.Fold(p.Name + " " + key);
                p.Solid = bp._builtPrefab != null && bp._ghostPrefab.GetComponent<ICoopStructure>() == null;
                _plans.Add(p);
            }
            _plans.Sort((a, b) => a.Cat != b.Cat ? a.Cat.CompareTo(b.Cat) : string.Compare(a.Name, b.Name, System.StringComparison.CurrentCultureIgnoreCase));
        }

        public static void Draw(Rect area)
        {
            if (!Game.InWorld)
            {
                ItemsPage.Empty(area, "maison", L.S("Lance une partie pour ouvrir le catalogue.", "Start a game to open the catalogue."));
                return;
            }
            Load();
            float x = area.x, y = area.y;
            for (int i = 0; i < Cats.Length; i++)
            {
                bool clicked;
                float w = Ui.Chip(x, y, Cats[i], CatIcons[i], _cat == i, out clicked);
                if (clicked) { _cat = i; Ui.ResetScroll(ScrollId); }
                x += w + 7f;
                if (x > area.xMax - 170f && i < Cats.Length - 1) { x = area.x; y += 34f; }
            }
            bool submit;
            float fw = Mathf.Min(230f, area.xMax - x - 4f);
            if (fw < 140f) { x = area.x; y += 34f; fw = 230f; }
            if (Ui.Field(50120, new Rect(x + 4f, y - 2f, fw, 32f), ref _find, L.S("Filtrer…", "Filter…"), "loupe", out submit)) Ui.ResetScroll(ScrollId);

            string q = Text.Fold(_find.Trim());
            var view = new List<Plan>();
            for (int i = 0; i < _plans.Count; i++)
            {
                var p = _plans[i];
                if (_cat > 0 && p.Cat != _cat) continue;
                if (q.Length > 0 && p.Fold.IndexOf(q, System.StringComparison.Ordinal) < 0) continue;
                view.Add(p);
            }
            var list = new Rect(area.x, y + 44f, area.width - 14f, area.yMax - y - 44f);
            const float rh = 56f, gap = 8f;
            int cols = Mathf.Max(1, Mathf.FloorToInt(list.width / 330f));
            float cw = (list.width - gap * (cols - 1)) / cols;
            int rows = Mathf.CeilToInt((float)view.Count / cols);
            float oy = Ui.BeginScroll(ScrollId, list, rows * (rh + gap) + 10f);
            for (int i = 0; i < view.Count; i++)
            {
                var r = new Rect(list.x + (i % cols) * (cw + gap), oy + (i / cols) * (rh + gap), cw, rh);
                if (r.Overlaps(Canvas.Clip)) Row(view[i], r);
            }
            Ui.EndScroll();
        }

        private static void Row(Plan p, Rect r)
        {
            int id = Io.Id("plan", (int)p.Bp._type);
            bool over = Ui.Over(r);
            float h = Io.Anim(id, over ? 1f : 0f, 18f);
            Canvas.Round(r, 9f, Theme.Mix(Theme.Sheet, Theme.Raise, h * 0.8f));
            Canvas.RoundStroke(r, 9f, 1f, Theme.Mix(Theme.Line, Theme.Line2, h));
            Icons.Draw(CatIcons[p.Cat], r.x + 28f, r.center.y, 22f, Theme.Mix(Theme.Mute, Theme.Accent, h));
            float bw = 70f, bx = r.xMax - 10f - bw;
            Canvas.Text(p.Name, r.x + 52f, r.center.y, 14.5f, Theme.Bone, Face.Semi, Align.Left, bx - (p.Solid ? bw + 6f : 0f) - r.x - 60f);
            bool ok = !Game.Blocked;
            if (Ui.Button(new Rect(bx, r.center.y - 14f, bw, 28f), L.S("Plan", "Plan"), null, Ui.Look.Soft, ok)) Place(p);
            if (p.Solid && Ui.Button(new Rect(bx - bw - 6f, r.center.y - 14f, bw, 28f), L.S("Bâti", "Built"), null, Ui.Look.Ghost, ok && !Game.IsClient)) Spawn(p);
            if (over) Ui.Tip(id, p.Name, p.Solid ? L.S("Plan : tu le places toi-même. Bâti : l'ouvrage fini apparaît où tu regardes.", "Plan: you place it yourself. Built: the finished piece appears where you look.")
                : L.S("Plan : tu le traces toi-même. Avec la construction instantanée, il se bâtit aussitôt.", "Plan: you lay it out yourself. With instant building, it is built at once."), null);
        }

        private static void Place(Plan p)
        {
            Shell.SetOpen(false);
            if (LocalPlayer.Create.CreateMode) LocalPlayer.Create.CancelPlace();
            LocalPlayer.Create.CreateBuilding(p.Bp._type);
        }

        private static void Spawn(Plan p)
        {
            Vector3 pos;
            RaycastHit hit;
            if (Game.Aim(out hit, 60f)) pos = hit.point;
            else
            {
                pos = Game.Pos + LocalPlayer.Transform.forward * 8f;
                pos.y = Game.GroundY(pos);
            }
            var rot = Quaternion.Euler(0f, LocalPlayer.Transform.eulerAngles.y, 0f);
            if (BoltNetwork.isServer && p.Bp._builtPrefab.GetComponent<BoltEntity>() != null) BoltNetwork.Instantiate(p.Bp._builtPrefab, pos, rot);
            else Object.Instantiate(p.Bp._builtPrefab, pos, rot);
            Toast.Info(p.Name, L.S("Bâti", "Built"), "maison");
        }
    }
}

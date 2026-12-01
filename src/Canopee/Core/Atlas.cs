using System.Collections.Generic;
using UnityEngine;

namespace Canopee.Core
{
    /// <summary>Lieux fixes relevés en jeu : entrées de grottes, objets rares et objets d'histoire.</summary>
    internal static class Atlas
    {
        internal enum Mode { Ground, Exact, Cave }

        internal sealed class Place
        {
            public string Icon;
            public Tx Label;
            public int ItemId;          // objet : son nom vient du jeu
            public int Number;          // dessin de Timmy numéro…
            public Vector3 Pos;
            public Vector3 Inside;      // entrée de grotte : point d'arrivée à l'intérieur
            public bool HasInside;
            public int Group;           // 0 lieu, 1 grotte, 2 objet rare, 3 histoire
            public Mode Mode;
            public int CaveNum = -1;    // CaveNames, ou -1

            public string Name
            {
                get
                {
                    if (ItemId <= 0) return Label.ToString();
                    return Catalog.ItemName(ItemId) + (Number > 0 ? " " + Number : "");
                }
            }
        }

        public static readonly List<Place> All = new List<Place>();

        /// <summary>Nom d'une grotte (index de l'énumération du jeu).</summary>
        public static string CaveName(int i)
        {
            if (i >= 0 && i <= 9) return L.S("Grotte ", "Cave ") + (i + 1);
            if (i == 10) return L.S("Grotte finale", "Final cave");
            if (i == 11) return L.S("Grotte des neiges", "Snow cave");
            if (i > 11) return L.S("Grotte marine", "Sea cave");
            return "";
        }

        private static void Item(int group, int id, float x, float y, float z, int mode, int cave, string icon, int number)
        {
            All.Add(new Place { Group = group, ItemId = id, Pos = new Vector3(x, y, z), Mode = (Mode)mode, CaveNum = cave, Icon = icon, Number = number });
        }

        private static void Cave(string fr, string en, Vector3 outside, Vector3 inside, int cave, bool exact)
        {
            All.Add(new Place
            {
                Group = 1, Icon = "grotte", Label = new Tx(fr, en), Pos = outside, Inside = inside, HasInside = inside != Vector3.zero, CaveNum = cave,
                Mode = exact || inside != Vector3.zero && outside.y > 41f ? Mode.Exact : Mode.Ground
            });
        }

        private static void Spot(string icon, string fr, string en, Vector3 p, int mode, int cave)
        {
            All.Add(new Place { Group = 0, Icon = icon, Label = new Tx(fr, en), Pos = p, Mode = (Mode)mode, CaveNum = cave });
        }

        static Atlas()
        {
            // lieux
            Spot("epingle", "Lac aux oies", "Geese lake", new Vector3(690.0f, 45.0f, 420.0f), 0, -1);
            Spot("crane", "Village cannibale", "Cannibal village", new Vector3(-690.0f, 132.0f, 1128.0f), 0, -1);
            Spot("caisse", "Conteneurs échoués", "Stranded containers", new Vector3(1269.3f, 43.0f, 301.6f), 0, -1);
            Spot("crane", "Croix du prêtre", "The priest's cross", new Vector3(-919.5f, 48.8f, 18.5f), 0, -1);
            Spot("flamme", "Cime enneigée", "Snowy summit", new Vector3(-380.5f, 234.5f, -1407.0f), 0, -1);
            Spot("bateau", "Épave au large", "Wreck out at sea", new Vector3(1265.8f, 41.5f, 1541.1f), 0, -1);
            Spot("porte", "Porte du laboratoire", "Laboratory door", new Vector3(66.0f, -391.0f, 1310.0f), 2, 10);

            // entrées de grottes : dehors, dedans, numéro
            Cave("Grotte 1, entrée", "Cave 1, entrance", new Vector3(81.5f, 81.3f, 653.6f), new Vector3(73.7f, 81.0f, 653.4f), 0, false);
            Cave("Grotte 1, puits nord", "Cave 1, north shaft", new Vector3(-170.1f, 171.5f, 524.3f), Vector3.zero, 0, false);
            Cave("Grotte 1, sortie de Timmy", "Cave 1, Timmy's way out", new Vector3(-468.9f, 99.4f, 600.5f), Vector3.zero, 0, false);
            Cave("Grotte 1, corniche du gouffre", "Cave 1, sinkhole ledge", new Vector3(50.0f, -18.3f, 231.4f), new Vector3(48.6f, -17.4f, 239.0f), 0, true);
            Cave("Grotte 2, entrée", "Cave 2, entrance", new Vector3(-180.9f, 52.5f, 1016.4f), new Vector3(-186.8f, 52.1f, 1011.3f), 1, false);
            Cave("Grotte 2, puits du village cannibale", "Cave 2, cannibal village shaft", new Vector3(-690.9f, 132.0f, 1114.4f), Vector3.zero, 1, false);
            Cave("Grotte 3, entrée", "Cave 3, entrance", new Vector3(-891.6f, 57.5f, -12.5f), new Vector3(-888.7f, 58.9f, -19.6f), 2, false);
            Cave("Grotte 3, par le lac", "Cave 3, through the lake", new Vector3(-732.6f, 44.4f, 157.2f), new Vector3(-730.5f, 25.5f, 159.2f), 2, false);
            Cave("Grotte 4, puits", "Cave 4, shaft", new Vector3(-20.7f, 53.6f, 1228.5f), Vector3.zero, 3, false);
            Cave("Grotte 5, entrée", "Cave 5, entrance", new Vector3(603.5f, 66.7f, 939.4f), new Vector3(611.2f, 66.4f, 938.2f), 4, false);
            Cave("Grotte 5, puits", "Cave 5, shaft", new Vector3(789.8f, 74.1f, 852.6f), Vector3.zero, 4, false);
            Cave("Grotte 5, par le lac aux oies", "Cave 5, through geese lake", new Vector3(680.2f, 48.3f, 403.2f), new Vector3(681.4f, 29.1f, 404.1f), 4, false);
            Cave("Grotte 6, entrée est", "Cave 6, east entrance", new Vector3(770.5f, 79.6f, 110.4f), new Vector3(778.1f, 77.9f, 111.1f), 5, false);
            Cave("Grotte 6, entrée ouest", "Cave 6, west entrance", new Vector3(1090.2f, 78.2f, 258.2f), new Vector3(1084.6f, 76.7f, 263.4f), 5, false);
            Cave("Grotte 6, puits", "Cave 6, shaft", new Vector3(706.0f, 66.4f, 237.3f), Vector3.zero, 5, false);
            Cave("Grotte 7, entrée", "Cave 7, entrance", new Vector3(487.1f, 70.4f, -642.3f), new Vector3(485.7f, 70.4f, -650.0f), 6, false);
            Cave("Grotte 8, fond du gouffre", "Cave 8, sinkhole floor", new Vector3(92.3f, -301.2f, -146.4f), new Vector3(92.1f, -300.8f, -154.2f), 7, true);
            Cave("Grotte 9, puits", "Cave 9, shaft", new Vector3(-536.8f, 66.0f, -164.3f), Vector3.zero, 8, false);
            Cave("Grotte 9, puits de la corniche", "Cave 9, ledge shaft", new Vector3(380.1f, 61.0f, -178.0f), Vector3.zero, 8, false);
            Cave("Grotte 9, corniche du gouffre", "Cave 9, sinkhole ledge", new Vector3(88.0f, -125.5f, -172.6f), new Vector3(80.3f, -125.5f, -173.9f), 8, true);
            Cave("Grotte 9, autre corniche du gouffre", "Cave 9, other sinkhole ledge", new Vector3(242.4f, -123.1f, -123.4f), new Vector3(244.5f, -123.1f, -130.9f), 8, true);
            Cave("Grotte 10, puits", "Cave 10, shaft", new Vector3(488.5f, 51.0f, -84.6f), Vector3.zero, 9, false);
            Cave("Grotte finale, bassin du gouffre", "Final cave, sinkhole pool", new Vector3(174.5f, -310.6f, 67.9f), new Vector3(175.6f, -329.8f, 68.8f), 10, true);
            Cave("Grotte marine de l'épave", "Sea cave, junk boat", new Vector3(1262.9f, 4.0f, 1543.8f), new Vector3(1266.5f, -14.9f, 1542.5f), 12, false);
            Cave("Grotte marine de l'est", "Sea cave, east", new Vector3(-1244.3f, 8.0f, 1224.0f), new Vector3(-1243.1f, -11.2f, 1224.9f), 13, false);
            Cave("Grotte marine de l'ouest", "Sea cave, west", new Vector3(1479.9f, 4.2f, 66.7f), new Vector3(1481.0f, -15.0f, 67.6f), 14, false);

            // objets : groupe, identifiant, position, mode, grotte, icône, numéro
            Item(2, 144, 368.3f, 39.0f, 1394.3f, 1, -1, "poumon", 0);   // AirCanister
            Item(2, 144, -664.7f, -2.2f, -80.5f, 2, 2, "poumon", 0);   // AirCanister
            Item(2, 144, 691.6f, -88.2f, 390.0f, 2, 4, "poumon", 0);   // AirCanister
            Item(2, 144, 821.1f, -91.1f, 410.8f, 2, 4, "poumon", 0);   // AirCanister
            Item(2, 144, 902.7f, -92.0f, 523.0f, 2, 4, "poumon", 0);   // AirCanister
            Item(2, 144, 974.7f, -93.6f, 707.9f, 2, 4, "poumon", 0);   // AirCanister
            Item(2, 144, 863.6f, 43.2f, 45.8f, 2, 5, "poumon", 0);   // AirCanister
            Item(2, 144, 207.5f, -290.4f, -630.2f, 2, 7, "poumon", 0);   // AirCanister
            Item(2, 144, 719.1f, -266.7f, -485.2f, 2, 7, "poumon", 0);   // AirCanister
            Item(2, 144, -449.0f, -65.5f, -255.7f, 2, 8, "poumon", 0);   // AirCanister
            Item(2, 144, 515.0f, -206.4f, -32.5f, 2, 9, "poumon", 0);   // AirCanister
            Item(2, 305, 353.4f, 38.7f, 1387.0f, 1, -1, "cle", 0);   // artifactKey
            Item(2, 138, -295.7f, -88.7f, -159.7f, 2, 8, "epee", 0);   // Axe Climbing
            Item(2, 88, -268.7f, -67.7f, 1008.0f, 2, 1, "hache", 0);   // AxeModern
            Item(2, 86, 688.4f, -88.2f, 383.5f, 2, 4, "hache", 0);   // AxeRusty
            Item(2, 306, 1262.7f, -36.2f, 1693.9f, 2, 12, "cible", 0);   // BowCross
            Item(2, 267, 1288.9f, -71.4f, 622.6f, 2, 5, "camera", 0);   // Camcorder
            Item(2, 196, -653.4f, 96.4f, 1102.8f, 2, 1, "carte", 0);   // CaveMap
            Item(2, 261, -604.9f, -30.6f, 55.4f, 2, 2, "hache", 0);   // Chainsaw
            Item(2, 173, -650.0f, 94.9f, 1103.5f, 2, 1, "boussole", 0);   // Compass
            Item(2, 307, 3.7f, 80.4f, 1043.4f, 1, -1, "cible", 0);   // CrossbowAmmo
            Item(2, 307, 266.6f, 30.9f, -400.9f, 0, -1, "cible", 0);   // CrossbowAmmo
            Item(2, 307, 707.6f, 80.4f, 402.1f, 1, -1, "cible", 0);   // CrossbowAmmo
            Item(2, 307, 1353.7f, 50.6f, 1390.8f, 1, -1, "cible", 0);   // CrossbowAmmo
            Item(2, 307, 1592.2f, 37.0f, 563.5f, 0, -1, "cible", 0);   // CrossbowAmmo
            Item(2, 307, 1272.3f, -38.7f, 1679.0f, 2, 12, "cible", 0);   // CrossbowAmmo
            Item(2, 307, -1321.8f, -101.8f, 1215.4f, 2, 13, "cible", 0);   // CrossbowAmmo
            Item(2, 307, -1293.6f, -182.0f, 1229.5f, 2, 13, "cible", 0);   // CrossbowAmmo
            Item(2, 307, 1485.4f, -96.1f, 256.4f, 2, 14, "cible", 0);   // CrossbowAmmo
            Item(2, 175, -715.3f, 135.9f, 1245.3f, 0, -1, "bombe", 0);   // dynamite
            Item(2, 175, 51.5f, -19.4f, 226.7f, 1, -1, "bombe", 0);   // dynamite
            Item(2, 175, -264.6f, -72.2f, 1020.8f, 2, 1, "bombe", 0);   // dynamite
            Item(2, 44, -380.5f, 234.5f, -1407.0f, 0, -1, "flamme", 0);   // FlareGun
            Item(2, 107, -380.4f, 234.4f, -1406.9f, 0, -1, "cible", 0);   // FlareGunAmmo
            Item(2, 232, -769.4f, 125.0f, 1458.4f, 0, -1, "cible", 0);   // FlintLock part 1
            Item(2, 233, 768.3f, 96.2f, 1527.9f, 0, -1, "cible", 0);   // FlintLock part 2
            Item(2, 234, -43.0f, 55.9f, 1047.5f, 0, -1, "cible", 0);   // FlintLock part 3
            Item(2, 235, 831.8f, 91.8f, 442.4f, 1, -1, "cible", 0);   // FlintLock part 4
            Item(2, 236, 1154.2f, 43.3f, -525.2f, 0, -1, "cible", 0);   // FlintLock part 5
            Item(2, 237, 1608.2f, 46.9f, 663.3f, 0, -1, "cible", 0);   // FlintLock part 6
            Item(2, 238, 598.5f, 233.4f, -1140.1f, 0, -1, "cible", 0);   // FlintLock part 7
            Item(2, 241, 1428.3f, 108.4f, -1206.6f, 0, -1, "cible", 0);   // FlintLock part 8
            Item(2, 231, -391.4f, -47.5f, 107.8f, 2, 2, "cible", 0);   // flintlockAmmo
            Item(2, 231, -324.7f, -90.6f, 14.3f, 2, 2, "cible", 0);   // flintlockAmmo
            Item(2, 231, 737.9f, -88.8f, 394.5f, 2, 4, "cible", 0);   // flintlockAmmo
            Item(2, 231, 354.7f, -239.1f, -59.5f, 2, 7, "cible", 0);   // flintlockAmmo
            Item(2, 231, 719.2f, -267.6f, -515.7f, 2, 7, "cible", 0);   // flintlockAmmo
            Item(2, 291, 862.7f, 124.7f, -890.5f, 0, -1, "flamme", 0);   // Hairspray
            Item(2, 291, 1481.8f, 57.5f, -997.8f, 1, -1, "flamme", 0);   // Hairspray
            Item(2, 291, -655.7f, 105.7f, 1071.3f, 2, 1, "flamme", 0);   // Hairspray
            Item(2, 291, -504.6f, 17.6f, 777.9f, 2, 1, "flamme", 0);   // Hairspray
            Item(2, 291, 836.6f, 14.3f, 886.1f, 2, 4, "flamme", 0);   // Hairspray
            Item(2, 291, 187.1f, -90.9f, -837.4f, 2, 6, "flamme", 0);   // Hairspray
            Item(2, 180, -380.3f, -84.3f, 895.5f, 2, 0, "epee", 0);   // Katana
            Item(2, 210, 1290.0f, -72.4f, 615.8f, 2, 5, "cle", 0);   // Keycard
            Item(2, 265, 67.9f, -300.4f, 34.3f, 1, -1, "epee", 0);   // Machete
            Item(2, 240, -276.3f, -69.9f, 1025.5f, 2, 1, "pinceau", 0);   // PaintBrush
            Item(2, 240, 306.1f, 6.5f, -858.8f, 2, 6, "pinceau", 0);   // PaintBrush
            Item(2, 63, 217.8f, -90.3f, -826.3f, 2, 6, "pas", 0);   // Pedometer
            Item(2, 51, -457.3f, -80.1f, 900.0f, 2, 0, "ampoule", 0);   // PlasticTorch
            Item(2, 51, 1030.3f, -17.0f, 748.7f, 2, 4, "ampoule", 0);   // PlasticTorch
            Item(2, 51, 310.1f, 5.2f, -860.1f, 2, 6, "ampoule", 0);   // PlasticTorch
            Item(2, 143, 971.8f, -93.1f, 707.9f, 2, 4, "poumon", 0);   // Rebreather
            Item(2, 279, 712.6f, -265.5f, -518.8f, 2, 7, "cible", 0);   // RecurveBow
            Item(2, 280, 362.6f, 40.7f, 1392.3f, 1, -1, "cle", 0);   // TapeSticky
            Item(2, 280, -277.9f, -69.2f, 1015.0f, 2, 1, "cle", 0);   // TapeSticky
            Item(2, 184, 178.1f, -91.0f, -851.0f, 2, 6, "epee", 0);   // TennisRaquet
            Item(2, 61, 369.6f, 42.1f, 1388.2f, 1, -1, "note", 0);   // Walkman
            Item(2, 61, -323.4f, 71.9f, 825.3f, 2, 1, "note", 0);   // Walkman
            Item(2, 41, -372.8f, -84.7f, 885.6f, 2, 0, "horloge", 0);   // Watch
            Item(2, 41, 176.9f, -87.7f, -852.4f, 2, 6, "horloge", 0);   // Watch
            Item(3, 150, -915.6f, 53.5f, 19.5f, 0, -1, "livre", 0);   // Bible
            Item(3, 150, 294.7f, -193.8f, -841.0f, 2, 6, "livre", 0);   // Bible
            Item(3, 246, 325.8f, -238.7f, -73.3f, 2, 7, "livre", 0);   // BiblePage1
            Item(3, 247, 535.0f, -266.6f, 154.0f, 2, 9, "livre", 0);   // BiblePage2
            Item(3, 303, -645.2f, 93.9f, 1106.4f, 2, 1, "livre", 0);   // BiblePage3
            Item(3, 203, 646.2f, -197.7f, 336.4f, 2, 5, "livre", 0);   // BookDarkHaired
            Item(3, 269, 1077.6f, 62.2f, 292.8f, 2, 5, "camera", 0);   // CamcorderTape1
            Item(3, 272, 685.4f, -188.6f, 281.1f, 2, 5, "camera", 0);   // CamcorderTape2
            Item(3, 270, -198.2f, -101.6f, -217.8f, 2, 8, "camera", 0);   // CamcorderTape3
            Item(3, 271, 244.6f, -280.4f, -464.3f, 2, 7, "camera", 0);   // CamcorderTape4
            Item(3, 274, 151.9f, -330.0f, 707.9f, 2, 10, "camera", 0);   // CamcorderTape5
            Item(3, 117, 150.5f, 8.0f, 1296.6f, 2, 3, "note", 0);   // Cassette 2
            Item(3, 119, 440.2f, -268.0f, 126.4f, 2, 9, "note", 0);   // Cassette 3
            Item(3, 118, -485.0f, 19.0f, 791.4f, 2, 1, "note", 0);   // Cassette 4
            Item(3, 120, 275.6f, 44.8f, 1218.7f, 0, -1, "note", 0);   // Cassette 5
            Item(3, 120, -0.5f, 0.4f, 337.1f, 2, 0, "note", 0);   // Cassette 5
            Item(3, 263, -290.9f, -91.8f, -160.2f, 2, 8, "livre", 0);   // ChainsawAd
            Item(3, 140, -919.5f, 48.8f, 18.5f, 0, -1, "crane", 0);   // Cross
            Item(3, 140, -129.8f, 17.6f, 381.1f, 2, 0, "crane", 0);   // Cross
            Item(3, 140, 959.2f, -93.7f, 754.1f, 2, 4, "crane", 0);   // Cross
            Item(3, 202, 700.7f, -189.8f, 246.4f, 2, 5, "livre", 0);   // fortune
            Item(3, 148, 350.7f, 43.6f, 1388.4f, 1, -1, "livre", 0);   // Magazine
            Item(3, 209, -385.4f, 237.8f, -1404.8f, 1, -1, "livre", 0);   // Magazine_reality
            Item(3, 149, 441.0f, -268.1f, 126.8f, 2, 9, "livre", 0);   // MagazineLimestone
            Item(3, 176, 365.7f, 41.2f, 1387.8f, 1, -1, "livre", 0);   // MilkCarton
            Item(3, 245, -274.4f, -72.8f, 1025.6f, 2, 1, "livre", 0);   // MorgueReport
            Item(3, 183, -393.0f, -47.5f, 107.5f, 2, 2, "livre", 0);   // NewspaperStripper
            Item(3, 308, 1271.5f, -36.8f, 1693.9f, 2, 12, "livre", 0);   // PageChurch
            Item(3, 309, 1477.5f, -96.1f, 256.8f, 2, 14, "livre", 0);   // PageGlider
            Item(3, 310, -1304.1f, -179.4f, 1221.4f, 2, 13, "livre", 0);   // PageRollercoaster
            Item(3, 311, 1471.4f, -18.7f, 170.0f, 2, 14, "livre", 0);   // PageTower
            Item(3, 220, -324.7f, -90.5f, 14.8f, 2, 2, "photo", 0);   // PhotoCache1
            Item(3, 226, 130.6f, -122.0f, -155.6f, 1, -1, "photo", 0);   // PhotoCache2
            Item(3, 225, 684.1f, -9.8f, 570.1f, 2, 4, "photo", 0);   // PhotoCache3
            Item(3, 221, 185.7f, -280.0f, -587.4f, 2, 7, "photo", 0);   // PhotoCache4
            Item(3, 222, 313.7f, -29.0f, -852.3f, 2, 6, "photo", 0);   // PhotoCache5
            Item(3, 224, -902.0f, 57.0f, -4.5f, 0, -1, "photo", 0);   // PhotoCache8
            Item(3, 227, -228.8f, 62.7f, 563.3f, 2, 0, "photo", 0);   // PhotoCache9
            Item(3, 258, 101.5f, -332.2f, 451.1f, 2, 10, "photo", 0);   // PolaroidKeyCard1
            Item(3, 259, 275.2f, -319.9f, -591.6f, 2, 7, "photo", 0);   // PolaroidKeyCard2
            Item(3, 260, 221.5f, -41.1f, -733.3f, 2, 6, "photo", 0);   // PolaroidKeyCard3
            Item(3, 182, -177.8f, 53.6f, 1027.7f, 0, -1, "photo", 0);   // PolaroidTeddy
            Item(3, 182, 359.3f, 42.0f, 1393.1f, 1, -1, "photo", 0);   // PolaroidTeddy
            Item(3, 153, 366.8f, 40.4f, 1393.3f, 1, -1, "photo", 0);   // PolaroidVagz
            Item(3, 152, 275.2f, 44.5f, 1216.9f, 0, -1, "photo", 0);   // PolaroidYacht
            Item(3, 243, 313.3f, 6.0f, -859.1f, 2, 6, "livre", 0);   // RestrainingOrder
            Item(3, 229, 1269.3f, 43.0f, 301.6f, 0, -1, "livre", 0);   // shippingManifest
            Item(3, 217, 475.7f, -182.1f, -32.1f, 2, 9, "pinceau", 0);   // SketchArtifact
            Item(3, 208, -825.0f, 110.2f, 881.8f, 0, -1, "pinceau", 10);   // TimmyDrawing
            Item(3, 208, 66.1f, -392.1f, 1310.7f, 0, -1, "pinceau", 9);   // TimmyDrawing
            Item(3, 208, -434.5f, -18.4f, 589.3f, 2, 0, "pinceau", 2);   // TimmyDrawing
            Item(3, 208, -433.7f, -17.6f, 589.4f, 2, 0, "pinceau", 3);   // TimmyDrawing
            Item(3, 208, 41.3f, 79.4f, 670.8f, 2, 0, "pinceau", 1);   // TimmyDrawing
            Item(3, 208, -480.3f, 34.2f, 749.5f, 2, 1, "pinceau", 5);   // TimmyDrawing
            Item(3, 208, 873.5f, 10.2f, 804.8f, 2, 4, "pinceau", 6);   // TimmyDrawing
            Item(3, 208, 126.4f, -334.1f, 371.5f, 2, 10, "pinceau", 8);   // TimmyDrawing
            Item(3, 134, -791.3f, 30.4f, -1.2f, 2, 2, "ballon", 0);   // Toy_Arm
            Item(3, 134, 261.8f, 23.5f, -834.6f, 2, 6, "ballon", 0);   // Toy_Arm
            Item(3, 133, -441.4f, 18.3f, 953.7f, 2, 1, "ballon", 0);   // Toy_Head
            Item(3, 135, 843.5f, 15.5f, 884.6f, 2, 4, "ballon", 0);   // Toy_Leg
            Item(3, 135, 42.9f, -291.3f, -275.1f, 2, 7, "ballon", 0);   // Toy_Leg
            Item(3, 136, -434.8f, -20.0f, 591.4f, 2, 0, "ballon", 0);   // Toy_Torso
        }
    }
}

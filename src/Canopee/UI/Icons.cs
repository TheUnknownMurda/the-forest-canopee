using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>
    /// Icônes vectorielles dessinées pour Canopée, sur une grille de 24 x 24.
    /// l = ligne brisée, p = polygone fermé, f = polygone plein, c = cercle, d = disque,
    /// a = arc (cx cy r début fin, en degrés), r = rectangle arrondi, b = courbe de Bézier cubique.
    /// </summary>
    internal static class Icons
    {
        private sealed class Stroke
        {
            public Vector2[] Pts;
            public bool Closed, Fill;
        }

        private static readonly Dictionary<string, string> Src = new Dictionary<string, string>
        {
            // pages
            { "camp", "l 3 20 12 4 21 20;l 12 4 12 20;l 2 20 22 20;l 9.5 20 12 15.5 14.5 20" },
            { "coeur", "b 12 20 4 14.5 2.5 10 4.2 6.8;b 4.2 6.8 6 3.6 10.2 4 12 7.6;b 12 7.6 13.8 4 18 3.6 19.8 6.8;b 19.8 6.8 21.5 10 20 14.5 12 20" },
            { "pas", "l 13 3.5 10 9 13 12.5 11.5 17 8 20.5;l 13 12.5 17 14.5 18 20.5;l 10 9 6 10.5 5 14;l 11 8 15 9.5 18.5 8.5;d 14.8 3.4 1.7" },
            { "hache", "l 5 21 15.5 7.5;p 12 5.5 16 2.5 21 6.5 20.5 12 17.5 9.8 15.5 11" },
            { "sac", "r 5 8 14 13 3;a 12 8 4 180 360;l 5 13 19 13;r 9.5 11.5 5 4 1" },
            { "maison", "l 3 12 12 4 21 12;l 5.5 10 5.5 20 18.5 20 18.5 10;l 10 20 10 14 14 14 14 20" },
            { "arbre", "p 12 2 18 10 15 10 20 17 4 17 9 10 6 10;l 12 17 12 22" },
            { "crane", "b 6 15 2.5 11 4 3 12 3;b 12 3 20 3 21.5 11 18 15;l 18 15 17 20 7 20 6 15;c 9 11 1.9;c 15 11 1.9;l 12 14 11 16 13 16;l 10 20 10 18;l 14 20 14 18" },
            { "cerf", "l 12 22 9 15 9 11.5;l 12 22 15 15 15 11.5;l 9 11.5 12 13 15 11.5;l 9 11.5 6 8 5 3;l 6 8 2.5 6.5;l 6.6 9 8.5 4;l 15 11.5 18 8 19 3;l 18 8 21.5 6.5;l 17.4 9 15.5 4" },
            { "oeil", "b 2 12 6 5 18 5 22 12;b 22 12 18 19 6 19 2 12;c 12 12 3" },
            { "carte", "p 3 6 9 3.5 15 6.5 21 4 21 18 15 20.5 9 17.5 3 20;l 9 3.5 9 17.5;l 15 6.5 15 20.5" },
            { "groupe", "c 9 8 3.4;b 2.5 20 3 14.5 6 13 9 13;b 9 13 12 13 15 14.5 15.5 20;a 16 8 3 270 450;b 17.5 13.2 20 13.8 21.2 16 21.5 20" },
            { "livre", "b 12 6 9 4 5 4 3 5;l 3 5 3 19;b 3 19 5 18 9 18 12 20;b 12 20 15 18 19 18 21 19;l 21 19 21 5;b 21 5 19 4 15 4 12 6;l 12 6 12 20" },
            { "masque", "b 4 5 9 3 15 3 20 5;b 20 5 21 13 17 20 12 21;b 12 21 7 20 3 13 4 5;b 7 10 8 8.5 10 8.5 11 10;b 13 10 14 8.5 16 8.5 17 10;b 8 15 10 17.5 14 17.5 16 15" },
            { "reglages", "l 4 7 20 7;l 4 17 20 17;l 4 12 20 12;f 7 5 10 5 10 9 7 9;f 14 10 17 10 17 14 14 14;f 8.5 15 11.5 15 11.5 19 8.5 19" },
            // actions et états
            { "loupe", "c 10.5 10.5 6.5;l 15.5 15.5 21 21" },
            { "fermer", "l 5.5 5.5 18.5 18.5;l 18.5 5.5 5.5 18.5" },
            { "etoile", "p 12 3 14.6 9 21 9.6 16.2 13.8 17.7 20.2 12 16.8 6.3 20.2 7.8 13.8 3 9.6 9.4 9" },
            { "etoile2", "f 14.6 9 16.2 13.8 12 16.8 7.8 13.8 9.4 9;f 9.4 9 12 3 14.6 9;f 14.6 9 21 9.6 16.2 13.8;f 16.2 13.8 17.7 20.2 12 16.8;f 12 16.8 6.3 20.2 7.8 13.8;f 7.8 13.8 3 9.6 9.4 9" },
            { "cadenas", "r 5 11 14 10 2.5;a 12 11 4 180 360;d 12 16 1.3" },
            { "cadenas2", "r 5 11 14 10 2.5;a 12 10 4 180 320;d 12 16 1.3" },
            { "jouer", "p 7 4 20 12 7 20" },
            { "plus", "l 12 5 12 19;l 5 12 19 12" },
            { "moins", "l 5 12 19 12" },
            { "coche", "l 4.5 12.5 10 18 20 6.5" },
            { "droite", "l 9 5 16 12 9 19" },
            { "gauche", "l 15 5 8 12 15 19" },
            { "bas", "l 5 9 12 16 19 9" },
            { "haut", "l 5 15 12 8 19 15" },
            { "retour", "l 8 4 3 9 8 14;b 3 9 10 9 21 7 20 19" },
            { "courant", "l 12 3 12 12;a 12 13 8.2 -55 235" },
            { "info", "c 12 12 9;l 12 11 12 17;d 12 7.6 1.1" },
            { "alerte", "p 12 3.5 22 20.5 2 20.5;l 12 10 12 15;d 12 17.6 1.1" },
            { "clavier", "r 2 6 20 13 2.5;l 6 10 6.6 10;l 10 10 10.6 10;l 14 10 14.6 10;l 18 10 18.4 10;l 7 15 17 15" },
            { "epingle", "b 12 22 5 15 4 12 4 9.5;a 12 9.8 8 180 360;b 20 9.5 20 12 19 15 12 22;c 12 9.8 2.8" },
            { "drapeau", "l 5 22 5 3;b 5 4 9 2 13 6 19 4;l 19 4 19 13;b 19 13 13 15 9 11 5 13" },
            { "balise", "r 8 3 8 18 1.5;l 4 8 4 16;l 20 8 20 16" },
            { "disque", "r 4 4 16 16 2.5;l 8 4 8 9 16 9 16 4;r 8 13 8 7 1" },
            { "corbeille", "l 4 7 20 7;l 9 7 9 4 15 4 15 7;l 6 7 7 21 17 21 18 7;l 10 11 10 17;l 14 11 14 17" },
            // survie
            { "bouclier", "b 12 2.5 9 4.5 6 5.3 4 5.3;b 4 5.3 4 14 7 18.5 12 21.5;b 12 21.5 17 18.5 20 14 20 5.3;b 20 5.3 18 5.3 15 4.5 12 2.5" },
            { "eclair", "p 13 2 5 13.5 11 13.5 10 22 19 9.5 13 9.5" },
            { "goutte", "b 12 2.5 7 9 5 12 5 15;a 12 15 7 180 0;b 19 15 19 12 17 9 12 2.5" },
            { "viande", "b 4 20 1 12 8 2 16 4;b 16 4 24 7 20 17 12 18;b 12 18 9 18 7 20 4 20;c 15 9 2.4" },
            { "flocon", "l 12 2 12 22;l 3.3 7 20.7 17;l 20.7 7 3.3 17;l 9 4 12 6.5 15 4;l 9 20 12 17.5 15 20" },
            { "flamme", "b 12 2 13 8 19 10 18 16;b 18 16 17.4 20 14.5 22 12 22;b 12 22 9 22 6 19.5 6 15.5;b 6 15.5 6 12 9 11 9 7;b 9 7 11 8.5 12 6 12 2" },
            { "poumon", "l 12 3 12 11;b 12 9 9 10 8 12 8 12;b 9 7 5 10 3 15 3.5 19;b 3.5 19 6 21 10 20 10 17;l 10 17 10 11;b 15 7 19 10 21 15 20.5 19;b 20.5 19 18 21 14 20 14 17;l 14 17 14 11" },
            { "lune", "b 20 14 17 22 4 21 3.5 11;b 3.5 11 3.5 6 7 3 10 2.5;b 10 2.5 6 10 12 17 20 14" },
            { "cerveau", "b 12 4 8 1 4 4 5 8;b 5 8 2 10 3 15 6 16;b 6 16 6 20 10 21 12 19;b 12 4 16 1 20 4 19 8;b 19 8 22 10 21 15 18 16;b 18 16 18 20 14 21 12 19;l 12 4 12 19" },
            { "croix", "p 9.5 3 14.5 3 14.5 9.5 21 9.5 21 14.5 14.5 14.5 14.5 21 9.5 21 9.5 14.5 3 14.5 3 9.5 9.5 9.5" },
            { "chute", "l 12 3 12 15;l 7 10.5 12 15.5 17 10.5;l 4 20.5 20 20.5" },
            { "poids", "a 12 6.5 2.8 130 410;p 6 10 18 10 20.5 21 3.5 21" },
            { "batterie", "r 2.5 7 16 10 2;l 21 10.5 21 13.5;f 5 9.5 12 9.5 12 14.5 5 14.5" },
            { "lit", "l 3 6 3 20;l 3 16 21 16 21 20;l 21 16 21 12 11 10 11 16;c 7 12 2" },
            { "fantome", "b 5 20 4 8 6 3 12 3;b 12 3 18 3 20 8 19 20;l 19 20 16.6 18 14.3 20.5 12 18 9.7 20.5 7.4 18 5 20;d 9.4 10 1.2;d 14.6 10 1.2" },
            // mouvement
            { "vol", "l 2 13 9 11 13 3 15 3.5 14 10.5 20 9.5 22 11 14.5 14 12 20 10 20 10.5 14.5 4 15.5" },
            { "saut", "l 12 21 12 6;l 6.5 11 12 5 17.5 11;l 6 21 18 21" },
            { "vitesse", "a 12 14 9 180 360;l 12 14 17 8.5;l 2.5 18 21.5 18;d 12 14 1.4" },
            { "nage", "b 2 17 5 14.5 7 14.5 9.5 17;b 9.5 17 12 19.5 14 19.5 16.5 17;b 16.5 17 18.5 15 20 15 22 16.5;d 17.5 7.5 2;l 4 13 10 8 15 12.5" },
            { "viseur", "c 12 12 7;l 12 2 12 7;l 12 17 12 22;l 2 12 7 12;l 17 12 22 12" },
            { "plume", "b 4 20 5 10 12 4 20 4;b 20 4 20 12 14 18 7 17;l 4 20 14 10" },
            { "mur", "r 3 5 18 14 1.5;l 3 12 21 12;l 9 5 9 12;l 15 12 15 19" },
            { "ancre", "c 12 5 2.4;l 12 7.4 12 21;a 12 12 9 10 170;l 8 11 16 11" },
            { "boussole", "c 12 12 9.2;p 12 12 15.8 8.2 13.6 13.6 8.2 15.8 10.4 10.4" },
            // combat
            { "epee", "l 4 20 8.5 15.5;l 5 13.5 10.5 19;p 8.5 13.5 19 3 21 3 21 5 10.5 15.5" },
            { "arc", "b 5 3 20 4 20 20 21 19;l 5 3 21 19;l 3 21 14 10;l 3 21 3 17.5;l 3 21 6.5 21" },
            { "bombe", "c 10.5 14 7;l 15.5 9 18 6.5;b 18 6.5 19 4 21 5 21.5 3" },
            { "cible", "c 12 12 9;c 12 12 5;d 12 12 1.5" },
            { "poing", "r 5 8 14 10 3;l 8.5 8 8.5 12;l 12 8 12 12;l 15.5 8 15.5 12;b 5 13 8 14 11 14 11.5 12.5" },
            { "infini", "b 12 12 9 7 3 7 3 12;b 3 12 3 17 9 17 12 12;b 12 12 15 7 21 7 21 12;b 21 12 21 17 15 17 12 12" },
            { "scie", "r 2 10 7 8 2;p 9 11 20 11 22 13.5 20 16 9 16;l 11 9.5 12 11;l 14 9.5 15 11;l 17 9.5 18 11" },
            // objets, chantier
            { "caisse", "p 12 3 21 7.5 21 16.5 12 21 3 16.5 3 7.5;l 3 7.5 12 12 21 7.5;l 12 12 12 21" },
            { "aimant", "b 5 4 5 12 5 18 12 18;b 12 18 19 18 19 12 19 4;l 19 4 15 4;b 15 4 15 10 15 14 12 14;b 12 14 9 14 9 10 9 4;l 9 4 5 4;l 5 8 9 8;l 15 8 19 8" },
            { "marteau", "l 4 21 13 11;p 10 8 14.5 3 21 8 19 10.5 17 9 13.5 12.5" },
            { "cle", "c 8 8 4.5;l 11.3 11.3 20 20;l 17 17 19.5 14.5;l 14 14 16 12" },
            { "buche", "c 18 14 3.6;c 18 14 1.2;l 18 10.4 6 10.4;l 18 17.6 6 17.6;a 6 14 3.6 90 270;l 8 13 12 13" },
            { "chemise", "p 8 3 3 6 5 11 7.5 9.8 7.5 21 16.5 21 16.5 9.8 19 11 21 6 16 3 14 5.5 10 5.5" },
            { "plan", "r 3 4 18 16 2;l 3 9 21 9;l 8 9 8 20;l 12 13 17 13;l 12 16.5 15 16.5" },
            { "feuille", "b 4 20 3 9 10 3 21 3;b 21 3 21 14 15 21 4 20;l 4 20 14 10;l 9 15 9 10.5;l 12 12 16 12" },
            { "pousse", "l 12 21 12 11;b 12 13 6 13 4 9 4 5;b 4 5 9 5 12 8 12 13;b 12 11 13 7 16 5 20 5;b 20 5 20 9 17 12 12 11" },
            { "piege", "l 3 18 21 18;l 4 18 7 10 10 18;l 10 18 13 10 16 18;l 16 18 18.5 11 21 18" },
            // nature
            { "soleil", "c 12 12 4.4;l 12 2 12 5;l 12 19 12 22;l 2 12 5 12;l 19 12 22 12;l 5 5 7 7;l 17 17 19 19;l 19 5 17 7;l 7 17 5 19" },
            { "nuage", "b 7 19 2 19 1.5 12.5 6 11.5;b 6 11.5 6 5 15 4 16.5 10;b 16.5 10 23 10 23 19 17 19;l 17 19 7 19" },
            { "pluie", "b 7 14 2.5 14 2 8.5 6 7.5;b 6 7.5 6.5 2 15 1.5 16.5 6.5;b 16.5 6.5 22.5 6.5 22.5 14 17 14;l 17 14 7 14;l 8 17 7 20;l 12.5 17 11.5 21;l 17 17 16 20" },
            { "orage", "b 7 13 2.5 13 2 7.5 6 6.5;b 6 6.5 6.5 1.5 15 1 16.5 6;b 16.5 6 22.5 6 22.5 13 17 13;l 13 10 9.5 15.5 13 15.5 11 22" },
            { "vent", "b 2 9 10 9 14 9 14 6;a 12 6 2 0 -180;l 2 13 18 13;b 18 13 22 13 22 18 18.5 18;l 2 17 11 17;b 11 17 14 17 14 21 11.5 21" },
            { "horloge", "c 12 12 9;l 12 6.5 12 12 16 14.5" },
            { "sablier", "l 6 3 18 3;l 6 21 18 21;b 7 3 7 9 11 10 12 12;b 12 12 13 14 17 15 17 21;b 17 3 17 9 13 10 12 12;b 12 12 11 14 7 15 7 21" },
            { "herbe", "b 5 21 5 14 4 11 2.5 9;b 9 21 9 13 9.5 8 7.5 4;b 13 21 13 14 14 9 17 6;b 17 21 17.5 17 19 14 21.5 13;l 2 21 22 21" },
            { "brume", "l 4 7 16 7;l 8 11 21 11;l 3 15 14 15;l 9 19 20 19" },
            { "feu", "b 12 3 13 9 18 10 17 15;b 17 15 16 19 8 19 7 15;b 7 15 6.5 12 9 11 9 8;b 9 8 11 9 12 7 12 3;l 4 21 20 18;l 4 18 20 21" },
            // ennemis, faune
            { "griffe", "b 6 3 5 10 6 16 9 21;b 11 2.5 10.5 9 11.5 15 14 20;b 16 3.5 15.5 9 16.5 13 19 17" },
            { "pause", "r 6 4 4 16 1;r 14 4 4 16 1" },
            { "patte", "c 6 10 2;c 10 5.5 2;c 14.5 5.5 2;c 18.5 10 2;b 12 11.5 7 12 6 20 10 19.5;b 10 19.5 12 18.5 12.5 18.5 14.5 19.5;b 14.5 19.5 18.5 20 17.5 12 12 11.5" },
            { "poisson", "b 2 12 6 5 14 5 18 12;b 18 12 14 19 6 19 2 12;p 18 12 22 7.5 22 16.5;d 7 11 1" },
            { "oiseau", "b 2 10 6 6 9 8 12 13;b 12 13 15 8 18 6 22 10;b 2 10 6 9 9 11 12 13" },
            { "horde", "c 7 8 2.6;c 17 8 2.6;c 12 5.5 2.6;l 3 20 7 12.5 11 20;l 13 20 17 12.5 21 20;l 9 14 12 10 15 14" },
            { "geant", "c 12 5 2.6;l 12 8 12 15;l 5 11 19 11;l 8 22 12 15 16 22;l 2 4 2 8;l 22 4 22 8" },
            // vision
            { "radar", "c 12 12 9;c 12 12 4.5;l 12 12 18.4 5.6;d 15.5 14 1.2" },
            { "ampoule", "b 9 17 9 14 5.5 13 5.5 9;a 12 9 6.5 180 360;b 18.5 9 18.5 13 15 14 15 17;l 9 17 15 17;l 10 20.5 14 20.5" },
            { "camera", "r 2 7 13 11 2;p 15 11 22 7 22 18 15 14" },
            { "silhouette", "c 12 6 3.2;b 5 21 5 13 8 11.5 12 11.5;b 12 11.5 16 11.5 19 13 19 21" },
            { "cadre", "l 3 8 3 3 8 3;l 16 3 21 3 21 8;l 21 16 21 21 16 21;l 8 21 3 21 3 16" },
            { "pinceau", "l 20 3 10 13;b 10 13 6 13 7 18 3 20;b 3 20 8 22 12 19 11 15" },
            { "palette", "b 12 3 5 3 2 9 3 14;b 3 14 4 20 9 21.5 12 21;b 12 21 14 20.5 12 18 13.5 16.5;b 13.5 16.5 16 15 21 17.5 21.5 12;b 21.5 12 21.5 6 17 3 12 3;d 8 9 1.2;d 12.5 7 1.2;d 16.5 9 1.2;d 7 13.5 1.2" },
            { "ecran", "r 3 4 18 13 2;l 8 21 16 21;l 12 17 12 21" },
            // histoire, groupe
            { "trophee", "p 7 3 17 3 16 12 12 15 8 12;b 7 5 3 5 3 10 8 11;b 17 5 21 5 21 10 16 11;l 12 15 12 19;l 8 21 16 21" },
            { "avion", "p 12 2 13.5 9 22 14 22 16 13.5 13.5 13 19 16 21 8 21 11 19 10.5 13.5 2 16 2 14 10.5 9" },
            { "photo", "r 3 6 18 14 2;c 12 13 3.6;l 8 6 9.5 3.5 14.5 3.5 16 6" },
            { "porte", "r 6 3 12 18 1;d 15 12 1.1;l 3 21 21 21" },
            { "couronne", "p 3 8 8 12 12 5 16 12 21 8 19 19 5 19" },
            { "des", "r 4 4 16 16 3;d 8.5 8.5 1.3;d 15.5 8.5 1.3;d 12 12 1.3;d 8.5 15.5 1.3;d 15.5 15.5 1.3" },
            { "ballon", "c 12 9 6.5;l 12 15.5 12 22;l 10.5 17 13.5 17" },
            { "note", "c 7 18 3;l 10 18 10 5 20 3 20 15;c 17 15 3" },
            { "grotte", "b 2 20 3 8 7 4 12 4;b 12 4 17 4 21 8 22 20;b 8 20 8 13 10 11 12 11;b 12 11 14 11 16 13 16 20;l 2 20 22 20" },
            { "bateau", "p 3 15 21 15 18 20 6 20;l 12 15 12 3;p 12 4 18 12 12 12" },
            { "souris", "r 7 3 10 18 5;l 12 3 12 10" }
        };

        private static readonly Dictionary<string, List<Stroke>> _cache = new Dictionary<string, List<Stroke>>();

        public static bool Has(string name) { return name != null && Src.ContainsKey(name); }

        /// <summary>Dessine une icône centrée sur (cx, cy).</summary>
        public static void Draw(string name, float cx, float cy, float size, Color c) { Draw(name, cx, cy, size, c, 0f); }

        public static void Draw(string name, float cx, float cy, float size, Color c, float weight)
        {
            if (name == null || c.a <= 0f) return;
            Dictionary<int, Canvas.Glyph> sizes;
            if (!_glyphs.TryGetValue(name, out sizes)) { sizes = new Dictionary<int, Canvas.Glyph>(); _glyphs[name] = sizes; }
            // tailles au quart de pixel près, pour que les animations ne remplissent pas la mémoire
            int q = Mathf.RoundToInt(size * Canvas.S * 4f), key = q * 512 + Mathf.RoundToInt(weight * Canvas.S * 16f);
            Canvas.Glyph g;
            if (!sizes.TryGetValue(key, out g))
            {
                float sz = q / 4f / Canvas.S;
                g = Canvas.MakeGlyph(() => Trace(name, sz, weight));
                sizes[key] = g;
            }
            Canvas.DrawGlyph(g, cx, cy, c);
        }

        private static readonly Dictionary<string, Dictionary<int, Canvas.Glyph>> _glyphs = new Dictionary<string, Dictionary<int, Canvas.Glyph>>();

        private static void Trace(string name, float size, float weight)
        {
            var strokes = Get(name);
            if (strokes == null) return;
            float k = size / 24f;
            float th = weight > 0f ? weight : Mathf.Max(1.15f, size * 0.073f);
            for (int i = 0; i < strokes.Count; i++)
            {
                var s = strokes[i];
                if (s.Fill) Canvas.FillAt(s.Pts, -size * 0.5f, -size * 0.5f, k, Color.white);
                else Canvas.PolyAt(s.Pts, -size * 0.5f, -size * 0.5f, k, th, Color.white, s.Closed);
            }
        }

        private static List<Stroke> Get(string name)
        {
            if (name == null) return null;
            List<Stroke> list;
            if (_cache.TryGetValue(name, out list)) return list;
            string src;
            if (!Src.TryGetValue(name, out src)) { _cache[name] = null; return null; }
            list = new List<Stroke>();
            var pts = new List<Vector2>();
            bool openCurve = false;
            foreach (var cmd in src.Split(';'))
            {
                var tok = cmd.Trim().Split(' ');
                var n = new float[tok.Length - 1];
                for (int i = 1; i < tok.Length; i++) n[i - 1] = float.Parse(tok[i], CultureInfo.InvariantCulture);
                char op = tok[0][0];
                if (op == 'b')
                {
                    var p0 = new Vector2(n[0], n[1]);
                    // une courbe qui repart du dernier point prolonge le même trait
                    if (openCurve && pts.Count > 0 && (pts[pts.Count - 1] - p0).sqrMagnitude < 0.01f) { }
                    else
                    {
                        FlushCurve(list, pts, ref openCurve);
                        pts.Add(p0);
                    }
                    openCurve = true;
                    var p1 = new Vector2(n[2], n[3]);
                    var p2 = new Vector2(n[4], n[5]);
                    var p3 = new Vector2(n[6], n[7]);
                    for (int i = 1; i <= 10; i++)
                    {
                        float t = i / 10f, u = 1f - t;
                        pts.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
                    }
                    continue;
                }
                FlushCurve(list, pts, ref openCurve);
                if (op == 'l' || op == 'p' || op == 'f')
                {
                    var a = new Vector2[n.Length / 2];
                    for (int i = 0; i < a.Length; i++) a[i] = new Vector2(n[i * 2], n[i * 2 + 1]);
                    list.Add(new Stroke { Pts = a, Closed = op == 'p', Fill = op == 'f' });
                }
                else if (op == 'c' || op == 'd')
                {
                    int seg = op == 'd' ? 12 : Mathf.Clamp(Mathf.CeilToInt(n[2] * 3.2f), 10, 36);
                    var a = new Vector2[seg];
                    for (int i = 0; i < seg; i++)
                    {
                        float t = 6.2831853f * i / seg;
                        a[i] = new Vector2(n[0] + Mathf.Cos(t) * n[2], n[1] + Mathf.Sin(t) * n[2]);
                    }
                    list.Add(new Stroke { Pts = a, Closed = true, Fill = op == 'd' });
                }
                else if (op == 'a')
                {
                    float a0 = n[3] * Mathf.Deg2Rad, a1 = n[4] * Mathf.Deg2Rad;
                    int seg = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(a1 - a0) * Mathf.Sqrt(n[2]) * 2.4f), 4, 40);
                    var a = new Vector2[seg + 1];
                    for (int i = 0; i <= seg; i++)
                    {
                        float t = Mathf.Lerp(a0, a1, (float)i / seg);
                        a[i] = new Vector2(n[0] + Mathf.Cos(t) * n[2], n[1] + Mathf.Sin(t) * n[2]);
                    }
                    list.Add(new Stroke { Pts = a });
                }
                else if (op == 'r')
                {
                    float x = n[0], y = n[1], w = n[2], h = n[3], r = Mathf.Min(n[4], Mathf.Min(w, h) * 0.5f);
                    var a = new List<Vector2>();
                    for (int q = 0; q < 4; q++)
                    {
                        float ccx = q == 0 || q == 3 ? x + r : x + w - r, ccy = q < 2 ? y + r : y + h - r;
                        for (int i = 0; i <= 4; i++)
                        {
                            float t = Mathf.PI + q * Mathf.PI * 0.5f + Mathf.PI * 0.5f * i / 4f;
                            a.Add(new Vector2(ccx + Mathf.Cos(t) * r, ccy + Mathf.Sin(t) * r));
                        }
                    }
                    list.Add(new Stroke { Pts = a.ToArray(), Closed = true });
                }
            }
            FlushCurve(list, pts, ref openCurve);
            _cache[name] = list;
            return list;
        }

        private static void FlushCurve(List<Stroke> list, List<Vector2> pts, ref bool open)
        {
            if (pts.Count > 1)
            {
                bool closed = (pts[0] - pts[pts.Count - 1]).sqrMagnitude < 0.01f;
                if (closed) pts.RemoveAt(pts.Count - 1);
                list.Add(new Stroke { Pts = pts.ToArray(), Closed = closed });
            }
            pts.Clear();
            open = false;
        }
    }
}

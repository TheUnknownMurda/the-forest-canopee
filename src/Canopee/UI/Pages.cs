using System;
using System.Collections.Generic;
using Canopee.Core;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Les pages : nom, icône, accroche, onglets, cartes particulières.</summary>
    internal static class Pages
    {
        private sealed class Def
        {
            public Tx Name, Blurb;
            public string Icon;
            public Tx[] Tabs;
            public Action<Rect>[] Custom;       // par onglet ; null = les mods de la page
        }

        private static readonly Def[] Defs =
        {
            new Def { Name = new Tx("Camp", "Camp"), Icon = "camp", Blurb = new Tx("Tes favoris et tes préréglages, à portée de main.", "Your favourites and presets, close at hand.") },
            new Def { Name = new Tx("Survie", "Survival"), Icon = "coeur", Blurb = new Tx("Santé, faim, froid, souffle : tout ce qui te garde en vie.", "Health, hunger, cold, breath: everything that keeps you alive.") },
            new Def { Name = new Tx("Mouvement", "Movement"), Icon = "pas", Blurb = new Tx("Vitesse, saut, vol et téléportation.", "Speed, jump, flight and teleports.") },
            new Def { Name = new Tx("Combat", "Combat"), Icon = "hache", Blurb = new Tx("Armes, munitions, explosifs et outils.", "Weapons, ammo, explosives and tools.") },
            new Def { Name = new Tx("Objets", "Items"), Icon = "sac", Blurb = new Tx("Tout l'inventaire du jeu, à prendre ou à poser.", "The game's whole inventory, to take or to drop."),
                Tabs = new[] { new Tx("Inventaire", "Inventory"), new Tx("Mods", "Mods") }, Custom = new Action<Rect>[] { ItemsPage.Draw, null } },
            new Def { Name = new Tx("Chantier", "Building"), Icon = "maison", Blurb = new Tx("Construire vite, partout, et pour longtemps.", "Build fast, anywhere, and to last."),
                Tabs = new[] { new Tx("Mods", "Mods"), new Tx("Catalogue", "Catalogue") }, Custom = new Action<Rect>[] { null, BuildPage.Draw } },
            new Def { Name = new Tx("Nature", "Nature"), Icon = "arbre", Blurb = new Tx("L'heure, la météo, les arbres et l'herbe.", "Time, weather, trees and grass.") },
            new Def { Name = new Tx("Ennemis", "Enemies"), Icon = "crane", Blurb = new Tx("Les calmer, les figer, les appeler ou les chasser.", "Calm them, freeze them, call them or drive them out."),
                Tabs = new[] { new Tx("Mods", "Mods"), new Tx("Bestiaire", "Bestiary") }, Custom = new Action<Rect>[] { null, BeastPage.Draw } },
            new Def { Name = new Tx("Faune", "Wildlife"), Icon = "cerf", Blurb = new Tx("Cerfs, lapins, requins et oiseaux.", "Deer, rabbits, sharks and birds.") },
            new Def { Name = new Tx("Vision", "Vision"), Icon = "oeil", Blurb = new Tx("Voir à travers les murs, dans le noir et dans la brume.", "See through walls, in the dark and through fog.") },
            new Def { Name = new Tx("Carte", "Map"), Icon = "carte", Blurb = new Tx("La péninsule en direct. Clic pour viser, double clic pour y aller.", "The peninsula, live. Click to aim, double-click to go there."),
                Custom = new Action<Rect>[] { MapPage.Draw } },
            new Def { Name = new Tx("Groupe", "Group"), Icon = "groupe", Blurb = new Tx("Tes compagnons de coop.", "Your co-op companions.") },
            new Def { Name = new Tx("Histoire", "Story"), Icon = "livre", Blurb = new Tx("Progression, grottes, passagers et succès.", "Progress, caves, passengers and achievements.") },
            new Def { Name = new Tx("Fantaisie", "Fun"), Icon = "masque", Blurb = new Tx("Parce que la forêt manquait d'humour.", "Because the forest lacked humour.") },
            new Def { Name = new Tx("Réglages", "Settings"), Icon = "reglages", Blurb = new Tx("L'interface, les touches et les profils.", "Interface, keys and profiles.") }
        };

        public static int Count { get { return Defs.Length; } }

        public static Tx NameOf(Page p) { return Defs[(int)p].Name; }

        public static Tx BlurbOf(Page p) { return Defs[(int)p].Blurb; }

        public static string IconOf(Page p) { return Defs[(int)p].Icon; }

        public static Tx[] TabsOf(Page p) { return Defs[(int)p].Tabs; }

        public static void Draw(Page p, Rect area)
        {
            var d = Defs[(int)p];
            int tab = Shell.TabOf(p);
            if (d.Custom != null && tab < d.Custom.Length && d.Custom[tab] != null)
            {
                d.Custom[tab](area);
                return;
            }
            Rows.Flow(Shell.ScrollId(p), area, Rows.Build(p));
        }

        /// <summary>Cartes particulières d'une page, avant (top) ou après les groupes de mods.</summary>
        public static void AddCards(Page p, List<Rows.Block> blocks, bool top)
        {
            switch (p)
            {
                case Page.Camp: if (top) CampCards.Add(blocks); break;
                case Page.Nature: if (top) NatureCards.Add(blocks); break;
                case Page.Groupe: if (top) GroupCards.Add(blocks); break;
                case Page.Histoire: if (top) StoryCards.Add(blocks); break;
                case Page.Reglages: SettingsCards.Add(blocks, top); break;
            }
        }
    }
}

using System;
using Canopee.Core;
using Canopee.UI;
using HarmonyLib;
using PathologicalGames;
using TheForest.Utils;
using UnityEngine;
using Object = UnityEngine.Object;
using Scene = TheForest.Utils.Scene;

namespace Canopee
{
    internal static partial class Definitions
    {
        private static Mod _animalKind, _animalCount, _animalSize, _animalSpeed, _tame;
        private static readonly string[] AnimalIds = { "rabbit", "deer", "boar", "raccoon", "squirrel", "lizard", "turtle", "tortoise", "crocodile" };

        private static void Faune()
        {
            Mods.On(Page.Faune, "Faire venir", "Bring in");
            _animalKind = Mods.Choice("animalkind", "cerf", "Espèce", "Species",
                "Pour le bouton juste en dessous.", "For the button just below.",
                new[] { L.T("Lapin", "Rabbit"), L.T("Cerf", "Deer"), L.T("Sanglier", "Boar"), L.T("Raton laveur", "Raccoon"), L.T("Écureuil", "Squirrel"), L.T("Lézard", "Lizard"), L.T("Tortue de mer", "Sea turtle"), L.T("Tortue", "Tortoise"), L.T("Crocodile", "Crocodile") }, 1, null);
            _animalCount = Mods.Value("animalcount", "plus", "Nombre", "Count", "", "", 1f, 15f, 1f, 1f, "{0:0}", null).Desc2("Combien à la fois.", "How many at once.");
            Mods.Act("animalspawn", "patte", "Faire apparaître", "Spawn",
                "Devant toi.", "In front of you.", () =>
                {
                    int n = 0;
                    for (int i = 0; i < Mathf.RoundToInt(_animalCount.Val); i++)
                        if (SpawnAnimal(AnimalIds[_animalKind.Index], i)) n++;
                    Toast.Info(_animalKind.Options[_animalKind.Index], "× " + n, "patte");
                }).Host();
            Mods.Act("birdspawn", "oiseau", "Nuée d'oiseaux", "Flock of birds",
                "Vingt oiseaux autour de toi.", "Twenty birds around you.", () =>
                {
                    var b = Object.FindObjectOfType<lb_BirdController>();
                    if (b != null) b.SpawnAmount(20);
                }).Host();

            Mods.On(Page.Faune, "Comportement", "Behaviour");
            Mods.Toggle("animalfreeze", "pause", "Animaux figés", "Frozen animals",
                "Une chasse sans courir.", "Hunting without running.").Host()
                .Late(() => EachAnimal(a => Speed(a, 0f))).Exit(() => EachAnimal(a => Speed(a, 1f)));
            _animalSpeed = Mods.Toggle("animalspeed", "vitesse", "Leur vitesse", "Their speed",
                "Lents et tranquilles, ou affolés.", "Slow and calm, or frantic.")
                .Host().Slide(0.1f, 4f, 0.5f, 0.1f, "×{0:0.0}").Late(() => EachAnimal(a => Speed(a, _animalSpeed.Val))).Exit(() => EachAnimal(a => Speed(a, 1f)));
            _animalSize = Mods.Toggle("animalsize", "geant", "Leur taille", "Their size",
                "Des lapins géants ou des cerfs de poche.", "Giant rabbits or pocket deer.")
                .Host().Slide(0.3f, 6f, 2f, 0.1f, "×{0:0.0}").Late(() => EachAnimal(a => a.Tr.localScale = Vector3.one * _animalSize.Val)).Exit(() => EachAnimal(a => a.Tr.localScale = Vector3.one));
            Mods.Toggle("animalfollow", "coeur", "Ils te suivent", "They follow you",
                "Les animaux proches se rassemblent autour de toi.", "Nearby animals gather around you.").Host()
                .Tick(Every("animalfollow", 0.05f, () => EachAnimal(a =>
                {
                    Vector3 d = Game.Pos - a.Tr.position;
                    d.y = 0f;
                    float m = d.magnitude;
                    if (m < 5f || m > 70f) return;
                    Vector3 p = a.Tr.position + d / m * 0.35f;
                    p.y = LocalPlayer.IsInCaves ? a.Tr.position.y : Game.GroundY(p);
                    a.Tr.position = p;
                    a.Tr.rotation = Quaternion.Slerp(a.Tr.rotation, Quaternion.LookRotation(d), 0.15f);
                })));

            Mods.On(Page.Faune, "Retirer", "Remove");
            Mods.Act("animalkill", "crane", "Tuer les animaux proches", "Kill nearby animals",
                "Tous ceux qui sont actifs autour de toi.", "All those active around you.", () =>
                {
                    int n = 0;
                    foreach (var h in Object.FindObjectsOfType<animalHealth>())
                        if (h.gameObject.activeInHierarchy) { h.SendMessage("Die", SendMessageOptions.DontRequireReceiver); n++; }
                    Toast.Info(L.S("Animaux abattus", "Animals killed"), n.ToString(), "patte");
                }).Host();
            Mods.Act("fishkill", "poisson", "Pêche miraculeuse", "Miracle catch",
                "Assomme les poissons à 40 m.", "Stuns fish within 40 m.", () =>
                {
                    int n = 0;
                    foreach (var f in Registry.Fishes)
                        if (f.gameObject.activeInHierarchy && !f.typeShark && Dist(f.transform.position) < 40f) { f.HitReal(500); n++; }
                    Toast.Info(L.S("Poissons", "Fish"), n.ToString(), "poisson");
                });
            Mods.Toggle("nosharks", "poisson", "Sans requins", "No sharks",
                "L'océan redevient tranquille.", "The ocean is calm again.")
                .Tick(Every("nosharks", 2f, () =>
                {
                    foreach (var f in Registry.Fishes)
                        if (f.typeShark && f.gameObject.activeSelf) f.gameObject.SetActive(false);
                }));
            Mods.Toggle("nocrocs", "griffe", "Sans crocodiles", "No crocodiles",
                "Les marais deviennent sûrs.", "The swamps become safe.").Host()
                .Tick(Every("nocrocs", 2f, () => EachAnimal(a => { if (a.Kind == Beast.Crocodile) PoolManager.Pools["creatures"].Despawn(a.Tr); })));
            Mods.Toggle("nobirds", "oiseau", "Sans oiseaux", "No birds",
                "Le silence, enfin.", "Silence at last.")
                .Enter(() =>
                {
                    var b = Object.FindObjectOfType<lb_BirdController>();
                    if (b == null) return;
                    b.SendMessage("despawnAll", SendMessageOptions.DontRequireReceiver);
                    b.enabled = false;
                })
                .Exit(() =>
                {
                    var b = Object.FindObjectOfType<lb_BirdController>();
                    if (b != null) b.enabled = true;
                });
        }

        private static void EachAnimal(Action<Entities.Animal> a)
        {
            var l = Entities.Animals;
            for (int i = 0; i < l.Count; i++)
                if (l[i].Go != null && l[i].Go.activeInHierarchy && l[i].Tr != null) a(l[i]);
        }

        private static void Speed(Entities.Animal a, float v)
        {
            if (a.Anim != null) a.Anim.speed = v;
        }

        public static bool SpawnAnimal(string type, int i)
        {
            string prefab = type + "Go";
            var pool = PoolManager.Pools["creatures"];
            if (!pool.prefabs.ContainsKey(prefab)) return false;
            Vector3 p = Front(4f + i * 0.5f) + LocalPlayer.Transform.right * ((i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 1.2f);
            p.y -= 0.9f;
            var t = pool.Spawn(prefab, p, Quaternion.identity);
            if (t == null) return false;
            if (BoltNetwork.isServer && t.GetComponent<CoopAnimalServer>() != null) AnimalSpawnController.AttachAnimalToNetwork(null, t.gameObject);
            return true;
        }
    }
}

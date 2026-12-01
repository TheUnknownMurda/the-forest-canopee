using System.Collections.Generic;
using Canopee.Core;
using TheForest.Utils;
using UnityEngine;

namespace Canopee.UI
{
    /// <summary>Bestiaire : appeler un ennemi précis, et agir sur ceux qui rôdent.</summary>
    internal static class BeastPage
    {
        private sealed class Kind2
        {
            public string Id;
            public Tx Name, Blurb;
            public Beast Beast;
            public int Danger;
            public int Count = 1;
        }

        private static readonly List<Kind2> Kinds = new List<Kind2>
        {
            K("male_skinny", "Décharné", "Starving male", "Rapide et affamé.", "Fast and hungry.", Beast.Skinny, 1),
            K("female_skinny", "Décharnée", "Starving female", "Attaque par surprise.", "Ambushes you.", Beast.Skinny, 1),
            K("male", "Cannibale", "Cannibal", "Le gros des patrouilles.", "The bulk of patrols.", Beast.Cannibal, 2),
            K("female", "Cannibale (femme)", "Female cannibal", "Agile, saute des arbres.", "Agile, leaps from trees.", Beast.Cannibal, 2),
            K("leader", "Chef", "Leader", "Mène les attaques.", "Leads attacks.", Beast.Leader, 3),
            K("painted", "Peint", "Painted", "Robuste et agressif.", "Tough and aggressive.", Beast.Painted, 3),
            K("fireman", "Pyromane", "Fire thrower", "Lance des molotovs.", "Throws molotovs.", Beast.Fireman, 3),
            K("dynamiteman", "Dynamiteur", "Dynamite thrower", "Lance de la dynamite.", "Throws dynamite.", Beast.Fireman, 4),
            K("skinny_pale", "Décharné pâle", "Pale starving", "Hante les grottes.", "Haunts the caves.", Beast.Pale, 2),
            K("pale", "Pâle", "Pale", "Grimpe aux plafonds.", "Climbs ceilings.", Beast.Pale, 3),
            K("skinmask", "Écorché", "Skin mask", "Porte une peau humaine.", "Wears human skin.", Beast.Skinned, 4),
            K("baby", "Bébé mutant", "Mutant baby", "Se jette sur toi.", "Throws itself at you.", Beast.Baby, 2),
            K("vags", "Virginia", "Virginia", "Araignée de chair.", "A spider of flesh.", Beast.Virginia, 5),
            K("armsy", "Armsy", "Armsy", "Écrase tout.", "Crushes everything.", Beast.Armsy, 5),
            K("fat", "Cowman", "Cowman", "Charge sans s'arrêter.", "Charges without stopping.", Beast.Cowman, 5),
            K("worm", "Vers", "Worms", "Une colonie entière.", "A whole colony.", Beast.Worm, 3),
            K("girl", "La fille", "The girl", "L'épreuve finale.", "The final trial.", Beast.Girl, 5)
        };

        private static Kind2 K(string id, string fr, string en, string bfr, string ben, Beast b, int danger)
        {
            return new Kind2 { Id = id, Name = new Tx(fr, en), Blurb = new Tx(bfr, ben), Beast = b, Danger = danger };
        }

        public static void Draw(Rect area)
        {
            if (!Game.InWorld)
            {
                ItemsPage.Empty(area, "crane", L.S("Lance une partie pour ouvrir le bestiaire.", "Start a game to open the bestiary."));
                return;
            }
            float nearW = Mathf.Min(340f, area.width * 0.36f);
            Near(new Rect(area.xMax - nearW, area.y, nearW, area.height));
            var list = new Rect(area.x, area.y, area.width - nearW - 30f, area.height);
            const float rh = 84f, gap = 10f;
            int cols = Mathf.Max(1, Mathf.FloorToInt(list.width / 290f));
            float cw = (list.width - gap * (cols - 1)) / cols;
            int rows = Mathf.CeilToInt((float)Kinds.Count / cols);
            float oy = Ui.BeginScroll(50210, list, rows * (rh + gap) + 10f);
            for (int i = 0; i < Kinds.Count; i++)
            {
                var r = new Rect(list.x + (i % cols) * (cw + gap), oy + (i / cols) * (rh + gap), cw, rh);
                if (r.Overlaps(Canvas.Clip)) Card(Kinds[i], r);
            }
            Ui.EndScroll();
        }

        private static void Card(Kind2 k, Rect r)
        {
            int id = Io.Id("beast" + k.Id, 1);
            bool over = Ui.Over(r);
            float h = Io.Anim(id, over ? 1f : 0f, 18f);
            Color c = Hud.ColorOf(k.Beast);
            Canvas.Round(r, 10f, Theme.Mix(Theme.Sheet, Theme.Raise, h * 0.7f));
            Canvas.RoundStroke(r, 10f, 1f, Theme.Mix(Theme.Line, Theme.A(c, 0.5f), h));
            Canvas.Circle(r.x + 36f, r.center.y, 23f, Theme.A(c, 0.12f + 0.08f * h));
            Icons.Draw("crane", r.x + 36f, r.center.y, 25f, c);
            Canvas.Text(k.Name, r.x + 70f, r.y + 22f, 15f, Theme.Bone, Face.Semi, Align.Left, r.width - 150f);
            Canvas.Text(k.Blurb, r.x + 70f, r.y + 42f, 12.5f, Theme.Mute, Face.Regular, Align.Left, r.width - 84f);
            for (int i = 0; i < 5; i++)
                Canvas.Circle(r.xMax - 18f - (4 - i) * 12f, r.y + 22f, 3.2f, i < k.Danger ? c : Theme.A(Theme.Mute, 0.3f));
            float by = r.y + 53f;
            bool ok = !Game.Blocked && !Game.IsClient;
            if (Ui.Button(new Rect(r.x + 70f, by, 26f, 24f), "−", null, Ui.Look.Ghost, k.Count > 1)) k.Count--;
            Canvas.Text(k.Count.ToString(), r.x + 110f, by + 12f, 15f, Theme.Bone, Face.Display, Align.Center);
            if (Ui.Button(new Rect(r.x + 124f, by, 26f, 24f), "+", null, Ui.Look.Ghost, k.Count < 15)) k.Count++;
            if (Ui.Button(new Rect(r.xMax - 100f, by - 2f, 88f, 27f), L.S("Appeler", "Call"), null, Ui.Look.Soft, ok))
            {
                Definitions.SpawnEnemy(k.Id, k.Count);
                Toast.Info(k.Name, "× " + k.Count, "crane");
            }
        }

        private static void Near(Rect r)
        {
            Ui.Card(r, L.S("Autour de toi", "Around you"), "radar");
            Entities.Refresh();
            var l = new List<Entities.Enemy>(Entities.Enemies);
            l.RemoveAll(e => !e.Alive);
            l.Sort((a, b) => (a.Pos - Game.Pos).sqrMagnitude.CompareTo((b.Pos - Game.Pos).sqrMagnitude));
            Canvas.Text(l.Count.ToString(), r.xMax - 18f, r.y + 23f, 15f, l.Count > 0 ? Theme.Danger : Theme.Leaf, Face.Display, Align.Right);
            if (l.Count == 0)
            {
                Icons.Draw("plume", r.center.x, r.y + 120f, 38f, Theme.A(Theme.Mute, 0.5f));
                Canvas.Text(L.S("Personne dans les parages.", "Nobody around."), r.center.x, r.y + 162f, 13.5f, Theme.Mute, Face.Regular, Align.Center);
                return;
            }
            var list = new Rect(r.x + 8f, r.y + 44f, r.width - 28f, r.height - 54f);
            const float rh = 46f;
            float oy = Ui.BeginScroll(50220, list, l.Count * rh);
            bool host = !Game.IsClient && !Game.Blocked;
            for (int i = 0; i < l.Count; i++)
            {
                var e = l[i];
                var q = new Rect(list.x, oy + i * rh, list.width, rh - 3f);
                if (!q.Overlaps(Canvas.Clip)) continue;
                bool over = Ui.Over(q);
                if (over) Canvas.Round(q, 7f, Theme.A(Theme.Bone, 0.05f));
                Color c = Hud.ColorOf(e.Kind);
                Icons.Draw("crane", q.x + 17f, q.center.y, 18f, c);
                Canvas.Text(Entities.NameOf(e.Kind), q.x + 36f, q.center.y - 8f, 13.5f, Theme.Bone, Face.Semi, Align.Left, q.width - 130f);
                Canvas.Text(Mathf.RoundToInt(Vector3.Distance(e.Pos, Game.Pos)) + " m", q.x + 36f, q.center.y + 10f, 12f, Theme.Mute, Face.Display);
                if (e.Health != null && e.MaxSeen > 0)
                {
                    float hp = Mathf.Clamp01((float)e.Health.Health / e.MaxSeen);
                    Canvas.Round(q.x + 84f, q.center.y + 8f, 74f, 4f, 2f, new Color(0.14f, 0.19f, 0.16f, 1f));
                    Canvas.Round(q.x + 84f, q.center.y + 8f, 74f * hp, 4f, 2f, Color.Lerp(Theme.Danger, Theme.Leaf, hp));
                }
                if (Ui.IconButton(new Rect(q.xMax - 34f, q.center.y - 15f, 30f, 30f), "crane", Theme.Danger, L.S("Tuer", "Kill")) && host) Definitions.Kill(e);
                if (Ui.IconButton(new Rect(q.xMax - 66f, q.center.y - 15f, 30f, 30f), "flamme", Theme.Warn, L.S("Enflammer", "Set on fire")) && host && e.Health != null) e.Health.Burn();
                if (Ui.IconButton(new Rect(q.xMax - 98f, q.center.y - 15f, 30f, 30f), "epingle", Theme.Accent, L.S("Y aller", "Go there")) && !Game.Blocked)
                    Travel.To(e.Pos - e.Tr.forward * 4f + Vector3.up * 2.6f, Entities.NameOf(e.Kind));
            }
            Ui.EndScroll();
        }
    }
}

using System;
using System.Collections.Generic;

namespace Ranch
{
    // CHERCHER UN PASSAGE COMME UN VRAI CONDUCTEUR (2026-12-21, Benjamin : « il faut que ça soit plus intelligent… elle peut dévier sa trajectoire, mais elle va pas
    // venir à chaque fois et se confronter ») : de là où il est, avec le rayon de braquage qu'il a vraiment, en avant ET en marche arrière, jusqu'à retrouver son
    // trajet après l'obstacle. Que du calcul : celui qui l'appelle dit si le véhicule tient à un endroit (`libre`). La recherche s'étale sur plusieurs images.
    // Cap en radians depuis le nord (z), vers l'est (x) : comme l'angle Y d'Unity.
    public class DetourVehicule
    {
        public struct Pose
        {
            public float x, z, cap;
            public bool arriere;
            public Pose(float x, float z, float cap, bool arriere = false) { this.x = x; this.z = z; this.cap = cap; this.arriere = arriere; }
        }

        const float Pas = 1.5f;
        const int Caps = 24, Max = 5000;

        struct Noeud { public Pose p; public float g; public int parent; public sbyte roue; }

        readonly List<Pose> buts, trajet;
        readonly float rayon;
        readonly Func<Pose, bool> libre;
        readonly List<Noeud> noeuds = new List<Noeud>();
        readonly SortedSet<(float f, int i)> tas = new SortedSet<(float, int)>();
        readonly HashSet<(int, int, int, bool)> faits = new HashSet<(int, int, int, bool)>();

        public bool Fini { get; private set; }
        public List<Pose> Chemin { get; private set; }   // null : aucun passage
        public int But { get; private set; } = -1;       // où il retrouve son trajet (dans « buts »)
        public int Essais { get; private set; }

        // « buts » : son trajet après l'obstacle, dans l'ordre ; « trajet » : tout son trajet par ici (il s'en éloigne le moins possible).
        public DetourVehicule(Pose depart, List<Pose> buts, List<Pose> trajet, float rayon, Func<Pose, bool> libre)
        {
            this.buts = buts;
            this.trajet = trajet;
            this.rayon = rayon;
            this.libre = libre;
            if (buts.Count == 0) { Fini = true; return; }
            Ajouter(new Noeud { p = depart, parent = -1 });
        }

        void Ajouter(Noeud n)
        {
            noeuds.Add(n);
            float h = float.MaxValue;
            for (int i = 0; i < buts.Count; i++) h = MathF.Min(h, Distance(n.p, buts[i]) + buts.Count - 1 - i);
            tas.Add((n.g + h * 1.2f, noeuds.Count - 1));
        }

        static float Distance(Pose a, Pose b) => MathF.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
        public static float Ecart(float a, float b)
        {
            float d = (a - b) % (2f * MathF.PI);
            return d > MathF.PI ? d - 2f * MathF.PI : d < -MathF.PI ? d + 2f * MathF.PI : d;
        }

        static (int, int, int, bool) Case(Pose p)
        {
            int c = (int)MathF.Round(p.cap / (2f * MathF.PI) * Caps) % Caps;
            return ((int)MathF.Round(p.x), (int)MathF.Round(p.z), c < 0 ? c + Caps : c, p.arriere);
        }

        // Avance la recherche pendant au plus « ms » millisecondes.
        public void Chercher(double ms)
        {
            var montre = System.Diagnostics.Stopwatch.StartNew();
            while (!Fini && montre.Elapsed.TotalMilliseconds < ms)
            {
                if (tas.Count == 0 || Essais >= Max) { Fini = true; return; }
                var premier = tas.Min;
                tas.Remove(premier);
                var n = noeuds[premier.i];
                if (!faits.Add(Case(n.p))) continue;
                Essais++;
                for (int b = buts.Count - 1; b >= 0; b--)
                    if (!n.p.arriere && n.parent >= 0 && Distance(n.p, buts[b]) < 1.2f && MathF.Abs(Ecart(n.p.cap, buts[b].cap)) < 0.35f) { But = b; Remonter(premier.i); return; }
                for (int s = 0; s < 2; s++)
                    for (sbyte roue = -2; roue <= 2; roue++)
                    {
                        bool arriere = s == 1;
                        var p = Avancer(n.p, roue / 2f, arriere, Pas);
                        if (faits.Contains(Case(p)) || !libre(Avancer(n.p, roue / 2f, arriere, Pas / 2f)) || !libre(p)) continue;
                        float loin = float.MaxValue;
                        for (int i = 0; i < trajet.Count; i++) loin = MathF.Min(loin, Distance(p, trajet[i]));
                        Ajouter(new Noeud
                        {
                            p = p, parent = premier.i, roue = roue,
                            g = n.g + Pas * (arriere ? 1.6f : 1f) + (n.parent >= 0 && n.p.arriere != arriere ? 5f : 0f) + MathF.Abs(roue - n.roue) * 0.15f + MathF.Max(0f, loin - 3f) * 0.15f,
                        });
                    }
            }
        }

        Pose Avancer(Pose p, float roue, bool arriere, float longueur)
        {
            float l = arriere ? -longueur : longueur, tour = roue * l / rayon;
            float milieu = p.cap + tour / 2f;
            return new Pose(p.x + MathF.Sin(milieu) * l, p.z + MathF.Cos(milieu) * l, p.cap + tour, arriere);
        }

        void Remonter(int i)
        {
            Fini = true;
            Chemin = new List<Pose>();
            for (; i >= 0; i = noeuds[i].parent) Chemin.Add(noeuds[i].p);
            Chemin.Reverse();
            var d = Chemin[0];
            d.arriere = Chemin[1].arriere;   // (là où il est : dans le sens de son premier mouvement)
            Chemin[0] = d;
        }
    }

    // Suivre ce passage : ses roues et son allure, morceau par morceau (il s'arrête pour changer de sens).
    public class SuiviDetour
    {
        readonly List<DetourVehicule.Pose> chemin;
        readonly float empattement;
        int index, fin;
        bool changer;
        public bool Arrive { get; private set; }
        public int Index => index;
        public IReadOnlyList<DetourVehicule.Pose> Chemin => chemin;

        const float Allure = 4f, AllureArriere = 2f, Regard = 2.4f;

        public SuiviDetour(List<DetourVehicule.Pose> chemin, float empattement)
        {
            this.chemin = chemin;
            this.empattement = empattement;
            Morceau(0);
        }

        // (le point où il change de sens appartient au morceau d'avant)
        void Morceau(int debut)
        {
            index = debut;
            bool sens = chemin[Math.Min(debut + 1, chemin.Count - 1)].arriere;
            fin = debut;
            while (fin + 1 < chemin.Count && chemin[fin + 1].arriere == sens) fin++;
        }

        public bool EnArriere => chemin[fin].arriere;

        // « roues » : l'angle voulu (degrés, à droite positif) ; « allure » : m/s, négative en marche arrière.
        public void Commander(DetourVehicule.Pose ici, float vitesse, out float roues, out float allure)
        {
            roues = allure = 0f;
            if (Arrive) return;
            if (changer)
            {
                if (MathF.Abs(vitesse) > 0.15f) return;
                changer = false;
                Morceau(fin);
            }
            float sens = EnArriere ? -1f : 1f;
            var bout = chemin[fin];
            float bx = MathF.Sin(bout.cap) * sens, bz = MathF.Cos(bout.cap) * sens;
            float reste = (bout.x - ici.x) * bx + (bout.z - ici.z) * bz;
            float dBout = MathF.Sqrt((bout.x - ici.x) * (bout.x - ici.x) + (bout.z - ici.z) * (bout.z - ici.z));
            bool dernier = fin == chemin.Count - 1;
            if (index >= fin - 1 && dBout < 3f && reste < (dernier ? 1f : 0.2f))
            {
                if (dernier) Arrive = true; else changer = true;
                return;
            }
            while (index < fin && Loin(chemin[index], ici) < Regard) index++;
            float cx = chemin[index].x, cz = chemin[index].z;
            if (index == fin && dBout < Regard) { cx += bx * (Regard - dBout); cz += bz * (Regard - dBout); }   // (le bout : il vise un peu après, dans l'axe)
            float dx = cx - ici.x, dz = cz - ici.z, d2 = MathF.Max(1f, dx * dx + dz * dz);
            float cote = dx * MathF.Cos(ici.cap) - dz * MathF.Sin(ici.cap);
            roues = MathF.Atan(2f * empattement * cote / d2) * 180f / MathF.PI;
            allure = EnArriere ? AllureArriere : Allure - MathF.Min(1.5f, MathF.Abs(roues) * 0.06f);
            if (!dernier) allure = MathF.Min(allure, MathF.Sqrt(MathF.Max(0f, dBout - 0.1f) * 2f * 1.2f) + 0.3f);
            allure *= sens;
        }

        static float Loin(DetourVehicule.Pose a, DetourVehicule.Pose b) => MathF.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
    }
}

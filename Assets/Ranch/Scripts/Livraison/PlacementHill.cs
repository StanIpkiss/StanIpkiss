using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // OÙ LES HILL SE POSTENT (2026-12-27, Benjamin : « améliorer le côté stratégique, là où tu poses les clans », « tu as mis 2 clans sur la même route, ça
    // va pas », « que ça soit réfléchi », « à chaque livraison, que ça change »). Calcul pur : des points, des routes, un tirage.
    //  - CHACUN SA ROUTE : jamais deux groupes sur la même route droite, ni côte à côte, et le moins possible sur un même trajet jusqu'à l'abattoir ;
    //  - UTILES : ensemble, ils gardent au moins la moitié des bons trajets ; foncer sans regarder, c'est tomber sur eux une fois sur deux ;
    //  - JAMAIS BLOQUÉ : il reste au moins deux trajets libres (un seul s'il n'y a pas mieux) ;
    //  - PERSONNE POUR RIEN : chaque groupe garde à lui seul une bonne part des trajets, jamais un coin où l'on ne passe pas ;
    //  - TOUT LE LONG : l'un plus près du ranch, l'autre plus loin ;
    //  - ÇA CHANGE : pas au même endroit que les dernières livraisons, ni juste à côté (Benjamin, 5e essai : « j'ai l'impression que c'est toujours les
    //    mêmes et que ça n'a pas de sens » : 13 puis 14, voisins, toujours juste avant l'abattoir) ;
    //  - ILS APPRENNENT : un carrefour de la dernière route du joueur les attire. Reprendre toujours la même devient risqué.
    // Toutes les places possibles reçoivent une note ; le sort choisit, les bonnes notes plus souvent.
    public static class PlacementHill
    {
        const float Detour = 1.35f;        // un bon trajet : au plus 35 % plus long que le plus court
        const float TropPres = 130f;       // m, entre deux groupes
        const float Habitude = 4f;       // l'attrait de la dernière route du joueur
        const int TrajetsMax = 3000;
        const float PartMin = 0.2f;        // ce qu'un groupe garde au moins à lui seul (part des bons trajets)
        const float EcartAvance = 0.2f;    // entre le premier groupe et le dernier (0 : le ranch, 1 : l'abattoir)
        // Au même endroit que la livraison d'avant, que celle d'avant encore… ; puis dans le même coin : ce qu'il reste de chances.
        const float MemeEndroit = 60f, MemeCoin = 125f;   // m
        static readonly float[] DejaPris = { 0.005f, 0.05f, 0.3f, 0.7f }, DejaLeCoin = { 0.04f, 0.5f, 0.85f, 1f };

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

        public class Reseau
        {
            public readonly Vector3[] points;
            public readonly List<int>[] voisins;
            public Reseau(Vector3[] points, IReadOnlyList<Vector2Int> routes)
            {
                this.points = points;
                voisins = new List<int>[points.Length];
                for (int i = 0; i < points.Length; i++) voisins[i] = new List<int>();
                foreach (var r in routes) { voisins[r.x].Add(r.y); voisins[r.y].Add(r.x); }
            }
            public float Longueur(int a, int b) => Plat(points[a] - points[b]).magnitude;

            // La distance par la route de chaque carrefour jusqu'à celui-ci.
            public float[] Jusqua(int but)
            {
                var d = new float[points.Length];
                for (int i = 0; i < d.Length; i++) d[i] = float.MaxValue;
                d[but] = 0f;
                var aVoir = new Queue<int>();
                aVoir.Enqueue(but);
                while (aVoir.Count > 0)
                {
                    int ici = aVoir.Dequeue();
                    foreach (int la in voisins[ici])
                    {
                        float l = d[ici] + Longueur(ici, la);
                        if (l >= d[la] - 0.001f) continue;
                        d[la] = l;
                        aVoir.Enqueue(la);
                    }
                }
                return d;
            }

            // Tous les bons trajets, sans repasser deux fois au même endroit.
            public List<int[]> Trajets(int depart, int but)
            {
                var trajets = new List<int[]>();
                var reste = Jusqua(but);
                if (reste[depart] == float.MaxValue) return trajets;
                float max = reste[depart] * Detour;
                var chemin = new List<int> { depart };
                void Avancer(float fait)
                {
                    int ici = chemin[chemin.Count - 1];
                    if (trajets.Count >= TrajetsMax) return;
                    if (ici == but) { trajets.Add(chemin.ToArray()); return; }
                    foreach (int la in voisins[ici])
                    {
                        float l = fait + Longueur(ici, la);
                        if (l + reste[la] > max || chemin.Contains(la)) continue;
                        chemin.Add(la);
                        Avancer(l);
                        chemin.RemoveAt(chemin.Count - 1);
                    }
                }
                Avancer(0f);
                return trajets;
            }

            // On va de l'un à l'autre tout droit, sans tourner à un carrefour.
            public bool MemeRoute(int a, int b)
            {
                foreach (int premier in voisins[a])
                {
                    int avant = a, ici = premier;
                    for (int pas = 0; pas < points.Length; pas++)
                    {
                        if (ici == b) return true;
                        int suite = -1;
                        float mieux = 30f;   // degrés : au-delà, c'est tourner
                        foreach (int la in voisins[ici])
                        {
                            if (la == avant) continue;
                            float angle = Angle(Plat(points[ici] - points[avant]), Plat(points[la] - points[ici]));
                            if (angle < mieux) { mieux = angle; suite = la; }
                        }
                        if (suite < 0) break;
                        avant = ici;
                        ici = suite;
                    }
                }
                return false;
            }

            static float Angle(Vector3 a, Vector3 b) => Mathf.Acos(Mathf.Clamp(Vector3.Dot(a.normalized, b.normalized), -1f, 1f)) * Mathf.Rad2Deg;
        }

        // « possibles » : les points où l'on peut se poster ; « avant » : ceux des dernières livraisons, la plus récente d'abord ; « derniereRoute » :
        // par où le joueur est passé la dernière fois ; « hasard » : 0 à 1. Rend les carrefours choisis (moins de « n » si la carte n'en permet pas tant).
        public static List<int> Tirer(Reseau reseau, int depart, int abattoir, IReadOnlyList<int> possibles, int n, IReadOnlyList<int[]> avant,
            ICollection<int> derniereRoute, Func<float> hasard, out string bilan)
        {
            var trajets = reseau.Trajets(depart, abattoir);
            // ce qui ne dépend pas du tirage : sur la même route ; où chacun se trouve entre le ranch et l'abattoir
            int total_ = reseau.points.Length;
            var memeRoute = new bool[total_, total_];
            foreach (int a in possibles) foreach (int b in possibles) if (a != b) memeRoute[a, b] = reseau.MemeRoute(a, b);
            float[] duRanch = reseau.Jusqua(depart), jusquaLaFin = reseau.Jusqua(abattoir), avance = new float[total_];
            for (int i = 0; i < total_; i++) avance[i] = duRanch[i] / Mathf.Max(1f, duRanch[i] + jusquaLaFin[i]);
            var choix = new List<(int[] places, float note, int libres)>();
            for (n = Mathf.Min(n, possibles.Count); n > 0 && choix.Count == 0; n--)
            {
                var places = new int[n];
                void Remplir(int rang, int de)
                {
                    if (rang == places.Length)
                    {
                        float note = Noter(reseau, trajets, places, avant, derniereRoute, memeRoute, avance, out int libres);
                        if (note > 0f) choix.Add(((int[])places.Clone(), note, libres));
                        return;
                    }
                    for (int i = de; i < possibles.Count; i++) { places[rang] = possibles[i]; Remplir(rang + 1, i + 1); }
                }
                Remplir(0, 0);
            }
            bilan = "aucun Hill";
            if (choix.Count == 0) return new List<int>();
            float total = 0f;
            foreach (var c in choix) total += c.note;
            float tire = hasard() * total;
            var pris = choix[choix.Count - 1];
            foreach (var c in choix) { tire -= c.note; if (tire <= 0f) { pris = c; break; } }
            bilan = $"{pris.libres} bons trajets libres sur {trajets.Count}";
            return new List<int>(pris.places);
        }

        static float Noter(Reseau reseau, List<int[]> trajets, int[] places, IReadOnlyList<int[]> avant, ICollection<int> derniereRoute,
            bool[,] memeRoute, float[] avance, out int libres)
        {
            libres = 0;
            int plusieurs = 0;
            foreach (var t in trajets)
            {
                int dessus = 0;
                foreach (int p in places) if (Array.IndexOf(t, p) >= 0) dessus++;
                if (dessus == 0) libres++;
                else if (dessus > 1) plusieurs++;
            }
            if (libres == 0) return 0f;
            float note = libres == 1 ? 0.05f : 1f;
            // chacun sa route
            note *= Mathf.Pow(1f - plusieurs / (float)trajets.Count, 6f);
            for (int i = 0; i < places.Length; i++)
                for (int j = i + 1; j < places.Length; j++)
                {
                    if (memeRoute[places[i], places[j]]) note *= 0.0005f;
                    if (Plat(reseau.points[places[i]] - reseau.points[places[j]]).magnitude < TropPres) note *= 0.01f;
                }
            // personne pour rien
            float debut = 1f, fin = 0f;
            foreach (int p in places)
            {
                int siens = 0;
                foreach (var t in trajets) if (Array.IndexOf(t, p) >= 0) siens++;
                if (siens < PartMin * trajets.Count) note *= 0.001f;
                debut = Mathf.Min(debut, avance[p]);
                fin = Mathf.Max(fin, avance[p]);
            }
            // tout le long
            if (places.Length > 1 && fin - debut < EcartAvance) note *= 0.15f;
            // utiles (un groupe seul en garde forcément moins)
            float gardes = 1f - libres / (float)trajets.Count;
            if (places.Length > 1 && gardes < 0.5f) note *= 0.1f;
            else if (gardes < 0.15f) note *= 0.3f;
            // ça change
            if (avant != null)
                for (int k = 0; k < avant.Count && k < DejaPris.Length; k++)
                    foreach (int p in places)
                    {
                        float loin = float.MaxValue;
                        foreach (int q in avant[k]) if (q < reseau.points.Length) loin = Mathf.Min(loin, Plat(reseau.points[p] - reseau.points[q]).magnitude);
                        note *= loin < MemeEndroit ? DejaPris[k] : loin < MemeCoin ? DejaLeCoin[k] : 1f;
                    }
            // ils apprennent
            if (derniereRoute != null)
                foreach (int p in places) if (derniereRoute.Contains(p)) { note *= Habitude; break; }
            return note;
        }
    }
}

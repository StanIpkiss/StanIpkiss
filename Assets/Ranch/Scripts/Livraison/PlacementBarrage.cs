using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // OÙ LES HILL LUI BARRENT LA ROUTE (2026-12-27, 13e essai de Benjamin : « j'ai eu aucune interaction » ; tomber sur eux dépendait du hasard). Une fois par
    // livraison, sûr, sur la route qu'il prend. Sa règle : « on va pas mettre le blocage juste à côté de l'abattoir, parce qu'il n'y a pas de course-poursuite »,
    // « il faut pas mettre ça non plus devant la maison ».
    //  - AU MILIEU : à la troisième ou à la quatrième route après le ranch, au sort ; il reste toujours au moins ResteMin mètres derrière, pour la poursuite ;
    //  - SUR SA ROUTE : décidé deux carrefours avant, quand il s'engage ; toutes les routes qui avancent vers l'abattoir sont barrées (trois au plus) ;
    //  - il fait un détour : on recommence le calcul devant lui.
    // Calcul pur ; LivraisonProtegee le suit et pose les pick-up hors de sa vue.
    public class PlacementBarrage
    {
        public const float ResteMin = 300f;   // m, par la route, entre le barrage et l'abattoir
        public const int GroupesMax = 3;

        public struct Lieu { public int de, vers; }

        readonly PlacementHill.Reseau reseau;
        readonly float[] reste;
        readonly int depart;
        int troncons = -1;                    // la route où il est (0 : celle qui sort du ranch)
        // La route du barrage, comptée depuis le ranch.
        public int Rang { get; }
        public List<Lieu> Poses { get; private set; } = new List<Lieu>();

        public PlacementBarrage(PlacementHill.Reseau reseau, int depart, int abattoir, Func<float> sort)
        {
            this.reseau = reseau;
            this.depart = depart;
            reste = reseau.Jusqua(abattoir);
            Rang = sort() < 0.5f ? 3 : 4;
        }

        // Les routes qui avancent, « rang » carrefours après « ici » (1 : celles qui en partent).
        List<Lieu> Devant(int ici, int dOu, int rang)
        {
            var liste = new List<Lieu>();
            foreach (int la in reseau.voisins[ici])
            {
                if (la == dOu || reste[la] >= reste[ici]) continue;
                if (rang == 1) { liste.Add(new Lieu { de = ici, vers = la }); continue; }
                foreach (var l in Devant(la, ici, rang - 1)) if (!liste.Contains(l)) liste.Add(l);
            }
            return liste;
        }

        bool Bien(List<Lieu> liste)
        {
            if (liste.Count == 0 || liste.Count > GroupesMax) return false;
            foreach (var l in liste) if (reste[l.vers] + 38f < ResteMin) return false;
            return true;
        }

        // Au départ, avant qu'il ait choisi : quelques-unes des routes possibles, loin.
        public List<Lieu> AuDepart(Func<float> sort)
        {
            int sortie = reseau.voisins[depart][0];
            var liste = Devant(sortie, depart, Rang);
            while (liste.Count > GroupesMax) liste.RemoveAt(Mathf.Min(liste.Count - 1, (int)(sort() * liste.Count)));
            return liste;
        }

        // Tombera-t-il forcément dessus, d'où il est ?
        bool Couvert(int ici, int dOu)
        {
            bool une = false;
            foreach (int la in reseau.voisins[ici])
            {
                if (la == dOu || reste[la] >= reste[ici]) continue;
                une = true;
                if (Poses.Contains(new Lieu { de = ici, vers = la })) continue;
                if (reste[la] < ResteMin || !Couvert(la, ici)) return false;
            }
            return une;
        }

        // Il s'engage sur la route de « a » vers « b ». Rend les routes à barrer maintenant ; null : rien à changer.
        public List<Lieu> Engage(int a, int b)
        {
            troncons++;
            if (Poses.Contains(new Lieu { de = a, vers = b })) return null;
            if (Rang - troncons > 2 || Couvert(b, a)) return null;
            foreach (int rang in new[] { 2, 1 })
            {
                var liste = Devant(b, a, rang);
                if (Bien(liste)) return liste;
            }
            return null;
        }

        public void Pose(List<Lieu> liste) => Poses = liste;
    }
}

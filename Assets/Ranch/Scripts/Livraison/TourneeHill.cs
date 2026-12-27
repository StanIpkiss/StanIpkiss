using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // PAR OÙ ROULE UN GROUPE DES HILL (2026-12-27, 9e essai de Benjamin : « je peux prendre une route là où il y a personne, je vérifie qu'il y a personne et
    // voilà » ; il a dit oui à deux groupes sur trois qui roulent). Calcul pur : de carrefour en carrefour, sans demi-tour, en tenant sa droite.
    //  - SUR SON CHEMIN (10e essai : « si je peux aller au point de livraison tranquille, c'est pas ça qui va régler le problème ») : ils savent qu'une
    //    livraison est en route, et à peu près d'où elle vient. Ils tournent de préférence sur les carrefours entre lui et l'abattoir (« attrait ») ; ils ne le
    //    poursuivent que s'ils le voient. Le reste au hasard ; les carrefours vus il y a longtemps les attirent un peu plus ;
    //  - CHACUN DE SON CÔTÉ : jamais vers un carrefour où l'autre groupe va ou d'où il vient ;
    //  - PAS DANS LES COURS (le ranch, l'abattoir) ; pas à la sortie du ranch pendant les premières secondes.
    public class TourneeHill
    {
        public const float Droite = 2.3f;       // m, du milieu de la route
        const float AvantCarrefour = 8f;        // m, où il commence à tourner, où il a fini
        const float DebutTranquille = 15f;      // s

        readonly PlacementHill.Reseau reseau;
        readonly ICollection<int> interdits;    // les cours
        readonly int sortieDuRanch;
        readonly Func<float> hasard;
        readonly float debut, attrait;
        readonly Func<Vector3> livreur;
        readonly int abattoir;
        readonly float[] jusquaLaFin;
        readonly Dictionary<int, float> vus = new Dictionary<int, float>();

        // D'où il vient, où il va.
        public int Avant { get; private set; }
        public int Vers { get; private set; }

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

        // Il part de « p », tourné vers « sens » : le bout de la route la plus proche qui est devant lui.
        public TourneeHill(PlacementHill.Reseau reseau, ICollection<int> interdits, int sortieDuRanch, Vector3 p, Vector3 sens, float maintenant, Func<float> hasard,
            Func<Vector3> livreur = null, int abattoir = -1, float attrait = 0f)
        {
            this.reseau = reseau;
            this.interdits = interdits;
            this.sortieDuRanch = sortieDuRanch;
            this.hasard = hasard;
            debut = maintenant;
            this.livreur = livreur;
            this.abattoir = abattoir;
            this.attrait = attrait;
            if (abattoir >= 0) jusquaLaFin = reseau.Jusqua(abattoir);
            float mieux = float.MaxValue;
            for (int a = 0; a < reseau.points.Length; a++)
                foreach (int b in reseau.voisins[a])
                {
                    if (interdits.Contains(b)) continue;
                    Vector3 ab = Plat(reseau.points[b] - reseau.points[a]), ap = Plat(p - reseau.points[a]);
                    float loin = (ap - ab * Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude)).magnitude;
                    loin += Vector3.Dot(ab.normalized, Plat(sens).normalized) < 0f ? 6f : 0f;   // (de deux routes aussi proches, celle qui est devant lui)
                    if (loin < mieux) { mieux = loin; Avant = a; Vers = b; }
                }
            vus[Avant] = maintenant;
        }

        // Le carrefour d'après : où entrer, où ressortir. « autres » : les tournées des autres groupes.
        public void Suite(IEnumerable<TourneeHill> autres, float maintenant, List<Vector3> points)
        {
            int ici = Vers, choisi = -1;
            float total = 0f;
            float[] deLui = null;
            int lui = 0;
            if (livreur != null && abattoir >= 0 && attrait > 0f)
            {
                Vector3 p = livreur();
                for (int i = 1; i < reseau.points.Length; i++) if (Plat(reseau.points[i] - p).sqrMagnitude < Plat(reseau.points[lui] - p).sqrMagnitude) lui = i;
                deLui = reseau.Jusqua(lui);
            }
            foreach (int la in reseau.voisins[ici])
            {
                if (la == Avant || interdits.Contains(la)) continue;
                float poids = 1f + Mathf.Min(3f, (maintenant - (vus.TryGetValue(la, out float quand) ? quand : maintenant - 90f)) / 30f);
                // (le détour que ce serait pour lui de passer par là)
                if (deLui != null) poids *= Mathf.Exp(-attrait * Mathf.Max(0f, deLui[la] + jusquaLaFin[la] - jusquaLaFin[lui]) / 60f);
                foreach (var t in autres) if (t != null && t != this && (t.Vers == la || t.Avant == la)) poids *= 0.02f;
                if (la == sortieDuRanch) poids *= maintenant - debut < DebutTranquille ? 0.001f : 0.5f;
                total += poids;
                if (hasard() * total <= poids) choisi = la;
            }
            if (choisi < 0) choisi = Avant;   // (un cul-de-sac)
            points.Add(SurSaDroite(Avant, ici, reseau.Longueur(Avant, ici) - AvantCarrefour));
            points.Add(SurSaDroite(ici, choisi, AvantCarrefour));
            vus[ici] = maintenant;
            Avant = ici;
            Vers = choisi;
        }

        // Sur la route de « a » à « b », à « loin » mètres de « a », du côté droit.
        public Vector3 SurSaDroite(int a, int b, float loin)
        {
            Vector3 sens = Plat(reseau.points[b] - reseau.points[a]).normalized;
            return reseau.points[a] + sens * loin + new Vector3(sens.z, 0f, -sens.x) * Droite;
        }

        // Ce que voient des hommes qui roulent : loin devant, presque rien derrière. On peut les laisser passer, caché, et filer dans leur dos.
        public static bool DansLeurVue(Vector3 deux, Vector3 devant, Vector3 lui) =>
            Plat(lui - deux).magnitude < 14f || Vector3.Angle(Plat(devant), Plat(lui - deux)) < 70f;
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CE QUI PÈSE SUR LES COMMERCES DU JOUEUR, vu du côté des commerces (audit du 2026-12-02 : les Commerces ne connaissent plus les Clans ;
    // c'est un clan qui agit sur un commerce, dans ce sens-là seulement). Ceux qui agissent (aujourd'hui les clans) s'inscrivent ici ; un
    // commerce ne lit que ce registre :
    //  - une MENACE sur un commerce (IMenaceCommerce ; le racket d'un clan : RacketClan) : tant qu'elle est en cours, aucun client ne vient
    //    et ceux qui sont là s'enfuient (CommerceAVendre.Clients.cs) ;
    //  - la HAUSSE DES FOURNISSEURS (IHausseFournisseurs ; la hausse des Fox : MoteurClans) : la part de la recette payée en plus (0 à 1).

    // Une menace sur UN commerce.
    public interface IMenaceCommerce
    {
        CommerceAVendre Commerce { get; }
        // Vrai pendant qu'elle se passe (ils arrivent, sont là, la bagarre…) ; faux au calme (payé, défendu, puni, reculé).
        bool MenaceEnCours { get; }
    }

    // Qui fait monter ce que paient TOUS les commerces du joueur à leurs fournisseurs.
    public interface IHausseFournisseurs
    {
        // La part de la recette payée en plus aujourd'hui (0 : pas de hausse).
        float PartHausse { get; }
    }

    public static class MenacesCommerce
    {
        static readonly List<IMenaceCommerce> menaces = new List<IMenaceCommerce>();
        static IHausseFournisseurs hausse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { menaces.Clear(); hausse = null; }

        public static void Inscrire(IMenaceCommerce m) { if (m != null && !menaces.Contains(m)) menaces.Add(m); }
        public static void Retirer(IMenaceCommerce m) => menaces.Remove(m);

        // Une menace en cours sur ce commerce ? (la première inscrite pour lui décide)
        public static bool EnCoursSur(CommerceAVendre commerce)
        {
            foreach (var m in menaces)
            {
                if (m == null || (m is Object o && !o) || m.Commerce != commerce) continue;
                return m.MenaceEnCours;
            }
            return false;
        }

        // La hausse : celui qui la fait s'inscrit (une seule source), et se retire en partant.
        public static void DonnerHausse(IHausseFournisseurs source) => hausse = source;
        public static void RetirerHausse(IHausseFournisseurs source) { if (ReferenceEquals(hausse, source)) hausse = null; }

        // La part de la recette que les commerces paient en plus aujourd'hui à leurs fournisseurs (0 : pas de hausse).
        public static float HausseFournisseurs => hausse != null && !(hausse is Object o && !o) ? hausse.PartHausse : 0f;
    }
}

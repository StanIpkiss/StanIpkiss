using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // SOUS LA MENACE (2026-11-30, Benjamin : « quand on a l'arme en main et qu'on vise un clan qui veut nous braquer, on a des options avec
    // la molette qu'on peut choisir : intimider… un peu à la Red Dead ») : le joueur VISE quelqu'un avec une arme (clic droit tenu) ; la
    // colonne des actions (ChoixActions) apparaît TOUT DE SUITE avec ce qu'on peut lui faire ; molette pour choisir, [E] pour le faire ;
    // le clic gauche tire toujours. Qui propose quoi : chaque situation s'INSCRIT (IMenacable) et ajoute ses options pour la personne
    // visée ; l'arme ne sait pas qui est là. PERSONNE ne s'inscrit pour l'instant : le racket des boutiques, le seul, est parti avec les
    // commerces à acheter (2026-12-16).
    // LE JOUEUR NE BRAQUE JAMAIS (Benjamin, 2026-11-30 : « le joueur ne pourra pas braquer dans le jeu ; c'était les clans qui viennent
    // racketter nos commerces ») : pas d'option pour voler qui que ce soit.
    // Tant que le joueur vise, aucun PNJ ne lui lance de dialogue (Pistolet.JoueurVise ; VendeurMenu.Aborder).
    public interface IMenacable
    {
        // Les options pour cette personne visée (rien : elle n'est pas de cette situation).
        void OptionsSousLaMenace(Transform vise, Mains mains, List<ActionColonne> options);
    }

    public static class Menace
    {
        static readonly List<IMenacable> situations = new List<IMenacable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { situations.Clear(); EnCours = false; Vise = null; }

        public static void Inscrire(IMenacable s) { if (s != null && !situations.Contains(s)) situations.Add(s); }
        public static void Retirer(IMenacable s) => situations.Remove(s);

        // Vrai tant que l'arme tient la colonne (Interaction la laisse alors tranquille : [E] fait l'option, pas « parler ») ; qui est visé.
        public static bool EnCours { get; set; }
        public static Transform Vise { get; set; }

        public static void Options(Transform vise, Mains mains, List<ActionColonne> options)
        {
            options.Clear();
            if (!vise) return;
            foreach (var s in situations) s?.OptionsSousLaMenace(vise, mains, options);
        }

        // Ce PNJ (ou l'un de ses morceaux) est-il tenu en joue ?
        public static bool EstVise(Transform pnj) => EnCours && Vise && pnj && (Vise == pnj || Vise.IsChildOf(pnj) || pnj.IsChildOf(Vise));
    }
}

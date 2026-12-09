using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES MISSIONS PAR PALIER (2026-12-08, Benjamin : « dans l'icône des missions, fais pour chaque palier ; quand tu cliques, tu vérifies
    // toutes les missions de ce palier, et un petit bouton à cocher qui active ou désactive les missions : désactivé, on ne peut plus en
    // recevoir ; activé, on les reçoit » ; « chaque palier a ses propres missions, comme d'habitude 1★ 2★ 3★, dans son onglet, pas
    // mélangées ») : chaque palier de renommée ATTEINT donne ses propres offres (d'œufs : CommandesOeufs ; de bêtes : CommandesBetes), à
    // ses quantités et ses prix (ReglagesRanch.paliersDeVente). Le joueur coupe ceux qu'il ne veut plus : leurs offres qui attendaient
    // s'en vont (les commandes acceptées se livrent), aucune nouvelle n'arrive. Un palier atteint est coché tant qu'il ne l'a pas coupé.
    // Sauvé (Sauvegarde.Partie.paliersMissionsCoupes : les paliers coupés ; vide : tous cochés, ancienne partie comprise).
    // L'appli « Commandes » du téléphone (EcranTelephone) : un onglet par palier. Docs/VentesParPalier.md.
    public static class PaliersMissions
    {
        static readonly List<int> coupes = new List<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => coupes.Clear();

        // Combien de paliers (Inconnu … Le boss).
        public static int Nombre => Renommee.Paliers.Length;

        // Le palier du joueur (sa renommée).
        public static int DuJoueur => Renommee.PalierDe(Renommee.ValeurDe(null));

        // La renommée qu'il faut pour ce palier (0 pour le premier).
        public static float Seuil(int palier)
        {
            var seuils = Renommee.Seuils;
            return palier <= 0 ? 0f : seuils[Mathf.Clamp(palier - 1, 0, seuils.Length - 1)];
        }

        public static bool Atteint(int palier) => palier >= 0 && palier <= DuJoueur;
        public static bool Coche(int palier) => !coupes.Contains(palier);

        // Ce palier donne des offres : atteint et pas coupé.
        public static bool Recoit(int palier) => Atteint(palier) && Coche(palier);

        // (la règle du 2026-12-04 « plus de 1★ dès 40 de renommée », `renommeeSans1Etoile`, devenue par palier) : les paliers à partir de
        // celui de cette renommée (Quelqu'un) n'ont pas de mission 1★ ; les paliers d'en dessous, s'ils sont cochés, en gardent.
        public static bool Sans1Etoile(int palier)
        {
            var r = ReglagesRanch.Charges;
            return r && palier >= Renommee.PalierDe(r.renommeeSans1Etoile);
        }

        // Coche ou coupe un palier (le téléphone) : coupé, ses offres qui attendaient s'en vont.
        public static void Cocher(int palier, bool oui)
        {
            if (oui == Coche(palier)) return;
            if (oui) coupes.Remove(palier);
            else
            {
                coupes.Add(palier);
                CommandesOeufs.RetirerOffresDuPalier(palier);
                CommandesBetes.RetirerOffresDuPalier(palier);
                CommandesChevaux.RetirerOffresDuPalier(palier);
            }
            CommandesOeufs.NoterJournal($"palier {Renommee.NomPalier(palier)} : missions {(oui ? "ACTIVÉES" : "COUPÉES")}");
        }

        // (la carte quittée : une nouvelle partie commence avec tous les paliers cochés)
        public static void Vider() => coupes.Clear();

        public static List<int> Sauver() => new List<int>(coupes);

        public static void Restaurer(List<int> sauves)
        {
            coupes.Clear();
            if (sauves != null) foreach (int p in sauves) if (!coupes.Contains(p)) coupes.Add(p);
        }
    }
}

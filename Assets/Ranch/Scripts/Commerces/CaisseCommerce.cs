using UnityEngine;

namespace Ranch
{
    // La CAISSE d'un commerce possédé (CommerceAVendre, 2026-11-29) : une fois le commerce acheté, la recette y entre petit à petit pendant
    // la journée (recetteParSemaine ÷ 7 par journée de jeu, au fil des minutes de l'horloge ; rien la nuit sautée) ; [E] la vide dans le
    // porte-monnaie du joueur. Avant l'achat : rien à prendre. Sauvée avec le commerce.
    // Plus tard (« défendre ») : c'est elle que les braqueurs viendront vider.
    public class CaisseCommerce : MonoBehaviour, IInteractif
    {
        CommerceAVendre commerce;
        float argent;
        ReglagesRanch reglages;

        public float Argent => argent;
        public bool Ouverte => commerce;

        public void Ouvrir(CommerceAVendre c) => commerce = c;
        public void Fermer() { commerce = null; argent = 0f; }
        public void Restaurer(float montant) => argent = Mathf.Max(0f, montant);
        // Pris dans la caisse (le racket : la part de la semaine ; la caisse vidée par ceux qui cassent).
        public void Retirer(float montant) => argent = Mathf.Max(0f, argent - montant);

        // L'essai : une semaine de recette d'un coup.
        public void AjouterSemaine() { if (commerce) argent += commerce.RecetteParSemaine; }

        void Update()
        {
            if (!commerce) return;
            if (!reglages) reglages = ReglagesRanch.Charges;
            float minutesParJour = reglages ? Mathf.Max(1f, reglages.minutesParJour) : 15f;
            // la recette (sans commerçant à son poste : rien) ; son salaire, le joueur le paie à part, au PC de la boutique
            argent += commerce.RecetteParSemaine / 7f * Temps.MinutesEcoulees / minutesParJour;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = commerce && argent >= 1f;
            if (!commerce) return null;
            return $"Vider la caisse ({Dette.Montant(Mathf.FloorToInt(argent))} $)";
        }

        public void Interagir(Mains mains)
        {
            if (!commerce) return;
            int somme = Mathf.FloorToInt(argent);
            if (somme <= 0) return;
            argent -= somme;
            Ranch.Argent.Ajouter(somme);
            PlaytestTracker.NoterGain(somme, $"Caisse : {commerce.nomCommerce}");
            commerce.Noter($"caisse vidée : +{somme} $");
            MenuBoucher.JouerSonVente();
            mains.Inventaire.Annoncer($"+{Dette.Montant(somme)} $ ({commerce.nomCommerce})");
        }
    }
}

using UnityEngine;

namespace Ranch
{
    // La CAISSE d'un commerce possédé (CommerceAVendre, 2026-11-29) : une fois le commerce acheté, l'argent des CLIENTS y entre quand ils
    // paient au comptoir (2026-12-02 ; avant : la recette coulait toute seule) ; [E] la vide dans le porte-monnaie du joueur. Avant l'achat : rien à prendre. Sauvée avec le commerce.
    // Plus tard (« défendre ») : c'est elle que les braqueurs viendront vider.
    public class CaisseCommerce : MonoBehaviour, IInteractif
    {
        CommerceAVendre commerce;
        float argent;

        public float Argent => argent;
        public bool Ouverte => commerce;

        public void Ouvrir(CommerceAVendre c) => commerce = c;
        public void Fermer() { commerce = null; argent = 0f; }
        public void Restaurer(float montant) => argent = Mathf.Max(0f, montant);
        // Pris dans la caisse (le racket : la part de la semaine ; la caisse vidée par ceux qui cassent).
        public void Retirer(float montant) => argent = Mathf.Max(0f, argent - montant);

        // Un client paie (CommerceAVendre.Clients) : l'argent entre.
        public void Encaisser(float montant) { if (commerce && montant > 0f) argent += montant; }

        // L'essai : une semaine de recette d'un coup.
        public void AjouterSemaine() { if (commerce) argent += commerce.RecetteParSemaine; }

        // (2026-12-02) la recette ne coule plus toute seule : ce sont les CLIENTS qui paient (CommerceAVendre.Clients.cs, Encaisser).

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
            mains.Inventaire.Annoncer($"+{Dette.Montant(somme)} $ ({Langue.T(commerce.NomAffiche)})");
        }
    }
}

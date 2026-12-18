using UnityEngine;

namespace Ranch
{
    // La CAISSE d'un commerce possédé (CommerceAVendre, 2026-11-29) : une fois le commerce acheté, l'argent des CLIENTS y entre quand ils
    // paient au comptoir (2026-12-02 ; avant : la recette coulait toute seule) ; [E] la vide dans le porte-monnaie du joueur. Avant l'achat : rien à prendre. Sauvée avec le commerce.
    // Plus tard (« défendre ») : c'est elle que les braqueurs viendront vider.
    // DÉPOSER (2026-12-11, DEC-004 du Studio, validée par Benjamin : « Réapprovisionner la caisse ») : une caisse qui accepte les dépôts
    // (AccepterDepots : la boucherie du prototype économique, Docs/EconomieBoucherie.md) propose aussi, dans la colonne de [E], « Déposer
    // 10 $ », « Déposer 50 $ »… : l'argent passe du porte-monnaie du joueur dans la caisse (grisé s'il n'a pas de quoi). Les autres caisses
    // ne changent pas.
    public class CaisseCommerce : MonoBehaviour, IInteractif, IActionsColonne
    {
        CommerceAVendre commerce;
        float argent;
        int[] depots;
        System.Action<int> apresDepot;

        public float Argent => argent;
        public bool Ouverte => commerce;

        // Les montants proposés au dépôt (vide ou null : pas de dépôt) ; « apres » : prévenu de chaque dépôt (le journal).
        public void AccepterDepots(int[] montants, System.Action<int> apres = null) { depots = montants; apresDepot = apres; }

        static readonly System.Collections.Generic.List<ActionColonne> aucuneAction = new System.Collections.Generic.List<ActionColonne>();

        public System.Collections.Generic.List<ActionColonne> ActionsColonne(Mains mains)
        {
            if (!commerce || depots == null || depots.Length == 0) return aucuneAction;
            var liste = new System.Collections.Generic.List<ActionColonne>();
            foreach (int montant in depots)
            {
                if (montant <= 0) continue;
                int m = montant;
                liste.Add(new ActionColonne
                {
                    nom = $"Déposer {Dette.Montant(m)} $",
                    possible = Ranch.Argent.Solde >= m,
                    raison = "Pas assez d'argent",
                    agir = () => Deposer(m, mains),
                });
            }
            return liste;
        }

        void Deposer(int montant, Mains mains)
        {
            if (!commerce || montant <= 0 || !Ranch.Argent.Depenser(montant)) return;
            argent += montant;
            commerce.Noter($"dépôt du joueur : {montant} $ dans la caisse ({argent:0} $)");
            MenuBoucher.JouerSonVente();
            if (mains && mains.Inventaire) mains.Inventaire.Annoncer($"-{Dette.Montant(montant)} $ ({Langue.T(commerce.NomAffiche)})");
            apresDepot?.Invoke(montant);
        }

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

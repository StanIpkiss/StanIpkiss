using UnityEngine;

namespace Ranch
{
    // La suite du tutoriel (carte principale), dernière étape : faire éclore un œuf. Panier en main, avec un œuf dedans, on vise
    // un nid vide et on appuie sur [E] : l'œuf couve, puis éclot en poussin (s'il reste de la place dans le poulailler).
    // Réussie quand un œuf couve (ou qu'un poussin est déjà né). Si le panier est vide au début, il reçoit un œuf.
    // [F9] : l'œuf est mis à couver d'office.
    public class EtapeCouvaison : EtapeAvecStanley
    {
        [Header("La couvaison")]
        [SerializeField] Poulailler poulailler;

        protected override void Debloquer()
        {
            if (!poulailler) return;
            // Il faut un œuf à faire couver : le panier en reçoit un s'il est vide.
            var panier = DansLInventaire<Panier>();
            if (panier && panier.Oeufs == 0) panier.RestaurerOeufs(1);
            ActionsJoueur.Permettre(poulailler.Barriere);
            foreach (var ramassage in poulailler.GetComponentsInChildren<RamassageOeufs>(true)) ActionsJoueur.Permettre(ramassage);
        }

        protected override bool Reussie() => poulailler && !mains.Occupe && (poulailler.NombreDeCouvaisons > 0 || poulailler.NombreDePoules >= 2);

        protected override string Mission => "Laisser couver l'œuf dans un nid vide";

        // Un nid sans œuf ni couvaison, sinon le poulailler.
        protected override Vector3 But
        {
            get
            {
                if (!poulailler) return joueur.transform.position;
                for (int i = 0; i < poulailler.NombreDeNids; i++)
                    if (poulailler.OeufsDans(i) == 0 && !poulailler.Couve(i)) return poulailler.Nid(i).position;
                return poulailler.transform.position;
            }
        }

        // L'œuf du panier couve dans un nid libre.
        protected override void Passer()
        {
            if (!poulailler) return;
            for (int i = 0; i < poulailler.NombreDeNids; i++)
            {
                if (poulailler.OeufsDans(i) > 0 || poulailler.Couve(i)) continue;
                if (!poulailler.LaisserCouver(i)) break;
                var panier = DansLInventaire<Panier>();
                if (panier) panier.RetirerOeuf();
                break;
            }
        }
    }
}

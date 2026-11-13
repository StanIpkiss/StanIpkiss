using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La suite du tutoriel (carte principale), après la récolte : vendre les œufs du panier chez Reed (la boucle : gérer, acheter, entretenir,
    // vendre). Réussie quand au moins un œuf a été vendu et qu'il n'en reste plus dans les paniers. Tant qu'elle n'est pas finie, la boutique
    // ne propose que de vendre les œufs (voir MenuBoutiqueTutoriel). [F9] la passe.
    public class EtapeVendreOeufs : EtapeAvecStanley
    {
        [Header("La vente")]
        [Tooltip("La boutique qui rachète les œufs (Reed).")]
        [SerializeField] MenuBoutiqueTutoriel boutique;
        [Tooltip("Le marchand : la boussole y mène.")]
        [SerializeField] Transform vendeur;
        [Tooltip("Où se trouve le magasin, écrit sous la boussole.")]
        [SerializeField] string lieu = "Reed";

        static readonly List<EtapeVendreOeufs> toutes = new List<EtapeVendreOeufs>();
        // Les œufs vendus pendant cette étape (la boutique les compte).
        static int oeufsVendus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser()
        {
            toutes.Clear();
            oeufsVendus = 0;
        }

        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        public static void NoterOeufVendu() => oeufsVendus++;

        // Vrai tant que la vente des œufs reste à faire : la boutique ne vend alors rien d'autre.
        public static bool Restreint
        {
            get
            {
                if (EtapeAchat.AchatsLibres) return false;
                foreach (var etape in toutes)
                    if (!etape.Terminee) return true;
                return false;
            }
        }

        // Vrai quand on peut vendre les œufs maintenant (l'étape est en cours).
        public static bool VenteOuverte
        {
            get
            {
                foreach (var etape in toutes)
                    if (etape.EnCours) return true;
                return false;
            }
        }

        bool passee;

        protected override void Debloquer()
        {
            ActionsJoueur.ToutPermettre();
            oeufsVendus = 0;
        }

        int OeufsDansLesPaniers
        {
            get
            {
                int total = 0;
                foreach (var objet in mains.Inventaire.Cases)
                    if (objet is Panier panier) total += panier.Oeufs;
                return total;
            }
        }

        protected override bool Reussie() => passee || (oeufsVendus > 0 && OeufsDansLesPaniers == 0);

        bool BoutiqueFermee => HorairesTutoriel.Ferme(vendeur);

        protected override string Mission => BoutiqueFermee ? HorairesTutoriel.ConsigneDormir : $"Vendre les œufs : {lieu}";

        protected override Vector3 But
        {
            get
            {
                if (BoutiqueFermee && HorairesTutoriel.PositionDuLit() is Vector3 lit) return lit;
                return vendeur ? vendeur.position : joueur.transform.position;
            }
        }

        protected override void Passer()
        {
            passee = true;
            // Les œufs du panier sont vendus d'office (sans argent) pour ne pas laisser un panier plein.
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is Panier panier)
                    while (panier.RetirerOeuf()) { }
        }
    }
}

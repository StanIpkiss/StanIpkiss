using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La suite du tutoriel (carte principale) : acheter une chose à la boutique (une poule, un sac de graines de 5 kg, un
    // panier, un seau). Une étape par achat : le joueur est guidé jusqu'au marchand, puis (pour la poule) jusqu'au poulailler,
    // où il la pose. « argentRecu » : de l'argent donné au début de l'étape (la première en donne, pour pouvoir tout acheter).
    // Réussie quand l'objet est dans l'inventaire (la poule : posée dans le poulailler). [F9] : l'objet est offert.
    public class EtapeAchat : EtapeAvecStanley
    {
        [Header("L'achat")]
        [SerializeField] MenuBoutiqueTutoriel.Objet achat;
        [SerializeField] MenuBoutiqueTutoriel boutique;
        [Tooltip("Le marchand : la boussole y mène.")]
        [SerializeField] Transform vendeur;
        [Tooltip("Où se trouve le magasin, écrit sous la boussole (ex. : chez Reed, REED FEED & SUPPLY).")]
        [SerializeField] string lieu;
        [Tooltip("Le poulailler du terrain (pour la poule : elle doit y être posée).")]
        [SerializeField] Poulailler poulailler;
        [Tooltip("Euros donnés à John quand l'étape commence (0 : rien).")]
        [SerializeField, Min(0)] int argentRecu;

        bool argentDonne;

        // La poule achetée, suivie jusqu'au poulailler : dans les bras, puis (si on la pose dans le pick-up) dans sa benne. Sans cela, la mettre
        // dans le pick-up ferait croire qu'elle n'est pas achetée.
        Poule pouleSuivie;

        // Une poule du tutoriel est achetée mais pas encore dans le poulailler : pas de deuxième achat.
        public static bool PouleDejaAchetee
        {
            get
            {
                foreach (var etape in toutes)
                    if (etape.achat == MenuBoutiqueTutoriel.Objet.Poule && !etape.Terminee && etape.pouleSuivie) return true;
                return false;
            }
        }

        // (ANCIEN, plus utilisé : la « livraison » de la poule au poulailler supprimait toute poule prise dans les bras : « quand je prends la
        // poule, elle disparaît », Benjamin, 2026-11-17.)
        [SerializeField, HideInInspector] bool livrerAuPoulailler;

        // La poule en DEUX étapes (2026-11-17, le tutoriel achète en ville avant d'avoir le terrain) : « Acheter » finit quand elle est achetée
        // (dans les bras, ou déjà dans la benne du pick-up) ; « Poser » (une autre étape, après le terrain) finit quand elle est dans le
        // poulailler. « Tout » : les deux dans la même étape (l'ancien fonctionnement).
        public enum Partie { Tout, Acheter, Poser }
        [Tooltip("Pour la poule : Tout (acheter et la poser au poulailler), Acheter (finie une fois achetée), Poser (la mettre au poulailler).")]
        [SerializeField] Partie partie;

        protected override void Update()
        {
            base.Update();
            if (!Commencee || Terminee || achat != MenuBoutiqueTutoriel.Objet.Poule || !mains) return;
            if (!pouleSuivie && mains.PouleTenue) pouleSuivie = mains.PouleTenue;
        }

        // Les étapes d'achat de la scène : la boutique du tutoriel ne vend que ce que l'étape en cours demande.
        static readonly List<EtapeAchat> toutes = new List<EtapeAchat>();
        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        // Vrai tant qu'un achat du tutoriel reste à faire : la boutique est alors restreinte. « permis » : le seul objet qu'on peut acheter
        // maintenant (celui de l'étape en cours) ; null si le tutoriel n'en est pas encore là (rien ne s'achète).
        // « Ranch > Essais > Achats libres » (2026-11-11) : plus aucune restriction du tutoriel le temps de ce Play (remis à faux à chaque Play).
        public static bool AchatsLibres;

        public static bool Restreint(out MenuBoutiqueTutoriel.Objet? permis)
        {
            permis = null;
            if (AchatsLibres) return false;
            bool reste = false;
            foreach (var etape in toutes)
            {
                if (etape.Terminee) continue;
                reste = true;
                if (etape.EnCours) permis = etape.achat;
            }
            return reste;
        }

        protected override void Debloquer()
        {
            if (argentRecu <= 0 || argentDonne) return;
            argentDonne = true;
            // Un prêt (hors du bilan de la journée) : c'est de l'argent pour démarrer, pas un gain.
            Argent.Preter(argentRecu);
            mains.Inventaire.Annoncer($"Tu reçois {argentRecu} €");
        }

        // La poule : dans le poulailler, et plus dans les bras. Les autres : dans l'inventaire.
        protected override bool Reussie()
        {
            switch (achat)
            {
                case MenuBoutiqueTutoriel.Objet.Poule:
                    if (partie == Partie.Acheter) return pouleSuivie || mains.PouleTenue;
                    return poulailler && poulailler.NombreDePoules > 0 && !mains.PouleTenue;
                case MenuBoutiqueTutoriel.Objet.Sac:
                    return DansLInventaire<SacGraines>() != null;
                case MenuBoutiqueTutoriel.Objet.Panier:
                    return DansLInventaire<Panier>() != null;
                default:
                    return DansLInventaire<Seau>() != null;
            }
        }

        // Il reste à aller au magasin (la poule déjà achetée n'en a plus besoin) et il est fermé : la consigne devient « Aller dormir ».
        bool BoutiqueFermee => partie != Partie.Poser && !(achat == MenuBoutiqueTutoriel.Objet.Poule && (mains.PouleTenue || pouleSuivie))
                               && HorairesTutoriel.Ferme(vendeur);

        protected override string Mission
        {
            get
            {
                if (BoutiqueFermee) return HorairesTutoriel.ConsigneDormir;
                switch (achat)
                {
                    case MenuBoutiqueTutoriel.Objet.Poule:
                        if (partie == Partie.Acheter) return $"Acheter une poule : {lieu}";
                        if (partie == Partie.Poser) return mains.PouleTenue ? "Mettre la poule dans le poulailler" : "Ramener la poule au poulailler";
                    return mains.PouleTenue ? "Mettre la poule dans le poulailler"
                            : pouleSuivie ? "Mettre la poule dans le poulailler" : $"Acheter une poule : {lieu}";
                    case MenuBoutiqueTutoriel.Objet.Sac: return $"Acheter un sac de graines de 5 kg : {lieu}";
                    case MenuBoutiqueTutoriel.Objet.Panier: return $"Acheter un panier : {lieu}";
                    default: return $"Acheter un seau : {lieu}";
                }
            }
        }

        // Le marchand ; la poule une fois achetée : le poulailler.
        protected override Vector3 But
        {
            get
            {
                if (BoutiqueFermee && HorairesTutoriel.PositionDuLit() is Vector3 lit) return lit;
                if (achat == MenuBoutiqueTutoriel.Objet.Poule && partie == Partie.Poser && poulailler) return poulailler.transform.position;
                if (achat == MenuBoutiqueTutoriel.Objet.Poule && partie != Partie.Acheter && (mains.PouleTenue || pouleSuivie) && poulailler) return poulailler.transform.position;
                return vendeur ? vendeur.position : joueur.transform.position;
            }
        }

        protected override void Passer()
        {
            if (!boutique || Reussie()) return;
            boutique.Offrir(achat);
        }
    }
}

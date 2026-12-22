using UnityEngine;

namespace Ranch
{
    // « LES HILL M'EN LIVRENT QUATRE, PAS UNE DE PLUS » (2026-12-21, le problème du supermarché, choisi par Benjamin : ils lui imposent leur nombre de bêtes) : le
    // joueur lui livre celles qui manquent, et ensuite il négocie.
    //  - C'est une VRAIE VENTE, PAYÉE au prix normal (Benjamin : « il faut pas que ça soit gratuit, sinon… ça coûte trop cher ») : même abattoir, même objectif, même
    //    paiement que les autres (NegociationCommercant.Promettre). Pas d'objectif à lui.
    //  - Payée : réglé. Le délai loupé : rien n'est payé, il en reparle la fois suivante.
    //  - Sa conversation est à part (Ranch > Dialogues, Systèmes, « Le problème du supermarché ») : elle remplace la sienne tant que rien n'est promis ni réglé.
    public class ProblemeNombreImpose : ProblemeCommercant
    {
        [Tooltip("Celles que les Hill lui livrent, et celles qui lui manquent.")]
        [Min(1)] [SerializeField] int desHill = 4, manquent = 6;

        public const string Noeud = "SupermarcheProbleme";

        public int DesHill => desHill;
        public int Prix => Commercant.PrixHabituel;
        public override bool Fait => false;   // (réglé par la vente elle-même)
        public override int Demande => manquent;
        protected override string TexteObjectif => "";
        protected override Vector3 LieuObjectif => transform.position;
        protected override void Conclure() { }

        protected override void ALAcceptation() => Commercant.Promettre(manquent, Prix);

        void OnEnable()
        {
            NegociationCommercant.VenteLivree += Livree;
            NegociationCommercant.VenteEnRetard += Loupee;
        }

        void OnDisable()
        {
            NegociationCommercant.VenteLivree -= Livree;
            NegociationCommercant.VenteEnRetard -= Loupee;
        }

        void Livree(NegociationCommercant c) { if (c == Commercant && Accepte) ReglerParLaVente(); }
        void Loupee(NegociationCommercant c) { if (c == Commercant && !Regle) Reprendre(); }

        DialoguePnj dialogue;

        void Update()
        {
            if (!dialogue)
            {
                var vendeur = GetComponentInChildren<VendeurMenu>();
                dialogue = vendeur ? vendeur.SonDialogue : null;
                if (!dialogue) return;
            }
            string voulu = Regle || Commercant.ALivrer != null ? null : Noeud;
            // (un autre a pu imposer le sien : on ne retire que le nôtre)
            if (voulu != null ? string.IsNullOrEmpty(dialogue.NoeudImpose) : dialogue.NoeudImpose == Noeud) dialogue.NoeudImpose = voulu;
        }
    }
}

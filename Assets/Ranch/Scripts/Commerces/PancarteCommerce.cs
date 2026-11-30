using UnityEngine;

namespace Ranch
{
    // La pancarte « À VENDRE » sur la façade d'un commerce (CommerceAVendre, 2026-11-29) : elle se lit comme TOUTES les pancartes
    // (Pancarte : caméra en plongée, interface cachée, planche qui flotte ; Docs/Pancartes.md). La planche écrit la fiche du commerce :
    // prix, prix pour lui (respect chez les Fox), recette par semaine, clan du quartier.
    public class PancarteCommerce : Pancarte
    {
        [SerializeField] CommerceAVendre commerce;
        [Tooltip("Le panneau accroché (caché pendant la lecture).")]
        [SerializeField] Transform panneauCommerce;

        protected override void Awake()
        {
            base.Awake();
            if (!commerce) commerce = GetComponentInParent<CommerceAVendre>();
        }

        public override string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (!commerce || commerce.Achete || !fiche) return null;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            peutAgir = true;
            return $"Lire la pancarte ({commerce.nomCommerce})";
        }

        public override void Interagir(Mains mains)
        {
            if (!commerce || !fiche) return;
            porteur = mains;
            mains.Pancarte = this;
            CommencerLecture(mains);
            if (panneauCommerce) panneauCommerce.gameObject.SetActive(false);
            fiche.Afficher(() => commerce.Fiche(mains), commerce);
            commerce.Noter($"pancarte lue (prix pour lui : {commerce.Prix(mains)} $)");
        }

        public override void Remettre()
        {
            if (!porteur) return;
            porteur.Pancarte = null;
            porteur = null;
            FinLecture();
            if (panneauCommerce) panneauCommerce.gameObject.SetActive(true);
            if (fiche) fiche.Cacher();
        }
    }
}

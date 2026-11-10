using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La pancarte d'un ENCLOS de travail (Benjamin, 2026-10-30) : le rond de débourrage, et la carrière (même script, prefab PancarteCarriere). Accrochée à sa
    // clôture. [E] : on la prend en main (même lecture que toutes les pancartes, voir Pancarte) ; la planche montre la fiche du cheval qui est dans l'enclos
    // (PlancheCheval), et à la souris on lance une compétence d'élevage. Plusieurs chevaux dedans : la planche montre d'abord leurs noms, on clique celui à
    // entraîner.
    public class PancarteRond : Pancarte
    {
        IEnclos rond;
        // Le panneau, caché pendant qu'on le tient.
        Renderer[] rendus;
        readonly List<Cheval> chevaux = new List<Cheval>();

        protected override bool SourisLibre => true;

        protected override void Awake()
        {
            base.Awake();
            rond = GetComponentInParent<IEnclos>();
            rendus = GetComponentsInChildren<Renderer>();
        }

        // Les chevaux dans le rond : pas sauvages, sans cavalier.
        List<Cheval> ChevauxDuRond()
        {
            chevaux.Clear();
            if (rond == null) return chevaux;
            foreach (var c in Cheval.Tous)
                if (c && !c.Sauvage && !c.EnSelle && rond.Contient(c.transform.position)) chevaux.Add(c);
            return chevaux;
        }

        public override string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (!fiche) return null;
            peutAgir = ChevauxDuRond().Count > 0;
            return peutAgir ? "Prendre la pancarte" : "Pas de cheval ici";
        }

        public override void Interagir(Mains mains)
        {
            var liste = ChevauxDuRond();
            if (liste.Count == 0 || !fiche) return;
            porteur = mains;
            mains.Pancarte = this;
            CommencerLecture(mains);
            foreach (var rendu in rendus) if (rendu) rendu.enabled = false;
            fiche.Afficher(new List<Cheval>(liste), rond, this);
        }

        public override void Remettre()
        {
            if (!porteur) return;
            porteur.Pancarte = null;
            porteur = null;
            FinLecture();
            // Le panneau réapparaît quand la fiche est revenue dessus.
            fiche.Cacher(() =>
            {
                foreach (var rendu in rendus) if (rendu) rendu.enabled = true;
            });
        }
    }
}

using UnityEngine;

namespace Ranch
{
    // La fiche d'un box (un porte-fiche accroché à sa façade) : une pancarte comme celle d'un pâturage (même lecture : caméra en plongée, interface cachée, planche
    // qui flotte, voir Pancarte). [E] : on la prend en main ; la planche montre la fiche du cheval du box (PlancheCheval : ses soins, le niveau de ses
    // compétences, sa fatigue), et à la souris on lance une séance d'éducation (voir EducationCheval). [E] ou Échap raccroche la pancarte.
    public class FicheCheval : Pancarte
    {
        BoxCheval box;
        // Le porte-fiche, caché pendant qu'on le tient.
        Renderer[] rendus;

        // La planche se clique : la souris est libre.
        protected override bool SourisLibre => true;

        protected override void Awake()
        {
            base.Awake();
            box = GetComponentInParent<BoxCheval>();
            rendus = GetComponentsInChildren<Renderer>();
        }

        // Le cheval de ce box : celui qui y est, sans cavalier.
        Cheval ChevalDuBox()
        {
            if (!box) return null;
            foreach (var c in Cheval.Tous)
                if (!c.Sauvage && !c.EnSelle && box.Contient(c.transform.position)) return c;
            return null;
        }

        public override string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (!fiche) return null;
            var cheval = ChevalDuBox();
            peutAgir = cheval;
            return cheval ? "Prendre la fiche du cheval" : "Pas de cheval dans ce box";
        }

        public override void Interagir(Mains mains)
        {
            var cheval = ChevalDuBox();
            if (!cheval || !fiche) return;
            porteur = mains;
            mains.Pancarte = this;
            CommencerLecture(mains);
            foreach (var rendu in rendus) if (rendu) rendu.enabled = false;
            fiche.Afficher(cheval, box, this);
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

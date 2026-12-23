using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // À L'ABATTOIR, UNE REFUSÉE QUI BARRE LE PASSAGE va attendre dans le petit parc (ParcAttente, 2026-12-23), puis revient au pied de la rampe par le même
    // chemin ; la remorque la fait remonter (RemorqueDescente). Sans son corps d'un bout à l'autre : aucune barrière ne la coince. Occupée comme pendant la
    // descente (Activite.Van) : ni lasso, ni [E], ni flânerie, jamais comptée dans l'enclos.
    public partial class Bovin
    {
        List<Vector3> pointsParc;
        int pointParc;
        bool sortDuParc;
        ParcAttente parc;
        Vector3 pasDansLeParc;
        float finPauseParc;

        bool EtapeParc => activite == Activite.Van && etapeVan == EtapeVan.Parc;
        // Elle a quitté la rampe, elle y va ou elle y est.
        public bool VersLeParc => EtapeParc && !sortDuParc;
        // Elle a passé l'entrée du parc : la barrière est libre.
        public bool DansLeParc => VersLeParc && pointParc >= pointsParc.Count - 1;
        // Elle est revenue au pied de la rampe.
        public bool RevenueDuParc => EtapeParc && sortDuParc && pointParc < 0;

        // Où elle fait quelques pas en attendant.
        public Vector3 PasDansLeParc => pasDansLeParc;

        public void AllerAuParc(Remorque van, ParcAttente lieu, List<Vector3> chemin)
        {
            parc = lieu;
            pasDansLeParc = chemin[chemin.Count - 1];
            finPauseParc = 0f;
            LibererPlaces();
            pointsParc = chemin;
            pointParc = 0;
            sortDuParc = false;
            vehicule = van;
            placeVan = 0;
            activite = Activite.Van;
            etapeVan = EtapeVan.Parc;
            corps.enabled = false;
        }

        public void SortirDuParc()
        {
            if (!EtapeParc) return;
            sortDuParc = true;
            pointParc = Mathf.Min(pointParc, pointsParc.Count - 1) - 1;
        }

        void AvancerParc()
        {
            if (pointParc < 0) return;
            if (pointParc >= pointsParc.Count) { Patienter(); return; }
            if (AvancerSansCorps(pointsParc[pointParc], reglages.vitesseBeteMenee * (sortDuParc ? 0.6f : 1f), 0.3f)) pointParc += sortDuParc ? -1 : 1;
        }

        // (2026-12-23, Benjamin : « elles restent fixes, elles bougent pas ; faut que ça apparaisse un peu naturel ») : quelques pas, une petite pause, et
        // ainsi de suite, là où il y a de la place.
        void Patienter()
        {
            if (Time.time < finPauseParc || !parc) return;
            if (!AvancerSansCorps(pasDansLeParc, reglages.vitesseErrance, 0.25f)) return;
            finPauseParc = Time.time + Random.Range(0.6f, 2.2f);
            if (parc.PlaceLibre(this, out Vector3 point)) pasDansLeParc = point;
        }

        // Elle reprend son corps : elle remonte, ou (la porte fermée, plus de place) elle reste là.
        public void QuitterParc(bool reste)
        {
            if (!EtapeParc) return;
            corps.enabled = true;
            if (!reste) return;
            vehicule = null;
            LaisserIci();
        }
    }
}

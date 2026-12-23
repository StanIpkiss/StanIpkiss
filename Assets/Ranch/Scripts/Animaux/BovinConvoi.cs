using UnityEngine;

namespace Ranch
{
    // VENDUE, elle suit le commerçant jusqu'à son arrière-boutique (2026-12-20, ArriereBoutique) : à la file, à son pas. Elle n'est plus au joueur
    // (ni comptée, ni sauvée : elle est payée), et plus rien ne se fait avec elle.
    public partial class Bovin
    {
        ArriereBoutique convoi;
        int pointConvoi;

        public bool Vendue => convoi;

        // Payée : elle attend dans l'enclos que le commerçant vienne la chercher.
        public void VendreA(ArriereBoutique lieu)
        {
            if (!lieu) return;
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            meneurPnj = null;
            QuitterPaturage();
            paturage = null;
            AuJoueur = false;
            enclosVise = null;
            activite = Activite.VersEnclos;   // (occupée : ni lasso, ni [E], ni flânerie)
            convoi = lieu;
            pointConvoi = 0;
            sansCorps = false;
            tempsBloque = 0f;
        }

        void SuivreLeConvoi()
        {
            var points = convoi.Points;
            if (convoi.DoitAttendre(pointConvoi, this))
            {
                if (convoi.Meneur && (convoi.Meneur.position - transform.position).sqrMagnitude < 64f) Regarder(convoi.Meneur.position);
                return;
            }
            if (pointConvoi >= points.Count) { convoi.Rentree(this); return; }
            bool etroit = convoi.Etroit(pointConvoi);
            if (etroit && !sansCorps) SansCorps();
            else if (!etroit && sansCorps && !corps.enabled)
            {
                sansCorps = false;
                corps.enabled = true;
            }
            Vector3 cible = points[pointConvoi];
            // elle garde sa place dans la file : plus lente quand elle rattrape, à l'arrêt si elle est trop près
            float place = convoi.PlaceDevant(this), vitesse = Mathf.Clamp(place * 1.5f, 0f, reglages.vitesseBeteMenee * 0.6f);
            if (vitesse < 0.15f) { Regarder(cible); return; }
            bool arrivee;
            if (!corps.enabled) arrivee = AvancerSansCorps(cible, vitesse, 0.4f);
            else
            {
                arrivee = Avancer(cible, vitesse, 0.6f);
                if (!arrivee && Bloquee()) corps.enabled = false;   // (coincée : elle passe quand même, jusqu'à l'étape suivante)
            }
            if (!arrivee) return;
            pointConvoi++;
            if (!convoi.Etroit(pointConvoi)) { sansCorps = false; corps.enabled = true; }
        }
    }
}

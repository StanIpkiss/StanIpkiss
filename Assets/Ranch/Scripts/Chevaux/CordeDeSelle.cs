using UnityEngine;

namespace Ranch
{
    // Ce que le cheval peut tenir au bout de la corde, le cavalier descendu : un bovin, le faux taureau.
    public interface ITenuParCheval
    {
        // Le cheval qui la tient (null : aucun).
        Cheval TenuPar { get; }
        void ConfierAuCheval(Cheval cheval);
        // Le joueur reprend la corde : elle lui revient, au bout de son lasso.
        void ReprendreDuCheval(Mains mains);
    }

    // « Tenir la corde », ce que seul un cheval de particulier sait faire (Benjamin, 2026-11-05) : une bête prise au lasso, le joueur vise la selle et y pose la corde (jamais toute
    // seule en descendant) : il a les mains libres, et sans cavalier le cheval reste sur place (EnSoin). Le lasso quitte l'inventaire le temps que le cheval le tient : il revient
    // quand le joueur vise de nouveau la selle, ou reprend la bête. La corde est dessinée de la selle au cou. Cheval le mène depuis son LateUpdate. Docs/Education.md.
    public class CordeDeSelle
    {
        const int Points = 14;
        const float HauteurSurLaSelle = 0.25f, Mou = 0.12f;
        static readonly Color Couleur = new Color(0.72f, 0.58f, 0.38f);

        readonly Vector3[] points = new Vector3[Points];
        Lasso lasso;
        ICibleLasso cible;
        ITenuParCheval tenue;
        Mains mains;
        LineRenderer ligne;

        public bool Tient => lasso;

        // Le lasso en main tient une bête que le cheval peut tenir.
        public bool PeutPrendre(Mains leJoueur)
        {
            var enMain = leJoueur.Inventaire ? leJoueur.Inventaire.EnMain as Lasso : null;
            return enMain && enMain.Attachee is ITenuParCheval;
        }

        // Le joueur pose la corde sur la selle : le cheval la prend. Faux : rien à tenir.
        public bool Prendre(Cheval cheval, Mains leJoueur)
        {
            if (!PeutPrendre(leJoueur)) return false;
            var enMain = leJoueur.Inventaire.EnMain as Lasso;
            var attachee = enMain.Attachee;
            var tenable = (ITenuParCheval)attachee;
            lasso = enMain;
            cible = attachee;
            tenue = tenable;
            mains = leJoueur;
            leJoueur.Inventaire.Retirer(lasso);
            lasso.Ranger();
            tenue.ConfierAuCheval(cheval);
            cheval.EnSoin = true;
            Debug.Log($"Ranch : corde : {cheval.Nom} tient {cible.Nom}.", cheval);
            return true;
        }

        // Le joueur reprend la corde : le lasso revient dans sa main, la bête au bout.
        public void Rendre(Cheval cheval, Mains leJoueur)
        {
            if (!Tient) return;
            var repris = lasso;
            var bete = cible;
            var aRendre = tenue;
            Vider(cheval);
            if (!leJoueur.Inventaire.Prendre(repris)) return;
            aRendre.ReprendreDuCheval(leJoueur);
            repris.Rattacher(bete);
        }

        // La corde est lâchée : le lasso revient dans la main, roulé, sans rien au bout.
        public void Lacher(Cheval cheval)
        {
            if (!Tient) return;
            var repris = lasso;
            var joueur = mains;
            Vider(cheval);
            joueur.Inventaire.Prendre(repris);
        }

        void Vider(Cheval cheval)
        {
            lasso = null;
            cible = null;
            tenue = null;
            cheval.EnSoin = false;
            if (ligne) ligne.enabled = false;
        }

        // Une image. Sa bête a disparu (vendue…) ou ne dépend plus de lui : la corde revient dans l'inventaire.
        public void Dessiner(Cheval cheval)
        {
            if (!Tient) return;
            if (!(cible as Object) || tenue.TenuPar != cheval)
            {
                var repris = lasso;
                var joueur = mains;
                Vider(cheval);
                joueur.Inventaire.Ajouter(repris, false);
                return;
            }
            if (!ligne) Creer();
            ligne.enabled = true;
            Vector3 selle = cheval.PlaceSelle + Vector3.up * HauteurSurLaSelle, cou = Lasso.CouDeLaBete(cible);
            float fleche = Mou * Vector3.Distance(selle, cou) * 0.25f;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);
                points[i] = Vector3.Lerp(selle, cou, t) + Vector3.down * (fleche * 4f * t * (1f - t));
            }
            ligne.SetPositions(points);
        }

        void Creer()
        {
            ligne = new GameObject("Corde de selle").AddComponent<LineRenderer>();
            ligne.sharedMaterial = MateriauxPartages.Trait();
            ligne.startColor = ligne.endColor = Couleur;
            ligne.widthMultiplier = 0.035f;
            ligne.useWorldSpace = true;
            ligne.positionCount = Points;
            ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Detruire()
        {
            if (ligne) Object.Destroy(ligne.gameObject);
        }
    }
}

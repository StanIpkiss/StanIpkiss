using UnityEngine;

namespace Ranch
{
    // Source à jet : un filet d'eau sort d'un bec de pierre et tombe dans un
    // petit bassin. Pour remplir le seau, il faut le mettre à la hauteur où le
    // filet tombe dans l'ouverture, et l'incliner pour que l'ouverture fasse
    // face au filet (sinon l'eau rejaillit).
    // Le filet suit une vraie trajectoire en cloche : ce qu'on voit est exactement
    // ce qui compte, le joueur peut donc viser à l'œil.
    [DefaultExecutionOrder(50)]
    public class Source : PointEauMiniJeu
    {
        enum Impact { Bassin, Ouverture, Flanc }

        const float PasTrajectoire = 0.012f;

        [Header("Filet d'eau (il part vers +Z local)")]
        [SerializeField] LineRenderer filet;
        [SerializeField] float hauteurBec = 1.5f;
        [Tooltip("Vitesse horizontale de l'eau à la sortie du bec (m/s).")]
        [SerializeField] float vitesseSortie = 2.2f;
        [SerializeField] float hauteurBassin = 0.06f;
        [Tooltip("Centre du bassin (repère local) : là qu'on plonge le tuyau de la voiture citerne.")]
        [SerializeField] Vector3 centreBassin = new Vector3(0f, 0.06f, 1.2f);

        public Vector3 PointBassin => transform.TransformPoint(centreBassin);
        [Tooltip("Écart d'angle entre l'ouverture et le filet au-delà duquel toute l'eau rejaillit.")]
        [SerializeField] float toleranceAngle = 30f;

        [Header("Ressenti du filet")]
        [Tooltip("Épaisseur au bec (multipliée par la largeur du LineRenderer) ; le filet s'affine en accélérant.")]
        [SerializeField] float epaisseurBec = 1.4f;
        [Tooltip("Gouttes qui jaillissent de l'ouverture quand l'eau entre bien (par seconde).")]
        [SerializeField] float gerbeEntree = 35f;
        [Tooltip("Le récipient tremble sous le jet.")]
        [SerializeField] float secousse = 1f;
        [Tooltip("Couleur du filet une fois entré dans le récipient (vu à travers la paroi).")]
        [SerializeField] Color couleurDedans = new Color(0.15f, 0.35f, 0.8f, 0.6f);
        [Tooltip("Épaisseur du filet dedans, par rapport à dehors.")]
        [SerializeField, Range(0.2f, 1f)] float epaisseurDedans = 0.7f;

        readonly Vector3[] trajectoire = new Vector3[64];
        readonly Gradient degrade = new Gradient();
        // Les clés du dégradé (toujours trois) : les mêmes tableaux à chaque image ; le dégradé n'est reposé que s'il change.
        readonly GradientColorKey[] clesCouleur = new GradientColorKey[3];
        readonly GradientAlphaKey[] clesAlpha = new GradientAlphaKey[3];
        bool degradePose;
        float basculePosee;
        Color finPosee;
        bool filetPoseSansSeau;
        Color couleurDehors;

        void Start()
        {
            couleurDehors = filet.startColor;
            sonEau.clip = SonsEau.Ecoulement;
            sonEau.loop = true;
            sonEau.pitch = 0.75f;
            sonEau.Play();
        }

        // Un employé tient l'ouverture de son seau juste sur le filet, à sa distance, penchée face à l'eau qui arrive.
        protected override void PiloterEmploye()
        {
            float t = distance / Mathf.Max(vitesseSortie, 0.01f);
            float hauteurFilet = hauteurBec - 0.5f * Gravite * t * t;
            float inclinaisonFaceAuFilet = Mathf.Atan2(vitesseSortie, Gravite * t) * Mathf.Rad2Deg;
            hauteur = Mathf.MoveTowards(hauteur, hauteurFilet, 0.8f * Time.deltaTime);
            inclinaison = Mathf.MoveTowards(inclinaison, inclinaisonFaceAuFilet, 90f * Time.deltaTime);
        }

        // Calcule la trajectoire du filet dans le plan de la source (u = le long du
        // filet, v = hauteur) et l'arrête au premier obstacle : flanc du seau ou surface
        // du bassin ; s'il passe l'ouverture, il continue dedans jusqu'à l'eau.
        protected override void FaireCoulerEau()
        {
            bool avecRecipient = EnCours && recipient;
            Vector2 bouche = Vector2.zero, axe = Vector2.up;
            if (avecRecipient) LireRecipient(out bouche, out axe);
            Vector2 travers = new Vector2(axe.y, -axe.x);
            float rayon = avecRecipient ? recipient.RayonOuverture : 0f;
            float rayonExterieur = avecRecipient ? recipient.RayonExterieur : 0f;
            float hauteurRecipient = avecRecipient ? recipient.HauteurTotale : 0f;
            // Une fois entré, le filet continue dedans jusqu'à la surface de l'eau (visible à travers la bonbonne).
            float profondeurEau = avecRecipient ? hauteurRecipient - recipient.HauteurEau : 0f;

            var impact = Impact.Bassin;
            Vector2 precedent = new Vector2(0f, hauteurBec);
            Vector2 direction = Vector2.right;
            Vector2 directionEntree = Vector2.right;
            int n = 0, indexEntree = 0;
            trajectoire[n++] = VersMonde(precedent);
            for (int i = 1; i < trajectoire.Length; i++)
            {
                float t = i * PasTrajectoire;
                Vector2 p = new Vector2(vitesseSortie * t, hauteurBec - 0.5f * Gravite * t * t);
                direction = (p - precedent).normalized;

                if (p.y <= hauteurBassin)
                {
                    float k = (precedent.y - hauteurBassin) / (precedent.y - p.y);
                    trajectoire[n++] = VersMonde(Vector2.Lerp(precedent, p, k));
                    break;
                }
                if (avecRecipient)
                {
                    float avant = Vector2.Dot(precedent - bouche, axe);
                    float apres = Vector2.Dot(p - bouche, axe);
                    if (impact == Impact.Ouverture)
                    {
                        if (apres <= -profondeurEau)
                        {
                            float k = (avant + profondeurEau) / Mathf.Max(avant - apres, 0.0001f);
                            trajectoire[n++] = VersMonde(Vector2.Lerp(precedent, p, k));
                            break;
                        }
                        if (Mathf.Abs(Vector2.Dot(p - bouche, travers)) > rayonExterieur - 0.01f)
                        {
                            trajectoire[n++] = VersMonde(p);
                            break;
                        }
                        trajectoire[n++] = VersMonde(p);
                        precedent = p;
                        continue;
                    }
                    if (avant > 0f && apres <= 0f)
                    {
                        Vector2 croisement = Vector2.Lerp(precedent, p, avant / (avant - apres));
                        if (Mathf.Abs(Vector2.Dot(croisement - bouche, travers)) <= rayon)
                        {
                            indexEntree = n;
                            directionEntree = direction;
                            trajectoire[n++] = VersMonde(croisement);
                            impact = Impact.Ouverture;
                            precedent = croisement;
                            continue;
                        }
                    }
                    if (apres <= 0f && apres >= -hauteurRecipient && Mathf.Abs(Vector2.Dot(p - bouche, travers)) <= rayonExterieur + 0.015f)
                    {
                        trajectoire[n++] = VersMonde(p);
                        impact = Impact.Flanc;
                        break;
                    }
                }
                trajectoire[n++] = VersMonde(p);
                precedent = p;
            }

            // Sans seau, le filet est toujours le même arc jusqu'au bassin : si aucune caméra ne le voit (et qu'il est déjà posé dans cet état),
            // il n'est pas redessiné. Dès qu'un seau est là ou que le filet est vu, il est dessiné comme avant.
            if (avecRecipient || !filetPoseSansSeau || filet.isVisible)
            {
                filet.positionCount = n;
                for (int i = 0; i < n; i++) filet.SetPosition(i, trajectoire[i]);
                DessinerFilet(n, impact == Impact.Ouverture ? indexEntree : -1);
                filetPoseSansSeau = !avecRecipient;
            }

            // Ce que devient l'eau au point d'impact.
            float rejaillit = 0.3f;
            float gerbe = 0f;
            float hauteurSon = 0.75f;
            if (impact == Impact.Flanc)
            {
                rejaillit = 1f;
                hauteurSon = 0.95f;
            }
            else if (impact == Impact.Ouverture)
            {
                // Ouverture face au filet = l'axe du seau opposé à la direction de l'eau.
                float ecart = Vector2.Angle(axe, -directionEntree);
                float alignement = Mathf.Clamp01(1f - ecart / toleranceAngle);
                float entree = recipient.Remplir(recipient.DebitRemplissage * alignement * Time.deltaTime);
                rejaillit = recipient.EstPlein ? 1f : 1f - alignement;
                // Comme une bouteille qu'on remplit : la note monte avec le niveau.
                hauteurSon = entree > 0f ? Mathf.Lerp(1f, 1.7f, recipient.Eau / recipient.Capacite) : 0.95f;
                // L'eau qui entre bien fait des gouttes et pèse sur le récipient.
                if (entree > 0f)
                {
                    gerbe = gerbeEntree * alignement;
                    recipient.Secouer(secousse * alignement);
                }
            }
            if (impact != Impact.Bassin && recipient) recipient.Secouer(secousse * 0.5f);
            sonEau.pitch = Mathf.MoveTowards(sonEau.pitch, hauteurSon, Time.deltaTime * 2f);
            // Les gouttes partent de l'ouverture (pas de l'intérieur, elles traverseraient la paroi).
            Eclabousser(trajectoire[impact == Impact.Ouverture ? indexEntree : n - 1], 90f * rejaillit + gerbe);
        }

        // Le filet vivant (voir PointEauMiniJeu) ; après l'entrée dans le récipient (entree >= 0),
        // il change de couleur et s'affine : on voit qu'il est dedans.
        void DessinerFilet(int n, int entree)
        {
            float fractionEntree = DessinerEpaisseur(filet, trajectoire, n, PasTrajectoire, new Vector2(vitesseSortie, 0f),
                epaisseurBec, entree, epaisseurDedans);

            // Bascule nette de couleur au passage de l'ouverture (rien à refaire si ni la bascule ni la couleur n'ont changé).
            Color fin = entree >= 0 ? couleurDedans : couleurDehors;
            float bascule = Mathf.Clamp(fractionEntree, 0.002f, 1f);
            if (degradePose && bascule == basculePosee && fin == finPosee) return;
            clesCouleur[0] = new GradientColorKey(couleurDehors, 0f);
            clesCouleur[1] = new GradientColorKey(couleurDehors, bascule - 0.002f);
            clesCouleur[2] = new GradientColorKey(fin, bascule);
            clesAlpha[0] = new GradientAlphaKey(couleurDehors.a, 0f);
            clesAlpha[1] = new GradientAlphaKey(couleurDehors.a, bascule - 0.002f);
            clesAlpha[2] = new GradientAlphaKey(fin.a, bascule);
            degrade.SetKeys(clesCouleur, clesAlpha);
            filet.colorGradient = degrade;
            degradePose = true;
            basculePosee = bascule;
            finPosee = fin;
        }
    }
}

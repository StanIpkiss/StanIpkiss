using UnityEngine;

namespace Ranch
{
    // La corde d'un lasso une fois au sol, simulée point par point (intégration de Verlet) : la corde, de la main au
    // nœud, puis la boucle, fermée sur le nœud. Chaque point tombe, frotte sur le sol et se dégage des obstacles
    // (poteaux, chandeliers, lisses) : la boucle se déforme contre eux et peut s'y accrocher, la corde se couche où elle
    // peut et pend de la main. La corde ne s'étire pas : tirée par la main (on s'éloigne, on enroule), elle traîne la
    // boucle, qui finit par glisser hors d'un obstacle si on tire fort.
    // Une classe simple (pas un composant) : Lasso lui donne ses réglages, la fait avancer et dessine ses points.
    public class CordeSimulee
    {
        [System.Serializable]
        public struct Reglages
        {
            [Tooltip("Gravité sur la corde (m/s²).")]
            public float gravite;
            [Tooltip("Part de sa vitesse que chaque point garde d'une image à l'autre (1 : rien ne la freine en l'air).")]
            [Range(0.8f, 1f)] public float amortissement;
            [Tooltip("Frottement sur le sol (0 : elle glisse comme sur de la glace, 1 : elle colle).")]
            [Range(0f, 1f)] public float frottement;
            [Tooltip("La boucle garde sa forme (0 : elle s'écrase comme un fil, 1 : elle reste ronde).")]
            [Range(0f, 1f)] public float raideurBoucle;
            [Tooltip("Épaisseur de la corde pour les obstacles (m) : plus grande, elle passe moins entre deux points serrés.")]
            public float rayonObstacles;
            [Tooltip("Passes de calcul par image : plus, la corde est plus raide et plus juste, mais coûte plus.")]
            [Range(1, 16)] public int passes;
            [Tooltip("Vitesse maximum d'un point de la corde (m/s) : elle ne s'emballe jamais.")]
            public float vitesseMax;
        }

        readonly int nombreCorde, nombreBoucle, total;
        readonly Vector3[] points, anciens;
        readonly float[] sols, reposBoucle, ecartMinBoucle;
        readonly bool[] auSol;
        float reposCorde;
        readonly SphereCollider sonde;
        readonly Collider[] proches = new Collider[16];
        // Ce que la corde ignore (le joueur, son cheval) et la hauteur du sol sous un point (sous un plafond).
        readonly System.Func<Collider, bool> ignorer;
        readonly System.Func<Vector3, float, float> solSous;
        readonly float epaisseur;

        // « nombreCorde » points de la main au nœud, « nombreBoucle » points de la boucle (le premier est le nœud).
        // « sonde » : une petite sphère (trigger) qui sert à mesurer les chevauchements avec les obstacles.
        public CordeSimulee(int nombreCorde, int nombreBoucle, SphereCollider sonde, float epaisseur,
            System.Func<Collider, bool> ignorer, System.Func<Vector3, float, float> solSous)
        {
            this.nombreCorde = nombreCorde;
            this.nombreBoucle = nombreBoucle;
            total = nombreCorde + nombreBoucle - 1;
            points = new Vector3[total];
            anciens = new Vector3[total];
            sols = new float[total];
            auSol = new bool[total];
            reposBoucle = new float[nombreBoucle];
            ecartMinBoucle = new float[nombreBoucle];
            this.sonde = sonde;
            this.epaisseur = epaisseur;
            this.ignorer = ignorer;
            this.solSous = solSous;
        }

        // Le bout de la corde (le dernier point) peut être tenu à un endroit : le tuyau d'arrosage tient à son enrouleur. La main reste le premier point.
        bool finFixe;
        Vector3 positionFin;

        public void FixerFin(Vector3 position)
        {
            finFixe = true;
            positionFin = position;
        }

        // Le bout redevient libre (la longe lâchée : elle traîne derrière le cheval).
        public void LibererFin() => finFixe = false;

        void EpinglerFin()
        {
            if (!finFixe) return;
            points[total - 1] = positionFin;
            anciens[total - 1] = positionFin;
        }

        // Le point k de la boucle (0 : le nœud, qui est aussi le bout de la corde).
        int Boucle(int k) => nombreCorde - 1 + (k % nombreBoucle + nombreBoucle) % nombreBoucle;

        public Vector3 Noeud => points[nombreCorde - 1];

        public Vector3 CentreBoucle
        {
            get
            {
                Vector3 somme = Vector3.zero;
                for (int k = 0; k < nombreBoucle; k++) somme += points[Boucle(k)];
                return somme / nombreBoucle;
            }
        }

        // Départ : la corde et la boucle telles qu'elles sont dessinées (« boucle[0] » est le nœud), immobiles ; la boucle
        // garde la longueur de chacun de ses morceaux, et un peu de sa forme (raideur). La corde garde au moins sa
        // longueur dessinée (sinon elle se contracterait d'un coup) : retourne la longueur retenue.
        public float Initialiser(Vector3[] corde, Vector3[] boucle, float longueur, float raideur)
        {
            for (int i = 0; i < nombreCorde; i++) points[i] = corde[i];
            for (int k = 1; k < nombreBoucle; k++) points[Boucle(k)] = boucle[k];
            points[nombreCorde - 1] = boucle[0];
            for (int i = 0; i < total; i++) anciens[i] = points[i];
            float dessinee = 0f;
            for (int i = 1; i < nombreCorde; i++) dessinee += Vector3.Distance(points[i - 1], points[i]);
            longueur = Mathf.Max(longueur, dessinee);
            reposCorde = longueur / (nombreCorde - 1);
            for (int k = 0; k < nombreBoucle; k++)
            {
                reposBoucle[k] = Vector3.Distance(points[Boucle(k)], points[Boucle(k + 1)]);
                ecartMinBoucle[k] = Vector3.Distance(points[Boucle(k)], points[Boucle(k + 2)]) * raideur;
            }
            return longueur;
        }

        // Déplace un point sans lui donner d'élan (son ancienne position bouge avec lui).
        void Deplacer(int i, Vector3 decalage)
        {
            points[i] += decalage;
            anciens[i] += decalage;
        }

        // Une image : la main (premier point) est à « main », la corde déroulée mesure « longueur ».
        public void Avancer(float dt, Vector3 main, float longueur, Reglages r)
        {
            dt = Mathf.Min(dt, 1f / 30f);
            if (dt <= 0f) return;
            reposCorde = Mathf.Max(0.01f, longueur / (nombreCorde - 1));

            // Chaque point garde son élan (jamais plus que la vitesse maximum) et tombe.
            Vector3 chute = Vector3.down * r.gravite * dt * dt;
            float pasMax = (r.vitesseMax > 0f ? r.vitesseMax : 6f) * dt;
            for (int i = 1; i < total; i++)
            {
                Vector3 vitesse = Vector3.ClampMagnitude((points[i] - anciens[i]) * r.amortissement, pasMax);
                anciens[i] = points[i];
                points[i] += vitesse + chute;
            }
            points[0] = anciens[0] = main;
            EpinglerFin();
            // Le sol sous chaque point, mesuré une fois par image (à sa hauteur : pas une barre au-dessus).
            for (int i = 1; i < total; i++) sols[i] = solSous(points[i], points[i].y + 0.3f);

            // La main a bougé : la corde la suit d'abord (sans élan), le calcul ne fait plus que l'ajuster.
            TirerParLaMain();
            int passes = Mathf.Max(1, r.passes);
            for (int passe = 0; passe < passes; passe++)
            {
                points[0] = main;
                for (int i = 0; i < nombreCorde - 1; i++) Tenir(i, i + 1, reposCorde);
                EpinglerFin();
                TenirBoucle();
                PoserAuSol();
                if (passe % 2 == 1) Degager(r.rayonObstacles);
            }
            TirerParLaMain();
            EpinglerFin();
            for (int passe = 0; passe < 2; passe++)
            {
                TenirBoucle();
                PoserAuSol();
            }
            // Au sol, elle frotte : elle perd vite sa vitesse en glissant.
            for (int i = 1; i < total; i++)
            {
                if (!auSol[i]) continue;
                anciens[i].x = Mathf.Lerp(anciens[i].x, points[i].x, r.frottement);
                anciens[i].z = Mathf.Lerp(anciens[i].z, points[i].z, r.frottement);
            }
        }

        // La corde ne s'étire pas : de la main au nœud, chaque point est ramené à sa distance du précédent (elle traîne
        // la boucle), sans en recevoir d'élan (sinon, tirée d'un coup, elle partirait dans tous les sens). La boucle
        // suit son nœud d'un bloc ; elle reprend sa forme ensuite.
        void TirerParLaMain()
        {
            Vector3 noeudAvant = points[nombreCorde - 1];
            for (int i = 1; i < nombreCorde; i++)
            {
                Vector3 ecart = points[i] - points[i - 1];
                float d = ecart.magnitude;
                if (d > reposCorde) Deplacer(i, -ecart * ((d - reposCorde) / d));
            }
            Vector3 traine = points[nombreCorde - 1] - noeudAvant;
            if (traine.sqrMagnitude > 0f)
                for (int k = 1; k < nombreBoucle; k++) Deplacer(Boucle(k), traine);
        }

        void TenirBoucle()
        {
            for (int k = 0; k < nombreBoucle; k++) Tenir(Boucle(k), Boucle(k + 1), reposBoucle[k]);
            // Un peu de raideur : deux points voisins de voisins ne se rapprochent pas trop (la boucle ne s'écrase pas).
            for (int k = 0; k < nombreBoucle; k++) Ecarter(Boucle(k), Boucle(k + 2), ecartMinBoucle[k]);
        }

        // Ramène deux points à leur distance (le premier point, la main, ne bouge pas).
        void Tenir(int a, int b, float repos)
        {
            Vector3 ecart = points[b] - points[a];
            float d = ecart.magnitude;
            if (d < 1e-6f) return;
            Vector3 correction = ecart * ((d - repos) / d);
            if (a == 0) points[b] -= correction;
            else
            {
                points[a] += correction * 0.5f;
                points[b] -= correction * 0.5f;
            }
        }

        void Ecarter(int a, int b, float minimum)
        {
            Vector3 ecart = points[b] - points[a];
            float d = ecart.magnitude;
            if (d >= minimum || d < 1e-6f) return;
            Vector3 correction = ecart * ((d - minimum) / d) * 0.5f;
            points[a] += correction;
            points[b] -= correction;
        }

        void PoserAuSol()
        {
            for (int i = 1; i < total; i++)
            {
                float sol = sols[i] + epaisseur;
                auSol[i] = !float.IsNegativeInfinity(sols[i]) && points[i].y <= sol + 0.005f;
                if (!auSol[i] || points[i].y >= sol) continue;
                points[i].y = sol;
                // Pas de rebond : elle se pose.
                if (anciens[i].y < sol) anciens[i].y = sol;
            }
        }

        // Chaque point se dégage des obstacles qu'il chevauche (poteaux, chandeliers, lisses…). Le sol est géré à part
        // (PoserAuSol), comme les corps des bêtes et du joueur.
        void Degager(float rayon)
        {
            if (!sonde) return;
            sonde.radius = rayon;
            for (int i = 1; i < total; i++)
            {
                int nombre = Physics.OverlapSphereNonAlloc(points[i], rayon, proches, ~0, QueryTriggerInteraction.Ignore);
                for (int j = 0; j < nombre; j++)
                {
                    var c = proches[j];
                    if (c == sonde || c is TerrainCollider || c is CharacterController || (c is MeshCollider maillage && !maillage.convex)
                        || ignorer(c)) continue;
                    // Ce qui ne dépasse pas du sol sous le point est le sol lui-même (le sable de la carrière) : déjà géré.
                    if (c.bounds.max.y <= sols[i] + 0.02f) continue;
                    // Dégagé en douceur (au plus d'un rayon par passe) : un point enfoncé n'est pas éjecté.
                    if (Physics.ComputePenetration(sonde, points[i], Quaternion.identity, c, c.transform.position, c.transform.rotation,
                            out var sens, out var distance))
                        points[i] += sens * Mathf.Min(distance, rayon);
                }
            }
        }

        // Une corde tenue aux deux bouts (la longe : la main et l'anneau du licol) : la simulation la tire depuis la main, et elle traîne derrière la main qui
        // avance (jusqu'aux pieds du joueur, banc LongeCheval du 2026-10-29). Ces passes en plus la remettent à sa longueur depuis les deux bouts, aller et
        // retour, sans lui donner d'élan. Après Avancer.
        public void TendreEntreLesBouts(int passes)
        {
            if (!finFixe) return;
            int dernier = nombreCorde - 1;
            for (int passe = 0; passe < passes; passe++)
            {
                for (int i = 0; i < dernier; i++) Tenir(i, i + 1, reposCorde);
                EpinglerFin();
                for (int i = dernier - 1; i >= 1; i--)
                {
                    Vector3 ecart = points[i] - points[i + 1];
                    float d = ecart.magnitude;
                    if (d > reposCorde && d > 1e-6f) Deplacer(i, -ecart * ((d - reposCorde) / d));
                }
                PoserAuSol();
            }
        }

        public void CopierCorde(Vector3[] vers)
        {
            for (int i = 0; i < nombreCorde; i++) vers[i] = points[i];
        }

        public void CopierBoucle(Vector3[] vers)
        {
            for (int k = 0; k < nombreBoucle; k++) vers[k] = points[Boucle(k)];
        }
    }
}

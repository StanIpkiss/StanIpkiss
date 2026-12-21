using UnityEngine;

namespace Ranch
{
    // UNE BÊTE CHOISIE (2026-12-19) : prise au lasso, à cheval ou à pied, « Choisir cette bête » : la corde reste à son cou, et elle fait partie du groupe que
    // le cavalier conduit (TroupeauChoisi). Elle marche toujours dans le sens où elle regarde (jamais de glissade de côté), en arrondissant
    // ses virages, et contourne les clôtures. Reprise au lasso : elle n'est plus choisie.
    public partial class Bovin
    {
        public bool Choisie => activite == Activite.Choisie;
        public bool DansSonPaturage => paturage && paturage.Contient(transform.position);

        float vitesseChoisie, lacetChoisie, pasChoisie, phaseChoisie, coteEvite = 1f;
        bool rejointChoisie, prendSaPlace, piedArriere;
        float tempsCoincee, degageJusqua, attenteMontee, acculeeJusqua;
        // Amenée assez près de la rampe : elle monte toute seule (TroupeauChoisi).
        public bool VersLaRampe { get; set; }
        // Elle est dans le pâturage, assez près de cette barrière pour la passer sans qu'on la pousse.
        public bool PasseLaBarriere(Barriere b) => DansSonPaturage && Vector3.ProjectOnPlane(transform.position - b.Milieu, Vector3.up).magnitude < 8f;
        // Sortie, mais encore dans l'ouverture : elle dégage (sauf si elle est déjà au but, rien devant elle).
        public bool DansLaSortie(Barriere b) => !DansSonPaturage && Vector3.ProjectOnPlane(transform.position - b.Milieu, Vector3.up).magnitude < 3.5f
            && CheminTroupeau.Reste(transform.position) >= 2f;
        // Pour le journal : ce qu'elle fait.
        public string EtatChoisie { get; private set; } = "";
        Bovin traversee;

        public void Choisir()
        {
            if (Sauvage || volee || auPnj || !(Libre || activite == Activite.Menee)) return;
            // (la colonne a pu rester ouverte pendant que la remorque se remplissait, ou partait)
            if (ResisteAuLasso || TroupeauChoisi.RefusRemorque(this) != null) return;
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            meneurPnj = null;
            laissee = rabattue = vaAttendre = false;
            LibererPlaces();
            activite = Activite.Choisie;
            vitesseChoisie = 0f;
            rejointChoisie = VersLaRampe = false;
            lacetChoisie = transform.eulerAngles.y;
            CordeChoisie.Mettre(this);
            TroupeauChoisi.Choisie(this);
            PoussiereTroupeau.Lever(transform.position, 16, 1.4f, 1.3f);
        }

        // Elle reprend sa vie là où elle est.
        public void NePlusChoisir()
        {
            if (!Choisie) return;
            transform.rotation = Quaternion.Euler(0f, lacetChoisie, 0f);
            rabattue = true;
            FinirRabattage();
        }

        // Une image.
        void AvancerChoisie()
        {
            var betes = TroupeauChoisi.Betes;
            // (le calcul du groupe a pu la faire changer d'activité : elle entre dans le van, ou reprend sa vie)
            if (!Choisie) return;
            bool dedans = DansSonPaturage;
            Vector3 ici = transform.position;
            Vector3 direction = Vector3.zero;
            float voulue = 0f;
            bool surChemin = false;   // elle suit le chemin calculé : il évite déjà les obstacles
            Vector3 centre = dedans ? TroupeauChoisi.CentreDedans : TroupeauChoisi.CentreDehors;
            int nombre = dedans ? TroupeauChoisi.NombreDedans : TroupeauChoisi.NombreDehors;
            float serre = 2.8f + 2f * Mathf.Sqrt(Mathf.Max(1, nombre));   // le groupe tient dans ce rayon (m)
            var passage = TroupeauChoisi.Passage;
            var van = TroupeauChoisi.Van;
            // son chemin jusqu'au but (faux : pas encore calculé, ou bouché)
            bool chemin = TroupeauChoisi.ABut && CheminTroupeau.Pret(TroupeauChoisi.But) && !CheminTroupeau.Bouche(ici);
            float reste = CheminTroupeau.Reste(ici);

            if (van && van.EmbarqueChoisies && TroupeauChoisi.PeutMonter(this, van))
            {
                // elles montent une par une : la première va au pied de la rampe, les autres font la queue derrière
                int rang = TroupeauChoisi.Rang(this);
                float auBut = Vector3.ProjectOnPlane(van.PointDeFile - ici, Vector3.up).magnitude;
                attenteMontee = rang == 0 && auBut < 10f && vitesseChoisie < 0.4f && !van.QuelquunSurLaRampe ? attenteMontee + Time.deltaTime : 0f;
                EtatChoisie = $"file {rang}";
                if (auBut < 0.8f || (rang > 0 && reste < 0.9f + 3.8f * rang))
                {
                    if (rang == 0) TournerVers(van.PiedDeRampe - ici);
                }
                else if (chemin && CheminTroupeau.Direction(ici, out direction))
                {
                    voulue = Mathf.Min(2.2f, 0.6f + reste * 0.8f);
                    surChemin = true;
                }
                else Aller(van.PointDeFile, 1.8f, 0.8f, ref direction, ref voulue);
            }
            else if (passage && paturage && (PasseLaBarriere(passage) || (!dedans && Vector3.ProjectOnPlane(ici - passage.Milieu, Vector3.up).magnitude < Mathf.Min(7.5f, 4.5f + 1.5f * TroupeauChoisi.NombreDedans))))
            {
                // par la barrière, sans que le cavalier ait à pousser ; déjà passée, elle dégage juste la sortie : ensuite, c'est lui qui la conduit
                EtatChoisie = "passe la barrière";
                Vector3 dehors = passage.VersLExterieur(paturage.transform.position);
                Vector3 depuis = Vector3.ProjectOnPlane(ici - passage.Milieu, Vector3.up);
                float profondeur = Vector3.Dot(depuis, dehors), decalage = Mathf.Abs(Vector3.Dot(depuis, Vector3.Cross(Vector3.up, dehors)));
                if (chemin && reste < 2f) EtatChoisie = "arrivée, attend les autres";
                else if (chemin && CheminTroupeau.Direction(ici, out direction))
                {
                    voulue = Mathf.Max(2.2f, TroupeauChoisi.Vitesse);
                    surChemin = true;
                }
                else if (dedans) Aller(decalage > 1.2f && profondeur < -0.5f ? paturage.DevantLaBarriere(passage, 2.5f) : paturage.DerriereLaBarriere(passage, 3.5f), 2.2f, 0.4f, ref direction, ref voulue);
            }
            else if (TroupeauChoisi.Vitesse > 0.15f && dedans == TroupeauChoisi.CoteDedans)
            {
                // conduite : la direction du groupe ; loin de lui, elle s'en rapproche ; à la traîne, elle presse le pas
                Vector3 versCentre = Vector3.ProjectOnPlane(centre - ici, Vector3.up);
                float d = versCentre.magnitude;
                direction = TroupeauChoisi.Direction;
                float avance = 0f;
                EtatChoisie = chemin ? "suit son chemin" : "s'éloigne du cheval";
                if (!dedans || TroupeauChoisi.APied)
                {
                    // DEHORS, C'EST LE CHEVAL QUI LES MÈNE : elles vont où il les pousse ; tout près de la rampe, et poussées à peu près vers elle, un
                    // petit coup de pouce pour ne pas la manquer
                    EtatChoisie = "conduite";
                    if (chemin && van && CheminTroupeau.Direction(ici, out var versRampe))
                    {
                        float pres = 1f - Mathf.InverseLerp(3f, reglages.distanceAideRampe, EcartDuCorps(van.PiedDeRampe));
                        float force = reglages.aideRampe * pres * (1f - Mathf.InverseLerp(40f, 75f, Vector3.Angle(direction, versRampe)));
                        direction = Vector3.Slerp(direction, versRampe, force);
                    }
                }
                else if (chemin)
                {
                    // son chemin à elle vers la barrière ; le cheval ne l'incline que s'il pousse à peu près par là
                    if (reste >= 2f && CheminTroupeau.Direction(ici, out var sonChemin))
                    {
                        float angle = Vector3.Angle(direction, sonChemin);
                        direction = Vector3.Slerp(sonChemin, direction, (1f - reglages.aideTroupeau) * (1f - Mathf.InverseLerp(30f, 70f, angle)));
                        surChemin = true;
                        avance = TroupeauChoisi.ResteMoyen - reste;
                    }
                    else direction = Vector3.zero;
                }
                // côte à côte, pas collées
                if (!surChemin && direction != Vector3.zero) direction += EloigneDesAutres(reglages.confortBetes) * 0.7f;
                if (!surChemin && direction != Vector3.zero && d > serre) direction += versCentre / d * Mathf.Min(1.5f, (d - serre) * 0.35f);
                // devant les autres, elle les attend un peu ; derrière, elle presse le pas
                float retard = surChemin ? -avance : Vector3.Dot(versCentre, TroupeauChoisi.Direction);
                voulue = direction == Vector3.zero ? 0f : TroupeauChoisi.Vitesse * (1f + Mathf.Clamp(retard * 0.1f, -0.35f, 0.45f));
            }
            else if (SEcarteEnAttendant(out direction))
            {
                // arrêtée trop près d'une autre : quelques pas pour avoir sa place
                EtatChoisie = "attend, prend sa place";
                voulue = 0.8f;
            }
            else if (nombre > 1)
            {
                EtatChoisie = "attend";
                // personne ne les pousse : celles qui sont loin rejoignent les autres, au pas
                float d = Vector3.ProjectOnPlane(centre - ici, Vector3.up).magnitude;
                if (d > serre + 2.5f) rejointChoisie = true;
                else if (d < serre + 0.5f) rejointChoisie = false;
                if (rejointChoisie) Aller(centre, 1.6f, 0.5f, ref direction, ref voulue);
            }
            else EtatChoisie = "attend";

            if (voulue > 0f)
            {
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.0001f) direction = surChemin ? direction.normalized : Contourner(direction.normalized);
                // poussée à pied dans un coin, plus rien de libre devant elle : elle en ressort par le bon chemin (il ne pourrait pas passer derrière elle)
                if (TroupeauChoisi.APied && !surChemin && chemin)
                {
                    if (Time.time >= acculeeJusqua && DistanceLibre(transform.TransformPoint(corps.center), direction, corps.radius * 0.9f * transform.lossyScale.x) < 0.8f)
                        acculeeJusqua = Time.time + 1.5f;
                    if (Time.time < acculeeJusqua && CheminTroupeau.Direction(ici, out var sortie))
                    {
                        direction = sortie;
                        EtatChoisie = "acculée, se dégage";
                    }
                }
                TournerVers(direction);
                // derrière une autre, elle la suit sans la pousser (BovinEspace)
                float libre = VoieLibre();
                if (libre < 1f) voulue *= libre;
                if (libre <= 0.05f) { voulue = 0f; EtatChoisie += ", derrière une autre"; }
            }

            Vector3 regard = Quaternion.Euler(0f, lacetChoisie, 0f) * Vector3.forward;
            // en plein virage, elle ralentit (elle ne part jamais de côté)
            float droit = voulue > 0f && direction.sqrMagnitude > 0.0001f ? Mathf.Clamp(Vector3.Dot(regard, direction.normalized), 0.25f, 1f) : 1f;
            float cible = voulue * droit;
            vitesseChoisie = Mathf.MoveTowards(vitesseChoisie, cible, (cible > vitesseChoisie ? 3.5f : 3f) * Time.deltaTime);
            Vector3 avant = transform.position;
            corps.Move(regard * (vitesseChoisie * Time.deltaTime) + Vector3.down * (5f * Time.deltaTime));
            float fait = Vector3.ProjectOnPlane(transform.position - avant, Vector3.up).magnitude;
            Marcher(fait);
            SeDegager(fait, voulue);
        }

        // Commence quand une autre est presque collée, finit quand elle a vraiment sa place (pas d'hésitation entre les deux).
        bool SEcarteEnAttendant(out Vector3 direction)
        {
            direction = EloigneDesAutres(reglages.confortBetes);
            float serree = direction.magnitude;
            prendSaPlace = prendSaPlace ? serree > 0.15f : serree > 0.6f;
            if (prendSaPlace) direction /= serree;
            else direction = Vector3.zero;
            return prendSaPlace;
        }

        // Au pied de la rampe, prête à monter. Son tour depuis 6 s sans y arriver (la rampe collée à un obstacle) : elle monte quand même.
        public bool PreteAMonter(Remorque van)
        {
            if (!Choisie || TroupeauChoisi.Rang(this) != 0) return false;
            if (Vector3.ProjectOnPlane(van.PointDeFile - transform.position, Vector3.up).magnitude < 1.2f) return true;
            if (attenteMontee < 6f) return false;
            TroupeauChoisi.Noter($"DERNIER RECOURS : {Nom} n'arrive pas au pied de la rampe en 6 s, elle monte quand même");
            attenteMontee = 0f;
            return true;
        }

        // Le dernier recours : elle veut avancer et ne bouge pas depuis 2,5 s : pendant 1,5 s, elle et la plus proche ne se gênent plus. Noté
        // au journal.
        void SeDegager(float fait, float voulue)
        {
            if (traversee && Time.time > degageJusqua)
            {
                if (corps.enabled && traversee.corps && traversee.corps.enabled) Physics.IgnoreCollision(corps, traversee.corps, false);
                traversee = null;
            }
            bool coincee = voulue > 0.5f && fait < 0.2f * Time.deltaTime;
            tempsCoincee = coincee ? tempsCoincee + Time.deltaTime : 0f;
            if (tempsCoincee < 2.5f || Time.time <= degageJusqua) return;
            tempsCoincee = 0f;
            degageJusqua = Time.time + 1.5f;
            float mieux = 3f;
            foreach (var b in toutes)
            {
                if (!b || b == this || !b.corps || !b.corps.enabled) continue;
                float d = Vector3.Distance(b.transform.position, transform.position);
                if (d < mieux) { mieux = d; traversee = b; }
            }
            if (traversee) Physics.IgnoreCollision(corps, traversee.corps, true);
            TroupeauChoisi.Noter($"COINCÉE : {Nom} en {transform.position:0.0}, reste {CheminTroupeau.Reste(transform.position):0} m, contre {(traversee ? traversee.Nom : "un obstacle")}");
        }

        void Aller(Vector3 but, float vitesse, float tolerance, ref Vector3 direction, ref float voulue)
        {
            Vector3 vers = Vector3.ProjectOnPlane(but - transform.position, Vector3.up);
            float d = vers.magnitude;
            if (d < tolerance) return;
            direction = vers / d;
            voulue = Mathf.Min(vitesse, 0.5f + d * 1.5f);
        }

        void TournerVers(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            NoterCap(direction);
            float voulu = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            // d'autant plus vite que l'écart est grand : elle arrondit, sans trembler
            float ecart = Mathf.Abs(Mathf.DeltaAngle(lacetChoisie, voulu));
            lacetChoisie = Mathf.MoveTowardsAngle(lacetChoisie, voulu, Mathf.Clamp(ecart * 4f, 10f, 170f) * Time.deltaTime);
        }

        // Une clôture ou un bac devant : la plus petite déviation qui passe, du même côté que la dernière fois (pas de zigzag).
        Vector3 Contourner(Vector3 voulue)
        {
            const float Assez = 2.2f;
            Vector3 origine = transform.TransformPoint(corps.center);
            float rayon = corps.radius * 0.9f * transform.lossyScale.x;
            float mieux = DistanceLibre(origine, voulue, rayon);
            if (mieux >= Assez) return voulue;
            Vector3 meilleure = voulue;
            for (int k = 1; k <= 5; k++)
                for (int s = 0; s < 2; s++)
                {
                    float cote = s == 0 ? coteEvite : -coteEvite;
                    Vector3 d = Quaternion.Euler(0f, cote * k * 22f, 0f) * voulue;
                    float libre = DistanceLibre(origine, d, rayon);
                    if (libre >= Assez) { coteEvite = cote; return d; }
                    if (libre > mieux + 0.1f) { mieux = libre; meilleure = d; }
                }
            return meilleure;
        }

        // Son corps se balance à chaque pas, et ses sabots sonnent sur la terre.
        void Marcher(float fait)
        {
            const float Pas = 1.15f;
            phaseChoisie += fait / Pas * Mathf.PI;
            float elan = Mathf.Clamp01(vitesseChoisie / 2.5f) * reglages.balancementTroupeau;
            if (CorpsVivant) elan = 0f;   // (son vrai corps se balance déjà, ses sabots restent au sol)
            transform.rotation = Quaternion.Euler(Mathf.Sin(phaseChoisie * 2f) * elan * 0.5f, lacetChoisie, Mathf.Sin(phaseChoisie) * elan);
            pasChoisie += fait;
            if (pasChoisie < Pas) return;
            pasChoisie = 0f;
            // sous ses pattes avant et arrière, un pas sur deux ; au trot, bien plus qu'au pas
            piedArriere = !piedArriere;
            float bout = piedArriere ? -0.7f * BoutArriereMetres : 0.5f * BoutAvantMetres;
            PoussiereTroupeau.Lever(transform.position + transform.forward * bout, Mathf.RoundToInt(Mathf.Lerp(2f, 7f, Mathf.InverseLerp(1f, 4.5f, vitesseChoisie))), 0.35f,
                Mathf.Lerp(0.8f, 1.6f, Mathf.InverseLerp(1f, 4.5f, vitesseChoisie)));
            CordeChoisie.SonDePas(this, reglages.volumeSabotsTroupeau * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(vitesseChoisie / 4f)));
        }
    }
}

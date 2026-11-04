using UnityEngine;

namespace Ranch
{
    // Le mini-jeu « ACCEPTER LA SELLE » (une manche de SeanceSelle, compétence Obéissance ; Benjamin, 2026-10-30) : la caméra se cadre sur le flanc du cheval,
    // à la souris on pose, DANS L'ORDRE, la COUVERTURE sur le dos, puis la SELLE dessus, puis on attrape la SANGLE qui pend sous le ventre et on la boucle sur
    // le flanc. Même base que le licol et la longe (MiniJeuMousqueton : on clique, on tient, on lâche sur le cerne jaune). Seule la pièce suivante a son cerne.
    // Le cheval BOUGE (plus souvent sans Obéissance) : il se décale, donne des coups de dos (une pièce glisse). La sangle s'accroche, c'est tout (les crans
    // retirés le 2026-10-30). Plus de « ne pas bouger » (retiré le 2026-10-30, Benjamin) : rien ne fait tout tomber ; ce mini-jeu est la préparation, la suite (le faire marcher
    // sellé, il se débat) est dans SeanceSelle. Les pièces sont prêtées par le mini-jeu (pas besoin d'avoir une selle) : sellé, elles restent sur son dos
    // jusqu'à la fin de la manche (RangerPieces).
    // Aucun texte à l'écran. [E] abandonne.
    public class MiniJeuSelle : MiniJeuMousqueton
    {
        const int Couverture = 0, LaSelle = 1, Sangle = 2;

        SeanceSelle.Reglages r;
        float sens = 1f, difficulte = 1f;
        Transform couverture, selle;
        LineRenderer sangle;

        // 0 à 1 : les pièces posées et la sangle serrée.
        public float Avancement { get; private set; }

        // `difficulte` : le facteur de la manche (SeanceSelle) : ses mouvements en sont multipliés.
        public void Lancer(Cheval c, Mains m, SeanceSelle.Reglages reglages, float difficulte = 1f)
        {
            if (actif || !c || m.Occupe) return;
            r = reglages;
            this.difficulte = Mathf.Max(0.1f, difficulte);
            if (!PrendreLeCheval(c, r)) { Debug.LogWarning("Ranch : le cheval n'a pas d'os « head » : mini-jeu de la selle annulé.", this); return; }
            // Du côté où se tient le joueur.
            sens = Vector3.Dot(m.Joueur.transform.position - c.transform.position, c.transform.right) >= 0f ? 1f : -1f;
            Avancement = 0f;
            prochainDecalage = prochainCoupDeDos = -1f;
            finDecalage = -1f;
            debutCoupDeDos = -10f;
            base.Interagir(m);
        }

        public void Abandonner() => Quitter();

        // ───── Ce que la base demande ─────

        protected override int NombreBouts => 3;
        protected override Transform Centre => cheval ? cheval.Dos : null;
        Vector3 Droite => cheval.transform.right * sens;
        Vector3 Place => cheval.PlaceSelle;

        public override Vector3 Anneau(int i) => i switch
        {
            Couverture => Place - Vector3.up * 0.03f + Droite * 0.02f,
            LaSelle => Place + Droite * 0.02f,
            // La boucle : sur le flanc du côté du joueur, juste hors de la peau (la vraie coupe du tronc, ProfilDuTronc).
            _ => SurLeTronc(10f, 0.05f),
        };

        // Les pièces attendent de part et d'autre, plus bas que le dos (devant la croupe et devant l'épaule) : le dos et sa place restent visibles (au premier
        // essai, à 0,8 m du cheval et à hauteur du dos, elles cachaient tout) ; la sangle pend sous le ventre.
        protected override Vector3 PositionPendante(int i) => i switch
        {
            Couverture => Place + Droite * 0.55f - Vector3.up * 0.8f - cheval.transform.forward * 0.6f,
            LaSelle => Place + Droite * 0.55f - Vector3.up * 0.8f + cheval.transform.forward * 0.6f,
            // La sangle pend de ton côté, sous le ventre mais en dehors (Benjamin, 2026-10-30 : « on ne voit pas la sangle » : à 0,15 m du milieu, le ventre la
            // cachait à la caméra).
            _ => SurLeTronc(300f, 0.2f),
        };

        protected override Vector3 HautDuCadrage => Place + Vector3.up * 0.2f;
        protected override bool PeutSaisir(int i) => i == Couverture || Branche(i - 1);
        protected override bool AvecMousqueton(int i) => i == Sangle;

        // La caméra : de côté, du côté du joueur, un peu au-dessus du dos ; elle vise la pièce à poser.
        protected override Vector3 PositionCadrage => cheval ? transform.InverseTransformPoint(Place + Droite * r.distanceCamera + Vector3.up * 0.15f) : base.PositionCadrage;
        protected override Vector3 PointVise
        {
            get
            {
                if (!cheval) return base.PointVise;
                int prochaine = !Branche(Couverture) ? Couverture : !Branche(LaSelle) ? LaSelle : Sangle;
                return transform.InverseTransformPoint(Vector3.Lerp(Place, Anneau(prochaine), 0.5f) - Vector3.up * 0.1f);
            }
        }

        // ───── La coupe du tronc, là où passe la sangle ─────
        // Relevée une fois sur la vraie peau (PeauAnimee, le maillage « Corps ») : les sommets dans une tranche de ±8 cm autour de la place de la selle, vus en
        // travers (repère du cheval : x à sa droite, y en haut), autour du milieu de la tranche ; pour chaque angle (tous les 5°), le plus loin. Avant
        // (2026-10-30), un cercle de 0,33 m deviné : trop petit, la sangle et sa boucle passaient DANS le cheval. Sans peau : ce cercle.
        const float RayonTronc = 0.33f;
        const int Secteurs = 72;
        float[] rayons;
        Vector3 centreLocal;

        void ProfilDuTronc()
        {
            Vector3 place = cheval.transform.InverseTransformPoint(Place);
            centreLocal = new Vector3(0f, place.y - RayonTronc, place.z);
            rayons = new float[Secteurs];
            for (int k = 0; k < Secteurs; k++) rayons[k] = RayonTronc;
            SkinnedMeshRenderer peau = null;
            foreach (var rendu in cheval.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (rendu.name == "Corps" && rendu.sharedMesh) { peau = rendu; break; }
            if (!peau) return;
            var sommets = new System.Collections.Generic.List<Vector3>();
            var normales = new System.Collections.Generic.List<Vector3>();
            PeauAnimee.Sommets(peau, sommets, normales);
            var tranche = new System.Collections.Generic.List<Vector3>();
            float bas = float.MaxValue, haut = float.MinValue;
            foreach (var s in sommets)
            {
                Vector3 l = cheval.transform.InverseTransformPoint(s);
                if (Mathf.Abs(l.z - place.z) > 0.08f || l.y > place.y + 0.1f) continue;
                tranche.Add(l);
                bas = Mathf.Min(bas, l.y);
                haut = Mathf.Max(haut, l.y);
            }
            if (tranche.Count < 12) return;
            centreLocal = new Vector3(0f, (bas + haut) / 2f, place.z);
            var vu = new bool[Secteurs];
            for (int k = 0; k < Secteurs; k++) rayons[k] = 0f;
            foreach (var l in tranche)
            {
                var d = new Vector2(l.x, l.y - centreLocal.y);
                int k = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 360f) / (360f / Secteurs)) % Secteurs;
                rayons[k] = Mathf.Max(rayons[k], d.magnitude);
                vu[k] = true;
            }
            // Les secteurs sans sommet prennent le plus proche qui en a.
            var plein = (float[])rayons.Clone();
            for (int k = 0; k < Secteurs; k++)
            {
                if (vu[k]) continue;
                for (int e = 1; e < Secteurs / 2; e++)
                {
                    if (vu[(k + e) % Secteurs]) { plein[k] = rayons[(k + e) % Secteurs]; break; }
                    if (vu[(k - e + Secteurs) % Secteurs]) { plein[k] = rayons[(k - e + Secteurs) % Secteurs]; break; }
                }
            }
            rayons = plein;
        }

        // Le rayon du tronc à cet angle (degrés, repère du cheval : 0 à sa droite, 90 en haut), entre deux secteurs en ligne droite.
        float RayonA(float angle)
        {
            if (rayons == null) return RayonTronc;
            float s = Mathf.Repeat(angle, 360f) / (360f / Secteurs);
            int a = Mathf.FloorToInt(s) % Secteurs, b = (a + 1) % Secteurs;
            return Mathf.Lerp(rayons[a], rayons[b], s - Mathf.Floor(s));
        }

        // Un point juste hors de la peau, à cet angle compté du côté du JOUEUR (0 : son flanc, 90 : le dos, 180 : l'autre flanc, 270 : sous le ventre).
        Vector3 SurLeTronc(float angleCoteJoueur, float marge)
        {
            float angle = sens > 0f ? angleCoteJoueur : 180f - angleCoteJoueur;
            float a = angle * Mathf.Deg2Rad, r = RayonA(angle) + marge;
            return cheval.transform.TransformPoint(centreLocal + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
        }

        // L'angle (compté du côté du joueur) d'un point, autour du milieu du tronc.
        float AngleCoteJoueur(Vector3 point)
        {
            Vector3 l = cheval.transform.InverseTransformPoint(point) - centreLocal;
            float angle = Mathf.Atan2(l.y, l.x) * Mathf.Rad2Deg;
            return sens > 0f ? angle : 180f - angle;
        }

        // Rien de tenu n'entre dans le corps : près de la tranche de la sangle, repoussé hors de la coupe du tronc (+2 cm).
        protected override Vector3 Garder(Vector3 point)
        {
            if (!cheval) return point;
            Vector3 l = cheval.transform.InverseTransformPoint(point) - centreLocal;
            if (Mathf.Abs(l.z) > 0.7f) return point;
            var travers = new Vector2(l.x, l.y);
            float angle = Mathf.Atan2(travers.y, travers.x) * Mathf.Rad2Deg, r = RayonA(angle) + 0.02f;
            if (travers.magnitude >= r) return point;
            travers = travers.sqrMagnitude > 1e-6f ? travers.normalized * r : new Vector2(sens * r, 0f);
            return cheval.transform.TransformPoint(centreLocal + new Vector3(travers.x, travers.y, l.z));
        }

        protected override void Preparer()
        {
            ProfilDuTronc();
            couverture = Piece("Couverture", new Vector3(0.62f, 0.03f, 0.75f), new Color(0.22f, 0.32f, 0.55f));
            // La selle : une copie du prefab de la selle (sans ses scripts de jeu : juste ce qui se voit) ; sinon un pavé brun.
            var modele = mains.Inventaire.Nouveau(TypeObjet.Selle) as Selle;
            if (modele)
            {
                var copie = Instantiate(modele.gameObject);
                Destroy(modele.gameObject);
                foreach (var comp in copie.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(comp);
                foreach (var col in copie.GetComponentsInChildren<Collider>(true)) Destroy(col);
                copie.name = "Selle (mini-jeu)";
                copie.SetActive(true);
                selle = copie.transform;
            }
            else selle = Piece("Selle", new Vector3(0.45f, 0.18f, 0.6f), new Color(0.4f, 0.24f, 0.12f));
            var o = new GameObject("Sangle");
            o.transform.SetParent(transform, false);
            sangle = o.AddComponent<LineRenderer>();
            sangle.useWorldSpace = true;
            sangle.positionCount = 3;
            sangle.widthMultiplier = r.largeurSangle;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            // Un cuir clair : elle se détache de la robe du cheval.
            if (lit) sangle.material = new Material(lit) { color = new Color(0.78f, 0.62f, 0.38f) };
        }

        Transform Piece(string nom, Vector3 taille, Color couleur)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = nom + " (mini-jeu)";
            Destroy(o.GetComponent<Collider>());
            o.transform.localScale = taille;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit) o.GetComponent<Renderer>().material = new Material(lit) { color = couleur };
            return o.transform;
        }

        // Les pièces suivent leur bout : posées, dans le sens du dos ; tenues ou en attente, un peu penchées vers le joueur.
        protected override void DessinerBout(int i)
        {
            Quaternion dos = cheval.Dos.rotation;
            Quaternion penchee = Quaternion.AngleAxis(-25f * sens, cheval.transform.forward) * cheval.transform.rotation;
            if (i == Couverture && couverture)
                couverture.SetPositionAndRotation(Bout(i), Branche(i) ? cheval.transform.rotation : penchee);
            else if (i == LaSelle && selle)
                selle.SetPositionAndRotation(Bout(i), Branche(i) ? dos : penchee);
            else if (i == Sangle && sangle)
            {
                // Elle part du bord de la selle de l'autre côté et ÉPOUSE LE VENTRE (un cercle juste hors du tronc, dans le plan en travers du cheval) jusqu'en
                // face de la boucle, puis va droit au bout tenu (ou posé) ; seulement une fois la selle posée. Avant (Benjamin, 2026-10-30 : « quand je veux
                // l'attacher elle traverse le cheval »), elle allait en ligne droite du dessous du ventre au bout : remontée sur le flanc, elle coupait le tronc.
                sangle.enabled = Branche(LaSelle);
                if (!sangle.enabled) return;
                float fin = AngleCoteJoueur(Bout(i));
                if (fin > 100f) fin -= 360f;
                // De l'autre côté (165°), par-dessous (270°), jusqu'en face du bout (son angle, ramené entre 270° et 450°), à 2,5 cm de la peau.
                const float Depart = 165f;
                float arrivee = fin + 360f;
                if (arrivee < 270f) arrivee = 270f;
                int n = 24;
                sangle.positionCount = n + 1;
                for (int k = 0; k < n; k++) sangle.SetPosition(k, SurLeTronc(Mathf.Lerp(Depart, arrivee, k / (n - 1f)), 0.025f));
                sangle.SetPosition(n, Bout(i));
            }
        }

        // ───── Il bouge : il se décale, donne un coup de dos ─────
        // Benjamin, 2026-10-30 : « c'est trop facile, il faudrait plus de mouvement du cheval et plus d'actions » : il se décale (les places bougent avec lui), un
        // coup de dos fait glisser la dernière pièce posée (sangle pas encore bouclée). Plus souvent sans Obéissance (`AgitationsParMinute` : le rythme de ses
        // mouvements). Puis : plus de « ne pas bouger » (rien ne fait tout tomber), et plus de crans de sangle (« le joueur doit juste l'accrocher ») ; la
        // difficulté d'après, c'est le débat quand on le fait marcher sellé (SeanceSelle).

        float prochainDecalage = -1f, finDecalage = -1f, vitesseDecalage, prochainCoupDeDos = -1f, debutCoupDeDos = -10f;
        Vector3 sensDecalage;

        public int Decalages { get; private set; }
        public int CoupsDeDos { get; private set; }
        public bool SeDecale => Time.time < finDecalage;

        // Le prochain moment, à `parMinute` fois par minute (± 15 %) ; « jamais » si zéro. Le premier (au début d'une manche) : plus tôt, entre 20 et 60 % de
        // l'intervalle (une manche dure 10 à 20 s : sinon il ne se passait rien, mesuré au banc).
        static float Prochain(float parMinute, bool premier = false) => parMinute <= 0f ? float.MaxValue
            : Time.time + 60f / parMinute * (premier ? Random.Range(0.2f, 0.6f) : Random.Range(0.85f, 1.15f));

        protected override void Suivre()
        {
            if (!cheval) return;
            float dt = Time.deltaTime;
            float parMinute = r.AgitationsParMinute(cheval.Education.Niveau(CompetenceDeBase.Obeissance)) * difficulte;
            int posees = (Branche(Couverture) ? 1 : 0) + (Branche(LaSelle) ? 1 : 0) + (Branche(Sangle) ? 1 : 0);
            Avancement = posees / 3f;

            // Il se décale : quelques pas en avant, en arrière, ou à l'opposé du joueur (jamais sur lui).
            if (prochainDecalage < 0f) prochainDecalage = Prochain(parMinute * r.decalagesParAgitation, true);
            if (!SeDecale && Time.time >= prochainDecalage)
            {
                int choix = Random.Range(0, 3);
                sensDecalage = choix == 0 ? cheval.transform.forward : choix == 1 ? -cheval.transform.forward : -Droite;
                float distance = Random.Range(r.distanceDecalage.x, r.distanceDecalage.y);
                vitesseDecalage = distance / Mathf.Max(0.1f, r.dureeDecalage);
                finDecalage = Time.time + r.dureeDecalage;
                prochainDecalage = Prochain(parMinute * r.decalagesParAgitation);
                Decalages++;
            }
            if (SeDecale)
            {
                var corps = cheval.GetComponent<CharacterController>();
                Vector3 pas = sensDecalage * vitesseDecalage * dt;
                if (corps && corps.enabled) corps.Move(pas);
                else cheval.transform.position += pas;
            }

            // Le coup de dos : l'arrière monte (Cheval.Ruade, la bascule du modèle), il râle ; sangle pas bouclée, la dernière pièce posée glisse et retombe.
            if (prochainCoupDeDos < 0f) prochainCoupDeDos = Prochain(parMinute * r.coupsDeDosParAgitation, true);
            if (Time.time >= prochainCoupDeDos)
            {
                debutCoupDeDos = Time.time;
                prochainCoupDeDos = Prochain(parMinute * r.coupsDeDosParAgitation);
                CoupsDeDos++;
                cheval.Raler(false, 2f);
                if (!Branche(Sangle))
                {
                    if (Branche(LaSelle)) Decrocher(LaSelle);
                    else if (Branche(Couverture)) Decrocher(Couverture);
                }
            }
            float tCoup = (Time.time - debutCoupDeDos) / 0.6f;
            cheval.Ruade = tCoup >= 0f && tCoup <= 1f ? Mathf.Sin(tCoup * Mathf.PI) * r.forceCoupDeDos : 0f;
            cheval.Agite = tCoup >= 0f && tCoup <= 1.5f;

            // Pas d'objectif par pièce (Benjamin, 2026-10-30 : « des objectifs, pas des actions ») : le cerne jaune montre la pièce suivante ; l'objectif est celui
            // de la séance (« Le seller, puis le maîtriser »).
        }

        protected override void Finir(bool fini)
        {
            if (cheval)
            {
                cheval.Agite = false;
                cheval.Ruade = 0f;
            }
            if (fini) Avancement = 1f;
            if (sangle) Destroy(sangle.gameObject);
            // Sellé : la couverture et la selle restent sur son dos pour la suite de la manche (le faire marcher, il se débat) ; RangerPieces les enlève.
            if (fini && cheval)
            {
                if (couverture) couverture.SetParent(cheval.Dos, true);
                if (selle) selle.SetParent(cheval.Dos, true);
            }
            else RangerPieces();
        }

        // La manche est finie : les pièces prêtées s'en vont.
        public void RangerPieces()
        {
            if (couverture) Destroy(couverture.gameObject);
            if (selle) Destroy(selle.gameObject);
            if (sangle) Destroy(sangle.gameObject);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Laver un cheval au tuyau d'arrosage (voir PosteLavage, TuyauArrosage) : le joueur, tuyau en main, vise un cheval dans son box et [E] : la
    // caméra se met de profil face à la première partie sale du cheval (voir Salissure : une patte, ou le corps). Le clic gauche MAINTENU
    // ouvre le jet ; la souris promène le point visé sur la partie, et le pistolet, tenu près de la caméra (en bas à droite), le vise. Il faut
    // arroser toute la partie (elle est découpée en cases ; chacune demande un moment de jet), et sa saleté s'efface à mesure. Une fois la
    // partie propre, la caméra tourne autour du cheval vers la partie sale suivante, et ainsi de suite. Plus rien de sale : le mini-jeu se
    // termine ; [E] le quitte avant.
    // Avec la brosse (Brosse, « Brosser » dans la roue d'actions du cheval) c'est le même mini-jeu, mais ce n'est PAS du lavage : la brosse se promène à la place du pistolet, pas d'eau, et
    // elle démêle le pelage (Pelage : touffes emmêlées, rien à voir avec la saleté), partie par partie : l'encolure, le dos (vu d'en haut), le flanc, la croupe. Un cheval sale ne se brosse
    // pas (il faut le laver d'abord). Le cheval peut être n'importe où (le rond de débourrage), pas seulement dans son box.
    // L'eau se voit comme un fluide : un jet continu de gouttes étirées qui retombe en arc, des éclaboussures qui giclent du flanc, des filets
    // qui ruissellent vers le bas, et le poil qui s'assombrit et luit là où il est mouillé (Salissure.Mouiller).
    // Repère (celui de MiniJeu) : posé sur le flanc du cheval, +X vers lui, +Z dans le sens de son corps (ou à l'envers de l'autre côté) ; il
    // le suit à chaque image, et tourne autour de lui pour changer de côté.
    public class LavageCheval : MiniJeu
    {
        [Header("Lavage")]
        [Tooltip("Le pistolet qu'on voit pendant le mini-jeu (l'objet en main est caché) ; son +Z est la direction du jet.")]
        [SerializeField] Transform pistolet;
        [Tooltip("Sensibilité de la souris pendant le lavage, en plus des réglages généraux (1 : la même ; plus petit : le pistolet bouge moins vite).")]
        [SerializeField, Range(0.1f, 2f)] float sensibiliteSouris = 0.4f;
        [Tooltip("Matériau des gouttes de l'eau (particules URP).")]
        [SerializeField] Material materielJet;
        [Tooltip("De combien la brosse est agrandie pendant le mini-jeu (on la voit de loin).")]
        [SerializeField, Min(1f)] float echelleBrosse = 1.6f;
        [Tooltip("Distance (m) du pistolet à la caméra : plus petite, il est plus près du joueur.")]
        [SerializeField, Min(0.2f)] float distanceCamera = 0.55f;
        [Tooltip("Où le pistolet se tient par rapport au point visé : en dessous (m) et vers la droite de l'écran (m).")]
        [SerializeField] Vector2 decalagePistolet = new Vector2(0.15f, 0.14f);
        [Tooltip("Distance (m) de l'axe du cheval à son flanc.")]
        [SerializeField, Min(0.1f)] float demiLargeurCorps = 0.33f;
        [Tooltip("Rayon (m) du jet sur le cheval : il arrose les cases qui sont à cette distance du point visé.")]
        [SerializeField, Min(0.02f)] float rayonJet = 0.16f;
        [Tooltip("Côté (m) d'une case de la partie à laver.")]
        [SerializeField, Min(0.08f)] float tailleCase = 0.22f;
        [Tooltip("Secondes de jet pour nettoyer une case (une partie en a une dizaine à une vingtaine).")]
        [SerializeField, Min(0.05f)] float secondesParCase = 0.6f;
        [Tooltip("Mouillé gagné par seconde de jet (1 : le poil de la partie est trempé).")]
        [SerializeField, Min(0f)] float mouilleParSeconde = 0.7f;
        [Tooltip("Degrés par seconde dont la caméra tourne autour du cheval pour aller à la partie suivante.")]
        [SerializeField, Min(10f)] float vitesseOrbite = 130f;
        [Tooltip("Secondes de pause quand une partie est propre, avant de passer à la suivante.")]
        [SerializeField, Min(0f)] float pauseEntreParties = 0.8f;

        [Tooltip("Rayon (m) du tube que la caméra garde dégagé jusqu'à la partie lavée : ce qui s'y trouve (le bac, une cloison, un autre cheval) est caché.")]
        [SerializeField, Min(0.05f)] float rayonDegagement = 0.3f;

        enum Etat { Orbite, Nettoyage, Pause }

        Cheval cheval;
        Salissure salissure;
        BoxCheval box;
        TuyauArrosage tuyau;
        // Le brossage : la brosse qui remplace le pistolet (null : on lave au tuyau).
        Brosse brosse;
        Pelage pelage;
        Vector3 echelleBrosseInitiale;
        string Geste => brosse ? "brosser" : "arroser";
        // L'eau : le jet qui sort du pistolet, les éclaboussures et la brume à l'impact, les filets qui coulent le long du flanc.
        ParticleSystem jet, eclaboussures, brume, filets;
        // Vitesse des gouttes du jet (m/s) : sa durée de vie en découle, pour qu'il s'arrête sur le cheval.
        const float VitesseJet = 8f;

        // Les parties sales à laver (zones de Salissure : 0 à 3 les pattes, 4 le corps), la plus sale d'abord ; celle en cours.
        int[] parties = new int[0];
        int courante;
        Etat etat = Etat.Orbite;
        // Le tour de la caméra autour du cheval : 0 = côté gauche, 180 = côté droit ; son but.
        float angle, angleCible;
        float debutPause;
        // La partie en cours : le point qu'elle regarde (repère du cheval), son cadrage, sa zone, ses cases.
        Vector3 focusCheval;
        Vector3 cadrage;                    // x : recul de la caméra, y : sa hauteur, z : la hauteur visée
        Vector2 centreZone, demiZone;       // (Z, Y) du repère à l'arrivée ; demi-longueur et demi-hauteur
        float[,] cases;
        float quantiteDepart;
        // Vu d'en haut (le dos, au brossage) : le repère est à plat sur le dessus du cheval, la caméra regarde droit vers le bas.
        bool dessus;
        // Ce qui est caché parce qu'il se trouve entre la caméra et la partie lavée (rétabli dès qu'il n'y est plus, et à la fin).
        readonly HashSet<Renderer> caches = new HashSet<Renderer>();
        readonly HashSet<Renderer> enTravers = new HashSet<Renderer>();
        readonly RaycastHit[] impactsCamera = new RaycastHit[24];
        readonly Collider[] procheCamera = new Collider[24];
        // Où l'eau frappe, par rapport au flanc (X du repère) : devant la patte (en retrait), ou devant la boue du corps.
        float profondeurEau;

        public bool PistoletEnJeu => actif && pistolet && pistolet.gameObject.activeSelf;
        public Vector3 PositionPistolet => pistolet ? pistolet.position : transform.position;

        protected override float FacteurSouris => sensibiliteSouris;
        protected override bool DeplacementHorizontal => true;
        protected override bool InclinaisonActive => false;

        // La caméra regarde la partie en cours (elle la suit pendant le tour).
        protected override Vector3 PositionCadrage
        {
            get
            {
                if (!cheval) return base.PositionCadrage;
                Vector3 local = Repere.InverseTransformPoint(cheval.transform.TransformPoint(focusCheval));
                return new Vector3(-cadrage.x, cadrage.y, local.z);
            }
        }

        protected override Vector3 PointVise
        {
            get
            {
                if (!cheval) return base.PointVise;
                Vector3 local = Repere.InverseTransformPoint(cheval.transform.TransformPoint(focusCheval));
                return new Vector3(0f, cadrage.z, local.z);
            }
        }

        // Vu de dessus, « le haut » de l'écran est la droite du cheval (sa tête est à gauche de l'écran) ; sinon, le haut du monde.
        protected override Vector3 HautCamera => dessus && cheval ? Repere.up : Vector3.up;

        void Awake()
        {
            if (pistolet)
            {
                pistolet.gameObject.SetActive(false);
                CreerEau();
            }
        }

        // ───── L'eau ─────

        // Une goutte douce (un disque dont le bord s'estompe) : les gouttes et la brume n'ont pas de bords carrés.
        static Texture2D goutteDouce;

        static Texture2D GoutteDouce()
        {
            if (goutteDouce) return goutteDouce;
            const int T = 64;
            goutteDouce = new Texture2D(T, T, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "GoutteDouce" };
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float r = Mathf.Sqrt((x - T / 2f + 0.5f) * (x - T / 2f + 0.5f) + (y - T / 2f + 0.5f) * (y - T / 2f + 0.5f)) / (T / 2f);
                    float alpha = Mathf.Clamp01(1f - r);
                    alpha *= alpha;
                    goutteDouce.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            goutteDouce.Apply();
            return goutteDouce;
        }

        // Un système de gouttes : étirées dans le sens de leur vitesse (elles forment des filets d'eau), qui s'effacent à la fin. « emis » : il part
        // d'un autre système (ses gouttes naissent à la mort de celles du jet : là où l'eau frappe), en rafale.
        ParticleSystem Gouttes(string nom, Transform parent, Material materiau, float duree, Vector2 vitesse, Vector2 taille, float gravite, int maximum,
            float etirement, float opaque, int rafale = 0)
        {
            var objet = new GameObject(nom);
            objet.transform.SetParent(parent, false);
            var systeme = objet.AddComponent<ParticleSystem>();
            systeme.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var principal = systeme.main;
            principal.loop = rafale <= 0;
            principal.playOnAwake = false;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.startLifetime = duree;
            principal.startSpeed = new ParticleSystem.MinMaxCurve(vitesse.x, vitesse.y);
            principal.startSize = new ParticleSystem.MinMaxCurve(taille.x, taille.y);
            principal.startColor = new Color(0.82f, 0.92f, 1f, opaque);
            principal.gravityModifier = gravite;
            principal.maxParticles = maximum;
            var emission = systeme.emission;
            emission.rateOverTime = 0f;
            if (rafale > 0) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)rafale) });
            // Du clair au transparent : une goutte qui se perd.
            var couleur = systeme.colorOverLifetime;
            couleur.enabled = true;
            var degrade = new Gradient();
            degrade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            couleur.color = degrade;
            var rendu = systeme.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = etirement > 0f ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            rendu.velocityScale = 0.05f;
            rendu.lengthScale = Mathf.Max(1f, etirement);
            if (materiau) rendu.sharedMaterial = materiau;
            return systeme;
        }

        void CreerEau()
        {
            // Le même matériau de particules, mais avec une goutte douce (un exemplaire à nous : le matériau du projet n'est pas modifié).
            Material goutte = null;
            if (materielJet)
            {
                goutte = new Material(materielJet) { name = "GoutteEau" };
                goutte.SetTexture("_BaseMap", GoutteDouce());
                goutte.mainTexture = GoutteDouce();
            }
            // Les éclaboussures et la brume naissent là où une goutte du jet meurt (c'est-à-dire où l'eau frappe le cheval) : l'impact.
            eclaboussures = Gouttes("Eclaboussures", transform, goutte, 0.4f, new Vector2(0.5f, 1.7f), new Vector2(0.009f, 0.022f), 1.5f, 300, 2.2f, 0.85f, 2);
            var cone = eclaboussures.shape;
            cone.shapeType = ParticleSystemShapeType.Cone;
            cone.angle = 65f;
            cone.radius = 0.01f;
            brume = Gouttes("Brume", transform, goutte, 0.6f, new Vector2(0.1f, 0.35f), new Vector2(0.09f, 0.18f), -0.04f, 60, 0f, 0.13f, 1);
            var brumeForme = brume.shape;
            brumeForme.shapeType = ParticleSystemShapeType.Cone;
            brumeForme.angle = 40f;
            brumeForme.radius = 0.03f;
            var grossit = brume.sizeOverLifetime;
            grossit.enabled = true;
            grossit.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.4f)));

            // Le jet : un flot dense et rapide qui part du bout du pistolet (vers +Z) et s'arrête là où il frappe (sa durée de vie suit la distance :
            // voir PlacerOutil) ; chaque goutte qui meurt fait gicler le flanc.
            if (pistolet)
            {
                jet = Gouttes("Jet", pistolet, goutte, 0.15f, new Vector2(VitesseJet, VitesseJet), new Vector2(0.016f, 0.036f), 0.3f, 900, 3f, 0.8f);
                jet.transform.localPosition = new Vector3(0f, 0f, 0.26f);
                var forme = jet.shape;
                forme.shapeType = ParticleSystemShapeType.Cone;
                forme.angle = 2.2f;
                forme.radius = 0.006f;
                var sous = jet.subEmitters;
                sous.enabled = true;
                sous.AddSubEmitter(eclaboussures, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing, 0.2f);
                sous.AddSubEmitter(brume, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing, 0.02f);
            }
            // Les filets : de l'eau qui ruisselle vers le bas, autour du point touché (une vitesse vers le bas, en espace monde).
            filets = Gouttes("Filets", transform, goutte, 1.1f, new Vector2(0f, 0f), new Vector2(0.01f, 0.018f), 0.15f, 120, 4f, 0.5f);
            var vitesse = filets.velocityOverLifetime;
            vitesse.enabled = true;
            vitesse.space = ParticleSystemSimulationSpace.World;
            vitesse.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.5f);
            var disque = filets.shape;
            disque.shapeType = ParticleSystemShapeType.Circle;
            disque.radius = Mathf.Max(0.04f, rayonJet * 0.9f);
            disque.radiusThickness = 1f;
        }

        void Debit(ParticleSystem systeme, float parSeconde)
        {
            if (!systeme) return;
            var emission = systeme.emission;
            emission.rateOverTime = parSeconde;
            // Arrêtés à la création : ils (re)démarrent dès qu'on les ouvre.
            if (parSeconde > 0f && !systeme.isPlaying) systeme.Play();
        }

        // ───── Ce qui gêne la vue ─────

        // Après que MiniJeu a placé la caméra : tout ce qui est entre elle et la partie lavée (ou autour d'elle) est caché.
        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (actif && cheval) DegagerLaVue();
            else if (caches.Count > 0) Retablir();
        }

        void DegagerLaVue()
        {
            Transform camera = mains.CameraJoueur;
            Vector3 depart = camera.position, but = Repere.TransformPoint(PointVise);
            Vector3 versLeBut = but - depart;
            float longueur = versLeBut.magnitude;
            if (longueur < 0.01f) return;
            enTravers.Clear();
            int nombre = Physics.SphereCastNonAlloc(depart, rayonDegagement, versLeBut / longueur, impactsCamera, longueur, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nombre; i++) Cacher(impactsCamera[i].collider);
            // Ce qui entoure déjà la caméra (un mur dans lequel elle est) : le lancer ne le voit pas.
            nombre = Physics.OverlapSphereNonAlloc(depart, rayonDegagement, procheCamera, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nombre; i++) Cacher(procheCamera[i]);
            // Rétablir ce qui n'est plus sur le chemin.
            List<Renderer> rendre = null;
            foreach (var rendu in caches)
                if (!rendu || !enTravers.Contains(rendu))
                    (rendre ??= new List<Renderer>()).Add(rendu);
            if (rendre != null)
                foreach (var rendu in rendre)
                {
                    if (rendu) rendu.enabled = true;
                    caches.Remove(rendu);
                }
        }

        // Cache les rendus de ce collider (les siens, sinon ceux de ses enfants), sauf le cheval lavé, le joueur, le pistolet et le sol.
        void Cacher(Collider collider)
        {
            if (!collider || collider is TerrainCollider || collider is CharacterController) return;
            Transform t = collider.transform;
            if (t.IsChildOf(cheval.transform) || t.IsChildOf(mains.Joueur.transform) || t.IsChildOf(transform) || (pistolet && t.IsChildOf(pistolet)) || (brosse && t.IsChildOf(brosse.transform))) return;
            var propre = collider.GetComponent<Renderer>();
            if (propre)
            {
                Cacher(propre);
                return;
            }
            var enfants = collider.GetComponentsInChildren<Renderer>();
            // Un collider sur un gros ensemble (un bâtiment entier) : on ne cache pas tout.
            if (enfants.Length > 60) return;
            foreach (var rendu in enfants) Cacher(rendu);
        }

        void Cacher(Renderer rendu)
        {
            if (rendu is ParticleSystemRenderer || rendu is LineRenderer || rendu is TrailRenderer) return;
            enTravers.Add(rendu);
            if (rendu.enabled && caches.Add(rendu)) rendu.enabled = false;
        }

        void Retablir()
        {
            foreach (var rendu in caches)
                if (rendu) rendu.enabled = true;
            caches.Clear();
        }

        // ───── Entrer, sortir ─────

        public override string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            // Pas visé lui-même : on y entre en visant un cheval, tuyau en main (voir Cheval).
            peutAgir = false;
            return null;
        }

        // Laver ce cheval (dans son box), avec ce tuyau.
        public void Laver(Cheval c, Mains mainsDuJoueur, TuyauArrosage tuyauEnMain)
        {
            if (!c || c.Propre || !Libre || mainsDuJoueur.Occupe || c.Salissure == null) return;
            box = BoxCheval.Contenant(c.transform.position);
            if (!box) return;
            cheval = c;
            salissure = c.Salissure;
            pelage = null;
            tuyau = tuyauEnMain;
            brosse = null;
            tuyau.Masquer(true);
            base.Interagir(mainsDuJoueur);
        }

        // Brosser ce cheval (où qu'il soit), avec cette brosse tenue en main : le même geste que laver, la brosse à la place du pistolet, sur le pelage.
        public void Brosser(Cheval c, Mains mainsDuJoueur, Brosse brosseEnMain)
        {
            if (!c || !Libre || mainsDuJoueur.Occupe) return;
            var p = c.GetComponent<Pelage>();
            if (!p || p.TouteBrossee || p.TropSale) return;
            box = BoxCheval.Contenant(c.transform.position);
            cheval = c;
            salissure = null;
            pelage = p;
            tuyau = null;
            brosse = brosseEnMain;
            base.Interagir(mainsDuJoueur);
        }

        protected override string TexteConsigne() => $"Clic gauche maintenu : {Geste}    [E] Repartir";

        protected override void Commencer()
        {
            cheval.EnSoin = true;
            if (brosse)
            {
                // La brosse qu'on voit : celle de la main, détachée de la caméra et agrandie.
                echelleBrosseInitiale = brosse.transform.localScale;
                brosse.transform.SetParent(null, true);
                brosse.transform.localScale = echelleBrosseInitiale * echelleBrosse;
            }
            else pistolet.gameObject.SetActive(true);
            var liste = new System.Collections.Generic.List<int>();
            if (brosse)
            {
                // Le brossage prend le corps partie par partie (l'encolure, le dos, le flanc, la croupe), celles dont le poil est emmêlé : on brosse chaque partie du cheval, pas le cheval entier.
                for (int z = 0; z < Pelage.Zones; z++)
                    if (!pelage.Brossee(z)) liste.Add(PartieEncolure + z);
            }
            else
            {
                // Les parties sales, la plus sale d'abord (au moins un peu : « Propre » ne tolère pas plus de 0,02).
                for (int z = 0; z <= Salissure.NombrePattes; z++)
                    if (salissure.Quantite(z) >= 0.02f) liste.Add(z);
                liste.Sort((a, b) => salissure.Quantite(b).CompareTo(salissure.Quantite(a)));
            }
            parties = liste.ToArray();
            courante = 0;
            // Brosser : on commence du côté où se tient le joueur.
            float lateral = Vector3.Dot(mains.Joueur.transform.position - cheval.transform.position, cheval.transform.right);
            angle = brosse && lateral >= 0f ? 180f : 0f;
            AllerALaPartie();
            // La caméra commence tout de suite du bon côté (pas de tour avant la première partie).
            angle = angleCible;
            OrienterRepere();
        }

        // Les parties du corps au brossage (10 + la zone de Pelage : l'encolure, le dos, les flancs, la croupe).
        const int PartieEncolure = 10, PartieDos = 11, PartieFlanc = 12, PartieCroupe = 13;

        static string NomPartie(int zone)
        {
            switch (zone)
            {
                case PartieEncolure: return "l'encolure";
                case PartieDos: return "le dos";
                case PartieFlanc: return "le flanc";
                case PartieCroupe: return "la croupe";
                case 0: return "patte avant gauche";
                case 1: return "patte avant droite";
                case 2: return "patte arrière gauche";
                case 3: return "patte arrière droite";
                default: return "le corps";
            }
        }

        // La partie « courante » : où se met la caméra, ce qu'elle regarde, et la zone à arroser (ou à brosser).
        void AllerALaPartie()
        {
            int partie = parties[courante];
            dessus = partie == PartieDos;
            // Du côté où la caméra est déjà (pas de tour pour rien), pour tout ce qui n'est pas une patte.
            float coteActuel = angle < 90f ? 0f : 180f;
            float signe = coteActuel < 90f ? 1f : -1f;
            if (brosse)
            {
                int zonePelage = partie - PartieEncolure;
                quantiteDepart = pelage.Zone(zonePelage);
                profondeurEau = partie == PartieDos ? 0f : -0.025f;
                angleCible = coteActuel;
                switch (partie)
                {
                    case PartieEncolure:
                        focusCheval = new Vector3(0f, 0f, 1.2f);
                        cadrage = new Vector3(1.6f, 2f, 1.95f);
                        centreZone = new Vector2(1.2f * signe, 1.95f);
                        demiZone = new Vector2(0.45f, 0.45f);
                        break;
                    case PartieDos:
                        // Le dos se brosse vu d'en haut : le repère est à plat sur le dessus du cheval (X vers le bas, Y vers sa droite, Z vers l'avant).
                        angleCible = angle;
                        focusCheval = new Vector3(0f, 0f, 0.05f);
                        cadrage = new Vector3(2.3f, 0f, 0f);
                        centreZone = new Vector2(0.05f, 0f);
                        demiZone = new Vector2(0.85f, 0.38f);
                        break;
                    case PartieFlanc:
                        focusCheval = Vector3.zero;
                        cadrage = new Vector3(1.8f, 1.35f, 1.3f);
                        centreZone = new Vector2(0f, 1.3f);
                        demiZone = new Vector2(0.85f, 0.34f);
                        break;
                    default:
                        focusCheval = new Vector3(0f, 0f, -0.75f);
                        cadrage = new Vector3(1.5f, 1.5f, 1.4f);
                        centreZone = new Vector2(-0.75f * signe, 1.4f);
                        demiZone = new Vector2(0.42f, 0.42f);
                        break;
                }
                // Les touffes de la partie s'affichent figées : elles s'effacent là où la brosse passe, pas partout à la fois.
                pelage.Geler(zonePelage);
            }
            else
            {
                int zone = partie;
                quantiteDepart = salissure.Quantite(zone);
                bool patte = zone < Salissure.NombrePattes;
                profondeurEau = patte ? 0.02f : -0.025f;
                if (patte)
                {
                    bool gauche = zone % 2 == 0;
                    angleCible = gauche ? 0f : 180f;
                    focusCheval = new Vector3(gauche ? -0.2f : 0.2f, 0f, Salissure.ZPattes[zone]);
                    cadrage = new Vector3(1.1f, 0.75f, 0.45f);
                    // Z du repère : celui du cheval, ou son contraire de l'autre côté.
                    centreZone = new Vector2(Salissure.ZPattes[zone] * (gauche ? 1f : -1f), 0.58f);
                    demiZone = new Vector2(0.32f, 0.5f);
                }
                else
                {
                    // Le corps : du côté où la caméra est déjà (pas de tour pour rien).
                    angleCible = coteActuel;
                    focusCheval = Vector3.zero;
                    cadrage = new Vector3(1.6f, 1.25f, 1.1f);
                    centreZone = new Vector2(0f, 1.3f);
                    demiZone = new Vector2(1f, 0.42f);
                }
                // La saleté de la partie s'affiche figée : elle s'efface là où le jet passe, pas partout à la fois.
                salissure.Geler(zone);
            }
            int nz = Mathf.Max(2, Mathf.CeilToInt(2f * demiZone.x / tailleCase));
            int ny = Mathf.Max(2, Mathf.CeilToInt(2f * demiZone.y / tailleCase));
            cases = new float[nz, ny];
            etat = Mathf.Approximately(angle, angleCible) ? Etat.Nettoyage : Etat.Orbite;
            PoserLimites();
            AfficherConsigne();
        }

        // Le point visé ne sort pas de la partie (pendant le tour, il attend au centre).
        void PoserLimites()
        {
            limitesDistance = new Vector2(centreZone.x - demiZone.x, centreZone.x + demiZone.x);
            limitesHauteur = new Vector2(centreZone.y - demiZone.y, centreZone.y + demiZone.y);
            hauteurDepart = centreZone.y;
            distance = centreZone.x;
            hauteur = centreZone.y;
        }

        int pourcentAffiche = -1;

        void AfficherConsigne()
        {
            if (mains == null) return;
            pourcentAffiche = 0;
            mains.Consigne = $"Partie {courante + 1}/{parties.Length} : {NomPartie(parties[courante])} (0 %)    " +
                             $"Clic gauche maintenu : {Geste}    [E] Repartir";
        }

        // Où en est la partie en cours : le pourcentage se met à jour quand il change.
        void AfficherAvancement(float avancement)
        {
            int pour = Mathf.Clamp(Mathf.FloorToInt(avancement * 100f), 0, 99);
            if (pour == pourcentAffiche || mains == null) return;
            pourcentAffiche = pour;
            mains.Consigne = $"Partie {courante + 1}/{parties.Length} : {NomPartie(parties[courante])} ({pour} %)    " +
                             $"Clic gauche maintenu : {Geste}    [E] Repartir";
        }

        // Le repère suit le cheval, du côté où la caméra est (« angle » : 0 gauche, 180 droite, en passant derrière lui).
        // Hauteur (m) du dessus du corps du cheval, depuis le sol.
        const float HauteurDuDos = 1.74f;

        void OrienterRepere()
        {
            Transform r = Repere;
            Transform c = cheval.transform;
            // Le dos : à plat sur le dessus du cheval (X vers le bas, Y vers sa droite, Z vers l'avant), la caméra au-dessus.
            if (dessus)
            {
                r.SetPositionAndRotation(c.position + Vector3.up * HauteurDuDos, Quaternion.LookRotation(c.forward, c.right));
                return;
            }
            var rotation = Quaternion.Euler(0f, c.eulerAngles.y - angle, 0f);
            r.SetPositionAndRotation(c.position + rotation * (Vector3.left * demiLargeurCorps), rotation);
        }

        // ───── Le geste ─────

        protected override void PlacerOutil()
        {
            if (!cheval || parties.Length == 0) return;
            // Le tour de la caméra : le point visé attend au centre de la partie.
            if (etat == Etat.Orbite)
            {
                angle = Mathf.MoveTowards(angle, angleCible, vitesseOrbite * Time.deltaTime);
                if (Mathf.Approximately(angle, angleCible))
                {
                    etat = Etat.Nettoyage;
                    PoserLimites();
                }
                else
                {
                    distance = centreZone.x;
                    hauteur = centreZone.y;
                }
            }
            OrienterRepere();

            var souris = Mouse.current;
            bool clic = etat == Etat.Nettoyage && souris != null && souris.leftButton.isPressed;

            // La brosse : posée sur le poil au point visé, poils vers le cheval, qui oscille pendant qu'on brosse.
            if (brosse)
            {
                Vector3 pose = Repere.TransformPoint(profondeurEau, hauteur, distance);
                Quaternion tourne = Quaternion.LookRotation(Repere.right, Repere.up);
                if (clic) tourne *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 18f) * 6f);
                brosse.transform.SetPositionAndRotation(pose - Repere.right * (0.05f * echelleBrosse), tourne);
                if (clic) BrosserPlan(new Vector2(distance, hauteur), Time.deltaTime, Repere.TransformPoint(-0.5f, hauteur, distance), pose);
                return;
            }

            // Le pistolet : près de la caméra (distanceCamera), un peu plus bas et vers la droite de l'écran que le point visé, et braqué dessus.
            Vector3 vise = Repere.TransformPoint(profondeurEau, hauteur, distance);
            Vector3 position = Repere.TransformPoint(-(cadrage.x - distanceCamera), hauteur - decalagePistolet.x, distance - decalagePistolet.y);
            Quaternion regard = Quaternion.LookRotation(vise - position);
            if (clic) regard *= Quaternion.Euler(Mathf.Sin(Time.time * 41f) * 0.6f, Mathf.Sin(Time.time * 37f) * 0.6f, 0f);
            pistolet.SetPositionAndRotation(position, regard);

            // L'eau : le jet part du pistolet et s'arrête sur le cheval (ses gouttes durent le temps de l'y conduire) ; chaque goutte qui arrive
            // fait gicler le flanc (éclaboussures, brume : sous-systèmes du jet) ; ça ruisselle autour du point touché.
            if (jet)
            {
                var principal = jet.main;
                principal.startLifetime = Mathf.Max(0.04f, Vector3.Distance(jet.transform.position, vise) / VitesseJet);
            }
            Debit(jet, clic ? 520f : 0f);
            Debit(filets, clic ? 16f : 0f);
            Vector3 dehors = -Repere.right;
            if (eclaboussures) eclaboussures.transform.rotation = Quaternion.LookRotation(dehors);
            if (brume) brume.transform.rotation = Quaternion.LookRotation(dehors);
            if (filets) filets.transform.SetPositionAndRotation(vise + dehors * 0.03f, Quaternion.LookRotation(dehors));
            if (clic) Arroser(new Vector2(distance, hauteur), Time.deltaTime, jet ? jet.transform.position : position, vise);
        }

        // Les cases de la partie : celles près du point « plan » (Z du repère, hauteur) reçoivent « dt » secondes ; retourne l'avancement (0 à 1) de la partie.
        float AvancerLesCases(Vector2 plan, float dt)
        {
            int nz = cases.GetLength(0), ny = cases.GetLength(1);
            float pasZ = 2f * demiZone.x / nz, pasY = 2f * demiZone.y / ny;
            float total = 0f;
            for (int i = 0; i < nz; i++)
                for (int j = 0; j < ny; j++)
                {
                    var centre = new Vector2(centreZone.x - demiZone.x + (i + 0.5f) * pasZ, centreZone.y - demiZone.y + (j + 0.5f) * pasY);
                    if ((centre - plan).magnitude <= rayonJet + 0.5f * Mathf.Max(pasZ, pasY))
                        cases[i, j] = Mathf.Min(secondesParCase, cases[i, j] + dt);
                    total += cases[i, j];
                }
            float avancement = total / (nz * ny * secondesParCase);
            AfficherAvancement(avancement);
            return avancement;
        }

        // Le jet frappe le point « plan » depuis « dt » secondes : le poil se mouille, les cases près de lui se nettoient ; la saleté de la partie baisse avec la part de cases nettoyées.
        void Arroser(Vector2 plan, float dt, Vector3 buse, Vector3 vise)
        {
            int zone = parties[courante];
            salissure.Mouiller(zone, mouilleParSeconde * dt);
            // La boue part exactement où le jet la frappe (un trou dans sa texture).
            salissure.Nettoyer(zone, buse, (vise - buse).normalized, rayonJet);
            float avancement = AvancerLesCases(plan, dt);
            float but = avancement >= 0.995f ? 0f : quantiteDepart * (1f - avancement);
            float actuelle = salissure.Quantite(zone);
            if (actuelle > but) salissure.Frotter(zone, actuelle - but);
            if (salissure.Quantite(zone) < 0.02f) PartieFinie(zone);
        }

        // La brosse passe sur le point « plan » : les touffes qu'elle touche s'effacent (un trou dans leur texture), les cases près d'elle se démêlent ; le pelage de la partie
        // baisse avec la part de cases faites.
        void BrosserPlan(Vector2 plan, float dt, Vector3 buse, Vector3 vise)
        {
            int zonePelage = parties[courante] - PartieEncolure;
            pelage.Brosser(zonePelage, buse, (vise - buse).normalized, rayonJet);
            float avancement = AvancerLesCases(plan, dt);
            bool fait = avancement >= 0.97f;
            pelage.Fixer(zonePelage, fait ? 0f : quantiteDepart * (1f - avancement));
            if (fait) PartieFinie(parties[courante]);
        }

        void PartieFinie(int partie)
        {
            if (brosse)
            {
                int zonePelage = partie - PartieEncolure;
                pelage.Fixer(zonePelage, 0f);
                pelage.Degeler(zonePelage);
            }
            else
            {
                salissure.Frotter(partie, salissure.Quantite(partie));
                salissure.Degeler(partie);
            }
            etat = Etat.Pause;
            debutPause = Time.time;
            Debit(jet, 0f);
            Debit(filets, 0f);
            bool derniere = courante >= parties.Length - 1;
            mains.Consigne = derniere ? (brosse ? $"{cheval.Nom} est brossé !" : $"{cheval.Nom} est propre !") : (brosse ? $"{NomPartie(partie)} : brossé !" : $"{NomPartie(partie)} : propre !");
        }

        protected override void Terminer()
        {
            if (cheval) cheval.EnSoin = false;
            Debit(jet, 0f);
            Debit(filets, 0f);
            if (pistolet) pistolet.gameObject.SetActive(false);
            if (tuyau) tuyau.Masquer(false);
            // La brosse revient dans la main.
            if (brosse)
            {
                brosse.transform.localScale = echelleBrosseInitiale;
                brosse.Sortir(mains);
                brosse = null;
            }
            Retablir();
            // Parti en cours de partie : ce qui reste de saleté s'affiche de nouveau partout, selon sa quantité.
            if (parties.Length > 0 && courante < parties.Length)
            {
                if (pelage) pelage.Degeler(parties[courante] - PartieEncolure);
                else if (salissure) salissure.Degeler(parties[courante]);
            }
            cheval = null;
            salissure = null;
            pelage = null;
            tuyau = null;
            parties = new int[0];
        }

        protected override void MettreAJour()
        {
            if (!actif) return;
            if (etat == Etat.Pause && Time.time >= debutPause + pauseEntreParties)
            {
                courante++;
                if (courante >= parties.Length) Quitter();
                else AllerALaPartie();
                return;
            }
            // Le cheval n'est plus là (monté, sorti du box, devenu sauvage) : on arrête.
            if (!cheval || cheval.Sauvage || cheval.EnSelle || (box && !box.Contient(cheval.transform.position))) Quitter();
        }
    }
}

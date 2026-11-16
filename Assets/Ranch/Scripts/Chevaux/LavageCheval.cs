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
    // Avec la brosse (Brosse, « Brosser » dans la colonne des actions du cheval) c'est le même mini-jeu, mais ce n'est PAS du lavage : la brosse se promène à la place du pistolet, pas d'eau, et
    // elle démêle le pelage (Pelage : touffes emmêlées, rien à voir avec la saleté), partie par partie : l'encolure, le dos (vu d'en haut), le flanc, la croupe. Un cheval sale ne se brosse
    // pas (il faut le laver d'abord). Le cheval peut être n'importe où (le rond de débourrage), pas seulement dans son box. Sur le modèle animé (PelageModele), c'est la vue du
    // joueur debout à côté du cheval (à hauteur de ses yeux) : la brosse suit la souris sur le cheval, ce qui est sous elle à l'écran se brosse (mèches couchées, robe qui
    // reprend sa couleur), la partie avance avec les mèches couchées, et elle frotte (son) ; les réglages du brossage sont sur la brosse (ce mini-jeu-là est créé par code).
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
        [Tooltip("Part de ce que le joueur voit du flanc à laver pour qu'il soit fini (Benjamin, 2026-11-04 : 90 % ; à 1, un sommet caché dans un creux pourrait bloquer le mini-jeu).")]
        [SerializeField, Range(0.5f, 1f)] float partALaverDuFlanc = 0.9f;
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
        // Le pelage du modèle animé : où est chaque zone (cadrage), où est la peau (la brosse s'y pose), les mèches qu'on couche.
        PelageModele modelePelage;
        Vector3 dernierPointFrotte;
        bool frottaitDeja;
        // Le dernier point visé (distance, hauteur) où il y avait de la peau : la brosse y revient plutôt que de quitter le cheval.
        Vector2 dernierSurPeau;
        bool aDernierSurPeau;
        // Au brossage sur le modèle animé : la vue du joueur, debout à côté du cheval, à hauteur de ses yeux. Le repère est alors un plan face à la
        // caméra, posé sur la peau au milieu de la partie (X : le regard, Y : le haut de l'écran, Z : sa gauche), à `recul` m des yeux ; sa place est
        // gardée dans le repère du cheval (il le suit) et glisse d'une partie à l'autre (`DureeChangementVue` de la brosse).
        bool vueJoueur;
        float hauteurYeux;
        // L'œil et le point regardé (repère du cheval), d'où la vue part et où elle va ; d'un côté à l'autre, l'œil fait le tour par l'arrière du cheval.
        Vector3 oeilDepart, oeilCible, viseDepart, viseCible;
        bool changeDeCote;
        float debutChangement, dureeGlissement = 1f, reculActuel = 1f;
        float Glissement => Mathf.SmoothStep(0f, 1f, (Time.time - debutChangement) / Mathf.Max(0.01f, dureeGlissement));
        // L'emmêlement de chaque zone au début du brossage (une zone se brosse en deux parties, une de chaque côté).
        readonly float[] debutZones = new float[Pelage.Zones];
        Vector3 echelleBrosseInitiale;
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
        float viseX;                        // profondeur (X du repère) du point visé : 0, le plan du repère ; au brossage, la zone du modèle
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

        // Au brossage : la brosse frotte (clic tenu, sur la partie) ; le point de la peau qu'elle frotte.
        public bool EnFrottement { get; private set; }
        public bool BrosseSurLaPeau { get; private set; }
        public Vector3 PointFrotte { get; private set; }

        public bool PistoletEnJeu => actif && pistolet && pistolet.gameObject.activeSelf;
        public Vector3 PositionPistolet => pistolet ? pistolet.position : transform.position;

        // Au brossage, la sensibilité réglée sur la brosse (ce mini-jeu-là est créé par code, sans inspecteur).
        protected override float FacteurSouris => brosse ? brosse.SensibiliteSouris : sensibiliteSouris;
        protected override bool DeplacementHorizontal => true;
        protected override bool InclinaisonActive => false;

        // La caméra regarde la partie en cours (elle la suit pendant le tour).
        protected override Vector3 PositionCadrage
        {
            get
            {
                if (!cheval) return base.PositionCadrage;
                if (vueJoueur) return new Vector3(-reculActuel, 0f, 0f);
                Vector3 local = Repere.InverseTransformPoint(cheval.transform.TransformPoint(focusCheval));
                return new Vector3(viseX - cadrage.x, cadrage.y, local.z);
            }
        }

        protected override Vector3 PointVise
        {
            get
            {
                if (!cheval) return base.PointVise;
                if (vueJoueur) return Vector3.zero;
                Vector3 local = Repere.InverseTransformPoint(cheval.transform.TransformPoint(focusCheval));
                return new Vector3(viseX, cadrage.z, local.z);
            }
        }

        // Vu de dessus, « le haut » de l'écran est la droite du cheval (sa tête est à gauche de l'écran) ; sinon, le haut du monde.
        protected override Vector3 HautCamera => dessus && cheval && !vueJoueur ? Repere.up : Vector3.up;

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

        // Laver ce cheval, où qu'il soit (il ne bouge plus, Cheval.EnSoin), avec ce tuyau.
        public void Laver(Cheval c, Mains mainsDuJoueur, TuyauArrosage tuyauEnMain)
        {
            if (!c || c.Propre || !Libre || mainsDuJoueur.Occupe || c.Salissure == null) return;
            box = BoxCheval.Contenant(c.transform.position);
            cheval = c;
            salissure = c.Salissure;
            pelage = null;
            modelePelage = null;
            viseX = 0f;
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
            modelePelage = c.GetComponentInChildren<PelageModele>();
            // Le modèle animé sans PelageModele (migration « Cheval : pelage non brossé » pas passée) : on le pose pour la partie, sinon le brossage
            // retombait sans rien dire sur l'ancien (cadrages du cheval en cubes, rien qui part sous la brosse).
            if (!modelePelage && c.transform.Find("ModeleAnime") is Transform anime && anime.GetComponentInChildren<SkinnedMeshRenderer>())
            {
                Debug.LogWarning($"Ranch, brossage : {c.name} n'a pas de PelageModele (lancer « Ranch > Migrations > Cheval : pelage non brossé (rendu et LOD) ») : posé pour cette partie.");
                modelePelage = anime.gameObject.AddComponent<PelageModele>();
            }
            tuyau = null;
            brosse = brosseEnMain;
            base.Interagir(mainsDuJoueur);
        }

        protected override void Commencer()
        {
            cheval.EnSoin = true;
            // Brosser le modèle animé : la vue du joueur (ses yeux, à leur hauteur au-dessus de ses pieds).
            vueJoueur = brosse && modelePelage && modelePelage.MechesLisibles;
            hauteurYeux = mains.CameraJoueur.position.y - mains.Joueur.transform.position.y;
            if (brosse)
            {
                // La brosse qu'on voit : celle de la main, détachée de la caméra (agrandie quand on la voit de loin, sa taille dans la vue du joueur).
                echelleBrosseInitiale = brosse.transform.localScale;
                brosse.transform.SetParent(null, true);
                // Dans la vue du joueur, la brosse a sa longueur réelle (`LongueurMiniJeu`), à côté du cheval.
                if (vueJoueur) brosse.transform.localScale *= brosse.LongueurMiniJeu / Mathf.Max(0.01f, brosse.Longueur);
                else brosse.transform.localScale = echelleBrosseInitiale * echelleBrosse;
            }
            else pistolet.gameObject.SetActive(true);
            var liste = new System.Collections.Generic.List<int>();
            if (brosse)
            {
                // Le brossage prend le corps partie par partie (l'encolure, le dos, le flanc, la croupe), celles dont le poil est emmêlé : on brosse chaque partie du cheval, pas le cheval entier.
                for (int z = 0; z < Pelage.Zones; z++)
                {
                    debutZones[z] = pelage.Zone(z);
                    if (!pelage.Brossee(z)) liste.Add(PartieEncolure + z);
                }
                // Sur le modèle animé, tout le cheval : le côté du joueur (encolure → croupe), puis l'autre côté en revenant (croupe → encolure),
                // la vue passant par l'arrière du cheval.
                if (vueJoueur)
                    for (int i = liste.Count - 1; i >= 0; i--) liste.Add(liste[i] + AutreCote);
            }
            else
            {
                // Les parties sales, la plus sale d'abord (au moins un peu : « Propre » ne tolère pas plus de 0,02).
                for (int z = 0; z <= Salissure.NombrePattes; z++)
                    if (salissure.Quantite(z) >= 0.02f) liste.Add(z);
                liste.Sort((a, b) => salissure.Quantite(b).CompareTo(salissure.Quantite(a)));
                // Sur le vrai corps (Benjamin, 2026-11-04) : deux grands plans, tout le cheval d'un flanc, puis de l'autre (l'eau ne le traverse pas), pas patte par patte.
                if (salissure.AvecPeau)
                {
                    bool sale = liste.Count > 0;
                    liste.Clear();
                    if (sale)
                    {
                        liste.Add(Salissure.ZoneEntiere);
                        liste.Add(AutreFlanc);
                    }
                }
            }
            parties = liste.ToArray();
            courante = 0;
            // Brosser : on commence du côté où se tient le joueur.
            float lateral = Vector3.Dot(mains.Joueur.transform.position - cheval.transform.position, cheval.transform.right);
            angle = (brosse || salissure.AvecPeau) && lateral >= 0f ? 180f : 0f;
            AllerALaPartie();
            // La caméra commence tout de suite du bon côté (pas de tour avant la première partie).
            angle = angleCible;
            OrienterRepere();
        }

        // Les parties du corps au brossage (10 + la zone de Pelage : l'encolure, le dos, les flancs, la croupe).
        // Les mêmes parties de l'autre côté du cheval : 20 + la zone.
        const int PartieEncolure = 10, PartieDos = 11, PartieFlanc = 12, PartieCroupe = 13, AutreCote = 10;
        static int ZoneDe(int partie) => partie % 10;
        static bool DeLAutreCote(int partie) => partie >= PartieEncolure + AutreCote;

        // Tout le cheval, de l'autre flanc : la même zone de Salissure.
        const int AutreFlanc = Salissure.ZoneEntiere + 1;
        static int ZoneLavee(int partie) => Mathf.Min(partie, Salissure.ZoneEntiere);
        bool flancPrepare;

        // La partie « courante » : où se met la caméra, ce qu'elle regarde, et la zone à arroser (ou à brosser).
        void AllerALaPartie()
        {
            int partie = parties[courante];
            flancPrepare = false;
            dessus = brosse && ZoneDe(partie) == Pelage.Dos;
            // Du côté où la caméra est déjà (pas de tour pour rien), pour tout ce qui n'est pas une patte.
            float coteActuel = angle < 90f ? 0f : 180f;
            float signe = coteActuel < 90f ? 1f : -1f;
            if (brosse)
            {
                int zonePelage = ZoneDe(partie);
                quantiteDepart = pelage.Zone(zonePelage);
                profondeurEau = dessus ? 0f : -0.025f;
                angleCible = coteActuel;
                switch (PartieEncolure + zonePelage)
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
                viseX = 0f;
                // Les touffes de la partie s'affichent figées : elles s'effacent là où la brosse passe, pas partout à la fois.
                pelage.Geler(zonePelage);
                if (vueJoueur) PoserVueJoueur(zonePelage);
            }
            else
            {
                int zone = ZoneLavee(partie);
                bool autreFlanc = partie == AutreFlanc;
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
                    angleCible = autreFlanc ? 180f - coteActuel : coteActuel;
                    focusCheval = Vector3.zero;
                    cadrage = new Vector3(1.6f, 1.25f, 1.1f);
                    centreZone = new Vector2(0f, 1.3f);
                    demiZone = new Vector2(1f, 0.42f);
                }
                // Le vrai corps : le jet va partout où est cette zone (la tête et l'encolure comprises), et la caméra recule pour tout voir.
                if (salissure.Etendue(zone, out Bounds etendue))
                {
                    float sens = patte ? (zone % 2 == 0 ? 1f : -1f) : (angleCible < 90f ? 1f : -1f);
                    centreZone = new Vector2(etendue.center.z * sens, etendue.center.y);
                    demiZone = new Vector2(etendue.extents.z + MargeJet, etendue.extents.y + MargeJet);
                    float recul = Mathf.Clamp(Mathf.Max(demiZone.x * 1.3f, demiZone.y * 1.9f), 1.1f, 4.6f);
                    focusCheval = new Vector3(focusCheval.x, 0f, etendue.center.z);
                    cadrage = new Vector3(recul, etendue.center.y + 0.1f, etendue.center.y);
                }
                // La saleté de la partie s'affiche figée : elle s'efface là où le jet passe, pas partout à la fois (l'autre flanc garde ce que le premier a lavé).
                if (!autreFlanc) salissure.Geler(zone);
            }
            int nz = Mathf.Max(2, Mathf.CeilToInt(2f * demiZone.x / tailleCase));
            int ny = Mathf.Max(2, Mathf.CeilToInt(2f * demiZone.y / tailleCase));
            cases = new float[nz, ny];
            aDernierSurPeau = false;
            if (vueJoueur) etat = courante == 0 ? Etat.Nettoyage : Etat.Orbite;
            else etat = Mathf.Approximately(angle, angleCible) ? Etat.Nettoyage : Etat.Orbite;
            PoserLimites();
        }

        // Au brossage, avec le modèle animé : le joueur se tient à côté de la partie, du côté où il est, à `DistanceAuCheval` du poil, ses yeux à leur
        // hauteur (le dos : rehaussés de `RehausseDos`, sinon on n'en voit pas le dessus), et regarde le milieu de la partie (la médiane des racines de ses
        // mèches, ramenée sur la peau). La partie, c'est ce qu'il en voit : les mèches visibles de ses yeux (PelageModele.CommencerPartie), dont les racines,
        // vues en perspective sur le plan du repère, donnent les limites de la brosse (5 % des plus isolées laissées de chaque côté).
        void PoserVueJoueur(int zonePelage)
        {
            Transform c = cheval.transform;
            // Le côté du joueur (`angle` : 0 gauche, 180 droite), ou l'autre pour les parties de l'autre côté.
            Vector3 cote = c.right * (angle < 90f ? -1f : 1f) * (DeLAutreCote(parties[courante]) ? -1f : 1f);
            var racines = new List<Vector3>();
            foreach (var m in modelePelage.MechesDeZone(zonePelage))
                if (dessus || Vector3.Dot(m.racine - c.position, cote) > 0f) racines.Add(m.racine);
            if (racines.Count == 0) racines.Add(c.position + Vector3.up * HauteurDuDos);
            // On regarde le milieu du corps de la partie : les mèches des pattes (nombreuses sur les avant-bras, zone des flancs) tiraient le regard vers le
            // ventre ; elles restent dans la partie, en bas de l'écran.
            var duCorps = racines.FindAll(p => p.y - c.position.y >= HauteurDuDos * 0.55f);
            if (duCorps.Count >= 4) racines = duCorps;
            Vector3 centre = new Vector3(Mediane(racines, p => p.x), Mediane(racines, p => p.y), Mediane(racines, p => p.z));
            // Le point de la peau au milieu de la partie : vu de côté (le dos : d'en haut).
            Vector3 versCheval = dessus ? Vector3.down : -cote;
            Vector3 vise = modelePelage.Contact(centre - versCheval * 1.5f, versCheval, 3f, out var peau, out _) ? peau : centre;
            Vector3 oeil = (dessus ? c.position + Vector3.Project(vise - c.position, c.forward) + cote * (demiLargeurCorps + brosse.DistanceAuCheval * 0.6f)
                                   : vise + cote * brosse.DistanceAuCheval);
            oeil.y = c.position.y + hauteurYeux + (dessus ? brosse.RehausseDos : 0f);
            Quaternion rotation = RotationDeVue(vise - oeil);
            float recul = Vector3.Distance(vise, oeil);

            // D'où l'on part (la vue de la partie d'avant), où l'on va ; changer de côté prend plus de temps (on fait le tour par l'arrière).
            bool premiere = courante == 0;
            oeilCible = c.InverseTransformPoint(oeil);
            viseCible = c.InverseTransformPoint(vise);
            oeilDepart = premiere ? oeilCible : c.InverseTransformPoint(Repere.TransformPoint(PositionCadrage));
            viseDepart = premiere ? viseCible : c.InverseTransformPoint(Repere.position);
            changeDeCote = !premiere && Mathf.Sign(oeilDepart.x) != Mathf.Sign(oeilCible.x);
            dureeGlissement = brosse.DureeChangementVue * (changeDeCote ? 3f : 1f);
            debutChangement = premiere ? -100f : Time.time;

            // Les limites : les mèches visibles, projetées depuis les yeux sur le plan face à la caméra.
            var vues = modelePelage.CommencerPartie(zonePelage, oeil);
            var ys = new List<float>();
            var zs = new List<float>();
            var inverse = Quaternion.Inverse(rotation);
            foreach (var p in vues)
            {
                Vector3 l = inverse * (p - vise);
                float profondeur = l.x + recul;
                if (profondeur < 0.1f) continue;
                ys.Add(l.y * recul / profondeur);
                zs.Add(l.z * recul / profondeur);
            }
            if (ys.Count < 4)
            {
                centreZone = Vector2.zero;
                demiZone = new Vector2(0.3f, 0.3f);
                return;
            }
            ys.Sort();
            zs.Sort();
            float Rang(List<float> l, float part) => l[Mathf.Clamp(Mathf.RoundToInt(part * (l.Count - 1)), 0, l.Count - 1)];
            centreZone = new Vector2((Rang(zs, 0.05f) + Rang(zs, 0.95f)) * 0.5f, (Rang(ys, 0.05f) + Rang(ys, 0.95f)) * 0.5f);
            demiZone = new Vector2(Mathf.Max(0.1f, (Rang(zs, 0.95f) - Rang(zs, 0.05f)) * 0.5f), Mathf.Max(0.1f, (Rang(ys, 0.95f) - Rang(ys, 0.05f)) * 0.5f));
        }

        // Le repère de la vue du joueur pour ce regard : X le regard, Y le haut de l'écran.
        static Quaternion RotationDeVue(Vector3 regard)
        {
            var vue = Quaternion.LookRotation(regard, Vector3.up);
            return Quaternion.LookRotation(-(vue * Vector3.right), vue * Vector3.up);
        }

        // D'un côté du cheval à l'autre, l'œil (repère du cheval) tourne autour de lui par le plus court (par l'arrière, depuis la croupe) en s'écartant
        // d'un mètre à mi-chemin : il ne traverse ni la croupe ni la queue.
        static Vector3 AutourDuCheval(Vector3 a, Vector3 b, float s)
        {
            float angleA = Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg, angleB = Mathf.Atan2(b.x, b.z) * Mathf.Rad2Deg;
            float angle = Mathf.LerpAngle(angleA, angleB, s) * Mathf.Deg2Rad;
            float rayon = Mathf.Lerp(new Vector2(a.x, a.z).magnitude, new Vector2(b.x, b.z).magnitude, s) + Mathf.Sin(s * Mathf.PI) * 1f;
            return new Vector3(Mathf.Sin(angle) * rayon, Mathf.Lerp(a.y, b.y, s), Mathf.Cos(angle) * rayon);
        }

        static float Mediane(List<Vector3> points, System.Func<Vector3, float> axe)
        {
            var valeurs = points.ConvertAll(p => axe(p));
            valeurs.Sort();
            return valeurs[valeurs.Count / 2];
        }

        // Le point visé ne sort pas de la partie (pendant le tour, il attend au centre).
        void PoserLimites()
        {
            limitesDistance = new Vector2(centreZone.x - demiZone.x, centreZone.x + demiZone.x);
            limitesHauteur = new Vector2(centreZone.y - demiZone.y, centreZone.y + demiZone.y);
            hauteurDepart = centreZone.y;
            distance = centreZone.x;
            hauteur = centreZone.y;
            // Vue du joueur : la brosse part du point regardé, qui est sur la peau (le milieu du rectangle de la partie peut être dans le vide, devant l'encolure en biais).
            if (vueJoueur)
            {
                distance = Mathf.Clamp(0f, limitesDistance.x, limitesDistance.y);
                hauteur = Mathf.Clamp(0f, limitesHauteur.x, limitesHauteur.y);
            }
        }

        // Le jet peut sortir un peu du corps (m), de chaque côté de la partie.
        const float MargeJet = 0.2f;

        // Le repère suit le cheval, du côté où la caméra est (« angle » : 0 gauche, 180 droite, en passant derrière lui).
        // Hauteur (m) du dessus du corps du cheval, depuis le sol.
        const float HauteurDuDos = 1.74f;

        void OrienterRepere()
        {
            Transform r = Repere;
            Transform c = cheval.transform;
            // La vue du joueur : le plan face à la caméra, sur la partie ; il glisse de la partie d'avant à celle-ci.
            if (vueJoueur)
            {
                float s = Glissement;
                Vector3 vise = c.TransformPoint(Vector3.Lerp(viseDepart, viseCible, s));
                Vector3 oeil = c.TransformPoint(changeDeCote ? AutourDuCheval(oeilDepart, oeilCible, s) : Vector3.Lerp(oeilDepart, oeilCible, s));
                reculActuel = Mathf.Max(0.05f, Vector3.Distance(vise, oeil));
                r.SetPositionAndRotation(vise, RotationDeVue(vise - oeil));
                return;
            }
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
                if (!vueJoueur) angle = Mathf.MoveTowards(angle, angleCible, vitesseOrbite * Time.deltaTime);
                if (vueJoueur ? Glissement >= 1f : Mathf.Approximately(angle, angleCible))
                {
                    etat = Etat.Nettoyage;
                    PoserLimites();
                }
                else
                {
                    distance = vueJoueur ? 0f : centreZone.x;
                    hauteur = vueJoueur ? 0f : centreZone.y;
                }
            }
            OrienterRepere();

            var souris = Mouse.current;
            bool clic = etat == Etat.Nettoyage && souris != null && souris.leftButton.isPressed;

            // La brosse : posée sur le poil au point visé, poils vers le cheval, qui oscille pendant qu'on brosse. Sur le modèle animé, elle se pose sur
            // la peau (le premier point du corps derrière le point visé, vu du côté de la caméra) et couche les mèches qu'elle touche ; sinon, sur le plan
            // de la partie.
            if (brosse)
            {
                Vector3 pose = Repere.TransformPoint(profondeurEau, hauteur, distance), horsDuPoil = -Repere.right;
                bool surLaPeau = false;
                if (vueJoueur)
                {
                    surLaPeau = SurLaPeau(out var peau, out var normalePeau);
                    // La brosse ne quitte pas le cheval : hors de la peau, elle glisse le long du bord (on garde l'ancienne hauteur, ou l'ancienne
                    // distance, ou les deux).
                    if (!surLaPeau && aDernierSurPeau && etat == Etat.Nettoyage)
                    {
                        float h = hauteur;
                        hauteur = dernierSurPeau.y;
                        surLaPeau = SurLaPeau(out peau, out normalePeau);
                        if (!surLaPeau)
                        {
                            distance = dernierSurPeau.x;
                            hauteur = h;
                            surLaPeau = SurLaPeau(out peau, out normalePeau);
                        }
                        if (!surLaPeau)
                        {
                            hauteur = dernierSurPeau.y;
                            surLaPeau = SurLaPeau(out peau, out normalePeau);
                        }
                    }
                    if (surLaPeau)
                    {
                        if (etat == Etat.Nettoyage)
                        {
                            dernierSurPeau = new Vector2(distance, hauteur);
                            aDernierSurPeau = true;
                        }
                        pose = peau;
                        horsDuPoil = normalePeau;
                    }
                }
                Quaternion tourne = Quaternion.LookRotation(-horsDuPoil, Repere.up);
                if (clic) tourne *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 18f) * 6f);
                brosse.transform.SetPositionAndRotation(pose + horsDuPoil * (vueJoueur ? 0.15f * brosse.LongueurMiniJeu : 0.05f * echelleBrosse), tourne);
                bool frotte = clic && (surLaPeau || !vueJoueur);
                // Le bruit des poils suit la vitesse de la brosse sur la peau.
                brosse.Frotter(frotte && frottaitDeja ? (pose - dernierPointFrotte) / Mathf.Max(Time.deltaTime, 1e-4f) : Vector3.zero);
                frottaitDeja = frotte;
                dernierPointFrotte = pose;
                EnFrottement = frotte;
                BrosseSurLaPeau = surLaPeau;
                PointFrotte = pose;
                if (vueJoueur)
                {
                    if (frotte) modelePelage.Coucher(ZoneDe(parties[courante]), pose, brosse.RayonPoils, (pose - Repere.TransformPoint(PositionCadrage)).normalized);
                    if (clic) AvancerBrossage();
                }
                else if (clic) BrosserPlan(new Vector2(distance, hauteur), Time.deltaTime, Repere.TransformPoint(-0.5f, hauteur, distance), pose);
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

        // La peau sous le point visé (distance, hauteur) : là où le regard du joueur, de ses yeux à ce point, touche le cheval.
        bool SurLaPeau(out Vector3 peau, out Vector3 normale)
        {
            Vector3 oeil = Repere.TransformPoint(PositionCadrage);
            return modelePelage.Contact(oeil, Repere.TransformPoint(0f, hauteur, distance) - oeil, 4f, out peau, out normale);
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
            return total / (nz * ny * secondesParCase);
        }

        // Le jet frappe le point « plan » depuis « dt » secondes : le poil se mouille, les cases près de lui se nettoient ; la saleté de la partie baisse avec la part de cases nettoyées.
        void Arroser(Vector2 plan, float dt, Vector3 buse, Vector3 vise)
        {
            int zone = ZoneLavee(parties[courante]);
            salissure.Mouiller(zone, mouilleParSeconde * dt);
            // La boue part exactement où le jet la frappe (un trou dans sa texture).
            salissure.Nettoyer(zone, buse, (vise - buse).normalized, rayonJet);
            // Sur le vrai corps, c'est ce qui a vraiment été lavé qui compte (les cases d'un rectangle compteraient aussi le vide autour du cheval).
            if (salissure.AvecPeau)
            {
                if (!flancPrepare)
                {
                    flancPrepare = true;
                    salissure.PreparerLavage(zone, angleCible < 90f ? -1 : 1, Repere.TransformPoint(PositionCadrage));
                }
                if (salissure.PartLavee() >= partALaverDuFlanc) PartieFinie(parties[courante]);
                return;
            }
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
            int zonePelage = ZoneDe(parties[courante]);
            pelage.Brosser(zonePelage, buse, (vise - buse).normalized, rayonJet);
            float avancement = AvancerLesCases(plan, dt);
            bool fait = avancement >= 0.97f;
            pelage.Fixer(zonePelage, fait ? 0f : quantiteDepart * (1f - avancement));
            if (fait) PartieFinie(parties[courante]);
        }

        // Sur le modèle animé, la partie avance avec ce qu'on voit partir : la part des mèches visibles qui sont couchées ; finie à `PartFinie` de la brosse.
        // Une zone se brosse en deux parties (une de chaque côté) : son emmêlement baisse de moitié par côté.
        void AvancerBrossage()
        {
            int zonePelage = ZoneDe(parties[courante]);
            float avancement = Mathf.Min(1f, modelePelage.Avancement / brosse.PartFinie);
            int total = 0, faites = 0;
            for (int i = 0; i < parties.Length; i++)
                if (ZoneDe(parties[i]) == zonePelage)
                {
                    total++;
                    if (i < courante) faites++;
                }
            pelage.Fixer(zonePelage, debutZones[zonePelage] * (1f - (faites + avancement) / Mathf.Max(1, total)));
            if (avancement >= 1f) PartieFinie(parties[courante]);
        }

        // La zone dont le dernier côté vient d'être brossé : elle passe à 0 (brossée) une fois ses mèches couchées (fin de la pause, ou sortie du mini-jeu).
        int zoneAFinir = -1;

        void FinirLaZone()
        {
            if (zoneAFinir < 0 || !pelage) return;
            pelage.Fixer(zoneAFinir, 0f);
            pelage.Degeler(zoneAFinir);
            zoneAFinir = -1;
        }

        // Reste-t-il une partie de cette zone après la partie en cours (son autre côté) ?
        bool ZoneAFinirPlusTard(int zonePelage)
        {
            for (int i = courante + 1; i < parties.Length; i++)
                if (ZoneDe(parties[i]) == zonePelage) return true;
            return false;
        }

        void PartieFinie(int partie)
        {
            if (brosse)
            {
                // La zone n'est brossée qu'une fois ses deux côtés faits : avant, ce qu'on voit de l'autre côté reste comme il est (figé).
                int zonePelage = ZoneDe(partie);
                bool derniereDeLaZone = !ZoneAFinirPlusTard(zonePelage);
                if (vueJoueur)
                {
                    // Tout ce qui reste de ce côté (de la zone entière à son dernier côté) se couche, avec l'animation ; la zone passe à 0 après, à la fin
                    // de la pause : rien ne disparaît d'un coup.
                    modelePelage.FinirPartie(zonePelage, Repere.TransformPoint(PositionCadrage), derniereDeLaZone);
                    if (derniereDeLaZone) zoneAFinir = zonePelage;
                }
                else if (derniereDeLaZone)
                {
                    pelage.Fixer(zonePelage, 0f);
                    pelage.Degeler(zonePelage);
                }
            }
            else
            {
                // Le corps n'est propre qu'une fois ses deux flancs lavés.
                int zone = ZoneLavee(partie);
                bool resteUnFlanc = false;
                for (int i = courante + 1; i < parties.Length; i++) resteUnFlanc |= ZoneLavee(parties[i]) == zone;
                if (!resteUnFlanc)
                {
                    salissure.Frotter(zone, 1f);
                    salissure.Degeler(zone);
                }
            }
            etat = Etat.Pause;
            debutPause = Time.time;
            Debit(jet, 0f);
            Debit(filets, 0f);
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
                brosse.Taire();
                brosse.transform.localScale = echelleBrosseInitiale;
                brosse.Sortir(mains);
                brosse = null;
            }
            EnFrottement = false;
            frottaitDeja = false;
            modelePelage = null;
            vueJoueur = false;
            Retablir();
            // Parti en cours de partie : ce qui reste de saleté s'affiche de nouveau partout, selon sa quantité.
            // (Pelage : toutes les zones, une zone brossée d'un seul côté reste figée jusqu'à son autre côté.)
            FinirLaZone();
            if (pelage)
                for (int z = 0; z < Pelage.Zones; z++) pelage.Degeler(z);
            else if (salissure && parties.Length > 0 && courante < parties.Length) salissure.Degeler(ZoneLavee(parties[courante]));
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
                FinirLaZone();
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

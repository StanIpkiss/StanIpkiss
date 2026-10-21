using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le panier à œufs, en fil de fer : un objet du joueur (inventaire). En main, il est tenu en bas à gauche
    // de l'écran ; avec lui, [E] devant les nids d'un poulailler lance le ramassage (RamassageOeufs).
    // On le pose au sol [G] (il garde ses œufs) et on le reprend avec [E].
    public class Panier : ObjetTenu
    {
        [Header("Stockage")]
        [Tooltip("Nombre d'œufs qu'il contient au maximum.")]
        [SerializeField, Min(1)] int contenance = 6;

        [Tooltip("Les œufs visibles dans le panier, affichés selon le nombre d'œufs (dans l'ordre).")]
        [SerializeField] GameObject[] oeufsVisibles;
        [Tooltip("Centre de l'ouverture : là où doit arriver l'œuf.")]
        [SerializeField] Transform ouverture;
        [Tooltip("Rayon de l'ouverture (m) : un œuf lâché au-dessus tombe dedans.")]
        [SerializeField] float rayonOuverture = 0.12f;
        [Tooltip("Position pendant le ramassage des œufs, par rapport à la caméra penchée sur le nid : plus près, " +
                 "pour rester visible au-dessus de la paille.")]
        [SerializeField] Vector3 positionRamassage = new Vector3(-0.2f, -0.1f, 0.45f);
        [Tooltip("Secondes pour passer d'une position à l'autre.")]
        [SerializeField] float dureeApproche = 0.3f;

        [Header("Arrivée d'un œuf")]
        [Tooltip("Secondes pour qu'un œuf posé arrive à sa place dans le panier (vol en courbe, puis il s'y pose).")]
        [SerializeField, Min(0.05f)] float dureeArrivee = 0.6f;
        [Tooltip("Hauteur (m) au-dessus de sa place d'où l'œuf descend doucement s'y poser.")]
        [SerializeField] float hauteurPose = 0.07f;
        [Tooltip("Le panier s'enfonce un peu sous l'œuf qui se pose (m), puis revient en oscillant.")]
        [SerializeField] float enfoncement = 0.012f;

        [Header("Œufs qui bougent (panier en main)")]
        [Tooltip("Balancement du panier quand on marche (1 = normal, 0 = aucun).")]
        [SerializeField, Min(0f)] float balancementMarche = 1f;
        [Tooltip("Glissement des œufs (m) par m/s² d'accélération du panier au-delà de l'adhérence : plus haut, ils bougent plus.")]
        [SerializeField, Min(0f)] float sensibiliteOeufs = 0.004f;
        [Tooltip("Adhérence : en dessous de cette accélération (m/s²), les œufs ne glissent pas (le balancement de la marche " +
                 "ne les fait pas partir ; démarrer, s'arrêter ou tourner vite, si).")]
        [SerializeField, Min(0f)] float adherenceOeufs = 3f;
        [Tooltip("Glissement maximal d'un œuf sur les côtés (m), pour qu'il reste dans le panier.")]
        [SerializeField, Min(0f)] float glissementMaxOeufs = 0.02f;
        [Tooltip("Un œuf ne décolle que si le panier redescend plus vite que ça (m/s²) : une secousse franche, pas chaque pas.")]
        [SerializeField, Min(0f)] float seuilSautOeufs = 6f;
        [Tooltip("Hauteur maximale d'un petit saut d'œuf (m).")]
        [SerializeField, Min(0f)] float sautMaxOeufs = 0.012f;
        [Tooltip("Degrés dont l'œuf roule par centimètre glissé.")]
        [SerializeField, Min(0f)] float roulisOeufs = 8f;
        [Tooltip("Raideur du ressort qui ramène l'œuf à sa place : plus haut, il revient plus vite.")]
        [SerializeField, Min(1f)] float raideurOeufs = 120f;
        [Tooltip("Freinage de l'œuf qui revient à sa place : 1 = il revient d'un seul mouvement, sans rebondir ; " +
                 "plus bas, il fait de petits allers-retours.")]
        [SerializeField, Range(0.1f, 1.5f)] float freinageOeufs = 0.85f;

        [Header("Test")]
        [Tooltip("Coché : le panier contient « Oeufs Test » œufs, au lancement et à chaque modification en Play.")]
        [SerializeField] bool remplirPourTester;
        [Tooltip("Nombre d'œufs mis dans le panier pour tester (au plus sa contenance).")]
        [SerializeField, Min(0)] int oeufsTest = 6;

        // Tous les paniers (en main, rangés ou posés).
        static readonly List<Panier> tous = new List<Panier>();
        public static IReadOnlyList<Panier> Tous => tous;

        public override TypeObjet Type => TypeObjet.Panier;
        public override string Nom => "le panier";
        // Les œufs arrivés dans le panier (ceux encore en route n'y sont pas, mais leur place est gardée).
        public int Oeufs { get; private set; }
        public int Contenance => contenance;
        // Places encore libres, en comptant les œufs en route.
        public int Places => contenance - Oeufs - arrivees.Count;
        public bool Plein => Places <= 0;
        public Vector3 Ouverture => ouverture ? ouverture.position : transform.position;

        // Ce qu'il occupe dans le monde (fil de fer et œufs visibles) : sert à savoir si on vise le panier.
        public Bounds Bornes
        {
            get
            {
                var bornes = new Bounds(Ouverture, Vector3.zero);
                foreach (var rendu in GetComponentsInChildren<Renderer>()) bornes.Encapsulate(rendu.bounds);
                return bornes;
            }
        }
        public float RayonOuverture => rayonOuverture;

        // Vrai pendant le ramassage : il vient à sa position de ramassage (0 = en main, 1 = ramassage).
        public bool AuRamassage { get; set; }
        float poidsRamassage;

        protected override void Awake()
        {
            base.Awake();
            tous.Add(this);
            PreparerOeufs();
            Afficher();
        }

        // La place de repos de chaque œuf visible, et son ressort (chacun un peu différent : ils ne bougent pas tous
        // ensemble). Aussi appelé avant Awake : une copie faite d'un prefab inactif n'a pas encore eu son Awake.
        void PreparerOeufs()
        {
            if (ressorts != null) return;
            repos = new (Vector3, Quaternion)[oeufsVisibles.Length];
            ressorts = new Ressort[oeufsVisibles.Length];
            for (int i = 0; i < oeufsVisibles.Length; i++)
            {
                if (oeufsVisibles[i]) repos[i] = (oeufsVisibles[i].transform.localPosition, oeufsVisibles[i].transform.localRotation);
                ressorts[i].souplesse = Random.Range(0.75f, 1.25f);
            }
        }

        void OnDestroy() => tous.Remove(this);

        void Start()
        {
            if (remplirPourTester) RestaurerOeufs(oeufsTest);
        }

        // Test : modifié dans l'inspecteur en Play, appliqué à l'image suivante (afficher des objets est interdit ici).
        bool testAAppliquer;
        void OnValidate()
        {
            if (Application.isPlaying && remplirPourTester) testAAppliquer = true;
        }

        void Update()
        {
            if (!testAAppliquer) return;
            testAAppliquer = false;
            RestaurerOeufs(oeufsTest);
        }

        // Un nouvel exemplaire, vide et rangé : une copie de ce panier.
        public Panier Copier()
        {
            var copie = Instantiate(this);
            copie.name = "Panier";
            copie.Oeufs = 0;
            copie.Afficher();
            copie.Ranger();
            return copie;
        }

        // ───── Arrivée des œufs ─────

        // Les œufs en route vers le panier, dans l'ordre d'arrivée (chacun vers la place suivante).
        readonly List<Transform> arrivees = new List<Transform>();
        // 1 quand un œuf vient de se poser, retombe à 0 : le panier s'enfonce et oscille.
        float secousse;

        // Un œuf (celui du nid, ou ramassé par terre) vient se ranger dans le panier : il vole en courbe jusqu'au-dessus
        // de sa place, s'y pose doucement, puis l'œuf du panier prend le relais. Faux si le panier est plein.
        public bool Recevoir(GameObject oeuf)
        {
            if (Plein) return false;
            foreach (var collider in oeuf.GetComponentsInChildren<Collider>()) collider.enabled = false;
            arrivees.Add(oeuf.transform);
            StartCoroutine(Arriver(oeuf.transform));
            return true;
        }

        System.Collections.IEnumerator Arriver(Transform oeuf)
        {
            Vector3 depart = oeuf.position;
            Quaternion rotationDepart = oeuf.rotation;
            // Le vol (jusqu'au-dessus de sa place) prend les deux tiers du temps, la pose le reste.
            const float PartVol = 0.65f;
            for (float t = 0f; t < 1f && arrivees.Contains(oeuf); t += Time.deltaTime / dureeArrivee)
            {
                // Sa place suit le panier, qui bouge avec la caméra.
                PlaceDe(Oeufs + arrivees.IndexOf(oeuf), out Vector3 place, out Quaternion rotation);
                Vector3 dessus = place + transform.up * hauteurPose;
                if (t < PartVol)
                {
                    // Courbe douce : il monte un peu en partant, ralentit en arrivant au-dessus de sa place.
                    float u = Mathf.SmoothStep(0f, 1f, t / PartVol);
                    Vector3 sommet = (depart + dessus) / 2f + Vector3.up * 0.06f;
                    oeuf.position = (1f - u) * (1f - u) * depart + 2f * (1f - u) * u * sommet + u * u * dessus;
                    oeuf.rotation = Quaternion.Slerp(rotationDepart, rotation, u);
                }
                else
                {
                    // Il descend se poser, de moins en moins vite, avec un tout petit rebond.
                    float u = (t - PartVol) / (1f - PartVol);
                    float descente = 1f - Mathf.Pow(1f - u, 3f) + Mathf.Sin(u * Mathf.PI) * 0.08f;
                    oeuf.position = Vector3.LerpUnclamped(dessus, place, descente);
                    oeuf.rotation = rotation;
                }
                yield return null;
            }
            Installer(oeuf);
        }

        // L'œuf est à sa place : celui du panier le remplace, et le panier accuse le petit poids.
        void Installer(Transform oeuf)
        {
            if (!arrivees.Remove(oeuf)) return;
            if (oeuf) Destroy(oeuf.gameObject);
            Oeufs = Mathf.Min(Oeufs + 1, contenance);
            Afficher();
            secousse = 1f;
            // Il bouscule un peu ceux qui sont déjà là.
            for (int i = 0; i < Oeufs - 1 && i < ressorts.Length; i++)
            {
                Vector2 pousse = Random.insideUnitCircle * 0.25f;
                ressorts[i].vitesse += new Vector3(pousse.x, 0.15f, pousse.y);
            }
        }

        // Où se pose l'œuf numéro « index » : à la place de l'œuf visible du panier (pivot de l'œuf : sous lui).
        void PlaceDe(int index, out Vector3 position, out Quaternion rotation)
        {
            if (index >= 0 && index < oeufsVisibles.Length && oeufsVisibles[index])
            {
                // Sa place de repos (pas là où l'œuf visible bouge en ce moment).
                rotation = transform.rotation * repos[index].rotation;
                // L'œuf qui vole a son pivot sous la coquille (à 3 cm du centre), l'œuf visible au centre.
                position = transform.TransformPoint(repos[index].position) - rotation * Vector3.up * 0.03f;
                return;
            }
            rotation = transform.rotation;
            position = Ouverture;
        }

        // Rangé ou caché en plein vol : les œufs en route arrivent tout de suite.
        void FinirArrivees()
        {
            foreach (var oeuf in arrivees.ToArray()) Installer(oeuf);
        }

        // Un œuf sort du panier (vendu) : faux s'il n'y en a plus.
        public bool RetirerOeuf()
        {
            if (Oeufs <= 0) return false;
            Oeufs--;
            Afficher();
            return true;
        }

        // Sauvegarde : les œufs qu'il contenait.
        public void RestaurerOeufs(int nombre)
        {
            Oeufs = Mathf.Clamp(nombre, 0, contenance);
            Afficher();
        }

        void Afficher()
        {
            for (int i = 0; i < oeufsVisibles.Length; i++)
                if (oeufsVisibles[i]) oeufsVisibles[i].SetActive(i < Oeufs);
        }

        // ───── Inventaire, sol ─────

        public override string Decrire(Mains mains, out bool peutAgir)
        {
            string texte = base.Decrire(mains, out peutAgir);
            return peutAgir ? $"{texte} ({Oeufs}/{contenance} œufs)" : texte;
        }

        // Dans les mains : tenu devant la caméra, il la suit (aussi pendant le ramassage).
        public override void Sortir(Mains mains)
        {
            poidsRamassage = 0f;
            AuRamassage = false;
            CalmerLesOeufs();
            base.Sortir(mains);
        }

        void LateUpdate()
        {
            if (!EnMain) return;
            poidsRamassage = Mathf.MoveTowards(poidsRamassage, AuRamassage ? 1f : 0f, Time.deltaTime / Mathf.Max(dureeApproche, 0.0001f));
            secousse = Mathf.MoveTowards(secousse, 0f, Time.deltaTime / 0.45f);
            SuivreLaMarche();
            PlacerEnMain();
            BougerLesOeufs();
        }

        // ───── Marche ─────

        // L'allure du porteur (0 à l'arrêt, 1 en courant), lue sur le déplacement de la caméra qui tient le panier.
        Vector3 positionPorteurPrecedente;
        bool porteurSuivi;
        float allure, phasePas;

        void SuivreLaMarche()
        {
            Vector3 porteur = transform.parent ? transform.parent.position : transform.position;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 deplacement = porteurSuivi ? porteur - positionPorteurPrecedente : Vector3.zero;
            positionPorteurPrecedente = porteur;
            porteurSuivi = true;
            float vitesse = new Vector2(deplacement.x, deplacement.z).magnitude / dt;
            allure = Mathf.Lerp(allure, Mathf.Clamp01(vitesse / 5f), 1f - Mathf.Exp(-8f * dt));
            phasePas += allure * dt * 9f;
        }

        // Tenu devant la caméra, il se balance au rythme des pas. Pendant le ramassage, la caméra plonge sur le nid :
        // le panier se redresse (presque droit dans le monde) pour qu'on voie dedans. Un œuf qui se pose l'enfonce
        // un peu, il revient en oscillant doucement.
        protected override void PlacerEnMain()
        {
            float s = Mathf.SmoothStep(0f, 1f, poidsRamassage);
            float age = 1f - secousse;
            float oscillation = secousse * secousse * Mathf.Cos(age * Mathf.PI * 3f);
            // Surtout de haut en bas (le pas), à peine sur les côtés.
            float marche = allure * balancementMarche * (1f - s);
            Vector3 balancement = new Vector3(Mathf.Cos(phasePas) * 0.005f, -Mathf.Abs(Mathf.Sin(phasePas)) * 0.016f, 0f) * marche;
            transform.localPosition = Vector3.Lerp(positionEnMain, positionRamassage, s) + balancement + Vector3.down * enfoncement * oscillation;
            transform.localRotation = Quaternion.Euler(Mathf.Lerp(15f, -55f, s), 0f, oscillation * 3f + Mathf.Cos(phasePas) * 1.5f * marche);
        }

        // ───── Les œufs bougent ─────

        // Le ressort d'un œuf : son décalage par rapport à sa place (m, repère du panier) et sa vitesse.
        struct Ressort
        {
            public Vector3 decalage, vitesse;
            public float souplesse;
        }

        (Vector3 position, Quaternion rotation)[] repos;
        Ressort[] ressorts;
        Vector3 positionPrecedente, vitessePrecedente;
        bool mouvementSuivi;

        // Les œufs frottent sur le fond : tant que le panier bouge doucement (la marche), ils restent en place. Une
        // accélération franche les fait glisser à l'opposé (en arrière quand on part, en avant quand on s'arrête,
        // sur le côté quand on tourne vite), une secousse vers le bas les fait décoller un peu ; ils roulent en
        // glissant, puis reviennent à leur place d'un mouvement freiné.
        Vector3 accelerationLissee;

        void BougerLesOeufs()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 vitesse = mouvementSuivi ? (transform.position - positionPrecedente) / dt : Vector3.zero;
            Vector3 acceleration = mouvementSuivi ? Vector3.ClampMagnitude((vitesse - vitessePrecedente) / dt, 40f) : Vector3.zero;
            positionPrecedente = transform.position;
            vitessePrecedente = vitesse;
            mouvementSuivi = true;
            // Lissée : les à-coups d'une image à l'autre ne font pas trembler les œufs.
            accelerationLissee = Vector3.Lerp(accelerationLissee, acceleration, 1f - Mathf.Exp(-20f * dt));

            // Repère du panier : X à droite, Y vers le haut, Z vers l'avant.
            Vector3 locale = transform.InverseTransformDirection(accelerationLissee);
            Vector3 horizontale = new Vector3(locale.x, 0f, locale.z);
            Vector3 glisse = horizontale.normalized * Mathf.Max(0f, horizontale.magnitude - adherenceOeufs);
            float decolle = Mathf.Max(0f, -locale.y - seuilSautOeufs);
            Vector3 cible = Vector3.ClampMagnitude(-glisse * sensibiliteOeufs, glissementMaxOeufs)
                            + Vector3.up * Mathf.Min(decolle * sensibiliteOeufs, sautMaxOeufs);
            for (int i = 0; i < oeufsVisibles.Length && i < Oeufs; i++)
            {
                if (!oeufsVisibles[i]) continue;
                ref var r = ref ressorts[i];
                float raideur = raideurOeufs * r.souplesse;
                // Freinage 1 = amortissement critique (retour sans rebond).
                float amortissement = 2f * Mathf.Sqrt(raideur) * freinageOeufs;
                r.vitesse += ((cible * r.souplesse - r.decalage) * raideur - r.vitesse * amortissement) * dt;
                r.decalage += r.vitesse * dt;
                // Il reste dans le panier : pas plus loin que le glissement max, jamais sous le fond.
                Vector3 aPlat = Vector3.ClampMagnitude(new Vector3(r.decalage.x, 0f, r.decalage.z), glissementMaxOeufs);
                r.decalage = aPlat + Vector3.up * Mathf.Clamp(r.decalage.y, 0f, sautMaxOeufs);
                var oeuf = oeufsVisibles[i].transform;
                oeuf.localPosition = repos[i].position + r.decalage;
                // Il roule dans le sens où il glisse.
                float cm = 100f * roulisOeufs;
                oeuf.localRotation = Quaternion.Euler(r.decalage.z * cm, 0f, -r.decalage.x * cm) * repos[i].rotation;
            }
        }

        // Posé ou rangé : les œufs reprennent leur place, le prochain mouvement repart de zéro.
        void CalmerLesOeufs()
        {
            mouvementSuivi = porteurSuivi = false;
            allure = 0f;
            accelerationLissee = Vector3.zero;
            PreparerOeufs();
            for (int i = 0; i < oeufsVisibles.Length; i++)
            {
                ressorts[i].decalage = ressorts[i].vitesse = Vector3.zero;
                if (!oeufsVisibles[i]) continue;
                oeufsVisibles[i].transform.localPosition = repos[i].position;
                oeufsVisibles[i].transform.localRotation = repos[i].rotation;
            }
        }

        // Rangé dans l'inventaire : caché, il garde ses œufs (ceux en route arrivent tout de suite).
        public override void Ranger()
        {
            FinirArrivees();
            CalmerLesOeufs();
            base.Ranger();
        }

        public override void PoserA(Vector3 position, float rotationY)
        {
            CalmerLesOeufs();
            base.PoserA(position, rotationY);
        }
    }
}

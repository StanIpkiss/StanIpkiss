using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch
{
    // La crinière du modèle animé du cheval réagit aux mouvements (prefab Chevaux/ChevalModele). Dans Blender, la crinière a reçu de petites
    // chaînes d'os (4 depuis le 2026-10-27 au soir : `Crins_<G|D>_<nn>_1.._4` le long de l'encolure, `Toupet_<G|D>_1.._4` sur le front ; script
    // Horses/Scripts/os_criniere.py) : enfants des os du cou et de la tête, sans courbe dans les clips. Ce script les fait balancer : chaque
    // bout d'os est une petite masse qui garde son élan (Verlet), rappelée vers sa position de repos par un ressort, tirée par la gravité,
    // freinée ; elle ne rentre pas dans l'encolure (jamais plus près de l'axe du cou qu'au repos, à `marge` près).
    //  - `raideur` : force du rappel vers la pose de repos (0 = molle, 1 = raide) ; `amortissement` : freinage du balancement ;
    //  - `gravite` : part de la gravité (la pose de repos pend déjà : un peu suffit) ; `traine` : part du déplacement du cheval que les
    //    mèches n'ont pas suivi (elles flottent vers l'arrière au galop).
    // Le toupet a sa propre raideur (des mèches plus courtes). Tourne après l'Animator (LateUpdate), en sous-pas de 1/60 s.
    public class RessortsCrins : MonoBehaviour
    {
        // Comme des cheveux (Benjamin, 2026-10-27 : « trop rigide ; elles ont un poids, une collision ») : rappel faible, vrai poids, grand
        // débattement ; c'est la collision avec l'encolure (`marge` 0) qui les tient, pas la raideur.
        // Historique : 0,18 / 0,28 / 0,3 / 0,25 / 0,03 / 35° / marge 12 % (traversait le corps) ; puis 0,3 / 0,4 / 0,4 / 0,15 / 0,01 / 15° (trop raide).
        // Valeurs par défaut = celles réglées par Benjamin sur le prefab ChevalModele (2026-10-28, crinière tombante, une chaîne par mèche).
        [SerializeField, Range(0f, 1f)] float raideur = 0.282f;
        [SerializeField, Range(0f, 1f)] float raideurToupet = 0.092f;
        [SerializeField, Range(0f, 1f)] float amortissement = 0.092f;
        [SerializeField, Range(0f, 1f)] float gravite = 1f;
        [SerializeField, Range(0f, 0.5f)] float traine = 0.051f;
        [Tooltip("Écart maximal (degrés) d'un os de mèche de l'encolure par rapport à sa pose de repos.")]
        [SerializeField, Range(2f, 90f)] float angleMax = 70f;
        [Tooltip("Écart maximal (degrés) d'un os du toupet (sur le front : pas de protection contre la tête).")]
        [SerializeField, Range(2f, 90f)] float angleMaxToupet = 20f;
        [Tooltip("Marge (fraction de la distance de repos) que les mèches peuvent prendre vers l'axe du cou avant d'être repoussées (0 : jamais plus près qu'au repos).")]
        [SerializeField, Range(0f, 0.5f)] float marge = 0f;
        [Tooltip("Au-delà de ce déplacement (m) en une image, le cheval a été téléporté : la crinière repart de sa pose de repos.")]
        [SerializeField] float teleportation = 2f;
        [Header("Collision avec la peau")]
        [Tooltip("Épaisseur (m) gardée entre les mèches et la vraie peau du cheval (encolure, garrot, épaules, tête) : le maillage des mèches est plus large que leurs os. " +
                 "Une mèche plus près qu'au repos ne s'enfonce jamais plus que là.")]
        [SerializeField, Range(0f, 0.1f)] float epaisseur = 0.03f;
        [Tooltip("Frottement contre la peau (0 : la mèche glisse librement le long du cou ; 1 : elle s'arrête net au contact).")]
        [SerializeField, Range(0f, 1f)] float frottement = 0.729f;
        [Tooltip("Adhérence (m par pas de 1/60 s) : posée contre la peau, une mèche qui glisse de moins que ça reste en place (0 : aucune ; plus grand, il faut un plus gros mouvement pour la décoller).")]
        [SerializeField, Range(0f, 0.02f)] float adherence = 0.0026f;
       [Tooltip("Part du rappel vers la forme de Blender que garde la moitié basse de chaque mèche (1 : comme la racine, raide ; 0,1 : elle pend sous son poids).")]
        [SerializeField, Range(0f, 1f)] float raideurPointe = 0.161f;
        [Tooltip("De combien de degrés une mèche peut se plier à sa jointure (entre ses deux os) en plus de son pli au repos. Au-delà, son maillage se replie " +
                 "et coupe dans le garrot (mesuré : pliée de 113° au galop, 13 cm dans le corps).")]
        [SerializeField, Range(5f, 120f)] float pliMax = 33.8f;
        [Header("Coût (LOD de la physique)")]
        [Tooltip("Au-delà de cette distance (m) à la caméra, ou quand la crinière n'est pas à l'écran, plus de physique : les mèches gardent la forme de Blender et suivent " +
                 "l'animation. Depuis la crinière à une chaîne par mèche (264 os, 2026-10-28), la physique coûte ~6 ms par cheval dans l'éditeur.")]
        [SerializeField, Range(2f, 60f)] float distancePhysique = 12f;
        [Tooltip("Sous-pas de 1/60 s au plus par image. Quand le jeu ralentit, la physique ne rattrape pas tout son retard (sinon elle le ralentit encore : ça s'emballe).")]
        [SerializeField, Range(1, 6)] int sousPasMax = 2;

        const float Pas = 1f / 60f;
        // La peau proche de chaque mèche : ses 32 triangles les plus proches, rechoisis toutes les 12 images ou dès que sa pointe a bougé de 8 cm (les os à tour de rôle).
        const int TrianglesProches = 16, RafraichirTous = 12;
        // Passes « longueur de l'os puis peau » par os et par pas (3 jusqu'au 2026-10-28 ; au repos presque toutes les mèches touchent le cou et les font toutes).
        const int PassesCollision = 2;
        int imageCrins;
        // Une mèche reste au moins à 1 cm de son côté de la crête.
        const float MargeCote = 0.01f;

        class Os
        {
            public Transform t;
            public Quaternion reposLocal;
            public Vector3 axeLocal;          // direction de l'os dans son repère (vers son bout)
            public float longueurLocale;
            public Vector3 bout, boutAvant;   // la masse au bout de l'os (monde) et sa position au pas d'avant
            public bool toupet;
            public float minimumCou;          // distance mini à l'axe du cou de cette image (celle de la VRAIE pose de repos, os d'avant compris)
            // La peau autour du bout et du milieu de l'os : ses triangles proches (choisis à la pose de repos) et la distance à garder à cette image
            // (l'épaisseur, ou moins si la pose de repos est déjà plus près).
            public int[] voisinsBout, voisinsMilieu;
            // Les quelques triangles les plus proches de la pointe et du milieu, là où ils sont (rafraîchis toutes les `RafraichirTous` images).
            public int[] prochesBout, prochesMilieu;
            public Vector3 lieuProches;       // où était la pointe quand ses triangles proches ont été choisis
            public Quaternion pliRepos = Quaternion.identity;   // deuxième os : sa direction par rapport au premier, à la pose de repos de cette image
            public float cote;                // le côté de l'encolure où pend la mèche (-1 gauche, +1 droite ; 0 : le toupet, sur le front)
            public Vector3 teteAvant;         // la racine de l'os au pas d'avant (l'adhérence se mesure par rapport à elle)
           public float gardeBout, gardeMilieu;
            // Jusqu'où va vraiment la mèche le long de cet os, en longueurs d'os (le maillage dépasse le bout de l'os : 1,25 = un quart de plus) :
            // c'est cette pointe-là qui ne doit pas entrer dans le corps (mesuré : la pointe d'une mèche du garrot, à 25 cm le long d'un os plus court).
            public float portee = 1f;
            // La pose calculée sans toucher aux Transform pendant l'image (2026-10-28 : 264 os, écrire une rotation puis relire une position forçait
            // Unity à recalculer les enfants à chaque fois, l'essentiel des ~6 ms) : écrite une seule fois à la fin de l'image.
            public Vector3 posLocale;                         // position de l'os dans son parent
            public Quaternion local, rot;                     // rotation locale courante, rotation monde courante
            public Vector3 teteRepos, boutRepos;              // la pose de repos de cette image (sur le cou animé)
            public Quaternion rotRepos;
            public float echelle = 1f;
            public Quaternion rotParentChaine;                // (premier os) rotation monde de l'os du cou qui porte la chaîne
            public Vector3 queue;                             // le bout réel de l'os tel qu'il est orienté (= racine de l'os suivant)
        }

        readonly List<Os[]> chaines = new List<Os[]>();
        PeauCorps peau, mailleCrins;
        SkinnedMeshRenderer renduCrins;
        // Le banc : les contacts avec la peau à la dernière image, et le temps de calcul (ms).
        public int Contacts { get; private set; }
        public float DureeMs { get; private set; }
        // Le banc : le temps (ms) de chaque partie de la dernière image : peau du corps, préparation, simulation, écriture des os.
        public Vector4 Parties { get; private set; }
        public bool AvecPeau => peau != null;
        Transform[] axeCou;                   // neck_1, neck_2, head : la ligne que les mèches ne traversent pas
        Vector3 positionAvant;
        float reste;
        bool pret;

        public int NombreDeChaines => chaines.Count;

        void Awake()
        {
            var tous = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) tous[t.name] = t;
            if (!tous.TryGetValue("neck_1", out var n1) || !tous.TryGetValue("neck_2", out var n2) || !tous.TryGetValue("head", out var tete)) return;
            axeCou = new[] { n1, n2, tete };
            foreach (var kv in tous)
            {
                if (!kv.Key.EndsWith("_1") || !(kv.Key.StartsWith("Crins_") || kv.Key.StartsWith("Toupet_"))) continue;
                string base_ = kv.Key.Substring(0, kv.Key.Length - 2);
                // La chaîne : _1, _2, ... tant qu'ils existent (2 os jusqu'au 2026-10-27, 4 depuis : os_criniere.py, OS_PAR_CHAINE).
                var lesOs = new List<Transform> { kv.Value };
                while (tous.TryGetValue($"{base_}_{lesOs.Count + 1}", out var suivant)) lesOs.Add(suivant);
                if (lesOs.Count < 2) continue;
                bool toupet = kv.Key.StartsWith("Toupet_");
                var chaine = new Os[lesOs.Count];
                for (int j = 0; j < lesOs.Count; j++)
                {
                    // Chaque os va jusqu'au suivant (connectés) ; le dernier a la même longueur et prolonge l'avant-dernier.
                    Vector3 dir = j + 1 < lesOs.Count ? lesOs[j + 1].localPosition : Quaternion.Inverse(lesOs[j].localRotation) * lesOs[j].localPosition;
                    float longueur = (j + 1 < lesOs.Count ? lesOs[j + 1].localPosition : lesOs[j].localPosition).magnitude;
                    chaine[j] = new Os { t = lesOs[j], reposLocal = lesOs[j].localRotation, axeLocal = dir.normalized, longueurLocale = longueur, toupet = toupet,
                                         posLocale = lesOs[j].localPosition };
                }
                chaines.Add(chaine);
            }
            pret = chaines.Count > 0;
            // La vraie peau (corps du modèle, maillage lisible) ; sinon, l'ancienne protection par l'axe du cou.
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.name == "Corps") peau = PeauCorps.De(r);
                else if (r.name == "Criniere") { renduCrins = r; mailleCrins = PeauCorps.De(r); }
            }
            if (!pret) Debug.LogWarning("Ranch : RessortsCrins : aucun os de crinière (Crins_*, Toupet_*) dans le modèle : réexporter le cheval depuis Blender.", this);
        }

        // Le départ se fait à la première image, APRÈS l'Animator (sinon les masses partent de la pose du FBX et rebondissent).
        bool aRepartir = true;
        int imageActivation = -1;
        void OnEnable()
        {
            aRepartir = true;
            imageActivation = Time.frameCount;
        }

        // La préparation d'un cheval loin ou hors champ se fait en avance, un cheval par image (2026-12-09) : elle tombait sinon d'un coup à sa
        // première approche (portées, triangles voisins de la peau : ~264 os). Même calcul, même résultat : seul le moment change.
        static int imagePreparee = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierLaPreparation() => imagePreparee = -1;

        // Toutes les masses à leur pose de repos (au démarrage, après une téléportation, au retour près de la caméra). La préparation (portées, côtés,
        // triangles voisins de la peau : long, ~264 os) n'est faite qu'une fois.
        bool prepare;
        void RemettreAuRepos()
        {
            foreach (var c in chaines)
                foreach (var os in c)
                {
                    os.t.localRotation = os.reposLocal;
                    os.bout = os.boutAvant = Bout(os);
                    os.teteAvant = os.t.position;
                    os.prochesBout = null;   // triangles proches rechoisis à la première image
                }
        }

        public void Repartir()
        {
            if (!pret) return;
            RemettreAuRepos();
            positionAvant = transform.position;
            reste = 0f;
            aRepartir = false;
            Preparer();
        }

        void Preparer()
        {
            if (prepare) return;
            prepare = true;
            peau?.Restreindre(null);
            MesurerPortees();
            // Le côté de chaque mèche de l'encolure : celui où pend la pointe de sa chaîne dans la pose de Blender.
            foreach (var c in chaines)
            {
                Vector3 pointe = c[c.Length - 1].bout;
                float cote = c[0].toupet ? 0f : Mathf.Sign(Vector3.Dot(pointe - PlusProcheAxe(pointe), transform.right));
                foreach (var os in c) os.cote = cote;
            }
            foreach (var c in chaines)
                foreach (var os in c)
                {
                    if (peau == null) continue;
                    // Les triangles de la peau que la pointe de la mèche (et le milieu de l'os) peut atteindre en balançant.
                    float longueur = os.longueurLocale * os.t.lossyScale.x;
                    Vector3 pointe = os.t.position + (os.bout - os.t.position) * os.portee;
                    os.voisinsBout = peau.Voisins(pointe, longueur * os.portee * 1.1f + 0.06f);
                    os.voisinsMilieu = peau.Voisins((os.t.position + os.bout) * 0.5f, longueur * 0.6f + 0.06f);
                }
            // Seuls les sommets du corps proches de la crinière seront replacés à chaque image.
            if (peau != null) peau.Restreindre(chaines.SelectMany(c => c).SelectMany(o => o.voisinsBout.Concat(o.voisinsMilieu)));
        }

        // LOD de la physique : loin de la caméra ou hors de l'écran, les mèches dorment dans leur pose de Blender (les os ne sont pas animés : posés une
        // fois, ils suivent le cou). Le banc d'essai force la physique (`ToujoursActive`) : sa caméra n'est pas forcément près du cheval.
        public bool ToujoursActive { get; set; }
        // La caméra dont on mesure la distance (null : la caméra principale) ; le banc d'essai y met la sienne.
        public Camera CameraReference { get; set; }
        bool endormie;
        public bool Endormie => endormie;

        bool DoitCalculer()
        {
            if (ToujoursActive) return true;
            if (renduCrins && !renduCrins.isVisible) return false;
            var cam = CameraReference ? CameraReference : Camera.main;
            return !cam || (cam.transform.position - transform.position).sqrMagnitude < distancePhysique * distancePhysique;
        }

        // La portée de chaque os : le plus loin, le long de l'os, qu'aille un sommet de la crinière qu'il porte surtout (à la pose de repos).
        void MesurerPortees()
        {
            if (mailleCrins == null || !renduCrins) return;
            var parOs = new Dictionary<Transform, Os>();
            foreach (var c in chaines) foreach (var os in c) parOs[os.t] = os;
            var sommets = mailleCrins.Sommets;
            var poids = renduCrins.sharedMesh.boneWeights;
            var lesOs = renduCrins.bones;
            for (int i = 0; i < sommets.Length && i < poids.Length; i++)
            {
                var w = poids[i];
                if (w.weight0 < 0.5f || w.boneIndex0 >= lesOs.Length || !parOs.TryGetValue(lesOs[w.boneIndex0], out var os)) continue;
                Vector3 axe = os.bout - os.t.position;
                float l2 = axe.sqrMagnitude;
                if (l2 < 1e-10f) continue;
                os.portee = Mathf.Max(os.portee, Vector3.Dot(sommets[i] - os.t.position, axe) / l2);
            }
            Portees = chaines.Select(c => c[c.Length - 1].portee).ToArray();
        }

        // Le banc : la portée du deuxième os de chaque mèche.
        public float[] Portees { get; private set; }

        Vector3 Bout(Os os) => os.t.position + os.t.rotation * os.axeLocal * (os.longueurLocale * os.t.lossyScale.x);

        void LateUpdate()
        {
            if (!pret) return;
            // Préparation en avance : une image après l'apparition (l'Animator a posé le cheval), un cheval par image.
            if (!prepare && imagePreparee != Time.frameCount && Time.frameCount > imageActivation)
            {
                imagePreparee = Time.frameCount;
                RemettreAuRepos();
                Preparer();
            }
            if (!DoitCalculer())
            {
                if (!endormie)
                {
                    foreach (var c in chaines) foreach (var os in c) os.t.localRotation = os.reposLocal;
                    endormie = true;
                }
                DureeMs = 0f;
                return;
            }
            if (endormie) { endormie = false; aRepartir = true; }
            if (aRepartir) { Repartir(); return; }
            Vector3 deplacement = transform.position - positionAvant;
            positionAvant = transform.position;
            if (deplacement.magnitude > teleportation) { Repartir(); return; }
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            reste += dt;
            int pas = Mathf.Clamp(Mathf.FloorToInt(reste / Pas), 0, sousPasMax);
            reste -= pas * Pas;
            if (reste > Pas) reste = 0f;   // le retard au-delà de sousPasMax est abandonné (ralenti, pas emballé)
            // L'Animator a remis la pose : les os repartent de leur rotation de repos (sur le cou animé de cette image).
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            Contacts = 0;
            peau?.MettreAJour();
            double tPeau = chrono.Elapsed.TotalMilliseconds;
            foreach (var c in chaines) PoserRepos(c);
            imageCrins++;
            int rang = 0;
            // Le pli de chaque mèche au repos (direction du 2e os par rapport au 1er), sur le cou de cette image.
            foreach (var c in chaines)
                for (int j = 1; j < c.Length; j++)
                    c[j].pliRepos = Quaternion.FromToRotation(c[j - 1].boutRepos - c[j - 1].teteRepos, c[j].boutRepos - c[j].teteRepos);
            foreach (var c in chaines)
                foreach (var os in c)
                {
                    Vector3 repos = os.boutRepos, teteR = os.teteRepos;
                    os.minimumCou = DistanceAxe(repos) * (1f - marge);
                    if (peau == null || (os.prochesBout != null && (imageCrins + rang++) % RafraichirTous != 0)) continue;
                    // Chaque os à son tour (toutes les `RafraichirTous` images) : la distance à garder de la peau (l'épaisseur, ou celle de la pose de
                    // repos si elle est déjà plus près : la racine), et les quelques triangles les plus proches de là où sont sa pointe et son milieu.
                    Vector3 pointeRepos = teteR + (repos - teteR) * os.portee;
                    os.gardeBout = peau.Distance(pointeRepos, os.voisinsBout, out float d, out _, out _) ? Mathf.Min(epaisseur, d) : float.NaN;
                    os.gardeMilieu = peau.Distance((teteR + repos) * 0.5f, os.voisinsMilieu, out d, out _, out _) ? Mathf.Min(epaisseur, d) : float.NaN;
                    Vector3 pointe = teteR + (os.bout - teteR) * os.portee;
                    os.prochesBout = peau.Proches(pointe, os.voisinsBout, TrianglesProches);
                    os.prochesMilieu = peau.Proches((teteR + os.bout) * 0.5f, os.voisinsMilieu, TrianglesProches);
                    os.lieuProches = pointe;
                }
            double tPrepa = chrono.Elapsed.TotalMilliseconds;
            Vector3 g = Physics.gravity * gravite * Pas * Pas;
            // Les masses suivent le déplacement du cheval de CETTE image (sauf la traîne), même quand il n'y a pas de pas de simulation :
            // sinon, à haute fréquence d'image, elles restent où le cheval était et sautent en arrière au galop.
            Vector3 suivi = deplacement * (1f - traine);
            foreach (var c in chaines) foreach (var os in c) { os.bout += suivi; os.boutAvant += suivi; }
            for (int i = 0; i < pas; i++)
                foreach (var c in chaines)
                    for (int k = 0; k < c.Length; k++)
                    {
                        var os = c[k];
                        // la racine de l'os : le bout de l'os d'avant tel qu'il vient d'être placé (os connectés), ou la racine de la chaîne sur le cou ;
                        // sa pose de repos suit la rotation que l'os d'avant vient de prendre
                        Quaternion rotParent = k == 0 ? ParentRot(c) : c[k - 1].rot;
                        Vector3 tete = k == 0 ? os.teteRepos : c[k - 1].queue;
                        Vector3 repos = tete + rotParent * os.reposLocal * os.axeLocal * (os.longueurLocale * os.echelle);
                        Vector3 vitesse = (os.bout - os.boutAvant) * (1f - amortissement);
                        os.boutAvant = os.bout;
                        // Le rappel tient surtout la racine : la moitié basse de la mèche (2e os) n'en garde que `raideurPointe`, son poids la fait pendre. Le toupet, court et posé sur le front, garde son rappel et la moitié du poids (sinon il rentre dans le front).
                        Vector3 p = os.bout + vitesse + (os.toupet ? g * 0.5f : g) + (repos - os.bout) * ((os.toupet ? raideurToupet : raideur) * (k > 0 && !os.toupet ? raideurPointe : 1f));
                        float longueur = os.longueurLocale * os.echelle;
                        // jamais plus de `angleMax` degrés hors de la pose de repos (au galop, le cou rebondit fort)
                        Vector3 dRepos = repos - tete, d = p - tete;
                        float angle = Vector3.Angle(dRepos, d);
                        float limite = os.toupet ? angleMaxToupet : angleMax;
                        if (angle > limite) p = tete + Vector3.Slerp(dRepos.normalized, d.normalized, limite / angle) * longueur;
                        // Le deuxième os ne se plie pas de plus de `pliMax` sur le premier (par rapport à leur pli de repos) : la mèche se courbe, elle ne se replie pas.
                        if (k > 0)
                        {
                            Vector3 premier = c[k - 1].bout - (k == 1 ? c[0].teteRepos : c[k - 2].queue);
                            Vector3 pliNormal = (os.pliRepos * premier).normalized, ici = (p - tete).normalized;
                            float pli = Vector3.Angle(pliNormal, ici);
                            if (pli > pliMax) p = tete + Vector3.Slerp(pliNormal, ici, pliMax / pli) * longueur;
                        }
                        float minimum = os.minimumCou;   // la vraie pose de repos de CETTE image (le cou se plie)
                        bool touche = false, surPeau = false;
                        Vector3 normaleContact = Vector3.up;
                        for (int it = 0; it < PassesCollision; it++)           // longueur de l'os et peau : les deux à la fois
                        {
                            p = tete + (p - tete).normalized * longueur;
                            if (peau != null)
                            {
                                // La vraie peau : la pointe de la mèche (au-delà du bout de l'os, `portee`), et le milieu de l'os (sur une épaule ronde, le milieu
                                // rentre avant le bout).
                                bool pousse = false;
                                Vector3 pointe = tete + (p - tete) * os.portee;
                                // Une mèche qui bouge vite quitte ses triangles proches : ils sont rechoisis dès que sa pointe a bougé de 8 cm (sinon, au galop,
                                // la pointe sortirait de son petit groupe et traverserait la peau sans la voir).
                                if ((pointe - os.lieuProches).sqrMagnitude > 0.0064f)
                                {
                                    os.prochesBout = peau.Proches(pointe, os.voisinsBout, TrianglesProches);
                                    os.prochesMilieu = peau.Proches((tete + p) * 0.5f, os.voisinsMilieu, TrianglesProches);
                                    os.lieuProches = pointe;
                                }
                                if (!float.IsNaN(os.gardeBout) && peau.Distance(pointe, os.prochesBout, out float ecartPeau, out _, out var n) && ecartPeau < os.gardeBout)
                                {
                                    p += n * ((os.gardeBout - ecartPeau) / os.portee);
                                    pousse = true;
                                    normaleContact = n;
                                    surPeau = true;
                                }
                                if (!float.IsNaN(os.gardeMilieu) && peau.Distance((tete + p) * 0.5f, os.prochesMilieu, out ecartPeau, out _, out n) && ecartPeau < os.gardeMilieu)
                                {
                                    p += n * (os.gardeMilieu - ecartPeau);   // une fois l'enfoncement : deux fois dépassait, la mèche rebondissait sans fin contre le cou
                                    pousse = true;
                                    normaleContact = n;
                                    surPeau = true;
                                }
                                // Et son côté : une mèche ne passe pas par-dessus la crête vers l'autre côté (son bout serait hors de la peau, mais son maillage,
                                // accroché de ce côté-ci, traverserait le cou : mesuré, jusqu'à 21 cm au galop sans cette règle). L'ancienne règle (jamais plus près
                                // de l'axe du cou qu'au repos) l'empêchait aussi de retomber contre l'encolure : les mèches restaient dressées (Benjamin : « pas de gravité »).
                                if (os.cote != 0f)
                                {
                                    float lateral = Vector3.Dot(p - PlusProcheAxe(p), transform.right) * os.cote;
                                    if (lateral < MargeCote)
                                    {
                                        p += transform.right * (os.cote * (MargeCote - lateral));
                                        pousse = true;
                                    }
                                }
                                if (!pousse) break;
                            }
                            else
                            {
                                if (DistanceAxe(p) >= minimum) break;
                                p = HorsDuCou(p, minimum);
                            }
                            touche = true;
                        }
                        // Adhérence : posée contre la peau, une mèche qui ne glisse que d'un rien (par rapport à sa racine) reste où elle est. Sans elle, son
                        // poids la faisait glisser, une règle la remontait, elle reglissait... à chaque pas : mesuré, les mèches au repos amplifiaient 3 à 5 fois
                        // le mouvement du cou (Benjamin : « elles bougent trop toutes seules à l'arrêt »). Un vrai mouvement (galop, coup de tête) passe.
                        if (surPeau)
                        {
                            Vector3 bouge = (p - tete) - (os.boutAvant - os.teteAvant);
                            Vector3 glisse = bouge - normaleContact * Vector3.Dot(bouge, normaleContact);
                            if (glisse.magnitude < adherence) p -= glisse;
                        }
                        p = tete + (p - tete).normalized * longueur;
                        os.bout = p;
                        os.teteAvant = tete;
                        // Contre la peau, la mèche frotte (choc absorbé, comme des cheveux) : sans ça, la repousser lui rendait de l'énergie à chaque
                        // contact et la crinière s'agitait sans fin. `frottement` 1 : elle s'arrête net ; plus bas, elle glisse le long du cou.
                        if (touche)
                        {
                            os.boutAvant = Vector3.Lerp(os.boutAvant, p, peau != null ? frottement : 1f);
                            Contacts++;
                        }
                        Orienter(c, k, tete, p);
                    }
            if (pas == 0)
                foreach (var c in chaines)
                    for (int k = 0; k < c.Length; k++) Orienter(c, k, k == 0 ? c[0].teteRepos : c[k - 1].queue, c[k].bout);
            double tSim = chrono.Elapsed.TotalMilliseconds;
            // Une seule écriture dans les Transform, à la fin.
            foreach (var c in chaines) foreach (var os in c) os.t.localRotation = os.local;
            DureeMs = (float)chrono.Elapsed.TotalMilliseconds;
            Parties = new Vector4((float)tPeau, (float)(tPrepa - tPeau), (float)(tSim - tPrepa), (float)(DureeMs - tSim));
        }

        Quaternion ParentRot(Os[] c) => c[0].rotParentChaine;

        // La pose de repos de la chaîne sur le cou animé de cette image, calculée (les os ne sont pas touchés) : rotations locales remises à celles de Blender.
        void PoserRepos(Os[] c)
        {
            var parent = c[0].t.parent;
            Quaternion r = parent.rotation;
            float s = parent.lossyScale.x;
            Vector3 h = parent.TransformPoint(c[0].posLocale);
            c[0].rotParentChaine = r;
            for (int j = 0; j < c.Length; j++)
            {
                var os = c[j];
                os.echelle = s;
                os.local = os.reposLocal;
                os.rot = os.rotRepos = r * os.reposLocal;
                os.teteRepos = h;
                os.boutRepos = os.queue = h + os.rot * os.axeLocal * (os.longueurLocale * s);
                r = os.rot;
                h = os.boutRepos;   // os connectés : la racine du suivant est le bout de celui-ci
            }
        }

        // Tourne l'os (dans le calcul) pour que son bout aille vers `bout` ; sa rotation locale suit celle que son parent vient de prendre.
        void Orienter(Os[] c, int k, Vector3 tete, Vector3 bout)
        {
            var os = c[k];
            Quaternion rotParent = k == 0 ? ParentRot(c) : c[k - 1].rot;
            Quaternion actuelle = rotParent * os.local;
            Vector3 voulu = bout - tete;
            if (voulu.sqrMagnitude >= 1e-10f) actuelle = Quaternion.FromToRotation(actuelle * os.axeLocal, voulu) * actuelle;
            os.rot = actuelle;
            os.local = Quaternion.Inverse(rotParent) * actuelle;
            os.queue = tete + actuelle * os.axeLocal * (os.longueurLocale * os.echelle);
        }

        // Le point le plus proche de la ligne du cou (neck_1 -> neck_2 -> head) ; le point est repoussé s'il en est plus près que `minimum`.
        Vector3 HorsDuCou(Vector3 p, float minimum)
        {
            Vector3 proche = PlusProcheAxe(p);
            Vector3 d = p - proche;
            float l = d.magnitude;
            return l < minimum && l > 1e-6f ? proche + d / l * minimum : p;
        }

        float DistanceAxe(Vector3 p) => (p - PlusProcheAxe(p)).magnitude;

        Vector3 PlusProcheAxe(Vector3 p)
        {
            Vector3 meilleur = axeCou[0].position;
            float d2 = float.MaxValue;
            for (int i = 0; i < axeCou.Length - 1; i++)
            {
                Vector3 a = axeCou[i].position, b = axeCou[i + 1].position, ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
                Vector3 q = a + ab * t;
                float e = (p - q).sqrMagnitude;
                if (e < d2) { d2 = e; meilleur = q; }
            }
            return meilleur;
        }

        // La pointe de la chaîne et la direction de son dernier os dans la pose de Blender (sur le cou de cette image) : les os sont remis à leur
        // rotation de repos le temps du calcul, puis rendus.
        (Vector3 pointe, Vector3 direction) AuRepos(Os[] c)
        {
            var gardes = new Quaternion[c.Length];
            for (int j = 0; j < c.Length; j++) { gardes[j] = c[j].t.localRotation; c[j].t.localRotation = c[j].reposLocal; }
            var dernier = c[c.Length - 1];
            Vector3 pointe = Bout(dernier), direction = pointe - dernier.t.position;
            for (int j = 0; j < c.Length; j++) c[j].t.localRotation = gardes[j];
            return (pointe, direction);
        }

        // Pour le banc d'essai : la jointure la plus pliée de chaque mèche (angle entre deux os voisins, en plus de celui du repos) et où elle est.
        public IEnumerable<(string nom, float pli, Vector3 jointure)> Plis()
        {
            if (!pret || aRepartir) yield break;
            foreach (var c in chaines)
            {
                float pire = 0f;
                Os ou = c[1];
                for (int j = 1; j < c.Length; j++)
                {
                    Vector3 avant = c[j - 1].bout - c[j - 1].t.position, ici = c[j].bout - c[j].t.position;
                    float pli = Vector3.Angle(c[j].pliRepos * avant, ici);
                    if (pli > pire) { pire = pli; ou = c[j]; }
                }
                yield return (ou.t.name, pire, ou.t.position);
            }
        }

        // Pour le banc d'essai : de combien les mèches de l'encolure pendent (moyennes) : descente de leur pointe par rapport à la pose de Blender (m), et
        // angle de leur dernier os sous l'horizontale (degrés ; 90 = droit vers le bas), maintenant et dans la pose de Blender.
        public (float descente, float angle, float angleBlender) Affaissement()
        {
            if (!pret || aRepartir) return (0f, 0f, 0f);
            float descente = 0f, angle = 0f, angleRepos = 0f;
            int n = 0;
            foreach (var c in chaines)
            {
                if (c[0].toupet) continue;
                var dernier = c[c.Length - 1];
                var (pointeRepos, dRepos) = AuRepos(c);
                Vector3 d = dernier.bout - dernier.t.position;
                descente += pointeRepos.y - dernier.bout.y;
                angle += Mathf.Asin(Mathf.Clamp(-d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
                angleRepos += Mathf.Asin(Mathf.Clamp(-dRepos.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
                n++;
            }
            return n == 0 ? (0f, 0f, 0f) : (descente / n, angle / n, angleRepos / n);
        }

        // Pour le banc d'essai : l'agitation des mèches, vitesse moyenne (m/s) de la pointe de chaque chaîne par rapport à la pose de repos de cette image
        // (ce que le cou fait bouger ne compte pas ; ce que la mèche fait d'elle-même, si).
        Vector3[] ecartsAvant;
        public float Agitation()
        {
            if (!pret || aRepartir || Time.deltaTime <= 0f) return 0f;
            if (ecartsAvant == null || ecartsAvant.Length != chaines.Count) ecartsAvant = new Vector3[chaines.Count];
            float somme = 0f;
            for (int i = 0; i < chaines.Count; i++)
            {
                var c = chaines[i];
                Vector3 ecart = c[c.Length - 1].bout - AuRepos(c).pointe;
                somme += (ecart - ecartsAvant[i]).magnitude;
                ecartsAvant[i] = ecart;
            }
            return somme / chaines.Count / Time.deltaTime;
        }

        // Pour le banc d'essai : sans la collision avec la peau (essai) ; vrai, elle revient.
        public void EssaiSansPeau(bool sans)
        {
            if (sans) { peauGardee ??= peau; peau = null; }
            else if (peauGardee != null) peau = peauGardee;
        }
        PeauCorps peauGardee;

        // Pour le banc d'essai : écart (m) de chaque bout de mèche à sa pose de repos de cette image, et sa marge au cou.
        public IEnumerable<(string nom, float ecart, float marge)> Ecarts()
        {
            if (!pret || aRepartir) yield break;
            foreach (var c in chaines)
            {
                var os = c[c.Length - 1];
                Vector3 repos = AuRepos(c).pointe;
                yield return (os.t.name, (os.bout - repos).magnitude, DistanceAxe(os.bout) / Mathf.Max(DistanceAxe(repos), 1e-6f));
            }
        }
    }
}
